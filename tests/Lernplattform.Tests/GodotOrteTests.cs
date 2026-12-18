using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L2, Sammelliste 596): das Godot-Spiel zeigt die freigespielten Orte des Spielstands wie das
/// alte Spiel (<see cref="StadtOrte"/>, <c>Haupt.Orte.cs</c>, Tausch <c>StadtBild.Tausch.cs</c>). Geprueft wird Nicos Ziel: ein
/// gespielter Stand mit anderen Orten fuehrt zu einer anderen Stadt, ein neuer Stand zur Stadt wie bisher (schneller Start bleibt).
/// </summary>
public sealed class GodotOrteTests
{
    private static readonly string Godot = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src");

    private static Stadt Stadt1() => new(SpielInhaltTests.Inhalt, SpielStadtTests.Daten.Value);

    [Fact]
    public void NeuerStand_GleicheKennungWieDieStadtBisher()
    {
        var stadt = Stadt1();
        var neu = StadtOrte.Kennung(stadt, StadtOrte.NeuerStand(stadt));
        // wie StadtSzene.Bauen(stadt, null): ein neuer Stand zeigt dieselben Orte wie "kein Stand"
        Assert.Equal(StadtOrte.Kennung(stadt, null), neu);
        Assert.Equal(16, neu.Length);
        Assert.Equal(StadtOrte.Schritt.Passt, StadtOrte.Pruefen(neu, neu, neu));
    }

    [Fact]
    public void GespielterStand_AndereOrte_WirdGerechnet()
    {
        var stadt = Stadt1();
        var neu = StadtOrte.Kennung(stadt, StadtOrte.NeuerStand(stadt));
        var stand = SpielFingerabdruckTests.Gespielt.Value.Stand;
        var soll = StadtOrte.Kennung(stadt, stand);
        // Kontrollfehler: die Kennung folgt der Signatur der App (sonst zeigte Godot andere Orte als das alte Spiel)
        Assert.Equal(StadtOrte.Kennung(StadtSzene.SignaturFuer(stadt, stand, null)), soll);
        Assert.NotEqual(neu, soll);
        Assert.Equal(StadtOrte.Schritt.MitOrten, StadtOrte.Pruefen(neu, soll, neu));
        // zurueck zu einem neuen Stand (anderer Spielstand gewaehlt): die Stadt des neuen Stands, kein eigenes Rechnen
        Assert.Equal(StadtOrte.Schritt.NeuerStand, StadtOrte.Pruefen(soll, neu, neu));
        // Gegenprobe: der alte Weg tauschte nie (die Luecke)
        Assert.Equal(StadtOrte.Schritt.Passt, StadtOrte.AlterWeg(neu, soll, neu));
        // eine Kopie des Stands (so rechnet das Spiel im Hintergrund) hat dieselbe Kennung
        Assert.Equal(soll, StadtOrte.Kennung(stadt, stand.Kopie()));
    }

    [Fact]
    public void Schluessel_MitKennungUndSpieltag()
    {
        Assert.Equal(["orte=abc", "spieltag=7"], StadtOrte.SchluesselTeile("abc", 7));
        var stadt = Stadt1();
        var stand = SpielFingerabdruckTests.Gespielt.Value.Stand;
        Assert.Equal(stadt.VerkehrTag ?? stand.Tag, StadtOrte.Spieltag(stadt, stand));
    }

    /// <summary>Der Godot-Teil nutzt die Regel: Vergleich je Bild, Rechnen mit dem Stand, Tausch nur draussen, keine Uebersetzung neu.</summary>
    [Fact]
    public void GodotTeil_NutztDieRegel()
    {
        var orte = File.ReadAllText(Path.Combine(Godot, "Haupt.Orte.cs"));
        Assert.Contains("StadtOrte.Pruefen(", orte, StringComparison.Ordinal);
        Assert.Contains("stand: kopie", orte, StringComparison.Ordinal);
        Assert.Contains("StadtTauschen(t.Result)", orte, StringComparison.Ordinal);
        Assert.Contains("!t.IsCompleted || spiel.ImInnenraum", orte, StringComparison.Ordinal);
        var haupt = File.ReadAllText(Path.Combine(Godot, "Haupt.cs"));
        Assert.Contains("OrteTakt();", haupt, StringComparison.Ordinal);
        var rechnen = File.ReadAllText(Path.Combine(Godot, "StadtRechnen.cs"));
        Assert.Contains("stand ?? StadtOrte.NeuerStand(stadt)", rechnen, StringComparison.Ordinal);
        var aufbau = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.GodotEngine", "StadtBild.Aufbau.cs"));
        Assert.Contains("if (tausch && _stadtShader is { } schonStadt", aufbau, StringComparison.Ordinal);
    }
}
