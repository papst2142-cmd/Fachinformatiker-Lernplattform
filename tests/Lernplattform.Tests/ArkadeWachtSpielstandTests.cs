using System.Numerics;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.Tests;

/// <summary>Nico 28.12.2026: weiterspielen, wo man war; jeden erreichten Dungeon waehlen; „Befreien“ aus der Pause.</summary>
public sealed class ArkadeWachtSpielstandTests
{
    private static string Datei(string name) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "daten", name));

    private static readonly WachtZahlen Zahlen = WachtZahlen.Lesen(Datei("wacht_zahlen.json"));

    private static WachtBesitz Voll()
    {
        var (b, z) = (new WachtBesitz(new(2, 1, 0)), WachtZufall.Aus(5, 5));
        b.Betreten(1);
        for (var i = 0; i < 5; i++) { b.Aufnehmen(WachtBeute.Fund(z, 15)); }
        b.Anlegen(0);
        b.Anlegen(1);
        b.SteinDazu(WachtStein.Mittel, 4);
        b.SteinDazu(WachtStein.Strahlend, 2);
        b.Einsetzen(WachtStein.Strahlend, true);
        b.Einsetzen(WachtStein.Mittel, false);
        b.AscheDazu(500);
        return b;
    }

    private static WachtLaufstand Stand(int abschnitt = 1, int nummer = 6) => new(4711, abschnitt, nummer, 3, 1, [0, 2], [0, 2, 3], new() { [2] = 0, [3] = 4 }, new() { [2] = [5, 7] }, 61.25, 83, 6, 212,
        Voll().Merken(), ["k1_01", "k2_03"]);

    [Fact]
    public void Stand_KommtGenauSoZurueck()
    {
        var s = WachtSpielstand.Leer.Mit(Stand(0, 1), true).Mit(Stand(), true);
        var zurueck = WachtSpielstand.Lesen(s.Schreiben());
        Assert.Equal(s.Schreiben(), zurueck.Schreiben());
        Assert.Equal(["1_01", "2_06"], zurueck.Anfaenge.Keys.Order());
        Assert.True(zurueck.Erreicht("2_06") && !zurueck.Erreicht("2_07"));
        var (vorher, b) = (Voll(), WachtBesitz.Aus(zurueck.Jetzt!.Besitz, new(0, 0, 0)));
        Assert.Equal((vorher.MehrSchaden, vorher.MehrHeilung, vorher.MehrLeben, vorher.Schutz, vorher.Asche, vorher.Waffenart, vorher.Abschnitt), (b.MehrSchaden, b.MehrHeilung, b.MehrLeben, b.Schutz, b.Asche, b.Waffenart, b.Abschnitt));
        Assert.Equal(vorher.Fach, b.Fach);
        // der Anfang eines Dungeons weiss nichts mehr von seinen Raeumen, wohl aber vom Besitz
        var a = zurueck.Anfaenge["2_06"];
        Assert.True(a is { Raum: -1, Sekunden: 0, Erledigt.Count: 0, Geraeumt.Length: 0 } && a.Besitz.Asche == 500);
    }

    [Fact]
    public void Staerkung_BleibtImmer_UndIstBezahlt()
    {
        var b = WachtBesitz.Aus(Voll().Merken(), new(4, 0, 1));
        Assert.Equal(new WachtStaerkung(4, 1, 1), b.Staerkung);
        Assert.Equal(500 - WachtBesitz.Preis(2) - WachtBesitz.Preis(3) - WachtBesitz.Preis(0), b.Asche);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("{\"Fassung\":1}")]
    [InlineData("{\"Fassung\":1,\"Anfaenge\":{\"1_01\":null}}")]
    [InlineData("{\"Fassung\":1,\"Jetzt\":{\"Startzahl\":3},\"Anfaenge\":{}}")]
    public void KaputterStand_IstKeiner(string? json)
    {
        var s = WachtSpielstand.Lesen(json);
        Assert.True(s is { Jetzt: null, Anfaenge.Count: 0, Fremd: false });
    }

    [Fact]
    public void NeuererStand_WirdNieUeberschrieben() => Assert.True(WachtSpielstand.Lesen("{\"Fassung\":2,\"Anders\":[1]}").Fremd);

    /// <summary>Befreien: von ueberall im Raum steht der Held danach frei hinter einer Tuer und kann gehen; mit Gegnern dort, wo sie am weitesten weg sind.</summary>
    [Fact]
    public void Befreien_StehtFreiHinterEinerTuer()
    {
        var bausteine = WachtBausteine.Lesen(Datei("wacht_bausteine.json"));
        for (var s = 1; s <= 60; s++)
        {
            var plan = WachtGenerator.Raum(s, WachtRaumArt.Haupt, 5, [WachtSeite.S, WachtSeite.N, WachtSeite.O], bausteine);
            var r = WachtRaum.AusPlan(plan, 0);
            var w = new WachtWelt(Zahlen, r, new Gerade(), s);
            // mitten in eine Saeule oder Mauer gesteckt
            w.HinstellenFuerProbe(r.Saeulen.Length > 0 ? WachtRaum.Punkt(r.Saeulen[0].Ort) : Vector2.Zero);
            w.Befreien();
            Assert.Contains(plan.Tueren, t => Vector2.Distance(WachtRaum.HinterDerTuer(t), w.Ort) < 1e-3f);
            Assert.True(r.Frei(w.Ort, Zahlen.Held.Radius));
            if (w.Gegner.Count > 0)
            {
                float Weit(Vector2 p) => w.Gegner.Min(g => Vector2.Distance(p, g.Ort));
                Assert.True(plan.Tueren.Where(t => r.Frei(WachtRaum.HinterDerTuer(t), Zahlen.Held.Radius)).All(t => Weit(WachtRaum.HinterDerTuer(t)) <= Weit(w.Ort) + 1e-3f));
            }
        }
    }

    private sealed class Gerade : IWachtWege
    {
        public IReadOnlyList<Vector2> Weg(Vector2 von, Vector2 nach) => [nach];
    }
}
