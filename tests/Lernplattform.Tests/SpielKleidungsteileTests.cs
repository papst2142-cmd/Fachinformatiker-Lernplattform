// A 1.65.0 (Weisung P12-958 Punkte 1, 2 und 5, Plan B2P-51): Kleidung frei mischen am Kleiderschrank, Einzelteile im Kaufhaus,
// Spielstaende von A 1.64.0 bleiben gleich (Kaeufe, Outfits, Farben).
using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Tests;

public sealed class SpielKleidungsteileTests
{
    private static PyObjekt Inhalt => SpielCharakterTests.InhaltMitNeuen.Value;

    private static Stadt NeueStadt() => new(Inhalt, SpielStadtTests.Daten.Value);

    private static Spielablauf NeuesSpiel(string koerper = "mann", long erspart = 5000)
    {
        var zaehler = 0;
        var spiel = new Spielablauf(Inhalt, new SpielSpeicher(() =>
        {
            zaehler += 7;
            return new DateTime(2026, 12, 16).AddSeconds(zaehler).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }));
        spiel.Profil("Nico", new PyObjekt
        {
            { "haut", "mittel" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "gruen" }, { "extra", "keins" }, { "kreis", "cyan" },
            { "koerper", koerper },
        });
        spiel.Log(Ereignisse.Erledigt, new PyObjekt { { "aufgabe", "probe-erspartes" }, { "tag", 1L }, { "richtig", false }, { "geld", erspart } });
        return spiel;
    }

    private static void InsKaufhaus(Stadt stadt, Spielablauf spiel)
    {
        Assert.Equal(StadtGrund.Ok, stadt.Gehen(spiel, Kleidung.Laden).Grund);
        if (stadt.Betreten(spiel.Stand) == StadtGrund.Geschlossen)
        {
            Assert.Equal(StadtGrund.Ok, stadt.Warten(spiel).Grund);
        }
        Assert.Equal(StadtGrund.Ok, stadt.Betreten(spiel.Stand));
    }

    private static string Moebel(Spielablauf spiel, string moebel)
    {
        var stueck = "m" + Guid.NewGuid().ToString("N")[..10];
        spiel.Ausfuehren(SpielAktionen.MoebelKaufen(spiel.Stand, moebel, stueck));
        return stueck;
    }

    private static void Aufstellen(Spielablauf spiel, string stueck)
    {
        for (var y = 1.0; y < 12; y += 0.5)
        {
            for (var x = 1.0; x < 16; x += 0.5)
            {
                try
                {
                    spiel.Ausfuehren(SpielAktionen.AufstellenBei(spiel.Stand, stueck, x, y, 0L));
                    return;
                }
                catch (SpielFehler)
                {
                    // naechste Stelle
                }
            }
        }
        Assert.Fail("kein Platz fuer " + stueck);
    }

    private static PyObjekt Aussehen(Spielablauf spiel) => Lernplattform.Core.Spiel.Aussehen.Normalisieren(spiel.Stand.Profil!["aussehen"]);

    [Fact]
    public void Preise_SummeGleichOutfit_BauerUndWaldlaeuferNurGanz()
    {
        foreach (var k in new[] { "mann", "frau" })
        {
            foreach (var m in Outfits.Modelle(k))
            {
                if (!Kleidungsteile.Mischbar(m.Id))
                {
                    Assert.Equal([Kleidungsteile.Oberteil], Kleidungsteile.StellenVon(m.Id));
                    Assert.Equal(m.Preis, Kleidungsteile.Preis(k, m.Id, Kleidungsteile.Oberteil));
                    continue;
                }
                var summe = Kleidungsteile.StellenVon(m.Id).Sum(s => Kleidungsteile.Preis(k, m.Id, s));
                Assert.Equal(m.Preis, summe);
                Assert.All(Kleidungsteile.StellenVon(m.Id), s => Assert.True(Kleidungsteile.Preis(k, m.Id, s) > 0, $"{k} {m.Id} {s}"));
                // Farbgruppen der Stuecke zusammen = Gruppen des Outfits (keine Farbe geht verloren)
                var gruppen = Kleidungsteile.StellenVon(m.Id).SelectMany(s => Kleidungsteile.Gruppen(k, m.Id, s)).ToHashSet();
                Assert.True(m.Gruppen.All(g => gruppen.Contains(g.Gruppe)), $"{k} {m.Id}: {string.Join(",", gruppen)}");
                Assert.All(Kleidungsteile.StellenVon(m.Id), s => Assert.False(string.IsNullOrEmpty(Kleidungsteile.Name(k, m.Id, s))));
            }
        }
        Assert.Equal(["mann", "frau"], new[] { "mann", "frau" }.Where(k => Outfits.Modelle(k).Count(m => Kleidungsteile.Mischbar(m.Id)) >= 4));
    }

    [Fact]
    public void Teil_Kaufen_KostetAnteil_KommtInDenSchrank_ZaehltAlsPlatz()
    {
        var stadt = NeueStadt();
        var spiel = NeuesSpiel();
        InsKaufhaus(stadt, spiel);
        var hose = new PyObjekt { { "hose", "#1f2a44" } };
        // ohne Schrank: abgelehnt, nichts geschrieben
        var zeilen = spiel.Stand.Verlauf.Count;
        Assert.Equal(Charakter.OhneSchrankKaufen, Assert.Throws<SpielFehler>(() => spiel.TeilKaufenKleidung(stadt, Kleidung.Laden, "anzug", Kleidungsteile.Unterteil, hose)).Message);
        Assert.Equal(zeilen, spiel.Stand.Verlauf.Count);
        Moebel(spiel, "kleiderschrank_klein");
        var geld = spiel.Stand.Geld;
        var belegt = Charakter.Plaetze(spiel.Stand).Belegt;
        spiel.TeilKaufenKleidung(stadt, Kleidung.Laden, "anzug", Kleidungsteile.Unterteil, hose);
        Assert.Equal(Kleidungsteile.Gekauft, spiel.Stand.Verlauf[^1].Art);
        Assert.Equal(geld - Kleidungsteile.Preis("mann", "anzug", Kleidungsteile.Unterteil), spiel.Stand.Geld);
        Assert.Equal(belegt + 1, Charakter.Plaetze(spiel.Stand).Belegt);
        Assert.Contains(Kleidungsteile.Besitz(spiel.Stand), t => t.Gleich(new Kleidungsteile.Teil("anzug", Kleidungsteile.Unterteil, hose)));
        // gleiches Stueck in gleicher Farbe: schon gekauft (kein Geld, keine Zeile)
        zeilen = spiel.Stand.Verlauf.Count;
        Assert.Equal(Kleidungsteile.SchonGekauft, Assert.Throws<SpielFehler>(() => spiel.TeilKaufenKleidung(stadt, Kleidung.Laden, "anzug", Kleidungsteile.Unterteil, hose)).Message);
        // Bauer nur ganz, Kleid hat kein eigenes Unterteil, Rock nicht fuer den Mann, Farbe fehlt
        Assert.Equal(Outfits.NichtFuerDich, Assert.Throws<SpielFehler>(() => spiel.TeilKaufenKleidung(stadt, Kleidung.Laden, "peasant", Kleidungsteile.Oberteil, new PyObjekt())).Message);
        Assert.Equal(Outfits.NichtFuerDich, Assert.Throws<SpielFehler>(() => spiel.TeilKaufenKleidung(stadt, Kleidung.Laden, "bluse_rock", Kleidungsteile.Unterteil, new PyObjekt())).Message);
        Assert.Equal(Outfits.FarbeFehlt, Assert.Throws<SpielFehler>(() => spiel.TeilKaufenKleidung(stadt, Kleidung.Laden, "hemd", Kleidungsteile.Oberteil, new PyObjekt())).Message);
        Assert.Equal(zeilen, spiel.Stand.Verlauf.Count);
        // Stuecke ohne eigene Farbe (Alltag-Schuhe) gibt es ohne Farbwahl; die Startkleidung hat die Figur schon
        Assert.Equal(Kleidungsteile.SchonGekauft, Assert.Throws<SpielFehler>(() => spiel.TeilKaufenKleidung(stadt, Kleidung.Laden, "alltag", Kleidungsteile.Schuhe, new PyObjekt())).Message);
        // nach dem Neuladen (Spielstand aus dem Verlauf) bleibt alles gleich
        var neu = new Spielstand(spiel.Stand.Verlauf, Inhalt);
        Assert.Equal(spiel.Stand.Geld, neu.Geld);
        Assert.Equal(Kleidungsteile.Besitz(spiel.Stand).Count, Kleidungsteile.Besitz(neu).Count);
    }

    [Fact]
    public void Mischen_AmSchrank_AussehenMitTeilen_TraegtJeStelle()
    {
        var stadt = NeueStadt();
        var spiel = NeuesSpiel(erspart: 50000);
        InsKaufhaus(stadt, spiel);
        var schrank = Moebel(spiel, "kleiderschrank_klein");
        var anzug = Outfits.Finden("mann", "anzug")!;
        var farben = Outfits.VorwahlFarben(anzug);
        Py.Setzen(farben, "oberteil", "#7a1f2b");
        Py.Setzen(farben, "hose", "#7a1f2b");
        spiel.OutfitKaufen(stadt, Kleidung.Laden, "anzug", farben);
        var besitz = Kleidungsteile.Besitz(spiel.Stand);
        var pulli = besitz.Single(t => t.Modell == "alltag" && t.Stelle == Kleidungsteile.Oberteil);
        var anzughose = besitz.Single(t => t.Modell == "anzug" && t.Stelle == Kleidungsteile.Unterteil);
        var turnschuhe = besitz.Single(t => t.Modell == "alltag" && t.Stelle == Kleidungsteile.Schuhe);
        Assert.Equal("#7a1f2b", anzughose.Farben["hose"]);
        var wahl = Kleidungsteile.Wahl("mann", pulli, anzughose, turnschuhe);
        // Schrank im Karton: nicht anziehen
        Assert.Equal(Charakter.KeinSchrankAufgestellt, Assert.Throws<SpielFehler>(() => spiel.KleidungMischen(wahl)).Message);
        Aufstellen(spiel, schrank);
        spiel.KleidungMischen(wahl);
        var a = Aussehen(spiel);
        Assert.Equal("alltag", Lernplattform.Core.Spiel.Aussehen.Wert(a, "kleidung"));
        var teile = Assert.IsType<PyObjekt>(a[Kleidungsteile.TeileTeil]);
        Assert.Equal(["unterteil"], teile.Select(kv => kv.Key));
        Assert.Equal("anzug", ((PyObjekt)teile["unterteil"]!)["modell"]);
        var traegt = Kleidungsteile.Traegt("mann", a);
        Assert.Equal("alltag+anzug+alltag", Kleidungsteile.Kennung(traegt));
        Assert.True(traegt[Kleidungsteile.Unterteil].Gleich(anzughose));
        // wieder das ganze Alltag-Outfit: keine Teile mehr im Aussehen
        spiel.KleidungMischen(Kleidungsteile.Wahl("mann", pulli, besitz.Single(t => t.Modell == "alltag" && t.Stelle == Kleidungsteile.Unterteil), turnschuhe));
        Assert.Null(Aussehen(spiel)[Kleidungsteile.TeileTeil]);
        Assert.Equal("alltag", Kleidungsteile.Kennung(Kleidungsteile.Traegt("mann", Aussehen(spiel))));
        // nicht im Besitz: abgelehnt
        var fremd = new Kleidungsteile.Teil("hemd", Kleidungsteile.Oberteil, new PyObjekt { { "oberteil", "#ffffff" }, { "unterhemd", "#ffffff" } });
        Assert.Equal(Kleidungsteile.NichtImBesitz, Assert.Throws<SpielFehler>(() => spiel.KleidungMischen(Kleidungsteile.Wahl("mann", fremd, anzughose, turnschuhe))).Message);
        // Getragenes bleibt nach dem Neuladen gleich
        Assert.True(Py.Gleich(Aussehen(spiel), Lernplattform.Core.Spiel.Aussehen.Normalisieren(new Spielstand(spiel.Stand.Verlauf, Inhalt).Profil!["aussehen"])));
    }

    [Fact]
    public void Kleid_DecktUnterteil_FrauMischtJackeUndRock()
    {
        var stadt = NeueStadt();
        var spiel = NeuesSpiel("frau", 50000);
        InsKaufhaus(stadt, spiel);
        Aufstellen(spiel, Moebel(spiel, "kleiderschrank_klein"));
        spiel.OutfitKaufen(stadt, Kleidung.Laden, "kleid", Outfits.VorwahlFarben(Outfits.Finden("frau", "kleid")!));
        spiel.TeilKaufenKleidung(stadt, Kleidung.Laden, "bluse_rock", Kleidungsteile.Unterteil, new PyObjekt { { "hose", "#203040" } });
        var besitz = Kleidungsteile.Besitz(spiel.Stand);
        Assert.DoesNotContain(besitz, t => t.Modell == "kleid" && t.Stelle == Kleidungsteile.Unterteil);
        var kleid = besitz.Single(t => t.Modell == "kleid" && t.Stelle == Kleidungsteile.Oberteil);
        var rock = besitz.Single(t => t.Modell == "bluse_rock");
        var schuhe = besitz.Single(t => t.Modell == "alltag" && t.Stelle == Kleidungsteile.Schuhe);
        // Kleid an der Stelle Oberteil: das Unterteil faellt weg
        var wahl = Kleidungsteile.Wahl("frau", kleid, rock, schuhe);
        Assert.False(wahl.ContainsKey(Kleidungsteile.Unterteil));
        spiel.KleidungMischen(wahl);
        Assert.Equal("kleid+kleid+alltag", Kleidungsteile.Kennung(Kleidungsteile.Traegt("frau", Aussehen(spiel))));
        // Pullover mit dem Rock: gesperrt (Mischungs-Pruefung rot), mit Grund
        var pullover = besitz.Single(t => t.Modell == "alltag" && t.Stelle == Kleidungsteile.Oberteil);
        Assert.NotNull(Kleidungsteile.Gesperrt("frau", "alltag+bluse_rock+alltag"));
        Assert.Equal(PyFormat.Prozent(Kleidungsteile.SperrHinweis, Kleidungsteile.Gesperrt("frau", "alltag+bluse_rock+alltag")!),
            Assert.Throws<SpielFehler>(() => spiel.KleidungMischen(Kleidungsteile.Wahl("frau", pullover, rock, schuhe))).Message);
        Assert.Equal("kleid+kleid+alltag", Kleidungsteile.Kennung(Kleidungsteile.Traegt("frau", Aussehen(spiel))));
        // A 1.65.0 (Weisung P12-965 S8): "Speichern" am Schrank (Name, Accessoire) speichert nie eine gesperrte Mischung. Die Figur traegt
        // Pullover + Jeans; ein Aussehen, das nur in den Stuecken (kleidung_teile) auf Pullover + Rock wechselt, wird abgelehnt
        var jeans = besitz.Single(t => t.Modell == "alltag" && t.Stelle == Kleidungsteile.Unterteil);
        spiel.KleidungMischen(Kleidungsteile.Wahl("frau", pullover, jeans, schuhe));
        var vorher = Aussehen(spiel);
        var gesperrt = Kleidungsteile.MitWahl(vorher, "frau", Kleidungsteile.Wahl("frau", pullover, rock, schuhe));
        // Alltag ist die Vorgabe: steht "kleidung" im getragenen Aussehen nicht, fehlt es auch hier (sonst schlaegt schon "kleidung" an)
        if (vorher["kleidung"] is null) { gesperrt.RemoveAll(kv => kv.Key == "kleidung"); }
        Assert.True(Py.Gleich(vorher["kleidung"], gesperrt["kleidung"]));
        Assert.Equal("alltag+bluse_rock+alltag", Kleidungsteile.Kennung(Kleidungsteile.Traegt("frau", gesperrt)));
        var name = Py.Str(spiel.Stand.Profil!["name"]);
        Assert.Equal(Outfits.KeineFarbeAmSchrank, Assert.Throws<SpielFehler>(() => spiel.AmSchrank(name, gesperrt)).Message);
        Assert.True(Py.Gleich(vorher, Aussehen(spiel)));
        // Speichern mit dem getragenen Aussehen bleibt moeglich und aendert die Kleidung nicht
        spiel.AmSchrank(name, vorher);
        Assert.Equal("alltag", Kleidungsteile.Kennung(Kleidungsteile.Traegt("frau", Aussehen(spiel))));
        // Jacke mit dem Rock: erlaubt
        spiel.TeilKaufenKleidung(stadt, Kleidung.Laden, "jacke", Kleidungsteile.Oberteil,
            Kleidungsteile.FarbenAus("frau", "jacke", Kleidungsteile.Oberteil, Outfits.VorwahlFarben(Outfits.Finden("frau", "jacke")!)));
        var jacke = Kleidungsteile.Besitz(spiel.Stand).Single(t => t.Modell == "jacke" && t.Stelle == Kleidungsteile.Oberteil);
        Assert.Null(Kleidungsteile.Gesperrt("frau", "jacke+bluse_rock+alltag"));
        spiel.KleidungMischen(Kleidungsteile.Wahl("frau", jacke, rock, schuhe));
        Assert.Equal("jacke+bluse_rock+alltag", Kleidungsteile.Kennung(Kleidungsteile.Traegt("frau", Aussehen(spiel))));
    }

    [Fact]
    public void Normalisieren_BehaeltGueltigeTeile_VerwirftKaputte()
    {
        var a = Lernplattform.Core.Spiel.Aussehen.Voreinstellung();
        Py.Setzen(a, "kleidung", "alltag");
        a.Add(Kleidungsteile.TeileTeil, new PyObjekt { { "unterteil", new PyObjekt { { "modell", "anzug" }, { "farben", new PyObjekt { { "oberteil", "#112233" } } } } } });
        Assert.NotNull(Lernplattform.Core.Spiel.Aussehen.Normalisieren(a)[Kleidungsteile.TeileTeil]);
        foreach (var kaputt in new object[]
        {
            "anzug",
            new PyObjekt { { "hut", new PyObjekt { { "modell", "anzug" }, { "farben", new PyObjekt() } } } },
            new PyObjekt { { "unterteil", new PyObjekt { { "modell", "gibtsnicht" }, { "farben", new PyObjekt() } } } },
            new PyObjekt { { "unterteil", new PyObjekt { { "modell", "anzug" }, { "farben", new PyObjekt { { "oberteil", "blau" } } } } } },
        })
        {
            var b = Lernplattform.Core.Spiel.Aussehen.Voreinstellung();
            b.Add(Kleidungsteile.TeileTeil, kaputt);
            Assert.Null(Lernplattform.Core.Spiel.Aussehen.Normalisieren(b)[Kleidungsteile.TeileTeil]);
        }
    }

    [Fact]
    public void SpielstandA164_KaeufeOutfitsFarbenBleibenGleich()
    {
        // Spielstand wie A 1.64.0 ihn schreibt (nur Ereignisse bis A 1.64.0): zwei Outfits gekauft, eins in eigener Farbe getragen
        var stadt = NeueStadt();
        var spiel = NeuesSpiel(erspart: 50000);
        InsKaufhaus(stadt, spiel);
        Aufstellen(spiel, Moebel(spiel, "kleiderschrank_klein"));
        var hemd = Outfits.Finden("mann", "hemd")!;
        var f = Outfits.VorwahlFarben(hemd);
        Py.Setzen(f, "oberteil", "#335577");
        spiel.OutfitKaufen(stadt, Kleidung.Laden, "hemd", f);
        spiel.OutfitKaufen(stadt, Kleidung.Laden, "anzug", Outfits.VorwahlFarben(Outfits.Finden("mann", "anzug")!));
        var st = Outfits.Besitz(spiel.Stand).Single(s => s.Modell == "hemd");
        spiel.OutfitAnziehen(st.Modell, st.Farben);
        Assert.DoesNotContain(spiel.Stand.Verlauf, z => z.Art == Kleidungsteile.Gekauft);
        var vorher = (spiel.Stand.Geld, Outfits.Besitz(spiel.Stand).Select(s => s.Modell + string.Join(",", s.Farben.Select(kv => kv.Key + "=" + kv.Value))).ToList(), Aussehen(spiel));
        // neu geladen mit A 1.65.0: gleiches Geld, gleiche Outfits mit gleichen Farben, gleiches Aussehen (ohne Teile)
        var neu = new Spielstand(spiel.Stand.Verlauf, Inhalt);
        Assert.Equal(vorher.Geld, neu.Geld);
        Assert.Equal(vorher.Item2, Outfits.Besitz(neu).Select(s => s.Modell + string.Join(",", s.Farben.Select(kv => kv.Key + "=" + kv.Value))).ToList());
        var a = Lernplattform.Core.Spiel.Aussehen.Normalisieren(neu.Profil!["aussehen"]);
        Assert.True(Py.Gleich(vorher.Item3, a));
        Assert.Null(a[Kleidungsteile.TeileTeil]);
        Assert.Empty(neu.Kleidungsteile);
        // was die Figur traegt, ist das ganze Hemd-Outfit in seiner Farbe; im Schrank stehen seine Stuecke einzeln
        Assert.Equal("hemd", Kleidungsteile.Kennung(Kleidungsteile.Traegt("mann", a)));
        Assert.Equal("#335577", Kleidungsteile.Traegt("mann", a)[Kleidungsteile.Oberteil].Farben["oberteil"]);
        Assert.Equal(3, Kleidungsteile.Besitz(neu).Count(t => t.Modell == "hemd"));
    }
}
