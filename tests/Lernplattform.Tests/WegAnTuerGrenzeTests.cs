using System.Diagnostics;
using System.Numerics;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Lauf 1448 (Start-Test Werkzeug, „Tuer frei setzen“ am Kaufhaus): ein Weg mit Kehre bekam beim Runden der Ecken einen Punkt bei
/// z = 11 Mio.; der Anschluss an die Tuer tastete das Stueck in 0,01-Schritten ab (1,1 Milliarden Schritte, 34 s je Pruefung).
/// Jetzt hoechstens 100 000 Schritte je Stueck; echte Wege (Stuecke bis 1 km) wie bisher.
/// </summary>
public sealed class WegAnTuerGrenzeTests
{
    [Fact]
    public void WegMitFernemPunkt_AnschlussSchnell()
    {
        var tuer = new Vector2(29.79f, 21.448597f);
        var aussen = new Vector2(0, -1);
        List<Vector2> punkte = [new(29.85f, 21.65f), new(29.85f, 20.9f), new(30.7f, 20.9f), new(30.7f, 11438688f), new(30.70122f, 11438688f)];
        var uhr = Stopwatch.StartNew();
        _ = StadtSzene.WegAnTuer(punkte, tuer, aussen);
        Assert.True(uhr.ElapsedMilliseconds < 2000, $"{uhr.ElapsedMilliseconds} ms");
    }

    /// <summary>Gegenprobe: ein gewoehnlicher Weg (Stuecke unter 1 km) bekommt denselben glatten Anschluss wie mit 0,01-Schritten.</summary>
    [Fact]
    public void GewoehnlicherWeg_AnschlussMitBogen()
    {
        var tuer = new Vector2(10, 10);
        var aussen = new Vector2(0, 1);
        List<Vector2> punkte = [new(10.3f, 10.1f), new(10.3f, 14f)];
        var neu = StadtSzene.WegAnTuer(punkte, tuer, aussen);
        Assert.NotNull(neu);
        Assert.Equal(tuer, neu![0]);
        Assert.Equal(tuer + (aussen * StadtSzene.WegVorTuer), neu[1]);
        Assert.Equal(new Vector2(10.3f, 14f), neu[^1]);
    }
}
