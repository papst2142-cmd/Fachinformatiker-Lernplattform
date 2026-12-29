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
        Assert.InRange(start.IndexOf("Zeigen(Ladetext(", StringComparison.Ordinal), 0, start.IndexOf("Starten();", StringComparison.Ordinal));
        Assert.Contains("FramePostDraw", start[..start.IndexOf("Starten();", StringComparison.Ordinal)], StringComparison.Ordinal);
        // _Ready startet das Spiel nie direkt
        var bereit = text[text.IndexOf("override void _Ready()", StringComparison.Ordinal)..text.IndexOf("bool _endet", StringComparison.Ordinal)];
        Assert.DoesNotContain(" Starten();", bereit, StringComparison.Ordinal);
    }

    /// <summary>Wertet die Vorlage des Startbild-Texts aus Wirt.cs fuer einen Titel aus (Wirt.cs haengt an Godot und ist hier nicht uebersetzt).</summary>
    internal static string LadetextAus(string quelle, string titel)
    {
        var zeile = quelle.Split('\n').Single(z => z.Contains(": $\"", StringComparison.Ordinal) && z.Contains("wird geladen", StringComparison.Ordinal));
        var vorlage = zeile[(zeile.IndexOf("$\"", StringComparison.Ordinal) + 2)..zeile.LastIndexOf('"')];
        return vorlage.Replace("{titel}", titel, StringComparison.Ordinal).Replace("\\n", "\n", StringComparison.Ordinal);
    }

    [Fact]
    public void Startbild_MehrzahlTitel_RichtigesDeutsch()
    {
        var text = LadetextAus(Wirt("Wirt.cs"), "Die Drachen");
        Assert.StartsWith("„Die Drachen“ wird geladen …\n", text, StringComparison.Ordinal);
        Assert.Contains("Zeigen(Ladetext(PaketWert(_paket, \"titel\")), false);", Wirt("Wirt.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void Gegenprobe_AlteVorlage_FalschesDeutsch()
    {
        const string alt = "        : $\"{titel} wird geladen …\\nDer erste Start dauert etwas länger.\";";
        Assert.StartsWith("Die Drachen wird geladen", LadetextAus(alt, "Die Drachen"), StringComparison.Ordinal);
        Assert.DoesNotContain("„", LadetextAus(alt, "Die Drachen"), StringComparison.Ordinal);
    }
}
