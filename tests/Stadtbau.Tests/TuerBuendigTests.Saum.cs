using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Stadtbau.Tests;

/// <summary>
/// A 1.52.0 (Weisung P12-684, Fehlerart r): an der Rundbogen-Tuer des Gebaeude-Editors (building-window-door-window-round) nahm nur
/// der fast waagrechte Teil der Bogen-Laibung als Deckel die Endfarbe der Wand an, die steileren Facetten behielten die Modellfarbe
/// (Saum zweifarbig). Jetzt nimmt der ganze Saum dieselbe Farbe (Netz.DeckelJeFlaeche); Gegenprobe "P684R" findet r wieder.
/// </summary>
public partial class TuerBuendigTests
{
    [Fact]
    public void Rundbogen_LaibungEinfarbig_OhneFundR_GegenprobeR()
    {
        const string tuer = "building-window-door-window-round";
        static bool R(StadtbauFund f) => f.Rot && f.Text.StartsWith("Bauprüfung r,", StringComparison.Ordinal);
        Assert.DoesNotContain(Gesetzt("Haus " + tuer, Haus(tuer)).PruefenAussen(), R);
        Gegenprobe.OhneFuerTests = "P684R";
        try
        {
            Assert.Contains(Gesetzt("Haus " + tuer, Haus(tuer)).PruefenAussen(), R);
        }
        finally
        {
            Gegenprobe.OhneFuerTests = null;
        }
    }
}
