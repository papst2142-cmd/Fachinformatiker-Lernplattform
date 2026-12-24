using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>Sammelt Flaechen einer Halle in ein einziges Netz. Ebene: 0 Mauer, 1 Boden, 2 Rahmenstein, 3 einfarbig; Eckenfarbe a = wie stark die Stelle selbst leuchtet.</summary>
public sealed class WachtNetz
{
    public const int Mauer = 0, Boden = 1, Rahmen = 2, Farbig = 3;

    /// <summary>Bilder je Meter.</summary>
    private static readonly float[] Mass = [0.25f, 1 / 9f, 0.6f, 1f];

    private readonly List<Vector3> _p = [], _n = [];
    private readonly List<float> _t = [];
    private readonly List<Vector2> _uv = [], _ebene = [];
    private readonly List<Color> _f = [];

    public void Ecke(Vector3 p, Vector3 n, Vector2 uv, Vector3 rechts, int ebene, Color f)
    {
        _p.Add(p); _n.Add(n); _uv.Add(uv); _ebene.Add(new Vector2(ebene, 0)); _f.Add(f);
        _t.AddRange([rechts.X, rechts.Y, rechts.Z, 1f]);
    }

    /// <summary>Dreieck mit Bild von vorn; die Seite, von der man es sieht, sagt <paramref name="n"/>.</summary>
    public void Dreieck(Vector3 a, Vector3 b, Vector3 c, Vector3 n, int ebene, Color fa, Color fb, Color fc)
    {
        var (rechts, hoch) = MathF.Abs(n.Y) > 0.7f ? (Vector3.Right, Vector3.Forward) : (Vector3.Up.Cross(n).Normalized(), Vector3.Up);
        Vector2 Uv(Vector3 p) => new(p.Dot(rechts) * Mass[ebene], -p.Dot(hoch) * Mass[ebene]);
        // Godot zeichnet Vorderseiten im Uhrzeigersinn
        var um = (b - a).Cross(c - a).Dot(n) > 0;
        Ecke(a, n, Uv(a), rechts, ebene, fa);
        if (um) { Ecke(c, n, Uv(c), rechts, ebene, fc); Ecke(b, n, Uv(b), rechts, ebene, fb); } else { Ecke(b, n, Uv(b), rechts, ebene, fb); Ecke(c, n, Uv(c), rechts, ebene, fc); }
    }

    public void Viereck(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, int ebene, Color f) => Viereck(a, b, c, d, n, ebene, f, f, f, f);

    public void Viereck(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, int ebene, Color fa, Color fb, Color fc, Color fd)
    {
        Dreieck(a, b, c, n, ebene, fa, fb, fc);
        Dreieck(a, c, d, n, ebene, fa, fc, fd);
    }

    public void Quader(Vector3 von, Vector3 bis, int ebene, Color f, bool unten = false)
    {
        var (a, b) = (von, bis);
        Viereck(new(a.X, b.Y, a.Z), new(b.X, b.Y, a.Z), b, new(a.X, b.Y, b.Z), Vector3.Up, ebene, f);
        if (unten) { Viereck(a, new(b.X, a.Y, a.Z), new(b.X, a.Y, b.Z), new(a.X, a.Y, b.Z), Vector3.Down, ebene, f); }
        Viereck(new(a.X, a.Y, b.Z), new(b.X, a.Y, b.Z), b, new(a.X, b.Y, b.Z), Vector3.Back, ebene, f);
        Viereck(a, new(b.X, a.Y, a.Z), new(b.X, b.Y, a.Z), new(a.X, b.Y, a.Z), Vector3.Forward, ebene, f);
        Viereck(new(b.X, a.Y, a.Z), new(b.X, a.Y, b.Z), b, new(b.X, b.Y, a.Z), Vector3.Right, ebene, f);
        Viereck(a, new(a.X, a.Y, b.Z), new(a.X, b.Y, b.Z), new(a.X, b.Y, a.Z), Vector3.Left, ebene, f);
    }

    /// <summary>Stehendes Rohr mit Deckel.</summary>
    public void Rohr(Vector3 fuss, float r0, float r1, float hoch, int seiten, int ebene, Color f, bool schraeg = false)
    {
        Vector3 P(int i, float r, float y) => fuss + new Vector3(MathF.Cos(i * MathF.Tau / seiten) * r, y + (schraeg && y > 0 ? MathF.Sin((i * 2.4f) + fuss.X) * 0.12f : 0), MathF.Sin(i * MathF.Tau / seiten) * r);
        Vector3 N(int i) => new(MathF.Cos(i * MathF.Tau / seiten), 0, MathF.Sin(i * MathF.Tau / seiten));
        var um = MathF.Tau * MathF.Max(r0, r1) * Mass[ebene];
        // ganze Zahl Steine rundherum, damit keine Naht entsteht
        um = MathF.Max(0.25f, MathF.Round(um * 4) / 4);
        for (var i = 0; i < seiten; i++)
        {
            void E(int k, float r, float y) => Ecke(P(k, r, y), N(k), new Vector2(-(float)k / seiten * um, -y * Mass[ebene]), new Vector3(MathF.Sin(k * MathF.Tau / seiten), 0, -MathF.Cos(k * MathF.Tau / seiten)), ebene, f);
            E(i, r0, 0); E(i + 1, r1, hoch); E(i, r1, hoch);
            E(i, r0, 0); E(i + 1, r0, 0); E(i + 1, r1, hoch);
            Dreieck(fuss + new Vector3(0, hoch, 0), P(i, r1, hoch), P(i + 1, r1, hoch), Vector3.Up, ebene, f, f, f);
        }
    }

    /// <summary>Fertiges Bauteil (Farbe in den Ecken) dazulegen.</summary>
    public void Teil(Mesh netz, Transform3D lage, float hell = 1, float leuchtet = 0, Color? stein = null)
    {
        var a = netz.SurfaceGetArrays(0);
        var (p, n, f) = ((Vector3[])a[(int)Mesh.ArrayType.Vertex], (Vector3[])a[(int)Mesh.ArrayType.Normal], (Color[])a[(int)Mesh.ArrayType.Color]);
        var folge = a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? Enumerable.Range(0, p.Length) : (int[])a[(int)Mesh.ArrayType.Index];
        foreach (var i in folge)
        {
            var c = f[i].SrgbToLinear() * hell;
            // Steinteile stammen aus der alten, blaueren Fassung: ihre Helligkeit bleibt, der Ton kommt vom Stein dieser Halle
            if (stein is { } s) { c = s.SrgbToLinear() * (0.8f + (1.2f * f[i].Luminance)); }
            c.A = leuchtet;
            var r = (lage.Basis * n[i]).Normalized();
            Ecke(lage * p[i], r, Vector2.Zero, MathF.Abs(r.Y) > 0.7f ? Vector3.Right : Vector3.Up.Cross(r).Normalized(), Farbig, c);
        }
    }

    public ArrayMesh Fertig()
    {
        var a = new Godot.Collections.Array();
        a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex] = _p.ToArray();
        a[(int)Mesh.ArrayType.Normal] = _n.ToArray();
        a[(int)Mesh.ArrayType.Tangent] = _t.ToArray();
        a[(int)Mesh.ArrayType.Color] = _f.ToArray();
        a[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
        a[(int)Mesh.ArrayType.TexUV2] = _ebene.ToArray();
        var m = new ArrayMesh();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        return m;
    }
}

/// <summary>Baut die Halle aus <see cref="WachtRaum"/>: hinten und links hohe Mauern mit Spitzboegen, vorn nur eine niedrige, damit die Kamera hineinsieht.</summary>
public static class WachtHalle
{
    private const float Hoch = 3.3f, Dick = 0.55f, Tritt = 0.45f;

    /// <summary>Boden und alles Feste als zwei Netze: gezeichnet wird beides in einem, Schatten wirft nur das Feste; die Saeulen noch einmal allein fuer das Licht der Laterne.</summary>
    public static (ArrayMesh Bild, ArrayMesh Schatten, ArrayMesh Saeulen) Bauen(WachtRaum r, Func<string, Mesh> teile)
    {
        var (bild, schatten) = (new WachtNetz(), new WachtNetz());
        var weiss = new Color(1, 1, 1, 0);
        Boden(bild, r);
        foreach (var n in new[] { bild, schatten })
        {
            // hintere Mauer: laengs x, sieht nach +z; linke Mauer: laengs z, sieht nach +x
            Mauer(n, r.Breite, r.BoegenHinten, (u, v, t) => new Vector3(u, v, -t), 1, n == bild);
            Mauer(n, r.Tiefe, r.BoegenLinks, (u, v, t) => new Vector3(-t, v, u), 2, n == bild);
            n.Quader(new Vector3(-Dick, 0, -Dick), new Vector3(0, Hoch + 0.25f, 0), WachtNetz.Mauer, weiss);
            var f = n == bild ? weiss : Colors.White;
            // vordere Bruestung
            n.Quader(new Vector3(r.Breite, 0, 0), new Vector3(r.Breite + 0.5f, 0.42f, r.Tiefe + 0.5f), WachtNetz.Mauer, f);
            n.Quader(new Vector3(-Dick, 0, r.Tiefe), new Vector3(r.Breite, 0.42f, r.Tiefe + 0.5f), WachtNetz.Mauer, f);
            foreach (var s in r.Saeulen) { Saeule(n, new Vector3(s.Ort[0], 0, s.Ort[1]), s.Hoch); }
            foreach (var d in r.Dinge) { n.Teil(teile(d.Teil), new Transform3D(new Basis(Vector3.Up, d.Drehung).Scaled(Vector3.One * d.Groesse), new Vector3(d.Ort[0], 0, d.Ort[1])), 1, 0, new Color("8a7a6a")); }
            foreach (var q in r.Feuer) { n.Teil(teile("feuerschale"), new Transform3D(Basis.Identity, new Vector3(q[0], 0, q[1])), 0.9f); }
        }
        foreach (var q in r.Feuer) { bild.Teil(teile("glut"), new Transform3D(Basis.Identity, new Vector3(q[0], 0, q[1])), 1, 1); }
        foreach (var k in r.Kerzen)
        {
            var o = new Transform3D(new Basis(Vector3.Up, k[0] * 3).Scaled(Vector3.One * 1.4f), new Vector3(k[0], 0, k[1]));
            bild.Teil(teile("kerzen"), o);
            bild.Teil(teile("kerzen_licht"), o, 1, 1);
        }
        var saeulen = new WachtNetz();
        foreach (var s in r.Saeulen) { Saeule(saeulen, new Vector3(s.Ort[0], 0, s.Ort[1]), s.Hoch); }
        return (bild.Fertig(), schatten.Fertig(), saeulen.Fertig());
    }

    private static void Boden(WachtNetz n, WachtRaum r)
    {
        // draussen laeuft der Boden weiter und verschwindet im Dunkeln
        const float Aussen = 9;
        float[] xs = [-Dick, r.Breite + 0.5f, r.Breite + Aussen], zs = [-Dick, r.Tiefe + 0.5f, r.Tiefe + Aussen];
        Color Hell(float x, float z) { var h = x > r.Breite + 1 || z > r.Tiefe + 1 ? 0f : x > r.Breite || z > r.Tiefe ? 0.42f : 1f; return new Color(h, h, h, 0); }
        for (var i = 0; i < 2; i++)
        {
            for (var k = 0; k < 2; k++)
            {
                var (a, b, c, d) = (new Vector3(xs[i], 0, zs[k]), new Vector3(xs[i + 1], 0, zs[k]), new Vector3(xs[i + 1], 0, zs[k + 1]), new Vector3(xs[i], 0, zs[k + 1]));
                if (i + k == 0) { n.Viereck(a, b, c, d, Vector3.Up, WachtNetz.Boden, new Color(1, 1, 1, 0)); }
                else { n.Viereck(a, b, c, d, Vector3.Up, WachtNetz.Boden, Hell(a.X, a.Z), Hell(b.X, b.Z), Hell(c.X, c.Z), Hell(d.X, d.Z)); }
            }
        }
    }

    private static void Saeule(WachtNetz n, Vector3 o, float hoch)
    {
        var (hell, stein) = (new Color(1, 1, 1, 0), new Color(0.95f, 0.95f, 0.95f, 0));
        n.Quader(o + new Vector3(-0.48f, 0, -0.48f), o + new Vector3(0.48f, 0.3f, 0.48f), WachtNetz.Rahmen, stein);
        n.Rohr(o + new Vector3(0, 0.3f, 0), 0.46f, 0.40f, 0.14f, 10, WachtNetz.Rahmen, stein);
        var ganz = hoch > 2;
        n.Rohr(o + new Vector3(0, 0.44f, 0), 0.35f, 0.31f, hoch, 12, WachtNetz.Mauer, hell, !ganz);
        if (!ganz) { return; }
        n.Rohr(o + new Vector3(0, 0.44f + hoch, 0), 0.34f, 0.50f, 0.3f, 10, WachtNetz.Rahmen, stein);
        n.Quader(o + new Vector3(-0.5f, 0.74f + hoch, -0.5f), o + new Vector3(0.5f, 0.92f + hoch, 0.5f), WachtNetz.Rahmen, stein, true);
    }

    /// <summary>Hoehe eines Spitzbogens bei <paramref name="x"/> von seiner Mitte aus.</summary>
    private static float Bogenhoehe(float x, float breite, float hoch)
    {
        var a = Math.Clamp(MathF.Abs(x) / (breite / 2), 0, 1);
        var ansatz = hoch - (breite * 0.85f);
        // zwei Kreisboegen, die sich oben treffen
        return ansatz + ((hoch - ansatz) * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((a + 0.35f) / 1.35f, 2))) / MathF.Sqrt(1 - MathF.Pow(0.35f / 1.35f, 2)));
    }

    private static void Mauer(WachtNetz n, float lang, WachtRaum.Bogen[] boegen, Func<float, float, float, Vector3> ort, int zufall, bool bild)
    {
        var w = new Random(zufall);
        var hell = new Color(1, 1, 1, 0);
        var (vorn, oben) = ((ort(0, 0, -1) - ort(0, 0, 0)).Normalized(), Vector3.Up);
        var laengs = (ort(1, 0, 0) - ort(0, 0, 0)).Normalized();
        // verwitterte Oberkante in Stufen
        var krone = new float[(int)(lang / Tritt) + 2];
        for (var i = 0; i < krone.Length; i++) { krone[i] = Hoch + ((w.NextSingle() - 0.5f) * 0.3f); }
        float Krone(float u) => krone[(int)(u / Tritt)];
        const int Teile = 9;
        var stellen = Enumerable.Range(0, krone.Length).Select(i => MathF.Min(lang, i * Tritt)).Concat(boegen.SelectMany(b => Enumerable.Range(0, (2 * Teile) + 1).Select(i => b.Bei + (b.Breite / 2 * ((float)i / Teile - 1))))).Order().ToList();
        for (var i = 0; i + 1 < stellen.Count; i++)
        {
            var (a, b) = (stellen[i], stellen[i + 1]);
            if (b - a < 1e-3f) { continue; }
            var mitte = (a + b) / 2;
            var h = Krone(mitte);
            void Vorn(float a0, float b0, float a1, float b1) => n.Viereck(ort(a, a0, 0), ort(b, b0, 0), ort(b, b1, 0), ort(a, a1, 0), vorn, WachtNetz.Mauer, hell);
            n.Viereck(ort(a, h, 0), ort(b, h, 0), ort(b, h, Dick), ort(a, h, Dick), oben, WachtNetz.Mauer, hell);
            if (i > 0 && MathF.Abs(Krone((stellen[i - 1] + a) / 2) - h) is > 0.001f)
            {
                var davor = Krone((stellen[i - 1] + a) / 2);
                n.Viereck(ort(a, MathF.Min(h, davor), 0), ort(a, MathF.Max(h, davor), 0), ort(a, MathF.Max(h, davor), Dick), ort(a, MathF.Min(h, davor), Dick), h > davor ? -laengs : laengs, WachtNetz.Mauer, hell);
            }
            if (boegen.FirstOrDefault(o => MathF.Abs(mitte - o.Bei) < o.Breite / 2) is not { } bogen) { Vorn(0, 0, h, h); continue; }
            var (ha, hb) = (bogen.Ab + Bogenhoehe(a - bogen.Bei, bogen.Breite, bogen.Hoch), bogen.Ab + Bogenhoehe(b - bogen.Bei, bogen.Breite, bogen.Hoch));
            if (bogen.Ab > 0) { Vorn(0, 0, bogen.Ab, bogen.Ab); n.Viereck(ort(a, bogen.Ab, 0), ort(b, bogen.Ab, 0), ort(b, bogen.Ab, Dick), ort(a, bogen.Ab, Dick), oben, WachtNetz.Rahmen, hell); }
            Vorn(ha, hb, h, h);
            n.Viereck(ort(a, ha, 0), ort(b, hb, 0), ort(b, hb, Dick), ort(a, ha, Dick), (Vector3.Down + (laengs * MathF.Sign(bogen.Bei - mitte) * 0.4f)).Normalized(), WachtNetz.Rahmen, hell);
        }
        foreach (var o in boegen) { Rahmen(n, o, ort, vorn, laengs, bild); }
    }

    private static void Rahmen(WachtNetz n, WachtRaum.Bogen o, Func<float, float, float, Vector3> ort, Vector3 vorn, Vector3 laengs, bool bild)
    {
        const int Teile = 9;
        const float Band = 0.17f, Vor = -0.09f;
        var stein = new Color(1, 1, 1, 0);
        var (l, r) = (o.Bei - (o.Breite / 2), o.Bei + (o.Breite / 2));
        // Laibung links und rechts
        var ansatz = o.Ab + Bogenhoehe(o.Breite / 2, o.Breite, o.Hoch);
        n.Viereck(ort(l, o.Ab, 0), ort(l, ansatz, 0), ort(l, ansatz, Dick), ort(l, o.Ab, Dick), laengs, WachtNetz.Rahmen, stein);
        n.Viereck(ort(r, o.Ab, 0), ort(r, ansatz, 0), ort(r, ansatz, Dick), ort(r, o.Ab, Dick), -laengs, WachtNetz.Rahmen, stein);
        if (!bild) { return; }
        // vorstehendes Steinband rundherum: innen und aussen als Linienzug
        var (innen, aussen) = (new List<Vector2>(), new List<Vector2>());
        void Punkt(float u, float v) { innen.Add(new(u, v)); }
        Punkt(l, o.Ab);
        for (var i = 0; i <= 2 * Teile; i++) { var u = o.Breite / 2 * (((float)i / Teile) - 1); Punkt(o.Bei + u, o.Ab + Bogenhoehe(u, o.Breite, o.Hoch)); }
        Punkt(r, o.Ab);
        for (var i = 0; i < innen.Count; i++)
        {
            var hin = (innen[Math.Min(i + 1, innen.Count - 1)] - innen[Math.Max(i - 1, 0)]).Normalized();
            aussen.Add(i == 0 ? new(l - Band, o.Ab) : i == innen.Count - 1 ? new(r + Band, o.Ab) : innen[i] + (new Vector2(-hin.Y, hin.X) * Band));
        }
        for (var i = 0; i + 1 < innen.Count; i++)
        {
            Vector3 P(Vector2 p, float t) => ort(p.X, p.Y, t);
            var (a, b, c, d) = (innen[i], innen[i + 1], aussen[i + 1], aussen[i]);
            if (a.DistanceTo(b) < 1e-3f) { continue; }
            n.Viereck(P(a, Vor), P(b, Vor), P(c, Vor), P(d, Vor), vorn, WachtNetz.Rahmen, stein);
            var raus = ((c + d) / 2) - ((a + b) / 2);
            var richtung = ((laengs * raus.X) + (Vector3.Up * raus.Y)).Normalized();
            n.Viereck(P(d, Vor), P(c, Vor), P(c, 0), P(d, 0), richtung, WachtNetz.Rahmen, stein);
            n.Viereck(P(a, Vor), P(b, Vor), P(b, 0), P(a, 0), -richtung, WachtNetz.Rahmen, stein);
        }
        // was man durch die Oeffnung sieht: Nachthimmel, dunkler Gang oder die Glut des Tors
        var (unten, hoch) = o.Art switch
        {
            "glut" => (new Color(1.5f, 0.24f, 0.05f, 1), new Color(0.30f, 0.03f, 0.02f, 1)),
            "gang" => (new Color(0.012f, 0.014f, 0.02f, 1), new Color(0.004f, 0.005f, 0.008f, 1)),
            _ => (new Color(0.05f, 0.08f, 0.16f, 1), new Color(0.13f, 0.20f, 0.38f, 1)),
        };
        const float Weit = 0.35f;
        n.Viereck(ort(l - Weit, o.Ab - 0.1f, Dick + 0.02f), ort(r + Weit, o.Ab - 0.1f, Dick + 0.02f), ort(r + Weit, o.Ab + o.Hoch + 0.1f, Dick + 0.02f), ort(l - Weit, o.Ab + o.Hoch + 0.1f, Dick + 0.02f), vorn, WachtNetz.Farbig, unten, unten, hoch, hoch);
    }
}

/// <summary>Wege um Saeulen und Schutt mit Godots Navigation (NavigationServer3D), gebacken aus <see cref="WachtRaum.Kreise"/>.</summary>
public sealed class WachtWege : IWachtWege, IDisposable
{
    private const float Feld = 0.1f, Platz = 0.4f;
    private readonly Rid _karte, _gebiet;
    private readonly NavigationMesh _netz;

    public WachtWege(WachtRaum r)
    {
        _netz = new NavigationMesh { CellSize = Feld, CellHeight = 0.1f, AgentRadius = Platz, AgentHeight = 1.8f, AgentMaxClimb = 0.1f };
        var quelle = new NavigationMeshSourceGeometryData3D();
        var (b, t) = (r.Breite, r.Tiefe);
        quelle.AddFaces([new(0, 0, 0), new(b, 0, 0), new(b, 0, t), new(0, 0, 0), new(b, 0, t), new(0, 0, t)], Transform3D.Identity);
        foreach (var (ort, radius) in r.Kreise)
        {
            var ring = Enumerable.Range(0, 12).Select(i => new Vector3(ort.X + (MathF.Cos(i * MathF.Tau / 12) * radius * 1.03f), 0, ort.Y + (MathF.Sin(i * MathF.Tau / 12) * radius * 1.03f))).ToArray();
            quelle.AddProjectedObstruction(ring, -0.5f, 2.5f, false);
        }
        NavigationServer3D.BakeFromSourceGeometryData(_netz, quelle);
        _karte = NavigationServer3D.MapCreate();
        NavigationServer3D.MapSetCellSize(_karte, Feld);
        NavigationServer3D.MapSetCellHeight(_karte, 0.1f);
        NavigationServer3D.MapSetActive(_karte, true);
        _gebiet = NavigationServer3D.RegionCreate();
        NavigationServer3D.RegionSetUseAsyncIterations(_gebiet, false);
        NavigationServer3D.MapSetUseAsyncIterations(_karte, false);
        NavigationServer3D.RegionSetMap(_gebiet, _karte);
        NavigationServer3D.RegionSetNavigationMesh(_gebiet, _netz);
    }

    public int Flaechen => _netz.GetPolygonCount();

    public IReadOnlyList<NVec> Weg(NVec von, NVec nach)
    {
        var p = NavigationServer3D.MapGetPath(_karte, new Vector3(von.X, 0, von.Y), new Vector3(nach.X, 0, nach.Y), true);
        return [.. p.Skip(1).Select(q => new NVec(q.X, q.Z))];
    }

    public void Dispose()
    {
        NavigationServer3D.FreeRid(_gebiet);
        NavigationServer3D.FreeRid(_karte);
        _netz.Dispose();
    }
}
