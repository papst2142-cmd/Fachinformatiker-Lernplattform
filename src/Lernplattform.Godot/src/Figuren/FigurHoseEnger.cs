// A 1.66.0 Teil 16 (Nico 17.12.2026 21:36 MEZ, Entwurf B "Hosenanzug wirkt wie Arbeitskleidung, Hose zu weit"; Nico: "dann ist das ein
// perfekter Stand, an dem wir uns orientieren"): die Hose des Frau-Hosenanzugs wird beim Bau fest enger, genau wie im Entwurf
// (project-files a166_teil15/entwurf_hosenanzug, NurLokalEntwurf.Schmal): ab Mitte Oberschenkel zum Knoechel weich (Smoothstep) bis
// Ziel 35 % schmaler, radial um die Bein-Achse (waagrecht), nie enger als die Haut des Beins im selben Abschnitt + 6 mm. Bund und
// Gesaess bleiben. Gerechnet in der Ruhehaltung des Skeletts (Entwurf: Bindraum der fertigen Netze, dort gleich der Ruhe), die
// Verschiebung geht ueber die Haeutung der Ecke zurueck in den Netzraum. Laeuft nur beim Bau, vor dem Anpasser.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

internal static class FigurHoseEnger
{
    /// <summary>Ziel: so viel schmaler (Anteil) am Knoechel (Entwurf B, Nico 21:36 MEZ).</summary>
    public const float Eng = 0.35f;

    /// <summary>Nie naeher an die Bein-Haut als dieser Abstand (m).</summary>
    public const float MindestZurHaut = 0.006f;

    /// <summary>Abschnitte laengs Mitte Oberschenkel (0) bis Fuss (1).</summary>
    private const int Stufen = 20;

    /// <summary>Welche Kleidung eine feste engere Hose bekommt.</summary>
    public static readonly IReadOnlySet<string> Kleidungen = new HashSet<string>(StringComparer.Ordinal) { "hosenanzug" };

    /// <summary>Schalter B2HOSEENG=aus = Stand vor Teil 16 (Hose wie die Quelle).</summary>
    public static bool An => System.Environment.GetEnvironmentVariable("B2HOSEENG") != "aus";

    private static bool Diag => System.Environment.GetEnvironmentVariable("B2HOSEENGDIAG") == "1";

    private readonly record struct Bein(Vector3 Oben, Vector3 Knie, Vector3 Fuss);

    public static void Enger(Skeleton3D sk, List<MeshInstance3D> outfit, MeshInstance3D koerper, string kleidung, Action<string> melde)
    {
        if (!An || !Kleidungen.Contains(kleidung)) { return; }
        Vector3 Kn(string n) => sk.GetBoneGlobalRest(sk.FindBone(n)).Origin;
        var beine = new[] { "l", "r" }.Select(s => new Bein((Kn("thigh_" + s) + Kn("calf_" + s)) / 2f, Kn("calf_" + s), Kn("foot_" + s))).ToArray();
        var hautR = new float[2, Stufen + 1, Sektoren];
        var diag = new Dictionary<(int, int), string>();
        foreach (var h in FigurNetz.HautVon(sk, koerper, null))
        {
            var p = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
            foreach (var v in h.Punkte)
            {
                // nur Bein-Haut (sonst zaehlen die herabhaengenden Haende neben dem Oberschenkel als Bein-Radius)
                var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]).ToString();
                if (!bn.StartsWith("thigh", StringComparison.Ordinal) && !bn.StartsWith("calf", StringComparison.Ordinal)
                    && !bn.StartsWith("foot", StringComparison.Ordinal)) { continue; }
                var (bi, t, r) = Lage(beine, p[v]);
                if (t is >= 0f and <= 1f)
                {
                    var j = (int)Math.Round(t * Stufen);
                    var se = Sektor(beine[bi], p[v]);
                    if (r > hautR[bi, j, se] && Diag) { diag[(bi, j)] = $"{bn} ({p[v].X:0.000},{p[v].Y:0.000},{p[v].Z:0.000})"; }
                    hautR[bi, j, se] = Math.Max(hautR[bi, j, se], r);
                }
            }
        }
        // A 1.68.0 Teil 17 (Fund Pruefbilder 4, a166_teil16/hose_eng_bilder/2_beine_zoom: Stufe/Knick in der Aussenkante auf Kniehoehe):
        // die Grenze folgte der Haut je Abschnitt (gerundet auf 20 Stufen) und zeichnete Knie und Wade nach. Jetzt faellt die Hose wie Stoff:
        // je Richtung ist die Grenze nach unten nie breiter als darueber (Huelle von unten), zwischen den Stufen linear. B2HOSEHUELLE=aus = Stand Teil 16.
        if (HuelleAn)
        {
            for (var bi = 0; bi < 2; bi++)
            {
                for (var se = 0; se < Sektoren; se++)
                {
                    for (var j = Stufen - 1; j >= 0; j--) { hautR[bi, j, se] = Math.Max(hautR[bi, j, se], hautR[bi, j + 1, se]); }
                }
            }
        }
        melde("  hose enger haut-radius mm (je 2 stufen, links): " + string.Join(" ", Enumerable.Range(0, (Stufen / 2) + 1).Select(i => (Enumerable.Range(0, Sektoren).Max(q => hautR[0, i * 2, q]) * 1000).ToString("0", CultureInfo.InvariantCulture))));
        if (Diag)
        {
            melde(string.Create(CultureInfo.InvariantCulture, $"  hose enger beine oben {beine[0].Oben} knie {beine[0].Knie} fuss {beine[0].Fuss} | {beine[1].Oben} {beine[1].Knie} {beine[1].Fuss}"));
            foreach (var ((b, j), w) in diag.OrderBy(x => x.Key)) { melde(string.Create(CultureInfo.InvariantCulture, $"  hose enger diag bein {b} stufe {j} r je sektor mm {string.Join("/", Enumerable.Range(0, Sektoren).Select(q => (hautR[b, j, q] * 1000).ToString("0", CultureInfo.InvariantCulture)))}: {w}")); }
        }
        foreach (var o in outfit.Where(m => m.Name.ToString().EndsWith("_Hose", StringComparison.Ordinal)))
        {
            var knickVorher = Knick(sk, o);
            var hs = FigurNetz.HautVon(sk, o, null);
            var neu = new ArrayMesh();
            var (geaendert, geklemmt, maxMm) = (0, 0, 0f);
            for (var k = 0; k < hs.Count; k++)
            {
                var h = hs[k];
                var ar = o.Mesh.SurfaceGetArrays(k);
                var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var p = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
                var tr = new Transform3D[h.Knochen.Length];
                for (var j = 0; j < tr.Length; j++) { tr[j] = sk.GetBoneGlobalRest(h.Knochen[j]) * h.Bind[j]; }
                foreach (var v in h.Punkte)
                {
                    var (bi, t, r) = Lage(beine, p[v]);
                    if (t <= 0f || t > 1.15f) { continue; }
                    var tt = Math.Min(t, 1f);
                    var s = 1f - (Eng * tt * tt * (3f - (2f * tt)));
                    // Haut im selben Abschnitt UND in derselben Richtung um die Achse (Wade hinten steht 11 cm vom Knochen ab, Schienbein vorn
                    // 3-4 cm: der groesste Radius des Rings allein liesse vorn nichts enger werden)
                    var min = (HuelleAn ? HautRadiusLinear(hautR, bi, tt, Sektor(beine[bi], p[v])) : HautRadius(hautR, bi, (int)Math.Round(tt * Stufen), Sektor(beine[bi], p[v]))) + MindestZurHaut;
                    var rn = Math.Max(r * s, Math.Min(r, min));
                    if (rn > (r * s) + 1e-5f) { geklemmt++; }
                    var achse = Achse(beine[bi], p[v]);
                    var rad = p[v] - achse;
                    rad.Y = 0f;
                    if (rad.Length() < 1e-6f || r < 1e-6f) { continue; }
                    var weg = rad * ((rn / r) - 1f);
                    vv[v] += FigurNetz.Blend(tr, h, v).Basis.Inverse() * weg;
                    maxMm = Math.Max(maxMm, weg.Length() * 1000f);
                    geaendert++;
                }
                ar[(int)Mesh.ArrayType.Vertex] = vv;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(o.Mesh, k, h.St));
                neu.SurfaceSetMaterial(k, o.GetActiveMaterial(k));
            }
            neu.ResourceName = o.Mesh.ResourceName;
            o.Mesh = neu;
            melde(string.Create(CultureInfo.InvariantCulture, $"  hose enger knick {kleidung} {o.Name}: quelle {knickVorher.Mm * 1000f:0.0} mm ({knickVorher.Wo}), eng {Knick(sk, o).Mm * 1000f:0.0} mm ({Knick(sk, o).Wo}) (huelle {(HuelleAn ? "an" : "aus")})"));
            melde(string.Create(CultureInfo.InvariantCulture,
                $"  hose enger {kleidung} {o.Name}: eng {Eng:0.00}, ecken {geaendert}, an der haut begrenzt {geklemmt}, hoechstens {maxMm:0.0} mm"));
        }
    }

    // naechster Punkt der Bein-Achse (Mitte Oberschenkel -> Knie -> Fuss), Lage t (0 = Mitte Oberschenkel, 1 = Fuss), waagrechter Abstand
    private static (int Bein, float T, float R) Lage(Bein[] beine, Vector3 v)
    {
        var best = (0, -1f, float.MaxValue);
        for (var b = 0; b < beine.Length; b++)
        {
            var (o, kn, f) = (beine[b].Oben, beine[b].Knie, beine[b].Fuss);
            var h = v.Y;
            if (h > o.Y + 0.05f) { continue; }
            float t;
            Vector3 p;
            if (h >= kn.Y) { var u = (o.Y - h) / (o.Y - kn.Y); p = o.Lerp(kn, u); t = u * 0.5f; }
            else { var u = (kn.Y - h) / (kn.Y - f.Y); p = kn.Lerp(f, Math.Min(u, 1.3f)); t = 0.5f + (u * 0.5f); }
            var d = new Vector2(v.X - p.X, v.Z - p.Z).Length();
            if (d < best.Item3) { best = (b, t, d); }
        }
        return best;
    }

    /// <summary>Richtungen um die Bein-Achse (waagrecht), je 360/Sektoren Grad.</summary>
    private const int Sektoren = 16;

    private static int Sektor(Bein b, Vector3 v)
    {
        var a = Achse(b, v);
        var w = MathF.Atan2(v.Z - a.Z, v.X - a.X);
        var s = (int)MathF.Floor((w + MathF.PI) / (2f * MathF.PI) * Sektoren);
        return Math.Clamp(s, 0, Sektoren - 1);
    }

    /// <summary>Haut-Radius in Richtung s, mit den Nachbarrichtungen (die Haut zwischen zwei Sektoren-Mitten zaehlt fuer beide).</summary>
    private static float HautRadius(float[,,] h, int b, int j, int s)
        => Math.Max(h[b, j, s], Math.Max(h[b, j, (s + 1) % Sektoren], h[b, j, (s + Sektoren - 1) % Sektoren]));

    /// <summary>Schalter B2HOSEHUELLE=aus = Grenze wie Teil 16 (je Stufe gerundet, folgt Knie und Wade).</summary>
    public static bool HuelleAn => System.Environment.GetEnvironmentVariable("B2HOSEHUELLE") != "aus";

    private static float HautRadiusLinear(float[,,] h, int b, float t, int s)
    {
        var x = Math.Clamp(t, 0f, 1f) * Stufen;
        var j0 = Math.Min((int)MathF.Floor(x), Stufen - 1);
        var f = x - j0;
        return (HautRadius(h, b, j0, s) * (1f - f)) + (HautRadius(h, b, j0 + 1, s) * f);
    }

    /// <summary>Knick-Mass (Umriss von vorn wie im Fund-Bild): je Bein die aeussere und innere x-Kante der Hose je 1 cm Hoehe (Ruhe) von
    /// 3 cm ueber dem Fuss bis 12 cm ueber das Knie; groesste |zweite Differenz| bei 3 cm Abstand (m) und ihre Hoehe.</summary>
    public static (float Mm, string Wo) Knick(Skeleton3D sk, MeshInstance3D hose)
    {
        Vector3 Kn(string n) => sk.GetBoneGlobalRest(sk.FindBone(n)).Origin;
        var beine = new[] { "l", "r" }.Select(s => new Bein((Kn("thigh_" + s) + Kn("calf_" + s)) / 2f, Kn("calf_" + s), Kn("foot_" + s))).ToArray();
        var y0 = beine.Min(b => b.Fuss.Y) + 0.03f;
        // bis 12 cm ueber das Knie (darueber beginnen Gesaess und Schritt, deren Kanten keine Beinkanten sind)
        var n = (int)((beine.Min(b => b.Knie.Y) + 0.12f - y0) / 0.01f);
        var kante = new float[2, 2, n];
        for (var a = 0; a < 2; a++) { for (var b = 0; b < 2; b++) { for (var q = 0; q < n; q++) { kante[a, b, q] = float.NaN; } } }
        foreach (var h in FigurNetz.HautVon(sk, hose, null))
        {
            var p = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
            foreach (var v in h.Punkte)
            {
                var q = (int)MathF.Round((p[v].Y - y0) / 0.01f);
                if (q < 0 || q >= n) { continue; }
                var bi = MathF.Abs(p[v].X - beine[0].Knie.X) < MathF.Abs(p[v].X - beine[1].Knie.X) ? 0 : 1;
                var aussenSeite = MathF.Sign(beine[bi].Knie.X - ((beine[0].Knie.X + beine[1].Knie.X) / 2f));
                var x = (p[v].X - beine[bi].Knie.X) * aussenSeite;
                kante[bi, 0, q] = float.IsNaN(kante[bi, 0, q]) ? x : MathF.Max(kante[bi, 0, q], x);
                kante[bi, 1, q] = float.IsNaN(kante[bi, 1, q]) ? x : MathF.Min(kante[bi, 1, q], x);
            }
        }
        var (max, wo) = (0f, "-");
        for (var bi = 0; bi < 2; bi++)
        {
            for (var k = 0; k < 2; k++)
            {
                for (var q = 3; q + 3 < n; q++)
                {
                    var d = MathF.Abs(kante[bi, k, q - 3] - (2f * kante[bi, k, q]) + kante[bi, k, q + 3]);
                    if (d > max) { (max, wo) = (d, string.Create(CultureInfo.InvariantCulture, $"bein {bi} {(k == 0 ? "aussen" : "innen")} {y0 + (q * 0.01f):0.00} m")); }
                }
            }
        }
        return (max, wo);
    }

    private static Vector3 Achse(Bein b, Vector3 v)
    {
        var h = v.Y;
        if (h >= b.Knie.Y) { return b.Oben.Lerp(b.Knie, Math.Clamp((b.Oben.Y - h) / (b.Oben.Y - b.Knie.Y), 0f, 1f)); }
        return b.Knie.Lerp(b.Fuss, Math.Clamp((b.Knie.Y - h) / (b.Knie.Y - b.Fuss.Y), 0f, 1.3f));
    }
}
