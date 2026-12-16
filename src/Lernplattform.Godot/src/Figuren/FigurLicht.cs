using System;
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
    /// <summary>
    /// A 1.64.0 (Weisung P12-925 K1: "Weiss muss weiss aussehen, gelb gelb"; gemessen T-Shirt weiss #F1F5F9 -> #58595A; Weisung P12-929,
    /// Nico 14.12.2026 13:44: "jede Hautfarbe, Haarfarbe, Kleidungsfarbe soll so aussehen wie gewaehlt", also auch Haut und Haar): die Figur
    /// bekam das Licht der Flaechen der Stadt, Farbe mal (0,48 + 0,52 * Licht) mal uHell (0,72 = Abdunkeln der Stadt, Variante V1).
    /// Von vorn (Licht 0,44) blieb so von Weiss nur 0,71 * 0,72 = 0,51, im Schatten 0,35. Jetzt: Licht der Figur = Grund + Schraeg *
    /// Licht (hoechstens 1), mal uHell / Dunkel (das Abdunkeln der Stadt gilt nicht fuer die Figur, Nacht und Farbton der Uhr bleiben),
    /// zusammen hoechstens 1. Von vorn 0,91, im Schatten 0,78, von oben 1.
    /// </summary>
    public const float Grund = 0.78f, Schraeg = 0.30f, Dunkel = 0.72f;

    /// <summary>Lichtrichtung der Figur (wie die Stadt, schraeg oben).</summary>
    public static readonly Vector3 Richtung = new Vector3(0.35f, 0.85f, 0.45f).Normalized();

    /// <summary>Faktor des Lichts auf eine Farbe (wie der Shader): d = Licht auf die Flaeche (0..1), hell = uHell.</summary>
    public static float Faktor(float d, float hell) => Math.Min(Math.Min(1f, Grund + (Schraeg * d)) * hell / Dunkel, 1f);

    /// <summary>
    /// A 1.65.0 (Weisung P12-932 Fix A, Meldung B2P-45 Ursache 1: helle Haut lief ueber, Rot zuerst am Anschlag, dann Gruen, Blau
    /// blieb: gelb-weiss): kein Kanal wird mehr einzeln abgeschnitten. Liegt der hellste Kanal ueber <see cref="Knie"/>, wird die
    /// ganze Farbe so abgesenkt, dass er weich gegen 1 laeuft (Knie + (1 - Knie) * t / (1 + t), t = Ueberstand / (1 - Knie)); der
    /// Farbton (Verhaeltnis der Kanaele) bleibt, und bis zum 16-fachen Ueberstand erreicht kein Kanal 254/255. Gilt fuer alle
    /// Figurfarben (Haut, Haar, Kleidung). Darunter bleibt jede Farbe unveraendert.
    /// </summary>
    public const float Knie = 0.9f;

    /// <summary>Wie der Shader: Farbe weich unter 1 halten, Farbton bleibt (<see cref="Knie"/>).</summary>
    public static Vector3 Kappen(Vector3 c)
    {
        var m = Math.Max(c.X, Math.Max(c.Y, c.Z));
        if (m <= Knie) { return c; }
        var t = (m - Knie) / (1f - Knie);
        return c * ((Knie + ((1f - Knie) * t / (1f + t))) / m);
    }

    /// <summary>Alte Rechnung bis A 1.64.0 (Gegenprobe der Farbpruefung): (0,48 + 0,52 d) * uHell.</summary>
    public static float FaktorAlt(float d, float hell) => (0.48f + (0.52f * d)) * hell;

    private static readonly string Code = """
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
        // A 1.65.0 (Weisung P12-951 Punkt 1, Nico 16.12.2026 12:46 MEZ "Ja, Innenseite hell, Pruefung bleibt"): Rueckseiten von Stoff
        // wie Vorderseiten beleuchten (Normale nicht umdrehen; an Falten legt sich Stoff ueber sich selbst, die umgedrehte Normale zeigte
        // dort vom Licht weg: dunkler Punkt). Haut und Haar bleiben wie bisher. Echte Ueberlappung prueft FigurSelbstUeberlappung im Netz.
        uniform float uStoff = 0.0;
        varying float vStoff;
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
            vStoff = uStoff;
            vWelt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
        }
        void fragment() {
            vec3 farbe = uFarbe.rgb;
            if (uMitBild > 0.5) { farbe *= texture(uBild, UV).rgb; }
            vec3 nn = normalize(vNormale);
            if (!FRONT_FACING && vStoff < 0.5) { nn = -nn; }
            vec3 licht = normalize(vec3(0.35, 0.85, 0.45));
            float d = max(dot(nn, licht), 0.0);
            vec3 aus = farbe * min(min(1.0, FIGUR_GRUND + FIGUR_SCHRAEG * d) * uHell / FIGUR_DUNKEL, 1.0) * vec3(uTonR, uTonG, uTonB);
            // A 1.65.0 (P12-932 Fix A): Farbton halten statt Kanal abschneiden (FigurLicht.Kappen)
            float hoch = max(aus.r, max(aus.g, aus.b));
            if (hoch > FIGUR_KNIE) {
                float t = (hoch - FIGUR_KNIE) / (1.0 - FIGUR_KNIE);
                aus *= (FIGUR_KNIE + (1.0 - FIGUR_KNIE) * t / (1.0 + t)) / hoch;
            }
            vec3 vomAuge = vWelt - CAMERA_POSITION_WORLD;
            float weit2 = dot(vomAuge, vomAuge);
            if (uDunst > 0.0 && weit2 > uDunstVon * uDunstVon) {
                aus = mix(aus, vec3(uDunstR, uDunstG, uDunstB), uDunst * smoothstep(uDunstVon, uDunstBis, sqrt(weit2)));
            }
            ALBEDO = farbeLinear(aus);
        }
        """.Replace("FIGUR_GRUND", Zahl(Grund), StringComparison.Ordinal).Replace("FIGUR_SCHRAEG", Zahl(Schraeg), StringComparison.Ordinal)
        .Replace("FIGUR_DUNKEL", Zahl(Dunkel), StringComparison.Ordinal).Replace("FIGUR_KNIE", Zahl(Knie), StringComparison.Ordinal);

    private static string Zahl(float x) => x.ToString("0.0###", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// E3 (Leute, <see cref="FigurZusammen"/>): dieselbe Rechnung fuer ein zusammengelegtes Netz. Die Textur liegt in einer Kachel des
    /// Atlas (Rechteck in CUSTOM0, Kachel-Wiederholung wie repeat), die Farbe der Flaeche durch FigurZusammen.EckTeiler in der Eckfarbe.
    /// </summary>
    private static readonly string AtlasCode = Code
        .Replace("uniform sampler2D uBild : filter_linear_mipmap, repeat_enable;", "uniform sampler2D uBild : filter_linear_mipmap, repeat_disable;\n        varying vec4 vKachel;\n        varying vec3 vEck;", StringComparison.Ordinal)
        .Replace("vWelt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;", "vWelt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;\n            vKachel = CUSTOM0;\n            vStoff = (COLOR.a > 0.9 || COLOR.a < 0.4) ? 1.0 : 0.0;\n            vEck = COLOR.rgb * " + Zahl(FigurZusammen.EckTeiler) + ";", StringComparison.Ordinal)
        .Replace("if (uMitBild > 0.5) { farbe *= texture(uBild, UV).rgb; }",
            "vec2 f = mix(fract(UV), UV, step(vec2(0.0), UV) * step(UV, vec2(1.0)));\n            farbe = vEck * textureGrad(uBild, vKachel.xy + (f * vKachel.zw), dFdx(UV) * vKachel.zw, dFdy(UV) * vKachel.zw).rgb;", StringComparison.Ordinal);

    /// <summary>
    /// E3 Wartende: das Atlas-Programm fuer viele Stuecke in einem Aufruf (MultiMesh). Je Stueck in INSTANCE_CUSTOM die Stelle der
    /// Wahl von Haut (r), Haarfarbe (g) und Oberteil (b), je (Stelle + 0,5) / 8; die Eckfarbe der Bereiche Haut/Haar/Oberteil
    /// (Alpha, <see cref="FigurZusammen.Bereich"/>) wird mit der Farbe der Wahl malgenommen.
    /// </summary>
    private static readonly string WartendCode = AtlasCode
        .Replace("varying vec3 vEck;", "varying vec3 vEck;\n        uniform vec3 uHaut[4];\n        uniform vec3 uHaar[5];\n        uniform vec3 uOben[5];", StringComparison.Ordinal)
        .Replace("vEck = COLOR.rgb * " + Zahl(FigurZusammen.EckTeiler) + ";", "vEck = COLOR.rgb * " + Zahl(FigurZusammen.EckTeiler) + ";\n            if (COLOR.a < 0.9) {\n                vEck *= COLOR.a > 0.6 ? uHaut[clamp(int(INSTANCE_CUSTOM.r * 8.0), 0, 3)] : COLOR.a > 0.4 ? uHaar[clamp(int(INSTANCE_CUSTOM.g * 8.0), 0, 4)] : uOben[clamp(int(INSTANCE_CUSTOM.b * 8.0), 0, 4)];\n            }", StringComparison.Ordinal);

    private static Shader? _shader;
    private static Shader? _atlasShader;
    private static Shader? _wartendShader;

    /// <summary>Material der Wartenden (<see cref="WartendCode"/>) mit Atlas und den Farben je Wahl (Haut 4, Haarfarbe 5, Oberteil 5).</summary>
    public static ShaderMaterial WartendMaterial(Texture2D atlas, Vector3[] haut, Vector3[] haar, Vector3[] oben)
    {
        _wartendShader ??= new Shader { Code = WartendCode };
        var m = new ShaderMaterial { Shader = _wartendShader, ResourceName = "wartend_atlas" };
        m.SetShaderParameter("uBild", atlas);
        m.SetShaderParameter("uHaut", haut);
        m.SetShaderParameter("uHaar", haar);
        m.SetShaderParameter("uOben", oben);
        return m;
    }

    /// <summary>Material fuer ein zusammengelegtes Netz (<see cref="FigurZusammen"/>) mit dem Atlas.</summary>
    public static ShaderMaterial AtlasMaterial(Texture2D atlas)
    {
        _atlasShader ??= new Shader { Code = AtlasCode };
        var m = new ShaderMaterial { Shader = _atlasShader, ResourceName = "figur_atlas" };
        m.SetShaderParameter("uBild", atlas);
        return m;
    }

    /// <summary>Namen der Lichtwerte, die die Figur von der Stadt (oder vom Innenraum) uebernimmt.</summary>
    public static readonly StringName[] Werte =
        ["uHell", "uTonR", "uTonG", "uTonB", "uDunst", "uDunstVon", "uDunstBis", "uDunstR", "uDunstG", "uDunstB"];

    /// <summary>Material mit dem Licht der Stadt aus einem Standardmaterial (Textur und Farbe bleiben).</summary>
    public static ShaderMaterial Aus(StandardMaterial3D mat, bool stoff = false)
    {
        _shader ??= new Shader { Code = Code };
        var m = new ShaderMaterial { Shader = _shader, ResourceName = mat.ResourceName };
        var f = mat.AlbedoColor;
        m.SetShaderParameter("uStoff", stoff ? 1f : 0f);
        m.SetShaderParameter("uFarbe", new Vector4(f.R, f.G, f.B, 1f));
        if (mat.AlbedoTexture is { } tex)
        {
            m.SetShaderParameter("uBild", tex);
            m.SetShaderParameter("uMitBild", 1f);
        }
        return m;
    }
}
