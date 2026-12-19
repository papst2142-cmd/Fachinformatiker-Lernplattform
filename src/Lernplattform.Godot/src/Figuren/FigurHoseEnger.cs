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

    /// <summary>A 1.68.0 Teil 28 (Nico 19.12.2026 08:20 MEZ, Karte "Naeher an den Entwurf": "weniger Hautabstand an der Wade, mit
    /// Pruefung auf Durchstechen"). Befund: Entwurf C mass den Haut-Radius an der Haut, die nach dem Haut-Schnitt SICHTBAR bleibt (Wade
    /// unter der Hose ist weggeschnitten), der Bau bis Teil 27 an der ganzen Haut des Koerpers. Die Wade steht hinten und schraeg hinten
    /// bis 11 cm von der Achse ab; mit ihr als Grenze blieb die Hose an der Wade ~0,85 (3212 von 4598 Ecken an der Haut begrenzt), von
    /// vorn so breit wie die Wade selbst. Jetzt wie im Entwurf: Grenze = Haut, die mit der Hose der QUELLE geschnitten stehen bleibt
    /// (FigurHautKw, gleicher Schnitt wie spaeter im Bau), plus MindestZurHaut; die Haut wird danach mit derselben Quell-Hose geschnitten
    /// (Rueckgabe: Quell-Netze), damit unter der engeren Hose keine Wade stehen bleibt, die durchsticht. B2HOSEHAUTALT=an = Stand Teil 27.</summary>
    /// <summary>A 1.68.0 Teil 28 (Nico 11:43 MEZ): Mindestabstand der Hose ab Mitte Oberschenkel an der geschnittenen Haut (FigurBau);
    /// B2HOSEMINDESTALT=an = ganze Haut wie vorher.</summary>
    /// <summary>A 1.68.0 Teil 28: Hosenbein unter dem Knie hoechstens gerade Linie Knie-Saum (kein Wadenbuckel); B2HOSEGERADE=aus = vorher.</summary>
    public static bool GeradeAn => System.Environment.GetEnvironmentVariable("B2HOSEGERADE") != "aus";

    public static bool MindestNeu => System.Environment.GetEnvironmentVariable("B2HOSEMINDESTALT") != "an";

    /// <summary>Hoehe (m, Ruhehaltung) der Mitte des Oberschenkels, der hoeheren beider Beine (Beginn der Verengung).</summary>
    public static float MitteOberschenkel(Skeleton3D sk)
    {
        Vector3 Kn(string n) => sk.GetBoneGlobalRest(sk.FindBone(n)).Origin;
        return new[] { "l", "r" }.Max(s => (Kn("thigh_" + s).Y + Kn("calf_" + s).Y) / 2f);
    }

    public static bool HautAlt => System.Environment.GetEnvironmentVariable("B2HOSEHAUTALT") == "an";

    public static Dictionary<MeshInstance3D, Mesh> Enger(Skeleton3D sk, List<MeshInstance3D> outfit, MeshInstance3D koerper, string kleidung, bool strumpf, Action<string> melde)
    {
        var quelle = new Dictionary<MeshInstance3D, Mesh>();
        if (!An || !Kleidungen.Contains(kleidung)) { return quelle; }
        foreach (var o in outfit.Where(m => m.Name.ToString().EndsWith("_Hose", StringComparison.Ordinal))) { quelle[o] = o.Mesh; }
        var hautNetz = koerper.Mesh;
        if (!HautAlt)
        {
            (hautNetz, _) = FigurHautKw.Schneiden(sk, koerper, new FigurHautKw.Stoff(sk, outfit), false, strumpf);
            melde($"  hose enger grenze: sichtbare haut nach dem schnitt mit der quell-hose, dreiecke {FigurNetz.Dreiecke(koerper.Mesh)} -> {FigurNetz.Dreiecke(hautNetz)}");
        }
        Vector3 Kn(string n) => sk.GetBoneGlobalRest(sk.FindBone(n)).Origin;
        var beine = new[] { "l", "r" }.Select(s => new Bein((Kn("thigh_" + s) + Kn("calf_" + s)) / 2f, Kn("calf_" + s), Kn("foot_" + s))).ToArray();
        var diag = new Dictionary<(int, int), string>();
        float[,,] Radien(Mesh netz)
        {
            var rd = new float[2, Stufen + 1, Sektoren];
            foreach (var h in FigurNetz.HautVon(sk, netz, koerper.Skin, null))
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
                        if (r > rd[bi, j, se] && Diag) { diag[(bi, j)] = $"{bn} ({p[v].X:0.000},{p[v].Y:0.000},{p[v].Z:0.000})"; }
                        rd[bi, j, se] = Math.Max(rd[bi, j, se], r);
                    }
                }
            }
            return rd;
        }
        var hautR = Radien(hautNetz);
        // Gegenprobe Knick (Grenze je Ecke wie bis Teil 16) misst weiter an der ganzen Haut (sonst haette sie an der Wade keine Grenze mehr)
        var hautRVoll = HautAlt ? hautR : Radien(koerper.Mesh);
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
                var quellR = new float[2, Stufen + 1, Sektoren];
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
                        quellR[bi, j, q] = Math.Max(quellR[bi, j, q], r);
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
                            for (var w = -HuelleW; w <= HuelleW; w++)
                            {
                                var jj = Math.Clamp(j + w, 0, Stufen);
                                var tt = (float)jj / Stufen;
                                var roh = Math.Max(Ziel(tt), noetig[bi, jj, q]);
                                huelle[j, q] = Math.Max(huelle[j, q], roh);
                            }
                        }
                    }
                    if (SchliessenAn)
                    {
                        // A 1.68.0 Teil 22 (Fund Pruefbilder 4: Hose glatt nur -1/-7/-9/-18 % statt Entwurf B -17/-29/-26 %): die Huelle
                        // (Maximum ueber +-3 Stufen) allein ist eine Dehnung, sie macht jede Wade und jedes Knie 3 Stufen nach oben und unten
                        // breiter. Darum danach wieder das Minimum ueber +-3 Stufen (Schliessen): Luecken zwischen zwei Buckeln bleiben gefuellt
                        // (glatter Umriss), die Buckel selbst werden nicht breiter. Die Huelle liegt danach weiter ueber roh (nie in der Haut).
                        var zu = new float[Stufen + 1, Sektoren];
                        for (var j = 0; j <= Stufen; j++)
                        {
                            for (var q = 0; q < Sektoren; q++)
                            {
                                zu[j, q] = float.MaxValue;
                                for (var w = -HuelleW; w <= HuelleW; w++) { zu[j, q] = Math.Min(zu[j, q], huelle[Math.Clamp(j + w, 0, Stufen), q]); }
                            }
                        }
                        huelle = zu;
                    }
                    for (var j = 0; j <= Stufen; j++)
                    {
                        for (var q = 0; q < Sektoren; q++)
                        {
                            var summe = 0f;
                            var zahl = 0;
                            for (var a = -Mittel; a <= Mittel; a++)
                            {
                                for (var c = -Ring; c <= Ring; c++) { summe += huelle[Math.Clamp(j + a, 0, Stufen), (q + c + Sektoren) % Sektoren]; zahl++; }
                            }
                            // nie enger als die Huelle selbst erlaubt (Mittel kann unter die Haut-Grenze eines Nachbarn ziehen)
                            faktor[bi, j, q] = Math.Max(summe / zahl, noetig[bi, j, q]);
                        }
                    }
                }
                if (GeradeAn)
                {
                    // A 1.68.0 Teil 28 (Nico 11:43 MEZ: Wade unten "ausgebeult", Beine dicker als im Asset): der Faktor je Hoehe macht die Hose
                    // nur gleichmaessig enger, die Wade der Quelle bleibt als Buckel. Unter dem Knie je Richtung hoechstens die gerade Linie
                    // vom Knie zum Saum (wie ein glattes Hosenbein); nie unter die Haut-Grenze (noetig). B2HOSEGERADE=aus = vorher.
                    var gekappt = 0;
                    for (var bi = 0; bi < 2; bi++)
                    {
                        var jk = (int)Math.Round(Math.Clamp(Lage(beine, beine[bi].Knie).T, 0f, 1f) * Stufen);
                        for (var q = 0; q < Sektoren; q++)
                        {
                            var (ra, rb) = (quellR[bi, jk, q] * faktor[bi, jk, q], quellR[bi, Stufen, q] * faktor[bi, Stufen, q]);
                            if (ra <= 0f || rb <= 0f) { continue; }
                            for (var j = jk + 1; j < Stufen; j++)
                            {
                                if (quellR[bi, j, q] <= 0f) { continue; }
                                var linie = ra + ((rb - ra) * (j - jk) / (Stufen - jk));
                                var f = Math.Max(noetig[bi, j, q], Math.Min(faktor[bi, j, q], linie / quellR[bi, j, q]));
                                if (f < faktor[bi, j, q] - 1e-4f) { gekappt++; }
                                faktor[bi, j, q] = f;
                            }
                        }
                    }
                    melde($"  hose enger gerade unter dem knie: zellen gekappt {gekappt}");
                }
                if (Diag)
                {
                    for (var j = 0; j <= Stufen; j++)
                    {
                        var jj = j;
                        melde(string.Create(CultureInfo.InvariantCulture, $"  hose enger diag stufe {j} noetig {string.Join("/", Enumerable.Range(0, Sektoren).Select(q => (noetig[0, jj, q] * 100).ToString("0", CultureInfo.InvariantCulture)))} faktor {string.Join("/", Enumerable.Range(0, Sektoren).Select(q => (faktor[0, jj, q] * 100).ToString("0", CultureInfo.InvariantCulture)))} haut {string.Join("/", Enumerable.Range(0, Sektoren).Select(q => (hautR[0, jj, q] * 1000).ToString("0", CultureInfo.InvariantCulture)))}"));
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
                    var s = Ziel(tt);
                    // Haut im selben Abschnitt UND in derselben Richtung um die Achse (Wade hinten steht 11 cm vom Knochen ab, Schienbein vorn
                    // 3-4 cm: der groesste Radius des Rings allein liesse vorn nichts enger werden)
                    var minAlt = HautRadius(hautRVoll, bi, (int)Math.Round(tt * Stufen), Sektor(beine[bi], p[v])) + MindestZurHaut;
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
        return quelle;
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

    /// <summary>Wo der Ziel-Faktor die volle Enge erreicht (Anteil Mitte Oberschenkel bis Fuss). Fest 1 wie Entwurf B/C; nur zum
    /// Vergleich B2HOSEKURVE=&lt;t&gt; (Teil 28 Versuch 0,75: Wade nur 0,82 statt 0,86, Knick 8,7 mm rot, die Kurve ist nicht der Hebel).</summary>
    public static float KurveEnde => float.TryParse(System.Environment.GetEnvironmentVariable("B2HOSEKURVE"), NumberStyles.Float, CultureInfo.InvariantCulture, out var e) ? e : KurveEndeFest;

    private const float KurveEndeFest = 1f;

    private static float Ziel(float t)
    {
        var u = Math.Clamp(t / KurveEnde, 0f, 1f);
        return 1f - (Eng * u * u * (3f - (2f * u)));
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

    /// <summary>Schalter B2HOSESCHLIESSEN=aus = Stand Teil 17-21 (nur Huelle, ohne das Schliessen danach).</summary>
    /// <summary>Teil 22: Huelle und Schliessen laengs ueber +-HuelleW Stufen, danach Mittel laengs ueber +-Mittel Stufen, um das Bein
    /// ueber +-Ring Richtungen (Teil 17-21: 3 / 2 / 1; so blieb die Hose 2-3 Stufen um jede Wade breit: Knoechel -18 %, Knie -6 %).
    /// Teilbau-Versuche Teil 22 (Breite von vorn Knoechel/Wade/Knie, Knick Grenze 6,5 mm): 3/2/1 mit Schliessen -20/-15/-11 % 4,9 mm,
    /// 3/2/0 -22/-17/-10 % 5,5 mm, 2/2/0 5,7 mm, 1/2/0 -22/-18/-15 % 5,8 mm, 1/1/0 -22/-18/-15 % 5,9 mm, 0/2/0 6,0 mm.</summary>
    private const int HuelleW = 1, Mittel = 1, Ring = 0;

    public static bool SchliessenAn => System.Environment.GetEnvironmentVariable("B2HOSESCHLIESSEN") != "aus";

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
