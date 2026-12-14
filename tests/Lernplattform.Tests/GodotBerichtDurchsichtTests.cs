using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.63.0 (Weisung P12-900 Punkt 1b): je 10-s-Abschnitt eine Angabe zur Durchsicht im Godot-Bericht (Anteil der Bilder, Hausteile,
/// Dreiecke, Bilder je Sekunde mit und ohne Durchsicht getrennt), damit der naechste Lenovo-Bericht den Einbruch direkt zeigt.
/// Gegenprobe: ohne Durchsicht keine Zeile; Abschnitte ohne Durchsicht stehen nicht da.
/// </summary>
public sealed class GodotBerichtDurchsichtTests
{
    [Fact]
    public void Je10s_AnteilTeileUndBildrateGetrennt()
    {
        var d = new DurchsichtAbschnitte();
        // Abschnitt 0-10 s: nur ohne Durchsicht -> steht nicht da
        for (var i = 0; i < 100; i++) { d.Aufnehmen(i * 0.1, 20, 0, 0); }
        Assert.Null(d.Zeile());
        // Abschnitt 10-20 s: 60 Bilder ohne (20 ms = 50 B/s), 40 mit (40 ms = 25 B/s), 3 bzw. 5 Hausteile
        for (var i = 0; i < 60; i++) { d.Aufnehmen(10 + (i * 0.1), 20, 0, 0); }
        for (var i = 0; i < 40; i++) { d.Aufnehmen(16 + (i * 0.1), 40, i < 20 ? 3 : 5, i < 20 ? 900 : 1500); }
        // Abschnitt 20-30 s laeuft (eine Durchsicht), wird mitgezeigt
        d.Aufnehmen(20.5, 50, 2, 400);
        Assert.Equal("Durchsicht je 10 s: 00:00:10 40 % (40 von 100 Bildern), 5 Hausteile, 1500 Dreiecke, B/s mit 25.0 ohne 50.0; "
            + "00:00:20 100 % (1 von 1 Bildern), 2 Hausteile, 400 Dreiecke, B/s mit 20.0 ohne -", d.Zeile());
    }

    [Fact]
    public void ImBerichtText_UndHoechstensMax()
    {
        var log = new GodotBildLog();
        Assert.DoesNotContain("Durchsicht je 10 s", log.Text(), StringComparison.Ordinal);
        for (var s = 0; s < DurchsichtAbschnitte.Max + 3; s++) { log.DurchsichtJe10s.Aufnehmen(s * 10.0, 30, 1, 10); }
        log.DurchsichtJe10s.Aufnehmen((DurchsichtAbschnitte.Max + 3) * 10.0, 30, 0, 0);
        var z = log.DurchsichtJe10s.Zeile()!;
        Assert.StartsWith("Durchsicht je 10 s (die ersten 3 weggelassen): 00:00:30 ", z, StringComparison.Ordinal);
        Assert.Contains(z, log.Text(), StringComparison.Ordinal);
    }
}
