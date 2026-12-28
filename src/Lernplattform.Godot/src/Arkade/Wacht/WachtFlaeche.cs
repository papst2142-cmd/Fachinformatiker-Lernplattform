using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Sammelt alle Formen und Bildchen der Anzeige in EINEM Netz und gibt danach die Schrift aus, nach Schriftart geordnet (Weg der Mechs, MX-9c). Jeder
/// Kreis, jeder Rahmen, jedes eigene Bild und jeder Wechsel zwischen Form und Schrift waere sonst ein eigener Zeichenaufruf: die Anzeige allein kam so
/// auf 110 bis 233, erlaubt sind 32 fuer das ganze Bild. Die Zeichenbefehle heissen und wirken wie die von Godots <see cref="CanvasItem"/>.
/// Farbige Flaechen nehmen einen weissen Fleck im gemeinsamen Bild (<see cref="WachtZeichen"/>), darum bleibt die Reihenfolge von Form und Bild erhalten;
/// Schrift liegt ueber allem, was seit der letzten <see cref="Schicht"/> kam.
/// </summary>
public sealed class WachtFlaeche(WachtZeichen zeichen)
{
    // so breit ist eine weiche Kante, halb innen und halb aussen: die Linie wirkt damit so dick, wie sie heisst
    private const float Weich = 1;

    private readonly List<Vector2> _punkte = [], _stellen = [];
    private readonly List<Color> _farben = [];
    private readonly List<int> _ecken = [];
    private readonly List<(Font Schrift, Vector2 Ort, string Text, int Gross, Color Farbe, int Umriss, Color UmrissFarbe)> _texte = [];
    private CanvasItem _ziel = null!;

    /// <summary>Wird mit jeder Farbe malgenommen (wie <c>Modulate</c>).</summary>
    public Color Ton { get; set; } = Colors.White;

    /// <summary>Verschiebung der naechsten Formen, in Bildpunkten.</summary>
    public Transform2D Lage { get; set; } = Transform2D.Identity;

    public void Beginnen(CanvasItem ziel)
    {
        (_ziel, Ton, Lage) = (ziel, Colors.White, Transform2D.Identity);
        Leeren();
    }

    private void Leeren()
    {
        _punkte.Clear();
        _stellen.Clear();
        _farben.Clear();
        _ecken.Clear();
        _texte.Clear();
    }

    /// <summary>Alles bisher Gesammelte ausgeben: was danach kommt, liegt auch ueber der Schrift davor.</summary>
    public void Schicht()
    {
        if (_ecken.Count > 0)
        {
            RenderingServer.CanvasItemAddTriangleArray(_ziel.GetCanvasItem(), [.. _ecken], [.. _punkte], [.. _farben], [.. _stellen], texture: zeichen.Atlas.GetRid());
        }
        foreach (var gleiche in _texte.GroupBy(t => t.Schrift))
        {
            // der Umriss ist dieselbe Schrift ringsum versetzt: so bleibt alles ein Aufruf, Godots eigener Umriss waere ein zweiter
            foreach (var t in gleiche.Where(t => t.Umriss > 0))
            {
                for (var i = 0; i < 8; i++) { _ziel.DrawString(t.Schrift, t.Ort + (Vector2.FromAngle(i * Mathf.Pi / 4) * t.Umriss / 4f), t.Text, fontSize: t.Gross, modulate: t.UmrissFarbe); }
            }
            foreach (var t in gleiche) { _ziel.DrawString(t.Schrift, t.Ort, t.Text, fontSize: t.Gross, modulate: t.Farbe); }
        }
        Leeren();
    }

    private int Punkt(Vector2 ort, Color farbe, Vector2? stelle = null)
    {
        _punkte.Add(Lage * ort);
        _farben.Add(farbe * Ton);
        _stellen.Add(stelle ?? zeichen.Weiss);
        return _punkte.Count - 1;
    }

    private void Viereck(int a, int b, int c, int d) => _ecken.AddRange([a, b, c, a, c, d]);

    /// <summary>Band zwischen zwei gleich langen Punktreihen, jede in ihrer Farbe.</summary>
    private void Band(Vector2[] innen, Vector2[] aussen, Color farbeInnen, Color farbeAussen, bool zu = true)
    {
        var a = _punkte.Count;
        foreach (var p in innen) { Punkt(p, farbeInnen); }
        foreach (var p in aussen) { Punkt(p, farbeAussen); }
        var n = innen.Length;
        for (var i = 0; i < (zu ? n : n - 1); i++) { Viereck(a + i, a + ((i + 1) % n), a + n + ((i + 1) % n), a + n + i); }
    }

    private void Faecher(Vector2[] rand, Color farbe)
    {
        var a = _punkte.Count;
        foreach (var p in rand) { Punkt(p, farbe); }
        for (var i = 2; i < rand.Length; i++) { _ecken.AddRange([a, a + i - 1, a + i]); }
    }

    private static Color Klar(Color f) => f with { A = 0 };

    private static int Zahl(float r) => Math.Clamp((int)(r * 1.5f), 16, 64);

    public void DrawRect(Rect2 r, Color farbe, bool filled = true, float width = 1)
    {
        if (filled) { Faecher([r.Position, new(r.End.X, r.Position.Y), r.End, new(r.Position.X, r.End.Y)], farbe); return; }
        Vector2[] Ecken(Rect2 q) => [q.Position, new(q.End.X, q.Position.Y), q.End, new(q.Position.X, q.End.Y)];
        Band(Ecken(r.Grow(-width / 2)), Ecken(r.Grow(width / 2)), farbe, farbe);
    }

    public void DrawCircle(Vector2 mitte, float r, Color farbe, bool filled = true, float width = 1, bool antialiased = false)
    {
        var k = antialiased ? Weich / 2 : 0;
        var (innen, aussen) = filled ? (0, r) : (r - (width / 2), r + (width / 2));
        var n = Zahl(aussen);
        var kern = Ring(mitte, Math.Max(aussen - k, 0), n);
        if (filled) { Faecher(kern, farbe); }
        else { Band(Ring(mitte, Math.Min(innen + k, aussen - k), n), kern, farbe, farbe); }
        if (!antialiased) { return; }
        Band(kern, Ring(mitte, aussen + k, n), farbe, Klar(farbe));
        if (!filled) { Band(Ring(mitte, Math.Min(innen + k, aussen - k), n), Ring(mitte, Math.Max(innen - k, 0), n), farbe, Klar(farbe)); }
    }

    private static Vector2[] Ring(Vector2 mitte, float r, int n) => [.. Enumerable.Range(0, n).Select(i => mitte + (Vector2.FromAngle(MathF.Tau * i / n) * r))];

    /// <param name="ueber">Verlaengerung an beiden Enden, damit Linienzuege an den Ecken schliessen.</param>
    public void DrawLine(Vector2 a, Vector2 b, Color farbe, float width = 1, bool antialiased = false, float ueber = 0)
    {
        var d = (b - a).Normalized();
        (a, b) = (a - (d * ueber), b + (d * ueber));
        var quer = new Vector2(-d.Y, d.X);
        var k = antialiased ? Weich / 2 : 0;
        var (n, w) = (quer * Math.Max((width / 2) - k, 0), quer * ((width / 2) + k));
        Faecher([a - n, b - n, b + n, a + n], farbe);
        if (!antialiased) { return; }
        Band([a + n, b + n], [a + w, b + w], farbe, Klar(farbe), false);
        Band([a - n, b - n], [a - w, b - w], farbe, Klar(farbe), false);
    }

    /// <summary>Striche wie Godots <c>DrawDashedLine</c>, mittig ausgerichtet.</summary>
    public void DrawDashedLine(Vector2 a, Vector2 b, Color farbe, float width, float dash)
    {
        var (lang, d) = (a.DistanceTo(b), (b - a).Normalized());
        if (lang < dash) { DrawLine(a, b, farbe, width); return; }
        var zahl = (int)MathF.Ceiling(lang / dash);
        if (zahl % 2 == 0) { zahl--; }
        var ab = a + (d * (lang - (zahl * dash)) / 2);
        for (var i = 0; i < zahl; i += 2) { DrawLine(ab + (d * dash * i), ab + (d * dash * (i + 1)), farbe, width); }
    }

    /// <summary>Gewoelbtes Vieleck, dazu sein Rand.</summary>
    public void Vieleck(Vector2[] rand, Color farbe, bool voll, float dick)
    {
        if (voll) { Faecher(rand, farbe); }
        for (var i = 0; i < rand.Length; i++) { DrawLine(rand[i], rand[(i + 1) % rand.Length], farbe, dick, true, dick / 4); }
    }

    /// <summary>Bild (oder ein Teil davon, in Anteilen von links) aus dem gemeinsamen Bild.</summary>
    public void Bild(Rect2 stelle, Rect2 ziel, Color farbe, float teil = 1)
    {
        var (o, e) = (stelle.Position / zeichen.Atlas.GetSize(), (stelle.Position + new Vector2(stelle.Size.X * teil, stelle.Size.Y)) / zeichen.Atlas.GetSize());
        Viereck(Punkt(ziel.Position, farbe, o), Punkt(new(ziel.End.X, ziel.Position.Y), farbe, new(e.X, o.Y)), Punkt(ziel.End, farbe, e), Punkt(new(ziel.Position.X, ziel.End.Y), farbe, new(o.X, e.Y)));
    }

    /// <summary>Flaeche mit runden Ecken und Rand, wie Godots <see cref="StyleBoxFlat"/>.</summary>
    public void Kasten(in WachtKasten k, Rect2 r)
    {
        var weich = k.Oben > 0 || k.Unten > 0 ? 0.5f : 0;
        var aussen = Rund(r.Grow(-weich), k.Oben - weich, k.Unten - weich);
        var innen = Rund(new Rect2(r.Position + (Vector2.One * k.Rand), r.Size - new Vector2(2 * k.Rand, k.Rand + k.RandUnten)), k.Oben - k.Rand, k.Unten - Math.Max(k.Rand, k.RandUnten));
        if (k.Rand > 0 || k.RandUnten > 0)
        {
            Faecher(innen, k.Grund);
            Band(innen, aussen, k.Farbe, k.Farbe);
        }
        else { Faecher(aussen, k.Grund); }
        if (weich > 0)
        {
            var kante = k.Rand > 0 ? k.Farbe : k.Grund;
            Band(aussen, Rund(r.Grow(weich), k.Oben + weich, k.Unten + weich), kante, Klar(kante));
        }
    }

    private static Vector2[] Rund(Rect2 r, float oben, float unten)
    {
        const int Stufen = 8;
        var grenze = MathF.Min(r.Size.X, r.Size.Y) / 2;
        (oben, unten) = (Math.Clamp(oben, 0, grenze), Math.Clamp(unten, 0, grenze));
        var rand = new Vector2[4 * (Stufen + 1)];
        for (var e = 0; e < 4; e++)
        {
            var q = e < 2 ? oben : unten;
            var mitte = new Vector2(e is 0 or 3 ? r.Position.X + q : r.End.X - q, e < 2 ? r.Position.Y + q : r.End.Y - q);
            for (var i = 0; i <= Stufen; i++) { rand[(e * (Stufen + 1)) + i] = mitte + (Vector2.FromAngle(MathF.PI + (MathF.PI / 2 * (e + ((float)i / Stufen)))) * q); }
        }
        return rand;
    }

    public void Text(Font schrift, Vector2 ort, string text, int gross, Color farbe, int umriss = 0, Color umrissFarbe = default) => _texte.Add((schrift, ort, text, gross, farbe * Ton, umriss, umrissFarbe * Ton));
}

/// <summary>Aussehen eines Kastens (Tafel, Knopf, Tastenkappe) in Bildpunkten: Grund, Rand, Rundung oben und unten.</summary>
public readonly record struct WachtKasten(Color Grund, Color Farbe, int Rand, int RandUnten, int Oben, int Unten);
