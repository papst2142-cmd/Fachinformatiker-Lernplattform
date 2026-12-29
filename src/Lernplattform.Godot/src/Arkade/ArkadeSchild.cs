using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Steuerungshinweis als leuchtende Tafel IN der Spielwelt (Nico 24.12.2026: keine eingeblendeten Fenster). Zeigt je Zeile einen Text und die
/// Tasten dazu, passend zum Geraet, das gerade benutzt wird, und zur echten Belegung. Vorderseite nach +Z, Ursprung = Boden unter der Mitte.
/// Weisung ARK-137: kein Zwischenbild mehr. Die Tafel ist EIN Netz in der Welt (<see cref="Bauen"/>): Tasten und Rahmen zeichnet der Stoff, die Schrift kommt
/// aus Godots eigenem Schriftbild. Sie kostet einen Zeichenaufruf und ein Gestell; je Taste und je Text ein <c>Label3D</c> waeren bis zu zehn.
/// </summary>
public sealed partial class ArkadeSchild : Node3D
{
    /// <param name="Text">Was man tut, z. B. „Springen“. Leer = nur die kleine Zeile, ohne Platz darueber.</param>
    /// <param name="Aufgaben">Aufgaben aus <see cref="ArkadeBelegung"/>, deren Tasten daneben stehen (leer = nur Text).</param>
    /// <param name="Klein">Zweite, kleinere Zeile.</param>
    public sealed record Zeile(string Text, IReadOnlyList<string> Aufgaben, string Klein = "");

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
    /// Die Tafel als Netz mit fertigem Stoff, Mitte im Ursprung, Vorderseite nach +Z: ein Zeichenaufruf (je weitere Seite des Schriftbilds einer mehr).
    /// </summary>
    /// <param name="nebel">Der Nebel der Welt gilt auch fuer die Tafel.</param>
    /// <param name="dahinter">Einfarbige Flaechen hinter der Tafel (Rahmen, Pfosten) in Metern, y nach oben, die hinterste zuerst; sie gehoeren zum selben Aufruf.</param>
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
    /// Alles auf der Tafel ist ein Rechteck aus zwei Dreiecken. CUSTOM0 = Ecken (links oben, rechts oben, rechts unten, links unten), CUSTOM1 = halbe Groesse und Art:
    /// 0 Schriftzeichen, 1 Rechteck mit runden Ecken, 2 Pfeilspitze nach rechts, 3 Grund mit Rahmen. UV = Ort im Schriftbild oder Abstand zur Mitte in
    /// Bildpunkten (160 je Meter). Die Teile liegen in einer Ebene und werden in ihrer Reihenfolge gemalt, darum schreibt der Stoff keine Tiefe.
    /// </summary>
    private const string Stoff = """
        shader_type spatial;
        render_mode unshaded, depth_draw_never, shadows_disabled NEBEL;
        uniform sampler2D schrift : filter_linear, repeat_disable;
        uniform float reichweite = 12.0;
        varying flat vec4 ecken;
        varying flat vec4 mass;

        void vertex() {
            ecken = CUSTOM0;
            mass = CUSTOM1;
        }

        float voll(float abstand, float weich) {
            return clamp(0.5 - abstand / weich, 0.0, 1.0);
        }

        void fragment() {
            vec2 schritt = fwidth(UV);
            float weich = max(max(schritt.x, schritt.y), 0.0001);
            vec3 farbe = COLOR.rgb;
            float deckt;
            if (mass.z < 0.5) {
                vec3 f = textureLod(schrift, UV, 0.0).rgb;
                float d = max(min(f.r, f.g), min(max(f.r, f.g), f.b)) - 0.5;
                vec2 je = reichweite / vec2(textureSize(schrift, 0));
                deckt = clamp(d * max(0.5 * dot(je, 1.0 / max(schritt, vec2(0.000001))), 1.0) + 0.5, 0.0, 1.0);
            } else if (mass.z < 1.5) {
                float r = UV.x < 0.0 ? (UV.y < 0.0 ? ecken.x : ecken.w) : (UV.y < 0.0 ? ecken.y : ecken.z);
                vec2 q = abs(UV) - mass.xy + r;
                deckt = voll(min(max(q.x, q.y), 0.0) + length(max(q, vec2(0.0))) - r, weich);
            } else if (mass.z < 2.5) {
                vec2 n = normalize(vec2(mass.y, 2.0 * mass.x));
                deckt = voll(max(-mass.x - UV.x, dot(vec2(UV.x - mass.x, abs(UV.y)), n)), weich);
            } else {
                vec2 innen = mass.xy - abs(UV);
                float vom_rand = min(innen.x, innen.y);
                farbe = mix(farbe, ecken.rgb, voll(2.0 - vom_rand, weich) * voll(vom_rand - 8.0, weich));
                deckt = 1.0;
            }
            // OpenGL gibt Farben so aus, wie sie hier stehen, Vulkan und Direct3D rechnen mit Licht
            ALBEDO = OUTPUT_IS_SRGB ? farbe : mix(farbe / 12.92, pow((farbe + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), farbe));
            ALPHA = deckt * COLOR.a;
        }
        """;

    private static readonly Dictionary<bool, Shader> Programme = [];
    private static readonly Dictionary<(Rid Seite, bool Nebel), ShaderMaterial> Stoffe = [];

    /// <summary>Ein Stoff je Seite des Schriftbilds, fuer alle Tafeln derselbe.</summary>
    private static ShaderMaterial StoffFuer(Rid seite, bool nebel)
    {
        if (!Stoffe.TryGetValue((seite, nebel), out var stoff))
        {
            if (!Programme.TryGetValue(nebel, out var programm))
            {
                Programme[nebel] = programm = new Shader { Code = Stoff.Replace(" NEBEL", nebel ? "" : ", fog_disabled", StringComparison.Ordinal) };
            }
            Stoffe[(seite, nebel)] = stoff = new ShaderMaterial { Shader = programm };
            if (seite.IsValid)
            {
                // das Schriftbild gehoert Godots Schrift, C# bekommt nur seine Kennung (so macht es auch Label3D)
                RenderingServer.MaterialSetParam(stoff.GetRid(), "schrift", seite);
            }
        }
        return stoff;
    }

    /// <summary>Sammelt die Rechtecke einer Tafel in Bildpunkten (160 je Meter, y nach unten) und macht daraus das Netz.</summary>
    private sealed class Tafel(Vector2 size)
    {
        private static readonly Color Tuerkis = new("2fd6c8"), Hell = new("eaf6ff"), Dunkel = new("0b1730"), Grund = new("08101f");
        /// <summary>So weit reicht ein Rechteck ueber seine Form hinaus: Platz fuer die weiche Kante auch aus der Ferne.</summary>
        private const float Saum = 4;

        private readonly record struct Stueck(Rect2 Wo, Rect2 Uv, Color Farbe, Color Ecken, Color Mass);

        private readonly List<Stueck> _formen = [];
        private readonly List<(Rid Seite, Stueck Teil)> _zeichen = [];
        private readonly Font _schrift = ArkadeFlaeche.Schrift(ThemeDB.FallbackFont);

        private void Form(Rect2 r, Color c, Color ecken, int art, float saum, bool spiegeln = false)
        {
            var (wo, halb) = (r.Grow(saum), r.Size / 2);
            var weit = halb + (Vector2.One * saum);
            _formen.Add(new(wo, spiegeln ? new(weit.X, -weit.Y, -2 * weit.X, 2 * weit.Y) : new(-weit, 2 * weit), c, ecken, new(halb.X, halb.Y, art, 0)));
        }

        public void Hinten(Rect2 m, Color c) =>
            Form(new((m.Position.X * JeMeter) + (size.X / 2), (size.Y / 2) - (m.End.Y * JeMeter), m.Size.X * JeMeter, m.Size.Y * JeMeter), c, default, 1, 0);

        private void Rechteck(Rect2 r, Color c) => Rund(r, c, 0);

        private void Rund(Rect2 r, Color c, float radius) => Rund(r, c, radius, radius, radius, radius);

        private void Rund(Rect2 r, Color c, float linksOben, float rechtsOben, float rechtsUnten, float linksUnten)
        {
            var hoechstens = Math.Min(r.Size.X, r.Size.Y) / 2;
            Form(r, c, new(Math.Min(linksOben, hoechstens), Math.Min(rechtsOben, hoechstens), Math.Min(rechtsUnten, hoechstens), Math.Min(linksUnten, hoechstens)), 1, Saum);
        }

        private float Lang(string text, int groesse) => _schrift.GetStringSize(text, HorizontalAlignment.Left, -1, groesse).X;

        /// <summary>Text ab <paramref name="ort"/> (Grundlinie), auf Wunsch mittig in <paramref name="breit"/>; Godot setzt ihn, hier wird nur je Zeichen ein Rechteck daraus.</summary>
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
                        var (uv, bild) = (ts.FontGetGlyphUVRect(font, mass, nr), ts.FontGetGlyphTextureSize(font, mass, nr));
                        _zeichen.Add((seite, new(new(new Vector2(x, ort.Y) + g["offset"].AsVector2() + ts.FontGetGlyphOffset(font, mass, nr), ts.FontGetGlyphSize(font, mass, nr)),
                            new(uv.Position / bild, uv.Size / bild), farbe, default, default)));
                    }
                    x += g["advance"].AsSingle();
                }
            }
        }

        public void Sammeln(IReadOnlyList<Zeile> zeilen, ArkadeGeraet.Art art)
        {
            Form(new(Vector2.Zero, size), Grund, Tuerkis, 3, 0);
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
                Form(new(r.End.X - 15, r.GetCenter().Y - 13, 15, 26), an, default, 2, Saum);
                Form(new(r.Position.X, r.GetCenter().Y - 13, 15, 26), an, default, 2, Saum, true);
            }
        }

        /// <summary>Alle Formen und die Schrift der ersten Seite zusammen, jede weitere Seite des Schriftbilds als eigene Flaeche.</summary>
        public ArrayMesh Fertig(bool nebel)
        {
            var netz = new ArrayMesh();
            var seiten = _zeichen.GroupBy(z => z.Seite).ToList();
            for (var i = 0; i < Math.Max(1, seiten.Count); i++)
            {
                var st = new SurfaceTool();
                st.Begin(Mesh.PrimitiveType.Triangles);
                st.SetCustomFormat(0, SurfaceTool.CustomFormat.RgbaFloat);
                st.SetCustomFormat(1, SurfaceTool.CustomFormat.RgbaFloat);
                var nr = 0;
                foreach (var t in (i == 0 ? _formen : []).Concat(seiten.Count > 0 ? seiten[i].Select(z => z.Teil) : []))
                {
                    foreach (var e in new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) })
                    {
                        var p = t.Wo.Position + (e * t.Wo.Size);
                        st.SetColor(t.Farbe);
                        st.SetUV(t.Uv.Position + (e * t.Uv.Size));
                        st.SetCustom(0, t.Ecken);
                        st.SetCustom(1, t.Mass);
                        st.AddVertex(new((p.X - (size.X / 2)) / JeMeter, ((size.Y / 2) - p.Y) / JeMeter, 0));
                    }
                    foreach (var k in new[] { 0, 1, 2, 0, 2, 3 })
                    {
                        st.AddIndex(nr + k);
                    }
                    nr += 4;
                }
                st.SetMaterial(StoffFuer(seiten.Count > 0 ? seiten[i].Key : default, nebel));
                st.Commit(netz);
            }
            return netz;
        }
    }
}
