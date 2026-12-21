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
