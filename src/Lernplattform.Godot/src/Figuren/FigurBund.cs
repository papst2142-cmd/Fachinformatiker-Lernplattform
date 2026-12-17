// Rock 3 (Nico 17.12.2026 11:11 MEZ: "Huefte/Guertel muss zu sein, da darf man nicht mehr reingucken, durchgucken"): der Guertel bzw.
// Bund von Kleid und Bluse+Rock stand schon in der Ruhelage 1-3 cm vom Oberteil ab (Messung Rock 3: Kleid vorn 2,1 cm, Seite 2,9 cm,
// Bluse+Rock Seite hinten 2,8 cm). Von oben (Kriechen, Hocke, Kamera hoeher als die Huefte) sah man in diesen Spalt: dunkles Band,
// Innenseite des Guertels, Haut, an der Seite sogar durch bis zum Boden (Nico v7 Kleid Kriechen 0:47, Bluse+Rock Kriechen 0:53).
// Weg: das Oberteil, das in Ruhe unter dem Guertel steckt, wird bis knapp an die Innenseite des Guertels nach aussen gelegt (wie eine
// eingesteckte Bluse, die den Bund ausfuellt); darueber laeuft es auf Rampe (m) wieder in seine eigene Form. Nur nach aussen, nur
// Oberteil-Teile (Oberteil, Bluse, Knopfleiste), Guertel und Rock bleiben, wie sie sind. Die gefuellten Ecken bekommen (im selben
// Mass wie die Verschiebung) die Gewichte der naechsten Guertel-Ecke: sie laufen in jeder Bewegung mit dem Guertel (Probe ohne das:
// beim Kriechen stach die weisse Bluse ueber dem Bund durch den Rock). Dreiecke bleiben gleich.
// Schalter B2VBUND=aus nur fuer Vergleichsbilder (Stand v7).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurBund
{
    public static readonly bool An = System.Environment.GetEnvironmentVariable("B2VBUND") != "aus";

    /// <summary>So weit (m) bleibt das gefuellte Oberteil innen vor dem Guertel (Mindestabstand Schicht 0).</summary>
    public static readonly float Abstand = Wert("B2BUNDAB", 0.003f);

    /// <summary>Ab diesem Anteil der Guertelhoehe (0 = Unterkante, 1 = Oberkante) wird gefuellt; 0 = ganzer Guertel (Probe Rock 4).</summary>
    public static readonly float Von = Wert("B2BUNDVON", 0f);

    /// <summary>Probe Rock 4: Gewichte der Guertel-Ecke auch in der Rampe voll (1) statt im Mass der Verschiebung.</summary>
    /// <summary>Rock 4: Gewichte der Guertel-Ecke mit ihren Rock-Knochen uebernehmen (der Bund haengt zu ~20 % an den Rock-Ketten; ohne
    /// dachte ich, laeuft die gefuellte Bluse nicht mit dem Bund). Probe ohne Wirkung auf das Durchblitzen, darum nur mit B2BUNDROCK=an.</summary>
    public static readonly bool MitRock = System.Environment.GetEnvironmentVariable("B2BUNDROCK") == "an";

    /// <summary>Rock 5: Dreiecke des Oberteils ganz unter dem Guertel (voll gefuellt) bekommen den Stoff des Guertels. Die Fuellung
    /// bleibt (Nico mag das Ausfuellen), sie ist nur nicht mehr weiss: wo der Bund in Bewegung einen Spalt hat, blitzt kein Weiss mehr
    /// durch (Teilbau Bluse+Rock mit geradem Bund, helle Bildpunkte gegen ohne: Hocke 15035 -> 6126, Kriechen 10631 -> 2287; v7 4382
    /// und 2234). Die Rampe ueber dem Guertel bleibt im Stoff des Oberteils. B2BUNDDUNKEL=aus nur fuer Vergleiche.</summary>
    public static readonly bool Dunkel = System.Environment.GetEnvironmentVariable("B2BUNDDUNKEL") != "aus";

    /// <summary>Rock 4 (Nico 17.12.2026 17:56 MEZ "Die Kuhle kann auf jeden Fall weg"): hinten kippte der Bund oben bis 5 cm nach innen
    /// (in Ruhe unten 13,9 cm, oben 8,8 cm von der Mitte; das Ausgangsmodell folgte dem Hohlkreuz). Dort blitzte die gefuellte Bluse in
    /// Bewegung durch den Bund. Jetzt wird der Bund vor dem Fuellen senkrecht gestellt: in jedem Winkel-Abschnitt, in dem die obere
    /// Haelfte weiter innen liegt als die untere, wandert jede Bund-Ecke um diesen Unterschied mal ihre Hoehe im Bund (0 unten, 1 oben)
    /// nach aussen; der Unterschied wird ueber 5 Nachbar-Abschnitte geglaettet. Unterkante, Rock und Gewichte bleiben. B2BUNDGERADE=aus
    /// nur fuer Vergleiche.</summary>
    public static readonly bool Gerade = System.Environment.GetEnvironmentVariable("B2BUNDGERADE") != "aus";

    /// <summary>Bund senkrecht stellen (siehe <see cref="Gerade"/>). Rueckgabe: groesste Verschiebung (m).</summary>
    public static float Geradestellen(IList<MeshInstance3D> outfit)
    {
        var max = 0f;
        foreach (var x in outfit.Where(x => FigurRock.IstRock(x.Name.ToString()) && x.Mesh is ArrayMesh))
        {
            var q = (ArrayMesh)x.Mesh;
            var bund = Enumerable.Range(0, q.GetSurfaceCount()).Where(i => IstGuertel(q.SurfaceGetMaterial(i)?.ResourceName ?? "")).ToArray();
            if (bund.Length == 0) { continue; }
            var alle = bund.SelectMany(i => q.SurfaceGetArrays(i)[(int)Mesh.ArrayType.Vertex].AsVector3Array()).ToArray();
            var cx = alle.Average(v => v.X);
            var cz = alle.Average(v => v.Z);
            const int N = Abschnitte;
            int Ab(Vector3 v) => ((((int)MathF.Floor((MathF.Atan2(v.X - cx, v.Z - cz) + MathF.PI) / Mathf.Tau * N)) % N) + N) % N;
            var y0 = Enumerable.Repeat(float.MaxValue, N).ToArray();
            var y1 = Enumerable.Repeat(float.MinValue, N).ToArray();
            foreach (var v in alle) { var b = Ab(v); y0[b] = MathF.Min(y0[b], v.Y); y1[b] = MathF.Max(y1[b], v.Y); }
            var ru = Enumerable.Repeat(float.MaxValue, N).ToArray();
            var ro = Enumerable.Repeat(float.MaxValue, N).ToArray();
            foreach (var v in alle)
            {
                var b = Ab(v);
                var r = new Vector2(v.X - cx, v.Z - cz).Length();
                if (v.Y > (y0[b] + y1[b]) * 0.5f) { ro[b] = MathF.Min(ro[b], r); } else { ru[b] = MathF.Min(ru[b], r); }
            }
            var kipp = new float[N];
            for (var b = 0; b < N; b++) { kipp[b] = ru[b] < float.MaxValue && ro[b] < float.MaxValue ? MathF.Max(0f, ru[b] - ro[b]) : 0f; }
            var glatt = new float[N];
            for (var b = 0; b < N; b++) { glatt[b] = Enumerable.Range(-2, 5).Average(o => kipp[(b + o + N) % N]); }
            var am = new ArrayMesh();
            for (var i = 0; i < q.GetSurfaceCount(); i++)
            {
                var arr = q.SurfaceGetArrays(i);
                if (bund.Contains(i))
                {
                    var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    for (var j = 0; j < v.Length; j++)
                    {
                        var b = Ab(v[j]);
                        var h = Math.Clamp((v[j].Y - y0[b]) / MathF.Max(1e-4f, y1[b] - y0[b]), 0f, 1f);
                        var d = new Vector2(v[j].X - cx, v[j].Z - cz);
                        var r = d.Length();
                        if (r < 1e-4f || glatt[b] <= 0f) { continue; }
                        var rn = r + (glatt[b] * h);
                        max = MathF.Max(max, rn - r);
                        v[j] = new Vector3(cx + (d.X / r * rn), v[j].Y, cz + (d.Y / r * rn));
                    }
                    arr[(int)Mesh.ArrayType.Vertex] = v;
                }
                var st = ((int[])arr[(int)Mesh.ArrayType.Bones]).Length / arr[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
                am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                am.SurfaceSetMaterial(i, q.SurfaceGetMaterial(i));
                am.SurfaceSetName(i, q.SurfaceGetName(i));
            }
            am.ResourceName = q.ResourceName;
            x.Mesh = am;
        }
        return max;
    }

    public static readonly bool GewichtVoll = System.Environment.GetEnvironmentVariable("B2BUNDGEWVOLL") == "1";

    private static float Wert(string n, float v) =>
        float.TryParse(System.Environment.GetEnvironmentVariable(n), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w) ? w : v;

    /// <summary>Hoehe (m) ueber der Guertel-Oberkante, auf der das Oberteil in seine eigene Form zurueckgeht.</summary>
    public static readonly float Rampe = Wert("B2BUNDRAMPE", 0.012f);

    /// <summary>Winkel-Abschnitte um die Mitte des Guertels.</summary>
    public const int Abschnitte = 72;

    /// <summary>Groesste Verschiebung des letzten <see cref="Geradestellen"/> (m), fuer die Bau-Meldung.</summary>
    public static float GeradeMax;

    public static bool IstGuertel(string material) =>
        material.Contains("guertel", StringComparison.OrdinalIgnoreCase) || material.Contains("bund", StringComparison.OrdinalIgnoreCase);

    public static bool IstOberteil(string name) => name.Contains("Oberteil", StringComparison.Ordinal) || name.Contains("Bluse_Rock_Bluse", StringComparison.Ordinal)
        || name.Contains("Knopfleiste", StringComparison.Ordinal);

    /// <summary>Fuellt den Spalt zwischen Guertel und Oberteil (siehe oben). Rueckgabe: (verschobene Ecken, Guertel-Ecken, groesste
    /// Verschiebung m).</summary>
    public static (int Ecken, int Guertel, float Max) Fuellen(Skeleton3D sk, IList<MeshInstance3D> outfit)
    {
        if (Gerade) { GeradeMax = Geradestellen(outfit); }
        var guertel = new List<Vector3>();
        var gGewichte = new List<Dictionary<string, float>>();
        var rockBind = new Dictionary<string, Transform3D>();
        Material? bundStoff = null;
        foreach (var x in outfit.Where(x => FigurRock.IstRock(x.Name.ToString())))
        {
            for (var i = 0; i < x.Mesh.GetSurfaceCount(); i++)
            {
                if (!IstGuertel(x.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "")) { continue; }
                bundStoff ??= x.Mesh.SurfaceGetMaterial(i);
                var ar = x.Mesh.SurfaceGetArrays(i);
                var gv = ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var gb = (int[])ar[(int)Mesh.ArrayType.Bones];
                var gw = (float[])ar[(int)Mesh.ArrayType.Weights];
                var gst = gb.Length / gv.Length;
                for (var bi = 0; bi < x.Skin.GetBindCount(); bi++) { rockBind.TryAdd(FigurNetz.KnochenName(sk, x.Skin, bi), x.Skin.GetBindPose(bi)); }
                for (var j = 0; j < gv.Length; j++)
                {
                    var d = new Dictionary<string, float>();
                    for (var q = 0; q < gst; q++)
                    {
                        if (gw[(j * gst) + q] > 0f) { var n0 = FigurNetz.KnochenName(sk, x.Skin, gb[(j * gst) + q]); d[n0] = d.GetValueOrDefault(n0) + gw[(j * gst) + q]; }
                    }
                    guertel.Add(gv[j]);
                    gGewichte.Add(d);
                }
            }
        }
        if (guertel.Count == 0) { return (0, 0, 0f); }
        var cx = guertel.Average(v => v.X);
        var cz = guertel.Average(v => v.Z);
        const int N = Abschnitte;
        int Abschnitt(Vector3 v) => ((((int)MathF.Floor((MathF.Atan2(v.X - cx, v.Z - cz) + MathF.PI) / Mathf.Tau * N)) % N) + N) % N;
        // je Abschnitt: Hoehe des Guertels und innerster Abstand oben und unten (der Guertel ist ein schraeges Band: oben enger)
        var y0 = Enumerable.Repeat(float.MaxValue, N).ToArray();
        var y1 = Enumerable.Repeat(float.MinValue, N).ToArray();
        foreach (var v in guertel) { var b = Abschnitt(v); y0[b] = MathF.Min(y0[b], v.Y); y1[b] = MathF.Max(y1[b], v.Y); }
        var rOben = Enumerable.Repeat(float.MaxValue, N).ToArray();
        var rUnten = Enumerable.Repeat(float.MaxValue, N).ToArray();
        foreach (var v in guertel)
        {
            var b = Abschnitt(v);
            var r = new Vector2(v.X - cx, v.Z - cz).Length();
            if (v.Y > (y0[b] + y1[b]) * 0.5f) { rOben[b] = MathF.Min(rOben[b], r); } else { rUnten[b] = MathF.Min(rUnten[b], r); }
        }
        var n = 0;
        var max = 0f;
        foreach (var x in outfit.Where(x => IstOberteil(x.Name.ToString()) && x.Mesh is ArrayMesh))
        {
            var q = (ArrayMesh)x.Mesh;
            if (MitRock) { x.Skin = (Skin)x.Skin.Duplicate(); }
            var bindVon = new Dictionary<string, int>();
            for (var bi = 0; bi < x.Skin.GetBindCount(); bi++) { bindVon.TryAdd(FigurNetz.KnochenName(sk, x.Skin, bi), bi); }
            int? Bind(string kn)
            {
                if (bindVon.TryGetValue(kn, out var bi)) { return bi; }
                if (!MitRock || !FigurFeder.IstRockKnochen(kn) || !rockBind.TryGetValue(kn, out var pose)) { return null; }
                bi = x.Skin.GetBindCount();
                x.Skin.AddNamedBind(kn, pose);
                bindVon[kn] = bi;
                return bi;
            }
            var am = new ArrayMesh();
            for (var i = 0; i < q.GetSurfaceCount(); i++)
            {
                var arr = q.SurfaceGetArrays(i);
                var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var bo = (int[])((int[])arr[(int)Mesh.ArrayType.Bones]).Clone();
                var we = (float[])((float[])arr[(int)Mesh.ArrayType.Weights]).Clone();
                var st = bo.Length / v.Length;
                var voll = new bool[v.Length];
                for (var j = 0; j < v.Length; j++)
                {
                    var b = Abschnitt(v[j]);
                    if (y1[b] == float.MinValue || rOben[b] == float.MaxValue || v[j].Y < y0[b] - 0.005f || v[j].Y > y1[b] + Rampe) { continue; }
                    var d = new Vector2(v[j].X - cx, v[j].Z - cz);
                    var r = d.Length();
                    var hoch = Math.Clamp((v[j].Y - y0[b]) / MathF.Max(1e-4f, y1[b] - y0[b]), 0f, 1f);
                    if (Von > 0f && (v[j].Y - y0[b]) / MathF.Max(1e-4f, y1[b] - y0[b]) < Von) { continue; }
                    var innen = rUnten[b] == float.MaxValue ? rOben[b] : Mathf.Lerp(rUnten[b], rOben[b], hoch);
                    var ziel = innen - Abstand;
                    if (r >= ziel || r < 1e-4f) { continue; }
                    var s = v[j].Y <= y1[b] ? 1f : Mathf.SmoothStep(0f, 1f, 1f - ((v[j].Y - y1[b]) / Rampe));
                    var rn = r + (s * (ziel - r));
                    max = MathF.Max(max, rn - r);
                    v[j] = new Vector3(cx + (d.X / r * rn), v[j].Y, cz + (d.Y / r * rn));
                    // Gewichte der naechsten Guertel-Ecke im Mass s dazu (nur Knochen, die das Oberteil kennt)
                    var bestG = 0;
                    var bestA = float.MaxValue;
                    for (var g = 0; g < guertel.Count; g++) { var a = guertel[g].DistanceSquaredTo(v[j]); if (a < bestA) { bestA = a; bestG = g; } }
                    var sg = GewichtVoll ? 1f : s;
                    var neu = new Dictionary<int, float>();
                    for (var t = 0; t < st; t++) { if (we[(j * st) + t] > 0f) { neu[bo[(j * st) + t]] = neu.GetValueOrDefault(bo[(j * st) + t]) + (we[(j * st) + t] * (1f - sg)); } }
                    foreach (var (kn, w) in gGewichte[bestG]) { if (Bind(kn) is { } bi) { neu[bi] = neu.GetValueOrDefault(bi) + (w * sg); } }
                    var beste = neu.Where(e => e.Value > 1e-4f).OrderByDescending(e => e.Value).ThenBy(e => e.Key).Take(st).ToArray();
                    var summe = beste.Sum(e => e.Value);
                    for (var t = 0; t < st; t++)
                    {
                        bo[(j * st) + t] = t < beste.Length ? beste[t].Key : 0;
                        we[(j * st) + t] = t < beste.Length ? beste[t].Value / summe : 0f;
                    }
                    voll[j] = s >= 0.999f;
                    n++;
                }
                arr[(int)Mesh.ArrayType.Vertex] = v;
                arr[(int)Mesh.ArrayType.Bones] = bo;
                arr[(int)Mesh.ArrayType.Weights] = we;
                int[]? dunkelIdx = null;
                if (Dunkel && bundStoff is not null && arr[(int)Mesh.ArrayType.Index].VariantType != Variant.Type.Nil && (int[])arr[(int)Mesh.ArrayType.Index] is { Length: > 0 } ix)
                {
                    var hell = new List<int>();
                    var dunkel = new List<int>();
                    for (var t = 0; t + 2 < ix.Length; t += 3)
                    {
                        var ziel = voll[ix[t]] && voll[ix[t + 1]] && voll[ix[t + 2]] ? dunkel : hell;
                        ziel.Add(ix[t]); ziel.Add(ix[t + 1]); ziel.Add(ix[t + 2]);
                    }
                    if (dunkel.Count > 0 && hell.Count > 0) { arr[(int)Mesh.ArrayType.Index] = hell.ToArray(); dunkelIdx = dunkel.ToArray(); }
                }
                am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, q.SurfaceGetMaterial(i));
                am.SurfaceSetName(am.GetSurfaceCount() - 1, q.SurfaceGetName(i));
                if (dunkelIdx is not null)
                {
                    arr[(int)Mesh.ArrayType.Index] = dunkelIdx;
                    am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, FigurNetz.Format(q, i, st));
                    am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, bundStoff);
                    am.SurfaceSetName(am.GetSurfaceCount() - 1, q.SurfaceGetName(i) + "_bund");
                }
            }
            am.ResourceName = q.ResourceName;
            x.Mesh = am;
        }
        return (n, guertel.Count, max);
    }
}
