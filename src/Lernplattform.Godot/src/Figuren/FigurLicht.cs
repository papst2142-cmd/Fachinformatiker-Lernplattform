using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

/// <summary>
/// A 1.62.0 (P12-861 E2): Licht der Spielfigur wie die Stadt. Die Stadt zeichnet ohne Godot-Licht (eigener Shader, Licht nach der
/// Spieluhr ueber die Werte uHell/uTon/uNacht/uDunst); eine Figur mit Godot-Standardmaterial bliebe darin schwarz. Darum bekommt jedes
/// Material der Figur denselben Lichtweg wie die Flaechen der Stadt: Farbe mal (0,48 + 0,52 * Licht von schraeg oben) mal Helligkeit mal
/// Farbton der Uhr, dazu der Dunst der Ferne. Die Farbe kommt aus Textur mal Farbe des Materials (wie bisher eingefaerbt).
/// </summary>
public static class FigurLicht
{
    private const string Code = """
        // A 1.62.0: Licht der Spielfigur wie die Flaechen der Stadt (StadtFlaeche.Shader, Rechnung in Bildschirmfarben, dann linear)
        shader_type spatial;
        render_mode unshaded, cull_disabled, fog_disabled, depth_draw_opaque;
        #if CURRENT_RENDERER == RENDERER_COMPATIBILITY
        vec3 farbeLinear(vec3 c) { return max(c, vec3(0.0)); }
        #else
        vec3 farbeLinear(vec3 c) { c = max(c, vec3(0.0)); return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), c)); }
        #endif
        uniform sampler2D uBild : filter_linear_mipmap, repeat_enable;
        uniform float uMitBild = 0.0;
        uniform vec4 uFarbe = vec4(1.0);
        uniform float uHell = 0.72;
        uniform float uTonR = 1.0;
        uniform float uTonG = 1.0;
        uniform float uTonB = 1.0;
        uniform float uDunst = 0.0;
        uniform float uDunstVon = 12.0;
        uniform float uDunstBis = 28.0;
        uniform float uDunstR = 0.7;
        uniform float uDunstG = 0.8;
        uniform float uDunstB = 0.9;
        varying vec3 vNormale;
        varying highp vec3 vWelt;
        void vertex() {
            vNormale = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
            vWelt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
        }
        void fragment() {
            vec3 farbe = uFarbe.rgb;
            if (uMitBild > 0.5) { farbe *= texture(uBild, UV).rgb; }
            vec3 nn = normalize(vNormale);
            if (!FRONT_FACING) { nn = -nn; }
            vec3 licht = normalize(vec3(0.35, 0.85, 0.45));
            float d = max(dot(nn, licht), 0.0);
            vec3 aus = farbe * (0.48 + 0.52 * d) * uHell * vec3(uTonR, uTonG, uTonB);
            vec3 vomAuge = vWelt - CAMERA_POSITION_WORLD;
            float weit2 = dot(vomAuge, vomAuge);
            if (uDunst > 0.0 && weit2 > uDunstVon * uDunstVon) {
                aus = mix(aus, vec3(uDunstR, uDunstG, uDunstB), uDunst * smoothstep(uDunstVon, uDunstBis, sqrt(weit2)));
            }
            ALBEDO = farbeLinear(aus);
        }
        """;

    private static Shader? _shader;

    /// <summary>Namen der Lichtwerte, die die Figur von der Stadt (oder vom Innenraum) uebernimmt.</summary>
    public static readonly StringName[] Werte =
        ["uHell", "uTonR", "uTonG", "uTonB", "uDunst", "uDunstVon", "uDunstBis", "uDunstR", "uDunstG", "uDunstB"];

    /// <summary>Material mit dem Licht der Stadt aus einem Standardmaterial (Textur und Farbe bleiben).</summary>
    public static ShaderMaterial Aus(StandardMaterial3D mat)
    {
        _shader ??= new Shader { Code = Code };
        var m = new ShaderMaterial { Shader = _shader, ResourceName = mat.ResourceName };
        var f = mat.AlbedoColor;
        m.SetShaderParameter("uFarbe", new Vector4(f.R, f.G, f.B, 1f));
        if (mat.AlbedoTexture is { } tex)
        {
            m.SetShaderParameter("uBild", tex);
            m.SetShaderParameter("uMitBild", 1f);
        }
        return m;
    }
}
