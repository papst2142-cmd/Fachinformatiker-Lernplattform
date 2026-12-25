using System.Numerics;
using System.Text.Json;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.Tests;

/// <summary>
/// Laternenwacht Schritt 5 bis 7 (Plan AR-9, Nico 25.12. 07:56 ARK-16): Tasche mit 8 Faechern, Asche und Glutsteine nur als Zaehler, Fassungen in
/// Schwert und Laterne, Herausnehmen und Staerken nur am Wachfeuer, Staerkung dauerhaft; Ruestung leicht schneller, schwer langsamer mit mehr
/// Schutz; Truhen und Schnipsel in der Welt; Schnipsel je Lauf nie zweimal.
/// </summary>
public sealed class ArkadeWachtBesitzTests
{
    private static string Datei(string name) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "daten", name));

    private static readonly WachtZahlen Zahlen = WachtZahlen.Lesen(Datei("wacht_zahlen.json"));
    private static readonly WachtBausteine Bausteine = WachtBausteine.Lesen(Datei("wacht_bausteine.json"));

    private sealed class Gerade : IWachtWege { public IReadOnlyList<Vector2> Weg(Vector2 von, Vector2 nach) => [nach]; }

    private static readonly WachtFund Klinge = new(WachtPlatz.Waffe, 4, 12);

    private static WachtFund Teil(WachtPlatz p, WachtGewicht g) => new(p, (int)g, 10, g);

    [Fact]
    public void AscheUndSteine_NurZaehler_NieInFaechern_AchtFaecher()
    {
        var b = new WachtBesitz();
        b.AscheDazu(50);
        b.SteinDazu(WachtStein.Klein, 3);
        b.SteinDazu(WachtStein.Gross);
        Assert.All(b.Fach, f => Assert.Null(f));
        Assert.Equal((50, 3, 0, 1), (b.Asche, b.Steine(WachtStein.Klein), b.Steine(WachtStein.Mittel), b.Steine(WachtStein.Gross)));
        for (var i = 0; i < 8; i++) { Assert.True(b.Aufnehmen(Klinge)); }
        Assert.False(b.Aufnehmen(Klinge));
        Assert.Equal(8, b.Fach.Count);
    }

    [Fact]
    public void Einsetzen_Ueberall_Herausnehmen_NurAmWachfeuer()
    {
        var b = new WachtBesitz();
        b.SteinDazu(WachtStein.Mittel, 3);
        Assert.True(b.Einsetzen(WachtStein.Mittel, schwert: true));
        Assert.True(b.Einsetzen(WachtStein.Mittel, schwert: true));
        Assert.False(b.Einsetzen(WachtStein.Mittel, schwert: true));
        Assert.False(b.Einsetzen(WachtStein.Gross, schwert: false));
        Assert.Equal(2 * WachtBesitz.SchwertStein(WachtStein.Mittel), b.MehrSchaden);
        Assert.False(b.Herausnehmen(true, 0, amFeuer: false));
        Assert.Equal(1, b.Steine(WachtStein.Mittel));
        Assert.True(b.Herausnehmen(true, 0, amFeuer: true));
        Assert.Equal(2, b.Steine(WachtStein.Mittel));
        Assert.Null(b.SchwertFassung[0]);
    }

    [Fact]
    public void Staerken_NurAmFeuer_KostetAsche_UndBleibtDauerhaft()
    {
        var b = new WachtBesitz();
        b.AscheDazu(WachtBesitz.Preis(0) + WachtBesitz.Preis(1));
        Assert.False(b.Staerken(WachtStaerkung.Art.Leben, amFeuer: false));
        Assert.True(b.Staerken(WachtStaerkung.Art.Leben, amFeuer: true));
        Assert.True(b.Staerken(WachtStaerkung.Art.Leben, amFeuer: true));
        Assert.False(b.Staerken(WachtStaerkung.Art.Klinge, amFeuer: true));
        Assert.Equal((0, 2 * WachtBesitz.LebenJeStufe), (b.Asche, b.MehrLeben));
        // dauerhaft: gespeichert und in einem neuen Lauf wieder da, kaputte Datei = keine Staerkung, nie ueber die hoechste Stufe
        var wieder = new WachtBesitz(WachtStaerkung.Lesen(b.Staerkung.Schreiben()));
        Assert.Equal(b.Staerkung, wieder.Staerkung);
        Assert.Equal(new WachtStaerkung(0, 0, 0), WachtStaerkung.Lesen("{kaputt"));
        Assert.Equal(new WachtStaerkung(10, 0, 10), WachtStaerkung.Lesen("[99,-3,10]"));
        var w = new WachtWelt(Zahlen, Raum(), new Gerade(), 1, ohneGegner: true, besitz: wieder);
        Assert.Equal(Zahlen.Held.Leben + 20, w.Leben);        // ARK-37 Nr. 2 (Nico): nach dem Tod faengt ein neuer Lauf mit leerer Tasche, ohne Steine und Asche an, nur die Staerkungen bleiben
        var spiel = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "Wacht", "WachtSpiel.cs"));
        Assert.Contains("_besitz = new WachtBesitz(_besitz.Staerkung);", spiel, StringComparison.Ordinal);
        var neu = new WachtBesitz(wieder.Staerkung);
        Assert.Equal((0, 0, 0, 0), (neu.Asche, neu.Fach.Count(f => f is not null), neu.Steine(WachtStein.Klein) + neu.Steine(WachtStein.Mittel) + neu.Steine(WachtStein.Gross), neu.Getragen.Count));
        Assert.Equal(b.Staerkung, neu.Staerkung);
    }

    [Fact]
    public void Verschmelzen_DreiGleiche_NurAmFeuer()
    {
        var b = new WachtBesitz();
        b.SteinDazu(WachtStein.Klein, 4);
        Assert.False(b.Verschmelzen(WachtStein.Klein, amFeuer: false));
        Assert.True(b.Verschmelzen(WachtStein.Klein, amFeuer: true));
        Assert.Equal((1, 1), (b.Steine(WachtStein.Klein), b.Steine(WachtStein.Mittel)));
        Assert.False(b.Verschmelzen(WachtStein.Klein, amFeuer: true));
        b.SteinDazu(WachtStein.Gross, 3);
        Assert.False(b.Verschmelzen(WachtStein.Gross, amFeuer: true));
    }

    [Fact]
    public void Anlegen_Tauscht_ZuAsche_GibtAsche()
    {
        var b = new WachtBesitz();
        b.Aufnehmen(Klinge);
        b.Aufnehmen(Klinge with { Staerke = 9 });
        Assert.True(b.Anlegen(0));
        Assert.Null(b.Fach[0]);
        Assert.True(b.Anlegen(1));
        Assert.Equal(4, b.Fach[1]!.Staerke);
        Assert.Equal(9, b.MehrSchaden);
        Assert.Equal(12, b.ZuAsche(1));
        Assert.Equal(12, b.Asche);
        Assert.True(b.Ablegen(WachtPlatz.Waffe));
        Assert.Equal(0, b.MehrSchaden);
    }

    /// <summary>Nico 25.12.: leicht schneller, mittel normal, schwer langsamer, dafuer mehr Schutz.</summary>
    [Fact]
    public void Ruestung_LeichtSchneller_SchwerLangsamerMitMehrSchutz()
    {
        WachtBesitz Mit(WachtGewicht g)
        {
            var b = new WachtBesitz();
            foreach (var p in new[] { WachtPlatz.Kopf, WachtPlatz.Brust, WachtPlatz.Haende, WachtPlatz.Beine }) { b.Aufnehmen(Teil(p, g)); b.Anlegen(0); }
            return b;
        }
        var (leicht, mittel, schwer) = (Mit(WachtGewicht.Leicht), Mit(WachtGewicht.Mittel), Mit(WachtGewicht.Schwer));
        Assert.Equal((WachtGewicht.Leicht, WachtGewicht.Mittel, WachtGewicht.Schwer), (leicht.Last, mittel.Last, schwer.Last));
        Assert.True(leicht.Tempo > mittel.Tempo && mittel.Tempo > schwer.Tempo);
        Assert.Equal(1.0f, mittel.Tempo);
        Assert.True(schwer.Abwehren(20) < mittel.Abwehren(20) && mittel.Abwehren(20) < leicht.Abwehren(20));
        Assert.Equal(1, schwer.Abwehren(1));
        Assert.True(new WachtBesitz().Abwehren(20) == 20);

        // in der Welt: der schwere Held geht langsamer
        float Weg(WachtBesitz b)
        {
            var w = new WachtWelt(Zahlen, Raum(), new Gerade(), 1, ohneGegner: true, besitz: b);
            var von = w.Ort;
            for (var i = 0; i < 30; i++) { w.Schritt(new WachtEingabe(Gehen: new Vector2(0, -1))); }
            return Vector2.Distance(von, w.Ort);
        }
        Assert.True(Weg(leicht) > Weg(mittel) && Weg(mittel) > Weg(schwer));
    }

    /// <summary>Leerer Raum 20 x 20 mit Truhe (Ding 0), Schnipsel (Ding 1) und Wachfeuer (Ding 2); der Held steht in der Mitte.</summary>
    private static WachtRaum Raum() => WachtRaum.Lesen(JsonSerializer.Serialize(new
    {
        name = "Test", breite = 20, tiefe = 20, start = new[] { 10, 10 }, zeichen = new[] { 10, 10, 1 }, saeulen = Array.Empty<object>(), feuer = Array.Empty<object>(), kerzen = Array.Empty<object>(),
        dinge = new object[]
        {
            new { teil = "truhe", ort = new[] { 16, 10 }, drehung = 0, groesse = 1, radius = 0.45f },
            new { teil = "schnipsel", ort = new[] { 4, 10 }, drehung = 0, groesse = 1, radius = 0 },
            new { teil = "wachfeuer", ort = new[] { 10, 16 }, drehung = 0, groesse = 1, radius = 0.7f },
        },
        boegen_hinten = Array.Empty<object>(), boegen_links = Array.Empty<object>(), tor = new[] { 1, 1 }, gruppen = Array.Empty<object>(), nachschub_pause = 1000, nachschub = new[] { 1 },
    }));

    private static List<WachtEreignis> Gehen(WachtWelt w, Vector2 nach, int schritte = 200)
    {
        var alle = new List<WachtEreignis>();
        for (var i = 0; i < schritte && Vector2.Distance(w.Ort, nach) > 0.2f; i++)
        {
            var hin = nach - w.Ort;
            w.Schritt(new WachtEingabe(Gehen: Vector2.Normalize(hin)));
            alle.AddRange(w.Ereignisse);
        }
        return alle;
    }

    [Fact]
    public void Truhe_OeffnetSichDavor_BeuteInDieTasche_UndBleibtOffen()
    {
        var b = new WachtBesitz();
        var w = new WachtWelt(Zahlen, Raum(), new Gerade(), 3, ohneGegner: true, besitz: b);
        var e = Gehen(w, new Vector2(15, 10));
        var truhe = Assert.Single(e, x => x.Art == WachtArt.Truhe);
        Assert.Equal(0, truhe.Nr);
        Assert.True(b.Asche >= 10);
        Assert.Equal(1, b.Steine(WachtStein.Klein) + b.Steine(WachtStein.Mittel) + b.Steine(WachtStein.Gross));
        Assert.DoesNotContain(0, w.Offen);
        // geoeffnete Truhe bleibt im selben Raum offen: neuer Besuch mit "erledigt" gibt nichts mehr
        var wieder = new WachtWelt(Zahlen, Raum(), new Gerade(), 3, ohneGegner: true, besitz: b, erledigt: new HashSet<int> { 0 });
        Assert.DoesNotContain(Gehen(wieder, new Vector2(15, 10)), x => x.Art == WachtArt.Truhe);
    }

    [Fact]
    public void Truhe_TascheVoll_BleibtZu_EinmalGemeldet()
    {
        // eine Startzahl, deren Truhe ein Fundstueck enthaelt
        var s = Enumerable.Range(1, 200).First(z => WachtBeute.Truhe(WachtZufall.Aus(z, 0, 31), 1).Fund is not null);
        var b = new WachtBesitz();
        for (var i = 0; i < 8; i++) { b.Aufnehmen(Klinge); }
        var w = new WachtWelt(Zahlen, Raum(), new Gerade(), s, ohneGegner: true, besitz: b);
        var e = Gehen(w, new Vector2(15, 10));
        for (var i = 0; i < 60; i++) { w.Schritt(default); e.AddRange(w.Ereignisse); }
        Assert.Single(e, x => x.Art == WachtArt.TascheVoll);
        Assert.DoesNotContain(e, x => x.Art == WachtArt.Truhe);
        Assert.Equal(0, b.Asche);
        Assert.Contains(0, w.Offen);
        // ein Fach frei machen: jetzt geht sie auf
        b.ZuAsche(0);
        w.Schritt(default);
        Assert.Contains(w.Ereignisse, x => x.Art == WachtArt.Truhe);
    }

    [Fact]
    public void Wachfeuer_MachtLebenVoll_UndErlaubtStaerken()
    {
        var b = new WachtBesitz();
        var w = new WachtWelt(Zahlen, Raum(), new Gerade(), 1, ohneGegner: true, mit: new WachtWelt.Mitnahme(40, 0, 0), besitz: b);
        Assert.False(w.AmFeuer);
        var e = Gehen(w, new Vector2(10, 14.8f));
        Assert.True(w.AmFeuer);
        var f = Assert.Single(e, x => x.Art == WachtArt.Wachfeuer);
        Assert.Equal((Zahlen.Held.Leben, Zahlen.Held.Leben - 40), (w.Leben, f.Wert));
    }

    [Fact]
    public void Schnipsel_WirdAufgehoben_JeLaufNieZweimal_InDerReihenfolge()
    {
        var w = new WachtWelt(Zahlen, Raum(), new Gerade(), 1, ohneGegner: true);
        Assert.Single(Gehen(w, new Vector2(4.6f, 10)), x => x.Art == WachtArt.Schnipsel);

        var g = WachtGeschichte.Lesen(Datei("wacht_schnipsel.json"));
        var erster = g.Alle.Where(s => s.Abschnitt == 0).ToList();
        Assert.True(erster.Count >= 10, "Abschnitt 1 braucht genug Schnipsel fuer einen Lauf");
        Assert.All(g.Alle, s => Assert.True(s.Titel.Length > 0 && s.Text.Length > 0 && s.Gewusst.Length > 0, s.Id));
        var gelesen = new List<string>();
        while (g.Naechster(0) is { } s) { gelesen.Add(s.Id); }
        Assert.Equal(erster.Select(s => s.Id), gelesen);
        Assert.Null(g.Naechster(0));
        g.Neu();
        Assert.Equal(erster[0].Id, g.Naechster(0)!.Id);
        Assert.Throws<JsonException>(() => WachtGeschichte.Lesen(Datei("wacht_schnipsel.json").Replace("\"k1_02\"", "\"k1_01\"", StringComparison.Ordinal)));
    }

    /// <summary>Jeder Dungeon hat am Ende ein Wachfeuer, und man erreicht es (Generator prueft das wie Tueren und Truhen).</summary>
    [Fact]
    public void JederDungeon_HatEinErreichbaresWachfeuer()
    {
        for (var s = 1; s <= 6; s++)
        {
            for (var a = 0; a < 3; a++)
            {
                for (var n = 1; n <= 10; n++)
                {
                    var d = WachtGenerator.Dungeon(s, a, n, Bausteine);
                    var ende = d.Raeume[d.Hauptweg[^1]];
                    var feuer = Assert.Single(ende.Dinge, x => x.Art == "wachfeuer");
                    Assert.Contains((feuer.I, feuer.J), ende.Erreichbar());
                    // ARK-37 Nr. 4 (Nico): nur im letzten Raum, sonst nirgends
                    Assert.Single(d.Raeume, r => r.Dinge.Any(x => x.Art == "wachfeuer"));
                }
            }
        }
    }

    [Fact]
    public void Beute_GleicheStartzahl_GleicheBeute_BossImmerGrosserStein()
    {
        Assert.Equal(WachtBeute.Truhe(WachtZufall.Aus(5, 1), 7), WachtBeute.Truhe(WachtZufall.Aus(5, 1), 7));
        var boss = WachtBeute.Boss(WachtZufall.Aus(1), 10);
        Assert.Equal(WachtStein.Gross, boss.Stein);
        Assert.NotNull(boss.Fund);
        Assert.All(Enumerable.Range(1, 300).Select(z => WachtBeute.Fund(WachtZufall.Aus(z), 15)), f => Assert.Equal(f.Ruestung, f.Gewicht is not null));
    }

    /// <summary>Weisung ARK-36 Fund 1: die Klammer im Wertefeld nennt nur vorhandene Teile, die Summe ist dieselbe wie in der Leiste.</summary>
    [Fact]
    public void Wertefeld_NenntNurVorhandeneTeile_SummeGleichLeiste()
    {
        var b = new WachtBesitz();
        b.SteinDazu(WachtStein.Mittel);
        Assert.True(b.Einsetzen(WachtStein.Mittel, true));
        Assert.Equal([("teil_grund", 10), ("teil_steine", WachtBesitz.SchwertStein(WachtStein.Mittel))], b.SchadenAnteile.Teile(10));
        Assert.Equal(b.MehrSchaden, b.SchadenAnteile.Summe);

        // mit Fund und Staerkung: alle drei Teile, Summe weiter gleich
        b.Aufnehmen(Klinge);
        b.Anlegen(0);
        b.AscheDazu(100);
        Assert.True(b.Staerken(WachtStaerkung.Art.Klinge, amFeuer: true));
        Assert.Equal(["teil_grund", "teil_fund", "teil_steine", "teil_feuer"], b.SchadenAnteile.Teile(10).Select(t => t.Schluessel));
        Assert.Equal(Klinge.Staerke + WachtBesitz.SchwertStein(WachtStein.Mittel) + WachtBesitz.KlingeJeStufe, b.MehrSchaden);

        // leer: nur der Grund
        Assert.Equal([("teil_grund", 3)], new WachtBesitz().HeilungAnteile.Teile(3));
        Assert.Equal([("teil_grund", 100)], new WachtBesitz().LebenAnteile.Teile(100));
    }

    /// <summary>Weisung ARK-36 Fund 2: alle Handlungen der Tasche stehen an einer Stelle und beginnen gross; jeder Teil der Klammer hat einen Text.</summary>
    [Fact]
    public void Handlungen_BeginnenGross_TeileHabenTexte()
    {
        var texte = JsonSerializer.Deserialize<Dictionary<string, string>>(Datei("wacht_texte.json"))!;
        foreach (var h in WachtBesitz.Handlungen) { Assert.True(char.IsUpper(texte[h][0]), h + ": " + texte[h]); }
        foreach (var k in new[] { "teil_grund", "teil_fund", "teil_steine", "teil_feuer" }) { Assert.Contains("{0}", texte[k]); }
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "Wacht", "WachtTafel.Tasche.cs"));
        foreach (var h in WachtBesitz.Handlungen) { Assert.Contains($"\"{h}\"", quelle); }
    }

    /// <summary>
    /// Wachfeuer (ARK-36): der Preis des Bausteins deckt den Steinring von Poly Haven, der sichtbar und im Schatten je einmal gezeichnet wird
    /// (Raumprobe: 2 Aufrufe, doppelte Dreiecke des Modells), dazu Asche, runde Scheite und Kohlen der Halle (1 Aufruf, hoechstens 400 Dreiecke, ARK-46: 364). Gezaehlt aus der Datei.
    /// </summary>
    [Fact]
    public void Wachfeuer_PreisDecktDasModell()
    {
        var glb = File.ReadAllBytes(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "grafik", "wacht", "wachfeuer.glb"));
        var laenge = BitConverter.ToInt32(glb, 12);
        using var j = JsonDocument.Parse(glb.AsMemory(20, laenge));
        var teile = j.RootElement.GetProperty("meshes").EnumerateArray().SelectMany(m => m.GetProperty("primitives").EnumerateArray()).ToList();
        var dreiecke = teile.Sum(t => j.RootElement.GetProperty("accessors")[t.GetProperty("indices").GetInt32()].GetProperty("count").GetInt32() / 3);
        Assert.Equal(3887, dreiecke);
        var preis = Bausteine.Teile["wachfeuer"];
        Assert.True(preis.Aufrufe >= (2 * teile.Count) + 1, $"Aufrufe {preis.Aufrufe}");
        Assert.True(preis.Dreiecke >= (2 * dreiecke) + 400, $"Dreiecke {preis.Dreiecke}");
        // ARK-46 Frage 1 a: Asche, runde Scheite und Kohlen der Halle bleiben in den 400 Dreiecken (gerechnet wie in WachtHalle.Wachfeuer)
        var halle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "Wacht", "WachtHalle.cs"));
        int Wert(string name) => int.Parse(System.Text.RegularExpressions.Regex.Match(halle, name + @" = (\d+)[,;]").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        var (asche, scheite, seiten, kohlen, ecken, bett) = (Wert("AscheTeile"), Wert("Scheite"), Wert("ScheitSeiten"), Wert("Kohlen"), Wert("KohleEcken"), Wert("BettTeile"));
        var eigene = (asche * 3) + (scheite * ((seiten * 2 * 2) + (seiten * 2))) + (bett * 5) + (kohlen * ecken * 2);
        Assert.InRange(eigene, 200, 400);
        Assert.Contains("WachfeuerDreiecke = (AscheTeile * 3) + (Scheite * ScheitDreiecke) + (BettTeile * 5) + (Kohlen * KohleEcken * 2)", halle);
        Assert.Contains("ScheitDreiecke = (ScheitSeiten * 2 * 2) + (ScheitSeiten * 2)", halle);
    }
}
