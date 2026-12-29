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

    /// <summary>
    /// ARK-115: ohne Bildschirm (--headless) kommt FramePostDraw nie. Jedes Warten auf ein Bild in Startbild() muss darum hinter der Abfrage
    /// des Anzeige-Treibers stehen: das erste im Block „bildschirm &amp;&amp; …“, das nach „Spiel geladen“ erst nach „if (!bildschirm) return;“.
    /// </summary>
    internal static bool OhneBildschirmFrei(string wirt)
    {
        var start = wirt[wirt.IndexOf("async void Startbild()", StringComparison.Ordinal)..];
        start = start[..(start.IndexOf("\n    }", StringComparison.Ordinal) + 6)];
        var abfrage = start.IndexOf("var bildschirm = MitBildschirm(DisplayServer.GetName());", StringComparison.Ordinal);
        var block = start.IndexOf("if (bildschirm && ", StringComparison.Ordinal);
        var geladen = start.IndexOf("Protokoll(\"Spiel geladen\");", StringComparison.Ordinal);
        var raus = start.IndexOf("if (!bildschirm)\n            {\n                return;", StringComparison.Ordinal);
        var warten = new List<int>();
        for (var p = start.IndexOf("SignalName.FramePostDraw", StringComparison.Ordinal); p >= 0; p = start.IndexOf("SignalName.FramePostDraw", p + 1, StringComparison.Ordinal))
        {
            warten.Add(p);
        }
        return abfrage >= 0 && block > abfrage && geladen > block && raus > geladen && warten.Count > 0
            && warten.All(w => (w > block && w < geladen) || w > raus)
            && wirt.Contains("MitBildschirm(string anzeigeTreiber) => anzeigeTreiber != \"headless\";", StringComparison.Ordinal);
    }

    [Fact]
    public void Startbild_OhneBildschirm_LaedtDirekt() => Assert.True(OhneBildschirmFrei(Wirt("Wirt.cs")));

    [Fact]
    public void Gegenprobe_StartbildAusE2c4893_HaengtOhneBildschirm()
    {
        const string alt = """
                private async void Startbild()
                {
                    if (!Hat("--start-alt") && !Hat("--nur-pruefen"))
                    {
                        Zeigen(Ladetext(PaketWert(_paket, "titel")), false);
                        for (var i = 0; i < 2; i++)
                        {
                            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                        }
                        Protokoll("Startbild steht");
                    }
                    if (!_endet)
                    {
                        Starten();
                        Protokoll("Spiel geladen");
                        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                        Protokoll("Erstes Bild des Spiels");
                    }
                }
            """;
        Assert.False(OhneBildschirmFrei(alt));
    }

    [Fact]
    public void Gegenprobe_OhneRueckkehr_WartetNachDemLadenAufEinBild()
    {
        var ohne = Wirt("Wirt.cs").Replace("            if (!bildschirm)\n            {\n                return;\n            }\n", "", StringComparison.Ordinal);
        Assert.NotEqual(Wirt("Wirt.cs"), ohne);
        Assert.False(OhneBildschirmFrei(ohne));
    }
}
