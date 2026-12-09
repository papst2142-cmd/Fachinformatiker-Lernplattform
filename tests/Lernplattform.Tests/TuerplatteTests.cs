using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.56.1 (Weisungen GP-71/GP-72 Punkt 4, Nico-Fund Kaufhaus und Stellwerk Talheim-Nord: "die Wand hinter der Tuer ... ragt bis in die
/// Fenster rein"). Abnahmesatz: an keiner Tuer der aktiven Stadt (alle Orte, Sommer und Winter) deckt die Tuerplatte ein Fenster ab, und
/// sie endet unter dem Obergeschoss. Fehlerart "Tuerplatte deckt Fenster" (<see cref="Tuerfeld.Feld.Fenster"/>,
/// <see cref="Tuerfeld.Feld.UeberObergeschoss"/>), Gegenprobe mit der Platte bis A 1.55.4 (<see cref="Tuerfeld.PlatteAltFuerProbe"/>).
/// </summary>
public class TuerplatteTests(ITestOutputHelper aus)
{
    private static GrafikBibliothek Grafik => SpielGrafikTests.Bibliothek.Value;

    private static byte[]? Lesen(string p) => File.Exists(Path.Combine(Pfade.Wurzel, p)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, p)) : null;

    private static readonly Lazy<StadtFassung> Aktiv = new(() => AktiveFassung.Laden(Lesen));

    /// <summary>
    /// Alle Tueren in allen Staenden der Stadt (Fehlerarten GP-71 und GP-74: Fenster unter der Platte, Platte im Obergeschoss, Band angeschnitten, Schneekante unter einem Band breiter als Tuerfeld.KanteHoechstens) (<see cref="DaecherTests.Staende"/>: je Wohnung vor der Gruendung, je Firmen- und
    /// Filialstufe), je Tuer eine Zeile (Ort, Platte ja/nein, Masse, Fenster unter der Platte, Punkte ueber dem Obergeschoss, Staende),
    /// dazu die Fehlertueren und die Zahl der gebauten Tueren.
    /// </summary>
    internal static (List<string> Liste, List<string> Fehler, int Tueren) Pruefen(Jahreszeit j)
    {
        var stadt = Aktiv.Value.StadtFuer(Aktiv.Value.MitKarte(SpielInhaltTests.Inhalt));
        var zeilen = new SortedDictionary<string, (bool Fehler, List<string> Staende)>(StringComparer.Ordinal);
        var tueren = 0;
        foreach (var (name, stand) in DaecherTests.Staende())
        {
            var szene = StadtSzene.Bauen(stadt, stand, Grafik, jahreszeit: j);
            tueren += szene.Tueren.Count;
            foreach (var t in szene.Tueren)
            {
                var zeile = t.Platte is { } f
                    ? FormattableString.Invariant($"{t.Ort}: Platte ja, Breite {f.Q2 - f.Q1:0.00}, Oberkante {f.Oben:0.00} (Tuer {t.Hoehe:0.00}), Fenster darunter {f.Fenster}, ueber Obergeschoss {f.UeberObergeschoss}, Kante {f.Kante:0.000}{(f.AmObergeschoss ? " (im Obergeschoss)" : "")}, Band angeschnitten {(f.BandAngeschnitten ? "ja" : "nein")}, unter Band {(f.UnterBand ? "ja" : "nein")}")
                    : $"{t.Ort}: Platte nein";
                var fehlerhaft = t.Platte is { } g && (g.Fenster > 0 || g.UeberObergeschoss > 0 || g.BandAngeschnitten
                    || (g.UnterBand && !g.AmObergeschoss && g.Kante > Tuerfeld.KanteHoechstens));
                if (!zeilen.TryGetValue(zeile, out var eintrag))
                {
                    zeilen[zeile] = eintrag = (fehlerhaft, []);
                }
                eintrag.Staende.Add(name);
            }
        }
        var liste = zeilen.Select(z => $"{z.Key} [{z.Value.Staende.Count} Staende]").ToList();
        var fehler = zeilen.Where(z => z.Value.Fehler).Select(z => $"{z.Key} [{z.Value.Staende.Count} Staende]").ToList();
        return (liste, fehler, tueren);
    }

    [Theory]
    [InlineData(Jahreszeit.Sommer)]
    [InlineData(Jahreszeit.Winter)]
    public void KeineTuerplatteDecktFenster(Jahreszeit j)
    {
        var (liste, fehler, tueren) = Pruefen(j);
        aus.WriteLine(string.Join("\n", liste));
        Assert.True(tueren >= 100, $"nur {tueren} Tueren");
        Assert.True(fehler.Count == 0, "Tuerplatte deckt Fenster: " + string.Join("; ", fehler));
    }

    [Fact]
    public void Gegenprobe_PlatteBisA1554_DecktFenster()
    {
        Tuerfeld.PlatteAltFuerProbe = true;
        try
        {
            var (liste, fehler, _) = Pruefen(Jahreszeit.Winter);
            aus.WriteLine(string.Join("\n", liste));
            Assert.Contains(fehler, f => f.StartsWith("kaufhaus:", StringComparison.Ordinal));
            Assert.Contains(fehler, f => f.StartsWith("talheim_nord:", StringComparison.Ordinal));
        }
        finally
        {
            Tuerfeld.PlatteAltFuerProbe = false;
        }
    }

    /// <summary>
    /// GP-74 Fund T1 (Talheim-Nord): mit der Platte ohne Stufe (Entwurf GP-64, ganz so weit vor wie unten an der Tuer) steht ihre
    /// Oberkante unter dem Band breit vor (weisse Schneekante); die Pruefung muss das finden.
    /// </summary>
    [Fact]
    public void Gegenprobe_PlatteOhneStufe_SchneekanteUnterBand()
    {
        Tuerfeld.StufeAltFuerProbe = true;
        try
        {
            var (liste, fehler, _) = Pruefen(Jahreszeit.Winter);
            aus.WriteLine(string.Join("\n", liste));
            Assert.Contains(fehler, f => f.StartsWith("talheim_nord:", StringComparison.Ordinal) && f.Contains("unter Band ja", StringComparison.Ordinal)
                && f.Contains("Fenster darunter 0,", StringComparison.Ordinal) && !f.Contains("Kante 0.00", StringComparison.Ordinal));
        }
        finally
        {
            Tuerfeld.StufeAltFuerProbe = false;
        }
    }
}
