using System.Text.Json;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// B-13 (Nico: "Ja, Niedrig ohne Normal-Maps"): die Grafikstufe Niedrig zeichnet mit eigenen Programmen ohne die Abrufe der
/// Normal-Maps; Mittel und Hoch behalten genau ihre Programme. B-12 (Nico 08.12.2026 05:29 MEZ: "b) immer hellblau"): tags ist
/// der Himmel hellblau wie das Tageslicht, unabhaengig von der Farbwelt, in Bild und Zwischenbild aus einer Stelle.
/// Der Pixelvergleich vorher/nachher (Mittel und Hoch gleich, Niedrig wie Tafel b) und die Bilder stehen in Meldung B-16.
/// </summary>
public sealed class NiedrigHimmelTests
{
    private static string Spielordner => Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel");

    private static string Lies(string datei) => File.ReadAllText(Path.Combine(Spielordner, datei));

    /// <summary>Zeilen des Pixel-Shaders mit Abruf der Normal-Maps, die nicht in einem Block <c>#ifndef OHNE_NORMALMAPS</c> stehen.</summary>
    internal static List<string> AbrufeOhneSchalter(string quelle)
    {
        var offen = new List<string>();
        var stapel = new List<string>();
        foreach (var zeile in quelle.Split('\n'))
        {
            var t = zeile.Trim();
            if (t.StartsWith("#if", StringComparison.Ordinal))
            {
                stapel.Add(t);
                continue;
            }
            if (t == "#endif" && stapel.Count > 0)
            {
                stapel.RemoveAt(stapel.Count - 1);
                continue;
            }
            if (t.Contains("texture(uTexTiefe", StringComparison.Ordinal) && !stapel.Contains("#ifndef OHNE_NORMALMAPS"))
            {
                offen.Add(t);
            }
        }
        return offen;
    }

    [Fact]
    public void B13_JederNormalMapAbruf_FaelltOhneNormalMapsWeg()
    {
        var shader = Lies("StadtFlaeche.Shader.cs");
        Assert.Empty(AbrufeOhneSchalter(shader));
        // es gibt die Abrufe (Tanne, Laubbaum, Boden und Waende, Wasser), der Schalter steht nur bei Niedrig im Programm
        Assert.True(shader.Split("texture(uTexTiefe").Length - 1 >= 9);
        Assert.Contains("(ohneNormalMaps ? \"#define OHNE_NORMALMAPS 1\\n\" : \"\")", shader, StringComparison.Ordinal);
        // Fund F1 (P12-699): nur ohne Normal-Maps laesst der Schnee die Fugen des Gehwegs frei
        var f1 = shader.IndexOf("#ifdef OHNE_NORMALMAPS", StringComparison.Ordinal);
        Assert.True(f1 > 0);
        Assert.Contains("if (basis == cGehweg) { cov *= 0.55 * mix(0.3, 1.0, smoothstep(0.15, 0.45, dot(tex, vec3(0.333)))); }",
            shader[f1..shader.IndexOf("#endif", f1, StringComparison.Ordinal)], StringComparison.Ordinal);
        // Gegenprobe: so stand der Boden-Abruf bis A 1.53.3 (ohne Schalter) -> gefunden
        Assert.Single(AbrufeOhneSchalter("#ifndef OHNE_TEX\nvec2 t2 = texture(uTexTiefe, st).rg;\n#endif\n"));
        Assert.Empty(AbrufeOhneSchalter("#ifndef OHNE_TEX\n#ifndef OHNE_NORMALMAPS\nvec2 t2 = texture(uTexTiefe, st).rg;\n#endif\n#endif\n"));
    }

    /// <summary>Gewaehlt wird nach der Stufe, die eingestellt ist (nicht nach der Anpassung an Waerme und Last).</summary>
    [Fact]
    public void B13_NurNiedrig_WaehltOhneNormalMaps()
    {
        var programme = Lies("StadtFlaeche.Programme.cs");
        Assert.Contains("private bool OhneNormalMaps => !ShaderOhneTex && _grafikWunsch == Grafikstufen.Niedrig;", programme, StringComparison.Ordinal);
        Assert.Contains("var platz = jz + (ohneNm ? 4 : 0);", programme, StringComparison.Ordinal);
        // Niedrig, Mittel und Hoch unterscheiden sich (Mittel und Hoch nehmen nie den Satz ohne Normal-Maps)
        Assert.NotEqual(Grafikstufen.Niedrig, Grafikstufen.Mittel);
        Assert.NotEqual(Grafikstufen.Niedrig, Grafikstufen.Hoch);
    }

    /// <summary>
    /// Vulkan (programme.json): zu jedem Programm ohne Normal-Maps gibt es das gleiche mit Normal-Maps (Mittel/Hoch), und es hat
    /// weniger Befehle und weniger Texturabrufe. Die Programme mit Normal-Maps sind dieselben wie in A 1.53.3 (Meldung B-16).
    /// </summary>
    [Fact]
    public void B13_Vulkan_OhneNormalMaps_WenigerAbrufe()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Spielordner, "Vulkan", "spirv", "programme.json")));
        var alle = json.RootElement.GetProperty("programme").EnumerateObject().Select(p =>
        {
            var b = p.Value.GetProperty("budget");
            return (Ecke: p.Value.GetProperty("ecke").GetString()!, Jz: b.GetProperty("jahreszeit").GetInt32(), OhneTex: b.GetProperty("ohne_tex").GetBoolean(),
                Teil: b.GetProperty("teil").GetString()!, OhneNm: b.GetProperty("ohne_nm").GetBoolean(),
                Befehle: b.GetProperty("befehle").GetInt32(), Abrufe: b.GetProperty("abrufe").GetInt32());
        }).ToList();
        var ohne = alle.Where(p => p.OhneNm).ToList();
        Assert.Equal(36, ohne.Count);
        Assert.All(ohne, p => Assert.False(p.OhneTex));
        foreach (var p in ohne)
        {
            var mit = Assert.Single(alle, q => !q.OhneNm && q.Ecke == p.Ecke && q.Jz == p.Jz && !q.OhneTex && q.Teil == p.Teil);
            Assert.True(p.Abrufe < mit.Abrufe && p.Befehle < mit.Befehle,
                $"{p.Teil} Jahreszeit {p.Jz}: ohne Normal-Maps {p.Befehle}/{p.Abrufe}, mit {mit.Befehle}/{mit.Abrufe}");
        }
    }

    [Fact]
    public void B12_TagHimmel_HellblauAusEinerStelle()
    {
        var rechnen = Lies("StadtFlaeche.Rechnen.cs");
        var zwischen = Lies("StadtFlaeche.Zwischenbild.cs");
        Assert.Contains("return Vector3.Lerp(licht.Himmel, Tageslicht.Tag.Himmel, Math.Clamp(tagAnteil, 0f, 1f));", rechnen, StringComparison.Ordinal);
        Assert.Contains("var hv = HimmelFarbe(licht);", rechnen, StringComparison.Ordinal);
        Assert.Contains("var hv = HimmelFarbe(licht);", zwischen, StringComparison.Ordinal);
        // die Farbe der Farbwelt fliesst nicht mehr in den Himmel (Gegenprobe: so stand es bis A 1.53.3)
        foreach (var q in new[] { rechnen, zwischen })
        {
            Assert.DoesNotContain("_zwThemaHimmel", q, StringComparison.Ordinal);
            Assert.DoesNotContain("new Vector3(himmel.R / 255f", q, StringComparison.Ordinal);
        }
        // Tageslicht tags hellblau, nachts dunkel (Nacht und Uebergaenge rechnet weiter Tageslicht)
        var tag = Tageslicht.Tag.Himmel;
        Assert.True(tag.Z > tag.Y && tag.Y > tag.X && tag.X > 0.6f, tag.ToString());
    }
}
