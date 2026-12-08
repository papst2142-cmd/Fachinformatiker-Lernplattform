using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Weitere Tueren der Modelle in Wandfarbe (Weisungen P12-645, P12-647): Wandfarbe und Tuererkennung (Schaufenster, Griff, Wand daneben),
/// glatte Wand (Tuer flach in die Wandebene, Farbverlauf des Putzes). Teil-Datei von <see cref="StadtTueren"/>.
/// </summary>
public static partial class StadtTueren
{
    /// <summary>Gegenprobe Weisung P12-647 Fund 2: weggefaerbte Tueren behalten ihre Form (Laibung, Stufe, Sturz; nur Tests, je Ablauf).</summary>
    public static bool FlachAltFuerTests { get => FlachAlt.Value; set => FlachAlt.Value = value; }
    private static readonly AsyncLocal<bool> FlachAlt = new();

    /// <summary>
    /// Weisung P12-647 Fund 2 (Lindenau: Umriss und roter Strich, wo die Seitentuer war): die weggefaerbten Dreiecke einer Tuer werden in
    /// die Ebene der Wand gelegt (Tiefe <paramref name="wand"/>). Laibung, Sturz und Stufe werden dabei zu Linien ohne Flaeche, das
    /// Tuerblatt liegt buendig in der Wand und hat deren Normale (gleiche Schattierung, gleiche Wandtextur); keine Kante bleibt sichtbar.
    /// </summary>
    private static float[] Flach(GrafikModell gm, Matrix4x4 lage, IReadOnlyList<int> dreiecke, Vector2 mitte, Vector2 aussen, float wand)
    {
        // A 1.54.0 (H-11): rechnerfest, Matrix4x4.Invert rechnet auf ARM im letzten Bit anders
        if (!MatrixUmkehr.Invertieren(lage, out var zurueck))
        {
            return gm.Ecken;
        }
        var ecken = (float[])gm.Ecken.Clone();
        var raus = new Vector3(aussen.X, 0, aussen.Y);
        foreach (var d in dreiecke)
        {
            for (var k = 0; k < 3; k++)
            {
                var i = (d * 9) + (k * 3);
                var w = Vector3.Transform(new Vector3(ecken[i], ecken[i + 1], ecken[i + 2]), lage);
                var tiefe = -Vector2.Dot(new Vector2(w.X, w.Z) - mitte, aussen);
                var l = Vector3.Transform(w + (raus * (tiefe - wand)), zurueck);
                (ecken[i], ecken[i + 1], ecken[i + 2]) = (l.X, l.Y, l.Z);
            }
            // Rueckseiten (z. B. eines Griffs) laegen jetzt verkehrt herum in der Wand: auf einen Punkt legen (keine Flaeche)
            var a = Vector3.Transform(new Vector3(ecken[d * 9], ecken[(d * 9) + 1], ecken[(d * 9) + 2]), lage);
            var b = Vector3.Transform(new Vector3(ecken[(d * 9) + 3], ecken[(d * 9) + 4], ecken[(d * 9) + 5]), lage);
            var c = Vector3.Transform(new Vector3(ecken[(d * 9) + 6], ecken[(d * 9) + 7], ecken[(d * 9) + 8]), lage);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), raus) < 0)
            {
                for (var k = 1; k < 3; k++)
                {
                    Array.Copy(ecken, d * 9, ecken, (d * 9) + (k * 3), 3);
                }
            }
        }
        return ecken;
    }

    /// <summary>
    /// Weisung P12-647 Fund 2: Tiefe der Wand um eine Tuer (Tiefe mit der groessten Flaeche, auf 0,01 gerundet, der Dreiecke in <paramref name="farbe"/>, die zur Wand zeigen,
    /// seitlich bis 0,6 neben der Tuer und bis 0,15 vor oder hinter ihr); ohne solche die Tiefe der Tuer.
    /// </summary>
    private static float WandTiefe(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer, Vector2 mitte, Vector2 aussen, Vector3 farbe)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        var drin = tuer.Dreiecke.ToHashSet();
        var flaechen = new Dictionary<int, float>();
        var summen = new Dictionary<int, float>();
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            if (drin.Contains(d) || Vector3.Distance(gm.Farbe(d), farbe) > 0.01f)
            {
                continue;
            }
            var (a, b, c) = Ecken(gm, d, lage);
            var n = Vector3.Cross(b - a, c - a);
            var f = n.Length() / 2;
            if (f < 1e-6f || MathF.Abs(Vector3.Dot(n / (2 * f), new Vector3(aussen.X, 0, aussen.Y))) < 0.99f)
            {
                continue;
            }
            var m = (a + b + c) / 3;
            var r = new Vector2(m.X, m.Z) - mitte;
            var q = Vector2.Dot(r, quer);
            var tiefe = -Vector2.Dot(r, aussen);
            if (q < tuer.A1 - 0.6f || q > tuer.A2 + 0.6f || MathF.Abs(tiefe - tuer.Tiefe) > 0.15f || MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) > tuer.Oben + 0.3f)
            {
                continue;
            }
            var k = (int)MathF.Round(tiefe * 100);
            flaechen[k] = flaechen.GetValueOrDefault(k) + f;
            summen[k] = summen.GetValueOrDefault(k) + (tiefe * f);
        }
        // genaue Tiefe (Flaechenmittel) der Ebene mit der groessten Flaeche, sonst bleibt eine Stufe bis 0,005 als Linie sichtbar
        if (flaechen.Count == 0)
        {
            return tuer.Tiefe;
        }
        var beste = flaechen.OrderByDescending(w => w.Value).ThenBy(w => w.Key).First().Key;
        return summen[beste] / flaechen[beste];
    }

    /// <summary>
    /// Bildpruefung P12-647 (Gewerbehof Stufe 3: die weggefaerbte Tuer stand als hellerer Fleck im Putz): hat die Wand einen Farbverlauf
    /// je Ecke (heller nach oben), bekommen die weggefaerbten Dreiecke an jeder Ecke die Farbe, die die Wand gleicher Farbe daneben in
    /// derselben Hoehe hat (linear zwischen den Hoehen ihrer Ecken). Ohne Verlauf am Modell oder ohne Wand daneben: null (einfarbig).
    /// </summary>
    private static byte[]? Verlauf(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer, IReadOnlyList<int> weg, Vector2 mitte, Vector2 aussen, Vector3 farbe, byte[] farben)
    {
        if (gm.EckFarben is not { } alt)
        {
            return null;
        }
        var quer = new Vector2(-aussen.Y, aussen.X);
        var raus = new Vector3(aussen.X, 0, aussen.Y);
        var drin = weg.ToHashSet();
        var proHoehe = new SortedDictionary<int, (Vector3 Summe, int Zahl)>();
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            if (drin.Contains(d) || Vector3.Distance(gm.Farbe(d), farbe) > 0.01f)
            {
                continue;
            }
            var (a, b, c) = Ecken(gm, d, lage);
            var n = Vector3.Cross(b - a, c - a);
            if (n.Length() < 1e-6f || Vector3.Dot(Vector3.Normalize(n), raus) < 0.99f)
            {
                continue;
            }
            var m = (a + b + c) / 3;
            var r = new Vector2(m.X, m.Z) - mitte;
            var q = Vector2.Dot(r, quer);
            if (q < tuer.A1 - 0.6f || q > tuer.A2 + 0.6f || MathF.Abs(-Vector2.Dot(r, aussen) - tuer.Tiefe) > 0.15f)
            {
                continue;
            }
            Vector3[] p = [a, b, c];
            for (var k = 0; k < 3; k++)
            {
                var h = (int)MathF.Round(p[k].Y * 1000);
                var w = proHoehe.GetValueOrDefault(h);
                proHoehe[h] = (w.Summe + gm.EckFarbe(d, k), w.Zahl + 1);
            }
        }
        if (proHoehe.Count < 2)
        {
            return null;
        }
        var stuetz = proHoehe.Select(w => (Y: w.Key / 1000f, F: w.Value.Summe / w.Value.Zahl)).ToList();
        Vector3 Bei(float y)
        {
            if (y <= stuetz[0].Y)
            {
                return stuetz[0].F;
            }
            for (var i = 1; i < stuetz.Count; i++)
            {
                if (y <= stuetz[i].Y)
                {
                    var t = (y - stuetz[i - 1].Y) / (stuetz[i].Y - stuetz[i - 1].Y);
                    return Vector3.Lerp(stuetz[i - 1].F, stuetz[i].F, t);
                }
            }
            return stuetz[^1].F;
        }
        var neu = (byte[])alt.Clone();
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            if (farben[d * 3] == gm.Farben[d * 3] && farben[(d * 3) + 1] == gm.Farben[(d * 3) + 1] && farben[(d * 3) + 2] == gm.Farben[(d * 3) + 2])
            {
                continue;
            }
            var (a, b, c) = Ecken(gm, d, lage);
            Vector3[] p = [a, b, c];
            for (var k = 0; k < 3; k++)
            {
                // jetzt weggefaerbt (Dreiecke dieser Tuer): Farbe der Wand in dieser Hoehe; frueher weggefaerbte behalten ihre Eckfarben
                var f = drin.Contains(d) ? Bei(p[k].Y) * 255f : new Vector3(farben[d * 3], farben[(d * 3) + 1], farben[(d * 3) + 2]);
                neu[(d * 9) + (k * 3)] = (byte)Math.Clamp(MathF.Round(f.X), 0, 255);
                neu[(d * 9) + (k * 3) + 1] = (byte)Math.Clamp(MathF.Round(f.Y), 0, 255);
                neu[(d * 9) + (k * 3) + 2] = (byte)Math.Clamp(MathF.Round(f.Z), 0, 255);
            }
        }
        return neu;
    }

    /// <summary>Farbe der Wand um eine Modell-Tuer: groesste Flaeche gleicher Farbe in ihrer Ebene (ohne Tuer, ohne Glas), sonst Grau.</summary>
    private static Vector3 Wandfarbe(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer, Vector2 mitte, Vector2 aussen) =>
        WandfarbeGefunden(gm, lage, tuer, mitte, aussen) ?? new Vector3(0.56f, 0.57f, 0.6f);

    /// <summary>
    /// Weisung P12-645: ist dieses dunkle Rechteck eine weitere Tuer, die in Wandfarbe soll? Nur, wenn daneben in seiner Ebene eine Wand
    /// mit eigener Farbe liegt und das Rechteck nicht selbst diese Farbe hat (sonst ist es ein Stueck dunkle Wand, z. B. ein
    /// Ziegelpfeiler zwischen zwei Boegen, Gewerbehof).
    /// </summary>
    public static bool IstWeitereTuer(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer, Vector2 mitte, Vector2 aussen)
    {
        if (WandfarbeGefunden(gm, lage, tuer, mitte, aussen) is not { } wand)
        {
            return false;
        }
        return tuer.Dreiecke.Count > 0 && (Vector3.Distance(Hauptfarbe(gm, lage, tuer), wand) > 0.05f || MitGlasUndGriff(gm, lage, tuer, mitte, aussen))
            && WandDaneben(gm, lage, tuer, mitte, aussen) && !IstSchaufenster(gm, lage, tuer, mitte, aussen);
    }

    /// <summary>Farbe der groessten Flaeche einer Modell-Tuer.</summary>
    private static Vector3 Hauptfarbe(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer)
    {
        var flaechen = new Dictionary<Vector3, float>();
        foreach (var d in tuer.Dreiecke)
        {
            var (a, b, c) = Ecken(gm, d, lage);
            flaechen[gm.Farbe(d)] = flaechen.GetValueOrDefault(gm.Farbe(d)) + (Vector3.Cross(b - a, c - a).Length() / 2);
        }
        return flaechen.Count > 0 ? flaechen.MaxBy(w => w.Value).Key : default;
    }

    /// <summary>
    /// Weisung P12-647 Fund 1 (Gewerbehof Stufe 3, rechte Oeffnung im weissen Teil): eine Oeffnung mit Glas und Griff ist eine Tuer, auch
    /// wenn ihr Rahmen die Farbe eines dunklen Wandbands hat (ein Ziegelpfeiler hat weder Glas noch Griff).
    /// </summary>
    public static bool MitGlasUndGriff(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer, Vector2 mitte, Vector2 aussen) =>
        TuerGlas(gm, lage, tuer, mitte, aussen).Any() && HatGriff(gm, lage, tuer, mitte, aussen);

    /// <summary>
    /// Weisung P12-647 Fund 1 (Gewerbehof Stufe 3, linke Oeffnung im weissen Teil): breites Glas bis zum Boden (mindestens 65 % der Breite)
    /// ohne Griff ist ein Schaufenster und bleibt. Griff = kleines Stueck (hoechstens 0,1 breit, kein Glas) innerhalb der Oeffnung, 0,005 bis 0,08 vor ihrer Ebene, zwischen 30 %
    /// und 80 % ihrer Hoehe.
    /// </summary>
    public static bool IstSchaufenster(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer, Vector2 mitte, Vector2 aussen)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        float g1 = float.MaxValue, g2 = float.MinValue;
        foreach (var d in TuerGlas(gm, lage, tuer, mitte, aussen))
        {
            var (a, b, c) = Ecken(gm, d, lage);
            if (MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) > 0.08f)
            {
                continue;
            }
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                var q = Vector2.Dot(new Vector2(p.X, p.Z) - mitte, quer);
                (g1, g2) = (MathF.Min(g1, q), MathF.Max(g2, q));
            }
        }
        // Glas bis zum Boden ueber mindestens 65 % der Breite (eine Tuer mit schmalem Glasstreifen, Lindenau, bleibt eine Tuer)
        if (g2 < g1 || g2 - g1 < (tuer.A2 - tuer.A1) * 0.65f)
        {
            return false;
        }
        return !HatGriff(gm, lage, tuer, mitte, aussen);
    }

    /// <summary>Griff = kleines Stueck (hoechstens 0,1 breit, kein Glas) innerhalb der Oeffnung, 0,005 bis 0,08 vor ihrer Ebene, zwischen 30 % und 80 % ihrer Hoehe.</summary>
    public static bool HatGriff(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer, Vector2 mitte, Vector2 aussen)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            if (IstGlas(gm.Farbe(d)))
            {
                continue;
            }
            var (a, b, c) = Ecken(gm, d, lage);
            float qmin = float.MaxValue, qmax = float.MinValue, tmin = float.MaxValue, tmax = float.MinValue;
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                var r = new Vector2(p.X, p.Z) - mitte;
                (qmin, qmax) = (MathF.Min(qmin, Vector2.Dot(r, quer)), MathF.Max(qmax, Vector2.Dot(r, quer)));
                (tmin, tmax) = (MathF.Min(tmin, -Vector2.Dot(r, aussen)), MathF.Max(tmax, -Vector2.Dot(r, aussen)));
            }
            var y1 = MathF.Min(a.Y, MathF.Min(b.Y, c.Y));
            var y2 = MathF.Max(a.Y, MathF.Max(b.Y, c.Y));
            if (qmin >= tuer.A1 && qmax <= tuer.A2 && qmax - qmin <= 0.1f && tmin >= tuer.Tiefe - 0.08f && tmax <= tuer.Tiefe - 0.005f
                && y1 >= tuer.Oben * 0.3f && y2 <= tuer.Oben * 0.8f)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Bildpruefung P12-645 (Moebelhaus: Fenster im Erker verschwand): eine Tuer sitzt in einer Wand, links und rechts von ihr liegt in
    /// ihrer Ebene bis 0,3 daneben Wand (zwischen 0,1 ueber dem Boden und ihrer Oberkante). Fuellen Fensterrahmen und Sockel eine schmale
    /// Wandflaeche (Erker) von Kante zu Kante, ist das keine Tuer.
    /// </summary>
    private static bool WandDaneben(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer, Vector2 mitte, Vector2 aussen)
    {
        if (WandDanebenAlt.Value)
        {
            return true;
        }
        var quer = new Vector2(-aussen.Y, aussen.X);
        var drin = tuer.Dreiecke.ToHashSet();
        bool links = false, rechts = false;
        for (var d = 0; d < gm.Dreiecke && !(links && rechts); d++)
        {
            if (drin.Contains(d) || IstGlas(gm.Farbe(d)))
            {
                continue;
            }
            var (a, b, c) = Ecken(gm, d, lage);
            float qmin = float.MaxValue, qmax = float.MinValue, dmin = float.MaxValue, dmax = float.MinValue;
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                var r = new Vector2(p.X, p.Z) - mitte;
                (qmin, qmax) = (MathF.Min(qmin, Vector2.Dot(r, quer)), MathF.Max(qmax, Vector2.Dot(r, quer)));
                (dmin, dmax) = (MathF.Min(dmin, -Vector2.Dot(r, aussen)), MathF.Max(dmax, -Vector2.Dot(r, aussen)));
            }
            var y1 = MathF.Min(a.Y, MathF.Min(b.Y, c.Y));
            var y2 = MathF.Max(a.Y, MathF.Max(b.Y, c.Y));
            if (dmax - dmin > 0.02f || MathF.Abs(((dmin + dmax) / 2) - tuer.Tiefe) > 0.05f || y2 < 0.1f || y1 > tuer.Oben)
            {
                continue;
            }
            links |= qmin < tuer.A1 - 0.01f && qmax > tuer.A1 - 0.3f;
            rechts |= qmax > tuer.A2 + 0.01f && qmin < tuer.A2 + 0.3f;
        }
        return links && rechts;
    }

    private static Vector3? WandfarbeGefunden(GrafikModell gm, Matrix4x4 lage, ModellTuer tuer, Vector2 mitte, Vector2 aussen, bool neben = false)
    {
        var quer = new Vector2(-aussen.Y, aussen.X);
        var drin = tuer.Dreiecke.ToHashSet();
        var flaechen = new Dictionary<Vector3, float>();
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            var f = new Vector3(gm.Farben[d * 3], gm.Farben[(d * 3) + 1], gm.Farben[(d * 3) + 2]) / 255f;
            if (drin.Contains(d) || IstGlas(f))
            {
                continue;
            }
            var (a, b, c) = Ecken(gm, d, lage);
            float qmin = float.MaxValue, qmax = float.MinValue, dmin = float.MaxValue, dmax = float.MinValue;
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                var r = new Vector2(p.X, p.Z) - mitte;
                (qmin, qmax) = (MathF.Min(qmin, Vector2.Dot(r, quer)), MathF.Max(qmax, Vector2.Dot(r, quer)));
                (dmin, dmax) = (MathF.Min(dmin, -Vector2.Dot(r, aussen)), MathF.Max(dmax, -Vector2.Dot(r, aussen)));
            }
            if (dmax - dmin > 0.02f || MathF.Abs(((dmin + dmax) / 2) - tuer.Tiefe) > 0.05f || qmax < tuer.A1 - 0.6f || qmin > tuer.A2 + 0.6f
                || MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) > tuer.Oben + 0.3f)
            {
                continue;
            }
            // nur die Wand seitlich neben der Tuer, in Tuerhoehe (nicht das Band darueber)
            if (neben && (MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) < 0.1f || MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) > tuer.Oben - 0.05f
                || (qmax > tuer.A1 + 0.01f && qmin < tuer.A2 - 0.01f)))
            {
                continue;
            }
            flaechen[f] = flaechen.GetValueOrDefault(f) + (Vector3.Cross(b - a, c - a).Length() / 2);
        }
        return flaechen.Count > 0 ? flaechen.MaxBy(w => w.Value).Key : null;
    }
}
