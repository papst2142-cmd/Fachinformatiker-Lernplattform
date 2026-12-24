using Godot;

namespace Lernplattform.GodotSpiel;

// Phase 2 Teil P2-C: Godot-Bausteine, mit denen Haupt.SpielTafelZeichnen.cs die Bausteine der Tafel zeichnet (gleiche Masse wie
// die Avalonia-Tafel der App: runde Flaechen mit Rand und Verlauf, Raster mit Auto/*-Spalten, Kopfzeile, Text neben oder unter
// Knoepfen). Nur Anordnen und Zeichnen, keine Spielregel.

/// <summary>Runde Flaeche (Farbe oder waagrechter Verlauf) mit Rand und Innenabstand um genau ein Kind (Border der App).</summary>
public partial class Kasten : Container
{
    public Color Fuellung = Colors.Transparent;
    public Color? Bis;
    public Color Rand = Colors.Transparent;
    public float RandBreite;
    public float Ecken;
    public Vector4 Innen;   // links, oben, rechts, unten
    public float MindestHoehe;
    /// <summary>
    /// Tippen/Klicken. Patch 2a (SL 631): ein Kasten mit Klick ist auch mit Controller und Tastatur waehlbar (Godots Fokus, ui_up/down,
    /// ui_focus_next/prev) und loest mit ui_accept aus. Der Rahmen der Wahl erscheint nur, wenn sie von Controller oder Tastatur kommt
    /// (Godot verbirgt den Fokus nach einem Mausklick oder Tippen: <c>HasFocus(true)</c>), Maus und Finger sehen nichts Neues.
    /// </summary>
    public Action? Klick
    {
        get => _klick;
        set
        {
            _klick = value;
            FocusMode = value is null ? FocusModeEnum.None : FocusModeEnum.All;
        }
    }

    private Action? _klick;

    /// <summary>Farbe des Rahmens der Wahl (Controller/Tastatur); setzt die Tafel aus der Farbwelt.</summary>
    public static Color WahlFarbe = new(0.13f, 0.83f, 0.93f);

    private Vector2 _druck;
    private bool _gedrueckt;

    public override Vector2 _GetMinimumSize()
    {
        var kind = Kind();
        var m = kind?.GetCombinedMinimumSize() ?? Vector2.Zero;
        return new Vector2(m.X + Innen.X + Innen.Z, Math.Max(MindestHoehe, m.Y + Innen.Y + Innen.W));
    }

    private Godot.Control? Kind() => GetChildCount() > 0 ? GetChild(0) as Godot.Control : null;

    public override void _Notification(int what)
    {
        if (what is (int)NotificationFocusEnter or (int)NotificationFocusExit)
        {
            QueueRedraw();
        }
        if (what == NotificationSortChildren && Kind() is { } kind)
        {
            FitChildInRect(kind, new Rect2(Innen.X, Innen.Y, Math.Max(0, Size.X - Innen.X - Innen.Z), Math.Max(0, Size.Y - Innen.Y - Innen.W)));
        }
    }

    public override void _Draw()
    {
        TafelMalen.Flaeche(this, new Rect2(Vector2.Zero, Size), Fuellung, Bis, Rand, RandBreite, Ecken);
        if (Klick is not null && HasFocus(true))
        {
            var breite = Math.Max(2f, RandBreite * 2);
            TafelMalen.Flaeche(this, new Rect2(Vector2.Zero, Size), Colors.Transparent, null, WahlFarbe, breite, Ecken);
        }
    }

    public override void _GuiInput(InputEvent e)
    {
        if (Klick is null)
        {
            return;
        }
        // Patch 2a (SL 631): Controller (Knopf von „Handeln“) oder Tastatur bestaetigt die sichtbare Wahl
        if (HasFocus(true) && e.IsActionPressed("ui_accept", false, true))
        {
            AcceptEvent();
            Klick();
            return;
        }
        // Tippen/Klicken: druecken und loslassen ohne grosses Ziehen (Ziehen rollt den Bildlauf)
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } m)
        {
            if (m.Pressed)
            {
                _druck = m.GlobalPosition;
                _gedrueckt = true;
            }
            else if (_gedrueckt)
            {
                _gedrueckt = false;
                if (m.GlobalPosition.DistanceTo(_druck) < 12 && GetGlobalRect().HasPoint(m.GlobalPosition))
                {
                    AcceptEvent();
                    Klick();
                }
            }
        }
    }
}

/// <summary>Raster mit Spalten "Auto", "*", "2*" oder fester Breite (Grid der App; Zeile = "Auto,*,Auto").</summary>
public partial class Raster : Container
{
    public string[] Spalten = ["*"];
    public string[] Reihen = ["Auto"];
    public float SpaltenAbstand;
    public float ReihenAbstand;
    public float FesteHoehe = -1;
    public Func<Godot.Control, float>? NatuerlicheBreite;

    private (int Spalte, int Reihe, int SpSp, int ReSp) Lage(Godot.Control c) =>
        c.GetMeta("raster", default(Vector4I)).AsVector4I() is var v ? (v.X, v.Y, Math.Max(1, v.Z), Math.Max(1, v.W)) : (0, 0, 1, 1);

    private IEnumerable<Godot.Control> Kinder() => GetChildren().OfType<Godot.Control>().Where(c => c.Visible);

    private static bool Auto(string d) => d.Equals("Auto", StringComparison.OrdinalIgnoreCase);

    private static float Stern(string d) => d.EndsWith('*') ? (d.Length == 1 ? 1f : float.Parse(d[..^1], System.Globalization.CultureInfo.InvariantCulture)) : 0f;

    private static float? Fest(string d) => !Auto(d) && !d.EndsWith('*') ? float.Parse(d, System.Globalization.CultureInfo.InvariantCulture) : null;

    private float Breite(Godot.Control c) => NatuerlicheBreite?.Invoke(c) ?? c.GetCombinedMinimumSize().X;

    /// <summary>Spaltenbreiten fuer eine Gesamtbreite (Auto = natuerliche Breite, Rest nach Sternen).</summary>
    private float[] SpaltenBreiten(float gesamt, float massstab)
    {
        var b = new float[Spalten.Length];
        var genutzt = 0f;
        for (var i = 0; i < Spalten.Length; i++)
        {
            if (Fest(Spalten[i]) is { } f)
            {
                b[i] = f * massstab;
            }
            else if (Auto(Spalten[i]))
            {
                b[i] = Kinder().Where(c => Lage(c).Spalte == i && Lage(c).SpSp == 1).Select(Breite).DefaultIfEmpty(0).Max();
            }
            genutzt += b[i];
        }
        // wie Avalonia-Grid (ColumnSpacing): Abstand zwischen allen Spalten, auch neben leeren (Bau.Zeile "Auto,*,Auto"
        // ohne Vorderteil ruckt den Text so um den Abstand ein, wie in der App)
        var abstaende = SpaltenAbstand * Math.Max(0, Spalten.Length - 1);
        var rest = Math.Max(0, gesamt - genutzt - abstaende);
        var sterne = Spalten.Sum(Stern);
        for (var i = 0; i < Spalten.Length; i++)
        {
            if (Stern(Spalten[i]) is > 0 and var st)
            {
                b[i] = sterne > 0 ? rest * st / sterne : 0;
            }
        }
        return b;
    }

    public float Massstab = 1;

    /// <summary>Breite (Hoehe) ueber mehrere Spalten (Reihen) samt den Abstaenden dazwischen.</summary>
    private static float Spanne(float[] masse, int von, int anzahl, float abstand)
    {
        var n = Math.Min(anzahl, masse.Length - von);
        return Enumerable.Range(von, n).Sum(i => masse[i]) + (abstand * Math.Max(0, n - 1));
    }

    private (float[] Spalten, float[] Reihen) Masse(float gesamt)
    {
        var sp = SpaltenBreiten(gesamt, Massstab);
        var re = new float[Math.Max(1, Reihen.Length)];
        foreach (var c in Kinder())
        {
            var (s, r, ss, _) = Lage(c);
            r = Math.Min(r, re.Length - 1);
            var w = Spanne(sp, s, ss, SpaltenAbstand);
            var h = HoeheBei(c, w);
            re[r] = Math.Max(re[r], h);
        }
        if (FesteHoehe >= 0)
        {
            re[0] = Math.Max(re[0], FesteHoehe);
        }
        return (sp, re);
    }

    /// <summary>Hoehe eines Kinds bei einer Breite (Text mit Umbruch: an der Breite gemessen).</summary>
    private static float HoeheBei(Godot.Control c, float w)
    {
        if (c is Godot.Label l && l.AutowrapMode != TextServer.AutowrapMode.Off)
        {
            var schrift = l.GetThemeFont("font");
            var groesse = l.GetThemeFontSize("font_size");
            var t = schrift.GetMultilineStringSize(Haupt.TextBei(l, w), Godot.HorizontalAlignment.Left, Math.Max(1, w), groesse, -1, TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive | TextServer.LineBreakFlag.Mandatory);
            return Math.Max(c.GetCombinedMinimumSize().Y, t.Y);
        }
        return c.GetCombinedMinimumSize().Y;
    }

    public override Vector2 _GetMinimumSize()
    {
        var breite = Size.X > 0 ? Size.X : 0;
        var (sp, re) = Masse(breite);
        var autoBreite = Spalten.Select((d, i) => Auto(d) || Fest(d) is not null ? sp[i] : 0).Sum() + (SpaltenAbstand * Math.Max(0, Spalten.Length - 1));
        var h = re.Sum() + (ReihenAbstand * Math.Max(0, re.Length - 1));
        return new Vector2(autoBreite, h);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            UpdateMinimumSize();
        }
        if (what != NotificationSortChildren)
        {
            return;
        }
        var (sp, re) = Masse(Size.X);
        var x = new float[sp.Length + 1];
        for (var i = 0; i < sp.Length; i++)
        {
            x[i + 1] = x[i] + sp[i] + SpaltenAbstand;
        }
        var y = new float[re.Length + 1];
        for (var i = 0; i < re.Length; i++)
        {
            y[i + 1] = y[i] + re[i] + ReihenAbstand;
        }
        foreach (var c in Kinder())
        {
            var (s, r, ss, rs) = Lage(c);
            r = Math.Min(r, re.Length - 1);
            var w = Spanne(sp, s, ss, SpaltenAbstand);
            var h = Spanne(re, r, rs, ReihenAbstand);
            FitChildInRect(c, new Rect2(x[s], y[r], w, h));
            // senkrecht nicht gestreckt (Text mittig neben einer mehrzeiligen Unterschrift): die Hoehe an der echten Breite
            // messen; die Mindesthoehe eines Labels mit Umbruch stammt sonst noch von einer schmaleren Breite
            if ((c.SizeFlagsVertical & SizeFlags.Fill) == 0)
            {
                var ch = Math.Min(h, HoeheBei(c, c.Size.X));
                if (c is Godot.Label l && l.AutowrapMode != TextServer.AutowrapMode.Off)
                {
                    var schrift = l.GetThemeFont("font");
                    var groesse = l.GetThemeFontSize("font_size");
                    ch = Math.Min(h, schrift.GetMultilineStringSize(Haupt.TextBei(l, c.Size.X), Godot.HorizontalAlignment.Left, Math.Max(1, c.Size.X), groesse, -1, TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive | TextServer.LineBreakFlag.Mandatory).Y);
                }
                var mitte = (c.SizeFlagsVertical & SizeFlags.ShrinkCenter) == SizeFlags.ShrinkCenter;
                var ende = (c.SizeFlagsVertical & SizeFlags.ShrinkEnd) == SizeFlags.ShrinkEnd;
                var oben = y[r] + (ende ? h - ch : mitte ? (h - ch) / 2 : 0);
                c.Position = new Vector2(c.Position.X, oben);
                c.Size = new Vector2(c.Size.X, ch);
            }
        }
    }
}

/// <summary>Kopfzeile (KopfZeile der App): Krumen links, rechts Geld und „Zurück“; passen die Krumen nicht daneben, untereinander.</summary>
public partial class KopfZeileGodot : Container
{
    private readonly Godot.Control _links;
    private readonly Godot.Control _rechts;
    private readonly float _abstand;
    private readonly Func<float> _massstab;

    public KopfZeileGodot() : this(new Godot.Control(), new Godot.Control(), 0, () => 1) { }

    public KopfZeileGodot(Godot.Control links, Godot.Control rechts, float abstand, Func<float> massstab)
    {
        (_links, _rechts, _abstand, _massstab) = (links, rechts, abstand, massstab);
        AddChild(links);
        AddChild(rechts);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }

    public bool Untereinander { get; private set; }

    private float NatuerlichLinks() => _links is Godot.Label l
        ? l.GetThemeFont("font").GetStringSize(Haupt.RohText(l), Godot.HorizontalAlignment.Left, -1, l.GetThemeFontSize("font_size")).X
        : _links.GetCombinedMinimumSize().X;

    public override Vector2 _GetMinimumSize()
    {
        var r = _rechts.GetCombinedMinimumSize();
        var a = _abstand * _massstab();
        var daneben = Size.X - r.X - a;
        // Vergleich nach Rundung auf Bildpunkte (nie mit fester Zugabe)
        Untereinander = Size.X > 0 && MathF.Ceiling(NatuerlichLinks()) > MathF.Round(daneben);
        var lh = _links.GetCombinedMinimumSize().Y;
        return Untereinander ? new Vector2(r.X, lh + (4 * _massstab()) + r.Y) : new Vector2(r.X, Math.Max(lh, r.Y));
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            UpdateMinimumSize();
        }
        if (what != NotificationSortChildren)
        {
            return;
        }
        var r = _rechts.GetCombinedMinimumSize();
        var a = _abstand * _massstab();
        if (!Untereinander)
        {
            var lw = Math.Max(0, Size.X - r.X - a);
            FitChildInRect(_links, new Rect2(0, 0, lw, Size.Y));
            FitChildInRect(_rechts, new Rect2(Size.X - r.X, (Size.Y - r.Y) / 2, r.X, r.Y));
            return;
        }
        var lh = _links.GetCombinedMinimumSize().Y;
        FitChildInRect(_links, new Rect2(0, 0, Size.X, lh));
        FitChildInRect(_rechts, new Rect2(Size.X - r.X, lh + (4 * _massstab()), r.X, r.Y));
    }
}

/// <summary>Text links, Knoepfe rechts; passt das laengste Wort daneben nicht, stehen die Knoepfe darunter (NebenOderUnter).</summary>
public partial class NebenOderUnterGodot : Container
{
    private readonly Godot.Control _text;
    private readonly Godot.Control _knoepfe;
    private readonly float _abstand;
    private readonly float _abstandUnter;
    private readonly Func<Godot.Control, float> _laengstesWort;

    public NebenOderUnterGodot() : this(new Godot.Control(), new Godot.Control(), 0, 0, _ => 0) { }

    public NebenOderUnterGodot(Godot.Control text, Godot.Control knoepfe, float abstand, float abstandUnter, Func<Godot.Control, float> laengstesWort)
    {
        (_text, _knoepfe, _abstand, _abstandUnter, _laengstesWort) = (text, knoepfe, abstand, abstandUnter, laengstesWort);
        AddChild(text);
        AddChild(knoepfe);
    }

    public bool Unter { get; private set; }

    public override Vector2 _GetMinimumSize()
    {
        var k = _knoepfe.GetCombinedMinimumSize();
        var spalte = Size.X - k.X - (2 * _abstand);
        Unter = Size.X > 0 && _laengstesWort(_text) > spalte;
        var t = _text.GetCombinedMinimumSize();
        return Unter ? new Vector2(k.X, t.Y + _abstandUnter + k.Y) : new Vector2(k.X + (2 * _abstand), Math.Max(t.Y, k.Y));
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            UpdateMinimumSize();
        }
        if (what != NotificationSortChildren)
        {
            return;
        }
        var k = _knoepfe.GetCombinedMinimumSize();
        if (Unter)
        {
            var th = _text.GetCombinedMinimumSize().Y;
            FitChildInRect(_text, new Rect2(0, 0, Size.X, th));
            FitChildInRect(_knoepfe, new Rect2(0, th + _abstandUnter, k.X, k.Y));
            return;
        }
        var b = Math.Max(0, Size.X - k.X - (2 * _abstand));
        FitChildInRect(_text, new Rect2(_abstand, 0, b, Size.Y));
        FitChildInRect(_knoepfe, new Rect2(Size.X - k.X, (Size.Y - k.Y) / 2, k.X, k.Y));
    }
}

/// <summary>Flaeche, die sich selbst zeichnet (Figur, Abzeichen, Balken, Diagramm, Zeichen).</summary>
public partial class Zeichenflaeche : Godot.Control
{
    /// <summary>A 1.59.1 (P12-866): nur zeichnen, nie den Finger halten (sonst scrollt die Rolle darueber nicht).</summary>
    public Zeichenflaeche() => MouseFilter = MouseFilterEnum.Ignore;

    public Action<Zeichenflaeche>? Malen;

    public Func<float, float>? HoeheBeiBreite;

    public override void _Draw() => Malen?.Invoke(this);

    public override void _Notification(int what)
    {
        if (what == NotificationResized && HoeheBeiBreite is { } h)
        {
            var soll = h(Size.X);
            if (Math.Abs(CustomMinimumSize.Y - soll) > 0.5f)
            {
                CustomMinimumSize = new Vector2(CustomMinimumSize.X, soll);
            }
            QueueRedraw();
        }
    }
}

/// <summary>Zeichnen runder Flaechen (Farbe oder Verlauf) und Raender.</summary>
public static class TafelMalen
{
    public static void Flaeche(CanvasItem ziel, Rect2 r, Color fuellung, Color? bis, Color rand, float randBreite, float ecken)
    {
        ecken = Math.Min(ecken, Math.Min(r.Size.X, r.Size.Y) / 2);
        if (bis is { } b)
        {
            // wie Avalonia-Border: die Flaeche liegt innerhalb des Rands (sonst lugt die ungeglaettete Kante aussen vor)
            var innen = randBreite > 0 && rand.A > 0 ? Math.Max(1, MathF.Round(randBreite)) * 0.75f : 0;
            var punkte = RundUmriss(r.Grow(-innen), Math.Max(0, ecken - innen));
            var farben = punkte.Select(p => fuellung.Lerp(b, r.Size.X <= 0 ? 0 : (p.X - r.Position.X) / r.Size.X)).ToArray();
            ziel.DrawPolygon(punkte, farben);
        }
        else if (fuellung.A > 0)
        {
            var stil = new StyleBoxFlat { BgColor = fuellung, AntiAliasing = true };
            stil.SetCornerRadiusAll((int)MathF.Round(ecken));
            ziel.DrawStyleBox(stil, r);
        }
        if (randBreite > 0 && rand.A > 0)
        {
            var stil = new StyleBoxFlat { DrawCenter = false, BorderColor = rand, AntiAliasing = true };
            stil.SetBorderWidthAll(Math.Max(1, (int)MathF.Round(randBreite)));
            stil.SetCornerRadiusAll((int)MathF.Round(ecken));
            ziel.DrawStyleBox(stil, r);
        }
    }

    /// <summary>Umriss eines Rechtecks mit runden Ecken (Punkte im Uhrzeigersinn).</summary>
    public static Vector2[] RundUmriss(Rect2 r, float ecken, int schritte = 8)
    {
        var p = new List<Vector2>();
        void Bogen(Vector2 mitte, float von)
        {
            for (var i = 0; i <= schritte; i++)
            {
                var w = Mathf.DegToRad(von + (90f * i / schritte));
                p.Add(mitte + (new Vector2(MathF.Cos(w), MathF.Sin(w)) * ecken));
            }
        }
        var (x0, y0, x1, y1) = (r.Position.X, r.Position.Y, r.End.X, r.End.Y);
        Bogen(new Vector2(x1 - ecken, y0 + ecken), -90);
        Bogen(new Vector2(x1 - ecken, y1 - ecken), 0);
        Bogen(new Vector2(x0 + ecken, y1 - ecken), 90);
        Bogen(new Vector2(x0 + ecken, y0 + ecken), 180);
        return [.. p];
    }

    public static Vector2[] Ellipse(Vector2 mitte, float rx, float ry, int n = 32) =>
        [.. Enumerable.Range(0, n).Select(i => mitte + new Vector2(rx * MathF.Cos(MathF.Tau * i / n), ry * MathF.Sin(MathF.Tau * i / n)))];
}
