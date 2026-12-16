// A 1.64.0 (Weisung P12-917 Punkt 6, von Nico bestaetigt P12-918: "Haende deutlich gelblicher/heller als Gesicht und Hals. Ein Hautton
// fuer Gesicht, Hals und Haende"; P12-929: gilt fuer jede Hautstufe). Ursache: die Haut-Textur der Quelle (Universal Base Characters,
// eine Textur fuer den ganzen Koerper) ist je Koerperteil verschieden gemalt. Gemessen (Median der Bildpunkte je Teil, Teil = Knochen
// mit dem groessten Gewicht der Ecken eines Dreiecks): Mann Gesicht 156/111/77, Hals 173/125/85, Hand 170/113/77; Frau Gesicht
// 170/120/82, Hand 170/111/74. Da die Farbe der Wahl die ganze Textur gleich malnimmt, bleibt der Unterschied bei jeder Hautstufe.
// Ausgleich beim Bau (keine Rechnung im Spiel): je Teil der Faktor Median aller Hautpunkte / Median Teil je Kanal (so bleibt das
// Mittel der Textur und damit die gewaehlte Hautfarbe, FigurFarbPruefung), je Ecke gesetzt, einige
// Schritte mit den Nachbarecken geglaettet (kein Sprung an der Grenze zweier Teile) und ueber die Dreiecke in die Textur gemalt
// (baryzentrisch, dazu Rand nach aussen gegen Saeume beim Verkleinern). Falten und Zeichnung der Textur bleiben.
// Pruefung (FigurPruefung "hautton"): Median Hand, Unterarm und Hals je Kanal hoechstens Grenze von Gesicht entfernt; Gegenprobe die
// Textur der Quelle (verkleinert in tests/Lernplattform.Tests/Testdaten/figur_haut_quelle_<koerper>.png) muss rot sein.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurHautTon
{
    /// <summary>Hoechste Abweichung je Kanal (Anteil) der Teile vom Gesicht. 3 %: der kleinste Unterschied, den man an zwei
    /// nebeneinander liegenden Hautflaechen sieht, liegt bei etwa 2-4 % Helligkeit; die Quelle lag bei 6-11 %.</summary>
    public const float Grenze = 0.03f;

    /// <summary>Glaettungsschritte der Faktoren ueber die Nachbarecken.</summary>
    public const int Glaetten = 3;

    /// <summary>Rand (Bildpunkte), um den der Faktor ueber die Dreiecke hinaus gemalt wird.</summary>
    public const int Rand = 4;

    /// <summary>Teil eines Knochens: kopf, hals, hand (mit Fingern), unterarm, oberarm oder rumpf.</summary>
    public static string Teil(string knochen)
    {
        var b = knochen.ToLowerInvariant();
        return b.Contains("hand") || b.Contains("thumb") || b.Contains("index") || b.Contains("middle") || b.Contains("ring") || b.Contains("pinky") ? "hand"
            : b.Contains("lowerarm") || b.Contains("forearm") ? "unterarm"
            : b.Contains("head") ? "kopf"
            : b.Contains("neck") ? "hals"
            : b.Contains("upperarm") ? "oberarm"
            : "rumpf";
    }

    /// <summary>Gepruefte Teile (sichtbar bei Alltag und kurzen Aermeln) gegen das Gesicht.</summary>
    public static readonly string[] Geprueft = ["hals", "hand", "unterarm"];

    /// <summary>Teil je Ecke (Knochen mit dem groessten Gewicht).</summary>
    public static string[] TeileJeEcke(Mesh netz, Skin skin, Skeleton3D sk)
    {
        var ar = netz.SurfaceGetArrays(0);
        var bo = (int[])ar[(int)Mesh.ArrayType.Bones];
        var we = (float[])ar[(int)Mesh.ArrayType.Weights];
        var n = ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length;
        var st = bo.Length / n;
        var teile = new string[n];
        var cache = new Dictionary<int, string>();
        for (var i = 0; i < n; i++)
        {
            var best = 0;
            for (var q = 1; q < st; q++) { if (we[(i * st) + q] > we[(i * st) + best]) { best = q; } }
            var b = bo[(i * st) + best];
            if (!cache.TryGetValue(b, out var t)) { t = cache[b] = Teil(FigurNetz.KnochenName(sk, skin, b)); }
            teile[i] = t;
        }
        return teile;
    }

    private static float Kreuz(Vector2 p, Vector2 q, Vector2 r) => ((q.X - p.X) * (r.Y - p.Y)) - ((q.Y - p.Y) * (r.X - p.X));

    /// <summary>Jedes Dreieck in UV ueber das Bild (b = Bildpunkt, i0..i2 = Ecken, w0..w2 = baryzentrische Gewichte), jeder Bildpunkt einmal.</summary>
    private static void Rastern(Vector2[] uv, int[] idx, int w, int h, Action<int, int, int, int, float, float, float> b)
    {
        var gesehen = new bool[w * h];
        var groesse = new Vector2(w, h);
        for (var t = 0; t + 2 < idx.Length; t += 3)
        {
            var (i0, i1, i2) = (idx[t], idx[t + 1], idx[t + 2]);
            Vector2 U(int i) => new Vector2(uv[i].X - Mathf.Floor(uv[i].X), uv[i].Y - Mathf.Floor(uv[i].Y)) * groesse;
            // Dreiecke ueber die Kachelgrenze (UV-Wiederholung) nicht malen
            var (a0, a1, a2) = (uv[i0] * groesse, uv[i1] * groesse, uv[i2] * groesse);
            if (Mathf.Floor(uv[i0].X) != Mathf.Floor(uv[i1].X) || Mathf.Floor(uv[i0].X) != Mathf.Floor(uv[i2].X)
                || Mathf.Floor(uv[i0].Y) != Mathf.Floor(uv[i1].Y) || Mathf.Floor(uv[i0].Y) != Mathf.Floor(uv[i2].Y)) { continue; }
            (a0, a1, a2) = (U(i0), U(i1), U(i2));
            var fl = Kreuz(a0, a1, a2);
            if (Math.Abs(fl) < 1e-8f) { continue; }
            var x0 = Math.Max(0, (int)Math.Floor(Math.Min(a0.X, Math.Min(a1.X, a2.X))));
            var x1 = Math.Min(w - 1, (int)Math.Ceiling(Math.Max(a0.X, Math.Max(a1.X, a2.X))));
            var y0 = Math.Max(0, (int)Math.Floor(Math.Min(a0.Y, Math.Min(a1.Y, a2.Y))));
            var y1 = Math.Min(h - 1, (int)Math.Ceiling(Math.Max(a0.Y, Math.Max(a1.Y, a2.Y))));
            for (var y = y0; y <= y1; y++)
            {
                for (var x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    var w0 = Kreuz(a1, a2, p) / fl;
                    var w1 = Kreuz(a2, a0, p) / fl;
                    var w2 = 1f - w0 - w1;
                    if (w0 < -1e-4f || w1 < -1e-4f || w2 < -1e-4f || gesehen[(y * w) + x]) { continue; }
                    gesehen[(y * w) + x] = true;
                    b((y * w) + x, i0, i1, i2, w0, w1, w2);
                }
            }
        }
    }

    /// <summary>Median je Kanal der Bildpunkte je Teil (nur Dreiecke, deren drei Ecken im selben Teil liegen).</summary>
    public static Dictionary<string, Vector3> Mediane(Image bild, Mesh netz, string[] teile)
    {
        // Kopie: ohne Grafikchip (--headless) gibt GetImage das gespeicherte Bild selbst zurueck, Aendern veraenderte die Textur (A 1.65.0)
        if (bild.IsCompressed()) { bild = (Image)bild.Duplicate(); bild.Decompress(); }
        var ar = netz.SurfaceGetArrays(0);
        var uv = (Vector2[])ar[(int)Mesh.ArrayType.TexUV];
        var idx = (int[])ar[(int)Mesh.ArrayType.Index];
        var (w, h) = (bild.GetWidth(), bild.GetHeight());
        var px = new Dictionary<string, (List<float> R, List<float> G, List<float> B)>();
        Rastern(uv, idx, w, h, (p, i0, i1, i2, _, _, _) =>
        {
            if (teile[i0] != teile[i1] || teile[i0] != teile[i2]) { return; }
            if (!px.TryGetValue(teile[i0], out var l)) { px[teile[i0]] = l = ([], [], []); }
            var c = bild.GetPixel(p % w, p / w);
            l.R.Add(c.R);
            l.G.Add(c.G);
            l.B.Add(c.B);
        });
        static float Med(List<float> l)
        {
            l.Sort();
            return l[l.Count / 2];
        }
        return px.Where(x => x.Value.R.Count > 0).ToDictionary(x => x.Key, x => new Vector3(Med(x.Value.R), Med(x.Value.G), Med(x.Value.B)));
    }

    /// <summary>Groesste Abweichung je Kanal (Anteil) eines geprueften Teils vom Gesicht; fehlt ein Teil, zaehlt er nicht.</summary>
    public static (float Wert, string Teil) Abweichung(Dictionary<string, Vector3> med)
    {
        if (!med.TryGetValue("kopf", out var kopf)) { return (1f, "kopf fehlt"); }
        var schlecht = (Wert: 0f, Teil: "");
        foreach (var t in Geprueft)
        {
            if (!med.TryGetValue(t, out var m)) { continue; }
            for (var c = 0; c < 3; c++)
            {
                var a = Math.Abs((m[c] / Math.Max(kopf[c], 1e-3f)) - 1f);
                if (a > schlecht.Wert) { schlecht = (a, t); }
            }
        }
        return schlecht;
    }

    /// <summary>
    /// Textur mit gleichem Hautton: je Teil Faktor Median aller Hautpunkte / Teil (je Kanal), je Ecke, geglaettet, in die Textur gemalt.
    /// </summary>
    public static Image Ausgleichen(Image quelle, Mesh netz, string[] teile, Action<string>? melde = null)
    {
        var bild = (Image)quelle.Duplicate();
        if (bild.IsCompressed()) { bild.Decompress(); }
        bild.Convert(Image.Format.Rgba8);
        // Ziel: Median aller Hautpunkte (so bleibt das Mittel der Textur, mit dem die Farbe der Wahl rechnet, etwa gleich;
        // FigurFarbPruefung: gewaehlte = gezeigte Hautfarbe); Gesicht, Hals und Haende bekommen alle diesen Ton
        var ziel = Mediane(bild, netz, [.. teile.Select(_ => "alle")])["alle"];
        // mehrere Durchgaenge: das Glaetten an den Grenzen der Teile laesst nach dem ersten Durchgang einen Rest (gemessen bis 3,8 %)
        for (var d = 0; d < Durchgaenge; d++)
        {
            melde?.Invoke($"  hautton durchgang {d + 1}");
            Schritt(bild, netz, teile, ziel, melde);
        }
        Farbton(bild, netz, teile, ziel, melde);
        return bild;
    }

    /// <summary>Halbe Breite (Bildpunkte bei 1024) des Feldes, in dem der Farbton gemittelt wird (Fix C).</summary>
    public const int FarbtonRadius = 24;

    /// <summary>Hoechste Abweichung des Medians eines geprueften Teils vom Gesicht nach dem Farbton (Fix C; ohne Ausgleich Mann
    /// Unterarm 3,4 %, Grenze der Pruefung 3 %).</summary>
    public const float FarbtonRest = 0.02f;

    /// <summary>
    /// A 1.65.0 (Weisung P12-932 Fix C, Meldung B2P-45 Ursache 2: der Handruecken der Frau ist in der Textur gelblicher als die Wange,
    /// das Gesicht roetlicher als der Median des Kopfes): der Farbton (Gruen/Rot, Blau/Rot) der Haut-Textur wird ortsweise auf den des
    /// Ziels gebracht; danach wird ein gepruefter Teil, dessen Median mehr als FarbtonRest vom Gesicht abweicht, gleichmaessig je Kanal
    /// auf FarbtonRest zurueckgeholt (FigurPruefung hautton). Je Teil (Kopf, Hals, Hand, ...) wird die Textur in einem Feld von etwa <see cref="FarbtonRadius"/> Bildpunkten
    /// gemittelt (nur Bildpunkte desselben Teils, dreimal ein Kastenfilter = fast Gauss); jeder Bildpunkt wird mit Ziel / Feldmittel
    /// malgenommen, wobei die Helligkeit des Feldes bleibt. So hat jede Stelle im Mittel den Farbton der gewaehlten Haut, Falten,
    /// Poren und kleine Zeichnung (Lippen, Naegel) bleiben gegen ihre Umgebung erhalten, die Helligkeit aendert sich nicht.
    /// </summary>
    private static void Farbton(Image bild, Mesh netz, string[] teile, Vector3 ziel, Action<string>? melde)
    {
        var ar = netz.SurfaceGetArrays(0);
        var uv = (Vector2[])ar[(int)Mesh.ArrayType.TexUV];
        var idx = (int[])ar[(int)Mesh.ArrayType.Index];
        var (w, h) = (bild.GetWidth(), bild.GetHeight());
        var namen = teile.Distinct().Order(StringComparer.Ordinal).ToList();
        var teil = new int[w * h];
        Array.Fill(teil, -1);
        Rastern(uv, idx, w, h, (p, i0, _, _, _, _, _) => teil[p] = namen.IndexOf(teile[i0]));
        var d = bild.GetData();
        var r = Math.Max(2, FarbtonRadius * w / 1024);
        var faktor = new float[w * h * 3];
        var gesetzt = new bool[w * h];
        // je Teil Feldmittel; Bildpunkte ausserhalb aller Dreiecke (Rand fuer Mipmaps) bekommen das Mittel aller Teile
        for (var t = -1; t < namen.Count; t++)
        {
            var zy = Hell(ziel.X, ziel.Y, ziel.Z);
            var m = new float[w * h];
            var c = new float[3][];
            for (var k = 0; k < 3; k++) { c[k] = new float[w * h]; }
            for (var i = 0; i < w * h; i++)
            {
                if (teil[i] < 0 || (t >= 0 && teil[i] != t)) { continue; }
                m[i] = 1f;
                for (var k = 0; k < 3; k++) { c[k][i] = d[(i * 4) + k] / 255f; }
            }
            foreach (var feld in c.Append(m))
            {
                for (var n = 0; n < 3; n++) { Kasten(feld, w, h, r); }
            }
            for (var i = 0; i < w * h; i++)
            {
                var gehoert = t >= 0 ? teil[i] == t : teil[i] < 0;
                if (!gehoert || m[i] < 1e-4f) { continue; }
                var (fr, fg, fb) = (c[0][i] / m[i], c[1][i] / m[i], c[2][i] / m[i]);
                var y = Hell(fr, fg, fb) / zy;
                faktor[i * 3] = ziel.X * y / Math.Max(fr, 1e-3f);
                faktor[(i * 3) + 1] = ziel.Y * y / Math.Max(fg, 1e-3f);
                faktor[(i * 3) + 2] = ziel.Z * y / Math.Max(fb, 1e-3f);
                gesetzt[i] = true;
            }
        }
        for (var i = 0; i < w * h; i++)
        {
            if (!gesetzt[i]) { continue; }
            for (var k = 0; k < 3; k++) { d[(i * 4) + k] = (byte)Math.Clamp(Math.Round(d[(i * 4) + k] * faktor[(i * 3) + k]), 0, 255); }
        }
        bild.SetData(w, h, false, Image.Format.Rgba8, d);
        // je geprueftem Teil gleichmaessig je Kanal nur so weit zurueck, dass sein Median hoechstens FarbtonRest vom Gesicht
        // abweicht (FigurPruefung hautton, Grenze 3 %); kleinste Aenderung, damit das Spielbild den Farbton des Ziels behaelt
        var nach = Mediane(bild, netz, teile);
        if (nach.TryGetValue("kopf", out var kopfM))
        {
            var fj = namen.Select(n =>
            {
                if (!Geprueft.Contains(n) || !nach.TryGetValue(n, out var q)) { return Vector3.One; }
                var f = Vector3.One;
                for (var k = 0; k < 3; k++)
                {
                    var v = q[k] / Math.Max(kopfM[k], 1e-3f);
                    if (v > 1f + FarbtonRest) { f[k] = (1f + FarbtonRest) / v; }
                    if (v < 1f - FarbtonRest) { f[k] = (1f - FarbtonRest) / v; }
                }
                return f;
            }).ToArray();
            d = bild.GetData();
            for (var i = 0; i < w * h; i++)
            {
                if (teil[i] < 0) { continue; }
                var f = fj[teil[i]];
                for (var k = 0; k < 3; k++) { d[(i * 4) + k] = (byte)Math.Clamp(Math.Round(d[(i * 4) + k] * f[k]), 0, 255); }
            }
            bild.SetData(w, h, false, Image.Format.Rgba8, d);
            melde?.Invoke(string.Create(CultureInfo.InvariantCulture, $"  hautton farbton rest: {string.Join(", ", namen.Select((n, j) => $"{n} {fj[j].X:0.000}/{fj[j].Y:0.000}/{fj[j].Z:0.000}"))}"));
        }
        melde?.Invoke(string.Create(CultureInfo.InvariantCulture, $"  hautton farbton ortsweise: radius {r}, ziel {Hex(ziel)}"));
    }

    private static float Hell(float r, float g, float b) => (0.299f * r) + (0.587f * g) + (0.114f * b);

    /// <summary>Kastenfilter (Summe / Flaeche) in x und y, Rand abgeschnitten.</summary>
    private static void Kasten(float[] f, int w, int h, int r)
    {
        var z = new float[Math.Max(w, h) + 1];
        var neu = new float[w * h];
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++) { z[x + 1] = z[x] + f[(y * w) + x]; }
            for (var x = 0; x < w; x++) { neu[(y * w) + x] = (z[Math.Min(w, x + r + 1)] - z[Math.Max(0, x - r)]) / ((2 * r) + 1); }
        }
        for (var x = 0; x < w; x++)
        {
            for (var y = 0; y < h; y++) { z[y + 1] = z[y] + neu[(y * w) + x]; }
            for (var y = 0; y < h; y++) { f[(y * w) + x] = (z[Math.Min(h, y + r + 1)] - z[Math.Max(0, y - r)]) / ((2 * r) + 1); }
        }
    }

    private static readonly Dictionary<(ulong, int, ulong), Vector3> UvMedianJe = [];

    /// <summary>Feld der Richtungen (Breite x Laenge) und Spielraum (Anteil des Abstands) fuer die aeussere Schicht.</summary>
    public const int AussenBreite = 24, AussenLaenge = 48;
    public const float AussenSpiel = 0.03f;

    /// <summary>
    /// Nur die Dreiecke der aeusseren Schicht (was man von aussen sieht): je Richtung vom Mittelpunkt des Netzes die Dreiecke, deren
    /// Mitte hoechstens <see cref="AussenSpiel"/> unter dem weitesten Dreieck dieser Richtung liegt. Haar besteht aus Schalen
    /// uebereinander; die inneren (andere Stellen der Textur, oft dunkler) sieht man nicht und zaehlen fuer die Farbe nicht.
    /// </summary>
    public static int[] Aussen(Vector3[] ecken, int[] idx)
    {
        if (idx.Length < 3) { return idx; }
        var a = new Aabb(ecken[idx[0]], Vector3.Zero);
        foreach (var i in idx) { a = a.Expand(ecken[i]); }
        var mitte = a.GetCenter();
        var n = idx.Length / 3;
        var feld = new int[n];
        var weit = new float[n];
        var hoechst = new float[AussenBreite * AussenLaenge];
        for (var t = 0; t < n; t++)
        {
            var c = ((ecken[idx[3 * t]] + ecken[idx[(3 * t) + 1]] + ecken[idx[(3 * t) + 2]]) / 3f) - mitte;
            var r = c.Length();
            var br = Math.Clamp((int)((Math.Acos(Math.Clamp(c.Y / Math.Max(r, 1e-6f), -1f, 1f)) / Math.PI) * AussenBreite), 0, AussenBreite - 1);
            var la = Math.Clamp((int)(((Math.Atan2(c.Z, c.X) / (2 * Math.PI)) + 0.5) * AussenLaenge), 0, AussenLaenge - 1);
            feld[t] = (br * AussenLaenge) + la;
            weit[t] = r;
            hoechst[feld[t]] = Math.Max(hoechst[feld[t]], r);
        }
        var aus = new List<int>(idx.Length);
        for (var t = 0; t < n; t++)
        {
            if (weit[t] >= hoechst[feld[t]] * (1f - AussenSpiel)) { aus.AddRange([idx[3 * t], idx[(3 * t) + 1], idx[(3 * t) + 2]]); }
        }
        return [.. aus];
    }

    /// <summary>
    /// A 1.65.0 (Weisung P12-932 Fix B, P12-940 Punkt 4): Median je Kanal der Bildpunkte der Textur, die eine Flaeche eines Netzes
    /// wirklich benutzt (ueber ihre UV-Dreiecke). Bezug fuer das Einfaerben von Haut und Haar: die gewaehlte Farbe geteilt durch diesen
    /// Median ergibt den Faktor (statt des Mittels der ganzen Textur mit leeren und fremden Stellen).
    /// </summary>
    public static Vector3 UvMedian(Texture2D tex, Mesh netz, int flaeche)
    {
        var key = (netz.GetRid().Id, flaeche, tex.GetRid().Id);
        lock (UvMedianJe)
        {
            if (UvMedianJe.TryGetValue(key, out var m)) { return m; }
        }
        // Kopie: ohne Grafikchip (--headless) gibt GetImage das gespeicherte Bild selbst zurueck, Aendern veraenderte die Textur (A 1.65.0)
        var bild = (Image)tex.GetImage().Duplicate();
        if (bild.IsCompressed()) { bild.Decompress(); }
        bild.Convert(Image.Format.Rgba8);
        var d = bild.GetData();
        var (w, h) = (bild.GetWidth(), bild.GetHeight());
        var ar = netz.SurfaceGetArrays(flaeche);
        var uv = (Vector2[])ar[(int)Mesh.ArrayType.TexUV];
        var iv = ar[(int)Mesh.ArrayType.Index];
        int[] idx = iv.VariantType == Variant.Type.Nil ? [.. Enumerable.Range(0, uv.Length)] : iv.AsInt32Array();
        // je Bildpunkt gewichtet mit der Flaeche, die er auf der Figur bedeckt (3D-Flaeche des Dreiecks / seine Bildpunkte): eng
        // gepackte Stellen der Textur (viele Bildpunkte auf wenig Figur) zaehlen so nicht mehr als das, was man sieht
        var ecken = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
        idx = Aussen(ecken, idx);
        var zahl = new Dictionary<(int, int, int), int>();
        Rastern(uv, idx, w, h, (_, i0, i1, i2, _, _, _) => zahl[(i0, i1, i2)] = zahl.GetValueOrDefault((i0, i1, i2)) + 1);
        var hist = new double[3, 256];
        var summe = 0.0;
        Rastern(uv, idx, w, h, (p, i0, i1, i2, _, _, _) =>
        {
            var g = (double)(ecken[i1] - ecken[i0]).Cross(ecken[i2] - ecken[i0]).Length() / zahl[(i0, i1, i2)];
            for (var k = 0; k < 3; k++) { hist[k, d[(p * 4) + k]] += g; }
            summe += g;
        });
        var med = Vector3.One * 0.55f;
        if (summe > 0)
        {
            for (var k = 0; k < 3; k++)
            {
                var s = 0.0;
                var v = 0;
                while (v < 255 && (s += hist[k, v]) < summe / 2) { v++; }
                med[k] = v / 255f;
            }
        }
        lock (UvMedianJe) { UvMedianJe[key] = med; }
        return med;
    }

    /// <summary>Durchgaenge des Ausgleichs (jeder misst die Teile neu).</summary>
    public const int Durchgaenge = 3;

    private static void Schritt(Image bild, Mesh netz, string[] teile, Vector3 ziel, Action<string>? melde)
    {
        var med = Mediane(bild, netz, teile);
        var ar = netz.SurfaceGetArrays(0);
        var uv = (Vector2[])ar[(int)Mesh.ArrayType.TexUV];
        var idx = (int[])ar[(int)Mesh.ArrayType.Index];
        var n = uv.Length;
        var f = new Vector3[n];
        for (var i = 0; i < n; i++)
        {
            f[i] = med.TryGetValue(teile[i], out var m)
                ? new Vector3(ziel.X / Math.Max(m.X, 1e-3f), ziel.Y / Math.Max(m.Y, 1e-3f), ziel.Z / Math.Max(m.Z, 1e-3f))
                : Vector3.One;
        }
        // Nachbarn ueber die Dreiecke (gleiche Lage = gleiche Ecke: Naehte der UV haben doppelte Ecken)
        var ecken = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
        var lage = new Dictionary<Vector3I, List<int>>();
        for (var i = 0; i < n; i++)
        {
            var k = new Vector3I((int)Mathf.Round(ecken[i].X * 1e4f), (int)Mathf.Round(ecken[i].Y * 1e4f), (int)Mathf.Round(ecken[i].Z * 1e4f));
            if (!lage.TryGetValue(k, out var l)) { lage[k] = l = []; }
            l.Add(i);
        }
        var nachbarn = new HashSet<int>[n];
        for (var i = 0; i < n; i++) { nachbarn[i] = []; }
        for (var t = 0; t + 2 < idx.Length; t += 3)
        {
            for (var a = 0; a < 3; a++)
            {
                nachbarn[idx[t + a]].Add(idx[t + ((a + 1) % 3)]);
                nachbarn[idx[t + a]].Add(idx[t + ((a + 2) % 3)]);
            }
        }
        foreach (var l in lage.Values.Where(l => l.Count > 1))
        {
            foreach (var i in l) { foreach (var j in l) { if (i != j) { nachbarn[i].Add(j); } } }
        }
        for (var s = 0; s < Glaetten; s++)
        {
            var neu = new Vector3[n];
            for (var i = 0; i < n; i++)
            {
                var summe = f[i];
                foreach (var j in nachbarn[i]) { summe += f[j]; }
                neu[i] = summe / (nachbarn[i].Count + 1);
            }
            f = neu;
        }
        var (w, h) = (bild.GetWidth(), bild.GetHeight());
        var feld = new Vector3[w * h];
        var gesetzt = new bool[w * h];
        Rastern(uv, idx, w, h, (p, i0, i1, i2, w0, w1, w2) =>
        {
            feld[p] = (f[i0] * w0) + (f[i1] * w1) + (f[i2] * w2);
            gesetzt[p] = true;
        });
        // Rand nach aussen (Verkleinern und Mipmaps mischen Nachbarpunkte)
        for (var r = 0; r < Rand; r++)
        {
            var neu = (bool[])gesetzt.Clone();
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    if (gesetzt[(y * w) + x]) { continue; }
                    var summe = Vector3.Zero;
                    var z = 0;
                    for (var dy = -1; dy <= 1; dy++)
                    {
                        for (var dx = -1; dx <= 1; dx++)
                        {
                            var (xx, yy) = (x + dx, y + dy);
                            if (xx < 0 || yy < 0 || xx >= w || yy >= h || !gesetzt[(yy * w) + xx]) { continue; }
                            summe += feld[(yy * w) + xx];
                            z++;
                        }
                    }
                    if (z > 0)
                    {
                        feld[(y * w) + x] = summe / z;
                        neu[(y * w) + x] = true;
                    }
                }
            }
            gesetzt = neu;
        }
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                if (!gesetzt[(y * w) + x]) { continue; }
                var c = bild.GetPixel(x, y);
                var k = feld[(y * w) + x];
                bild.SetPixel(x, y, new Color(Math.Clamp(c.R * k.X, 0f, 1f), Math.Clamp(c.G * k.Y, 0f, 1f), Math.Clamp(c.B * k.Z, 0f, 1f), c.A));
            }
        }
        if (melde is not null)
        {
            foreach (var (t, m) in med.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                melde(string.Create(CultureInfo.InvariantCulture, $"  hautton {t}: median {Hex(m)} ziel {Hex(ziel)} faktor {ziel.X / m.X:0.000}/{ziel.Y / m.Y:0.000}/{ziel.Z / m.Z:0.000}"));
            }
        }
    }

    /// <summary>Pruefung je Koerper an der gebauten Figur (Alltag) und Gegenprobe mit der Textur der Quelle.</summary>
    public static string Bericht(List<string> rot)
    {
        var zeilen = new List<string>();
        foreach (var k in new[] { "mann", "frau" })
        {
            var m = FigurModell.Bauen(k, "alltag", "kurz", false, false);
            try
            {
                var mi = m.Haut.First(x => x.Name.ToString() == "Haut_alltag");
                var teile = TeileJeEcke(mi.Mesh, mi.Skin, m.Skelett);
                var tex = (mi.Mesh.SurfaceGetMaterial(0) as BaseMaterial3D)?.AlbedoTexture ?? throw new InvalidOperationException("Haut ohne Textur");
                var med = Mediane(tex.GetImage(), mi.Mesh, teile);
                var (wert, teil) = Abweichung(med);
                var pfad = ProjectSettings.GlobalizePath("res://") + $"../../tests/Lernplattform.Tests/Testdaten/figur_haut_quelle_{k}.png";
                var quelle = Image.LoadFromFile(pfad);
                var (wertAlt, teilAlt) = quelle is null ? (0f, "fehlt") : Abweichung(Mediane(quelle, mi.Mesh, teile));
                if (wert > Grenze) { rot.Add(string.Create(CultureInfo.InvariantCulture, $"Hautton {k}: {teil} weicht {wert * 100:0.0} % vom Gesicht ab (Grenze {Grenze * 100:0} %)")); }
                if (wertAlt <= Grenze) { rot.Add($"Gegenprobe Hautton {k}: Textur der Quelle nicht rot ({teilAlt}, Pruefung blind)"); }
                var teileText = string.Join(",", med.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => $"\"{x.Key}\":\"{Hex(x.Value)}\""));
                zeilen.Add(string.Create(CultureInfo.InvariantCulture,
                    $" {{\"koerper\":\"{k}\",\"abweichung\":{wert:0.0000},\"teil\":\"{teil}\",\"gegenprobe_abweichung\":{wertAlt:0.0000},\"gegenprobe_teil\":\"{teilAlt}\",\"median\":{{{teileText}}}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG hautton {k}: groesste abweichung {wert * 100:0.0} % ({teil}), quelle {wertAlt * 100:0.0} % ({teilAlt}); {teileText}"));
            }
            finally { m.Wurzel.Free(); }
        }
        return string.Join(",\n", zeilen);
    }

    // ---------- Haar (A 1.65.0, P12-940 Punkt 4: Haarfarbe im Spielbild gleich der gewaehlten Farbe) ----------

    /// <summary>Halbmesser (Bildpunkte bei 1024) des Helligkeitsfelds der Haar-Textur.</summary>
    public const int HaarRadius = 8;

    /// <summary>
    /// Gleicht die grobe Helligkeit einer Haar-Textur aus: die Quelle hat ganze Haarstraehnen-Stuecke verschieden hell (Messung
    /// A 1.65.0: sichtbares Haar Frau kurz 173/255, Mann kurz 130/255, Mittel 145), darum zeigte dieselbe gewaehlte Haarfarbe bei
    /// der Frau zu hell und beim Mann zu dunkel. Jeder Bildpunkt wird durch das weiche Helligkeitsfeld (Kasten dreimal, Rand
    /// gewichtet) geteilt und mit dem Median der ganzen Textur malgenommen: feine Straehnen bleiben, alle Stellen sind im Mittel
    /// gleich hell. Gleicher Faktor fuer R, G und B (Farbton bleibt), Alpha bleibt.
    /// </summary>
    public static Image HaarAusgleichen(Image quelle)
    {
        var bild = (Image)quelle.Duplicate();
        if (bild.IsCompressed()) { bild.Decompress(); }
        bild.Convert(Image.Format.Rgba8);
        int w = bild.GetWidth(), h = bild.GetHeight();
        var daten = bild.GetData();
        var hell = new float[w * h];
        var eins = new float[w * h];
        for (var i = 0; i < w * h; i++)
        {
            hell[i] = Hell(daten[(4 * i) + 0], daten[(4 * i) + 1], daten[(4 * i) + 2]) / 255f;
            eins[i] = 1f;
        }
        var sortiert = (float[])hell.Clone();
        Array.Sort(sortiert);
        var median = sortiert[sortiert.Length / 2];
        var feld = (float[])hell.Clone();
        var r = Math.Max(1, HaarRadius * w / 1024);
        for (var d = 0; d < 3; d++) { Kasten(feld, w, h, r); Kasten(eins, w, h, r); }
        for (var i = 0; i < w * h; i++)
        {
            var f = feld[i] / Math.Max(1e-4f, eins[i]);
            var faktor = median / Math.Max(0.02f, f);
            for (var c = 0; c < 3; c++) { daten[(4 * i) + c] = (byte)Math.Clamp((int)Math.Round(daten[(4 * i) + c] * faktor), 0, 255); }
        }
        return Image.CreateFromData(w, h, false, Image.Format.Rgba8, daten);
    }

    /// <summary>Anteil der Richtung von der Kopfmitte in der Normale des Haars (HaarNormalen).</summary>
    public const float HaarRund = 0.7f;

    /// <summary>Kopfmitte unter dem hoechsten Punkt des Haars (Meter).</summary>
    public const float HaarMitteUnterOben = 0.11f;

    /// <summary>
    /// Normalen des Haars runder: die Quelle hat Haarstraehnen-Flaechen, deren Normalen dort, wo man sie sieht (Tolle ueber der
    /// Stirn Mann kurz), nach unten zeigen (Messung A 1.65.0: (0; -0,38; 0,65)); das Haar lag dann ganz im Schatten (Licht 0,78)
    /// und zeigte die gewaehlte Farbe zu dunkel. Jede Normale wird zu 70 % (HaarRund) zur Richtung von der Kopfmitte gedreht
    /// (wie eine Haube, gaengige Weise fuer Haar); die Seite folgt der Vorderseite der Dreiecke (innen bleibt innen). Ecken, Dreiecke, UV und Gewichte bleiben.
    /// </summary>
    public static ArrayMesh HaarNormalen(Mesh netz)
    {
        var alle = Enumerable.Range(0, netz.GetSurfaceCount()).SelectMany(k => (Vector3[])netz.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex]).ToArray();
        var box = new Aabb(alle[0], Vector3.Zero);
        foreach (var p in alle) { box = box.Expand(p); }
        var mitte = box.GetCenter();
        mitte.Y = Math.Max(box.Position.Y, box.End.Y - HaarMitteUnterOben);
        var neu = new ArrayMesh { ResourceName = netz.ResourceName };
        for (var k = 0; k < netz.GetSurfaceCount(); k++)
        {
            var ar = netz.SurfaceGetArrays(k);
            var v = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var n = (Vector3[])ar[(int)Mesh.ArrayType.Normal];
            var idx = (int[])ar[(int)Mesh.ArrayType.Index];
            // Vorderseite je Ecke aus den Dreiecken (Godot: Vorderseite im Uhrzeigersinn, also -(b-a)x(c-a)); der Shader dreht die
            // Normale auf der Rueckseite um, darum zeigt die neue Normale zur Kopfmitte hin, wo die Vorderseite nach innen zeigt
            var vorder = new Vector3[v.Length];
            for (var t = 0; t + 2 < idx.Length; t += 3)
            {
                var g = -(v[idx[t + 1]] - v[idx[t]]).Cross(v[idx[t + 2]] - v[idx[t]]);
                vorder[idx[t]] += g; vorder[idx[t + 1]] += g; vorder[idx[t + 2]] += g;
            }
            var nn = new Vector3[n.Length];
            for (var i = 0; i < n.Length; i++)
            {
                var rund = (v[i] - mitte).Normalized();
                var seite = (vorder[i].LengthSquared() > 1e-12f ? vorder[i] : n[i]).Dot(rund) >= 0f ? 1f : -1f;
                // Normale der Quelle auf dieselbe Seite (die Stirn-Kappe hat die Normalen des Haars darueber, teils nach hinten)
                var alt = n[i].Dot(rund * seite) >= 0f ? n[i] : -n[i];
                var x = (alt * (1f - HaarRund)) + (rund * (HaarRund * seite));
                nn[i] = x.LengthSquared() > 1e-8f ? x.Normalized() : alt;
            }
            ar[(int)Mesh.ArrayType.Normal] = nn;
            var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / v.Length;
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(netz, k, st));
            neu.SurfaceSetMaterial(k, netz.SurfaceGetMaterial(k));
            if (netz is ArrayMesh am) { neu.SurfaceSetName(k, am.SurfaceGetName(k)); }
        }
        return neu;
    }

    public static string Hex(Vector3 c) => string.Create(CultureInfo.InvariantCulture,
        $"#{(int)Math.Round(Math.Clamp(c.X, 0f, 1f) * 255):X2}{(int)Math.Round(Math.Clamp(c.Y, 0f, 1f) * 255):X2}{(int)Math.Round(Math.Clamp(c.Z, 0f, 1f) * 255):X2}");
}
