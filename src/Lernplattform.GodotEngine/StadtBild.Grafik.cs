using System.Globalization;
using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Weisungen GP-05/06/07: Varianten V1/V2/V3 und Grafik-Menue.
/// <list type="bullet">
/// <item>V1 "gleich wie heute": Helligkeit wie das Spiel im dunklen Design (das Spiel dunkelt alle Flaechen ausser Schnee auf
/// 72 %, <c>StadtFlaeche.Rechnen</c>: <c>uHell = (dunkel ? 0.72 : 1) * Hell</c>; Ursache der Funde F1 Gehweg und F2 Fassade),
/// Dunst wie im Spiel (Staerke 0,6 ab 12 bis 28, Farbe = Himmel gemischt mit dem Tag-Himmel nach B-12) und Hintergrund
/// in dieser Himmelsfarbe.</item>
/// <item>V2 "Godot wie gezeichnet": Stand GP-02 unveraendert (volle Helligkeit, kein Dunst).</item>
/// <item>V3 "Godot kann mehr": V2 plus Godot-Merkmale, je einzeln schaltbar: Sonnenschatten (v3/sonne.gdshaderinc),
/// Leuchten (Glow), Nebel; dazu fuer alle Varianten Kantenglaettung, Aufloesung, Texturfilter, Sichtweite.</item>
/// </list>
/// </summary>
public partial class StadtBild
{
    /// <summary>Hintergrund des Standard-Designs der Lernplattform (Farbwelt "violett", dunkel: bg #120A24).</summary>
    private static readonly Color HimmelTag = new(0.73f, 0.85f, 0.95f);

    private protected const float DunkelFaktor = 0.72f, DunstStaerke = 0.6f, DunstVon = 12f, DunstBis = 28f;

    private protected readonly Grafik _g = new();
    private protected Shader? _stadtShader, _instanzShader;
    private protected readonly HashSet<ShaderMaterial> _instanzMaterialien = [];
    private protected readonly List<GeometryInstance3D> _koerper = [];
    private protected DirectionalLight3D _sonne = null!;
    private protected PanelContainer _menue = null!;
    private readonly Dictionary<string, OptionButton> _wahl = [];
    private bool _menueSetzen;

    private protected void SonneBauen()
    {
        // Sonne von Suedwesten, 50 Grad hoch (nur V3; die Stadt-Datei von Stadt 1 hat kein eigenes Sonnenlicht)
        _sonne = new DirectionalLight3D { RotationDegrees = new Vector3(-50f, -135f, 0f), Visible = false, ShadowBias = 0.05f, ShadowNormalBias = 3.0f, ShadowBlur = 1.5f };
        // GP-08 Fund V3-1: die niedrige Kante des Gehwegs warf mit Normal-Bias 1 einen duennen Schatten, den die
        // Schattenkarte als Saegezahn zeichnete; Normal-Bias 3 hebt so flache Stufen auf, Haeuser und Laternen bleiben
        AddChild(_sonne);
    }

    private static Shader LichtShader(Shader s)
    {
        var code = s.Code.Replace("render_mode unshaded, cull_disabled, fog_disabled, depth_draw_opaque;",
            "render_mode cull_disabled, depth_draw_opaque, ambient_light_disabled, specular_disabled;");
        return new Shader { Code = code + "\n#include \"res://v3/sonne.gdshaderinc\"\n" };
    }

    private readonly Dictionary<(Shader, int), Shader> _probeShader = [];
    private readonly Dictionary<Shader, Shader> _lichtShader = [];

    private Shader Licht(Shader basis)
    {
        if (!_lichtShader.TryGetValue(basis, out var s))
        {
            s = LichtShader(basis);
            _lichtShader[basis] = s;
        }
        return s;
    }

    /// <summary>Shader-Proben, die nicht greifen (gesuchter Text fehlt im erzeugten Shader); der Bericht nennt sie, damit kein
    /// Fall still wie die Grundlage misst.</summary>
    private protected readonly SortedSet<string> _probeFehlt = new(StringComparer.Ordinal);

    /// <summary>GP-15: Abwandlung des Spiel-Shaders nur fuer die Kostenmessung (Spielbild bleibt unveraendert). Jede Abwandlung
    /// ersetzt einen festen Text; fehlt er, bleibt der Shader wie im Spiel und der Fall steht im Bericht als nicht angewandt.</summary>
    private Shader ProbeShader(Shader basis, int probe)
    {
        if (_probeShader.TryGetValue((basis, probe), out var fertig))
        {
            return fertig;
        }
        var code = basis.Code;
        const string Kopf = "render_mode unshaded, cull_disabled, fog_disabled, depth_draw_opaque;";
        string? neu = probe switch
        {
            1 => "shader_type spatial;\n" + Kopf + "\nvoid fragment() { ALBEDO = vec3(0.45, 0.47, 0.5); }\n",
            // GP-15 1c: Einheitsfarbe plus EIN Abruf aus derselben Textur-Schicht wie der Boden (gleicher Filter, gleiche Kachelung)
            6 => "shader_type spatial;\n" + Kopf + "\nuniform sampler2DArray uTexFarbe : filter_linear_mipmap_anisotropic, repeat_enable;\nvarying highp vec3 vWelt;\n"
                + "void vertex() { vWelt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }\nvoid fragment() { ALBEDO = texture(uTexFarbe, vec3(vWelt.xz / 0.6, 0.0)).rgb; }\n",
            2 => Ersetzen(code, Kopf, Kopf + "\n#define OHNE_TEX"),
            3 => Ersetzen(code, "float tg = tiefeGewicht(vWelt);", "float tg = 0.0;"),
            4 => Ersetzen(code, "#define JZ 3", "#define JZ 1"),
            7 => Ersetzen(code, "if (uSchattenAn > 0.5 && ", "if (false && "),
            5 => Ersetzen(code, "vec3 farbeLinear(vec3 c) { c = max(c, vec3(0.0)); return mix(", "vec3 farbeLinear(vec3 c) { return max(c, vec3(0.0)); }\nvec3 farbeLinearAlt(vec3 c) { c = max(c, vec3(0.0)); return mix("),
            _ => null,
        };
        if (neu is null || (probe is 1 or 6 && !code.Contains(Kopf, StringComparison.Ordinal)))
        {
            // Die Proben messen den Boden: nennen, wenn der Shader des Bodens (voll oder Teil Boden) nicht abgewandelt wurde
            if (IstBodenShader(basis))
            {
                _probeFehlt.Add(probe + (basis == _stadtTeile[1] || basis == _stadtOrig[1] || basis == _stadtFest[0][1] || basis == _stadtFest[1][1] ? " (Stadt-Shader Teil Boden)" : " (Stadt-Shader voll)"));
            }
            neu = code;
        }
        var s = new Shader { Code = neu };
        _probeShader[(basis, probe)] = s;
        return s;
    }

    private protected readonly HashSet<ShaderMaterial> _bodenMaterialien = [];

    /// <summary>GP-23: Zeichenrang des grossen Bodens und der Fernkaesten (Godot: Material.RenderPriority wirkt auch auf
    /// undurchsichtige Netze; 1 = nach den anderen). Am PC (lavapipe, Kosten "alles") 36,4 -> 31,9 ms; Gegenprobe --boden-zuerst.</summary>
    private int BodenPrio => _g.BodenZuerst ? 0 : 1;

    private static string? Ersetzen(string code, string alt, string neu) =>
        code.Contains(alt, StringComparison.Ordinal) ? code.Replace(alt, neu, StringComparison.Ordinal) : null;

    /// <summary>Alle Einstellungen auf Viewport, Kamera, Shader, Sonne und Umgebung legen.</summary>
    private protected void GrafikAnwenden()
    {
        var vp = GetViewport();
        vp.Scaling3DScale = _g.Aufloesung / 100f;
        vp.Scaling3DMode = _g.Fsr ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear;
        vp.Msaa3D = _g.Kanten switch { 3 => Viewport.Msaa.Msaa2X, 4 => Viewport.Msaa.Msaa4X, _ => Viewport.Msaa.Disabled };
        vp.ScreenSpaceAA = _g.Kanten switch { 1 => Viewport.ScreenSpaceAAEnum.Fxaa, 2 => Viewport.ScreenSpaceAAEnum.Smaa, _ => Viewport.ScreenSpaceAAEnum.Disabled };
        vp.AnisotropicFilteringLevel = (Viewport.AnisotropicFiltering)Math.Clamp(_g.Filter, 0, 4);
        _kamera.Far = _g.Sicht;
        KachelnAnwenden(true);
        var v3 = _g.Variante == 3;
        if (_stadtShader is not null && _instanzShader is not null)
        {
            var gewechselt = 0;
            foreach (var m in _materialien)
            {
                var teil = _g.OhneTeile || !_matTeil.TryGetValue(m, out var t) ? 0 : t;
                var basis = ShaderFuer(_instanzMaterialien.Contains(m), teil, _bewegtMaterialien.Contains(m));
                var soll = v3 ? Licht(basis) : basis;
                if (!v3 && _g.ShaderProbe > 0)
                {
                    soll = ProbeShader(soll, _g.ShaderProbe);
                }
                // GP-22: auch die Fassungen mit Uniform (Gegenproben) bekommen den Normal-Map-Schalter wie im Spiel
                m.SetShaderParameter("uTiefeAn", _g.NormalMaps ? 1f : 0f);
                m.RenderPriority = _bodenMaterialien.Contains(m) ? BodenPrio : 0;
                if (m.Shader != soll)
                {
                    m.Shader = soll;
                    gewechselt++;
                }
            }
            GD.Print(string.Create(CultureInfo.InvariantCulture,
                $"Shader je Material: volles Programm {_materialien.Count(m => m.Shader == ShaderFuer(false, 0) || m.Shader == ShaderFuer(true, 0))} von {_materialien.Count}, gewechselt {gewechselt}"));
        }
        _sonne.Visible = v3;
        var schatten = v3 && _g.Schatten > 0;
        _schattenAn = schatten;
        _sonne.ShadowEnabled = schatten;
        if (schatten)
        {
            var hoch = _g.Schatten == 2;
            _sonne.DirectionalShadowMode = hoch ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Orthogonal;
            _sonne.DirectionalShadowMaxDistance = hoch ? 40f : 20f;
            RenderingServer.DirectionalShadowAtlasSetSize(hoch ? 4096 : 2048, true);
            RenderingServer.DirectionalSoftShadowFilterSetQuality(hoch ? RenderingServer.ShadowQuality.SoftLow : RenderingServer.ShadowQuality.SoftVeryLow);
        }
        foreach (var k in _koerper)
        {
            k.CastShadow = schatten ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        }
        var env = _umgebung.Environment;
        env.GlowIntensity = 1.5f;
        env.GlowStrength = 1.0f;
        env.GlowBloom = 0f;
        env.GlowHdrThreshold = 0.5f;
        env.GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive;
        env.FogEnabled = v3 && _g.Nebel && !_ohneDunst;
        // Nebel nach Abstand (wie der Dunst des Spiels: nah nichts, ab 12 zunehmend, an der Sichtweite voll)
        env.FogMode = Godot.Environment.FogModeEnum.Depth;
        env.FogDensity = 1f;
        env.FogDepthBegin = 12f;
        env.FogDepthEnd = _g.Sicht;
        env.FogDepthCurve = 1f;
        env.FogSkyAffect = 0f;
        env.FogAerialPerspective = 0f;
        env.AmbientLightSource = Godot.Environment.AmbientSource.Disabled;
        env.ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled;
        LichtSetzen();
        GD.Print("Grafik: " + _g.Zeile());
    }

    private static readonly StringName NameHell = "uHell", NameTag = "uTag", NameTonR = "uTonR", NameTonG = "uTonG", NameTonB = "uTonB",
        NameNacht = "uNacht", NameDunst = "uDunst", NameDunstVon = "uDunstVon", NameDunstBis = "uDunstBis", NameDunstR = "uDunstR",
        NameDunstG = "uDunstG", NameDunstB = "uDunstB", NameSonneStaerke = "uSonneStaerke";

    /// <summary>Licht je Variante (V1 wie das Spiel im dunklen Design, V2/V3 wie gezeichnet) und Sonnenstaerke in V3.</summary>
    private protected void LichtSetzen()
    {
        Ereignis(TaktEreignis.Licht);
        if (_d is null)
        {
            return;
        }
        // P3 (P12-790 C2 = a): im Spiel nach der Spieluhr (Haupt.Bewegt.cs, LichtUhr), sonst Knopf/Messlauf (_minute)
        var l = _lichtSpiel ?? _d.LichtUm(_minute);
        var himmel = new Color(l[5], l[6], l[7]);
        // GP-08 Fund V2/V3-2: V3 nimmt die Abdunklung je Flaeche von V1 (Gehweg erkennbar), nur Godot-Merkmale dazu
        var v1 = _g.Variante != 2;
        var dunst = !_ohneDunst && (_g.Variante == 1 || (_g.Variante == 3 && !_g.Nebel));
        // wie StadtFlaeche.Rechnen nach B-12 (Nico: Tag-Himmel immer hellblau): Himmel nach Tagesanteil mit dem Tag-Himmel
        // von Tageslicht.Tag (0,73/0,85/0,95) gemischt, nicht mehr mit dem Hintergrund der Farbwelt (GP-31 F1)
        var tagAnteil = Math.Clamp((l[0] - 0.42f) / 0.58f, 0f, 1f);
        var hv = himmel.Lerp(HimmelTag, tagAnteil);
        // A 1.58.1 (P12-814 Punkt 1 (2)): Namen einmal angelegt (StringName); vorher legte jeder Aufruf aus dem Text einen neuen an
        foreach (var m in _materialien)
        {
            m.SetShaderParameter(NameHell, (v1 ? DunkelFaktor : 1f) * l[0]);
            m.SetShaderParameter(NameTag, l[0]);
            m.SetShaderParameter(NameTonR, l[1]);
            m.SetShaderParameter(NameTonG, l[2]);
            m.SetShaderParameter(NameTonB, l[3]);
            m.SetShaderParameter(NameNacht, l[4]);
            m.SetShaderParameter(NameDunst, dunst ? DunstStaerke : 0f);
            m.SetShaderParameter(NameDunstVon, DunstVon);
            m.SetShaderParameter(NameDunstBis, DunstBis);
            m.SetShaderParameter(NameDunstR, hv.R);
            m.SetShaderParameter(NameDunstG, hv.G);
            m.SetShaderParameter(NameDunstB, hv.B);
            m.SetShaderParameter(NameSonneStaerke, 0.45f * tagAnteil);
        }
        // Leuchten nur nachts: am Tag ist der Schnee so hell wie eine Lampe (ohne HDR-Lampen wuerde alles leuchten)
        _umgebung.Environment.GlowEnabled = _g.Variante == 3 && _g.Leuchten && l[4] > 0.5f;
        var grund = v1 ? hv : himmel;
        _umgebung.Environment.BackgroundColor = grund;
        _umgebung.Environment.FogLightColor = grund;
    }

    // ---------- Menue "Grafik" ----------

    private protected void MenueBauen(CanvasLayer ebene)
    {
        _menue = new PanelContainer { Position = new Vector2(12, 150), Visible = false };
        ebene.AddChild(_menue);
        var spalten = new VBoxContainer();
        _menue.AddChild(spalten);
        var raster = new GridContainer { Columns = 2 };
        spalten.AddChild(raster);
        void Zeile(string name, string titel, IEnumerable<string> werte, Action<int> wenn)
        {
            raster.AddChild(new Label { Text = titel });
            var o = new OptionButton { CustomMinimumSize = new Vector2(330, 56), FocusMode = Control.FocusModeEnum.None };
            foreach (var w in werte)
            {
                o.AddItem(w);
            }
            o.ItemSelected += i =>
            {
                if (_menueSetzen)
                {
                    return;
                }
                wenn((int)i);
                _g.Bereinigen();
                _g.Speichern();
                GrafikAnwenden();
                MenueZeigen();
            };
            raster.AddChild(o);
            _wahl[name] = o;
        }
        Zeile("variante", "Variante", Grafik.VariantenNamen.Skip(1), i => { _g.Variante = i + 1; _g.Voreinstellung(_g.Stufe == 3 ? 1 : _g.Stufe); });
        Zeile("stufe", "Voreinstellung", Grafik.StufenNamen, i => { if (i < 3) { _g.Voreinstellung(i); } });
        Zeile("schatten", "Schatten (V3)", Grafik.SchattenNamen, i => { _g.Schatten = i; _g.Stufe = 3; });
        Zeile("kanten", "Kantenglättung", Grafik.KantenNamen, i => { _g.Kanten = i; _g.Stufe = 3; });
        Zeile("aufloesung", "Auflösung", Grafik.AufloesungWahl.Select(a => a + " %"), i => { _g.Aufloesung = Grafik.AufloesungWahl[i]; _g.Stufe = 3; });
        Zeile("fsr", "Hochrechnen", ["bilinear", "FSR 1.0"], i => { _g.Fsr = i == 1; _g.Stufe = 3; });
        Zeile("leuchten", "Leuchten/Glow (V3)", ["aus", "an"], i => { _g.Leuchten = i == 1; _g.Stufe = 3; });
        Zeile("filter", "Texturfilter", Grafik.FilterNamen, i => { _g.Filter = i; _g.Stufe = 3; });
        Zeile("sicht", "Sichtweite", Grafik.SichtWahl.Select(s => s + " m"), i => { _g.Sicht = Grafik.SichtWahl[i]; _g.Stufe = 3; });
        Zeile("nebel", "Nebel (V3)", ["aus", "an"], i => { _g.Nebel = i == 1; _g.Stufe = 3; });
        Zeile("gruen", "Kleingrün", ["aus", "an"], i => { _g.Gruen = i == 1; _g.Stufe = 3; });
        Zeile("normalmaps", "Normal-Maps", ["aus", "an"], i => { _g.NormalMapsAn = i == 1; _g.Stufe = 3; });
        var koennen = new Label { Text = Grafik.KoennenText() + "\nTAA, SSAO, SSIL, SSR, SDFGI gibt es nur im Renderer Forward+ (nicht für Handys).", AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(560, 0) };
        spalten.AddChild(koennen);
        MenueZeigen();
    }

    private protected void MenueZeigen()
    {
        _menueSetzen = true;
        _wahl["variante"].Selected = _g.Variante - 1;
        _wahl["stufe"].Selected = _g.Stufe;
        _wahl["schatten"].Selected = _g.Schatten;
        _wahl["kanten"].Selected = _g.Kanten;
        _wahl["aufloesung"].Selected = Math.Max(0, Array.IndexOf(Grafik.AufloesungWahl, _g.Aufloesung));
        _wahl["fsr"].Selected = _g.Fsr ? 1 : 0;
        _wahl["leuchten"].Selected = _g.Leuchten ? 1 : 0;
        _wahl["filter"].Selected = _g.Filter;
        _wahl["sicht"].Selected = Math.Max(0, Array.IndexOf(Grafik.SichtWahl, _g.Sicht));
        _wahl["nebel"].Selected = _g.Nebel ? 1 : 0;
        _wahl["gruen"].Selected = _g.Gruen ? 1 : 0;
        _wahl["normalmaps"].Selected = _g.NormalMapsAn ? 1 : 0;
        var v3 = _g.Variante == 3;
        _wahl["schatten"].Disabled = !v3;
        _wahl["leuchten"].Disabled = !v3;
        _wahl["nebel"].Disabled = !v3;
        _wahl["kanten"].SetItemDisabled(1, !Grafik.KannBildschirmKanten);
        _wahl["kanten"].SetItemDisabled(2, !Grafik.KannBildschirmKanten);
        _wahl["fsr"].SetItemDisabled(1, !Grafik.KannFsr);
        _menueSetzen = false;
    }

    // ---------- Kosten je Merkmal (GP-06: "Kosten je Merkmal in ms") ----------

    /// <summary>Faelle der Kostenmessung: Grundlage V3 ohne Merkmale, 100 %, ohne Filter und Kanten; je Fall ein Merkmal dazu.</summary>
    private static (string Name, Action<Grafik> Setzen)[]? _kostenFaelle;

    /// <summary>Nur zum Pruefen am Rechner: "--kosten-nur a|b" misst Grundlage plus die Faelle, deren Name einen Teiltext enthaelt.</summary>
    private protected static (string Name, Action<Grafik> Setzen)[] KostenFaelle => _kostenFaelle ??= KostenFaelleBauen();

    private static (string Name, Action<Grafik> Setzen)[] KostenFaelleBauen()
    {
        var args = AlleArgs();
        var i = Array.IndexOf(args, "--kosten-nur");
        var nur = i >= 0 && i + 1 < args.Length ? args[i + 1].Split('|') : null;
        return [.. AlleKostenFaelle.Where((f, n) => (Grafik.KannBildschirmKanten || !(f.Name is "FXAA" or "SMAA" || f.Name.Contains("FSR", StringComparison.Ordinal)))
            && (nur is null || n == 0 || nur.Any(t => f.Name.Contains(t, StringComparison.Ordinal))))];
    }

    /// <summary>Faelle; in Compatibility fallen FXAA, SMAA und FSR weg (kann der Renderer nicht).</summary>
    private static readonly (string Name, Action<Grafik> Setzen)[] AlleKostenFaelle =
    [
        ("Grundlage (V3 ohne Merkmale, 100 %, Filter aus)", _ => { }),
        ("Schatten niedrig", g => g.Schatten = 1),
        ("Schatten hoch", g => g.Schatten = 2),
        ("Leuchten (Glow)", g => g.Leuchten = true),
        ("Nebel", g => g.Nebel = true),
        ("FXAA", g => g.Kanten = 1),
        ("SMAA", g => g.Kanten = 2),
        ("MSAA 2x", g => g.Kanten = 3),
        ("MSAA 4x", g => g.Kanten = 4),
        ("Texturfilter anisotrop 16x", g => g.Filter = 4),
        ("Aufloesung 75 % bilinear", g => g.Aufloesung = 75),
        ("Aufloesung 75 % FSR 1", g => { g.Aufloesung = 75; g.Fsr = true; }),
        // GP-10 Teilprobe: gleiche Netze wie das Spiel in V1 (Shader des Spiels), Stueck fuer Stueck dazu.
        // GP-12: wie Stufe Niedrig der Lernplattform (Netze ohne Kleingruen), aber 100 % wie die Engine-Gegenprobe von B3
        ("Teil V1: nur Boden", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; }),
        ("Teil V1: Boden + Stadtteile (Strassen, Gelaende, Fernkaesten)", g => { g.Variante = 1; g.Teil = 2; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; }),
        ("Teil V1: + Haeuser", g => { g.Variante = 1; g.Teil = 3; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; }),
        ("Teil V1: alles (+ Baeume, Laternen, Instancing)", g => { g.Variante = 1; g.Teil = 0; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; }),
        // GP-15 (Nico Lenovo: nur Boden 60 ms = Fuellrate): Untergrenze und Zerlegung des Boden-Shaders am Geraet, je 100 %
        ("Untergrenze: leere Szene (nur Himmel, keine Netze)", g => { g.Variante = 1; g.Teil = 4; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; }),
        ("Untergrenze: nur Boden, Einheitsfarbe (Fuellrate)", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.ShaderProbe = 1; }),
        ("Untergrenze: nur Boden, eine Textur (ein Abruf je Bildpunkt)", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.ShaderProbe = 6; }),
        ("Boden-Shader: nur Boden ohne Texturen", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.ShaderProbe = 2; }),
        ("Boden-Shader: nur Boden ohne Normal-Map", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.ShaderProbe = 3; }),
        ("Boden-Shader: nur Boden ohne Winter-Teile", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.ShaderProbe = 4; }),
        ("Boden-Shader: nur Boden ohne sRGB-Umrechnung (wirkt nur unter Mobile)", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.ShaderProbe = 5; }),
        ("Boden-Shader: nur Boden ohne Lichtkarte (gebackene Schatten)", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.ShaderProbe = 7; }),
        ("Boden-Shader: nur Boden 75 %", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.Aufloesung = 75; }),
        // GP-16 Gegenprobe Teilprogramme: dieselben Faelle mit dem vollen Programm fuer alle Flaechen (Stand bis A 1.53.2)
        ("Gegenprobe ohne Teilprogramme: nur Boden", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.OhneTeile = true; }),
        ("Gegenprobe ohne Teilprogramme: alles", g => { g.Variante = 1; g.Teil = 0; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.OhneTeile = true; }),
        // GP-18 Gegenprobe Abrufe sparen (rechnerisch gleiches Bild)
        ("Gegenprobe ohne Abrufe sparen: nur Boden", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.OhneSparen = true; }),
        ("Gegenprobe ohne Abrufe sparen: alles", g => { g.Variante = 1; g.Teil = 0; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.OhneSparen = true; }),
        // GP-22: Schalter als feste Werte (gleiches Bild) und Normal-Maps wie Mittel im Spiel (nur die Stufe, sonst alles wie Niedrig)
        // GP-27: Sprung APK 29 -> 31 belegen (einzige Aenderung am Programm: Schachbrett-discard entfernt)
        ("Gegenprobe mit Schachbrett-discard (Stand APK 29): nur Boden", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.MitDurch = true; }),
        ("Gegenprobe mit Schachbrett-discard (Stand APK 29): alles", g => { g.Variante = 1; g.Teil = 0; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.MitDurch = true; }),
        // GP-25/26 Entwurf (Netze aus dem Ausleser; ohne sie gleich wie Grundlage)
        ("Boden ausgeschnitten (Schere, Entwurf GP-25): nur Boden", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.Schere = true; }),
        ("Boden ausgeschnitten (Schere, Entwurf GP-25): nur Boden + Stadtteile", g => { g.Variante = 1; g.Teil = 2; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.Schere = true; }),
        ("Boden ausgeschnitten (Schere, Entwurf GP-25): alles", g => { g.Variante = 1; g.Teil = 0; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.Schere = true; }),
        ("Haeuser ohne Auflagen (Messung GP-26, Bild unvollstaendig): alles", g => { g.Variante = 1; g.Teil = 0; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.OhneAuflagen = true; }),
        ("Gegenprobe Boden zuerst zeichnen: alles", g => { g.Variante = 1; g.Teil = 0; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.BodenZuerst = true; }),
        ("Gegenprobe ohne Festwerte: nur Boden", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.OhneFestwerte = true; }),
        ("Gegenprobe ohne Festwerte: alles", g => { g.Variante = 1; g.Teil = 0; g.Stufe = 0; g.NormalMapsAn = false; g.Gruen = false; g.OhneFestwerte = true; }),
        ("Normal-Maps an (wie Mittel im Spiel): nur Boden", g => { g.Variante = 1; g.Teil = 1; g.Stufe = 1; g.NormalMapsAn = true; g.Gruen = false; }),
        ("Normal-Maps an (wie Mittel im Spiel): alles", g => { g.Variante = 1; g.Teil = 0; g.Stufe = 1; g.NormalMapsAn = true; g.Gruen = false; }),
    ];

    private protected static Grafik KostenGrundlage(Grafik g)
    {
        var k = g.Kopie();
        k.Variante = 3; k.Stufe = 3; k.Schatten = 0; k.Kanten = 0; k.Aufloesung = 100; k.Fsr = false; k.Leuchten = false; k.Filter = 0; k.Nebel = false; k.Gruen = true; k.Sicht = 60; k.NormalMapsAn = false;
        return k;
    }

    /// <summary>GP-29: ein Bild ueber 100 ms in einem Kostenfall (meist Shader-Uebersetzung) verfaelscht Mitte und Differenz.</summary>
    private const double KostenAusreisserMs = 100;

    private protected static string KostenZeile(Messung.Ergebnis e, Messung.Ergebnis grund) => KostenZeileOhneHinweis(e, grund)
        + (e.Hoechst > KostenAusreisserMs ? string.Create(CultureInfo.InvariantCulture, $" - ACHTUNG Ausreisser: hoechster Bildabstand {e.Hoechst:0} ms (ueber {KostenAusreisserMs:0} ms, Wert unsicher)") : "")
        + (grund.Hoechst > KostenAusreisserMs && !ReferenceEquals(e, grund) ? " - Grundlage hat Ausreisser, Differenz unsicher" : "");

    private static string KostenZeileOhneHinweis(Messung.Ergebnis e, Messung.Ergebnis grund) => e.GpuMitte <= 0
        ? string.Create(CultureInfo.InvariantCulture, $"Kosten {e.Name}: {Messung.Gpu(e)}, 3D Dreiecke {e.Dreiecke}, {Messung.AufrufeText(e.Aufrufe)}")
        : string.Create(CultureInfo.InvariantCulture, $"Kosten {e.Name}: GPU Mitte {e.GpuMitte:0.00} ms ({(e.GpuMitte - grund.GpuMitte):+0.00;-0.00} ms), Bildabstand Mitte {e.Mitte:0.0} ms ({(e.Mitte - grund.Mitte):+0.0;-0.0} ms), 3D Dreiecke {e.Dreiecke}, {Messung.AufrufeText(e.Aufrufe)}");
}
