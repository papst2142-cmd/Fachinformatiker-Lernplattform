using System.Diagnostics;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>S 0.84.0: das Fenster fragt das Startprogramm nach Updates (<see cref="UpdateBote"/>), hier mit einem nachgestellten Startprogramm.</summary>
public class UpdateBoteTests : IDisposable
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("updatebote").FullName;

    public void Dispose() => Directory.Delete(_ordner, true);

    /// <summary>Kleines Programm: <paramref name="zeilen"/> sind Shell-Befehle, $1 die Art der Frage, $2 die Antwortdatei, $4 das Fenster.</summary>
    private string Programm(string zeilen)
    {
        var datei = Path.Combine(_ordner, "starter.sh");
        File.WriteAllText(datei, "#!/bin/sh\necho \"$1 $3 $4\" >> \"" + _ordner + "/fragen\"\n" + zeilen + "\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(datei, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        return datei;
    }

    [Theory]
    [InlineData(UpdateArt.Neu, "0.85.0")]
    [InlineData(UpdateArt.Aktuell, null)]
    [InlineData(UpdateArt.NichtInstalliert, null)]
    [InlineData(UpdateArt.Fehler, "HttpRequestException: kein Netz")]
    public void Antwort_GehtHinUndZurueck(UpdateArt art, string? text)
    {
        var datei = Path.Combine(_ordner, "antwort");
        UpdateBote.Antworten(datei, art == UpdateArt.Neu ? new UpdateErgebnis(art, text) : new UpdateErgebnis(art, Grund: text));
        var e = UpdateBote.Lesen(datei);
        Assert.Equal((art, text), (e.Art, e.Version ?? e.Grund));
    }

    [Fact]
    public void KeineAntwort_IstEinFehler_NieAktuell()
    {
        var datei = Path.Combine(_ordner, "leer");
        Assert.Equal(UpdateArt.Fehler, UpdateBote.Lesen(datei).Art);
        File.WriteAllText(datei, "Aktu");
        Assert.Equal(UpdateArt.Fehler, UpdateBote.Lesen(datei).Art);
    }

    [Fact]
    public async Task NeueVersion_WirdGeladen_DannGehtDasFensterZu()
    {
        if (OperatingSystem.IsWindows())
        {
            return; // Shell-Programm; am PC prueft der Update-Beweis der CI das echte Startprogramm
        }
        var programm = Programm("printf 'Neu\\n0.85.0\\n' > \"$2.neu\"; mv \"$2.neu\" \"$2\"; [ \"$1\" = \"" + UpdateBote.Laden + "\" ] && sleep 30");
        var zu = 0;
        var e = await UpdateBote.PruefenAsync(programm, () => zu++);
        Assert.Equal((UpdateArt.Neu, "0.85.0", 0), (e.Art, e.Version, zu));
        var uhr = Stopwatch.StartNew();
        await e.Einspielen!();
        Assert.Equal(1, zu);
        Assert.True(uhr.Elapsed < TimeSpan.FromSeconds(20), "das Fenster wartet auf das Startprogramm statt umgekehrt");
        var id = Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal([UpdateBote.Suchen + " " + UpdateBote.Warten + " " + id, UpdateBote.Laden + " " + UpdateBote.Warten + " " + id],
            File.ReadAllLines(Path.Combine(_ordner, "fragen")));
    }

    [Fact]
    public async Task LadenScheitert_FensterBleibtOffen()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }
        var programm = Programm("if [ \"$1\" = \"" + UpdateBote.Suchen + "\" ]; then printf 'Neu\\n0.85.0\\n' > \"$2\"; else printf 'Fehler\\nkein Platz\\n' > \"$2\"; exit 1; fi");
        var zu = 0;
        var e = await UpdateBote.PruefenAsync(programm, () => zu++);
        var x = await Assert.ThrowsAsync<IOException>(() => e.Einspielen!());
        Assert.Equal(("kein Platz", 0), (x.Message, zu));
    }

    [Fact]
    public void AufEndeWarten_FremdeOderAlteNummer_HaengtNicht()
    {
        UpdateBote.AufEndeWarten(null);
        UpdateBote.AufEndeWarten("abc");
        using var p = Process.Start(OperatingSystem.IsWindows() ? new ProcessStartInfo("cmd", "/c exit") : new ProcessStartInfo("true"))!;
        p.WaitForExit();
        UpdateBote.AufEndeWarten(p.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
