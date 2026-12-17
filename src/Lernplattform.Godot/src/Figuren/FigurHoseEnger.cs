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
            // Gegenprobe Knick: dieselbe Hose mit der Grenze je Ecke wie bis Teil 16 (nur gemessen, nicht verbaut)
            var alt = new ArrayMesh();
            var (geaendert, geklemmt, maxMm) = (0, 0, 0f);
            var (minHaut, unterMindest, inHaut) = (float.MaxValue, 0, 0);
            // A 1.68.0 Teil 17 (Fund Pruefbilder 4: Knick in der Aussenkante am Knie): je Bein, Hoehe und Richtung ein Faktor, so klein wie
            // Ziel und Haut es erlauben, dann laengs mit einer Huelle ueber +-3 Stufen (Maximum) und danach laengs und um das Bein gemittelt
            // (5 Stufen x 3 Richtungen): der Umriss bleibt glatt wie die Quelle und folgt nicht mehr Knie und Wade. Bis Teil 16 hatte jede Ecke ihre eigene
            // harte Grenze an der Haut. Ein Faktor je Hoehe fuer den ganzen Umfang (erster Versuch t17d) war zu weit: die engste Richtung
            // (Wade hinten) hielt den ganzen Ring fest, die Hose wurde nur 8,7 mm enger. B2HOSEHUELLE=aus = Stand Teil 16.
            var faktor = new float[2, Stufen + 1, Sektoren];
            if (HuelleAn)
            {
                var noetig = new float[2, Stufen + 1, Sektoren];
                foreach (var h in hs)
                {
                    var p = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
                    foreach (var v in h.Punkte)
                    {
                        var (bi, t, r) = Lage(beine, p[v]);
                        if (t <= 0f || t > 1.15f || r < 1e-6f) { continue; }
                        var tt = Math.Min(t, 1f);
                        var j = (int)Math.Round(tt * Stufen);
                        var q = Sektor(beine[bi], p[v]);
                        var min = HautRadius(hautR, bi, j, q) + MindestZurHaut;
                        noetig[bi, j, q] = Math.Max(noetig[bi, j, q], Math.Min(1f, min / r));
                    }
                }
                // Nachbarzellen mitnehmen: eine Ecke wird zwischen vier Zellen gemischt, keine davon darf unter ihrer Grenze liegen
                // (t17i ohne das: 14 Ecken bis 1,4 mm in der Haut)
                var weit = new float[2, Stufen + 1, Sektoren];
                for (var bi = 0; bi < 2; bi++)
                {
                    for (var j = 0; j <= Stufen; j++)
                    {
                        for (var q = 0; q < Sektoren; q++)
                        {
                            for (var a = -1; a <= 1; a++)
                            {
                                // nur laengs (t17j auch um das Bein: die Wade hinten hielt die Seiten weit, Hose kaum enger)
                                weit[bi, j, q] = Math.Max(weit[bi, j, q], noetig[bi, Math.Clamp(j + a, 0, Stufen), q]);
                            }
                        }
                    }
                }
                noetig = weit;
                for (var bi = 0; bi < 2; bi++)
                {
                    var huelle = new float[Stufen + 1, Sektoren];
                    for (var j = 0; j <= Stufen; j++)
                    {
                        for (var q = 0; q < Sektoren; q++)
                        {
                            for (var w = -3; w <= 3; w++)
                            {
                                var jj = Math.Clamp(j + w, 0, Stufen);
                                var tt = (float)jj / Stufen;
                                var roh = Math.Max(1f - (Eng * tt * tt * (3f - (2f * tt))), noetig[bi, jj, q]);
                                huelle[j, q] = Math.Max(huelle[j, q], roh);
                            }
                        }
                    }
                    for (var j = 0; j <= Stufen; j++)
                    {
                        for (var q = 0; q < Sektoren; q++)
                        {
                            var summe = 0f;
                            for (var a = -2; a <= 2; a++)
                            {
                                for (var c = -1; c <= 1; c++) { summe += huelle[Math.Clamp(j + a, 0, Stufen), (q + c + Sektoren) % Sektoren]; }
                            }
                            // nie enger als die Huelle selbst erlaubt (Mittel kann unter die Haut-Grenze eines Nachbarn ziehen)
                            faktor[bi, j, q] = Math.Max(summe / 15f, noetig[bi, j, q]);
                        }
                    }
                }
                melde("  hose enger faktor mittel je 2 stufen (links): " + string.Join(" ", Enumerable.Range(0, (Stufen / 2) + 1).Select(i => Enumerable.Range(0, Sektoren).Average(q => faktor[0, i * 2, q]).ToString("0.00", CultureInfo.InvariantCulture))));
            }
            for (var k = 0; k < hs.Count; k++)
            {
                var h = hs[k];
                var ar = o.Mesh.SurfaceGetArrays(k);
                var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var vvAlt = (Vector3[])vv.Clone();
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
                    var minAlt = HautRadius(hautR, bi, (int)Math.Round(tt * Stufen), Sektor(beine[bi], p[v])) + MindestZurHaut;
                    var rnAlt = Math.Max(r * s, Math.Min(r, minAlt));
                    float rn;
                    if (HuelleAn)
                    {
                        var x = tt * Stufen;
                        var j0 = Math.Min((int)MathF.Floor(x), Stufen - 1);
                        var y = SektorLage(beine[bi], p[v]);
                        var q0 = (int)MathF.Floor(y);
                        var (fx, fy) = (x - j0, y - q0);
                        var (qa, qb) = (((q0 % Sektoren) + Sektoren) % Sektoren, (((q0 + 1) % Sektoren) + Sektoren) % Sektoren);
                        var f0 = (faktor[bi, j0, qa] * (1f - fy)) + (faktor[bi, j0, qb] * fy);
                        var f1 = (faktor[bi, j0 + 1, qa] * (1f - fy)) + (faktor[bi, j0 + 1, qb] * fy);
                        // Keine harte Grenze je Ecke mehr (t17h: sie war die Ursache des Rest-Knicks 8 mm aussen am Knie; ohne sie 2,5-3,3 mm wie
                        // die Quelle). Der Faktor jeder Zelle liegt schon ueber der Haut-Grenze ihrer Ecken; die Zeile "haut-abstand" belegt es.
                        rn = r * ((f0 * (1f - fx)) + (f1 * fx));
                        var hautHier = hautR[bi, (int)Math.Round(tt * Stufen), Sektor(beine[bi], p[v])];
                        if (hautHier > 0f)
                        {
                            minHaut = Math.Min(minHaut, rn - hautHier);
                            if (rn < hautHier + MindestZurHaut) { unterMindest++; }
                            if (rn < Math.Min(r, hautHier)) { inHaut++; }
                        }
                    }
                    else { rn = rnAlt; }
                    if (rn > (r * s) + 1e-5f) { geklemmt++; }
                    var achse = Achse(beine[bi], p[v]);
                    var rad = p[v] - achse;
                    rad.Y = 0f;
                    if (rad.Length() < 1e-6f || r < 1e-6f) { continue; }
                    var weg = rad * ((rn / r) - 1f);
                    var zurueck = FigurNetz.Blend(tr, h, v).Basis.Inverse();
                    vv[v] += zurueck * weg;
                    vvAlt[v] += zurueck * (rad * ((rnAlt / r) - 1f));
                    maxMm = Math.Max(maxMm, weg.Length() * 1000f);
                    geaendert++;
                }
                ar[(int)Mesh.ArrayType.Vertex] = vvAlt;
                alt.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(o.Mesh, k, h.St));
                ar[(int)Mesh.ArrayType.Vertex] = vv;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(o.Mesh, k, h.St));
                neu.SurfaceSetMaterial(k, o.GetActiveMaterial(k));
            }
            neu.ResourceName = o.Mesh.ResourceName;
            o.Mesh = neu;
            if (HuelleAn) { melde(string.Create(CultureInfo.InvariantCulture, $"  hose enger haut-abstand {kleidung} {o.Name}: kleinster {minHaut * 1000f:0.0} mm, unter {MindestZurHaut * 1000f:0} mm {unterMindest} ecken, in der haut {inHaut} ecken (nur wo die Quelle ausserhalb lag)")); }
            var (kq, ke, kg) = (knickVorher, Knick(sk, neu, o.Skin), Knick(sk, alt, o.Skin));
            melde(string.Create(CultureInfo.InvariantCulture, $"  hose enger knick {kleidung} {o.Name}: quelle {kq.Mm * 1000f:0.0} mm ({kq.Wo}), eng {ke.Mm * 1000f:0.0} mm ({ke.Wo}) (huelle {(HuelleAn ? "an" : "aus")})"));
            melde("  " + KnickZeile(kleidung, kq.Mm, ke.Mm, kg.Mm));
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

    /// <summary>Lage um die Bein-Achse in Sektoren, bezogen auf die Sektor-Mitten (0 = Mitte von Sektor 0), fuer weiche Uebergaenge.</summary>
    private static float SektorLage(Bein b, Vector3 v)
    {
        var a = Achse(b, v);
        var w = MathF.Atan2(v.Z - a.Z, v.X - a.X);
        return ((w + MathF.PI) / (2f * MathF.PI) * Sektoren) - 0.5f;
    }

    /// <summary>Haut-Radius in Richtung s, mit den Nachbarrichtungen (die Haut zwischen zwei Sektoren-Mitten zaehlt fuer beide).</summary>
    private static float HautRadius(float[,,] h, int b, int j, int s)
        => Math.Max(h[b, j, s], Math.Max(h[b, j, (s + 1) % Sektoren], h[b, j, (s + Sektoren - 1) % Sektoren]));

    /// <summary>Schalter B2HOSEHUELLE=aus = Grenze wie Teil 16 (je Ecke an der Haut, folgt Knie und Wade); an = ein geglaetteter Faktor je Hoehe.</summary>
    public static bool HuelleAn => System.Environment.GetEnvironmentVariable("B2HOSEHUELLE") != "aus";

    /// <summary>Knick-Mass (Umriss von vorn wie im Fund-Bild): je Bein die aeussere und innere x-Kante der Hose je 1 cm Hoehe (Ruhe) von
    /// 3 cm ueber dem Fuss bis 12 cm ueber das Knie; groesste |zweite Differenz| bei 3 cm Abstand (m) und ihre Hoehe.</summary>
    public static (float Mm, string Wo) Knick(Skeleton3D sk, MeshInstance3D hose) => Knick(sk, hose.Mesh, hose.Skin);

    /// <summary>Pruefung "Knick im Hosen-Umriss" (A 1.68.0 Teil 17, Fund Pruefbilder 4 hose_eng_bilder): hoechstens KnickGrenzeMm; Gegenprobe =
    /// dieselbe Hose mit der Grenze je Ecke wie bis Teil 16 (dort 12-14 mm), muss ueber der Grenze liegen.</summary>
    public const float KnickGrenzeMm = 6.5f;

    public static string KnickZeile(string kleidung, float quelle, float eng, float gegen)
        => string.Create(CultureInfo.InvariantCulture,
            $"hose-knick {kleidung}: quelle {quelle * 1000f:0.0} mm, eng {eng * 1000f:0.0} mm, gegenprobe {gegen * 1000f:0.0} mm, grenze {KnickGrenzeMm:0.0} mm {(eng * 1000f <= KnickGrenzeMm && gegen * 1000f > KnickGrenzeMm ? "ok" : "ROT")}");

    public static (float Mm, string Wo) Knick(Skeleton3D sk, Mesh mesh, Skin skin)
    {
        Vector3 Kn(string n) => sk.GetBoneGlobalRest(sk.FindBone(n)).Origin;
        var beine = new[] { "l", "r" }.Select(s => new Bein((Kn("thigh_" + s) + Kn("calf_" + s)) / 2f, Kn("calf_" + s), Kn("foot_" + s))).ToArray();
        var y0 = beine.Min(b => b.Fuss.Y) + 0.03f;
        // bis 12 cm ueber das Knie (darueber beginnen Gesaess und Schritt, deren Kanten keine Beinkanten sind)
        var n = (int)((beine.Min(b => b.Knie.Y) + 0.12f - y0) / 0.01f);
        var kante = new float[2, 2, n];
        for (var a = 0; a < 2; a++) { for (var b = 0; b < 2; b++) { for (var q = 0; q < n; q++) { kante[a, b, q] = float.NaN; } } }
        // Schnitt jedes Dreiecks mit der Hoehe (die Quelle hat Ecken nur in Ringen; nach Ecken allein fehlten in manchen Hoehen die Kanten)
        foreach (var h in FigurNetz.HautVon(sk, mesh, skin, null))
        {
            var p = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
            for (var t = 0; t + 2 < h.Idx.Length; t += 3)
            {
                var d = new[] { p[h.Idx[t]], p[h.Idx[t + 1]], p[h.Idx[t + 2]] };
                var lo = (int)MathF.Ceiling((d.Min(x => x.Y) - y0) / 0.01f);
                var hi = (int)MathF.Floor((d.Max(x => x.Y) - y0) / 0.01f);
                for (var q = Math.Max(0, lo); q <= Math.Min(n - 1, hi); q++)
                {
                    var y = y0 + (q * 0.01f);
                    for (var e = 0; e < 3; e++)
                    {
                        var (a0, b0) = (d[e], d[(e + 1) % 3]);
                        if ((a0.Y - y) * (b0.Y - y) > 0f || MathF.Abs(b0.Y - a0.Y) < 1e-9f) { continue; }
                        var xs = a0.X + ((y - a0.Y) / (b0.Y - a0.Y) * (b0.X - a0.X));
                        var bi = MathF.Abs(xs - beine[0].Knie.X) < MathF.Abs(xs - beine[1].Knie.X) ? 0 : 1;
                        var aussenSeite = MathF.Sign(beine[bi].Knie.X - ((beine[0].Knie.X + beine[1].Knie.X) / 2f));
                        var x = (xs - beine[bi].Knie.X) * aussenSeite;
                        kante[bi, 0, q] = float.IsNaN(kante[bi, 0, q]) ? x : MathF.Max(kante[bi, 0, q], x);
                        kante[bi, 1, q] = float.IsNaN(kante[bi, 1, q]) ? x : MathF.Min(kante[bi, 1, q], x);
                    }
                }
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
        var oben = b.Oben.Lerp(b.Knie, Math.Clamp((b.Oben.Y - h) / (b.Oben.Y - b.Knie.Y), 0f, 1.5f));
        var unten = b.Knie.Lerp(b.Fuss, Math.Clamp((b.Knie.Y - h) / (b.Knie.Y - b.Fuss.Y), -0.5f, 1.3f));
        return h >= b.Knie.Y ? oben : unten;
    }
}
