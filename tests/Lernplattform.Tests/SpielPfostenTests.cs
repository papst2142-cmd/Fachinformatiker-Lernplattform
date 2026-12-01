using System.Numerics;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.38.0 (Sammelliste 497, Weisung P12-526): die Figur bleibt an Laternen und Baumstaemmen stehen und geht nicht
/// hindurch. Nicos Ziel: fuer jede Laterne und jeden Baum keine Durchdringung (Grenze 0, gemessen mit 0,02 Spiel), beim Gehen
/// mit Tasten/Stick und auf angetippten Wegen. Gegenprobe je Regel ueber <see cref="StadtSzene.PfostenAusFuerTestsSetzen"/>
/// (Stand bis A 1.37.0): dort ist dieselbe Pruefung rot.
/// </summary>
[Collection("Haenger")]
public sealed class SpielPfostenTests
{
    private const double Spiel = 0.02;
    private const double Dt = 1.0 / 30;

    private static StadtSpiel Spielen(bool ohnePfosten)
    {
        StadtSzene.PfostenAusFuerTestsSetzen(ohnePfosten);
        try
        {
            var s = SpielMitfahrtTests.StadtNachFassung(2, grafik: SpielGrafikTests.Bibliothek.Value);
            _ = s.Szene.Laufraster;
            return s;
        }
        finally
        {
            StadtSzene.PfostenAusFuerTestsSetzen(false);
        }
    }

    /// <summary>Alle Pfosten der Szene: Laternen, Baeume der Haeuser, Parkbaeume (Mitte, Radius ohne Figur, Name).</summary>
    private static List<(Vector2 P, double R, string Name)> Pfosten(StadtSzene sz)
    {
        var liste = new List<(Vector2, double, string)>();
        liste.AddRange(sz.Laternen.Select(l => (l.Ort, StadtSzene.LaternenMast, $"Laterne {l.Nr}")));
        liste.AddRange(sz.Baeume.Select((b, i) => (b.Mitte, StadtSzene.BaumStamm, $"Baum {i}")));
        liste.AddRange((sz.GruenKlein?.Plaetze ?? []).Where(p => p.Art == "baum").Select((p, i) => (new Vector2(p.X, p.Z), StadtSzene.ParkbaumStamm, $"Parkbaum {i}")));
        return liste;
    }

    private static bool Gesperrt(StadtSzene sz, double x, double z) => !sz.Laufraster.KannStehen(x, z) || sz.Laufraster.FeinGesperrt(x, z);

    [Fact]
    public void JedeLaterneUndJederBaum_RingUmDenPfosten_Gesperrt_Gegenprobe()
    {
        var sz = Spielen(false).Szene;
        var pfosten = Pfosten(sz);
        Assert.Equal(74, sz.Laternen.Count);
        Assert.True(sz.Baeume.Count > 40 && pfosten.Count > 120, $"{sz.Baeume.Count} {pfosten.Count}");
        var offen = new List<string>();
        foreach (var (p, r, name) in pfosten)
        {
            var innen = r + StadtSzene.FigurRadius - Spiel;
            for (var k = 0; k <= 32; k++)
            {
                var w = k * Math.PI / 16;
                var (x, z) = k == 32 ? (p.X, p.Y) : (p.X + (innen * Math.Cos(w)), p.Y + (innen * Math.Sin(w)));
                if (!Gesperrt(sz, x, z))
                {
                    offen.Add($"{name} bei ({x:F2}|{z:F2})");
                    break;
                }
            }
        }
        Assert.True(offen.Count == 0, string.Join("\n", offen));
        // Gegenprobe: ohne Pfosten steht die Figur in vielen Laternen und Baeumen
        var ohne = Spielen(true).Szene;
        var frei = Pfosten(ohne).Count(t => !Gesperrt(ohne, t.P.X, t.P.Y));
        Assert.True(frei >= 74, $"Gegenprobe: nur {frei} Pfosten begehbar");
    }

    /// <summary>An jeder Laterne laengs des Gehwegs dagegen gehen (Tasten/Stick, 1,5 s): nie naeher als Mast plus Figur.</summary>
    private static List<string> LaternenAnlaufen(StadtSpiel s)
    {
        var sz = s.Szene;
        var funde = new List<string>();
        var grenze = StadtSzene.LaternenMast + StadtSzene.FigurRadius - Spiel;
        var versucht = 0;
        foreach (var l in sz.Laternen)
        {
            var laengs = l.Doppelt ? l.Richtung : new Vector2(-l.Richtung.Y, l.Richtung.X);
            foreach (var seite in new[] { 1f, -1f })
            {
                var start = l.Ort - (laengs * seite * 0.4f);
                if (Gesperrt(sz, start.X, start.Y))
                {
                    continue;
                }
                versucht++;
                s.StelleFuerTests(start.X, start.Y);
                var naechst = double.MaxValue;
                for (var i = 0; i < 45; i++)
                {
                    s.FreiGehen(laengs.X * seite, laengs.Y * seite, Dt);
                    naechst = Math.Min(naechst, Vector2.Distance(new Vector2(s.FigurX, s.FigurZ), l.Ort));
                }
                s.FreiGehen(0, 0, 0.1);
                if (naechst < grenze)
                {
                    funde.Add($"Laterne {l.Nr} Seite {seite}: Abstand {naechst:F3} < {grenze:F3}");
                }
            }
        }
        Assert.True(versucht >= 74, $"nur {versucht} Anlaeufe");
        return funde;
    }

    [Fact]
    public void JedeLaterne_DagegenGehen_BleibtDavorStehen_Gegenprobe()
    {
        var funde = LaternenAnlaufen(Spielen(false));
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        Assert.NotEmpty(LaternenAnlaufen(Spielen(true)));
    }

    /// <summary>Weg durch jede Laterne hindurch antippen: der Weg geht um den Mast herum (jeder Punkt der Strecke, alle 0,02).</summary>
    private static (List<string> Funde, int Wege) WegeDurchLaternen(StadtSzene sz)
    {
        var funde = new List<string>();
        var wege = 0;
        var grenze = StadtSzene.LaternenMast + StadtSzene.FigurRadius - Spiel;
        foreach (var l in sz.Laternen)
        {
            var laengs = l.Doppelt ? l.Richtung : new Vector2(-l.Richtung.Y, l.Richtung.X);
            var a = l.Ort - (laengs * 0.5f);
            var b = l.Ort + (laengs * 0.5f);
            if (Gesperrt(sz, a.X, a.Y) || Gesperrt(sz, b.X, b.Y))
            {
                continue;
            }
            var weg = sz.Laufraster.Weg((a.X, a.Y), (b.X, b.Y));
            var mehrere = sz.Laufraster.Wege((a.X, a.Y), [(b.X, b.Y)])[0];
            Assert.Equal(weg, mehrere);
            if (weg.Count == 0)
            {
                continue;
            }
            wege++;
            var vorher = ((double)a.X, (double)a.Y);
            foreach (var p in weg)
            {
                var n = (int)Math.Ceiling(Math.Max(Math.Abs(p.X - vorher.Item1), Math.Abs(p.Y - vorher.Item2)) / 0.02) + 1;
                for (var i = 0; i <= n; i++)
                {
                    var t = i / (double)n;
                    var q = new Vector2((float)(vorher.Item1 + ((p.X - vorher.Item1) * t)), (float)(vorher.Item2 + ((p.Y - vorher.Item2) * t)));
                    if (Vector2.Distance(q, l.Ort) < grenze)
                    {
                        funde.Add($"Laterne {l.Nr}: Weg bei ({q.X:F2}|{q.Y:F2})");
                        goto naechste;
                    }
                }
                vorher = p;
            }
        naechste:;
        }
        return (funde, wege);
    }

    [Fact]
    public void JedeLaterne_AngetippterWeg_GehtUmDenMast_Gegenprobe()
    {
        var (funde, wege) = WegeDurchLaternen(Spielen(false).Szene);
        Assert.True(wege >= 60, $"nur {wege} Wege");
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        Assert.NotEmpty(WegeDurchLaternen(Spielen(true).Szene).Funde);
    }

    [Fact]
    public void Pfosten_AendernKeineFreienZellen_UndKeineErreichbarkeit()
    {
        var mit = Spielen(false).Szene.Laufraster;
        var ohne = Spielen(true).Szene.Laufraster;
        Assert.NotEmpty(mit.Pfosten);
        Assert.Empty(ohne.Pfosten);
        var orte = Spielen(false).Szene.Orte;
        double x0 = orte.Min(o => o.StehX) - 3, x1 = orte.Max(o => o.StehX) + 3, z0 = orte.Min(o => o.StehZ) - 3, z1 = orte.Max(o => o.StehZ) + 3;
        for (var x = x0; x < x1; x += 0.125)
        {
            for (var z = z0; z < z1; z += 0.125)
            {
                Assert.Equal(ohne.KannStehen(x, z), mit.KannStehen(x, z));
            }
        }
        // Erreichbarkeit: ein Ziel, das ohne Pfosten erreichbar ist, bleibt erreichbar (Stichproben ueber die ganze Stadt)
        var zufall = new Random(497);
        var geprueft = 0;
        for (var i = 0; i < 300; i++)
        {
            var a = (X: x0 + (zufall.NextDouble() * (x1 - x0)), Y: z0 + (zufall.NextDouble() * (z1 - z0)));
            var z = (X: x0 + (zufall.NextDouble() * (x1 - x0)), Y: z0 + (zufall.NextDouble() * (z1 - z0)));
            if (!ohne.KannStehen(a.X, a.Y) || !ohne.KannStehen(z.X, z.Y))
            {
                continue;
            }
            geprueft++;
            Assert.Equal(ohne.Weg(a, z).Count == 0, mit.Weg(a, z).Count == 0);
        }
        Assert.True(geprueft > 50, $"{geprueft}");
    }
}
