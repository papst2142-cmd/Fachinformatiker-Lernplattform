namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisung ARK-33 (Nico: in 3-2 steckte das Hologramm des Professors in der Plattform): wie gross Hologramm und Tablets gezeichnet werden und welche
/// festen Dinge eines Levels man sieht, als Rechtecke in der Spielebene (x nach rechts, y nach oben). Danach prueft der Test, dass kein Hologramm und kein
/// Tablet in etwas Festem steckt. Die Masse kommen aus den Modellen (Test <c>Umriss_PasstZuDenModellen</c>), nicht aus der Erinnerung.
/// </summary>
public static class Umriss
{
    /// <summary>Hologramm: so gross wird <c>nachtweih.glb</c> gezeichnet (Neustart: <c>HoloGroesse</c>, um 0,3 gedreht).</summary>
    public const float HoloGroesse = 1.3f, HoloDrehung = -0.3f;

    /// <summary>Halbe Breite und Hoehe des gezeichneten Hologramms, aus dem Modell gerechnet.</summary>
    public const float HoloHalb = 0.40f, HoloHoch = 2.38f;

    /// <summary>Tablet (Formen.Tablet): 1,30 m breit, 0,91 m hoch, schwebt mit der Mitte 0,75 m ueber seinem Ort und wippt 6 cm auf und ab.</summary>
    public const float TabletHalb = 0.65f, TabletMitte = 0.75f, TabletHalbHoch = 0.455f, TabletWippen = 0.06f;

    /// <summary>Plattformen (Formen.Platte) reichen mit Duesen 0,75 m unter ihre Oberkante, Container 2,2 m.</summary>
    public const float PlatteUnten = 0.75f, ContainerUnten = 2.2f;

    /// <summary>Rohr der Bewaesserung (Formen.Rohr): Flansche reichen 0,97 m unter die Oberkante.</summary>
    public const float RohrUnten = 0.97f;

    /// <summary>Datenpakete (Formen.Paket) sind so hoch.</summary>
    public const float PaketUnten = 1.3f;

    /// <summary>So dick sind die Bloecke aus Nullen und Einsen.</summary>
    public const float BitDick = 1.1f;

    /// <summary>
    /// Worauf das Hologramm steht: auf dem obersten festen Boden (Boden oder Kiste) an seinem Ort. Frueher suchte das Spiel nur unter 1,5 m und stellte es
    /// so in 1-1 und 3-3 in einen hoeheren Boden hinein; Plattformen und Fahrbahnen tragen es nie.
    /// </summary>
    public static float HoloBoden(Level l, float x) => l.Boeden.Where(b => x > b.Von && x < b.Bis).Select(b => b.Y)
        .Concat(l.Kisten.Where(k => x > k.X && x < k.X + k.Breit).Select(k => k.Y + k.Hoch)).DefaultIfEmpty(0).Max();

    public static (float L, float R, float U, float O) Holo(Level l, float x)
    {
        var boden = HoloBoden(l, x);
        return (x - HoloHalb, x + HoloHalb, boden, boden + HoloHoch);
    }

    public static (float L, float R, float U, float O) Tablet(Ding d) =>
        (d.X - TabletHalb, d.X + TabletHalb, d.Y + TabletMitte - TabletHalbHoch - TabletWippen, d.Y + TabletMitte + TabletHalbHoch + TabletWippen);

    /// <summary>Alles Feste, das man sieht: Boeden, Kisten, Sperren, Plattformen mit Duesen, Fahrbahnen auf ihrem ganzen Weg, Pressen und Decken.</summary>
    public static IEnumerable<(string Was, float L, float R, float U, float O)> Feste(Level l)
    {
        foreach (var b in l.Boeden)
        {
            yield return ("Boden", b.Von, b.Bis, -100, b.Y);
        }
        foreach (var k in l.Kisten)
        {
            yield return ("Kiste", k.X, k.X + k.Breit, k.Y, k.Y + k.Hoch);
        }
        foreach (var s in l.Sperren)
        {
            yield return ("Sperre " + s.Art, s.Von, s.Bis, s.Unten, s.Oben);
        }
        foreach (var p in l.Platten)
        {
            yield return ("Plattform", p.X - (p.Breite / 2), p.X + (p.Breite / 2), p.Y - PlatteUnten, p.Y);
        }
        foreach (var b in l.Bits)
        {
            yield return ("Block", b.X - (b.Breite / 2), b.X + (b.Breite / 2), b.Y - BitDick, b.Y);
        }
        foreach (var b in l.Bahnen)
        {
            var unten = b.Art == "container" ? ContainerUnten : b.Art == "rohr" ? RohrUnten : b.Art == "paket" ? PaketUnten : PlatteUnten;
            yield return ("Fahrbahn", Math.Min(b.X, b.X + b.Dx) - (b.Breite / 2), Math.Max(b.X, b.X + b.Dx) + (b.Breite / 2), Math.Min(b.Y, b.Y + b.Dy) - unten, Math.Max(b.Y, b.Y + b.Dy));
        }
        foreach (var p in l.Pressen)
        {
            yield return ("Presse", p.Von, p.Bis, p.Y, p.Y + p.Hoch + 3);
        }
        foreach (var o in l.Orte.Where(o => o.Decke > 0))
        {
            yield return ("Decke", o.Von, o.Bis, o.Boden + o.Decke, 1000);
        }
    }

    /// <summary>
    /// Weisung ARK-35 (Nico: eine kleine Spinne lief in eine Kiste und steckte darin fest): so weit kommt ein gehender Gegner mit seiner Mitte. Von seiner
    /// Strecke im Level faellt alles weg, wo sein Umriss (halbe Breite, Unterkante, Oberkante) in etwas Festem stecken wuerde. Bleiben mehrere Stuecke, gilt
    /// das um seine Mitte, sonst das laengste. Dieselbe Regel gilt im Spiel und im Test.
    /// </summary>
    public static (float Links, float Rechts) Strecke(Level l, GegnerAngabe a, float halb, float unten, float oben)
    {
        var stuecke = new List<(float L, float R)> { (a.Von, a.Bis) };
        foreach (var f in Feste(l).Where(f => unten < f.O - 0.01f && oben > f.U + 0.01f))
        {
            var (zuL, zuR) = (f.L - halb, f.R + halb);
            stuecke = [.. stuecke.SelectMany(s => zuR <= s.L || zuL >= s.R ? [s] : new[] { (s.L, Math.Min(s.R, zuL)), (Math.Max(s.L, zuR), s.R) }.Where(t => t.Item2 - t.Item1 > 0.01f))];
        }
        if (stuecke.Count == 0)
        {
            throw new InvalidOperationException($"Gegner {a.Art} {a.Von}..{a.Bis} hat keinen freien Platz");
        }
        var mitte = (a.Von + a.Bis) / 2;
        return stuecke.FirstOrDefault(s => mitte >= s.L && mitte <= s.R, stuecke.MaxBy(s => s.R - s.L));
    }

    /// <summary>Was ein Rechteck schneidet (Beruehren an der Kante zaehlt nicht: das Hologramm steht auf dem Boden).</summary>
    public static IEnumerable<string> SteckteIn(Level l, (float L, float R, float U, float O) r) =>
        Feste(l).Where(f => r.L < f.R - 0.01f && r.R > f.L + 0.01f && r.U < f.O - 0.01f && r.O > f.U + 0.01f).Select(f => $"{f.Was} {f.L:0.##}..{f.R:0.##} / {f.U:0.##}..{f.O:0.##}");
}
