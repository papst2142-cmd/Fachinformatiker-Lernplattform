using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Weisung P12-651 Fund 1 (Gewerbehof Stufe 3: wo die Tuer war, reichte der Putz bis zum Boden, das Ziegelband lief links und rechts
/// in Keilen aus): unter einer weggefaerbten Tuer laeuft der Sockel der Wand daneben gerade und in gleicher Hoehe durch, darueber
/// liegt die Wandfarbe. Teil-Datei von <see cref="StadtTueren"/>.
/// </summary>
public static partial class StadtTueren
{
    /// <summary>Gegenprobe Weisung P12-651 Fund 1: weggefaerbte Tueren ohne durchlaufenden Sockel (Stand c435d75; nur Tests, je Ablauf).</summary>
    public static bool SockelAltFuerTests { get => SockelAlt.Value; set => SockelAlt.Value = value; }
    private static readonly AsyncLocal<bool> SockelAlt = new();

    /// <summary>
    /// Der Sockel neben einer Tuer: Dreiecke der Wand links oder rechts der Tuer (bis 0,6 daneben, in der Ebene der Tuer, nach aussen
    /// gerichtet), die am Boden beginnen, hoechstens bis zur halben Tuerhoehe reichen und eine andere Farbe als <paramref name="farbe"/>
    /// (die neue Farbe der Tuer) haben. Rueckgabe: Oberkante (die haeufigste, nach Flaeche), Farbe und Eckfarben nach Hoehe; null ohne Sockel.
    /// </summary>
    private static (float Oben, Vector3 Farbe, Func<float, Vector3> Ecke)? SockelNeben(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer,
        IReadOnlyCollection<int> weg, Vector2 mitte, Vector2 aussen, Vector3 farbe)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        var raus = new Vector3(aussen.X, 0, aussen.Y);
        var drin = weg.ToHashSet();
        var boden = float.MaxValue;
        foreach (var d in tuer.Dreiecke)
        {
            var (a, b, c) = Ecken(gm, d, lage);
            boden = MathF.Min(boden, MathF.Min(a.Y, MathF.Min(b.Y, c.Y)));
        }
        if (boden == float.MaxValue)
        {
            return null;
        }
        var band = new List<(int D, float Oben, float Flaeche)>();
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            var f = gm.Farbe(d);
            if (drin.Contains(d) || IstGlas(f) || Vector3.Distance(f, farbe) <= 0.05f)
            {
                continue;
            }
            var (a, b, c) = Ecken(gm, d, lage);
            var n = Vector3.Cross(b - a, c - a);
            if (n.Length() < 1e-7f || Vector3.Dot(Vector3.Normalize(n), raus) < 0.99f)
            {
                continue;
            }
            float qmin = float.MaxValue, qmax = float.MinValue, dmin = float.MaxValue, dmax = float.MinValue;
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                var r = new Vector2(p.X, p.Z) - mitte;
                (qmin, qmax) = (MathF.Min(qmin, Vector2.Dot(r, quer)), MathF.Max(qmax, Vector2.Dot(r, quer)));
                (dmin, dmax) = (MathF.Min(dmin, -Vector2.Dot(r, aussen)), MathF.Max(dmax, -Vector2.Dot(r, aussen)));
            }
            var unten = MathF.Min(a.Y, MathF.Min(b.Y, c.Y));
            var oben = MathF.Max(a.Y, MathF.Max(b.Y, c.Y));
            if (dmax - dmin > 0.02f || MathF.Abs(((dmin + dmax) / 2) - tuer.Tiefe) > 0.05f || qmax < tuer.A1 - 0.6f || qmin > tuer.A2 + 0.6f
                || (qmax > tuer.A1 + 0.01f && qmin < tuer.A2 - 0.01f) || unten > boden + 0.01f || oben < boden + 0.01f
                || oben > boden + ((tuer.Oben - boden) / 2))
            {
                continue;
            }
            band.Add((d, oben, n.Length() / 2));
        }
        if (band.Count == 0)
        {
            return null;
        }
        var hoehe = band.GroupBy(x => MathF.Round(x.Oben * 1000)).MaxBy(g => g.Sum(x => x.Flaeche))!.Key / 1000f;
        var sockel = band.Where(x => MathF.Abs(x.Oben - hoehe) <= 0.002f).ToList();
        var sockelFarbe = gm.Farbe(sockel.MaxBy(x => x.Flaeche).D);
        sockel = [.. sockel.Where(x => Vector3.Distance(gm.Farbe(x.D), sockelFarbe) <= 0.01f)];
        // Eckfarben des Sockels nach Hoehe (unten, oben), gemittelt
        var stuetz = sockel.SelectMany(x =>
        {
            var (a, b, c) = Ecken(gm, x.D, lage);
            return new[] { (a.Y, gm.EckFarbe(x.D, 0)), (b.Y, gm.EckFarbe(x.D, 1)), (c.Y, gm.EckFarbe(x.D, 2)) };
        }).GroupBy(p => p.Item1 < (boden + hoehe) / 2).ToDictionary(g => g.Key, g => g.Aggregate(Vector3.Zero, (s, p) => s + p.Item2) / g.Count());
        var untenF = stuetz.GetValueOrDefault(true, sockelFarbe);
        var obenF = stuetz.GetValueOrDefault(false, sockelFarbe);
        return (hoehe, sockelFarbe, y => Vector3.Lerp(untenF, obenF, Math.Clamp((y - boden) / MathF.Max(hoehe - boden, 1e-4f), 0, 1)));
    }

    /// <summary>
    /// Die weggefaerbten Dreiecke <paramref name="weg"/> an der Oberkante des Sockels teilen: was darunter liegt, bekommt Farbe und
    /// Eckfarben des Sockels, was darueber liegt, behaelt die neue Farbe. Ein geteiltes Dreieck behaelt seine Nummer fuer das erste
    /// Stueck, die anderen Stuecke kommen hinten dazu (die Nummern aller anderen Dreiecke bleiben).
    /// </summary>
    private static (float[] Ecken, byte[] Farben, byte[]? EckFarben) SockelSchneiden(Matrix4x4 lage, float[] ecken, byte[] farben, byte[]? eckFarben,
        IReadOnlyList<int> weg, Vector2 aussen, (float Oben, Vector3 Farbe, Func<float, Vector3> Ecke) sockel)
    {
        var e = new List<float>(ecken);
        var f = new List<byte>(farben);
        var ef = eckFarben is null ? null : new List<byte>(eckFarben);
        var raus = new Vector3(aussen.X, 0, aussen.Y);
        var sf = sockel.Farbe * 255f;
        byte B(float v) => (byte)Math.Clamp(MathF.Round(v), 0, 255);
        void Setzen(int d, (Vector3 L, Vector3 W, Vector3 F)[] dreieck, bool unten, int von)
        {
            if (d * 9 >= e.Count)
            {
                e.AddRange(new float[9]);
                f.AddRange(new byte[3]);
                ef?.AddRange(new byte[9]);
            }
            for (var k = 0; k < 3; k++)
            {
                (e[(d * 9) + (k * 3)], e[(d * 9) + (k * 3) + 1], e[(d * 9) + (k * 3) + 2]) = (dreieck[k].L.X, dreieck[k].L.Y, dreieck[k].L.Z);
                if (ef is not null)
                {
                    var c = unten ? sockel.Ecke(dreieck[k].W.Y) * 255f : dreieck[k].F;
                    (ef[(d * 9) + (k * 3)], ef[(d * 9) + (k * 3) + 1], ef[(d * 9) + (k * 3) + 2]) = (B(c.X), B(c.Y), B(c.Z));
                }
            }
            (f[d * 3], f[(d * 3) + 1], f[(d * 3) + 2]) = unten ? (B(sf.X), B(sf.Y), B(sf.Z)) : (farben[von * 3], farben[(von * 3) + 1], farben[(von * 3) + 2]);
        }
        foreach (var d in weg)
        {
            var p = new (Vector3 L, Vector3 W, Vector3 F)[3];
            for (var k = 0; k < 3; k++)
            {
                var l = new Vector3(ecken[(d * 9) + (k * 3)], ecken[(d * 9) + (k * 3) + 1], ecken[(d * 9) + (k * 3) + 2]);
                var c = eckFarben is null ? new Vector3(farben[d * 3], farben[(d * 3) + 1], farben[(d * 3) + 2])
                    : new Vector3(eckFarben[(d * 9) + (k * 3)], eckFarben[(d * 9) + (k * 3) + 1], eckFarben[(d * 9) + (k * 3) + 2]);
                p[k] = (l, Vector3.Transform(l, lage), c);
            }
            var n = Vector3.Cross(p[1].W - p[0].W, p[2].W - p[0].W);
            if (n.Length() < 1e-7f || Vector3.Dot(n, raus) <= 0)
            {
                continue;
            }
            var h = sockel.Oben;
            if (p.All(q => q.W.Y <= h + 1e-4f))
            {
                Setzen(d, p, unten: true, d);
                continue;
            }
            if (p.All(q => q.W.Y >= h - 1e-4f))
            {
                continue;
            }
            // Vieleck unter und ueber der Kante (Reihenfolge bleibt, also auch die Vorderseite)
            var unter = new List<(Vector3 L, Vector3 W, Vector3 F)>();
            var ueber = new List<(Vector3 L, Vector3 W, Vector3 F)>();
            for (var k = 0; k < 3; k++)
            {
                var (a, b) = (p[k], p[(k + 1) % 3]);
                (a.W.Y < h ? unter : ueber).Add(a);
                if ((a.W.Y < h) != (b.W.Y < h) && MathF.Abs(b.W.Y - a.W.Y) > 1e-7f)
                {
                    var t = (h - a.W.Y) / (b.W.Y - a.W.Y);
                    var s = (Vector3.Lerp(a.L, b.L, t), Vector3.Lerp(a.W, b.W, t), Vector3.Lerp(a.F, b.F, t));
                    unter.Add(s);
                    ueber.Add(s);
                }
            }
            var stuecke = new List<((Vector3 L, Vector3 W, Vector3 F)[] D, bool Unten)>();
            foreach (var (vieleck, unten) in new[] { (ueber, false), (unter, true) })
            {
                for (var k = 1; k + 1 < vieleck.Count; k++)
                {
                    stuecke.Add(([vieleck[0], vieleck[k], vieleck[k + 1]], unten));
                }
            }
            for (var i = 0; i < stuecke.Count; i++)
            {
                Setzen(i == 0 ? d : f.Count / 3, stuecke[i].D, stuecke[i].Unten, d);
            }
        }
        return ([.. e], [.. f], ef is null ? null : [.. ef]);
    }
}
