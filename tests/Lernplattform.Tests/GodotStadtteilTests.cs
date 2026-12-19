using Lernplattform.Core.Spiel;
using Lernplattform.Core.Texte;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L8): das Godot-Spiel zeigt das Stadtteil-Schild wie das alte Spiel der App
/// (<c>SpielSeite.Stadtteil.cs</c>): dieselbe Regel (<see cref="StadtteilSchild"/>), dieselbe Dauer, dieselben Texte, je Bild aus dem
/// Takt der Kopfzeile. Die Regel selbst pruefen die Tests von <see cref="StadtteilSchild"/>; hier, dass der Godot-Teil sie nutzt.
/// </summary>
public sealed class GodotStadtteilTests
{
    private static string Lies(string datei) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", datei));

    [Fact]
    public void GodotTeil_ZeigtDasSchildWieDieApp()
    {
        var schild = Lies("Haupt.Stadtteil.cs");
        foreach (var teil in new[]
        {
            "_stadtteilLogik = new StadtteilSchild();",
            "_stadtteilLogik!.Takt(spiel) is { } name",
            "_stadtteilRest = StadtteilSchild.Sekunden;",
            "HudLabel(KarteTexte.SchildKopf, \"Klein\", fett: true, farbe: \"muted\")",
            "HudLabel(\"\", \"Gross\", fett: true)",
            "KarteTexte.SchildVorlesen",
            "HudKarte(spalte, 22, 10, 10)",
        })
        {
            Assert.Contains(teil, schild, StringComparison.Ordinal);
        }
        // je Bild aus dem Takt der Kopfzeile, unter Kopfzeile und Hinweis
        Assert.Contains("StadtteilSchildTakt(dt, spiel, KameraFreiBildpunkte.Oben);", Lies("Haupt.SpielHud.cs"), StringComparison.Ordinal);
        // dieselben Werte wie die App (Dauer, Texte, Karte mit Innenabstand 22/10, Ausblenden 350 ms)
        var app = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "SpielSeite.Stadtteil.cs"));
        Assert.Contains("schild.Padding = new Thickness(22, 10);", app, StringComparison.Ordinal);
        Assert.Contains("Duration = TimeSpan.FromMilliseconds(350)", app, StringComparison.Ordinal);
        Assert.Contains("private const double StadtteilAusblendenS = 0.35;", schild, StringComparison.Ordinal);
        Assert.Equal("Stadtteil", KarteTexte.SchildKopf);
    }
}
