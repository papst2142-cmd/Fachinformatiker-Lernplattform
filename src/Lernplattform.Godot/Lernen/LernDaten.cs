using System.Diagnostics;
using System.Reflection;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Lernen;
using Lernplattform.GodotSpiel;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Probe EE-W1: Lerninhalte und Lernstand fuer das Fragen-Lernen, direkt aus dem Core (dieselben Klassen wie die App:
/// <see cref="Lerninhalte"/>, <see cref="Lernstand"/>, <see cref="Antwortbuch"/>, <see cref="Uebung"/>). Der Lernstand wird
/// <b>nur als Kopie</b> gelesen (Datei samt -wal/-shm in einen eigenen Ordner unter tmp kopiert); die Uebung bekommt keinen
/// Schreiber, Antworten werden nirgends gespeichert.
/// <para>
/// EE-W3 F1 (Fragenzahl 2.174 statt 1.615): bis dahin las die Probe die ganzen <c>inhalte/</c> des Spiels (mit allen
/// FISI-Eintraegen) und nicht den Weg der App. Jetzt derselbe Weg wie <c>Zustand.InhalteLaden</c> der App: die bisherigen
/// Inhalte und <c>inhalte_csharp/lernen</c> so, wie der Bau der App sie einbettet (FISI, AE, DPA und DV als Platzhalter
/// „nur im Paket“, geschnitten beim Bauen mit demselben Teiler <c>werkzeuge/bau/LernenTeile.cs</c> wie die App, unter dem
/// Namen <c>lernprobe/...</c>, weil das Spiel seine ganzen <c>inhalte/</c> behaelt), dazu die gueltigen Fachrichtungs-Pakete aus dem Datenordner (<see cref="Core.Pakete.PaketAblage"/>,
/// nur lesen, ohne Merker), dann <see cref="Lerninhalte.MitLernenSicher(Func{Lerninhalte}, LernenOrdner, Action{Exception}, IReadOnlyCollection{string}?)"/>
/// und die Sicht der gewaehlten Fachrichtung aus dem Lernstand (<see cref="Core.Pruefung.Ausbildung.Aktuell"/>).
/// </para>
/// </summary>
internal sealed record LernDaten(Uebung Uebung, int Fragen, string Lernstand, double LadenMs, string Sicht, int Pakete, IReadOnlyList<string> Fragetexte)
{
    public static LernDaten Laden(string? lernstandDatei, bool festerZufall = false)
    {
        var uhr = Stopwatch.StartNew();
        var quelle = lernstandDatei ?? Path.Combine(Ablage.Datenordner(), "lernplattform.db");
        var ordner = Path.Combine(Path.GetTempPath(), "lernprobe_" + Environment.ProcessId);
        Directory.CreateDirectory(ordner);
        var kopie = Path.Combine(ordner, "lernplattform.db");
        string art;
        if (File.Exists(quelle))
        {
            foreach (var endung in (string[])["", "-wal", "-shm"])
            {
                if (File.Exists(quelle + endung))
                {
                    File.Copy(quelle + endung, kopie + endung, true);
                }
            }
            art = "Kopie";
        }
        else
        {
            art = "leer";
        }
        var stand = new Lernstand(kopie);

        // wie Zustand.Eingebaut der App, nur mit den Namen lernprobe/... (Lernplattform.Godot.csproj, Ziel LernprobeTeilen)
        var eingebaut = new LernenOrdner(n => Quelle.Lesen("lernprobe/lernen/" + n + ".json"), n => Quelle.Lesen("lernprobe/lernen_teile/" + n))
        {
            BisherLesen = BisherDatei,
        };
        var bisher = Lerninhalte.Laden(n => BisherDatei(n) ?? throw new FileNotFoundException(n));

        // gueltige Fachrichtungs-Pakete aus dem Datenordner (wie PaketDienst der App, aber ohne Pruef-Merker: schreibt nichts)
        var ablage = new Core.Pakete.PaketAblage(Ablage.Datenordner(), eingebaut);
        var pakete = new List<Core.Pakete.FachrichtungsInhalt>();
        foreach (var (inhalt, saetze) in ablage.Liste(AppAnzeige(), true).Where(g => g.Lernen is not null)
            .Select(g => (g.Lernen!, g.SaetzeOffen ?? Task.FromResult<string?>(null))))
        {
            if (saetze.GetAwaiter().GetResult() is null)
            {
                pakete.Add(inhalt);
            }
        }
        var lernen = pakete.Count == 0 ? eingebaut : eingebaut.MitPaketen(pakete);

        var sicht = Core.Pruefung.Ausbildung.Aktuell(new LernstandSchreiber(stand));
        IReadOnlyCollection<string> geladen = sicht == Fachrichtungen.Systemintegration ? [sicht] : [Fachrichtungen.Systemintegration, sicht];
        var inhalte = Lerninhalte.MitLernenSicher(() => bisher, lernen, fehler => GD_Fehler(fehler), geladen).Fuer(sicht);

        var buch = new StatusBuch(Antwortbuch.Lesen(stand));
        // EE-W2 (Bildpaare): fester Zufall fuer die Reihenfolge der Antworten, gleich dem App-Bild (dort per Foto-Werkzeug gesetzt)
        var uebung = new Uebung(inhalte, () => buch, null, zufall: festerZufall ? new Lernplattform.Core.Zufall.PythonZufall(1) : null);
        return new LernDaten(uebung, inhalte.Quizfragen.Count, art, uhr.Elapsed.TotalMilliseconds, sicht, pakete.Count,
            inhalte.Quizfragen.Select(q => q.Frage ?? "").ToList());
    }

    /// <summary>
    /// U1 Schritt 3 (EE-W31): Fragen-Lernen mit dem echten Lernstand ueber den Zustand der App (schreibend wie die Trainer-Seite der
    /// App: <c>new Uebung(inhalte, Zustand.BuchLesen, Zustand.Schreiber, Reihenfolge)</c>).
    /// </summary>
    public static LernDaten AusProgramm(bool festerZufall = false)
    {
        var uhr = Stopwatch.StartNew();
        var inhalte = Programm.Zustand.Inhalte.GetAwaiter().GetResult()
            ?? throw new InvalidOperationException("Lerninhalte nicht geladen (Fehlerprotokoll)");
        var gewicht = Programm.Zustand.Gewicht.GetAwaiter().GetResult();
        var uebung = new Uebung(inhalte, Programm.Zustand.BuchLesen, Programm.Zustand.Schreiber,
            () => Programm.Zustand.NeuReihenfolge(gewicht, Quellen.Quiz),
            zufall: festerZufall ? new Lernplattform.Core.Zufall.PythonZufall(1) : null);
        return new LernDaten(uebung, inhalte.Quizfragen.Count, "Programm", uhr.Elapsed.TotalMilliseconds, Programm.Zustand.Sicht,
            Programm.Zustand.Aktuell.Pakete.Count,
            inhalte.Quizfragen.Select(q => q.Frage ?? "").ToList());
    }

    /// <summary>Wie <c>Zustand.EingebauteDatei</c> der App: die fuenf Listen mit FISI-Eintraegen geschnitten, sonst inhalte/.</summary>
    private static byte[]? BisherDatei(string n) => Quelle.Lesen("lernprobe/inhalte/" + n + ".json") ?? Quelle.Lesen("inhalte/" + n + ".json");

    private static void GD_Fehler(Exception fehler) => Godot.GD.PrintErr("LERNPROBE Inhalte: FEHLER in inhalte_csharp/lernen " + fehler.GetType().Name + ": " + fehler.Message);

    /// <summary>Anzeige wie <c>Aktualisierung.Anzeige</c> der App ("A 1.67.2"), aus den Angaben des Core (gleiche Version).</summary>
    private static string AppAnzeige()
    {
        var a = typeof(Lerninhalte).Assembly;
        var stufe = a.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(m => m.Key == "Stufe")?.Value ?? "A";
        return (stufe + " " + (a.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "?")).Trim();
    }
}
