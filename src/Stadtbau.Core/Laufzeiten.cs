using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Core;

/// <summary>
/// Welle S 0.45.0 (Weisung P12-212 Punkt 5, Nico a): Laufzeiten zwischen den Orten der Stadt, genau wie das Spiel sie rechnet
/// (<see cref="Stadt.Weg"/>: Breitensuche von Tuer zu Tuer auf dem Stadt-Raster, je Schritt <see cref="Stadt.MinutenJeSchritt"/>
/// Spielminuten, heute 2). Die Spielregel bleibt; das Werkzeug zeigt die Wege und warnt gelb ab <see cref="GelbAb"/> Minuten.
/// Nur Anzeige und gelber Hinweis, nie rot.
/// </summary>
public static class Laufzeiten
{
    /// <summary>Ab so vielen Spielminuten ist ein Weg gelb (nach der kuerzeren Zeit: zu Fuss oder mit dem Bus).</summary>
    public const long GelbAb = 60;

    /// <summary>
    /// Ein Weg zwischen zwei Orten (Kennungen, Namen, Minuten zu Fuss; null = kein Weg). Zu Fuss ist der Weg in beide Richtungen
    /// gleich lang. Mit dem Bus (Welle A 0.70.0, Weisung P12-221) nicht: die Linie faehrt im Kreis. <paramref name="BusHin"/>
    /// (von <paramref name="Von"/> nach <paramref name="Nach"/>) und <paramref name="BusZurueck"/> nur, wenn der Bus schneller
    /// ist, sonst null.
    /// </summary>
    public sealed record Weg(string Von, string Nach, string VonName, string NachName, long? Minuten, long? BusHin = null, long? BusZurueck = null)
    {
        /// <summary>
        /// Die Zeit, die zaehlt: je Richtung die kuerzere (Bus, wenn er schneller ist, sonst zu Fuss), davon die laengere
        /// Richtung (E1: ein Weg ist lang, wenn er in einer Richtung auch mit dem Bus lang ist). null = kein Weg.
        /// </summary>
        public long? Kuerzer => Minuten is { } m ? Math.Max(BusHin ?? m, BusZurueck ?? m) : null;

        /// <summary>Die Zeit mit dem Bus, wenn er in beiden Richtungen schneller ist (= <see cref="Kuerzer"/>), sonst null.</summary>
        public long? Bus => Kuerzer < Minuten ? Kuerzer : null;
    }

    /// <summary>Gegenprobe P12-221: ohne Bus (Stand S 0.45.0).</summary>
    public static bool OhneBusAltFuerTests { get => OhneBusAlt.Value; set => OhneBusAlt.Value = value; }
    private static readonly AsyncLocal<bool> OhneBusAlt = new();

    /// <summary>
    /// Alle Wege zwischen je zwei Orten (jedes Paar einmal), laengste zuerst nach der kuerzeren Zeit, ohne Weg ganz vorn. Leer bei
    /// weniger als zwei Orten. Zu Fuss rechnet <see cref="StadtSpiel.MinutenVon"/> (<see cref="Stadt.Weg"/>), mit dem Bus
    /// <see cref="StadtSpiel.BusLohntVon"/> wie die Ortsliste im Spiel (Abfahrt zu Tagesbeginn <see cref="Stadt.Beginn"/>; die
    /// Wartezeit auf den Takt haengt im Spiel von der Uhrzeit ab, hoechstens <see cref="Busfahrt.TaktHoechstens"/> Minuten).
    /// Die Szene fuer den Bus wird nur gebaut, wenn die Stadt Haltestellen hat (blockiert: im Hintergrund rufen).
    /// </summary>
    public static List<Weg> Rechnen(StadtFassung stand, PyObjekt inhalt, GrafikBibliothek? grafik = null) => Rechnen(stand, inhalt, grafik, null);

    /// <summary>
    /// V3c (Weisung P12-482): die Szene der Pruefung, die nebenher laeuft (gleiche Fassung, Probestand, ohne Festzeit, Sommer),
    /// fuer die Laufzeiten; die Stadt wird je Schritt nur einmal gebaut. Die Pruefung setzt sie (<see cref="Setzen"/>) oder
    /// schliesst ohne Szene ab (<see cref="Ohne"/>, dann bauen die Laufzeiten selbst wie bisher).
    /// </summary>
    public sealed class GeteilteSzene
    {
        private readonly TaskCompletionSource<(StadtFassung Stand, GrafikBibliothek? Basis, StadtSzene Szene)?> _fertig =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Die Szene der Pruefung zu <paramref name="stand"/>, gebaut mit den Gebaeuden auf <paramref name="basis"/>.</summary>
        public void Setzen(StadtFassung stand, GrafikBibliothek? basis, StadtSzene szene) => _fertig.TrySetResult((stand, basis, szene));

        public void Ohne() => _fertig.TrySetResult(null);

        /// <summary>Hat die Busrechnung die Szene der Pruefung genommen (Tests)?</summary>
        public bool Genommen { get; internal set; }

        /// <summary>
        /// Wartet, bis die Pruefung die Szene gebaut hat oder ohne sie fertig ist; die Szene nur, wenn sie zu genau diesem Stand
        /// und dieser Grafik gebaut ist (dieselben Objekte), sonst null.
        /// </summary>
        public StadtSzene? Warten(StadtFassung stand, GrafikBibliothek? basis) =>
            _fertig.Task.GetAwaiter().GetResult() is { } s && ReferenceEquals(s.Stand, stand) && ReferenceEquals(s.Basis, basis) ? s.Szene : null;
    }

    /// <summary>
    /// V3c: wie oben; mit <paramref name="geteilt"/> nimmt die Busrechnung die Szene der Pruefung, wenn sie passt (Signatur,
    /// Festzeit, Jahreszeit, Spieltag wie im Spiel, <see cref="StadtSpiel"/>), sonst baut sie selbst. Ergebnis genau gleich
    /// (Test mit Gegenprobe <see cref="EigeneSzeneFuerTests"/>).
    /// </summary>
    public static List<Weg> Rechnen(StadtFassung stand, PyObjekt inhalt, GrafikBibliothek? grafik, GeteilteSzene? geteilt)
    {
        Stadt stadt;
        try
        {
            if (SpielKern.Regeln.Stadt(stand, stand.MitKarte(inhalt), nachsichtig: true) is not Stadt s)
            {
                return [];
            }
            stadt = s;
        }
        catch (Exception fehler) when (fehler is InvalidDataException or IOException or KeyNotFoundException or InvalidCastException or FormatException or OverflowException or SpielFehler)
        {
            // laedt die Stadt nicht, meldet das schon die Pruefung
            return [];
        }
        var spiel = OhneBusAlt.Value ? null : BusSpiel(stand, stadt, grafik, EigeneSzene.Value ? null : geteilt);
        var orte = stadt.Regeln.Select(r => (Id: Py.Str(r["id"]), Name: Py.Str(r["name"]))).ToList();
        var wege = new List<Weg>();
        // Welle A 0.83.0: Wege zu Fuss zwischen Tuer und Haltestelle nur einmal suchen (gleiches Ergebnis, Gegenprobe ohne)
        var merker = MerkerAus.Value ? null : new Busfahrt.Merker();
        // V3b (Weisung P12-481): alle Wege zwischen Tueren und Haltestellen im Voraus (je Start eine Suche, nebeneinander)
        if (merker is not null && spiel?.Linie is { } linie && !VorabAus.Value)
        {
            var tueren = orte.Select(o => spiel.Szene.Ort(o.Id)).OfType<StadtOrt>().Select(o => ((double)o.StehX, (double)o.StehZ)).Distinct().ToList();
            var halte = linie.Halte.Select(h => Busfahrt.Wartepunkt(spiel.Szene.Haltestellen, h.Haltestelle)).OfType<(double X, double Y)>().Distinct().ToList();
            merker.Vorab(spiel.Szene.Laufraster, [.. tueren.Select(t => (t, (IReadOnlyList<(double X, double Y)>)halte)), .. halte.Select(h => (h, (IReadOnlyList<(double X, double Y)>)tueren))], stadt.Zelle);
        }
        for (var i = 0; i < orte.Count; i++)
        {
            for (var j = i + 1; j < orte.Count; j++)
            {
                var w = stadt.Weg(orte[i].Id, orte[j].Id);
                var fuss = w is null ? (long?)null : checked(w.Schritte * stadt.MinutenJeSchritt);
                var hin = fuss is null ? null : spiel?.BusLohntVon(orte[i].Id, orte[j].Id, stadt.Beginn, merker)?.Bus;
                var zurueck = fuss is null ? null : spiel?.BusLohntVon(orte[j].Id, orte[i].Id, stadt.Beginn, merker)?.Bus;
                wege.Add(new Weg(orte[i].Id, orte[j].Id, orte[i].Name, orte[j].Name, fuss, hin, zurueck));
            }
        }
        return [.. wege.OrderByDescending(w => w.Kuerzer ?? long.MaxValue).ThenBy(w => w.VonName, StringComparer.Ordinal).ThenBy(w => w.NachName, StringComparer.Ordinal)];
    }

    /// <summary>Gegenprobe Welle A 0.83.0: Laufzeiten ohne gemerkte Fusswege (wie bis S 0.54.0), je Ablauf.</summary>
    public static bool OhneMerkerFuerTests { get => MerkerAus.Value; set => MerkerAus.Value = value; }
    private static readonly AsyncLocal<bool> MerkerAus = new();

    /// <summary>Gegenprobe V3b (nur Tests, je Ablauf): Wege zu Fuss erst bei Bedarf einzeln suchen (wie bis A 1.27.0).</summary>
    public static bool VorabAusFuerTests { get => VorabAus.Value; set => VorabAus.Value = value; }
    private static readonly AsyncLocal<bool> VorabAus = new();

    /// <summary>Gegenprobe V3c (nur Tests, je Ablauf): die Laufzeiten bauen die Szene immer selbst (wie bis S 0.68.0).</summary>
    public static bool EigeneSzeneFuerTests { get => EigeneSzene.Value; set => EigeneSzene.Value = value; }
    private static readonly AsyncLocal<bool> EigeneSzene = new();

    /// <summary>Spiel fuer die Busrechnung (wie die 3D-Ansicht, ohne Netze); null ohne Haltestellen oder wenn die Szene nicht baut.</summary>

    private static StadtSpiel? BusSpiel(StadtFassung stand, Stadt stadt, GrafikBibliothek? grafik, GeteilteSzene? geteilt)
    {
        if (SpielDaten.Get(stand.Stadtdaten, Haltestellen.Abschnitt) is not List<object?> { Count: > 0 })
        {
            return null;
        }
        // V3c: erst nach der Pruefung des Abschnitts Haltestellen warten (ohne Haltestellen braucht es keine Szene)
        var szene = geteilt?.Warten(stand, grafik);
        try
        {
            using (Nachsicht.Werkzeugansicht())
            {
                var spiel = new StadtSpiel(stadt, StadtbauSpiel.Probestand(stadt.Inhalt), Ansicht3D.MitGebaeuden(grafik, stand), stand.Innenraeume,
                    vorbereitet: szene);
                if (geteilt is not null)
                {
                    geteilt.Genommen = spiel.ZielVorbereitetGenommen;
                }
                spiel.TuerenOeffnenSelbst = true;
                return spiel.Linie is null ? null : spiel;
            }
        }
        catch (Exception fehler) when (fehler is InvalidDataException or KeyNotFoundException or InvalidCastException or FormatException or OverflowException or SpielFehler or StadtbauFehler or ArgumentException)
        {
            // baut die Szene nicht, meldet das die Pruefung; ohne Bus nur zu Fuss
            return null;
        }
    }

    /// <summary>
    /// Gelber Hinweis: EINER fuer alle Wege, die auch mit dem Bus <see cref="GelbAb"/> Minuten oder laenger dauern (Zahl und
    /// laengster Weg mit beiden Zeiten, an der Tuer seines ersten Orts); die einzelnen Wege zeigt die Karte „Laufzeiten“. Stadt 1
    /// hat Wege bis ueber 250 Minuten, ein Hinweis je Weg waere eine lange gelbe Liste (E1).
    /// </summary>
    public static List<StadtbauFund> Pruefen(StadtFassung stand, PyObjekt inhalt, PyObjekt aussen, GrafikBibliothek? grafik = null) =>
        Pruefen(Rechnen(stand, inhalt, grafik), aussen);

    /// <summary>Wie oben zu schon gerechneten Wegen.</summary>
    public static List<StadtbauFund> Pruefen(List<Weg> wege, PyObjekt aussen)
    {
        var lang = wege.Where(w => w.Kuerzer >= GelbAb).ToList();
        if (lang.Count == 0)
        {
            return [];
        }
        var w = lang[0];
        var (x, y) = TuerVon(aussen, w.Von);
        return [new StadtbauFund(Texte.LaufzeitLang(lang.Count, w.VonName, w.NachName, w.Minuten!.Value, w.BusHin, w.BusZurueck), Texte.LaufzeitLangTipp, false, x, y)];
    }

    private static (double?, double?) TuerVon(PyObjekt aussen, string ort)
    {
        var sd = Aussen.Stadtdaten(aussen);
        foreach (var abschnitt in new[] { "zugaenge_neu", "zugaenge" })
        {
            if (SpielDaten.Get(SpielDaten.Get(sd, abschnitt) as PyObjekt ?? [], ort) is PyObjekt z && z["tuer"] is List<object?> t)
            {
                return (Py.F(t[0]), Py.F(t[1]));
            }
        }
        return (null, null);
    }
}
