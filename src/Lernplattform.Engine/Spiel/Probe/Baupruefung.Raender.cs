using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>Teil der <see cref="Baupruefung"/> (A 1.52.0): Raender, T-Stoesse, Durchblick, Deckungen, offene Stufen.</summary>
public static partial class Baupruefung
{
    /// <summary>Fehlerart r (P12-680, Entwurf 4): ein umlaufender Rand oder Saum des Modells (Flaechen ohne Textur und ohne Marke, gleiche Modellfarbe bis
    /// UrGleich, gemeinsame Kante, Knick hoechstens 60 Grad) zeigt zwei verschiedene Farben, weil eine Regel nur einen Teil davon umgefaerbt hat
    /// (Fund: runde Tafel der Bitweiche, Ober- und Unterkante hell, Seitenkanten blaugrau).</summary>
    private static void RandZweifarbig(string haus, Netz netz, List<BauFund> funde)
    {
        var teile = Teile(netz);
        var e = netz.Ecken;
        var ix = netz.Indizes;
        Vector3 P(int d, int j) { var o = (int)ix[(d * 3) + j] * Netz.Zahlen; return new(e[o], e[o + 1], e[o + 2]); }
        ((long, long, long), (long, long, long)) K(int d, int j) { var (u, v) = (R(P(d, j)), R(P(d, (j + 1) % 3))); return u.CompareTo(v) < 0 ? (u, v) : (v, u); }
        var jeKante = new Dictionary<((long, long, long), (long, long, long)), List<Teil>>();
        foreach (var t in teile.Where(t => t.Schicht < 0 && !t.Schnee))
        {
            for (var j = 0; j < 3; j++)
            {
                Netz.KanteDazu(jeKante, K(t.D, j), t);
            }
        }
        var gemeldet = new HashSet<(int, int)>();
        foreach (var l in jeKante.Values)
        {
            for (var a = 0; a < l.Count; a++)
            {
                for (var b = a + 1; b < l.Count; b++)
                {
                    var (x, y) = (l[a], l[b]);
                    if (x.Gruppe == y.Gruppe || Vector3.Dot(x.N, y.N) < 0.5f || Vector3.Dot(x.N, y.N) > 0.999f
                        || Vector3.Distance(Texturen.Lesen(x.Ur).Farbe, Texturen.Lesen(y.Ur).Farbe) > UrGleich
                        || Vector3.Distance(x.Farbe, y.Farbe) <= AussehenAnders
                        || !gemeldet.Add((Math.Min(x.Gruppe, y.Gruppe), Math.Max(x.Gruppe, y.Gruppe))))
                    {
                        continue;
                    }
                    funde.Add(new BauFund('r', haus, $"Rand zweifarbig: Nachbarflächen gleicher Modellfarbe {Fa(Texturen.Lesen(x.Ur).Farbe)} zeigen {Fa(x.Farbe)} und {Fa(y.Farbe)} (Knick {MathF.Acos(Math.Clamp(Vector3.Dot(x.N, y.N), -1f, 1f)) * 180f / MathF.PI:0} Grad).",
                        "Fehler der Fassadenregel: ein Rand oder Saum des Modells hat eine Farbe.", (x.Mitte + y.Mitte) / 2, false));
                }
            }
        }
    }

    /// <summary>j (P12-682, N1/N3): ein Dachrand ist schmaler als das (doppelte Flaeche durch Umfang der Oberseite).</summary>
    public const float RandBreite = 0.25f;

    /// <summary>j: so hoch liegt ein Dachrand hoechstens ueber dem Dachbelag.</summary>
    public const float RandHoehe = 0.5f;

    /// <summary>
    /// Dachraender (P12-682 N1/N3, Frage 2 Variante b): eine waagrechte Flaeche des Modells, schmaler als <see cref="RandBreite"/>
    /// (Attika, umlaufender Rand), ueber einer Dachflaeche mit Dachbelag, mit ihren Innenseiten (senkrecht, unter der Oberseite,
    /// gemeinsame Kante, zur Mitte des Rands gewandt). Variante b: Oberseite und Innenseiten behalten ringsum die Farbe des Rands.
    /// </summary>
    /// <summary>
    /// A 1.52.0 (Hausbau schneller, gleiches Ergebnis): was mehrere Regeln aus derselben Teile-Liste rechnen (Kanten, Dachraender,
    /// Sockelstufen), einmal je Liste. Eine Liste aus <see cref="Teile"/> ist ein fester Stand des Netzes: die Regeln rechnen alle
    /// Funde, bevor sie das Netz aendern, und jede Regel holt sich danach neue Teile. Der alte Weg (<see cref="SucheAltFuerTests"/>)
    /// rechnet alles bei jedem Aufruf neu.
    /// </summary>
    private sealed class TeileVorrat
    {
        public Dictionary<((long, long, long), (long, long, long)), List<Teil>>? JeKante;
        public List<(List<Teil> Rand, List<Teil> Seiten)>? Raender;
        public readonly Dictionary<(bool, bool), List<(List<Teil> Flaeche, Teil Vorn)>> Stufen = [];
        public List<(int Key, List<Teil> Teile)>? Gruppen;
        public Dictionary<int, float>? GruppenFlaeche;
    }

    /// <summary>
    /// Die Teile je Flaeche (Gruppe) in der Reihenfolge von GroupBy (erstes Auftreten, Teile in Listenreihenfolge); mit Vorrat einmal
    /// je Liste. Die inneren Listen nie aendern (Aufrufer kopieren sie, wo sie sie weitergeben).
    /// </summary>
    private static List<(int Key, List<Teil> Teile)> Gruppen(List<Teil> teile)
    {
        var vorrat = VorratFuer(teile);
        return vorrat?.Gruppen ?? (vorrat is null ? Rechnen() : vorrat.Gruppen = Rechnen());
        // B-07 (B2): ein Durchgang ohne GroupBy (Gruppen in der Reihenfolge des ersten Auftretens, Teile in Listenreihenfolge, wie GroupBy)
        List<(int, List<Teil>)> Rechnen()
        {
            var aus = new List<(int, List<Teil>)>();
            var nr = new Dictionary<int, int>();
            foreach (var t in teile)
            {
                ref var gi = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(nr, t.Gruppe, out var da);
                if (!da)
                {
                    gi = aus.Count;
                    aus.Add((t.Gruppe, []));
                }
                aus[gi].Item2.Add(t);
            }
            return aus;
        }
    }

    /// <summary>Flaeche je Gruppe (Summe in Listenreihenfolge wie GroupBy/Sum); mit Vorrat einmal je Liste.</summary>
    private static Dictionary<int, float> GruppenFlaecheJe(List<Teil> teile)
    {
        var vorrat = VorratFuer(teile);
        return vorrat?.GruppenFlaeche ?? (vorrat is null ? Rechnen() : vorrat.GruppenFlaeche = Rechnen());
        Dictionary<int, float> Rechnen() => Gruppen(teile).ToDictionary(g => g.Key, g => g.Teile.Sum(t => t.Flaeche));
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<List<Teil>, TeileVorrat> TeileVorraete = [];

    private static TeileVorrat? VorratFuer(List<Teil> teile) => SucheAltFuerTests ? null : TeileVorraete.GetOrCreateValue(teile);

    /// <summary>Teile je Kante (Enden gerundet wie <see cref="R"/>), in der Reihenfolge der Liste; mit Vorrat einmal je Liste.</summary>
    private static Dictionary<((long, long, long), (long, long, long)), List<Teil>> KantenTeile(Netz netz, List<Teil> teile)
    {
        var vorrat = VorratFuer(teile);
        if (vorrat?.JeKante is { } fertig)
        {
            return fertig;
        }
        var e = netz.Ecken;
        var ix = netz.Indizes;
        Vector3 P(int d, int j) { var o = (int)ix[(d * 3) + j] * Netz.Zahlen; return new(e[o], e[o + 1], e[o + 2]); }
        var jeKante = new Dictionary<((long, long, long), (long, long, long)), List<Teil>>((teile.Count * 3 / 2) + 1);
        foreach (var t in teile)
        {
            // Jede Ecke einmal runden (vorher je Kante beide Enden, und das zweimal); Kanten in der Reihenfolge j = 0, 1, 2 wie K(d, j).
            var (p0, p1, p2) = (R(P(t.D, 0)), R(P(t.D, 1)), R(P(t.D, 2)));
            Netz.KanteDazu(jeKante, p0.CompareTo(p1) < 0 ? (p0, p1) : (p1, p0), t);
            Netz.KanteDazu(jeKante, p1.CompareTo(p2) < 0 ? (p1, p2) : (p2, p1), t);
            Netz.KanteDazu(jeKante, p2.CompareTo(p0) < 0 ? (p2, p0) : (p0, p2), t);
        }
        if (vorrat is not null)
        {
            vorrat.JeKante = jeKante;
        }
        return jeKante;
    }

    public static List<(List<Teil> Rand, List<Teil> Seiten)> Raender(Netz netz, List<Teil> teile)
    {
        var vorrat = VorratFuer(teile);
        if (vorrat?.Raender is { } fertig)
        {
            return [.. fertig];
        }
        var ergebnis = RaenderRechnen(netz, teile);
        if (vorrat is not null)
        {
            vorrat.Raender = [.. ergebnis];
        }
        return ergebnis;
    }

    private static List<(List<Teil> Rand, List<Teil> Seiten)> RaenderRechnen(Netz netz, List<Teil> teile)
    {
        var liste = new List<(List<Teil>, List<Teil>)>();
        // nur flache Daecher mit Bitumen (Variante b); Ziegeldaecher und ihre Aufbauten bleiben, wie sie sind
        var dachOben = teile.Where(t => t.N.Y > 0.95f && t.Schicht == Texturen.Bitumen).ToList();
        if (dachOben.Count == 0)
        {
            return liste;
        }
        var e = netz.Ecken;
        var ix = netz.Indizes;
        Vector3 P(int d, int j) { var o = (int)ix[(d * 3) + j] * Netz.Zahlen; return new(e[o], e[o + 1], e[o + 2]); }
        ((long, long, long), (long, long, long)) K(int d, int j) { var (u, v) = (R(P(d, j)), R(P(d, (j + 1) % 3))); return u.CompareTo(v) < 0 ? (u, v) : (v, u); }
        // A 1.52.0 (Hausbau schneller): Kanten erst bauen, wenn ein Rand sie braucht (die meisten Haeuser haben keinen)
        Dictionary<((long, long, long), (long, long, long)), List<Teil>>? jeKanteFertig = null;
        Dictionary<((long, long, long), (long, long, long)), List<Teil>> JeKante() => jeKanteFertig ??= KantenTeile(netz, teile);
        var gruppen = Gruppen(teile).ToDictionary(g => g.Key, g => new List<Teil>(g.Teile));
        var platten = PlattenOben.TryGetValue(netz, out var po) ? po : null;
        foreach (var (gnr, rand) in gruppen)
        {
            if (platten is not null && rand.Any(t => platten.Contains(t.D)))
            {
                continue;
            }
            var flaeche = rand.Sum(t => t.Flaeche);
            if (flaeche < 0.01f || !rand.All(t => t.N.Y > 0.7f))
            {
                continue;
            }
            // Umfang = Kanten, die nur ein Dreieck der Flaeche hat
            var zahl = new Dictionary<((long, long, long), (long, long, long)), (int N, float L)>();
            var einmal = new HashSet<((long, long, long), (long, long, long), (long, long, long))>();
            var flaecheEinmal = 0f;
            foreach (var t in rand)
            {
                // doppelt gezeichnete Dreiecke (gleiche Lage) zaehlen einmal
                if (!einmal.Add((R(P(t.D, 0)), R(P(t.D, 1)), R(P(t.D, 2)))))
                {
                    continue;
                }
                flaecheEinmal += t.Flaeche;
                for (var j = 0; j < 3; j++)
                {
                    var (n, l) = zahl.GetValueOrDefault(K(t.D, j));
                    zahl[K(t.D, j)] = (n + 1, Vector3.Distance(P(t.D, j), P(t.D, (j + 1) % 3)));
                }
            }
            var umfang = zahl.Values.Where(x => x.N == 1).Sum(x => x.L);
            if (umfang <= 0f || 2f * flaecheEinmal / umfang >= RandBreite)
            {
                continue;
            }
            var y = rand.Sum(t => t.Mitte.Y * t.Flaeche) / flaeche;
            var (x0, x1, z0, z1) = Kasten(rand);
            // Dachbelag knapp darunter (Randhoehe bis RandHoehe), dessen Grundriss den Rand beruehrt
            if (!dachOben.Any(d => d.Gruppe != gnr && y - d.Mitte.Y is > 0.01f and < RandHoehe && Kasten([d]) is var k
                && k.X0 <= x1 + 0.01f && k.X1 >= x0 - 0.01f && k.Z0 <= z1 + 0.01f && k.Z1 >= z0 - 0.01f))
            {
                continue;
            }
            (float X0, float X1, float Z0, float Z1) Kasten(List<Teil> l)
            {
                var ps = l.SelectMany(t => new[] { P(t.D, 0), P(t.D, 1), P(t.D, 2) }).ToList();
                return (ps.Min(p => p.X), ps.Max(p => p.X), ps.Min(p => p.Z), ps.Max(p => p.Z));
            }
            var mitte = rand.Aggregate(Vector3.Zero, (a, t) => a + (t.Mitte * t.Flaeche)) / flaeche;
            var jeKante = JeKante();
            var seitenGruppen = rand.SelectMany(t => Enumerable.Range(0, 3).SelectMany(j => jeKante[K(t.D, j)]))
                .Where(s => MathF.Abs(s.N.Y) < 0.3f && s.Mitte.Y < y && Vector3.Dot(s.N with { Y = 0 }, (mitte - s.Mitte) with { Y = 0 }) > 0f)
                .Select(s => s.Gruppe).ToHashSet();
            // eine Flaeche, die ueber den Rand hinausreicht, ist eine Wand (z. B. Moebelhaus: Mauer ueber dem Vordach), keine Innenseite
            var seiten = seitenGruppen.Where(g => gruppen[g].All(s => MathF.Abs(s.N.Y) < 0.3f && Enumerable.Range(0, 3).All(j => P(s.D, j).Y <= y + 0.01f)))
                .SelectMany(g => gruppen[g]).ToList();
            liste.Add((rand, seiten));
        }
        return liste;
    }

    /// <summary>j (P12-682 N1/N3): ein Teil eines Dachrands (Oberseite oder Innenseite, <see cref="Raender"/>) traegt eine Textur
    /// (Dachbelag oder Wand), waehrend der Rand in Variante b ringsum seine eigene Farbe behaelt.</summary>
    private static void RandMitBelag(string haus, Netz netz, List<BauFund> funde)
    {
        foreach (var (rand, seiten) in Raender(netz, Teile(netz)))
        {
            if (rand.Concat(seiten).FirstOrDefault(t => t.Schicht >= 0) is { } t)
            {
                funde.Add(new BauFund('j', haus, $"Dachrand ({rand.Sum(x => x.Flaeche):0.00} m², {seiten.Count} Innenseiten) teilweise mit Textur {Name(t.Schicht)} ({(t.N.Y > 0.7f ? "Oberseite" : "Innenseite")}).",
                    "Fehler der Dachregel (Variante b): Ränder und ihre Innenseiten behalten ringsum ihre eigene Farbe.", t.Mitte, false));
            }
        }
    }

    private static bool IstDach(int schicht) => schicht >= 0 && schicht < Texturen.Gepackt.Count && Texturen.Gepackt[schicht].Art == "dach";

    /// <summary>t (P12-682 N2): so nah (Abstand zur Kante, Abstand zur Ebene) liegt eine Ecke auf einer fremden Kante.</summary>
    public const float StossNah = 2e-4f;

    /// <summary>
    /// T-Stoesse (P12-682 N2, Fehlerart t „Durchblick“): eine Ecke eines Dreiecks liegt mitten auf der Kante eines anderen Dreiecks
    /// derselben Ebene (Vieleck-Zerlegung des Modells, z. B. Tuer mit Griff-Aussparung). Die Grafikkarte rastert die lange Kante und die
    /// zwei kurzen Kanten nicht Bildpunkt fuer Bildpunkt gleich; durch die Ritze scheint, was hinter dem Haus liegt (Rasen neben der
    /// Gewerbehof-Hintertuer). Ergebnis je Dreieck und Kante (0 bis 2) die Ecken (Index) auf ihr, nach Lage entlang der Kante.
    /// Dreiecke in <paramref name="ohne"/> (Baeume, Deko) zaehlen nicht, leuchtende Scheiben (Nachtmarke) auch nicht: geteilt
    /// entstuenden schmale leuchtende Splitter (<see cref="Nachtlicht.GlasMindestens"/>, Zuhause-Tuer).
    /// </summary>
    /// <param name="geaendert">A 1.52.0 (P12-684): nur in der Runde nach <see cref="Netz.StoesseSchliessen"/>: die dort geaenderten und
    /// angehaengten Dreiecke. Alle anderen Kanten hatten in jener Runde keinen Stoss; sie werden nur gegen die Ecken der geaenderten Dreiecke
    /// geprueft (gleiches Ergebnis). Der alte Weg (<see cref="SucheAltFuerTests"/>) prueft immer alles.</param>
    public static List<(int D, int K, List<int> Ecken)> TStoesse(Netz netz, IReadOnlyList<(int Von, int Bis)>? ohne = null, int bis = int.MaxValue, int von = 0,
        IReadOnlySet<int>? geaendert = null)
    {
        if (!SucheAltFuerTests && ImRaster(netz))
        {
            return TStoesseSchnell(netz, ohne, bis, von, geaendert);
        }
        var aus = new List<(int, int, List<int>)>();
        var e = netz.Ecken;
        var ix = netz.Indizes;
        var dn = Math.Min(ix.Count / 3, bis);
        Vector3 P(int i) => new(e[i * Netz.Zahlen], e[(i * Netz.Zahlen) + 1], e[(i * Netz.Zahlen) + 2]);
        bool Ohne(int d) => d < von || ohne?.Any(x => d * 3 >= x.Von && d * 3 < x.Bis) == true;
        const float zelle = 0.05f;
        (int, int, int) Z(Vector3 p) => ((int)MathF.Floor(p.X / zelle), (int)MathF.Floor(p.Y / zelle), (int)MathF.Floor(p.Z / zelle));
        // Ecken je Zelle mit der Normale ihres Dreiecks
        var gitter = new Dictionary<(int, int, int), List<(int I, Vector3 N)>>();
        var n = new Vector3[dn];
        var gut = new bool[dn];
        var unteilbar = Unteilbar.TryGetValue(netz, out var ut) ? ut : null;
        for (var d = 0; d < dn; d++)
        {
            var (a, b, c) = (P((int)ix[d * 3]), P((int)ix[(d * 3) + 1]), P((int)ix[(d * 3) + 2]));
            var k = Vector3.Cross(b - a, c - a);
            if (k.LengthSquared() < 1e-14f || Ohne(d))
            {
                continue;
            }
            // leuchtende Scheiben werden nie geteilt, ihre Ecken teilen aber die Nachbarn
            gut[d] = Gegenprobe.Ohne("P682G") || (!Nachtlicht.Leuchtet(netz.FarbeAn((int)ix[d * 3])) && !Unteilbar3(unteilbar, ix, d));
            n[d] = Vector3.Normalize(k);
            for (var j = 0; j < 3; j++)
            {
                var i = (int)ix[(d * 3) + j];
                var z = Z(P(i));
                (gitter.TryGetValue(z, out var l) ? l : gitter[z] = []).Add((i, n[d]));
            }
        }
        for (var d = 0; d < dn; d++)
        {
            if (!gut[d])
            {
                continue;
            }
            for (var k = 0; k < 3; k++)
            {
                var (ia, ib) = ((int)ix[(d * 3) + k], (int)ix[(d * 3) + ((k + 1) % 3)]);
                var (a, b) = (P(ia), P(ib));
                var ab = b - a;
                var lang = ab.Length();
                if (lang < 4 * StossNah)
                {
                    continue;
                }
                var richtung = ab / lang;
                var (z0, z1) = (Z(Vector3.Min(a, b) - new Vector3(StossNah)), Z(Vector3.Max(a, b) + new Vector3(StossNah)));
                List<(int I, float T)>? treffer = null;
                var schon = new HashSet<(long, long, long)>();
                for (var x = z0.Item1; x <= z1.Item1; x++)
                {
                    for (var y = z0.Item2; y <= z1.Item2; y++)
                    {
                        for (var z = z0.Item3; z <= z1.Item3; z++)
                        {
                            if (!gitter.TryGetValue((x, y, z), out var l))
                            {
                                continue;
                            }
                            foreach (var (i, ni) in l)
                            {
                                var p = P(i);
                                if (Vector3.Dot(ni, n[d]) < 0.999f || MathF.Abs(Vector3.Dot(p - a, n[d])) > StossNah)
                                {
                                    continue;
                                }
                                var t = Vector3.Dot(p - a, richtung);
                                if (t <= 2 * StossNah || t >= lang - (2 * StossNah) || (a + (richtung * t) - p).Length() > StossNah || !schon.Add(R(p)))
                                {
                                    continue;
                                }
                                (treffer ??= []).Add((i, t));
                            }
                        }
                    }
                }
                if (treffer is not null)
                {
                    aus.Add((d, k, treffer.OrderBy(x => x.T).Select(x => x.I).ToList()));
                }
            }
        }
        return aus;
    }

    /// <summary>
    /// A 1.52.0 (P12-684, schneller Hausbau): <see cref="TStoesse"/> mit demselben Ergebnis, aber weniger Arbeit. (1) Die Ecken einer Zelle
    /// liegen zusaetzlich nach der Hauptrichtung ihrer Normale getrennt (6 Faecher, +-x, +-y, +-z); eine Kante sieht nur die Faecher, in
    /// denen eine Normale bis 0,999 gleich ihrer eigenen liegen kann (Komponenten weichen dann hoechstens 0,045 ab). Die Eintraege der
    /// gesehenen Faecher kommen in der alten Reihenfolge der Zelle (laufende Nummer). (2) Lange schraege Kanten suchen nur im Schlauch
    /// um die Kante (<see cref="SchlauchZellen"/>) statt im ganzen Kasten; die Zellen kommen in derselben Reihenfolge (x, y, z).
    /// Gleichheit mit dem alten Weg: Test HausBauSchnellTests (Schalter <see cref="SucheAltFuerTests"/>).
    /// </summary>
    private static List<(int D, int K, List<int> Ecken)> TStoesseSchnell(Netz netz, IReadOnlyList<(int Von, int Bis)>? ohne, int bis, int von,
        IReadOnlySet<int>? geaendert)
    {
        var aus = new List<(int, int, List<int>)>();
        var e = netz.Ecken;
        var ix = netz.Indizes;
        var dn = Math.Min(ix.Count / 3, bis);
        Vector3 P(int i) => new(e[i * Netz.Zahlen], e[(i * Netz.Zahlen) + 1], e[(i * Netz.Zahlen) + 2]);
        bool Ohne(int d) => d < von || ohne?.Any(x => d * 3 >= x.Von && d * 3 < x.Bis) == true;
        const float zelle = 0.05f;
        (int, int, int) Z(Vector3 p) => ((int)MathF.Floor(p.X / zelle), (int)MathF.Floor(p.Y / zelle), (int)MathF.Floor(p.Z / zelle));
        // Zelle (als eine Zahl, <see cref="Zahl"/>) -> je Fach die Eintraege (Ecke, Normale, Ort, laufende Nummer in der Zelle) und die Zahl der Eintraege
        var gitter = new Dictionary<long, (List<(int I, Vector3 N, Vector3 P, int Nr)>?[] Faecher, int Zahl)>();
        // nur die Eintraege der geaenderten Dreiecke (gleiche laufende Nummer wie im ganzen Gitter), fuer die Kanten der anderen
        var gitterNeu = geaendert is null ? null : new Dictionary<long, (List<(int I, Vector3 N, Vector3 P, int Nr)>?[] Faecher, int Zahl)>();
        var einmal = new HashSet<(int, int, int, int)>();
        var n = new Vector3[dn];
        var gut = new bool[dn];
        var unteilbar = Unteilbar.TryGetValue(netz, out var ut) ? ut : null;
        for (var d = 0; d < dn; d++)
        {
            var (a, b, c) = (P((int)ix[d * 3]), P((int)ix[(d * 3) + 1]), P((int)ix[(d * 3) + 2]));
            var k = Vector3.Cross(b - a, c - a);
            if (k.LengthSquared() < 1e-14f || Ohne(d))
            {
                continue;
            }
            gut[d] = Gegenprobe.Ohne("P682G") || (!Nachtlicht.Leuchtet(netz.FarbeAn((int)ix[d * 3])) && !Unteilbar3(unteilbar, ix, d));
            n[d] = Vector3.Normalize(k);
            var fach = Fach(n[d]);
            for (var j = 0; j < 3; j++)
            {
                var i = (int)ix[(d * 3) + j];
                // A 1.52.0 (Hausbau schneller, Thread B): dieselbe Ecke mit derselben Normale (Faecher eines Vielecks) nur einmal; ein
                // spaeterer gleicher Eintrag ergaebe nie einen Treffer (gleiche Pruefung, die Stelle ist dann schon vergeben)
                if (!einmal.Add((i, BitConverter.SingleToInt32Bits(n[d].X), BitConverter.SingleToInt32Bits(n[d].Y), BitConverter.SingleToInt32Bits(n[d].Z))))
                {
                    continue;
                }
                var p = P(i);
                var zahl = Zahl(Z(p));
                ref var f = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(gitter, zahl, out _);
                f.Faecher ??= new List<(int, Vector3, Vector3, int)>?[6];
                (f.Faecher[fach] ??= []).Add((i, n[d], p, f.Zahl));
                if (gitterNeu is not null && geaendert!.Contains(d))
                {
                    ref var g = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(gitterNeu, zahl, out _);
                    g.Faecher ??= new List<(int, Vector3, Vector3, int)>?[6];
                    (g.Faecher[fach] ??= []).Add((i, n[d], p, f.Zahl));
                }
                f.Zahl++;
            }
        }
        // A 1.52.0 (P12-684, Kachel-Bau): die Kanten in Stuecken auf mehreren Kernen; jedes Stueck sammelt seine Treffer selbst, die
        // Stuecke kommen danach in der Reihenfolge der Dreiecke zusammen (Ergebnis wie nacheinander). Gitter und Felder werden nur gelesen.
        var stuecke = Math.Max(1, Math.Min(dn / 512, Environment.ProcessorCount * 4));
        var ergebnis = new List<(int, int, List<int>)>[stuecke];
        Parallel.For(0, stuecke, s =>
        {
            var faecher = new List<List<(int I, Vector3 N, Vector3 P, int Nr)>>(6);
            var gemischt = new List<(int I, Vector3 N, Vector3 P, int Nr)>();
            var zellen = new List<List<(int I, Vector3 N, Vector3 P, int Nr)>?[]>();
            var stueck = new List<(int, int, List<int>)>();
            // B-07 (B2): Hilfslisten je Stueck wiederverwenden statt je Kante neu anlegen (weniger Speicher, gleiches Ergebnis)
            var treffer = new List<(int I, float T)>();
            var schon = new HashSet<(long, long, long)>();
            var stelle = new int[6];
            var (dVon, dBis) = ((int)((long)dn * s / stuecke), (int)((long)dn * (s + 1) / stuecke));
            for (var d = dVon; d < dBis; d++)
            {
                    if (!gut[d])
                    {
                        continue;
                    }
                    var nd = n[d];
                    var such = gitterNeu is null || geaendert!.Contains(d) ? gitter : gitterNeu;
                    if (such.Count == 0)
                    {
                        continue;
                    }
                    // Faecher, in denen eine Normale mit Dot >= 0,999 liegen kann
                    var gross = MathF.Max(MathF.Abs(nd.X), MathF.Max(MathF.Abs(nd.Y), MathF.Abs(nd.Z))) - 0.1f;
                    Span<bool> sehen = [nd.X >= gross, -nd.X >= gross, nd.Y >= gross, -nd.Y >= gross, nd.Z >= gross, -nd.Z >= gross];
                    for (var k = 0; k < 3; k++)
                    {
                        var (ia, ib) = ((int)ix[(d * 3) + k], (int)ix[(d * 3) + ((k + 1) % 3)]);
                        var (a, b) = (P(ia), P(ib));
                        var ab = b - a;
                        var lang = ab.Length();
                        if (lang < 4 * StossNah)
                        {
                            continue;
                        }
                        var richtung = ab / lang;
                        var (z0, z1) = (Z(Vector3.Min(a, b) - new Vector3(StossNah)), Z(Vector3.Max(a, b) + new Vector3(StossNah)));
                        zellen.Clear();
                        // Schlauch nur, wenn er weniger Zellen ansieht als der Kasten (je Probe bis 8 Zellen, Proben alle zelle/2)
                        if ((long)(z1.Item1 - z0.Item1 + 1) * (z1.Item2 - z0.Item2 + 1) * (z1.Item3 - z0.Item3 + 1) <= SchlauchAb + (16 * (long)MathF.Ceiling(lang / (zelle / 2f))))
                        {
                            for (var x = z0.Item1; x <= z1.Item1; x++)
                            {
                                for (var y = z0.Item2; y <= z1.Item2; y++)
                                {
                                    for (var z = z0.Item3; z <= z1.Item3; z++)
                                    {
                                        if (such.TryGetValue(Zahl((x, y, z)), out var g))
                                        {
                                            zellen.Add(g.Faecher);
                                        }
                                    }
                                }
                            }
                        }
                        else
                        {
                            foreach (var c in SchlauchZellen(a, b, lang, zelle, StossNah, such))
                            {
                                zellen.Add(such[c].Faecher);
                            }
                        }
                        treffer.Clear();
                        if (schon.Count > 0)
                        {
                            schon.Clear();
                        }
                        foreach (var f in zellen)
                        {
                            faecher.Clear();
                            for (var m = 0; m < 6; m++)
                            {
                                if (sehen[m] && f[m] is { } l)
                                {
                                    faecher.Add(l);
                                }
                            }
                            if (faecher.Count == 0)
                            {
                                continue;
                            }
                            var liste = faecher[0];
                            if (faecher.Count > 1)
                            {
                                // B-07 (B2): jedes Fach ist schon nach Nr geordnet (Nr je Zelle eindeutig) -> zusammenfuehren statt sortieren
                                gemischt.Clear();
                                for (var m = 0; m < faecher.Count; m++)
                                {
                                    stelle[m] = 0;
                                }
                                while (true)
                                {
                                    var best = -1;
                                    var bestNr = int.MaxValue;
                                    for (var m = 0; m < faecher.Count; m++)
                                    {
                                        if (stelle[m] < faecher[m].Count && faecher[m][stelle[m]].Nr < bestNr)
                                        {
                                            (best, bestNr) = (m, faecher[m][stelle[m]].Nr);
                                        }
                                    }
                                    if (best < 0)
                                    {
                                        break;
                                    }
                                    gemischt.Add(faecher[best][stelle[best]++]);
                                }
                                liste = gemischt;
                            }
                            foreach (ref readonly var eintrag in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(liste))
                            {
                                if (Vector3.Dot(eintrag.N, nd) < 0.999f || MathF.Abs(Vector3.Dot(eintrag.P - a, nd)) > StossNah)
                                {
                                    continue;
                                }
                                var (i, p) = (eintrag.I, eintrag.P);
                                var t = Vector3.Dot(p - a, richtung);
                                if (t <= 2 * StossNah || t >= lang - (2 * StossNah) || (a + (richtung * t) - p).Length() > StossNah || !schon.Add(R(p)))
                                {
                                    continue;
                                }
                                treffer.Add((i, t));
                            }
                        }
                    if (treffer.Count > 0)
                    {
                        // B-07 (B2): stabil nach T ordnen wie OrderBy (Einfuegen, gleiche T behalten ihre Reihenfolge)
                        var tr = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(treffer);
                        for (var u = 1; u < tr.Length; u++)
                        {
                            var x = tr[u];
                            var v = u - 1;
                            while (v >= 0 && tr[v].T > x.T)
                            {
                                tr[v + 1] = tr[v];
                                v--;
                            }
                            tr[v + 1] = x;
                        }
                        var ecken = new List<int>(tr.Length);
                        foreach (var x in tr)
                        {
                            ecken.Add(x.I);
                        }
                        stueck.Add((d, k, ecken));
                    }
                }
            }
            ergebnis[s] = stueck;
        });
        foreach (var stueck in ergebnis)
        {
            aus.AddRange(stueck);
        }
        return aus;
    }

    /// <summary>A 1.52.0 (P12-684): liegen alle Ecken im Raster von <see cref="Zahl"/> (mit 2 Zellen Rand)? Sonst sucht TStoesse wie bisher.</summary>
    private static bool ImRaster(Netz netz)
    {
        var e = netz.Ecken;
        var grenze = ((1 << 20) - 2) * 0.05f;
        for (var i = 0; i + 2 < e.Count; i += Netz.Zahlen)
        {
            if (!(MathF.Abs(e[i]) < grenze && MathF.Abs(e[i + 1]) < grenze && MathF.Abs(e[i + 2]) < grenze))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Fach einer Normale nach ihrer groessten Komponente: 0/1 = +-x, 2/3 = +-y, 4/5 = +-z.</summary>
    /// <summary>A 1.54.0 (H-05): alle drei Ecken des Dreiecks <paramref name="d"/> gehoeren zu einer Scheibe, die leuchten kann.</summary>
    private static bool Unteilbar3(HashSet<int>? unteilbar, IReadOnlyList<uint> ix, int d) =>
        unteilbar is not null && unteilbar.Contains((int)ix[d * 3]) && unteilbar.Contains((int)ix[(d * 3) + 1]) && unteilbar.Contains((int)ix[(d * 3) + 2]);

    private static int Fach(Vector3 v)
    {
        var (ax, ay, az) = (MathF.Abs(v.X), MathF.Abs(v.Y), MathF.Abs(v.Z));
        return ax >= ay && ax >= az ? (v.X >= 0 ? 0 : 1) : ay >= az ? (v.Y >= 0 ? 2 : 3) : (v.Z >= 0 ? 4 : 5);
    }

    /// <summary>A 1.52.0 (P12-684): ab so vielen Zellen im Kasten einer Kante sucht <see cref="TStoesseSchnell"/> nur im Schlauch um die Kante.</summary>
    private const long SchlauchAb = 27;

    /// <summary>
    /// A 1.52.0 (P12-684): die belegten Zellen (Kantenlaenge <paramref name="zelle"/>), in denen ein Punkt hoechstens <paramref name="radius"/>
    /// neben der Strecke a-b liegen kann, sortiert wie die Schleife ueber den Kasten (x, dann y, dann z). Proben entlang der Strecke im
    /// Abstand hoechstens h = zelle/2: jeder Punkt im Schlauch liegt je Achse hoechstens h/2 + radius neben einer Probe.
    /// </summary>
    private static List<long> SchlauchZellen<T>(Vector3 a, Vector3 b, float lang, float zelle, float radius, Dictionary<long, T> gitter)
    {
        var h = zelle / 2f;
        var rand = new Vector3((h / 2f) + radius + 1e-4f);
        var schritte = Math.Max(1, (int)MathF.Ceiling(lang / h));
        var zellen = new HashSet<long>();
        for (var s = 0; s <= schritte; s++)
        {
            var q = Vector3.Lerp(a, b, (float)s / schritte);
            var (lo, hi) = (q - rand, q + rand);
            var (x0, y0, z0) = ((int)MathF.Floor(lo.X / zelle), (int)MathF.Floor(lo.Y / zelle), (int)MathF.Floor(lo.Z / zelle));
            var (x1, y1, z1) = ((int)MathF.Floor(hi.X / zelle), (int)MathF.Floor(hi.Y / zelle), (int)MathF.Floor(hi.Z / zelle));
            for (var x = x0; x <= x1; x++)
            {
                for (var y = y0; y <= y1; y++)
                {
                    for (var z = z0; z <= z1; z++)
                    {
                        var k = Zahl((x, y, z));
                        if (gitter.ContainsKey(k))
                        {
                            zellen.Add(k);
                        }
                    }
                }
            }
        }
        var liste = zellen.ToList();
        // Zahl ist in x, dann y, dann z geordnet wie die Schleife ueber den Kasten
        liste.Sort();
        return liste;
    }

    /// <summary>
    /// A 1.52.0 (P12-684): Zelle als eine Zahl, geordnet wie (x, y, z) (je 21 Bit, verschoben um 2^20: bis +-1 Mio. Zellen, bei 5 cm
    /// +-52 km). Ausserhalb gilt der alte Weg nicht mehr gleich: dann Fehler statt still falsch.
    /// </summary>
    private static long Zahl((int X, int Y, int Z) c)
    {
        const int halb = 1 << 20;
        if ((uint)(c.X + halb) >= (1u << 21) || (uint)(c.Y + halb) >= (1u << 21) || (uint)(c.Z + halb) >= (1u << 21))
        {
            throw new InvalidOperationException("Zelle ausserhalb des Rasters der T-Stoss-Suche: " + c);
        }
        return ((long)(c.X + halb) << 42) | ((long)(c.Y + halb) << 21) | (long)(c.Z + halb);
    }

    /// <summary>
    /// Nur Tests (AsyncLocal, Sammelliste 307): die Suchen des Hausbaus (T-Stoesse, Kaesten vor Scheiben, offene Stufen) wie vor
    /// P12-684 ohne Abkuerzungen; der Test HausBauSchnellTests vergleicht beide Wege bytegleich.
    /// </summary>
    public static bool SucheAltFuerTests { get => SucheAlt.Value; set => SucheAlt.Value = value; }
    private static readonly AsyncLocal<bool> SucheAlt = new();

    /// <summary>t (P12-682 N2): T-Stoss in einer Flaeche (Ritze, durch die man hinter das Haus sieht).</summary>
    private static void Durchblick(string haus, Netz netz, List<BauFund> funde)
    {
        var ohne = OhneStoss.TryGetValue(netz, out var ol) ? ol : null;
        // Schutzstreifen (nach den Dreiecken mit Modellfarbe) liegen absichtlich unter fremden Kanten
        var stoesse = TStoesse(netz, ohne, Ur.TryGetValue(netz, out var u) ? u.Length : int.MaxValue);
        if (OffeneStufen(netz, ohne) is { Count: > 0 } stufen)
        {
            var o = (int)netz.Indizes[stufen[0].Hinten * 3] * Netz.Zahlen;
            funde.Add(new BauFund('t', haus, $"{stufen.Count} offene Stufen (zwei Flächen gleicher Richtung stoßen in verschiedener Tiefe an einer Kante zusammen): Linie, durch die der Boden scheint.",
                "Fehler im Netz: hinter der Kante fehlt ein Schutzstreifen.", new Vector3(netz.Ecken[o], netz.Ecken[o + 1], netz.Ecken[o + 2]), false));
        }
        if (stoesse.Count > 0)
        {
            var (d, _, l) = stoesse[0];
            var o = (int)netz.Indizes[d * 3] * Netz.Zahlen;
            funde.Add(new BauFund('t', haus, $"{stoesse.Count} T-Stöße (Ecke mitten auf einer fremden Kante derselben Fläche): Ritze, durch die Boden oder Himmel scheint.",
                "Fehler im Netz: Kanten mit einer fremden Ecke werden geteilt.", new Vector3(netz.Ecken[o], netz.Ecken[o + 1], netz.Ecken[o + 2]), false));
        }
    }

    /// <summary>z (P12-682 N2): hoechster Abstand zur Ebene, bis zu dem zwei Teile deckungsgleich in einer Lage liegen.</summary>
    public const float DeckNah = 1e-3f;

    /// <summary>
    /// z (P12-682 N2, weisser Fleck an der Gewerbehof-Hintertuer): ein Teil liegt in derselben Ebene auf einem groesseren Teil gleicher
    /// Modellfarbe (z. B. Griffplatte der Tuer, so hell wie die Wand), sieht aber anders aus. Die Grafikkarte zeichnet beide
    /// abwechselnd: das kleine Teil ohne Textur erscheint als heller Fleck auf der Ziegelwand. Ergebnis je Teil das deckende groessere Teil.
    /// </summary>
    /// <param name="auchGleich">auch Teile, die schon gleich aussehen, und Teile mit Schnee (beim Angleichen: so haengt die Zahl der
    /// Ecken nur an Lage und Modellfarbe, nie am Farbverlauf oder an der Jahreszeit); die Pruefung meldet nur verschieden aussehende.</param>
    public static List<(Teil Klein, Teil Gross)> Deckungen(Netz netz, List<Teil> teile, bool auchGleich = false)
    {
        if (!SucheAltFuerTests)
        {
            return DeckungenSchnell(netz, teile, auchGleich);
        }
        var aus = new List<(Teil, Teil)>();
        var e = netz.Ecken;
        var ix = netz.Indizes;
        Vector3 P(int d, int j) { var o = (int)ix[(d * 3) + j] * Netz.Zahlen; return new(e[o], e[o + 1], e[o + 2]); }
        const float zelle = 0.1f;
        (int, int, int) Z(Vector3 p) => ((int)MathF.Floor(p.X / zelle), (int)MathF.Floor(p.Y / zelle), (int)MathF.Floor(p.Z / zelle));
        var gitter = new Dictionary<(int, int, int), List<Teil>>();
        foreach (var t in teile)
        {
            var (a, b, c) = (P(t.D, 0), P(t.D, 1), P(t.D, 2));
            var (z0, z1) = (Z(Vector3.Min(Vector3.Min(a, b), c)), Z(Vector3.Max(Vector3.Max(a, b), c)));
            if ((long)(z1.Item1 - z0.Item1 + 1) * (z1.Item2 - z0.Item2 + 1) * (z1.Item3 - z0.Item3 + 1) > 4000)
            {
                continue;
            }
            for (var x = z0.Item1; x <= z1.Item1; x++)
            {
                for (var y = z0.Item2; y <= z1.Item2; y++)
                {
                    for (var z = z0.Item3; z <= z1.Item3; z++)
                    {
                        (gitter.TryGetValue((x, y, z), out var l) ? l : gitter[(x, y, z)] = []).Add(t);
                    }
                }
            }
        }
        foreach (var t in teile)
        {
            if (t.Schicht == Texturen.Fenster || t.Schicht == Texturen.Glas || (!auchGleich && t.Schnee))
            {
                continue;
            }
            if (!gitter.TryGetValue(Z(t.Mitte), out var kandidaten))
            {
                continue;
            }
            foreach (var u in kandidaten)
            {
                if (u.D == t.D || u.Flaeche <= t.Flaeche || (!auchGleich && u.Schnee) || u.Schicht == Texturen.Fenster || u.Schicht == Texturen.Glas
                    || Vector3.Dot(u.N, t.N) < 0.999f || MathF.Abs(Vector3.Dot(t.Mitte - u.Mitte, u.N)) > DeckNah
                    || Vector3.Distance(u.Ur, t.Ur) > UrGleich * 2f || (!auchGleich && GleichesAussehen(u, t)) || !Innen(t.Mitte, u))
                {
                    continue;
                }
                aus.Add((t, u));
                break;
            }
        }
        return aus;

        bool Innen(Vector3 p, Teil u)
        {
            var (a, b, c) = (P(u.D, 0), P(u.D, 1), P(u.D, 2));
            var n = Vector3.Cross(b - a, c - a);
            return Vector3.Dot(Vector3.Cross(b - a, p - a), n) >= 0f && Vector3.Dot(Vector3.Cross(c - b, p - b), n) >= 0f
                && Vector3.Dot(Vector3.Cross(a - c, p - c), n) >= 0f;
        }
    }

    /// <summary>
    /// Wie <see cref="Deckungen"/>, nur schneller (P12-684, Kachel-Bau): statt jedes Teil in alle 0,1-m-Zellen seines Umrisses
    /// (bis 4000) einzutragen, kommt es in grobe 0,2-m-Zellen, die Werte der Kandidaten liegen in Feldern; beim Suchen zaehlt nur
    /// ein Teil, dessen feiner Zellumriss die Zelle der Mitte enthaelt. Reihenfolge der Kandidaten wie beim alten Weg (Eintrag in Teile-Reihenfolge), Ergebnis gleich
    /// (HausBauSchnellTests mit <see cref="SucheAltFuerTests"/>).
    /// </summary>
    private static List<(Teil Klein, Teil Gross)> DeckungenSchnell(Netz netz, List<Teil> teile, bool auchGleich)
    {
        var aus = new List<(Teil, Teil)>();
        var e = netz.Ecken;
        var ix = netz.Indizes;
        Vector3 P(int d, int j) { var o = (int)ix[(d * 3) + j] * Netz.Zahlen; return new(e[o], e[o + 1], e[o + 2]); }
        const float zelle = 0.1f;
        const int grob = 2; // 0,2 m: gemessen am schnellsten (Testkarte, 1 m und 0,1 m deutlich langsamer)
        (int X, int Y, int Z) Z(Vector3 p) => ((int)MathF.Floor(p.X / zelle), (int)MathF.Floor(p.Y / zelle), (int)MathF.Floor(p.Z / zelle));
        static int G(int f) => f >= 0 ? f / grob : ((f + 1) / grob) - 1;
        // Schluessel der groben Zelle; gleiche Schluessel verschiedener Zellen schaden nicht, der feine Umriss wird unten geprueft
        static long GZ(int x, int y, int z) => unchecked(((long)x * 73856093L) ^ ((long)y * 19349663L) ^ ((long)z * 83492791L));
        var lo = new (int X, int Y, int Z)[teile.Count];
        var hi = new (int X, int Y, int Z)[teile.Count];
        // Werte der Kandidaten in Feldern (schneller als ueber die Teil-Objekte); dieselben Vergleiche wie beim alten Weg
        var dd = new int[teile.Count];
        var fl = new float[teile.Count];
        var nn = new Vector3[teile.Count];
        var mm = new Vector3[teile.Count];
        var gitter = new Dictionary<long, List<int>>();
        for (var i = 0; i < teile.Count; i++)
        {
            var t = teile[i];
            (dd[i], fl[i], nn[i], mm[i]) = (t.D, t.Flaeche, t.N, t.Mitte);
            if ((!auchGleich && t.Schnee) || t.Schicht == Texturen.Fenster || t.Schicht == Texturen.Glas)
            {
                // nie ein deckendes Teil (Bedingung unten beim alten Weg): gar nicht erst eintragen
                continue;
            }
            var (a, b, c) = (P(t.D, 0), P(t.D, 1), P(t.D, 2));
            var (z0, z1) = (Z(Vector3.Min(Vector3.Min(a, b), c)), Z(Vector3.Max(Vector3.Max(a, b), c)));
            if ((long)(z1.X - z0.X + 1) * (z1.Y - z0.Y + 1) * (z1.Z - z0.Z + 1) > 4000)
            {
                continue;
            }
            (lo[i], hi[i]) = (z0, z1);
            for (var x = G(z0.X); x <= G(z1.X); x++)
            {
                for (var y = G(z0.Y); y <= G(z1.Y); y++)
                {
                    for (var z = G(z0.Z); z <= G(z1.Z); z++)
                    {
                        var k = GZ(x, y, z);
                        (gitter.TryGetValue(k, out var l) ? l : gitter[k] = []).Add(i);
                    }
                }
            }
        }
        // P12-684 (Kachel-Bau): die Teile in Stuecken auf mehreren Kernen, je Stueck in Teile-Reihenfolge, danach zusammen (wie nacheinander)
        var stuecke = Math.Max(1, Math.Min(teile.Count / 1024, Environment.ProcessorCount * 4));
        var ergebnis = new List<(Teil, Teil)>[stuecke];
        Parallel.For(0, stuecke, s =>
        {
            var stueck = new List<(Teil, Teil)>();
            for (var ti = (int)((long)teile.Count * s / stuecke); ti < (int)((long)teile.Count * (s + 1) / stuecke); ti++)
            {
                var t = teile[ti];
                if (t.Schicht == Texturen.Fenster || t.Schicht == Texturen.Glas || (!auchGleich && t.Schnee))
                {
                    continue;
                }
                var m = Z(t.Mitte);
                if (!gitter.TryGetValue(GZ(G(m.X), G(m.Y), G(m.Z)), out var kandidaten))
                {
                    continue;
                }
                var (td, tf, tn, tm) = (t.D, t.Flaeche, t.N, t.Mitte);
                foreach (var j in kandidaten)
                {
                    if (fl[j] <= tf || dd[j] == td)
                    {
                        continue;
                    }
                    var (l, h) = (lo[j], hi[j]);
                    if (m.X < l.X || m.X > h.X || m.Y < l.Y || m.Y > h.Y || m.Z < l.Z || m.Z > h.Z
                        || Vector3.Dot(nn[j], tn) < 0.999f || MathF.Abs(Vector3.Dot(tm - mm[j], nn[j])) > DeckNah)
                    {
                        continue;
                    }
                    var u = teile[j];
                    if (Vector3.Distance(u.Ur, t.Ur) > UrGleich * 2f || (!auchGleich && GleichesAussehen(u, t)) || !Innen(t.Mitte, u))
                    {
                        continue;
                    }
                    stueck.Add((t, u));
                    break;
                }
            }
            ergebnis[s] = stueck;
        });
        foreach (var stueck in ergebnis)
        {
            aus.AddRange(stueck);
        }
        return aus;

        bool Innen(Vector3 p, Teil u)
        {
            var (a, b, c) = (P(u.D, 0), P(u.D, 1), P(u.D, 2));
            var n = Vector3.Cross(b - a, c - a);
            return Vector3.Dot(Vector3.Cross(b - a, p - a), n) >= 0f && Vector3.Dot(Vector3.Cross(c - b, p - b), n) >= 0f
                && Vector3.Dot(Vector3.Cross(a - c, p - c), n) >= 0f;
        }
    }

    /// <summary>z (P12-682 N2): deckungsgleiche Teile gleicher Modellfarbe mit verschiedenem Aussehen (<see cref="Deckungen"/>).</summary>
    private static void Deckungsgleich(string haus, Netz netz, List<BauFund> funde)
    {
        var baeume = Baeume.TryGetValue(netz, out var bl) ? bl : null;
        var liste = Deckungen(netz, Teile(netz).Where(t => baeume?.Any(x => t.D * 3 >= x.Von && t.D * 3 < x.Bis) != true).ToList());
        if (liste.Count > 0)
        {
            var (k, g) = liste[0];
            funde.Add(new BauFund('z', haus, $"{liste.Count} Teile liegen deckungsgleich auf einer Fläche gleicher Modellfarbe, sehen aber anders aus ({Name(k.Schicht)} auf {Name(g.Schicht)}): Fleck, der flimmert.",
                "Fehler der Regeln: das kleine Teil bekommt das Aussehen der Fläche darunter.", k.Mitte, false));
        }
    }

    /// <summary>t (P12-682 N2): hoechster Abstand zweier gleich gerichteter Ebenen einer Stufe (Sockel vor der Wand).</summary>
    public const float StufeBis = 0.05f;

    /// <summary>t (P12-682 N2): so nah liegen die Endpunkte zweier Kanten einer Stufe (Gewerbehof-Sockel: 0,07 mm verschieden).</summary>
    public const float StufeNah = 5e-4f;

    /// <summary>
    /// t (P12-682 N2, gelbgruene Linie im Sockel der Gewerbehof-Hintertuer): an einer Stufe stossen zwei gleich gerichtete Flaechen in
    /// verschiedener Tiefe genau an einer Kante zusammen (vorn die Sockelflaeche, dahinter der Keil). Von vorn rastert die Grafikkarte
    /// die Kante fuer beide Flaechen nicht Bildpunkt fuer Bildpunkt gleich, und durch die Linie scheint der Boden hinter dem Haus.
    /// Ergebnis je Stufe: hinteres Dreieck, Kante (0 bis 2), vorderes Dreieck. Liegt hinter der Kante schon etwas in der hinteren
    /// Ebene (Schutzstreifen von <see cref="Netz.StufenSchliessen"/>), ist es keine offene Stufe.
    /// </summary>
    public static List<(int Hinten, int K, int Vorn)> OffeneStufen(Netz netz, IReadOnlyList<(int Von, int Bis)>? ohne = null)
    {
        if (!SucheAltFuerTests)
        {
            return OffeneStufenSchnell(netz, ohne);
        }
        var aus = new List<(int, int, int)>();
        var e = netz.Ecken;
        var ix = netz.Indizes;
        var dn = ix.Count / 3;
        Vector3 P(int i) => new(e[i * Netz.Zahlen], e[(i * Netz.Zahlen) + 1], e[(i * Netz.Zahlen) + 2]);
        bool Ohne(int d) => ohne?.Any(x => d * 3 >= x.Von && d * 3 < x.Bis) == true;
        var n = new Vector3[dn];
        var gut = new bool[dn];
        Dictionary<(int, int, int), List<int>>? gitter = null;
        // Kanten nach der Mitte ihrer Projektion entlang der Normale (Raster 1 mm, Nachbarzellen mit): Endpunkte bis StufeNah gleich
        var kanten = new Dictionary<(int, int, int), List<(int D, int K, float Tiefe, Vector3 A, Vector3 B)>>();
        (int, int, int) Km(Vector3 p) => ((int)MathF.Floor(p.X * 1000f), (int)MathF.Floor(p.Y * 1000f), (int)MathF.Floor(p.Z * 1000f));
        for (var d = 0; d < dn; d++)
        {
            var (a, b, c) = (P((int)ix[d * 3]), P((int)ix[(d * 3) + 1]), P((int)ix[(d * 3) + 2]));
            var k = Vector3.Cross(b - a, c - a);
            if (k.LengthSquared() < 1e-14f || Ohne(d))
            {
                continue;
            }
            gut[d] = true;
            n[d] = Vector3.Normalize(k);
            var tiefe = Vector3.Dot(a, n[d]);
            for (var j = 0; j < 3; j++)
            {
                var (p, q) = (P((int)ix[(d * 3) + j]), P((int)ix[(d * 3) + ((j + 1) % 3)]));
                var (pp, pq) = (p - (n[d] * Vector3.Dot(p, n[d])), q - (n[d] * Vector3.Dot(q, n[d])));
                var schl = Km((pp + pq) / 2f);
                (kanten.TryGetValue(schl, out var l) ? l : kanten[schl] = []).Add((d, j, tiefe, pp, pq));
            }
        }
        foreach (var (schl, liste) in kanten)
        {
            foreach (var h in liste)
            {
                for (var dx = -1; dx <= 1; dx++)
                for (var dy = -1; dy <= 1; dy++)
                for (var dz = -1; dz <= 1; dz++)
                {
                    if (!kanten.TryGetValue((schl.Item1 + dx, schl.Item2 + dy, schl.Item3 + dz), out var andere))
                    {
                        continue;
                    }
                    foreach (var v in andere)
                    {
                        var stufe = v.Tiefe - h.Tiefe;
                        if (v.D == h.D || stufe <= 2e-4f || stufe > StufeBis || Vector3.Dot(n[v.D], n[h.D]) < 0.999f
                            || !((Vector3.Distance(h.A, v.A) < StufeNah && Vector3.Distance(h.B, v.B) < StufeNah)
                                || (Vector3.Distance(h.A, v.B) < StufeNah && Vector3.Distance(h.B, v.A) < StufeNah)))
                        {
                            continue;
                        }
                        var (a, b) = (P((int)ix[(h.D * 3) + h.K]), P((int)ix[(h.D * 3) + ((h.K + 1) % 3)]));
                        var dritteH = P((int)ix[(h.D * 3) + ((h.K + 2) % 3)]);
                        var dritteV = P((int)ix[(v.D * 3) + ((v.K + 2) % 3)]);
                        var quer = Vector3.Cross(n[h.D], b - a);
                        if (Vector3.Dot(dritteH - a, quer) * Vector3.Dot(dritteV - a, quer) >= 0f)
                        {
                            continue;
                        }
                        // geschlossen, wenn die Seitenflaeche der Stufe da ist oder 1 mm hinter der Kante (Seite der vorderen Flaeche)
                        // in der hinteren Ebene etwas liegt (Schutzstreifen)
                        var (va, vb) = (P((int)ix[(v.D * 3) + v.K]), P((int)ix[(v.D * 3) + ((v.K + 1) % 3)]));
                        var seite = Vector3.Normalize(quer) * MathF.Sign(Vector3.Dot(dritteV - a, quer)) * 1e-3f;
                        if (!Bedeckt(((a + b) / 2f + ((va + vb) / 2f)) / 2f, h.D) && !Bedeckt(((a + b) / 2f) + seite, h.D))
                        {
                            aus.Add((h.D, h.K, v.D));
                        }
                    }
                }
            }
        }
        return aus;

        bool Bedeckt(Vector3 p, int ohneD)
        {
            foreach (var d in Naehe(p))
            {
                if (d == ohneD) { continue; }
                var (a, b, c) = (P((int)ix[d * 3]), P((int)ix[(d * 3) + 1]), P((int)ix[(d * 3) + 2]));
                if (MathF.Abs(Vector3.Dot(p - a, n[d])) > 2e-4f)
                {
                    continue;
                }
                var k = n[d];
                const float eps = -1e-7f;
                if (Vector3.Dot(Vector3.Cross(b - a, p - a), k) >= eps && Vector3.Dot(Vector3.Cross(c - b, p - b), k) >= eps && Vector3.Dot(Vector3.Cross(a - c, p - c), k) >= eps)
                {
                    return true;
                }
            }
            return false;
        }

        IEnumerable<int> Naehe(Vector3 p)
        {
            if (gitter is null)
            {
                gitter = [];
                for (var d = 0; d < dn; d++)
                {
                    if (!gut[d]) { continue; }
                    var (a, b, c) = (P((int)ix[d * 3]), P((int)ix[(d * 3) + 1]), P((int)ix[(d * 3) + 2]));
                    var (z0, z1) = (Zelle(Vector3.Min(Vector3.Min(a, b), c)), Zelle(Vector3.Max(Vector3.Max(a, b), c)));
                    if ((long)(z1.Item1 - z0.Item1 + 1) * (z1.Item2 - z0.Item2 + 1) * (z1.Item3 - z0.Item3 + 1) > 20000) { continue; }
                    for (var x = z0.Item1; x <= z1.Item1; x++) for (var y = z0.Item2; y <= z1.Item2; y++) for (var z = z0.Item3; z <= z1.Item3; z++)
                    { (gitter.TryGetValue((x, y, z), out var l) ? l : gitter[(x, y, z)] = []).Add(d); }
                }
            }
            return gitter.TryGetValue(Zelle(p), out var r) ? r : [];
        }

        (int, int, int) Zelle(Vector3 p) => ((int)MathF.Floor(p.X / 0.1f), (int)MathF.Floor(p.Y / 0.1f), (int)MathF.Floor(p.Z / 0.1f));
    }

    /// <summary>
    /// A 1.52.0 (P12-684, schneller Hausbau): <see cref="OffeneStufen"/> mit demselben Ergebnis: Raster-Schluessel als eigener Typ mit
    /// schneller Streuung (<see cref="Z3"/>), und die 27 Nachbarzellen je Zelle einmal statt je Kante nachgeschlagen (gleiche Reihenfolge).
    /// Gleichheit mit dem alten Weg: Test HausBauSchnellTests (Schalter <see cref="SucheAltFuerTests"/>).
    /// </summary>
    private static List<(int Hinten, int K, int Vorn)> OffeneStufenSchnell(Netz netz, IReadOnlyList<(int Von, int Bis)>? ohne)
    {
        var aus = new List<(int, int, int)>();
        var e = netz.Ecken;
        var ix = netz.Indizes;
        var dn = ix.Count / 3;
        Vector3 P(int i) => new(e[i * Netz.Zahlen], e[(i * Netz.Zahlen) + 1], e[(i * Netz.Zahlen) + 2]);
        bool Ohne(int d) => ohne?.Any(x => d * 3 >= x.Von && d * 3 < x.Bis) == true;
        var n = new Vector3[dn];
        var gut = new bool[dn];
        Dictionary<(int, int, int), List<int>>? gitter = null;
        var sperre = new object();
        // Kanten nach der Mitte ihrer Projektion entlang der Normale (Raster 1 mm, Nachbarzellen mit): Endpunkte bis StufeNah gleich
        // B-07 (B2): Zelle -> Nummer (Reihenfolge des ersten Auftretens wie die alte Liste je Zelle); die Kanten flach je Zelle in
        // zwei Durchgaengen (zaehlen, dann einordnen) statt einer Liste je Zelle; Reihenfolge je Zelle wie vorher
        var kanten = new Dictionary<Z3, int>((dn * 3 / 2) + 1);
        var kZelle = new int[dn * 3];
        var kn = 0;
        Z3 Km(Vector3 p) => new((int)MathF.Floor(p.X * 1000f), (int)MathF.Floor(p.Y * 1000f), (int)MathF.Floor(p.Z * 1000f));
        for (var d = 0; d < dn; d++)
        {
            var (a, b, c) = (P((int)ix[d * 3]), P((int)ix[(d * 3) + 1]), P((int)ix[(d * 3) + 2]));
            var k = Vector3.Cross(b - a, c - a);
            if (k.LengthSquared() < 1e-14f || Ohne(d))
            {
                continue;
            }
            gut[d] = true;
            n[d] = Vector3.Normalize(k);
            for (var j = 0; j < 3; j++)
            {
                var (pp, pq) = Projektion(d, j);
                ref var zi = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(kanten, Km((pp + pq) / 2f), out var da);
                if (!da)
                {
                    zi = kanten.Count - 1;
                }
                kZelle[kn++] = zi;
            }
        }
        var zn = kanten.Count;
        var beginn = new int[zn + 1];
        for (var w = 0; w < kn; w++)
        {
            beginn[kZelle[w] + 1]++;
        }
        for (var w = 1; w <= zn; w++)
        {
            beginn[w] += beginn[w - 1];
        }
        var platz = beginn.AsSpan(0, zn).ToArray();
        var flach = new (int D, int K, float Tiefe, Vector3 A, Vector3 B)[kn];
        kn = 0;
        for (var d = 0; d < dn; d++)
        {
            if (!gut[d])
            {
                continue;
            }
            var tiefe = Vector3.Dot(P((int)ix[d * 3]), n[d]);
            for (var j = 0; j < 3; j++)
            {
                var (pp, pq) = Projektion(d, j);
                flach[platz[kZelle[kn++]]++] = (d, j, tiefe, pp, pq);
            }
        }
        var schluessel = new Z3[zn];
        foreach (var (k, zi) in kanten)
        {
            schluessel[zi] = k;
        }
        // A 1.52.0 (P12-684, Kachel-Bau): die Zellen in Stuecken auf mehreren Kernen, Treffer je Stueck, danach in der Reihenfolge der
        // Zellen zusammen (wie nacheinander); Raster und Felder werden nur gelesen, das Gitter fuer Bedeckt einmal angelegt.
        var stuecke = Math.Max(1, Math.Min(zn / 256, Environment.ProcessorCount * 4));
        var ergebnis = new List<(int, int, int)>[stuecke];
        Parallel.For(0, stuecke, s =>
        {
            var nachbarn = new int[27];
            var stueck = new List<(int, int, int)>();
            for (var zi = (int)((long)zn * s / stuecke); zi < (int)((long)zn * (s + 1) / stuecke); zi++)
            {
                var schl = schluessel[zi];
                    for (var m = 0; m < 27; m++)
                    {
                        nachbarn[m] = kanten.TryGetValue(new Z3(schl.X + (m / 9) - 1, schl.Y + ((m / 3) % 3) - 1, schl.Z + (m % 3) - 1), out var l) ? l : -1;
                    }
                    for (var hw = beginn[zi]; hw < beginn[zi + 1]; hw++)
                    {
                        var h = flach[hw];
                        for (var m = 0; m < 27; m++)
                        {
                            if (nachbarn[m] < 0)
                            {
                                continue;
                            }
                            for (var vw = beginn[nachbarn[m]]; vw < beginn[nachbarn[m] + 1]; vw++)
                            {
                                var v = flach[vw];
                                var stufe = v.Tiefe - h.Tiefe;
                                if (v.D == h.D || stufe <= 2e-4f || stufe > StufeBis || Vector3.Dot(n[v.D], n[h.D]) < 0.999f
                                    || !((Vector3.Distance(h.A, v.A) < StufeNah && Vector3.Distance(h.B, v.B) < StufeNah)
                                        || (Vector3.Distance(h.A, v.B) < StufeNah && Vector3.Distance(h.B, v.A) < StufeNah)))
                                {
                                    continue;
                                }
                                var (a, b) = (P((int)ix[(h.D * 3) + h.K]), P((int)ix[(h.D * 3) + ((h.K + 1) % 3)]));
                                var dritteH = P((int)ix[(h.D * 3) + ((h.K + 2) % 3)]);
                                var dritteV = P((int)ix[(v.D * 3) + ((v.K + 2) % 3)]);
                                var quer = Vector3.Cross(n[h.D], b - a);
                                if (Vector3.Dot(dritteH - a, quer) * Vector3.Dot(dritteV - a, quer) >= 0f)
                                {
                                    continue;
                                }
                                // geschlossen, wenn die Seitenflaeche der Stufe da ist oder 1 mm hinter der Kante (Seite der vorderen Flaeche)
                                // in der hinteren Ebene etwas liegt (Schutzstreifen)
                                var (va, vb) = (P((int)ix[(v.D * 3) + v.K]), P((int)ix[(v.D * 3) + ((v.K + 1) % 3)]));
                                var seite = Vector3.Normalize(quer) * MathF.Sign(Vector3.Dot(dritteV - a, quer)) * 1e-3f;
                                if (!Bedeckt(((a + b) / 2f + ((va + vb) / 2f)) / 2f, h.D) && !Bedeckt(((a + b) / 2f) + seite, h.D))
                                {
                                    stueck.Add((h.D, h.K, v.D));
                                }
                            }
                        }
                    }
            }
            ergebnis[s] = stueck;
        });
        foreach (var stueck in ergebnis)
        {
            aus.AddRange(stueck);
        }
        return aus;

        (Vector3, Vector3) Projektion(int d, int j)
        {
            var (p, q) = (P((int)ix[(d * 3) + j]), P((int)ix[(d * 3) + ((j + 1) % 3)]));
            return (p - (n[d] * Vector3.Dot(p, n[d])), q - (n[d] * Vector3.Dot(q, n[d])));
        }

        bool Bedeckt(Vector3 p, int ohneD)
        {
            foreach (var d in Naehe(p))
            {
                if (d == ohneD) { continue; }
                var (a, b, c) = (P((int)ix[d * 3]), P((int)ix[(d * 3) + 1]), P((int)ix[(d * 3) + 2]));
                if (MathF.Abs(Vector3.Dot(p - a, n[d])) > 2e-4f)
                {
                    continue;
                }
                var k = n[d];
                const float eps = -1e-7f;
                if (Vector3.Dot(Vector3.Cross(b - a, p - a), k) >= eps && Vector3.Dot(Vector3.Cross(c - b, p - b), k) >= eps && Vector3.Dot(Vector3.Cross(a - c, p - c), k) >= eps)
                {
                    return true;
                }
            }
            return false;
        }

        IEnumerable<int> Naehe(Vector3 p)
        {
            // mehrere Kerne: das Gitter nur einmal anlegen (unter Sperre), danach nur lesen
            if (Volatile.Read(ref gitter) is null)
            {
                lock (sperre)
                {
                    if (gitter is null)
                    {
                        Volatile.Write(ref gitter, GitterBauen());
                    }
                }
            }
            return gitter!.TryGetValue(Zelle(p), out var r) ? r : [];
        }

        Dictionary<(int, int, int), List<int>> GitterBauen()
        {
            var neu = new Dictionary<(int, int, int), List<int>>();
            for (var d = 0; d < dn; d++)
            {
                if (!gut[d]) { continue; }
                var (a, b, c) = (P((int)ix[d * 3]), P((int)ix[(d * 3) + 1]), P((int)ix[(d * 3) + 2]));
                var (z0, z1) = (Zelle(Vector3.Min(Vector3.Min(a, b), c)), Zelle(Vector3.Max(Vector3.Max(a, b), c)));
                if ((long)(z1.Item1 - z0.Item1 + 1) * (z1.Item2 - z0.Item2 + 1) * (z1.Item3 - z0.Item3 + 1) > 20000) { continue; }
                for (var x = z0.Item1; x <= z1.Item1; x++) for (var y = z0.Item2; y <= z1.Item2; y++) for (var z = z0.Item3; z <= z1.Item3; z++)
                { (neu.TryGetValue((x, y, z), out var l) ? l : neu[(x, y, z)] = []).Add(d); }
            }
            return neu;
        }

        (int, int, int) Zelle(Vector3 p) => ((int)MathF.Floor(p.X / 0.1f), (int)MathF.Floor(p.Y / 0.1f), (int)MathF.Floor(p.Z / 0.1f));
    }

    /// <summary>A 1.52.0 (P12-684): Rasterzelle als Schluessel mit schneller Streuung (statt Dreier-Tupel).</summary>
    private readonly record struct Z3(int X, int Y, int Z)
    {
        public bool Equals(Z3 o) => X == o.X && Y == o.Y && Z == o.Z;

        public override int GetHashCode() => (X * 73856093) ^ (Y * 19349663) ^ (Z * 83492791);
    }
}
