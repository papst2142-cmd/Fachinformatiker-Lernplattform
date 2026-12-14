// A 1.64.0 (Weisung P12-917 Punkt 3, P12-927 Nachtrag, Nico 14.12.2026 13:42: "Hemd unten/Hose unten" kaputt): Saeume der Kleidung.
// Ein Saum ist eine Randschleife eines Teils (Kanten, die nur an einem Dreieck liegen; Ecken gleicher Lage gelten als eine Ecke). In der
// Quelle laufen manche Saeume als Saegezahn: die Rand-Ecken springen abwechselnd zwischen zwei Ringen hin und her (gemessen bis 3 cm am
// Aermel und am Bund der Alltag-Hose).
//  - Zacke einer Ecke (IstZacke/Hoehe): ihre Biegung zeigt gegen die Biegung beider Nachbarn; Hoehe = Abstand zum Mittel der Nachbarn.
//    Gerade und runde Kanten und echte Ecken (Jacke vorn unten, Ausschnitt) sind keine Zacke.
//  - Glaetten legt Zacken und ihre Nachbarn auf das Mittel ihrer Nachbarschaft, bis keine Zacke mehr da ist.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurSaum
{
    /// <summary>Hoechstens so viele Ecken hat ein Saum mindestens (kleinere Schleifen sind Loecher oder Knoepfe).</summary>
    public const int MinEcken = 8;

    /// <summary>Randschleifen eines Netzes (Ecken-Nummern je Schleife, je Ecke ihr Vertreter gleicher Lage).</summary>
    public static (List<List<int>> Schleifen, int[] Vertreter) Schleifen(Vector3[] p, int[] idx)
    {
        var rep = new Dictionary<(long, long, long), int>();
        var w = new int[p.Length];
        for (var i = 0; i < p.Length; i++)
        {
            var key = ((long)Math.Round(p[i].X * 1e5), (long)Math.Round(p[i].Y * 1e5), (long)Math.Round(p[i].Z * 1e5));
            if (!rep.TryGetValue(key, out var r0)) { rep[key] = r0 = i; }
            w[i] = r0;
        }
        var kanten = new Dictionary<(int, int), int>();
        for (var t = 0; t + 2 < idx.Length; t += 3)
        {
            for (var e = 0; e < 3; e++)
            {
                var (a, b) = (w[idx[t + e]], w[idx[t + ((e + 1) % 3)]]);
                if (a == b) { continue; }
                var key = a < b ? (a, b) : (b, a);
                kanten[key] = kanten.GetValueOrDefault(key) + 1;
            }
        }
        var nach = new Dictionary<int, List<int>>();
        foreach (var ((a, b), _) in kanten.Where(x => x.Value == 1))
        {
            (nach.TryGetValue(a, out var la) ? la : nach[a] = []).Add(b);
            (nach.TryGetValue(b, out var lb) ? lb : nach[b] = []).Add(a);
        }
        var schleifen = new List<List<int>>();
        var gesehen = new HashSet<int>();
        foreach (var start in nach.Keys.Order())
        {
            if (gesehen.Contains(start) || nach[start].Count != 2) { continue; }
            var schleife = new List<int> { start };
            gesehen.Add(start);
            var (vor, jetzt) = (start, nach[start][0]);
            while (jetzt != start && nach.TryGetValue(jetzt, out var nj) && nj.Count == 2 && gesehen.Add(jetzt))
            {
                schleife.Add(jetzt);
                var weiter = nj[0] == vor ? nj[1] : nj[0];
                (vor, jetzt) = (jetzt, weiter);
            }
            if (jetzt == start && schleife.Count >= MinEcken) { schleifen.Add(schleife); }
        }
        return (schleifen, w);
    }

    /// <summary>Ebene einer Schleife: Mitte, Normale (kleinste Streuung), Streuung quer und kleinere Streuung in der Ebene.</summary>
    public static (Vector3 Mitte, Vector3 N, float Quer, float InEbene) Ebene(Vector3[] lage)
    {
        var mitte = lage.Aggregate(Vector3.Zero, (x, q) => x + q) / lage.Length;
        double xx = 0, xy = 0, xz = 0, yy = 0, yz = 0, zz = 0;
        foreach (var q in lage)
        {
            var d = q - mitte;
            (xx, xy, xz, yy, yz, zz) = (xx + (d.X * d.X), xy + (d.X * d.Y), xz + (d.X * d.Z), yy + (d.Y * d.Y), yz + (d.Y * d.Z), zz + (d.Z * d.Z));
        }
        Vector3 Mal(Vector3 v) => new((float)((xx * v.X) + (xy * v.Y) + (xz * v.Z)), (float)((xy * v.X) + (yy * v.Y) + (yz * v.Z)), (float)((xz * v.X) + (yz * v.Y) + (zz * v.Z)));
        var e1 = new Vector3(1f, 0.3f, 0.2f).Normalized();
        for (var i = 0; i < 60; i++) { e1 = Mal(e1).Normalized(); }
        var e2 = new Vector3(0.2f, 1f, 0.3f);
        for (var i = 0; i < 60; i++) { e2 = Mal(e2 - (e1 * e2.Dot(e1))).Normalized(); }
        var n = e1.Cross(e2).Normalized();
        float Streu(Vector3 r) => Mathf.Sqrt(lage.Sum(q => { var h = (q - mitte).Dot(r); return h * h; }) / lage.Length);
        return (mitte, n, Streu(n), Streu(e2));
    }

    private static Vector3 D2(Vector3[] p, int i)
    {
        var n = p.Length;
        return p[i] - ((p[(i + n - 1) % n] + p[(i + 1) % n]) * 0.5f);
    }

    /// <summary>
    /// Zacke an Ecke i: die Biegung (zweite Differenz) zeigt entgegen der Biegung beider Nachbarn (Winkel ueber 120 Grad) und die der
    /// Nachbarn ist mindestens Anteil der eigenen, und das gilt auch fuer einen Nachbarn (Saegezahn: mindestens zwei Ecken in Folge).
    /// Eine Ecke einer geraden oder runden Kante biegt wie ihre Nachbarn, eine echte Ecke oder Spitze (Jacke vorn unten, Ausschnitt,
    /// Spitze der Krawatte) steht allein: keine Zacke.
    /// </summary>
    public static bool IstZacke(Vector3[] p, int i)
    {
        var n = p.Length;
        return Gegen(p, i) && (Gegen(p, (i + n - 1) % n) || Gegen(p, (i + 1) % n));
    }

    private static bool Gegen(Vector3[] p, int i)
    {
        var n = p.Length;
        var d = D2(p, i);
        var l = d.Length();
        if (l < 1e-7f) { return false; }
        foreach (var j in new[] { (i + n - 1) % n, (i + 1) % n })
        {
            var dj = D2(p, j);
            var lj = dj.Length();
            if (lj < Anteil * l || d.Dot(dj) >= -0.5f * l * lj) { return false; }
        }
        return true;
    }

    /// <summary>Anteil der Biegung der Nachbarn (siehe <see cref="IstZacke"/>).</summary>
    public const float Anteil = 0.3f;

    /// <summary>Hoehe einer Zacke (m): Biegung der Ecke gegen das Mittel der Biegung der Nachbarn, geteilt durch 4 (Zickzack +a/-a ergibt a).</summary>
    public static float Hoehe(Vector3[] p, int i)
    {
        var n = p.Length;
        var e = D2(p, i) - ((D2(p, (i + n - 1) % n) + D2(p, (i + 1) % n)) * 0.5f);
        return e.Length() / 4f;
    }

    /// <summary>Groesste Zacke (m) einer Randschleife.</summary>
    public static float Zacke(Vector3[] lage)
    {
        var z = 0f;
        for (var i = 0; i < lage.Length; i++)
        {
            if (IstZacke(lage, i)) { z = Math.Max(z, Hoehe(lage, i)); }
        }
        return z;
    }

    /// <summary>Durchgaenge des Glaettens.</summary>
    public const int Durchgaenge = 6;

    /// <summary>
    /// Randschleife geglaettet: jede Zacke und ihre beiden Nachbarn auf das Mittel (1/4, 1/2, 1/4) ihrer Nachbarschaft, bis keine Zacke
    /// mehr da ist (hoechstens Durchgaenge mal); gerade, runde Kanten und echte Ecken bleiben unberuehrt.
    /// </summary>
    public static Vector3[] Glaetten(Vector3[] lage)
    {
        var p = lage;
        var n = p.Length;
        for (var d = 0; d < Durchgaenge; d++)
        {
            var mit = new bool[n];
            var eine = false;
            for (var i = 0; i < n; i++)
            {
                if (!IstZacke(p, i)) { continue; }
                (mit[(i + n - 1) % n], mit[i], mit[(i + 1) % n], eine) = (true, true, true, true);
            }
            if (!eine) { break; }
            var neu = (Vector3[])p.Clone();
            for (var i = 0; i < n; i++)
            {
                if (mit[i]) { neu[i] = (p[(i + n - 1) % n] + (p[i] * 2f) + p[(i + 1) % n]) * 0.25f; }
            }
            p = neu;
        }
        return p;
    }
}
