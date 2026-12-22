using Lernplattform.Core.Update;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>Teil T7: Fenster (Godot) und Start-Activity (Android) sprechen ueber Dateien (<see cref="TabletBote"/>).</summary>
public sealed class TabletBoteTests : IDisposable
{
    private readonly string _ordner = Path.Combine(Path.GetTempPath(), "tabletbote_" + Guid.NewGuid().ToString("N"));

    public TabletBoteTests() => Directory.CreateDirectory(_ordner);

    public void Dispose() => Directory.Delete(_ordner, true);

    /// <summary>Start-Activity als Ersatz: Herzschlag und Antworten, bis <paramref name="stop"/> gesetzt ist. Der erste Herzschlag
    /// steht schon vor der ersten Frage da wie bei der echten Start-Activity (sie schlaegt beim Start des Fensters sofort an); sonst
    /// fragte der Test unter Last, bevor die Aufgabe lief, und bekam „Die App antwortet nicht mehr“ (lokal 2 von 1649 rot).</summary>
    private Task App(Func<string, string[], Task<string[]>> antworten, CancellationToken stop)
    {
        TabletBote.Lebt(_ordner);
        return AppLauf(antworten, stop);
    }

    private Task AppLauf(Func<string, string[], Task<string[]>> antworten, CancellationToken stop) => Task.Run(async () =>
    {
        while (!stop.IsCancellationRequested)
        {
            TabletBote.Lebt(_ordner);
            await TabletBote.BeantwortenAsync(_ordner, antworten);
            await Task.Delay(20);
        }
    });

    [Fact]
    public async Task Frage_und_Antwort_ueber_Dateien()
    {
        using var stop = new CancellationTokenSource();
        var app = App((was, a) => Task.FromResult<string[]>([was, .. a, "ok"]), stop.Token);
        var antwort = await TabletBote.FragenAsync(_ordner, TabletBote.Erlaubnis, "x y", "zwei\nZeilen");
        stop.Cancel();
        await app;
        Assert.Equal([TabletBote.Erlaubnis, "x y", "zwei Zeilen", "ok"], antwort);
        // nach der Antwort liegt nichts mehr herum ausser dem Herzschlag
        Assert.Equal([TabletBote.LebtDatei], Directory.GetFiles(_ordner).Select(Path.GetFileName));
    }

    [Fact]
    public async Task Fehler_der_App_wird_zur_Antwort_statt_ewig_zu_warten()
    {
        using var stop = new CancellationTokenSource();
        var app = App((_, _) => throw new InvalidOperationException("kaputt"), stop.Token);
        var antwort = await TabletBote.FragenAsync(_ordner, TabletBote.Suchen);
        stop.Cancel();
        await app;
        Assert.Equal(["fehler", "InvalidOperationException: kaputt"], antwort);
        Assert.Equal(UpdateArt.Fehler, TabletBote.ErgebnisLesen(antwort).Art);
        Assert.Equal("InvalidOperationException: kaputt", TabletBote.ErgebnisLesen(antwort).Grund);
    }

    [Fact]
    public async Task Ohne_Herzschlag_endet_die_Frage_mit_Fehler()
    {
        // Gegenprobe: kein Herzschlag (App nie gestartet) und ein zu alter (App abgestuerzt)
        await Assert.ThrowsAsync<IOException>(() => TabletBote.FragenAsync(_ordner, TabletBote.Wlan));
        TabletBote.Lebt(_ordner);
        File.SetLastWriteTimeUtc(Path.Combine(_ordner, TabletBote.LebtDatei), DateTime.UtcNow - TabletBote.Grenze - TimeSpan.FromSeconds(1));
        var f = await Assert.ThrowsAsync<IOException>(() => TabletBote.FragenAsync(_ordner, TabletBote.Wlan));
        Assert.Equal(TabletBote.KeineApp, f.Message);
        // die nie beantwortete Frage bleibt nicht liegen
        Assert.Empty(Directory.GetFiles(_ordner, "frage_*"));
        Assert.Equal(TimeSpan.FromSeconds(20), TabletBote.Grenze);
    }

    [Fact]
    public async Task Halbe_Datei_wird_nie_gelesen()
    {
        File.WriteAllText(Path.Combine(_ordner, "frage_abc.txt.neu"), "suchen");
        var n = await TabletBote.BeantwortenAsync(_ordner, (_, _) => Task.FromResult<string[]>(["nie"]));
        Assert.Equal(0, n);
        Assert.True(File.Exists(Path.Combine(_ordner, "frage_abc.txt.neu")));
    }

    [Fact]
    public void Meldungen_in_der_Reihenfolge_und_nur_einmal()
    {
        TabletBote.Melden(_ordner, "eins");
        TabletBote.Melden(_ordner, "zwei", "b");
        TabletBote.Melden(_ordner, "drei");
        Assert.Equal(["eins", "zwei", "drei"], TabletBote.MeldungenHolen(_ordner).Select(m => m[0]));
        Assert.Empty(TabletBote.MeldungenHolen(_ordner));
    }

    [Fact]
    public void Aufraeumen_laesst_nur_den_Herzschlag()
    {
        TabletBote.Lebt(_ordner);
        File.WriteAllText(Path.Combine(_ordner, "frage_1.txt"), "suchen");
        File.WriteAllText(Path.Combine(_ordner, "antwort_1.txt"), "x");
        TabletBote.Melden(_ordner, "alt");
        File.WriteAllText(Path.Combine(_ordner, GodotAnsicht.EndeDatei), "1");
        TabletBote.Aufraeumen(_ordner);
        Assert.Equal([GodotAnsicht.EndeDatei, TabletBote.LebtDatei], Directory.GetFiles(_ordner).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Suchergebnis_hin_und_zurueck()
    {
        var neu = new UpdateErgebnis(UpdateArt.Neu, "S 0.85.0", Angebot: new UpdateAngebot("S 0.85.0", "Notizen", "https://x/vS0.85.0", Groesse: 123456789));
        var z = TabletBote.ErgebnisLesen(TabletBote.ErgebnisZeilen(neu));
        Assert.Equal((UpdateArt.Neu, "S 0.85.0", 123456789L, "https://x/vS0.85.0"), (z.Art, z.Version, z.Angebot!.Groesse, z.Angebot.Seite));
        var aktuell = TabletBote.ErgebnisLesen(TabletBote.ErgebnisZeilen(new UpdateErgebnis(UpdateArt.Aktuell)));
        Assert.Equal((UpdateArt.Aktuell, null, null), (aktuell.Art, aktuell.Version, aktuell.Angebot));
        var fehler = TabletBote.ErgebnisLesen(TabletBote.ErgebnisZeilen(new UpdateErgebnis(UpdateArt.Fehler, Grund: "kein Netz")));
        Assert.Equal((UpdateArt.Fehler, "kein Netz"), (fehler.Art, fehler.Grund));
        Assert.Equal(UpdateArt.Fehler, TabletBote.ErgebnisLesen(["Unsinn"]).Art);
    }

    [Fact]
    public void Hardware_hin_und_zurueck()
    {
        var z = new Lernplattform.Core.Diagnose.Hardware.Zusatz("Mali-G57 MediaTek", 50_000_000_000, 64_000_000_000, "1920 x 1200", null);
        var h = TabletBote.HardwareLesen(TabletBote.HardwareZeilen(("LENOVO", "TB311FU", "Android 13 (API 33)"), 800, z))!.Value;
        Assert.Equal((("LENOVO", "TB311FU", "Android 13 (API 33)"), 800, z), (h.Plattform, h.KleinsteBreiteDp, h.Zusatz));
        var leer = TabletBote.HardwareLesen(TabletBote.HardwareZeilen((null, null, null), null, new()))!.Value;
        Assert.Equal(((null, null, null), null, new Lernplattform.Core.Diagnose.Hardware.Zusatz()), (leer.Plattform, leer.KleinsteBreiteDp, leer.Zusatz));
        Assert.Null(TabletBote.HardwareLesen(["fehler", "x"]));
    }
}
