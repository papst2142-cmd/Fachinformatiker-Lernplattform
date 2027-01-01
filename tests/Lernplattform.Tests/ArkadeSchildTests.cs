using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-137/144: die Schilder aller Arkade-Spiele entstehen ohne Malflaeche und ohne Zuruecklesen, ihr Bild wird nur bei einer Aenderung gerechnet und zeigen eine neue Belegung sofort. Gemeinsamer Test: prueft nur
/// gemeinsame Dateien (ARK-127a). Am laufenden Godot prueft es der Wirt mit <c>--belegenprobe</c>.
/// </summary>
public sealed class ArkadeSchildTests
{
    private static string Lesen(string datei) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", datei));

    /// <summary>
    /// Alles, womit man in Godot ein Bild ueber eine Malflaeche malt, zurueckliest und wieder als Textur anlegt (der Weg der Abstuerze, ARK-121). Erlaubt sind nur die
    /// Zahlentabelle der Tafel (ARK-141): sie entsteht aus Zahlen in C#; und die Verkleinerungsstufen des Bilds auf der Grafikkarte (ARK-144).
    /// </summary>
    private static List<string> Zwischenbild(string text) => [.. Regex.Matches(text.Replace("ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(daten)))", "", StringComparison.Ordinal).Replace("            bild.GenerateMipmaps();\n", "", StringComparison.Ordinal),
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
        // das eine Rechteck der Tafel, dann je Flaeche dahinter eines; die Teile der Tafel gehen nur in die Tabelle
        return Regex.Count(text, @"\bAddVertex\(") == 1 && Regex.Count(fertig, @"\bViereck\(") == 2 && Regex.Count(text, @"\bViereck\(") == 3
            && Regex.Count(fertig, @"\bforeach\b|\bfor\b") == 1 && fertig.Contains("foreach (var (wo, farbe) in _dahinter)", StringComparison.Ordinal)
            && !fertig.Contains("_formen", StringComparison.Ordinal) && !fertig.Contains("_zeichen", StringComparison.Ordinal)
            && Regex.Count(fertig, @"\.Commit\(") == 1 && text.Contains("Tabelle([.. i == 0 ? _formen : [], .. seiten.Count > 0 ? seiten[i]", StringComparison.Ordinal);
    }

    [Fact]
    public void Tafel_IstEinRechteck() => Assert.True(EinRechteck(Lesen("ArkadeSchild.cs")));

    [Theory]
    [InlineData("in _dahinter)\n", "in _dahinter.Concat(_formen.Select(f => (f.Wo, f.Farbe))))\n")]
    [InlineData("            var nr = 0;\n", "            var nr = 0;\n            foreach (var z in _zeichen) { Viereck(st, ref nr, z.Teil.Wo, z.Teil.Farbe, true); }\n")]
    public void Gegenprobe_TeileAlsRechtecke(string alt, string neu)
    {
        var text = Lesen("ArkadeSchild.cs").Replace(alt, neu, StringComparison.Ordinal);
        Assert.NotEqual(Lesen("ArkadeSchild.cs"), text);
        Assert.False(EinRechteck(text));
    }

    /// <summary>So war es in 0349611: je Schriftzeichen und Taste ein eigenes Rechteck, 74 bis 146 Dreiecke mehr.</summary>
    [Fact]
    public void Gegenprobe_EinRechteckJeZeichen() => Assert.False(EinRechteck(
        "        public ArrayMesh Fertig(bool nebel)\n        {\n foreach (var t in _formen.Concat(seiten[i])) { st.AddVertex(p); }\n        }\n"));

    /// <summary>
    /// Die Tafel ist undurchsichtig und schreibt ihre Tiefe wie frueher das Bild. Durchsichtig malte die Grafikkarte das Gestell dahinter jedes Mal mit
    /// (gemessen: bildfuellend 41 statt 15 ms, bevor die Tafel selbst etwas rechnet).
    /// </summary>
    internal static bool Undurchsichtig(string text) =>
        !text.Contains("depth_draw_never", StringComparison.Ordinal) && !Regex.IsMatch(text, @"\bALPHA\b") && !text.Contains("Transparency", StringComparison.Ordinal);

    [Fact]
    public void Tafel_IstUndurchsichtig() => Assert.True(Undurchsichtig(Lesen("ArkadeSchild.cs")));

    [Theory]
    [InlineData("render_mode unshaded,", "render_mode unshaded, depth_draw_never,")]
    [InlineData(".rgb, COLOR.a);\n", ".rgb, COLOR.a);\n            ALPHA = texture(bild, UV).a;\n")]
    public void Gegenprobe_Durchsichtig(string alt, string neu)
    {
        var text = Lesen("ArkadeSchild.cs").Replace(alt, neu, StringComparison.Ordinal);
        Assert.NotEqual(Lesen("ArkadeSchild.cs"), text);
        Assert.False(Undurchsichtig(text));
    }

    /// <summary>
    /// Weisung ARK-144 (nie langsamer): in der Welt liest die Tafel nur ein fertiges Bild. Gerechnet wird es allein beim Bauen des Netzes, und das geschieht nur, wenn
    /// sich die Beschriftung geaendert hat.
    /// </summary>
    internal static bool NurBeiAenderung(string text)
    {
        var welt = text[text.IndexOf("private const string Stoff = ", StringComparison.Ordinal)..];
        welt = welt[..welt.IndexOf("\"\"\";", StringComparison.Ordinal)];
        var beschriften = text[text.IndexOf("private void Beschriften()", StringComparison.Ordinal)..];
        beschriften = beschriften[..beschriften.IndexOf("\n    }\n", StringComparison.Ordinal)];
        var bild = text.IndexOf("private DrawableTexture2D Bild()", StringComparison.Ordinal);
        return bild > 0 && Regex.Count(welt, @"\btexture\(") == 1 && !welt.Contains("texelFetch", StringComparison.Ordinal) && !Regex.IsMatch(welt, @"\b(for|while)\b")
            && Regex.Count(text, @"\bBild\(\)") == 3 && Regex.Count(text, @"\bBlitRect\(") == 1 && text.IndexOf("BlitRect(", StringComparison.Ordinal) > bild
            && Regex.Count(text, @"(?<!Arr)\bBauen\(_zeilen") == 1 && beschriften.Contains("if (_bild.Mesh is not ArrayMesh || !jetzt.SequenceEqual(Gezeigt))\n        {", StringComparison.Ordinal)
            && beschriften.IndexOf("Bauen(_zeilen", StringComparison.Ordinal) > beschriften.IndexOf("SequenceEqual", StringComparison.Ordinal)
            // ohne Flaechen dahinter Godots eigener Stoff, derselbe wie vor dem Umbau: gleiche Zeichenzeit
            && text.Contains("_dahinter.Count == 0 ? Allein(nebel) : MitGestell(nebel)", StringComparison.Ordinal) && text.Contains("StandardMaterial3D Allein(bool nebel) => new()", StringComparison.Ordinal)
            && !Regex.IsMatch(text, @"override void _(Process|PhysicsProcess|Draw)\(");
    }

    [Fact]
    public void Tafel_RechnetNurBeiAenderung() => Assert.True(NurBeiAenderung(Lesen("ArkadeSchild.cs")));

    [Theory]
    [InlineData("if (_bild.Mesh is not ArrayMesh || !jetzt.SequenceEqual(Gezeigt))", "if (true)")]
    [InlineData("_dahinter.Count == 0 ? Allein(nebel) : MitGestell(nebel)", "MitGestell(nebel)")]
    [InlineData("ALBEDO = mix(", "for (int i = 0; i < 3; i++) { }\n            ALBEDO = mix(")]
    [InlineData("    public override void _ExitTree()", "    public override void _Process(double delta) => Beschriften();\n\n    public override void _ExitTree()")]
    public void Gegenprobe_RechnetImmer(string alt, string neu)
    {
        var text = Lesen("ArkadeSchild.cs").Replace(alt, neu, StringComparison.Ordinal);
        Assert.NotEqual(Lesen("ArkadeSchild.cs"), text);
        Assert.False(NurBeiAenderung(text));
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

    /// <summary>
    /// Weisung ARK-157 (Meldung SS-38a): keine Gleitkomma-Bilder in der Tafel. Godot macht aus RGBA32F unter OpenGL ES ohne <c>GL_OES_texture_float_linear</c> still
    /// halbe Genauigkeit (RGBA16F), dann zerfiel die Schrift (Lenovo mit OpenGL). Die Tabelle steht in Bytes (RGBA8), die auf jedem Chip genau ankommen.
    /// </summary>
    internal static bool OhneGleitkommaBild(string text) =>
        !Regex.IsMatch(text, @"Image\.Format\.R(g|gb|gba)?[fh]\b") && text.Contains("Image.Format.Rgba8, Bytes(zahlen)", StringComparison.Ordinal);

    [Fact]
    public void Tabelle_OhneGleitkommaBild() => Assert.True(OhneGleitkommaBild(Lesen("ArkadeSchild.cs")));

    /// <summary>So war es bis A 1.69.0.</summary>
    [Fact]
    public void Gegenprobe_GleitkommaTabelle()
    {
        var text = Lesen("ArkadeSchild.cs").Replace("Image.CreateFromData(4 * Breit, zahlen.Length / Breit, false, Image.Format.Rgba8, Bytes(zahlen))",
            "Image.CreateFromData(Breit, zahlen.Length / Breit, false, Image.Format.Rgbaf, System.Runtime.InteropServices.MemoryMarshal.AsBytes<Color>(zahlen))", StringComparison.Ordinal);
        Assert.NotEqual(Lesen("ArkadeSchild.cs"), text);
        Assert.False(OhneGleitkommaBild(text));
    }
}
