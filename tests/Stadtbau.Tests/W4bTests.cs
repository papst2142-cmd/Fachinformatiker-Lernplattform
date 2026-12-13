using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// W4b (Weisung P12-228): Nicos Stadt 1 ist im Spiel Fassung 1; die Grundlage des Werkzeugs bleibt Fassung 0 (alte Projekte
/// bleiben lesbar, P12-20 Abschnitt 5). Nico Frage 2 = a: jede neue Stadt geht 1 Minute je Schritt (leere Stadt, Stadt-Datei
/// als neues Projekt), die Laufzeiten rechnen mit dem Wert der Stadt. Gegenprobe
/// <see cref="Aussen.UhrAltFuerTests"/>: Uhr der Vorlage (2 Minuten) wie bis S 0.47.0.
/// </summary>
public class W4bTests
{
    private static Spieldaten D => Daten.Spiel;

    private const string NicoDatei = "tests/Stadtbau.Tests/Testdaten/nico/stadt1_S0.47.0.fistadt";

    private static long Minuten(Projekt p) =>
        Py.Int(((PyObjekt)Aussen.Stadtdaten(p.AussenStand)["uhr"]!)["minuten_je_schritt"]);

    [Fact]
    public void Grundlage_BleibtFassung0_ObwohlDasSpielFassung7Zeigt()
    {
        Assert.Equal(0, D.Fassung.Nummer);
        Assert.Equal(Spieldaten.FruehereBasis, D.Fassung.Nummer);
        // seit Patch A 0.75.2 zeigt das Spiel Fassung 2 (Weisung P12-263), seit A 1.50.0 Fassung 3 (Fassung 2 plus Licht,
        // Weisung P12-597), seit A 1.51.0 Fassung 4 (neues Licht, P12-640), dann Fassung 5 (P12-648), seit A 1.56.1 Fassung 6 (GP-75);
        // seit A 1.58.0 Fassung 7 (Uhr 13 je 105, P12-790/794), seit A 1.62.0 Fassung 8 (Uhr 65 je 144, P12-876), seit A 1.63.0
        // Fassung 9 (Uhr 65 je 288, P12-904); die Grundlage des Werkzeugs bleibt Fassung 0
        Assert.Equal(9, AktiveFassung.Laden(Daten.Lesen).Nummer);
        Assert.Equal(2, Py.Int(((PyObjekt)D.Fassung.Stadtdaten["uhr"]!)["minuten_je_schritt"]));
    }

    /// <summary>Nenner der Uhr eines Projekts (ohne Eintrag 1).</summary>
    private static long Nenner(Projekt p) =>
        ((PyObjekt)Aussen.Stadtdaten(p.AussenStand)["uhr"]!) is var u && Py.Hat(u, Lernplattform.Core.Spiel.Probe.Gehuhr.NennerSchluessel)
            ? Py.Int(u[Lernplattform.Core.Spiel.Probe.Gehuhr.NennerSchluessel]) : 1;

    /// <summary>
    /// S 0.81.0 (Weisungen P12-747 und P12-753, ersetzt Nicos "1 Minute je Schritt"): jede neue Stadt geht 13 Minuten je 105
    /// Schritte (Tag 07:00-20:00 = 15 Minuten Gehen); Gegenproben: <see cref="Aussen.UhrEineMinuteFuerTests"/> 1 Minute je Schritt
    /// ohne Nenner wie bis S 0.80.4, <see cref="Aussen.UhrAltFuerTests"/> die Uhr der Vorlage wie bis S 0.47.0.
    /// </summary>
    [Fact]
    public void NeueStaedte_13Je105_GegenprobenEineMinuteUndAlt()
    {
        var leer = Projekt.Neu("Leer", D, Daten.NeueAblage(), leer: (40, 32));
        Assert.Equal((13, 105), (Minuten(leer), Nenner(leer)));
        // ein neues Projekt „Stadt 1“ baut auf Fassung 0 (alte Stadt, Grundlage des Werkzeugs) und bleibt bei ihrer Uhr
        var stadt = Projekt.Neu("Stadt", D, Daten.NeueAblage());
        Assert.Equal((2, 1), (Minuten(stadt), Nenner(stadt)));
        var nico = Projekt.AusStadtDatei(Daten.Lesen(NicoDatei)!, D, Daten.NeueAblage(), "Nico");
        Assert.Equal((13, 105), (Minuten(nico), Nenner(nico)));
        Aussen.UhrEineMinuteFuerTests = true;
        try
        {
            var l1 = Projekt.Neu("Leer", D, Daten.NeueAblage(), leer: (40, 32));
            Assert.Equal((1, 1), (Minuten(l1), Nenner(l1)));
            var n1 = Projekt.AusStadtDatei(Daten.Lesen(NicoDatei)!, D, Daten.NeueAblage(), "Nico");
            Assert.Equal((1, 1), (Minuten(n1), Nenner(n1)));
        }
        finally
        {
            Aussen.UhrEineMinuteFuerTests = false;
        }
        Aussen.UhrAltFuerTests = true;
        try
        {
            Assert.Equal(2, Minuten(Projekt.Neu("Leer", D, Daten.NeueAblage(), leer: (40, 32))));
            Assert.Equal(2, Minuten(Projekt.AusStadtDatei(Daten.Lesen(NicoDatei)!, D, Daten.NeueAblage(), "Nico")));
        }
        finally
        {
            Aussen.UhrAltFuerTests = false;
        }
    }

    [Fact]
    public void Vorgabe_BleibtNachSpeichernUndOeffnen_UndStehtInDerStadtDatei()
    {
        var ablage = Daten.NeueAblage();
        var p = Projekt.Neu("Leer", D, ablage, leer: (40, 32));
        var wieder = Projekt.Oeffnen(p.Datei, D, ablage);
        Assert.Equal((13, 105), (Minuten(wieder), Nenner(wieder)));
        var uhr = (PyObjekt)wieder.Stand().Stadtdaten["uhr"]!;
        Assert.Equal(13, Py.Int(uhr["minuten_je_schritt"]));
        Assert.Equal(105, Py.Int(uhr[Lernplattform.Core.Spiel.Probe.Gehuhr.NennerSchluessel]));
        // das Projekt speichert die Uhr nicht (keine neue Formatnummer): eine Stadt-Datei als neues Projekt bleibt bei 3 und
        // bekommt die Vorgabe beim Oeffnen wieder
        var nico = Projekt.AusStadtDatei(Daten.Lesen(NicoDatei)!, D, ablage, "Nico");
        nico.Speichern(vonHand: true);
        var text = File.ReadAllText(nico.Datei);
        Assert.DoesNotContain(Lernplattform.Core.Spiel.Probe.Gehuhr.NennerSchluessel, text, StringComparison.Ordinal);
        Assert.Equal(3, Py.Int(((PyObjekt)Py.Lesen(text)!)["formatversion"]));
        Assert.False(Projekt.Oeffnen(nico.Datei, D, ablage).NurLesen);
        Assert.Equal((13, 105), (Minuten(Projekt.Oeffnen(nico.Datei, D, ablage)), Nenner(Projekt.Oeffnen(nico.Datei, D, ablage))));
    }

    /// <summary>
    /// Nicos Stadt 1: mit 1 Minute je Schritt ist jede Laufzeit genau halb so lang wie mit 2 (gleiche Wege, Meldung P12-130);
    /// seit S 0.81.0 kostet jeder Weg ab Tagesbeginn genau seine Schritte × 13 / 105 (abgerundet, die Schritte = Minuten mit 1).
    /// </summary>
    [Fact]
    public void NicosStadt1_LaufzeitenHalb_UndNeu13Je105()
    {
        List<Laufzeiten.Weg> Rechnen() => Laufzeiten.Rechnen(Projekt.AusStadtDatei(Daten.Lesen(NicoDatei)!, D, Daten.NeueAblage(), "Nico").Stand(), D.Inhalt, D.Grafik);
        var neu = Rechnen();
        List<Laufzeiten.Weg> eins;
        List<Laufzeiten.Weg> alt;
        Aussen.UhrEineMinuteFuerTests = true;
        try
        {
            eins = Rechnen();
        }
        finally
        {
            Aussen.UhrEineMinuteFuerTests = false;
        }
        Aussen.UhrAltFuerTests = true;
        try
        {
            alt = Rechnen();
        }
        finally
        {
            Aussen.UhrAltFuerTests = false;
        }
        Assert.Equal(alt.Count, eins.Count);
        Assert.Equal(eins.Count, neu.Count);
        var altJe = alt.ToDictionary(w => (w.Von, w.Nach));
        var neuJe = neu.ToDictionary(w => (w.Von, w.Nach));
        foreach (var w in eins)
        {
            Assert.Equal(altJe[(w.Von, w.Nach)].Minuten, w.Minuten * 2);
            Assert.Equal(w.Minuten is { } s ? s * 13 / 105 : null, neuJe[(w.Von, w.Nach)].Minuten);
        }
        string Angabe(List<Laufzeiten.Weg> wege) =>
            $"{wege.Count} Wege, ab 60 Min. zu Fuss {wege.Count(w => w.Minuten >= Laufzeiten.GelbAb)}, mit Bus kuerzer ab 60 {wege.Count(w => w.Kuerzer >= Laufzeiten.GelbAb)}, " +
            $"laengster {wege.MaxBy(w => w.Minuten)?.VonName} -> {wege.MaxBy(w => w.Minuten)?.NachName} {wege.Max(w => w.Minuten)} Min.";
        TestContext.Current.SendDiagnosticMessage("2 Min.: " + Angabe(alt) + "\n1 Min.: " + Angabe(eins) + "\n13/105: " + Angabe(neu));
    }
}
