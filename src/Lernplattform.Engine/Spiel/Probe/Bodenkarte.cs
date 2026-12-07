using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.51.0 (Herbst V3 Bunt, Weisung P12-609 Punkt 1, Entwurf P12-603/P12-368; Wasser A, Weisung P12-606 Punkt 2): Karte auf
/// dem Boden der Stadt im Raster <see cref="Zelle"/>, zwei Bytes je Zelle, nur Darstellung (Shader, Texturen-Einheit 5):
/// <list type="bullet">
/// <item>R = Laub (nur im Herbst): viel unter und nahe den Laubbaeumen (<c>wd-tree…</c>; Tannen werfen kein Laub), ein Saum am
/// Rand von Wegen und Strassen und im Rinnstein, auf freier Wiese wenig, Fahrbahn und Wegflaeche frei. Der Shader zeigt ein Blatt
/// der Laub-Kachel, wenn sein Rang unter diesem Wert liegt.</item>
/// <item>G = Tiefe des Wassers: 0 am Ufer, 1 ab <see cref="TiefeVoll"/> vom Ufer (der Shader macht das Wasser zur Mitte dunkler).</item>
/// </list>
/// Gerechnet aus den Marken des Bodennetzes (<see cref="Texturen"/>), fest (kein Zufall ohne Samen), auf jedem Geraet gleich.
/// </summary>
public sealed record Bodenkarte(byte[] Rg, int Breite, int Hoehe, float X, float Z, float Groesse = Bodenkarte.Zelle)
{
    /// <summary>
    /// Sammelliste 515 A (A 1.52.0, Weisung P12-660 Frage 1 a): Karte nur fuer Flaechen draussen, deren Shader die Texturteile
    /// hat (nur dieser liest <c>uBodenKarte</c>; ohne Grafikkarte = OHNE_TEX spart das je Szene bis 0,9 s Rechenzeit, das Bild
    /// bleibt gleich). Gegenprobe <c>P515A</c> (nur Tests): Rechnung wie bis A 1.51.0 auch ohne Texturteile.
    /// </summary>
    public static bool Noetig(bool draussen, bool ohneTex) => draussen && (!ohneTex || Gegenprobe.Ohne("P515A"));

    /// <summary>
    /// Hoechstens so viele Zellen je Seite (eine Textur, auf jedem Geraet ladbar). Groessere Karten (Testkarte 256) bekommen
    /// groebere Zellen <see cref="Groesse"/>; Stadt 1 (3 101 Zellen) bleibt bei <see cref="Zelle"/>. Selbst gefunden im
    /// Start-Test (Speicher V5: die Karte der Testkarte hatte 7 900 x 7 900 Zellen, 125 MB).
    /// </summary>
    public const int SeiteHoechstens = 4096;

    /// <summary>Zellengroesse (0,04 = 20 cm, wie im Entwurf).</summary>
    public const float Zelle = 0.04f;

    /// <summary>Ab diesem Abstand vom Ufer ist das Wasser ganz tief (0,6 = 3 m).</summary>
    public const float TiefeVoll = 0.6f;

    /// <summary>Laub auf freier Wiese (Grundwert, Entwurf).</summary>
    public const float WieseGrund = 0.035f;

    /// <summary>Zahl der Zellen mit Laub (R &gt; 0) und mit Wasser (G &gt; 0), fuer Tests und den Problembericht.</summary>
    public (int Laub, int Wasser) Zaehlen()
    {
        int l = 0, w = 0;
        for (var i = 0; i < Breite * Hoehe; i++)
        {
            l += Rg[i * 2] > 0 ? 1 : 0;
            w += Rg[(i * 2) + 1] > 0 ? 1 : 0;
        }
        return (l, w);
    }

    /// <summary>Wert an einer Stelle (R, G je 0..1); ausserhalb 0.</summary>
    public (float Laub, float Tiefe) An(float x, float z)
    {
        var i = (int)MathF.Floor((x - X) / Groesse);
        var j = (int)MathF.Floor((z - Z) / Groesse);
        if (i < 0 || j < 0 || i >= Breite || j >= Hoehe)
        {
            return (0f, 0f);
        }
        var k = ((j * Breite) + i) * 2;
        return (Rg[k] / 255f, Rg[k + 1] / 255f);
    }

    /// <summary>
    /// Karte einer Szene. <paramref name="boden"/> = Netz des Bodens mit Marken (<see cref="StadtSzene.NetzBauen(bool)"/>),
    /// <paramref name="laub"/> = Laub rechnen (Herbst); null ohne Boden.
    /// </summary>
    public static Bodenkarte? Rechnen(StadtSzene sz, Netz boden, bool laub)
    {
        var e = boden.EckenFeld.ToArray();
        var ix = boden.Indizes;
        if (ix.Count < 3)
        {
            return null;
        }
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        for (var i = 0; i < e.Length; i += Netz.Zahlen)
        {
            min = Vector2.Min(min, new(e[i], e[i + 2]));
            max = Vector2.Max(max, new(e[i], e[i + 2]));
        }
        var zelle = MathF.Max(Zelle, MathF.Max(max.X - min.X, max.Y - min.Y) / (SeiteHoechstens - 1));
        var b = (int)((max.X - min.X) / zelle) + 1;
        var h = (int)((max.Y - min.Y) / zelle) + 1;
        // Art je Zelle: 0 nichts, 1 Gehweg, 2 Strasse, 3 Gras, 4 Wasser (oben liegende Flaeche mit Marke)
        var art = new byte[b * h];
        int gehweg = Texturen.Schicht("acg_PavingStones081"), strasse = Texturen.Schicht("ph_clean_asphalt"), gras = Texturen.Schicht("acg_Grass004");
        int Art(int ecke)
        {
            var g = e[(ecke * Netz.Zahlen) + 7];
            if (g < 15.5f)
            {
                return 0;
            }
            var m = (int)MathF.Floor(g / 16f) - 1;
            return m == gehweg ? 1 : m == strasse ? 2 : m == gras ? 3 : m == Texturen.Wasser ? 4 : 0;
        }
        static int Vorrang(int a) => a switch { 3 => 1, 1 => 2, 2 => 3, 4 => 4, _ => 0 };
        static float K(Vector2 p, Vector2 q, Vector2 r) => ((q.X - p.X) * (r.Y - p.Y)) - ((q.Y - p.Y) * (r.X - p.X));
        Vector2 P(int i) => new(e[i * Netz.Zahlen], e[(i * Netz.Zahlen) + 2]);
        for (var k = 0; k + 2 < ix.Count; k += 3)
        {
            int ia = (int)ix[k], ib = (int)ix[k + 1], ic = (int)ix[k + 2];
            var a = Art(ia);
            if (a == 0 || e[(ia * Netz.Zahlen) + 4] < 0.7f)
            {
                continue;
            }
            var (pa, pb, pc) = (P(ia), P(ib), P(ic));
            var fl = K(pa, pb, pc);
            if (MathF.Abs(fl) < 1e-8f)
            {
                continue;
            }
            var x0 = Math.Max(0, (int)((MathF.Min(pa.X, MathF.Min(pb.X, pc.X)) - min.X) / zelle));
            var x1 = Math.Min(b - 1, (int)((MathF.Max(pa.X, MathF.Max(pb.X, pc.X)) - min.X) / zelle) + 1);
            var z0 = Math.Max(0, (int)((MathF.Min(pa.Y, MathF.Min(pb.Y, pc.Y)) - min.Y) / zelle));
            var z1 = Math.Min(h - 1, (int)((MathF.Max(pa.Y, MathF.Max(pb.Y, pc.Y)) - min.Y) / zelle) + 1);
            for (var z = z0; z <= z1; z++)
            {
                for (var x = x0; x <= x1; x++)
                {
                    var p = min + new Vector2((x + 0.5f) * zelle, (z + 0.5f) * zelle);
                    var w0 = K(pb, pc, p) / fl;
                    var w1 = K(pc, pa, p) / fl;
                    var w2 = K(pa, pb, p) / fl;
                    if (w0 >= -1e-4f && w1 >= -1e-4f && w2 >= -1e-4f && Vorrang(a) > Vorrang(art[(z * b) + x]))
                    {
                        art[(z * b) + x] = (byte)a;
                    }
                }
            }
        }
        // Abstand (in Zellen, Schachbrett-Naeherung) jeder Zelle zur naechsten Zelle, die das Ziel erfuellt
        int[] Abstand(Func<int, bool> ziel)
        {
            var d = new int[b * h];
            for (var i = 0; i < d.Length; i++)
            {
                d[i] = ziel(i) ? 0 : 99999;
            }
            for (var z = 0; z < h; z++)
            {
                for (var x = 0; x < b; x++)
                {
                    var i = (z * b) + x;
                    if (x > 0) { d[i] = Math.Min(d[i], d[i - 1] + 1); }
                    if (z > 0) { d[i] = Math.Min(d[i], d[i - b] + 1); }
                }
            }
            for (var z = h - 1; z >= 0; z--)
            {
                for (var x = b - 1; x >= 0; x--)
                {
                    var i = (z * b) + x;
                    if (x < b - 1) { d[i] = Math.Min(d[i], d[i + 1] + 1); }
                    if (z < h - 1) { d[i] = Math.Min(d[i], d[i + b] + 1); }
                }
            }
            return d;
        }
        // A 1.51.0 (Chat-Fund P12-624 Punkt 4): Abstand fuer die Wassertiefe mit acht Nachbarn (gerade 1, schraeg Wurzel 2); mit
        // dem Abstand oben (vier Nachbarn) lief die Tiefe in Rauten und eckigen Flecken
        float[] AbstandRund(Func<int, bool> ziel)
        {
            const float s2 = 1.41421356f;
            var d = new float[b * h];
            for (var i = 0; i < d.Length; i++)
            {
                d[i] = ziel(i) ? 0f : 1e9f;
            }
            for (var z = 0; z < h; z++)
            {
                for (var x = 0; x < b; x++)
                {
                    var i = (z * b) + x;
                    if (x > 0) { d[i] = MathF.Min(d[i], d[i - 1] + 1f); }
                    if (z > 0)
                    {
                        d[i] = MathF.Min(d[i], d[i - b] + 1f);
                        if (x > 0) { d[i] = MathF.Min(d[i], d[i - b - 1] + s2); }
                        if (x < b - 1) { d[i] = MathF.Min(d[i], d[i - b + 1] + s2); }
                    }
                }
            }
            for (var z = h - 1; z >= 0; z--)
            {
                for (var x = b - 1; x >= 0; x--)
                {
                    var i = (z * b) + x;
                    if (x < b - 1) { d[i] = MathF.Min(d[i], d[i + 1] + 1f); }
                    if (z < h - 1)
                    {
                        d[i] = MathF.Min(d[i], d[i + b] + 1f);
                        if (x < b - 1) { d[i] = MathF.Min(d[i], d[i + b + 1] + s2); }
                        if (x > 0) { d[i] = MathF.Min(d[i], d[i + b - 1] + s2); }
                    }
                }
            }
            return d;
        }
        var rg = new byte[b * h * 2];
        // Wassertiefe: Abstand zum naechsten Nicht-Wasser
        var zumUfer = AbstandRund(i => art[i] != 4);
        var voll = TiefeVoll / zelle;
        for (var i = 0; i < b * h; i++)
        {
            if (art[i] == 4)
            {
                rg[(i * 2) + 1] = (byte)Math.Clamp((int)MathF.Round(255f * MathF.Min(1f, zumUfer[i] / voll)), 1, 255);
            }
        }
        if (laub)
        {
            LaubRechnen(sz, art, b, h, min, rg, Abstand, zelle);
        }
        return new Bodenkarte(rg, b, h, min.X, min.Y, zelle);
    }

    /// <summary>Laubbaeume der Szene (Mitte, Kronenhalbmesser): Stuecke der Stadt (nicht am Haus) und grosses Gruen mit Modell <c>wd-tree…</c>.</summary>
    public static List<(Vector2 Mitte, float R)> Laubbaeume(StadtSzene sz)
    {
        var amHaus = new bool[sz.Stuecke.Count];
        foreach (var haus in sz.Haeuser)
        {
            Array.Fill(amHaus, true, haus.StueckeVon, haus.StueckeBis - haus.StueckeVon);
        }
        // wie im Entwurf: Baeume im Netz der Stadt und im Gruen (Baeume an Haeusern gehoeren zum Haus)
        var orte = sz.Stuecke.Where((s, i) => !amHaus[i] && s.Name.StartsWith("wd-tree", StringComparison.Ordinal)).Select(s => new Vector2(s.Lage.M41, s.Lage.M43))
            .Concat((sz.GruenKlein?.Baeume ?? []).Where(s => s.Name.StartsWith("wd-tree", StringComparison.Ordinal)).Select(s => new Vector2(s.Lage.M41, s.Lage.M43)))
            .Distinct().ToList();
        return orte.Select(p => (p, sz.Baeume.Count == 0 ? 0.25f : sz.Baeume.MinBy(q => Vector2.Distance(q.Mitte, p)).R)).ToList();
    }

    private static void LaubRechnen(StadtSzene sz, byte[] art, int b, int h, Vector2 min, byte[] rg, Func<Func<int, bool>, int[]> abstand, float zelle)
    {
        var baeume = Laubbaeume(sz);
        var zuWeg = abstand(i => art[i] == 1);
        var zuGras = abstand(i => art[i] == 3);
        var zuStrasse = abstand(i => art[i] == 2);
        var rnd = new Random(603);
        var w8 = (b / 8) + 2;
        var rausch = new float[w8 * ((h / 8) + 2)];
        for (var i = 0; i < rausch.Length; i++)
        {
            rausch[i] = (float)rnd.NextDouble();
        }
        var hz = rausch.Length / w8;
        float Rausch(int x, int z)
        {
            var fx = x / 8f;
            var fz = z / 8f;
            var ix0 = (int)fx;
            var iz0 = (int)fz;
            var tx = fx - ix0;
            var tz = fz - iz0;
            float R(int a, int c) => rausch[((c % hz) * w8) + (a % w8)];
            return (R(ix0, iz0) * (1 - tx) * (1 - tz)) + (R(ix0 + 1, iz0) * tx * (1 - tz)) + (R(ix0, iz0 + 1) * (1 - tx) * tz) + (R(ix0 + 1, iz0 + 1) * tx * tz);
        }
        // nur Baeume in der Naehe einer Zelle pruefen (Raster 1 Einheit)
        var naehe = new Dictionary<(int, int), List<(Vector2 P, float R)>>();
        foreach (var (p, r) in baeume)
        {
            var weit = (int)MathF.Ceiling((MathF.Max(r, 0.12f) * 2.5f * 1.25f) + 1);
            for (var gx = (int)MathF.Floor(p.X) - weit; gx <= (int)MathF.Floor(p.X) + weit; gx++)
            {
                for (var gz = (int)MathF.Floor(p.Y) - weit; gz <= (int)MathF.Floor(p.Y) + weit; gz++)
                {
                    if (!naehe.TryGetValue((gx, gz), out var l))
                    {
                        naehe[(gx, gz)] = l = [];
                    }
                    l.Add((p, r));
                }
            }
        }
        for (var z = 0; z < h; z++)
        {
            for (var x = 0; x < b; x++)
            {
                var i = (z * b) + x;
                if (art[i] is 0 or 4)
                {
                    continue;
                }
                var p = min + new Vector2((x + 0.5f) * zelle, (z + 0.5f) * zelle);
                float baum = 0;
                if (naehe.TryGetValue(((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y)), out var nahe))
                {
                    foreach (var (bp, br) in nahe)
                    {
                        // dicht unter der Krone, nach aussen auslaufend (Wind traegt etwas weiter)
                        var dd = Vector2.Distance(p, bp) * (0.8f + (0.4f * Rausch(x + 37, z + 11)));
                        var r = MathF.Max(br, 0.12f);
                        var t = 1f - Math.Clamp((dd - (r * 0.6f)) / (r * 1.9f), 0f, 1f);
                        baum = MathF.Max(baum, t * t * (3 - (2 * t)));
                    }
                }
                var n = Rausch(x, z);
                float d = 0;
                switch (art[i])
                {
                    case 3:
                    {
                        // Gras: Baumnaehe, Saum am Weg- und Strassenrand, sonst nur wenig
                        var rand = 1f - Math.Clamp(Math.Min(zuWeg[i], zuStrasse[i]) / 3f, 0f, 1f);
                        d = MathF.Max(MathF.Max(baum * (0.75f + (0.3f * n)), rand * (0.32f + (0.25f * n))), WieseGrund * (0.4f + (1.2f * n)));
                        break;
                    }
                    case 1:
                    {
                        // Gehweg: am Rand zum Gras und an der Bordsteinkante, auf der Flaeche nur vereinzelt unter Baeumen
                        var rand = 1f - Math.Clamp(zuGras[i] / 2f, 0f, 1f);
                        var bord = 1f - Math.Clamp(zuStrasse[i] / 1.5f, 0f, 1f);
                        d = MathF.Max(MathF.Max(rand * (0.28f + (0.2f * n)), bord * (0.18f + (0.15f * n))), baum * 0.10f);
                        break;
                    }
                    case 2:
                    {
                        // Strasse: Rinnstein, Fahrbahn frei
                        var rinne = 1f - Math.Clamp(Math.Min(zuWeg[i], zuGras[i]) / 1.5f, 0f, 1f);
                        d = rinne * (0.30f + (0.25f * n)) * (n > 0.25f ? 1f : 0.4f);
                        break;
                    }
                }
                rg[i * 2] = (byte)(255 * Math.Clamp(d, 0f, 1f));
            }
        }
    }
}
