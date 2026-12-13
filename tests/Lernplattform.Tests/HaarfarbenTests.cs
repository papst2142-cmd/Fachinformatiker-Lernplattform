using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.62.0 (Weisungen P12-877, P12-878, P12-880, Nico 12.12.2026): Haarfarbe frei aus dem ganzen Spektrum (auch Lila und Gruen),
/// natuerliche Vorwahl, Speichern und Laden der Farbe, alte Spielstaende unveraendert, am Kleiderschrank gesperrt
/// (SpielCharakterTests), Leute in der Stadt nur natuerliche Farben.
/// </summary>
public sealed class HaarfarbenTests
{
    private const string Lila = "#9b30ff";
    private const string Gruen = "#2fbf4a";

    private static PyObjekt Figur() => new() { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } };

    [Fact]
    public void Natuerlich_EnthaeltDieFuenfDerWahl_UndWeiss()
    {
        foreach (var (kennung, hex) in Haarfarben.Wahl)
        {
            Assert.Contains(Haarfarben.Natuerlich, n => n.Hex == hex && n.Wahl == kennung);
        }
        Assert.Equal(["Schwarz", "Dunkelbraun", "Braun", "Hellbraun", "Dunkelblond", "Blond", "Rot", "Grau", "Weiß"], Haarfarben.Natuerlich.Select(n => n.Name));
        Assert.All(Haarfarben.Natuerlich, n => Assert.True(Haarfarben.Wahl.ContainsKey(n.Wahl)));
        Assert.Equal(Haarfarben.Wahl.Keys.Order(StringComparer.Ordinal), Aussehen.WahlFuer("haarfarbe").Select(w => w.Kennung).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Hsl_HinUndZurueck_HoechstensZweiStufen()
    {
        foreach (var hex in Haarfarben.Natuerlich.Select(n => n.Hex).Append(Lila).Append(Gruen))
        {
            var (h, s, l) = Haarfarben.Hsl(hex);
            var (r1, g1, b1) = Haarfarben.Rgb(hex);
            var (r2, g2, b2) = Haarfarben.Rgb(Haarfarben.Hex(h, s, l));
            Assert.True(Math.Abs(r1 - r2) <= 3 && Math.Abs(g1 - g2) <= 3 && Math.Abs(b1 - b2) <= 3, $"{hex} -> {h}/{s}/{l}");
        }
        Assert.Equal("#ff0000", Haarfarben.Hex(0, 100, 50));
        Assert.Equal("#00ff00", Haarfarben.Hex(120, 100, 50));
        Assert.Equal("#0000ff", Haarfarben.Hex(240, 100, 50));
        Assert.Equal((270, 100, 50), Haarfarben.Hsl("#7f00ff"));
    }

    /// <summary>
    /// Das ganze Spektrum woertlich (P12-881 Fund 4): Farbton als Schieber 0..359 in Stufen zu 1 Grad (auch von Schwarz aus),
    /// Saettigung und Helligkeit 0..100 ebenso fein; jede Stufe gibt ihre eigene Farbe, und die Farbe liest sich wieder als
    /// dieselbe Stufe (hoechstens 1 daneben, Rundung auf 8 Bit), so springt der Schieber nach dem Loslassen nicht.
    /// </summary>
    [Theory]
    [InlineData("#2B2233")]
    [InlineData("#9b30ff")]
    [InlineData("#E8C872")]
    public void Spur_GanzesSpektrum_JedeStufe(string von)
    {
        var spur = Haarfarben.Spur("h", von);
        Assert.Equal(Enumerable.Range(0, 360), spur.Select(s => s.Wert));
        Assert.True(spur.Select(s => s.Hex).Distinct().Count() >= 340, "Farbtoene verschieden: " + spur.Select(s => s.Hex).Distinct().Count());
        Assert.All(spur, s => Assert.Equal(s.Hex, Haarfarben.Mit("h", von, s.Wert)));
        Assert.All(spur, s =>
        {
            var d = Math.Abs(Haarfarben.Hsl(s.Hex).H - s.Wert) % 360;
            Assert.True(Math.Min(d, 360 - d) <= 1, $"Farbton {s.Wert} -> {s.Hex} -> {Haarfarben.Hsl(s.Hex).H}");
        });
        foreach (var id in new[] { "s", "l" })
        {
            var r = Haarfarben.Spur(id, Lila);
            Assert.Equal(Enumerable.Range(0, 101), r.Select(s => s.Wert));
        }
        // Helligkeit 0 ist schwarz, 100 weiss
        var hell = Haarfarben.Spur("l", Lila);
        Assert.Equal("#000000", hell[0].Hex);
        Assert.Equal("#ffffff", hell[^1].Hex);
        Assert.Throws<ArgumentOutOfRangeException>(() => Haarfarben.Spur("x", Lila));
    }

    /// <summary>Freie Farbe nur mit gueltigem Wert; ohne Eintrag gilt die Farbe der Wahl (alte Staende unveraendert).</summary>
    [Fact]
    public void Normalisieren_NurGueltigeFreieFarbe_AlteStaendeGleich()
    {
        var alt = Aussehen.Normalisieren(Figur());
        Assert.Null(alt[Haarfarben.Teil]);
        Assert.Equal("#6B4226", Haarfarben.Von(alt));
        foreach (var falsch in new object?[] { "lila", "#GG0000", "#9B30FF", "#9b30f", 7L, null })
        {
            var f = Figur();
            f.Add(Haarfarben.Teil, falsch);
            Assert.Null(Aussehen.Normalisieren(f)[Haarfarben.Teil]);
        }
        var frei = Figur();
        frei.Add(Haarfarben.Teil, Lila);
        Assert.Equal(Lila, Aussehen.Normalisieren(frei)[Haarfarben.Teil]);
        Assert.Equal(Lila.ToUpperInvariant(), Haarfarben.Von(Aussehen.Normalisieren(frei)));
        // Avatar der Tafel und Kapsel nehmen die freie Farbe, ohne sie wie bisher
        Assert.Contains(SpielBilder.Avatar(frei), t => t.Farbe == Lila.ToUpperInvariant());
        Assert.DoesNotContain(SpielBilder.Avatar(Figur()), t => t.Farbe == Lila.ToUpperInvariant());
        Assert.Equal(SpielBilder.Avatar(Figur()), SpielBilder.Avatar(alt));
    }

    /// <summary>Setzen: eine der fuenf Farben der Wahl schreibt keinen freien Wert (Zeilen wie bisher), andere schon.</summary>
    [Fact]
    public void Setzen_FuenfOhneFreienWert_SonstMit()
    {
        var a = Aussehen.Normalisieren(Figur());
        Haarfarben.Setzen(a, Lila.ToUpperInvariant(), Haarfarben.NaechsteWahl(Lila));
        Assert.Equal(Lila, a[Haarfarben.Teil]);
        Haarfarben.Setzen(a, "#E8C872", "blond");
        Assert.Null(a[Haarfarben.Teil]);
        Assert.Equal("blond", a["haarfarbe"]);
        var weiss = Haarfarben.Natuerlich.Single(n => n.Name == "Weiß");
        Haarfarben.Setzen(a, weiss.Hex, weiss.Wahl);
        Assert.Equal("grau", a["haarfarbe"]);
        Assert.Equal(weiss.Hex.ToLowerInvariant(), a[Haarfarben.Teil]);
    }

    /// <summary>Speichern und Laden: die freie Farbe steht nach dem Neustart im Spielstand (Lila, Gruen), Braun ohne Eintrag.</summary>
    [Theory]
    [InlineData(Lila)]
    [InlineData(Gruen)]
    [InlineData(null)]
    public void SpeichernUndLaden_FreieFarbeBleibt(string? farbe)
    {
        using var ordner = new TempOrdner();
        var g = SpielGrundlage.Laden(p => File.Exists(Path.Combine(Pfade.Wurzel, p)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, p)) : null);
        var a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", g, sperre: Vorgaenge.Sperren);
        a.Verwaltung.NeuerLauf(1);
        var figur = Figur();
        if (farbe is not null)
        {
            Haarfarben.Setzen(figur, farbe, Haarfarben.NaechsteWahl(farbe));
        }
        a.Verwaltung.Ablauf!.Profil("Haar", figur, Ereignisse.Normal);
        a.Beenden();
        var k = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", g, sperre: Vorgaenge.Sperren);
        var geladen = Aussehen.Normalisieren(k.Verwaltung.Ablauf!.Stand.Profil!["aussehen"]);
        k.Beenden();
        Assert.Equal(farbe, geladen[Haarfarben.Teil]);
        Assert.Equal((farbe ?? "#6B4226").ToUpperInvariant(), Haarfarben.Von(geladen));
    }

    /// <summary>P12-878: Leute in der Stadt nur natuerliche Haarfarben, auch wenn ihr Aussehen eine freie Farbe nennt.</summary>
    [Fact]
    public void Leute_NurNatuerlicheFarben()
    {
        var natuerlich = Haarfarben.Natuerlich.Select(n => n.Hex).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < 500; i++)
        {
            Assert.Contains(Haarfarben.Von(LeuteWahl.Aussehen(null, "person:" + i)), natuerlich);
        }
        var bunt = Figur();
        bunt.Add(Haarfarben.Teil, Lila);
        var leute = LeuteWahl.Aussehen(bunt, "person:1");
        Assert.Null(leute[Haarfarben.Teil]);
        Assert.Contains(Haarfarben.Von(leute), natuerlich);
        // Gegenprobe: ohne die Regel waere die Farbe bunt
        Assert.DoesNotContain(Haarfarben.Von(Aussehen.Normalisieren(bunt)), natuerlich);
    }
}
