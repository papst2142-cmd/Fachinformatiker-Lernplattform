using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Tests;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// V3c (Weisung P12-482, Nico a zu Frage 1 aus P12-308): die Laufzeiten nehmen die Szene der Pruefung (die Stadt wird je Schritt
/// nur einmal gebaut). Nach jedem Schritt (wie <see cref="WerkzeugSchnellTests"/>) muessen Laufzeiten und Funde GENAU gleich der
/// bisherigen Rechnung sein (eigene Szene, Gegenprobe <see cref="Laufzeiten.EigeneSzeneFuerTests"/>), und die geteilte Szene ist
/// bitgleich der Szene, die die Busrechnung selbst baut (<see cref="StadtSzeneHash"/>).
/// </summary>
public class V3cSzeneTeilenTests
{
    public static TheoryData<string, int> Staedte => new() { { "aktiv", 4 }, { "fassung0", 4 }, { "testkarte", 2 } };

    private static (List<StadtbauFund> Funde, List<Laufzeiten.Weg> Wege, Laufzeiten.GeteilteSzene Geteilt) Geteilt(StadtFassung f)
    {
        var geteilt = new Laufzeiten.GeteilteSzene();
        var wege = Task.Run(() => Laufzeiten.Rechnen(f, Daten.Spiel.Inhalt, Daten.Spiel.Grafik, geteilt), TestContext.Current.CancellationToken);
        var funde = Projekt.PruefenAussen(f, Daten.Spiel, null, [], geteilt);
        return (funde, wege.GetAwaiter().GetResult(), geteilt);
    }

    private static List<Laufzeiten.Weg> Eigene(StadtFassung f)
    {
        Laufzeiten.EigeneSzeneFuerTests = true;
        try
        {
            return Laufzeiten.Rechnen(f, Daten.Spiel.Inhalt, Daten.Spiel.Grafik, new Laufzeiten.GeteilteSzene());
        }
        finally
        {
            Laufzeiten.EigeneSzeneFuerTests = false;
        }
    }

    /// <summary>Die Szene, die die Busrechnung ohne Teilen selbst baut (wie <c>Laufzeiten.BusSpiel</c>).</summary>
    private static StadtSzene SelbstGebaut(StadtFassung f)
    {
        var stadt = (Stadt)SpielKern.Regeln.Stadt(f, f.MitKarte(Daten.Spiel.Inhalt), nachsichtig: true);
        using (Nachsicht.Werkzeugansicht())
        {
            return new StadtSpiel(stadt, StadtbauSpiel.Probestand(stadt.Inhalt), Ansicht3D.MitGebaeuden(Daten.Spiel.Grafik, f), f.Innenraeume).Szene;
        }
    }

    private static bool MitHaltestellen(StadtFassung f) => SpielDaten.Get(f.Stadtdaten, Haltestellen.Abschnitt) is List<object?> { Count: > 0 };

    [Theory]
    [MemberData(nameof(Staedte))]
    public void Laufzeiten_MitSzeneDerPruefung_GenauGleich_UndSzeneBitgleich(string welche, int schritte)
    {
        var p = WerkzeugSchnellTests.Oeffnen(welche);
        var z = new Random(482);
        var genommen = 0;
        var mitBus = 0;
        for (var s = 0; s <= schritte; s++)
        {
            if (s > 0)
            {
                p.AussenAendern("V3c Schritt", a => WerkzeugSchnellTests.Verschieben(a, z));
            }
            var f = p.Stand();
            var (funde, wege, geteilt) = Geteilt(f);
            Assert.Equal(Eigene(f), wege);
            Assert.Equal(Projekt.PruefenAussen(f, Daten.Spiel, wege: []), funde);
            if (!MitHaltestellen(f))
            {
                Assert.False(geteilt.Genommen);
                continue;
            }
            mitBus++;
            if (geteilt.Warten(f, Daten.Spiel.Grafik) is { } szene)
            {
                // bitgleicher Abdruck: die geteilte Szene ist genau die, die die Busrechnung selbst gebaut haette
                Assert.Equal(StadtSzeneHash.Stadt(SelbstGebaut(f)), StadtSzeneHash.Stadt(szene));
                Assert.True(geteilt.Genommen, welche + " Schritt " + s + ": Szene der Pruefung nicht genommen");
                genommen++;
            }
        }
        // die Probe hat wirklich geteilt (Staedte mit Bus), nicht nur zweimal selbst gebaut
        Assert.Equal(mitBus, genommen);
        if (welche != "fassung0")
        {
            Assert.True(genommen > 0, welche + ": keine Szene geteilt");
        }
    }

    /// <summary>Gegenprobe: mit dem Schalter baut die Busrechnung selbst und nimmt keine geteilte Szene.</summary>
    [Fact]
    public void Gegenprobe_EigeneSzene_NimmtNichts()
    {
        var f = WerkzeugSchnellTests.Oeffnen("aktiv").Stand();
        Assert.True(MitHaltestellen(f));
        var geteilt = new Laufzeiten.GeteilteSzene();
        geteilt.Setzen(f, Daten.Spiel.Grafik, SelbstGebaut(f));
        Laufzeiten.EigeneSzeneFuerTests = true;
        try
        {
            Laufzeiten.Rechnen(f, Daten.Spiel.Inhalt, Daten.Spiel.Grafik, geteilt);
        }
        finally
        {
            Laufzeiten.EigeneSzeneFuerTests = false;
        }
        Assert.False(geteilt.Genommen);
        // ohne Schalter wird dieselbe Szene genommen
        var zweite = new Laufzeiten.GeteilteSzene();
        zweite.Setzen(f, Daten.Spiel.Grafik, SelbstGebaut(f));
        Laufzeiten.Rechnen(f, Daten.Spiel.Inhalt, Daten.Spiel.Grafik, zweite);
        Assert.True(zweite.Genommen);
        // eine Szene zu einem anderen Stand (anderes Objekt) wird nie genommen, die Busrechnung baut selbst
        var fremd = new Laufzeiten.GeteilteSzene();
        fremd.Setzen(WerkzeugSchnellTests.Oeffnen("aktiv").Stand(), Daten.Spiel.Grafik, SelbstGebaut(f));
        Assert.Equal(Eigene(f), Laufzeiten.Rechnen(f, Daten.Spiel.Inhalt, Daten.Spiel.Grafik, fremd));
        Assert.False(fremd.Genommen);
    }

    /// <summary>
    /// Gegenprobe der Gegenprobe: eine falsche Szene (alle Haltestellen, die Fassung hat eine weniger) mit gleicher Signatur nimmt
    /// die Busrechnung, und der Vergleich mit der eigenen Szene faellt auf (sonst saehe der Test einen Fehler nicht).
    /// </summary>
    [Fact]
    public void GegenprobeDerGegenprobe_FalscheSzene_FaelltAuf()
    {
        var p = WerkzeugSchnellTests.Oeffnen("aktiv");
        var alt = SelbstGebaut(p.Stand());
        p.AussenAendern("V3c ohne Haltestelle", a =>
        {
            var halte = (List<object?>)SpielDaten.Get(Aussen.Stadtdaten(a), Haltestellen.Abschnitt)!;
            halte.RemoveAt(0);
        });
        var f = p.Stand();
        Assert.True(MitHaltestellen(f));
        var falsch = new Laufzeiten.GeteilteSzene();
        falsch.Setzen(f, Daten.Spiel.Grafik, alt);
        var mitFalscher = Laufzeiten.Rechnen(f, Daten.Spiel.Inhalt, Daten.Spiel.Grafik, falsch);
        Assert.True(falsch.Genommen);
        Assert.NotEqual(StadtSzeneHash.Stadt(SelbstGebaut(f)), StadtSzeneHash.Stadt(alt));
        Assert.NotEqual(Eigene(f), mitFalscher);
    }
}
