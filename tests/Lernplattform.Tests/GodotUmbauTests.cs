using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel;
using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L9): Umbau-Hinweis „Karton“ im Godot-Spiel wie in der App (<see cref="UmbauHinweis"/>,
/// <c>Haupt.Umbau.cs</c>). Nicos Ziel (Welle A 1.10.0, 3c mit Hinweis 1a): einmal beim ersten Betreten der Wohnung nach dem Umbau,
/// mehrere Moebel in einem Hinweis, beim Verlassen weg; gemerkt in einstellungen.json, die hier die App nach der Runde schreibt.
/// </summary>
public sealed class GodotUmbauTests
{
    private static readonly string Godot = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src");

    [Fact]
    public void Einmal_BeimBetreten_WegBeimVerlassen()
    {
        var stand = new Spielstand([], SpielUmbauKartonTests.Umgebaut());
        var werte = new JsonObject();
        var h = new UmbauHinweis();
        Assert.Equal(UmbauHinweis.Schritt.Bleibt, h.Takt(false, stand, () => werte));
        Assert.Equal(UmbauHinweis.Schritt.Zeigen, h.Takt(true, stand, () => werte));
        Assert.Equal(Wohnung.UmbauText(stand), h.Text);
        Assert.Equal(Wohnung.UmbauKennung(stand), h.Gesehen);
        Assert.Equal(UmbauHinweis.Schritt.Bleibt, h.Takt(true, stand, () => werte));
        Assert.Equal(UmbauHinweis.Schritt.Weg, h.Takt(false, stand, () => werte));
        Assert.Equal(UmbauHinweis.Schritt.Bleibt, h.Takt(false, stand, () => werte));
        // wieder hinein in derselben Runde: nicht noch einmal (die App merkt ihn erst nach der Runde)
        Assert.Equal(UmbauHinweis.Schritt.Bleibt, h.Takt(true, stand, () => werte));
    }

    [Fact]
    public void SchonGemerkt_OderKeinUmbau_KeinHinweis()
    {
        var stand = new Spielstand([], SpielUmbauKartonTests.Umgebaut());
        var werte = new JsonObject();
        Wohnung.UmbauGesehen(werte, Wohnung.UmbauKennung(stand)!);
        Assert.Equal(UmbauHinweis.Schritt.Bleibt, new UmbauHinweis().Takt(true, stand, () => werte));
        // Gegenprobe: ohne Umbau kein Hinweis
        var normal = new Spielstand([], SpielInhaltTests.Inhalt);
        var h = new UmbauHinweis();
        Assert.Equal(UmbauHinweis.Schritt.Bleibt, h.Takt(true, normal, () => []));
        Assert.Null(h.Gesehen);
    }

    [Fact]
    public void Rueckgabe_TraegtDenGezeigtenUmbau_AppMerktIhn()
    {
        var r = new Rueckgabe("gl", 1, 2, 3, 4, "ende") { UmbauGesehen = "abc" };
        Assert.Equal("abc", Rueckgabe.Lesen(r.Json())!.UmbauGesehen);
        var ohne = new Rueckgabe("gl", 1, 2, 3, 4, "ende");
        Assert.DoesNotContain("umbau_gesehen", ohne.Json(), StringComparison.Ordinal);
        Assert.Null(Rueckgabe.Lesen(ohne.Json())!.UmbauGesehen);
        Assert.Contains("UmbauGesehen = _umbau.Gesehen", File.ReadAllText(Path.Combine(Godot, "Haupt.Austausch.cs")), StringComparison.Ordinal);
        var app = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Views", "MainView.Godot.cs"));
        Assert.Contains("Programm.Zustand.Aendere(w => Core.Spiel.Wohnung.UmbauGesehen(w, umbau))", app, StringComparison.Ordinal);
        Assert.Contains("UmbauHinweisTakt(spiel, KameraFreiBildpunkte);", File.ReadAllText(Path.Combine(Godot, "Haupt.SpielHud.cs")), StringComparison.Ordinal);
    }
}
