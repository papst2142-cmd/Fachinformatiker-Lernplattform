using System.Diagnostics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Lernen;
using Lernplattform.GodotSpiel;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Probe EE-W1: Lerninhalte und Lernstand fuer das Fragen-Lernen, direkt aus dem Core (dieselben Klassen wie die App:
/// <see cref="Lerninhalte"/>, <see cref="Lernstand"/>, <see cref="Antwortbuch"/>, <see cref="Uebung"/>). Der Lernstand wird
/// <b>nur als Kopie</b> gelesen (Datei samt -wal/-shm in einen eigenen Ordner unter tmp kopiert); die Uebung bekommt keinen
/// Schreiber, Antworten werden nirgends gespeichert. Inhalte: die eingebetteten bisherigen Inhalte (<c>inhalte/</c>, wie das Spiel);
/// die Fachrichtungs-Pakete laedt erst der Umbau.
/// </summary>
internal sealed record LernDaten(Uebung Uebung, int Fragen, string Lernstand, double LadenMs)
{
    public static LernDaten Laden(string? lernstandDatei)
    {
        var uhr = Stopwatch.StartNew();
        var inhalte = Lerninhalte.Laden(n => Quelle.Lesen("inhalte/" + n + ".json") ?? throw new FileNotFoundException(n));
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
        var buch = new StatusBuch(Antwortbuch.Lesen(stand));
        var uebung = new Uebung(inhalte, () => buch, null);
        return new LernDaten(uebung, inhalte.Quizfragen.Count, art, uhr.Elapsed.TotalMilliseconds);
    }
}
