using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.62.0 (Weisung P12-861 Schritt E2, B2P-30/B2P-31): Tempo und Teile der 3D-Spielfigur im Godot-Spiel (reine Logik), Koerper
/// und Kleidung im Aussehen, die einmalige Frage "Mann oder Frau?" fuer alte Spielstaende.
/// </summary>
public class FigurGangTests
{
    [Fact]
    public void Hoechsttempo_6ms_UndKernTempo_DraussenUndDrinnen()
    {
        // A 1.63.0 (Weisung P12-904/905): Joggen 6,0 m/s (bis A 1.62.x 3,0 m/s), Gehen bleibt, drinnen bleibt
        Assert.Equal(6.0f, FigurGang.HoechstMs);
        // Befund B2P-32a: der Kern geht draussen 3,5 E/s bei 0,2 E/m = 17,5 m/s, drinnen 3,5 / (1/0,6) = 2,1 m/s
        Assert.Equal(17.5f, FigurGang.KernMs(false), 3);
        Assert.Equal(2.1f, FigurGang.KernMs(true), 3);
        Assert.Equal(3.0 / 17.5, FigurGang.Faktor(3f, false), 5);
        // drinnen nie schneller als bisher (Faktor hoechstens 1)
        Assert.Equal(1.0, FigurGang.Faktor(3f, true), 5);
        Assert.Equal(0.98 / 2.1, FigurGang.Faktor(0.98f, true), 5);
        Assert.Equal(6.0 / 17.5, FigurGang.WegFaktor(false), 5);
        Assert.Equal(1.0, FigurGang.WegFaktor(true), 5);
    }

    [Theory]
    // Tasten gehen, mit Umschalttaste joggen (B2P-31 F4 = b); Stick stufenlos bis 6,0 m/s; unter der Totzone steht die Figur
    [InlineData(1f, 0f, false, 0.98f)]
    [InlineData(1f, 0f, true, 6.0f)]
    [InlineData(0f, 0.5f, false, 3.0f)]
    [InlineData(0f, 1f, false, 6.0f)]
    [InlineData(0f, 0.05f, false, 0f)]
    [InlineData(0f, 0f, true, 0f)]
    [InlineData(1f, 1f, false, 6.0f)]
    public void Wunschtempo_TastenUmschaltStick(float tasten, float stick, bool umschalt, float soll) =>
        Assert.Equal(soll, FigurGang.Wunsch(tasten, stick, umschalt, 0.98f), 4);

    [Fact]
    public void Tempo_AendertSichNurMitDerBeschleunigung()
    {
        Assert.Equal(0.3f + (FigurGang.Beschleunigung / 60f), FigurGang.Naeher(0.3f, 3f, 1f / 60f), 5);
        Assert.Equal(3f, FigurGang.Naeher(2.99f, 3f, 1f / 60f), 5);
        Assert.Equal(1f - (FigurGang.Beschleunigung / 60f), FigurGang.Naeher(1f, 0f, 1f / 60f), 5);
        Assert.Equal(1f, FigurGang.Naeher(1f, 1f, 1f / 60f));
    }

    [Theory]
    // bis zum Gehtempo Gehen (0), dazwischen stufenlos (B2P-31 F2 = a), bei 3,0 m/s 60 % Joggen / 40 % Gehen (P12-885, Nico 34a
    // F1 = b), beim eigenen Tempo des Joggens (hier 5,45 m/s) ganz Joggen (1), beim eigenen Tempo des Rennens (8,4 m/s) Rennen (2),
    // darueber 2 (A 1.63.0, P12-902 Punkt 2b)
    [InlineData(0f, 0f)]
    [InlineData(0.98f, 0f)]
    [InlineData(1.99f, 0.3f)]
    [InlineData(3f, 0.6f)]
    [InlineData(5.45f, 1f)]
    [InlineData(6f, 1.186f)]
    [InlineData(8.4f, 2f)]
    [InlineData(10f, 2f)]
    public void Mischung_GehenJoggenRennen(float ms, float soll) => Assert.Equal(soll, FigurGang.Mischung(ms, 0.98f, 5.45f, 8.4f), 3);

    /// <summary>
    /// A 1.63.0 (P12-900 Punkt 2): der Schluessel der Spielfigur wird nur neu gerechnet, wenn sich das Aussehen aendert (vorher je
    /// Bild rund 10 KB neuer Speicher). Gegenprobe: an derselben Stelle geaendert (Kleiderschrank) gibt den neuen Schluessel.
    /// </summary>
    [Fact]
    public void SchluesselMerker_NurBeiAenderungNeu_OhneSpeicherJeBild()
    {
        var aus = Aussehen.Normalisieren(new PyObjekt { { "haut", "mittel" }, { "frisur", "lang" }, { "haarfarbe", "schwarz" }, { "oberteil", "orange" }, { "kreis", "cyan" } });
        var m = new FigurWahl.SchluesselMerker();
        var s1 = m.Schluessel(aus);
        Assert.Equal(FigurWahl.Schluessel(aus), s1);
        var vorher = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) { Assert.Same(s1, m.Schluessel(aus)); }
        Assert.True(GC.GetAllocatedBytesForCurrentThread() - vorher < 1000, "Speicher je Aufruf");
        Assert.Equal(1, m.Gerechnet);
        Py.Setzen(aus, "kleidung", "ranger");
        var s2 = m.Schluessel(aus);
        Assert.NotEqual(s1, s2);
        Assert.Equal(FigurWahl.Schluessel(aus), s2);
        Assert.Equal(2, m.Gerechnet);
        Assert.Equal(FigurWahl.Schluessel(null), m.Schluessel(null));
        Assert.Equal(3, m.Gerechnet);
        m.Schluessel(null);
        Assert.Equal(3, m.Gerechnet);
    }

    /// <summary>
    /// A 1.65.0 (Fund der Pruefbilder, P12-931): dasselbe Outfit in anderer Farbe gibt einen anderen Schluessel, sonst wird die Figur
    /// nicht neu eingefaerbt. Gegenprobe: gleiche Farben in anderer Reihenfolge = gleicher Schluessel; der Merker erkennt auch eine
    /// an derselben Stelle umgefaerbte Farbliste.
    /// </summary>
    [Fact]
    public void Schluessel_OutfitFarbe_GibtNeueFigur()
    {
        PyObjekt Mit(params (string G, string F)[] farben)
        {
            var a = Aussehen.Normalisieren(new PyObjekt { { "haut", "mittel" }, { "frisur", "lang" }, { "haarfarbe", "schwarz" }, { "oberteil", "orange" }, { "kreis", "cyan" } });
            Py.Setzen(a, "koerper", "mann");
            var f = new PyObjekt();
            foreach (var (g, w) in farben) { f.Add(g, w); }
            a.Add(Aussehen.KleidungsfarbenTeil, f);
            return a;
        }
        var rot = Mit(("oberteil", "#b03030"), ("hose", "#203080"));
        var gruen = Mit(("oberteil", "#30a040"), ("hose", "#203080"));
        Assert.NotEqual(FigurWahl.Schluessel(rot), FigurWahl.Schluessel(gruen));
        Assert.Equal(FigurWahl.Schluessel(rot), FigurWahl.Schluessel(Mit(("hose", "#203080"), ("oberteil", "#b03030"))));
        Assert.NotEqual(FigurWahl.Schluessel(rot), FigurWahl.Schluessel(Mit()));

        var m = new FigurWahl.SchluesselMerker();
        var s1 = m.Schluessel(rot);
        var liste = (PyObjekt)rot[Aussehen.KleidungsfarbenTeil]!;
        liste[0] = new KeyValuePair<string, object?>("oberteil", "#30a040");
        var s2 = m.Schluessel(rot);
        Assert.NotEqual(s1, s2);
        Assert.Equal(FigurWahl.Schluessel(gruen), s2);
        Assert.Same(s2, m.Schluessel(rot));
        Assert.Equal(2, m.Gerechnet);
    }

    [Fact]
    public void FigurWahl_OffenZeigtMann_TeileAusDemAussehen()
    {
        var alt = new PyObjekt { { "haut", "mittel" }, { "frisur", "lang" }, { "haarfarbe", "schwarz" }, { "oberteil", "orange" }, { "kreis", "cyan" } };
        Assert.True(FigurWahl.KoerperOffen(alt));
        Assert.Equal("mann", FigurWahl.Koerper(alt));
        Assert.Equal("alltag", FigurWahl.Kleidung(alt));
        Assert.Equal("mann", FigurWahl.Koerper(null));
        var frau = Aussehen.Normalisieren(alt);
        Py.Setzen(frau, "koerper", "frau");
        Py.Setzen(frau, "kleidung", "ranger");
        Assert.False(FigurWahl.KoerperOffen(frau));
        Assert.Equal("frau", FigurWahl.Koerper(frau));
        Assert.Equal("ranger", FigurWahl.Kleidung(frau));
        Assert.NotEqual(FigurWahl.Schluessel(alt), FigurWahl.Schluessel(frau));
        Assert.Equal(FigurWahl.Schluessel(alt), FigurWahl.Schluessel(Aussehen.Normalisieren(alt)));
    }

    [Fact]
    public void Aussehen_KoerperUndKleidung_NurWennNichtErsteWahl()
    {
        Assert.Equal(["offen", "mann", "frau"], Aussehen.WahlFuer("koerper").Select(w => w.Kennung));
        Assert.Equal(["alltag", "peasant", "ranger"], Aussehen.WahlFuer("kleidung").Select(w => w.Kennung));
        var a = Aussehen.Normalisieren(new PyObjekt { { "koerper", "frau" }, { "kleidung", "peasant" } });
        Assert.Equal("frau", a["koerper"]);
        Assert.Equal("peasant", a["kleidung"]);
        // erste Wahl und Unbekanntes stehen nicht im Spielstand (alte Staende bleiben byte-gleich)
        var b = Aussehen.Normalisieren(new PyObjekt { { "koerper", "offen" }, { "kleidung", "zirkus" } });
        Assert.DoesNotContain(b, kv => kv.Key is "koerper" or "kleidung");
        // A 1.64.0 (Weisung P12-919 Punkt 5): die Outfits aus dem Kaufhaus (z. B. Anzug) sind jetzt bekannte Kleidung und bleiben stehen
        Assert.Equal("anzug", Aussehen.Normalisieren(new PyObjekt { { "koerper", "mann" }, { "kleidung", "anzug" } })["kleidung"]);
    }

    [Fact]
    public void KoerperWaehlen_EinmalFuerAlteStaende_DannFest()
    {
        var spiel = SpielHaltungBedienungTests.NeuesSpiel();
        var vorher = Aussehen.Normalisieren(spiel.Stand.Profil!["aussehen"]);
        Assert.Equal("offen", Aussehen.Wert(vorher, "koerper"));
        Assert.Throws<ArgumentException>(() => spiel.KoerperWaehlen("offen"));
        spiel.KoerperWaehlen("frau");
        var nachher = Aussehen.Normalisieren(spiel.Stand.Profil!["aussehen"]);
        Assert.Equal("frau", nachher["koerper"]);
        // alles andere bleibt
        foreach (var teil in vorher.Select(kv => kv.Key))
        {
            Assert.True(Py.Gleich(vorher[teil], nachher[teil]), teil);
        }
        Assert.Equal("Nico", spiel.Stand.Profil!["name"]);
        var e = Assert.Throws<SpielFehler>(() => spiel.KoerperWaehlen("mann"));
        Assert.Equal(Charakter.KoerperSchonGewaehlt, e.Message);
    }

    [Fact]
    public void Koerper_AmKleiderschrankGesperrt_KleidungNicht()
    {
        Assert.Equal("koerper", Charakter.GesperrteTeile[0]);
        Assert.Equal("bart", Charakter.GesperrteTeile[^1]);
        Assert.DoesNotContain("kleidung", Charakter.GesperrteTeile);
    }

    [Fact]
    public void Kern_TempoFaktor_VorgabeEins_UndWegMalFaktor()
    {
        double Weg(double faktor)
        {
            var s = SpielHaltungBedienungTests.ZuHause(SpielHaltungBedienungTests.NeuesSpiel());
            Assert.Equal(1.0, s.TempoFaktor);
            Assert.Equal(1f, s.GroesseFaktor);
            s.TempoFaktor = faktor;
            var (x, z) = (s.FigurX, s.FigurZ);
            // in kleinen Schritten (ein Bild 1/60 s), kurzer Weg im Raum
            for (var i = 0; i < 6; i++)
            {
                s.FreiGehen(0, 1, 1.0 / 60);
            }
            return Math.Sqrt(Math.Pow(s.FigurX - x, 2) + Math.Pow(s.FigurZ - z, 2));
        }
        var voll = Weg(1.0);
        Assert.True(voll > 0.05, voll.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(voll / 2, Weg(0.5), 3);
    }
}
