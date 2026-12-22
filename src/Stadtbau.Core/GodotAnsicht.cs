using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Core;

/// <summary>
/// Das 3D-Fenster des Werkzeugs (Godot, Programm <c>ansicht/Ansicht.exe</c> im Paket; seit S 0.82.0 zur Wahl, seit S 0.84.0 die
/// einzige 3D-Ansicht). Das Werkzeug speichert vorher, startet es mit dem offenen Projekt und wartet bis zum Ende (nie zwei
/// Programme, die dieselbe Projektdatei schreiben), danach liest es die Datei neu. Oeffnen und Speichern laufen fuer beide ueber
/// <see cref="Projekt"/> (diese Klasse). Die Stadt rechnet das Fenster wie das Spiel (WG-01 Frage 3a).
/// </summary>
public static class GodotAnsicht
{
    /// <summary>Unterordner des Godot-Werkzeugs im Programmordner (Velopack-Paket des Werkzeugs).</summary>
    public const string Ordner = "ansicht";

    /// <summary>Programm unter Windows (Linux-Pruefbau nur in CI und Container: <see cref="DateiLinux"/>).</summary>
    public const string Datei = "Ansicht.exe";

    public const string DateiLinux = "Ansicht";

    /// <summary>Startet das Godot-Werkzeug mit den Argumenten und wartet auf sein Ende; null = auf diesem System nicht
    /// verfuegbar (fehlt im Paket, Android-APK ohne Godot-Teil): Wahl ausgegraut, kein toter Knopf.</summary>
    public static Func<IReadOnlyList<string>, Task<int>>? Starter { get; set; }

    public static bool Verfuegbar => Starter is not null;

    /// <summary>Befehlszeile fuer das Godot-Werkzeug (nach <c>--</c>): Datenordner und Projektdatei (null = Projektliste). Weisung
    /// P12-964: dazu die Vorschau des bisherigen Werkzeugs (Tag/Nacht, Jahreszeit, Fest; <paramref name="vorschau"/>, Vorgabe wie
    /// dort Tag, Sommer, kein Fest) und seine Skalierung (Schriftgroesse der Leiste nach der Systemskalierung, G3).</summary>
    public static List<string> Argumente(Werkzeugordner o, string? projektDatei, Ansicht3D.Einstellung? vorschau = null, double skalierung = 1.0,
        string? ziel = null)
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
        if (ziel is not null)
        {
            a.AddRange([ZielSchalter, ziel]);
        }
        return a;
    }

    /// <summary>S 0.84.0: Schalter <c>--ziel</c>: wohin das Fenster gleich geht, sobald die Stadt steht. Die Knoepfe „In 3D bauen“,
    /// „Räume des Spiels“ und „Gebäude entwerfen“ des Werkzeugs oeffnen damit genau die Stelle, an der man gerade ist.</summary>
    public const string ZielSchalter = "--ziel";

    /// <summary>Ziel: der Editor „Gebäude entwerfen“.</summary>
    public const string ZielEntwurf = "entwurf";

    private const string ZielInnenVor = "innen:";

    /// <summary>Ziel: ein Innenraum oder ein Raum des Spiels in 3D.</summary>
    public static string ZielInnen(string ort) => ZielInnenVor + ort;

    /// <summary>Ort aus einem Ziel (<see cref="ZielInnen"/>) oder null.</summary>
    public static string? InnenAus(string? ziel) => ziel is not null && ziel.StartsWith(ZielInnenVor, StringComparison.Ordinal) ? ziel[ZielInnenVor.Length..] : null;

    /// <summary>S 0.84.0 (Weisung P12-1008, Android): Schalter <c>--austausch &lt;ordner&gt;</c>. Auf Android laeuft das Godot-Werkzeug als
    /// Activity im Prozess ":ansicht" derselben APK (kein Prozess, auf dessen Ende das Werkzeug warten kann); es schreibt beim
    /// Beenden (Zurueck-Taste, Fenster zu) <see cref="EndeDatei"/> in den Ordner, die App wartet darauf. Am PC fehlt der Schalter.</summary>
    public const string AustauschSchalter = "--austausch";

    /// <summary>Datei, die das Godot-Werkzeug beim Beenden in den Austausch-Ordner schreibt (Inhalt: Uhrzeit in ms).</summary>
    public const string EndeDatei = "ende.txt";

    /// <summary>Unterordner des Austauschs im Datenordner des Werkzeugs (nur Android).</summary>
    public const string AustauschOrdnername = "ansicht_austausch";

    /// <summary>Austausch-Ordner im Datenordner <paramref name="wurzel"/> (nur Android).</summary>
    public static string AustauschOrdner(string wurzel) => Path.Combine(wurzel, AustauschOrdnername);

    /// <summary>Datenordner aus der Befehlszeile (Wert nach <c>--daten</c>) oder null.</summary>
    public static string? DatenAus(IReadOnlyList<string> argumente)
    {
        for (var i = 0; i + 1 < argumente.Count; i++)
        {
            if (argumente[i] == "--daten")
            {
                return argumente[i + 1];
            }
        }
        return null;
    }

    /// <summary>ende.txt schreiben: erst Nebendatei, dann umbenennen (die App sieht nie eine halbe Datei).</summary>
    public static void EndeSchreiben(string ordner, long uhrMs)
    {
        Directory.CreateDirectory(ordner);
        var ziel = Path.Combine(ordner, EndeDatei);
        var neu = ziel + ".neu";
        File.WriteAllText(neu, uhrMs.ToString(System.Globalization.CultureInfo.InvariantCulture));
        File.Move(neu, ziel, true);
    }

    /// <summary>Datei im Datenordner mit der Grafik des letzten 3D-Fensters (Weg, Chip, Treiber) fuer „Gerät und Hardware“ beim Senden.</summary>
    public const string GrafikDatei = "ansicht_grafik.txt";

    /// <summary>Das 3D-Fenster nennt beim Start seine Grafik; ein Schreibfehler haelt es nie auf (steht dann in fehler.log).</summary>
    public static void GrafikMerken(Werkzeugordner o, string text)
    {
        try
        {
            File.WriteAllText(Path.Combine(o.Wurzel, GrafikDatei), text);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            o.Fehler("Grafik des 3D-Fensters merken: " + e.Message);
        }
    }

    /// <summary>Grafik des letzten 3D-Fensters; null = es war auf diesem Geraet noch nie offen.</summary>
    public static string? GrafikGemerkt(Werkzeugordner o)
    {
        try
        {
            var datei = Path.Combine(o.Wurzel, GrafikDatei);
            return File.Exists(datei) && File.ReadAllText(datei).Trim() is { Length: > 0 } t ? t : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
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

    /// <summary>Emulator-Probe: was gerade wirklich in der Projektdatei steht (Groesse, Zeit, Pruefsumme, Schritte, Baeume), damit das
    /// Protokoll zeigt, ob eine Aenderung nicht geschrieben, ueberschrieben oder falsch gelesen wurde.</summary>
    public static string DateiKurz(string datei, Spieldaten daten, Werkzeugordner ablage)
    {
        var roh = File.ReadAllBytes(datei);
        var p = Projekt.Oeffnen(datei, daten, ablage);
        return string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"{roh.Length} Byte, {File.GetLastWriteTimeUtc(datei):HH:mm:ss.fff}, {Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(roh))[..8]}, Schritte {p.SchritteZurueck}, geaendert [{string.Join(' ', p.GeaenderteTeile)}], Baeume {AussenBearbeitung.Alle(p.AussenStand).Count(z => z.Stelle.Art == AussenArt.Baum)}");
    }
}
