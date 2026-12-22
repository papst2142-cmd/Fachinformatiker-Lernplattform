using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// V3b (Weisung P12-481): jede schnellere Rechnung muss GENAU dasselbe ergeben wie die alte (je ein Gegenprobe-Schalter,
/// AsyncLocal): Pruefung mit Regelgruppen nebeneinander, Laufzeiten mit Vorab-Wegen, Sichtkegel einmal je Bild,
/// Strassensuche nach Feldern, Vorrat der Wuerfe im Kleingruen, Wegsuche (naechste freie Zelle in Ringen, mehrere Ziele in
/// einer Suche). Nach zufaelligen Schritten wie <see cref="WerkzeugSchnellTests"/> an Stadt 1, Fassung 0 und der Testkarte.
/// </summary>
[Collection("Testkarte")]
public class V3bSchnellTests
{
    public static TheoryData<string, int> Staedte => new() { { "aktiv", 3 }, { "fassung0", 2 }, { "testkarte", 2 } };

    private static T Mit<T>(Action<bool> schalter, Func<T> rechnen)
    {
        schalter(true);
        try
        {
            return rechnen();
        }
        finally
        {
            schalter(false);
        }
    }

    [Theory]
    [MemberData(nameof(Staedte))]
    public void Pruefung_Nebeneinander_GleicheFundeWieNacheinander(string welche, int schritte)
    {
        var p = WerkzeugSchnellTests.Oeffnen(welche);
        var z = new Random(4811);
        var rot = 0;
        for (var s = 0; s <= schritte; s++)
        {
            if (s > 0)
            {
                p.AussenAendern("V3b Schritt", a => WerkzeugSchnellTests.Verschieben(a, z));
            }
            var f = p.Stand();
            var neu = Projekt.PruefenAussen(f, Daten.Spiel, wege: []);
            var alt = Mit(v => StadtbauPruefung.NacheinanderFuerTests = v, () => Projekt.PruefenAussen(f, Daten.Spiel, wege: []));
            Assert.Equal(alt.Select(x => x.ToString()), neu.Select(x => x.ToString()));
            rot += neu.Count(x => x.Rot);
        }
        Assert.True(rot > 0, welche + ": kein roter Fund");
    }

    /// <summary>
    /// S 0.84.0: die Vorschau (3D-Schatten, Aussehen) prueft mit Vorrat und ohne Laufzeiten; ihre roten Funde sind nach jedem
    /// Schritt und nach Rueckgaengig genau die der Liste rechts, die alles neu rechnet.
    /// </summary>
    [Theory]
    [MemberData(nameof(Staedte))]
    public void Vorschau_MitVorrat_GleicheRoteFundeWieDieListe(string welche, int schritte)
    {
        var p = WerkzeugSchnellTests.Oeffnen(welche);
        var z = new Random(4813);
        var rot = 0;
        void Vergleichen()
        {
            var liste = Projekt.PruefenAussen(p.Stand(), Daten.Spiel, Aussen.Bauten(p.AussenStand)).Where(x => x.Rot).Select(x => x.ToString()).ToList();
            var vorschau = Bauen3D.Pruefen(p.AussenStand, p.Basis, p.Innenraeume(), p.Daten, p.PruefVorrat);
            Assert.Equal(liste, vorschau.Where(x => x.Rot).Select(x => x.ToString()));
            rot += liste.Count;
        }
        Vergleichen();
        for (var s = 0; s < schritte; s++)
        {
            p.AussenAendern("Schritt", a => WerkzeugSchnellTests.Verschieben(a, z));
            Vergleichen();
        }
        Assert.True(rot > 0, welche + ": kein roter Fund");
        while (p.Rueckgaengig())
        {
            Vergleichen();
        }
        Vergleichen();
        // Gegenprobe: der Vorrat wird wirklich benutzt
        Assert.True(p.PruefVorrat.Orte.Uebernommen > 5, welche + ": nichts aus dem Vorrat");
    }

    /// <summary>Gegenprobe: ein falsch uebernommener Ort faellt im Vergleich auf (ein Haus auf einem anderen).</summary>
    [Fact]
    public void Gegenprobe_Vorschau_FalschUebernommenerOrt_GibtAndereFunde()
    {
        var p = WerkzeugSchnellTests.Oeffnen("fassung0");
        var vorrat = new StadtbauPruefung.PruefVorrat();
        List<string> Rot(StadtbauPruefung.PruefVorrat? v) =>
            [.. Bauen3D.Pruefen(p.AussenStand, p.Basis, p.Innenraeume(), p.Daten, v).Where(x => x.Rot).Select(x => x.ToString())];
        Assert.Equal(Rot(null), Rot(vorrat));
        var haeuser = AussenBearbeitung.Alle(p.AussenStand).Where(x => x.Stelle.Art == AussenArt.Haus).ToList();
        var (von, nach) = (AussenBearbeitung.HausMitte(p.AussenStand, haeuser[0].Stelle), AussenBearbeitung.HausMitte(p.AussenStand, haeuser[1].Stelle));
        p.AussenAendern("Haus auf Haus", a => AussenBearbeitung.Verschieben(a, haeuser[0].Stelle, nach.X - von.X, nach.Y - von.Y));
        var richtig = Rot(null);
        Assert.NotEmpty(richtig);
        vorrat.Spaet.FalschUebernehmenFuerTests = vorrat.Neu.FalschUebernehmenFuerTests = true;
        Assert.NotEqual(richtig, Rot(vorrat));
        vorrat.Spaet.FalschUebernehmenFuerTests = vorrat.Neu.FalschUebernehmenFuerTests = false;
        Assert.Equal(richtig, Rot(vorrat));
    }

    [Theory]
    [InlineData("aktiv")]
    [InlineData("testkarte")]
    public void Laufzeiten_MitVorab_GleichWieOhne(string welche)
    {
        var p = WerkzeugSchnellTests.Oeffnen(welche);
        var z = new Random(4812);
        for (var s = 0; s < 2; s++)
        {
            if (s > 0)
            {
                p.AussenAendern("V3b Schritt", a => WerkzeugSchnellTests.Verschieben(a, z));
            }
            var f = p.Stand();
            var neu = Laufzeiten.Rechnen(f, Daten.Spiel.Inhalt, Daten.Spiel.Grafik);
            var alt = Mit(v => Laufzeiten.VorabAusFuerTests = v, () => Laufzeiten.Rechnen(f, Daten.Spiel.Inhalt, Daten.Spiel.Grafik));
            Assert.Equal(alt, neu);
            Assert.Contains(neu, w => w.Minuten is not null);
        }
    }

    [Theory]
    [InlineData("aktiv")]
    [InlineData("testkarte")]
    public void GrenzenLive_Sichtkegel_GleichWieAlt(string welche)
    {
        var f = WerkzeugSchnellTests.Oeffnen(welche).Stand();
        var neu = GrenzenLive.Fuer(f, Daten.Spiel);
        var alt = Mit(v => Sichtkegel.AltFuerTests = v, () => GrenzenLive.Fuer(f, Daten.Spiel));
        Assert.Equal(alt.Kacheln, neu.Kacheln);
        Assert.Equal(alt.Felder, neu.Felder);
        Assert.Equal(alt with { Kacheln = null, Felder = [] }, neu with { Kacheln = null, Felder = [] });
        Assert.True(neu.Gesamt.Dreiecke > 0 || neu.Kacheln is { Count: > 0 });
    }

    [Theory]
    [InlineData("aktiv")]
    [InlineData("fassung0")]
    [InlineData("testkarte")]
    public void Strassensuche_GleicheStrasseWieAlt(string welche)
    {
        var szene = Ansicht3D.Bauen(WerkzeugSchnellTests.Oeffnen(welche).Stand(), Daten.Spiel, Ansicht3D.Einstellung.Standard).Szene;
        Assert.NotEmpty(szene.Strassen);
        var z = new Random(4813);
        for (var i = 0; i < 400; i++)
        {
            // auf der Karte, am Rand und daneben; dazu genau auf Punkten der Strassen (gleich weit zu zwei Strassen)
            var ziel = i % 4 == 3 && szene.Strassen[z.Next(szene.Strassen.Count)] is { Count: > 0 } s
                ? s[z.Next(s.Count)]
                : new Vector2((float)((z.NextDouble() * (szene.Breite + 20)) - 10), (float)((z.NextDouble() * (szene.Tiefe + 20)) - 10));
            var neu = Nachtlicht.StrasseVon(szene.Strassen, ziel);
            var alt = Nachtlicht.StrasseVonAlt(szene.Strassen, ziel);
            Assert.Same(alt.Strasse, neu.Strasse);
            Assert.Equal(alt.Laenge, neu.Laenge);
            Assert.Equal(alt.Seite, neu.Seite);
        }
        var laternen = szene.Laternen;
        var szeneAlt = Mit(v => Strassensuche.AltFuerTests = v, () =>
        {
            var sz = Ansicht3D.Bauen(WerkzeugSchnellTests.Oeffnen(welche).Stand(), Daten.Spiel, Ansicht3D.Einstellung.Standard).Szene;
            _ = sz.Laternen;
            return sz;
        });
        Assert.Equal(szeneAlt.Laternen, laternen);
    }

    [Theory]
    [InlineData("aktiv")]
    [InlineData("testkarte")]
    public void Kleingruen_MitVorrat_GleichWieOhne(string welche)
    {
        var f = WerkzeugSchnellTests.Oeffnen(welche).Stand();
        Gruen.Ergebnis? Bauen() => Ansicht3D.Bauen(f, Daten.Spiel, Ansicht3D.Einstellung.Standard).Szene.GruenKlein;
        var alt = Mit(v => Gruen.OhneVorratFuerTests = v, Bauen);
        // zweimal: beim zweiten Bau kommen die Wuerfe aus dem Vorrat
        foreach (var neu in new[] { Bauen(), Bauen() })
        {
            Assert.NotNull(neu);
            Assert.Equal(alt!.Teile, neu.Teile);
            Assert.Equal(alt.Stuecke, neu.Stuecke);
            Assert.Equal(alt.Baeume, neu.Baeume);
            Assert.Equal(alt.Anzahl, neu.Anzahl);
        }
        Assert.NotEmpty(alt!.Stuecke);
    }

    [Fact]
    public void Wegsuche_Ringe_UndMehrereZiele_GleichWieAlt()
    {
        var z = new Random(4814);
        for (var runde = 0; runde < 6; runde++)
        {
            var (spalten, zeilen) = (20 + z.Next(40), 20 + z.Next(40));
            var dichte = 0.2 + (z.NextDouble() * 0.6);
            var frei = new List<(int, int)>();
            for (var s = 0; s < spalten; s++)
            {
                for (var r = 0; r < zeilen; r++)
                {
                    if (z.NextDouble() < dichte)
                    {
                        frei.Add((s, r));
                    }
                }
            }
            var schritt = 0.25;
            Func<double, double, bool>? fein = runde % 2 == 0 ? null : (x, y) => ((int)(x * 7) + (int)(y * 5)) % 11 == 0;
            var w = new Wegsuche(frei, schritt, fein);
            (double, double) Stelle() => ((z.NextDouble() * (spalten + 6) * schritt) - (3 * schritt), (z.NextDouble() * (zeilen + 6) * schritt) - (3 * schritt));
            for (var i = 0; i < 300; i++)
            {
                var (x, y) = Stelle();
                var neu = w.NaechsteFreie(x, y);
                var alt = Mit(v => Wegsuche.NaechsteAltFuerTests = v, () => w.NaechsteFreie(x, y));
                Assert.Equal(alt, neu);
            }
            for (var i = 0; i < 20; i++)
            {
                var start = Stelle();
                var ziele = Enumerable.Range(0, 1 + z.Next(8)).Select(_ => Stelle()).ToList();
                var alle = w.Wege(start, ziele);
                for (var k = 0; k < ziele.Count; k++)
                {
                    Assert.Equal(w.Weg(start, ziele[k]), alle[k]);
                }
            }
        }
    }
}
