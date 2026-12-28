using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>Etwas zum Druecken auf der Anzeige, in Einheiten der Anzeige. Leere <paramref name="Id"/> = eine Tafel, die Klicks nur aufhaelt.</summary>
public readonly record struct DrKnopf(string Id, Rect2 Ort, bool Aktiv, bool Rund);

/// <summary>
/// Malt die ganze Anzeige in einer Flaeche. Grund: die Oberflaeche zaehlt bei der Grenze von 32 Aufrufen mit, und jeder Godot-<c>Button</c>
/// kostet zwei. Hier liegen je Ebene erst alle Bilder aus einem Symbolbild, dann alle Texte: das sind zwei bis drei Aufrufe fuer alles.
/// Eine Einheit ist 1/720 der Bildhoehe (bei schmalen Bildern 1/1280 der Breite).
/// </summary>
public sealed partial class DrMaler : Control
{
    public static readonly Color Gold = new(0.93f, 0.76f, 0.38f), Dunkel = new(0.07f, 0.06f, 0.11f, 0.88f), Hell = new(0.97f, 0.95f, 0.9f), Leise = new(0.74f, 0.71f, 0.68f), Knopfbraun = new(0.52f, 0.34f, 0.08f, 0.97f), Aus = new(0.2f, 0.18f, 0.23f, 0.95f);

    private readonly record struct Bild(int Ebene, string Symbol, Rect2 Ort, Color Farbe, float Anteil);
    private readonly record struct Schrift(int Ebene, Vector2 Ort, string Text, int Groesse, Color Farbe, bool Fett);

    private readonly Dictionary<string, Rect2> _symbole = [];
    private readonly Texture2D _textur;
    private readonly Font _normal = ThemeDB.FallbackFont;
    private readonly Font _fett = new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.7f };
    private readonly List<Bild> _bilder = [];
    private readonly List<Schrift> _schriften = [];
    private readonly HashSet<string> _zuLang = [];
    private readonly StyleBoxTexture _kasten;
    private readonly StyleBoxTexture _rahmen;

    public DrMaler()
    {
        Name = "Anzeige";
        MouseFilter = MouseFilterEnum.Ignore;
        ProcessMode = ProcessModeEnum.Always;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        SetAnchorsPreset(LayoutPreset.FullRect);
        foreach (var (name, r) in DrBild.Lesen("symbole.json"))
        {
            var z = r.AsFloat32Array();
            _symbole[(string)name] = new Rect2(z[0], z[1], z[2], z[3]);
        }
        var bild = GD.Load<Texture2D>(DrBild.Ordner + "symbole.png").GetImage();
        bild.GenerateMipmaps();
        _textur = ImageTexture.CreateFromImage(bild);
        _kasten = Teiler("kasten");
        _rahmen = Teiler("rahmen");
    }

    /// <summary>Bildpunkte je Einheit.</summary>
    public float Mass => Math.Max(0.25f, Math.Min(Size.X / 1280, Size.Y / 720));

    /// <summary>Breite und Hoehe des Bilds in Einheiten, mindestens 1280 x 720.</summary>
    public Vector2 Flaeche => Size / Mass;

    /// <summary>Die Ebene, auf die gerade gemalt wird: jede liegt mit Bildern und Text ueber der vorigen.</summary>
    public int Ebene { get; set; }

    /// <summary>Was gerade zu druecken ist, das oberste zuletzt.</summary>
    public List<DrKnopf> Knoepfe { get; } = [];

    /// <summary>Alle Texte des Bilds (Proben).</summary>
    public IEnumerable<string> Texte => _schriften.Select(s => s.Text);

    /// <summary>Texte, die jemals nicht in ihren Platz passten: jede Tafel hat eine feste Groesse nach dem laengsten Text (ARK-59).</summary>
    public IReadOnlyCollection<string> ZuLang => _zuLang;

    private StyleBoxTexture Teiler(string name)
    {
        var s = new StyleBoxTexture { Texture = _textur, RegionRect = _symbole[name] };
        s.SetTextureMarginAll(16);
        return s;
    }

    public void Neu()
    {
        _bilder.Clear();
        _schriften.Clear();
        Knoepfe.Clear();
        Ebene = 0;
        QueueRedraw();
    }

    public Vector2 InEinheiten(Vector2 bildpunkte) => bildpunkte / Mass;

    public DrKnopf? KnopfBei(Vector2 bildpunkte)
    {
        var p = InEinheiten(bildpunkte);
        for (var i = Knoepfe.Count - 1; i >= 0; i--)
        {
            var k = Knoepfe[i];
            // runde Knoepfe nehmen auch einen Finger, der knapp daneben liegt
            if (k.Rund ? k.Ort.GetCenter().DistanceTo(p) <= k.Ort.Size.X * 0.58f : k.Ort.HasPoint(p))
            {
                return k;
            }
        }
        return null;
    }

    // ---------------- Bausteine
    public void Symbol(string name, Vector2 mitte, float gross, Color? farbe = null) => _bilder.Add(new(Ebene, name, new Rect2(mitte - (Vector2.One * gross / 2), Vector2.One * gross), farbe ?? Colors.White, 1));

    /// <summary>Nur der untere Teil des Symbols, z. B. wie weit eine Faehigkeit geladen ist.</summary>
    public void SymbolTeil(string name, Vector2 mitte, float gross, Color farbe, float anteil) => _bilder.Add(new(Ebene, name, new Rect2(mitte - (Vector2.One * gross / 2), Vector2.One * gross), farbe, Mathf.Clamp(anteil, 0, 1)));

    public void Flaechig(Rect2 r, Color farbe) => _bilder.Add(new(Ebene, "weiss", r, farbe, 1));

    public void Kasten(Rect2 r, Color? grund = null, Color? rand = null, bool haeltAuf = true)
    {
        _bilder.Add(new(Ebene, "kasten", r, grund ?? Dunkel, 1));
        _bilder.Add(new(Ebene, "rahmen", r, rand ?? Gold, 1));
        if (haeltAuf)
        {
            Knoepfe.Add(new("", r, true, false));
        }
    }

    public float Breite(string text, float groesse, bool fett = false) => (fett ? _fett : _normal).GetStringSize(text, fontSize: Punkte(groesse)).X / Mass;

    private int Punkte(float groesse) => Math.Max(6, Mathf.RoundToInt(groesse * Mass));

    /// <summary>Eine Zeile; <paramref name="ort"/> ist die Grundlinie links, in der Mitte oder rechts des Platzes <paramref name="breite"/>.</summary>
    public void Text(Vector2 ort, string text, float groesse, Color? farbe = null, float breite = 0, HorizontalAlignment lage = HorizontalAlignment.Left, bool fett = false, bool schatten = false)
    {
        var b = Breite(text, groesse, fett);
        if (breite > 0)
        {
            if (b > breite + 0.5f)
            {
                Merken(text, $"{b:0} statt {breite:0}");
            }
            ort.X += lage switch { HorizontalAlignment.Center => (breite - b) / 2, HorizontalAlignment.Right => breite - b, _ => 0 };
        }
        if (schatten)
        {
            foreach (var d in new[] { new Vector2(1.6f, 1.6f), new Vector2(-1.2f, 1.2f), new Vector2(0, -1.4f) })
            {
                _schriften.Add(new(Ebene, ort + d, text, Punkte(groesse), new Color(0.02f, 0.02f, 0.05f, 0.8f), fett));
            }
        }
        _schriften.Add(new(Ebene, ort, text, Punkte(groesse), farbe ?? Hell, fett));
    }

    /// <summary>Mehrere Zeilen mit Umbruch in einem festen Platz; gibt die Hoehe zurueck.</summary>
    public float Absatz(Rect2 platz, string text, float groesse, Color? farbe = null, bool fett = false)
    {
        var zeile = "";
        var y = platz.Position.Y + groesse;
        var hoch = groesse * 1.32f;
        void Fertig()
        {
            if (y > platz.End.Y + 0.5f)
            {
                Merken(text, $"hoeher als {platz.Size.Y:0}");
            }
            Text(new Vector2(platz.Position.X, y), zeile, groesse, farbe, platz.Size.X, fett: fett);
            y += hoch;
        }
        foreach (var wort in text.Split(' '))
        {
            var mit = zeile.Length == 0 ? wort : $"{zeile} {wort}";
            if (zeile.Length > 0 && Breite(mit, groesse, fett) > platz.Size.X)
            {
                Fertig();
                zeile = wort;
            }
            else
            {
                zeile = mit;
            }
        }
        Fertig();
        return y - platz.Position.Y - groesse;
    }

    private void Merken(string text, string wie)
    {
        if (_zuLang.Add(text))
        {
            GD.Print($"ANZEIGE zu lang: {text} ({wie})");
        }
    }

    // ---------------- Knoepfe
    public void Knopf(string id, Rect2 r, string text, bool aktiv = true, bool gewaehlt = false, float groesse = 18, string symbol = "", bool stark = false, Color? grund = null)
    {
        var drauf = aktiv && Unter == id;
        var g = !aktiv ? Aus : grund ?? (stark || gewaehlt ? Knopfbraun : new Color(0.15f, 0.13f, 0.21f, 0.96f));
        Kasten(r, drauf ? g.Lightened(0.14f) : g, !aktiv ? new Color(0.45f, 0.43f, 0.42f) : drauf ? Colors.White : Gold, haeltAuf: false);
        var platz = r.GrowIndividual(-8, 0, -8, 0);
        if (symbol.Length > 0)
        {
            var b = Breite(text, groesse, true) + (groesse * 1.5f);
            var x = r.GetCenter().X - (b / 2);
            Symbol(symbol, new Vector2(x + (groesse * 0.6f), r.GetCenter().Y), groesse * 1.35f, aktiv ? null : new Color(0.6f, 0.6f, 0.6f));
            Text(new Vector2(x + (groesse * 1.5f), r.GetCenter().Y + (groesse * 0.36f)), text, groesse, aktiv ? Hell : Leise, platz.End.X - x - (groesse * 1.5f), fett: true);
        }
        else if (text.Length > 0)
        {
            Text(new Vector2(platz.Position.X, r.GetCenter().Y + (groesse * 0.36f)), text, groesse, aktiv ? Hell : Leise, platz.Size.X, HorizontalAlignment.Center, fett: true);
        }
        Knoepfe.Add(new(id, r, aktiv, false));
    }

    /// <summary>Runder Knopf mit Symbol oder Text.</summary>
    public void Rund(string id, Vector2 mitte, float r, string symbol, string text = "", bool aktiv = true, bool gewaehlt = false, Color? rand = null, Color? farbe = null, float symbolGross = 1.15f)
    {
        var drauf = aktiv && Unter == id;
        Symbol("scheibe", mitte, r * 2, drauf ? new Color(0.24f, 0.21f, 0.32f, 0.97f) : new Color(0.09f, 0.08f, 0.14f, 0.93f));
        if (symbol.Length > 0)
        {
            Symbol(symbol, mitte, r * symbolGross, aktiv ? farbe : new Color(0.5f, 0.5f, 0.52f, 0.9f));
        }
        if (text.Length > 0)
        {
            Text(new Vector2(mitte.X - r, mitte.Y + (r * 0.26f)), text, r * 0.74f, aktiv ? Hell : Leise, r * 2, HorizontalAlignment.Center, fett: true);
        }
        Symbol("reif", mitte, r * 2, gewaehlt || drauf ? Colors.White : aktiv ? rand ?? Gold : new Color(0.45f, 0.43f, 0.45f));
        Knoepfe.Add(new(id, new Rect2(mitte - (Vector2.One * r), Vector2.One * r * 2), aktiv, true));
    }

    /// <summary>Kennung des Knopfs unter dem Zeiger (aus dem vorigen Bild), er leuchtet auf.</summary>
    public string Unter { get; set; } = "";

    public override void _Draw()
    {
        var m = Mass;
        foreach (var ebene in _bilder.Select(b => b.Ebene).Concat(_schriften.Select(s => s.Ebene)).Distinct().Order().ToArray())
        {
            foreach (var b in _bilder.Where(b => b.Ebene == ebene))
            {
                var r = new Rect2(b.Ort.Position * m, b.Ort.Size * m);
                switch (b.Symbol)
                {
                    case "kasten" or "rahmen":
                        var s = b.Symbol == "kasten" ? _kasten : _rahmen;
                        s.ModulateColor = b.Farbe;
                        DrawStyleBox(s, r);
                        break;
                    default:
                        var quelle = _symbole[b.Symbol];
                        if (b.Anteil < 1)
                        {
                            quelle = new Rect2(quelle.Position + new Vector2(0, quelle.Size.Y * (1 - b.Anteil)), quelle.Size * new Vector2(1, b.Anteil));
                            r = new Rect2(r.Position + new Vector2(0, r.Size.Y * (1 - b.Anteil)), r.Size * new Vector2(1, b.Anteil));
                        }
                        DrawTextureRectRegion(_textur, r, quelle, b.Farbe);
                        break;
                }
            }
            foreach (var fett in new[] { false, true })
            {
                foreach (var t in _schriften.Where(t => t.Ebene == ebene && t.Fett == fett))
                {
                    DrawString(fett ? _fett : _normal, t.Ort * m, t.Text, fontSize: t.Groesse, modulate: t.Farbe);
                }
            }
        }
    }
}
