namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle Grafik G2b (A 1.45.0, Weisung P12-567): wer gerade an der 3D-Flaeche arbeitet. Ein Bild entsteht in Teilen: vorn rechnet die
/// Oberflaeche die Lage (<see cref="Wer.Vorne"/>), hinten zeichnet der eigene Zeichen-Strang (<see cref="Wer.Hinten"/>); haengt die
/// Oberflaeche, zeichnet der Strang ein Zwischenbild (<see cref="Wer.Zwischen"/>). Nie zwei zugleich: so teilen sich beide Faeden
/// die Daten der Flaeche ohne Sperre im Bild. Nur Zahlen, kein OpenGL (in Tests pruefbar).
/// </summary>
public sealed class Zeichenplatz
{
    /// <summary>Wer den Platz gerade hat.</summary>
    public enum Wer
    {
        Frei = 0,
        Vorne = 1,
        Hinten = 2,
        Zwischen = 3,
    }

    private int _wer;

    /// <summary>Wer den Platz jetzt hat.</summary>
    public Wer Jetzt => (Wer)Volatile.Read(ref _wer);

    /// <summary>Platz nehmen, wenn er frei ist; Rueckgabe: genommen?</summary>
    public bool Nehmen(Wer wer) => wer != Wer.Frei && Interlocked.CompareExchange(ref _wer, (int)wer, (int)Wer.Frei) == (int)Wer.Frei;

    /// <summary>Platz von <paramref name="von"/> an <paramref name="an"/> weitergeben (nur, wer ihn hat).</summary>
    public void Weitergeben(Wer von, Wer an)
    {
        if (Interlocked.CompareExchange(ref _wer, (int)an, (int)von) != (int)von)
        {
            throw new InvalidOperationException("Zeichenplatz: " + von + " hat den Platz nicht (" + Jetzt + ")");
        }
    }

    /// <summary>Platz freigeben (nur, wer ihn hat).</summary>
    public void Freigeben(Wer von) => Weitergeben(von, Wer.Frei);

    /// <summary>Nach einem Fehler: Platz sofort frei, egal wer ihn hatte.</summary>
    public void Zuruecksetzen() => Volatile.Write(ref _wer, (int)Wer.Frei);
}

/// <summary>
/// Welle Grafik G2b: Regeln des eigenen Zeichen-Strangs (Notschalter, wann ein Zwischenbild kommt, Pruefung der Luecke Z2).
/// </summary>
public static class Zeichenstrangwahl
{
    /// <summary>Versteckter Notschalter (Nico 3a): „aus“ oder „0“ = ohne eigenen Strang wie bis A 1.44.0.</summary>
    public const string NotschalterName = "LERNPLATTFORM_3D_STRANG";

    /// <summary>Kam so lange (in Takten) kein Bild, fragt der Strang die Oberflaeche mit einem kleinen Auftrag, ob sie frei ist.</summary>
    public const double PulsNachTakten = 0.5;

    /// <summary>Wartet dieser Auftrag so lange (in Takten), haengt die Oberflaeche: Zwischenbild.</summary>
    public const double HaengtNachTakten = 0.25;

    /// <summary>Kleinster Abstand zweier Bilder in Takten (ohne Bildbremse).</summary>
    public const double AbstandTakte = 0.5;

    /// <summary>Hoechstens so viele Takte darf beim 200-ms-Block zwischen zwei gezeigten Bildern liegen (Z2).</summary>
    public const double LueckeHoechstensTakte = 2;

    /// <summary>Grund fuer den Weg ohne eigenen Strang aus dem Notschalter (null = Strang erlaubt).</summary>
    public static string? OhneStrang(string? notschalter) =>
        notschalter?.Trim() is { } w && (string.Equals(w, "aus", StringComparison.OrdinalIgnoreCase) || w == "0")
            ? "Notschalter " + NotschalterName + "=" + w : null;

    /// <summary>Kleinster Abstand zweier Bilder in ms: ein Takt, mit Bildbremse deren Abstand.</summary>
    public static double Mindestabstand(double taktMs, double bremseMs) => Math.Max(AbstandTakte * taktMs, bremseMs);

    /// <summary>Kam so lange (in Takten, bei Bildbremse nach ihrem Abstand) kein Bild, ist die Oberflaeche zu spaet (auch ohne Auftrag).</summary>
    public const double SpaetTakte = 1.25;

    /// <summary>Ab so vielen ms seit dem letzten Bild ist die Oberflaeche zu spaet (<see cref="SpaetTakte"/>, bei Bildbremse deren Abstand und ein Viertel Takt).</summary>
    public static double SpaetAbMs(double taktMs, double bremseMs) => Math.Max(SpaetTakte * taktMs, bremseMs + (0.25 * taktMs));

    /// <summary>
    /// Zwischenbild jetzt? Ja, wenn die Oberflaeche haengt (der kleine Auftrag an sie wartet seit <see cref="HaengtNachTakten"/> Takten)
    /// oder zu spaet ist (<see cref="SpaetAbMs"/>), und seit dem letzten Bild mindestens der <see cref="Mindestabstand"/> vergangen ist.
    /// </summary>
    public static bool ZwischenbildJetzt(double pulsWartetMs, double seitBildMs, double taktMs, double bremseMs) =>
        (pulsWartetMs >= HaengtNachTakten * taktMs || seitBildMs >= SpaetAbMs(taktMs, bremseMs)) && seitBildMs >= Mindestabstand(taktMs, bremseMs);

    /// <summary>
    /// Takt fuer die Pruefung der Luecke: der Takt des Bildschirms, auf einem Rechner, der langsamer zeichnet, der mittlere Abstand
    /// der Bilder vor dem Block (mehr als ein Bild je Takt kann kein Rechner zeigen).
    /// </summary>
    public static double TaktFuerPruefung(double taktMs, IReadOnlyList<double> abstaendeVorherMs)
    {
        if (abstaendeVorherMs.Count == 0)
        {
            return taktMs;
        }
        var sortiert = abstaendeVorherMs.OrderBy(a => a).ToArray();
        return Math.Max(taktMs, sortiert[sortiert.Length / 2]);
    }

    /// <summary>Abstaende in ms zwischen aufeinanderfolgenden Zeitpunkten (ms).</summary>
    public static double[] Abstaende(IReadOnlyList<double> zeitenMs)
    {
        var a = new double[Math.Max(0, zeitenMs.Count - 1)];
        for (var i = 1; i < zeitenMs.Count; i++)
        {
            a[i - 1] = zeitenMs[i] - zeitenMs[i - 1];
        }
        return a;
    }

    /// <summary>
    /// Groesste Luecke zwischen gezeigten Bildern im Fenster [<paramref name="vonMs"/>, <paramref name="bisMs"/>] (alle Zeiten in ms):
    /// vom letzten Bild vor dem Fenster bis zum ersten danach zaehlt mit. Kein Bild im Fenster = die ganze Spanne.
    /// </summary>
    public static double GroessteLuecke(IReadOnlyList<double> zeitenMs, double vonMs, double bisMs)
    {
        var vorher = vonMs;
        var groesste = 0.0;
        foreach (var t in zeitenMs)
        {
            if (t <= vonMs)
            {
                vorher = t;
                continue;
            }
            groesste = Math.Max(groesste, t - vorher);
            vorher = t;
            if (t >= bisMs)
            {
                return groesste;
            }
        }
        return Math.Max(groesste, bisMs - vorher);
    }
}
