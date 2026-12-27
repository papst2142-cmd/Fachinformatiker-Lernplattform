using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Core.Spiel;

/// <summary>Warum eine Aktion in der Stadt nicht geht (Ok = sie geht). Die Texte dazu kommt erst mit der Oberflaeche.</summary>
public enum StadtGrund
{
    Ok,
    KeinProfil,        // noch keine Spielfigur
    Unbekannt,         // diesen Ort gibt es nicht
    Gesperrt,          // der Ort ist noch nicht auf der Karte (frei)
    SchonDa,           // die Figur steht schon dort
    KeinWeg,           // kein Weg auf dem Raster
    Abend,             // bis A 0.20.0: abends nur noch heimgehen (seit W10 nicht mehr erzeugt)
    Geschlossen,       // der Ort hat gerade zu
    OeffnetNichtMehr,  // zu, und er oeffnet heute nicht mehr vor dem Abend
    NichtGeschlossen,  // Warten geht nur vor einem geschlossenen Ort
    NichtAmBahnhof,    // Welle A 0.88.0: der Zug faehrt nur vom Bahnhof
    AndereStadt,       // Welle A 0.88.0: die Figur ist in einer anderen Stadt (Paket-Stadt), hier geht kein Schritt
}

/// <summary>Ergebnis einer Aktion in der Stadt; bei Ok das geschriebene Ereignis (Art, Daten).</summary>
public sealed record StadtErgebnis(StadtGrund Grund, string? Art = null, PyObjekt? Daten = null)
{
    public bool Ok => Grund == StadtGrund.Ok;
}

/// <summary>Wo die Figur heute steht und wie spaet es ist (Spielminuten ab Mitternacht).</summary>
public sealed record StadtStand(long Tag, string Ort, long Uhr);

/// <summary>Ein Weg auf dem Stadt-Raster: die Zellen von Tuer zu Tuer (Schritte = Zellen - 1).</summary>
public sealed record StadtWeg(IReadOnlyList<(long X, long Y)> Zellen)
{
    public long Schritte => Zellen.Count - 1;
}

/// <summary>
/// Phase 7, Weisung P7-6 (Plan Phase 7 W4/W7, Frage 2a): die begehbare Stadt als Kern ohne Darstellung.
/// Aus <c>inhalte/spiel/orte.json</c> (unveraendert wie Python 0.63.2) und
/// <c>inhalte_csharp/spiel/stadt.json</c> (nur C#-Linie): Raster aus Strassen und Fusswegen, Wegsuche
/// (Breitensuche von Tuer zu Tuer), Tagesuhr in Spielschritten (nie die echte Uhr), Oeffnungszeiten je
/// Ort und die neuen Orte Moebelhaus und Elektromarkt.
/// Die Stadt wirkt nur ueber neue, angehaengte Ereignisse (<see cref="Gegangen"/>,
/// <see cref="Gewartet"/>, seit P7-10 Nachtrag 1 <see cref="Gelaufen"/>); der Spielstand des alten Spiels (Tickets, Bewertung, Geld, Arbeitstag,
/// Fingerabdruck f2b59ce8) bleibt davon unberuehrt. Wann ein Ort auf der Karte ist und wie er heisst,
/// rechnet <see cref="OrtFrei"/> und <see cref="Orte"/> wie Python (place_unlocked, map_places,
/// Vergleichswerte G48 Teil Stadt).
/// Regeln der Tagesuhr: Jeder Arbeitstag beginnt zu Hause um <see cref="Beginn"/>. Ein Weg kostet
/// Minuten nach der <see cref="Gehuhr"/> (seit A 1.58.0 13 je 105 Schritte ohne Drift, Weisung P12-747; bis dahin
/// Schritte mal <see cref="MinutenJeSchritt"/>). Seit W10 (Weisung P8-34, Nico 2c) geht jeder Weg auch abends
/// weiter; um <see cref="UhrSteht"/> (23:00) bleibt die Uhr stehen (Minuten eines Wegs werden darauf gekappt),
/// bis die Figur zu Hause schlafen geht. Betreten geht nur, solange der Ort offen ist; vor einem Ort, der heute
/// noch (bis zum <see cref="Abend"/>) oeffnet, kann man bis zur Oeffnung warten.
/// </summary>
public sealed partial class Stadt : Probe.IStadtSicht
{
    /// <summary>Ereignis: ein Weg in der Stadt {"tag", "von", "nach", "schritte", "minuten"}.</summary>
    public const string Gegangen = "stadt_gegangen";

    /// <summary>Ereignis: vor einem geschlossenen Ort bis zur Oeffnung gewartet {"tag", "ort", "minuten"}.</summary>
    public const string Gewartet = "stadt_gewartet";

    /// <summary>
    /// Ereignis: frei in der Stadt gegangen, ohne an einem anderen Ort anzukommen
    /// {"tag", "ort", "schritte", "minuten"} (Weisung P7-10 Nachtrag 1, Wunsch 3). Der Ort bleibt der
    /// zuletzt erreichte, nur die Uhr laeuft weiter.
    /// </summary>
    public const string Gelaufen = "stadt_gelaufen";

    /// <summary>Minuten eines Tages; laenger dauert kein Weg und kein Warten.</summary>
    public const long TagMinuten = 1440;

    private static readonly (long X, long Y)[] Nachbarn = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    private readonly HashSet<(long, long)> begehbar = [];
    private readonly Dictionary<string, (long, long)> tueren = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (long Auf, long Zu)> zeiten = new(StringComparer.Ordinal);

    public Stadt(PyObjekt inhalt, PyObjekt stadt)
    {
        Inhalt = inhalt;
        Daten = stadt;
        var raster = Objekt(stadt["raster"]);
        Zelle = Py.F(raster["zelle"]);
        var radius = Py.F(raster["breite"]) / 2;
        var uhr = Objekt(stadt["uhr"]);
        Beginn = Py.Int(uhr["beginn"]);
        Abend = Py.Int(uhr["abend"]);
        MinutenJeSchritt = Py.Int(uhr["minuten_je_schritt"]);
        // Welle A 1.58.0 (Weisung P12-747): Nenner der Gehuhr; fehlt er (alle Fassungen bis 6), gilt 1 wie bisher
        SchritteJeMinuten = Py.Hat(uhr, SchritteJeMinutenSchluessel) ? Py.Int(uhr[SchritteJeMinutenSchluessel]) : 1;
        Gehuhr = new Gehuhr(MinutenJeSchritt, SchritteJeMinuten);
        Heim = Py.Str(uhr["heim"]);
        var karte = Objekt(inhalt["orte"]);
        var welt = Objekt(karte["welt"]);
        Breite = checked((long)Math.Ceiling(Py.F(welt["breite"]) / Zelle));
        Hoehe = checked((long)Math.Ceiling(Py.F(welt["hoehe"]) / Zelle));
        Regeln = [.. ListeOderLeer(karte, "orte").Select(Objekt), .. ListeOderLeer(stadt, "neue_orte").Select(Objekt)];

        var strecken = new List<((double, double), (double, double))>();
        void Linie(object? punkte)
        {
            var p = Liste(punkte).Select(Punkt).ToList();
            for (var i = 0; i + 1 < p.Count; i++)
            {
                strecken.Add((p[i], p[i + 1]));
            }
        }
        foreach (var teil in ListeOderLeer(welt, "landschaft").Select(Objekt).Where(t => Py.Gleich(t["typ"], "strasse")))
        {
            Linie(teil["punkte"]);
        }
        Zugaenge = ZugaengeMit(stadt);
        foreach (var (id, zugang) in Zugaenge)
        {
            var z = Objekt(zugang);
            Linie(z["weg"]);
            var (x, y) = Punkt(z["tuer"]);
            tueren[id] = ZelleBei(x, y);
        }
        // Welle A 0.70.0 (Weisung P12-221 Punkt 4, Fund): die Fusswege aus dem Werkzeug (stadtdaten.fusswege, seit A 0.48.0)
        // gehoeren zum Weg-Raster wie die Zugangswege; vorher lief die Figur sie im 3D-Bild, die Uhr rechnete aber den Umweg
        // ueber die Strassen. Fassung 0 hat keine Fusswege, darum gleich. Gegenprobe FusswegeAltFuerTests.
        if (!FusswegeAlt.Value)
        {
            foreach (var f in Probe.Fusswege.Alle(stadt))
            {
                for (var i = 0; i + 1 < f.Punkte.Count; i++)
                {
                    strecken.Add(((f.Punkte[i].X, f.Punkte[i].Y), (f.Punkte[i + 1].X, f.Punkte[i + 1].Y)));
                }
            }
        }
        if (BegehbarAlt.Value)
        {
            for (long i = 0; i < Breite; i = checked(i + 1))
            {
                for (long j = 0; j < Hoehe; j = checked(j + 1))
                {
                    var mitte = ((i + 0.5) * Zelle, (j + 0.5) * Zelle);
                    if (strecken.Any(s => Abstand(mitte, s.Item1, s.Item2) <= radius))
                    {
                        begehbar.Add((i, j));
                    }
                }
            }
        }
        else
        {
            BegehbarFuellen(strecken, radius);
        }
        foreach (var (id, wert) in Objekt(stadt["oeffnungszeiten"]))
        {
            var paar = Liste(wert);
            zeiten[id] = (Py.Int(paar[0]), Py.Int(paar[1]));
        }
    }

    /// <summary>
    /// Welle A 0.83.0 (Weisung P12-282, Pruefung der Testkarte im Werkzeug): begehbare Zellen wie bisher (Mitte der Zelle
    /// hoechstens <paramref name="radius"/> von einer Strecke), aber jede Zelle prueft nur die Strecken, deren Rahmen plus
    /// Radius sie beruehrt (vorher jede Zelle gegen jede Strecke: auf 256 × 256 rund 9 s). Dieselbe Abstandsrechnung, dieselbe
    /// Reihenfolge der Zellen (Spalte fuer Spalte): gleiche Menge in gleicher Reihenfolge. Gegenprobe <see cref="BegehbarAltFuerTests"/>.
    /// </summary>
    private void BegehbarFuellen(List<((double, double), (double, double))> strecken, double radius)
    {
        if (Breite <= 0 || Hoehe <= 0)
        {
            return;
        }
        var je = new List<int>?[checked(Breite * Hoehe)];
        for (var n = 0; n < strecken.Count; n++)
        {
            var ((ax, ay), (bx, by)) = strecken[n];
            // Zellen, deren Mitte im Rahmen der Strecke plus Radius liegen kann (eine Zelle Zugabe je Seite gegen Rundung)
            var i0 = Math.Max(0L, (long)Math.Floor(((Math.Min(ax, bx) - radius) / Zelle) - 0.5) - 1);
            var i1 = Math.Min(Breite - 1, (long)Math.Ceiling(((Math.Max(ax, bx) + radius) / Zelle) - 0.5) + 1);
            var j0 = Math.Max(0L, (long)Math.Floor(((Math.Min(ay, by) - radius) / Zelle) - 0.5) - 1);
            var j1 = Math.Min(Hoehe - 1, (long)Math.Ceiling(((Math.Max(ay, by) + radius) / Zelle) - 0.5) + 1);
            for (var i = i0; i <= i1; i++)
            {
                for (var j = j0; j <= j1; j++)
                {
                    (je[(i * Hoehe) + j] ??= []).Add(n);
                }
            }
        }
        for (long i = 0; i < Breite; i = checked(i + 1))
        {
            for (long j = 0; j < Hoehe; j = checked(j + 1))
            {
                if (je[(i * Hoehe) + j] is not { } liste)
                {
                    continue;
                }
                var mitte = ((i + 0.5) * Zelle, (j + 0.5) * Zelle);
                foreach (var n in liste)
                {
                    if (Abstand(mitte, strecken[n].Item1, strecken[n].Item2) <= radius)
                    {
                        begehbar.Add((i, j));
                        break;
                    }
                }
            }
        }
    }

    /// <summary>Gegenprobe Welle A 0.83.0: begehbare Zellen wie bis A 0.82.0 (jede Zelle gegen jede Strecke), je Ablauf.</summary>
    public static bool BegehbarAltFuerTests { get => BegehbarAlt.Value; set => BegehbarAlt.Value = value; }
    private static readonly AsyncLocal<bool> BegehbarAlt = new();

    /// <summary>Gegenprobe P12-221: Weg-Raster ohne die Fusswege (Stand vor A 0.70.0).</summary>
    public static bool FusswegeAltFuerTests { get => FusswegeAlt.Value; set => FusswegeAlt.Value = value; }
    private static readonly AsyncLocal<bool> FusswegeAlt = new();

    /// <summary>
    /// Die Zugaenge je Ort (Tuer und Fussweg zur Strasse): "zugaenge" aus stadt.json, darin ersetzt durch
    /// den angehaengten Abschnitt "zugaenge_neu" (Phase 8 W8b, Weisung P8-20, Nico 1a: Bahnhof und
    /// Gewerbehof). Reihenfolge wie "zugaenge"; ein Ort nur in "zugaenge_neu" kommt hinten dazu.
    /// </summary>
    public PyObjekt Zugaenge { get; }

    private static PyObjekt ZugaengeMit(PyObjekt stadt)
    {
        var neu = ZugaengeNeu(stadt);
        var ergebnis = new PyObjekt();
        foreach (var (id, zugang) in Objekt(stadt["zugaenge"]))
        {
            ergebnis.Add(id, Get(neu, id) ?? zugang);
        }
        foreach (var (id, zugang) in neu)
        {
            if (!Py.Hat(ergebnis, id))
            {
                ergebnis.Add(id, zugang);
            }
        }
        return ergebnis;
    }

    /// <summary>Abschnitt "zugaenge_neu" ohne Hinweise (Schluessel mit "_").</summary>
    private static PyObjekt ZugaengeNeu(PyObjekt stadt)
    {
        var neu = new PyObjekt();
        foreach (var (id, zugang) in Py.Wahr(Get(stadt, "zugaenge_neu")) ? Objekt(stadt["zugaenge_neu"]) : [])
        {
            if (!id.StartsWith('_'))
            {
                neu.Add(id, zugang);
            }
        }
        return neu;
    }

    /// <summary>stadt.json aus einem Ordner (inhalte_csharp/spiel).</summary>
    public static PyObjekt Laden(string ordner) =>
        Py.Lesen(File.ReadAllBytes(Path.Combine(ordner, "stadt.json"))) as PyObjekt ?? throw new InvalidDataException("stadt.json ist kein Objekt");

    public PyObjekt Inhalt { get; }

    public PyObjekt Daten { get; }

    /// <summary>
    /// Phase 13 Welle 1 (Weisung P12-16): die Stadt-Fassung, aus der diese Stadt stammt (das Spiel setzt immer die geltende
    /// Fassung, <see cref="Stadtbau.AktiveFassung"/>); die Darstellung nimmt daraus die Laternen und Beete. null nur in Tests,
    /// die die Stadt direkt aus den Dateien bauen (dann gelten die Werte der Fassung 0 aus dem Programm).
    /// </summary>
    public Stadtbau.StadtFassung? Fassung { get; init; }

    /// <summary>
    /// Welle A 0.51.0 (Weisung P12-84 Frage 2 = a): fester Spieltag fuer die Wege der automatischen Autostrecken (das
    /// Werkzeug setzt 1, Nico: „im Werkzeug Tag 1“); null = Tag des Spielstands. Nur Darstellung.
    /// </summary>
    public long? VerkehrTag { get; set; }

    /// <summary>
    /// Welle A 0.61.0 (Weisung P12-170 Hinweis 4): alle Stellplaetze der Parkplaetze belegt (Werkzeug: Grenzen, Live-Leiste und
    /// „Stadt zu teuer“ zaehlen den vollen Parkplatz); das Spiel zieht die Belegung je Spieltag.
    /// </summary>
    public bool ParkplaetzeVoll { get; set; }

    /// <summary>Kantenlaenge einer Zelle in Karteneinheiten.</summary>
    public double Zelle { get; }

    /// <summary>Groesse des Rasters in Zellen.</summary>
    public long Breite { get; }

    public long Hoehe { get; }

    public long Beginn { get; }

    /// <summary>
    /// Abend (20:00): bis hierhin kann man vor einem geschlossenen Ort auf die Oeffnung warten. Seit W10 (Weisung
    /// P8-34, Nico 2c) geht danach jeder Weg weiter, die Orte folgen ihren Oeffnungszeiten.
    /// </summary>
    public long Abend { get; }

    /// <summary>
    /// W10 (Weisung P8-34, Nico 2c): um 23:00 bleibt die Uhr stehen, bis die Figur zu Hause schlafen geht
    /// (Feierabend, neuer Tag um <see cref="Beginn"/>). Wege danach gehen weiter und kosten keine Minuten.
    /// </summary>
    public const long UhrSteht = 1380;

    /// <summary>Minuten eines Wegs, gekappt auf die Zeit bis <see cref="UhrSteht"/> (danach 0).</summary>
    private static long Gekappt(long uhr, long minuten) => Math.Max(0, Math.Min(minuten, checked(UhrSteht - uhr)));

    /// <summary>Zaehler der <see cref="Gehuhr"/>: Spielminuten je <see cref="SchritteJeMinuten"/> Schritte (bis Fassung 6: je Schritt).</summary>
    public long MinutenJeSchritt { get; }

    /// <summary>Schluessel des Nenners in der Uhr der Stadt-Datei (ab Formatversion 7).</summary>
    public const string SchritteJeMinutenSchluessel = "schritte_je_minuten";

    /// <summary>Welle A 1.58.0 (Weisung P12-747): Nenner der Gehuhr (Stadt 1 neu 105; ohne Eintrag 1).</summary>
    public long SchritteJeMinuten { get; }

    /// <summary>Welle A 1.58.0 (Weisung P12-747): was Gehen kostet, ohne Rundungsdrift (<see cref="Probe.Gehuhr"/>).</summary>
    public Gehuhr Gehuhr { get; }

    /// <summary>Minuten fuer <paramref name="schritte"/> Schritte nach <paramref name="vorher"/> heute schon gegangenen (<see cref="Probe.Gehuhr.Kosten"/>).</summary>
    public long Gehminuten(long vorher, long schritte) => Gehuhr.Kosten(vorher, schritte);

    /// <summary>
    /// Welle A 1.58.0 (Weisung P12-747): die heute schon gegangenen Fussschritte (Feld "schritte" der Wege, frei gegangenen
    /// Strecken und des Fussanteils einer Busfahrt), aus demselben Durchlauf wie <see cref="Stand"/>. Damit rechnet ein neuer
    /// Weg seine Minuten ohne Drift (<see cref="Gehminuten"/>).
    /// </summary>
    public long SchritteHeute(Spielstand stand) => GlobalUndHerkunftVoll(stand).Schritte;

    /// <summary>Darf ein Weg mit <paramref name="schritte"/> Schritten ueberhaupt gelten (nicht mehr Minuten als ein ganzer Tag)?</summary>
    private bool SchritteImTag(long schritte) =>
        schritte <= checked(TagMinuten * SchritteJeMinuten) && Gehminuten(0, schritte) <= TagMinuten;

    /// <summary>Der Ort, an dem jeder Tag beginnt und der abends noch erreichbar ist.</summary>
    public string Heim { get; }

    /// <summary>Alle Orte: die aus orte.json, danach die neuen aus stadt.json.</summary>
    public IReadOnlyList<PyObjekt> Regeln { get; private set; }

    public IReadOnlyCollection<(long, long)> Begehbar => begehbar;

    private static (double, double) Punkt(object? wert)
    {
        var p = Liste(wert);
        return (Py.F(p[0]), Py.F(p[1]));
    }

    private static double Abstand((double X, double Y) p, (double X, double Y) a, (double X, double Y) b)
    {
        var (dx, dy) = (b.X - a.X, b.Y - a.Y);
        var laenge = dx * dx + dy * dy;
        var t = laenge == 0 ? 0 : Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / laenge, 0, 1);
        var (nx, ny) = (a.X + t * dx - p.X, a.Y + t * dy - p.Y);
        return Math.Sqrt(nx * nx + ny * ny);
    }

    /// <summary>Die Zelle zu einem Punkt der Karte.</summary>
    public (long, long) ZelleBei(double x, double y) => (checked((long)Math.Floor(x / Zelle)), checked((long)Math.Floor(y / Zelle)));

    /// <summary>Die Regel eines Ortes (orte.json oder neu), null = unbekannt.</summary>
    public PyObjekt? Regel(string? id) => Regeln.FirstOrDefault(r => Py.Gleich(r["id"], id));

    /// <summary>Die Zelle der Tuer eines Ortes.</summary>
    public (long, long)? Tuer(string id) => tueren.TryGetValue(id, out var zelle) ? zelle : null;

    // -- Karte wie Python (place_unlocked, map_places) ------------------------

    /// <summary>place_unlocked: ist der Ort laut "frei" schon zu sehen? (alle Bedingungen muessen gelten)</summary>
    public static bool OrtFrei(PyObjekt regel, Spielstand? stand, PyObjekt inhalt)
    {
        var braucht = Py.Wahr(Get(regel, "frei")) ? Objekt(regel["frei"]) : [];
        var tag = stand?.Tag ?? 1;
        if (Py.Hat(braucht, "ab_tag") && tag < Py.Int(braucht["ab_tag"]))
        {
            return false;
        }
        if (Py.Hat(braucht, "kundenort"))
        {
            var ort = Kundenorte(inhalt).FirstOrDefault(o => Py.Gleich(o["id"], braucht["kundenort"]));
            if (ort is null || tag < Py.Int(Get(ort, "ab_tag", 1L)))
            {
                return false;
            }
        }
        if (Py.Hat(braucht, "aufgabe") && (stand is null || !Py.Enthaelt(stand.Geloest, braucht["aufgabe"])))
        {
            return false;
        }
        if (Py.Wahr(Get(braucht, "gruendung_moeglich")) && (stand is null || !(Py.Wahr(stand.Firma) || stand.GruendungBereit())))
        {
            return false;
        }
        if (Py.Wahr(Get(braucht, "gegruendet")) && (stand is null || !Py.Wahr(stand.Firma)))
        {
            return false;
        }
        if (Py.Hat(braucht, "stufe_min") && (stand is null || !Py.Wahr(stand.Firma)
            || Py.Kleiner(Objekt(stand.Firma)["stufe"], Py.Int(braucht["stufe_min"]))))
        {
            return false;
        }
        if (Py.Wahr(Get(braucht, "filiale_moeglich")) && !Betrieb.FilialeMoeglich(stand, inhalt))
        {
            return false;
        }
        if (Py.Wahr(Get(braucht, "filiale_gebaut")) && (stand is null || !Py.Wahr(stand.Zweigstelle)))
        {
            return false;
        }
        if (Py.Wahr(Get(braucht, "serverfarm")) && (stand is null || stand.FarmFrei is null))
        {
            return false;
        }
        return true;
    }

    /// <summary>
    /// map_places (nur die Felder ohne Zeichnung): die sichtbaren Orte mit id, name, kurz, rolle,
    /// ansicht, hinweis, x, y, schild, modell; Name nach Gruendung und Filiale wie Python.
    /// </summary>
    public static List<PyObjekt> Orte(Spielstand? stand, PyObjekt inhalt, IEnumerable<PyObjekt> regeln)
    {
        var ergebnis = new List<PyObjekt>();
        var gegruendet = stand is not null && Py.Wahr(stand.Firma);
        foreach (var regel in regeln)
        {
            if (!OrtFrei(regel, stand, inhalt))
            {
                continue;
            }
            var ort = new PyObjekt();
            foreach (var k in new[] { "id", "name", "kurz", "rolle", "ansicht", "x", "y", "schild", "modell" })
            {
                ort.Add(k, Get(regel, k));
            }
            Py.Setzen(ort, "kurz", Py.Wahr(ort["kurz"]) ? ort["kurz"] : ort["name"]);
            Py.Setzen(ort, "hinweis", "");
            void Uebernehmen(object? werte)
            {
                foreach (var (k, v) in Objekt(werte))
                {
                    Py.Setzen(ort, k, v);
                }
            }
            if (gegruendet && Py.Wahr(Get(regel, "nach_gruendung")))
            {
                Uebernehmen(regel["nach_gruendung"]);
            }
            if (!gegruendet && Py.Wahr(Get(regel, "vor_gruendung")))
            {
                Uebernehmen(regel["vor_gruendung"]);
            }
            if (Py.Wahr(Get(regel, "vor_filiale")) && !(stand is not null && Py.Wahr(stand.Zweigstelle)))
            {
                Uebernehmen(regel["vor_filiale"]);
            }
            if (Py.Wahr(Get(regel, "name_firma")) && gegruendet)
            {
                Py.Setzen(ort, "name", Objekt(stand!.Firma)["name"]);
            }
            if (Py.Wahr(Get(regel, "name_filiale")))
            {
                Py.Setzen(ort, "name", stand is not null && Py.Wahr(stand.Zweigstelle) ? Objekt(stand.Zweigstelle)["name"]
                    : Get(Betrieb.FilialRegeln(inhalt), "name_vorschlag", ort["name"]));
            }
            ergebnis.Add(ort);
        }
        return ergebnis;
    }

    /// <summary>Die sichtbaren Orte der Stadt (orte.json und die neuen).</summary>
    public List<PyObjekt> Orte(Spielstand? stand) => Orte(stand, Inhalt, Regeln);

    /// <summary>Weisung P12-179: die Sicht der Engine; nur ein Spielstand liefert eine <see cref="ISpielSicht"/>.</summary>
    List<PyObjekt> Probe.IStadtSicht.Orte(ISpielSicht? stand) => Orte((Spielstand?)stand);

    /// <summary>Weisung P12-179: Ort eines neuen Spielstands (wie vorher in der Pruefung gerechnet).</summary>
    string Probe.IStadtSicht.StartOrt => Stand(new Spielablauf(Inhalt).Stand).Ort;

    // -- Raster und Wege -----------------------------------------------------

    /// <summary>Breitensuche von Tuer zu Tuer (Nachbarn rechts, links, unten, oben); null = kein Weg.</summary>
    public StadtWeg? Weg(string von, string nach)
    {
        if (Tuer(von) is not { } start || Tuer(nach) is not { } ziel || !begehbar.Contains(start) || !begehbar.Contains(ziel))
        {
            return null;
        }
        var vorher = new Dictionary<(long, long), (long, long)> { [start] = start };
        var schlange = new Queue<(long, long)>();
        schlange.Enqueue(start);
        while (schlange.Count > 0)
        {
            var zelle = schlange.Dequeue();
            if (zelle == ziel)
            {
                var weg = new List<(long, long)> { zelle };
                while (weg[^1] != start)
                {
                    weg.Add(vorher[weg[^1]]);
                }
                weg.Reverse();
                return new StadtWeg(weg);
            }
            foreach (var (dx, dy) in Nachbarn)
            {
                var neu = (checked(zelle.Item1 + dx), checked(zelle.Item2 + dy));
                if (begehbar.Contains(neu) && vorher.TryAdd(neu, zelle))
                {
                    schlange.Enqueue(neu);
                }
            }
        }
        return null;
    }

    // -- Tagesuhr und Oeffnungszeiten ----------------------------------------

    /// <summary>[oeffnet, schliesst) eines Ortes; null = immer offen.</summary>
    public (long Auf, long Zu)? Oeffnungszeit(string id) => zeiten.TryGetValue(id, out var z) ? z : null;

    public bool Offen(string id, long uhr) => Oeffnungszeit(id) is not { } z || (z.Auf <= uhr && uhr < z.Zu);

    /// <summary>
    /// Stand der Stadt aus dem Ereignisprotokoll: Ort und Uhr des laufenden Arbeitstags. Weisung P8-5 (L3,
    /// Nicos Antwort 1a): haben mehrere Geraete am selben Tag gespielt (nach einem Abgleich), zaehlt das
    /// Geraet, das an diesem Tag am weitesten gespielt hat (hoechste Uhr, bei Gleichstand der spaetere
    /// Schritt), mit seinem Ort; die Minuten der Geraete werden nicht addiert. Ein Ein-Geraet-Spiel: wie bisher.
    /// FW8 (Sammelliste 119, Weisung P11-16, Antwort a): ein Schritt rechnet ab dem eigenen Stand seines Geraets. Ging er vom
    /// gezeigten Stand eines anderen Geraets aus (das Geraet hatte ihn nach dem Abgleich gesehen), steht in seinen
    /// Daten <see cref="AbUhr"/> (die Uhr, ab der er rechnet; der Ort steht schon in "von" bzw. "ort"); dann ab
    /// diesem. Das schreibt nur ein Schritt, der wirklich von einem anderen Geraet ausgeht: Spiel auf einem Geraet
    /// schreibt den Merker nie (Fingerabdruecke gleich).
    /// </summary>
    public StadtStand Stand(Spielstand stand) => StandUndHerkunft(stand).Stand;

    /// <summary>FW8 (Sammelliste 119): Merker in den Daten eines Stadt-Schritts, der vom gezeigten Stand eines anderen Geraets ausgeht.</summary>
    public const string AbUhr = "ab_uhr";

    /// <summary>Der Stand und ob er von einem anderen Geraet als diesem stammt (nur mit Zuordnung der Geraete).</summary>
    private (StadtStand Stand, bool Fremd) StandUndHerkunft(Spielstand stand)
    {
        var (global, fremd) = GlobalUndHerkunft(stand);
        return (global with { Ort = Lokal(global.Ort) }, fremd);
    }

    /// <summary>
    /// Welle A 0.88.0 (Inhaltspakete W2): der Stand ueber alle Staedte (Ort mit Vorsatz, wenn er in einer Paket-Stadt liegt).
    /// Jede Stadt rechnet ihn gleich: Stadt 1 und jede Paket-Stadt sehen dieselbe Uhr und denselben Ort. Ein Ort mit Vorsatz
    /// (<c>kennung:ort</c>) zaehlt immer (auch ohne geladenes Paket: die Figur ist dann dort, nichts geht verloren); ein Ort ohne
    /// Vorsatz zaehlt wie bisher nur, wenn Stadt 1 ihn kennt. Vor A 0.88.0 gab es weder Vorsatz noch Zugfahrt: alte Verlaeufe
    /// rechnen bitgleich (Fingerabdruecke).
    /// </summary>
    private (StadtStand Stand, bool Fremd) GlobalUndHerkunft(Spielstand stand) => GlobalUndHerkunftVoll(stand).Ergebnis;

    private ((StadtStand Stand, bool Fremd) Ergebnis, long Schritte) GlobalUndHerkunftVoll(Spielstand stand)
    {
        // Patch A 1.19.1 (Sammelliste 473): der Stand haengt nur am Verlauf (angehaengte Zeilen), am Tag und an der Zuordnung
        // der Geraete. Die Spielseite fragt ihn bei jedem Beschriften mehrmals ab (Kopfzeile, Betreten, Warten, Ortszeile); jede
        // Abfrage lief durch den ganzen Verlauf (am Tablet mit 549 Spielereignissen viele Megabytes je Sekunde). Ein Merker je
        // Stadt gibt das Ergebnis zurueck, solange sich nichts davon geaendert hat; jede neue Zeile rechnet neu (gleiches Ergebnis).
        var zuordnungJetzt = SpielGeraete.Von(stand);
        var verlauf = stand.Verlauf;
        var letzte = verlauf.Count > 0 ? verlauf[^1] : null;
        if (!StandOhneMerkerFuerTests && _standMerker is { } m && ReferenceEquals(m.Stand, stand) && ReferenceEquals(m.Verlauf, verlauf)
            && m.Anzahl == verlauf.Count && ReferenceEquals(m.Letzte, letzte) && m.Tag == stand.Tag && ReferenceEquals(m.Zuordnung, zuordnungJetzt))
        {
            StandGerechnet = m.Gerechnet;
            return (m.Ergebnis, m.Schritte);
        }
        var (ergebnis, schritte) = GlobalUndHerkunftRechnen(stand);
        var gerechnet = (_standMerker?.Gerechnet ?? 0) + 1;
        _standMerker = new StandMerker(stand, verlauf, verlauf.Count, letzte, stand.Tag, zuordnungJetzt, ergebnis, schritte, gerechnet);
        StandGerechnet = gerechnet;
        return (ergebnis, schritte);
    }

    private sealed record StandMerker(Spielstand Stand, List<SpielEreignis> Verlauf, int Anzahl, SpielEreignis? Letzte, long Tag,
        SpielGeraete? Zuordnung, (StadtStand Stand, bool Fremd) Ergebnis, long Schritte, long Gerechnet);

    // eine Referenz, die nur als Ganzes ersetzt wird (auch aus einem Hintergrund-Faden sicher zu lesen)
    private StandMerker? _standMerker;

    /// <summary>Patch A 1.19.1: wie oft der Stand dieser Stadt bisher wirklich durch den Verlauf gerechnet wurde (Tests).</summary>
    public long StandGerechnet { get; private set; }

    private static readonly AsyncLocal<bool> OhneMerker = new();

    /// <summary>Nur Gegenprobe (Patch A 1.19.1): jede Abfrage rechnet den Stand neu durch den ganzen Verlauf (wie bis A 1.19.0).</summary>
    public static bool StandOhneMerkerFuerTests { get => OhneMerker.Value; set => OhneMerker.Value = value; }

    private ((StadtStand Stand, bool Fremd) Ergebnis, long Schritte) GlobalUndHerkunftRechnen(Spielstand stand)
    {
        var haupt = Haupt ?? this;
        var tag = stand.Tag;
        var zuordnung = SpielGeraete.Von(stand);
        var geraete = zuordnung?.Durchlauf();
        var je = new Dictionary<string, (string Ort, long Uhr, int Letzter, long Schritte)>(StringComparer.Ordinal);
        var nummer = 0;
        foreach (var e in stand.Verlauf)
        {
            nummer++;
            if (e.Art != Gegangen && e.Art != Gewartet && e.Art != Gelaufen && e.Art != Ereignisse.ZugGefahren)
            {
                continue;
            }
            // FW8 (Sammelliste 118): jede Stadt-Zeile der Reihe nach zuordnen, auch die, die heute nicht zaehlen
            var geraet = geraete?.Invoke(e) ?? "";
            if (!Py.IstNurInt(Get(e.Daten, "tag")) || Py.Int(e.Daten["tag"]) != tag)
            {
                continue;
            }
            var minuten = Get(e.Daten, "minuten");
            if (!Py.IstNurInt(minuten) || Py.Int(minuten) < 0 || Py.Int(minuten) > TagMinuten)
            {
                continue;
            }
            var (ort, uhr, _, schritte) = je.TryGetValue(geraet, out var bisher) ? bisher : (haupt.Heim, haupt.Beginn, 0, 0L);
            // FW8 (Sammelliste 119): vom Stand eines anderen Geraets aus (Merker), sonst ab dem eigenen
            if (Get(e.Daten, AbUhr) is var ab && Py.IstNurInt(ab) && Py.Int(ab) >= haupt.Beginn && Py.Int(ab) <= TagMinuten
                && Get(e.Daten, e.Art == Gegangen ? "von" : "ort") is string abOrt)
            {
                (ort, uhr) = (abOrt, Py.Int(ab));
            }
            if (e.Art is Gegangen or Ereignisse.ZugGefahren)
            {
                // ein Ort, den diese Fassung nicht kennt (z. B. aus einer neueren per Abgleich), zaehlt nicht
                if (Get(e.Daten, "nach") is not string nach || !Kennt(nach))
                {
                    continue;
                }
                ort = nach;
            }
            // Welle A 1.58.0 (Weisung P12-747): Fussschritte des Tages fuer die Gehuhr ohne Drift (Wege, frei gegangen, Bus zu Fuss)
            if (e.Art is Gegangen or Gelaufen && Get(e.Daten, "schritte") is var s && Py.IstNurInt(s) && Py.Int(s) > 0)
            {
                schritte = checked(schritte + Py.Int(s));
            }
            je[geraet] = (ort, checked(uhr + Py.Int(minuten)), nummer, schritte);
        }
        if (je.Count == 0)
        {
            return ((new StadtStand(tag, haupt.Heim, haupt.Beginn), false), 0);
        }
        var weitester = je.MaxBy(g => (g.Value.Uhr, g.Value.Letzter));
        return ((new StadtStand(tag, weitester.Value.Ort, weitester.Value.Uhr), zuordnung is not null && weitester.Key != zuordnung.Eigenes),
            weitester.Value.Schritte);
    }

    /// <summary>FW8 (Sammelliste 119): die Daten eines neuen Schritts; geht er vom Stand eines anderen Geraets aus, mit dem Merker.</summary>
    private static PyObjekt MitHerkunft(PyObjekt daten, (StadtStand Stand, bool Fremd) jetzt)
    {
        if (jetzt.Fremd)
        {
            daten.Add(AbUhr, jetzt.Stand.Uhr);
        }
        return daten;
    }

    /// <summary>Uhrzeit zur Anzeige: 425 = "07:05".</summary>
    public static string Uhrzeit(long minuten) =>
        (minuten / 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (minuten % 60).ToString("00", CultureInfo.InvariantCulture);

    // -- Aktionen ------------------------------------------------------------

    /// <summary>
    /// Kann die Figur jetzt zu <paramref name="ziel"/> gehen? Bei Ok das Ereignis dazu (noch nicht
    /// geschrieben). Mit <paramref name="schritte"/> kommt sie von einem freien Punkt der Stadt (die
    /// Wegsuche der Darstellung hat die Schritte gezaehlt); dann darf das Ziel auch der Ort sein, an
    /// dem sie zuletzt war.
    /// </summary>
    public StadtErgebnis GehenPruefen(Spielstand stand, string ziel, long? schritte = null)
    {
        if (stand.Profil is null)
        {
            return new(StadtGrund.KeinProfil);
        }
        if (Regel(ziel) is not { } regel)
        {
            return new(StadtGrund.Unbekannt);
        }
        if (!OrtFrei(regel, stand, Inhalt))
        {
            return new(StadtGrund.Gesperrt);
        }
        var herkunft = StandUndHerkunft(stand);
        var jetzt = herkunft.Stand;
        if (Fremd(jetzt.Ort))
        {
            return new(StadtGrund.AndereStadt);
        }
        long anzahl;
        if (schritte is { } frei)
        {
            if (frei < 0 || !SchritteImTag(frei) || Tuer(ziel) is null)
            {
                return new(StadtGrund.KeinWeg);
            }
            anzahl = frei;
        }
        else
        {
            if (jetzt.Ort == ziel)
            {
                return new(StadtGrund.SchonDa);
            }
            if (Weg(jetzt.Ort, ziel) is not { } weg)
            {
                return new(StadtGrund.KeinWeg);
            }
            anzahl = weg.Schritte;
        }
        var minuten = Gekappt(jetzt.Uhr, Gehminuten(SchritteHeute(stand), anzahl));
        return new(StadtGrund.Ok, Gegangen, MitHerkunft(new PyObjekt
        {
            { "tag", jetzt.Tag }, { "von", Global(jetzt.Ort) }, { "nach", Global(ziel) }, { "schritte", anzahl }, { "minuten", minuten },
        }, herkunft));
    }

    /// <summary>Zusatz in den Daten eines Wegs mit dem Bus (Welle A 0.67.0, Weisung P12-204): <c>"mit": "bus"</c>.</summary>
    public const string Mit = "mit";

    /// <summary>Wert von <see cref="Mit"/> fuer eine Busfahrt.</summary>
    public const string MitBus = "bus";

    /// <summary>
    /// Welle A 0.67.0 (Weisung P12-204, Sammelliste 302, Nico 4a): Kann die Figur mit dem Bus zu <paramref name="ziel"/>
    /// fahren? Die Fahrt ist das vorhandene Ereignis <see cref="Gegangen"/> mit dem Zusatz <c>"mit": "bus"</c> und den
    /// Minuten der Fahrt (zu Fuss zur Haltestelle, warten, fahren, zu Fuss zum Ziel; rechnet <c>Busfahrt</c>); kostenlos,
    /// keine neue Ereignisart, die Uhr laeuft wie bei jedem Weg ueber die Minuten (ab <see cref="UhrSteht"/> gekappt).
    /// <paramref name="schritte"/> = die Schritte zu Fuss (Haltestelle hin und vom Bus zum Ziel).
    /// </summary>
    public StadtErgebnis BusPruefen(Spielstand stand, string ziel, long schritte, long minuten)
    {
        var gehen = GehenPruefen(stand, ziel, schritte);
        if (!gehen.Ok)
        {
            return gehen;
        }
        if (minuten <= 0 || minuten > TagMinuten)
        {
            return new(StadtGrund.KeinWeg);
        }
        var daten = gehen.Daten!;
        var uhr = Stand(stand).Uhr;
        Py.Setzen(daten, "minuten", Gekappt(uhr, minuten));
        Py.Setzen(daten, Mit, MitBus);
        return gehen;
    }

    /// <summary>Mit dem Bus fahren und das Ereignis schreiben (nur wenn es geht).</summary>
    public StadtErgebnis Bus(Spielablauf spiel, string ziel, long schritte, long minuten) =>
        Ausfuehren(spiel, BusPruefen(spiel.Stand, ziel, schritte, minuten));

    /// <summary>
    /// Kann die Figur <paramref name="schritte"/> frei durch die Stadt gehen (nicht zu einem Ort)? Wie
    /// ein Weg kosten die Schritte Minuten nach der <see cref="Gehuhr"/> (seit A 1.58.0 ohne Drift), ab <see cref="UhrSteht"/> nichts mehr.
    /// </summary>
    public StadtErgebnis LaufenPruefen(Spielstand stand, long schritte)
    {
        if (stand.Profil is null)
        {
            return new(StadtGrund.KeinProfil);
        }
        if (schritte <= 0 || !SchritteImTag(schritte))
        {
            return new(StadtGrund.KeinWeg);
        }
        var herkunft = StandUndHerkunft(stand);
        var jetzt = herkunft.Stand;
        if (Fremd(jetzt.Ort))
        {
            return new(StadtGrund.AndereStadt);
        }
        var minuten = Gekappt(jetzt.Uhr, Gehminuten(SchritteHeute(stand), schritte));
        return new(StadtGrund.Ok, Gelaufen, MitHerkunft(new PyObjekt
        {
            { "tag", jetzt.Tag }, { "ort", Global(jetzt.Ort) }, { "schritte", schritte }, { "minuten", minuten },
        }, herkunft));
    }

    /// <summary>
    /// Welle A 0.73.0 (Weisung P12-239, Sammelliste 335): selbst mit dem Bus von Haltestelle <paramref name="ein"/> nach
    /// <paramref name="aus"/> gefahren. Keine neue Ereignisart: das vorhandene Ereignis <see cref="Gelaufen"/> (frei durch die
    /// Stadt) mit 0 Schritten, den <paramref name="minuten"/> der Fahrt und dem Zusatz <c>"mit": "bus"</c>; kostenlos, die Uhr
    /// laeuft wie bei jedem Weg (ab <see cref="UhrSteht"/> gekappt). Der Ort bleibt der zuletzt besuchte (wie beim freien Gehen).
    /// </summary>
    public StadtErgebnis MitfahrtPruefen(Spielstand stand, long minuten, int ein, int aus)
    {
        if (stand.Profil is null)
        {
            return new(StadtGrund.KeinProfil);
        }
        if (minuten <= 0 || minuten > TagMinuten)
        {
            return new(StadtGrund.KeinWeg);
        }
        var herkunft = StandUndHerkunft(stand);
        var jetzt = herkunft.Stand;
        if (Fremd(jetzt.Ort))
        {
            return new(StadtGrund.AndereStadt);
        }
        return new(StadtGrund.Ok, Gelaufen, MitHerkunft(new PyObjekt
        {
            { "tag", jetzt.Tag }, { "ort", Global(jetzt.Ort) }, { "schritte", 0L }, { "minuten", Gekappt(jetzt.Uhr, minuten) },
            { Mit, MitBus }, { "ein", (long)ein }, { "aus", (long)aus },
        }, herkunft));
    }

    /// <summary>Welle A 0.73.0: die selbst gefahrene Strecke schreiben (nur wenn es geht).</summary>
    public StadtErgebnis Mitfahrt(Spielablauf spiel, long minuten, int ein, int aus) =>
        Ausfuehren(spiel, MitfahrtPruefen(spiel.Stand, minuten, ein, aus));

    /// <summary>Kann die Figur vor dem geschlossenen Ort warten, bis er heute oeffnet?</summary>
    public StadtErgebnis WartenPruefen(Spielstand stand)
    {
        if (stand.Profil is null)
        {
            return new(StadtGrund.KeinProfil);
        }
        var herkunft = StandUndHerkunft(stand);
        var jetzt = herkunft.Stand;
        if (Fremd(jetzt.Ort))
        {
            return new(StadtGrund.AndereStadt);
        }
        if (Offen(jetzt.Ort, jetzt.Uhr))
        {
            return new(StadtGrund.NichtGeschlossen);
        }
        var zeit = Oeffnungszeit(jetzt.Ort)!.Value;
        if (zeit.Auf <= jetzt.Uhr || zeit.Auf > Abend)
        {
            return new(StadtGrund.OeffnetNichtMehr);
        }
        return new(StadtGrund.Ok, Gewartet, MitHerkunft(new PyObjekt { { "tag", jetzt.Tag }, { "ort", Global(jetzt.Ort) }, { "minuten", checked(zeit.Auf - jetzt.Uhr) } },
            herkunft));
    }

    /// <summary>Darf die Figur den Ort betreten, vor dem sie steht? (schreibt nichts)</summary>
    public StadtGrund Betreten(Spielstand stand)
    {
        if (stand.Profil is null)
        {
            return StadtGrund.KeinProfil;
        }
        var jetzt = Stand(stand);
        if (Fremd(jetzt.Ort))
        {
            return StadtGrund.AndereStadt;
        }
        if (Regel(jetzt.Ort) is not { } regel)
        {
            return StadtGrund.Unbekannt;
        }
        if (!OrtFrei(regel, stand, Inhalt))
        {
            return StadtGrund.Gesperrt;
        }
        if (Offen(jetzt.Ort, jetzt.Uhr))
        {
            return StadtGrund.Ok;
        }
        var zeit = Oeffnungszeit(jetzt.Ort)!.Value;
        return zeit.Auf > jetzt.Uhr && zeit.Auf <= Abend ? StadtGrund.Geschlossen : StadtGrund.OeffnetNichtMehr;
    }

    /// <summary>Zu einem Ort gehen und das Ereignis schreiben (nur wenn es geht).</summary>
    public StadtErgebnis Gehen(Spielablauf spiel, string ziel, long? schritte = null) => Ausfuehren(spiel, GehenPruefen(spiel.Stand, ziel, schritte));

    /// <summary>Frei durch die Stadt gehen und das Ereignis schreiben (nur wenn es geht).</summary>
    public StadtErgebnis Laufen(Spielablauf spiel, long schritte) => Ausfuehren(spiel, LaufenPruefen(spiel.Stand, schritte));

    /// <summary>Bis zur Oeffnung warten und das Ereignis schreiben (nur wenn es geht).</summary>
    public StadtErgebnis Warten(Spielablauf spiel) => Ausfuehren(spiel, WartenPruefen(spiel.Stand));

    private static StadtErgebnis Ausfuehren(Spielablauf spiel, StadtErgebnis ergebnis)
    {
        if (ergebnis.Ok)
        {
            spiel.Ausfuehren([(ergebnis.Art!, ergebnis.Daten!)]);
        }
        return ergebnis;
    }

    // -- Pruefung der Inhalte ------------------------------------------------

    /// <summary>Fehler in stadt.json (leer = alles gut): Orte, Tueren, Wege, Zeiten, Uhr.</summary>
    /// <summary>Felder eines Eintrags in neue_orte (Aufbau wie orte.json, dazu sortiment).</summary>
    public static readonly IReadOnlyList<string> NeueOrtFelder = ["id", "name", "x", "y", "schild", "modell", "rolle", "ansicht", "sortiment", "frei"];

    /// <summary>Rollen der neuen Orte: Geschaefte (W7), Schalter (Bank, Amt; W7b) und die Arkadehalle einer Paket-Stadt (GU-45bs H1).</summary>
    public static readonly IReadOnlyList<string> NeueOrtRollen = ["geschaeft", "schalter", "arkade"];

    /// <summary>Sortimente der Geschaefte.</summary>
    public static readonly IReadOnlyList<string> Sortimente = ["moebel", "elektro", Kleidung.Art];   // Kleidung: Phase 8 W5 (Kaufhaus)

    public List<string> Pruefen()
    {
        var fehler = new List<string>();
        var alt = ListeOderLeer(Objekt(Inhalt["orte"]), "orte").Select(o => Py.Str(Objekt(o)["id"])).ToList();
        var neu = ListeOderLeer(Daten, "neue_orte").Select(Objekt).ToList();
        var modelle = Py.Wahr(Get(Daten, "neue_modelle")) ? Objekt(Daten["neue_modelle"]) : [];
        var ids = Regeln.Select(r => Py.Str(r["id"])).ToList();
        foreach (var doppelt in ids.GroupBy(i => i).Where(g => g.Count() > 1))
        {
            fehler.Add("Ort doppelt: " + doppelt.Key);
        }
        foreach (var ort in neu)
        {
            var id = Py.Str(ort["id"]);
            if (!Py.Wahr(Get(ort, "name")))
            {
                fehler.Add(id + ": kein Name");
            }
            if (!Py.Hat(modelle, Py.Str(Get(ort, "modell"))))
            {
                fehler.Add(id + ": Modell fehlt in neue_modelle");
            }
            // Sammelliste 99 (Weisung P7-7): Rolle, Ansicht, Sortiment und Felder nur aus festen Listen
            foreach (var (k, _) in ort)
            {
                if (!NeueOrtFelder.Contains(k))
                {
                    fehler.Add(id + ": unbekanntes Feld " + k);
                }
            }
            if (!NeueOrtRollen.Contains(Py.Str(Get(ort, "rolle"))))
            {
                fehler.Add(id + ": unbekannte Rolle " + Py.Str(Get(ort, "rolle")));
            }
            else if (Py.Str(Get(ort, "ansicht")) != Py.Str(Get(ort, "rolle")) + ":" + id)
            {
                fehler.Add(id + ": Ansicht muss " + Py.Str(Get(ort, "rolle")) + ":" + id + " sein");
            }
            if (Py.Str(Get(ort, "rolle")) != "geschaeft")
            {
                // W7b: nur Geschaefte haben ein Sortiment
                if (Py.Hat(ort, "sortiment"))
                {
                    fehler.Add(id + ": Sortiment nur fuer Geschaefte");
                }
            }
            else if (!Sortimente.Contains(Py.Str(Get(ort, "sortiment"))))
            {
                fehler.Add(id + ": unbekanntes Sortiment " + Py.Str(Get(ort, "sortiment")));
            }
            foreach (var (k, _) in Py.Wahr(Get(ort, "frei")) ? Objekt(ort["frei"]) : [])
            {
                if (!SpielPruefung.KartenFreischaltungen.Contains(k))
                {
                    fehler.Add(id + ": unbekannte Freischaltung " + k);
                }
            }
        }
        var welt = Objekt(Objekt(Inhalt["orte"])["welt"]);
        foreach (var id in ids)
        {
            if (Tuer(id) is not { } tuer)
            {
                fehler.Add(id + ": kein Zugang");
                continue;
            }
            if (!begehbar.Contains(tuer))
            {
                fehler.Add(id + ": Tuer liegt nicht auf einem Weg");
            }
            if (id != Heim && Weg(Heim, id) is null)
            {
                fehler.Add(id + ": von " + Heim + " aus nicht erreichbar");
            }
        }
        foreach (var (id, _) in ZugaengeNeu(Daten))
        {
            if (!Py.Hat(Objekt(Daten["zugaenge"]), id))
            {
                fehler.Add("zugaenge_neu ersetzt keinen Zugang: " + id);
            }
        }
        foreach (var (id, zugang) in Zugaenge)
        {
            if (!ids.Contains(id))
            {
                fehler.Add("Zugang zu unbekanntem Ort: " + id);
            }
            foreach (var p in Liste(Objekt(zugang)["weg"]).Prepend(Objekt(zugang)["tuer"]).Select(Punkt))
            {
                if (p.Item1 < 0 || p.Item2 < 0 || p.Item1 > Py.F(welt["breite"]) || p.Item2 > Py.F(welt["hoehe"]))
                {
                    fehler.Add(id + ": Punkt ausserhalb der Karte");
                }
            }
        }
        foreach (var (id, (auf, zu)) in zeiten)
        {
            if (!ids.Contains(id))
            {
                fehler.Add("Oeffnungszeit fuer unbekannten Ort: " + id);
            }
            if (auf < 0 || auf >= zu || zu > 1440)
            {
                fehler.Add(id + ": Oeffnungszeit ungueltig");
            }
        }
        if (!ids.Contains(Heim) || Oeffnungszeit(Heim) is not null)
        {
            fehler.Add("heim muss ein Ort ohne Oeffnungszeit sein");
        }
        if (Beginn < 0 || Beginn >= Abend || Abend > TagMinuten || !Gehuhr.Gueltig)
        {
            fehler.Add("uhr ungueltig");
        }
        else
        {
            // auch der laengste Heimweg nach dem Abend endet vor Mitternacht
            var weiteste = ids.Where(id => id != Heim).Select(id => Weg(id, Heim)?.Schritte ?? 0).DefaultIfEmpty(0).Max();
            if (checked(Abend + Gehminuten(0, weiteste)) >= TagMinuten)
            {
                fehler.Add("Heimweg nach dem Abend endet nach Mitternacht");
            }
        }
        if (neu.Any(o => alt.Contains(Py.Str(o["id"]))))
        {
            fehler.Add("neue_orte darf keinen Ort aus orte.json wiederholen");
        }
        return fehler;
    }
}
