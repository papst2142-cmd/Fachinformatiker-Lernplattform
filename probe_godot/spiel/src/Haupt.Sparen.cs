using Godot;

namespace GodotProbe;

/// <summary>
/// GP-18 Punkt 1 (Nico Lenovo: Texturarbeit des Boden-Shaders kostet rund 17 ms): Texturabrufe, deren Ergebnis fuer den
/// Bildpunkt nicht zaehlt, nicht mehr ausfuehren. Jede Aenderung ist rechnerisch gleich (mix(a, b, 0) = a), das Bild bleibt
/// gleich (Beleg: Fotos vorher/nachher pixelgleich). Gegenprobe: <see cref="Grafik.OhneSparen"/> nimmt die Shader wie erzeugt.
/// <list type="number">
/// <item>Normal-Map: der zweite Abruf (Rand-Textur st2) nur, wenn wirklich gemischt wird (misch &gt; 0); sonst war st2 = st.</item>
/// <item>Rand-Mischung: der Abruf der Aussen-Textur nur, wenn misch &gt; 0 (misch haengt nur an der inneren Textur).</item>
/// <item>Winter-Strasse: der Schnee-Abruf nur, wenn Schnee deckt (cov &gt; 0; auf der Strasse meist 0).</item>
/// </list>
/// </summary>
public partial class Haupt
{
    private readonly Shader[] _stadtOrig = new Shader[4], _instanzOrig = new Shader[4];
    private int _sparenGefunden = -1;

    private static readonly (string Alt, string Neu)[] Sparen =
    [
        ("vec2 t2 = (mix(texture(uTexTiefe, st).rg, texture(uTexTiefe, st2).rg, misch) * 2.0 - 1.0) * tg;",
         "vec2 tz = texture(uTexTiefe, st).rg; if (misch > 0.0) { tz = mix(tz, texture(uTexTiefe, st2).rg, misch); } vec2 t2 = (tz * 2.0 - 1.0) * tg;"),
        ("""
            vec3 tex2 = texture(uTexFarbe, st2).rgb;
            float stein = dot(tex, vec3(0.333));
            misch = clamp((anteil - 0.5) * 2.4 + 0.5 - (stein - 0.45) * 1.6, 0.0, 1.0);
            tex = mix(tex, tex2, misch);
""",
         """
            float stein = dot(tex, vec3(0.333));
            misch = clamp((anteil - 0.5) * 2.4 + 0.5 - (stein - 0.45) * 1.6, 0.0, 1.0);
            if (misch > 0.0) { vec3 tex2 = texture(uTexFarbe, st2).rgb; tex = mix(tex, tex2, misch); }
"""),
        ("""
            vec3 sf = texture(uTexFarbe, vec3(uv / (uKachel[cSchneeBoden] * uMeter), float(cSchneeBoden))).rgb;
            float fleck = texture(uTexFarbe, vec3(uv / (uKachel[cSchneeBoden] * uMeter * 3.7), float(cSchneeBoden))).r;
            float cov = basis == cGehweg ? 0.8 + 0.15 * smoothstep(0.4, 0.7, fleck) : 0.3 * smoothstep(0.55, 0.8, fleck);
            tex = mix(tex, basis == cStrasse ? sf * vec3(0.78, 0.76, 0.74) : sf, cov);
""",
         """
            float fleck = texture(uTexFarbe, vec3(uv / (uKachel[cSchneeBoden] * uMeter * 3.7), float(cSchneeBoden))).r;
            float cov = basis == cGehweg ? 0.8 + 0.15 * smoothstep(0.4, 0.7, fleck) : 0.3 * smoothstep(0.55, 0.8, fleck);
            if (cov > 0.0) { vec3 sf = texture(uTexFarbe, vec3(uv / (uKachel[cSchneeBoden] * uMeter), float(cSchneeBoden))).rgb; tex = mix(tex, basis == cStrasse ? sf * vec3(0.78, 0.76, 0.74) : sf, cov); }
"""),
    ];

    /// <summary>Spar-Fassung eines Shaders; zaehlt, wie viele der Ersetzungen im Stadt-Shader (voll) greifen.</summary>
    private Shader SparShader(Shader s, bool zaehlen)
    {
        var code = s.Code.Replace("\r", "", StringComparison.Ordinal);
        var n = 0;
        foreach (var (alt, neu) in Sparen)
        {
            var a = alt.Replace("\r", "", StringComparison.Ordinal);
            if (code.Contains(a, StringComparison.Ordinal))
            {
                code = code.Replace(a, neu.Replace("\r", "", StringComparison.Ordinal), StringComparison.Ordinal);
                n++;
            }
        }
        if (zaehlen)
        {
            _sparenGefunden = n;
        }
        return n == 0 ? s : new Shader { Code = code };
    }

    /// <summary>Nach TeileLaden: Originale merken, Teile durch die Spar-Fassung ersetzen.</summary>
    private void SparenLaden()
    {
        for (var t = 0; t < 4; t++)
        {
            _stadtOrig[t] = _stadtTeile[t];
            _instanzOrig[t] = _instanzTeile[t];
            _stadtTeile[t] = SparShader(_stadtTeile[t], t == 0);
            _instanzTeile[t] = SparShader(_instanzTeile[t], false);
        }
        GD.Print("GPBERICHT " + SparZeile());
    }

    private string SparZeile() => $"Abrufe sparen (GP-18, rechnerisch gleich): {_sparenGefunden} von {Sparen.Length} Stellen im Stadt-Shader ersetzt"
        + (_sparenGefunden == Sparen.Length ? "" : " (FEHLT: nicht alle gefunden)");
}
