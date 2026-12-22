using System.Runtime.InteropServices;
using Godot;
using B = Stadtbau.Bausteine;

namespace Stadtbau.GodotWerkzeug.Flaeche;

/// <summary>Was Godot zu einem Element haelt: seine Zeichenflaeche und die Flaechen fuer Ausschnitte und Obenliegendes.</summary>
internal sealed class Stueck
{
    public Rid Flaeche = RenderingServer.CanvasItemCreate();
    public readonly List<Rid> Unter = [];
    public Rid Eltern;
    public B.Control? Element;
    public List<Stueck> Kinder = [];
    public int Lauf, Stelle = int.MinValue;
    public double Skala;
    public float Klar = 1;
    public bool Sichtbar = true;

    /// <summary>Alles freigeben, auch die Stuecke darunter; die Elemente zeichnen sich beim naechsten Zeigen neu.</summary>
    public void Frei()
    {
        foreach (var k in Kinder)
        {
            if (k.Eltern == Flaeche)
            {
                k.Frei();
            }
        }
        Kinder.Clear();
        UnterFrei();
        RenderingServer.FreeRid(Flaeche);
        if (Element is { } e && ReferenceEquals(e.Anhang, this))
        {
            e.Anhang = null;
            e.ZeichnenNoetig = true;
            e.LageNeu = true;
        }
        Element = null;
    }

    public void UnterFrei()
    {
        foreach (var r in Unter)
        {
            RenderingServer.FreeRid(r);
        }
        Unter.Clear();
    }
}

/// <summary>
/// Setzt die Zeichenbefehle der Bausteine in Dreiecke um, gleich in Bildpunkten. Kanten bekommen einen Saum von einem Bildpunkt
/// mit auslaufender Deckkraft (Kantenglaettung ohne Zutun der Grafikkarte, am PC und Tablet gleich). Aufeinander folgende Formen
/// gehen in einem Zug an Godot, nur Text und Bilder unterbrechen ihn.
/// </summary>
internal sealed class Zeichner(Schriften schriften) : B.DrawingContext
{
    private const float F = 0.5f;

    private readonly List<Vector2> _p = [];
    private readonly List<Color> _f = [];
    private readonly List<int> _i = [];
    private readonly Stack<(Vector2 Schub, double M, float Klar, Rid Halter, bool Schnitt)> _lagen = new();
    private Stueck _stueck = null!;
    private Rid _halter, _ziel;
    private bool _neuesZiel;
    private int _stelle;
    private Vector2 _schub;
    private double _m;
    private float _klar;

    public void Beginnen(Stueck s, double massstab)
    {
        _stueck = s;
        s.UnterFrei();
        RenderingServer.CanvasItemClear(s.Flaeche);
        (_halter, _ziel, _neuesZiel, _stelle) = (s.Flaeche, s.Flaeche, false, -1_000_000);
        (_schub, _m, _klar) = (default, massstab, 1);
    }

    /// <summary>Ab hier liegt alles ueber den Kindern.</summary>
    public void Oben()
    {
        Abgeben();
        (_neuesZiel, _stelle) = (true, 1_000_000);
    }

    public void Fertig() => Abgeben();

    private Rid Ziel()
    {
        if (_neuesZiel)
        {
            _ziel = Unterflaeche();
            _neuesZiel = false;
        }
        return _ziel;
    }

    private Rid Unterflaeche()
    {
        var r = RenderingServer.CanvasItemCreate();
        RenderingServer.CanvasItemSetParent(r, _halter);
        RenderingServer.CanvasItemSetDrawIndex(r, _stelle++);
        _stueck.Unter.Add(r);
        return r;
    }

    private void Abgeben()
    {
        if (_i.Count > 0)
        {
            RenderingServer.CanvasItemAddTriangleArray(Ziel(), CollectionsMarshal.AsSpan(_i), CollectionsMarshal.AsSpan(_p), CollectionsMarshal.AsSpan(_f), default, default, default, default, -1);
        }
        _i.Clear();
        _p.Clear();
        _f.Clear();
    }

    protected override void Hinein(B.Vector schub, double massstab, double deckkraft, B.Rect? beschnitt)
    {
        _lagen.Push((_schub, _m, _klar, _halter, beschnitt is not null));
        _schub += new Vector2((float)(schub.X * _m), (float)(schub.Y * _m));
        _m *= massstab;
        _klar *= (float)deckkraft;
        if (beschnitt is { } r)
        {
            Abgeben();
            var neu = Unterflaeche();
            RenderingServer.CanvasItemSetClip(neu, true);
            RenderingServer.CanvasItemSetCustomRect(neu, true, Feld(r));
            (_halter, _ziel, _neuesZiel) = (neu, neu, false);
        }
    }

    protected override void Heraus()
    {
        var (schub, m, klar, halter, schnitt) = _lagen.Pop();
        if (schnitt)
        {
            Abgeben();
            // was jetzt noch kommt, liegt ueber dem Ausschnitt
            (_halter, _neuesZiel) = (halter, true);
        }
        (_schub, _m, _klar) = (schub, m, klar);
    }

    // ---- Farben und Orte ----------------------------------------------------------------------------

    private Vector2 Ort(B.Point p) => new((float)(p.X * _m) + _schub.X, (float)(p.Y * _m) + _schub.Y);

    private Rect2 Feld(B.Rect r) => new(Ort(r.TopLeft), new Vector2((float)(r.Width * _m), (float)(r.Height * _m)));

    private static Color Umsetzen(B.Color c, double klar) => new(c.R / 255f, c.G / 255f, c.B / 255f, c.A / 255f * (float)klar);

    /// <summary>Farbe eines Pinsels: einfarbig oder Verlauf ueber ein Feld.</summary>
    private readonly struct Farbe
    {
        private readonly Color _von, _bis;
        private readonly Vector2 _ab, _weg;
        private readonly bool _verlauf;

        public Farbe(B.IBrush pinsel, Rect2 feld, float klar)
        {
            if (pinsel is B.LinearGradientBrush v)
            {
                (_von, _bis, _verlauf, _ab) = (Umsetzen(v.Von, v.Opacity * klar), Umsetzen(v.Bis, v.Opacity * klar), true, feld.Position);
                var d = v.Schraeg ? feld.Size : new Vector2(feld.Size.X, 0);
                _weg = d / Math.Max(1e-6f, d.LengthSquared());
            }
            else
            {
                var s = (B.SolidColorBrush)pinsel;
                _von = _bis = Umsetzen(s.Color, s.Opacity * klar);
            }
        }

        public bool Unsichtbar => _von.A <= 0 && _bis.A <= 0;

        public Color Bei(Vector2 p, float deckung)
        {
            var c = _verlauf ? _von.Lerp(_bis, Math.Clamp((p - _ab).Dot(_weg), 0, 1)) : _von;
            c.A *= deckung;
            return c;
        }
    }

    private int Punkt(Vector2 p, in Farbe f, float deckung)
    {
        _p.Add(p);
        _f.Add(f.Bei(p, deckung));
        return _p.Count - 1;
    }

    private void Dreieck(int a, int b, int c)
    {
        _i.Add(a);
        _i.Add(b);
        _i.Add(c);
    }

    /// <summary>Band zwischen zwei gleich langen Punktreihen.</summary>
    private void Band(int a, int b, int anzahl, bool zu)
    {
        for (var i = 0; i < (zu ? anzahl : anzahl - 1); i++)
        {
            var j = (i + 1) % anzahl;
            Dreieck(a + i, a + j, b + i);
            Dreieck(a + j, b + j, b + i);
        }
    }

    private void Faecher(int ab, int anzahl)
    {
        for (var i = 2; i < anzahl; i++)
        {
            Dreieck(ab, ab + i - 1, ab + i);
        }
    }

    // ---- Kasten und Oval ----------------------------------------------------------------------------

    /// <summary>Umriss eines Kastens mit runden Ecken, um <paramref name="e"/> nach aussen versetzt (immer gleich viele Punkte).</summary>
    private int Ring(Rect2 r, ReadOnlySpan<float> ecken, float e, in Farbe f, float deckung)
    {
        var ab = _p.Count;
        var g = r.Grow(e);
        var halb = Math.Max(0, Math.Min(g.Size.X, g.Size.Y) / 2);
        for (var k = 0; k < 4; k++)
        {
            var radius = ecken[k];
            var n = Teile(radius);
            var jetzt = radius > 0 ? Math.Clamp(radius + e, 0, halb) : 0;
            var eck = new Vector2(k is 1 or 2 ? g.End.X : g.Position.X, k >= 2 ? g.End.Y : g.Position.Y);
            var mitte = eck + new Vector2(k is 1 or 2 ? -jetzt : jetzt, k >= 2 ? -jetzt : jetzt);
            for (var i = 0; i <= n; i++)
            {
                var w = (MathF.PI / 2 * (k + 2)) + (n == 0 ? 0 : MathF.PI / 2 * i / n);
                Punkt(n == 0 ? eck : mitte + (new Vector2(MathF.Cos(w), MathF.Sin(w)) * jetzt), f, deckung);
            }
        }
        return ab;
    }

    private static int Teile(float radius) => radius <= 0.01f ? 0 : Math.Clamp((int)MathF.Ceiling(MathF.Sqrt(radius) * 1.7f), 2, 24);

    protected override void Kasten(B.IBrush? fuellung, B.IPen? rand, B.Rect r, B.CornerRadius ecken) =>
        Rund(fuellung, rand, Feld(r), [(float)(ecken.TopLeft * _m), (float)(ecken.TopRight * _m), (float)(ecken.BottomRight * _m), (float)(ecken.BottomLeft * _m)]);

    protected override void Oval(B.IBrush? fuellung, B.IPen? rand, B.Point mitte, double rx, double ry)
    {
        if (rx == ry)
        {
            var e = (float)(rx * _m);
            Rund(fuellung, rand, Feld(new B.Rect(mitte.X - rx, mitte.Y - ry, 2 * rx, 2 * ry)), [e, e, e, e]);
            return;
        }
        var n = 4 * Math.Max(3, Teile((float)(Math.Max(rx, ry) * _m)));
        var punkte = new B.Point[n];
        for (var i = 0; i < n; i++)
        {
            var w = Math.Tau * i / n;
            punkte[i] = new B.Point(mitte.X + (rx * Math.Cos(w)), mitte.Y + (ry * Math.Sin(w)));
        }
        Zug(fuellung, rand, punkte, true);
    }

    private void Rund(B.IBrush? fuellung, B.IPen? rand, Rect2 r, ReadOnlySpan<float> ecken)
    {
        if (r.Size.X < 0 || r.Size.Y < 0)
        {
            return;
        }
        if (fuellung is not null && r.Size.X > 0 && r.Size.Y > 0)
        {
            var f = new Farbe(fuellung, r, _klar);
            if (!f.Unsichtbar)
            {
                var innen = Ring(r, ecken, -Math.Min(F, Math.Min(r.Size.X, r.Size.Y) / 2), f, 1);
                var n = _p.Count - innen;
                var aussen = Ring(r, ecken, F, f, 0);
                Faecher(innen, n);
                Band(innen, aussen, n, true);
            }
        }
        if (rand is not { Brush: { } stift } || rand.Thickness <= 0)
        {
            return;
        }
        var farbe = new Farbe(stift, r, _klar);
        if (farbe.Unsichtbar)
        {
            return;
        }
        if (rand.DashStyle is { Dashes.Count: > 0 })
        {
            var ab = Ring(r, ecken, 0, farbe, 0);
            var weg = _p.GetRange(ab, _p.Count - ab);
            _p.RemoveRange(ab, _p.Count - ab);
            _f.RemoveRange(ab, _f.Count - ab);
            Strich(weg, true, rand, farbe);
            return;
        }
        var (h, d) = Halb(rand);
        var a = Ring(r, ecken, h + F, farbe, 0);
        var anzahl = _p.Count - a;
        var b = Ring(r, ecken, h - F, farbe, d);
        var c = Ring(r, ecken, -h + F, farbe, d);
        var e = Ring(r, ecken, -h - F, farbe, 0);
        Band(a, b, anzahl, true);
        Band(b, c, anzahl, true);
        Band(c, e, anzahl, true);
    }

    /// <summary>Halbe Breite in Bildpunkten und Deckung (duenner als ein Bildpunkt: ein Bildpunkt, dafuer blasser).</summary>
    private (float Halb, float Deckung) Halb(B.IPen stift)
    {
        var breite = (float)(stift.Thickness * _m);
        return breite < 1 ? (F, breite) : (breite / 2, 1);
    }

    // ---- Linienzuege und Vielecke -------------------------------------------------------------------

    protected override void Zug(B.IBrush? fuellung, B.IPen? rand, IReadOnlyList<B.Point> punkte, bool geschlossen)
    {
        var weg = new List<Vector2>(punkte.Count);
        foreach (var p in punkte)
        {
            var q = Ort(p);
            if (weg.Count == 0 || (q - weg[^1]).LengthSquared() > 1e-4f)
            {
                weg.Add(q);
            }
        }
        var flaeche = weg;
        if (weg.Count > 1 && (weg[0] - weg[^1]).LengthSquared() < 1e-4f && (geschlossen || fuellung is not null))
        {
            flaeche = weg.GetRange(0, weg.Count - 1);
        }
        var feld = Umfang(weg);
        if (fuellung is not null && flaeche.Count > 2)
        {
            var f = new Farbe(fuellung, feld, _klar);
            if (!f.Unsichtbar)
            {
                Fuellen(flaeche, f);
            }
        }
        if (rand is { Brush: { } stift } && rand.Thickness > 0)
        {
            var f = new Farbe(stift, feld, _klar);
            if (!f.Unsichtbar)
            {
                Strich(geschlossen ? flaeche : weg, geschlossen, rand, f);
            }
        }
    }

    private static Rect2 Umfang(List<Vector2> weg)
    {
        if (weg.Count == 0)
        {
            return default;
        }
        var (a, b) = (weg[0], weg[0]);
        foreach (var p in weg)
        {
            a = a.Min(p);
            b = b.Max(p);
        }
        return new Rect2(a, b - a);
    }

    private void Fuellen(List<Vector2> weg, in Farbe f)
    {
        var n = weg.Count;
        double flaeche = 0;
        for (var i = 0; i < n; i++)
        {
            var (a, b) = (weg[i], weg[(i + 1) % n]);
            flaeche += ((double)a.X * b.Y) - ((double)b.X * a.Y);
        }
        if (Math.Abs(flaeche) < 1e-4)
        {
            return;
        }
        var seite = flaeche > 0 ? 1f : -1f;
        var konvex = true;
        var saum = new Vector2[n];
        for (var i = 0; i < n; i++)
        {
            var vor = (weg[i] - weg[(i + n - 1) % n]).Normalized();
            var nach = (weg[(i + 1) % n] - weg[i]).Normalized();
            konvex &= vor.Cross(nach) * seite >= -1e-4f;
            var (na, nb) = (new Vector2(vor.Y, -vor.X) * seite, new Vector2(nach.Y, -nach.X) * seite);
            var m = na + nb;
            var l = m.LengthSquared();
            saum[i] = l < 0.5f ? na : m * (2 / l);
        }
        var innen = _p.Count;
        for (var i = 0; i < n; i++)
        {
            Punkt(weg[i] - (saum[i] * F), f, 1);
        }
        if (konvex)
        {
            Faecher(innen, n);
        }
        else
        {
            var dreiecke = Geometry2D.TriangulatePolygon(CollectionsMarshal.AsSpan(weg));
            if (dreiecke.Length == 0)
            {
                // der Umriss kreuzt sich selbst: in einfache Teile zerlegen
                _p.RemoveRange(innen, n);
                _f.RemoveRange(innen, n);
                foreach (var teil in Geometry2D.MergePolygons(CollectionsMarshal.AsSpan(weg), default))
                {
                    var t = Geometry2D.TriangulatePolygon(teil);
                    var ab = _p.Count;
                    foreach (var p in teil)
                    {
                        Punkt(p, f, 1);
                    }
                    Array.ForEach(t, i => _i.Add(ab + i));
                }
                return;
            }
            Array.ForEach(dreiecke, i => _i.Add(innen + i));
        }
        var aussen = _p.Count;
        for (var i = 0; i < n; i++)
        {
            Punkt(weg[i] + (saum[i] * F), f, 0);
        }
        Band(innen, aussen, n, true);
    }

    private void Strich(List<Vector2> weg, bool zu, B.IPen stift, in Farbe f)
    {
        if (weg.Count == 0 || (weg.Count == 1 && stift.LineCap == B.PenLineCap.Flat))
        {
            return;
        }
        if (stift.DashStyle is not { Dashes.Count: > 0 } muster)
        {
            Linie(weg, zu && weg.Count > 2, stift, f);
            return;
        }
        if (zu)
        {
            weg = [.. weg, weg[0]];
        }
        var einheit = (float)(stift.Thickness * _m);
        var laengen = muster.Dashes.Select(d => (float)d * einheit).ToArray();
        if (laengen.Length % 2 == 1)
        {
            laengen = [.. laengen, .. laengen];
        }
        var ganz = laengen.Sum();
        if (ganz < 0.5f)
        {
            Linie(weg, false, stift, f);
            return;
        }
        var stand = (((float)muster.Offset * einheit) % ganz + ganz) % ganz;
        var k = 0;
        while (stand >= laengen[k])
        {
            stand -= laengen[k];
            k = (k + 1) % laengen.Length;
        }
        var rest = laengen[k] - stand;
        List<Vector2>? stueck = k % 2 == 0 ? [weg[0]] : null;
        for (var i = 1; i < weg.Count; i++)
        {
            var (a, b) = (weg[i - 1], weg[i]);
            var l = (b - a).Length();
            var lage = 0f;
            while (l - lage > rest)
            {
                lage += rest;
                var p = a.Lerp(b, lage / l);
                if (stueck is not null)
                {
                    stueck.Add(p);
                    Linie(stueck, false, stift, f);
                    stueck = null;
                }
                else
                {
                    stueck = [p];
                }
                k = (k + 1) % laengen.Length;
                rest = laengen[k];
                if (rest <= 0)
                {
                    rest = 1e-3f;
                }
            }
            rest -= l - lage;
            stueck?.Add(b);
        }
        if (stueck is { Count: > 1 })
        {
            Linie(stueck, false, stift, f);
        }
    }

    /// <summary>Durchgezogene Linie: vier Punkte quer (Saum, Kante, Kante, Saum), an Knicken nach der Art der Ecken.</summary>
    private void Linie(List<Vector2> weg, bool zu, B.IPen stift, in Farbe f)
    {
        var (h, d) = Halb(stift);
        var n = weg.Count;
        if (n == 1 || (n == 2 && weg[0] == weg[1]))
        {
            Halbkreis(weg[0], Vector2.Right, h, d, f);
            Halbkreis(weg[0], Vector2.Left, h, d, f);
            return;
        }
        var start = _p.Count;
        var reihen = 0;
        void Quer(Vector2 p, Vector2 q, float deckung, in Farbe farbe)
        {
            Punkt(p + (q * (h + F)), farbe, 0);
            Punkt(p + (q * (h - F)), farbe, deckung);
            Punkt(p - (q * (h - F)), farbe, deckung);
            Punkt(p - (q * (h + F)), farbe, 0);
            reihen++;
        }
        static Vector2 Links(Vector2 r) => new(r.Y, -r.X);
        var von = (weg[1] - weg[0]).Normalized();
        var ende = (weg[^1] - weg[^2]).Normalized();
        if (!zu)
        {
            var ueber = stift.LineCap == B.PenLineCap.Square ? h : 0;
            if (stift.LineCap != B.PenLineCap.Round)
            {
                Quer(weg[0] - (von * (ueber + F)), Links(von), 0, f);
                Quer(weg[0] - (von * (ueber - F)), Links(von), d, f);
            }
            else
            {
                Quer(weg[0], Links(von), d, f);
            }
        }
        for (var i = zu ? 0 : 1; i < (zu ? n : n - 1); i++)
        {
            var a = (weg[i] - weg[(i + n - 1) % n]).Normalized();
            var b = (weg[(i + 1) % n] - weg[i]).Normalized();
            var (na, nb) = (Links(a), Links(b));
            var m = na + nb;
            var l = m.LengthSquared();
            // 4/l = Quadrat der Gehrungslaenge zur Breite; Grenze 10 wie bisher
            if (l > 3.6f || (stift.LineJoin == B.PenLineJoin.Miter && l > 0.04f))
            {
                Quer(weg[i], m * (2 / l), d, f);
            }
            else if (stift.LineJoin == B.PenLineJoin.Round)
            {
                var winkel = na.AngleTo(nb);
                var teile = Math.Max(1, (int)MathF.Ceiling(Math.Abs(winkel) / 0.4f));
                for (var t = 0; t <= teile; t++)
                {
                    Quer(weg[i], na.Rotated(winkel * t / teile), d, f);
                }
            }
            else
            {
                Quer(weg[i], na, d, f);
                Quer(weg[i], nb, d, f);
            }
        }
        if (!zu)
        {
            var ueber = stift.LineCap == B.PenLineCap.Square ? h : 0;
            if (stift.LineCap != B.PenLineCap.Round)
            {
                Quer(weg[^1] + (ende * (ueber - F)), Links(ende), d, f);
                Quer(weg[^1] + (ende * (ueber + F)), Links(ende), 0, f);
            }
            else
            {
                Quer(weg[^1], Links(ende), d, f);
            }
        }
        for (var i = 0; i < (zu ? reihen : reihen - 1); i++)
        {
            var (a, b) = (start + (4 * i), start + (4 * ((i + 1) % reihen)));
            for (var k = 0; k < 3; k++)
            {
                Dreieck(a + k, b + k, a + k + 1);
                Dreieck(b + k, b + k + 1, a + k + 1);
            }
        }
        if (!zu && stift.LineCap == B.PenLineCap.Round)
        {
            Halbkreis(weg[0], -von, h, d, f);
            Halbkreis(weg[^1], ende, h, d, f);
        }
    }

    private void Halbkreis(Vector2 mitte, Vector2 richtung, float h, float d, in Farbe f)
    {
        var teile = Math.Max(4, 2 * Teile(h));
        var m = Punkt(mitte, f, d);
        var innen = _p.Count;
        for (var i = 0; i <= teile; i++)
        {
            Punkt(mitte + (richtung.Rotated(MathF.PI * ((float)i / teile - 0.5f)) * (h - F)), f, d);
        }
        var aussen = _p.Count;
        for (var i = 0; i <= teile; i++)
        {
            Punkt(mitte + (richtung.Rotated(MathF.PI * ((float)i / teile - 0.5f)) * (h + F)), f, 0);
        }
        for (var i = 0; i < teile; i++)
        {
            Dreieck(m, innen + i, innen + i + 1);
        }
        Band(innen, aussen, teile + 1, false);
    }

    // ---- Text und Bild ------------------------------------------------------------------------------

    protected override void Schrift(B.IBrush farbe, B.Typeface schrift, double groesse, string text, B.Point grundlinie)
    {
        var c = farbe is B.LinearGradientBrush v ? Umsetzen(v.Von, v.Opacity * _klar) : Umsetzen(((B.SolidColorBrush)farbe).Color, ((B.SolidColorBrush)farbe).Opacity * _klar);
        if (c.A <= 0 || groesse * _m < 1)
        {
            return;
        }
        Abgeben();
        schriften.Zeichnen(Ziel(), text, schrift, groesse, _m, Ort(grundlinie), c);
    }

    public override void DrawFremd(object bild, B.Rect nach)
    {
        if (bild is Texture2D t)
        {
            Abgeben();
            RenderingServer.CanvasItemAddTextureRect(Ziel(), Feld(nach), t.GetRid(), false, new Color(1, 1, 1, _klar));
        }
    }

    protected override void Bild(B.Bitmap bild, B.Rect von, B.Rect nach)
    {
        if (bild.Anhang is not ImageTexture textur)
        {
            using var roh = new Image();
            if (roh.LoadPngFromBuffer(bild.Daten) != Error.Ok)
            {
                return;
            }
            roh.GenerateMipmaps();
            bild.Anhang = textur = ImageTexture.CreateFromImage(roh);
        }
        Abgeben();
        var ziel = Ziel();
        RenderingServer.CanvasItemSetDefaultTextureFilter(ziel, RenderingServer.CanvasItemTextureFilter.LinearWithMipmaps);
        RenderingServer.CanvasItemAddTextureRectRegion(ziel, Feld(nach), textur.GetRid(), new Rect2((float)von.X, (float)von.Y, (float)von.Width, (float)von.Height), new Color(1, 1, 1, _klar));
    }
}
