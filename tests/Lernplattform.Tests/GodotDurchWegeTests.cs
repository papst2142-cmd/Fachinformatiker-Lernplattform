using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.66.1 (Weisung GU-29, Nico 19.12.2026 "Erst Messung in A 1.66.1": ein Lenovo-Test soll alles liefern). Abnahmesaetze:
/// <list type="number">
/// <item>Punkt 1: im echten Spiel wechselt die Durchsicht alle 10 s mit Durchsicht zwischen bildgleichen Wegen (Vorpass an/aus, Rang
/// vorn/normal); der Bericht hat je Weg eine eigene Zeile mit Bildern, B/s, Mitte und 95 %, dazu ohne Durchsicht als Vergleich. Ohne
/// Durchsicht wirkt nichts; Start-Test und Bilderprobe bleiben auf Weg 1.</item>
/// <item>Punkt 2: die ersten 30 s ab dem ersten Stadtbild steht jedes Bild ab 300 ms zerlegt im Bericht.</item>
/// <item>Punkt 3/Nachtrag: Grenzen der Durchsicht-Pruefung fest +100 ms und 1,25 x (80 %), auch fuer jeden Wegwechsel.</item>
/// </list>
/// Bildgleichheit und Zeiten am Geraet belegen die Bilderprobe (<c>bilderprobe.sh durchwege</c>) und der Start-Test.
/// </summary>
public sealed class GodotDurchWegeTests
{
    private static string Quelle(string datei) =>
        File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", datei)).Replace("\r", "", StringComparison.Ordinal);

    [Fact]
    public void Wege_ErsterIstDerWegOhneMessung()
    {
        Assert.Equal(new DurchWege.Weg("Vorpass an, Rang vorn", true, true), DurchWege.MitVorpass[0]);
        Assert.Equal(4, DurchWege.MitVorpass.Length);
        Assert.Equal(4, DurchWege.MitVorpass.Distinct().Count());
        Assert.Equal(new DurchWege.Weg("Rang vorn", false, true), DurchWege.OhneVorpass[0]);
        Assert.Equal(2, DurchWege.OhneVorpass.Length);
        Assert.All(DurchWege.OhneVorpass, w => Assert.False(w.Vorpass));
        Assert.Equal(4, new DurchWege(true, null).Wege.Count);
        Assert.Equal(2, new DurchWege(false, null).Wege.Count);
    }

    [Fact]
    public void Wechsel_Alle10sMitDurchsicht_ImKreis_OhneDurchsichtKeinWechsel()
    {
        var w = new DurchWege(true, null);
        Assert.Equal(0, w.Aktuell);
        // ohne Durchsicht zaehlt keine Zeit fuer den Wechsel
        for (var i = 0; i < 1000; i++)
        {
            Assert.False(w.Bild(20, false));
        }
        Assert.Equal(0, w.Aktuell);
        var wechsel = new List<int>();
        for (var i = 0; i < 2000; i++)
        {
            if (w.Bild(20, true))
            {
                wechsel.Add(i);
            }
        }
        // 20 ms je Bild: nach 500 Bildern (10 s) der naechste Weg, viermal im Kreis
        Assert.Equal([499, 999, 1499, 1999], wechsel);
        Assert.Equal(0, w.Aktuell);
        Assert.Equal(4, w.Wechsel);
    }

    [Fact]
    public void FesterWeg_WechseltNie_UndSchalterIstEinsBasiert()
    {
        var w = new DurchWege(true, 2);
        for (var i = 0; i < 5000; i++)
        {
            Assert.False(w.Bild(20, true));
        }
        Assert.Equal(2, w.Aktuell);
        Assert.Equal(2, DurchWege.FesterWeg(["--austausch", "x", "--durch-weg", "3"]));
        Assert.Null(DurchWege.FesterWeg(["--austausch", "x"]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DurchWege(false, 2));
    }

    [Fact]
    public void Zeilen_JeWegEigeneZeile_ErstesBildNachWechselZaehltNicht()
    {
        var w = new DurchWege(false, null);
        Assert.Empty(w.Zeilen());
        for (var i = 0; i < 100; i++)
        {
            w.Bild(10, false);
        }
        // erstes Bild mit Durchsicht (Umschalten) zaehlt nicht, dann 499 Bilder je 20 ms bis zum Wechsel
        w.Bild(20, true);
        for (var i = 0; i < 499; i++)
        {
            w.Bild(20, true);
        }
        Assert.Equal(1, w.Aktuell);
        // erstes Bild nach dem Wechsel zaehlt nicht
        w.Bild(400, true);
        for (var i = 0; i < 100; i++)
        {
            w.Bild(40, true);
        }
        var z = w.Zeilen();
        Assert.Equal(4, z.Count);
        Assert.Equal("Durchsicht-Wege (Messung, gleiches Bild, Wechsel alle 10 s mit Durchsicht, 1 Wechsel, jetzt Weg 2):", z[0]);
        Assert.Equal("  Weg 1 (Rang vorn): 499 Bilder in 10.0 s, 50.0 B/s, Mitte 20.0 ms, 95 % 20.0 ms", z[1]);
        Assert.Equal("  Weg 2 (Rang normal): 100 Bilder in 4.0 s, 25.0 B/s, Mitte 40.0 ms, 95 % 40.0 ms", z[2]);
        Assert.Equal("  ohne Durchsicht (Vergleich): 100 Bilder in 1.0 s, 100.0 B/s, Mitte 10.0 ms, 95 % 10.0 ms", z[3]);
    }

    [Fact]
    public void Bericht_SchreibtWegeUndZeitbuch_AlsEigeneZeilen()
    {
        var b = new GodotBildLog();
        b.Aufnehmen(0.1, 16, 1, 1, -1, 0, 0, 0, 0, 16.7);
        b.DurchWegeZeilen = ["Durchsicht-Wege (Messung): x", "  Weg 1 (Rang vorn): y"];
        b.ZeitbuchZeilen = ["Zeitbuch Start (erste 30 s): z"];
        var t = b.Text();
        Assert.Contains("\nDurchsicht-Wege (Messung): x\n  Weg 1 (Rang vorn): y\nZeitbuch Start (erste 30 s): z\n", t, StringComparison.Ordinal);
    }

    [Fact]
    public void ZeitbuchStart_Erste30s_NurBilderAb300ms_DannFertig()
    {
        var zs = new ZeitbuchStart();
        Assert.Empty(zs.Zeilen());
        var teile = new Dictionary<string, double> { ["Logik"] = 900, ["Logik/Haken"] = 850, ["Logik/Kamera"] = 0.5 };
        Assert.True(zs.Bild(9.0, 1.0, new Zeitbuch.Bild(299, teile, 0)));
        Assert.True(zs.Bild(15.5, 7.5, new Zeitbuch.Bild(1157, teile, 3)));
        Assert.True(zs.Bild(38.0, 30.0, new Zeitbuch.Bild(500, new Dictionary<string, double>(), 0)));
        Assert.False(zs.Bild(38.1, 30.1, new Zeitbuch.Bild(900, teile, 0)));
        Assert.True(zs.Fertig);
        var z = zs.Zeilen();
        Assert.Equal(3, z.Count);
        Assert.StartsWith("Zeitbuch Start (erste 30 s ab erstem Stadtbild, 3 Bilder, 2 ab 300 ms;", z[0], StringComparison.Ordinal);
        Assert.Equal("  7.50 s nach erstem Stadtbild (15.50 s ab Prozessstart): 1157 ms: Logik 900; Logik/Haken 850; Rest Godot 257 (Shader neu 3)", z[1]);
        Assert.Equal("  30.00 s nach erstem Stadtbild (38.00 s ab Prozessstart): 500 ms: Rest Godot 500", z[2]);
    }

    [Fact]
    public void Spiel_WegWirktNurAufDieDurchsichtVariante_StartTestUndBilderprobeFest()
    {
        var d = Quelle("Haupt.Durchsicht.cs");
        Assert.Contains("var fest = DurchWege.FesterWeg(AlleArgs()) ?? (StartmessungDatei() is not null || BilderprobeAn ? 0 : null);", d, StringComparison.Ordinal);
        Assert.Contains("var rang = weg.RangVorn ? DurchRaster.Rang : 0;", d, StringComparison.Ordinal);
        Assert.Contains("foreach (var (quelle, d) in _durchJeQuelle)", d, StringComparison.Ordinal);
        Assert.Contains("DurchVariante(s, weg.Vorpass)", d, StringComparison.Ordinal);
        Assert.Contains("var vorpass = wegVorpass && VorpassFuerDurchsicht();", d, StringComparison.Ordinal);
        Assert.Contains("if (w.Bild(abstandMs, DurchsichtZahl > 0))", d, StringComparison.Ordinal);
        Assert.Contains("DurchWegTakt(abstand);", Quelle("Haupt.cs"), StringComparison.Ordinal);
        // Programme ohne Vorpass-Zeile vorab (sonst stockt der Wechsel), mit Gegenprobe
        var n = Quelle("Haupt.Nachwaermen.cs");
        Assert.Contains("d2.Shader = DurchVariante(qs, false);", n, StringComparison.Ordinal);
        Assert.Contains("!Arg(\"--ohne-nachwaermen-wege\")", n, StringComparison.Ordinal);
        Assert.Contains("_nachwaermListe.Add((d2, NachwaermArt.Netz, NachwaermSkala));", n, StringComparison.Ordinal);
    }

    [Fact]
    public void StartTest_JederWegwechsel_GrenzeWieErstesBild_MitGegenprobe()
    {
        var p = Quelle("Haupt.DurchsichtProbe.cs");
        Assert.Contains("var grenze = (_dpMitte0 + DpErstesZuschlagMs) * faktor;", p, StringComparison.Ordinal);
        Assert.Contains("Grenze: Durchsicht Wegwechsel Weg", p, StringComparison.Ordinal);
        Assert.Contains("w.Setzen(0);", p, StringComparison.Ordinal);
        var s = File.ReadAllText(Path.Combine(Pfade.Wurzel, "werkzeuge", "godot", "startmessung.sh"));
        Assert.Contains("mali durchsicht_wege_gegenprobe --ohne-nachwaermen-wege\n", s, StringComparison.Ordinal);
        Assert.Contains("grep -q \"Grenze: Durchsicht Wegwechsel Weg 3\" \"$aus/durchsicht_wege_gegenprobe.txt\"", s, StringComparison.Ordinal);
        Assert.Contains("\"Grenze: Durchsicht Mitte mit\" \"Grenze: Durchsicht Wegwechsel\"; do", s, StringComparison.Ordinal);
        Assert.Contains("for w in 1 2 3 4; do", s, StringComparison.Ordinal);
        Assert.Contains("FEHLER: Bericht der Runde messung ohne Zeitbuch Start", s, StringComparison.Ordinal);
    }

    [Fact]
    public void Zeitbuch_ImSpiel_NurAusDerApp_Erste30s()
    {
        var m = Quelle("Haupt.StartMessung.cs");
        Assert.Contains("if (StartmessungDatei() is null && (!AusApp || _zeitbuchStart.Fertig))", m, StringComparison.Ordinal);
        Assert.Contains("_zeitbuchStart.Bild(ticks / 1000.0, (ticks - _ersteBildMs) / 1000.0, b)", m, StringComparison.Ordinal);
        Assert.Equal(30, ZeitbuchStart.DauerS);
        Assert.Equal(300, ZeitbuchStart.AbMs);
        Assert.Contains("_bildLog.ZeitbuchZeilen = _zeitbuchStart.Zeilen();", Quelle("Haupt.Bericht.cs"), StringComparison.Ordinal);
    }
}
