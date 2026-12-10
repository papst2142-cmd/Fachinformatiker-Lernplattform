using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.57.1 (Sammelliste 530, Nico 10.12.2026 Weisung P12-734 Frage 1 = b, Plan Meldung LAT-02): an einer Strasse mit Gehweg
/// steht jede Laterne an der Hausseite des Gehwegs, die Fussplatte buendig mit der hinteren Gehwegkante (Nico P12-751), und der
/// Gehweg zur Strasse hin bleibt frei fuer die Figur. Geprueft ueber alle Laternen der geltenden Stadt-Fassung (Nicos Ziel: die Figur geht auf dem Gehweg an
/// jeder Laterne vorbei), dazu Laufraster und Gegenprobe (Abstand wie bis A 1.57.0: jede Laterne sperrt den Gehweg).
/// </summary>
public sealed class LaternenLaufwegTests
{
    /// <summary>Halbe Breite der Fussplatte des Laternenmodells (gemessen am Modell bis 0,02 Hoehe, quadratisch).</summary>
    private const float Platte = 0.074f;

    /// <summary>Toleranz "buendig" (Weisung P12-751).</summary>
    private const float Buendig = 0.002f;

    private static byte[]? Lesen(string pfad)
    {
        var p = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(p) ? File.ReadAllBytes(p) : null;
    }

    private static StadtSpiel Spiel(bool alt)
    {
        var f = AktiveFassung.Laden(Lesen);
        var inhalt = f.MitKarte(SpielInhaltTests.Inhalt);
        Nachtlicht.AlterAbstandFuerTests = alt;
        try
        {
            var s = new StadtSpiel(f.StadtFuer(inhalt), SpielQuestTests.AllesErledigt(inhalt), SpielGrafikTests.Bibliothek.Value, SpielInnenraumTests.Innenraeume.Value);
            _ = s.Szene.Laternen;
            _ = s.Szene.Laufraster;
            return s;
        }
        finally
        {
            Nachtlicht.AlterAbstandFuerTests = false;
        }
    }

    private static readonly Lazy<StadtSpiel> Neu = new(() => Spiel(false));

    /// <summary>Je Laterne: Gehweg ihrer Strasse, Abstand zur Strassenmitte, freie Breite zur Bordstein- und zur Hausseite.</summary>
    private static List<(Nachtlicht.Laterne L, float Gehweg, float Abstand, float Bord, float Haus)> Messen(StadtSzene sz)
    {
        var halb = StadtSzene.StrassenBreite / 2;
        var mast = (float)StadtSzene.LaternenMast;
        var liste = new List<(Nachtlicht.Laterne, float, float, float, float)>();
        foreach (var l in sz.Laternen)
        {
            var (strasse, _, _) = Nachtlicht.StrasseVon(sz.Strassen, l.Ziel);
            var i = sz.Strassen.ToList().FindIndex(s => ReferenceEquals(s, strasse));
            var gw = sz.StrassenGehweg[i];
            var d = Kurve.Abstand(l.Ort, strasse);
            liste.Add((l, gw, d, d - mast - halb, halb + gw - d - mast));
        }
        return liste;
    }

    private static string Text(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);

    [Fact]
    public void JedeLaterne_AnDerHausseite_GehwegZurStrasseFrei_Gegenprobe()
    {
        var sz = Neu.Value.Szene;
        var halb = StadtSzene.StrassenBreite / 2;
        var mitGehweg = Messen(sz).Where(m => m.Gehweg > 0).ToList();
        Assert.Equal(74, sz.Laternen.Count);
        Assert.Equal(74, mitGehweg.Count);
        var funde = new List<string>();
        foreach (var (l, gw, d, bord, _) in mitGehweg)
        {
            // Abnahmesatz 1 (P12-751): Fussplatte buendig mit der hinteren Gehwegkante, keine Ecke der Platte ueber die Kante
            // (auch an Kurven) und keine zur Strasse hin vom Gehweg herunter
            var strasse = Nachtlicht.StrasseVon(sz.Strassen, l.Ziel).Strasse;
            var quer = new Vector2(-l.Richtung.Y, l.Richtung.X);
            var ecken = ((Vector2, Vector2)[])[(l.Richtung, quer), (l.Richtung, -quer), (-l.Richtung, quer), (-l.Richtung, -quer)];
            var abstaende = ecken.Select(e => Kurve.Abstand(l.Ort + ((e.Item1 + e.Item2) * Platte), strasse)).ToList();
            if (MathF.Abs(d + Platte - (halb + gw)) > Buendig || abstaende.Max() > halb + gw + Buendig || abstaende.Min() < halb)
            {
                funde.Add(Text($"Laterne {l.Nr}: Abstand {d:F3}, Platte {abstaende.Min():F3}..{abstaende.Max():F3} statt buendig an {halb + gw:F3}"));
            }
            // Abnahmesatz 2: zwischen Bordstein und Mast geht die Figur vorbei
            if (bord < 2 * StadtSzene.FigurRadius)
            {
                funde.Add(Text($"Laterne {l.Nr}: zur Strasse nur {bord:F3} frei (Figur {2 * StadtSzene.FigurRadius:F3})"));
            }
        }
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        Assert.Equal(0.636f, Nachtlicht.Abstand(0.35f), 3);

        // Gegenprobe (Abstand wie bis A 1.57.0): keine Laterne laesst die Figur vorbei, weder zur Strasse noch zum Haus, und
        // keine Fussplatte ist buendig an der hinteren Kante
        var alt = Messen(Spiel(true).Szene);
        Assert.Equal(74, alt.Count(m => m.Gehweg > 0 && MathF.Max(m.Bord, m.Haus) < 2 * StadtSzene.FigurRadius));
        Assert.DoesNotContain(alt, m => MathF.Abs(m.Abstand + Platte - (halb + m.Gehweg)) <= Buendig);
    }

    /// <summary>Abnahmesatz 3: jede Laterne nur laengs ihrer Strasse verschoben (nie auf die andere Seite); hoechstens 0,2 vom
    /// Wunschplatz laengs (gemessen 0,16 bei Laterne 14 vor der Bitweiche, Tuer-Regel).</summary>
    [Fact]
    public void JedeLaterne_NurLaengsVerschoben()
    {
        var sz = Neu.Value.Szene;
        var funde = new List<string>();
        foreach (var l in sz.Laternen)
        {
            var (strasse, laenge, seite) = Nachtlicht.StrasseVon(sz.Strassen, l.Ziel);
            var (strasseOrt, laengeOrt, seiteOrt) = Nachtlicht.StrasseVon(sz.Strassen, l.Ort);
            if (!ReferenceEquals(strasse, strasseOrt) || seite != seiteOrt || MathF.Abs(laengeOrt - laenge) > 0.2f)
            {
                funde.Add(Text($"Laterne {l.Nr}: laengs {MathF.Abs(laengeOrt - laenge):F2}, Seite {seite}/{seiteOrt}"));
            }
        }
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        Assert.Contains(sz.Laternen, l => MathF.Abs(Nachtlicht.StrasseVon(sz.Strassen, l.Ort).Laenge - Nachtlicht.StrasseVon(sz.Strassen, l.Ziel).Laenge) > 0.1f);
    }
}
