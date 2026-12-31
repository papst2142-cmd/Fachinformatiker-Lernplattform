using System.Text.Json;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>Laternenwacht, Weisung ARK-104/107: die Kulissenbilder und ihre Liste passen zusammen (WachtKulisse liest sie beim Start).</summary>
public class ArkadeWachtKulisseTests
{
    private static readonly string Ordner = Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht");

    private static readonly string[][] Eigene =
    [
        ["k_nische", "k_fenster", "k_gang", "k_haufen", "k_efeu_a", "k_efeu_b", "k_gras_a", "k_gras_b", "k_farn"],
        ["g_grabnische", "g_loewe", "g_gang", "g_haufen", "g_wurzel_a", "g_wurzel_b"],
        ["s_nische", "s_gitter", "s_gang", "s_haufen", "s_dorn_a", "s_dorn_b"],
    ];

    private static readonly string[] Dinge = ["d_regal", "d_sargdeckel", "d_sargseite", "d_altartuch", "d_altarseite", "d_truhe_vorn", "d_truhe_oben", "d_truhe_seite"];

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Alles_Da_Im_Bild_Und_Ohne_Ueberschneidung(int abschnitt)
    {
        foreach (var e in new[] { "a", "a_richtung", "b", "b_richtung" }) { Assert.True(File.Exists(Path.Combine(Ordner, "grafik", "wacht", $"kulisse_{abschnitt}_{e}.png")), e); }
        using var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Ordner, "daten", "wacht_kulisse.json")));
        var stuecke = Eigene[abschnitt].Concat(Dinge).Select(n =>
        {
            var z = d.RootElement.GetProperty(n).GetProperty($"{abschnitt}").EnumerateArray().Select(q => q.GetDouble()).ToArray();
            var masse = d.RootElement.GetProperty(n).GetProperty("masse");
            Assert.True(z[0] is 3 or 4, n);
            Assert.True(z[1] >= 0 && z[2] >= 0 && z[1] + z[3] <= 1 && z[2] + z[4] <= 1, n);
            // nicht verzerrt: Ausschnitt und Groesse in Metern haben dasselbe Verhaeltnis
            Assert.Equal(masse[0].GetDouble() / masse[1].GetDouble(), z[3] / z[4], 0.03);
            return (Name: n, Ebene: z[0], X: z[1], Y: z[2], Rechts: z[1] + z[3], Unten: z[2] + z[4]);
        }).ToList();
        foreach (var a in stuecke)
        {
            foreach (var b in stuecke.Where(b => string.CompareOrdinal(a.Name, b.Name) < 0 && a.Ebene == b.Ebene))
            {
                Assert.False(a.X < b.Rechts && b.X < a.Rechts && a.Y < b.Unten && b.Y < a.Unten, $"{a.Name} und {b.Name} liegen uebereinander");
            }
        }
    }
}
