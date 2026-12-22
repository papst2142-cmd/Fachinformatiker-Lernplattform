using Lernplattform.Core.Spiel;
using Stadtbau.Core;

namespace Stadtbau;

/// <summary>
/// Die 3D-Ansicht (Stadt, Innenraum, „Gebäude entwerfen“) als Teil des Fensters. Sie arbeitet auf demselben <see cref="Projekt"/>
/// und mit demselben Ablauf (Setzen, Waehlen, Massband) wie Karte und Grundriss: die Spalten links und rechts gelten fuer beide.
/// </summary>
public interface IDreiAnsicht
{
    /// <summary>Der Platz mit dem Bild; steht er nicht im Fenster, ruht die Ansicht.</summary>
    FremdFlaeche Platz { get; }

    /// <summary>Ablauf draussen (der der Karte). Vor dem ersten <see cref="Zeigen"/> setzen.</summary>
    AussenAblauf? Aussen { get; set; }

    /// <summary>Ablauf drinnen je Ort (der des Grundrisses).</summary>
    Func<string, InnenAblauf>? Innen { get; set; }

    /// <summary>Stadt des Projekts zeigen und an die Stelle <paramref name="ziel"/> gehen (<see cref="GodotAnsicht.ZielSchalter"/>,
    /// null = die Stadt). Ohne Projekt: die geltende Stadt 1, nur fuer „Gebäude entwerfen“.</summary>
    void Zeigen(Projekt? projekt, string? ziel);

    /// <summary>Meldezeile des Werkzeugs.</summary>
    Action<string>? Meldung { get; set; }

    void Kamera(DreiKamera schritt);

    /// <summary>Die Kamera draussen auf eine Stelle der Karte richten.</summary>
    void Hinfahren(double x, double y);

    /// <summary>Eine Taste (Name wie <c>Key</c>), wo immer der Fokus steht; wahr = verbraucht.</summary>
    bool Taste(string taste, bool strg, bool umschalt);

    DreiVorschau Vorschau { get; set; }

    event Action? VorschauGeaendert;

    /// <summary>„Grenzen messen“: Ergebnis steht danach in der Meldezeile.</summary>
    void GrenzenMessen();
}

public enum DreiKamera
{
    Naeher,
    Weiter,
    Ganz,
    Steiler,
    Flacher,
}

/// <summary>Was 3D zeigt, ohne das Projekt zu aendern.</summary>
public sealed record DreiVorschau(bool Nacht = false, Jahreszeit Jahreszeit = Jahreszeit.Sommer, string? Fest = null);
