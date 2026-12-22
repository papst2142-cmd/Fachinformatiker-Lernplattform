using Texte = Stadtbau.Core.Texte;

namespace Stadtbau.Oberflaeche;

/// <summary>
/// Sammelliste 378 (Weisung P12-298, Nico): Spielgeschichte, Quests und Questgeber liegen unter EINEM Bereich „Spiel“. Ein Tipp
/// darauf oeffnet die zuletzt gewaehlte Seite (zuerst die Spielgeschichte). Seit S 0.84.0 stehen die drei Seiten daneben in der
/// Kopfzeile, dort, wo die Stadt „Karte | 3D“ hat: sie verdecken nichts und brauchen keinen Tipp zum Aufklappen.
/// </summary>
public sealed partial class Hauptansicht
{
    /// <summary>Die Seiten unter „Spiel“ in der Reihenfolge der Kopfzeile.</summary>
    public static readonly string[] SpielSeiten = [Texte.Spielgeschichte, Texte.Quests, Texte.Questgeber];

    private readonly ContentControl _spielSeite = new();
    private Border _spielRahmen = null!;
    private string? _spielZuletzt;

    /// <summary>Start-Test: die drei Seiten in der Kopfzeile.</summary>
    internal Border SpielRahmen => _spielRahmen;

    /// <summary>Eine Seite unter „Spiel“ in die Ansicht setzen.</summary>
    private void SpielSeiteSetzen(Control seite)
    {
        _spielZuletzt = _seite ?? Texte.Spielgeschichte;
        _spielSeite.Content = seite;
        _inhalt.Content = _spielSeite;
    }

    /// <summary>Bereich „Spiel“: die zuletzt gewaehlte Seite oeffnen.</summary>
    private void SpielOeffnen()
    {
        if (!_geschichteOffen)
        {
            ReiterGedrueckt(_spielZuletzt ?? Texte.Spielgeschichte);
        }
    }
}
