using System.Numerics;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>
/// Weisung ARK-81 L1 (Nicos Test TP6: eine Kiste stand mitten im Gang, der Weg zum Boss war zu): Laufweg-Pruefer mit genau der Spielflaeche,
/// gegen die der Held im Spiel laeuft (<see cref="WachtRaum.Frei"/> mit seinem Radius, also Mauern, Podestkanten, Saeulen und jedes Ding mit
/// Radius wie Truhe und Wachfeuer). Die Zellen-Pruefung des Generators (<see cref="WachtPlan.Erreichbar"/>) kannte nur Saeulen und feste Dinge,
/// eine Truhe sperrte dort nichts: das war die Ursache.
/// <para>
/// Gefuellt wird ein Raster von <see cref="Feld"/> Metern ab der Eingangstuer, nur ueber freie Punkte. Ein Ziel gilt als erreicht, wenn ein
/// erreichter Punkt so nah daran liegt, wie das Spiel es verlangt (Tuer 0,8 m, Truhe und Schnipsel 1,25 m plus ihr Radius, Wachfeuer 2,2 m).
/// </para>
/// </summary>
public sealed class WachtLaufweg
{
    /// <summary>Rasterweite in Metern (kleiner als der Radius des Helden, so schluepft der Pruefer durch keine Luecke, die der Held nicht schafft).</summary>
    public const float Feld = 0.2f;

    /// <summary>Radius des Helden wie in <c>daten/wacht_zahlen.json</c> (der Generator kennt die Zahlen nicht; ein Test haelt beide gleich).</summary>
    public const float HeldRadius = 0.36f;

    /// <summary>
    /// So viel breiter als der Held muss jeder Weg auf jeder Seite sein (Meter). Fund des Durchspielers: zwischen Saeule und Podest blieb ein Spalt von
    /// 2 cm, rechnerisch frei, aber dort bleibt man mit Maus wie Stick haengen.
    /// </summary>
    public const float Luft = 0.1f;

    private readonly WachtRaum _raum;
    private readonly float _radius;
    private readonly HashSet<(int X, int Y)> _erreicht = [];

    public WachtLaufweg(WachtRaum raum, float radius, Vector2 start, bool vomPodestSpringen = false)
    {
        (_raum, _radius) = (raum, radius);
        var a = Zelle(raum.FreierPlatz(start, radius));
        _erreicht.Add(a);
        var q = new Queue<(int X, int Y)>([a]);
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var n = (c.X + dx, c.Y + dy);
                if (_erreicht.Contains(n) || !raum.Frei(Mitte(n), radius)) { continue; }
                _erreicht.Add(n);
                q.Enqueue(n);
            }
        }
        if (!vomPodestSpringen) { return; }
        // Landestellen eines Sprungs von der Podestkante (L2): jede ist ein neuer Anfang, von dem aus nur zu Fuss weitergegangen wird
        foreach (var l in Landungen(raum, radius).Where(l => Erreicht(l.Von, 0.01f)).Select(l => Zelle(l.Nach)).Where(z => _erreicht.Add(z)).ToList())
        {
            q.Enqueue(l);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var n = (c.X + dx, c.Y + dy);
                    if (_erreicht.Contains(n) || !raum.Frei(Mitte(n), radius)) { continue; }
                    _erreicht.Add(n);
                    q.Enqueue(n);
                }
            }
        }
    }

    public int Zahl => _erreicht.Count;

    private static (int X, int Y) Zelle(Vector2 p) => ((int)MathF.Floor(p.X / Feld), (int)MathF.Floor(p.Y / Feld));

    private static Vector2 Mitte((int X, int Y) z) => new((z.X + 0.5f) * Feld, (z.Y + 0.5f) * Feld);

    /// <summary>Liegt ein erreichter Punkt hoechstens <paramref name="nah"/> Meter von <paramref name="ziel"/>?</summary>
    /// <param name="gleicheHoehe">nur von derselben Ebene aus (Truhe auf dem Podest)</param>
    public bool Erreicht(Vector2 ziel, float nah, bool gleicheHoehe = false)
    {
        var r = (int)MathF.Ceiling(nah / Feld) + 1;
        var m = Zelle(ziel);
        for (var x = m.X - r; x <= m.X + r; x++)
        {
            for (var y = m.Y - r; y <= m.Y + r; y++)
            {
                if (_erreicht.Contains((x, y)) && Vector2.Distance(Mitte((x, y)), ziel) <= Math.Max(nah, Feld * 0.75f) && (!gleicheHoehe || _raum.GleicheHoehe(Mitte((x, y)), ziel))) { return true; }
            }
        }
        return false;
    }

    /// <summary>
    /// Was in einem Raum erreichbar sein muss und wie nah (Weisung ARK-81 L1): jede Tuer, die Treppe hinab, das Wachfeuer, jede Truhe, jeder
    /// Schnipsel, jeder Gegner und der Platz des Bosses. Leer = alles erreichbar; sonst je fehlendem Ziel eine Zeile.
    /// </summary>
    public static IReadOnlyList<string> Fehlt(WachtPlan p, float radius, bool vomPodestSpringen = false)
    {
        var fehlt = new List<string>();
        for (var rein = 0; rein < p.Tueren.Count; rein++)
        {
            var raum = WachtRaum.AusPlan(p, rein);
            var weg = new WachtLaufweg(raum, radius, WachtRaum.Punkt(raum.Start), vomPodestSpringen);
            for (var t = 0; t < p.Tueren.Count; t++)
            {
                if (!weg.Erreicht(raum.TuerOrt(t), WachtWelt.TuerNah)) { fehlt.Add($"Tuer {t} von Tuer {rein}"); }
            }
            foreach (var d in raum.Dinge.Where(d => d.Teil is "truhe" or "schnipsel" or "wachfeuer"))
            {
                var nah = d.Teil == "wachfeuer" ? WachtWelt.FeuerNah : WachtWelt.DingNah + d.Radius;
                if (!weg.Erreicht(WachtRaum.Punkt(d.Ort), nah, true)) { fehlt.Add($"{d.Teil} bei {d.Ort[0]:0.0}/{d.Ort[1]:0.0} von Tuer {rein}"); }
            }
            if (raum.Abgang is { } a && !weg.Erreicht(WachtRaum.Punkt(a), WachtWelt.TuerNah)) { fehlt.Add($"Treppe hinab von Tuer {rein}"); }
            if (raum.Boss is { } b && !weg.Erreicht(WachtRaum.Punkt(b), 1.6f)) { fehlt.Add($"Boss von Tuer {rein}"); }
            // jeder Gegner: einer in einer Tasche zwischen Saeule und Mauer waere nie zu erreichen und der Raum nie geraeumt (Fund des Durchspielers)
            foreach (var g in raum.Gruppen.SelectMany(x => x).Where(g => !weg.Erreicht(WachtRaum.Punkt(g), 0.6f))) { fehlt.Add($"Gegner bei {g[0]:0.0}/{g[1]:0.0} von Tuer {rein}"); }
            // nur von einer Tuer aus messen reicht nicht: alle Tueren sind Eingaenge (man kommt aus jedem Nachbarraum)
        }
        return fehlt;
    }

    /// <summary>
    /// Weisung ARK-81 L2: wohin man von der Podestkante herunterspringt. Je Kantenzelle des Podests (oben, Nachbar unten ist Boden ohne Grube)
    /// ein Absprung in der Mitte der oberen Zelle und die Landung eine Zelle weiter, frei geschoben, wenn die Rolle dorthin frei ist.
    /// </summary>
    public static IEnumerable<(Vector2 Von, Vector2 Nach)> Landungen(WachtRaum raum, float radius)
    {
        if (raum.Plan is not { } p) { yield break; }
        foreach (var (i, j) in p.Hoch.Where(h => !p.Treppe.Contains(h)).OrderBy(h => h))
        {
            foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var (a, b) = (i + di, j + dj);
                if (!p.Innen(a, b) || p.Hoch.Contains((a, b)) || p.Gesperrt(a, b)) { continue; }
                var nach = raum.FreierPlatz(WachtRaum.Mitte(a, b), radius);
                var von = raum.FreierPlatz(WachtRaum.Mitte(i, j), radius);
                // nur wo die Rolle frei hinunter kommt (ohne die Kanten, aber mit Saeulen, Truhen und Mauern)
                if (raum.Hoehe(nach) > 0 || raum.Hoehe(von) < WachtRaum.Podest || raum.OhneKanten is not { } frei || !frei.FreieLinie(von, nach, radius)) { continue; }
                yield return (von, nach);
            }
        }
    }

    /// <summary>
    /// ARK-81 L2 (Pruefung "von jeder erreichbaren Stelle fuehrt ein Weg zurueck"): Landungen, die man von oben erreicht, aber zu Fuss nicht wieder
    /// verlaesst (eine Tasche zwischen Saeulen und Mauer). Leer = jeder Sprung endet dort, wo man auch hinlaeuft.
    /// </summary>
    public static IReadOnlyList<Vector2> OhneRueckweg(WachtRaum raum, float radius)
    {
        var zuFuss = new WachtLaufweg(raum, radius, Punkt(raum.Start));
        return [.. Landungen(raum, radius).Where(l => zuFuss.Erreicht(l.Von, Feld) && !zuFuss.Erreicht(l.Nach, Feld)).Select(l => l.Nach)];
    }

    private static Vector2 Punkt(float[] p) => WachtRaum.Punkt(p);
}
