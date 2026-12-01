using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.38.0 (Sammelliste 494, Nico 3a/4a, Weisungen P12-528/534/535): Fest-Deko aus dem Moebelhaus. Abnahmesaetze:
/// (3a) die Fest-Deko steht nur waehrend ihres Festes im Sortiment des Moebelhauses und des Online-Shops, sonst nicht;
/// (4a) gekauft und aufgestellt bleibt sie in der Wohnung stehen, auch nach dem Fest, bis man sie einpackt; sie wird mit
/// ihrem Modell gezeichnet; Verkauf zum halben Preis wie jedes Moebel; (P12-534) genau Nicos Sortiment je Fest, dazu die
/// Laterne des Fests (P12-535), Preise stimmig (grosse Teile teurer, Baum am teuersten); Stuecke aus mehreren Modellen
/// (Geschenke, Zug, Osternest, Osterzaun, Kuerbisse, Grabsteine) liegen ganz in ihrem Rechteck. Jeder Test hat eine Gegenprobe.
/// </summary>
public class SpielFestDekoMoebelTests
{
    private static PyObjekt Inhalt => SpielCharakterTests.InhaltMitNeuen.Value;

    private static PyObjekt Daten => SpielGeschaefteTests.Daten.Value;

    private static Geschaefte Laeden(string? fest) => new(Inhalt, Daten) { Festzeit = fest };

    private static readonly string[] Weihnachten =
        ["fest_weihnachtsbaum", "fest_schneemann", "fest_lebkuchenhaus", "fest_geschenke", "fest_spielzeugzug", "fest_laterne_weihnachten"];

    private static readonly string[] Silvester = ["fest_raketenreihe", "fest_raketen_batterie", "fest_wunderkerzen", "fest_laterne_silvester"];

    private static readonly string[] Ostern =
        ["fest_osterhase", "fest_kueken", "fest_osternest", "fest_osterei", "fest_osterzaun", "fest_laterne_ostern"];

    private static readonly string[] Halloween =
        ["fest_gruselbaum", "fest_kuerbis", "fest_grabsteine", "fest_bank_halloween", "fest_geist", "fest_hexenkessel", "fest_vogelscheuche", "fest_laterne_halloween"];

    private static List<PyObjekt> AlleFestDeko() =>
        [.. ((List<object?>)SpielDaten.Objekt(Daten[Geschaefte.NeueMoebelAbschnitt])["moebel"]!).Select(SpielDaten.Objekt)
            .Where(m => Py.Gleich(m["typ"], Geschaefte.FestDekoTyp))];

    private static List<string> Modelle(PyObjekt m) =>
        Py.Hat(m, "teile") ? [.. SpielDaten.Liste(m["teile"]).Select(t => Py.Str(SpielDaten.Objekt(t)["modell"]))] : [Py.Str(m["modell"])];

    private static List<string> FestDeko(Geschaefte g) =>
        [.. g.Waren("moebelhaus").Where(w => w.Typ == Geschaefte.FestDekoTyp).Select(w => w.Id)];

    private static Spielablauf NeuesSpiel()
    {
        var zaehler = 0;
        var spiel = new Spielablauf(Inhalt, new SpielSpeicher(() =>
        {
            zaehler += 7;
            return new DateTime(2026, 12, 1).AddSeconds(zaehler).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }));
        spiel.Profil("Nico", new PyObjekt
        {
            { "haut", "mittel" }, { "frisur", "locken" }, { "haarfarbe", "braun" }, { "oberteil", "gruen" }, { "extra", "brille" }, { "kreis", "cyan" },
        });
        spiel.Log(Ereignisse.Erledigt, new PyObjekt { { "aufgabe", "probe-erspartes" }, { "tag", 1L }, { "richtig", false }, { "geld", 5000L } });
        return spiel;
    }

    private static void InsMoebelhaus(Stadt stadt, Spielablauf spiel)
    {
        Assert.Equal(StadtGrund.Ok, stadt.Gehen(spiel, "moebelhaus").Grund);
        if (stadt.Betreten(spiel.Stand) == StadtGrund.Geschlossen)
        {
            Assert.Equal(StadtGrund.Ok, stadt.Warten(spiel).Grund);
        }
        Assert.Equal(StadtGrund.Ok, stadt.Betreten(spiel.Stand));
    }

    [Fact]
    public void NurWaehrendDesFestes_ImMoebelhausUndOnlineShop_Gegenprobe()
    {
        Assert.Empty(Laeden(null).Pruefen(SpielInnenraumTests.Innenraeume.Value));
        Assert.Equal(Weihnachten, FestDeko(Laeden(Festzeit.Weihnachten)));
        Assert.Equal(Silvester, FestDeko(Laeden(Festzeit.Silvester)));
        Assert.Equal(Ostern, FestDeko(Laeden(Festzeit.Ostern)));
        Assert.Equal(Halloween, FestDeko(Laeden(Festzeit.Halloween)));
        // ausserhalb der Festzeit keine Fest-Deko, die anderen Moebel bleiben gleich (auch im Online-Shop)
        Assert.Empty(FestDeko(Laeden(null)));
        Assert.DoesNotContain(Spielwelt.Sortiment(Laeden(null)), s => s.Ware.Typ == Geschaefte.FestDekoTyp);
        Assert.Equal(Weihnachten, Spielwelt.Sortiment(Laeden(Festzeit.Weihnachten)).Where(s => s.Ware.Typ == Geschaefte.FestDekoTyp).Select(s => s.Ware.Id));
        var andere = Laeden(null).Waren("moebelhaus").Select(w => w.Id).ToList();
        Assert.Equal(andere, Laeden(Festzeit.Weihnachten).Waren("moebelhaus").Where(w => w.Typ != Geschaefte.FestDekoTyp).Select(w => w.Id));
        // Gegenprobe: ohne die Regel (Fest egal) stuenden alle 24 immer im Sortiment
        var alle = AlleFestDeko();
        Assert.Equal(24, alle.Count);
        Assert.All(alle, m => Assert.All(Modelle(m), n => Assert.NotNull(SpielGrafikTests.Bibliothek.Value.Modell(n))));
        // nicht im Sortiment (P12-534): Totenkopf-Kerze (H4), Kuerbisturm (H14), Glocke (W6), alte Laterne
        Assert.DoesNotContain(alle, m => Modelle(m).Any(n => n is "hw-skull_candle" or "xm-lantern_decorated" or "fest-neujahrsglocke"));
        // Laterne je Fest (P12-535): Weihnachten L2, Silvester L4, Ostern L1, Halloween L3
        Assert.Equal(["weihnachten:fest-laterne_L2", "silvester:fest-laterne_L4", "ostern:fest-laterne_L1", "halloween:fest-laterne_L3"],
            alle.Where(m => Modelle(m).Any(n => n.StartsWith("fest-laterne_", StringComparison.Ordinal))).Select(m => Py.Str(m["fest"]) + ":" + Py.Str(m["modell"])));
    }

    [Fact]
    public void Kauf_NurZurFestzeit_DannBleibtSieStehen_BisZumEinpacken()
    {
        var spiel = NeuesSpiel();
        var stadt = new Stadt(Inhalt, SpielStadtTests.Daten.Value);
        InsMoebelhaus(stadt, spiel);
        // Gegenprobe: ausserhalb des Festes gibt es den Baum nicht
        var aus = Assert.Throws<SpielFehler>(() => Laeden(null).MoebelKaufen(stadt, spiel.Stand, "moebelhaus", "fest_weihnachtsbaum", "mbaum00001"));
        Assert.Equal(Geschaefte.GibtEsNicht, aus.Message);
        Assert.Throws<SpielFehler>(() => Laeden(Festzeit.Ostern).MoebelKaufen(stadt, spiel.Stand, "moebelhaus", "fest_weihnachtsbaum", "mbaum00001"));
        var geld = spiel.Stand.Geld;
        spiel.Ausfuehren(Laeden(Festzeit.Weihnachten).MoebelKaufen(stadt, spiel.Stand, "moebelhaus", "fest_weihnachtsbaum", "mbaum00001"));
        Assert.Equal(geld - 120, spiel.Stand.Geld);
        // aufstellen und zeichnen: das Modell des Baums steht in der Wohnung, auch ohne Fest (Nico 4a)
        var gestellt = false;
        for (var y = 1.0; y < 12 && !gestellt; y += 0.5)
        {
            for (var x = 1.0; x < 16 && !gestellt; x += 0.5)
            {
                try
                {
                    spiel.Ausfuehren(SpielAktionen.AufstellenBei(spiel.Stand, "mbaum00001", x, y, 0L));
                    gestellt = true;
                }
                catch (SpielFehler)
                {
                    // naechste Stelle
                }
            }
        }
        Assert.True(gestellt);
        foreach (var fest in new[] { Festzeit.Weihnachten, null, Festzeit.Ostern })
        {
            var innen = Innenraum.Bauen("zuhause", spiel.Stand, SpielInnenraumTests.Innenraeume.Value, SpielGrafikTests.Bibliothek.Value, Daten, fest)!;
            Assert.Single(innen.Stuecke, s => s.Name == "xm-christmas_tree_decorated" && s.Lage.Translation.Y < 0.01f && FestHoehe(s) is > 1.7f and < 1.9f);
        }
        // einpacken: weg aus der Wohnung (Gegenprobe zum Stehenbleiben)
        spiel.Ausfuehren(SpielAktionen.Einpacken(spiel.Stand, "mbaum00001"));
        var leer = Innenraum.Bauen("zuhause", spiel.Stand, SpielInnenraumTests.Innenraeume.Value, SpielGrafikTests.Bibliothek.Value, Daten, null)!;
        Assert.DoesNotContain(leer.Stuecke, s => s.Name == "xm-christmas_tree_decorated");
        // Verkauf zum halben Preis wie jedes Moebel, auch nach dem Fest
        var vorVerkauf = spiel.Stand.Geld;
        spiel.Ausfuehren(SpielAktionen.MoebelVerkaufen(spiel.Stand, "mbaum00001"));
        Assert.Equal(vorVerkauf + 60, spiel.Stand.Geld);
    }

    /// <summary>Hoehe eines gezeichneten Modells in Metern (Innenraum.Meter Rastereinheiten je Meter).</summary>
    private static float FestHoehe(ModellStueck s)
    {
        var m = SpielGrafikTests.Bibliothek.Value.Modell(s.Name)!;
        var oben = Vector3Transform(new System.Numerics.Vector3(0, m.Max.Y, 0), s.Lage).Y;
        var unten = Vector3Transform(new System.Numerics.Vector3(0, m.Min.Y, 0), s.Lage).Y;
        return (oben - unten) / Innenraum.Meter;
    }

    private static System.Numerics.Vector3 Vector3Transform(System.Numerics.Vector3 v, System.Numerics.Matrix4x4 m) => System.Numerics.Vector3.Transform(v, m);

    [Fact]
    public void Ladepruefung_FestDekoBrauchtFestModellHoehe_UndNurSie()
    {
        PyObjekt Kaputt(Action<List<object?>> aendern)
        {
            var kopie = (PyObjekt)Py.Lesen(PythonJson.Text(Daten))!;
            aendern((List<object?>)SpielDaten.Objekt(kopie[Geschaefte.NeueMoebelAbschnitt])["moebel"]!);
            return kopie;
        }
        List<string> Fehler(PyObjekt daten) => new Geschaefte(Inhalt, daten).Pruefen(SpielInnenraumTests.Innenraeume.Value);
        PyObjekt Baum(List<object?> m) => m.Select(SpielDaten.Objekt).First(x => Py.Gleich(x["id"], "fest_weihnachtsbaum"));
        Assert.Empty(Fehler(Daten));
        Assert.Contains("moebel_neu fest_weihnachtsbaum: Fest fehlt oder unbekannt", Fehler(Kaputt(m => Py.Setzen(Baum(m), "fest", "fasching"))));
        Assert.Contains("moebel_neu fest_weihnachtsbaum: Modell fehlt", Fehler(Kaputt(m => Baum(m).RemoveAll(p => p.Key == "modell"))));
        Assert.Contains("moebel_neu fest_weihnachtsbaum: Hoehe fehlt oder ungueltig", Fehler(Kaputt(m => Py.Setzen(Baum(m), "hoehe", 0L))));
        Assert.Contains("moebel_neu kleiderschrank_klein: Fest, Modell und Hoehe nur bei Fest-Deko",
            Fehler(Kaputt(m => Py.Setzen(SpielDaten.Objekt(m[0]), "fest", Festzeit.Ostern))));
        Assert.Contains("moebel_neu fest_weihnachtsbaum: unbekannter Typ fest",
            Fehler(Kaputt(m => Py.Setzen(Baum(m), "typ", "fest"))));
    }

    [Fact]
    public void Preise_Stimmig_BaumAmTeuersten_GrosseTeurerAlsKleine()
    {
        var preis = AlleFestDeko().ToDictionary(m => Py.Str(m["id"]), m => Py.Int(m["preis"]));
        // Weihnachtsbaum am teuersten, Zug und Gruselbaum im oberen Bereich, Lebkuchenhaus nicht billiger als Geschenke
        Assert.All(preis.Where(p => p.Key != "fest_weihnachtsbaum"), p => Assert.True(p.Value < preis["fest_weihnachtsbaum"], p.Key));
        var oben = preis.Values.Order().ElementAt(preis.Count * 3 / 4);
        Assert.True(preis["fest_spielzeugzug"] >= oben && preis["fest_gruselbaum"] >= oben);
        Assert.True(preis["fest_lebkuchenhaus"] >= preis["fest_geschenke"]);
        // im Rahmen der heutigen Moebel (Pflanze 35, Bild 60, Stehlampe 70): kleine Teile unter der Pflanze, nichts ueber 120
        Assert.All(preis.Values, p => Assert.InRange(p, 10, 120));
        Assert.True(preis["fest_wunderkerzen"] < 35 && preis["fest_kueken"] < 35);
        // gross teurer als klein: je Fest das hoechste Stueck kostet mehr als das niedrigste
        foreach (var fest in Lernplattform.Core.Spiel.Festzeit.Alle)
        {
            var stuecke = AlleFestDeko().Where(m => Py.Gleich(m["fest"], fest)).Select(m => (Preis: Py.Int(m["preis"]), Hoehe: Hoehe(m))).ToList();
            Assert.True(stuecke.MaxBy(s => s.Hoehe).Preis > stuecke.MinBy(s => s.Hoehe).Preis, fest);
        }
    }

    private static double Hoehe(PyObjekt m) => Py.Hat(m, "teile") ? SpielDaten.Liste(m["teile"]).Max(t => Py.F(SpielDaten.Objekt(t)["hoehe"])) : Py.F(m["hoehe"]);

    /// <summary>Teile eines Stuecks, die aus seinem Rechteck ragen oder sich ueberlappen (Grundriss, Rastereinheiten).</summary>
    private static List<string> TeileFunde(PyObjekt m)
    {
        var funde = new List<string>();
        double w = Py.F(m["w"]), h = Py.F(m["h"]);
        var kaesten = new List<(double X1, double Z1, double X2, double Z2)>();
        var teile = Py.Hat(m, "teile") ? SpielDaten.Liste(m["teile"]).Select(SpielDaten.Objekt).ToList()
            : [new PyObjekt { { "modell", m["modell"] }, { "x", 0.5 }, { "z", 0.5 }, { "hoehe", m["hoehe"] } }];
        foreach (var teil in teile)
        {
            var gm = SpielGrafikTests.Bibliothek.Value.Modell(Py.Str(teil["modell"]))!;
            var g = gm.Max - gm.Min;
            var s = Py.F(teil["hoehe"]) * Innenraum.Meter / g.Y;
            double bw = g.X * s, tw = g.Z * s, x = (Py.F(teil["x"]) * w) - (bw / 2), z = (Py.F(teil["z"]) * h) - (tw / 2);
            if (x < -1e-6 || z < -1e-6 || x + bw > w + 1e-6 || z + tw > h + 1e-6)
            {
                funde.Add(Py.Str(m["id"]) + ": " + Py.Str(teil["modell"]) + " ragt aus dem Rechteck");
            }
            if (kaesten.Any(k => x < k.X2 && k.X1 < x + bw && z < k.Z2 && k.Z1 < z + tw))
            {
                funde.Add(Py.Str(m["id"]) + ": " + Py.Str(teil["modell"]) + " ueberlappt");
            }
            kaesten.Add((x, z, x + bw, z + tw));
        }
        return funde;
    }

    [Fact]
    public void Teile_LiegenImRechteck_UndWerdenGezeichnet_Gegenprobe()
    {
        Assert.All(AlleFestDeko(), m => Assert.Empty(TeileFunde(m)));
        var nest = AlleFestDeko().Single(m => Py.Gleich(m["id"], "fest_osternest"));
        Assert.Equal(6, SpielDaten.Liste(nest["teile"]).Count);
        // Gegenprobe: halbe Breite des Rechtecks, dann ragen Teile hinaus
        var schmal = (PyObjekt)Py.Kopie(nest)!;
        Py.Setzen(schmal, "w", Py.F(nest["w"]) / 2);
        Assert.NotEmpty(TeileFunde(schmal));
        // gezeichnet: Baumstumpf und fuenf Eier stehen in der Wohnung
        var spiel = NeuesSpiel();
        var stadt = new Stadt(Inhalt, SpielStadtTests.Daten.Value);
        InsMoebelhaus(stadt, spiel);
        spiel.Ausfuehren(Laeden(Festzeit.Ostern).MoebelKaufen(stadt, spiel.Stand, "moebelhaus", "fest_osternest", "mnest00001"));
        var gestellt = false;
        for (var y = 1.0; y < 12 && !gestellt; y += 0.5)
        {
            for (var x = 1.0; x < 16 && !gestellt; x += 0.5)
            {
                try
                {
                    spiel.Ausfuehren(SpielAktionen.AufstellenBei(spiel.Stand, "mnest00001", x, y, 0L));
                    gestellt = true;
                }
                catch (SpielFehler)
                {
                    // naechste Stelle
                }
            }
        }
        Assert.True(gestellt);
        var innen = Innenraum.Bauen("zuhause", spiel.Stand, SpielInnenraumTests.Innenraeume.Value, SpielGrafikTests.Bibliothek.Value, Daten, null)!;
        Assert.Single(innen.Stuecke, s => s.Name == "nk-stump_round");
        Assert.Equal(5, innen.Stuecke.Count(s => s.Name == "fest-osterei_riesig"));
    }

    [Fact]
    public void Ladepruefung_Teile_Gegenprobe()
    {
        PyObjekt Kaputt(Action<PyObjekt> aendern)
        {
            var kopie = (PyObjekt)Py.Lesen(PythonJson.Text(Daten))!;
            aendern(((List<object?>)SpielDaten.Objekt(kopie[Geschaefte.NeueMoebelAbschnitt])["moebel"]!).Select(SpielDaten.Objekt)
                .First(x => Py.Gleich(x["id"], "fest_osternest")));
            return kopie;
        }
        List<string> Fehler(PyObjekt daten) => new Geschaefte(Inhalt, daten).Pruefen(SpielInnenraumTests.Innenraeume.Value);
        Assert.Empty(Fehler(Daten));
        Assert.Contains("moebel_neu fest_osternest: Teile ungueltig", Fehler(Kaputt(m => Py.Setzen(SpielDaten.Objekt(SpielDaten.Liste(m["teile"])[0]), "x", 1.5))));
        Assert.Contains("moebel_neu fest_osternest: Teile ungueltig", Fehler(Kaputt(m => Py.Setzen(m, "teile", new List<object?>()))));
        Assert.Contains("moebel_neu fest_osternest: Modell und Teile nicht zusammen", Fehler(Kaputt(m => Py.Setzen(m, "modell", "nk-stump_round"))));
        Assert.Contains("moebel_neu fest_osternest: Modell fehlt", Fehler(Kaputt(m => m.RemoveAll(p => p.Key == "teile"))));
    }
}
