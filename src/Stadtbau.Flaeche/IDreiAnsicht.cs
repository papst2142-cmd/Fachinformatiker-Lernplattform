using Stadtbau.Core;

namespace Stadtbau;

/// <summary>
/// Die 3D-Ansicht (Stadt, Innenraum, „Gebäude entwerfen“) als Teil des Fensters. Sie arbeitet auf demselben <see cref="Projekt"/>
/// wie Karte und Grundriss: jede Aenderung steht sofort in beiden, „Rückgängig“ gilt fuer beide.
/// </summary>
public interface IDreiAnsicht
{
    /// <summary>Der Platz mit dem Bild; steht er nicht im Fenster, ruht die Ansicht.</summary>
    FremdFlaeche Platz { get; }

    /// <summary>Stadt des Projekts zeigen und an die Stelle <paramref name="ziel"/> gehen (<see cref="GodotAnsicht.ZielSchalter"/>,
    /// null = die Stadt). Ohne Projekt: die geltende Stadt 1, nur fuer „Gebäude entwerfen“.</summary>
    void Zeigen(Projekt? projekt, string? ziel);

    /// <summary>Meldezeile des Werkzeugs.</summary>
    Action<string>? Meldung { get; set; }
}
