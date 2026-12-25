using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung EE-W14 (frueher Arkade-Zugang, Plan EE-7 Abschnitt 2 Punkt 4): Optionen &gt; „Arkade“ oeffnet den Godot-Teil gleich auf der
/// Arkade-Liste. Abnahmesaetze: (1) ohne den Wunsch steht nichts Neues in der Uebergabe (Spiel und Probe wie bisher); (2) mit dem
/// Wunsch kommt <c>arkade</c> zusammen mit der Farbwelt an; (3) eine aeltere Uebergabe ohne das Feld liest sich als "keine Arkade";
/// (4) der Eintrag haengt an genau einer Stelle (<see cref="ArkadeListe.ImStartbildschirm"/>) und nennt nur Spiele der Liste.
/// </summary>
public sealed class ArkadeZugangTests
{
    [Fact]
    public void Uebergabe_OhneArkade_NichtsNeues()
    {
        var u = new Uebergabe("mittel", "2026-12-25", "PC", "1.67.7") { LernProbe = "hell|blau|weiss" };
        Assert.DoesNotContain("\"arkade\"", u.Json());
        Assert.False(Uebergabe.Lesen(u.Json())!.Arkade);
    }

    [Fact]
    public void Uebergabe_MitArkade_HinUndZurueck()
    {
        var u = new Uebergabe("mittel", "2026-12-25", "Handy", "1.67.7") { LernProbe = "hell|blau|weiss", Arkade = true };
        var gelesen = Uebergabe.Lesen(u.Json())!;
        Assert.True(gelesen.Arkade);
        Assert.Equal("hell|blau|weiss", gelesen.LernProbe);
        Assert.False(gelesen.Anordnen);
    }

    [Fact]
    public void Uebergabe_Alt_OhneFeld_KeineArkade()
    {
        var alt = new Uebergabe("mittel", "2026-12-25", "PC", "1.67.7") { LernProbe = "hell|blau|weiss" }.Json();
        Assert.False(Uebergabe.Lesen(alt.Replace(",\"arkade\":true", "", StringComparison.Ordinal))!.Arkade);
    }

    [Fact]
    public void Eintrag_EineStelle_NurSpieleDerListe()
    {
        var wurzel = new DirectoryInfo(AppContext.BaseDirectory);
        while (wurzel is not null && !File.Exists(Path.Combine(wurzel.FullName, "Directory.Build.props")))
        {
            wurzel = wurzel.Parent;
        }
        // Weisung EE-W21 (Nico 25.12. 23:57): kein Arkade-Eingang in den Optionen der App, die Arkade nur im Godot-Startbildschirm
        var views = Path.Combine(wurzel!.FullName, "src/Lernplattform.App");
        foreach (var datei in Directory.EnumerateFiles(views, "*.cs", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(datei);
            Assert.DoesNotContain("ArkadeAsync", text, StringComparison.Ordinal);
            Assert.DoesNotContain("ArkadeKnopf", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Arkade = ", text, StringComparison.Ordinal);
        }
        Assert.Equal(["arkade_neustart", "arkade_lichtleiter"], ArkadeListe.Spiele.Select(s => s.Kennung));
    }
}
