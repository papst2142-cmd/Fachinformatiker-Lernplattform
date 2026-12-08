using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle G5b (A 1.50.0, Weisung P12-594, Entwurf P12-364 mit Nicos Antwort a): gebackenes Licht am Boden der Stadt. Je
/// Zelle (<see cref="Zelle"/>) zwei Werte: R = Sonnenschatten der Haeuser (Dreiecke entlang der Sonne auf den Boden gelegt,
/// weich), G = Verdeckung am Hausfuss (dunkler Saum). Der Shader dunkelt damit nur Bodenflaechen (Wiese, Gehweg, Strasse);
/// nachts wirkt nur der Saum, innen nichts. Reine Darstellung: Laufraster, Figur und Stadt-Daten bleiben gleich.
/// </summary>
public sealed record Lichtkarte(byte[] Rg, int Breite, int Hoehe, float X, float Z)
{
    /// <summary>Kantenlaenge einer Zelle (0,04 = rund 20 cm), wie im Entwurf.</summary>
    public const float Zelle = 0.04f;

    /// <summary>Rand um die Haeuser, in den Schatten fallen koennen.</summary>
    public const float Rand = 4f;

    /// <summary>Richtung zur Sonne, gleich dem Licht im Shader (<c>licht</c> in StadtFlaeche.Shader).</summary>
    public static readonly Vector3 Sonne = Vector3.Normalize(new Vector3(0.35f, 0.85f, 0.45f));

    /// <summary>So dunkel wird der volle Sonnenschatten (Anteil, 0,42 wie im Entwurf).</summary>
    public const float SchattenStaerke = 0.42f;

    /// <summary>So dunkel wird der Saum direkt am Hausfuss (Anteil, 0,38 wie im Entwurf).</summary>
    public const float SaumStaerke = 0.38f;

    /// <summary>Hoehe, bis zu der ein Dreieck zum Hausfuss zaehlt (Saum).</summary>
    public const float FussHoehe = 0.25f;

    /// <summary>Schalter fuer Tests und Messung: kein gebackenes Licht (Bild wie bis A 1.49.0), je Ablauf.</summary>
    public static bool AusFuerTests { get => AusLokal.Value; set => AusLokal.Value = value; }
    private static readonly AsyncLocal<bool> AusLokal = new();

    /// <summary>Wert R (Schatten) an Weltpunkt (x, z), 255 = voll Sonne; ausserhalb 255.</summary>
    public byte SchattenAn(float x, float z) => Wert(x, z, 0);

    /// <summary>Wert G (Saum) an Weltpunkt (x, z), 255 = kein Saum; ausserhalb 255.</summary>
    public byte SaumAn(float x, float z) => Wert(x, z, 1);

    private byte Wert(float x, float z, int kanal)
    {
        var i = (int)MathF.Floor((x - X) / Zelle);
        var j = (int)MathF.Floor((z - Z) / Zelle);
        return i < 0 || j < 0 || i >= Breite || j >= Hoehe ? (byte)255 : Rg[(((j * Breite) + i) * 2) + kanal];
    }

    /// <summary>Verfahren der gespeicherten Daten (Abschnitt "licht" der Stadt-Datei): 1 = R-Ebene, dann G-Ebene, Lauflaenge.</summary>
    public const long Verfahren = 1;

    /// <summary>Groesste Zahl der Zellen je Seite (Karte bis 256 plus Rand bei Zelle 0,04).</summary>
    public const int SeiteHoechstens = 7000;

    /// <summary>Felder des Abschnitts "licht" in fester Reihenfolge.</summary>
    public static readonly string[] Felder = ["verfahren", "zelle", "x", "z", "breite", "hoehe", "daten"];

    /// <summary>
    /// Der Abschnitt "licht" der Stadt-Datei (Weisung P12-597, Nico 1a: beim Speichern im Werkzeug gerechnet): erst alle
    /// R-Werte, dann alle G-Werte, als Paare (Anzahl 1 bis 255, Wert), Base64. Fest: gleiche Karte = gleiche Bytes.
    /// </summary>
    public PyObjekt AlsDaten() => new()
    {
        { "verfahren", Verfahren },
        { "zelle", Zahl(Zelle) },
        { "x", Zahl(X) },
        { "z", Zahl(Z) },
        { "breite", (long)Breite },
        { "hoehe", (long)Hoehe },
        { "daten", Convert.ToBase64String(Packen(Rg)) },
    };

    private static double Zahl(float f) => double.Parse(f.ToString("R", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

    private static byte[] Packen(byte[] rg)
    {
        var aus = new List<byte>(rg.Length / 16);
        for (var kanal = 0; kanal < 2; kanal++)
        {
            var i = kanal;
            while (i < rg.Length)
            {
                var wert = rg[i];
                var n = 1;
                while (n < 255 && i + (2 * n) < rg.Length && rg[i + (2 * n)] == wert)
                {
                    n++;
                }
                aus.Add((byte)n);
                aus.Add(wert);
                i += 2 * n;
            }
        }
        return [.. aus];
    }

    /// <summary>Liest den Abschnitt "licht"; jeder Fehler ist ein Fund (Text) und die Karte dann null.</summary>
    public static (Lichtkarte? Karte, string? Fund) Lesen(object? roh)
    {
        if (roh is not PyObjekt d)
        {
            return (null, "Abschnitt „licht“ ist kein Objekt.");
        }
        if (d.Count != Felder.Length || Felder.Any(f => !d.Any(p => p.Key == f)))
        {
            return (null, "Abschnitt „licht“ hat nicht genau die Felder " + string.Join(", ", Felder) + ".");
        }
        if (!Py.IstNurInt(d["verfahren"]) || Py.Int(d["verfahren"]) != Verfahren)
        {
            return (null, "Abschnitt „licht“: unbekanntes Verfahren.");
        }
        if (d["zelle"] is not double zelle || Math.Abs(zelle - Zahl(Zelle)) > 1e-12 || d["x"] is not double x || d["z"] is not double z
            || !double.IsFinite(x) || !double.IsFinite(z))
        {
            return (null, "Abschnitt „licht“: Zelle oder Lage ungültig.");
        }
        if (!Py.IstNurInt(d["breite"]) || !Py.IstNurInt(d["hoehe"]) || Py.Int(d["breite"]) is < 1 or > SeiteHoechstens || Py.Int(d["hoehe"]) is < 1 or > SeiteHoechstens)
        {
            return (null, "Abschnitt „licht“: Breite oder Höhe ungültig.");
        }
        var (b, h) = ((int)Py.Int(d["breite"]), (int)Py.Int(d["hoehe"]));
        byte[] gepackt;
        try
        {
            gepackt = d["daten"] is string s ? Convert.FromBase64String(s) : throw new FormatException();
        }
        catch (FormatException)
        {
            return (null, "Abschnitt „licht“: Daten sind kein Base64.");
        }
        var rg = new byte[b * h * 2];
        var (kanal, stelle) = (0, 0);
        for (var i = 0; i + 1 < gepackt.Length; i += 2)
        {
            var n = gepackt[i];
            if (n == 0 || kanal > 1 || stelle + n > b * h)
            {
                return (null, "Abschnitt „licht“: Daten passen nicht zur Größe.");
            }
            for (var k = 0; k < n; k++)
            {
                rg[((stelle + k) * 2) + kanal] = gepackt[i + 1];
            }
            stelle += n;
            if (stelle == b * h)
            {
                (kanal, stelle) = (kanal + 1, 0);
            }
        }
        if (gepackt.Length % 2 != 0 || kanal != 2)
        {
            return (null, "Abschnitt „licht“: Daten passen nicht zur Größe.");
        }
        return (new Lichtkarte(rg, b, h, (float)x, (float)z), null);
    }

    /// <summary>Rechnet die Karte fuer alle Haeuser der Szene; null ohne Haeuser.</summary>
    // A 1.52.0 (P12-688): in Tests mit eingeschaltetem Vorrat dieselben Netze wie die Baupruefung (sonst HausNetz wie bisher)
    public static Lichtkarte? Rechnen(StadtSzene sz) => Rechnen(sz.Haeuser.Select(h => (h.Min, h.Max, sz.PruefNetzFuerTests(h))).ToList());

    /// <summary>Rechnet die Karte fuer die Netze <paramref name="haeuser"/> (Kasten und Netz in Weltlage); null ohne Haeuser.</summary>
    public static Lichtkarte? Rechnen(IReadOnlyList<(Vector3 Min, Vector3 Max, Netz Netz)> haeuser)
    {
        if (haeuser.Count == 0)
        {
            return null;
        }
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        foreach (var (hMin, hMax, _) in haeuser)
        {
            min = Vector2.Min(min, new Vector2(hMin.X, hMin.Z));
            max = Vector2.Max(max, new Vector2(hMax.X, hMax.Z));
        }
        min -= new Vector2(Rand);
        max += new Vector2(Rand);
        var b = (int)((max.X - min.X) / Zelle) + 1;
        var h = (int)((max.Y - min.Y) / Zelle) + 1;
        var schatten = new byte[b * h];
        var fuss = new byte[b * h];
        var wand = new byte[b * h];
        foreach (var (_, _, netz) in haeuser)
        {
            var e = netz.Ecken;
            var ix = netz.Indizes;
            Vector3 P(uint i) => new(e[(int)i * Netz.Zahlen], e[((int)i * Netz.Zahlen) + 1], e[((int)i * Netz.Zahlen) + 2]);
            for (var k = 0; k + 2 < ix.Count; k += 3)
            {
                var (pa, pb, pc) = (P(ix[k]), P(ix[k + 1]), P(ix[k + 2]));
                Raster(schatten, b, h, min, AufBoden(pa), AufBoden(pb), AufBoden(pc));
                if (MathF.Min(pa.Y, MathF.Min(pb.Y, pc.Y)) < FussHoehe)
                {
                    // flache Teile am Fuss (Sockel, Stufen) mit ihrer Flaeche, Waende mit ihrer Unterkante als Linie
                    Raster(fuss, b, h, min, new Vector2(pa.X, pa.Z), new Vector2(pb.X, pb.Z), new Vector2(pc.X, pc.Z));
                    var unten = new[] { pa, pb, pc }.OrderBy(p => p.Y).ToArray();
                    if (unten[1].Y < FussHoehe && MathF.Abs(Vector3.Normalize(Vector3.Cross(pb - pa, pc - pa)).Y) < 0.3f)
                    {
                        Linie(wand, b, h, min, new Vector2(unten[0].X, unten[0].Z), new Vector2(unten[1].X, unten[1].Z));
                    }
                }
            }
        }
        var sw = Weich(Weich(AlsZahlen(schatten), b, h, 1), b, h, 1);
        // Quelle des Saums: flache Teile am Fuss und die Unterkanten der Waende (2 Zellen breit); unter flachen Teilen kein Saum
        var quelle = new float[b * h];
        for (var i = 0; i < b * h; i++)
        {
            quelle[i] = Math.Max(fuss[i], wand[i]);
        }
        var fw = Weich(Weich(quelle, b, h, 4), b, h, 4);
        var rg = new byte[b * h * 2];
        for (var i = 0; i < b * h; i++)
        {
            rg[i * 2] = (byte)(255 * (1f - (SchattenStaerke * sw[i])));
            rg[(i * 2) + 1] = (byte)(255 * (1f - (SaumStaerke * MathF.Min(1, fw[i] * 1.6f) * (1 - fuss[i]))));
        }
        return new Lichtkarte(rg, b, h, min.X, min.Y);
    }

    /// <summary>Punkt entlang der Sonne auf den Boden (Hoehe 0) gelegt.</summary>
    private static Vector2 AufBoden(Vector3 p) => new(p.X - (Sonne.X * p.Y / Sonne.Y), p.Z - (Sonne.Z * p.Y / Sonne.Y));

    private static float[] AlsZahlen(byte[] q)
    {
        var f = new float[q.Length];
        for (var i = 0; i < q.Length; i++)
        {
            f[i] = q[i];
        }
        return f;
    }

    /// <summary>Setzt jede Zelle, deren Mitte im Dreieck (a, c, d) liegt, auf 1.</summary>
    private static void Raster(byte[] ziel, int b, int h, Vector2 min, Vector2 a, Vector2 c, Vector2 d)
    {
        static float K(Vector2 p, Vector2 q, Vector2 r) => ((q.X - p.X) * (r.Y - p.Y)) - ((q.Y - p.Y) * (r.X - p.X));
        var flaeche = K(a, c, d);
        if (MathF.Abs(flaeche) < 1e-7f)
        {
            return;
        }
        var x0 = Math.Max(0, (int)((MathF.Min(a.X, MathF.Min(c.X, d.X)) - min.X) / Zelle));
        var x1 = Math.Min(b - 1, (int)((MathF.Max(a.X, MathF.Max(c.X, d.X)) - min.X) / Zelle) + 1);
        var z0 = Math.Max(0, (int)((MathF.Min(a.Y, MathF.Min(c.Y, d.Y)) - min.Y) / Zelle));
        var z1 = Math.Min(h - 1, (int)((MathF.Max(a.Y, MathF.Max(c.Y, d.Y)) - min.Y) / Zelle) + 1);
        for (var z = z0; z <= z1; z++)
        {
            for (var x = x0; x <= x1; x++)
            {
                var p = min + new Vector2((x + 0.5f) * Zelle, (z + 0.5f) * Zelle);
                var w0 = K(c, d, p) / flaeche;
                var w1 = K(d, a, p) / flaeche;
                var w2 = K(a, c, p) / flaeche;
                if (w0 >= 0 && w1 >= 0 && w2 >= 0)
                {
                    ziel[(z * b) + x] = 1;
                }
            }
        }
    }

    /// <summary>Setzt jede Zelle auf der Strecke a-b und ihre 8 Nachbarn auf 1 (Schritt eine halbe Zelle).</summary>
    private static void Linie(byte[] ziel, int b, int h, Vector2 min, Vector2 a, Vector2 e)
    {
        var n = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(a, e) / (Zelle / 2)));
        for (var i = 0; i <= n; i++)
        {
            var p = Vector2.Lerp(a, e, i / (float)n);
            var x = (int)MathF.Floor((p.X - min.X) / Zelle);
            var z = (int)MathF.Floor((p.Y - min.Y) / Zelle);
            for (var dz = -1; dz <= 1; dz++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (x + dx >= 0 && z + dz >= 0 && x + dx < b && z + dz < h)
                    {
                        ziel[((z + dz) * b) + x + dx] = 1;
                    }
                }
            }
        }
    }

    /// <summary>Kastenfilter mit Radius <paramref name="r"/> Zellen, erst laengs, dann quer (zweimal = weich wie Glocke).</summary>
    private static float[] Weich(float[] q, int b, int h, int r)
    {
        var t = new float[q.Length];
        var o = new float[q.Length];
        var n = (2 * r) + 1;
        for (var z = 0; z < h; z++)
        {
            float summe = 0;
            for (var x = -r; x < b + r; x++)
            {
                if (x + r < b && x + r >= 0)
                {
                    summe += q[(z * b) + x + r];
                }
                if (x - r - 1 >= 0 && x - r - 1 < b)
                {
                    summe -= q[(z * b) + x - r - 1];
                }
                if (x >= 0 && x < b)
                {
                    t[(z * b) + x] = summe / n;
                }
            }
        }
        for (var x = 0; x < b; x++)
        {
            float summe = 0;
            for (var z = -r; z < h + r; z++)
            {
                if (z + r < h && z + r >= 0)
                {
                    summe += t[((z + r) * b) + x];
                }
                if (z - r - 1 >= 0 && z - r - 1 < h)
                {
                    summe -= t[((z - r - 1) * b) + x];
                }
                if (z >= 0 && z < h)
                {
                    o[(z * b) + x] = summe / n;
                }
            }
        }
        return o;
    }
}
