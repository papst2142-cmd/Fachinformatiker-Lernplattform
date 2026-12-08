using System.Text.Json.Nodes;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>Pruefung 2026, K3 (Weisungen L-03, L-06): „Ganze AP2 am Stück“, Satzwahl mit Firma-Regel und Ablauf der drei Teile.</summary>
public sealed class EchtAmStueckTests
{
    private static readonly string Datei = Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen", EchtSaetze.Datei);
    private static readonly EchtBestand Bestand = EchtSaetze.Laden(File.ReadAllBytes(Datei));

    private static KlausurEintrag Eintrag(string art, string satz) =>
        new("2026-12-07 10:00:00", art, 50, "4", new JsonObject { ["satz"] = satz }, null);

    [Theory]
    [InlineData("ae")]
    [InlineData("dpa")]
    public void EineFirma_BeideBereicheGleicheFirma(string fr)
    {
        var f = Fachrichtung.Nach(fr);
        var verlauf = new List<KlausurEintrag>();
        // jeden Satz von Bereich 1 einmal ziehen: immer die gleiche Firma in Bereich 2, Partner mit gleicher Nummer zuerst
        foreach (var _ in Bestand.Fuer(EchtSaetze.B1, fr))
        {
            if (EchtAmStueck.Saetze(f, Bestand, verlauf) is not { } paar)
            {
                // ohne Satz derselben Firma in Bereich 2 gibt es kein „am Stück“ (FIDP heute: jeder Satz eigene Firma)
                Assert.DoesNotContain(Bestand.Fuer(EchtSaetze.B1, fr), s => Bestand.Fuer(EchtSaetze.B2, fr).Any(p => p.Firma == s.Firma));
                return;
            }
            var (b1, b2) = paar;
            Assert.Equal(b1.Firma, b2.Firma);
            if (Bestand.Satz(EchtSaetze.Partner(b1.Kennung)) is { } partner && partner.Firma == b1.Firma)
            {
                Assert.Equal(partner.Kennung, b2.Kennung);
            }
            verlauf.Insert(0, Eintrag(EchtArten.Art(f, EchtSaetze.B1), b1.Kennung));
        }
    }

    [Fact]
    public void FidpHeute_JederSatzHatEigeneFirma_GegenprobeOhneRegel()
    {
        // Gegenprobe: ohne Firma-Regel (wie FISI) waere bei FIDP heute ein Paar mit zwei Firmen moeglich
        var dpa = Bestand.Fuer(EchtSaetze.B1, "dpa");
        var b2 = Bestand.Fuer(EchtSaetze.B2, "dpa");
        Assert.Contains(dpa, s => b2.Any(p => p.Firma != s.Firma));
    }

    [Theory]
    [InlineData("si")]
    [InlineData("dv")]
    public void ZweiFirmenErlaubt_NaechsterSatzJeBereich(string fr)
    {
        var f = Fachrichtung.Nach(fr);
        var (b1, b2) = EchtAmStueck.Saetze(f, Bestand, [])!.Value;
        Assert.Equal(Bestand.Fuer(EchtSaetze.B1, fr)[0].Kennung, b1.Kennung);
        Assert.Equal(Bestand.Fuer(EchtSaetze.B2, fr)[0].Kennung, b2.Kennung);
    }

    [Fact]
    public void Ablauf_DreiTeileNacheinander_JederTeilNurEinmal()
    {
        var f = Fachrichtung.Nach("si");
        var (b1, b2) = EchtAmStueck.Saetze(f, Bestand, [])!.Value;
        var stand = EchtAmStueck.Neu(f, b1, b2, new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero));
        Assert.Equal(EchtSaetze.B1, EchtAmStueck.Rolle(stand));
        Assert.True(EchtAmStueck.Weiter(stand, new JsonObject { ["dauer"] = 5400 }));
        Assert.Equal(EchtSaetze.B2, EchtAmStueck.Rolle(stand));
        Assert.True(EchtAmStueck.Weiter(stand, new JsonObject { ["dauer"] = 4800 }));
        Assert.Equal(EchtAmStueck.Wiso, EchtAmStueck.Rolle(stand));
        Assert.True(EchtAmStueck.Weiter(stand, new JsonObject { ["dauer"] = 3060 }));
        Assert.Null(EchtAmStueck.Rolle(stand));
        Assert.False(EchtAmStueck.Weiter(stand, new JsonObject { ["dauer"] = 1 }));
        Assert.Equal(13260, EchtAmStueck.Dauer(stand));
        Assert.Equal("3:41 Std.", EchtAmStueck.DauerText(EchtAmStueck.Dauer(stand)));
        Assert.Equal(b1.Kennung, EchtAmStueck.SatzKennung(stand, EchtSaetze.B1));
    }

    [Fact]
    public void Bewertung_NachWiso_ErstBereich1DannBereich2_JederEinmal_WisoNie()
    {
        var f = Fachrichtung.Nach("si");
        var (b1, b2) = EchtAmStueck.Saetze(f, Bestand, [])!.Value;
        var stand = EchtAmStueck.Neu(f, b1, b2, DateTimeOffset.UnixEpoch);
        JsonObject Teil(string art, string k) => new() { ["art"] = art, ["kennung"] = k, ["phase"] = Klausur.Bewertung, ["dauer"] = 60 };
        EchtAmStueck.Weiter(stand, Teil("echt_konzeption", "k1"));
        // Gegenprobe Absturz: der gespeicherte Lauf von Bereich 1 ist schon abgegeben und wird nicht noch einmal gezeigt
        Assert.True(EchtAmStueck.SchonAbgegeben(stand, Teil("echt_konzeption", "k1")));
        Assert.False(EchtAmStueck.SchonAbgegeben(stand, Teil("echt_netzwerke", "k2")));
        EchtAmStueck.Weiter(stand, Teil("echt_netzwerke", "k2"));
        EchtAmStueck.Weiter(stand, Teil("echt_wiso", "k3"));
        Assert.Equal("k1", Json.Text(EchtAmStueck.NaechsteBewertung(stand)!["kennung"]));
        Assert.False(EchtAmStueck.SchonAbgegeben(stand, Teil("echt_konzeption", "k1")));     // jetzt in der Bewertung: zeigen
        Assert.Equal("k2", Json.Text(EchtAmStueck.NaechsteBewertung(stand)!["kennung"]));
        Assert.Null(EchtAmStueck.NaechsteBewertung(stand));
    }

    /// <summary>
    /// Weisung L-13 (Fund L06-1): die Note kommt auf jeder Ansicht aus einer Stelle (<see cref="Core.Lernen.Trainer.Note"/>, IHK-Schluessel).
    /// Grenzen 80/81, 66/67, 49/50, 29/30 mit Gegenprobe; das Ergebnis „am Stück“ (K4) nimmt sie von dort, nie als festen Text.
    /// </summary>
    [Theory]
    [InlineData(80.0, "3 (Befriedigend)", 81.0, "2 (Gut)")]
    [InlineData(66.0, "4 (Ausreichend)", 67.0, "3 (Befriedigend)")]
    [InlineData(49.0, "5 (Mangelhaft)", 50.0, "4 (Ausreichend)")]
    [InlineData(29.0, "6 (Ungenügend)", 30.0, "5 (Mangelhaft)")]
    public void Note_IhkGrenzen_GleichePunkteGleicheNote(double unter, string noteUnter, double ueber, string noteUeber)
    {
        Assert.Equal(noteUnter, Core.Lernen.Trainer.Note(unter));
        Assert.Equal(noteUeber, Core.Lernen.Trainer.Note(ueber));
        // Gegenprobe: die beiden Seiten der Grenze bekommen nie dieselbe Note
        Assert.NotEqual(Core.Lernen.Trainer.Note(unter), Core.Lernen.Trainer.Note(ueber));
    }

    /// <summary>K4 (Weisung L-18): Ergebnis je Teil im Stand, Dauer = Summe der Teile, Note aus dem Notenschluessel.</summary>
    [Fact]
    public void Ergebnis_JeTeilGemerkt_DauerSumme()
    {
        var stand = new JsonObject();
        Assert.Null(EchtAmStueck.ErgebnisVon(stand, EchtSaetze.B1));
        EchtAmStueck.ErgebnisMerken(stand, EchtSaetze.B1, 71, Core.Lernen.Trainer.Note(71), 5000, "si_b1_22", new JsonObject { ["art"] = "echt_konzeption" });
        EchtAmStueck.ErgebnisMerken(stand, EchtSaetze.B2, 58, Core.Lernen.Trainer.Note(58), 5100, "si_b2_21", new JsonObject());
        EchtAmStueck.ErgebnisMerken(stand, EchtAmStueck.Wiso, 80, Core.Lernen.Trainer.Note(80), 3160, "wiso_01", new JsonObject { ["richtig"] = 24 });
        Assert.Equal(13260, EchtAmStueck.ErgebnisDauer(stand));
        Assert.Equal("3:41 Std.", EchtAmStueck.DauerText(EchtAmStueck.ErgebnisDauer(stand)));
        var wiso = EchtAmStueck.ErgebnisVon(stand, EchtAmStueck.Wiso)!;
        Assert.Equal("3 (Befriedigend)", Json.Text(wiso["note"]));
        Assert.Equal(24, Json.Zahl(wiso["richtig"]));
        Assert.Equal("echt_konzeption", Json.Text(EchtAmStueck.ErgebnisVon(stand, EchtSaetze.B1)!["art"]));
        // zweimal derselbe Teil: das juengere zaehlt, nie doppelt
        EchtAmStueck.ErgebnisMerken(stand, EchtSaetze.B2, 60, Core.Lernen.Trainer.Note(60), 5100, "si_b2_21", new JsonObject());
        Assert.Equal(13260, EchtAmStueck.ErgebnisDauer(stand));
        Assert.Equal(60, Json.Zahl(EchtAmStueck.ErgebnisVon(stand, EchtSaetze.B2)!["punkte"]));
    }
}
