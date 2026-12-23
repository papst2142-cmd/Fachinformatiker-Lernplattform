namespace Stadtbau.Bausteine;

/// <summary>Welche Dateien eine Dateiauswahl zeigt („*.fistadt“).</summary>
public sealed record Dateiart(string Name, IReadOnlyList<string> Muster);

/// <summary>Was nur das laufende Programm kann (Godot am PC oder Tablet); in Tests durch Attrappen ersetzt.</summary>
public interface IPlattform
{
    /// <summary>Adresse im Browser oeffnen.</summary>
    Task<bool> OeffnenAsync(Uri adresse);

    /// <summary>Datei auswaehlen; null = abgebrochen. Der Aufrufer schliesst den Strom.</summary>
    Task<(string Name, Stream Inhalt)?> DateiOeffnenAsync(string titel, Dateiart art);

    /// <summary>Datei an einen gewaehlten Ort schreiben; null = abgebrochen, sonst der Name.</summary>
    Task<string?> DateiSpeichernAsync(string titel, string vorschlag, Dateiart art, byte[] inhalt);

    /// <summary>Bildschirm fuer die Hardware-Angaben (Bildpunkte, Skalierung, Bildrate).</summary>
    string? BildschirmText(Wurzel fenster);

    /// <summary>Text in die Zwischenablage des Systems.</summary>
    void Kopieren(string text);

    /// <summary>Statusleiste und Tasten am Tablet zeigen oder verbergen.</summary>
    void Systemleisten(bool sichtbar);
}

public static class Plattform
{
    public static IPlattform? Aktuell { get; set; }
}
