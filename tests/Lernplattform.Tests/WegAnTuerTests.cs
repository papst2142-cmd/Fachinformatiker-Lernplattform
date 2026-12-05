using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.50.0 (Weisungen P12-592, P12-593, P12-594 Nico 4a): an jeder Tuer liegt das Wegende auf Bodenhoehe an der
/// Unterkante des Sockels; kein Teil des Wegs liegt im letzten Stueck vor der Tuer sichtbar ueber dem Boden. Gemessen an der
/// gebauten Szene (Netz der Stadt, Sommer und Winter), an jeder Tuer mit Weg in einem neuen Spielstand und mit allen Orten.
/// </summary>
public class WegAnTuerTests
{
    /// <summary>
    /// Abnahmesatz P12-364 (Weg an der Tuer am Boden): bis A 1.50.0 hoechstens 0,01 bei einem Weg 0,003 ueber dem Boden. Weisung P12-627
    /// (kein Flackern): der Weg liegt jetzt eine Schicht (0,012) ueber dem Boden, also 0,009 hoeher; die Grenze steigt um genau diese
    /// 0,009, der Anstieg im letzten Stueck vor der Tuer darf nicht groesser werden als vorher.
    /// </summary>
    private const float UeberBodenHoechstens = 0.01f + (StadtSzene.Hoehe.WegTuer - 0.004f);

    /// <summary>
    /// Letztes Stueck vor der Tuer: Ecken des Wegs vom Tuerstueck hinter der Wand bis eine halbe Wegbreite hinter den Tuerpunkt
    /// (Anfang des Wegs), seitlich bis eine halbe Wegbreite neben der Tuermitte; 0,01 Zugabe fuer Eckpunkte genau auf der Grenze.
    /// </summary>
    private const float Naehe = (StadtSzene.WegBreite / 2) + 0.01f;

    private const float Boden = 0.001f;

    private static GrafikBibliothek Grafik => SpielGrafikTests.Bibliothek.Value;

    private static byte[]? Lesen(string p) => File.Exists(Path.Combine(Pfade.Wurzel, p)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, p)) : null;

    /// <summary>Stadt 1 in der aktiven Fassung (wie das Spiel; heute Fassung 2 von Nico).</summary>
    private static readonly Lazy<StadtFassung> Aktiv = new(() => AktiveFassung.Laden(Lesen));

    private static Stadt NeueStadt() => Aktiv.Value.StadtFuer(Aktiv.Value.MitKarte(SpielInhaltTests.Inhalt));

    private static Spielstand Neu()
    {
        var ablauf = new Spielablauf(SpielInhaltTests.Inhalt);
        ablauf.Profil("Probe", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
        return ablauf.Stand;
    }

    private static Spielstand Spaet()
    {
        var stand = Neu();
        stand.TageFertig = 200;
        stand.Firma = new PyObjekt { { "stufe", 5L }, { "name", "Probe" }, { "tag", 1L } };
        stand.Zweigstelle = new PyObjekt { { "stufe", 1L } };
        return stand;
    }

    /// <summary>Hoechste Hoehe der Weg-Ecken nahe jeder Tuer (nur Tueren, an denen ein Weg liegt).</summary>
    private static Dictionary<string, float> HoehenAnTueren(Spielstand? stand, Jahreszeit j, Stadt? stadt = null)
    {
        var szene = StadtSzene.Bauen(stadt ?? NeueStadt(), stand, Grafik, jahreszeit: j);
        var netz = szene.NetzBauen();
        var wegFarbe = StadtSzene.BodenTexturen[1].Farbe;
        var ergebnis = new Dictionary<string, float>();
        foreach (var tuer in szene.Tueren)
        {
            var hoechste = float.MinValue;
            for (var e = 0; e < netz.AnzahlEcken; e++)
            {
                var p = netz.Ort(e);
                // Lage zur Tuer: vor (+) bzw. hinter (-) der Wand laengs Aussen, seitlich quer dazu
                var r = new Vector2(p.X, p.Z) - tuer.Mitte;
                var vor = Vector2.Dot(r, tuer.Aussen);
                var seitlich = MathF.Abs(Vector2.Dot(r, new Vector2(-tuer.Aussen.Y, tuer.Aussen.X)));
                // vor der Wand bis zum Tuerpunkt (Anfang des Wegs) und eine halbe Wegbreite darueber hinaus: dort liegt der Weg flach
                var bisAnfang = MathF.Max(0, Vector2.Dot(tuer.WegAnfang - tuer.Mitte, tuer.Aussen));
                if (vor > bisAnfang + Naehe || vor < -Naehe || seitlich > Naehe || p.Y > 0.2f)
                {
                    continue;
                }
                // Farbe ohne Materialmarke (Pflaster)
                var (_, farbe) = Texturen.Lesen(netz.FarbeAn(e));
                if (Vector3.Distance(farbe, wegFarbe) < 0.004f)
                {
                    hoechste = MathF.Max(hoechste, p.Y);
                }
            }
            if (hoechste > float.MinValue)
            {
                ergebnis[tuer.Ort] = MathF.Max(ergebnis.GetValueOrDefault(tuer.Ort, float.MinValue), hoechste);
            }
        }
        return ergebnis;
    }

    /// <summary>
    /// Weisung P12-595: jede Tuer mit Weg in Stadt 1, auch an spaeter freigeschalteten Orten (Spielstand mit allen Orten: Tag 201,
    /// Firma Stufe 5 mit Filiale). Feste Liste der Tueren (in der Fertig-Meldung genannt); jede hat einen Weg.
    /// </summary>
    [Theory]
    [InlineData(false, Jahreszeit.Sommer)]
    [InlineData(true, Jahreszeit.Sommer)]
    [InlineData(false, Jahreszeit.Herbst)]
    public void WegLiegtAnJederTuerAmBoden(bool alleOrte, Jahreszeit j)
    {
        string[] soll = alleOrte
            ? ["amt", "bank", "betriebswerkstatt", "birkenhain", "bitweiche", "elektromarkt", "filiale", "gewerbehof", "kaufhaus", "lindenau",
                "moebelhaus", "talheim", "talheim_nord", "zuhause"]
            // neuer Spielstand (Tag 1): 8 Tueren mit Weg (Meldung P12-364)
            : ["amt", "bank", "bitweiche", "elektromarkt", "kaufhaus", "moebelhaus", "talheim", "zuhause"];
        var hoehen = HoehenAnTueren(alleOrte ? Spaet() : Neu(), j);
        Assert.Equal(soll, hoehen.Keys.Order(StringComparer.Ordinal));
        Assert.All(hoehen, h => Assert.True(h.Value - Boden <= UeberBodenHoechstens, $"{h.Key}: Weg {h.Value:F4} ueber dem Boden"));
    }

    /// <summary>Weisung P12-595: auch in einer Paket-Stadt (Testpaket) liegt jeder Weg an einer Tuer am Boden.</summary>
    [Fact]
    public void PaketStadt_WegLiegtAnJederTuerAmBoden()
    {
        var hoehen = HoehenAnTueren(null, Jahreszeit.Sommer, SpielPaketStaedteTests.PaketStadt(SpielPaketStaedteTests.Stadt1()));
        Assert.NotEmpty(hoehen);
        Assert.All(hoehen, h => Assert.True(h.Value - Boden <= UeberBodenHoechstens, $"{h.Key}: Weg {h.Value:F4} ueber dem Boden"));
    }

    /// <summary>Gegenprobe: mit den Wegen wie bis A 1.49.0 (flach auf 0,046) findet dieselbe Messung jede Tuer zu hoch.</summary>
    [Fact]
    public void Gegenprobe_WegWieBisher_ZuHoch()
    {
        StadtSzene.WegHochAltFuerTests = true;
        try
        {
            var hoehen = HoehenAnTueren(Neu(), Jahreszeit.Sommer);
            Assert.True(hoehen.Count >= 8, $"nur {hoehen.Count} Tueren mit Weg");
            Assert.All(hoehen, h => Assert.True(h.Value - Boden > UeberBodenHoechstens, $"{h.Key}: {h.Value:F4}"));
        }
        finally
        {
            StadtSzene.WegHochAltFuerTests = false;
        }
    }

    /// <summary>Der Weg steigt vom Tuerpunkt bis zum Ende gleichmaessig auf die alte Hoehe, nie hoeher, nie fallend.</summary>
    [Fact]
    public void WegHoehen_SteigtGleichmaessigBisZumGehweg()
    {
        var punkte = new List<Vector2> { new(0, 0), new(0, 0.5f), new(0, 1.5f), new(0.5f, 2f) };
        var h = StadtSzene.WegHoehen(punkte)!;
        Assert.Equal(StadtSzene.Hoehe.WegTuer, h[0]);
        Assert.Equal(StadtSzene.Hoehe.Weg, h[^1], 5);
        for (var i = 1; i < h.Count; i++)
        {
            Assert.True(h[i] >= h[i - 1] && h[i] <= StadtSzene.Hoehe.Weg + 1e-6f, $"{i}: {h[i]}");
        }
    }
}
