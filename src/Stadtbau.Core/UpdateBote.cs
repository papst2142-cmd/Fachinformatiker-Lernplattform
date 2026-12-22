using System.Diagnostics;
using System.Globalization;

namespace Stadtbau.Core;

/// <summary>
/// S 0.84.0: das Fenster (Godot, <c>ansicht/Ansicht.exe</c>) und das Startprogramm <c>Stadtbau.exe</c> sind zwei Programme. Suchen und
/// Einspielen kann nur das Startprogramm (Velopack, gleiche Kennung und gleicher Weg wie bisher). Das Fenster ruft es dafuer auf und
/// liest die Antwort aus einer Datei: Zeile 1 die <see cref="UpdateArt"/>, Zeile 2 Version oder Grund. Eingespielt wird erst, wenn das
/// Fenster zu ist; danach startet das Werkzeug neu.
/// </summary>
public static class UpdateBote
{
    public const string Suchen = "--update-suchen", Laden = "--update-laden", Warten = "--warten-auf";

    /// <summary>Das Startprogramm neben dem Ordner des Fensters.</summary>
    public const string Startprogramm = "Stadtbau.exe";

    public static void Schreiben(string datei, UpdateErgebnis e) =>
        File.WriteAllLines(datei, [e.Art.ToString(), ((e.Art == UpdateArt.Neu ? e.Version : e.Grund) ?? "").ReplaceLineEndings(" ")]);

    public static UpdateErgebnis Lesen(string datei)
    {
        var zeilen = File.Exists(datei) ? File.ReadAllLines(datei) : [];
        if (zeilen.Length < 2 || !Enum.TryParse<UpdateArt>(zeilen[0], out var art))
        {
            return new UpdateErgebnis(UpdateArt.Fehler, Grund: "Das Startprogramm hat nicht geantwortet.");
        }
        return art == UpdateArt.Neu ? new UpdateErgebnis(art, zeilen[1]) : new UpdateErgebnis(art, Grund: zeilen[1].Length > 0 ? zeilen[1] : null);
    }

    /// <summary>
    /// Suche ueber das Startprogramm <paramref name="programm"/>. „Laden“ laesst es im Hintergrund warten, bis dieses Fenster endet;
    /// <paramref name="beenden"/> schliesst das Fenster.
    /// </summary>
    public static async Task<UpdateErgebnis> PruefenAsync(string programm, Action beenden)
    {
        var e = await FragenAsync(programm, Suchen, bisEnde: true).ConfigureAwait(false);
        return e.Art != UpdateArt.Neu ? e : e with
        {
            Einspielen = async () =>
            {
                var geladen = await FragenAsync(programm, Laden, bisEnde: false);
                if (geladen.Art != UpdateArt.Neu)
                {
                    throw new IOException(geladen.Grund ?? "Das Update ließ sich nicht laden.");
                }
                beenden();
            },
        };
    }

    private static async Task<UpdateErgebnis> FragenAsync(string programm, string was, bool bisEnde)
    {
        var datei = Path.Combine(Path.GetTempPath(), "stadtbau_update_" + Guid.NewGuid().ToString("N") + ".txt");
        try
        {
            var info = new ProcessStartInfo(programm) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(programm)! };
            foreach (var a in new[] { was, datei, Warten, Environment.ProcessId.ToString(CultureInfo.InvariantCulture) })
            {
                info.ArgumentList.Add(a);
            }
            using var p = Process.Start(info) ?? throw new IOException("Das Startprogramm startet nicht: " + programm);
            // beim Laden bleibt das Startprogramm da und wartet auf das Ende des Fensters: die fertige Datei ist die Antwort
            while (!p.HasExited && (bisEnde || !File.Exists(datei)))
            {
                await Task.Delay(100).ConfigureAwait(false);
            }
            return Lesen(datei);
        }
        finally
        {
            File.Delete(datei);
        }
    }

    /// <summary>Antwort erst fertig schreiben, dann unter ihrem Namen zeigen (das Fenster liest nie eine halbe Datei).</summary>
    public static void Antworten(string datei, UpdateErgebnis e)
    {
        Schreiben(datei + ".neu", e);
        File.Move(datei + ".neu", datei, overwrite: true);
    }

    /// <summary>Warten, bis das Fenster mit dieser Prozessnummer zu ist.</summary>
    public static void AufEndeWarten(string? nummer)
    {
        if (!int.TryParse(nummer, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
        {
            return;
        }
        try
        {
            using var p = Process.GetProcessById(id);
            p.WaitForExit();
        }
        catch (ArgumentException)
        {
            // schon beendet
        }
    }
}
