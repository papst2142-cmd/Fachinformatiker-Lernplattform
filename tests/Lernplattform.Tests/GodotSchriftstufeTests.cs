using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L6): Schriftstufe und Farbwelt im Godot-Spiel wie in der App. Fund L6: das Tastenschild unter den
/// Haltungs-Knoepfen hat in der App eine feste Schrift (12), im Godot-Spiel wuchs es mit der Schriftstufe ("riesig": "Leertaste" ueber
/// "C" und aus dem Bild).
/// </summary>
public sealed class GodotSchriftstufeTests
{
    private static string Lesen(params string[] teile) => File.ReadAllText(Path.Combine([Pfade.Wurzel, .. teile]));

    [Fact]
    public void Tastenschild_FesteSchrift_WieDieApp()
    {
        var app = Lesen("src", "Lernplattform.App", "Spiel", "SpielSeite.Daumen.cs");
        Assert.Contains("Child = new TextBlock { FontSize = 12, FontWeight = FontWeight.Bold }", app);
        Assert.Equal(12, SpielHud.TastenSchildSchrift);
        var godot = Lesen("src", "Lernplattform.Godot", "src", "Haupt.SpielHud.cs");
        Assert.Contains("tasteText.AddThemeFontSizeOverride(\"font_size\", TastenSchildPunkte());", godot);
        // fest heisst: ohne Schriftstufe (M.Schrift.Faktor), nur der Massstab der Tafel
        Assert.Contains("private int TastenSchildPunkte() => Math.Max(1, (int)MathF.Round((float)SpielHud.TastenSchildSchrift * TafelMassstab));", godot);
    }

    /// <summary>Farbwelt und Schriftstufe liegen vor der Kopfzeile: die Tafel setzt sie beim Oeffnen des Kerns, danach baut sie die Kopfzeile.</summary>
    [Fact]
    public void OptionenVorDerKopfzeile()
    {
        var q = Lesen("src", "Lernplattform.Godot", "src", "Haupt.SpielTafel.cs");
        var optionen = q.IndexOf("_tafelSitzung.OptionenAnwenden();", StringComparison.Ordinal);
        var kopf = q.IndexOf("HudGeoeffnet(kern);", StringComparison.Ordinal);
        Assert.True(optionen > 0 && kopf > optionen, $"OptionenAnwenden {optionen}, HudGeoeffnet {kopf}");
        var anlegen = q[q.IndexOf("partial void SpielKernGeoeffnet(SpielAnbindung kern)", StringComparison.Ordinal)..];
        Assert.True(anlegen.IndexOf("_tafelSitzung.OptionenAnwenden();", StringComparison.Ordinal) < anlegen.IndexOf("HudGeoeffnet(kern);", StringComparison.Ordinal));
    }
}
