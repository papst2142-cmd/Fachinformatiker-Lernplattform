using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.62.0, Sollwert-Aenderung Nr. 44 (Weisungen P12-883/884, Nico: Matratze 2,00 m lang, Einzelbett 0,90 m,
/// Doppelbett 1,40 m breit). Gegenprobe: mit den breiten Grundrissen, aber den alten Bettmassen weicht genau die
/// Pruefsumme von <c>wohnungen</c> vom neuen C#-Sollwert ab; mit den Bettmassen (<see cref="SpielInhaltTests.Inhalt"/>)
/// ist alles gleich.
/// </summary>
public sealed class SollwerteNr44Tests
{
    [Fact]
    public void Inhalte_MitAltenBettmassen_WeichenAb()
    {
        var soll = SpielInhaltTests.Soll;
        var alt = GrundrisseBreit.Einsetzen(SpielInhaltTests.InhaltSchmal, GrundrisseBreit.Inhalt, GrundrisseBreitTests.Daten.Value);
        var werte = soll.GetProperty("werte").EnumerateObject()
            .Where(p => p.Value.GetProperty("sha256").GetString() != Py.Pruefsumme(alt[p.Name])).Select(p => p.Name).ToList();
        Assert.Equal(["wohnungen"], werte);
        Assert.All(soll.GetProperty("werte").EnumerateObject(),
            p => Assert.Equal(p.Value.GetProperty("sha256").GetString(), Py.Pruefsumme(SpielInhaltTests.Inhalt[p.Name])));
    }
}
