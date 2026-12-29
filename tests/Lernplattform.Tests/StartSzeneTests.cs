using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung EE-W29 Punkt 2: Hauptszene ist der Startbildschirm. Abnahmesaetze: ohne Argumente, mit Lern-Wunsch, mit der Szene auf der
/// Befehlszeile und beim Rueckweg aus der Stadt bleibt er; die App (--austausch ohne lern_probe) und alle Proben der Stadt gehen sofort
/// zur Stadt; project.godot nennt den Startbildschirm als Hauptszene.
/// </summary>
public sealed class StartSzeneTests
{
    private static readonly string[] Keine = [];

    [Fact]
    public void Bleibt_OhneArgumente_MitWunsch_MitSzene_UndBeimRueckweg()
    {
        Assert.True(StartSzene.LernStartBleibt(true, ["Godot"], Keine, false));
        Assert.True(StartSzene.LernStartBleibt(true, ["Godot", "--austausch", "/d"], ["--austausch", "/d"], true));
        Assert.True(StartSzene.LernStartBleibt(true, ["Godot", StartSzene.Lernen, "--layoutprobe"], ["--layoutprobe"], false));
        Assert.True(StartSzene.LernStartBleibt(false, ["Godot", "--austausch", "/d"], ["--austausch", "/d"], false));
    }

    [Fact]
    public void GehtZurStadt_AusDerAppUndBeiProbenDerStadt()
    {
        Assert.False(StartSzene.LernStartBleibt(true, ["Godot", "--austausch", "/d"], ["--austausch", "/d"], false));
        Assert.False(StartSzene.LernStartBleibt(true, ["Godot", "--spieltest", "/t"], ["--spieltest", "/t"], false));
    }

    [Fact]
    public void ProjektNenntStartbildschirmAlsHauptszene()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "Directory.Build.props")))
        {
            d = d.Parent;
        }
        var projekt = File.ReadAllText(Path.Combine(d!.FullName, "src", "Lernplattform.Godot", "project.godot"));
        Assert.Contains("run/main_scene=\"" + StartSzene.Lernen + "\"", projekt, StringComparison.Ordinal);
        Assert.Equal("res://Haupt.tscn", StartSzene.Stadt);
    }
}
