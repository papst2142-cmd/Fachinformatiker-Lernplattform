using System.Text.Json;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>
/// Zufall mit Startzahl, ohne Godot und ohne <see cref="Random"/> (dessen Folge darf sich zwischen .NET-Fassungen aendern): gleiche Startzahl =
/// gleicher Raum, auf jedem Geraet und in jeder Fassung (SplitMix64).
/// </summary>
public sealed class WachtZufall(ulong start)
{
    private ulong _s = start;

    public static WachtZufall Aus(params long[] teile)
    {
        var s = 0x9E3779B97F4A7C15UL;
        foreach (var t in teile) { s = Mischen(s ^ (ulong)t); }
        return new WachtZufall(s);
    }

    private static ulong Mischen(ulong z)
    {
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    public ulong Naechste() => Mischen(_s += 0x9E3779B97F4A7C15UL);

    /// <summary>Zahl in [0, 1).</summary>
    public double Bruch() => (Naechste() >> 11) * (1.0 / (1UL << 53));

    /// <summary>Ganze Zahl von <paramref name="von"/> bis <paramref name="bis"/> (beide eingeschlossen).</summary>
    public int Zahl(int von, int bis) => von + (int)(Naechste() % (ulong)(bis - von + 1));

    public T Wahl<T>(IReadOnlyList<T> liste) => liste[(int)(Naechste() % (ulong)liste.Count)];

    public bool Chance(double p) => Bruch() < p;
}

public enum WachtSeite { N, O, S, W }

public enum WachtRaumArt { Haupt, Kammer, Treppe, Boss }

/// <summary>Kosten des Bilds: Zeichenaufrufe und Dreiecke (Nicos Grenze 32 / 125 000 auf jeder Stufe, Weisung ARK-77).</summary>
public readonly record struct WachtKosten(int Aufrufe, int Dreiecke)
{
    public static WachtKosten operator +(WachtKosten a, WachtKosten b) => new(a.Aufrufe + b.Aufrufe, a.Dreiecke + b.Dreiecke);
}

/// <summary>
/// Was die Bausteine kosten (<c>daten/wacht_bausteine.json</c>): je benutzter Art Zeichenaufrufe (ein MultiMesh je Art, Schatten zaehlen mit),
/// je Stueck Dreiecke (Schatten mitgerechnet). Grund = was jeder Raum hat (Held, Laterne, Licht, Wirkungen). Geeicht an den wahren Netzen (--wacht-netzprobe).
/// Die Grenze 32 Aufrufe / 125 000 Dreiecke ist Nicos Grenzwert (26.12.2026, Weisung ARK-77): nie erhoehen.
/// </summary>
public sealed record WachtBausteine(WachtKosten Grenze, WachtKosten Grund, Dictionary<string, WachtBausteine.Teil> Teile)
{
    /// <summary>
    /// <c>AufrufeJeStueck</c>: Figuren (Aschling, Fresser, Boss) sind je Stueck ein eigenes Netz mit eigenem Schatten, kein MultiMesh. Gemessen in
    /// AR-10 (Raumprobe Vulkan und OpenGL): mit 9 Gegnern lag die Messung bis 5 Aufrufe ueber der alten Vorhersage (nur 1 je Art).
    /// </summary>
    public sealed record Teil(int Aufrufe, int Dreiecke, int AufrufeJeStueck = 0);

    public static WachtBausteine Lesen(string json) => WachtJson.Lesen<WachtBausteine>(json);

    /// <summary>Kosten einer Zaehlung (Art zu Anzahl); eine unbekannte Art ist ein Fehler, nie kostenlos.</summary>
    public WachtKosten Rechnen(IReadOnlyDictionary<string, int> anzahl)
    {
        var k = Grund;
        foreach (var (art, n) in anzahl)
        {
            if (n <= 0) { continue; }
            if (!Teile.TryGetValue(art, out var t)) { throw new InvalidOperationException("Baustein ohne Kosten: " + art); }
            k += new WachtKosten(t.Aufrufe + (t.AufrufeJeStueck * n), t.Dreiecke * n);
        }
        return k;
    }
}

/// <summary>Tuer an einer Randzelle; <c>Ziel</c> = Nummer des Raums dahinter im Dungeon (-1 = noch keiner).</summary>
public sealed record WachtTuer(int I, int J, WachtSeite Seite, int Ziel);

public sealed record WachtDing(string Art, int I, int J);

/// <summary>
/// Ein gewuerfelter Raum. Raster: eine Zelle = <see cref="Zelle"/> Meter, I nach rechts (Osten), J nach unten (Sueden), Zelle (0,0) liegt im
/// Nordwesten. <c>Boden</c>: begehbare Grundflaeche (ohne Saeulen, Gruben usw., die sperren erst <see cref="Gesperrt"/>).
/// </summary>
public sealed class WachtPlan
{
    public const float Zelle = 2;

    public required int Breite { get; init; }
    public required int Tiefe { get; init; }
    public required bool[,] Boden { get; init; }
    public required string Form { get; init; }
    public required string Ebene { get; init; }
    public required string Muster { get; init; }
    public required string Ausstattung { get; init; }
    public required string Licht { get; init; }
    public required string Name { get; init; }
    public required WachtRaumArt Art { get; init; }
    public required int Stufe { get; init; }

    /// <summary>Abschnitt des Raums aus seiner Stufe (0 Klosterruine, 1 Gruft, 2 Glutschlund): jeder Raum, nicht nur der Bossraum, traegt Stein
    /// und Licht seines Abschnitts (ARK-46 Fund 5, ARK-56 Fund 6).</summary>
    public int Abschnitt => AbschnittAus(Stufe);

    public static int AbschnittAus(int stufe) => Math.Clamp((stufe - 1) / 10, 0, 2);

    public List<WachtTuer> Tueren { get; } = [];
    public HashSet<(int I, int J)> Hoch { get; } = [];
    public HashSet<(int I, int J)> Grube { get; } = [];
    public List<(int I, int J)> Treppe { get; } = [];
    public List<(int I, int J, bool Kaputt)> Saeulen { get; } = [];
    public HashSet<(int I, int J)> Innenwand { get; } = [];
    public List<WachtDing> Dinge { get; } = [];
    public WachtKosten Kosten { get; set; }
    public int Versuch { get; set; }

    /// <summary>
    /// Woran man im selben Dungeon die Art eines Raums erkennt (ARK-26/AR-9: nie zweimal dieselbe): Form, Groessenklasse, Ebene, Saeulen,
    /// Ausstattung. Zwei Raeume mit gleicher Art saehen fuer den Spieler gleich aus, auch wenn Gegner und Schutt anders liegen.
    /// </summary>
    public string Signatur => $"{Art}|{Form}|{(Breite * Tiefe >= 70 ? "gross" : Breite * Tiefe >= 40 ? "mittel" : "klein")}|{Ebene}|{Muster}|{Ausstattung}";

    public bool Innen(int i, int j) => i >= 0 && j >= 0 && i < Breite && j < Tiefe && Boden[i, j];

    /// <summary>Hier kommt man nicht durch: ausserhalb, Saeule, Grube, Innenwand oder ein festes Ding (Feuerschale, Grab, Sarg, Regal, Altar).</summary>
    public bool Gesperrt(int i, int j) => !Innen(i, j) || Grube.Contains((i, j)) || Innenwand.Contains((i, j)) || Saeulen.Any(s => s.I == i && s.J == j)
        || Dinge.Any(d => d.I == i && d.J == j && WachtGenerator.Fest.Contains(d.Art));

    /// <summary>Alle Zellen, die man von der Eingangstuer erreicht (Podest nur ueber die Treppe).</summary>
    public HashSet<(int, int)> Erreichbar()
    {
        var start = (Tueren[0].I, Tueren[0].J);
        var gesehen = new HashSet<(int, int)> { start };
        var schlange = new Queue<(int I, int J)>([start]);
        while (schlange.Count > 0)
        {
            var (i, j) = schlange.Dequeue();
            foreach (var (di, dj) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) })
            {
                var (a, b) = (i + di, j + dj);
                if (Gesperrt(a, b) || gesehen.Contains((a, b))) { continue; }
                // auf das Podest und herunter nur ueber die Treppe
                // nur ueber die Suedkante der Treppe (unten liegt die Zelle suedlich davon), wie die Kaesten im Spiel
                if (Hoch.Contains((i, j)) != Hoch.Contains((a, b)) && !(Treppe.Contains((i, j)) && (a, b) == (i, j + 1)) && !(Treppe.Contains((a, b)) && (i, j) == (a, b + 1))) { continue; }
                gesehen.Add((a, b));
                schlange.Enqueue((a, b));
            }
        }
        return gesehen;
    }

    /// <summary>Wie oft jeder Baustein im Bild steht (fuer die Kosten).</summary>
    public Dictionary<string, int> Zaehlen()
    {
        var n = new Dictionary<string, int>();
        void Dazu(string art, int k = 1) => n[art] = n.GetValueOrDefault(art) + k;
        var boden = 0;
        var rand = 0;
        for (var i = 0; i < Breite; i++)
        {
            for (var j = 0; j < Tiefe; j++)
            {
                if (!Boden[i, j]) { continue; }
                boden++;
                foreach (var (di, dj) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) }) { if (!Innen(i + di, j + dj)) { rand++; } }
            }
        }
        Dazu("boden", boden);
        Dazu("mauer", rand - Tueren.Count);
        Dazu("tuer", Tueren.Count);
        Dazu("podest", Hoch.Count);
        Dazu("treppe", Treppe.Count);
        Dazu("grube", Grube.Count);
        Dazu("innenwand", Innenwand.Count);
        foreach (var s in Saeulen) { Dazu(s.Kaputt ? "saeule_kaputt" : "saeule"); }
        foreach (var d in Dinge) { Dazu(d.Art); }
        return n;
    }
}

/// <summary>Ein Dungeon: Raeume und wie sie verbunden sind. <c>Lage</c> (X nach Osten, Y nach Norden) nur fuer die Karte.</summary>
public sealed record WachtDungeon(int Abschnitt, int Nummer, int Schwierigkeit, string Titel, IReadOnlyList<WachtPlan> Raeume, IReadOnlyList<(int X, int Y)> Lage, IReadOnlyList<int> Hauptweg);

/// <summary>
/// Raum-Generator der Laternenwacht (Plan AR-9, Weisung ARK-26): wuerfelt aus Bausteinen nach Regeln und prueft, bevor etwas gebaut wird:
/// alles erreichbar, Grenze der Grafik ueber die Kosten der Bausteine, nie zweimal dieselbe Art im selben Dungeon, gleiche Startzahl = gleicher Raum.
/// Vorbild war der Entwurf in JavaScript (Teil 4), Kammern haben hier mehr Bausteine (Nischen, Regale, Saerge, Altar).
/// </summary>
public static class WachtGenerator
{
    /// <summary>Dinge, durch die man nicht geht.</summary>
    public static readonly HashSet<string> Fest = ["feuerschale", "grab", "sarg", "regal", "altar"];

    public static readonly string[] Abschnitte = ["Klosterruine", "Gruft", "Glutschlund"];
    public static readonly string[] Bosse = ["Der Glöckner", "Der Donnerfürst", "Der gefallene Engel"];

    private static readonly string[] Raumnamen = ["Kreuzgang", "Refektorium", "Kapitelsaal", "Krypta", "Sakristei", "Scriptorium", "Glockenstube", "Beinhaus", "Brunnenhof", "Dormitorium", "Kapelle", "Vorratsgewölbe"];
    private static readonly string[] Kammernamen = ["Zelle", "Nische", "Gruftkammer", "Bibliothek", "Schatzkammer", "Andachtsraum", "Kerker"];
    private static readonly string[] FormenGross = ["rechteck", "L", "kreuz", "apsis", "zweihallen", "kreuzgang", "T"];
    private static readonly string[] FormenKlein = ["rechteck", "L", "T", "nischen", "achteck", "gang"];
    private static readonly string[] Ausstattungen = ["leer", "regale", "saerge", "altar", "graeber"];
    private static readonly string[] Ebenen = ["flach", "podest", "podest", "grube"];
    private static readonly string[] Muster = ["reihen", "reihen", "verstreut", "keine", "ring"];
    private static readonly string[] Deko = ["schutt", "schutt", "gras", "kerzen", "feuerschale", "grab"];
    private static readonly string[] Lichter = ["feuer", "feuer", "mond", "seelen"];
    private static readonly string[] BossFormen = ["apsis", "kreuz", "achteck"];
    private static readonly string[] BossMuster = ["reihen", "ring", "keine"];

    /// <summary>
    /// Ein Raum. <paramref name="tueren"/>: erste = Eingang. <paramref name="verboten"/>: Arten, die es im Dungeon schon gibt. Wuerfelt neu, bis alle
    /// Regeln stimmen (hoechstens 200 Versuche, sonst Fehler: ein Raum, der nicht gebaut werden kann, darf nie still durchgehen).
    /// </summary>
    public static WachtPlan Raum(long startzahl, WachtRaumArt art, int stufe, IReadOnlyList<WachtSeite> tueren, WachtBausteine bausteine, IReadOnlySet<string>? verboten = null)
    {
        for (var v = 0; v < 200; v++)
        {
            var p = Bauen(WachtZufall.Aus(startzahl, v), art, stufe, tueren);
            if (p is null || verboten?.Contains(p.Signatur) == true) { continue; }
            p.Kosten = bausteine.Rechnen(p.Zaehlen());
            if (p.Kosten.Aufrufe > bausteine.Grenze.Aufrufe || p.Kosten.Dreiecke > bausteine.Grenze.Dreiecke) { continue; }
            p.Versuch = v;
            return p;
        }
        throw new InvalidOperationException($"kein gueltiger Raum fuer Startzahl {startzahl} ({art}, Stufe {stufe})");
    }

    private static WachtPlan? Bauen(WachtZufall z, WachtRaumArt art, int stufe, IReadOnlyList<WachtSeite> wuensche)
    {
        var klein = art == WachtRaumArt.Kammer;
        var gross = art == WachtRaumArt.Boss;
        var (w, d) = klein ? (z.Zahl(4, 7), z.Zahl(4, 6)) : gross ? (z.Zahl(11, 12), z.Zahl(9, 10)) : (z.Zahl(7, 12), z.Zahl(6, 9));
        // Bossraum je Abschnitt (ARK-46 Fund 5): Glockenstube der Klosterruine mit Saeulenreihen, Gruft als Kreuzgewoelbe mit Saeulenring und Saergen,
        // Glutschlund als Achteck ohne Saeulen um einen Glutspalt
        var abschnitt = WachtPlan.AbschnittAus(stufe);
        var form = gross ? BossFormen[abschnitt] : z.Wahl(klein ? FormenKlein : FormenGross);
        // ein Gang ist lang und schmal
        if (form == "gang") { (w, d) = z.Chance(0.5) ? (z.Zahl(7, 9), 3) : (3, z.Zahl(6, 8)); }
        var boden = new bool[w, d];
        for (var i = 0; i < w; i++) { for (var j = 0; j < d; j++) { boden[i, j] = true; } }
        void Loch(int i0, int j0, int i1, int j1)
        {
            for (var i = Math.Max(0, i0); i <= Math.Min(w - 1, i1); i++) { for (var j = Math.Max(0, j0); j <= Math.Min(d - 1, j1); j++) { boden[i, j] = false; } }
        }
        switch (form)
        {
            case "L":
                {
                    int a = Math.Max(2, (int)(w / 2.4)), b = Math.Max(2, (int)(d / 2.2));
                    switch (z.Zahl(0, 3)) { case 0: Loch(0, 0, a - 1, b - 1); break; case 1: Loch(w - a, 0, w - 1, b - 1); break; case 2: Loch(w - a, d - b, w - 1, d - 1); break; default: Loch(0, d - b, a - 1, d - 1); break; }
                    break;
                }
            case "kreuz":
                {
                    int a = Math.Max(2, (int)(w / 3.5)), b = Math.Max(2, (int)(d / 3.5));
                    Loch(0, 0, a - 1, b - 1); Loch(w - a, 0, w - 1, b - 1); Loch(0, d - b, a - 1, d - 1); Loch(w - a, d - b, w - 1, d - 1);
                    break;
                }
            case "T":
                {
                    var a = Math.Max(1, (w - 3) / 2);
                    var b = Math.Max(2, d / 2);
                    Loch(0, b, a - 1, d - 1); Loch(w - a, b, w - 1, d - 1);
                    break;
                }
            case "apsis":
                Loch(0, 0, 1, 0); Loch(w - 2, 0, w - 1, 0); Loch(0, 1, 0, 1); Loch(w - 1, 1, w - 1, 1);
                break;
            case "achteck":
                Loch(0, 0, 0, 0); Loch(w - 1, 0, w - 1, 0); Loch(0, d - 1, 0, d - 1); Loch(w - 1, d - 1, w - 1, d - 1);
                break;
            case "nischen":
                // Rechteck mit ausgesparten Ecken an der Nordwand: dort stehen spaeter Regale oder Saerge
                for (var i = 1; i < w - 1; i += 2) { boden[i, 0] = false; }
                break;
        }
        var p = new WachtPlan
        {
            Breite = w, Tiefe = d, Boden = boden, Form = form, Art = art, Stufe = stufe,
            Ebene = gross ? (abschnitt == 2 ? "grube" : "flach") : klein ? "flach" : z.Wahl(Ebenen),
            Muster = klein ? "keine" : form == "kreuzgang" ? "ring" : gross ? BossMuster[abschnitt] : z.Wahl(Muster),
            Ausstattung = klein ? z.Wahl(Ausstattungen) : "leer",
            Licht = z.Wahl(Lichter),
            Name = gross ? Bosse[WachtPlan.AbschnittAus(stufe)] : z.Wahl(klein ? Kammernamen : Raumnamen),
        };
        if (form == "zweihallen")
        {
            var mi = w / 2;
            for (var j = 0; j < d; j++) { if (j != d / 2 && j != (d / 2) - 1) { p.Innenwand.Add((mi, j)); } }
        }

        // Tueren: in der Mitte einer Wand, nie an einer Ecke, nie zwei nebeneinander
        var belegt = new HashSet<(int, int)>();
        foreach (var seite in wuensche)
        {
            var (di, dj) = Schritt(seite);
            var moeglich = new List<(int I, int J)>();
            for (var i = 0; i < w; i++)
            {
                for (var j = 0; j < d; j++)
                {
                    if (!p.Innen(i, j) || p.Innen(i + di, j + dj) || p.Innenwand.Contains((i, j))) { continue; }
                    // links und rechts entlang der Wand muss Boden sein (keine Ecke)
                    var (qi, qj) = (dj, di);
                    if (!p.Innen(i + qi, j + qj) || !p.Innen(i - qi, j - qj)) { continue; }
                    if (p.Tueren.Any(t => Math.Abs(t.I - i) + Math.Abs(t.J - j) < 3)) { continue; }
                    moeglich.Add((i, j));
                }
            }
            if (moeglich.Count == 0) { return null; }
            // moeglichst mittig, damit die Raeume auf der Karte gerade aneinander liegen
            moeglich.Sort((a, b) => Abstand(a, w, d, seite).CompareTo(Abstand(b, w, d, seite)));
            var (ti, tj) = moeglich[z.Zahl(0, Math.Min(2, moeglich.Count - 1))];
            p.Tueren.Add(new WachtTuer(ti, tj, seite, -1));
            belegt.Add((ti, tj));
            if (p.Innen(ti - di, tj - dj)) { belegt.Add((ti - di, tj - dj)); }
        }

        // Ebene: Podest mit Treppe oder Glutspalt
        if (p.Ebene != "flach")
        {
            int pw = z.Zahl(2, 3), pd = z.Zahl(2, 3), pi = z.Zahl(1, Math.Max(1, w - pw - 1)), pj = z.Zahl(1, Math.Max(1, d - pd - 1));
            for (var i = pi; i < pi + pw; i++)
            {
                for (var j = pj; j < pj + pd; j++)
                {
                    if (p.Innen(i, j) && !belegt.Contains((i, j)) && !p.Innenwand.Contains((i, j))) { (p.Ebene == "podest" ? p.Hoch : p.Grube).Add((i, j)); }
                }
            }
            if (p.Hoch.Count > 0)
            {
                var stufen = p.Hoch.Where(h => p.Innen(h.I, h.J + 1) && !p.Hoch.Contains((h.I, h.J + 1))).OrderBy(h => h).ToList();
                if (stufen.Count == 0) { return null; }
                p.Treppe.Add(z.Wahl(stufen));
            }
        }
        bool Frei((int I, int J) c) => p.Innen(c.I, c.J) && !belegt.Contains(c) && !p.Hoch.Contains(c) && !p.Grube.Contains(c) && !p.Innenwand.Contains(c);

        void Saeule(int i, int j, bool kaputt)
        {
            if (Frei((i, j))) { p.Saeulen.Add((i, j, kaputt)); belegt.Add((i, j)); }
        }
        switch (p.Muster)
        {
            case "reihen":
                for (var i = 1; i < w - 1; i += 2) { Saeule(i, 1, z.Chance(0.25)); Saeule(i, d - 2, z.Chance(0.25)); }
                break;
            case "ring":
                for (var k = 0; k < 8; k++)
                {
                    var a = k / 8.0 * Math.Tau;
                    Saeule((int)Math.Round(((w - 1) / 2.0) + (Math.Cos(a) * (w / 3.2))), (int)Math.Round(((d - 1) / 2.0) + (Math.Sin(a) * (d / 3.2))), z.Chance(0.2));
                }
                break;
            case "verstreut":
                for (var k = z.Zahl(3, 6); k > 0; k--) { Saeule(z.Zahl(0, w - 1), z.Zahl(0, d - 1), z.Chance(0.5)); }
                break;
        }

        // Inhalt nach Schwierigkeit (Stufe 1 bis 30)
        (int I, int J)? Platz(bool amRand = false, int tuerAbstand = 0)
        {
            for (var k = 0; k < 60; k++)
            {
                var c = (z.Zahl(0, w - 1), z.Zahl(0, d - 1));
                if (!Frei(c)) { continue; }
                // Gegner nie gleich an einer Tuer: man kommt durch jede herein
                if (p.Tueren.Any(t => Math.Abs(t.I - c.Item1) + Math.Abs(t.J - c.Item2) < tuerAbstand)) { continue; }
                if (amRand && new[] { (0, 1), (0, -1), (1, 0), (-1, 0) }.All(s => p.Innen(c.Item1 + s.Item1, c.Item2 + s.Item2))) { continue; }
                belegt.Add(c);
                return c;
            }
            return null;
        }
        void Dazu(string was, bool amRand = false, int tuerAbstand = 0)
        {
            if (Platz(amRand, tuerAbstand) is { } c) { p.Dinge.Add(new WachtDing(was, c.I, c.J)); }
        }
        if (klein)
        {
            // Kammer-Bausteine: die Ausstattung steht an der Wand
            var (ding, anzahl) = p.Ausstattung switch { "regale" => ("regal", z.Zahl(2, 4)), "saerge" => ("sarg", z.Zahl(1, 3)), "altar" => ("altar", 1), "graeber" => ("grab", z.Zahl(2, 3)), _ => ("", 0) };
            for (var k = 0; k < anzahl; k++) { Dazu(ding, true); }
            if (p.Ausstattung == "altar") { Dazu("kerzen"); Dazu("kerzen"); }
        }
        var gegner = gross ? 0 : klein ? z.Zahl(0, 2) : Math.Min(9, 2 + (int)(stufe * 0.35) + z.Zahl(0, 2));
        for (var k = 0; k < gegner; k++) { Dazu(stufe >= 4 && z.Chance(0.18) ? "fresser" : "aschling", tuerAbstand: 3); }
        if (klein || z.Chance(0.3)) { Dazu("truhe"); }
        // ARK-81 L2: jedes Podest hat einen Grund hinaufzusteigen, oben steht eine Truhe (nicht auf der Treppe); herunter geht es mit der Rolle
        if (p.Hoch.Where(h => !p.Treppe.Contains(h) && !belegt.Contains(h)).OrderBy(h => h).ToList() is { Count: > 0 } oben)
        {
            var c = z.Wahl(oben);
            belegt.Add(c);
            p.Dinge.Add(new WachtDing("truhe", c.I, c.J));
        }
        if (z.Chance(klein ? 0.7 : 0.4)) { Dazu("schnipsel"); }
        var fallen = klein || gross ? 0 : z.Zahl(0, Math.Min(3, 1 + (stufe / 4)));
        for (var k = 0; k < fallen; k++) { Dazu("stacheln"); }
        for (var k = z.Zahl(2, 5); k > 0; k--) { Dazu(z.Wahl(Deko)); }
        if (gross && abschnitt == 1)
        {
            // Gruft: Saerge an den Waenden, zwei Graeber im Boden
            for (var k = 0; k < 4; k++) { Dazu("sarg", true); }
            Dazu("grab"); Dazu("grab");
        }
        if (gross && abschnitt == 2) { for (var k = 0; k < 3; k++) { Dazu("feuerschale", true); } }
        if (gross) { Dazu("boss", tuerAbstand: 4); }
        // Treppe hinab: im Raum am Ende des Hauptwegs, beim Boss erst nach seinem Fall offen
        if (art is WachtRaumArt.Treppe or WachtRaumArt.Boss) { Dazu("abgang", tuerAbstand: 3); if (!p.Dinge.Any(x => x.Art == "abgang")) { return null; } }
        // Wachfeuer (Schritt 5): vor der Treppe hinab, dort staerkt man sich und nimmt Steine heraus
        if (art is WachtRaumArt.Treppe or WachtRaumArt.Boss) { Dazu("wachfeuer", tuerAbstand: 2); if (!p.Dinge.Any(x => x.Art == "wachfeuer")) { return null; } }

        // Pruefung: jede Tuer, jede Truhe, jeder Schnipsel erreichbar, und mehr als die Haelfte des Bodens begehbar
        var erreicht = p.Erreichbar();
        var flaeche = 0;
        for (var i = 0; i < w; i++) { for (var j = 0; j < d; j++) { if (p.Boden[i, j]) { flaeche++; } } }
        var ziele = p.Tueren.Select(t => (t.I, t.J)).Concat(p.Dinge.Where(x => x.Art is "truhe" or "schnipsel" or "boss" or "aschling" or "fresser" or "abgang" or "wachfeuer").Select(x => (x.I, x.J)));
        if (!ziele.All(erreicht.Contains) || erreicht.Count < flaeche * 0.55) { return null; }
        // Weisung ARK-81 L1: dazu mit der Spielflaeche des Helden pruefen (Truhen, Wachfeuer und Podestkanten sperren dort wie im Spiel), sonst neu wuerfeln
        if (WachtLaufweg.Fehlt(p, WachtLaufweg.HeldRadius + WachtLaufweg.Luft).Count > 0) { return null; }
        // ARK-81 L2: vom Podest muss man irgendwo frei hinunterrollen koennen
        if (p.Hoch.Count == 0) { return p; }
        var flaecheAus = WachtRaum.AusPlan(p, 0);
        // und jeder Sprung endet dort, wo man auch zu Fuss wieder wegkommt
        return WachtLaufweg.Landungen(flaecheAus, WachtLaufweg.HeldRadius).Any() && WachtLaufweg.OhneRueckweg(flaecheAus, WachtLaufweg.HeldRadius).Count == 0 ? p : null;
    }

    private static int Abstand((int I, int J) c, int w, int d, WachtSeite seite) =>
        seite is WachtSeite.N or WachtSeite.S ? Math.Abs((2 * c.I) - (w - 1)) : Math.Abs((2 * c.J) - (d - 1));

    public static (int I, int J) Schritt(WachtSeite s) => s switch { WachtSeite.N => (0, -1), WachtSeite.S => (0, 1), WachtSeite.O => (1, 0), _ => (-1, 0) };

    public static WachtSeite Gegenueber(WachtSeite s) => s switch { WachtSeite.N => WachtSeite.S, WachtSeite.S => WachtSeite.N, WachtSeite.O => WachtSeite.W, _ => WachtSeite.O };

    /// <summary>
    /// Ein Dungeon (Plan AR-9): Hauptweg 6 bis 7 Raeume nach Norden, 4 bis 5 Abzweige nach Westen oder Osten, am Ende die Treppe, in Dungeon 10
    /// der Boss. Schwierigkeit = Abschnitt * 10 + Nummer (1 bis 30). Keine Art zweimal.
    /// </summary>
    public static WachtDungeon Dungeon(long startzahl, int abschnitt, int nummer, WachtBausteine bausteine)
    {
        var z = WachtZufall.Aus(startzahl, abschnitt, nummer, 7919);
        var stufe = (abschnitt * 10) + nummer;
        var haupt = z.Zahl(6, 7);
        var lage = new List<(int X, int Y)>();
        var von = new List<int>();
        var arten = new List<WachtRaumArt>();
        for (var k = 0; k < haupt; k++)
        {
            lage.Add((0, k));
            von.Add(k - 1);
            arten.Add(k == haupt - 1 ? (nummer == 10 ? WachtRaumArt.Boss : WachtRaumArt.Treppe) : WachtRaumArt.Haupt);
        }
        var abzweige = z.Zahl(4, 5);
        for (var a = 0; a < abzweige; a++)
        {
            for (var t = 0; t < 40; t++)
            {
                var bei = z.Zahl(1, haupt - 2);
                var x = z.Chance(0.5) ? -1 : 1;
                // zweite Kammer hinter einer Kammer, wenn neben dem Hauptweg schon alles belegt ist
                var tiefer = lage.Contains((x, bei)) ? x * 2 : x;
                if (lage.Contains((tiefer, bei))) { continue; }
                lage.Add((tiefer, bei));
                von.Add(tiefer == x ? bei : lage.IndexOf((x, bei)));
                arten.Add(WachtRaumArt.Kammer);
                break;
            }
        }
        if (lage.Count < haupt + 4) { throw new InvalidOperationException("Dungeon ohne genug Abzweige: " + startzahl); }

        // Tueren je Raum: Eingang zuerst (zum Vorgaenger), dann die Ausgaenge
        var raeume = new List<WachtPlan>();
        var schon = new HashSet<string>();
        for (var r = 0; r < lage.Count; r++)
        {
            var seiten = new List<WachtSeite>();
            var nach = new List<int>();
            if (von[r] >= 0) { seiten.Add(Richtung(lage[r], lage[von[r]])); nach.Add(von[r]); }
            else { seiten.Add(WachtSeite.S); nach.Add(-1); }
            for (var k = 0; k < lage.Count; k++)
            {
                if (von[k] == r) { seiten.Add(Richtung(lage[r], lage[k])); nach.Add(k); }
            }
            var p = Raum(startzahl * 1009 + (abschnitt * 101) + (nummer * 13) + r, arten[r], stufe, seiten, bausteine, schon);
            schon.Add(p.Signatur);
            for (var t = 0; t < p.Tueren.Count; t++) { p.Tueren[t] = p.Tueren[t] with { Ziel = nach[t] }; }
            raeume.Add(p);
        }
        var titel = Titel[(int)(z.Naechste() % (ulong)Titel.Length)];
        return new WachtDungeon(abschnitt, nummer, stufe, titel, raeume, lage, [.. Enumerable.Range(0, haupt)]);
    }

    private static readonly string[] Titel = ["Die verriegelten Tore", "Das stille Refektorium", "Unter den Glocken", "Die Asche der Brüder", "Der kalte Kreuzgang", "Die verlorene Wache", "Hinter dem Lettner", "Das letzte Gebet", "Die Kammern der Schweigenden", "Der Weg zum Turm"];

    private static WachtSeite Richtung((int X, int Y) von, (int X, int Y) nach) =>
        nach.Y > von.Y ? WachtSeite.N : nach.Y < von.Y ? WachtSeite.S : nach.X > von.X ? WachtSeite.O : WachtSeite.W;
}
