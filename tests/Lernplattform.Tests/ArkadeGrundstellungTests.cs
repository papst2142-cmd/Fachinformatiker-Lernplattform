using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>Weisung AE-66a (Nico): jedes Arkade-Spiel startet ohne Angabe in der niedrigen Grafikstufe, im Testprogramm und in der App.</summary>
public sealed class ArkadeGrundstellungTests
{
    private static bool KontextNiedrig(string text) => Regex.IsMatch(text, @"const ArkadeGrafik Grundstellung = ArkadeGrafik\.Niedrig;")
        && Regex.IsMatch(text, @"ArkadeGrafik Grafik \{ get; init; \} = Grundstellung;");

    private static bool WirtNimmtSie(string text) => Regex.IsMatch(text, @"Grafik = .*\? stufe : ArkadeKontext\.Grundstellung,") && !Regex.IsMatch(text, @"ArkadeGrafik\.(Mittel|Hoch)");

    private static string Lesen(params string[] teile) => File.ReadAllText(Path.Combine([Pfade.Wurzel, .. teile]));

    [Fact]
    public void KontextUndWirt_StartenNiedrig()
    {
        Assert.True(KontextNiedrig(Lesen("src", "Lernplattform.Godot", "src", "Arkade", "ArkadeKontext.cs")));
        Assert.True(WirtNimmtSie(Lesen("arkade", "wirt", "Wirt.cs")));
        // die App darf nichts Hoeheres fest eintragen
        Assert.DoesNotMatch(@"ArkadeGrafik\.(Mittel|Hoch)", Lesen("src", "Lernplattform.Godot", "Lernen", "LernArkadeStart.cs"));
    }

    [Fact]
    public void Gegenprobe_AlteFassungWirdErkannt()
    {
        Assert.False(KontextNiedrig("public ArkadeGrafik Grafik { get; init; } = ArkadeGrafik.Mittel;"));
        Assert.False(WirtNimmtSie("Grafik = Enum.TryParse<ArkadeGrafik>(Wert(x), true, out var stufe) ? stufe : ArkadeGrafik.Mittel,"));
    }
}
