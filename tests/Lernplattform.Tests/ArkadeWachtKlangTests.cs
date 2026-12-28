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
        Assert.All(Enum.GetNames<WachtBoden>().Select(b => "schritt_" + b).Concat(Enum.GetNames<WachtGewicht>().Select(g => "ruestung_" + g)).SelectMany(n => Enumerable.Range(1, 5).Select(k => $"{n.ToLowerInvariant()}_{k}")), n => Assert.True(Ton(n), n));
        Assert.All(Zahlen.Waffen.Values.SelectMany(w => w.Klang.Schwung.Concat(w.Klang.Treffer)), n => Assert.True(Ton(n), n));
        Assert.All(Zahlen.Waffen.Values, w => Assert.True(w.Klang.Schwung.Length > 0 && w.Klang.Treffer.Length > 0));
    }

    /// <summary>
    /// Nico 28.12.2026: Schritte klangen "wie auf Glas". Glas und Glocke sind einzelne Toene, die stehen bleiben: kein Schritt darf mehr als fuenf Prozent seiner
    /// Schallenergie in solchen Linien ueber 600 Hz haben (die alten hatten bis 77). Gegenprobe: zwei kurze Sinustoene fallen durch.
    /// </summary>
    [Fact]
    public void SchritteUndRuestung_KlirrenNicht()
    {
        var dateien = Directory.GetFiles(Path.Combine(Ordner, "ton", "wacht"), "*.wav").Where(f => Path.GetFileName(f).StartsWith("schritt_", StringComparison.Ordinal) || Path.GetFileName(f).StartsWith("ruestung_", StringComparison.Ordinal)).ToList();
        Assert.Equal(40, dateien.Count);
        Assert.All(dateien, f =>
        {
            var b = File.ReadAllBytes(f);
            Assert.Equal((1, 44100, 16), (BitConverter.ToInt16(b, 22), BitConverter.ToInt32(b, 24), BitConverter.ToInt16(b, 34)));
            var k = Klirren([.. Enumerable.Range(0, (b.Length - 44) / 2).Select(i => BitConverter.ToInt16(b, 44 + (2 * i)) / 32768.0)]);
            Assert.True(k < 0.05, $"{Path.GetFileName(f)} klirrt: {k:0.00}");
        });
        Assert.True(Klirren([.. Enumerable.Range(0, 8000).Select(i => (Math.Sin(i * 0.33) + Math.Sin(i * 0.47)) * Math.Exp(-i / 1500.0))]) > 0.5);
    }

    /// <summary>Wie <c>klirr</c> in <c>mische_schritte.py</c>: Fenster von 2048 Werten, eine Linie ragt zwoelffach ueber den Median ihrer Nachbarn.</summary>
    private static double Klirren(double[] ton)
    {
        const int N = 2048;
        var (linien, alles) = (0.0, 0.0);
        for (var ab = 0; ab < ton.Length; ab += N / 4)
        {
            var x = new Complex[N];
            for (var i = 0; i < N && ab + i < ton.Length; i++) { x[i] = ton[ab + i] * (0.5 - (0.5 * Math.Cos(2 * Math.PI * i / (N - 1)))); }
            var s = Spektrum(x).Take((N / 2) + 1).Select(c => (c.Real * c.Real) + (c.Imaginary * c.Imaginary)).ToArray();
            for (var k = 0; k < s.Length; k++)
            {
                alles += s[k];
                if (k * 44100.0 / N <= 600) { continue; }
                var nah = s[Math.Max(0, k - 12)..Math.Min(s.Length, k + 13)];
                Array.Sort(nah);
                if (s[k] > 12 * nah[nah.Length / 2]) { linien += s[k]; }
            }
        }
        return linien / alles;
    }

    private static Complex[] Spektrum(Complex[] x)
    {
        if (x.Length == 1) { return x; }
        var (g, u) = (Spektrum([.. x.Where((_, i) => i % 2 == 0)]), Spektrum([.. x.Where((_, i) => i % 2 == 1)]));
        var aus = new Complex[x.Length];
        for (var k = 0; k < g.Length; k++) { var t = Complex.FromPolarCoordinates(1, -2 * Math.PI * k / x.Length) * u[k]; (aus[k], aus[k + g.Length]) = (g[k] + t, g[k] - t); }
        return aus;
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
