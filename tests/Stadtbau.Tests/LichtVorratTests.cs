using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Xunit;

namespace Stadtbau.Tests;

/// <summary>
/// A 1.52.0 / S 0.79.0 (Weisung P12-689, Werkzeug schneller): derselbe Stand rechnet das gebackene Licht nur einmal, auch bei
/// gleichzeitigen Fragen; das Ergebnis ist bytegleich mit einer neuen Rechnung; ein anderer Stand rechnet neu.
/// Gegenprobe P689L: jedes Mal neu gerechnet (anderes Objekt, gleiche Bytes).
/// </summary>
/// Eigene Sammlung ohne Nebenlauf: der Vorrat ist prozessweit und behaelt nur die letzten Staende; liefen andere Tests mit
/// Lichtrechnungen nebenher, koennte ihr Stand den des Tests verdraengen (Lauf am 07.12.2026: 1 von 3 gleichzeitigen Fragen
/// bekam eine neue Rechnung, gleiche Bytes).
[Collection("Licht-Vorrat allein")]
public sealed class LichtVorratTests
{
    private static readonly Lazy<StadtFassung> Fassung5 = new(() => AktiveFassung.LadenNummer(Daten.Lesen, 5));

    private static StadtFassung MitLaternen(StadtFassung f, IReadOnlyList<(float X, float Z, bool Doppelt)> laternen) => new()
    {
        StadtId = f.StadtId,
        Nummer = f.Nummer,
        Basis = f.Basis,
        Werkzeug = f.Werkzeug,
        Erstellt = f.Erstellt,
        Nachricht = f.Nachricht,
        Karte = f.Karte,
        Stadtdaten = f.Stadtdaten,
        Innenraeume = f.Innenraeume,
        Laternen = laternen,
        Beete = f.Beete,
    };

    [Fact]
    public async Task GleicherStand_EinmalGerechnet_GleichzeitigDieselbeRechnung_GleicheBytes()
    {
        // eigener Stand (eine Laterne verschoben), damit kein anderer Test denselben Eintrag schon gerechnet hat
        var f = Fassung5.Value;
        var stand = MitLaternen(f, [.. f.Laternen.Select((l, i) => i == 0 ? (l.X + 0.25f, l.Z, l.Doppelt) : l)]);
        var gleichzeitig = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => Task.Run(() => Projekt.LichtFuer(stand, Daten.Spiel))));
        Assert.NotNull(gleichzeitig[0]);
        Assert.All(gleichzeitig, k => Assert.Same(gleichzeitig[0], k));
        // derselbe Inhalt in einem neuen Objekt, mit Licht im Stand (zaehlt nicht mit): aus dem Vorrat
        var nochmal = Projekt.LichtFuer(MitLaternen(f, [.. f.Laternen.Select((l, i) => i == 0 ? (l.X + 0.25f, l.Z, l.Doppelt) : l)]).MitLicht(f.Licht), Daten.Spiel);
        Assert.Same(gleichzeitig[0], nochmal);
        // Gegenprobe: neu gerechnet, gleiche Bytes
        Gegenprobe.OhneFuerTests = "P689L";
        try
        {
            var neu = Projekt.LichtFuer(stand, Daten.Spiel)!;
            Assert.NotSame(gleichzeitig[0], neu);
            Assert.Equal((neu.Breite, neu.Hoehe, neu.X, neu.Z), (nochmal!.Breite, nochmal.Hoehe, nochmal.X, nochmal.Z));
            Assert.True(neu.Rg.AsSpan().SequenceEqual(nochmal.Rg), "Licht aus dem Vorrat weicht von einer neuen Rechnung ab");
        }
        finally
        {
            Gegenprobe.OhneFuerTests = null;
        }
    }

    [Fact]
    public void AndererStand_RechnetNeu()
    {
        var f = Fassung5.Value;
        var a = Projekt.LichtFuer(MitLaternen(f, [.. f.Laternen.Select((l, i) => i == 1 ? (l.X, l.Z + 0.5f, l.Doppelt) : l)]), Daten.Spiel);
        var b = Projekt.LichtFuer(MitLaternen(f, [.. f.Laternen.Select((l, i) => i == 1 ? (l.X, l.Z + 0.75f, l.Doppelt) : l)]), Daten.Spiel);
        Assert.NotNull(a);
        Assert.NotSame(a, b);
        // b kam mit Hausnetzen aus dem Licht-Vorrat (Bau von a davor): bytegleich mit einer Rechnung ganz ohne Vorrat
        Gegenprobe.OhneFuerTests = "P689L";
        try
        {
            var frisch = Projekt.LichtFuer(MitLaternen(f, [.. f.Laternen.Select((l, i) => i == 1 ? (l.X, l.Z + 0.75f, l.Doppelt) : l)]), Daten.Spiel)!;
            Assert.Equal((frisch.Breite, frisch.Hoehe, frisch.X, frisch.Z), (b!.Breite, b.Hoehe, b.X, b.Z));
            Assert.True(frisch.Rg.AsSpan().SequenceEqual(b.Rg), "Licht mit Hausnetzen aus dem Vorrat weicht ab");
        }
        finally
        {
            Gegenprobe.OhneFuerTests = null;
        }
    }

    [Fact]
    public void HausNetzeNah_MitVorrat_GleichOhne_ZweiterBauUebernimmt()
    {
        var f = Fassung5.Value;
        var stadt = f.StadtFuer(f.MitKarte(Daten.Spiel.Inhalt));
        var v = new StadtSzene.Vorrat();
        var ohne = StadtSzene.Bauen(stadt, null, Daten.Spiel.Grafik, null, Daten.Spiel.Feste).HausNetzeNah();
        _ = StadtSzene.Bauen(stadt, null, Daten.Spiel.Grafik, null, Daten.Spiel.Feste, vorrat: v).HausNetzeNah();
        var mit = StadtSzene.Bauen(stadt, null, Daten.Spiel.Grafik, null, Daten.Spiel.Feste, vorrat: v).HausNetzeNah();
        // hoechstens das Stellwerk (umgefaerbtes Modell, je Bau ein neues Objekt) wird neu gebaut
        Assert.True(v.Uebernommen > 10 && v.NeuGebaut <= 1, $"uebernommen {v.Uebernommen}, neu gebaut {v.NeuGebaut}");
        Assert.Equal(ohne.Count, mit.Count);
        for (var i = 0; i < ohne.Count; i++)
        {
            Assert.True(ohne[i].EckenFeld.SequenceEqual(mit[i].EckenFeld) && ohne[i].IndizesFeld.SequenceEqual(mit[i].IndizesFeld), "Hausnetz " + i + " weicht ab");
        }
    }
}

[CollectionDefinition("Licht-Vorrat allein", DisableParallelization = true)]
public sealed class LichtVorratAllein;
