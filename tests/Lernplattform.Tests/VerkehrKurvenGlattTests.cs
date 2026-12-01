using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Sammelliste 493 (Weisung P12-517): Bus und Autos ruckelten in Kurven. Ursache: gezeichnet wurde die Richtung des
/// Streckenstuecks, auf dem die Mitte gerade steht (<see cref="Verkehr.Auto.Lage(float)"/>); in Kurven aus vielen kurzen
/// Stuecken blieb sie einige Bilder stehen und sprang dann (am Wendebogen bis 30 Grad in einem Bild). Gezeichnet wird jetzt
/// <see cref="Verkehr.Auto.Blick(float)"/> (Achse Heck-Front). Geprueft je Fahrzeug der aktiven Stadt Bild fuer Bild bei 60
/// Bildern je Sekunde: die Drehung je Bild aendert sich von Bild zu Bild hoechstens um <see cref="SprungGrad"/> (neue Grenze),
/// der Ort ruckt nie weiter als ein Bild Fahrt; Gegenprobe: die alte Richtung bricht die Grenze. Ort, Weg und Halte bleiben
/// bei <c>Lage</c> (Fingerabdruecke und Fahrwege pruefen die bestehenden Tests).
/// </summary>
public sealed class VerkehrKurvenGlattTests
{
    /// <summary>Neue Grenze (Sammelliste 493): so viel Grad darf sich die Drehung je Bild von einem Bild zum naechsten aendern.</summary>
    private const float SprungGrad = 3f;

    private const int Bilder = 60;

    private static float Grad(Vector2 a, Vector2 b) => MathF.Abs(MathF.Atan2((a.X * b.Y) - (a.Y * b.X), Vector2.Dot(a, b))) * 180f / MathF.PI;

    private static Verkehr VerkehrDerStadt() => Verkehr.FuerSpieltag(SpielMitfahrtTests.StadtNachFassung(2).Szene, 1);

    /// <summary>Groesste Aenderung der Drehung je Bild von Bild zu Bild auf der ganzen Strecke.</summary>
    private static float GroessterSprung(Verkehr.Auto a, Func<float, Vector2> richtung)
    {
        var schritt = a.Tempo / Bilder;
        var vorher = richtung(0);
        float drehungVorher = 0, groesster = 0;
        for (var weg = schritt; weg < a.Laenge; weg += schritt)
        {
            var jetzt = richtung(weg);
            var drehung = Grad(vorher, jetzt);
            groesster = MathF.Max(groesster, MathF.Abs(drehung - drehungVorher));
            (vorher, drehungVorher) = (jetzt, drehung);
        }
        return groesster;
    }

    [Fact]
    public void BlickDrehtGlatt_AlleFahrzeuge()
    {
        var v = VerkehrDerStadt();
        Assert.Contains(v.Autos, a => a.Nummer >= Buslinie.ErsteNummer);
        foreach (var a in v.Autos)
        {
            var neu = GroessterSprung(a, a.Blick);
            Assert.True(neu <= SprungGrad, string.Create(CultureInfo.InvariantCulture, $"{a.Modell} (Strecke {a.Nummer}): Drehung springt um {neu:F2} Grad, Grenze {SprungGrad}"));
        }
    }

    [Fact]
    public void Gegenprobe_AlteRichtungSpringt()
    {
        var v = VerkehrDerStadt();
        Assert.All(v.Autos, a => Assert.True(GroessterSprung(a, w => a.Lage(w).Richtung) > SprungGrad, a.Modell));
    }

    [Fact]
    public void OrtBleibt_HoechstensEinBildFahrt()
    {
        foreach (var a in VerkehrDerStadt().Autos)
        {
            var schritt = a.Tempo / Bilder;
            var vorher = a.Lage(0).Ort;
            for (var weg = schritt; weg < a.Laenge; weg += schritt)
            {
                var jetzt = a.Lage(weg).Ort;
                Assert.True(Vector2.Distance(vorher, jetzt) <= schritt + 1e-4f, a.Modell);
                vorher = jetzt;
            }
        }
    }

    [Fact]
    public void Blick_GeradeGleichStueck_OffeneStreckeOhneSprungZumAnfang()
    {
        var offen = new Verkehr.Auto("car-taxi", [new Vector2(0, 0), new Vector2(10, 0), new Vector2(10, 10)], 0);
        Assert.False(offen.Geschlossen);
        // am Anfang und am Ende der offenen Strecke kein Blick zum anderen Ende
        Assert.True(Vector2.Distance(offen.Blick(0), Vector2.UnitX) < 1e-4f);
        Assert.True(Vector2.Distance(offen.Blick(offen.Laenge - 0.01f), Vector2.UnitY) < 1e-4f);
        // auf der Geraden gleich der Richtung des Stuecks
        Assert.True(Vector2.Distance(offen.Blick(5), offen.Lage(5).Richtung) < 1e-5f);
        // an der Ecke halb gedreht statt springend
        Assert.True(MathF.Abs(Grad(Vector2.UnitX, offen.Blick(10)) - 45f) < 0.5f);
    }

    /// <summary>
    /// Weisung P12-518 (Nico: „auch fuer die Eisenbahn wichtig“): die Wagen des Zugs stehen schon seit A 1.22.0 mit Front und
    /// Ende auf dem Gleis (<see cref="Zugbahn.Lagen"/>, gleiches Prinzip wie <see cref="Verkehr.Auto.Blick(float)"/>). Geprueft
    /// auf dem ganzen Gleis bei 60, 120 und 144 Bildern je Sekunde mit Einfahrt-Tempo: jeder Wagen haelt dieselbe Grenze.
    /// </summary>
    [Theory]
    [InlineData(60)]
    [InlineData(120)]
    [InlineData(144)]
    public void Zug_WagenDrehenGlatt(int bilder)
    {
        var (spiel, _, _) = SpielZugszeneTests.AmBahnhof();
        var bahn = spiel.Szene.Zug!;
        var lagen = new Matrix4x4[bahn.Wagen.Count];
        var schritt = Verkehr.Tempo * 60 / bilder / 60;
        var vorher = new Vector2[lagen.Length];
        var drehungVorher = new float[lagen.Length];
        float groesster = 0, gesamt = 0;
        var erstes = true;
        for (var vorne = 0f; vorne < bahn.GleisLaenge + bahn.Laenge; vorne += schritt)
        {
            bahn.Lagen(spiel.Szene, vorne + 1e-4f, lagen);
            for (var k = 0; k < lagen.Length; k++)
            {
                var jetzt = Vector2.Normalize(new Vector2(lagen[k].M31, lagen[k].M33));
                if (!erstes)
                {
                    var drehung = Grad(vorher[k], jetzt);
                    gesamt += drehung;
                    groesster = MathF.Max(groesster, MathF.Abs(drehung - drehungVorher[k]));
                    drehungVorher[k] = drehung;
                }
                vorher[k] = jetzt;
            }
            erstes = false;
        }
        Assert.True(gesamt > 10f, "das Gleis hat keinen Bogen: die Pruefung waere leer");
        Assert.True(groesster <= SprungGrad, string.Create(CultureInfo.InvariantCulture, $"Zug: Drehung springt um {groesster:F2} Grad bei {bilder} Bildern"));
    }

    /// <summary>Weisung P12-518: Autos und Bus auch bei 120 und 144 Bildern je Sekunde (Tablet, schneller PC-Bildschirm).</summary>
    [Theory]
    [InlineData(120)]
    [InlineData(144)]
    public void BlickDrehtGlatt_SchnelleBildschirme(int bilder)
    {
        foreach (var a in VerkehrDerStadt().Autos)
        {
            var schritt = a.Tempo / bilder;
            var vorher = a.Blick(0);
            float drehungVorher = 0, groesster = 0;
            for (var weg = schritt; weg < a.Laenge; weg += schritt)
            {
                var jetzt = a.Blick(weg);
                var drehung = Grad(vorher, jetzt);
                groesster = MathF.Max(groesster, MathF.Abs(drehung - drehungVorher));
                (vorher, drehungVorher) = (jetzt, drehung);
            }
            Assert.True(groesster <= SprungGrad, a.Modell);
        }
    }
}
