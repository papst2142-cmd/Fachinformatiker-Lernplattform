using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.59.0 (Nico P12-765, Bau P12-777, Bilder P3-06): die Schranke am Bahnuebergang steht wie die Laternen hinten an
/// der Gehwegkante, aber ganz dahinter: kein Teil von Mast, Antrieb, Kreuz, Blinklicht oder offenem Baum liegt im
/// Gehweg-Streifen; der Baum reicht geschlossen vom Drehpunkt genau bis zur Strassenmitte. Geprueft an allen Ausstattungen
/// der Stadt 1 (Fassung 6, Gehweg 0,35). Fehlerart "Teil auf dem Gehweg" und "Baum zu kurz/zu lang"; Gegenprobe: Mast
/// 0,1 weiter vorn (auf dem Gehweg) wird erkannt. Ohne <see cref="Bahnuebergang.Neu"/> alles wie bisher.
/// </summary>
public sealed class SchrankeGehwegTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static StadtSzene Szene(bool neu)
    {
        Bahnuebergang.NeuFuerTests = neu;
        var f = AktiveFassung.LadenNummer(Lesen, 6);
        var inhalt = f.MitKarte(SpielInhaltTests.Inhalt);
        return StadtSzene.Bauen(f.StadtFuer(inhalt), null, SpielGrafikTests.Bibliothek.Value, null, FestDekoTests.Daten.Value, Jahreszeit.Sommer);
    }

    /// <summary>Funde je Ausstattung; <paramref name="vor"/> = Mast so weit naeher zur Strasse (Gegenprobe).</summary>
    private static List<string> Funde(StadtSzene szene, float vor)
    {
        var fehler = new List<string>();
        foreach (var k0 in szene.Andreaskreuze)
        {
            var k = k0 with { Fuss = k0.Fuss + (k0.ZurStrasse * vor) };
            var (netz, _, _) = Bahnuebergang.Bauen(k.Baum);
            var strasse = szene.Strassen.MinBy(s => Kurve.Abstand(k.Fuss, s))!;
            var hinten = (StadtSzene.StrassenBreite / 2) + 0.35f;
            var naechst = float.MaxValue;
            for (var e = 0; e < netz.AnzahlEcken; e++)
            {
                var w = Vector3.Transform(netz.Ort(e), k.Lage);
                naechst = MathF.Min(naechst, Kurve.Abstand(new Vector2(w.X, w.Z), strasse));
            }
            var dreh = Kurve.Abstand(k.Drehpunkt, strasse);
            var ende = Kurve.Abstand(k.Drehpunkt + (k.ZurStrasse * k.Baum), strasse);
            var ort = string.Create(CultureInfo.InvariantCulture, $"{k.Fuss.X:F2};{k.Fuss.Y:F2}: naechste Ecke {naechst:F3}, Drehpunkt {dreh:F3}, Baum {k.Baum:F3}, Ende {ende:F3}");
            if (naechst < hinten - 0.0005f)
            {
                fehler.Add(ort + " ragt auf den Gehweg");
            }
            if (ende > 0.05f || MathF.Abs(k.Baum - dreh) > 0.05f)
            {
                fehler.Add(ort + " Baum nicht bis zur Strassenmitte");
            }
        }
        return fehler;
    }

    [Fact]
    public void GehwegFrei_BaumBisZurMitte_AnAllenAusstattungen()
    {
        var szene = Szene(neu: true);
        Assert.Equal(6, szene.Andreaskreuze.Count);
        Assert.All(szene.Andreaskreuze, k => Assert.Equal((StadtSzene.StrassenBreite / 2) + 0.35f + Bahnuebergang.VorneVomMast + (-0.21f), k.Baum, 4));
        Assert.Empty(Funde(szene, 0f));
        // Gegenprobe: Mast 0,1 naeher zur Strasse = auf dem Gehweg, an jeder Ausstattung erkannt
        Assert.Equal(6, Funde(szene, 0.1f).Count(f => f.Contains("Gehweg", StringComparison.Ordinal)));
        Assert.DoesNotContain(Bahnuebergang.Grundpunkte(szene.Andreaskreuze[0]), p => float.IsNaN(p.X));
    }

    [Fact]
    public void OhneSchalter_WieBisher()
    {
        // das Spiel der App bleibt unveraendert: Mast bei Seitlich, Baum 0,5; mit Schalter steht er weiter hinten
        var alt = Szene(neu: false);
        Assert.All(alt.Andreaskreuze, k => Assert.Equal(Bahnuebergang.SchrankeLaenge, k.Baum));
        Assert.NotEmpty(Funde(alt, 0f));
        var neu = Szene(neu: true);
        Assert.Equal(alt.Andreaskreuze.Count, neu.Andreaskreuze.Count);
        Assert.False(Bahnuebergang.NeuFuerTests is null);
        Bahnuebergang.NeuFuerTests = null;
        Assert.False(Bahnuebergang.Neu);
    }
}
