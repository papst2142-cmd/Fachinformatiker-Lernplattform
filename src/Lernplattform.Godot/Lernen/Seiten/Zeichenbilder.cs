using Godot;
using Lernplattform.Core.Dashboard;
using Lernplattform.Core.Design;
using Lernplattform.Core.Fortschritt;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U2 (EE-W31): gezeichnete Bausteine des Dashboards wie in der App (Views/RingBild, VerlaufRing, BalkenBild, Diagramme
/// LinienDiagramm, AktivitaetBild, ThemenZeileBild). Masse und Farben aus der App; gezeichnet mit Godot (_Draw, DrawArc, DrawPolyline,
/// Font.DrawString), Texte ueber den Godot-Textsatz (Abweichungsliste: Textsatz Godot).
/// </summary>
internal static class Bild
{
    /// <summary>Wie FarbenAnwenden.Mischung der App: a nach b um t gemischt.</summary>
    public static Color Mischung(Palette p, string a, string b, double t) => AppStil.F(p, a).Lerp(AppStil.F(p, b), (float)t);

    /// <summary>Wie Zeichnen.Pt der App: feste Punktgroesse, waechst mit der Schriftstufe.</summary>
    public static int Pt(int basis) => AppStil.G(basis);

    public static void TextZeichnen(CanvasItem c, Vector2 links, string text, int groesse, bool fett, Color farbe, float breite = -1,
        HorizontalAlignment ausrichtung = HorizontalAlignment.Left)
    {
        var schrift = AppStil.Schrift(groesse, fett);
        var g = AppStil.G(groesse);
        var hoehe = schrift.GetHeight(g);
        c.DrawString(schrift, links + new Vector2(0, schrift.GetAscent(g) + (hoehe - schrift.GetHeight(g)) / 2), text, ausrichtung, breite, g, farbe);
    }

    /// <summary>Gestrichelte Linie wie Avalonia DashStyle (an, aus in Punkten, Beginn mit Strich).</summary>
    public static void Strichlinie(CanvasItem c, Vector2 von, Vector2 bis, float an, float aus, Color farbe, float breite)
    {
        var laenge = von.DistanceTo(bis);
        if (laenge <= 0)
        {
            return;
        }
        var richtung = (bis - von) / laenge;
        for (var s = 0f; s < laenge; s += an + aus)
        {
            c.DrawLine(von + richtung * s, von + richtung * Mathf.Min(laenge, s + an), farbe, breite);
        }
    }

    public static Vector2 Mass(string text, int groesse, bool fett) =>
        AppStil.Schrift(groesse, fett).GetStringSize(text, HorizontalAlignment.Left, -1, AppStil.G(groesse));

    /// <summary>VerlaufRing der App: Grundring ring_bg, darauf der Bogen von 12 Uhr im Uhrzeigersinn mit Verlauf a nach b (mindestens 2 %).</summary>
    public static void Ring(CanvasItem c, Vector2 feld, double anteil, Color a, Color b, Color grund, float dicke)
    {
        var g = Mathf.Min(feld.X, feld.Y);
        if (g <= dicke)
        {
            return;
        }
        var mitte = feld / 2;
        var r = (g - dicke) / 2;
        c.DrawArc(mitte, r, 0, Mathf.Tau, 96, grund, dicke, true);
        if (anteil <= 0)
        {
            return;
        }
        var bogen = (float)(Math.Max(0.02, Math.Min(1, anteil)) * Mathf.Tau);
        const int teile = 96;
        var n = Math.Max(2, (int)Math.Ceiling(teile * bogen / Mathf.Tau));
        for (var i = 0; i < n; i++)
        {
            var t0 = (float)i / n;
            var t1 = (float)(i + 1) / n;
            var w0 = -Mathf.Pi / 2 + t0 * bogen;
            var w1 = -Mathf.Pi / 2 + t1 * bogen + (i < n - 1 ? 0.01f : 0);
            c.DrawArc(mitte, r, w0, w1, 3, a.Lerp(b, (t0 + t1) / 2), dicke, true);
        }
    }
}

/// <summary>RingBild der App: Ring mit Zahl in der Mitte (Groesse, Dicke, Schrift wie gegeben, waechst mit der Schriftstufe).</summary>
internal sealed partial class RingFeld : Control
{
    private readonly Palette _p;
    private readonly double _anteil;
    private readonly string _a, _b, _text;
    private readonly float _dicke;
    private readonly int _schrift;

    public RingFeld(Palette p, double anteil, string farbeA, string? farbeB, string text, int groesse, float dicke, int schrift)
    {
        (_p, _anteil, _a, _b, _text, _dicke, _schrift) = (p, Math.Max(0, Math.Min(1, anteil)), farbeA, farbeB ?? farbeA, text, dicke, schrift);
        CustomMinimumSize = new Vector2(AppStil.M(groesse), AppStil.M(groesse));
        TooltipText = "";
        AccessibilityName = text;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        Bild.Ring(this, Size, _anteil, AppStil.F(_p, _a), AppStil.F(_p, _b), AppStil.F(_p, "ring_bg"), _dicke);
        var m = Bild.Mass(_text, _schrift, true);
        Bild.TextZeichnen(this, (Size - m) / 2, _text, _schrift, true, AppStil.F(_p, "text"), m.X + 1, HorizontalAlignment.Center);
    }
}

/// <summary>BalkenBild der App: oben Name (13 text_dim) und Wert (12 muted), darunter Spur 8 hoch (ring_bg, Ecken 4) mit Anteil im Verlauf.</summary>
internal sealed partial class BalkenFeld : Control
{
    private const float Spalt = 8, Abstand = 6, Spur = 8;
    private readonly Palette _p;
    private readonly string _name, _wert, _a, _b;
    private readonly int _anteil;

    public BalkenFeld(Palette p, string name, string wert, double prozent, string a, string b)
    {
        (_p, _name, _wert, _a, _b) = (p, name, wert, a, b);
        _anteil = (int)Math.Round(Math.Max(0, Math.Min(100, prozent)) * 10);
        AccessibilityName = name + " " + wert;
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(0, Zeile() + Abstand + Spur);
    }

    private float Zeile() => Mathf.Max(Bild.Mass(_name, 13, false).Y, Bild.Mass(_wert, 12, false).Y);

    public override void _Draw()
    {
        var wert = Bild.Mass(_wert, 12, false);
        var zeile = Zeile();
        var links = Mathf.Max(0, Size.X - Spalt - wert.X);
        Bild.TextZeichnen(this, Vector2.Zero, _name, 13, false, AppStil.F(_p, "text_dim"), links);
        Bild.TextZeichnen(this, new Vector2(links + Spalt, 0), _wert, 12, false, AppStil.F(_p, "muted"));
        var spur = new Rect2(0, zeile + Abstand, Size.X, Spur);
        DrawStyleBox(new StyleBoxFlat { BgColor = AppStil.F(_p, "ring_bg"), CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4, AntiAliasing = true }, spur);
        if (_anteil > 0)
        {
            // Verlauf a nach b ueber den gefuellten Teil (FarbenAnwenden.Paar), Enden rund wie die Ecken 4
            var vorn = Mathf.Max(Spur, Mathf.Round(spur.Size.X * _anteil / 1000f));
            var (a, b) = (AppStil.F(_p, _a), AppStil.F(_p, _b));
            var r = Spur / 2;
            DrawCircle(spur.Position + new Vector2(r, r), r, a, true, -1, true);
            DrawCircle(spur.Position + new Vector2(vorn - r, r), r, b, true, -1, true);
            var schritte = Math.Max(1, (int)(vorn - Spur));
            for (var k = 0; k < schritte; k++)
            {
                var t = schritte == 1 ? 0.5f : (float)k / (schritte - 1);
                DrawRect(new Rect2(spur.Position.X + r + k, spur.Position.Y, 1.01f, Spur), a.Lerp(b, t));
            }
        }
    }
}

/// <summary>LinienDiagramm der App (Lernverlauf, Fortschritt): Raster 5 Linien, Achsen-Texte, Flaeche im Verlauf (107/255 nach 0), Kurve 2,5,
/// Punkte 4, Legende; wahlweise feste Obergrenze und gestrichelte Ziellinie (Tagesziel, green).</summary>
internal sealed partial class LinienFeld : Control
{
    private readonly Palette _p;
    private readonly string _linie;
    private string _name;
    private IReadOnlyList<string> _beschriftungen;
    private IReadOnlyList<double> _werte;
    private double? _fest;
    private (double Wert, string Text)? _ziel;

    public LinienFeld(Palette p, float hoehe, string linie, IReadOnlyList<string> beschriftungen, string name, IReadOnlyList<double> werte)
    {
        (_p, _linie, _beschriftungen, _name, _werte) = (p, linie, beschriftungen, name, werte);
        // wie DiagrammFlaeche: Hoehe waechst mit der Schrift (Klein 12 -> Faktor d/12*0.75+0.25, mindestens 1)
        var d = AppStil.G(12) / 12f;
        CustomMinimumSize = new Vector2(0, hoehe * Mathf.Max(1, d * 0.75f + 0.25f));
        AccessibilityName = string.Join(", ", beschriftungen.Select((b, i) => b + " " + werte[i]));
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>set_data der App: eine Reihe; fest = Obergrenze der y-Achse; ziel = Ziellinie mit Text.</summary>
    public void Daten(IReadOnlyList<string> beschriftungen, string name, IReadOnlyList<double> werte, double? fest = null, (double Wert, string Text)? ziel = null)
    {
        (_beschriftungen, _name, _werte, _fest, _ziel) = (beschriftungen, name, werte, fest, ziel);
        AccessibilityName = string.Join(", ", beschriftungen.Select((b, i) => b + " " + werte[i]));
        QueueRedraw();
    }

    private float Px(float w) => w * AppStil.G(11) / 11f;

    public override void _Draw()
    {
        var (breite, hoehe) = (Size.X, Size.Y);
        if (breite <= 1 || hoehe <= 1 || _beschriftungen.Count == 0)
        {
            return;
        }
        var leise = AppStil.F(_p, "muted");
        var (spitze, schritt) = Diagramm.Achse(_werte, _fest, _ziel?.Wert);
        var yTexte = Enumerable.Range(0, 5).Select(i => Diagramm.AchsenText(schritt * i)).ToList();
        var links = Mathf.Max(Px(42), yTexte.Max(t => Bild.Mass(t, 11, false).X) + Px(16));
        float rechts = Px(14), oben = Px(22), unten = Px(30);
        var (flB, flH) = (breite - links - rechts, hoehe - oben - unten);
        if (flB <= 10 || flH <= 10)
        {
            return;
        }
        for (var i = 0; i < 5; i++)
        {
            var y = oben + flH - flH * i / 4;
            if (i == 0)
            {
                DrawLine(new Vector2(links, y), new Vector2(breite - rechts, y), AppStil.F(_p, "border"), 1);
            }
            else
            {
                Bild.Strichlinie(this, new Vector2(links, y), new Vector2(breite - rechts, y), 2, 4, AppStil.F(_p, "border"), 1);
            }
            Schreibe(yTexte[i], links - Px(8), y, "e", leise);
        }
        var anzahl = _beschriftungen.Count;
        var xs = Enumerable.Range(0, anzahl).Select(i => anzahl == 1 ? links + flB / 2 : links + flB * i / (anzahl - 1)).ToList();
        var platz = flB / Math.Max(1, anzahl - 1);
        var gezeigt = Diagramm.Gezeigt(anzahl, Diagramm.Schrittweite(anzahl, platz, _beschriftungen.Max(b => Bild.Mass(b, 11, false).X)));
        if (gezeigt.Count > 1)
        {
            var letzteLinks = xs[^1] + Px(6) - Bild.Mass(_beschriftungen[^1], 11, false).X;
            var davor = gezeigt[^2];
            if (xs[davor] + Bild.Mass(_beschriftungen[davor], 11, false).X / 2 + Px(4) > letzteLinks)
            {
                gezeigt.Remove(davor);
            }
        }
        foreach (var i in gezeigt)
        {
            var letzte = i == anzahl - 1 && anzahl > 1;
            Schreibe(_beschriftungen[i], xs[i] + (letzte ? Px(6) : 0), hoehe - unten + Px(15), letzte ? "e" : "c", leise);
        }
        var boden = oben + flH;
        var punkte = _werte.Select((w, i) => new Vector2(xs[i], (float)(oben + flH - flH * (w / spitze)))).ToList();
        var farbe = AppStil.F(_p, _linie);
        if (punkte.Count >= 2)
        {
            var kurve = Kurve(punkte);
            var flaeche = new List<Vector2> { new(punkte[0].X, boden) };
            flaeche.AddRange(kurve);
            flaeche.Add(new Vector2(punkte[^1].X, boden));
            var farben = flaeche.Select(q => farbe with { A = 107f / 255 * (1 - Mathf.Clamp((q.Y - oben) / flH, 0, 1)) }).ToArray();
            var dreiecke = Geometry2D.TriangulatePolygon([.. flaeche]);
            if (dreiecke.Length > 0)
            {
                RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), dreiecke, [.. flaeche], farben);
            }
            DrawPolyline([.. kurve], farbe, Mathf.Max(2, Px(2.5f)), true);
        }
        for (var i = 0; i < punkte.Count; i++)
        {
            if (_werte[i] > 0)
            {
                DrawCircle(punkte[i], Px(4) + Px(1), AppStil.F(_p, "card"), true, -1, true);
                DrawCircle(punkte[i], Px(4) - Px(1), farbe, true, -1, true);
            }
        }
        if (_ziel is { } ziel && ziel.Wert > 0 && ziel.Wert <= spitze)
        {
            // Avalonia-Striche sind Vielfache der Stiftbreite: [4, 2.67] x 1,5
            var y = (float)(oben + flH - flH * (ziel.Wert / spitze));
            var gruen = AppStil.F(_p, "green");
            var dicke = Mathf.Max(1, Px(1.5f));
            Bild.Strichlinie(this, new Vector2(links, y), new Vector2(breite - rechts, y), 4 * dicke, 2.67f * dicke, gruen, dicke);
            var m = Bild.Mass(ziel.Text, 11, false);
            Schreibe(ziel.Text, breite - rechts, oben - Px(10), "e", gruen);
            var probe = breite - rechts - m.X - Px(6);
            Bild.Strichlinie(this, new Vector2(probe - Px(18), oben - Px(10)), new Vector2(probe, oben - Px(10)), 4 * dicke, 2.67f * dicke, gruen, dicke);
        }
        var lx = links + Px(4);
        DrawCircle(new Vector2(lx + Px(4), oben - Px(10)), Px(4), farbe, true, -1, true);
        Schreibe(_name, lx + Px(14), oben - Px(10), "w", AppStil.F(_p, "text_dim"));
    }

    private static List<Vector2> Kurve(List<Vector2> punkte)
    {
        if (punkte.Count < 3)
        {
            return punkte;
        }
        var k = Diagramm.Kontrollpunkte([.. punkte.Select(q => ((double)q.X, (double)q.Y))]);
        var aus = new List<Vector2> { punkte[0] };
        for (var i = 1; i < punkte.Count; i++)
        {
            var (c1, c2) = k[i - 1];
            var a = punkte[i - 1];
            var e = punkte[i];
            var p1 = new Vector2((float)c1.X, (float)c1.Y);
            var p2 = new Vector2((float)c2.X, (float)c2.Y);
            for (var s = 1; s <= 12; s++)
            {
                var t = s / 12f;
                var u = 1 - t;
                aus.Add(u * u * u * a + 3 * u * u * t * p1 + 3 * u * t * t * p2 + t * t * t * e);
            }
        }
        return aus;
    }

    private void Schreibe(string text, float x, float y, string anker, Color farbe)
    {
        var m = Bild.Mass(text, 11, false);
        var l = anker switch { "e" => x - m.X, "w" => x, _ => x - m.X / 2 };
        Bild.TextZeichnen(this, new Vector2(l, y - m.Y / 2), text, 11, false, farbe);
    }
}

/// <summary>AktivitaetBild der App: Flaeche card_alt (Ecken 10, innen 12/8), Punkt 9 in der Farbe der Art, Zeile 1 (13 text_dim, gekuerzt), Zeile 2 (11 muted).</summary>
internal sealed partial class AktivitaetFeld : PanelContainer
{
    public AktivitaetFeld(Palette p, string zeile1, string zeile2, string farbe)
    {
        AddThemeStyleboxOverride("panel", AppStil.Kasten(AppStil.F(p, "card_alt"), AppStil.F(p, "card_alt"), 0, 10, 12, 8));
        var reihe = new HBoxContainer();
        reihe.AddThemeConstantOverride("separation", 10);
        var punkt = new PunktFeld(AppStil.F(p, farbe)) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        reihe.AddChild(punkt);
        var texte = AppStil.Stapel(1);
        texte.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var eins = AppStil.Zeile(zeile1, 13, false, AppStil.F(p, "text_dim"));
        eins.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        eins.ClipText = true;
        texte.AddChild(eins);
        texte.AddChild(AppStil.Text(zeile2, 11, false, AppStil.F(p, "muted")));
        reihe.AddChild(texte);
        AddChild(reihe);
        AccessibilityName = zeile1 + " " + zeile2;
    }

    private sealed partial class PunktFeld(Color farbe) : Control
    {
        public override void _Ready() => CustomMinimumSize = new Vector2(9, 9);

        public override void _Draw() => DrawCircle(Size / 2, 4.5f, farbe, true, -1, true);
    }
}

/// <summary>ThemenZeileBild der App: Ring 46 (Dicke 5, Zahl 11) links, rechts der Name (13 text_dim), Abstand 14.</summary>
internal sealed partial class ThemenZeileFeld : HBoxContainer
{
    public ThemenZeileFeld(Palette p, double anteil, string a, Color b, string ringText, string name)
    {
        AddThemeConstantOverride("separation", 14);
        var ring = new RingMitFarbe(p, anteil, AppStil.F(p, a), b, ringText, 46, 5, 11) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        AddChild(ring);
        var text = AppStil.Text(name, 13, false, AppStil.F(p, "text_dim"));
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(text);
        AccessibilityName = name + " " + ringText;
    }
}

/// <summary>Ring wie <see cref="RingFeld"/>, die zweite Farbe schon gemischt (ThemenZeile: a nach Mischung a/text 25 %).</summary>
internal sealed partial class RingMitFarbe : Control
{
    private readonly Palette _p;
    private readonly double _anteil;
    private readonly Color _a, _b;
    private readonly string _text;
    private readonly float _dicke;
    private readonly int _schrift;

    public RingMitFarbe(Palette p, double anteil, Color a, Color b, string text, int groesse, float dicke, int schrift)
    {
        (_p, _anteil, _a, _b, _text, _dicke, _schrift) = (p, Math.Max(0, Math.Min(1, anteil)), a, b, text, dicke, schrift);
        CustomMinimumSize = new Vector2(AppStil.M(groesse), AppStil.M(groesse));
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        Bild.Ring(this, Size, _anteil, _a, _b, AppStil.F(_p, "ring_bg"), _dicke);
        var m = Bild.Mass(_text, _schrift, true);
        Bild.TextZeichnen(this, (Size - m) / 2, _text, _schrift, true, AppStil.F(_p, "text"), m.X + 1, HorizontalAlignment.Center);
    }
}

/// <summary>Lerntage-Kalender der App: Kopf mit Pfeilen (34, card_alt) und Monatstitel (15 fett), darunter das Monatsraster.</summary>
internal sealed partial class KalenderFeld : VBoxContainer
{
    private readonly Palette _p;
    private DashboardKalender _monat;
    private readonly Label _titel;
    private readonly LerntageRasterFeld _raster;

    public KalenderFeld(Palette p, DashboardKalender monat)
    {
        (_p, _monat) = (p, monat);
        AddThemeConstantOverride("separation", 6);
        var kopf = new HBoxContainer();
        _titel = AppStil.Zeile("", 15, true, AppStil.F(p, "text"));
        _raster = new LerntageRasterFeld(p);
        _titel.HorizontalAlignment = HorizontalAlignment.Center;
        _titel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        kopf.AddChild(Pfeil(ChevronLinks, Core.Dashboard.KalenderBlaettern.Zurueck, -1));
        kopf.AddChild(_titel);
        kopf.AddChild(Pfeil(ChevronRechts, Core.Dashboard.KalenderBlaettern.Weiter, 1));
        AddChild(kopf);
        AddChild(_raster);
        Zeigen();
    }

    /// <summary>Material-Zeichen chevron_left/chevron_right (wie fisi_symbole.otf der App, Material Icons Apache-2.0), Raster 24.</summary>
    private const string ChevronLinks = "M15.41 7.41L14 6l-6 6 6 6 1.41-1.41L10.83 12z";
    private const string ChevronRechts = "M10 6L8.59 7.41 13.17 12l-4.58 4.59L10 18l6-6z";

    /// <summary>Pfeil der App: runder Knopf 34 (Hoehe waechst mit der Schrift), Flaeche card_alt ohne Rand, Symbol 18 accent, Tipp = Name.</summary>
    private Button Pfeil(string pfad, string name, int schritt)
    {
        var k = new Button { Icon = LernSymbol.Pfad(pfad, AppStil.F(_p, "accent"), 18), IconAlignment = HorizontalAlignment.Center,
            TooltipText = name, AccessibilityName = name, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(34, AppStil.M(34)) };
        var flaeche = AppStil.Kasten(AppStil.F(_p, "card_alt"), AppStil.F(_p, "card_alt"), 0, 999, 0, 0);
        AppStil.Flaechen(k, flaeche);
        k.Pressed += async () =>
        {
            var (jahr, monat) = Core.Dashboard.KalenderBlaettern.Verschieben(_monat.Jahr, _monat.Monat, schritt);
            var pfad = Path.Combine(Core.Daten.Ablage.Datenordner(), Core.Daten.Lernstand.DateiName);
            _monat = await Task.Run(() => DashboardWerte.Monat(pfad, jahr, monat));
            Zeigen();
        };
        return k;
    }

    private void Zeigen()
    {
        _titel.Text = _monat.Titel;
        _raster.Setzen(_monat);
    }
}

/// <summary>LerntageRaster der App: Kopf "MDMDFSS" (11, Sa/So accent2, sonst muted), je Tag Kreis 28 in Zeilen von 32; gelernt purple
/// mit Zahl in sidebar, heute Rand 2 accent; Zahl 12 (Sa/So accent2, sonst text_dim).</summary>
internal sealed partial class LerntageRasterFeld : Control
{
    private const string Namen = "MDMDFSS";
    private readonly Palette _p;
    private DashboardKalender? _monat;

    public LerntageRasterFeld(Palette p)
    {
        _p = p;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Setzen(DashboardKalender monat)
    {
        _monat = monat;
        var kopf = Bild.Mass("M", 11, false).Y;
        // Breite wie Avalonia: die App wuenscht 7 Kreise, bekommt aber im Stapel nur den Platz (Stretch) und zeichnet die Spalten mit
        // mindestens Kreisbreite (SternSpalten). Eine Godot-Mindestbreite schoebe im schmalen Aufbau ab "Extra gross" die ganze Seite
        // ueber den Rand (Layoutprobe Regel 4), darum nur die Hoehe als Mindestmass.
        CustomMinimumSize = new Vector2(0, kopf + monat.Wochen.Count * AppStil.M(32));
        AccessibilityName = monat.Titel;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_monat is not { } monat)
        {
            return;
        }
        var kopf = Bild.Mass("M", 11, false).Y;
        var zeile = AppStil.M(32);
        var kreis = AppStil.M(28);
        var spalte = Math.Max(Size.X / 7, kreis);
        for (var i = 0; i < 7; i++)
        {
            var n = Namen[i].ToString();
            var m = Bild.Mass(n, 11, false);
            Bild.TextZeichnen(this, new Vector2(i * spalte + (spalte - m.X) / 2, 0), n, 11, false, AppStil.F(_p, i > 4 ? "accent2" : "muted"));
        }
        var heute = DateTime.Today;
        for (var w = 0; w < monat.Wochen.Count; w++)
        {
            for (var i = 0; i < monat.Wochen[w].Count && i < 7; i++)
            {
                var tag = monat.Wochen[w][i];
                if (tag <= 0)
                {
                    continue;
                }
                var mitte = new Vector2(i * spalte + spalte / 2, kopf + w * zeile + zeile / 2f);
                var gelernt = monat.Lerntage.Contains(tag);
                var istHeute = monat.Jahr == heute.Year && monat.Monat == heute.Month && tag == heute.Day;
                if (gelernt)
                {
                    DrawCircle(mitte, kreis / 2f, AppStil.F(_p, "purple"), true, -1, true);
                }
                if (istHeute)
                {
                    DrawArc(mitte, kreis / 2f - 1, 0, Mathf.Tau, 48, AppStil.F(_p, "accent"), 2, true);
                }
                var text = tag.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var m = Bild.Mass(text, 12, false);
                Bild.TextZeichnen(this, mitte - m / 2, text, 12, false, AppStil.F(_p, gelernt ? "sidebar" : i > 4 ? "accent2" : "text_dim"));
            }
        }
    }
}
