using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Die Karte "Flussschlucht" (Whispering Wilds, Prototyp AE-26): Hoehen, Fluss, feste Orte und das Gelaendenetz. Gleiche Form wie in den
/// Spielbildern AEA-6/6a (rts.gd): Lager im Sueden, Fluss in einer Schlucht quer, Obelisk der Wurzeln im Norden, dazu ein Pass mit dem
/// Runen-Golem vor dem Plateau. Alles andere im Spiel fragt Hoehen nur hier ab (<see cref="Boden"/> liest das gezeichnete Netz, damit
/// niemand im Boden steckt oder darueber schwebt).
/// </summary>
public sealed class AeKarte
{
    public const float X0 = -55, X1 = 55, Z0 = -70, Z1 = 68;
    public static readonly Vector3 Lager = new(0, 0, 22);
    public static readonly Vector3 Landestelle = new(1, 0, 38);
    public const float BrueckeX = 4;
    public static readonly Vector3 Obelisk = new(6, 0, -46);
    public static readonly Vector3 Pass = new(5.5f, 0, -34);
    public static readonly Vector3 RissOst = new(38, 0, 12);
    public static readonly Vector3 RissWest = new(-38, 0, -24);
    public static readonly Vector3 Ahnenstein = new(-10, 0, -22);
    public static readonly Vector3 Runenstein = new(9, 0, 4);
    public static readonly Vector3 Ader = new(22, 0, -24);
    public static readonly Vector3 Steinhuegel = new(-21, 0, 12);
    public const float WasserHoehe = -2.9f;

    private readonly FastNoiseLite _n1 = new() { Seed = 51, Frequency = 0.035f };
    private readonly FastNoiseLite _n2 = new() { Seed = 52, Frequency = 0.2f };
    private readonly float[] _xs, _zs;
    private readonly float[,] _h;

    public AeKarte()
    {
        _xs = Reihe(X0, X1, (_, _) => 2f);
        // im Bereich der Schlucht dichter, damit die Ufer steil bleiben
        _zs = Reihe(Z0, Z1, (z, _) => z > -15.5f && z < 3.5f ? 0.8f : 2.5f);
        _h = new float[_xs.Length, _zs.Length];
        for (var i = 0; i < _xs.Length; i++)
        {
            for (var j = 0; j < _zs.Length; j++)
            {
                _h[i, j] = Hoehe(_xs[i], _zs[j]);
            }
        }
    }

    private static float[] Reihe(float a, float b, Func<float, int, float> schritt)
    {
        var l = new List<float>();
        for (var v = a; v < b; v += schritt(v, l.Count))
        {
            l.Add(v);
        }
        l.Add(b);
        return [.. l];
    }

    public static float Fluss(float x) => -6f + (2.5f * Mathf.Sin(x * 0.06f)) + (0.8f * Mathf.Sin(x * 0.17f));

    private static float Glatt(float a, float b, float x) => Mathf.SmoothStep(a, b, x);

    /// <summary>Hoehe, die der Hoehenzug vor dem Plateau an dieser Stelle dazugibt (0 am Pass und weit weg).</summary>
    public static float Hoehenzug(float x, float z) =>
        5.5f * Mathf.Exp(-(z - Pass.Z) * (z - Pass.Z) / 10f) * Mathf.SmoothStep(3.2f, 6.5f, Mathf.Abs(x - Pass.X));

    /// <summary>Hoehenfunktion (wie rts_hf in den Spielbildern, dazu der Pass).</summary>
    public float Hoehe(float x, float z)
    {
        var y = (_n1.GetNoise2D(x, z) * 1.6f) + (_n2.GetNoise2D(x, z) * 0.18f) + 0.6f;
        var dz = Mathf.Abs(z - Fluss(x));
        y = Mathf.Lerp(y, -3.4f + (_n2.GetNoise2D(x * 2, z) * 0.2f), Glatt(5.2f, 3.6f, dz));
        y = Mathf.Lerp(y, 0.55f, Glatt(17, 11, new Vector2(x - Lager.X, z - Lager.Z).Length()));
        y = Mathf.Lerp(y, 2.6f, Glatt(14, 9, new Vector2(x - Obelisk.X, z - Obelisk.Z).Length()));
        var ds = new Vector2(x - Steinhuegel.X, z - Steinhuegel.Z).Length();
        y += 2.2f * Mathf.Exp(-ds * ds / 30);
        // Hoehenzug vor dem Plateau, nur am Pass offen
        y += Hoehenzug(x, z);
        if (x < -48)
        {
            y += (-48 - x) * 0.45f;
        }
        if (x > 48)
        {
            y += (x - 48) * 0.45f;
        }
        if (z < -60)
        {
            y += (-60 - z) * 0.4f;
        }
        if (z > 60)
        {
            y += (z - 60) * 0.4f;
        }
        return y;
    }

    /// <summary>Hoehe des gezeichneten Netzes (gleiche Dreiecke wie <see cref="Netz"/>).</summary>
    public float Boden(float x, float z)
    {
        x = Mathf.Clamp(x, X0, X1);
        z = Mathf.Clamp(z, Z0, Z1);
        var i = Suche(_xs, x);
        var j = Suche(_zs, z);
        var u = (x - _xs[i]) / (_xs[i + 1] - _xs[i]);
        var v = (z - _zs[j]) / (_zs[j + 1] - _zs[j]);
        var (a, b, c, d) = (_h[i, j], _h[i + 1, j], _h[i, j + 1], _h[i + 1, j + 1]);
        // zwei Dreiecke je Feld: (a, b, c) und (b, d, c)
        return u + v <= 1 ? a + ((b - a) * u) + ((c - a) * v) : d + ((c - d) * (1 - u)) + ((b - d) * (1 - v));
    }

    public Vector3 Auf(Vector3 p) => new(p.X, Boden(p.X, p.Z), p.Z);

    public Vector3 Auf(float x, float z) => new(x, Boden(x, z), z);

    private static int Suche(float[] a, float v)
    {
        var i = Array.BinarySearch(a, v);
        if (i < 0)
        {
            i = ~i - 1;
        }
        return Math.Clamp(i, 0, a.Length - 2);
    }

    public bool ImFluss(Vector3 p, float rand = 0) => Mathf.Abs(p.Z - Fluss(p.X)) < 4.6f + rand;

    public bool AufKarte(Vector3 p, float rand = 0) => p.X > X0 + 6 + rand && p.X < X1 - 6 - rand && p.Z > Z0 + 8 + rand && p.Z < Z1 - 6 - rand;

    /// <summary>Gelaendenetz mit Farbe je Ecke (Wiese, Ufer, Fels), Gleiche Dreiecke wie <see cref="Boden"/>.</summary>
    public ArrayMesh Netz()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (var j = 0; j < _zs.Length; j++)
        {
            for (var i = 0; i < _xs.Length; i++)
            {
                var (x, z, y) = (_xs[i], _zs[j], _h[i, j]);
                var steil = Steil(i, j);
                var ufer = 1 - Glatt(4.5f, 6.5f, Mathf.Abs(z - Fluss(x)));
                var weg = AeSim.AufWeg(new Vector3(x, 0, z)) || new Vector2(x - Lager.X, z - Lager.Z).Length() < 9 ? 1f : 0f;
                st.SetColor(new Color(steil, ufer, weg, 1));
                st.SetUV(new Vector2(x, z));
                st.AddVertex(new Vector3(x, y, z));
            }
        }
        var n = _xs.Length;
        for (var j = 0; j < _zs.Length - 1; j++)
        {
            for (var i = 0; i < n - 1; i++)
            {
                var a = (j * n) + i;
                var (b, c, d) = (a + 1, a + n, a + n + 1);
                st.AddIndex(a); st.AddIndex(c); st.AddIndex(b);
                st.AddIndex(b); st.AddIndex(c); st.AddIndex(d);
            }
        }
        st.GenerateNormals();
        return st.Commit();
    }

    private float Steil(int i, int j)
    {
        var i1 = Math.Min(i + 1, _xs.Length - 1);
        var j1 = Math.Min(j + 1, _zs.Length - 1);
        var i0 = Math.Max(i - 1, 0);
        var j0 = Math.Max(j - 1, 0);
        var gx = (_h[i1, j] - _h[i0, j]) / (_xs[i1] - _xs[i0]);
        var gz = (_h[i, j1] - _h[i, j0]) / (_zs[j1] - _zs[j0]);
        return Mathf.Clamp((new Vector2(gx, gz).Length() - 0.45f) / 0.6f, 0, 1);
    }

    /// <summary>Alle Dreiecke des Gelaendes fuer das Wegnetz (gleiche wie <see cref="Netz"/>).</summary>
    public Vector3[] Flaechen()
    {
        var l = new List<Vector3>(_xs.Length * _zs.Length * 6);
        for (var j = 0; j < _zs.Length - 1; j++)
        {
            for (var i = 0; i < _xs.Length - 1; i++)
            {
                Vector3 P(int a, int b) => new(_xs[a], _h[a, b], _zs[b]);
                l.AddRange([P(i, j), P(i + 1, j), P(i, j + 1), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)]);
            }
        }
        return [.. l];
    }

    /// <summary>Umriss des Flusses (fuer das Wegnetz: dort kann niemand gehen), als Vieleck in x/z.</summary>
    public Vector3[] FlussUmriss(float breite = 4.2f, float von = X0 - 2, float bis = X1 + 2)
    {
        var oben = new List<Vector3>();
        var unten = new List<Vector3>();
        for (var i = 0; i <= Math.Max(1, (int)Mathf.Ceil((bis - von) / 2)); i++)
        {
            var x = Math.Min(bis, von + (i * 2));
            oben.Add(new Vector3(x, 0, Fluss(x) - breite));
            unten.Add(new Vector3(x, 0, Fluss(x) + breite));
        }
        unten.Reverse();
        return [.. oben, .. unten];
    }

    /// <summary>Wasserflaeche entlang des Flusses.</summary>
    public ArrayMesh Wasser()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetNormal(Vector3.Up);
        for (var x = X0; x < X1; x += 3)
        {
            var x2 = x + 3;
            Vector3 P(float xx, float s) => new(xx, WasserHoehe, Fluss(xx) + (s * 4.4f));
            st.AddVertex(P(x, -1)); st.AddVertex(P(x2, -1)); st.AddVertex(P(x, 1));
            st.AddVertex(P(x2, -1)); st.AddVertex(P(x2, 1)); st.AddVertex(P(x, 1));
        }
        return st.Commit();
    }

    /// <summary>Hoehe der Bruecke an ihren Enden (Uferkante) und ihre Laenge.</summary>
    public (Vector3 Anfang, Vector3 Ende) BrueckenEnden()
    {
        var zf = Fluss(BrueckeX);
        return (Auf(BrueckeX, zf + 5.6f) + new Vector3(0, 0.12f, 0), Auf(BrueckeX, zf - 5.6f) + new Vector3(0, 0.12f, 0));
    }
}
