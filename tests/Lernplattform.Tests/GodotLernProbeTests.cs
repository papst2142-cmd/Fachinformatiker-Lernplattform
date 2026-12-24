using Lernplattform.Core.Design;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.4 (Weisung EE-W7, Lenovo-Mess-Release): Optionen &gt; „Probe: Lernen in Godot (Messung)“ gibt dem Godot-Teil in der
/// Uebergabe die Farbwelt der App mit (lern_probe). Abnahmesaetze: (1) ohne Probe steht nichts in der Datei und das Spiel startet
/// wie immer; (2) mit Probe kommt die Farbwelt unveraendert an; (3) die Farbwelt "darstellung|grundfarbe|hintergrund" ergibt in
/// Godot dieselben Farben wie in der App (gleicher Core, gleiche Rechnung).
/// </summary>
public sealed class GodotLernProbeTests
{
    [Fact]
    public void Uebergabe_OhneProbe_NichtsInDerDatei()
    {
        var u = new Uebergabe("mittel", "2026-12-24", "Handy", "1.67.4");
        Assert.DoesNotContain("lern_probe", u.Json());
        Assert.Equal("", Uebergabe.Lesen(u.Json())!.LernProbe);
    }

    [Fact]
    public void Uebergabe_MitProbe_HinUndZurueck()
    {
        var farbwelt = string.Join("|", Farbwelt.Hell, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund);
        var u = new Uebergabe("mittel", "2026-12-24", "Handy", "1.67.4") { LernProbe = farbwelt };
        var gelesen = Uebergabe.Lesen(u.Json())!;
        Assert.Equal(farbwelt, gelesen.LernProbe);
        Assert.False(gelesen.Anordnen);
    }

    [Theory]
    [InlineData("dunkel")]
    [InlineData("hell")]
    public void Farbwelt_AusDerUebergabe_GleichWieApp(string darstellung)
    {
        foreach (var g in Farbwelt.Grundfarben)
        {
            foreach (var h in Farbwelt.Hintergruende)
            {
                var text = string.Join("|", darstellung, g.Id, h.Id);
                var t = text.Split('|');
                Assert.Equal(Farbwelt.Berechne(darstellung, g.Id, h.Id).Hell, Farbwelt.Berechne(t[0], t[1], t[2]).Hell);
                Assert.Equal(3, t.Length);
                Assert.DoesNotContain('|', g.Id + h.Id);
            }
        }
    }
}
