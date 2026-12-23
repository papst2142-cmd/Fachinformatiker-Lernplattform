using Lernplattform.Core.Spiel;
using Lernplattform.Core.Stadtbau;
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

    /// <summary>Die Stelle der Karte in der Mitte des Bilds; null, solange keine Stadt zu sehen ist.</summary>
    (double X, double Y)? Mitte { get; }

    /// <summary>Eine Taste (Name wie <c>Key</c>), wo immer der Fokus steht; wahr = verbraucht.</summary>
    bool Taste(string taste, bool strg, bool umschalt);

    DreiVorschau Vorschau { get; set; }

    event Action? VorschauGeaendert;

    /// <summary>„Grenzen messen“: Ergebnis steht danach in der Meldezeile.</summary>
    void GrenzenMessen();

    /// <summary>„Gebäude entwerfen“: das Bild kommt von hier, Teile, Auswahl und Knoepfe stehen im Fenster.</summary>
    IDreiEntwurf Entwurf { get; }
}

/// <summary>Der Editor „Gebäude entwerfen“ der 3D-Ansicht. Ein angefangenes Gebaeude bleibt offen, bis es geschlossen wird.</summary>
public interface IDreiEntwurf
{
    /// <summary>Das offene Gebaeude, null = keins.</summary>
    EntwurfAblauf? Ablauf { get; }

    IReadOnlyList<StadtbauFund> Funde { get; }

    bool Raster { get; set; }

    bool Nacht { get; set; }

    /// <summary>Gebaeude, Auswahl, Ebene oder ein Schalter ist anders.</summary>
    event Action? Geaendert;

    /// <summary>Der Editor ist bereit und es ist kein Gebaeude offen: neu anfangen oder weiterbauen (<see cref="Oeffnen"/>).</summary>
    event Action? Bereit;

    /// <summary>„Zurück“ am Tablet.</summary>
    event Action? ZurueckGewuenscht;

    void Oeffnen(Blueprint? weiter);

    /// <summary>Ohne Rueckfrage schliessen.</summary>
    void Schliessen();

    /// <summary>Teil zum Setzen waehlen (null = wieder waehlen statt setzen).</summary>
    void TeilWaehlen(string? id);

    void EbeneSetzen(int ebene);

    /// <summary>Den Innenraum beim Speichern neu vorschlagen.</summary>
    void InnenraumNeu();

    /// <summary>Als Blueprint speichern: null = gespeichert, sonst der Grund.</summary>
    string? Speichern(string name);

    /// <summary>Die Kamera um das Gebaeude drehen.</summary>
    void KameraDrehen();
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
