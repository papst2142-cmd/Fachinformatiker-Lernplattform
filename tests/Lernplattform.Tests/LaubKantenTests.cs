using System.Numerics;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.51.0 (Weisung P12-649): die Kronen der Laubbaeume haben keine harte, gerade Kante am Rand. Abnahmesatz: aus jedem
/// Blickwinkel wirkt die Krone rund, ohne sichtbare gerade Kante oder flache Platte am Rand.
/// <para>
/// Messung ohne Grafikchip: die Krone jedes Ersatzmodells (L1-L6, beide Originale) wird aus vier Blickwinkeln in ein kleines
/// Bild gerastert; je Bildpunkt entscheidet dieselbe Regel wie der Shader (<c>StadtShaderQuellen.cs</c> der Engine, Laubbaeume), ob das
/// Blattwerk bleibt. Die Maske der Blattwerk-Textur (Deckung je Blatt, Wert je Blatt, in drei Groessen) ist durch ein festes
/// Zellen-Rauschen gleicher Art nachgebildet (schraeg zu den Blickrichtungen). Gemessen wird der Umriss (links, rechts, unten): die
/// laengste Strecke, auf der er von Zeile zu Zeile hoechstens einen Bildpunkt springt (harte, glatte Kante; Blattwerk franst aus).
/// Gegenprobe: mit der Regel des Shaders im Stand 808e878 findet die Messung an allen 12 Kronen eine harte Kante.
/// </para>
/// </summary>
public sealed class LaubKantenTests
{
    private const int Pixel = 160;

    /// <summary>Regel des Shaders: bleibt das Blattwerk an dieser Stelle?</summary>
    private sealed record Regel(bool Neu)
    {
        public bool Bleibt(float la, bool fransen, float sil, float flach, float deck, float grob, float wert3, float lappen)
        {
            if (la <= 0.1f)
            {
                return true;
            }
            if (!Neu)
            {
                // Stand 808e878
                var randAlt = Glatt(0.34f, 1.0f, la) * (fransen ? 1.3f : 1.18f);
                return !(deck < 0.42f || grob < randAlt);
            }
            var la2 = la + ((lappen - 0.5f) * 0.55f);
            var rand = Glatt(0.30f, 1.0f, la2) * (fransen ? 1.15f : 1.05f);
            rand = MathF.Max(rand, MathF.Max(Glatt(0.62f, 1.0f, sil) * 1.15f, Glatt(0.55f, 0.95f, flach) * 1.2f));
            return !(deck < 0.42f || (grob < 0.5f && rand > 0.12f) || wert3 < rand);
        }
    }

    private static float Glatt(float a, float b, float x)
    {
        var t = Math.Clamp((x - a) / (b - a), 0f, 1f);
        return t * t * (3f - (2f * t));
    }

    /// <summary>Festes Zellen-Rauschen 0..1 (eine Zahl je Zelle).</summary>
    private static readonly Matrix4x4 Schraeg = Matrix4x4.CreateFromYawPitchRoll(0.61f, 0.47f, 0.29f);

    private static float Zelle(Vector3 p0, float groesse, uint saat)
    {
        // Zellen schraeg zu den Blickrichtungen (sonst laeuft der Umriss an Zellgrenzen entlang)
        var p = Vector3.Transform(p0, Schraeg);
        var x = (int)MathF.Floor(p.X / groesse);
        var y = (int)MathF.Floor(p.Y / groesse);
        var z = (int)MathF.Floor(p.Z / groesse);
        var h = unchecked(((uint)x * 73856093u) ^ ((uint)y * 19349663u) ^ ((uint)z * 83492791u) ^ (saat * 2654435761u));
        h ^= h >> 13;
        h = unchecked(h * 1274126177u);
        h ^= h >> 16;
        return (h & 0xFFFFu) / 65535f;
    }

    /// <summary>Laengste gerade Strecke des Umrisses (in Bildpunkten) je Blickwinkel, groesster Wert.</summary>
    private static (int Laenge, string Wo, float Dichte) GeradesterUmriss(GrafikModell m, Regel regel, bool fransen)
    {
        var e = m.Ecken;
        var f = m.EckFarben!;
        var breite = MathF.Max(m.Max.X - m.Min.X, m.Max.Z - m.Min.Z);
        var blatt = breite / 60f;
        var bester = (0, "");
        var moeglich = 0;
        var gedeckt = 0;
        foreach (var winkel in new[] { 0f, 90f, 180f, 270f })
        {
            var w = winkel * MathF.PI / 180f;
            var hoch = 8f * MathF.PI / 180f;
            // Blick vom Auge zur Krone
            var blick = Vector3.Normalize(new Vector3(-MathF.Sin(w) * MathF.Cos(hoch), -MathF.Sin(hoch), -MathF.Cos(w) * MathF.Cos(hoch)));
            var rechts = Vector3.Normalize(Vector3.Cross(blick, Vector3.UnitY));
            var oben = Vector3.Cross(rechts, blick);
            var mitte = (m.Min + m.Max) * 0.5f;
            var mass = MathF.Max(breite, m.Max.Y - m.Min.Y) * 1.1f / Pixel;
            var bild = new bool[Pixel, Pixel];
            var flaeche = new bool[Pixel, Pixel];
            for (var d = 0; d < m.Dreiecke; d++)
            {
                var p = new Vector3[3];
                var la = new float[3];
                var gl = new Vector3[3];
                var istBlatt = true;
                for (var k = 0; k < 3; k++)
                {
                    var i = (d * 3) + k;
                    p[k] = new Vector3(e[i * 3], e[(i * 3) + 1], e[(i * 3) + 2]);
                    var g = f[(i * 3) + 1];
                    istBlatt &= g >= 100;
                    var unten = g >= 200;
                    la[k] = Math.Clamp((g - (unten ? 200f : 100f)) / 50f, 0f, 1f);
                    var rx = (f[i * 3] / 255f * 2f) - 1f;
                    var rz = (f[(i * 3) + 2] / 255f * 2f) - 1f;
                    var ny = MathF.Sqrt(MathF.Max(0.04f, 1f - (rx * rx) - (rz * rz))) * (unten ? -1f : 1f);
                    gl[k] = Vector3.Normalize(new Vector3(rx, ny, rz));
                }
                if (!istBlatt)
                {
                    continue;
                }
                var flaechenNormale = Vector3.Normalize(Vector3.Cross(p[1] - p[0], p[2] - p[0]));
                var flach = 1f - MathF.Abs(Vector3.Dot(flaechenNormale, blick));
                var s = new Vector2[3];
                for (var k = 0; k < 3; k++)
                {
                    var q = p[k] - mitte;
                    s[k] = new Vector2((Vector3.Dot(q, rechts) / mass) + (Pixel / 2f), (Pixel / 2f) - (Vector3.Dot(q, oben) / mass));
                }
                var flaecheS = ((s[1].X - s[0].X) * (s[2].Y - s[0].Y)) - ((s[2].X - s[0].X) * (s[1].Y - s[0].Y));
                if (MathF.Abs(flaecheS) < 1e-6f)
                {
                    continue;
                }
                var x0 = Math.Max(0, (int)MathF.Floor(MathF.Min(s[0].X, MathF.Min(s[1].X, s[2].X))));
                var x1 = Math.Min(Pixel - 1, (int)MathF.Ceiling(MathF.Max(s[0].X, MathF.Max(s[1].X, s[2].X))));
                var y0 = Math.Max(0, (int)MathF.Floor(MathF.Min(s[0].Y, MathF.Min(s[1].Y, s[2].Y))));
                var y1 = Math.Min(Pixel - 1, (int)MathF.Ceiling(MathF.Max(s[0].Y, MathF.Max(s[1].Y, s[2].Y))));
                for (var y = y0; y <= y1; y++)
                {
                    for (var x = x0; x <= x1; x++)
                    {
                        var pt = new Vector2(x + 0.5f, y + 0.5f);
                        var b0 = (((s[1].X - pt.X) * (s[2].Y - pt.Y)) - ((s[2].X - pt.X) * (s[1].Y - pt.Y))) / flaecheS;
                        var b1 = (((s[2].X - pt.X) * (s[0].Y - pt.Y)) - ((s[0].X - pt.X) * (s[2].Y - pt.Y))) / flaecheS;
                        var b2 = 1f - b0 - b1;
                        if (b0 < 0 || b1 < 0 || b2 < 0)
                        {
                            continue;
                        }
                        flaeche[x, y] = true;
                        if (bild[x, y])
                        {
                            continue;
                        }
                        var welt = (p[0] * b0) + (p[1] * b1) + (p[2] * b2);
                        var l = (la[0] * b0) + (la[1] * b1) + (la[2] * b2);
                        var glatt = Vector3.Normalize((gl[0] * b0) + (gl[1] * b1) + (gl[2] * b2));
                        var sil = 1f - MathF.Abs(Vector3.Dot(glatt, blick));
                        var deck = Zelle(welt, blatt, 1) < 0.82f ? 1f : 0f;
                        var grob = Zelle(welt, blatt * 3f, 2) < 0.82f ? 1f : 0f;
                        var wert3 = Zelle(welt, blatt * 3f, 3);
                        var lappen = Zelle(welt, blatt * 10f, 4);
                        bild[x, y] = regel.Bleibt(l, fransen, sil, flach, deck, grob, wert3, lappen);
                    }
                }
            }
            foreach (var b in flaeche)
            {
                moeglich += b ? 1 : 0;
            }
            foreach (var b in bild)
            {
                gedeckt += b ? 1 : 0;
            }
            foreach (var (laenge, wo) in Umrisse(bild))
            {
                if (laenge > bester.Item1)
                {
                    bester = (laenge, $"{m.Name} {winkel} Grad {wo}");
                }
            }
        }
        return (bester.Item1, bester.Item2, (float)gedeckt / moeglich);
    }

    /// <summary>Umriss links, rechts (je Zeile) und unten (je Spalte): laengste Strecke, die einer Geraden auf 1 Bildpunkt folgt.</summary>
    private static IEnumerable<(int, string)> Umrisse(bool[,] bild)
    {
        int?[] links = new int?[Pixel], rechts = new int?[Pixel], unten = new int?[Pixel];
        for (var y = 0; y < Pixel; y++)
        {
            for (var x = 0; x < Pixel; x++)
            {
                if (bild[x, y])
                {
                    links[y] ??= x;
                    rechts[y] = x;
                    unten[x] = y;
                }
            }
        }
        yield return (Gerade(links), "links");
        yield return (Gerade(rechts), "rechts");
        yield return (Gerade(unten), "unten");
    }

    /// <summary>
    /// Laengste Folge belegter Werte, in der der Umriss von Zeile zu Zeile hoechstens 1 Bildpunkt springt: eine harte, glatte
    /// Kante (gerade oder gebogen). Ausgefranstes Blattwerk springt immer wieder um mehrere Bildpunkte.
    /// </summary>
    private static int Gerade(int?[] werte)
    {
        var best = 0;
        var lauf = 0;
        for (var i = 0; i < werte.Length; i++)
        {
            lauf = werte[i] is null ? 0 : i > 0 && werte[i - 1] is not null && Math.Abs(werte[i]!.Value - werte[i - 1]!.Value) <= 1 ? lauf + 1 : 1;
            best = Math.Max(best, lauf);
        }
        return best;
    }

    public static TheoryData<string, int> Faelle()
    {
        var t = new TheoryData<string, int>();
        foreach (var o in new[] { "wd-tree_1_a", "wd-tree_3_a" })
        {
            for (var v = 1; v <= 6; v++)
            {
                t.Add(o, v);
            }
        }
        return t;
    }

    /// <summary>
    /// Hoechstens so lang (Bildpunkte von 160) darf eine harte Strecke des Umrisses sein. Gemessen 04.12.2026: neue Regel 13 bis 30
    /// je Krone, alte Regel (808e878) 33 bis 61 je Krone.
    /// </summary>
    private const int Grenze = 31;

    [Theory]
    [MemberData(nameof(Faelle))]
    public void KroneHatKeineGeradeKanteAmRand(string original, int variante)
    {
        var m = Laubersatz.Ersatz(SpielGrafikTests.Bibliothek.Value.Modell(original)!, variante);
        var (laenge, wo, dichte) = GeradesterUmriss(m, new Regel(true), variante is 5 or 6);
        Assert.True(laenge <= Grenze, $"L{variante}: harte Kante {laenge} Bildpunkte ({wo}), Grenze {Grenze}");
        // die Krone bleibt voll (nichts weggelassen): mindestens 60 % der Flaeche der Faecher bleibt Blattwerk (gemessen 0,65 bis 0,74)
        Assert.True(dichte >= 0.6f, $"L{variante}: nur {dichte:F2} der Krone bleibt");
    }

    [Fact]
    public void Gegenprobe_RegelStand808e878_FindetHarteKanten()
    {
        var funde = 0;
        foreach (var o in new[] { "wd-tree_1_a", "wd-tree_3_a" })
        {
            for (var v = 1; v <= 6; v++)
            {
                var m = Laubersatz.Ersatz(SpielGrafikTests.Bibliothek.Value.Modell(o)!, v);
                funde += GeradesterUmriss(m, new Regel(false), v is 5 or 6).Laenge > Grenze ? 1 : 0;
            }
        }
        Assert.True(funde == 12, $"nur {funde} von 12 Kronen mit harter Kante nach der alten Regel");
    }

    /// <summary>Die Regel des Tests ist die des Shaders (Text der Zeilen).</summary>
    [Fact]
    public void Regel_IstDieDesShaders()
    {
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Engine", "Spiel", "Probe", "StadtShaderQuellen.cs"));
        foreach (var teil in new[]
        {
            "float la2 = la + (lappen - 0.5) * 0.55;",
            "float rand = smoothstep(0.30, 1.0, la2) * (lg == 2 ? 1.15 : 1.05);",
            "rand = max(rand, max(smoothstep(0.62, 1.0, sil) * 1.15, smoothstep(0.55, 0.95, flach) * 1.2));",
            "if (jz != 3 && la > 0.1 && (deck < 0.42 || (grob < 0.5 && rand > 0.12) || grobM.y < rand)) { discard; }",
            "float sil = 1.0 - abs(dot(glatt, bl0));",
            "float flach = 1.0 - abs(dot(nn, bl0));",
        })
        {
            Assert.Contains(teil, quelle, StringComparison.Ordinal);
        }
    }
}
