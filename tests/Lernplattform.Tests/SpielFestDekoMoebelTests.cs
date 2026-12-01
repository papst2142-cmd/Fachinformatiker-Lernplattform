using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.38.0 (Sammelliste 494, Nico 3a/4a, Weisung P12-528): Fest-Deko aus dem Moebelhaus. Abnahmesaetze:
/// (3a) die Fest-Deko steht nur waehrend ihres Festes im Sortiment des Moebelhauses und des Online-Shops, sonst nicht;
/// (4a) gekauft und aufgestellt bleibt sie in der Wohnung stehen, auch nach dem Fest, bis man sie einpackt; sie wird mit
/// ihrem Modell gezeichnet; Verkauf zum halben Preis wie jedes Moebel. Jeder Test hat eine Gegenprobe.
/// </summary>
public class SpielFestDekoMoebelTests
{
    private static PyObjekt Inhalt => SpielCharakterTests.InhaltMitNeuen.Value;

    private static PyObjekt Daten => SpielGeschaefteTests.Daten.Value;

    private static Geschaefte Laeden(string? fest) => new(Inhalt, Daten) { Festzeit = fest };

    private static readonly string[] Weihnachten =
        ["fest_weihnachtsbaum", "fest_geschenk", "fest_lebkuchenhaus", "fest_schneemann", "fest_laterne", "fest_spielzeugzug"];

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
        Assert.Equal(["fest_neujahrsglocke"], FestDeko(Laeden(Festzeit.Silvester)));
        Assert.Equal(["fest_osterhase", "fest_kueken", "fest_osterei"], FestDeko(Laeden(Festzeit.Ostern)));
        Assert.Equal(["fest_gruselbaum", "fest_kuerbis", "fest_totenkopf"], FestDeko(Laeden(Festzeit.Halloween)));
        // ausserhalb der Festzeit keine Fest-Deko, die anderen Moebel bleiben gleich (auch im Online-Shop)
        Assert.Empty(FestDeko(Laeden(null)));
        Assert.DoesNotContain(Spielwelt.Sortiment(Laeden(null)), s => s.Ware.Typ == Geschaefte.FestDekoTyp);
        Assert.Equal(Weihnachten, Spielwelt.Sortiment(Laeden(Festzeit.Weihnachten)).Where(s => s.Ware.Typ == Geschaefte.FestDekoTyp).Select(s => s.Ware.Id));
        var andere = Laeden(null).Waren("moebelhaus").Select(w => w.Id).ToList();
        Assert.Equal(andere, Laeden(Festzeit.Weihnachten).Waren("moebelhaus").Where(w => w.Typ != Geschaefte.FestDekoTyp).Select(w => w.Id));
        // Gegenprobe: ohne die Regel (Fest egal) stuenden alle 13 immer im Sortiment
        var alle = ((List<object?>)SpielDaten.Objekt(Daten[Geschaefte.NeueMoebelAbschnitt])["moebel"]!).Select(SpielDaten.Objekt)
            .Where(m => Py.Gleich(m["typ"], Geschaefte.FestDekoTyp)).ToList();
        Assert.Equal(13, alle.Count);
        Assert.All(alle, m => Assert.NotNull(SpielGrafikTests.Bibliothek.Value.Modell(Py.Str(m["modell"]))));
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
}
