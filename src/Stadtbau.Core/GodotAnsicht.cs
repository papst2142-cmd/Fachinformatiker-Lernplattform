using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Core;

/// <summary>
/// S 0.82.0 (Weisung P12-959, Plan P456-03 Stufe W1 "Ansicht + Speichern", WG-01 Fragen 1a-5a): das Werkzeug in Godot (Test).
/// Wahl "Ansicht: bisher / Godot (Test)" in den Werkzeug-Einstellungen (<see cref="WerkzeugEinstellungen.AnsichtGodot"/>);
/// mit "Godot (Test)" oeffnet der Knopf "3D-Ansicht" das Godot-Werkzeug (Programm <c>ansicht/Ansicht.exe</c> im Paket) mit dem
/// offenen Projekt in einem eigenen Fenster; das bisherige Werkzeug speichert vorher und wartet bis zum Ende (nie zwei Programme,
/// die dieselbe Projektdatei schreiben), danach liest es die Datei neu. Oeffnen und Speichern laufen fuer beide ueber
/// <see cref="Projekt"/> (diese Klasse); Godot zeigt nur an. Die Stadt rechnet das Godot-Werkzeug wie das Spiel (WG-01 Frage 3a).
/// </summary>
public static class GodotAnsicht
{
    /// <summary>Unterordner des Godot-Werkzeugs im Programmordner (Velopack-Paket des Werkzeugs).</summary>
    public const string Ordner = "ansicht";

    /// <summary>Programm unter Windows (Linux-Pruefbau nur in CI und Container: <see cref="DateiLinux"/>).</summary>
    public const string Datei = "Ansicht.exe";

    public const string DateiLinux = "Ansicht";

    /// <summary>Startet das Godot-Werkzeug mit den Argumenten und wartet auf sein Ende; null = auf diesem System nicht
    /// verfuegbar (fehlt im Paket, Android bis W5): Wahl ausgegraut, kein toter Knopf.</summary>
    public static Func<IReadOnlyList<string>, Task<int>>? Starter { get; set; }

    public static bool Verfuegbar => Starter is not null;

    /// <summary>Abzweig am Knopf "3D-Ansicht": Godot-Werkzeug statt der bisherigen 3D-Ansicht (gewaehlt und vorhanden).</summary>
    public static bool StattBisher(Werkzeugordner o) => Verfuegbar && WerkzeugEinstellungen.AnsichtGodot(o);

    /// <summary>Befehlszeile fuer das Godot-Werkzeug (nach <c>--</c>): Datenordner und Projektdatei (null = Projektliste). Weisung
    /// P12-964: dazu die Vorschau des bisherigen Werkzeugs (Tag/Nacht, Jahreszeit, Fest; <paramref name="vorschau"/>, Vorgabe wie
    /// dort Tag, Sommer, kein Fest) und seine Skalierung (Schriftgroesse der Leiste nach der Systemskalierung, G3).</summary>
    public static List<string> Argumente(Werkzeugordner o, string? projektDatei, Ansicht3D.Einstellung? vorschau = null, double skalierung = 1.0)
    {
        var a = new List<string> { "--", "--daten", o.Wurzel };
        if (projektDatei is not null)
        {
            a.Add("--projekt");
            a.Add(projektDatei);
        }
        var v = vorschau ?? Ansicht3D.Einstellung.Standard;
        a.AddRange(["--uhr", v.Nacht ? "nacht" : "tag", "--jahreszeit", JahreszeitArg(v.Jahreszeit), "--fest", v.Fest ?? KeinFest,
            "--skalierung", Math.Clamp(skalierung, 1.0, 4.0).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)]);
        return a;
    }

    /// <summary>Wert von <c>--fest</c> ohne Fest.</summary>
    public const string KeinFest = "kein";

    /// <summary>Wahl "Jahreszeit" (gleiche Woerter wie die Vorschau des bisherigen Werkzeugs) mit dem Wert der Befehlszeile.</summary>
    public static readonly IReadOnlyList<(string Name, Lernplattform.Core.Spiel.Jahreszeit Wert)> Jahreszeiten =
    [
        ("Frühling", Lernplattform.Core.Spiel.Jahreszeit.Fruehling), ("Sommer", Lernplattform.Core.Spiel.Jahreszeit.Sommer),
        ("Herbst", Lernplattform.Core.Spiel.Jahreszeit.Herbst), ("Winter", Lernplattform.Core.Spiel.Jahreszeit.Winter),
    ];

    /// <summary>Wahl "Fest" (gleiche Woerter wie die Vorschau des bisherigen Werkzeugs); Wert null = kein Fest.</summary>
    public static readonly IReadOnlyList<(string Name, string? Wert)> Feste =
    [
        (Texte.KeinFest, null), ("Ostern", Lernplattform.Core.Spiel.Festzeit.Ostern), ("Halloween", Lernplattform.Core.Spiel.Festzeit.Halloween),
        ("Weihnachten", Lernplattform.Core.Spiel.Festzeit.Weihnachten), ("Silvester", Lernplattform.Core.Spiel.Festzeit.Silvester),
    ];

    public static string JahreszeitArg(Lernplattform.Core.Spiel.Jahreszeit j) => j.ToString().ToLowerInvariant();

    /// <summary>Jahreszeit aus <c>--jahreszeit</c>; null = Vorgabe Sommer (wie die Vorschau des bisherigen Werkzeugs).</summary>
    public static Lernplattform.Core.Spiel.Jahreszeit JahreszeitAus(string? arg) => arg is null ? Ansicht3D.Einstellung.Standard.Jahreszeit
        : Jahreszeiten.Select(j => j.Wert).Cast<Lernplattform.Core.Spiel.Jahreszeit?>().FirstOrDefault(j => JahreszeitArg(j!.Value) == arg)
          ?? throw new ArgumentException("--jahreszeit unbekannt: " + arg);

    /// <summary>Fest aus <c>--fest</c> ("kein" = keins); null = Vorgabe kein Fest.</summary>
    public static string? FestAus(string? arg) => arg is null or KeinFest ? null
        : Feste.Any(f => f.Wert == arg) ? arg : throw new ArgumentException("--fest unbekannt: " + arg);

    /// <summary>Projekt oeffnen wie "Projekt öffnen" des bisherigen Werkzeugs (Spieldaten nach seiner Basis-Fassung).</summary>
    public static Projekt Oeffnen(string datei, Spieldatenvorrat vorrat, Werkzeugordner ablage) =>
        Projekt.Oeffnen(datei, vorrat.FuerProjekt(File.ReadAllBytes(datei)), ablage);

    /// <summary>Die Stadt des Projekts, wie sie das Spiel nach einem Export zeigen wuerde (Eingabe fuer die Rechnung der Stadt).</summary>
    public static StadtFassung Stadt(Projekt p) => p.Stand();

    /// <summary>Eine Fassung von Stadt 1 nur ansehen (ohne Projekt, nichts wird gespeichert).</summary>
    public static StadtFassung Fassung(Func<string, byte[]?> lesen, long nummer) => AktiveFassung.LadenNummer(lesen, nummer);

    /// <summary>Alle Fassungen von Stadt 1 im Programm (0 bis zur geltenden), aufsteigend.</summary>
    public static List<long> Fassungen(Func<string, byte[]?> lesen)
    {
        var liste = new List<long>();
        var aktiv = AktiveFassung.AktiveNummer(lesen);
        for (long n = 0; n <= aktiv; n++)
        {
            liste.Add(n);
        }
        return liste;
    }

    /// <summary>Speichern wie "Projekt speichern" des bisherigen Werkzeugs (von Hand, mit Sicherung).</summary>
    public static void Speichern(Projekt p) => p.Speichern(vonHand: true);
}
