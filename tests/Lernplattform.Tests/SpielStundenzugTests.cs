using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.58.0 (Nico P12-736 "jede volle Spielstunde ein Zug"): mit <see cref="StadtSpiel.Stundenzug"/> faehrt ein Zug ohne Halt,
/// sobald die Spieluhr eine volle Stunde ueberschreitet; sonst nie (keine Durchfahrt nach echter Zeit mehr). Nur Darstellung: kein
/// Ereignis, keine Spielzeit. Ohne Schalter (Spiel der App) bleibt alles wie bisher (Gegenprobe in <see cref="SpielZugszeneTests"/>).
/// </summary>
public sealed class SpielStundenzugTests
{
    private static void Laufen(StadtSpiel spiel, double sekunden, double schritt = 1.0 / 30)
    {
        for (var t = 0.0; t < sekunden - 1e-9; t += schritt)
        {
            spiel.ZugTakt(schritt);
        }
    }

    [Fact]
    public void Stundenzug_JedeVolleSpielstunde_OhneHalt_OhneEreignis()
    {
        var (spiel, ablauf, _) = SpielZugszeneTests.AmBahnhof();
        spiel.Stundenzug = true;
        var bahn = spiel.Szene.Zug!;
        Assert.True(bahn.Durchgehend);
        // ohne Spielzeit faehrt nichts, auch nicht nach 6 Minuten echter Zeit (die Durchfahrt nach echter Zeit ist aus)
        Laufen(spiel, Zugbahn.DurchfahrtAbstand + 30, 0.5);
        Assert.False(spiel.DurchfahrtAktiv);
        Assert.Null(spiel.ZugVorne);
        // hin und her gehen, bis die Uhr eine volle Stunde ueberschreitet: genau dann faehrt der Zug
        var ziel = spiel.Szene.Orte.First(o => o.Id != Stadt.Bahnhof).Id;
        var stunden = 0;
        for (var i = 0; i < 40 && stunden < 3; i++)
        {
            var vorher = spiel.Jetzt;
            Assert.True(spiel.Stadt.Gehen(ablauf, i % 2 == 0 ? ziel : Stadt.Bahnhof).Ok);
            var nachher = spiel.Jetzt;
            Laufen(spiel, StadtSpiel.StundenzugPruefen + 0.1, 0.05);
            var neueStunde = nachher.Tag == vorher.Tag && nachher.Uhr / 60 > vorher.Uhr / 60;
            Assert.Equal(neueStunde, spiel.DurchfahrtAktiv);
            if (!neueStunde)
            {
                continue;
            }
            stunden++;
            var zeilen = ablauf.Stand.Verlauf.Count;
            var uhr = spiel.Jetzt.Uhr;
            // ohne Halt: die Front waechst in jedem Bild, bis der Zug hinter dem Ende weg ist
            var letzte = float.MinValue;
            var bilder = 0;
            while (spiel.ZugVorne is { } vorne && bilder < 60 * 60)
            {
                Assert.True(vorne > letzte);
                letzte = vorne;
                spiel.ZugTakt(1.0 / 30);
                bilder++;
            }
            Assert.True(letzte > bahn.GleisLaenge);
            Assert.False(spiel.DurchfahrtAktiv);
            Assert.Equal(zeilen, ablauf.Stand.Verlauf.Count);
            Assert.Equal(uhr, spiel.Jetzt.Uhr);
        }
        Assert.True(stunden >= 2, $"nur {stunden} volle Stunden");
        // zum Start-Test: sofort
        spiel.StundenzugJetzt();
        Assert.True(spiel.ZugTakt(0.01));
        Assert.True(spiel.ZugVorne < 0);
    }
}
