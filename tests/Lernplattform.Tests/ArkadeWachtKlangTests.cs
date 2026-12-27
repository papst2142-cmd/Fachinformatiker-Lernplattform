using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.Tests;

/// <summary>Laternenwacht, Weisung ARK-81 L5 bis L8: Stimmung je Raum, Klang des Bodens, und neue Waffenarten nur ueber Daten. Was Godot daraus spielt, prueft <c>--wacht-klangprobe</c>.</summary>
public sealed class ArkadeWachtKlangTests
{
    private static readonly string Ordner = Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht");

    private static string Datei(string name) => File.ReadAllText(Path.Combine(Ordner, "daten", name));

    private static readonly WachtZahlen Zahlen = WachtZahlen.Lesen(Datei("wacht_zahlen.json"));

    private static readonly WachtBausteine Bausteine = WachtBausteine.Lesen(Datei("wacht_bausteine.json"));

    private sealed class Gerade : IWachtWege { public IReadOnlyList<Vector2> Weg(Vector2 von, Vector2 nach) => [nach]; }

    private static bool Ton(string name) => File.Exists(Path.Combine(Ordner, "ton", "wacht", name + ".wav"));

    [Fact]
    public void JederTon_LiegtAlsDatei()
    {
        Assert.All(WachtKlang.Stimmungen, s => Assert.True(Ton("stimmung_" + s), s));
        Assert.All(Enum.GetNames<WachtBoden>().Select(b => "schritt_" + b).Concat(Enum.GetNames<WachtGewicht>().Select(g => "ruestung_" + g)).SelectMany(n => new[] { 1, 2, 3 }.Select(k => $"{n.ToLowerInvariant()}_{k}")), n => Assert.True(Ton(n), n));
        Assert.All(Zahlen.Waffen.Values.SelectMany(w => w.Klang.Schwung.Concat(w.Klang.Treffer)), n => Assert.True(Ton(n), n));
        Assert.All(Zahlen.Waffen.Values, w => Assert.True(w.Klang.Schwung.Length > 0 && w.Klang.Treffer.Length > 0));
    }

    /// <summary>Alle 30 Dungeons: jeder Raum hat die Stimmung seiner Art, in keinem klingt eine, die es nicht gibt.</summary>
    [Fact]
    public void Stimmung_JeRaumart_InAllenDungeons()
    {
        var gehoert = new HashSet<string>();
        for (var abschnitt = 0; abschnitt < 3; abschnitt++)
        {
            for (var nummer = 1; nummer <= 10; nummer++)
            {
                var d = WachtGenerator.Dungeon(7, abschnitt, nummer, Bausteine);
                foreach (var plan in d.Raeume)
                {
                    var r = WachtRaum.AusPlan(plan, 0);
                    var w = new WachtWelt(Zahlen, r, new Gerade(), 1, stufe: d.Schwierigkeit);
                    var halle = new[] { "halle", "gruft", "schlund" }[abschnitt];
                    gehoert.Add(WachtKlang.Stimmung(w));
                    if (plan.Art == WachtRaumArt.Boss)
                    {
                        Assert.Equal("boss", WachtKlang.Stimmung(w));
                        w = new WachtWelt(Zahlen, r, new Gerade(), 1, ohneGegner: true, stufe: d.Schwierigkeit);
                    }
                    if (plan.Dinge.FirstOrDefault(x => x.Art == "wachfeuer") is { } feuer)
                    {
                        w.Hinstellen(WachtRaum.Mitte(feuer.I, feuer.J));
                        Assert.Equal("wachfeuer", WachtKlang.Stimmung(w));
                        gehoert.Add("wachfeuer");
                    }
                    else { Assert.Equal(plan.Art == WachtRaumArt.Kammer ? "nebenraum" : halle, WachtKlang.Stimmung(w)); }
                }
            }
        }
        Assert.Equal(WachtKlang.Stimmungen.Order(), gehoert.Order());
    }

    [Fact]
    public void Boden_KlingtNachDemWoraufErTritt()
    {
        var gehoert = new HashSet<WachtBoden>();
        for (var abschnitt = 0; abschnitt < 3; abschnitt++)
        {
            foreach (var plan in Enumerable.Range(1, 9).SelectMany(n => WachtGenerator.Dungeon(7, abschnitt, n, Bausteine).Raeume))
            {
                var r = WachtRaum.AusPlan(plan, 0);
                foreach (var d in plan.Dinge.Where(d => d.Art is "gras" or "schutt"))
                {
                    var b = WachtKlang.Boden(r, WachtRaum.Mitte(d.I, d.J));
                    Assert.Equal(d.Art == "gras" ? WachtBoden.Gras : WachtBoden.Geroell, b);
                    gehoert.Add(b);
                }
                foreach (var (i, j) in plan.Hoch.Where(z => !plan.Treppe.Contains(z) && !plan.Dinge.Any(d => Math.Abs(d.I - z.Item1) < 2 && Math.Abs(d.J - z.Item2) < 2))) { Assert.Equal(WachtBoden.Stein, WachtKlang.Boden(r, WachtRaum.Mitte(i, j))); }
                gehoert.Add(WachtKlang.Boden(r, new Vector2(-50, -50)));
            }
        }
        Assert.Equal(Enum.GetValues<WachtBoden>(), gehoert.Order());
    }

    // ---------- L8: neue Waffenarten nur ueber Daten ----------

    /// <summary>Dieselbe Datei wie im Spiel, dazu eine schwere Axt und eine Armbrust; die Zahlen dienen nur dieser Pruefung.</summary>
    private static WachtZahlen MitWaffen()
    {
        var json = JsonNode.Parse(Datei("wacht_zahlen.json"))!;
        var waffen = json["waffen"]!.AsObject();
        foreach (var (name, werte) in new[]
        {
            ("axt", """{ "schaden": 17, "alle": 0.8, "trifft_nach": 0.35, "reichweite": 1.1, "winkel": 55, "klang": { "schwung": ["a"], "treffer": ["b"] }, "wucht": { "ruck": 0.1, "halt": 0.08, "halt_tod": 0.13 } }"""),
            ("armbrust", """{ "schaden": 14, "alle": 1.1, "trifft_nach": 0.15, "reichweite": 7, "winkel": 10, "klang": { "schwung": ["c"], "treffer": ["d"] }, "wucht": { "ruck": 0.03, "halt": 0.03, "halt_tod": 0.06 }, "geschoss": { "tempo": 22, "weite": 9, "radius": 0.08 } }"""),
        }) { waffen[name] = JsonNode.Parse(werte); }
        return WachtZahlen.Lesen(json.ToJsonString());
    }

    private static WachtRaum Leer(float saeule, params float[][] gegner) => WachtRaum.Lesen(JsonSerializer.Serialize(new
    {
        name = "Leer", breite = 20, tiefe = 20, start = new[] { 10, 10 }, zeichen = new[] { 10, 10, 1 }, saeulen = saeule > 0 ? new object[] { new { ort = new[] { saeule, 10 }, hoch = 3 } } : [], feuer = Array.Empty<object>(), kerzen = Array.Empty<object>(),
        dinge = Array.Empty<object>(), boegen_hinten = Array.Empty<object>(), boegen_links = Array.Empty<object>(), tor = new[] { 1, 10 }, gruppen = gegner.Select(g => new[] { g }).ToArray(), nachschub_pause = 1000, nachschub = new[] { 1 },
    }));

    private static (WachtWelt Welt, Func<int, List<(int Takt, WachtEreignis Was)>> Lauf) Kampf(string? waffe, float saeule, params float[][] gegner)
    {
        var besitz = new WachtBesitz();
        if (waffe is not null) { Assert.True(besitz.Aufnehmen(new WachtFund(WachtPlatz.Waffe, 0, 5, null, waffe))); Assert.True(besitz.Anlegen(0)); }
        var w = new WachtWelt(MitWaffen(), Leer(saeule, gegner), new Gerade(), 1, besitz: besitz);
        return (w, takte =>
        {
            var alle = new List<(int, WachtEreignis)>();
            for (var i = 0; i < takte; i++)
            {
                w.Schritt(new WachtEingabe(Richtung: Vector2.UnitX, Schlag: i == 0));
                alle.AddRange(w.Ereignisse.Select(e => (i, e)));
            }
            return alle;
        });
    }

    [Theory]
    [InlineData(null, 10, 0.17f)]
    [InlineData("axt", 17, 0.35f)]
    public void Nahkampf_SchadenUndTakt_KommenAusDenDaten(string? waffe, int schaden, float nach)
    {
        var (w, lauf) = Kampf(waffe, 0, [11.2f, 10]);
        var treffer = Assert.Single(lauf(45), x => x.Was.Art == WachtArt.Treffer);
        Assert.Equal(schaden, treffer.Was.Wert);
        Assert.InRange(treffer.Takt * WachtWelt.Takt, nach - 0.02f, nach + 0.03f);
        Assert.Empty(w.Geschosse);
    }

    [Fact]
    public void Armbrust_TrifftNurDenErstenInDerBahn_UndNieDurchEineSaeule()
    {
        var (w, lauf) = Kampf("armbrust", 0, [14, 10], [16, 10]);
        var t = Assert.Single(lauf(60), x => x.Was.Art == WachtArt.Treffer);
        Assert.Equal((14, w.Gegner.MinBy(g => g.Nr)!.Nr), (t.Was.Wert, t.Was.Nr));
        // 0,15 s ausholen, dann rund 3,5 m mit 22 m/s
        Assert.InRange(t.Takt * WachtWelt.Takt, 0.25f, 0.40f);
        Assert.Empty(w.Geschosse);

        var (w2, lauf2) = Kampf("armbrust", 12, [15, 10]);
        Assert.DoesNotContain(lauf2(60), x => x.Was.Art == WachtArt.Treffer);
        Assert.Empty(w2.Geschosse);
    }

    /// <summary>Klick auf einen fernen Gegner: mit dem Schwert laeuft er hin, mit der Armbrust schiesst er von dort, wo er steht.</summary>
    [Fact]
    public void KlickAufFernenGegner_ArmbrustBleibtStehen_SchwertLaeuftHin()
    {
        float Weg(string? waffe)
        {
            var (w, _) = Kampf(waffe, 0, [16, 10]);
            for (var i = 0; i < 20; i++) { w.Schritt(new WachtEingabe(Zeiger: new Vector2(16, 10), Gegner: w.Gegner[0].Nr, Klick: i == 0, Halten: true)); }
            return Vector2.Distance(w.Ort, new Vector2(10, 10));
        }
        Assert.True(Weg("armbrust") < 0.01f);
        Assert.True(Weg(null) > 1);
    }
}
