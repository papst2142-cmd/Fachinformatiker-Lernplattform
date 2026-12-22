using System.Globalization;
using Lernplattform.Core.Diagnose;

namespace Stadtbau.Core;

/// <summary>
/// S 0.84.0 (Teil T7, Android ohne das alte Fenster): am Tablet ist das Godot-Fenster das ganze Werkzeug. Es laeuft als Activity
/// „Ansicht“ im Prozess ":ansicht" mit eigener .NET-Laufzeit von Godot und kann Android nicht selbst fragen (Erlaubnis
/// „Unbekannte Apps installieren“, WLAN, APK einspielen, Geraeteangaben). Das kann nur die kleine Start-Activity im Hauptprozess.
/// Beide sprechen ueber Dateien im Austausch-Ordner (<see cref="GodotAnsicht.AustauschOrdner"/>), wie am PC Fenster und
/// Startprogramm ueber <see cref="UpdateBote"/>:
/// <list type="bullet">
/// <item>Frage: <c>frage_&lt;id&gt;.txt</c> (Zeile 1 was, danach Angaben), Antwort: <c>antwort_&lt;id&gt;.txt</c>. Jede Datei wird erst
/// fertig geschrieben und dann umbenannt; nie wird eine halbe Datei gelesen.</item>
/// <item>Herzschlag: die Start-Activity erneuert <see cref="LebtDatei"/> jede Sekunde. Bleibt er laenger als <see cref="Grenze"/> aus
/// (App abgestuerzt oder von Android beendet), endet die Frage mit einem Fehler statt endlos zu warten.</item>
/// <item>Meldungen ohne Frage (Ergebnis der Installation von Android): <c>meldung_&lt;nr&gt;.txt</c>, das Fenster holt sie ab.</item>
/// </list>
/// </summary>
public static class TabletBote
{
    public const string LebtDatei = "lebt.txt";

    /// <summary>So lange ohne Herzschlag = die App ist weg (gleich <c>GodotAnsichtStart.Grenze</c>, nicht lockern).</summary>
    public static readonly TimeSpan Grenze = TimeSpan.FromSeconds(20);

    // Fragen des Fensters an die Start-Activity
    public const string Suchen = "suchen", Einspielen = "einspielen", Erlaubnis = "erlaubnis", ErlaubnisHolen = "erlaubnis_holen",
        Wlan = "wlan", Hardware = "hardware", Beenden = "beenden";

    /// <summary>Antwort, wenn die App nicht mehr da ist (kein Herzschlag).</summary>
    public const string KeineApp = "Die App antwortet nicht mehr.";

    private const string FrageVor = "frage_", AntwortVor = "antwort_", MeldungVor = "meldung_", Endung = ".txt", Neu = ".neu";

    private static long _meldungNr;

    /// <summary>Datei fertig schreiben, dann unter ihrem Namen zeigen.</summary>
    private static void Zeigen(string datei, IEnumerable<string> zeilen)
    {
        File.WriteAllLines(datei + Neu, zeilen.Select(z => z.ReplaceLineEndings(" ")));
        File.Move(datei + Neu, datei, overwrite: true);
    }

    /// <summary>Herzschlag der Start-Activity (jede Sekunde).</summary>
    public static void Lebt(string ordner)
    {
        Directory.CreateDirectory(ordner);
        Zeigen(Path.Combine(ordner, LebtDatei), [DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)]);
    }

    /// <summary>Ist die Start-Activity da (Herzschlag juenger als <see cref="Grenze"/>)?</summary>
    public static bool AppDa(string ordner, DateTime? jetzt = null)
    {
        var datei = Path.Combine(ordner, LebtDatei);
        return File.Exists(datei) && (jetzt ?? DateTime.UtcNow) - File.GetLastWriteTimeUtc(datei) < Grenze;
    }

    /// <summary>
    /// Frage des Fensters. Liefert die Zeilen der Antwort; ohne Herzschlag (<see cref="AppDa"/>) eine <see cref="IOException"/> mit
    /// <see cref="KeineApp"/>. Es wartet so lange, wie die App lebt (Laden einer APK dauert im Mobilnetz auch Minuten).
    /// </summary>
    public static async Task<string[]> FragenAsync(string ordner, string was, params string[] angaben)
    {
        var id = Guid.NewGuid().ToString("N");
        var antwort = Path.Combine(ordner, AntwortVor + id + Endung);
        Zeigen(Path.Combine(ordner, FrageVor + id + Endung), [was, .. angaben]);
        while (!File.Exists(antwort))
        {
            if (!AppDa(ordner))
            {
                File.Delete(Path.Combine(ordner, FrageVor + id + Endung));
                throw new IOException(KeineApp);
            }
            await Task.Delay(100).ConfigureAwait(false);
        }
        var zeilen = await File.ReadAllLinesAsync(antwort).ConfigureAwait(false);
        File.Delete(antwort);
        return zeilen;
    }

    /// <summary>
    /// Start-Activity: alle offenen Fragen beantworten (je Frage einmal, die Frage-Datei ist danach weg). Ein Fehler in
    /// <paramref name="antworten"/> wird zur Antwort „fehler“ mit dem Grund, damit das Fenster nie auf eine Antwort wartet, die
    /// nie kommt.
    /// </summary>
    public static async Task<int> BeantwortenAsync(string ordner, Func<string, string[], Task<string[]>> antworten)
    {
        if (!Directory.Exists(ordner))
        {
            return 0;
        }
        var n = 0;
        foreach (var frage in Directory.GetFiles(ordner, FrageVor + "*" + Endung).Order(StringComparer.Ordinal))
        {
            string[] zeilen;
            try
            {
                zeilen = await File.ReadAllLinesAsync(frage).ConfigureAwait(false);
                File.Delete(frage);
            }
            catch (FileNotFoundException)
            {
                continue;
            }
            var id = Path.GetFileName(frage)[FrageVor.Length..^Endung.Length];
            string[] antwort;
            try
            {
                antwort = zeilen.Length == 0 ? ["fehler", "leere Frage"] : await antworten(zeilen[0], zeilen[1..]).ConfigureAwait(false);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                antwort = ["fehler", e.GetType().Name + ": " + e.Message];
            }
            Zeigen(Path.Combine(ordner, AntwortVor + id + Endung), antwort);
            n++;
        }
        return n;
    }

    /// <summary>Start-Activity: Meldung ohne Frage an das Fenster (z. B. Ergebnis der Installation).</summary>
    public static void Melden(string ordner, params string[] zeilen)
    {
        Directory.CreateDirectory(ordner);
        var nr = Interlocked.Increment(ref _meldungNr);
        var name = MeldungVor + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString("D15", CultureInfo.InvariantCulture) + "_"
            + nr.ToString("D6", CultureInfo.InvariantCulture) + Endung;
        Zeigen(Path.Combine(ordner, name), zeilen);
    }

    /// <summary>Fenster: alle neuen Meldungen in der Reihenfolge, in der sie kamen (danach sind sie weg).</summary>
    public static List<string[]> MeldungenHolen(string ordner)
    {
        var liste = new List<string[]>();
        if (!Directory.Exists(ordner))
        {
            return liste;
        }
        foreach (var datei in Directory.GetFiles(ordner, MeldungVor + "*" + Endung).Order(StringComparer.Ordinal))
        {
            try
            {
                liste.Add(File.ReadAllLines(datei));
                File.Delete(datei);
            }
            catch (FileNotFoundException)
            {
            }
        }
        return liste;
    }

    /// <summary>Beim Start der App: Reste eines frueheren Laufs weg (Fragen ohne Fenster, alte Antworten und Meldungen).</summary>
    public static void Aufraeumen(string ordner)
    {
        if (!Directory.Exists(ordner))
        {
            return;
        }
        foreach (var vor in new[] { FrageVor, AntwortVor, MeldungVor })
        {
            foreach (var datei in Directory.GetFiles(ordner, vor + "*"))
            {
                File.Delete(datei);
            }
        }
    }

    /// <summary>Geraeteangaben fuer „Gerät und Hardware“ (Start-Activity liest sie aus Android, <c>GeraetZusatz</c>): 9 Zeilen,
    /// leer = unbekannt.</summary>
    public static string[] HardwareZeilen((string? Hersteller, string? Modell, string? System) p, int? kleinsteBreiteDp, Hardware.Zusatz z) =>
        [p.Hersteller ?? "", p.Modell ?? "", p.System ?? "", Zahl(kleinsteBreiteDp), z.Prozessor ?? "", Zahl(z.PlatteFrei), Zahl(z.PlatteGesamt),
            z.Bildschirm ?? "", z.Energie ?? ""];

    /// <summary>Zeilen von <see cref="HardwareZeilen"/> lesen (Fenster); falsche Antwort = null.</summary>
    public static ((string? Hersteller, string? Modell, string? System) Plattform, int? KleinsteBreiteDp, Hardware.Zusatz Zusatz)? HardwareLesen(string[] z)
    {
        if (z.Length != 9 || z[0] == "fehler")
        {
            return null;
        }
        static string? T(string s) => s.Length > 0 ? s : null;
        static long? L(string s) => s.Length > 0 ? long.Parse(s, CultureInfo.InvariantCulture) : null;
        return ((T(z[0]), T(z[1]), T(z[2])), (int?)L(z[3]), new Hardware.Zusatz(T(z[4]), L(z[5]), L(z[6]), T(z[7]), T(z[8])));
    }

    private static string Zahl(long? n) => n?.ToString(CultureInfo.InvariantCulture) ?? "";

    /// <summary>Suchergebnis als Zeilen (Start-Activity) und zurueck (Fenster): Art, Version, Grund, Groesse, Seite.</summary>
    public static string[] ErgebnisZeilen(UpdateErgebnis e) =>
        [e.Art.ToString(), e.Version ?? "", e.Grund ?? "", (e.Angebot?.Groesse ?? 0).ToString(CultureInfo.InvariantCulture), e.Angebot?.Seite ?? ""];

    /// <summary>Zeilen von <see cref="ErgebnisZeilen"/> lesen; das Angebot traegt nur, was das Fenster zeigt (Version, Groesse, Seite).</summary>
    public static UpdateErgebnis ErgebnisLesen(string[] z)
    {
        if (z.Length < 5 || !Enum.TryParse<UpdateArt>(z[0], out var art))
        {
            return new UpdateErgebnis(UpdateArt.Fehler, Grund: z.Length > 1 && z[0] == "fehler" ? z[1] : "Die App hat nicht verstanden geantwortet.");
        }
        var angebot = art == UpdateArt.Neu
            ? new Lernplattform.Core.Update.UpdateAngebot(z[1], "", z[4], Groesse: long.Parse(z[3], CultureInfo.InvariantCulture))
            : null;
        return new UpdateErgebnis(art, z[1].Length > 0 ? z[1] : null, Grund: z[2].Length > 0 ? z[2] : null, Angebot: angebot);
    }
}
