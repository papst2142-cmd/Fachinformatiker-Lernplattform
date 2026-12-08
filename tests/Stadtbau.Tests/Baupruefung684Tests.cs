using Lernplattform.Core.Daten;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Spiel.Probe;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// A 1.52.0 (Weisung P12-684, Regel P12-678): zwei Funde der Bauprüfung ausserhalb von Stadt 1, im Bau behoben, je mit Gegenprobe.
/// w: am Lokschuppen der Teststadt traegt die Kante eines dunklen Fensterkastens die getoente Wandfarbe der Fassade; die Modellfarbe
/// vor dem Markieren entscheidet jetzt, ob sie Rahmen wird (Gegenprobe "P684W" findet w wieder).
/// t: im Moebelhaus der Paket-Stadt probe_quests bringt die Questgeber-Figur offene Stufen mit; sie bekommen Schutzstreifen wie das
/// Haus (Gegenprobe "P684T" findet t wieder).
/// </summary>
public class Baupruefung684Tests
{
    private static List<string> Rot(Projekt p) => [.. p.PruefenAussen().Where(f => f.Rot).Select(f => f.Text)];

    private static List<string> MitGegenprobe(Func<Projekt> laden, string name)
    {
        Gegenprobe.OhneFuerTests = name;
        try
        {
            return Rot(laden());
        }
        finally
        {
            Gegenprobe.OhneFuerTests = null;
        }
    }

    [Fact]
    public void Teststadt_Lokschuppen_KastenkanteMitGetoenterWand_WirdRahmen_GegenprobeW()
    {
        Assert.DoesNotContain(Rot(TorEingangTests.Nico()), t => t.StartsWith("Bauprüfung w, „lokschuppen#14“", StringComparison.Ordinal));
        Assert.Contains(MitGegenprobe(() => TorEingangTests.Nico(), "P684W"), t => t.StartsWith("Bauprüfung w, „lokschuppen#14“", StringComparison.Ordinal));
    }

    [Fact]
    public void ProbeQuests_Moebelhaus_StufenDerQuestgeberFigur_Geschlossen_GegenprobeT()
    {
        var datei = File.ReadAllBytes(Path.Combine(Daten.Wurzel, "pakete", "probe_quests", Paket.StadtDatei));
        Projekt Laden() => Projekt.AusStadtDatei(datei, Daten.Spiel, Daten.NeueAblage(), "Paket probe_quests");
        Assert.DoesNotContain(Rot(Laden()), t => t.StartsWith("Bauprüfung t, „moebelhaus“", StringComparison.Ordinal));
        Assert.Contains(MitGegenprobe(Laden, "P684T"), t => t.StartsWith("Bauprüfung t, „moebelhaus“", StringComparison.Ordinal) && t.Contains("offene Stufen", StringComparison.Ordinal));
    }
}
