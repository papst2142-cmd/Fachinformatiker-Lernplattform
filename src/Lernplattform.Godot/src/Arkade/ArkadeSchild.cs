using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Steuerungshinweis als leuchtende Tafel IN der Spielwelt (Nico 24.12.2026: keine eingeblendeten Fenster). Zeigt je Zeile einen Text und die
/// Tasten dazu, passend zum Geraet, das gerade benutzt wird, und zur echten Belegung. Vorderseite nach +Z, Ursprung = Boden unter der Mitte.
/// Das Bild wird einmal gemalt (nur bei einem Geraetewechsel neu) und kostet dann eine Flaeche und ein Gestell.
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
    private readonly StandardMaterial3D _bild = null!;
    private readonly Vector2 _groesse;
    private int _lauf;

    private static float HochText(Zeile z) => z.Text.Length > 0 ? Hoch : 0;

    public ArkadeSchild()
    {
    }

    /// <param name="unterkante">Abstand der Tafel vom Boden, damit die Figur davor frei bleibt.</param>
    public ArkadeSchild(ArkadeGeraet geraet, IReadOnlyList<Zeile> zeilen, float breite = 4.6f, float unterkante = 2.2f)
    {
        (_geraet, _zeilen) = (geraet, zeilen);
        _groesse = new(breite, (2 * Rand) + zeilen.Sum(z => HochText(z) + (z.Klein.Length > 0 ? HochKlein : 0)));
        var mitte = unterkante + (_groesse.Y / 2);
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        void Kasten(Vector3 ort, Vector3 groesse) => st.AppendFrom(ArkadeFesthalten.Halten(new BoxMesh { Size = groesse }), 0, new(Basis.Identity, ort));
        Kasten(new(0, mitte, -0.08f), new(_groesse.X + 0.16f, _groesse.Y + 0.16f, 0.12f));
        foreach (var s in new[] { -1, 1 })
        {
            Kasten(new(s * _groesse.X * 0.36f, unterkante / 2, -0.08f), new(0.12f, unterkante, 0.1f));
            Kasten(new(s * _groesse.X * 0.36f, 0.04f, 0), new(0.3f, 0.08f, 0.5f));
        }
        AddChild(new MeshInstance3D { Name = "Gestell", Mesh = ArkadeFesthalten.Halten(st.Commit()), MaterialOverride = ArkadeFesthalten.Halten(new StandardMaterial3D { AlbedoColor = new("2a3654"), Roughness = 0.6f, Metallic = 0.3f }) });
        _bild = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new("08101f"), TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
        AddChild(new MeshInstance3D { Name = "Bild", Mesh = ArkadeFesthalten.Halten(new QuadMesh { Size = _groesse }), MaterialOverride = _bild, Position = new(0, mitte, 0) });
    }

    public override void _Ready()
    {
        if (_geraet is not null)
        {
            _geraet.Gewechselt += Malen;
            Malen();
        }
    }

    public override void _ExitTree()
    {
        if (_geraet is not null)
        {
            _geraet.Gewechselt -= Malen;
        }
    }

    private async void Malen()
    {
        var lauf = ++_lauf;
        var px = new Vector2I((int)(_groesse.X * JeMeter), (int)(_groesse.Y * JeMeter));
        var flaeche = new SubViewport { Size = px, RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Disable3D = true, TransparentBg = false, Msaa2D = Viewport.Msaa.Msaa4X };
        flaeche.AddChild(new Blatt { Size = px, Zeilen = _zeilen, Art = _geraet.Jetzt });
        AddChild(flaeche);
        // im ersten Bild das eben gemalte Blatt selbst: Godot malt es vor der Welt. Ohne das waere die Tafel ein Bild lang leer oder zeigte noch das alte Geraet
        (_bild.AlbedoTexture, _bild.AlbedoColor) = (flaeche.GetTexture(), Colors.White);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (!IsInsideTree())
        {
            return;
        }
        // als feste Textur mit Verkleinerungsstufen, sonst flimmert die Schrift aus der Ferne
        if (lauf == _lauf)
        {
            if (flaeche.GetTexture().GetImage() is { } b && !b.IsEmpty())
            {
                b.GenerateMipmaps();
                // Bild und neue Textur festhalten, bis Godot sie selbst haelt (Weisung ARK-126, wie Netze und Stoffe)
                _bild.AlbedoTexture = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(b)));
            }
            else
            {
                (_bild.AlbedoTexture, _bild.AlbedoColor) = (null, new("08101f"));
            }
        }
        flaeche.QueueFree();
    }

    private sealed partial class Blatt : Control
    {
        private static readonly Color Tuerkis = new("2fd6c8"), Hell = new("eaf6ff"), Dunkel = new("0b1730");

        public IReadOnlyList<Zeile> Zeilen { get; init; } = [];
        public ArkadeGeraet.Art Art { get; init; }

        // Erst sammeln, dann malen: alle Formen sind EIN Zeichenaufruf, die Schrift einer je Groesse. Einzeln gemalt waren es 29 Aufrufe in einem
        // Bild, und das bei jedem Geraetewechsel mitten im Spiel (gemessen in Aeterna Teil A, Grenze 32 fuer das ganze Bild).
        private readonly List<Vector2> _punkte = [];
        private readonly List<Color> _farben = [];
        private readonly List<int> _ecken = [];
        private readonly List<(Vector2 Ort, string Text, HorizontalAlignment Lage, float Breit, int Groesse, Color Farbe)> _texte = [];

        public override void _Draw()
        {
            _punkte.Clear();
            _farben.Clear();
            _ecken.Clear();
            _texte.Clear();
            var schrift = GetThemeDefaultFont();
            Sammeln(schrift);
            RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), [.. _ecken], [.. _punkte], [.. _farben]);
            foreach (var t in _texte.OrderBy(t => t.Groesse))
            {
                DrawString(schrift, t.Ort, t.Text, t.Lage, t.Breit, t.Groesse, t.Farbe);
            }
        }

        private void Schreiben(Vector2 ort, string text, HorizontalAlignment lage, float breit, int groesse, Color farbe) =>
            _texte.Add((ort, text, lage, breit, groesse, farbe));

        /// <summary>Gewoelbtes Vieleck als Faecher in das gemeinsame Netz.</summary>
        private void Form(IReadOnlyList<Vector2> rand, Color c)
        {
            var a = _punkte.Count;
            _punkte.AddRange(rand);
            _farben.AddRange(Enumerable.Repeat(c, rand.Count));
            for (var i = 2; i < rand.Count; i++)
            {
                _ecken.AddRange([a, a + i - 1, a + i]);
            }
        }

        private void Rechteck(Rect2 r, Color c) => Form([r.Position, new(r.End.X, r.Position.Y), r.End, new(r.Position.X, r.End.Y)], c);

        private void Sammeln(Font schrift)
        {
            Rechteck(new(Vector2.Zero, Size), new("08101f"));
            Rechteck(new(Vector2.One * 2, Size - (Vector2.One * 4)), Tuerkis);
            Rechteck(new(Vector2.One * 8, Size - (Vector2.One * 16)), new("08101f"));
            var y = Rand * JeMeter;
            foreach (var z in Zeilen)
            {
                var h = HochText(z) * JeMeter;
                // „Stick“ fuer links und rechts nur einmal, eine Taste darf doppelt stehen (zweimal druecken)
                var zeichen = z.Aufgaben.SelectMany(a => ArkadeEingabe.Zeichen(a, Art)).ToList();
                zeichen = [.. zeichen.Where((s, i) => s.Form != ArkadeZeichenForm.Wort || zeichen.IndexOf(s) == i)];
                var breiten = zeichen.Select(s => Breite(schrift, s, h)).ToList();
                var x = Size.X - (Rand * JeMeter) - breiten.Sum(b => b + 10);
                var platz = x - (Rand * JeMeter) - 12;
                // lange Texte werden kleiner statt abgeschnitten
                var s0 = (int)(0.44f * JeMeter);
                var lang = schrift.GetStringSize(z.Text, HorizontalAlignment.Left, -1, s0).X;
                var g = lang > platz ? (int)(s0 * platz / lang) : s0;
                Schreiben(new((Rand * JeMeter) + 6, y + (h / 2) + (g * 0.36f)), z.Text, HorizontalAlignment.Left, -1, g, Hell);
                for (var i = 0; i < zeichen.Count; i++)
                {
                    x += 10;
                    Malen(schrift, zeichen[i], new(x, y + (h * 0.08f), breiten[i], h * 0.84f));
                    x += breiten[i];
                }
                y += h;
                if (z.Klein.Length > 0)
                {
                    var breit = Size.X - (2 * Rand * JeMeter) - 12;
                    var (k0, k) = ((int)(0.32f * JeMeter), schrift.GetStringSize(z.Klein, HorizontalAlignment.Left, -1, (int)(0.32f * JeMeter)).X);
                    var kg = k > breit ? (int)(k0 * breit / k) : k0;
                    Schreiben(new((Rand * JeMeter) + 6, y + (HochKlein * JeMeter * 0.68f)), z.Klein, HorizontalAlignment.Left, -1, kg, Tuerkis);
                    y += HochKlein * JeMeter;
                }
            }
        }

        private const float KnopfSchrift = 0.46f;

        private static float Breite(Font f, ArkadeZeichen z, float h) => z.Form switch
        {
            ArkadeZeichenForm.Taste or ArkadeZeichenForm.Wort => Math.Max(h * 0.84f, f.GetStringSize(z.Text, HorizontalAlignment.Left, -1, (int)(h * 0.5f)).X + (h * 0.4f)),
            // rund, solange der Name hineinpasst; „Start“ wird laenglich
            ArkadeZeichenForm.Knopf => z.Text.Length <= 2 ? h * 0.84f : f.GetStringSize(z.Text, HorizontalAlignment.Left, -1, (int)(h * 0.84f * KnopfSchrift)).X + (h * 0.5f),
            ArkadeZeichenForm.MausZeigen => h * 0.95f,
            _ => h * 0.62f,
        };

        private void Malen(Font f, ArkadeZeichen z, Rect2 r)
        {
            void Mitte(string t, Color c, float hoch)
            {
                var g = (int)hoch;
                Schreiben(new(r.Position.X, r.GetCenter().Y + (g * 0.36f)), t, HorizontalAlignment.Center, r.Size.X, g, c);
            }
            switch (z.Form)
            {
                case ArkadeZeichenForm.Taste:
                    Rund(new(r.Position + new Vector2(0, 6), r.Size), new("8fa3c4"), 14);
                    Rund(new(r.Position, r.Size - new Vector2(0, 4)), Hell, 14);
                    Mitte(z.Text, Dunkel, r.Size.Y * 0.56f);
                    break;
                case ArkadeZeichenForm.Wort:
                    Rund(r, new(0.18f, 0.84f, 0.78f, 0.22f), 26);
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
                foreach (var s in new[] { -1, 1 })
                {
                    var spitze = new Vector2(s < 0 ? r.Position.X : r.End.X, r.GetCenter().Y);
                    Form([spitze, spitze + new Vector2(-s * 15, -13), spitze + new Vector2(-s * 15, 13)], an);
                }
            }
        }

        private void Rund(Rect2 r, Color c, float radius) => Rund(r, c, radius, radius, radius, radius);

        private void Rund(Rect2 r, Color c, float linksOben, float rechtsOben, float rechtsUnten, float linksUnten)
        {
            const int Schritte = 12;
            var rand = new List<Vector2>();
            void Ecke(Vector2 ecke, Vector2 innen, float radius, float ab)
            {
                radius = Math.Min(radius, Math.Min(r.Size.X, r.Size.Y) / 2);
                var m = ecke + (innen * radius);
                for (var i = 0; i <= (radius > 0 ? Schritte : 0); i++)
                {
                    rand.Add(m + (Vector2.FromAngle(ab + (Mathf.Pi / 2 * i / Schritte)) * radius));
                }
            }
            Ecke(r.Position, new(1, 1), linksOben, Mathf.Pi);
            Ecke(new(r.End.X, r.Position.Y), new(-1, 1), rechtsOben, Mathf.Pi * 1.5f);
            Ecke(r.End, new(-1, -1), rechtsUnten, 0);
            Ecke(new(r.Position.X, r.End.Y), new(1, -1), linksUnten, Mathf.Pi / 2);
            Form(rand, c);
        }
    }
}
