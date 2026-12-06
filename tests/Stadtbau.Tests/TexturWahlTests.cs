using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// Welle G5a (S 0.77.0 / A 1.50.0, Weisung P12-576 c „neue Haeuser: Wahl je Wand im Werkzeug, Werkzeug und Spiel 1:1“ und
/// P12-594 Nico 2 „Teppich-Variante je Raum waehlbar, 1:1 mit dem Spiel“): die Texturwahl im Werkzeug steht in der Datei
/// (neue Formatnummer), die Pruefung nimmt sie an, und das Spiel zeichnet genau dieselben Texturen wie das Werkzeug. Je Fall eine
/// Gegenprobe (ohne Wahl die Vorgabe).
/// </summary>
public class TexturWahlTests
{
    private static Spieldaten D => Daten.Spiel;

    private static readonly DateTimeOffset Zeit = new(2026, 12, 3, 18, 0, 0, TimeSpan.FromHours(1));

    /// <summary>Wie viele Ecken je Schicht ein Haus der Szene traegt (nur Ecken mit Marke).</summary>
    private static Dictionary<int, int> Schichten(StadtSzene szene, string hausId)
    {
        var netz = szene.HausNetz(szene.Haeuser.First(h => h.Id == hausId));
        var zahl = new Dictionary<int, int>();
        for (var e = 0; e < netz.AnzahlEcken; e++)
        {
            if (Texturen.Lesen(netz.FarbeAn(e)).Schicht is var s and >= 0)
            {
                zahl[s] = zahl.GetValueOrDefault(s) + 1;
            }
        }
        return zahl;
    }

    private static bool Wand(int schicht) => schicht < Texturen.Gepackt.Count && Texturen.Gepackt[schicht].Art == "wand";

    private static StadtSzene Werkzeug(Projekt p) => Ansicht3D.Bauen(p.Stand(), D, Ansicht3D.Einstellung.Standard).Szene;

    /// <summary>Die Stadt aus der exportierten Datei, wie das Spiel sie baut.</summary>
    private static StadtSzene Spiel(StadtFassung f) => StadtSzene.Bauen(f.StadtFuer(f.MitKarte(D.Inhalt)), null, D.Grafik);

    [Fact]
    public void Wand_GewaehlteTextur_WerkzeugGleichSpiel_Format6_MitGegenprobe()
    {
        var p = Projekt.Neu("Textur Wand", D, Daten.NeueAblage(), "moebelhaus");
        // der bekannte rote Fund von Stadt 1 (Fassung 0, wie AussenTests): sonst geht kein Export mit Aenderung draussen
        p.AussenAendern("Laterne 20", Daten.Laterne20Frei);
        // A 1.52.0 (Fassaden v6, P12-662/682): glatte Vorgaben (Beton, Putz) zeigen am Haus den Rauputz Plaster003 in eigener Farbe
        var vorgabe = Fassadenregeln.WandErsatz(Texturen.WandSchicht("bank"));
        var rot = Texturen.Schicht("ph_red_brick");
        Assert.NotEqual(vorgabe, rot);
        // Gegenprobe: ohne Wahl traegt die Bank ihre Vorgabe
        var vorher = Schichten(Werkzeug(p), "bank");
        Assert.True(vorher.GetValueOrDefault(vorgabe) > 0, "Vorgabe fehlt");
        Assert.False(vorher.ContainsKey(rot));

        Assert.True(p.AussenAendern("Textur Wand", a => AussenBearbeitung.TexturSetzen(a, "bank", "wand", "ph_red_brick")));
        Assert.Equal("ph_red_brick", AussenBearbeitung.TexturVon(p.AussenStand, "bank", "wand"));
        var werkzeug = Schichten(Werkzeug(p), "bank");
        // v6: die Hauptwand traegt die Wahl; Rahmen und kleine Familien bleiben Rauputz (Ziegelhaus wie Nicos Ziegelmauern)
        Assert.True(werkzeug.GetValueOrDefault(vorgabe) < vorher[vorgabe], "Wahl ersetzt die Vorgabe nicht");
        Assert.Equal(vorher.Where(x => Wand(x.Key)).Sum(x => x.Value), werkzeug.Where(x => Wand(x.Key)).Sum(x => x.Value));

        var datei = p.Exportieren(Zeit);
        Assert.Contains("\"formatversion\": 6,", Encoding.UTF8.GetString(datei), StringComparison.Ordinal);
        var f = StadtFassung.Lesen(datei);
        Assert.Empty(StadtbauPruefung.Inhalt(f, D.Inhalt));
        Assert.DoesNotContain(StadtbauPruefung.Aussen(f, D.Inhalt, D.Grafik), x => x.Rot && x.Text.Contains("Textur", StringComparison.Ordinal));
        Assert.Equal(werkzeug, Schichten(Spiel(f), "bank"));

        // Rueckgaengig: wieder Vorgabe, die Datei wieder ohne Feld (alte Nummer)
        Assert.True(p.Rueckgaengig());
        Assert.Null(AussenBearbeitung.TexturVon(p.AussenStand, "bank", "wand"));
        Assert.DoesNotContain("\"texturen\"", Encoding.UTF8.GetString(p.Exportieren(Zeit)), StringComparison.Ordinal);
    }

    [Fact]
    public void Wand_KeineTextur_FarbeZaehlt_WerkzeugGleichSpiel()
    {
        var p = Projekt.Neu("Textur Farbe", D, Daten.NeueAblage(), "moebelhaus");
        // der bekannte rote Fund von Stadt 1 (Fassung 0, wie AussenTests): sonst geht kein Export mit Aenderung draussen
        p.AussenAendern("Laterne 20", Daten.Laterne20Frei);
        Assert.True(p.AussenAendern("Textur Wand", a => AussenBearbeitung.TexturSetzen(a, "bank", "wand", Texturen.WandFarbe)));
        var werkzeug = Schichten(Werkzeug(p), "bank");
        // Sondermarken (Glas, Fenster b an der Bank, Dach, Wasser) sind keine Schichten aus Texturen.Alle
        Assert.DoesNotContain(werkzeug.Keys, s => s < Texturen.Alle.Count && Texturen.Alle[s].Art == "wand");
        // A 1.51.0 (Weisung P12-622): Bitumen auf allen Flachdaechern (bis A 1.50.0 ohne, Gegenprobe DaecherTests)
        Assert.True(werkzeug.ContainsKey(Texturen.Bitumen));
        var f = StadtFassung.Lesen(p.Exportieren(Zeit));
        Assert.Equal(werkzeug, Schichten(Spiel(f), "bank"));
    }

    [Fact]
    public void UngueltigeWerte_NichtGesetzt_PruefungRot()
    {
        var p = Projekt.Neu("Textur falsch", D, Daten.NeueAblage(), "moebelhaus");
        // der bekannte rote Fund von Stadt 1 (Fassung 0, wie AussenTests): sonst geht kein Export mit Aenderung draussen
        p.AussenAendern("Laterne 20", Daten.Laterne20Frei);
        Assert.False(p.AussenAendern("x", a => AussenBearbeitung.TexturSetzen(a, "bank", "wand", "acg_RoofingTiles006")));
        Assert.False(p.AussenAendern("x", a => AussenBearbeitung.TexturSetzen(a, "bank", "dach", "ph_red_brick")));
        Assert.False(p.AussenAendern("x", a => AussenBearbeitung.TexturSetzen(a, "bank", "boden", "acg_Carpet006")));
        Assert.Null(AussenBearbeitung.TexturVon(p.AussenStand, "bank", "wand"));
        // von Hand kaputt gemacht: die Pruefung meldet jeden Fall rot
        Assert.True(p.AussenAendern("Textur", a => AussenBearbeitung.TexturSetzen(a, "bank", "dach", "acg_RoofingTiles006")));
        var f = StadtFassung.Lesen(p.Exportieren(Zeit));
        var alle = (PyObjekt)SpielDaten.Get(f.Stadtdaten, Texturen.Schluessel)!;
        Py.Setzen((PyObjekt)alle["bank"]!, "wand", "gibt_es_nicht");
        Py.Setzen(alle, "kein_haus", new PyObjekt { { "wand", "ph_red_brick" } });
        var funde = StadtbauPruefung.Aussen(f, D.Inhalt, D.Grafik).Where(x => x.Rot && x.Text.Contains("Textur", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, funde.Count);
    }

    /// <summary>Teppich-Variante je Raum (Weisung P12-594): Werkzeug-Raum eines Spiel-Raums, exportiert, im Spiel gleich.</summary>
    [Fact]
    public void Boden_TeppichMuster_JeRaum_WerkzeugGleichSpiel_Format6()
    {
        var ablage = Daten.NeueAblage();
        var p = Projekt.Neu("Teppich", D, ablage, "moebelhaus");
        const string raum = "spiel:zuhause:apartment";
        var blau = Texturen.Schicht("acg_Carpet006");
        p.Aendern(raum, "Boden", g => Bearbeitung.Boden(g, "flur", "teppichboden"));
        // Gegenprobe: Vorgabe der Wohnung (Zuhause Carpet014)
        Assert.Equal("zuhause", Projekt.InnenOrt(raum));
        Assert.DoesNotContain(p.SpielRaum(raum)!.Teile, t => Texturen.Lesen(t.Farbe).Schicht == blau);
        Assert.Contains(p.SpielRaum(raum)!.Teile, t => Texturen.Lesen(t.Farbe).Schicht == Texturen.Schicht("acg_Carpet014"));
        Assert.Equal([("acg_Carpet012", Texturen.Name("acg_Carpet012")), ("acg_Carpet006", Texturen.Name("acg_Carpet006")), ("acg_Carpet014", Texturen.Name("acg_Carpet014"))],
            Bearbeitung.BodenTexturen("teppichboden"));

        p.Aendern(raum, "Muster", g => Assert.True(Bearbeitung.Bodentextur(g, "flur", "acg_Carpet006")));
        Assert.Contains(p.SpielRaum(raum)!.Teile, t => Texturen.Lesen(t.Farbe).Schicht == blau);
        // falsche Art (Holz auf Teppich) zaehlt nicht, eine unbekannte Kennung setzt nichts
        p.Aendern(raum, "x", g => Assert.False(Bearbeitung.Bodentextur(g, "flur", "gibt_es_nicht")));

        var datei = p.Exportieren(Zeit);
        Assert.Contains("\"formatversion\": 6,", Encoding.UTF8.GetString(datei), StringComparison.Ordinal);
        var f = StadtFassung.Lesen(datei);
        Assert.Empty(StadtbauPruefung.Inhalt(f, D.Inhalt));
        var stuecke = SpielRaumErsatz.Lesen(f.Stadtdaten);
        var innen = Innen3D.Bauen(Innen3D.Vorbereiten(p, raum), null).Innen;
        Assert.Contains(innen.Teile, t => Texturen.Lesen(t.Farbe).Schicht == blau);
        Assert.Single(stuecke);

        // Projektdatei: Format 8, wieder geoeffnet mit derselben Wahl
        p.Speichern(vonHand: true);
        var text = File.ReadAllText(p.Datei);
        Assert.Contains("\"formatversion\": 8,", text, StringComparison.Ordinal);
        var wieder = Projekt.Oeffnen(p.Datei, D, ablage);
        Assert.False(wieder.NurLesen);
        Assert.Contains(wieder.SpielRaum(raum)!.Teile, t => Texturen.Lesen(t.Farbe).Schicht == blau);

        // Vorgabe wieder: Feld weg
        p.Aendern(raum, "Muster", g => Assert.True(Bearbeitung.Bodentextur(g, "flur", null)));
        Assert.DoesNotContain(p.SpielRaum(raum)!.Teile, t => Texturen.Lesen(t.Farbe).Schicht == blau);
    }

    /// <summary>Bis S 0.76.0 schrieb das Werkzeug „teppich“; das Spiel zeichnet ihn jetzt als Teppich (wie die Liste ihn nennt).</summary>
    [Fact]
    public void Boden_AltTeppich_IstTeppich()
    {
        Assert.Equal("teppichboden", Bearbeitung.BodenKennung("teppich"));
        Assert.Equal(Texturen.InnenSchicht("moebelhaus", "teppichboden"), Texturen.InnenSchicht("moebelhaus", "teppich"));
        Assert.Contains(Bearbeitung.Boeden, b => b.Kennung == "teppichboden");
        Assert.DoesNotContain(Bearbeitung.Boeden, b => b.Kennung == "teppich");
    }

    /// <summary>Blueprint: mit Texturwahl Format 4 (Feld „texturen“), ohne Wahl weiter Format 3 bitgleich.</summary>
    [Fact]
    public void Blueprint_MitTextur_Format4_OhneFormat3()
    {
        var p = Projekt.Neu("Textur Blueprint", D, Daten.NeueAblage(), null, (40, 40));
        var s = p.AussenAendern("Haus", a => AussenBearbeitung.Setzen(a, AussenArt.Gebaeude, 18, 17, raster: true, modell: "wohnung")!);
        var ohne = Blueprint.Aus(p, s, "Ohne Textur")!;
        var ohneText = Encoding.UTF8.GetString(ohne.Schreiben());
        Assert.Contains("\"formatversion\": 3,", ohneText, StringComparison.Ordinal);
        Assert.DoesNotContain("\"texturen\"", ohneText, StringComparison.Ordinal);

        Assert.True(p.AussenAendern("Textur", a => AussenBearbeitung.TexturSetzen(a, "wohnung", "dach", "ph_roof_09")));
        var mit = Blueprint.Aus(p, s, "Mit Textur")!;
        var daten = mit.Schreiben();
        Assert.Contains("\"formatversion\": 4,", Encoding.UTF8.GetString(daten), StringComparison.Ordinal);
        var gelesen = Blueprint.Lesen(daten);
        Assert.Equal("ph_roof_09", gelesen.HausTexturen!["dach"]);
        Assert.Equal(daten, gelesen.Schreiben());
        Assert.False(gelesen.GleichesGebaeude(Blueprint.Lesen(ohne.Schreiben())));
    }
}
