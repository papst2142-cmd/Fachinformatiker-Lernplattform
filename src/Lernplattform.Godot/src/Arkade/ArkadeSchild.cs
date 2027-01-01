using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Steuerungshinweis als leuchtende Tafel IN der Spielwelt (Nico 24.12.2026: keine eingeblendeten Fenster). Zeigt je Zeile einen Text und die
/// Tasten dazu, passend zum Geraet, das gerade benutzt wird, und zur echten Belegung. Vorderseite nach +Z, Ursprung = Boden unter der Mitte.
/// Die Tafel ist EIN Rechteck in der Welt (<see cref="Bauen"/>): ein Zeichenaufruf, zwei Dreiecke und ein Gestell. Was darauf steht, rechnet die Grafikkarte nur bei
/// einer Aenderung einmal in Godots <see cref="DrawableTexture2D"/> (Weisung ARK-144), danach kostet die Tafel so viel wie ein fertiges Bild. Es gibt dafuer keinen
/// Knoten, keine Malflaeche und kein Zuruecklesen: das war der Weg, auf dem Godot abstuerzte (ARK-121, ARK-137).
/// </summary>
public sealed partial class ArkadeSchild : Node3D
{
    /// <param name="Text">Was man tut, z. B. „Springen“. Leer = nur die kleine Zeile, ohne Platz darueber.</param>
    /// <param name="Aufgaben">Aufgaben aus <see cref="ArkadeBelegung"/>, deren Tasten daneben stehen (leer = nur Text).</param>
    /// <param name="Klein">Zweite, kleinere Zeile.</param>
    public sealed record Zeile(string Text, IReadOnlyList<string> Aufgaben, string Klein = "");

    /// <summary>
    /// Ein Schriftzeichen einer gemalten Tafel: Ort in Bildpunkten, Farbe, Schrift, Groesse und Nummer des Zeichens bei Godots Schrift (daraus die Seite im Schriftbild)
    /// und dort Ecke (x, y) und Bildpunkte je Bildpunkt der Tafel (z).
    /// </summary>
    public readonly record struct Schriftzeichen(Rect2 Wo, Color Farbe, Rid Schrift, Vector2I Groesse, long Glyphe, Vector3 Bildort);

    /// <summary>
    /// Eine fertig gemalte Tafel fuer die Selbstpruefung eines Spiels: Bild, Masse, Schriftzeichen, Formen, Grund- und Rahmenfarbe, Groesse des Schriftbilds und
    /// Breite seines Abstandsfelds (wie die Rechnung sie bekommt).
    /// </summary>
    public sealed record Gemalt(DrawableTexture2D Bild, Vector2I Mass, IReadOnlyList<Schriftzeichen> Zeichen, IReadOnlyList<Rect2> Formen, Color Grund, Color Rahmen,
        float Schriftbild, float Reichweite);

    /// <summary>
    /// Meldet jede fertig gemalte Tafel (Weisung ARK-157 F2: Selbstpruefung liest sie einmal zurueck). Ohne Empfaenger kostet es nichts; wer sich anmeldet, meldet sich
    /// beim Verlassen wieder ab.
    /// </summary>
    public static event Action<Gemalt>? Bemalt;

    private const float JeMeter = 160, Rand = 0.2f, Hoch = 0.72f, HochKlein = 0.42f;
    private readonly ArkadeGeraet _geraet = null!;
    private readonly IReadOnlyList<Zeile> _zeilen = [];
    private readonly MeshInstance3D _bild = null!;
    private readonly float _breite;

    private static float HochText(Zeile z) => z.Text.Length > 0 ? Hoch : 0;

    /// <summary>Was die Tafel gerade zeigt, ueber alle Zeilen (fuer Proben).</summary>
    public IReadOnlyList<ArkadeZeichen> Gezeigt { get; private set; } = [];

    public ArkadeSchild()
    {
    }

    /// <param name="unterkante">Abstand der Tafel vom Boden, damit die Figur davor frei bleibt.</param>
    public ArkadeSchild(ArkadeGeraet geraet, IReadOnlyList<Zeile> zeilen, float breite = 4.6f, float unterkante = 2.2f)
    {
        (_geraet, _zeilen, _breite) = (geraet, zeilen, breite);
        var groesse = Groesse(zeilen, breite);
        var mitte = unterkante + (groesse.Y / 2);
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        void Kasten(Vector3 ort, Vector3 mass) => st.AppendFrom(ArkadeFesthalten.Halten(new BoxMesh { Size = mass }), 0, new(Basis.Identity, ort));
        Kasten(new(0, mitte, -0.08f), new(groesse.X + 0.16f, groesse.Y + 0.16f, 0.12f));
        foreach (var s in new[] { -1, 1 })
        {
            Kasten(new(s * groesse.X * 0.36f, unterkante / 2, -0.08f), new(0.12f, unterkante, 0.1f));
            Kasten(new(s * groesse.X * 0.36f, 0.04f, 0), new(0.3f, 0.08f, 0.5f));
        }
        AddChild(new MeshInstance3D { Name = "Gestell", Mesh = ArkadeFesthalten.Halten(st.Commit()), MaterialOverride = ArkadeFesthalten.Halten(new StandardMaterial3D { AlbedoColor = new("2a3654"), Roughness = 0.6f, Metallic = 0.3f }) });
        // das Netz hat schon jetzt seine Groesse: Spiele kopieren „Bild“ fuer eine dunkle Tafel, bevor das Schild im Baum haengt
        _bild = new MeshInstance3D { Name = "Bild", Mesh = ArkadeFesthalten.Halten(new QuadMesh { Size = groesse }), Position = new(0, mitte, 0) };
        AddChild(_bild);
    }

    public override void _EnterTree()
    {
        if (_geraet is not null)
        {
            _geraet.Gewechselt += Beschriften;
            ArkadeEingabe.Umbelegt += Beschriften;
            Beschriften();
        }
    }

    public override void _ExitTree()
    {
        if (_geraet is not null)
        {
            _geraet.Gewechselt -= Beschriften;
            ArkadeEingabe.Umbelegt -= Beschriften;
        }
    }

    private void Beschriften()
    {
        List<ArkadeZeichen> jetzt = [.. _zeilen.SelectMany(z => Zeichen(z, _geraet.Jetzt))];
        if (_bild.Mesh is not ArrayMesh || !jetzt.SequenceEqual(Gezeigt))
        {
            Gezeigt = jetzt;
            _bild.Mesh = ArkadeFesthalten.Halten(Bauen(_zeilen, _geraet.Jetzt, _breite));
        }
    }

    /// <summary>Breite und Hoehe der Tafel in Metern.</summary>
    public static Vector2 Groesse(IReadOnlyList<Zeile> zeilen, float breite) =>
        new(breite, (2 * Rand) + zeilen.Sum(z => HochText(z) + (z.Klein.Length > 0 ? HochKlein : 0)));

    /// <summary>
    /// Die Tafel als Netz mit fertigem Stoff, Mitte im Ursprung, Vorderseite nach +Z: ein Zeichenaufruf.
    /// </summary>
    /// <param name="nebel">Der Nebel der Welt gilt auch fuer die Tafel.</param>
    /// <param name="dahinter">Einfarbige Flaechen hinter der Tafel (Rahmen, Pfosten) in Metern, y nach oben, die hinterste zuerst; sie gehoeren zum selben Aufruf, je zwei Dreiecke.</param>
    public static ArrayMesh Bauen(IReadOnlyList<Zeile> zeilen, ArkadeGeraet.Art art, float breite, bool nebel = true, IReadOnlyList<(Rect2 Wo, Color Farbe)>? dahinter = null)
    {
        var tafel = new Tafel(Groesse(zeilen, breite) * JeMeter);
        foreach (var (wo, farbe) in dahinter ?? [])
        {
            tafel.Hinten(wo, farbe);
        }
        tafel.Sammeln(zeilen, art);
        return tafel.Fertig(nebel);
    }

    /// <summary>„Stick“ fuer links und rechts nur einmal, eine Taste darf doppelt stehen (zweimal druecken).</summary>
    private static List<ArkadeZeichen> Zeichen(Zeile z, ArkadeGeraet.Art art)
    {
        var zeichen = z.Aufgaben.SelectMany(a => ArkadeEingabe.Zeichen(a, art)).ToList();
        return [.. zeichen.Where((s, i) => s.Form != ArkadeZeichenForm.Wort || zeichen.IndexOf(s) == i)];
    }

    /// <summary>
    /// Die Tafel mit Flaechen dahinter: ein fertiges Bild, wie frueher. UV = Ort im Bild, COLOR.a = 0: einfarbige Flaeche dahinter. Ohne solche Flaechen reicht Godots
    /// eigener Stoff (<see cref="Tafel.Fertig"/>).
    /// </summary>
    private const string Stoff = """
        shader_type spatial;
        render_mode unshaded, shadows_disabled NEBEL;
        uniform sampler2D bild : source_color, filter_linear_mipmap_anisotropic, repeat_disable;

        // OpenGL gibt Farben so aus, wie sie hier stehen, Vulkan und Direct3D rechnen mit Licht
        void vertex() {
            COLOR.rgb = OUTPUT_IS_SRGB ? COLOR.rgb : mix(COLOR.rgb / 12.92, pow((COLOR.rgb + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), COLOR.rgb));
        }

        void fragment() {
            ALBEDO = mix(COLOR.rgb, texture(bild, UV).rgb, COLOR.a);
        }
        """;

    /// <summary>
    /// Rechnet das Bild der Tafel, nur bei einer Aenderung und in einem Durchgang (Weisung ARK-144). Was wo steht, liest er je Bildpunkt aus der Tabelle der Tafel
    /// (<see cref="Tafel.Tabelle"/>): je Feld von <see cref="Feld"/> Bildpunkten, welche Teile hineinreichen, erst die Formen, dann die Schrift.
    /// Eine Form sind drei Eintraege: Ort und Groesse, dann Farbe und Art (1 Rechteck mit runden Ecken, 2 Pfeilspitze nach rechts, 3 nach links), dann die Ecken (links
    /// oben, rechts oben, rechts unten, links unten). Ein Schriftzeichen sind zwei: Ort und Groesse, dann Ort und Massstab im Schriftbild und die Nummer der Farbe.
    /// Liegt die Schrift auf mehreren Seiten des Schriftbilds, kommt je weitere Seite ein Durchgang darueber (<c>darueber</c>).
    /// </summary>
    private const string Rechnung = """
        shader_type texture_blit;
        render_mode blend_premul_alpha;
        uniform sampler2D schrift : filter_linear, repeat_disable;
        uniform highp usampler2D tabelle : filter_nearest, repeat_disable;
        uniform float schriftbild;
        uniform vec2 tafel;
        uniform ivec2 felder;
        uniform vec3 grund;
        uniform vec3 rahmen;
        uniform float reichweite;
        uniform vec3 farben[8];
        uniform bool darueber;
        // Bildpunkte der Tafel je Bildpunkt der Verkleinerungsstufe
        uniform float weich;

        // ganze Zahlen (RGBA16UI) kommen auf jedem Chip genau an; ein Eintrag = ein Bildpunkt, je Wert 16 Bit mit festem Massstab (Tafel.Satz)
        uvec4 roh(int nr) {
            return texelFetch(tabelle, ivec2(nr & (BREIT - 1), nr / BREIT), 0);
        }

        // Orte, Groessen und Ecken in Bildpunkten: Achtel, Versatz 4096
        vec4 ort(int nr) {
            return vec4(roh(nr)) / 8.0 - 4096.0;
        }

        float voll(float abstand) {
            return clamp(0.5 - abstand / weich, 0.0, 1.0);
        }

        void blit() {
            vec2 hier = UV * tafel;
            vec2 innen = min(hier, tafel - hier);
            float vom_rand = min(innen.x, innen.y);
            vec4 bild = darueber ? vec4(0.0) : vec4(mix(grund, rahmen, voll(2.0 - vom_rand) * voll(vom_rand - 8.0)), 1.0);
            // wo die Teile dieses Felds stehen, wie viele Formen und wie viele Schriftzeichen; zwei Schleifen, damit jeder Bildpunkt nur rechnet, was dort liegt
            ivec2 feld = clamp(ivec2(hier / FELD), ivec2(0), felder - 1);
            vec4 liste = vec4(roh(feld.y * felder.x + feld.x));
            int nr = int(liste.x);
            int formen = nr + int(liste.y);
            int ende = formen + int(liste.z);
            for (; nr < formen; nr += 3) {
                vec4 wo = ort(nr);
                vec4 farbe = vec4(roh(nr + 1)) / 8192.0;
                vec4 ecken = ort(nr + 2);
                vec2 halb = wo.zw * 0.5 - SAUM;
                vec2 p = hier - wo.xy - wo.zw * 0.5;
                float deckt;
                if (farbe.a < 1.5) {
                    float r = p.x < 0.0 ? (p.y < 0.0 ? ecken.x : ecken.w) : (p.y < 0.0 ? ecken.y : ecken.z);
                    vec2 q = abs(p) - halb + r;
                    deckt = voll(min(max(q.x, q.y), 0.0) + length(max(q, vec2(0.0))) - r);
                } else {
                    p.x *= farbe.a < 2.5 ? 1.0 : -1.0;
                    vec2 n = normalize(vec2(halb.y, 2.0 * halb.x));
                    deckt = voll(max(-halb.x - p.x, dot(vec2(p.x - halb.x, abs(p.y)), n)));
                }
                bild = mix(bild, vec4(farbe.rgb, 1.0), deckt);
            }
            for (; nr < ende; nr += 2) {
                vec4 wo = ort(nr);
                vec4 bildort = vec4(roh(nr + 1)) / vec4(8.0, 8.0, 8192.0, 1.0);
                vec2 ort = hier - wo.xy;
                vec3 f = textureLod(schrift, (bildort.xy + ort * bildort.z) / schriftbild, 0.0).rgb;
                float d = max(min(f.r, f.g), min(max(f.r, f.g), f.b)) - 0.5;
                vec2 drin = step(vec2(0.0), ort) * step(ort, wo.zw);
                bild = mix(bild, vec4(farben[int(bildort.w)], 1.0), clamp(d * max(reichweite / (bildort.z * weich), 1.0) + 0.5, 0.0, 1.0) * drin.x * drin.y);
            }
            COLOR0 = bild;
        }
        """;

    /// <summary>Kantenlaenge eines Felds der Tabelle in Bildpunkten der Tafel und Eintraege je Zeile der Tabelle.</summary>
    private const int Feld = 8, Breit = 128;

    /// <summary>So weit reicht ein Teil ueber seine Form hinaus: Platz fuer die weiche Kante.</summary>
    private const float Saum = 4;

    /// <summary>
    /// So viele Verkleinerungsstufen rechnet die Rechnung selbst (bis zu einem Achtel, kleiner ist nichts mehr zu lesen): Godots eigene Stufen sind unter Vulkan und
    /// Direct3D weichgezeichnet, die Schrift waere aus der Ferne blass.
    /// </summary>
    private const int Scharf = 3;

    /// <summary>Breite des Abstandsfelds im Schriftbild in Bildpunkten (Einstellung von Godots Schrift).</summary>
    private const float Reichweite = 12;

    private static readonly Dictionary<string, Shader> Programme = [];

    /// <summary>Je Programm eines fuer alle Tafeln.</summary>
    private static Shader Programm(string code)
    {
        if (!Programme.TryGetValue(code, out var programm))
        {
            Programme[code] = programm = new Shader { Code = code };
        }
        return programm;
    }

    /// <summary>Sammelt die Teile einer Tafel in Bildpunkten (160 je Meter, y nach unten) und macht daraus Netz und Tabelle.</summary>
    private sealed class Tafel(Vector2 size)
    {
        private static readonly Color Tuerkis = new("2fd6c8"), Hell = new("eaf6ff"), Dunkel = new("0b1730"), Grund = new("08101f");

        /// <summary>Art und Ecken: siehe <see cref="Stoff"/>.</summary>
        private readonly record struct Stueck(Rect2 Wo, Color Farbe, int Art, Color Ecken);

        private readonly List<(Rect2 Wo, Color Farbe)> _dahinter = [];
        private readonly List<Stueck> _formen = [];
        private readonly List<(Rid Seite, Stueck Teil, (Rid Schrift, Vector2I Groesse, long Glyphe) Herkunft)> _zeichen = [];
        private float _schriftbild = 1;
        private readonly List<Color> _farben = [];
        private readonly Font _schrift = ArkadeFlaeche.Schrift(ThemeDB.FallbackFont);

        private void Form(Rect2 r, Color c, Color ecken, int art) => _formen.Add(new(r.Grow(Saum), c, art, ecken));

        public void Hinten(Rect2 m, Color c) =>
            _dahinter.Insert(0, (new((m.Position.X * JeMeter) + (size.X / 2), (size.Y / 2) - (m.End.Y * JeMeter), m.Size.X * JeMeter, m.Size.Y * JeMeter), c));

        private void Rechteck(Rect2 r, Color c) => Rund(r, c, 0);

        private void Rund(Rect2 r, Color c, float radius) => Rund(r, c, radius, radius, radius, radius);

        private void Rund(Rect2 r, Color c, float linksOben, float rechtsOben, float rechtsUnten, float linksUnten)
        {
            var hoechstens = Math.Min(r.Size.X, r.Size.Y) / 2;
            Form(r, c, new(Math.Min(linksOben, hoechstens), Math.Min(rechtsOben, hoechstens), Math.Min(rechtsUnten, hoechstens), Math.Min(linksUnten, hoechstens)), 1);
        }

        private int Nummer(Color farbe)
        {
            if (!_farben.Contains(farbe))
            {
                _farben.Add(farbe);
            }
            return _farben.IndexOf(farbe);
        }

        private float Lang(string text, int groesse) => _schrift.GetStringSize(text, HorizontalAlignment.Left, -1, groesse).X;

        /// <summary>Text ab <paramref name="ort"/> (Grundlinie), auf Wunsch mittig in <paramref name="breit"/>; Godot setzt ihn, hier wird nur je Zeichen ein Teil daraus.</summary>
        private void Schreiben(Vector2 ort, string text, float breit, int groesse, Color farbe)
        {
            if (text.Length == 0)
            {
                return;
            }
            var ts = TextServerManager.GetPrimaryInterface();
            using var zeile = new TextLine();
            zeile.AddString(text, _schrift, groesse);
            var x = ort.X + (breit > 0 ? (breit - zeile.GetSize().X) / 2 : 0);
            foreach (var g in ts.ShapedTextGetGlyphs(zeile.GetRid()))
            {
                var (font, nr, mass) = (g["font_rid"].AsRid(), g["index"].AsInt64(), new Vector2I(g["font_size"].AsInt32(), 0));
                var seite = font.IsValid ? ts.FontGetGlyphTextureRid(font, mass, nr) : default;
                for (var n = 0; n < g["repeat"].AsInt32(); n++)
                {
                    if (seite.IsValid)
                    {
                        var (uv, bild) = (ts.FontGetGlyphUVRect(font, mass, nr), ts.FontGetGlyphTextureSize(font, mass, nr).X);
                        var wo = new Rect2(new Vector2(x, ort.Y) + g["offset"].AsVector2() + ts.FontGetGlyphOffset(font, mass, nr), ts.FontGetGlyphSize(font, mass, nr));
                        // Bildpunkte im Schriftbild je Bildpunkt der Tafel; vom leeren Rand des Zeichens bleibt nur der Saum fuer die weiche Kante
                        var je = uv.Size.X / wo.Size.X;
                        var weg = Math.Max(0, (Reichweite / 2 / je) - Saum);
                        _zeichen.Add((seite, new(wo.Grow(-weg), farbe, 0, new(uv.Position.X + (weg * je), uv.Position.Y + (weg * je), je, Nummer(farbe))), (font, mass, nr)));
                        _schriftbild = bild;
                    }
                    x += g["advance"].AsSingle();
                }
            }
        }

        public void Sammeln(IReadOnlyList<Zeile> zeilen, ArkadeGeraet.Art art)
        {
            var y = Rand * JeMeter;
            foreach (var z in zeilen)
            {
                var h = HochText(z) * JeMeter;
                var zeichen = Zeichen(z, art);
                var breiten = zeichen.Select(s => Breite(s, h)).ToList();
                var x = size.X - (Rand * JeMeter) - breiten.Sum(b => b + 10);
                var platz = x - (Rand * JeMeter) - 12;
                // lange Texte werden kleiner statt abgeschnitten
                var s0 = (int)(0.44f * JeMeter);
                var lang = Lang(z.Text, s0);
                var g = lang > platz ? (int)(s0 * platz / lang) : s0;
                Schreiben(new((Rand * JeMeter) + 6, y + (h / 2) + (g * 0.36f)), z.Text, -1, g, Hell);
                for (var i = 0; i < zeichen.Count; i++)
                {
                    x += 10;
                    Zeichnen(zeichen[i], new(x, y + (h * 0.08f), breiten[i], h * 0.84f));
                    x += breiten[i];
                }
                y += h;
                if (z.Klein.Length > 0)
                {
                    var breit = size.X - (2 * Rand * JeMeter) - 12;
                    var k0 = (int)(0.32f * JeMeter);
                    var k = Lang(z.Klein, k0);
                    Schreiben(new((Rand * JeMeter) + 6, y + (HochKlein * JeMeter * 0.68f)), z.Klein, -1, k > breit ? (int)(k0 * breit / k) : k0, Tuerkis);
                    y += HochKlein * JeMeter;
                }
            }
        }

        private const float KnopfSchrift = 0.46f;

        private float Breite(ArkadeZeichen z, float h) => z.Form switch
        {
            ArkadeZeichenForm.Taste or ArkadeZeichenForm.Wort => Math.Max(h * 0.84f, Lang(z.Text, (int)(h * 0.5f)) + (h * 0.4f)),
            // rund, solange der Name hineinpasst; „Start“ wird laenglich
            ArkadeZeichenForm.Knopf => z.Text.Length <= 2 ? h * 0.84f : Lang(z.Text, (int)(h * 0.84f * KnopfSchrift)) + (h * 0.5f),
            ArkadeZeichenForm.MausZeigen => h * 0.95f,
            _ => h * 0.62f,
        };

        private void Zeichnen(ArkadeZeichen z, Rect2 r)
        {
            void Mitte(string t, Color c, float hoch) => Schreiben(new(r.Position.X, r.GetCenter().Y + ((int)hoch * 0.36f)), t, r.Size.X, (int)hoch, c);
            switch (z.Form)
            {
                case ArkadeZeichenForm.Taste:
                    Rund(new(r.Position + new Vector2(0, 6), r.Size), new("8fa3c4"), 14);
                    Rund(new(r.Position, r.Size - new Vector2(0, 4)), Hell, 14);
                    Mitte(z.Text, Dunkel, r.Size.Y * 0.56f);
                    break;
                case ArkadeZeichenForm.Wort:
                    // im Bild von frueher mischte Godot die Farben vor der Umrechnung fuers Licht: gleich die fertige Farbe
                    Rund(r, Grund.Lerp(new(0.18f, 0.84f, 0.78f), 0.22f), 26);
                    Mitte(z.Text, Hell, r.Size.Y * 0.5f);
                    break;
                case ArkadeZeichenForm.Knopf:
                    Rund(r, z.Text switch { "A" => new("4fae5a"), "B" => new("c8504a"), "X" => new("3f7fd0"), "Y" => new("d0a02f"), _ => new("5a6b8c") }, (int)(r.Size.Y / 2));
                    Mitte(z.Text, Colors.White, r.Size.Y * (z.Text.Length > 1 ? KnopfSchrift : 0.62f));
                    break;
                default:
                    Maus(z.Form, r);
                    break;
            }
        }

        /// <summary>Kleine Maus: die gemeinte Taste leuchtet, beim Zeigen gehen Pfeile nach aussen.</summary>
        private void Maus(ArkadeZeichenForm was, Rect2 r)
        {
            var (b, h) = (r.Size.Y * 0.6f, r.Size.Y * 0.94f);
            var o = r.GetCenter() - new Vector2(b / 2, h / 2);
            Rund(new(o, new(b, h)), Hell, (int)(b * 0.48f));
            var an = new Color("ff8a3a");
            if (was is ArkadeZeichenForm.MausLinks or ArkadeZeichenForm.MausRechts)
            {
                var links = was == ArkadeZeichenForm.MausLinks;
                var rund = b * 0.48f;
                Rund(new(o + new Vector2(links ? 0 : b / 2, 0), new(b / 2, h * 0.44f)), an, links ? rund : 0, links ? 0 : rund, 0, 0);
            }
            Rechteck(new(o + new Vector2((b / 2) - 2, 2), new(4, (h * 0.44f) - 2)), Dunkel);
            Rechteck(new(o + new Vector2(3, (h * 0.44f) - 2), new(b - 6, 4)), Dunkel);
            Rund(new(o + new Vector2((b / 2) - 7, h * 0.12f), new(14, h * 0.22f)), was == ArkadeZeichenForm.MausRad ? an : Dunkel, 7);
            if (was == ArkadeZeichenForm.MausZeigen)
            {
                Form(new(r.End.X - 15, r.GetCenter().Y - 13, 15, 26), an, default, 2);
                Form(new(r.Position.X, r.GetCenter().Y - 13, 15, 26), an, default, 3);
            }
        }

        /// <summary>Die Tafel mit ihrem Bild und die Flaechen dahinter: ein Netz, ein Stoff.</summary>
        public ArrayMesh Fertig(bool nebel)
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            var nr = 0;
            Viereck(st, ref nr, new(Vector2.Zero, size), Colors.White, false);
            // von vorn nach hinten, jede einen Zentimeter tiefer: verdeckte Bildpunkte malt die Grafikkarte dann nicht
            foreach (var (wo, farbe) in _dahinter)
            {
                Viereck(st, ref nr, wo, farbe, true);
            }
            st.SetMaterial(ArkadeFesthalten.Halten<Material>(_dahinter.Count == 0 ? Allein(nebel) : MitGestell(nebel)));
            return ArkadeFesthalten.Halten(st.Commit());
        }

        /// <summary>Genau der Stoff, den die Tafel hatte, als sie noch gemalt wurde: Godots eigener, also dieselbe Zeichenzeit (Weisung ARK-144).</summary>
        private StandardMaterial3D Allein(bool nebel) => new()
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoTexture = Bild(),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            DisableFog = !nebel,
        };

        private ShaderMaterial MitGestell(bool nebel)
        {
            var stoff = new ShaderMaterial { Shader = Programm(Stoff.Replace(" NEBEL", nebel ? "" : ", fog_disabled", StringComparison.Ordinal)) };
            stoff.SetShaderParameter("bild", Bild());
            return stoff;
        }

        /// <summary>
        /// Das Bild der Tafel mit Verkleinerungsstufen (sonst flimmert die Schrift aus der Ferne). Es entsteht auf der Grafikkarte und bleibt dort: Godot rechnet jeden
        /// Durchgang sofort beim Aufruf, danach braucht es Tabelle und Rechnung nicht mehr.
        /// </summary>
        private DrawableTexture2D Bild()
        {
            var bild = ArkadeFesthalten.Halten(new DrawableTexture2D());
            var mass = new Vector2I((int)size.X, (int)size.Y);
            bild.Setup(mass.X, mass.Y, DrawableTexture2D.DrawableFormat.Rgba8, Grund, true);
            var seiten = _zeichen.GroupBy(z => z.Seite).ToList();
            var rechnungen = new List<ShaderMaterial>();
            for (var i = 0; i < Math.Max(1, seiten.Count); i++)
            {
                var rechnung = ArkadeFesthalten.Halten(new ShaderMaterial
                {
                    Shader = Programm(Rechnung.Replace("BREIT", $"{Breit}", StringComparison.Ordinal).Replace("FELD", $"{Feld}.0", StringComparison.Ordinal)
                        .Replace("SAUM", $"{(int)Saum}.0", StringComparison.Ordinal)),
                });
                rechnung.SetShaderParameter("darueber", i > 0);
                rechnung.SetShaderParameter("tafel", size);
                rechnung.SetShaderParameter("felder", Felder);
                rechnung.SetShaderParameter("grund", new Vector3(Grund.R, Grund.G, Grund.B));
                rechnung.SetShaderParameter("rahmen", new Vector3(Tuerkis.R, Tuerkis.G, Tuerkis.B));
                rechnung.SetShaderParameter("reichweite", Reichweite);
                rechnung.SetShaderParameter("schriftbild", _schriftbild);
                rechnung.SetShaderParameter("farben", _farben.Select(c => new Vector3(c.R, c.G, c.B)).ToArray());
                rechnung.SetShaderParameter("tabelle", Tabelle([.. i == 0 ? _formen : [], .. seiten.Count > 0 ? seiten[i].Select(z => z.Teil) : []]));
                if (seiten.Count > 0)
                {
                    // das Schriftbild gehoert Godots Schrift, C# bekommt nur seine Kennung (so macht es auch Label3D)
                    RenderingServer.MaterialSetParam(rechnung.GetRid(), "schrift", seiten[i].Key);
                }
                rechnungen.Add(rechnung);
            }
            void Rechnen(int stufe)
            {
                foreach (var rechnung in rechnungen)
                {
                    rechnung.SetShaderParameter("weich", (float)(1 << stufe));
                    bild.BlitRect(new(Vector2I.Zero, mass), null, null, stufe, rechnung);
                }
            }
            Rechnen(0);
            bild.GenerateMipmaps();
            for (var stufe = 1; stufe <= Scharf; stufe++)
            {
                Rechnen(stufe);
            }
            if (Bemalt is { } melden)
            {
                static float O(float v) => Gelesen(v, Ort.X, OrtVersatz);
                melden(new(bild, mass, [.. _zeichen.Select(z => new Schriftzeichen(
                    new(O(z.Teil.Wo.Position.X), O(z.Teil.Wo.Position.Y), O(z.Teil.Wo.Size.X), O(z.Teil.Wo.Size.Y)), _farben[(int)z.Teil.Ecken.A],
                    z.Herkunft.Schrift, z.Herkunft.Groesse, z.Herkunft.Glyphe,
                    new(Gelesen(z.Teil.Ecken.R, Bildort.X, 0), Gelesen(z.Teil.Ecken.G, Bildort.Y, 0), Gelesen(z.Teil.Ecken.B, Bildort.Z, 0))))],
                    [.. _formen.Select(f => f.Wo)], Grund, Tuerkis, _schriftbild, Reichweite));
            }
            return bild;
        }

        private void Viereck(SurfaceTool st, ref int nr, Rect2 wo, Color farbe, bool dahinter)
        {
            foreach (var e in new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) })
            {
                var p = wo.Position + (e * wo.Size);
                st.SetColor(new(farbe, dahinter ? 0 : 1));
                st.SetUV(e);
                st.AddVertex(new((p.X - (size.X / 2)) / JeMeter, ((size.Y / 2) - p.Y) / JeMeter, nr / 4 * -0.01f));
            }
            foreach (var k in new[] { 0, 1, 2, 0, 2, 3 })
            {
                st.AddIndex(nr + k);
            }
            nr += 4;
        }

        private Vector2I Felder => new((int)Math.Ceiling(size.X / Feld), (int)Math.Ceiling(size.Y / Feld));

        /// <summary>
        /// Was wo auf der Tafel steht, als Zahlen fuer den Stoff (kein Bild): erst je Feld, wo seine Teile stehen, wie viele Formen und wie viele Schriftzeichen es
        /// sind, dann die Teile hintereinander. Felder mit denselben Teilen teilen sich diese.
        /// </summary>
        private ImageTexture Tabelle(IReadOnlyList<Stueck> teile)
        {
            var felder = Felder;
            var listen = Enumerable.Range(0, felder.X * felder.Y).Select(_ => new List<int>()).ToArray();
            for (var t = 0; t < teile.Count; t++)
            {
                var (von, bis) = ((Vector2I)(teile[t].Wo.Position / Feld).Floor(), (Vector2I)(teile[t].Wo.End / Feld).Floor());
                for (var y = Math.Max(von.Y, 0); y <= Math.Min(bis.Y, felder.Y - 1); y++)
                {
                    for (var x = Math.Max(von.X, 0); x <= Math.Min(bis.X, felder.X - 1); x++)
                    {
                        listen[(y * felder.X) + x].Add(t);
                    }
                }
            }
            var verschiedene = new Dictionary<string, int>();
            var (kopf, folge) = (new List<ushort>(), new List<ushort>());
            foreach (var l in listen)
            {
                var name = string.Join(' ', l);
                if (!verschiedene.TryGetValue(name, out var ab))
                {
                    verschiedene[name] = ab = listen.Length + (folge.Count / 4);
                    foreach (var (wo, farbe, art, ecken) in l.Select(t => teile[t]))
                    {
                        Satz(folge, new(wo.Position.X, wo.Position.Y, wo.Size.X, wo.Size.Y), Ort, OrtVersatz);
                        if (art > 0)
                        {
                            Satz(folge, new(farbe.R, farbe.G, farbe.B, art), Farbe, 0);
                            Satz(folge, ecken, Ort, OrtVersatz);
                        }
                        else
                        {
                            Satz(folge, ecken, Bildort, 0);
                        }
                    }
                }
                var formen = l.Count(t => teile[t].Art > 0);
                Satz(kopf, new(ab, 3 * formen, 2 * (l.Count - formen), 0), Vector4.One, 0);
            }
            var eintraege = (kopf.Count + folge.Count) / 4;
            var zahlen = new ushort[(eintraege + Breit - 1) / Breit * Breit * 4];
            kopf.CopyTo(zahlen);
            folge.CopyTo(zahlen, kopf.Count);
            var daten = Image.CreateFromData(Breit, zahlen.Length / 4 / Breit, false, Image.Format.Rgba16I, System.Runtime.InteropServices.MemoryMarshal.AsBytes<ushort>(zahlen).ToArray());
            return ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(daten)));
        }

        /// <summary>Massstab der Eintraege (wie in der Rechnung): Orte, Groessen und Ecken in Achteln eines Bildpunkts mit Versatz, Farbe und Art in 8192steln,
        /// im Schriftbild Ort in Achteln, Massstab in 8192steln, Nummer der Farbe ganz.</summary>
        private static readonly Vector4 Ort = new(8, 8, 8, 8), Farbe = new(8192, 8192, 8192, 8192), Bildort = new(8, 8, 8192, 1);
        private const float OrtVersatz = 4096;

        /// <summary>
        /// Ein Eintrag der Tabelle: vier ganze Zahlen zu 16 Bit (Bild RGBA16I, bei OpenGL ES GL_RGBA16UI, bei Vulkan R16G16B16A16_UINT), ein Bildpunkt je Eintrag,
        /// so liest die Rechnung je Eintrag genau einmal wie frueher (Weisung ARK-157). Bis A 1.69.0 war die Tabelle ein Gleitkomma-Bild (RGBA32F): Godot macht daraus
        /// unter OpenGL ES ohne <c>GL_OES_texture_float_linear</c> still halbe Genauigkeit (RGBA16F, drivers/gles3/storage/texture_storage.cpp), dann stimmen Orte und
        /// Nummern nicht mehr und die Schrift zerfaellt (Nicos Lenovo, Mali mit OpenGL, Meldung SS-38a). Ganze Zahlen wandelt Godot nie um. Was nicht hineinpasst,
        /// ist ein klarer Fehler, nie still abgeschnitten.
        /// </summary>
        private static void Satz(List<ushort> liste, Color wert, Vector4 skala, float versatz)
        {
            foreach (var (v, k) in new[] { (wert.R, skala.X), (wert.G, skala.Y), (wert.B, skala.Z), (wert.A, skala.W) })
            {
                var ganz = Math.Round(((double)v + versatz) * k);
                if (ganz < 0 || ganz > ushort.MaxValue)
                {
                    throw new ArgumentOutOfRangeException(nameof(wert), v, $"Tafel: Wert passt nicht in die Tabelle (Massstab {k}, Versatz {versatz})");
                }
                liste.Add((ushort)ganz);
            }
        }

        /// <summary>Der Wert, wie ihn die Rechnung aus der Tabelle liest (fuer die Selbstpruefung: Soll genau wie gemalt).</summary>
        private static float Gelesen(float v, float skala, float versatz) => (float)((Math.Round(((double)v + versatz) * skala) / skala) - versatz);
    }
}
