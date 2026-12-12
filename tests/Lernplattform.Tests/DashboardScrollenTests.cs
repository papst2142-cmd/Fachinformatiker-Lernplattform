using System.Diagnostics;
using System.Text.Json.Nodes;
using Lernplattform.Core.Dashboard;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Inhalte;
using Microsoft.Data.Sqlite;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.58.4 (Weisung P12-863 Punkt 3 mit P12-864/865, Lenovo A 1.58.3: Dashboard-Scrollen "hakt richtig", das Log zeigte im Mittel
/// 16,4 ms): die Messluecke (Beruehren bis Verarbeitung), das Vorbauen bei liegendem Finger und der Neuaufbau des Dashboards ohne
/// Aenderung. Jeder Test hat seine Gegenprobe mit dem alten Fehler.
/// </summary>
public class DashboardScrollenTests
{
    private static readonly DashboardInhalte Inhalte = new(Lerninhalte.Laden(Pfade.Inhalte));

    /// <summary>
    /// Wartezeit der Eingabe: 160 ms (ein Stueck Vorbauen beim Aufsetzen) steht als langsam mit der Arbeit davor im Log und in der
    /// Zeile des Abschnitts; 20 ms nicht. Gegenprobe: die Scroll-Bilder allein (erstes Bild ohne Abstand, dann 16,7 ms) zeigen
    /// denselben Haker NICHT ("0 langsam"), genau das war die Luecke in Nicos Bericht.
    /// </summary>
    [Fact]
    public void Eingabe_LangsameWartezeitSichtbar_BilderAlleinNicht()
    {
        var z = new ScrollBildZeiten();
        Assert.False(z.Eingabe(5.0, 20, "DashboardSeite"));
        Assert.True(z.Eingabe(5.2, 160, "DashboardSeite", "Arbeit davor: Vorbauen calc bauen 160 ms"));
        // Bilder ab dem Beruehren: das erste ohne Abstand, dann gleichmaessig
        z.Bild(5.2, null, "DashboardSeite", 0, 0, 0, 0);
        for (var i = 1; i <= 30; i++)
        {
            z.Bild(5.2 + i * 0.0167, 16.7, "DashboardSeite", 0, 0, 0, 0);
        }
        var text = z.Text();
        // Gegenprobe: die Bildzeiten allein sehen den Haker nicht
        Assert.Contains("Scrollen DashboardSeite: 30 Bilder, Abstand 16,7/16,7/16,7 ms, GC 0/0/0, 0.0 KB je Bild, 0 langsam", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Langsamste Bilder", text, StringComparison.Ordinal);
        // die Wartezeit der Eingabe sieht ihn
        Assert.Contains(", 0 langsam, Eingabe höchstens 160,0 ms (1 über 33 ms)", text, StringComparison.Ordinal);
        Assert.Contains("Wartezeit der Eingabe (Berühren/Bewegen bis zur Verarbeitung im Oberflächen-Faden; Mitte/95 %/höchster in ms): 2 Eingaben, 20,0/20,0/160,0 ms, 1 über 33 ms", text, StringComparison.Ordinal);
        Assert.Contains("Längste Wartezeiten der Eingabe (über 33 ms):\n  00:00:05 DashboardSeite: 160,0 ms (Arbeit davor: Vorbauen calc bauen 160 ms)", text, StringComparison.Ordinal);
        Assert.Equal(2, z.Eingaben);
        // nur kurze Wartezeiten: keine Liste der langsamen
        var ruhig = new ScrollBildZeiten();
        ruhig.Eingabe(1, 12, "X");
        Assert.DoesNotContain("Längste Wartezeiten", ruhig.Text(), StringComparison.Ordinal);
        Assert.Contains("1 Eingaben, 12,0/12,0/12,0 ms, 0 über 33 ms", ruhig.Text(), StringComparison.Ordinal);
    }

    /// <summary>System mit eigener Uhr fuer Eingaben: eine Zeile "nicht messbar" statt einer erfundenen Zahl.</summary>
    [Fact]
    public void Eingabe_NichtMessbar()
    {
        var z = new ScrollBildZeiten();
        var stand = z.Stand;
        Assert.False(z.Eingabe(1, null, "X"));
        Assert.Equal(stand + 1, z.Stand);
        z.Eingabe(2, null, "X");
        Assert.Equal(stand + 1, z.Stand);
        Assert.Contains("Wartezeit der Eingabe: auf diesem System nicht messbar", z.Text(), StringComparison.Ordinal);
        Assert.Equal(0, z.Eingaben);
        // ohne jede Eingabe: keine Zeile
        Assert.DoesNotContain("Wartezeit der Eingabe", new ScrollBildZeiten().Text(), StringComparison.Ordinal);
    }

    /// <summary>
    /// Wartezeit aus dem Zeitstempel des Systems: Android gleiche Uhr wie TickCount64, Windows 32 Bit mit Ueberlauf; andere
    /// Systeme und unmoegliche Werte (vor der Eingabe, ueber 10 s) = nicht messbar.
    /// </summary>
    [Fact]
    public void Wartezeit_JeSystem()
    {
        Assert.Equal(160, EingabeRuhe.Wartezeit(1_000_000, 1_000_160, android: true, windows: false));
        Assert.Equal(0, EingabeRuhe.Wartezeit(5_000, 5_000, android: true, windows: false));
        // Windows: GetMessageTime laeuft nach 49,7 Tagen ueber (unsigned 32 Bit)
        Assert.Equal(32, EingabeRuhe.Wartezeit(0xFFFF_FFF0, 0x1_0000_0010, android: false, windows: true));
        Assert.Equal(7, EingabeRuhe.Wartezeit(100, 0x5_0000_0000 + 107, android: false, windows: true));
        // eigene Uhr (X11, Mac)
        Assert.Null(EingabeRuhe.Wartezeit(1_000_000, 1_000_160, android: false, windows: false));
        // unmoeglich: Eingabe "nach" jetzt, oder ueber 10 s
        Assert.Null(EingabeRuhe.Wartezeit(2_000, 1_000, android: true, windows: false));
        Assert.Null(EingabeRuhe.Wartezeit(1_000, 20_000, android: true, windows: false));
    }

    /// <summary>
    /// Ruhe fuer das Vorbauen: ein still liegender Finger ist keine Ruhe, auch nach 2 s. Gegenprobe: dieselben Zeiten ohne den
    /// Finger (so rechnete A 1.58.3 auch mit Finger) sind Ruhe. Nach dem Loslassen wieder Ruhe nach 2 s; ein verlorenes
    /// Loslassen sperrt das Vorbauen nicht fuer immer.
    /// </summary>
    [Fact]
    public void Ruhe_NieMitLiegendemFinger()
    {
        var f = Stopwatch.Frequency;
        long T(double s) => (long)(s * f);
        var mitFinger = new EingabeRuhe(T(0));
        mitFinger.Gedrueckt(1, T(10));
        Assert.True(mitFinger.ZeigerUnten);
        Assert.False(mitFinger.Ruhig(T(13), 2));
        Assert.False(mitFinger.Ruhig(T(25), 2));
        // Gegenprobe: alter Ausdruck (nur Zeit seit der letzten Unruhe) waere hier ruhig
        var alt = new EingabeRuhe(T(0));
        alt.Unruhe(T(10));
        Assert.True(alt.Ruhig(T(13), 2));
        // Loslassen: 2 s spaeter wieder Ruhe, vorher nicht
        mitFinger.Losgelassen(1, T(30));
        Assert.False(mitFinger.ZeigerUnten);
        Assert.False(mitFinger.Ruhig(T(31), 2));
        Assert.True(mitFinger.Ruhig(T(32), 2));
        // zwei Finger: erst wenn beide oben sind
        var zwei = new EingabeRuhe(T(0));
        zwei.Gedrueckt(1, T(1));
        zwei.Gedrueckt(2, T(1));
        zwei.Losgelassen(1, T(2));
        Assert.False(zwei.Ruhig(T(5), 2));
        zwei.Losgelassen(2, T(6));
        Assert.True(zwei.Ruhig(T(8), 2));
        // verlorenes Loslassen: nach 30 s ohne jede Eingabe gilt der Finger als weg
        var verloren = new EingabeRuhe(T(0));
        verloren.Gedrueckt(7, T(1));
        Assert.False(verloren.Ruhig(T(1 + EingabeRuhe.VerlorenNachSekunden - 0.1), 2));
        Assert.True(verloren.Ruhig(T(1 + EingabeRuhe.VerlorenNachSekunden), 2));
    }

    /// <summary>
    /// Dashboard: zweimal gelesen ohne Aenderung = gleich, obwohl die Listen neue Objekte sind (Gegenprobe: der Record-Vergleich
    /// allein haelt sie fuer verschieden, so baute die Seite bisher jedes Mal neu). Eine neue Antwort, ein anderer Tag, ein Wert
    /// tief in einer Liste = verschieden.
    /// </summary>
    [Fact]
    public void Dashboard_GleichNurOhneAenderung()
    {
        using var ordner = new TempOrdner();
        var pfad = Path.Combine(ordner.Pfad, "lernplattform.db");
        File.Copy(Pfade.Vergleich("testdaten.db"), pfad);
        var heute = new DateOnly(2026, 10, 1);
        var ziel = Einstellungen.Ziel(new JsonObject());
        var a = DashboardWerte.Lesen(pfad, heute, Inhalte, ziel, null);
        var b = DashboardWerte.Lesen(pfad, heute, Inhalte, ziel, null);
        Assert.True(DashboardGleich.Gleich(a, b));
        Assert.False(a.Equals(b));   // Gegenprobe: Listen nur als Verweis verglichen
        Assert.True(DashboardGleich.Gleich(null, null));
        Assert.False(DashboardGleich.Gleich(a, null));
        // tief in den Listen
        Assert.False(DashboardGleich.Gleich(a, a with { Kalender = a.Kalender with { Lerntage = [.. a.Kalender.Lerntage, 31] } }));
        var zoom = a.Reinzoom[0];
        var thema = zoom.Themen[0];
        var anders = a with { Reinzoom = [zoom with { Themen = [thema with { Heatmap = [.. thema.Heatmap.Select((h, i) => i == 0 ? h + 1 : h)] }, .. zoom.Themen.Skip(1)] }, .. a.Reinzoom.Skip(1)] };
        Assert.False(DashboardGleich.Gleich(a, anders));
        Assert.False(DashboardGleich.Gleich(a, a with { Kennzahlen = [.. a.Kennzahlen.Skip(1)] }));
        // anderer Tag
        Assert.False(DashboardGleich.Gleich(a, DashboardWerte.Lesen(pfad, heute.AddDays(1), Inhalte, ziel, null)));
        // eine neue Antwort
        using (var verbindung = new SqliteConnection("Data Source=" + pfad + ";Pooling=False"))
        {
            verbindung.Open();
            using var befehl = verbindung.CreateCommand();
            befehl.CommandText = "INSERT INTO card_events (timestamp, category, question, mode, correct, uid, utc_offset) VALUES ('2026-10-01T11:00:00', 'Netzwerk & Protokolle', 'Was ist ein MPO-Stecker?', 'lernen', 1, 'neu-1', 120)";
            befehl.ExecuteNonQuery();
        }
        Assert.False(DashboardGleich.Gleich(a, DashboardWerte.Lesen(pfad, heute, Inhalte, ziel, null)));
    }

    /// <summary>Die App nutzt es wirklich (Quelltext): Vergleich vor dem Neuaufbau, Finger an Vorbauen und Messung.</summary>
    [Fact]
    public void App_NutztVergleichUndFinger()
    {
        string Lies(params string[] teile) => File.ReadAllText(Path.Combine([Pfade.Wurzel, "src", "Lernplattform.App", .. teile]));
        var dashboard = Lies("Views", "DashboardSeite.cs");
        Assert.Contains("if (_gezeigt && DashboardGleich.Gleich(werte, _letzte) && kopf == _kopf && ReferenceEquals(FarbenAnwenden.Aktuell, _palette))", dashboard, StringComparison.Ordinal);
        // A 1.60.0: der Neuaufbau steht in Aufbauen(); der Vergleich kommt vor dessen Aufruf, und nur Aufbauen() leert die Liste
        Assert.True(dashboard.IndexOf("DashboardGleich.Gleich(werte, _letzte)", StringComparison.Ordinal)
            < dashboard.IndexOf("                Aufbauen(werte);", StringComparison.Ordinal));
        Assert.Contains("    private void Aufbauen(DashboardWerte? werte)\n    {\n", dashboard, StringComparison.Ordinal);
        var aufbauen = dashboard[dashboard.IndexOf("    private void Aufbauen(DashboardWerte? werte)", StringComparison.Ordinal)..];
        Assert.StartsWith("_liste.Children.Clear();\n        DefektKarte();\n        FachrichtungsKarte();",
            aufbauen[aufbauen.IndexOf("_liste.Children.Clear();", StringComparison.Ordinal)..], StringComparison.Ordinal);
        Assert.True(aufbauen.IndexOf("_liste.Children.Clear();", StringComparison.Ordinal) < aufbauen.IndexOf("\n    }\n", StringComparison.Ordinal));
        var scroll = Lies("Programm", "ScrollMessung.cs");
        Assert.Contains("InputElement.PointerPressedEvent.AddClassHandler<TopLevel>((_, e) => Zeiger(e, gedrueckt: true), Tunnel, handledEventsToo: true);", scroll, StringComparison.Ordinal);
        Assert.Contains("InputElement.PointerReleasedEvent.AddClassHandler<TopLevel>((_, e) => Vorbauen.Losgelassen(e.Pointer.Id)", scroll, StringComparison.Ordinal);
        Assert.Contains("Zeiten.Eingabe(", scroll, StringComparison.Ordinal);
        Assert.Contains("_ruhe.Ruhig(Stopwatch.GetTimestamp(), RuheSekunden)", Lies("Programm", "Vorbauen.cs"), StringComparison.Ordinal);
        Assert.Contains("Programm.Vorbauen.Ruhig() ? (true, VorbauStueck(", Lies("Views", "MainView.axaml.cs"), StringComparison.Ordinal);
    }
}
