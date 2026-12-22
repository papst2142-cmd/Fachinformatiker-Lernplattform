namespace Stadtbau.Core;

/// <summary>
/// 3D-Fenster des Werkzeugs auf einem kleinen Schirm (S 0.84.0, Emulator-Lauf 1712): Kopfleiste, linke und rechte Leiste verdeckten auf
/// einem Handy fast die ganze Stadt, ein Tipp auf den Boden traf immer eine Leiste. Auf einem kleinen Schirm ist darum hoechstens eine
/// Leiste offen; eine schmale Zeile oben klappt sie auf und zu. Wer ein Stueck zum Setzen waehlt oder die Ansicht wechselt, sieht wieder
/// die Stadt. Auf einem grossen Schirm bleibt alles offen wie bisher.
/// </summary>
public sealed class LeistenKlappen
{
    /// <summary>Kleinster Schirm (Bildpunkte geteilt durch die Skalierung), auf dem alle Leisten zugleich Platz haben.</summary>
    public const double BreiteAb = 1100, HoeheAb = 620;

    public enum Teil
    {
        Keins,
        Menue,
        Links,
        Rechts,
    }

    public bool Klein { get; private set; }

    public Teil Offen { get; private set; }

    public static bool IstKlein(double breite, double hoehe, double skalierung) =>
        breite / skalierung < BreiteAb || hoehe / skalierung < HoeheAb;

    /// <summary>Neue Groesse des Fensters; true = klein und gross haben gewechselt.</summary>
    public bool Groesse(double breite, double hoehe, double skalierung)
    {
        var klein = IstKlein(breite, hoehe, skalierung);
        if (klein == Klein)
        {
            return false;
        }
        (Klein, Offen) = (klein, Teil.Keins);
        return true;
    }

    /// <summary>Knopf der schmalen Zeile: auf, beim zweiten Tippen wieder zu.</summary>
    public void Druecken(Teil teil) => Offen = Offen == teil ? Teil.Keins : teil;

    /// <summary>Stueck gewaehlt, gespeichert oder Ansicht gewechselt: die Stadt wieder frei.</summary>
    public void Zuklappen() => Offen = Teil.Keins;

    /// <summary>Darf die Leiste zu sehen sein? Ohne offene Stadt bleibt das Menue offen, sonst waere nichts zu waehlen.</summary>
    public bool Zeigen(Teil teil, bool stadtOffen = true) =>
        !Klein || Offen == teil || (teil == Teil.Menue && !stadtOffen);
}
