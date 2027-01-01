using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// EE-W62h 10 (A 1.69.1): Schilder im Spiel zeigen nur die Eingabe, die wirklich benutzt wird. Handy und Tablet (Finger) nie ein
/// Tastenbild; am PC die Taste, nach dem Controller dessen Knopf; Wechsel zurueck sofort. Rot mit dem alten Verhalten (A 1.69.0:
/// Tastenschild auch beim Spielen mit dem Controller). Die Arkade-Regel (nur echte Tastatur) pruefen <c>ArkadeGeraetTests</c>.
/// </summary>
public sealed class EingabeSchilderTests
{
    private static SpielHud Hud(bool daumen) => new(SpielHud.Optionen.Lesen(JsonNode.Parse("{}")!.AsObject()), daumen);

    [Fact]
    public void Finger_ZeigtNieEinTastenbild()
    {
        var s = SpielHaltungBedienungTests.ZuHause(SpielHaltungBedienungTests.NeuesSpiel());
        foreach (var controller in new[] { false, true })
        {
            var hud = Hud(daumen: true);
            hud.Controller = controller;
            var bilder = hud.Haltungen(s, 800, 400, 40, null);
            Assert.NotEmpty(bilder);
            Assert.All(bilder, b => Assert.Null(b.Taste));
            Assert.Null(hud.FAnzeige(s));
        }
    }

    [Fact]
    public void Pc_TasteOderControllerKnopf_WechselSofort()
    {
        var s = SpielHaltungBedienungTests.ZuHause(SpielHaltungBedienungTests.NeuesSpiel());
        var hud = Hud(daumen: false);
        var taste = Springen(hud, s);
        Assert.Equal(Tastenbelegung.Lesen(JsonNode.Parse("{}")!.AsObject()).AnzeigeFuer(Tastenbelegung.Springen), taste);
        hud.Controller = true;
        Assert.Equal(Controllerbelegung.Aktuell.Knopf(Tastenbelegung.Springen), Springen(hud, s));
        Assert.NotEqual(taste, Springen(hud, s));
        Assert.Equal(Controllerbelegung.Aktuell.Knopf(Tastenbelegung.Handeln), hud.Schild(Tastenbelegung.Handeln));
        // zurueck zur Tastatur: wieder die Taste
        hud.Controller = false;
        Assert.Equal(taste, Springen(hud, s));
    }

    [Fact]
    public void HudStand_LegtNeuBeimWechselDerEingabe()
    {
        var s = SpielHaltungBedienungTests.ZuHause(SpielHaltungBedienungTests.NeuesSpiel());
        var hud = Hud(daumen: false);
        var stand = new HudStand();
        var r = new HudStand.Rahmen(960, 600, 1.5f, false, true, false, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, false);
        Assert.True(stand.Geaendert(s, hud, r));
        Assert.False(stand.Geaendert(s, hud, r));
        hud.Controller = true;
        Assert.True(stand.Geaendert(s, hud, r));
        Assert.False(stand.Geaendert(s, hud, r));
    }

    /// <summary>Gegenprobe im Quelltext: das alte Schild (immer die Taste) waere rot.</summary>
    [Fact]
    public void Gegenprobe_AlteRegelNichtMehrDa()
    {
        var text = File.ReadAllText(Path.Combine(Repo(), "src", "Lernplattform.Godot", "src", "Logik", "SpielHud.cs"));
        Assert.DoesNotContain("string? Taste(string aufgabe) => Daumen ? null : _o.Tasten.Tasten(aufgabe).Count > 0", text, StringComparison.Ordinal);
        Assert.Contains("string? Taste(string aufgabe) => Daumen ? null : Schild(aufgabe) ?? \"–\";", text, StringComparison.Ordinal);
        var haupt = File.ReadAllText(Path.Combine(Repo(), "src", "Lernplattform.Godot", "src", "Haupt.Spiel.cs"));
        Assert.Contains("HudEingabeArt(e);", haupt, StringComparison.Ordinal);
    }

    private static string? Springen(SpielHud hud, StadtSpiel s) =>
        hud.Haltungen(s, 1280, 720, 40, null).First(b => b.Art == HaltungKnopf.Knopf.Springen).Taste;

    private static string Repo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "Directory.Build.props")))
        {
            d = d.Parent;
        }
        return d!.FullName;
    }
}
