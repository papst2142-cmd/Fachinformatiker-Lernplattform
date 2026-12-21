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
}
