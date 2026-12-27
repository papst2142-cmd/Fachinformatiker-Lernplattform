using Godot;

namespace Lichtleiter.Bau;

/// <summary>Baut ein kantiges Modell aus einfachen Formen: glatte Farbe je Flaeche, harte Kanten, alles in einem Netz.</summary>
public sealed class Netz
{
    private readonly List<Vector3> _ecken = [];
    private readonly List<Vector3> _richtung = [];
    private readonly List<Color> _farben = [];
    private readonly List<Vector2> _werte = [];

    public Transform3D Lage { get; set; } = Transform3D.Identity;
    public Color Farbe { get; set; } = Colors.White;
    public float Leuchtet { get; set; }
    /// <summary>Schwingt im Wasser, je hoeher die Ecke liegt.</summary>
    public float Schwingt { get; set; }

    public int Dreiecke => _ecken.Count / 3;

    /// <summary>Fuer die Pruefung der Anbauten: Zahl der Ecken bisher und eine Ecke (schon in Netz-Koordinaten).</summary>
    internal int EckenZahl => _ecken.Count;

    internal Vector3 Ecke(int i) => _ecken[i];

    public Netz Mit(string farbe, float leuchtet = 0, float schwingt = 0)
    {
        (Farbe, Leuchtet, Schwingt) = (Color.FromHtml(farbe), leuchtet, schwingt);
        return this;
    }

    public Netz Ort(float x = 0, float y = 0, float z = 0, float rx = 0, float ry = 0, float rz = 0, float gx = 1, float gy = 0, float gz = 0)
    {
        var b = Basis.FromEuler(new Vector3(Mathf.DegToRad(rx), Mathf.DegToRad(ry), Mathf.DegToRad(rz)))
            * Basis.FromScale(new Vector3(gx, gy == 0 ? gx : gy, gz == 0 ? gx : gz));
        Lage = new Transform3D(b, new Vector3(x, y, z));
        return this;
    }

    /// <summary>Ein Dreieck; <paramref name="mitte"/> = Punkt innen, danach richtet sich die Aussenseite.</summary>
    public void Dreieck(Vector3 a, Vector3 b, Vector3 c, Vector3 mitte)
    {
        (a, b, c, mitte) = (Lage * a, Lage * b, Lage * c, Lage * mitte);
        var n = (b - a).Cross(c - a);
        if (n.LengthSquared() < 1e-12f)
        {
            return;
        }
        n = n.Normalized();
        if (n.Dot(((a + b + c) / 3f) - mitte) < 0)
        {
            (b, c, n) = (c, b, -n);
        }
        // Godot: Vorderseite im Uhrzeigersinn
        foreach (var e in new[] { a, c, b })
        {
            _ecken.Add(e);
            _richtung.Add(n);
            _farben.Add(Farbe);
            _werte.Add(new Vector2(Leuchtet, Schwingt * Mathf.Max(0, e.Y)));
        }
    }

    /// <summary>Dreieck einer runden Flaeche: jede Ecke bekommt ihre eigene Richtung, die Kanten verschwinden (Glas).</summary>
    private void Rundes(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc)
    {
        var anfang = _richtung.Count;
        Dreieck(a, b, c, ((a + b + c) / 3f) - na - nb - nc);
        if (_richtung.Count == anfang)
        {
            return;
        }
        var drehen = Lage.Basis.Orthonormalized();
        for (var i = anfang; i < _richtung.Count; i++)
        {
            var e = _ecken[i];
            _richtung[i] = (drehen * (e.IsEqualApprox(Lage * a) ? na : e.IsEqualApprox(Lage * b) ? nb : nc)).Normalized();
        }
    }

    public void Viereck(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 mitte)
    {
        Dreieck(a, b, c, mitte);
        Dreieck(a, c, d, mitte);
    }

    public Netz Kasten(float x, float y, float z, float oben = 1f)
    {
        var (h, o) = (new Vector3(x, y, z) / 2, oben);
        Vector3 E(int i) => new((i & 1) == 0 ? -h.X * ((i & 2) == 0 ? 1 : o) : h.X * ((i & 2) == 0 ? 1 : o), (i & 2) == 0 ? -h.Y : h.Y, ((i & 4) == 0 ? -h.Z : h.Z) * ((i & 2) == 0 ? 1 : o));
        foreach (var f in new[] { (0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5) })
        {
            Viereck(E(f.Item1), E(f.Item2), E(f.Item3), E(f.Item4), Vector3.Zero);
        }
        return this;
    }

    /// <summary>Drehkoerper um die x-Achse: Punkte (x, Radius); offene Enden werden geschlossen.</summary>
    public Netz Gedreht(int seiten, params (float X, float R)[] profil)
    {
        for (var i = 0; i + 1 < profil.Length; i++)
        {
            var (p, q) = (profil[i], profil[i + 1]);
            var mitte = new Vector3((p.X + q.X) / 2, 0, 0);
            for (var s = 0; s < seiten; s++)
            {
                Viereck(Punkt(p, s), Punkt(p, s + 1), Punkt(q, s + 1), Punkt(q, s), mitte);
            }
        }
        foreach (var (ende, innen) in new[] { (profil[0], profil[1]), (profil[^1], profil[^2]) })
        {
            for (var s = 0; s < seiten && ende.R > 0; s++)
            {
                Dreieck(new Vector3(ende.X, 0, 0), Punkt(ende, s), Punkt(ende, s + 1), new Vector3(innen.X, 0, 0));
            }
        }
        return this;

        Vector3 Punkt((float X, float R) p, int s)
        {
            var w = Mathf.Tau * (s + 0.5f) / seiten;
            return new Vector3(p.X, Mathf.Cos(w) * p.R, Mathf.Sin(w) * p.R);
        }
    }

    /// <summary>Offenes Rohr um die x-Achse, <paramref name="halb"/> = halbe Laenge.</summary>
    public Netz Rohr(int seiten, float aussen, float innen, float halb)
    {
        Vector2[] q = [new(-halb, aussen), new(halb, aussen), new(halb, innen), new(-halb, innen)];
        for (var s = 0; s < seiten; s++)
        {
            var (a, b) = (Mathf.Tau * s / seiten, Mathf.Tau * (s + 1) / seiten);
            var kern = (P(new(0, (aussen + innen) / 2), a) + P(new(0, (aussen + innen) / 2), b)) / 2;
            for (var k = 0; k < 4; k++)
            {
                Viereck(P(q[k], a), P(q[k], b), P(q[(k + 1) % 4], b), P(q[(k + 1) % 4], a), kern);
            }
        }
        return this;

        static Vector3 P(Vector2 p, float w) => new(p.X, Mathf.Cos(w) * p.Y, Mathf.Sin(w) * p.Y);
    }

    /// <summary>
    /// Haut zwischen Ringen mit gleich vielen Punkten. Jeder zweite Ring ist um eine halbe Teilung versetzt, so entstehen die Dreiecke der Skizze.
    /// Nachbarn teilen sich dieselben Eckpunkte, darum bleibt die Haut geschlossen.
    /// </summary>
    public Netz Haut(IReadOnlyList<Vector3[]> ringe, int ersterRing = 0)
    {
        for (var k = 0; k + 1 < ringe.Count; k++)
        {
            var (a, b) = (ringe[k], ringe[k + 1]);
            var mitte = (Mitte(a) + Mitte(b)) / 2;
            var versetzt = (k + ersterRing) % 2;
            for (var i = 0; i < a.Length; i++)
            {
                var j = (i + 1) % a.Length;
                if (versetzt == 0)
                {
                    Dreieck(a[i], a[j], b[i], mitte);
                    Dreieck(a[j], b[i], b[j], mitte);
                }
                else
                {
                    Dreieck(a[i], b[i], b[j], mitte);
                    Dreieck(a[i], a[j], b[j], mitte);
                }
            }
        }
        return this;
    }

    public static Vector3 Mitte(Vector3[] ring) => ring.Aggregate(Vector3.Zero, (s, p) => s + p) / ring.Length;

    /// <summary>Glatte Kuppel genau auf dem Rand <paramref name="rand"/>, Scheitel in Richtung <paramref name="hoch"/>.</summary>
    public Netz Kuppel(Vector3[] rand, Vector3 hoch, int stufen)
    {
        var (m, h) = (Mitte(rand), hoch.Length());
        var n = hoch / h;
        (Vector3 Ort, Vector3 Richtung) Punkt(int i, int k)
        {
            var w = Mathf.Pi / 2 * k / stufen;
            var r = rand[i % rand.Length] - m;
            return (m + (r * Mathf.Cos(w)) + (hoch * Mathf.Sin(w)), (r.Normalized() * Mathf.Cos(w) / r.Length()) + (n * Mathf.Sin(w) / h));
        }
        for (var k = 0; k < stufen; k++)
        {
            for (var i = 0; i < rand.Length; i++)
            {
                var (a, b, c, d) = (Punkt(i, k), Punkt(i + 1, k), Punkt(i + 1, k + 1), Punkt(i, k + 1));
                Rundes(a.Ort, b.Ort, c.Ort, a.Richtung, b.Richtung, c.Richtung);
                Rundes(a.Ort, c.Ort, d.Ort, a.Richtung, c.Richtung, d.Richtung);
            }
        }
        return this;
    }

    /// <summary>Kegel oder Saeule nach oben.</summary>
    public Netz Saeule(int seiten, float unten, float oben, float hoehe)
    {
        var vorher = Lage;
        Lage *= new Transform3D(Basis.FromEuler(new Vector3(0, 0, Mathf.Pi / 2)), Vector3.Zero);
        Gedreht(seiten, (0, unten), (hoehe, oben));
        Lage = vorher;
        return this;
    }

    /// <summary>Faerbt die Ecken ab dem Dreieck <paramref name="ab"/> einzeln: aus Ort im Netz werden Farbe und Leuchten, dazwischen verlaufen sie weich.</summary>
    public Netz Bunt(int ab, Func<Vector3, (Color Farbe, float Leuchtet)> wie)
    {
        var zurueck = Lage.AffineInverse();
        for (var i = ab * 3; i < _ecken.Count; i++)
        {
            var (farbe, leuchtet) = wie(zurueck * _ecken[i]);
            (_farben[i], _werte[i]) = (farbe, new Vector2(leuchtet, _werte[i].Y));
        }
        return this;
    }

    /// <summary>Kantige Kugel aus einem Zwanzigflaechner; <paramref name="rau"/> verschiebt die Ecken (Fels).</summary>
    public Netz Kugel(float radius, int feiner = 1, float rau = 0, int zufall = 1, Func<Vector3, bool>? nur = null)
    {
        var g = (1 + Mathf.Sqrt(5f)) / 2;
        Vector3[] e = [new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1)];
        int[] f = [0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1];
        var d = new List<(Vector3 A, Vector3 B, Vector3 C)>();
        for (var i = 0; i < f.Length; i += 3)
        {
            d.Add((e[f[i]].Normalized(), e[f[i + 1]].Normalized(), e[f[i + 2]].Normalized()));
        }
        for (var i = 0; i < feiner; i++)
        {
            d = [.. d.SelectMany(t =>
            {
                var (ab, bc, ca) = ((t.A + t.B).Normalized(), (t.B + t.C).Normalized(), (t.C + t.A).Normalized());
                return new[] { (t.A, ab, ca), (ab, t.B, bc), (ca, bc, t.C), (ab, bc, ca) };
            })];
        }
        foreach (var (a, b, c) in d)
        {
            if (nur is null || nur((a + b + c) / 3))
            {
                Dreieck(Rau(a), Rau(b), Rau(c), Vector3.Zero);
            }
        }
        return this;

        Vector3 Rau(Vector3 p)
        {
            // gleiche Ecke = gleicher Wert, damit nichts aufreisst
            var h = Mathf.Sin((p.X * 12.99f) + (p.Y * 78.23f) + (p.Z * 37.72f) + (zufall * 3.17f)) * 43758.55f;
            return p * radius * (1 + (rau * ((h - Mathf.Floor(h)) - 0.5f) * 2));
        }
    }

    /// <summary>Ring oder Ringstueck um die x-Achse.</summary>
    public Netz Reif(float radius, float dicke, int seiten, int rund = 5, float vonGrad = 0, float bisGrad = 360)
    {
        for (var i = 0; i < seiten; i++)
        {
            var (a, b) = (Winkel(i), Winkel(i + 1));
            var mitte = (Punkt(a, 0, 0) + Punkt(b, 0, 0)) / 2;
            for (var j = 0; j < rund; j++)
            {
                Viereck(Punkt(a, j, dicke), Punkt(b, j, dicke), Punkt(b, j + 1, dicke), Punkt(a, j + 1, dicke), mitte);
            }
        }
        return this;

        float Winkel(int i) => Mathf.DegToRad(vonGrad + ((bisGrad - vonGrad) * i / seiten));
        Vector3 Punkt(float w, int j, float d)
        {
            var u = Mathf.Tau * j / rund;
            var r = radius + (Mathf.Cos(u) * d);
            return new Vector3(Mathf.Sin(u) * d, Mathf.Cos(w) * r, Mathf.Sin(w) * r);
        }
    }

    /// <summary>Kantige Stange von a nach b.</summary>
    public Netz Stange(Vector3 a, Vector3 b, float dickeA, float dickeB, int seiten = 5)
    {
        var x = (b - a).Normalized();
        var y = Mathf.Abs(x.Y) > 0.9f ? Vector3.Right : Vector3.Up;
        var z = x.Cross(y).Normalized();
        var vorher = Lage;
        Lage *= new Transform3D(new Basis(x, z.Cross(x), z), a);
        Gedreht(seiten, (0, dickeA), ((b - a).Length(), dickeB));
        Lage = vorher;
        return this;
    }

    /// <summary>
    /// Faerbt alle Dreiecke ab <paramref name="ab"/> neu: <paramref name="wie"/> bekommt Ecke und Mitte des Dreiecks (nach der Ecke = weicher Verlauf,
    /// nach der Mitte = scharfe Grenze an der Dreieckskante).
    /// </summary>
    public Netz Faerben(int ab, Func<Vector3, Vector3, Color> wie)
    {
        for (var i = ab; i + 2 < _ecken.Count; i += 3)
        {
            var mitte = (_ecken[i] + _ecken[i + 1] + _ecken[i + 2]) / 3f;
            for (var k = i; k < i + 3; k++)
            {
                _farben[k] = wie(_ecken[k], mitte);
            }
        }
        return this;
    }

    /// <summary>Glatte Haut: gleiche Ecken ab <paramref name="ab"/> bekommen eine gemeinsame Richtung, Knicke ueber <paramref name="grad"/> bleiben scharf.</summary>
    public Netz Glatt(int ab, float grad = 60)
    {
        var grenze = Mathf.Cos(Mathf.DegToRad(grad));
        var gleich = Enumerable.Range(ab, _ecken.Count - ab).ToLookup(i => (Vector3I)(_ecken[i] * 5000f).Round());
        var neu = new Vector3[_ecken.Count];
        foreach (var g in gleich)
        {
            foreach (var i in g)
            {
                // je Flaeche nach ihrer Groesse gewichtet
                neu[i] = g.Where(k => _richtung[k].Dot(_richtung[i]) >= grenze).Aggregate(Vector3.Zero, (s, k) => s + (_richtung[k] * Flaeche(k))).Normalized();
            }
        }
        for (var i = ab; i < neu.Length; i++)
        {
            _richtung[i] = neu[i];
        }
        return this;

        float Flaeche(int k) => (_ecken[(k / 3 * 3) + 1] - _ecken[k / 3 * 3]).Cross(_ecken[(k / 3 * 3) + 2] - _ecken[k / 3 * 3]).Length();
    }

    /// <summary>
    /// Runder Leib entlang x aus Schnitten (Mitte Y, halbe Hoehe nach oben und unten, halbe Breite); zwischen den Schnitten laeuft die Form weich
    /// (Catmull-Rom). Beide Enden sind geschlossen.
    /// </summary>
    public Netz Leib(int seiten, int zwischen, params (float X, float Y, float Hoch, float Tief, float Breit)[] schnitte) => LeibBei(seiten, zwischen, [], schnitte);

    /// <summary>Wie <see cref="Leib"/>, aber mit Ringen genau an den Stellen <paramref name="bei"/> und ohne Versatz: gerade Kanten fuer Streifen.</summary>
    public Netz LeibBei(int seiten, int zwischen, float[] bei, params (float X, float Y, float Hoch, float Tief, float Breit)[] schnitte)
    {
        var ringe = new List<Vector3[]>();
        if (bei.Length > 0)
        {
            foreach (var x in bei)
            {
                var s = Math.Clamp(Array.FindLastIndex(schnitte, p => p.X <= x + 1e-5f), 0, schnitte.Length - 2);
                ringe.Add(Ring(s, (x - schnitte[s].X) / (schnitte[s + 1].X - schnitte[s].X)));
            }
            return Schliessen();
        }
        for (var s = 0; s + 1 < schnitte.Length; s++)
        {
            for (var k = 0; k < zwischen; k++)
            {
                ringe.Add(Ring(s, k / (float)zwischen));
            }
        }
        ringe.Add(Ring(schnitte.Length - 2, 1f));
        return Schliessen();

        Netz Schliessen()
        {
            Haut(ringe);
            foreach (var (ende, innen) in new[] { (ringe[0], ringe[1]), (ringe[^1], ringe[^2]) })
            {
                for (var i = 0; i < seiten; i++)
                {
                    Dreieck(Mitte(ende), ende[i], ende[(i + 1) % seiten], Mitte(innen));
                }
            }
            return this;
        }

        Vector3[] Ring(int s, float t)
        {
            var (a, b, c, d) = (schnitte[Math.Max(0, s - 1)], schnitte[s], schnitte[s + 1], schnitte[Math.Min(schnitte.Length - 1, s + 2)]);
            var (y, hoch, tief, breit) = (W(a.Y, b.Y, c.Y, d.Y), W(a.Hoch, b.Hoch, c.Hoch, d.Hoch), W(a.Tief, b.Tief, c.Tief, d.Tief), W(a.Breit, b.Breit, c.Breit, d.Breit));
            var x = Mathf.Lerp(b.X, c.X, t);
            var versatz = bei.Length > 0 ? 0f : ringe.Count % 2 * 0.5f;
            return [.. Enumerable.Range(0, seiten).Select(i =>
            {
                var w = Mathf.Tau * (i + versatz) / seiten;
                var co = Mathf.Cos(w);
                return new Vector3(x, y + (co * Mathf.Max(0.002f, co > 0 ? hoch : tief)), Mathf.Sin(w) * Mathf.Max(0.002f, breit));
            })];

            float W(float p, float q, float r, float u) => Mathf.CubicInterpolate(q, r, p, u, t);
        }
    }

    /// <summary>
    /// Runder Fleck, der auf der Haut (Dreiecke von <paramref name="ab"/> bis <paramref name="bis"/>) aufliegt: jeder Punkt wird quer (z) auf die Haut
    /// gelegt, <paramref name="seite"/> = 1 zur Kamera, -1 dahinter.
    /// </summary>
    public Netz Fleck(int ab, int bis, float x, float y, float rx, float ry, float seite, int seiten = 10)
    {
        Vector3 Auf(float px, float py)
        {
            var z = 0f;
            for (var i = ab; i + 2 < bis; i += 3)
            {
                var (a, b, c) = (_ecken[i], _ecken[i + 1], _ecken[i + 2]);
                var d = ((b.X - a.X) * (c.Y - a.Y)) - ((c.X - a.X) * (b.Y - a.Y));
                if (Mathf.Abs(d) < 1e-9f)
                {
                    continue;
                }
                var (u, v) = ((((px - a.X) * (c.Y - a.Y)) - ((c.X - a.X) * (py - a.Y))) / d, (((b.X - a.X) * (py - a.Y)) - ((px - a.X) * (b.Y - a.Y))) / d);
                if (u >= -1e-4f && v >= -1e-4f && u + v <= 1.0001f)
                {
                    z = Mathf.Max(z, seite * (a.Z + (u * (b.Z - a.Z)) + (v * (c.Z - a.Z))));
                }
            }
            return new Vector3(px, py, seite * (z + 0.008f));
        }
        Ort();
        Vector3 Rand(int i, float teil) => Auf(x + (Mathf.Cos(Mathf.Tau * i / seiten) * rx * teil), y + (Mathf.Sin(Mathf.Tau * i / seiten) * ry * teil));
        var m = Auf(x, y);
        for (var i = 0; i < seiten; i++)
        {
            var (a, b, c, d) = (Rand(i, 0.55f), Rand(i + 1, 0.55f), Rand(i + 1, 1f), Rand(i, 1f));
            Dreieck(m, a, b, m * new Vector3(1, 1, 0));
            Viereck(a, b, c, d, m * new Vector3(1, 1, 0));
        }
        return this;
    }

    /// <summary>Duenne Flosse aus einem Rand (Faecher um die erste Ecke), von beiden Seiten zu sehen.</summary>
    public Netz Flosse(params Vector3[] rand)
    {
        var quer = (rand[1] - rand[0]).Cross(rand[2] - rand[0]).Normalized();
        for (var i = 1; i + 1 < rand.Length; i++)
        {
            var m = (rand[0] + rand[i] + rand[i + 1]) / 3f;
            Dreieck(rand[0], rand[i], rand[i + 1], m + quer);
            Dreieck(rand[0], rand[i], rand[i + 1], m - quer);
        }
        return this;
    }

    public ArrayMesh Fertig()
    {
        var f = new Godot.Collections.Array();
        f.Resize((int)Mesh.ArrayType.Max);
        f[(int)Mesh.ArrayType.Vertex] = _ecken.ToArray();
        f[(int)Mesh.ArrayType.Normal] = _richtung.ToArray();
        f[(int)Mesh.ArrayType.Color] = _farben.ToArray();
        f[(int)Mesh.ArrayType.TexUV] = _werte.ToArray();
        var m = new ArrayMesh();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, f);
        return m;
    }
}
