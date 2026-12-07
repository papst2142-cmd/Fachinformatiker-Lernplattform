using System.Text.Json.Nodes;
using Lernplattform.Core.Pruefung.Wiso2026;

namespace Lernplattform.Tests;

/// <summary>
/// Teil-Thread L-D (Weisung L-06 Punkt 5): WiSo im Format 2026. Ladepruefung (30 Aufgaben, 100 Punkte, Angaben je Form)
/// mit Gegenproben, Loesungsbogen (Antippen = Ziffer im Bogen) und Wertung (eine Aufgabe zaehlt nur ganz).
/// </summary>
public class Wiso2026Tests
{
    private static string Wurzel()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        return ordner!.FullName;
    }

    private static string Datei() => File.ReadAllText(Path.Combine(Wurzel(), "inhalte_csharp", "lernen", "wiso_2026.json"));

    private static WisoSatz Satz1() => WisoLader.Laden(Datei())[0];

    [Fact]
    public void Satz_Hat30Aufgaben_100Punkte_UndAlleFormen()
    {
        foreach (var satz in WisoLader.Laden(Datei()))
        {
            Assert.Equal(WisoLader.Aufgaben, satz.Aufgaben.Count);
            Assert.Equal(WisoLader.Punkte, satz.Aufgaben.Sum(a => a.Punkte));
            Assert.Equal(Enum.GetValues<WisoForm>().Length, satz.Aufgaben.Select(a => a.Form).Distinct().Count());
            Assert.True(satz.Firma.Length > 0);
        }
    }

    /// <summary>Gegenprobe: jede verletzte Regel ergibt einen Ladefehler mit Satz und Aufgabe, nie einen anderen Absturz.</summary>
    [Theory]
    [InlineData("weniger", "31 statt 30|29 statt 30")]
    [InlineData("punkte", "statt 100 Punkte")]
    [InlineData("optionen", "Aufgabe 1: Angaben passen nicht")]
    [InlineData("loesung", "Aufgabe 1: Angaben passen nicht")]
    [InlineData("form", "Aufgabe 1: unbekannte Form")]
    [InlineData("situation", "Aufgabe 1: Situation")]
    [InlineData("betrag", "Angaben passen nicht")]
    public void Ladepruefung_Gegenprobe(string fall, string erwartet)
    {
        var wurzel = JsonNode.Parse(Datei())!.AsObject();
        var aufgaben = wurzel["saetze"]![0]!["aufgaben"]!.AsArray();
        var erste = aufgaben[0]!.AsObject();
        switch (fall)
        {
            case "weniger": aufgaben.RemoveAt(29); break;
            case "punkte": erste["punkte"] = 4; break;
            case "optionen": erste["optionen"]!.AsArray().RemoveAt(4); break;
            case "loesung": erste["loesung"] = new JsonArray(6); break;
            case "form": erste["form"] = "drei_aus_sieben"; break;
            case "situation": erste["situation"] = "gibt_es_nicht"; break;
            default:
                aufgaben.First(a => a!["form"]!.GetValue<string>() == "rechnung")!["loesung"] = "253,8"; break;
        }
        var f = Assert.Throws<WisoLadefehler>(() => WisoLader.Laden(wurzel.ToJsonString()));
        Assert.Contains(erwartet.Split('|'), e => f.Message.Contains(e, StringComparison.Ordinal));
    }

    [Fact]
    public void Bogen_AntippenSetztZiffer_ZweiAusSechsAufsteigend()
    {
        var satz = Satz1();
        var bogen = new WisoBogen(satz);
        var eine = satz.Aufgaben.First(a => a.Form == WisoForm.EineAusFuenf);
        bogen.Waehlen(eine.Nummer, 4);
        Assert.Equal(["4"], bogen.Zeile(eine.Nummer));
        bogen.Waehlen(eine.Nummer, 4);
        Assert.Equal([""], bogen.Zeile(eine.Nummer));
        var zwei = satz.Aufgaben.First(a => a.Form == WisoForm.ZweiAusSechs);
        bogen.Waehlen(zwei.Nummer, 5);
        bogen.Waehlen(zwei.Nummer, 2);
        Assert.Equal(["2", "5"], bogen.Zeile(zwei.Nummer));
        bogen.Waehlen(zwei.Nummer, 6);
        Assert.Equal(2, bogen.Zeile(zwei.Nummer).Count(z => z.Length > 0));
        bogen.Setzen(zwei.Nummer, 0, "x");
        Assert.Equal("", bogen.Zeile(zwei.Nummer)[0]);
    }

    /// <summary>Volle Loesung = 100 Punkte; ein falsches Kaestchen nimmt der Aufgabe alle Punkte; leer = 0.</summary>
    [Fact]
    public void Wertung_GanzOderGarNicht()
    {
        var satz = Satz1();
        var bogen = new WisoBogen(satz);
        Assert.Equal(0, bogen.Erreicht);
        foreach (var a in satz.Aufgaben)
        {
            for (var i = 0; i < a.Kaestchen; i++)
            {
                bogen.Setzen(a.Nummer, i, a.Soll[i]);
            }
        }
        Assert.Equal(100, bogen.Erreicht);
        Assert.Equal(30, bogen.AusgefuellteZeilen);
        var zuordnung = satz.Aufgaben.First(a => a.Form == WisoForm.Zuordnung);
        var letzte = zuordnung.Kaestchen - 1;
        bogen.Setzen(zuordnung.Nummer, letzte, zuordnung.Soll[letzte] == "1" ? "2" : "1");
        Assert.False(bogen.Richtig(zuordnung.Nummer));
        Assert.Equal(100 - zuordnung.Punkte, bogen.Erreicht);
    }

    [Fact]
    public void Rechnung_FuehrendeLeereKaestchen_UndKommaVorgedruckt()
    {
        var satz = Satz1();
        var r = satz.Aufgaben.First(a => a.Form == WisoForm.Rechnung && a.LoesungBetrag == "253,80");
        Assert.Equal(["", "2", "5", "3", "8", "0"], r.Soll);
        var bogen = new WisoBogen(satz);
        foreach (var (z, i) in "025380".Select((z, i) => (z.ToString(), i)))
        {
            bogen.Setzen(r.Nummer, i, z);
        }
        Assert.True(bogen.Richtig(r.Nummer));
        bogen.Setzen(r.Nummer, 5, "1");
        Assert.False(bogen.Richtig(r.Nummer));
    }

    /// <summary>Weisung L-10 Frage 3 a und 5 a: fuenf Saetze, Kennungen eindeutig, ab Satz 2 je Satz ein Bild, Satz 1 ohne.</summary>
    [Fact]
    public void FuenfSaetze_AbSatz2MitBild()
    {
        var saetze = WisoLader.Laden(Datei());
        Assert.Equal(5, saetze.Count);
        Assert.Equal(saetze.Count, saetze.Select(s => s.Kennung).Distinct().Count());
        Assert.Equal(saetze.Count, saetze.Select(s => s.Firma).Distinct().Count());
        Assert.Null(saetze[0].Bild);
        Assert.All(saetze.Skip(1), s => Assert.NotNull(s.Bild));
        Assert.Equal("echt_wiso", WisoLader.Art);
    }

    /// <summary>Weisung L-17 (Nico 20:11 MEZ): jedes Sicherheitszeichen hat ein eigenes einfaches Bildzeichen; kein Text spricht mehr von "nur Form und Farbe"; Loesungen bleiben A3 B1 C2 D4 E5.</summary>
    [Fact]
    public void Sicherheitszeichen_MitEigenemSymbol()
    {
        var satz = WisoLader.Laden(Datei()).Single(s => s.Bild?.Art == WisoBild.ArtZeichen);
        var bild = satz.Bild!;
        Assert.Equal(["handschuh", "zigarette", "ausrufezeichen", "kreuz", "feuerloescher"], bild.Zeichen.Select(z => z.Symbol));
        Assert.DoesNotContain("Form und Farbe", Datei(), StringComparison.Ordinal);
        var zuordnung = satz.Aufgaben.Single(a => a.Form == WisoForm.Zuordnung && a.Faelle.Any(f => f.StartsWith("Zeichen A", StringComparison.Ordinal)));
        Assert.Equal([3, 1, 2, 4, 5], zuordnung.Loesung);
    }

    [Theory]
    [InlineData("art", "unbekannte Art")]
    [InlineData("werte", "Werte passen nicht")]
    [InlineData("knoten", "genau eine Spitze")]
    [InlineData("zeichen", "bekannter Form und Farbe")]
    [InlineData("symbol", "bekanntem Symbol")]
    [InlineData("ohne_symbol", "bekanntem Symbol")]
    public void Bild_Gegenprobe(string fall, string erwartet)
    {
        var wurzel = JsonNode.Parse(Datei())!.AsObject();
        var saetze = wurzel["saetze"]!.AsArray();
        JsonObject Bild(string art) => saetze.Select(s => s!["bild"]).OfType<JsonObject>().First(b => b["art"]!.GetValue<string>() == art);
        switch (fall)
        {
            case "art": Bild("balken")["art"] = "torte"; break;
            case "werte": Bild("balken")["werte"]![0]!.AsArray().Add(5); break;
            case "knoten": Bild("organigramm")["knoten"]![1]!["ueber"] = "gibt_es_nicht"; break;
            case "symbol": Bild("zeichen")["zeichen"]![0]!["symbol"] = "totenkopf"; break;
            case "ohne_symbol": Bild("zeichen")["zeichen"]![1]!.AsObject().Remove("symbol"); break;
            default: Bild("zeichen")["zeichen"]![0]!["farbe"] = "lila"; break;
        }
        var f = Assert.Throws<WisoLadefehler>(() => WisoLader.Laden(wurzel.ToJsonString()));
        Assert.Contains(erwartet, f.Message, StringComparison.Ordinal);
    }

    /// <summary>Abbruch und Neustart verlieren nichts: der Bogen kommt aus dem Laufzustand gleich zurueck; Fremdes bleibt leer.</summary>
    [Fact]
    public void Bogen_SpeichernUndLaden()
    {
        var satz = Satz1();
        var bogen = new WisoBogen(satz);
        bogen.Waehlen(1, 4);
        bogen.Setzen(9, 1, "2");
        var json = bogen.AlsJson();
        var zurueck = WisoBogen.Aus(satz, JsonNode.Parse(json.ToJsonString())!.AsObject());
        foreach (var a in satz.Aufgaben)
        {
            Assert.Equal(bogen.Zeile(a.Nummer), zurueck.Zeile(a.Nummer));
        }
        json["99"] = new JsonArray("1");
        json["1"] = new JsonArray("1", "2");
        json["2"] = new JsonArray("x");
        var fremd = WisoBogen.Aus(satz, json);
        Assert.Equal([""], fremd.Zeile(1));
        Assert.Equal([""], fremd.Zeile(2));
        Assert.Equal(0, WisoBogen.Aus(satz, null).AusgefuellteZeilen);
    }
}
