using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.63.0 (Weisung P12-902 Punkt 3b): Ereignis-Zeilen im Godot-Bericht (Handy auf/zu, Reiter, Ich-Sicht, Durchsicht, Innenraum),
/// damit langsame Bilder einer Handlung zugeordnet werden. Gegenprobe: ohne Ereignis keine Zeile; ueber der Hoechstzahl bleiben die
/// neuesten und die Zeile sagt, wie viele fehlen.
/// </summary>
public sealed class GodotBerichtEreignisTests
{
    [Fact]
    public void Ereignisse_MitZeit_ImText()
    {
        var log = new GodotBildLog();
        Assert.Null(log.EreignisZeile());
        Assert.DoesNotContain("Ereignisse", log.Text(), StringComparison.Ordinal);
        log.Ereignis(71.25, "Handy auf");
        log.Ereignis(71.3, "Reiter Karte");
        log.Ereignis(3661, "Handy zu");
        Assert.Equal("Ereignisse (Zeit wie die Bildzeiten): 00:01:11,2 Handy auf; 00:01:11,3 Reiter Karte; 01:01:01,0 Handy zu", log.EreignisZeile());
        Assert.Contains(log.EreignisZeile()!, log.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public void Ereignisse_HoechstensMax_NeuesteBleiben()
    {
        var log = new GodotBildLog();
        for (var i = 0; i < GodotBildLog.EreignisseMax + 5; i++)
        {
            log.Ereignis(i, "E" + i);
        }
        var z = log.EreignisZeile()!;
        Assert.StartsWith("Ereignisse (Zeit wie die Bildzeiten, die ersten 5 weggelassen): 00:00:05,0 E5;", z, StringComparison.Ordinal);
        Assert.EndsWith("E" + (GodotBildLog.EreignisseMax + 4), z, StringComparison.Ordinal);
    }

    /// <summary>GU-22 Punkt 3: Knopf bis Ergebnis im Bericht (Anzahl, Mitte, hoechstes, zuletzt); ohne Knopf keine Zeile.</summary>
    [Fact]
    public void KnopfZeiten_ImText()
    {
        var log = new GodotBildLog();
        Assert.Null(log.Knoepfe.Zeile());
        Assert.DoesNotContain("Knopf bis Ergebnis", log.Text(), StringComparison.Ordinal);
        log.Knoepfe.Aufnehmen("Starten", 520.4);
        log.Knoepfe.Aufnehmen("Uebersicht", 300);
        log.Knoepfe.Aufnehmen("Uebersicht", 120);
        log.Knoepfe.Aufnehmen("Uebersicht", 900);
        log.Knoepfe.Aufnehmen("Uebersicht", -1);
        Assert.Equal("Knopf bis Ergebnis (ms, keine Grenze bis zum Lenovo-Test): Starten 1x Mitte 520 hoechstes 520 zuletzt 520; Uebersicht 3x Mitte 300 hoechstes 900 zuletzt 900",
            log.Knoepfe.Zeile());
        Assert.Contains(log.Knoepfe.Zeile()!, log.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public void KnopfZeiten_HoechstensMax()
    {
        var k = new KnopfZeiten();
        for (var i = 0; i < KnopfZeiten.KnoepfeMax + 3; i++)
        {
            k.Aufnehmen("K" + i, i);
        }
        Assert.EndsWith("; weitere 3x", k.Zeile(), StringComparison.Ordinal);
        Assert.DoesNotContain("K" + KnopfZeiten.KnoepfeMax + " ", k.Zeile(), StringComparison.Ordinal);
    }
}
