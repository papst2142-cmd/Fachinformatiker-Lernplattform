using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Steuerungshinweis als leuchtende Tafel IN der Spielwelt (Nico 24.12.2026: keine eingeblendeten Fenster). Zeigt je Zeile einen Text und die
/// Tasten dazu, passend zum Geraet, das gerade benutzt wird, und zur echten Belegung. Vorderseite nach +Z, Ursprung = Boden unter der Mitte.
/// Weisung ARK-137: kein Zwischenbild mehr. Die Tafel ist EIN Rechteck in der Welt (<see cref="Bauen"/>): Tasten, Rahmen und Schrift zeichnet der Stoff, die Schrift
/// aus Godots eigenem Schriftbild. Sie kostet einen Zeichenaufruf, zwei Dreiecke und ein Gestell; je Taste und je Text ein <c>Label3D</c> waeren bis zu zehn.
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
    /// Die Tafel ist EIN Rechteck aus zwei Dreiecken, wie frueher das Bild (Weisung ARK-141: nie mehr Dreiecke). Was darauf steht, liest der Stoff je Bildpunkt aus
    /// der Tabelle der Tafel (<see cref="Tafel.Tabelle"/>): je Feld von <see cref="Feld"/> Bildpunkten die Teile, die hineinreichen, von hinten nach vorn. Ein Teil sind
    /// vier Eintraege: Ort und Groesse, Farbe, dann Ecken (links oben, rechts oben, rechts unten, links unten) oder Ort im Schriftbild, dann halbe Groesse und Art:
    /// 0 Schriftzeichen, 1 Rechteck mit runden Ecken, 2 Pfeilspitze nach rechts, 3 nach links. UV = Ort auf der Tafel in Bildpunkten (160 je Meter).
    /// UV2.x sagt, was das Rechteck ist: 0 Tafel mit Grund und Rahmen, 1 nur Schrift (weitere Seite des Schriftbilds), 2 einfarbige Flaeche dahinter.
    /// </summary>
    private const string Stoff = """
        shader_type spatial;
        render_mode unshaded, depth_draw_never, shadows_disabled NEBEL;
        uniform sampler2D schrift : filter_linear, repeat_disable;
        uniform highp sampler2D tabelle : filter_nearest, repeat_disable;
        uniform vec2 tafel;
        uniform vec3 grund;
        uniform vec3 rahmen;
        uniform float reichweite = 12.0;

        vec4 eintrag(int nr) {
            return texelFetch(tabelle, ivec2(nr % BREIT, nr / BREIT), 0);
        }

        float voll(float abstand, float weich) {
            return clamp(0.5 - abstand / weich, 0.0, 1.0);
        }

        // OpenGL gibt Farben so aus, wie sie hier stehen, Vulkan und Direct3D rechnen mit Licht
        vec3 licht(vec3 f) {
            return OUTPUT_IS_SRGB ? f : mix(f / 12.92, pow((f + 0.055) / 1.055, vec3(2.4)), step(vec3(0.04045), f));
        }

        void fragment() {
            vec2 schritt = fwidth(UV);
            if (UV2.x > 1.5) {
                ALBEDO = licht(COLOR.rgb);
                ALPHA = COLOR.a;
            } else {
                float weich = max(max(schritt.x, schritt.y), 0.0001);
                vec2 innen = min(UV, tafel - UV);
                float vom_rand = min(innen.x, innen.y);
                vec4 bild = UV2.x > 0.5 ? vec4(0.0) : vec4(licht(mix(grund, rahmen, voll(2.0 - vom_rand, weich) * voll(vom_rand - 8.0, weich))), 1.0);
                ivec2 felder = ivec2(ceil(tafel / FELD));
                ivec2 feld = clamp(ivec2(UV / FELD), ivec2(0), felder - 1);
                vec2 liste = eintrag(feld.y * felder.x + feld.x).xy;
                for (int i = 0; i < int(liste.y); i++) {
                    int nr = int(eintrag(int(liste.x) + i / 4)[i % 4]);
                    vec4 wo = eintrag(nr);
                    vec2 ort = UV - wo.xy;
                    if (any(lessThan(ort, vec2(0.0))) || any(greaterThan(ort, wo.zw))) {
                        continue;
                    }
                    vec4 farbe = eintrag(nr + 1);
                    vec4 ecken = eintrag(nr + 2);
                    vec4 mass = eintrag(nr + 3);
                    float deckt;
                    if (mass.z < 0.5) {
                        vec2 je = ecken.zw / wo.zw;
                        vec3 f = textureLod(schrift, ecken.xy + ort * je, 0.0).rgb;
                        float d = max(min(f.r, f.g), min(max(f.r, f.g), f.b)) - 0.5;
                        vec2 weit = reichweite / vec2(textureSize(schrift, 0));
                        deckt = clamp(d * max(0.5 * dot(weit, 1.0 / max(schritt * je, vec2(0.000001))), 1.0) + 0.5, 0.0, 1.0);
                    } else {
                        vec2 p = ort - wo.zw * 0.5;
                        if (mass.z < 1.5) {
                            float r = p.x < 0.0 ? (p.y < 0.0 ? ecken.x : ecken.w) : (p.y < 0.0 ? ecken.y : ecken.z);
                            vec2 q = abs(p) - mass.xy + r;
                            deckt = voll(min(max(q.x, q.y), 0.0) + length(max(q, vec2(0.0))) - r, weich);
                        } else {
                            p.x *= mass.z < 2.5 ? 1.0 : -1.0;
                            vec2 n = normalize(vec2(mass.y, 2.0 * mass.x));
                            deckt = voll(max(-mass.x - p.x, dot(vec2(p.x - mass.x, abs(p.y)), n)), weich);
                        }
                    }
                    bild = mix(bild, vec4(licht(farbe.rgb), 1.0), deckt * farbe.a);
                }
                ALBEDO = bild.rgb / max(bild.a, 0.0001);
                ALPHA = bild.a;
            }
        }
        """;

    /// <summary>Kantenlaenge eines Felds der Tabelle in Bildpunkten der Tafel und Eintraege je Zeile der Tabelle.</summary>
    private const int Feld = 16, Breit = 128;

    private static readonly Dictionary<bool, Shader> Programme = [];

    /// <summary>Ein Programm fuer alle Tafeln.</summary>
    private static Shader Programm(bool nebel)
    {
        if (!Programme.TryGetValue(nebel, out var programm))
        {
            Programme[nebel] = programm = new Shader
            {
                Code = Stoff.Replace(" NEBEL", nebel ? "" : ", fog_disabled", StringComparison.Ordinal).Replace("BREIT", $"{Breit}", StringComparison.Ordinal)
                    .Replace("FELD", $"{Feld}.0", StringComparison.Ordinal),
            };
        }
        return programm;
    }

    /// <summary>Sammelt die Teile einer Tafel in Bildpunkten (160 je Meter, y nach unten) und macht daraus Netz und Tabelle.</summary>
    private sealed class Tafel(Vector2 size)
    {
        private static readonly Color Tuerkis = new("2fd6c8"), Hell = new("eaf6ff"), Dunkel = new("0b1730"), Grund = new("08101f");
        /// <summary>So weit reicht ein Rechteck ueber seine Form hinaus: Platz fuer die weiche Kante auch aus der Ferne.</summary>
        private const float Saum = 4;

        /// <summary>Ecken und Mass: siehe <see cref="Stoff"/>.</summary>
        private readonly record struct Stueck(Rect2 Wo, Color Farbe, Color Ecken, Color Mass);

        private readonly List<(Rect2 Wo, Color Farbe)> _dahinter = [];
        private readonly List<Stueck> _formen = [];
        private readonly List<(Rid Seite, Stueck Teil)> _zeichen = [];
        private readonly Font _schrift = ArkadeFlaeche.Schrift(ThemeDB.FallbackFont);

        private void Form(Rect2 r, Color c, Color ecken, int art) => _formen.Add(new(r.Grow(Saum), c, ecken, new(r.Size.X / 2, r.Size.Y / 2, art, 0)));

        public void Hinten(Rect2 m, Color c) =>
            _dahinter.Add((new((m.Position.X * JeMeter) + (size.X / 2), (size.Y / 2) - (m.End.Y * JeMeter), m.Size.X * JeMeter, m.Size.Y * JeMeter), c));

        private void Rechteck(Rect2 r, Color c) => Rund(r, c, 0);

        private void Rund(Rect2 r, Color c, float radius) => Rund(r, c, radius, radius, radius, radius);

        private void Rund(Rect2 r, Color c, float linksOben, float rechtsOben, float rechtsUnten, float linksUnten)
        {
            var hoechstens = Math.Min(r.Size.X, r.Size.Y) / 2;
            Form(r, c, new(Math.Min(linksOben, hoechstens), Math.Min(rechtsOben, hoechstens), Math.Min(rechtsUnten, hoechstens), Math.Min(linksUnten, hoechstens)), 1);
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
                        var (uv, bild) = (ts.FontGetGlyphUVRect(font, mass, nr), ts.FontGetGlyphTextureSize(font, mass, nr));
                        _zeichen.Add((seite, new(new(new Vector2(x, ort.Y) + g["offset"].AsVector2() + ts.FontGetGlyphOffset(font, mass, nr), ts.FontGetGlyphSize(font, mass, nr)),
                            farbe, new(uv.Position.X / bild.X, uv.Position.Y / bild.Y, uv.Size.X / bild.X, uv.Size.Y / bild.Y), default)));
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

        /// <summary>Die Flaechen dahinter und die Tafel mit allen Formen und der Schrift der ersten Seite, jede weitere Seite des Schriftbilds als eigene Flaeche.</summary>
        public ArrayMesh Fertig(bool nebel)
        {
            var netz = new ArrayMesh();
            var seiten = _zeichen.GroupBy(z => z.Seite).ToList();
            for (var i = 0; i < Math.Max(1, seiten.Count); i++)
            {
                var st = new SurfaceTool();
                st.Begin(Mesh.PrimitiveType.Triangles);
                var nr = 0;
                foreach (var (wo, farbe) in i == 0 ? _dahinter : [])
                {
                    Viereck(st, ref nr, wo, farbe, 2);
                }
                Viereck(st, ref nr, new(Vector2.Zero, size), Colors.White, i == 0 ? 0 : 1);
                var stoff = new ShaderMaterial { Shader = Programm(nebel) };
                stoff.SetShaderParameter("tafel", size);
                stoff.SetShaderParameter("grund", new Vector3(Grund.R, Grund.G, Grund.B));
                stoff.SetShaderParameter("rahmen", new Vector3(Tuerkis.R, Tuerkis.G, Tuerkis.B));
                stoff.SetShaderParameter("tabelle", Tabelle([.. i == 0 ? _formen : [], .. seiten.Count > 0 ? seiten[i].Select(z => z.Teil) : []]));
                if (seiten.Count > 0)
                {
                    // das Schriftbild gehoert Godots Schrift, C# bekommt nur seine Kennung (so macht es auch Label3D)
                    RenderingServer.MaterialSetParam(stoff.GetRid(), "schrift", seiten[i].Key);
                }
                st.SetMaterial(ArkadeFesthalten.Halten(stoff));
                st.Commit(netz);
            }
            return netz;
        }

        private void Viereck(SurfaceTool st, ref int nr, Rect2 wo, Color farbe, int was)
        {
            foreach (var e in new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) })
            {
                var p = wo.Position + (e * wo.Size);
                st.SetColor(farbe);
                st.SetUV(p);
                st.SetUV2(new(was, 0));
                st.AddVertex(new((p.X - (size.X / 2)) / JeMeter, ((size.Y / 2) - p.Y) / JeMeter, 0));
            }
            foreach (var k in new[] { 0, 1, 2, 0, 2, 3 })
            {
                st.AddIndex(nr + k);
            }
            nr += 4;
        }

        /// <summary>Was wo auf der Tafel steht, als Zahlen fuer den Stoff (kein Bild): erst je Feld Anfang und Laenge seiner Liste, dann die Listen, dann die Teile.</summary>
        private ImageTexture Tabelle(IReadOnlyList<Stueck> teile)
        {
            var (quer, hoch) = ((int)Math.Ceiling(size.X / Feld), (int)Math.Ceiling(size.Y / Feld));
            var listen = Enumerable.Range(0, quer * hoch).Select(f => new Rect2(f % quer * Feld, f / quer * Feld, Feld, Feld))
                .Select(feld => Enumerable.Range(0, teile.Count).Where(t => teile[t].Wo.Intersects(feld)).ToList()).ToList();
            var erstes = listen.Count + listen.Sum(l => (l.Count + 3) / 4);
            var werte = new List<Color>();
            var platz = listen.Count;
            foreach (var l in listen)
            {
                werte.Add(new(platz, l.Count, 0, 0));
                platz += (l.Count + 3) / 4;
            }
            foreach (var l in listen.SelectMany(l => l.Chunk(4)))
            {
                float Nr(int i) => i < l.Length ? erstes + (4 * l[i]) : 0;
                werte.Add(new(Nr(0), Nr(1), Nr(2), Nr(3)));
            }
            werte.AddRange(teile.SelectMany(t => new[] { new Color(t.Wo.Position.X, t.Wo.Position.Y, t.Wo.Size.X, t.Wo.Size.Y), t.Farbe, t.Ecken, t.Mass }));
            var zeilen = (werte.Count + Breit - 1) / Breit;
            var zahlen = new float[zeilen * Breit * 4];
            for (var i = 0; i < werte.Count; i++)
            {
                (zahlen[4 * i], zahlen[(4 * i) + 1], zahlen[(4 * i) + 2], zahlen[(4 * i) + 3]) = (werte[i].R, werte[i].G, werte[i].B, werte[i].A);
            }
            var daten = Image.CreateFromData(Breit, zeilen, false, Image.Format.Rgbaf, System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(zahlen));
            return ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(daten)));
        }
    }
}
