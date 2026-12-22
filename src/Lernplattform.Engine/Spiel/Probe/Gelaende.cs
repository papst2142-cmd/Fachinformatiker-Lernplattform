using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>Ein Huegel (Kuppe): Mitte, Radius, Hoehe, rund oder laenglich (Laenge, Drehung in 15-Grad-Schritten).</summary>
public sealed record Huegel(int Nr, float X, float Z, float Radius, float Hoehe, bool Laenglich, float Laenge, int Dreh)
{
    /// <summary>Richtung der Laenge (Drehung 0 = laengs der x-Achse).</summary>
    public Vector2 Richtung => new(MathF.Cos(Dreh * MathF.PI / 180f), MathF.Sin(Dreh * MathF.PI / 180f));

    /// <summary>Halbe Laenge des Rueckens (Abstand der beiden Kuppenmitten von der Mitte), rund = 0.</summary>
    public float Ruecken => Laenglich ? MathF.Max(0f, (Laenge / 2) - Radius) : 0f;

    /// <summary>Abstand eines Punkts zum Ruecken (rund: zur Mitte).</summary>
    public float Abstand(Vector2 p)
    {
        var r = p - new Vector2(X, Z);
        if (Ruecken <= 0f)
        {
            return r.Length();
        }
        var t = Math.Clamp(Vector2.Dot(r, Richtung), -Ruecken, Ruecken);
        return (r - (Richtung * t)).Length();
    }

    /// <summary>Hoehe dieses Huegels an <paramref name="p"/> (Kosinus-Kuppe: oben flach, am Rand ohne Kante).</summary>
    public float HoeheAn(Vector2 p)
    {
        var d = Abstand(p) / Radius;
        return d >= 1f ? 0f : Hoehe * (1f + MathF.Cos(MathF.PI * d)) / 2f;
    }

    /// <summary>Umriss am Boden (fuer Draufsicht, Schatten und Pruefung): Kreis bzw. zwei Halbkreise mit geraden Seiten.</summary>
    public List<Vector2> Umriss(int schritte = 24)
    {
        var m = new Vector2(X, Z);
        var u = new List<Vector2>();
        var a = Richtung;
        var q = new Vector2(-a.Y, a.X);
        for (var seite = 0; seite < 2; seite++)
        {
            var mitte = m + (a * (seite == 0 ? Ruecken : -Ruecken));
            for (var i = 0; i <= schritte / 2; i++)
            {
                var w = (MathF.PI * i / (schritte / 2)) - (MathF.PI / 2) + (seite * MathF.PI);
                u.Add(mitte + (a * (MathF.Cos(w) * Radius)) + (q * (MathF.Sin(w) * Radius)));
            }
        }
        return u;
    }
}

/// <summary>
/// Welle A 0.66.0 / S 0.42.0 (Weisung P12-192, Nico 1c 2b 3c 4a 5a; Hinweise P12-191): Gelaende Stufe 1. Daten
/// <c>stadtdaten.gelaende</c> = <c>{"huegel": [{x, y, radius, hoehe, form: rund|laenglich, laenge?, dreh?}], "gemalt": [[i, j, h], …]}</c>.
/// Huegel sind Kuppen (Radius 1–3, Hoehe 0,2–1,5, laenglich bis Laenge 6, Drehung in 15 Grad); gemalt sind Hoehen in
/// Hundertsteln auf dem Raster <see cref="Raster"/> 0,5 (Punkt i, j = Lage i · 0,5, j · 0,5), dazwischen linear. Die Hoehe
/// ist das Groesste aus Huegeln und Gemaltem, hoechstens <see cref="HoeheMax"/>. Nur Darstellung: Flaeche im Stadtnetz (kein
/// neuer Zeichenaufruf), Stuecke, Baeume und Kleingruen stehen auf der Hoehe ihrer Mitte, die Figur geht darueber; Wege,
/// Fingerabdruecke und Stadt-Uhr bleiben gleich. Ohne den Abschnitt (Fassung 0) gibt es kein Gelaende und nichts aendert sich.
/// </summary>
public sealed class Gelaende
{
    public const string Abschnitt = "gelaende";

    /// <summary>Raster der gemalten Hoehen und des Netzes in der Naehe.</summary>
    public const float Raster = 0.5f;

    /// <summary>Raster des Netzes aus der Ferne (ab <see cref="StadtSzene.FernAb"/>).</summary>
    public const float RasterFern = 1.0f;

    public const float HoeheMax = 1.5f;
    public const float HoeheMin = 0.2f;
    public const float RadiusMin = 1f;
    public const float RadiusMax = 3f;
    public const float LaengeMax = 6f;

    /// <summary>Freier Saum: so weit bleibt jeder Huegel von Haus, Strasse, Weg, Gleis, Wasser, Platz, Haltestelle, Zebra und Ampel.</summary>
    public const float Saum = 1.5f;

    public const int HuegelHoechstens = 16;
    public const int DreieckeHoechstens = 6000;

    /// <summary>Steiler als 45 Grad (Steigung 1) ist ein Hang fuer die Figur gesperrt (E1).</summary>
    public const float SteilAb = 1f;

    /// <summary>
    /// Das Netz liegt so weit ueber der Hoehe (wie der Park), damit es am flachen Rand nicht mit der Wiese um dasselbe
    /// Bildpixel kaempft; Stuecke und Figur stehen auf <see cref="Boden"/>.
    /// </summary>
    public const float Ueber = 0.012f;

    /// <summary>Farbe der Flaeche: die Wiese (Boden der Stadt), damit der Huegel ohne Kante aus der Wiese waechst (E1).</summary>
    public static readonly Vector3 Farbe = Netz.Farbe("#9CC48A");

    private readonly Dictionary<(int I, int J), float> _gemalt;

    public IReadOnlyList<Huegel> Huegel { get; }

    /// <summary>Gemalte Hoehen je Rasterpunkt (i, j) in Feldern (nicht Hundertsteln).</summary>
    public IReadOnlyDictionary<(int I, int J), float> Gemalt => _gemalt;

    /// <summary>Rand des Rechtecks einer Senke in Rasterpunkten um die tiefen Punkte (A 1.51.0, P12-624: 2).</summary>
    public const int RandRaster = 2;

    public Gelaende(IReadOnlyList<Huegel> huegel, Dictionary<(int I, int J), float> gemalt)
    {
        Huegel = huegel;
        _gemalt = gemalt;
        float x1 = float.MaxValue, z1 = float.MaxValue, x2 = float.MinValue, z2 = float.MinValue;
        foreach (var ((i, j), h) in gemalt)
        {
            if (h < 0)
            {
                // zwei Raster Rand: der aeussere Ring liegt ganz auf 0 und deckt die Kante des Bodens (sonst sah man ueber der
                // Boeschung die Seitenflaeche des Bodens als dunkle Linie, Chat-Fund P12-624 Punkt 2)
                (x1, z1, x2, z2) = (MathF.Min(x1, (i - RandRaster) * Raster), MathF.Min(z1, (j - RandRaster) * Raster),
                    MathF.Max(x2, (i + RandRaster) * Raster), MathF.Max(z2, (j + RandRaster) * Raster));
            }
        }
        Senke = x1 > x2 ? null : (x1, z1, x2, z2);
    }

    // ---- A 1.51.0 / S 0.78.0 (Welle G5c, Weisungen P12-597 3b, P12-606, P12-619 Punkt 3): Senken mit Wasser ----

    /// <summary>Tiefste gemalte Hoehe einer Senke (1,6 = 8 m unter dem Boden).</summary>
    public const float TiefeMax = 1.6f;

    /// <summary>Wasserspiegel in Senken (eine Hoehe fuer alle Senken, 0,45 unter dem Boden): tieferes Gelaende steht unter Wasser.</summary>
    public const float Wasserspiegel = -0.45f;

    /// <summary>Rechteck um alle Senken (gemalte Hoehe unter 0) mit <see cref="RandRaster"/> Rasterpunkten Rand; null ohne Senke (dann aendert sich nichts).</summary>
    public (float X1, float Z1, float X2, float Z2)? Senke { get; }

    /// <summary>Bruecken der Szene (Mittellinie A-B, halbe Breite mit Gehweg): dort geht die Figur auf Hoehe 0 ueber das Wasser.</summary>
    public List<(Vector2 A, Vector2 B, float Halb)> Decks { get; } = [];

    /// <summary>Liegt (x, z) auf einer Bruecke?</summary>
    public bool AufDeck(float x, float z)
    {
        var p = new Vector2(x, z);
        foreach (var (a, b, halb) in Decks)
        {
            var d = b - a;
            var t = d.LengthSquared() < 1e-9f ? 0f : Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0f, 1f);
            if (Vector2.Distance(p, a + (d * t)) <= halb)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Gemalt mit einer Senke (Hoehe unter 0)? Dann bekommt die Datei eine neue Formatnummer.</summary>
    public static bool HatSenke(PyObjekt? stadtDaten) =>
        stadtDaten is not null && Py.Hat(stadtDaten, Abschnitt) && stadtDaten[Abschnitt] is PyObjekt g && Py.Hat(g, "gemalt")
        && g["gemalt"] is List<object?> punkte && punkte.Any(p => p is List<object?> { Count: 3 } q && q[2] is long h && h < 0);

    /// <summary>
    /// Das Gelaende einer Stadt (null ohne Abschnitt). Falsch gespeicherte Eintraege fehlen hier; die Pruefung
    /// (<see cref="Lesen"/>) meldet sie rot.
    /// </summary>
    public static Gelaende? Aus(PyObjekt? stadtDaten) =>
        WeglassenWert.Value || stadtDaten is null || !Py.Hat(stadtDaten, Abschnitt) ? null : Lesen(stadtDaten, []);

    /// <summary>
    /// Szene ohne Gelaende bauen (je Ablauf): die Pruefung „unerreichbar nur wegen des Hangs“ vergleicht damit, Tests nutzen
    /// es als Gegenprobe (Stadt wie vor A 0.66.0).
    /// </summary>
    public static bool Weglassen { get => WeglassenWert.Value; set => WeglassenWert.Value = value; }
    private static readonly AsyncLocal<bool> WeglassenWert = new();

    /// <summary>Gegenprobe: Kleingruen ohne die Regel „Fuss flach“ (nur Tests, je Ablauf).</summary>
    public static bool FlachAltFuerTests { get => FlachAlt.Value; set => FlachAlt.Value = value; }
    private static readonly AsyncLocal<bool> FlachAlt = new();

    /// <summary>Liest das Gelaende und sammelt Texte zu falsch gespeicherten Eintraegen (leer = in Ordnung).</summary>
    public static Gelaende? Lesen(PyObjekt stadtDaten, List<(string Text, Vector2? Stelle)> fehler)
    {
        if (!Py.Hat(stadtDaten, Abschnitt))
        {
            return null;
        }
        var huegel = new List<Huegel>();
        var gemalt = new Dictionary<(int, int), float>();
        if (stadtDaten[Abschnitt] is not PyObjekt g)
        {
            fehler.Add(("Das Gelände ist falsch gespeichert.", null));
            return new Gelaende(huegel, gemalt);
        }
        foreach (var (k, _) in g)
        {
            if (k is not ("huegel" or "gemalt"))
            {
                fehler.Add(($"Das Gelände hat ein unbekanntes Feld „{k}“.", null));
            }
        }
        if (Py.Hat(g, "huegel"))
        {
            if (g["huegel"] is not List<object?> liste)
            {
                fehler.Add(("Die Hügel sind falsch gespeichert.", null));
            }
            else
            {
                for (var i = 0; i < liste.Count; i++)
                {
                    if (HuegelLesen(liste[i], i + 1, out var text) is { } h)
                    {
                        huegel.Add(h);
                    }
                    else
                    {
                        fehler.Add((text, Mitte(liste[i])));
                    }
                }
            }
        }
        if (Py.Hat(g, "gemalt"))
        {
            if (g["gemalt"] is not List<object?> punkte)
            {
                fehler.Add(("Die gemalten Höhen sind falsch gespeichert.", null));
            }
            else
            {
                foreach (var p in punkte)
                {
                    // A 1.51.0 (G5c): auch unter 0 (Senke) bis -TiefeMax; 0 wird nie gespeichert
                    if (p is List<object?> { Count: 3 } q && q[0] is long i && q[1] is long j && q[2] is long h && i >= 0 && j >= 0
                        && h != 0 && h >= -(long)MathF.Round(TiefeMax * 100) && h <= (long)MathF.Round(HoeheMax * 100) && i < 100000 && j < 100000
                        && !gemalt.ContainsKey(((int)i, (int)j)))
                    {
                        gemalt[((int)i, (int)j)] = h / 100f;
                    }
                    else
                    {
                        fehler.Add(("Eine gemalte Höhe ist falsch gespeichert.", null));
                        break;
                    }
                }
            }
        }
        return new Gelaende(huegel, gemalt);
    }

    private static Vector2? Mitte(object? o) =>
        o is PyObjekt d && d["x"] is long or double && d["y"] is long or double ? new Vector2((float)Py.F(d["x"]), (float)Py.F(d["y"])) : null;

    /// <summary>Ein gespeicherter Huegel (null = falsch gespeichert).</summary>
    public static Huegel? HuegelAus(object? o, int nr) => HuegelLesen(o, nr, out _);

    private static Huegel? HuegelLesen(object? o, int nr, out string text)
    {
        text = $"Hügel Nr. {nr} ist falsch gespeichert.";
        if (o is not PyObjekt d)
        {
            return null;
        }
        bool Zahl(string k) => Py.Hat(d, k) && d[k] is long or double;
        foreach (var (k, _) in d)
        {
            if (k is not ("x" or "y" or "radius" or "hoehe" or "form" or "laenge" or "dreh"))
            {
                return null;
            }
        }
        if (!Zahl("x") || !Zahl("y") || !Zahl("radius") || !Zahl("hoehe") || d["form"] is not ("rund" or "laenglich"))
        {
            return null;
        }
        var laenglich = Py.Gleich(d["form"], "laenglich");
        var r = (float)Py.F(d["radius"]);
        var h = (float)Py.F(d["hoehe"]);
        if (r < RadiusMin - 0.001f || r > RadiusMax + 0.001f)
        {
            text = $"Hügel Nr. {nr}: Radius muss zwischen 1 und 3 liegen.";
            return null;
        }
        if (h < HoeheMin - 0.001f || h > HoeheMax + 0.001f)
        {
            text = $"Hügel Nr. {nr}: Höhe muss zwischen 0,2 und 1,5 liegen.";
            return null;
        }
        var laenge = 0f;
        var dreh = 0;
        if (laenglich)
        {
            if (!Zahl("laenge"))
            {
                return null;
            }
            laenge = (float)Py.F(d["laenge"]);
            if (laenge < (2 * r) - 0.001f || laenge > LaengeMax + 0.001f)
            {
                text = $"Hügel Nr. {nr}: ein länglicher Hügel ist mindestens so lang wie breit und höchstens 6 lang.";
                return null;
            }
        }
        else if (Py.Hat(d, "laenge"))
        {
            return null;
        }
        if (Py.Hat(d, "dreh"))
        {
            if (d["dreh"] is not long dl || dl < 0 || dl >= 360 || dl % 15 != 0)
            {
                text = $"Hügel Nr. {nr}: Drehung nur in Schritten von 15 Grad.";
                return null;
            }
            dreh = (int)dl;
        }
        return new Huegel(nr, (float)Py.F(d["x"]), (float)Py.F(d["y"]), r, h, laenglich, laenge, dreh);
    }

    /// <summary>
    /// Hoehe des Gelaendes an (x, z): Groesstes aus Huegeln und Gemaltem, hoechstens <see cref="HoeheMax"/>. Seit A 1.51.0 (G5c)
    /// auch unter 0, wo gemalt eine Senke ist und kein Huegel steht (bis <see cref="TiefeMax"/>).
    /// </summary>
    public float Hoehe(float x, float z)
    {
        var p = new Vector2(x, z);
        var h = 0f;
        foreach (var k in Huegel)
        {
            h = MathF.Max(h, k.HoeheAn(p));
        }
        if (_gemalt.Count > 0)
        {
            var g = GemaltAn(x, z);
            h = Senke is null || h > 0f ? MathF.Max(h, g) : g;
        }
        return Math.Clamp(h, -TiefeMax, HoeheMax);
    }

    /// <summary>Gemalte Hoehe an (x, z): linear zwischen den vier Rasterpunkten (fehlender Punkt = 0).</summary>
    public float GemaltAn(float x, float z)
    {
        var fx = x / Raster;
        var fz = z / Raster;
        var i = (int)MathF.Floor(fx);
        var j = (int)MathF.Floor(fz);
        var tx = fx - i;
        var tz = fz - j;
        float W(int a, int b) => _gemalt.GetValueOrDefault((a, b));
        return (W(i, j) * (1 - tx) * (1 - tz)) + (W(i + 1, j) * tx * (1 - tz)) + (W(i, j + 1) * (1 - tx) * tz) + (W(i + 1, j + 1) * tx * tz);
    }

    /// <summary>S 0.83.0 (Weisung P12-1042/1043): Hoehe des Gelaende-Netzes an (x, z), genau wie gezeichnet (Raster 0,5, je Zelle
    /// die Dreiecke a-c-b und b-c-d, Hoehe + <see cref="Ueber"/>), oder null, wo keine Zelle des Gelaendes liegt (flacher Boden).
    /// Gebraucht von der Pruefung "Rein-und-wieder-raus" und der Kamera am Hang (<see cref="Kamera.HangBoden"/>).</summary>
    public float? NetzHoehe(float x, float z)
    {
        const float r = Raster;
        var s = (int)MathF.Floor(x / r);
        var t = (int)MathF.Floor(z / r);
        float ha = RasterHoehe(s, t), hb = RasterHoehe(s + 1, t), hc = RasterHoehe(s, t + 1), hd = RasterHoehe(s + 1, t + 1);
        if (ha == 0f && hb == 0f && hc == 0f && hd == 0f)
        {
            return null;
        }
        var u = (x / r) - s;
        var v = (z / r) - t;
        var h = u + v <= 1f ? ha + ((hb - ha) * u) + ((hc - ha) * v) : hd + ((hc - hd) * (1f - u)) + ((hb - hd) * (1f - v));
        return h + Ueber;
    }

    /// <summary>S 0.84.0: true, wenn <see cref="NetzHoehe"/> im ganzen Kasten sicher null ist (keine Zelle des Gelaendes). Kaesten mit mehr
    /// als <paramref name="hoechstens"/> Rasterpunkten werden nicht geprueft (false = nicht bekannt).</summary>
    public bool NetzFrei(float minX, float minZ, float maxX, float maxZ, int hoechstens)
    {
        int s0 = (int)MathF.Floor(minX / Raster), t0 = (int)MathF.Floor(minZ / Raster);
        int s1 = (int)MathF.Floor(maxX / Raster) + 1, t1 = (int)MathF.Floor(maxZ / Raster) + 1;
        if ((long)(s1 - s0 + 1) * (t1 - t0 + 1) > hoechstens)
        {
            return false;
        }
        for (var i = s0; i <= s1; i++)
        {
            for (var j = t0; j <= t1; j++)
            {
                if (RasterHoehe(i, j) != 0f)
                {
                    return false;
                }
            }
        }
        return true;
    }

    // S 0.83.0 (P12-1043 H3): Hoehen an den Rasterpunkten einmal rechnen (die Kamera fragt je Bild viele Punkte; das Gelaende
    // aendert sich nach dem Anlegen nicht). Gleicher Wert wie Hoehe(i * Raster, j * Raster).
    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int I, int J), float> _rasterHoehe = new();

    private float RasterHoehe(int i, int j) => _rasterHoehe.GetOrAdd((i, j), p => Hoehe(p.I * Raster, p.J * Raster));

    /// <summary>Hoehe, auf der Stuecke, Baeume, Kleingruen und die Figur stehen (auf dem Netz, ausserhalb 0).</summary>
    public float Boden(float x, float z)
    {
        var h = Hoehe(x, z);
        if (h < 0f)
        {
            // Senke: auf der Bruecke die Hoehe der Strasse, sonst nie tiefer als der Wasserspiegel
            return AufDeck(x, z) ? 0f : MathF.Max(h, Wasserspiegel) + Ueber;
        }
        return h > 0f ? h + Ueber : 0f;
    }

    /// <summary>S 0.83.0 (Weisung P12-1044): halbe Breite des Stamms eines gesetzten Baums (Rand, an dem der Fuss gemessen wird;
    /// bisher <c>StadtbauPruefung.BaumStamm</c>).</summary>
    public const float StammRand = 0.08f;

    /// <summary>S 0.83.0: Punkte auf dem Stammrand fuer <see cref="BaumFuss"/>.</summary>
    public const int StammRandPunkte = 16;

    /// <summary>
    /// S 0.83.0 (Weisung P12-1044, Nico "Baeume am Hang setzen"): Hoehe, auf der ein gesetzter Baum mit Mitte (x, z) steht: der
    /// TIEFSTE Punkt des Bodens auf seinem Stammrand (Mitte und <see cref="StammRandPunkte"/> Punkte im Abstand
    /// <see cref="StammRand"/>). So schwebt der Stamm talseitig nie; bergseitig steckt er im Hang (erlaubt).
    /// </summary>
    public float BaumFuss(float x, float z)
    {
        var h = Boden(x, z);
        for (var k = 0; k < StammRandPunkte; k++)
        {
            var w = k * MathF.Tau / StammRandPunkte;
            h = MathF.Min(h, Boden(x + (StammRand * MathF.Cos(w)), z + (StammRand * MathF.Sin(w))));
        }
        return h;
    }

    /// <summary>So weit darf der Fuss eines Baums oder Kleingruens am Rand von der Hoehe der Mitte abweichen.</summary>
    public const float FussSpiel = 0.02f;

    /// <summary>Steht ein runder Fuss (Mitte x, z, Radius r) eben genug (8 Randpunkte bis <see cref="FussSpiel"/>)?</summary>
    public bool Flach(float x, float z, float r)
    {
        if (FlachAlt.Value)
        {
            return true;
        }
        if (Senke is not null && Hoehe(x, z) < 0f)
        {
            // A 1.51.0 (G5c): in einer Senke (Boeschung und Wasser) waechst kein Kleingruen
            return false;
        }
        var mitte = Boden(x, z);
        for (var k = 0; k < 8; k++)
        {
            var w = k * MathF.PI / 4;
            if (MathF.Abs(Boden(x + (r * MathF.Cos(w)), z + (r * MathF.Sin(w))) - mitte) > FussSpiel)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Steigung (Betrag des Gefaelles) an (x, z).</summary>
    public float Steigung(float x, float z)
    {
        const float d = 0.05f;
        var gx = (Hoehe(x + d, z) - Hoehe(x - d, z)) / (2 * d);
        var gz = (Hoehe(x, z + d) - Hoehe(x, z - d)) / (2 * d);
        return MathF.Sqrt((gx * gx) + (gz * gz));
    }

    /// <summary>
    /// Steiler als 45 Grad: fuer die Figur gesperrt. Seit A 1.51.0 (G5c) auch das Wasser einer Senke (und das Ufer bis 0,05 ueber
    /// dem Wasserspiegel), ausser auf einer Bruecke: die Figur geht nie ins Wasser.
    /// </summary>
    public bool ZuSteil(float x, float z) =>
        Senke is null ? Steigung(x, z) > SteilAb : !AufDeck(x, z) && (Steigung(x, z) > SteilAb || Hoehe(x, z) < Wasserspiegel + 0.05f);

    /// <summary>Normale der Flaeche an (x, z).</summary>
    public Vector3 Normale(float x, float z)
    {
        const float d = 0.05f;
        var gx = (Hoehe(x + d, z) - Hoehe(x - d, z)) / (2 * d);
        var gz = (Hoehe(x, z + d) - Hoehe(x, z - d)) / (2 * d);
        return Vector3.Normalize(new Vector3(-gx, 1f, -gz));
    }

    /// <summary>Rechteck, ausserhalb dessen die Hoehe 0 ist (leer = kein Gelaende).</summary>
    public (float X1, float Z1, float X2, float Z2)? Bereich()
    {
        float x1 = float.MaxValue, z1 = float.MaxValue, x2 = float.MinValue, z2 = float.MinValue;
        foreach (var k in Huegel)
        {
            foreach (var p in k.Umriss(8))
            {
                (x1, z1, x2, z2) = (MathF.Min(x1, p.X), MathF.Min(z1, p.Y), MathF.Max(x2, p.X), MathF.Max(z2, p.Y));
            }
            var a = k.Ruecken + k.Radius;
            (x1, z1, x2, z2) = (MathF.Min(x1, k.X - a), MathF.Min(z1, k.Z - a), MathF.Max(x2, k.X + a), MathF.Max(z2, k.Z + a));
        }
        foreach (var ((i, j), _) in _gemalt)
        {
            (x1, z1, x2, z2) = (MathF.Min(x1, (i - 1) * Raster), MathF.Min(z1, (j - 1) * Raster), MathF.Max(x2, (i + 1) * Raster), MathF.Max(z2, (j + 1) * Raster));
        }
        // A 1.51.0 (P12-624): das ganze Rechteck der Senke (Rand RandRaster) gehoert zum Netz, sonst blieb im aeusseren Ring ein
        // Spalt zum Loch im Boden (Himmel und Seite des Wassers sichtbar)
        if (Senke is { } sk)
        {
            (x1, z1, x2, z2) = (MathF.Min(x1, sk.X1), MathF.Min(z1, sk.Z1), MathF.Max(x2, sk.X2), MathF.Max(z2, sk.Z2));
        }
        return x1 > x2 ? null : (x1, z1, x2, z2);
    }

    /// <summary>Die Zellen des Netzes (Raster <paramref name="raster"/>) mit Hoehe an wenigstens einer Ecke.</summary>
    public IEnumerable<(int S, int Z)> Zellen(float raster, int spaltenMax, int zeilenMax)
    {
        if (Bereich() is not { } b)
        {
            yield break;
        }
        var s0 = Math.Max(0, (int)MathF.Floor(b.X1 / raster));
        var s1 = Math.Min(spaltenMax - 1, (int)MathF.Ceiling(b.X2 / raster));
        var z0 = Math.Max(0, (int)MathF.Floor(b.Z1 / raster));
        var z1 = Math.Min(zeilenMax - 1, (int)MathF.Ceiling(b.Z2 / raster));
        for (var s = s0; s <= s1; s++)
        {
            for (var z = z0; z <= z1; z++)
            {
                // A 1.51.0 (G5c): auch Senken, und das ganze Rechteck der Senken (dort hat der Boden der Stadt ein Loch)
                if (Hoehe(s * raster, z * raster) != 0f || Hoehe((s + 1) * raster, z * raster) != 0f
                    || Hoehe(s * raster, (z + 1) * raster) != 0f || Hoehe((s + 1) * raster, (z + 1) * raster) != 0f
                    // P12-624: jede Zelle, die das Rechteck schneidet (fern mit Raster 1,0 liegt der Rand der Senke mitten in einer Zelle;
                    // nur ganz innen liegende Zellen liessen dort einen Spalt von 0,5 zum Loch im Boden)
                    || (Senke is { } sk && (s + 1) * raster > sk.X1 + 0.001f && s * raster < sk.X2 - 0.001f && (z + 1) * raster > sk.Z1 + 0.001f
                        && z * raster < sk.Z2 - 0.001f))
                {
                    yield return (s, z);
                }
            }
        }
    }

    /// <summary>Zahl der Dreiecke des Netzes in der Naehe (Grenze <see cref="DreieckeHoechstens"/>).</summary>
    public int Dreiecke(float breite, float tiefe) => 2 * Zellen(Raster, (int)MathF.Ceiling(breite / Raster), (int)MathF.Ceiling(tiefe / Raster)).Count();

    /// <summary>
    /// Das Netz des Gelaendes in <paramref name="netz"/> (nah Raster 0,5, fern 1,0): je Zelle zwei Dreiecke, Hoehe +
    /// <see cref="Ueber"/>, Normale aus dem Gefaelle, Faerbung des Netzes je Ecke (Winter: Schnee wie die Wiese).
    /// </summary>
    public void Hinzu(Netz netz, float breite, float tiefe, bool fern) => Hinzu(netz, breite, tiefe, fern, false);

    /// <summary>
    /// Wie <see cref="Hinzu(Netz, float, float, bool)"/>; A 1.51.0 (G5c): mit einer Senke liegt das Wasser als Flaeche auf dem
    /// <see cref="Wasserspiegel"/> ueber dem Rechteck der Senke (das hoehere Gelaende deckt es ausserhalb), und mit
    /// <paramref name="kies"/> geht die Wiese an der Boeschung zum Wasser hin weich in den Kies des Ufers ueber (zweite Marke wie
    /// der Uferrand der Teiche, Welle G5b).
    /// </summary>
    public void Hinzu(Netz netz, float breite, float tiefe, bool fern, bool kies)
    {
        var raster = fern ? RasterFern : Raster;
        var spalten = (int)MathF.Ceiling(breite / raster);
        var zeilen = (int)MathF.Ceiling(tiefe / raster);
        var ecken = new Dictionary<(int, int), uint>();
        var punkte = new List<Vector3>();
        var normalen = new List<Vector3>();
        var indizes = new List<uint>();
        uint Ecke(int s, int z)
        {
            if (!ecken.TryGetValue((s, z), out var e))
            {
                var x = Math.Min(s * raster, breite);
                var y = Math.Min(z * raster, tiefe);
                e = (uint)punkte.Count;
                ecken[(s, z)] = e;
                punkte.Add(new Vector3(x, Hoehe(x, y) + Ueber, y));
                normalen.Add(Normale(x, y));
            }
            return e;
        }
        foreach (var (s, z) in Zellen(raster, spalten, zeilen))
        {
            var a = Ecke(s, z);
            var b = Ecke(s + 1, z);
            var c = Ecke(s, z + 1);
            var d = Ecke(s + 1, z + 1);
            indizes.AddRange([a, c, b, b, c, d]);
        }
        var alt = netz.Faerbung;
        if (Senke is not null && kies)
        {
            // Boeschung: Wiese oben, Kies zum Wasser hin (ab 0,32 ueber dem Wasser, ganz Kies ab 0,08), weich im Shader gemischt;
            // Schnee (Winter) bleibt Schnee. Jede Ecke des Gelaendes bekommt beide Marken (oben Anteil Kies 0): sonst verlaeuft
            // Blau ueber ein Dreieck von der Farbe zur Marke und der Shader zeigt Streifen aus allen Texturen (selbst gefunden
            // an den Bildern der Senke in Stadt 1, Test SenkeBrueckeTests)
            var gras = Texturen.Marke(Texturen.Schicht("acg_Grass004"));
            var kiesMarke = Texturen.Marke(Texturen.Schicht("acg_Gravel022"));
            netz.Faerbung = (f, ny, y) =>
            {
                var g = alt is null ? f : alt(f, ny, y);
                if (g.X >= 1.5f || g.Y >= 15.5f)
                {
                    return g;
                }
                var w = Math.Clamp((Wasserspiegel + 0.32f - (y - Ueber)) / 0.24f, 0f, 1f);
                return new Vector3(g.X, g.Y + gras, kiesMarke + 0.5f + (7f * w));
            };
        }
        netz.HinzuGitter(punkte, normalen, Farbe, indizes);
        netz.Faerbung = alt;
        if (Senke is { } sk)
        {
            netz.Hinzu(new Teil(TeilArt.Quader, sk.X1, Wasserspiegel - 0.01f, sk.Z1, sk.X2, Wasserspiegel + Ueber, sk.Z2, WasserFarbe));
        }
    }

    /// <summary>Farbe des Wassers einer Senke (wie Teiche und Fluss).</summary>
    public static readonly Vector3 WasserFarbe = Netz.Farbe("#4FA8D8");

    /// <summary>
    /// Hoehenlinien (Draufsicht des Werkzeugs) auf den Stufen <paramref name="stufe"/>, 2·stufe, … als Strecken; Raster
    /// 0,25, Verfahren „Marching Squares“.
    /// </summary>
    public List<(float Stufe, Vector2 A, Vector2 B)> Hoehenlinien(float stufe, float breite, float tiefe)
    {
        var linien = new List<(float, Vector2, Vector2)>();
        if (Bereich() is not { } b)
        {
            return linien;
        }
        const float r = 0.25f;
        var s0 = Math.Max(0, (int)MathF.Floor(b.X1 / r));
        var s1 = Math.Min((int)(breite / r), (int)MathF.Ceiling(b.X2 / r));
        var z0 = Math.Max(0, (int)MathF.Floor(b.Z1 / r));
        var z1 = Math.Min((int)(tiefe / r), (int)MathF.Ceiling(b.Z2 / r));
        // Lauf 1447/1448 (Werkzeug Windows, Absturz OverflowException): liegt der Bereich ganz ausserhalb der Karte (z. B. eine
        // Senke jenseits des Rands), ist das Feld leer statt negativ gross; dann gibt es keine Linien
        if (s1 < s0 || z1 < z0)
        {
            return linien;
        }
        var h = new float[s1 - s0 + 1, z1 - z0 + 1];
        for (var s = s0; s <= s1; s++)
        {
            for (var z = z0; z <= z1; z++)
            {
                h[s - s0, z - z0] = Hoehe(s * r, z * r);
            }
        }
        // A 1.51.0 (G5c): mit einer Senke auch die Linien unter 0 (ohne Senke wie bisher nur ueber 0)
        var stufen = new List<float>();
        for (var stufeH = stufe; stufeH <= HoeheMax + 0.001f; stufeH += stufe)
        {
            stufen.Add(stufeH);
        }
        for (var stufeH = -stufe; Senke is not null && stufeH >= -TiefeMax - 0.001f; stufeH -= stufe)
        {
            stufen.Add(stufeH);
        }
        foreach (var stufeH in stufen)
        {
            for (var s = s0; s < s1; s++)
            {
                for (var z = z0; z < z1; z++)
                {
                    var p = new[] { new Vector2(s * r, z * r), new Vector2((s + 1) * r, z * r), new Vector2((s + 1) * r, (z + 1) * r), new Vector2(s * r, (z + 1) * r) };
                    var w = new[] { h[s - s0, z - z0], h[s + 1 - s0, z - z0], h[s + 1 - s0, z + 1 - z0], h[s - s0, z + 1 - z0] };
                    var schnitte = new List<Vector2>();
                    for (var k = 0; k < 4; k++)
                    {
                        var (wa, wb) = (w[k], w[(k + 1) % 4]);
                        if ((wa < stufeH) != (wb < stufeH))
                        {
                            schnitte.Add(Vector2.Lerp(p[k], p[(k + 1) % 4], (stufeH - wa) / (wb - wa)));
                        }
                    }
                    for (var k = 0; k + 1 < schnitte.Count; k += 2)
                    {
                        linien.Add((stufeH, schnitte[k], schnitte[k + 1]));
                    }
                }
            }
        }
        return linien;
    }

    /// <summary>Daten eines Huegels zum Speichern (Zahlen auf 0,01, Drehung ganz).</summary>
    public static PyObjekt HuegelDaten(float x, float z, float radius, float hoehe, bool laenglich, float laenge, int dreh)
    {
        var d = new PyObjekt
        {
            { "x", Math.Round(x, 2) },
            { "y", Math.Round(z, 2) },
            { "radius", Math.Round(radius, 2) },
            { "hoehe", Math.Round(hoehe, 2) },
            { "form", laenglich ? "laenglich" : "rund" },
        };
        if (laenglich)
        {
            d.Add("laenge", Math.Round(laenge, 2));
            d.Add("dreh", (long)dreh);
        }
        return d;
    }

    /// <summary>Kurzer Text zu einem Huegel (Werkzeug).</summary>
    public static string Beschreibung(Huegel h) => string.Create(CultureInfo.GetCultureInfo("de-DE"),
        $"Hügel Nr. {h.Nr}: Radius {h.Radius:0.##}, Höhe {h.Hoehe:0.##}{(h.Laenglich ? $", länglich {h.Laenge:0.##}, {h.Dreh} Grad" : "")}");
}
