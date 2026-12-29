using System.Globalization;
using Lernplattform.Core.Design;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;
using GD = Godot;

namespace Lernplattform.GodotLernen.Seiten.Zeichnen;

/// <summary>
/// U3 (GU 73): gemeinsamer Teil der gezeichneten Bilder wie EchtBild der App (A 0.77.0, Weisung P12-265): immer aus Daten gezeichnet,
/// Farben der Farbwelt (text, muted, card_alt, accent, border, card), Schrift der Stufe Klein. Die Breite kommt vom
/// <see cref="Bildkasten"/> (<see cref="Ziel"/>); reicht sie nicht fuer die kleinste lesbare Groesse, wird das Bild breiter und
/// seitlich wischbar. Die Rechnung der Unterklassen ist die der App (Planen, Breiten, Render).
/// </summary>
internal abstract partial class EchtBild : GD.Control
{
    /// <summary>Farbwelt der Bilder (gesetzt vom echten Format, das sie baut).</summary>
    public static Palette? Farbwelt { get; set; }

    protected EchtBild()
    {
        var p = Farbwelt ?? throw new InvalidOperationException("EchtBild.Farbwelt fehlt");
        SolidColorBrush B(string n) => new(AppStil.F(p, n));
        Linie = B("text");
        Leise = B("muted");
        Flaeche = B("card_alt");
        Akzent = B("accent");
        Raster = B("border");
        Grund = B("card");
        Groesse = AppStil.G(AppStil.Klein);
        MouseFilter = MouseFilterEnum.Pass;
        Resized += () =>
        {
            Planen(Size.X);
            QueueRedraw();
        };
    }

    public IBrush? Linie { get; set; }
    public IBrush? Leise { get; set; }
    public IBrush? Flaeche { get; set; }
    public IBrush? Akzent { get; set; }
    public IBrush? Raster { get; set; }
    public IBrush? Grund { get; set; }
    public double Groesse { get; set; }

    /// <summary>Verfuegbare Breite (vom Bildkasten); unendlich = bequeme Breite.</summary>
    public double Ziel { get; set; } = double.PositiveInfinity;

    /// <summary>Breite, unter der das Bild nicht mehr lesbar waere (darunter wird gewischt).</summary>
    public double Mindestbreite { get; private set; }

    /// <summary>Schriftgroesse als Mass fuer alles (Abstaende, Symbole), mal <see cref="Massstab"/>.</summary>
    protected double F => Groesse * Massstab;

    /// <summary>Verkleinerung eines Bilds, das sich bis zur Spaltenbreite einpasst (Netzplan-Anlage); 1 = Schrift wie eingestellt.</summary>
    public double Massstab { get; protected set; } = 1;

    /// <summary>Bounds der App (eigene Flaeche ab 0,0).</summary>
    protected Rect Bounds => new(0, 0, Size.X, Size.Y);

    /// <summary>Plant das Bild fuer eine Breite; gibt die Groesse zurueck und merkt sich alles fuer <see cref="Render"/>.</summary>
    protected abstract Size Planen(double breite);

    /// <summary>Stelle (x), die beim Wischen zuerst in der Mitte stehen soll; null = links anfangen.</summary>
    public virtual double? Anfang => null;

    /// <summary>Mindestbreite und bequeme Breite des Bilds bei der aktuellen Schrift.</summary>
    protected abstract (double Mindest, double Bequem) Breiten();

    public abstract void Render(DrawingContext dc);

    public override void _Draw() => Render(new DrawingContext(this));

    /// <summary>MeasureOverride der App: Groesse fuer die Zielbreite (vom Bildkasten), als Mindestgroesse gesetzt.</summary>
    public Size Messen()
    {
        var (mindest, bequem) = Breiten();
        Mindestbreite = mindest;
        var breite = double.IsInfinity(Ziel) ? bequem : Math.Max(mindest, Math.Min(Ziel, bequem));
        var groesse = Planen(breite);
        CustomMinimumSize = new GD.Vector2((float)Math.Ceiling(groesse.Width), (float)Math.Ceiling(groesse.Height));
        return groesse;
    }

    /// <summary>InvalidateMeasure der App: neu messen lassen (der Bildkasten misst beim naechsten Bild).</summary>
    protected void InvalidateMeasure() => Neu?.Invoke();

    /// <summary>InvalidateVisual der App.</summary>
    protected void InvalidateVisual() => QueueRedraw();

    /// <summary>Der Bildkasten misst neu (InvalidateMeasure).</summary>
    public event Action? Neu;

    protected FormattedText Text(string text, IBrush? farbe, double faktor = 1, bool fett = false, double breite = 0)
    {
        var ft = new FormattedText(text, F * faktor, fett, farbe);
        if (breite > 0)
        {
            ft.MaxTextWidth = breite;
            ft.TextAlignment = TextAlignment.Center;
            ft.Trimming = TextTrimming.None;
        }
        return ft;
    }

    /// <summary>Breite des laengsten Worts von <paramref name="text"/> (eine Zelle muss mindestens so breit sein).</summary>
    protected double WortBreite(string text, double faktor = 1, bool fett = false) =>
        text.Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(w => Text(w, Linie, faktor, fett).Width).DefaultIfEmpty(0).Max();

    /// <summary>Text mittig um (x, y) zeichnen (mit fester Breite: mittig in dieser Breite).</summary>
    protected static void Mitte(DrawingContext dc, FormattedText text, double x, double y)
    {
        var breite = text.TextAlignment == TextAlignment.Center ? text.MaxTextWidth : text.Width;
        dc.DrawText(text, new Point(x - breite / 2, y - text.Height / 2));
    }

    protected Pen Stift(double dicke = 1.4, IBrush? farbe = null) => new(farbe ?? Linie, Math.Max(1, dicke * F / 12));

    /// <summary>Pfeilspitze an <paramref name="spitze"/>, aus Richtung <paramref name="von"/>.</summary>
    protected void Pfeil(DrawingContext dc, Point von, Point spitze)
    {
        var dx = spitze.X - von.X;
        var dy = spitze.Y - von.Y;
        var laenge = Math.Sqrt(dx * dx + dy * dy);
        if (laenge < 0.01)
        {
            return;
        }
        var (ux, uy) = (dx / laenge, dy / laenge);
        var l = 0.7 * F;
        var b = 0.35 * F;
        var basis = new Point(spitze.X - ux * l, spitze.Y - uy * l);
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(spitze, true);
            c.LineTo(new Point(basis.X - uy * b, basis.Y + ux * b));
            c.LineTo(new Point(basis.X + uy * b, basis.Y - ux * b));
            c.EndFigure(true);
        }
        dc.DrawGeometry(Linie, null, g);
    }

    protected static StreamGeometry Raute(Point mitte, double breite, double hoehe)
    {
        var g = new StreamGeometry();
        using var c = g.Open();
        c.BeginFigure(new Point(mitte.X, mitte.Y - hoehe / 2), true);
        c.LineTo(new Point(mitte.X + breite / 2, mitte.Y));
        c.LineTo(new Point(mitte.X, mitte.Y + hoehe / 2));
        c.LineTo(new Point(mitte.X - breite / 2, mitte.Y));
        c.EndFigure(true);
        return g;
    }
}

/// <summary>
/// Rahmen fuer ein gezeichnetes Bild wie Bildkasten der App: gibt ihm die verfuegbare Breite, macht es seitlich wischbar, wenn es
/// schmaler nicht lesbar waere ("→ wischen" darunter, Platz fuer die Leiste 12), rollt beim ersten Zeigen zur Anfangsstelle.
/// </summary>
internal sealed partial class Bildkasten : GD.VBoxContainer
{
    private readonly GD.ScrollContainer _rollen;
    private readonly GD.MarginContainer _rand;
    private readonly GD.Label _hinweis;
    private float _breite = -1;

    public Bildkasten(Palette p, EchtBild bild)
    {
        Bild = bild;
        AddThemeConstantOverride("separation", 2);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _rollen = new GD.ScrollContainer
        {
            VerticalScrollMode = GD.ScrollContainer.ScrollMode.Disabled,
            HorizontalScrollMode = GD.ScrollContainer.ScrollMode.Auto,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        // HorizontalAlignment Stretch der App: ist Platz, bekommt das Bild die ganze Breite (Arrange plant mit ihr), sonst seine Mindestbreite
        _rand = new GD.MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _rand.AddChild(bild);
        _rollen.AddChild(_rand);
        _hinweis = AppStil.Text(RechnerTexte.Wischen, AppStil.Klein, false, AppStil.F(p, "muted"));
        _hinweis.HorizontalAlignment = GD.HorizontalAlignment.Right;
        _hinweis.Visible = false;
        AddChild(_rollen);
        AddChild(_hinweis);
        Resized += Messen;
        bild.Neu += () => GD.Callable.From(() =>
        {
            _breite = -1;
            Messen();
        }).CallDeferred();
    }

    public EchtBild Bild { get; }

    public GD.ScrollContainer Rollen => _rollen;

    public bool WischHinweis => _hinweis.Visible;

    private void Messen()
    {
        if (Math.Abs(Size.X - _breite) < 0.5 || Size.X <= 0)
        {
            return;
        }
        _breite = Size.X;
        Bild.Ziel = Size.X;
        var g = Bild.Messen();
        var wischen = g.Width > Size.X + 0.5;
        _hinweis.Visible = wischen;
        _rand.AddThemeConstantOverride("margin_bottom", wischen ? 12 : 0);
        if (wischen && Bild.Anfang is { } x)
        {
            GD.Callable.From(() => _rollen.ScrollHorizontal = (int)Math.Clamp(x - Size.X / 2, 0, Math.Max(0, g.Width - Size.X))).CallDeferred();
        }
    }
}

/// <summary>Bild mit Legende und Knopf "Als Text zeigen" (Textfassung fuer Screenreader und kleine Bildschirme) wie EchtBilder der App.</summary>
internal static class EchtBilder
{
    /// <summary>Netzplan oder Monitor-Bild samt Textfassung; null bei Anlagen ohne Bild.</summary>
    public static GD.VBoxContainer? Anlage(Palette p, EchtAnlage anlage, bool alsText = false)
    {
        EchtBild.Farbwelt = p;
        if (anlage.Netzplan is { } plan)
        {
            var legende = plan.Beschriftet.Select((k, i) => (i + 1).ToString(CultureInfo.InvariantCulture) + "  "
                + plan.Geraet(k.Von).Name + " – " + plan.Geraet(k.Nach).Name + ": " + k.Text).ToList();
            return MitText(p, new NetzplanBild(plan), anlage.Titel, legende, EchtZeichnung.Textfassung(plan), anlage.Zeilen, alsText);
        }
        return anlage.Monitor is { } monitor
            ? MitText(p, new MonitorBild(monitor), anlage.Titel, [], EchtZeichnung.Textfassung(monitor), anlage.Zeilen, alsText)
            : null;
    }

    public static GD.VBoxContainer Diagramm(Palette p, EchtDiagramm diagramm, string titel, bool alsText = false)
    {
        EchtBild.Farbwelt = p;
        return MitText(p, new DiagrammBild(diagramm), titel, [], EchtZeichnung.Textfassung(diagramm), [], alsText);
    }

    /// <summary>A 1.12.0 (Weisung P12-390): Struktogramm samt Textfassung.</summary>
    public static GD.VBoxContainer Struktogramm(Palette p, IReadOnlyList<EchtBlock> bloecke, string titel, bool alsText = false)
    {
        EchtBild.Farbwelt = p;
        return MitText(p, new StruktogrammBild(bloecke), titel, [], EchtStruktogramm.Textfassung(bloecke), [], alsText);
    }

    internal static GD.VBoxContainer MitText(Palette p, EchtBild bild, string titel, IReadOnlyList<string> legende, IReadOnlyList<string> textfassung,
        IReadOnlyList<string> zusatz, bool alsText)
    {
        bild.AccessibilityName = Beschriftungen.Einsetzen(EchtTexte.BildName, titel);
        return MitText(p, new Bildkasten(p, bild), legende, textfassung, zusatz, alsText);
    }

    /// <summary>Wie oben, mit einem beliebigen Bildteil (z. B. Sinnbilder untereinander, L-24 Frage 4 b).</summary>
    internal static GD.VBoxContainer MitText(Palette p, GD.Control bildteil, IReadOnlyList<string> legende, IReadOnlyList<string> textfassung,
        IReadOnlyList<string> zusatz, bool alsText)
    {
        var teil = AppStil.Stapel(6);
        teil.AddChild(bildteil);
        GD.Color F(string n) => AppStil.F(p, n);
        if (legende.Count > 0)
        {
            teil.AddChild(LernTeile.Beschriftung(EchtTexte.Leitungen, p));
            foreach (var zeile in legende)
            {
                teil.AddChild(new LernText(zeile, AppStil.Klein, false, F("text_soft")));
            }
        }
        foreach (var zeile in zusatz)
        {
            teil.AddChild(new LernText(zeile, AppStil.Klein, false, F("text_soft")));
        }
        var text = AppStil.Stapel(4);
        text.Visible = alsText;
        foreach (var zeile in textfassung)
        {
            text.AddChild(new LernText(zeile, AppStil.Klein, false, F("text_soft")));
        }
        var knopf = LernTeile.Knopf(alsText ? EchtTexte.BildZeigen : EchtTexte.AlsText, false, p);
        knopf.SizeFlagsHorizontal = GD.Control.SizeFlags.ShrinkBegin;
        knopf.Pressed += () =>
        {
            text.Visible = !text.Visible;
            var name = text.Visible ? EchtTexte.BildZeigen : EchtTexte.AlsText;
            knopf.Text = name;
            knopf.AccessibilityName = name;
        };
        teil.AddChild(knopf);
        teil.AddChild(text);
        return teil;
    }
}
