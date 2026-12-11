namespace Lernplattform.Core.Dashboard;

/// <summary>
/// A 1.58.4 (Weisung P12-863 Punkt 3, Lenovo A 1.58.3: Dashboard baute 3 s nach dem Zeigen mitten im Scrollen alle Karten neu,
/// 87 ms Aufbau + 67 ms Layout, obwohl sich nichts geaendert hatte): vergleicht zwei Dashboard-Staende in ALLEN Werten, auch in
/// den Listen (die Records vergleichen Listen sonst nur als Verweis). Gleich = das Dashboard zeigte dasselbe; dann muss die Seite
/// nicht neu bauen. Eine Zahl ist nur gleich, wenn sie bitgleich ist (double.Equals, wie die Anzeige sie rundet, ist egal).
/// </summary>
public static class DashboardGleich
{
    /// <summary>true, wenn <paramref name="a"/> und <paramref name="b"/> in jedem Wert gleich sind (beide null = gleich).</summary>
    public static bool Gleich(DashboardWerte? a, DashboardWerte? b)
    {
        if (ReferenceEquals(a, b))
        {
            return true;
        }
        if (a is null || b is null)
        {
            return false;
        }
        return a.Zustand == b.Zustand
            && a.Banner == b.Banner
            && a.Bearbeitet == b.Bearbeitet
            && a.InhalteGesamt == b.InhalteGesamt
            && a.Lernserie == b.Lernserie
            && a.Tagesziel == b.Tagesziel
            && a.Faellig == b.Faellig
            && a.Kennzahlen.SequenceEqual(b.Kennzahlen)
            && a.Quote == b.Quote
            && a.Verlauf.SequenceEqual(b.Verlauf)
            && a.Fachbereiche.SequenceEqual(b.Fachbereiche)
            && a.Aktivitaeten.SequenceEqual(b.Aktivitaeten)
            && Gleich(a.Kalender, b.Kalender)
            && a.Ap1Themen.SequenceEqual(b.Ap1Themen)
            && a.Ap2Themen.SequenceEqual(b.Ap2Themen)
            && Liste(a.Reinzoom, b.Reinzoom, Gleich);
    }

    private static bool Gleich(DashboardKalender a, DashboardKalender b) =>
        a.Jahr == b.Jahr && a.Monat == b.Monat && a.Titel == b.Titel && a.Lerntage.SequenceEqual(b.Lerntage)
        && Liste(a.Wochen, b.Wochen, (x, y) => x.SequenceEqual(y));

    private static bool Gleich(DashboardReinzoom a, DashboardReinzoom b) =>
        a.Fachbereich == b.Fachbereich && a.Titel == b.Titel && Liste(a.Themen, b.Themen, Gleich);

    private static bool Gleich(DashboardZoomThema a, DashboardZoomThema b) =>
        a.Id == b.Id && a.Name == b.Name && a.Kurz == b.Kurz && a.Heatmap.SequenceEqual(b.Heatmap)
        && a.Wissen.Equals(b.Wissen) && a.Antworten == b.Antworten && a.Richtig.Equals(b.Richtig) && a.Notiz == b.Notiz;

    private static bool Liste<T>(IReadOnlyList<T> a, IReadOnlyList<T> b, Func<T, T, bool> gleich)
    {
        if (a.Count != b.Count)
        {
            return false;
        }
        for (var i = 0; i < a.Count; i++)
        {
            if (!gleich(a[i], b[i]))
            {
                return false;
            }
        }
        return true;
    }
}
