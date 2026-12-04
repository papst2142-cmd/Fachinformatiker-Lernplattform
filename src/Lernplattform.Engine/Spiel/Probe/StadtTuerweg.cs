using System.Numerics;
using Lernplattform.Core.Daten;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Sammelliste 280 (A 0.59.1, Weisung P12-164, Nico: „Warum hat der Gehweg keine Kurven wie alle anderen Straßen, Flüsse,
/// Schienen?“): der Weg von einer Tuer zur Strasse (Zugang <c>zugaenge_neu</c> bzw. Zierweg) mit dem Feld <c>radien</c> (je Punkt
/// ein Radius, wie bei Fluss, Bahn und Fussweg) wird als EIN Band mit Gehrung und runden Ecken gezeichnet (<see cref="Streifen"/>,
/// wie die Fusswege), statt Stueck fuer Stueck als Rechtecke, die sich an jedem Knick ueberlagern. Ohne Feld (Fassung 0, Wege
/// aelterer Projekte) bleibt alles wie bisher: Wahl E1 „neues Merkmal“, damit Fassung 0, Fingerabdruecke, Laufraster und Tueren
/// bitgleich bleiben (das Laufraster nutzt weiter die Eckpunkte des Wegs). Nur Darstellung.
/// </summary>
public static class StadtTuerweg
{
    /// <summary>Wunschradius einer Ecke (das Werkzeug schreibt ihn; das Spiel nimmt an jeder Ecke, was Platz hat).</summary>
    public const float Radius = 0.5f;

    /// <summary>Gegenprobe: Wege mit <c>radien</c> wie bis A 0.59.0 Stueck fuer Stueck als Rechtecke (nur Tests, je Ablauf).</summary>
    public static bool AltFuerTests { get => Alt.Value; set => Alt.Value = value; }
    private static readonly AsyncLocal<bool> Alt = new();

    /// <summary>Gegenprobe A 1.51.0 (Weisung P12-627): kurzer Versatz wie bis A 1.50.0 mit zwei Boegen (nur Tests, je Ablauf).</summary>
    public static bool VersatzAltFuerTests { get => VersatzAlt.Value; set => VersatzAlt.Value = value; }
    private static readonly AsyncLocal<bool> VersatzAlt = new();

    /// <summary>
    /// Welle A 1.51.0 (Weisung P12-627, Nico Bild 2 und 3, Moebelhaus): ein Versatz (zwei Ecken in entgegengesetzter Richtung) mit
    /// einem Zwischenstueck hoechstens so lang wie die Wegbreite wird ein schraeges Stueck: die Ecke am laengeren Nachbarstueck rueckt
    /// um die Laenge des Versatzes weiter (rechter Winkel: 45 Grad), das kurze Stueck an der Tuer bleibt gerade; ohne Platz dafuer
    /// wird der Versatz zu EINER Ecke in seiner Mitte. Vorher bekam jede der
    /// beiden Ecken einen Bogen mit dem Radius der halben Breite: die Innenkante fiel auf einen Punkt, die Aussenkanten der zwei
    /// Boegen lagen als runde Ausbuchtung uebereinander und flackerten (gleiche Hoehe). Gilt fuer die gezeichnete Linie, nie fuer
    /// Laufraster und Stadt-Daten.
    /// </summary>
    public static (List<Vector2> Punkte, List<float> Radien) VersatzGlaetten(IReadOnlyList<Vector2> punkte, IReadOnlyList<float> radien, float breite)
    {
        var p = new List<Vector2>();
        var r = new List<float>();
        for (var i = 0; i < punkte.Count; i++)
        {
            if (p.Count == 0 || Vector2.DistanceSquared(p[^1], punkte[i]) > 1e-10f)
            {
                p.Add(punkte[i]);
                r.Add(i < radien.Count ? radien[i] : Radius);
            }
        }
        if (VersatzAlt.Value)
        {
            return (p, r);
        }
        // ein Durchgang: ein bearbeiteter Versatz wird nicht noch einmal angefasst
        for (var i = 1; i + 2 < p.Count; i++)
        {
            var (a, b, c, d) = (p[i - 1], p[i], p[i + 1], p[i + 2]);
            if (Vector2.Distance(b, c) > breite + 1e-4f)
            {
                continue;
            }
            var k1 = Kreuz(b - a, c - b);
            var k2 = Kreuz(c - b, d - c);
            if (MathF.Abs(k1) < 1e-8f || MathF.Abs(k2) < 1e-8f || MathF.Sign(k1) == MathF.Sign(k2))
            {
                continue;
            }
            // die Ecke am laengeren Nachbarstueck um die Laenge des Versatzes weiterruecken: der Versatz wird ein schraeges
            // Stueck (bei rechten Winkeln 45 Grad), das kurze Stueck (meist das an der Tuer) bleibt gerade
            var versatz = Vector2.Distance(b, c);
            if (Vector2.Distance(c, d) >= Vector2.Distance(a, b) && Vector2.Distance(c, d) > 2 * versatz)
            {
                p[i + 1] = c + (Vector2.Normalize(d - c) * versatz);
            }
            else if (Vector2.Distance(a, b) > 2 * versatz)
            {
                p[i] = b - (Vector2.Normalize(b - a) * versatz);
            }
            else
            {
                // kein Platz: eine Ecke in der Mitte des Versatzes
                p[i] = (b + c) / 2;
                r[i] = MathF.Max(r[i], r[i + 1]);
                p.RemoveAt(i + 1);
                r.RemoveAt(i + 1);
            }
            i++;
        }
        return (p, r);
    }

    /// <summary>Gegenprobe P12-645 Punkt 2: erste Ecke dicht vor der Tuer mit Bogen wie bisher (nur Tests, je Ablauf).</summary>
    public static bool AbzweigAltFuerTests { get => AbzweigAlt.Value; set => AbzweigAlt.Value = value; }
    private static readonly AsyncLocal<bool> AbzweigAlt = new();

    /// <summary>So lang ist das gerade Stueck vor der Tuer mindestens (gleich <c>StadtSzene.WegVorTuer</c>).</summary>
    public const float AbzweigBis = 0.5f;

    private static float Kreuz(Vector2 a, Vector2 b) => (a.X * b.Y) - (a.Y * b.X);

    /// <summary>
    /// Der gezeichnete Linienzug des Wegs (runde Ecken, Enden um die halbe Breite verlaengert wie bisher), oder null ohne
    /// gueltiges Feld <c>radien</c> (dann zeichnet das Spiel wie bisher). Eine Ecke, an der der Bogen nicht mindestens die halbe
    /// Breite als Radius bekommt (kurzes Nachbarstueck), bleibt eine Gehrung ohne Bogen: sonst kreuzte sich die Innenkante.
    /// </summary>
    public static List<Vector2>? Gezeichnet(object? zugang, float breite)
    {
        if (Alt.Value || zugang is not PyObjekt z || Get(z, "radien") is not List<object?> r || Get(z, "weg") is not List<object?> w
            || r.Count != w.Count || w.Count < 2 || r.Any(x => x is not (long or double)) || w.Any(q => q is not List<object?> { Count: 2 } xy || xy[0] is not (long or double) || xy[1] is not (long or double)))
        {
            return null;
        }
        var (p, radien) = VersatzGlaetten(
            [.. w.Select(q => (List<object?>)q!).Select(q => new Vector2((float)Py.F(q[0]), (float)Py.F(q[1])))],
            [.. r.Select(x => (float)Py.F(x))], breite);
        // erst nach Abzug doppelter Punkte zaehlen (wie Kurve.Glatt)
        var boegen = Kurve.Boegen(p, radien, Radius);
        var halb = breite / 2;
        for (var i = 1; i + 1 < p.Count; i++)
        {
            if (boegen.FirstOrDefault(b => Vector2.DistanceSquared(b.Ecke, p[i]) < 1e-10f) is { } bogen && bogen.Radius < halb - 1e-4f)
            {
                radien[i] = 0;
            }
        }
        // Weisung P12-645 Punkt 2 (Nico „Nein, gerades Stueck“, Talheim, Betriebswerkstatt, Birkenhain): biegt der Weg so dicht vor der
        // Tuer stark ab (erstes Stueck kuerzer als 0,5 plus halbe Breite, Knick ab 60 Grad), dass sein Bogen vor 0,5 begaenne, ist die
        // erste Ecke ohne Bogen: das gerade Stueck geht senkrecht hinaus bis auf den weiteren Weg (Abzweig, ein Band ohne Ueberlagerung)
        if (!AbzweigAlt.Value && !Tuerfeld.IstAlt && p.Count >= 3 && Vector2.Distance(p[0], p[1]) < AbzweigBis + halb
            && Vector2.Dot(Vector2.Normalize(p[1] - p[0]), Vector2.Normalize(p[2] - p[1])) <= 0.5f)
        {
            radien[1] = 0;
        }
        var glatt = Kurve.Glatt(p, radien, Radius);
        if (glatt.Count < 2)
        {
            return null;
        }
        // Enden wie bisher um die halbe Breite verlaengert (in das Haus und in die Strasse hinein)
        var a = Vector2.Normalize(glatt[1] - glatt[0]);
        var e = Vector2.Normalize(glatt[^1] - glatt[^2]);
        glatt[0] -= a * halb;
        glatt[^1] += e * halb;
        return glatt;
    }
}
