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
        if (bild.IsCompressed()) { bild.Decompress(); }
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
        return bild;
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

    public static string Hex(Vector3 c) => string.Create(CultureInfo.InvariantCulture,
        $"#{(int)Math.Round(Math.Clamp(c.X, 0f, 1f) * 255):X2}{(int)Math.Round(Math.Clamp(c.Y, 0f, 1f) * 255):X2}{(int)Math.Round(Math.Clamp(c.Z, 0f, 1f) * 255):X2}");
}
