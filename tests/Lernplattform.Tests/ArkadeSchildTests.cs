using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-137: die Schilder aller Arkade-Spiele stehen ohne Zwischenbild in der Welt und zeigen eine neue Belegung sofort. Gemeinsamer Test: prueft nur
/// gemeinsame Dateien (ARK-127a). Am laufenden Godot prueft es der Wirt mit <c>--belegenprobe</c>.
/// </summary>
public sealed class ArkadeSchildTests
{
    private static string Lesen(string datei) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", datei));

    /// <summary>
    /// Alles, womit man in Godot ein Bild malt, zurueckliest und wieder als Textur anlegt. Erlaubt ist nur die Zahlentabelle der Tafel (ARK-141): sie entsteht aus
    /// Zahlen in C#, nichts wird gemalt oder zurueckgelesen.
    /// </summary>
    private static List<string> Zwischenbild(string text) => [.. Regex.Matches(text.Replace("ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(daten)))", "", StringComparison.Ordinal),
        @"\b(SubViewport|CreateFromImage|GetImage|GenerateMipmaps|Msaa2D|FramePostDraw)\b").Select(m => m.Value)];

    /// <summary>
    /// Weisung ARK-141 (Nico: nie mehr Dreiecke): die Tafel ist ein Rechteck, egal wie viel darauf steht. Nur die Flaechen dahinter (Rahmen, Pfosten) bekommen
    /// eigene, wie frueher; Schrift und Tasten stehen in der Tabelle.
    /// </summary>
    internal static bool EinRechteck(string text)
    {
        var i = text.IndexOf("public ArrayMesh Fertig(", StringComparison.Ordinal);
        if (i < 0)
        {
            return false;
        }
        var fertig = text[i..text.IndexOf("\n        }\n", i, StringComparison.Ordinal)];
        return Regex.Count(text, @"\bAddVertex\(") == 1 && Regex.Count(fertig, @"\bViereck\(") == 2 && Regex.Count(text, @"\bViereck\(") == 3
            && fertig.Contains("in i == 0 ? _dahinter : []", StringComparison.Ordinal) && fertig.Contains("Tabelle([.. i == 0 ? _formen : []", StringComparison.Ordinal);
    }

    [Fact]
    public void Tafel_IstEinRechteck() => Assert.True(EinRechteck(Lesen("ArkadeSchild.cs")));

    /// <summary>So war es in 0349611: je Schriftzeichen und Taste ein eigenes Rechteck, 74 bis 146 Dreiecke mehr.</summary>
    [Fact]
    public void Gegenprobe_EinRechteckJeZeichen() => Assert.False(EinRechteck(
        "        public ArrayMesh Fertig(bool nebel)\n        {\n foreach (var t in _formen.Concat(seiten[i])) { st.AddVertex(p); }\n        }\n"));

    /// <summary>
    /// Die Tafel ist undurchsichtig und schreibt ihre Tiefe wie frueher das Bild. Durchsichtig malte die Grafikkarte das Gestell dahinter jedes Mal mit
    /// (gemessen: bildfuellend 41 statt 15 ms, bevor die Tafel selbst etwas rechnet).
    /// </summary>
    internal static bool Undurchsichtig(string text) =>
        !text.Contains("depth_draw_never", StringComparison.Ordinal) && Regex.Count(text, @"\bALPHA\b") == 1
        && text.Contains("\"DECKT\", nurSchrift ? \"ALBEDO = bild.rgb / max(bild.a, 0.0001); ALPHA = bild.a;\" : \"\"", StringComparison.Ordinal)
        && text.Contains("Programm(nebel, i > 0)", StringComparison.Ordinal);

    [Fact]
    public void Tafel_IstUndurchsichtig() => Assert.True(Undurchsichtig(Lesen("ArkadeSchild.cs")));

    [Theory]
    [InlineData("render_mode unshaded,", "render_mode unshaded, depth_draw_never,")]
    [InlineData("ALBEDO = bild.rgb;\n", "ALBEDO = bild.rgb;\n            ALPHA = bild.a;\n")]
    [InlineData("Programm(nebel, i > 0)", "Programm(nebel, true)")]
    public void Gegenprobe_Durchsichtig(string alt, string neu)
    {
        var text = Lesen("ArkadeSchild.cs").Replace(alt, neu, StringComparison.Ordinal);
        Assert.NotEqual(Lesen("ArkadeSchild.cs"), text);
        Assert.False(Undurchsichtig(text));
    }

    [Fact]
    public void Schild_OhneZwischenbild() => Assert.Empty(Zwischenbild(Lesen("ArkadeSchild.cs")));

    [Theory]
    [InlineData("var flaeche = new SubViewport { Size = px, Msaa2D = Viewport.Msaa.Msaa4X };", 2)]
    [InlineData("_bild.AlbedoTexture = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(b)));", 1)]
    [InlineData("_bild.Mesh = ArkadeFesthalten.Halten(Bauen(_zeilen, _geraet.Jetzt, _breite));", 0)]
    public void Gegenprobe_Zwischenbild(string zeile, int anzahl) => Assert.Equal(anzahl, Zwischenbild(zeile).Count);

    /// <summary>Jeder oeffentliche Weg, eine Aufgabe umzulegen oder umzubenennen, meldet es den Schildern.</summary>
    [Theory]
    [InlineData("Knopf")]
    [InlineData("KnopfZusaetzlich")]
    [InlineData("Taste")]
    [InlineData("Belegen")]
    [InlineData("FingerNamen")]
    [InlineData("ControllerZielt")]
    public void Umlegen_MeldetSichBeimSchild(string weg)
    {
        var eingabe = Lesen("ArkadeEingabe.cs");
        var i = eingabe.IndexOf($"public static void {weg}(", StringComparison.Ordinal);
        Assert.True(i >= 0, weg);
        Assert.Contains("Umbelegt?.Invoke();", eingabe[i..eingabe.IndexOf("\n    }\n", i, StringComparison.Ordinal)], StringComparison.Ordinal);
    }

    /// <summary>Ein Schild meldet sich an und beim Verlassen wieder ab, sonst haelt das statische Ereignis weggeraeumte Schilder fest.</summary>
    [Fact]
    public void Schild_MeldetSichAnUndAb()
    {
        var schild = Lesen("ArkadeSchild.cs");
        foreach (var ereignis in new[] { "_geraet.Gewechselt", "ArkadeEingabe.Umbelegt" })
        {
            Assert.Single(Regex.Matches(schild, Regex.Escape(ereignis + " += Beschriften;")));
            Assert.Single(Regex.Matches(schild, Regex.Escape(ereignis + " -= Beschriften;")));
        }
    }

    [Fact]
    public void Wirt_PrueftDasSchildBeimUmlegen()
    {
        var wirt = File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "wirt", "Wirt.cs"));
        Assert.Contains("new ArkadeSchild(geraet", wirt, StringComparison.Ordinal);
        Assert.Contains("Schild(\"die rechte Maustaste\"", wirt, StringComparison.Ordinal);
        Assert.Contains("Schild(\"Y am Controller\"", wirt, StringComparison.Ordinal);
    }
}
