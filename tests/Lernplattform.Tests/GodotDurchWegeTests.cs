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

    /// <summary>
    /// A 1.67.8 (Weisung GU-45bo Punkt 2, Meldung GU-95 B3): GPU-Uhr unter OpenGL ES nur am Handy (oder per Schalter zur Gegenprobe am PC),
    /// nur fuer die Messung (DurchWege), nie wartend: Ergebnis nur, wenn der Treiber es schon meldet; "disjoint" verwirft.
    /// </summary>
    [Fact]
    public void GpuUhr_NurAndroidOderSchalter_NurMessung_NieWarten()
    {
        var h = Quelle("Haupt.GpuUhr.cs");
        Assert.Contains("Arg(\"--ohne-gpu-uhr\") || !(OperatingSystem.IsAndroid() || Arg(\"--gpu-uhr-gl\"))", h, StringComparison.Ordinal);
        Assert.Contains("DurchWegTakt(abstand, GpuFuerMessung(gpu), cpu, aufrufe);", Quelle("Haupt.cs"), StringComparison.Ordinal);
        // die Uhr fliesst nirgends sonst ein (Anpassung, Belastung, Grafikweg behalten Godots Zahl)
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(Quelle("Haupt.cs"), "GpuFuerMessung\\("));
        var u = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.GodotEngine", "GpuUhrGl.cs")).Replace("\r", "", StringComparison.Ordinal);
        Assert.Contains("_verfuegbar!(_ids[i], GlQueryResultAvailable, out var da);\n            if (da == 0)\n            {\n                break;", u, StringComparison.Ordinal);
        Assert.Contains("if (disjoint)\n            {\n                Verworfen++;", u, StringComparison.Ordinal);
        Assert.DoesNotContain("Thread.Sleep", u, StringComparison.Ordinal);
    }

    [Fact]
    public void Wege_ErsterIstDerWegOhneMessung_LetzterGuckloch()
    {
        Assert.Equal(new DurchWege.Weg("Gitter, Vorpass an, Haus zuerst", true, true), DurchWege.MitVorpass[0]);
        Assert.Equal(5, DurchWege.MitVorpass.Length);
        Assert.Equal(5, DurchWege.MitVorpass.Distinct().Count());
        Assert.Equal(new DurchWege.Weg("Gitter, Haus zuerst", false, true), DurchWege.OhneVorpass[0]);
        Assert.Equal(3, DurchWege.OhneVorpass.Length);
        Assert.All(DurchWege.OhneVorpass, w => Assert.False(w.Vorpass));
        // GU-45f: Guckloch ohne Vorpass-Zeile, Haus zuerst, immer der letzte Weg; alle anderen sind Gitter
        foreach (var liste in new[] { DurchWege.MitVorpass, DurchWege.OhneVorpass })
        {
            Assert.Equal(new DurchWege.Weg("Guckloch", false, true, true), liste[^1]);
            Assert.All(liste[..^1], w => Assert.False(w.Loch));
        }
        Assert.Equal(5, new DurchWege(true, null).Wege.Count);
        Assert.Equal(3, new DurchWege(false, null).Wege.Count);
    }

    /// <summary>GU-45h Punkt 1: Weg fest waehrend eines Abschnitts, der naechste erst nach Ende und neuem Beginn, reihum (Weg 4 und
    /// Guckloch kommen sicher vor).</summary>
    [Fact]
    public void Wechsel_JeDurchsichtAbschnitt_NieMittendrin_Reihum()
    {
        var w = new DurchWege(true, null);
        for (var i = 0; i < 1000; i++)
        {
            Assert.False(w.Bild(20, false));
        }
        Assert.Equal(0, w.Aktuell);
        for (var abschnitt = 0; abschnitt < 6; abschnitt++)
        {
            var weg = w.Aktuell;
            Assert.True(w.Bild(20, true)); // Beginn: Anzeige neu
            for (var i = 0; i < 3000; i++)
            {
                Assert.False(w.Bild(20, true)); // 60 s mit Durchsicht: kein Wechsel
                Assert.Equal(weg, w.Aktuell);
            }
            Assert.True(w.Bild(20, false)); // Ende: naechster Weg
            Assert.Equal((weg + 1) % 5, w.Aktuell);
            for (var i = 0; i < 300; i++)
            {
                w.Bild(20, false);
            }
        }
        Assert.Equal(6, w.Wechsel);
        Assert.Equal([2, 1, 1, 1, 1], Enumerable.Range(0, 5).Select(w.Abschnitte));
    }

    [Fact]
    public void FesterWeg_WechseltNie_UndSchalterIstEinsBasiert()
    {
        var w = new DurchWege(true, 2);
        for (var i = 0; i < 50; i++)
        {
            w.Bild(20, i % 10 < 5);
        }
        Assert.Equal(2, w.Aktuell);
        Assert.Equal(0, w.Wechsel);
        Assert.False(w.Wechselnd);
        Assert.Equal(2, DurchWege.FesterWeg(["--austausch", "x", "--durch-weg", "3"]));
        Assert.Null(DurchWege.FesterWeg(["--austausch", "x"]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DurchWege(false, 3));
    }

    /// <summary>GU-45h Punkt 3: Beginn (erste 2 s, Einbruch), Dauer, Ende (erste 3 s danach) und Erholungszeit je Weg; GU-45e:
    /// Bildanteil-Klassen und Mittel/Streuung von Abstand, GPU und CPU.</summary>
    [Fact]
    public void Zeilen_BeginnDauerEndeErholung_KlassenUndStreuung()
    {
        var w = new DurchWege(false, null);
        Assert.Empty(w.Zeilen());
        for (var i = 0; i < 100; i++)
        {
            w.Bild(10, false, 4, 2);
        }
        // Abschnitt Weg 1: 2 s Beginn je 50 ms (40 Bilder), dann 100 Bilder je 40 ms mit Bildanteil 0.5
        for (var i = 0; i < 40; i++)
        {
            w.Bild(50, true, 30, 3, 0.5);
        }
        for (var i = 0; i < 100; i++)
        {
            w.Bild(i % 2 == 0 ? 30 : 50, true, 20, 3, 0.5);
        }
        // Ende: 20 Bilder je 40 ms (langsam), dann normal 10 ms: erholt nach 20 x 40 + 5 x 10 = 850 ms
        for (var i = 0; i < 20; i++)
        {
            w.Bild(40, false, 10, 2);
        }
        for (var i = 0; i < 400; i++)
        {
            w.Bild(10, false, 4, 2);
        }
        Assert.Equal(1, w.Aktuell);
        Assert.Equal(1, w.Abschnitte(0));
        Assert.Equal(100, w.Bilder(0));
        Assert.Equal(100, w.Bilder(0, DurchWege.Klasse(0.5)));
        Assert.Equal((1, 850), w.Erholung(0));
        var z = w.Zeilen();
        Assert.StartsWith("Durchsicht-Wege (Messung, naechster Weg je Durchsicht-Abschnitt, 1 Wechsel, jetzt Weg 2;", z[0], StringComparison.Ordinal);
        Assert.Equal("  Weg 1 (Gitter, Haus zuerst): 1 Abschnitte, Dauer 100 Bilder in 4.0 s, 25.0 B/s, Mitte 30.0 ms, 95 % 50.0 ms, Abstand Mittel 40.0 ms (Streuung 10.0), GPU Mittel 20.00 ms (Streuung 0.00), CPU Mittel 3.00 ms (Streuung 0.00), Aufrufe Mittel 0.0 (Streuung 0.0), neue Shader-Uebersetzungen 0", z[1]);
        // A 1.67.8 (GU-45bo, Meldung GU-95 B1): vorher = letzte 3 s ohne Durchsicht am gleichen Ort (alle 100 Bilder je 10 ms davor, zusammen 1 s)
        Assert.Equal("    Vorher (gleicher Ort, letzte 3 s ohne Durchsicht): 100 Bilder, Abstand Mittel 10.0 ms (Streuung 0.0), GPU Mittel 4.00 ms (Streuung 0.00), CPU Mittel 2.00 ms (Streuung 0.00), Aufrufe Mittel 0.0 (Streuung 0.0)", z[2]);
        Assert.Equal("    Beginn (Einbruch): 40 Bilder, Abstand Mittel 50.0 ms (Streuung 0.0), GPU Mittel 30.00 ms (Streuung 0.00), CPU Mittel 3.00 ms (Streuung 0.00), Aufrufe Mittel 0.0 (Streuung 0.0)", z[3]);
        // Ende = erste 3 s danach: 20 x 40 ms + 220 x 10 ms (die normalen Bilder zaehlen noch zum Ende, nicht zu "ohne")
        Assert.Equal("    Ende (Erholung): 240 Bilder, Abstand Mittel 12.5 ms (Streuung 8.3), GPU Mittel 4.50 ms (Streuung 1.66), CPU Mittel 2.00 ms (Streuung 0.00), Aufrufe Mittel 0.0 (Streuung 0.0)", z[4]);
        Assert.Equal("    Erholung bis normal: 1 mal, Mittel 0.85 s, hoechstens 0.85 s, nicht erholt in 15 s: 0 mal", z[5]);
        Assert.Equal("    Bildanteil 35-60 %: 100 Bilder, Abstand Mittel 40.0 ms (Streuung 10.0), GPU Mittel 20.00 ms (Streuung 0.00), CPU Mittel 3.00 ms (Streuung 0.00), Aufrufe Mittel 0.0 (Streuung 0.0)", z[6]);
        Assert.Equal("  Weg 2 (Gitter, Haus normal): 0 Abschnitte, Dauer noch kein Bild, neue Shader-Uebersetzungen 0", z[7]);
        Assert.StartsWith("  ohne Durchsicht (Vergleich): ", z[^1], StringComparison.Ordinal);
    }

    /// <summary>
    /// Patch 2a (Weisung GU-45aw "Fuer 2a besonders"): je Weg und ohne Durchsicht auch die Aufrufe je Bild (Mittel, Streuung) und die
    /// neuen Shader-Uebersetzungen; der Zuwachs des Godot-Zaehlers gehoert zu dem, was vor dem Wechsel lief.
    /// </summary>
    [Fact]
    public void Zeilen_AufrufeUndUebersetzungen_JeWegUndOhne()
    {
        var w = new DurchWege(false, null);
        for (var i = 0; i < 50; i++)
        {
            w.Bild(10, false, 1, 1, 0, 30);
        }
        Assert.True(w.Bild(20, true, 2, 2, 0.5, 60)); // Durchsicht an: was bis hier lief, war "ohne"
        w.Uebersetzungen(100);
        for (var i = 0; i < 200; i++)
        {
            w.Bild(i % 2 == 0 ? 20 : 40, true, 2, 2, 0.5, i % 2 == 0 ? 50 : 70);
        }
        Assert.True(w.Bild(10, false, 1, 1, 0, 30)); // aus: Zuwachs 7 gehoert zu Weg 1
        w.Uebersetzungen(107);
        for (var i = 0; i < 400; i++)
        {
            w.Bild(10, false, 1, 1, 0, 30);
        }
        Assert.True(w.Bild(20, true, 2, 2, 0.5, 60)); // wieder an (Weg 2): Zuwachs 2 gehoert zu "ohne"
        w.Uebersetzungen(109);
        Assert.Equal(7, w.UebersetzungenWeg(0));
        Assert.Equal(0, w.UebersetzungenWeg(1));
        Assert.Equal(2, w.UebersetzungenOhne);
        var z = w.Zeilen();
        Assert.Contains(z, l => l.StartsWith("  Weg 1 (", StringComparison.Ordinal) && l.Contains(", Aufrufe Mittel 60.0 (Streuung 10.0), neue Shader-Uebersetzungen 7", StringComparison.Ordinal));
        Assert.EndsWith(", Aufrufe Mittel 30.0 (Streuung 0.0), neue Shader-Uebersetzungen 2", z[^1], StringComparison.Ordinal);
    }

    /// <summary>GU-45h Punkt 2: Anzeige fuer Nico ohne Kuerzel, AN mit dem messenden Weg, AUS mit dem naechsten.</summary>
    [Fact]
    public void Anzeige_AnUndAus_MitWegUndBildrate()
    {
        var w = new DurchWege(true, null);
        Assert.Equal("Messung Durchsicht AUS - beim nächsten Hinsehen Weg 1 von 5: Gitter, Vorpass an, Haus zuerst - 55 Bilder pro Sekunde", w.Anzeige(55));
        w.Bild(20, true);
        Assert.Equal("Messung Durchsicht AN - Weg 1 von 5: Gitter, Vorpass an, Haus zuerst - 24 Bilder pro Sekunde", w.Anzeige(24.4));
        w.Bild(20, false);
        Assert.Contains("AUS - beim nächsten Hinsehen Weg 2 von 5", w.Anzeige(50), StringComparison.Ordinal);
    }

    /// <summary>GU-45h Punkt 2 (Nico: "Diese Anzeige kommt natuerlich beim naechsten Patch wieder raus", Sammelliste 615): ab A 1.68.0
    /// rot, solange die Anzeige im Spiel steckt.</summary>
    [Fact]
    public void Anzeige_NurInA167()
    {
        var props = File.ReadAllText(Path.Combine(Pfade.Wurzel, "Directory.Build.props"));
        var v = System.Text.RegularExpressions.Regex.Match(props, @"<Version>(\d+)\.(\d+)\.(\d+)</Version>");
        Assert.True(v.Success);
        var ab168 = int.Parse(v.Groups[1].Value) > 1 || int.Parse(v.Groups[2].Value) >= 68;
        var da = File.Exists(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Haupt.DurchAnzeige.cs"))
            || Quelle("Haupt.Durchsicht.cs").Contains("DurchAnzeigeTakt(", StringComparison.Ordinal);
        Assert.False(ab168 && da, "Anzeige der Durchsicht-Messung (GU-45h) muss ab A 1.68.0 raus: Haupt.DurchAnzeige.cs und Aufruf entfernen");
    }

    /// <summary>GU-45f: Guckloch-Programm ersetzt das Gitter durch den Kreis, ohne Vorpass-Zeile; Rechnung wie im Programm.</summary>
    [Fact]
    public void Guckloch_Programm_UndRechnung()
    {
        const string Code = "shader_type spatial;\nrender_mode depth_draw_opaque;\nconst float uDurch = 1.0;\nvoid fragment() {\n    ALBEDO = vec3(1.0);\n}\n";
        var loch = Lernplattform.GodotEngine.DurchRaster.MitLoch(Code);
        Assert.Contains(Lernplattform.GodotEngine.DurchRaster.LochUniforms + "void fragment() {\n" + Lernplattform.GodotEngine.DurchRaster.LochBlock, loch, StringComparison.Ordinal);
        Assert.DoesNotContain(Lernplattform.GodotEngine.DurchRaster.Block, loch, StringComparison.Ordinal);
        Assert.DoesNotContain(Lernplattform.GodotEngine.DurchRaster.Vorpass, loch, StringComparison.Ordinal);
        Assert.Equal(0.22f, Lernplattform.GodotEngine.DurchRaster.LochRadius);
        // innen Gitter, aeusseres Viertel weich nur jedes vierte Feld, aussen nichts
        Assert.True(Lernplattform.GodotEngine.DurchRaster.LochWeg(0, 0, 0.5, true));
        Assert.False(Lernplattform.GodotEngine.DurchRaster.LochWeg(4, 0, 0.5, true));
        Assert.False(Lernplattform.GodotEngine.DurchRaster.LochWeg(4, 4, 0.9, true));
        Assert.True(Lernplattform.GodotEngine.DurchRaster.LochWeg(4, 4, 0.9, false));
        Assert.False(Lernplattform.GodotEngine.DurchRaster.LochWeg(0, 0, 1.0, false));
        var d = Quelle("Haupt.Durchsicht.cs");
        Assert.Contains("code = DurchRaster.MitLoch(code);", d, StringComparison.Ordinal);
        Assert.Contains("DurchVariante(s, weg.Vorpass)", d, StringComparison.Ordinal);
        // Lauf 1705: kein eigenes Programm fuer das Guckloch (sonst mehr vorzuwaermen, kalter Start nicht vor dem ersten Gehen fertig);
        // ohne Guckloch ist der Kreis so gross, dass jeder Bildpunkt das volle Raster bekommt (gleiche Felder wie Block)
        Assert.DoesNotContain("d3.Shader", Quelle("Haupt.Nachwaermen.cs"), StringComparison.Ordinal);
        Assert.DoesNotContain("bool Loch), Shader>", d, StringComparison.Ordinal);
        Assert.Contains("uniform float uLochR = 1000.0;", Lernplattform.GodotEngine.DurchRaster.LochUniforms, StringComparison.Ordinal);
        Assert.Equal(1000f, Lernplattform.GodotEngine.DurchRaster.LochAus);
        Assert.Contains("d.SetShaderParameter(NameLochR, DurchRaster.LochAus);", d, StringComparison.Ordinal);
        for (var x = 0; x < 16; x++)
        {
            for (var y = 0; y < 16; y++)
            {
                // Block: mod(floor(x/4)+floor(y/4), 2) < 0.5 -> weg; Guckloch aus: lochD = Abstand/1000 Bildhoehen, immer innen
                var block = ((x / 4) + (y / 4)) % 2 == 0;
                Assert.Equal(block, Lernplattform.GodotEngine.DurchRaster.LochWeg(x, y, 1.5 / Lernplattform.GodotEngine.DurchRaster.LochAus, true));
            }
        }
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
        Assert.Contains("var wechsel = w.Bild(abstandMs, DurchsichtZahl > 0, gpuMs, cpuMs, DurchsichtZahl > 0 ? DurchBildAnteil() : 0, aufrufe);", d, StringComparison.Ordinal);
        Assert.Contains("DurchWegTakt(abstand, GpuFuerMessung(gpu), cpu, aufrufe);", Quelle("Haupt.cs"), StringComparison.Ordinal);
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
        Assert.Contains("for w in 1 2 3 4 5; do", s, StringComparison.Ordinal);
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
