using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 2 Welle 1 (Weisungen GP-57/GP-58, Kurzplan GP-44 A1 bis A3): der Spielkern im Godot-Teil (<see cref="SpielAnbindung"/>)
/// spielt mit dem echten Spielstand aus lernplattform.db und schreibt genau dieselben Spielereignisse wie die bisherige Spielseite
/// (gleiche Kern-Objekte, gleiche Reihenfolge). Prueft Nicos Ziel "der Spielstand ist derselbe wie im alten Spiel": nach dem Ende
/// liest ein neuer Leser (wie die App) Uhr, Ort und Ereignisse unveraendert; ohne Figur, mit anderer Fachrichtung oder in einer
/// Paket-Stadt schreibt der Godot-Teil nichts.
/// </summary>
public sealed class GodotSpielAnbindungTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    /// <summary>Die Daten wie im Godot-Teil (dort eingebettet mit denselben Namen), einmal je Testlauf.</summary>
    private static readonly Lazy<SpielGrundlage.Daten> Grundlage = new(() => SpielGrundlage.Laden(Lesen));

    private static PyObjekt Aussehen() => new() { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } };

    /// <summary>Neuer Spielstand mit Figur auf Platz 1 (wie "Figur anlegen" der App), alle Schritte geschrieben.</summary>
    private static void FigurAnlegen(string ordner)
    {
        var a = SpielAnbindung.Oeffnen(ordner, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        a.Verwaltung.NeuerLauf(1);
        a.Verwaltung.Ablauf!.Profil("Nico", Aussehen(), Core.Spiel.Ereignisse.Normal);
        a.Beenden();
    }

    private static List<string> Ereignisse(string ordner)
    {
        using var v = new Lernstand(Path.Combine(ordner, Lernstand.DateiName)).Verbindung();
        using var b = v.CreateCommand();
        // ohne Zeitstempel und Kennungen: Art und Daten in fester Reihenfolge
        b.CommandText = "SELECT typ, daten FROM spiel_ereignisse ORDER BY id";
        var liste = new List<string>();
        using var r = b.ExecuteReader();
        while (r.Read())
        {
            liste.Add(r.GetString(0) + "|" + r.GetString(1));
        }
        return liste;
    }

    private static string Lage(StadtSpiel s) =>
        string.Create(CultureInfo.InvariantCulture, $"{s.Jetzt.Ort} {s.Kopfzeile} {s.FigurX:0.000} {s.FigurZ:0.000}");

    [Fact]
    public void OhneFigur_NurAnsehen_SchreibtNichts()
    {
        using var ordner = new TempOrdner();
        var a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        Assert.Null(a.Spiel);
        Assert.Equal(SpielAnbindung.GrundOhneFigur, a.NurAnsehen);
        Assert.False(a.Takt(0.1, 1, 0, 0));
        Assert.False(a.Tippen(10, 10));
        a.Beenden();
        Assert.Empty(Ereignisse(ordner.Pfad));
    }

    [Fact]
    public void AndereFachrichtung_NurAnsehen_SchreibtNichts()
    {
        using var ordner = new TempOrdner();
        FigurAnlegen(ordner.Pfad);
        var vorher = Ereignisse(ordner.Pfad);
        var schreiber = new LernstandSchreiber(new Lernstand(Path.Combine(ordner.Pfad, Lernstand.DateiName)));
        Assert.True(Core.Pruefung.Ausbildung.Waehlen(schreiber, "ae"));
        var a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        Assert.Null(a.Spiel);
        Assert.Equal(SpielAnbindung.GrundFachrichtung, a.NurAnsehen);
        a.Beenden();
        Assert.Equal(vorher, Ereignisse(ordner.Pfad));
    }

    /// <summary>
    /// Gegenprobe zur bisherigen Spielseite: derselbe Weg einmal ueber die Anbindung (Takt je Bild wie der Godot-Teil), einmal ueber
    /// <see cref="StadtSpiel"/> direkt wie <c>SpielSitzung</c>/<c>StadtFlaeche</c> der App. Gleiche Ereignisse, gleiche Lage.
    /// </summary>
    [Fact]
    public void Gehen_GleicheEreignisseWieBisherigeSpielseite_NeuGelesenGleicherStand()
    {
        using var godot = new TempOrdner();
        using var app = new TempOrdner();
        FigurAnlegen(godot.Pfad);
        FigurAnlegen(app.Pfad);

        var a = SpielAnbindung.Oeffnen(godot.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        Assert.Null(a.NurAnsehen);
        var spiel = a.Spiel!;
        var ziel = spiel.Szene.Orte.First(o => o.Id != spiel.Jetzt.Ort && spiel.HatInnenraum(o.Id)).Id;
        Assert.Equal(StadtGrund.Ok, spiel.GeheZu(ziel));
        var bilder = 0;
        while (a.Takt(1 / 30.0, 0, 0, 0))
        {
            Assert.True(++bilder < 30 * 600, "Weg endet nicht");
        }
        Assert.Equal(ziel, spiel.Jetzt.Ort);
        var lageGodot = Lage(spiel);
        a.Beenden();

        // die App: eigene Verwaltung und Schlange wie SpielSitzung, StadtSpiel wie SpielSitzung.Neu
        var g = Grundlage.Value;
        var schlange = new Spielschlange();
        var verwaltung = new Spielverwaltung(new LernstandSchreiber(new Lernstand(Path.Combine(app.Pfad, Lernstand.DateiName))), "PC",
            g.Stadt.Inhalt, sperre: Vorgaenge.Sperren, schlange: schlange);
        var appSpiel = new StadtSpiel(g.Stadt, verwaltung.Ablauf!, g.Grafik, g.Innenraeume, g.Geschaefte, g.Feste);
        Assert.Equal(StadtGrund.Ok, appSpiel.GeheZu(ziel));
        while (appSpiel.Fortschreiten(1 / 30.0))
        {
        }
        Assert.Equal(lageGodot, Lage(appSpiel));
        schlange.Leeren();

        Assert.Equal(Ereignisse(app.Pfad), Ereignisse(godot.Pfad));
        Assert.Contains(Ereignisse(godot.Pfad), e => e.StartsWith(Stadt.Gegangen + "|", StringComparison.Ordinal));

        // neu gelesen (wie die App nach dem Ende der Runde): gleiche Uhr, gleicher Ort
        var neu = SpielAnbindung.Oeffnen(godot.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        Assert.Equal(lageGodot, Lage(neu.Spiel!));
        Assert.Equal(0, a.Schreibfehler);
    }

    /// <summary>Frei gehen (Taste/Stick) ueber die Anbindung: die Figur bewegt sich, der Halt schreibt "gelaufen" wie die App.</summary>
    [Fact]
    public void FreiGehen_BewegtFigur_HaltSchreibtGelaufen()
    {
        using var ordner = new TempOrdner();
        FigurAnlegen(ordner.Pfad);
        var a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", Grundlage.Value, sperre: Vorgaenge.Sperren);
        var s = a.Spiel!;
        var vorher = (s.FigurX, s.FigurZ);
        var zahl = Ereignisse(ordner.Pfad).Count;
        // in alle vier Richtungen probieren, bis eine frei ist (Start vor der Haustuer)
        foreach (var (vor, seit) in new[] { (1d, 0d), (-1d, 0d), (0d, 1d), (0d, -1d) })
        {
            for (var i = 0; i < 30; i++)
            {
                a.Takt(1 / 30.0, vor, seit, 0);
            }
            if ((s.FigurX, s.FigurZ) != vorher)
            {
                break;
            }
        }
        Assert.NotEqual(vorher, (s.FigurX, s.FigurZ));
        for (var i = 0; i < 30; i++)
        {
            a.Takt(1 / 30.0, 0, 0, 0);
        }
        a.Beenden();
        var neu = Ereignisse(ordner.Pfad).Skip(zahl).ToList();
        Assert.Contains(neu, e => e.StartsWith(Stadt.Gelaufen + "|", StringComparison.Ordinal) || e.StartsWith(Stadt.Gegangen + "|", StringComparison.Ordinal));
    }

    /// <summary>Die App baut den Spielinhalt mit demselben Rezept (eine Stelle, kein zweiter Nachbau).</summary>
    [Fact]
    public void App_NutztDasselbeRezept()
    {
        var start = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "SpielStart.cs"));
        Assert.Contains("GodotTeil.SpielGrundlage.Inhalt(", start, StringComparison.Ordinal);
        Assert.DoesNotContain("SpielInhalt.Laden(", start, StringComparison.Ordinal);
    }
}
