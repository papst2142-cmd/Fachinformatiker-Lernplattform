namespace Lernplattform.Tests;

/// <summary>
/// A 1.66.3 (Weisung GU-41 Punkt 1, Nicos Lenovo-Test 21.12.2026 09:22-09:27 MEZ): nach dem Update auf A 1.66.2 endete der erste
/// Spielstart waehrend der OpenGL-Messung ohne Meldung und ohne Zeile im Start-Log. Beleg-Werkzeug: der Problembericht nennt auf
/// Android die letzten Prozess-Enden der App (Grund, Zeit, Speicher). Nico 21.12.2026 09:57 MEZ: kein Flicken (keine
/// Wiederholung der Messung), die Ursache wird an der Wurzel behoben.
/// </summary>
public sealed class GodotProzessEndeTests
{
    /// <summary>GU-41 Punkt 1 (Beleg-Werkzeug): Zeile je Prozessende im Bericht nennt Prozess, Grund in Worten und Speicher.</summary>
    [Fact]
    public void ProzessEndeZeile_NenntProzessGrundUndSpeicher()
    {
        var z = Lernplattform.Spiel.Godot.GodotStart.ProzessEndeZeile("io.github.papst2142cmd.lernplattform:spiel",
            new DateTime(2026, 12, 21, 9, 22, 47), 3, 0, "lmk", 812 * 1024, 905 * 1024);
        Assert.Equal("21.12.2026 09:22:47 :spiel: vom System wegen Speichermangel beendet (Grund 3, Status 0, Speicher PSS 812 MB, RSS 905 MB; lmk)", z);
        Assert.StartsWith("21.12.2026 09:22:50 Hauptprozess: Absturz im Programmcode (nativ) (Grund 5, Status 11",
            Lernplattform.Spiel.Godot.GodotStart.ProzessEndeZeile("io.github.papst2142cmd.lernplattform", new DateTime(2026, 12, 21, 9, 22, 50), 5, 11, null, 0, 0));
        Assert.Equal("unbekannt", Lernplattform.Spiel.Godot.GodotStart.ProzessEndeGrund(99));
    }
    /// <summary>GU-41b (Ursache belegen): aus einer binaeren Absturz-Spur (Protobuf-Tombstone ab Android 12) kommen Signal,
    /// Abbruch-Text, Bibliotheken und Funktionsnamen als lesbare Zeilen; Fuellbytes, kurze Stuecke und Wiederholungen nicht.</summary>
    [Fact]
    public void AbsturzSpur_NimmtSignalBibliothekUndFunktion()
    {
        var b = new List<byte>();
        void Teil(string s) { b.AddRange(new byte[] { 0x0A, 0x12, 0x00 }); b.AddRange(System.Text.Encoding.ASCII.GetBytes(s)); }
        Teil("google/sdk_gphone64/emu64:14");
        Teil("SIGSEGV");
        Teil("SEGV_MAPERR");
        Teil("/vendor/lib64/egl/libGLES_mali.so");
        Teil("/vendor/lib64/egl/libGLES_mali.so");
        Teil("_ZN14RasterizerGLES311draw_canvasEv");
        Teil("ab");
        Teil("/data/app/~~x/base.apk!libgodot_android.so");
        var z = Lernplattform.Spiel.Godot.GodotStart.AbsturzSpur(b.ToArray());
        Assert.Equal(["SIGSEGV", "SEGV_MAPERR", "/vendor/lib64/egl/libGLES_mali.so", "_ZN14RasterizerGLES311draw_canvasEv",
            "/data/app/~~x/base.apk!libgodot_android.so"], z);
        Assert.Equal(2, Lernplattform.Spiel.Godot.GodotStart.AbsturzSpur(b.ToArray(), 2).Count);
        Assert.Empty(Lernplattform.Spiel.Godot.GodotStart.AbsturzSpur([]));
    }
}

/// <summary>
/// A 1.67.0 (Weisung GU-45 Teil 4, Nicos "B"): Prozess-Enden gehen nie mehr verloren. Lenovo 21.12.2026: Android gab der App nur
/// die neuesten Enden (bis A 1.66.3 hoechstens 12), die Neustarts am Nachmittag verdraengten den Absturz von 09:22. Die App merkt
/// sich jedes Ende selbst (Datei <c>godot/prozess_enden.txt</c>). Eigene Sammlung, weil <see cref="Lernplattform.Spiel.Godot.GodotStart.ProzessEnden"/>
/// prozessweit ist.
/// </summary>
[Collection("Haenger")]
public sealed class GodotProzessEndenMerkenTests
{
    private static string Kopf(int minute, int grund) => Lernplattform.Spiel.Godot.GodotStart.ProzessEndeZeile(
        "io.github.papst2142cmd.lernplattform:spiel", new DateTime(2026, 12, 21, 9, 0, 0).AddMinutes(minute), grund, grund == 5 ? 11 : 0, null, 800 * 1024, 900 * 1024);

    /// <summary>Wie Android: das System haelt nur die neuesten <paramref name="behaelt"/> Enden (neueste zuerst).</summary>
    private sealed class Systemliste(int behaelt)
    {
        private readonly List<List<string>> _enden = [];
        public void Ende(params string[] zeilen) => _enden.Insert(0, [.. zeilen]);
        public IReadOnlyList<string> Lesen() => [.. _enden.Take(behaelt).SelectMany(e => e)];
    }

    private static T MitQuelle<T>(Systemliste system, Func<string, T> tun)
    {
        var ordner = Path.Combine(Path.GetTempPath(), "gu45_enden_" + Guid.NewGuid().ToString("N"));
        var alt = Lernplattform.Spiel.Godot.GodotStart.ProzessEnden;
        Lernplattform.Spiel.Godot.GodotStart.ProzessEnden = system.Lesen;
        try
        {
            return tun(ordner);
        }
        finally
        {
            Lernplattform.Spiel.Godot.GodotStart.ProzessEnden = alt;
            if (Directory.Exists(ordner))
            {
                Directory.Delete(ordner, true);
            }
        }
    }

    /// <summary>Abnahme GU-45 Teil 4: ein Absturz steht nach 13 spaeteren Enden (das System nennt ihn nicht mehr) weiter im Bericht,
    /// mit seiner Spur. Rot mit A 1.66.3 (Bericht nur aus dem System), gruen mit A 1.67.0.</summary>
    [Fact]
    public void Absturz_StehtNachDreizehnSpaeterenEnden_WeiterImBericht()
    {
        var system = new Systemliste(12);
        var absturz = Kopf(0, 5);
        system.Ende(absturz, "    Spur: SIGSEGV", "    Spur: /vendor/lib64/egl/libGLES_mali.so");
        var (vorher, nachher, lesbar) = MitQuelle(system, ordner =>
        {
            var v = Lernplattform.Spiel.Godot.GodotStart.BerichtZeilen(ordner, true);
            for (var i = 1; i <= 13; i++)
            {
                system.Ende(Kopf(i, 10));
            }
            var lesbar = system.Lesen().Contains(absturz);
            return (v, Lernplattform.Spiel.Godot.GodotStart.BerichtZeilen(ordner, true), lesbar);
        });
        Assert.Contains("  " + absturz, vorher);
        Assert.False(lesbar);   // Gegenprobe: das System selbst kennt den Absturz nicht mehr
        Assert.Contains("  " + absturz, nachher);
        Assert.Contains("      Spur: SIGSEGV", nachher);
        Assert.Contains("  " + Kopf(13, 10), nachher);
        Assert.Equal(1, nachher.Count(z => z == "  " + absturz));
    }

    /// <summary>GU-45 Teil 4: der Start allein (ohne Bericht dazwischen) merkt das Ende; der Bericht viel spaeter nennt es,
    /// neueste zuerst, und jedes Ende nur einmal.</summary>
    [Fact]
    public void StartMerkt_BerichtNenntEsSpaeter_JedesEndeEinmal()
    {
        var system = new Systemliste(12);
        var absturz = Kopf(0, 3);
        system.Ende(absturz);
        var bericht = MitQuelle(system, ordner =>
        {
            Lernplattform.Spiel.Godot.GodotStart.ProzessEndenMerken(ordner);   // App-Start
            for (var i = 1; i <= 20; i++)
            {
                system.Ende(Kopf(i, 1));
                Lernplattform.Spiel.Godot.GodotStart.ProzessEndenMerken(ordner);   // jeder weitere Start liest erneut
            }
            Assert.True(File.Exists(Path.Combine(ordner, "godot", Lernplattform.Spiel.Godot.GodotStart.ProzessEndenDatei)));
            return Lernplattform.Spiel.Godot.GodotStart.BerichtZeilen(ordner, true);
        });
        var enden = bericht.SkipWhile(z => !z.StartsWith("Prozess-Enden", StringComparison.Ordinal)).Skip(1).ToList();
        Assert.Equal(21, enden.Count);
        Assert.Equal("  " + Kopf(20, 1), enden[0]);
        Assert.Equal("  " + absturz, enden[^1]);
        Assert.Equal(enden.Count, enden.Distinct().Count());
    }

    /// <summary>GU-45 Teil 4, begrenzte Groesse: 48 neueste Enden plus aeltere Abstuerze bis 16; aelteres Normales faellt weg.
    /// Mit voller Spur je Absturz bleibt die Datei unter 100 KB.</summary>
    [Fact]
    public void Datei_BleibtBegrenzt_AbstuerzeLaengerAlsNormaleEnden()
    {
        var system = new Systemliste(1000);
        var spur = Enumerable.Range(0, 24).Select(i => "    Spur: " + new string((char)('a' + i % 26), 190)).ToArray();
        for (var i = 0; i < 20; i++)
        {
            system.Ende([Kopf(i, 5), .. spur]);
        }
        for (var i = 20; i < 120; i++)
        {
            system.Ende(Kopf(i, 1));
        }
        var (zeilen, groesse) = MitQuelle(system, ordner =>
        {
            var z = Lernplattform.Spiel.Godot.GodotStart.ProzessEndenMerken(ordner);
            return (z, new FileInfo(Path.Combine(ordner, "godot", Lernplattform.Spiel.Godot.GodotStart.ProzessEndenDatei)).Length);
        });
        var koepfe = zeilen.Where(z => !z.StartsWith(' ')).ToList();
        Assert.Equal(48 + 16, koepfe.Count);
        Assert.Equal(Kopf(119, 1), koepfe[0]);
        Assert.Contains(Kopf(72, 1), koepfe);
        Assert.DoesNotContain(Kopf(71, 1), koepfe);
        Assert.Contains(Kopf(19, 5), koepfe);
        Assert.Contains(Kopf(4, 5), koepfe);
        Assert.DoesNotContain(Kopf(3, 5), koepfe);
        Assert.True(groesse < 100 * 1024, $"Datei {groesse} Byte");
    }

    /// <summary>GU-45 Teil 4: kommt dasselbe Ende einmal ohne und einmal mit Spur, bleibt es einmal, mit Spur.</summary>
    [Fact]
    public void GleichesEnde_EinmalMitSpur()
    {
        var kopf = Kopf(0, 6);
        var z = Lernplattform.Spiel.Godot.GodotStart.ProzessEndenVereinen([kopf], [kopf, "    Spur: \"main\" prio=5"]);
        Assert.Equal([kopf, "    Spur: \"main\" prio=5"], z);
        Assert.Equal([kopf, "    Spur: \"main\" prio=5"], Lernplattform.Spiel.Godot.GodotStart.ProzessEndenVereinen(z, [kopf]));
    }

    /// <summary>Ohne Quelle (Windows, Linux, Mac) schreibt nichts eine Datei und der Bericht nennt keine Prozess-Enden.</summary>
    [Fact]
    public void OhneQuelle_KeineDateiUndKeineZeilen()
    {
        var ordner = Path.Combine(Path.GetTempPath(), "gu45_ohne_" + Guid.NewGuid().ToString("N"));
        var alt = Lernplattform.Spiel.Godot.GodotStart.ProzessEnden;
        Lernplattform.Spiel.Godot.GodotStart.ProzessEnden = null;
        try
        {
            Assert.Empty(Lernplattform.Spiel.Godot.GodotStart.ProzessEndenMerken(ordner));
            Assert.DoesNotContain(Lernplattform.Spiel.Godot.GodotStart.BerichtZeilen(ordner, true), z => z.StartsWith("Prozess-Enden", StringComparison.Ordinal));
            Assert.False(File.Exists(Path.Combine(ordner, "godot", Lernplattform.Spiel.Godot.GodotStart.ProzessEndenDatei)));
        }
        finally
        {
            Lernplattform.Spiel.Godot.GodotStart.ProzessEnden = alt;
            if (Directory.Exists(ordner))
            {
                Directory.Delete(ordner, true);
            }
        }
    }
}
