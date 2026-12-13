using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 1.58.0 (Weisung P12-747, Nico 10.12.2026 "C aber 15min nicht 13min", Sammelliste 560): wie viele Spielminuten das
/// Gehen kostet, als Bruch <see cref="Minuten"/> je <see cref="Schritte"/> (Stadt 1 ab der neuen Fassung 13 je 105: ein Spieltag
/// 07:00-20:00 = 780 Minuten = 6 300 Schritte = 15 Minuten reines Gehen bei 7 Schritten je Sekunde; seit A 1.62.0 Fassung 8 mit
/// 65 je 144, Weisung P12-876: 1 728 Schritte = 24 Minuten reines Gehen der 3D-Figur bei 3,0 m/s; seit A 1.63.0 Fassung 9 mit 65 je 288, Weisung P12-904:
/// 3 456 Schritte = 24 Minuten bei 6,0 m/s). Bis A 1.58.0 galt
/// "1 Minute je Schritt" (Nenner 1; Fassung 0: 2 Minuten je Schritt).
/// <para>
/// Ohne Rundungsdrift: ein Weg kostet nicht seine eigenen Schritte abgerundet, sondern den Zuwachs der abgerundeten Summe
/// aller Fussschritte des Tages (<see cref="Kosten"/>). Die Minuten eines Tags sind damit immer genau
/// <c>Schritte des Tages × Minuten / Schritte</c> (abgerundet), egal in wie viele Wege sie geteilt sind. Mit Nenner 1 ist das
/// genau die alte Rechnung <c>n × Minuten</c> (alte Fassungen rechnen bitgleich). Nur ganze Zahlen, jede Rechnung
/// <c>checked</c>.
/// </para>
/// </summary>
public readonly record struct Gehuhr(long Minuten, long Schritte)
{
    /// <summary>Regel bis A 1.58.0 (Fassungen 1-6 der Stadt 1): 1 Minute je Schritt.</summary>
    public static Gehuhr EineMinuteJeSchritt => new(1, 1);

    /// <summary>Schluessel des Nenners in der Uhr der Stadt-Datei (<c>stadtdaten.uhr</c>, ab Formatversion 8 der Stadt-Datei).</summary>
    public const string NennerSchluessel = "schritte_je_minuten";

    /// <summary>Hat die Uhr dieser Stadtdaten einen Nenner (dann braucht die Stadt-Datei Formatversion 8)?</summary>
    public static bool HatNenner(PyObjekt? stadtdaten) =>
        stadtdaten is not null && Py.Hat(stadtdaten, "uhr") && stadtdaten["uhr"] is PyObjekt uhr && Py.Hat(uhr, NennerSchluessel);

    /// <summary>Gilt die Regel (beide Teile mindestens 1)?</summary>
    public bool Gueltig => Minuten >= 1 && Schritte >= 1;

    /// <summary>
    /// Minuten fuer <paramref name="schritte"/> neue Schritte, wenn heute schon <paramref name="vorher"/> Schritte gegangen sind:
    /// <c>⌊(vorher + n) × M / S⌋ − ⌊vorher × M / S⌋</c>. Negative Werte gibt es nicht (dann 0).
    /// </summary>
    public long Kosten(long vorher, long schritte)
    {
        if (schritte <= 0 || !Gueltig)
        {
            return 0;
        }
        var v = Math.Max(0, vorher);
        return checked((checked(checked(v + schritte) * Minuten) / Schritte) - (checked(v * Minuten) / Schritte));
    }

    /// <summary>
    /// Spielminuten je Zelle im Bus (Weisung P12-753, Nico Frage 1 = a: der Bus bleibt doppelt so schnell wie Gehen, Stadt 1 neu
    /// 13 Minuten je 210 Zellen). Ohne Nenner (alte Fassungen) wie bis A 1.58.0 <see cref="Busfahrt.MinutenJeZelleBus"/>.
    /// </summary>
    public double BusMinutenJeZelle => Schritte == 1 ? Busfahrt.MinutenJeZelleBus : (double)Minuten / checked(2 * Schritte);

    /// <summary>
    /// Laengster Takt in Spielminuten (Weisung P12-753, Nico a: "Takt und Warten im gleichen Mass kleiner"): ohne Nenner wie bis
    /// A 1.58.0 <see cref="Busfahrt.TaktHoechstens"/> (15 Minuten bei 1 Minute je Schritt), sonst im Verhaeltnis der Uhr
    /// (Stadt 1 neu 15 × 13 / 105 = 1,86 Minuten), damit Warten gegenueber Gehen gleich viel kostet wie heute.
    /// </summary>
    public double TaktHoechstens => Schritte == 1 ? Busfahrt.TaktHoechstens : Busfahrt.TaktHoechstens * Minuten / Schritte;

    /// <summary>
    /// Welle A 1.58.0 (Weisung P12-763 Frage 1 = b): Wert, mit dem ein Weg zu Fuss gegen <see cref="Busfahrt.Plan.Vergleich"/>
    /// steht. Ohne Nenner die Minuten (wie bis A 1.58.0), mit Nenner die Schritte: so entscheidet der Bus in Bruchteilen von
    /// Minuten im selben Verhaeltnis wie mit einer Minute je Schritt; Anzeige und Buchung bleiben ganze Minuten.
    /// </summary>
    public long Vergleichswert(long schritte, long minuten) => Schritte == 1 ? minuten : schritte;
}
