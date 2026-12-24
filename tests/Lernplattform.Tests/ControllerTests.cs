using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.Tests;

[CollectionDefinition("Controller allein", DisableParallelization = true)]
public sealed class ControllerAlleinSammlung;

/// <summary>
/// Patch 2a (Sammelliste 631, Weisungen GU-45aw/45ax). Abnahmesaetze in eigenen Worten:
/// <list type="number">
/// <item>Der Controller loest jede Aufgabe ueber denselben Weg aus wie die Taste (Kamera: <see cref="KameraFuehrung.Aufgabe"/>); seine
/// Sticks gehen durch dieselbe Rechnung wie die Bildschirm-Sticks (Totzone, Empfindlichkeit), der Daumen hat Vorrang.</item>
/// <item>Gehaltene Kamera-Knoepfe wiederholen wie eine gehaltene Taste; Handeln, Springen usw. wirken einmal je Druck; Fokusverlust
/// oder abgezogener Controller lassen alles los, nichts bleibt haengen.</item>
/// <item>Belegt wird in der Tafel „Controller“ im Spiel (ueber die Uebersicht erreichbar): Belegen = naechster Knopf bzw. Stick,
/// doppelte Knoepfe abgelehnt mit Meldung, „Ohne“, „Zurücksetzen“ zur ueblichen Belegung.</item>
/// <item>Keine verlorene Aenderung, wenn App und Spiel zugleich schreiben: nur die App schreibt einstellungen.json (ueber
/// Einstellungen.Aendern), das Spiel legt einen Wunsch ab; ein Wunsch, der waehrend der Uebernahme kommt, bleibt liegen.</item>
/// </list>
/// Den Weg mit echten Godot-Ereignissen (Knopf, Stick, Tafel, Fokus, Abziehen, Umbelegen) prueft die Eingabe-Probe im Godot-Prozess.
/// </summary>
[Collection("Controller allein")]
public sealed class ControllerTests : IDisposable
{
    public void Dispose() => Controllerbelegung.Aktuell = new Controllerbelegung();

    // ---------- 4: Wunsch und Uebernahme ----------

    [Fact]
    public void Wunsch_Schreiben_Lesen_Uebernehmen_UeberEinstellungenAendern()
    {
        using var ordner = new TempOrdner();
        var e = new Einstellungen(ordner.Pfad);
        Assert.True(e.Setze("darstellung", "hell"));
        var b = new Controllerbelegung();
        Assert.Equal(Tastenbelegung.Ergebnis.Ok, b.Setzen(Tastenbelegung.Naeher, "Back", out _));
        b.SticksSetzen(Controllerbelegung.StickRechts);
        Assert.True(Controllerwunsch.Schreiben(ordner.Pfad, b));
        // das Spiel liest seinen eigenen, noch nicht uebernommenen Wunsch (die Einstellungen haben ihn noch nicht)
        Assert.Null(e.Laden()[Controllerbelegung.Schluessel]);
        Assert.Equal("Back", Controllerwunsch.Lesen(ordner.Pfad, e.Laden()).Knopf(Tastenbelegung.Naeher));
        Assert.True(Controllerwunsch.Offen(ordner.Pfad));
        Assert.True(Controllerwunsch.Uebernehmen(e));
        Assert.False(Controllerwunsch.Offen(ordner.Pfad));
        var werte = e.Laden();
        Assert.Equal("hell", werte["darstellung"]?.GetValue<string>());
        Assert.Equal("{\"stick_gehen\":\"rechts\",\"knoepfe\":{\"naeher\":\"Back\"}}", werte[Controllerbelegung.Schluessel]?.ToJsonString());
        Assert.Null(Controllerwunsch.Uebernehmen(e));
        // Standard als Wunsch entfernt den Schluessel wieder
        Assert.True(Controllerwunsch.Schreiben(ordner.Pfad, new Controllerbelegung()));
        Assert.True(Controllerwunsch.Uebernehmen(e));
        Assert.Null(e.Laden()[Controllerbelegung.Schluessel]);
        Assert.Empty(Directory.GetFiles(ordner.Pfad, "controller_wunsch*"));
    }

    [Fact]
    public void Wunsch_SpeichernScheitert_BleibtLiegen_KaputterWirdEntfernt()
    {
        using var ordner = new TempOrdner();
        var b = new Controllerbelegung();
        Assert.Equal(Tastenbelegung.Ergebnis.Ok, b.Setzen(Tastenbelegung.Hinweis, Controllerbelegung.OhneKnopf, out _));
        Assert.Equal(Tastenbelegung.Ergebnis.Ok, b.Setzen(Tastenbelegung.Springen, "Y", out _));
        Assert.True(Controllerwunsch.Schreiben(ordner.Pfad, b));
        Assert.False(Controllerwunsch.Uebernehmen(ordner.Pfad, _ => false));
        Assert.True(Controllerwunsch.Offen(ordner.Pfad));
        Assert.Equal("Y", Controllerwunsch.Lesen(ordner.Pfad, []).Knopf(Tastenbelegung.Springen));
        var e = new Einstellungen(ordner.Pfad);
        Assert.True(Controllerwunsch.Uebernehmen(e));
        Assert.Equal("Y", Controllerbelegung.Lesen(e.Laden()).Knopf(Tastenbelegung.Springen));
        File.WriteAllText(Path.Combine(ordner.Pfad, Controllerwunsch.NeuerName()), "{kaputt");
        Assert.Null(Controllerwunsch.Uebernehmen(e));
        Assert.False(Controllerwunsch.Offen(ordner.Pfad));
        Assert.Equal("Y", Controllerbelegung.Lesen(e.Laden()).Knopf(Tastenbelegung.Springen));
    }

    /// <summary>GU-45bf: jeder Wunsch bekommt einen eigenen Namen, nie wird eine vorhandene Datei ersetzt; es gilt der neueste.</summary>
    [Fact]
    public void Wunsch_EigenerNameJeSchreiben_NeuesterGilt_NieErsetzt()
    {
        using var ordner = new TempOrdner();
        var namen = Enumerable.Range(0, 50).Select(_ => Controllerwunsch.NeuerName()).ToList();
        Assert.Equal(namen.Count, namen.Distinct().Count());
        Assert.Equal(namen, namen.Order(StringComparer.Ordinal).ToList());
        Assert.All(namen, n => Assert.Matches(@"^controller_wunsch_\d{19}_\d{6}\.json$", n));
        foreach (var knopf in new[] { "Back", "Hoch", "Runter" })
        {
            var b = new Controllerbelegung();
            Assert.Equal(Tastenbelegung.Ergebnis.Ok, b.Setzen(Tastenbelegung.Naeher, knopf, out _));
            Assert.True(Controllerwunsch.Schreiben(ordner.Pfad, b));
        }
        Assert.Equal(3, Directory.GetFiles(ordner.Pfad, Controllerwunsch.Praefix + "*.json").Length);
        Assert.False(File.Exists(Controllerwunsch.AlterPfad(ordner.Pfad)));
        Assert.Equal("Runter", Controllerwunsch.Lesen(ordner.Pfad, []).Knopf(Tastenbelegung.Naeher));
        // ein kaputter neuester Wunsch: der neueste lesbare gilt, danach ist alles weg
        File.WriteAllText(Path.Combine(ordner.Pfad, Controllerwunsch.NeuerName()), "{kaputt");
        Assert.Equal("Runter", Controllerwunsch.Lesen(ordner.Pfad, []).Knopf(Tastenbelegung.Naeher));
        var e = new Einstellungen(ordner.Pfad);
        Assert.True(Controllerwunsch.Uebernehmen(e));
        Assert.Equal("Runter", Controllerbelegung.Lesen(e.Laden()).Knopf(Tastenbelegung.Naeher));
        Assert.False(Controllerwunsch.Offen(ordner.Pfad));
        Assert.Empty(Directory.GetFiles(ordner.Pfad, "controller_wunsch*"));
    }

    /// <summary>GU-45bf: die alte feste Datei controller_wunsch.json (und .uebernahme) wird noch uebernommen, ist aber aelter als neue.</summary>
    [Fact]
    public void Wunsch_AlteDateiControllerWunschJson_WirdNochUebernommen()
    {
        using var ordner = new TempOrdner();
        var e = new Einstellungen(ordner.Pfad);
        File.WriteAllText(Controllerwunsch.AlterPfad(ordner.Pfad), "{\"controller\":{\"knoepfe\":{\"naeher\":\"Back\"}}}");
        Assert.True(Controllerwunsch.Offen(ordner.Pfad));
        Assert.Equal("Back", Controllerwunsch.Lesen(ordner.Pfad, e.Laden()).Knopf(Tastenbelegung.Naeher));
        Assert.True(Controllerwunsch.Uebernehmen(e));
        Assert.Equal("Back", Controllerbelegung.Lesen(e.Laden()).Knopf(Tastenbelegung.Naeher));
        Assert.False(File.Exists(Controllerwunsch.AlterPfad(ordner.Pfad)));
        // alt in Uebernahme liegen geblieben (Absturz) und alt daneben: beide werden uebernommen und entfernt, die feste Datei gilt
        File.WriteAllText(Controllerwunsch.AlterPfad(ordner.Pfad) + Controllerwunsch.AlteUebernahmeEndung,
            "{\"controller\":{\"knoepfe\":{\"naeher\":\"Hoch\"}}}");
        File.WriteAllText(Controllerwunsch.AlterPfad(ordner.Pfad), "{\"controller\":{\"knoepfe\":{\"naeher\":\"Runter\"}}}");
        Assert.True(Controllerwunsch.Uebernehmen(e));
        Assert.Equal("Runter", Controllerbelegung.Lesen(e.Laden()).Knopf(Tastenbelegung.Naeher));
        Assert.Empty(Directory.GetFiles(ordner.Pfad, "controller_wunsch*"));
        // alt und neu zugleich: der neue Wunsch ist neuer
        File.WriteAllText(Controllerwunsch.AlterPfad(ordner.Pfad), "{\"controller\":{\"knoepfe\":{\"naeher\":\"Back\"}}}");
        var b = new Controllerbelegung();
        Assert.Equal(Tastenbelegung.Ergebnis.Ok, b.Setzen(Tastenbelegung.Naeher, "Links", out _));
        Assert.True(Controllerwunsch.Schreiben(ordner.Pfad, b));
        Assert.Equal("Links", Controllerwunsch.Lesen(ordner.Pfad, []).Knopf(Tastenbelegung.Naeher));
        Assert.True(Controllerwunsch.Uebernehmen(e));
        Assert.Equal("Links", Controllerbelegung.Lesen(e.Laden()).Knopf(Tastenbelegung.Naeher));
        Assert.False(Controllerwunsch.Offen(ordner.Pfad));
    }

    /// <summary>
    /// Zwei Schreiber zugleich: das Spiel belegt immer wieder neu (Wunsch), die App aendert dabei eigene Werte und uebernimmt Wuensche.
    /// Am Ende sind alle Werte der App da und die Belegung ist die zuletzt im Spiel gewaehlte (keine verlorene Aenderung).
    /// </summary>
    [Fact]
    public async Task ZweiSchreiber_KeineVerloreneAenderung()
    {
        using var ordner = new TempOrdner();
        var e = new Einstellungen(ordner.Pfad);
        // frei seit GU-45az (LT ist der eigene Standard von Naeher)
        var knoepfe = new[] { "LT", "Back", "Hoch", "Runter", "Links", "Rechts" };
        Controllerbelegung? letzte = null;
        var spiel = Task.Run(() =>
        {
            for (var i = 0; i < 300; i++)
            {
                var b = new Controllerbelegung();
                Assert.Equal(Tastenbelegung.Ergebnis.Ok, b.Setzen(Tastenbelegung.Naeher, knoepfe[i % knoepfe.Length], out _));
                // bei false die echte Ausnahme mit Fehlernummer (Windows: HResult), damit ein naechstes Rot belegt ist (GU-45bf)
                var ok = Controllerwunsch.Schreiben(ordner.Pfad, b, out var fehler);
                Assert.True(ok, "Schreiben " + i + ": " + (fehler is null ? "ohne Ausnahme"
                    : fehler.GetType().FullName + " HResult 0x" + fehler.HResult.ToString("X8", System.Globalization.CultureInfo.InvariantCulture)
                        + ": " + fehler.Message));
                letzte = b;
            }
        }, TestContext.Current.CancellationToken);
        var app = Task.Run(() =>
        {
            for (var i = 0; i < 300; i++)
            {
                var n = i;
                Assert.True(e.Aendern(w => w["app_" + n] = n));
                Assert.NotEqual(false, Controllerwunsch.Uebernehmen(e));
            }
        }, TestContext.Current.CancellationToken);
        await Task.WhenAll(spiel, app);
        Assert.True(Controllerwunsch.Uebernehmen(e) is null or true);
        var werte = e.Laden();
        for (var i = 0; i < 300; i++)
        {
            Assert.Equal(i, werte["app_" + i]?.GetValue<int>());
        }
        Assert.Equal(letzte!.Knopf(Tastenbelegung.Naeher), Controllerbelegung.Lesen(werte).Knopf(Tastenbelegung.Naeher));
        Assert.False(Controllerwunsch.Offen(ordner.Pfad));
        Assert.Empty(Directory.GetFiles(ordner.Pfad, "*.tmp"));
    }

    /// <summary>Das Godot-Spiel schreibt einstellungen.json nie selbst (sonst zwei Schreiber); es liest nur und legt den Wunsch ab.</summary>
    [Fact]
    public void GodotSpiel_SchreibtEinstellungenNie()
    {
        var quellen = Directory.GetFiles(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src"), "*.cs", SearchOption.AllDirectories);
        Assert.NotEmpty(quellen);
        foreach (var datei in quellen)
        {
            var text = File.ReadAllText(datei);
            foreach (var verboten in new[] { ".Aendern(", ".Setze(", "HilfsdateiSchreiben(", "HilfsdateiEinsetzen(", "Einstellungen.DateiName" })
            {
                Assert.False(text.Contains(verboten, StringComparison.Ordinal), Path.GetFileName(datei) + " enthaelt " + verboten);
            }
            Assert.DoesNotMatch(@"new Einstellungen\([^)]*\)\.Speichern", text);
        }
        Assert.Contains("Controllerwunsch.Schreiben", File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Haupt.Controller.cs")));
        // die App uebernimmt nach jeder Runde und beim Start
        Assert.Contains("ControllerUebernahme.Ausfuehren", File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Views", "MainView.Godot.cs")));
        Assert.Contains("ControllerUebernahme.Ausfuehren", File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "App.axaml.cs")));
    }

    // ---------- 2: Kanten und Wiederholung ----------

    [Fact]
    public void Kanten_EinDruckEinLoslassen_AbzugMeldetNurWechsel()
    {
        var k = new ControllerKanten();
        Assert.True(k.Setzen(Tastenbelegung.Handeln, true, 0));
        Assert.Null(k.Setzen(Tastenbelegung.Handeln, true, 0.1));
        Assert.False(k.Setzen(Tastenbelegung.Handeln, false, 0.2));
        Assert.Null(k.Setzen(Tastenbelegung.Handeln, false, 0.3));
        // Abzug: viele Bewegungen ueber der Schwelle = ein Druck
        Assert.True(k.Setzen(Tastenbelegung.Naeher, true, 1, stetig: true));
        Assert.Null(k.Setzen(Tastenbelegung.Naeher, true, 1.05, stetig: true));
        Assert.False(k.Setzen(Tastenbelegung.Naeher, false, 1.1, stetig: true));
    }

    [Fact]
    public void GehaltenSeit_ZeitDesDrucks_NachLoslassenUndAllesLosNichts()
    {
        // die Eingabe-Probe misst die Haltezeit ab der Ankunft des Drucks bei Godot (GU-86), nicht ab ihrem Plan
        var k = new ControllerKanten();
        Assert.Null(k.GehaltenSeit(Tastenbelegung.DrehLinks));
        k.Setzen(Tastenbelegung.DrehLinks, true, 2.5);
        Assert.Equal(2.5, k.GehaltenSeit(Tastenbelegung.DrehLinks));
        // ein wiederholter Druck ohne Loslassen aendert die Zeit nicht
        k.Setzen(Tastenbelegung.DrehLinks, true, 3);
        Assert.Equal(2.5, k.GehaltenSeit(Tastenbelegung.DrehLinks));
        k.Setzen(Tastenbelegung.DrehLinks, false, 3.5);
        Assert.Null(k.GehaltenSeit(Tastenbelegung.DrehLinks));
        k.Setzen(Tastenbelegung.DrehRechts, true, 4);
        k.AlleLos();
        Assert.Null(k.GehaltenSeit(Tastenbelegung.DrehRechts));
    }

    [Fact]
    public void Wiederholung_NurKameraKnoepfe_WieEineGehalteneTaste()
    {
        var k = new ControllerKanten();
        k.Setzen(Tastenbelegung.DrehLinks, true, 0);
        k.Setzen(Tastenbelegung.Handeln, true, 0);
        Assert.Empty(k.Takt(0.3));
        var mal = 0;
        for (var t = 0.4; t <= 1.4 + 1e-9; t += 1 / 60.0)
        {
            mal += k.Takt(t).Count(a => a == Tastenbelegung.DrehLinks);
        }
        // ab 0,4 s 25 je Sekunde, nie Handeln
        Assert.InRange(mal, 25, 26);
        // gleiches Tempo bei wenigen Bildern je Sekunde (nachgeholt, nicht gebremst)
        var langsam = new ControllerKanten();
        langsam.Setzen(Tastenbelegung.DrehLinks, true, 0);
        var zahl = 0;
        for (var t = 0.0; t <= 1.4 + 1e-9; t += 0.125)
        {
            zahl += langsam.Takt(t).Count;
        }
        Assert.InRange(zahl, 25, 26);
        Assert.DoesNotContain(Tastenbelegung.Handeln, k.Takt(5));
        k.Setzen(Tastenbelegung.DrehLinks, false, 5);
        Assert.Empty(k.Takt(6));
    }

    [Fact]
    public void AlleLos_NichtsHaengt_KnopfWiederMitNeuemDruck_AbzugErstNachLoslassen()
    {
        var k = new ControllerKanten();
        k.Setzen(Tastenbelegung.Handeln, true, 0);
        k.Setzen(Tastenbelegung.Naeher, true, 0, stetig: true);
        Assert.Equal(2, k.AlleLos().Count);
        Assert.Empty(k.Gehalten);
        Assert.Empty(k.Takt(10));
        // der gehaltene Abzug meldet weiter: wirkt erst nach Loslassen
        Assert.Null(k.Setzen(Tastenbelegung.Naeher, true, 11, stetig: true));
        Assert.Null(k.Setzen(Tastenbelegung.Naeher, false, 11.1, stetig: true));
        Assert.True(k.Setzen(Tastenbelegung.Naeher, true, 11.2, stetig: true));
        // ein Knopf meldet nur Wechsel: das verpasste Loslassen kommt als Loslassen ohne Wirkung, der naechste Druck gilt
        Assert.Null(k.Setzen(Tastenbelegung.Handeln, false, 12));
        Assert.True(k.Setzen(Tastenbelegung.Handeln, true, 12.1));
    }

    // ---------- 1: derselbe Weg wie Tasten und Bildschirm-Sticks ----------

    [Fact]
    public void Sticks_DieselbeRechnungWieBildschirmStick_DaumenHatVorrang()
    {
        using var ordner = new TempOrdner();
        var f = new KameraFuehrung(GodotP2KameraTests.SpielMitFigur(ordner.Pfad).Spiel!)
        { Breite = 800, Hoehe = 400, StickBereichVorgabe = new Sticks.Bereich(800, 400, 0, 0) };
        // Totzone wie der Bildschirm-Stick: kleiner Ausschlag geht nicht
        f.PadGehen = (0, -0.1);
        Assert.Equal((0.0, 0.0), f.StickGehen(0));
        f.PadGehen = (0, -1);
        var (vor, seit) = f.StickGehen(0);
        Assert.True(vor > 0.9 && Math.Abs(seit) < 1e-9, $"{vor} {seit}");
        Assert.Equal(Empfindlichkeit.Gehen(Steuerung.AusStick(0, -1, 1)), (vor, seit));
        // Daumen auf dem Bildschirm-Stick nach unten: er gilt, nicht der Controller
        f.FingerAuf(1, 100, 300);
        f.FingerBewegt(1, 100, 350);
        Assert.True(f.StickGehen(0).Vor < 0);
        f.FingerAb(1, 100, 350);
        // Kamera-Stick dreht wie der rechte Bildschirm-Stick
        f.PadGehen = (0, 0);
        var vorher = f.Aktuell.Drehung;
        f.PadUmsehen = (1, 0);
        f.Takt(0.5);
        Assert.NotEqual(vorher, f.Aktuell.Drehung);
        f.PadUmsehen = (0, 0);
        var danach = f.Aktuell.Drehung;
        f.Takt(0.5);
        Assert.Equal(danach, f.Aktuell.Drehung);
    }

    [Fact]
    public void Aufgabe_GleicherWegWieTaste()
    {
        using var ordner = new TempOrdner();
        var spiel = GodotP2KameraTests.SpielMitFigur(ordner.Pfad).Spiel!;
        var taste = new KameraFuehrung(spiel);
        var knopf = new KameraFuehrung(spiel);
        var d0 = taste.Aktuell.Drehung;
        Assert.True(taste.Taste(Tastenbelegung.Aktuell.Tasten(Tastenbelegung.DrehLinks)[0]));
        var d1 = taste.Aktuell.Drehung;
        taste.Aktuell.Drehung = d0;
        Assert.True(knopf.Aufgabe(Tastenbelegung.DrehLinks));
        Assert.Equal(d1, knopf.Aktuell.Drehung);
        Assert.False(knopf.Aufgabe(Tastenbelegung.Handeln));
        Assert.False(knopf.Aufgabe(null));
    }

    [Fact]
    public void Nummern_JederKnopfHatGodotNummerOderAchse_UiAktionenAusDerBelegung()
    {
        foreach (var (id, _) in Controllerbelegung.Knoepfe)
        {
            Assert.True(ControllerEingabe.GodotNummer(id) is not null ^ ControllerEingabe.AbzugAchse(id) is not null, id);
        }
        Assert.Equal(Controllerbelegung.Knoepfe.Count - 2, ControllerEingabe.GodotKnopf.Count);
        Assert.Equal(0, ControllerEingabe.GodotNummer("A"));
        Assert.Equal(9, ControllerEingabe.GodotNummer("LB"));
        Assert.Equal("LT", ControllerEingabe.AbzugVonAchse(ControllerEingabe.AchseAbzugLinks));
        // eine Godot-Aktion je Aufgabe mit genau ihrem Namen, dazu die acht Stick-Richtungen
        Assert.Equal(Controllerbelegung.Aufgaben.Count + 8, ControllerEingabe.AlleAktionen.Distinct().Count());
        Assert.All(Controllerbelegung.Aufgaben, a => Assert.Contains(a.Id, ControllerEingabe.AlleAktionen));
        Assert.Equal(["ui_accept", "ui_cancel", "ui_focus_next", "ui_focus_prev"], ControllerEingabe.UiAktionen.Select(u => u.Ui));
        Assert.All(ControllerEingabe.UiAktionen, u => Assert.Contains(Controllerbelegung.Aufgaben, a => a.Id == u.Aufgabe));
    }

    // ---------- 3: Tafel „Controller“ ----------

    private static Tafel TafelMitFigur(string ordner, List<Controllerbelegung> gespeichert)
    {
        var kern = GodotP2KameraTests.SpielMitFigur(ordner);
        var tafel = new Tafel(new TafelSitzung(kern, GodotP2KameraTests.Grundlage.Value, ordner) { PlatzGewaehlt = true }, () => { })
        {
            ControllerSpeichern = gespeichert.Add,
        };
        tafel.Gezeigt();
        tafel.UebersichtOeffnen();
        return tafel;
    }

    private static Button Knopf(IReadOnlyList<Control> teile, string text, int stelle = 0) =>
        teile.SelectMany(Baum.Alle).OfType<Button>().Where(b => b.Text == text).ElementAt(stelle);

    [Fact]
    public void Tafel_UeberDieUebersicht_Belegen_Doppelt_Ohne_Zuruecksetzen_Sticks()
    {
        using var ordner = new TempOrdner();
        Controllerbelegung.Aktuell = new Controllerbelegung();
        var gespeichert = new List<Controllerbelegung>();
        var t = TafelMitFigur(ordner.Pfad, gespeichert);
        Knopf(t.Teile, "Controller belegen").Klick!();
        Assert.True(t.ControllerOffen);
        Assert.Equal(Tafel.ControllerKrumen, t.KrumenText);
        var texte = t.Teile.SelectMany(Baum.Texte).ToList();
        Assert.Contains(Tafel.ControllerHinweisText, texte);
        Assert.Contains("A (unten)", texte);
        // ohne Warten nimmt die Seite keinen Knopf
        Assert.False(t.ControllerKnopfGedrueckt("Hoch"));
        // Belegen: Zeile 0 = Gehen und Kamera, dann die Aufgaben in der Reihenfolge der Belegung
        var naeher = Controllerbelegung.Aufgaben.ToList().FindIndex(a => a.Id == Tastenbelegung.Naeher);
        Knopf(t.Teile, "Belegen", naeher + 1).Klick!();
        Assert.Equal(Tastenbelegung.Naeher, t.ControllerWartet);
        Assert.Contains(Tafel.ControllerWartetText, t.Teile.SelectMany(Baum.Texte));
        Assert.True(t.ControllerKnopfGedrueckt("Hoch"));
        Assert.Null(t.ControllerWartet);
        Assert.Equal("Hoch", Controllerbelegung.Aktuell.Knopf(Tastenbelegung.Naeher));
        Assert.Single(gespeichert);
        // doppelt: abgelehnt mit Meldung, nichts gespeichert
        var springen = Controllerbelegung.Aufgaben.ToList().FindIndex(a => a.Id == Tastenbelegung.Springen);
        Knopf(t.Teile, "Belegen", springen + 1).Klick!();
        Assert.True(t.ControllerKnopfGedrueckt("A"));
        Assert.Equal(Controllerbelegung.DoppeltText("A", Tastenbelegung.Handeln), Kurzhinweis.Letzter?.Text);
        Assert.Equal("X", Controllerbelegung.Aktuell.Knopf(Tastenbelegung.Springen));
        Assert.Single(gespeichert);
        // Ohne
        Knopf(t.Teile, "Ohne", 0).Klick!();
        Assert.Equal(2, gespeichert.Count);
        // Sticks tauschen durch Bewegen des rechten Sticks
        Knopf(t.Teile, "Belegen", 0).Klick!();
        Assert.False(t.ControllerKnopfGedrueckt("A"));
        Assert.True(t.ControllerStickBewegt(Controllerbelegung.StickRechts));
        Assert.Equal(Controllerbelegung.StickRechts, Controllerbelegung.Aktuell.StickGehen);
        Assert.Contains("Gehen: rechter Stick · Kamera: linker Stick", t.Teile.SelectMany(Baum.Texte));
        // Warten endet nach der Frist ohne Aenderung
        t.ControllerTakt(100);
        Knopf(t.Teile, "Belegen", 1).Klick!();
        t.ControllerTakt(100 + Tafel.ControllerWartenSekunden + 0.1);
        Assert.Null(t.ControllerWartet);
        // Zuruecksetzen = uebliche Belegung
        Assert.False(Controllerbelegung.Aktuell.IstStandard);
        Knopf(t.Teile, "Zurücksetzen").Klick!();
        Assert.True(Controllerbelegung.Aktuell.IstStandard);
        Assert.True(gespeichert[^1].IstStandard);
        Assert.Equal(4, gespeichert.Count);
    }

    [Fact]
    public void AppText_NenntJedeBelegteAufgabe()
    {
        var b = new Controllerbelegung();
        var zeilen = b.Zeilen().ToList();
        Assert.Equal("Gehen: linker Stick · Kamera: rechter Stick", zeilen[0]);
        Assert.Contains("Handeln: A (unten)".Replace("Handeln", Tastenbelegung.Text(Tastenbelegung.Handeln)), zeilen);
        // GU-45az: die vier ab Werk vorbelegten Knoepfe stehen auch im Text der App
        Assert.Contains(Tastenbelegung.Text(Tastenbelegung.Naeher) + ": Abzug links", zeilen);
        Assert.Contains(Tastenbelegung.Text(Tastenbelegung.Weiter) + ": Abzug rechts", zeilen);
        Assert.Contains(Tastenbelegung.Text(Tastenbelegung.Ducken) + ": linker Stick gedrückt", zeilen);
        Assert.Contains(Tastenbelegung.Text(Tastenbelegung.IchSicht) + ": rechter Stick gedrückt", zeilen);
        Assert.Equal(12, zeilen.Count);
        b.Setzen(Tastenbelegung.Handeln, Controllerbelegung.OhneKnopf, out _);
        Assert.Equal(11, b.Zeilen().Count());
        Assert.Equal(b.Zeilen(), Controllerbelegung.Lesen(new JsonObject { [Controllerbelegung.Schluessel] = b.AlsJson() }).Zeilen());
    }
}
