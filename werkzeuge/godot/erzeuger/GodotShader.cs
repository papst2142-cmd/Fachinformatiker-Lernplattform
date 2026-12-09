using System.Text;
using System.Text.RegularExpressions;

namespace Lernplattform.Werkzeuge.GodotErzeuger;

/// <summary>
/// Setzt den Pixel-Shader des Spiels (GLSL ES 3, Winter) fast woertlich in einen Godot-Shader um (Weisung GP-02: Optik
/// gleichwertig, nicht anders erfinden). Gleiche Rechnung je Bildpunkt; nur die Huelle aendert sich:
/// <list type="bullet">
/// <item>Ein-/Ausgaben werden Godot-"varying", <c>main</c> wird <c>fragment</c>, <c>gl_FragCoord</c> wird <c>FRAGCOORD</c>.</item>
/// <item>Das Ergebnis geht als <c>ALBEDO</c> in einen "unshaded" Shader; Godot rechnet am Ende linear nach sRGB, darum wird
/// die Farbe vorher von sRGB nach linear gebracht (Bild gleich wie im Spiel, das ohne Umrechnung direkt schreibt).</item>
/// <item>Hilfsfunktionen, die <c>vWelt</c> lesen, bekommen es als Parameter (Godot erlaubt keine varying in Funktionen).</item>
/// </list>
/// </summary>
public static class GodotShader
{
    public static string Pixel(string glsl)
    {
        var zeilen = new List<string>();
        foreach (var z0 in glsl.Replace("\r", "").Split('\n'))
        {
            var z = z0;
            var t = z.Trim();
            if (t.StartsWith("#version", StringComparison.Ordinal) || t.StartsWith("precision ", StringComparison.Ordinal) || t == "out vec4 fFarbe;")
            {
                continue;
            }
            if (t.StartsWith("in ", StringComparison.Ordinal))
            {
                z = z.Replace("in ", "varying ");
            }
            if (t.StartsWith("uniform ", StringComparison.Ordinal))
            {
                z = Regex.Replace(z, @"\b(mediump|highp|lowp) ", "");
                z = z.Replace("sampler2DArray uTexFarbe;", "sampler2DArray uTexFarbe : filter_linear_mipmap_anisotropic, repeat_enable;")
                    .Replace("sampler2DArray uTexTiefe;", "sampler2DArray uTexTiefe : filter_linear_mipmap_anisotropic, repeat_enable;")
                    .Replace("sampler2D uSchatten;", "sampler2D uSchatten : filter_linear, repeat_disable;")
                    .Replace("sampler2D uBodenKarte;", "sampler2D uBodenKarte : filter_linear, repeat_disable;");
            }
            zeilen.Add(z);
        }
        var s = string.Join("\n", zeilen);
        // tiefeGewicht liest vWelt: als Parameter pWelt uebergeben (gleiche Rechnung)
        var a = s.IndexOf("float tiefeGewicht() {", StringComparison.Ordinal);
        if (a >= 0)
        {
            var e = s.IndexOf("\n}", a, StringComparison.Ordinal);
            var f = s[a..e].Replace("float tiefeGewicht() {", "float tiefeGewicht(highp vec3 pWelt) {").Replace("vWelt", "pWelt");
            s = s[..a] + f + s[e..];
        }
        s = s.Replace("tiefeGewicht()", "tiefeGewicht(vWelt)");
        // hlaub liest kein vWelt; falls doch, gleiche Umsetzung
        s = s.Replace("void main() {", "void fragment() {");
        s = s.Replace("gl_FragCoord", "FRAGCOORD");
        s = s.Replace("fFarbe = vec4(aus, 1.0);", "ALBEDO = farbeLinear(aus);");
        var kopf = new StringBuilder();
        kopf.Append("// ERZEUGT vom Ausleser der Godot-Probe aus StadtFlaeche.Quellen (Winter). Nicht von Hand aendern.\n");
        kopf.Append("shader_type spatial;\nrender_mode unshaded, cull_disabled, fog_disabled, depth_draw_opaque;\n");
        // Mobile/Forward+ rechnen linear und wandeln am Ende nach sRGB; Compatibility (OpenGL) gibt ALBEDO ohne
        // Umwandlung aus (Messung 07.12.: Schnee Tag 156/170/189 statt 204/213/221) -> dort unveraendert lassen
        kopf.Append("#if CURRENT_RENDERER == RENDERER_COMPATIBILITY\nvec3 farbeLinear(vec3 c) { return max(c, vec3(0.0)); }\n#else\n");
        kopf.Append("vec3 farbeLinear(vec3 c) { c = max(c, vec3(0.0)); return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c)); }\n#endif\n");
        return kopf + s + "\n//ECKE\n";
    }

    /// <summary>Ecken-Teil fuer Stadt, Haeuser, Gruen, Paket: Farbe mit Marken kommt aus CUSTOM0 (volle Fliesskommazahl).</summary>
    public const string EckeStadt = """
        void vertex() {
            vWelt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
            vNormale = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
            vFarbe = CUSTOM0.rgb;
        }
        """;

    /// <summary>Ecken-Teil des Instancing: der Ecken-Shader des Spiels, Lage = MODEL_MATRIX (Godot-MultiMesh).</summary>
    public static string EckeInstanz(string glsl)
    {
        var s = glsl.Replace("\r", "");
        var kopf = s[..s.IndexOf("in vec3 aOrt;", StringComparison.Ordinal)];
        kopf = string.Join("\n", kopf.Split('\n').Where(z => !z.TrimStart().StartsWith('#') && !z.TrimStart().StartsWith("precision ", StringComparison.Ordinal)));
        var rumpf = s[(s.IndexOf("void main() {", StringComparison.Ordinal) + "void main() {".Length)..];
        rumpf = rumpf[..rumpf.LastIndexOf('}')];
        rumpf = rumpf.Replace("mat4 lage = mat4(aLage0, aLage1, aLage2, aLage3);", "mat4 lage = MODEL_MATRIX;")
            .Replace("aLage3.xz", "MODEL_MATRIX[3].xz")
            .Replace("vec3 ort = aOrt;", "vec3 ort = VERTEX;")
            .Replace("vec3 farbe = aFarbe;", "vec3 farbe = CUSTOM0.rgb;")
            .Replace("gl_Position = uSichtProj * vec4(vWelt, 1.0);", "VERTEX = ort;")
            .Replace("aNormale", "NORMAL");
        var uniforms = string.Join("\n", Regex.Matches(s, @"uniform float uTanne\w+;|uniform float uLaubH;").Select(m => m.Value));
        return kopf + "\n" + uniforms + "\nvoid vertex() {" + rumpf + "}\n";
    }
}
