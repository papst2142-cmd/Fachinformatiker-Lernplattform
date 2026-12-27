using Lernplattform.GodotSpiel.Arkade.SideScroller;
using Lichtleiter.Werkzeug;

namespace Lichtleiter.Pruefung;

/// <summary>Prueft, was ueber einen einzelnen Abschnitt hinausgeht: Ausbauteile, die ganze Reise und die Endlosfahrt.</summary>
public sealed class Reiseprobe(string ordner, IReadOnlyList<Abschnitt> missionen, Action<string, bool, string> pruefe)
{
    private readonly Ausbau _ausbau = new(File.ReadAllText(Path.Combine(ordner, "ausbau.json")), File.ReadAllText(Path.Combine(ordner, "werte.json")));
    private readonly Werte _ohne = Werte.Lesen(File.ReadAllText(Path.Combine(ordner, "werte.json")));

    private static Regeln Spiele(Abschnitt a, Werte w, bool ruhig, int reaktion = 15, (int, int)? mit = null)
    {
        var r = new Regeln(a, w, ruhig, mit);
        var bot = new Automatik(reaktion);
        while (r.Ausgang == Ausgang.Laeuft)
        {
            r.Schritt(bot.Naechste(r));
        }
        return r;
    }

    public void Teile()
    {
        pruefe("Ausbau: 15 Teile, jedes aendert etwas", _ausbau.Teile.Count == 15 && _ausbau.Teile.All(t => _ausbau.Werte([t]) != _ohne), $"{_ausbau.Teile.Count} Teile");
        pruefe("Ausbau: ohne Teile gelten genau die Zahlen des Pakets", _ausbau.Werte([]) == _ohne, "ja");
        var alle = _ausbau.Werte(_ausbau.Teile);
        pruefe("Ausbau: alle zusammen bleiben spielbar", alle is { KrabbeTreffer: > 0, GliedTreffer: > 0, KrabbeSchnitte: > 0, Balken: 6, Notflicken: 1, FlickDauer: > 0.5f }, $"Krabbe {alle.KrabbeTreffer} Treffer, Flicken {alle.FlickDauer:0.00} s");
        var beide = _ausbau.Werte([.. _ausbau.Teile, .. _ausbau.Teile]);
        pruefe("Ausbau: alle in zweiter Stufe bleiben spielbar, jede zweite Stufe aendert noch etwas", beide is { KrabbeTreffer: > 0, GliedTreffer: > 0, BimsTreffer: > 0, KrabbeSchnitte: > 0, Balken: 7, Notflicken: 2, FlickDauer: > 0.4f }
            && _ausbau.Teile.All(t => _ausbau.Werte([t, t]) != _ausbau.Werte([t])), $"Krabbe {beide.KrabbeTreffer} Treffer, Flicken {beide.FlickDauer:0.00} s, Balken {beide.Balken}");
        var (falsch, angebote) = (0, 0);
        var gesehen = new HashSet<string>();
        for (var s = 0; s < 2000; s++)
        {
            var z = new Random(s);
            var lauf = new Lauf { Zufall = z.Next() };
            for (var n = 2; n <= Reise.Stationen; n++)
            {
                lauf = lauf with { Nummer = n, Waehlen = true };
                var a = _ausbau.Angebot(lauf.Teile, missionen.Where(m => m.Nummer >= n), n, lauf.Wuerfel);
                var nochmal = _ausbau.Angebot(lauf.Teile, missionen.Where(m => m.Nummer >= n), n, lauf.Wuerfel);
                // bis 10 nur neue Teile, ab 11 auch die zweite Stufe, nie eine dritte
                var stufe = n >= Ausbau.ZweiteStufeAb ? 2 : 1;
                // drei Teile, nur wenn weniger frei sind (ganz am Ende der Reise), alle freien
                var frei = _ausbau.Teile.Count(t => lauf.Teile.Count(k => k == t.Kennung) < stufe);
                falsch += a.Count == Math.Min(3, frei) && a.Count > 0 && a.Distinct().Count() == a.Count && a.All(t => lauf.Teile.Count(k => k == t.Kennung) < stufe) && a.SequenceEqual(nochmal) ? 0 : 1;
                angebote++;
                gesehen.UnionWith(a.Select(t => (Ausbau.IstZweite(lauf.Teile, t) ? "2:" : "") + t.Kennung));
                lauf = lauf.Mit(a[z.Next(a.Count)]);
            }
            var zurueck = Lauf.Lesen(lauf.Schreiben());
            falsch += zurueck with { Teile = lauf.Teile } == lauf && zurueck.Teile.SequenceEqual(lauf.Teile) ? 0 : 1;
        }
        pruefe("Ausbau: vor jedem Abschnitt drei Teile zur Wahl, bis 10 nur neue, ab 11 auch zweite Stufe, nie dritte, Speichern verliert nichts", falsch == 0 && gesehen.Count == 30, $"{angebote} Angebote, {gesehen.Count} verschiedene Teile und Stufen, {falsch} falsch");
        // Punkte der ganzen Reise (Weisung ARK-85): ein Abschnitt zaehlt nur einmal, noch einmal gefahren zaehlt der bessere Versuch; die Zeit laeuft immer weiter
        var fahrt = new Lauf { Start = 1 }.Geschafft(1, 100, 3000).Geschafft(1, 100, 2500).Geschafft(1, 100, 3400) with { Nummer = 2 };
        var weiter = Lauf.Lesen(fahrt.Schreiben()).Geschafft(2, 50, 1000);
        pruefe("Reise: Punkte zaehlen je Abschnitt einmal (der beste Versuch), Zeit mit allen Versuchen, Speichern behaelt beides", fahrt is { Punkte: 3400, Zeit: 300 } && weiter is { Punkte: 4400, Zeit: 350, Start: 1 },
            $"{weiter.Punkte} Punkte, {weiter.Zeit} s");
        // ein Stand aus der Zeit mit zehn Abschnitten (Nicos Reise) liest sich unveraendert
        var alt = Lauf.Lesen("""{"ruhig":true,"nummer":7,"teile":["langer_arm","reservebalken","koeder","isolierung","breiter_schall","schnellflicker"],"zufall":123456789,"waehlen":true}""");
        pruefe("Reise: ein Spielstand im Format vor ARK-23 laedt unveraendert", alt is { Ruhig: true, Nummer: 7, Zufall: 123456789, Waehlen: true } && alt.Teile.Count == 6 && _ausbau.Zu(alt.Teile).Count == 6 && Lauf.Lesen(alt.Schreiben()) is { Nummer: 7 },
            alt.Schreiben());
        var falschNummer = new[] { 0, 31 }.Count(n => { try { Lauf.Lesen($$"""{"nummer":{{n}}}"""); return true; } catch (InvalidDataException) { return false; } });
        pruefe("Reise: Abschnitte 1 bis 30 lesbar, 0 und 31 nicht", falschNummer == 0 && Lauf.Lesen("""{"nummer":30}""").Nummer == 30, $"{falschNummer} falsch gelesen");
    }

    /// <summary>Ganze Reisen mit zufaellig gewaehlten Teilen: jeder Abschnitt muss zu schaffen sein, und die Teile muessen im Mittel helfen.</summary>
    public void GanzeReise()
    {
        foreach (var (ruhig, reaktion) in new[] { (true, 30), (false, 20) })
        {
            var laeufe = Enumerable.Range(0, 6).AsParallel().WithDegreeOfParallelism(Environment.ProcessorCount).Select(s =>
            {
                var z = new Random(s);
                var lauf = new Lauf { Ruhig = ruhig, Zufall = z.Next() };
                var (verloren, balken, ohne) = (new List<string>(), 0, 0);
                for (var n = 1; n <= Reise.Stationen; n++)
                {
                    var a = missionen.First(m => m.Nummer == n);
                    if (n > 1)
                    {
                        var angebot = _ausbau.Angebot(lauf.Teile, missionen.Where(m => m.Nummer >= n), n, (lauf with { Nummer = n }).Wuerfel);
                        lauf = (lauf with { Nummer = n }).Mit(angebot[z.Next(angebot.Count)]);
                    }
                    var r = Spiele(a, _ausbau.Werte(_ausbau.Zu(lauf.Teile)), ruhig, reaktion);
                    balken += r.Punkte;
                    ohne += Spiele(a, _ohne, ruhig, reaktion).Punkte;
                    if (r.Ausgang != Ausgang.Geschafft)
                    {
                        verloren.Add($"{a.Name} mit {string.Join(",", lauf.Teile)}");
                    }
                }
                return (verloren, balken, ohne);
            }).ToList();
            pruefe($"Reise: {(ruhig ? "Ruhig" : "Normal")}, sechs ganze Reisen mit zufaelligen Teilen gelingen, {reaktion / 60.0:0.00} s Reaktion", laeufe.All(l => l.verloren.Count == 0), string.Join("; ", laeufe.SelectMany(l => l.verloren).DefaultIfEmpty("60 Abschnitte geschafft")));
            pruefe($"Reise: {(ruhig ? "Ruhig" : "Normal")}, mit Teilen kommt mehr heraus als ohne", laeufe.Sum(l => l.balken) > laeufe.Sum(l => l.ohne), $"{laeufe.Sum(l => l.balken) / 6} statt {laeufe.Sum(l => l.ohne) / 6} Punkte je Reise");
        }
    }

    /// <summary>Jedes Teil einzeln ueber alle Abschnitte und vier Reaktionszeiten, damit nicht ein gluecklicher Lauf entscheidet.</summary>
    public void EinzelneTeile()
    {
        int[] reaktionen = [15, 20, 25, 30];
        // flach ueber alle Teile, Abschnitte und Reaktionen verteilt, sonst wartet alles auf das langsamste Teil
        var teile = _ausbau.Teile.Select(t => (t.Name, Werte: _ausbau.Werte([t]))).Prepend((Name: "", Werte: _ohne)).ToList();
        var flach = teile.SelectMany((t, i) => missionen.SelectMany(a => reaktionen.Select(k => (i, a, k)))).AsParallel().AsOrdered()
            .Select(x => (x.i, Reaktion: x.k, R: Spiele(x.a, teile[x.i].Werte, false, x.k))).ToList();
        var spiele = teile.Select((t, i) => (t.Name, Ergebnis: flach.Where(f => f.i == i).Select(f => (f.Reaktion, f.R)).ToList())).ToList();
        var schwach = spiele.SelectMany(t => t.Ergebnis.Where(e => e.Reaktion == 15 && e.R.Ausgang != Ausgang.Geschafft).Select(e => $"{t.Name} in {e.R.Abschnitt.Name}")).ToList();
        pruefe("Reise: kein einzelnes Teil macht einen Abschnitt unschaffbar", schwach.Count == 0, string.Join("; ", schwach.DefaultIfEmpty($"{spiele.Count * missionen.Count} Spiele mit 0,25 s Reaktion")));
        var punkte = spiele.Select(t => (t.Name, Summe: t.Ergebnis.Sum(e => e.R.Punkte))).ToList();
        pruefe("Reise: kein Teil schadet im Mittel", punkte.Skip(1).All(t => t.Summe > punkte[0].Summe * 0.985f), string.Join(", ", punkte.Skip(1).Select(t => $"{t.Name} {(100f * t.Summe / punkte[0].Summe) - 100:+0.0;-0.0;0} %")));
    }

    /// <summary>Mit allen 29 Teilen (alle 15, 14 davon in zweiter Stufe) sind die Abschnitte 21 bis 30 nicht geschenkt: wer nichts tut, verliert weiter.</summary>
    public void VollAusgebaut()
    {
        var voll = _ausbau.Werte([.. _ausbau.Teile, .. _ausbau.Teile.Skip(1)]);
        var spaet = missionen.Where(m => m.Nummer > 2 * Reise.JeMeer).ToList();
        var ergebnis = spaet.AsParallel().AsOrdered().Select(a => (a.Name, Tut: Spiele(a, voll, false, 20).Ausgang, Nichts: Nichts(a, voll))).ToList();
        pruefe("Ausbau: mit allen 29 Teilen gelingen 21 bis 30, und wer nichts tut, verliert dort weiter", ergebnis.All(e => e.Tut == Ausgang.Geschafft && e.Nichts == Ausgang.Verloren),
            string.Join(", ", ergebnis.Select(e => $"{e.Name} {e.Tut}/{e.Nichts}")));

        static Ausgang Nichts(Abschnitt a, Werte w)
        {
            var r = new Regeln(a, w, true);
            while (r.Ausgang == Ausgang.Laeuft)
            {
                r.Schritt(default);
            }
            return r.Ausgang;
        }
    }

    public void Endlosfahrt()
    {
        // jede Etappe ist fuer sich gueltig und mit vollen Balken zu schaffen, solange das Tempo noch niedrig ist
        var (falsch, landschaften) = (new List<string>(), new HashSet<int>());
        for (var s = 0; s < 40; s++)
        {
            for (var n = 1; n <= 20; n++)
            {
                var a = Reise.Etappe(missionen, n, s);
                landschaften.Add(a.Nummer);
                if (a.Vorkommen.Count(v => v.Art is "bruch" or "anker" or "knaeuel") < 1 || a.Vorkommen.Any(v => v.Meter < 0 || v.Meter > a.Laenge) || a.Laenge < 80)
                {
                    falsch.Add($"{s}/{n} {a.Name}");
                }
            }
            if (Enumerable.Range(1, 10).Select(n => Reise.Etappe(missionen, n, s).Nummer).Distinct().Count() != 10)
            {
                falsch.Add($"{s}: nicht alle Landschaften");
            }
        }
        pruefe("Endlosfahrt: je zehn Etappen kommen durch alle Landschaften", falsch.Count == 0 && landschaften.Count == 10, falsch.Count == 0 ? "800 Etappen" : string.Join("; ", falsch.Take(5)));
        // nach 30: alle 26 Landschaften ohne die vier Bosse, je eine Folge durch alle
        var spaet = Reise.Landschaften(missionen, Reise.Stationen);
        var ohneBoss = Enumerable.Range(0, 20).All(s => Enumerable.Range(1, spaet.Length).Select(n => Reise.Etappe(missionen, n, s, Reise.Stationen)).Select(a => a.Nummer).Distinct().Count() == spaet.Length
            && Enumerable.Range(1, 60).All(n => Reise.Etappe(missionen, n, s, Reise.Stationen).Vorkommen.All(v => v.Art != "boss")));
        var bis15 = Reise.Landschaften(missionen, 15);
        pruefe("Endlosfahrt: sie nimmt jede erreichte Landschaft auf, ohne Bosse", ohneBoss && spaet.Length == 26 && bis15.Length == 14 && bis15.Max() == 14, $"bis 30: {spaet.Length}, bis 15: {bis15.Length} Landschaften");
        var einzeln = Enumerable.Range(0, 12).AsParallel().SelectMany(s => Enumerable.Range(1, 8).Select(n => (s, n, R: Spiele(Reise.Etappe(missionen, n, s), _ohne, true)))).Where(x => x.R.Ausgang != Ausgang.Geschafft).Select(x => $"{x.s}/{x.n} {x.R.Abschnitt.Name}").ToList();
        pruefe("Endlosfahrt: jede der ersten acht Etappen ist mit vollen Balken zu schaffen, auch ohne Teile", einzeln.Count == 0, string.Join("; ", einzeln.DefaultIfEmpty("96 Etappen")));
        foreach (var reaktion in new[] { 15, 30 })
        {
            var weit = Enumerable.Range(0, 12).AsParallel().Select(s => Fahren(s, reaktion)).OrderBy(x => x.Etappen).ToList();
            pruefe($"Endlosfahrt: {reaktion / 60.0:0.00} s Reaktion, sie dauert eine Weile und endet doch", weit[0].Etappen >= 2 && weit[^1].Etappen < 100, $"Etappen {string.Join(" ", weit.Select(x => x.Etappen))}, Punkte bis {weit.Max(x => x.Punkte)}");
        }
    }

    private (int Etappen, int Punkte) Fahren(int zufall, int reaktion)
    {
        var lauf = new Lauf { Zufall = zufall };
        (int Balken, int Punkte)? mit = null;
        for (var n = 1; ; n++)
        {
            var r = Spiele(Reise.Etappe(missionen, n, zufall), _ausbau.Werte(_ausbau.Zu(lauf.Teile)), true, reaktion, mit);
            if (r.Ausgang == Ausgang.Verloren || n >= 200)
            {
                return (n - 1, r.Punkte);
            }
            mit = (r.Balken, r.Punkte);
            if (_ausbau.Angebot(lauf.Teile, missionen, 1, unchecked((zufall * 31) + n)) is { Count: > 0 } a)
            {
                lauf = lauf.Mit(a[0]);
                mit = (a[0].Kennung == "reservebalken" ? r.Balken + 1 : r.Balken, r.Punkte);
            }
        }
    }
}
