namespace Lernplattform.Tests;

/// <summary>Weisung ARK-112a: beim ersten Start steht nie ein leeres Bild da, und Godots Grafik-Programme sind schon mitgebaut.</summary>
public sealed class ArkadeErsterStartTests
{
    private static string Wirt(string datei) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "wirt", datei));

    private static bool AlleMitgebaut(string vorlagen) => vorlagen.Split("[preset.").Where(t => t.Contains(".options]", StringComparison.Ordinal))
        .All(t => t.Contains("shader_baker/enabled=true", StringComparison.Ordinal));

    [Fact]
    public void JedeVorlage_BautDieGrafikProgrammeMit() => Assert.True(AlleMitgebaut(Wirt("export_presets.cfg")));

    [Fact]
    public void Gegenprobe_VorlageOhne() => Assert.False(AlleMitgebaut("[preset.0]\nname=\"X\"\n[preset.0.options]\nbinary_format/embed_pck=true\n"));

    [Fact]
    public void Wirt_ZeigtErstDasStartbild_DannLaedtEr()
    {
        var text = Wirt("Wirt.cs");
        var start = text[text.IndexOf("async void Startbild()", StringComparison.Ordinal)..];
        Assert.InRange(start.IndexOf("wird geladen", StringComparison.Ordinal), 0, start.IndexOf("Starten();", StringComparison.Ordinal));
        Assert.Contains("FramePostDraw", start[..start.IndexOf("Starten();", StringComparison.Ordinal)], StringComparison.Ordinal);
        // _Ready startet das Spiel nie direkt
        var bereit = text[text.IndexOf("override void _Ready()", StringComparison.Ordinal)..text.IndexOf("bool _endet", StringComparison.Ordinal)];
        Assert.DoesNotContain(" Starten();", bereit, StringComparison.Ordinal);
    }
}
