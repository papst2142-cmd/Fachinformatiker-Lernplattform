using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.58.3 (Sammelliste 580, Nico 11.12.2026 am Lenovo: "Parks sind nicht eingelassen, haben eine Kante; Parkflaechen muessen
/// exakt auf Hoehe des normalen Bodens liegen"): die Engine baut jeden Park der aktiven Stadt nur als flache Oberseite, ohne Seiten
/// (die Kante). Den Godot-Teil legt die Schere genau auf den Boden (Pruefzeile "Parks" im Godot-Start-Test); die App zeichnet die
/// Oberseite eine Schicht ueber dem Boden (16-Bit-Tiefenpuffer). Gegenprobe <see cref="StadtSzene.ParkAltFuerTests"/>: der Quader bis
/// A 1.58.2 hat Seiten.
/// </summary>
public sealed class ParkEbenTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static StadtSzene Szene()
    {
        var f = AktiveFassung.Laden(Lesen);
        return StadtSzene.Bauen(f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt)), null, SpielGrafikTests.Bibliothek.Value, jahreszeit: Jahreszeit.Sommer);
    }

    /// <summary>P12-1042: dieselbe Szene der aktiven Stadt fuer HangPruefungTests.</summary>
    internal static StadtSzene SzeneFuerTests() => Szene();

    /// <summary>Oberseiten und Seiten mit der Parkfarbe im Rechteck eines Parks (ganzes Stadtnetz, nah).</summary>
    private static (int Oben, int Seiten, int Parks) Zaehlen(StadtSzene sz)
    {
        var netz = sz.NetzBauen(false, sz.InstanzplanBauen());
        var idx = netz.Indizes;
        int oben = 0, seiten = 0;
        for (var t = 0; t + 2 < idx.Count; t += 3)
        {
            var e = (int)idx[t];
            if (Vector3.Distance(Farbe(netz.FarbeAn(e)), ParkFarbe) > 0.02f)
            {
                continue;
            }
            Vector3 a = netz.Ort(e), b = netz.Ort((int)idx[t + 1]), c = netz.Ort((int)idx[t + 2]);
            var m = (a + b + c) / 3f;
            if (!sz.Parks.Any(p => m.X >= p.X1 - 0.01f && m.X <= p.X2 + 0.01f && m.Z >= p.Z1 - 0.01f && m.Z <= p.Z2 + 0.01f))
            {
                continue;
            }
            var ymax = MathF.Max(a.Y, MathF.Max(b.Y, c.Y));
            var ymin = MathF.Min(a.Y, MathF.Min(b.Y, c.Y));
            if (ymax - ymin > 0.002f)
            {
                seiten++;
            }
            else if (MathF.Abs(ymax - StadtSzene.Hoehe.Park) < 0.0005f)
            {
                oben++;
            }
        }
        return (oben, seiten, sz.Parks.Count);
    }

    /// <summary>Farbe der Parks (StadtSzene.Farben.Park, dort nicht oeffentlich).</summary>
    private static readonly Vector3 ParkFarbe = Netz.Farbe("#7FB069");

    /// <summary>Grundfarbe ohne Marke (die Marke der Textur steckt in Vielfachen von 16 im Gruen).</summary>
    private static Vector3 Farbe(Vector3 f) => f with { Y = f.Y > 15.5f ? f.Y - (16f * MathF.Floor(f.Y / 16f)) : f.Y };

    [Fact]
    public void AllePark_NurOberseite_KeineKante_GegenprobeQuader()
    {
        var (oben, seiten, parks) = Zaehlen(Szene());
        Assert.True(parks >= 12, "Parks der aktiven Stadt: " + parks);
        Assert.True(oben >= 2 * parks, "Oberseiten: " + oben);
        Assert.Equal(0, seiten);
        StadtSzene.ParkAltFuerTests = true;
        try
        {
            var alt = Zaehlen(Szene());
            Assert.Equal(parks, alt.Parks);
            Assert.True(alt.Seiten >= 8 * parks, "Gegenprobe: Seiten des alten Quaders " + alt.Seiten);
        }
        finally
        {
            StadtSzene.ParkAltFuerTests = false;
        }
    }
}
