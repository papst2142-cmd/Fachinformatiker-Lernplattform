using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.55.5 (Weisungen GP-71/GP-72 Punkt 4, Nico-Fund Kaufhaus und Stellwerk Talheim-Nord: "die Wand hinter der Tuer ... ragt bis in die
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
    /// Alle Tueren in allen Staenden der Stadt (<see cref="DaecherTests.Staende"/>: je Wohnung vor der Gruendung, je Firmen- und
    /// Filialstufe), je Tuer eine Zeile (Ort, Platte ja/nein, Masse, Fenster unter der Platte, Punkte ueber dem Obergeschoss, Staende),
    /// dazu die Fehlertueren und die Zahl der gebauten Tueren.
    /// </summary>
    internal static (List<string> Liste, List<string> Fehler, int Tueren) Pruefen(Jahreszeit j)
    {
        var stadt = Aktiv.Value.StadtFuer(Aktiv.Value.MitKarte(SpielInhaltTests.Inhalt));
        var zeilen = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        var tueren = 0;
        foreach (var (name, stand) in DaecherTests.Staende())
        {
            var szene = StadtSzene.Bauen(stadt, stand, Grafik, jahreszeit: j);
            tueren += szene.Tueren.Count;
            foreach (var t in szene.Tueren)
            {
                var zeile = t.Platte is { } f
                    ? FormattableString.Invariant($"{t.Ort}: Platte ja, Breite {f.Q2 - f.Q1:0.00}, Oberkante {f.Oben:0.00} (Tuer {t.Hoehe:0.00}), vor der Fassade {f.Fassade - f.Vorn:0.000}, Fenster darunter {f.Fenster}, ueber Obergeschoss {f.UeberObergeschoss}")
                    : $"{t.Ort}: Platte nein";
                if (!zeilen.TryGetValue(zeile, out var staende))
                {
                    zeilen[zeile] = staende = [];
                }
                staende.Add(name);
            }
        }
        var liste = zeilen.Select(z => $"{z.Key} [{z.Value.Count} Staende]").ToList();
        var fehler = liste.Where(z => z.Contains("Platte ja", StringComparison.Ordinal)
            && (!z.Contains("Fenster darunter 0,", StringComparison.Ordinal) || !z.Contains("ueber Obergeschoss 0 ", StringComparison.Ordinal))).ToList();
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
        }
        finally
        {
            Tuerfeld.PlatteAltFuerProbe = false;
        }
    }
}
