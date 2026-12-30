using System.Text.Json;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-39 (Nico 25.12.2026): Bestenliste und Uhr der Arkade-Grundlage, fuer alle Arkade-Spiele gleich. Regel (Nico 18:05): Zeit-Spiele
/// Platz 1 = 1,25 × B, Platz 10 = 4 × B; Punkte-Spiele 0,8 × B bis 0,25 × B; dazwischen gleichmaessig gestaffelt. Zu jedem Beleg eine Gegenprobe.
/// </summary>
public sealed class ArkadeBestenlisteTests
{
    [Fact]
    public void Staffel_Zeit_VonEinsFuenfundzwanzigBisVierMalB_JederPlatzGleicherFaktor()
    {
        var s = ArkadeBestenliste.Staffel(100, ArkadeWertung.Zeit);
        Assert.Equal(10, s.Count);
        Assert.Equal(125, s[0], 9);
        Assert.Equal(400, s[9], 9);
        var faktor = s[1] / s[0];
        // jeder Platz ist um denselben Faktor (rund 13,8 %) langsamer als der davor
        Assert.Equal(1.138, faktor, 3);
        Assert.All(Enumerable.Range(1, 9), i => Assert.Equal(faktor, s[i] / s[i - 1], 9));
        // Gegenprobe: gleichmaessig heisst nicht in gleichen Sekunden-Schritten
        Assert.NotEqual(s[1] - s[0], s[9] - s[8], 3);
    }

    [Fact]
    public void Staffel_Punkte_UmgekehrtVonNullAchtBisEinViertel()
    {
        var s = ArkadeBestenliste.Staffel(1000, ArkadeWertung.Punkte);
        Assert.Equal(800, s[0], 9);
        Assert.Equal(250, s[9], 9);
        Assert.True(s.Zip(s.Skip(1)).All(p => p.First > p.Second));
        Assert.Throws<ArgumentOutOfRangeException>(() => ArkadeBestenliste.Staffel(0, ArkadeWertung.Punkte));
        Assert.Throws<ArgumentOutOfRangeException>(() => ArkadeBestenliste.Staffel(double.NaN, ArkadeWertung.Zeit));
    }

    [Fact]
    public void NeueListe_ZehnErfundeneNamen_AlleAusgedacht()
    {
        var l = ArkadeBestenliste.Neu(60, ArkadeWertung.Zeit);
        Assert.Equal(ArkadeBestenliste.Namen, l.Eintraege.Select(e => e.Name));
        Assert.Equal(10, ArkadeBestenliste.Namen.Distinct().Count());
        Assert.All(l.Eintraege, e => Assert.Equal((ArkadeBestenliste.Ausgedacht, ""), (e.Herkunft, e.Datum)));
        Assert.Equal(0, l.EigenerBestwert);
    }

    /// <summary>Wer fehlerfrei und mit allem schneller ist als 1,25 × B, steht auf Platz 1; schlechter als 4 × B steht man nicht drin.</summary>
    [Fact]
    public void Eintragen_ReihtSichEin_UndArbeitetSichHoch()
    {
        var l = ArkadeBestenliste.Neu(100, ArkadeWertung.Zeit);
        var (l1, e1) = l.Eintragen(450, "2026-12-25");
        Assert.Equal((0, true, 450.0), (e1.Platz, e1.NeueBestzeit, e1.Bestwert));
        Assert.DoesNotContain(l1.Eintraege, e => e.Eigen);
        var (l2, e2) = l1.Eintragen(300, "2026-12-26");
        Assert.Equal(8, e2.Platz);
        Assert.Equal(("Du", "hier", "2026-12-26"), (l2.Eintraege[7].Name, l2.Eintraege[7].Herkunft, l2.Eintraege[7].Datum));
        Assert.Equal("Lotta", l2.Eintraege[9].Name);
        // schlechter als die eigene Bestzeit: Platz ja, Bestzeit bleibt
        var (l3, e3) = l2.Eintragen(350, "2026-12-27");
        Assert.Equal((10, false, 300.0), (e3.Platz, e3.NeueBestzeit, e3.Bestwert));
        Assert.Equal(2, l3.Eintraege.Count(e => e.Eigen));
        var (l4, e4) = l3.Eintragen(124.9, "2026-12-28");
        Assert.Equal((1, true), (e4.Platz, e4.NeueBestzeit));
        Assert.Equal(10, l4.Eintraege.Count);
        Assert.Equal("Kira", l4.Eintraege[1].Name);
    }

    [Fact]
    public void Eintragen_GleichGut_WerZuerstDaWarBleibtVorn()
    {
        var l = ArkadeBestenliste.Neu(100, ArkadeWertung.Zeit);
        var (_, e) = l.Eintragen(125, "2026-12-25");
        Assert.Equal(2, e.Platz);
        var (_, p) = ArkadeBestenliste.Neu(1000, ArkadeWertung.Punkte).Eintragen(800, "2026-12-25");
        Assert.Equal(2, p.Platz);
        var (lp, p1) = ArkadeBestenliste.Neu(1000, ArkadeWertung.Punkte).Eintragen(801, "2026-12-25", zeit: 312.5);
        Assert.Equal(1, p1.Platz);
        // Punkte-Spiele schreiben die Zeit dazu (ARK-43); sie zaehlt nicht fuer den Platz und bleibt in der Datei
        Assert.Equal(312.5, lp.Eintraege[0].Zeit);
        Assert.Equal(312.5, ArkadeBestenstand.Lesen(new ArkadeBestenstand().Mit("a", lp).Schreiben()).Listen["a"].Eintraege[0].Zeit);
        Assert.Equal(0, lp.Eintraege[1].Zeit);
        Assert.Throws<ArgumentOutOfRangeException>(() => l.Eintragen(0, "2026-12-25"));
    }

    [Fact]
    public void NeuerBestwert_RechnetNurAusgedachteNeu_EigeneBleiben()
    {
        var (l, _) = ArkadeBestenliste.Neu(100, ArkadeWertung.Zeit).Eintragen(150, "2026-12-25");
        var neu = l.MitB(50, ArkadeWertung.Zeit);
        Assert.Equal(62.5, neu.Eintraege[0].Wert, 9);
        var eigen = Assert.Single(neu.Eintraege, e => e.Eigen);
        Assert.Equal(150, eigen.Wert);
        Assert.Equal(10, neu.Eintraege.Count);
        Assert.Same(l, l.MitB(100, ArkadeWertung.Zeit));
    }

    /// <summary>ARK-87: eigene Faktoren eines Spiels; die gemeinsamen bleiben. Eine herausgefallene Bestzeit kommt zurueck, wenn sie jetzt hineingehoert, aber nur einmal.</summary>
    [Fact]
    public void EigeneFaktoren_UndHerausgefalleneBestzeitKommtZurueck()
    {
        var (alt, e) = ArkadeBestenliste.Neu(29.4, ArkadeWertung.Zeit).Eintragen(156.4, "2026-12-26");
        Assert.Equal(0, e.Platz);
        Assert.DoesNotContain(alt.Eintraege, x => x.Eigen);
        var neu = alt.MitB(156.999, ArkadeWertung.Zeit, (1, 2));
        Assert.Equal((true, 156.4, 10), (neu.Eintraege[0].Eigen, neu.Eintraege[0].Wert, neu.Eintraege.Count));
        Assert.Equal(156.999, neu.Eintraege[1].Wert, 6);
        var nochmal = neu.MitB(156.999, ArkadeWertung.Zeit, (1, 2));
        Assert.Equal(neu.Eintraege, nochmal.Eintraege);
        Assert.Equal(125, ArkadeBestenliste.Neu(100, ArkadeWertung.Zeit).Eintraege[0].Wert, 6);
        // Gegenprobe: gehoert sie weiter nicht hinein, bleibt sie draußen
        Assert.DoesNotContain(alt.MitB(30, ArkadeWertung.Zeit).Eintraege, x => x.Eigen);
    }

    [Fact]
    public void Spielzeit_WaechstUndBleibtInDerDatei_AltBeginntBeiNull()
    {
        var s = new ArkadeBestenstand().Gespielt(100.5).Gespielt(-3).Gespielt(20);
        Assert.Equal(120.5, ArkadeBestenstand.Lesen(s.Schreiben()).Spielzeit);
        Assert.Equal(0, ArkadeBestenstand.Lesen("{\"format\":1,\"listen\":{}}").Spielzeit);
        Assert.Equal(("2 Min. 0 Sek.", "1 Std. 0 Min.", "11 Std. 9 Min."), (ArkadeBestenstand.Dauer(120.5), ArkadeBestenstand.Dauer(3600), ArkadeBestenstand.Dauer(40199)));
    }

    [Fact]
    public void Text_ZeitUndPunkte()
    {
        Assert.Equal("0:41", ArkadeBestenliste.Text(41.97, ArkadeWertung.Zeit));
        Assert.Equal("12:05", ArkadeBestenliste.Text(725, ArkadeWertung.Zeit));
        Assert.Equal("1:02:03", ArkadeBestenliste.Text(3723, ArkadeWertung.Zeit));
        Assert.Equal("12.346", ArkadeBestenliste.Text(12345.6, ArkadeWertung.Punkte));
    }

    // ---------- Uhr ----------

    private static readonly string[] Reihe = ["1-1", "1-2", "Finale"];

    [Fact]
    public void Uhr_FehlversucheZaehlenMit_DurchlaufIstDieSumme()
    {
        var u = new ArkadeUhr().Anfangen("1-1", Reihe);
        u = u.Zaehlen("1-1", 20, Reihe);
        var (u1, z1, d1) = u.Geschafft("1-1", 30, Reihe);
        Assert.Equal((50.0, (double?)null), (z1, d1));
        var (u2, z2, _) = u1.Zaehlen("1-2", 5, Reihe).Geschafft("1-2", 40, Reihe);
        Assert.Equal(45, z2);
        var (u3, z3, d3) = u2.Geschafft("Finale", 100, Reihe);
        Assert.Equal((100.0, (double?)195), (z3, d3));
        Assert.Equal(-1, u3.Naechster);
        Assert.Empty(u3.Versuche);
    }

    /// <summary>Ein geschafftes Level noch einmal oder ein Bonuslevel zaehlt nicht zum Durchlauf und bricht ihn nicht ab; ohne Anfang beim ersten Level kein Durchlauf.</summary>
    [Fact]
    public void Uhr_AnderesLevelDazwischen_ZaehltNicht_OhneAnfangKeinDurchlauf()
    {
        var (u, _, _) = new ArkadeUhr().Anfangen("1-1", Reihe).Geschafft("1-1", 30, Reihe);
        u = u.Anfangen("1-1", Reihe);
        var (u1, z, d) = u.Zaehlen("1-Bonus", 99, Reihe).Geschafft("1-1", 25, Reihe);
        Assert.Equal((25.0, (double?)null), (z, d));
        Assert.Equal((1, 30.0), (u1.Naechster, u1.Durchlauf));
        var (u2, _, _) = u1.Geschafft("1-2", 40, Reihe);
        var (_, _, ende) = u2.Geschafft("Finale", 100, Reihe);
        Assert.Equal(170, ende);
        // Gegenprobe: wer ohne Durchlauf mitten drin anfaengt, bekommt keine Durchlauf-Zeit
        var (_, _, keiner) = new ArkadeUhr().Anfangen("1-2", Reihe).Geschafft("Finale", 100, Reihe);
        Assert.Null(keiner);
    }

    // ---------- Datei ----------

    [Fact]
    public void Datei_HinUndZurueck_UnbekannteFelderBleiben()
    {
        var (l, _) = ArkadeBestenliste.Neu(100, ArkadeWertung.Zeit).Eintragen(130, "2026-12-25");
        var s = new ArkadeBestenstand().Mit("1-1", l) with { Uhr = new ArkadeUhr().Anfangen("1-1", Reihe).Zaehlen("1-1", 12.5, Reihe) };
        var json = s.Schreiben();
        Assert.Contains("\"format\":1", json);
        Assert.Contains("\"herkunft\":\"hier\"", json);
        Assert.Contains("\"herkunft\":\"ausgedacht\"", json);
        // eine spaetere Fassung schreibt mehr dazu (z. B. Freunde): beim Lesen und Schreiben geht nichts verloren
        var mehr = json.Replace("\"herkunft\":\"hier\"", "\"herkunft\":\"hier\",\"kennung\":\"abc\"").Replace("\"format\":1", "\"format\":1,\"freunde\":[\"x\"]");
        var wieder = ArkadeBestenstand.Lesen(mehr).Schreiben();
        Assert.Contains("\"kennung\":\"abc\"", wieder);
        Assert.Contains("\"freunde\":[\"x\"]", wieder);
        var zurueck = ArkadeBestenstand.Lesen(wieder);
        Assert.Equal(130, Assert.Single(zurueck.Listen["1-1"].Eintraege, e => e.Eigen).Wert);
        Assert.Equal(12.5, zurueck.Uhr.Versuche["1-1"]);
        Assert.Equal(0, zurueck.Uhr.Naechster);
    }

    [Fact]
    public void Datei_Kaputt_IstLeer_NeuereFassungWirdNichtUeberschrieben()
    {
        Assert.Empty(ArkadeBestenstand.Lesen("{kaputt").Listen);
        Assert.Empty(ArkadeBestenstand.Lesen("{\"listen\":{\"1-1\":{\"eintraege\":[{\"wert\":1}]}}}").Listen);
        Assert.Empty(ArkadeBestenstand.Lesen("{\"listen\":{\"1-1\":{\"b\":\"viel\"}}}").Listen);
        var neuer = ArkadeBestenstand.Lesen("{\"format\":2,\"listen\":{}}");
        Assert.True(neuer.Neuer);
        Assert.Throws<InvalidOperationException>(() => neuer.Schreiben());
        Assert.False(ArkadeBestenstand.Lesen("{}").Neuer);
        using var doc = JsonDocument.Parse(new ArkadeBestenstand().Schreiben());
        Assert.Equal(1, doc.RootElement.GetProperty("format").GetInt32());
    }
}
