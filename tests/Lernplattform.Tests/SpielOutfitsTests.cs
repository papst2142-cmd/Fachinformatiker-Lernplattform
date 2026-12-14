using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.64.0 (Weisungen P12-879/880/912, Kurzplan B2P-42, Chat P12-919 Fragen 1-3 = a): Outfits der 3D-Figur im Kaufhaus mit
/// Farbe je Teil, jeder Kauf eigener Besitz (gleiches Modell in zwei Farben = zwei Eintraege), EIN neues Ereignis
/// outfit_gekauft (nur angehaengt), Anziehen nur am Kleiderschrank aus dem Besitz (profil_gesetzt mit kleidungsfarben), am
/// Schrank keine Farb- und Kleidungswahl mehr. Jeder Test mit Gegenprobe; alte Staende bleiben gleich.
/// </summary>
public class SpielOutfitsTests
{
    private static PyObjekt Inhalt => SpielCharakterTests.InhaltMitNeuen.Value;

    private static Stadt NeueStadt() => new(Inhalt, SpielStadtTests.Daten.Value);

    private static Spielablauf NeuesSpiel(string koerper = "mann", long erspart = 5000)
    {
        var zaehler = 0;
        var spiel = new Spielablauf(Inhalt, new SpielSpeicher(() =>
        {
            zaehler += 7;
            return new DateTime(2026, 12, 14).AddSeconds(zaehler).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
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

    private static PyObjekt Farben(Outfits.Modell m, string oberteil)
    {
        var f = Outfits.VorwahlFarben(m);
        Py.Setzen(f, "oberteil", oberteil);
        return f;
    }

    [Fact]
    public void Modelle_JeKoerper_MitGruppenUndVorwahl()
    {
        Assert.Equal(["anzug", "hemd", "jacke", "alltag", "peasant", "ranger"], Outfits.Modelle("mann").Select(m => m.Id));
        Assert.Equal(["bluse_rock", "hosenanzug", "jacke", "kleid", "alltag", "peasant", "ranger"], Outfits.Modelle("frau").Select(m => m.Id));
        Assert.Null(Outfits.Finden("frau", "anzug"));
        foreach (var k in new[] { "mann", "frau" })
        {
            foreach (var m in Outfits.Modelle(k))
            {
                Assert.True(m.Preis > 0);
                Assert.All(m.Gruppen, g => Assert.True(Aussehen.HaartonGueltig(g.Vorwahl.ToLowerInvariant())));
                Assert.NotNull(Outfits.FarbenGueltig(m, Outfits.VorwahlFarben(m)));
            }
        }
        // jeder Stoff-Schluessel der KW-06-Tabelle hat eine Gruppe (Gegenprobe: unbekannter Schluessel = null)
        foreach (var s in new[] { "grund", "revers", "leiste", "futter", "hose", "rock", "bund", "hemd", "unterhemd", "top", "krawatte", "zipper", "guertel", "schuh", "sohle", "radler" })
        {
            Assert.NotNull(Outfits.Stoff("mann", "anzug", s));
        }
        Assert.Null(Outfits.Stoff("mann", "anzug", "unbekannt"));
        Assert.Equal("Marineblau", Outfits.FarbName("#1f2a45"));
    }

    [Fact]
    public void Kaufen_MitFarbe_ZweiFarbenZweiStuecke_GleicheFarbeNurEinmal()
    {
        var stadt = NeueStadt();
        var spiel = NeuesSpiel();
        InsKaufhaus(stadt, spiel);
        var anzug = Outfits.Finden("mann", "anzug")!;
        // ohne Schrank: abgelehnt, nichts geschrieben
        var zeilen = spiel.Stand.Verlauf.Count;
        Assert.Equal(Charakter.OhneSchrankKaufen, Assert.Throws<SpielFehler>(() => spiel.OutfitKaufen(stadt, Kleidung.Laden, "anzug", Farben(anzug, "#1f2a44"))).Message);
        Assert.Equal(zeilen, spiel.Stand.Verlauf.Count);
        Moebel(spiel, "kleiderschrank_klein");
        var geld = spiel.Stand.Geld;
        spiel.OutfitKaufen(stadt, Kleidung.Laden, "anzug", Farben(anzug, "#1f2a44"));
        Assert.Equal(Outfits.Gekauft, spiel.Stand.Verlauf[^1].Art);
        Assert.Equal(geld - anzug.Preis, spiel.Stand.Geld);
        // zweite Farbe = zweites Stueck, gleiche Farbe = schon gekauft (kein Geld, keine Zeile)
        spiel.OutfitKaufen(stadt, Kleidung.Laden, "anzug", Farben(anzug, "#7a1f2b"));
        zeilen = spiel.Stand.Verlauf.Count;
        Assert.Equal(Outfits.SchonGekauft, Assert.Throws<SpielFehler>(() => spiel.OutfitKaufen(stadt, Kleidung.Laden, "anzug", Farben(anzug, "#1f2a44"))).Message);
        Assert.Equal(zeilen, spiel.Stand.Verlauf.Count);
        Assert.Equal(2, spiel.Stand.Outfits.Count);
        Assert.Equal(geld - (2 * anzug.Preis), spiel.Stand.Geld);
        // Besitz: Startkleidung Alltag (ohne Kauf) und die beiden Anzuege
        Assert.Equal(["alltag", "anzug", "anzug"], Outfits.Besitz(spiel.Stand).Select(s => s.Modell));
        Assert.Equal("Plätze: 2 von 8 belegt (Kleiderschrank klein)", Charakter.Belegt(Charakter.Plaetze(spiel.Stand)));
        // nicht fuer diesen Koerper, Farbe fehlt oder kaputt: abgelehnt
        Assert.Equal(Outfits.NichtFuerDich, Assert.Throws<SpielFehler>(() => spiel.OutfitKaufen(stadt, Kleidung.Laden, "kleid", new PyObjekt())).Message);
        var halb = Farben(anzug, "#123456");
        halb.RemoveAll(kv => kv.Key == "schuhe");
        Assert.Equal(Outfits.FarbeFehlt, Assert.Throws<SpielFehler>(() => spiel.OutfitKaufen(stadt, Kleidung.Laden, "anzug", halb)).Message);
        Assert.Equal(Outfits.FarbeFehlt, Assert.Throws<SpielFehler>(() => spiel.OutfitKaufen(stadt, Kleidung.Laden, "anzug", Farben(anzug, "blau"))).Message);
        // ausserhalb des Kaufhauses: abgelehnt
        var draussen = NeuesSpiel();
        Moebel(draussen, "kleiderschrank_klein");
        Assert.Throws<SpielFehler>(() => draussen.OutfitKaufen(stadt, Kleidung.Laden, "anzug", Farben(anzug, "#1f2a44")));
    }

    [Fact]
    public void Kaufen_ZaehltBeimVollenSchrankMit()
    {
        var stadt = NeueStadt();
        var spiel = NeuesSpiel(erspart: 50000);
        InsKaufhaus(stadt, spiel);
        Moebel(spiel, "kleiderschrank_klein");
        var hemd = Outfits.Finden("mann", "hemd")!;
        for (var i = 0; i < 8; i++)
        {
            spiel.OutfitKaufen(stadt, Kleidung.Laden, "hemd", Farben(hemd, "#10203" + i.ToString(CultureInfo.InvariantCulture)));
        }
        var zeilen = spiel.Stand.Verlauf.Count;
        Assert.Equal(Charakter.Voll, Assert.Throws<SpielFehler>(() => spiel.OutfitKaufen(stadt, Kleidung.Laden, "hemd", Farben(hemd, "#102039"))).Message);
        Assert.Equal(zeilen, spiel.Stand.Verlauf.Count);
    }

    [Fact]
    public void Anziehen_NurBesitz_AmSchrank_KeineFarbwahlAmSchrank()
    {
        var stadt = NeueStadt();
        var spiel = NeuesSpiel(koerper: "frau");
        InsKaufhaus(stadt, spiel);
        var schrank = Moebel(spiel, "kleiderschrank_mittel");
        var kleid = Outfits.Finden("frau", "kleid")!;
        var rot = Farben(kleid, "#c0392b");
        spiel.OutfitKaufen(stadt, Kleidung.Laden, "kleid", rot);
        // ohne aufgestellten Schrank nicht anziehen
        Assert.Equal(Charakter.KeinSchrankAufgestellt, Assert.Throws<SpielFehler>(() => spiel.OutfitAnziehen("kleid", rot)).Message);
        Aufstellen(spiel, schrank);
        // nicht im Besitz (andere Farbe): abgelehnt
        Assert.Equal(Outfits.NichtImBesitz, Assert.Throws<SpielFehler>(() => spiel.OutfitAnziehen("kleid", Farben(kleid, "#000001"))).Message);
        spiel.OutfitAnziehen("kleid", rot);
        Assert.Equal(Ereignisse.Profil, spiel.Stand.Verlauf[^1].Art);
        var aussehen = Aussehen.Normalisieren(spiel.Stand.Profil!["aussehen"]);
        Assert.Equal("kleid", Aussehen.Wert(aussehen, "kleidung"));
        Assert.True(Py.Gleich(rot, aussehen[Outfits.FarbenTeil]));
        // zurueck zur Startkleidung (Besitz ohne Kauf): der Farben-Teil faellt weg
        spiel.OutfitAnziehen("alltag", new PyObjekt());
        aussehen = Aussehen.Normalisieren(spiel.Stand.Profil!["aussehen"]);
        Assert.Equal("alltag", Aussehen.Wert(aussehen, "kleidung"));
        Assert.Null(aussehen[Outfits.FarbenTeil]);
        // am Schrank: Kleidung, Oberteil-Farbe und Kleidungsfarben frei aendern geht nicht mehr (P12-879)
        foreach (var (teil, wert) in new (string, object)[] { ("kleidung", "ranger"), ("oberteil", "pink"), (Outfits.FarbenTeil, rot) })
        {
            var falsch = Aussehen.Normalisieren(spiel.Stand.Profil!["aussehen"]);
            Py.Setzen(falsch, teil, wert);
            var zeilen = spiel.Stand.Verlauf.Count;
            Assert.Equal(Outfits.KeineFarbeAmSchrank, Assert.Throws<SpielFehler>(() => spiel.AmSchrank("Nico", falsch)).Message);
            Assert.Equal(zeilen, spiel.Stand.Verlauf.Count);
            // Gegenprobe: der Weg ohne Schrank-Regel (Profil) nimmt es an
            Assert.NotEmpty(SpielAktionen.Profil(spiel.Stand, "Nico", falsch, null));
        }
        // Name aendern geht weiter
        spiel.AmSchrank("Nika", Aussehen.Normalisieren(spiel.Stand.Profil!["aussehen"]));
        Assert.Equal("Nika", spiel.Stand.Profil!["name"]);
    }

    [Fact]
    public void AltesAussehen_BleibtGleich_NeueTeileNurMitGueltigenWerten()
    {
        // ein Aussehen wie bis A 1.63.0 bleibt byte-gleich (keine neuen Schluessel)
        var alt = new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "extra", "keins" }, { "kreis", "pink" }, { "koerper", "mann" }, { "kleidung", "ranger" } };
        Assert.Equal(PyAusgabe.Wert(alt), PyAusgabe.Wert(Aussehen.Normalisieren(alt)));
        // Outfit und Farben werden gehalten, kaputte Farben fallen weg
        var neu = (PyObjekt)Py.Kopie(alt)!;
        Py.Setzen(neu, "kleidung", "anzug");
        neu.Add(Outfits.FarbenTeil, new PyObjekt { { "oberteil", "#1f2a44" } });
        var n = Aussehen.Normalisieren(neu);
        Assert.Equal("anzug", n["kleidung"]);
        Assert.NotNull(n[Outfits.FarbenTeil]);
        Py.Setzen(neu, Outfits.FarbenTeil, new PyObjekt { { "oberteil", "blau" } });
        Assert.Null(Aussehen.Normalisieren(neu)[Outfits.FarbenTeil]);
        Py.Setzen(neu, "kleidung", "gibtsnicht");
        Assert.Null(Aussehen.Normalisieren(neu)["kleidung"]);
    }

    [Fact]
    public void Ereignis_ZweimalGleich_ZaehltEinmal_UndAlteArtenUnberuehrt()
    {
        var spiel = NeuesSpiel();
        var geld = spiel.Stand.Geld;
        var daten = new PyObjekt { { "modell", "anzug" }, { "farben", Outfits.VorwahlFarben(Outfits.Finden("mann", "anzug")!) }, { "geld", -180L }, { "tag", 1L }, { "laden", Kleidung.Laden } };
        spiel.Log(Outfits.Gekauft, daten);
        spiel.Log(Outfits.Gekauft, (PyObjekt)Py.Kopie(daten)!);
        Assert.Single(spiel.Stand.Outfits);
        Assert.Equal(geld - 180, spiel.Stand.Geld);
        Assert.Empty(spiel.Stand.Kleider);
    }
}
