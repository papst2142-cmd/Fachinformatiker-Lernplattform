using Lernplattform.Starter;

namespace Lernplattform.Tests;

/// <summary>Eine Engine U1 (Weisung EE-W25, Antwort 1 = b): der Starter ohne Fenster startet bei Velopack-Schritten nie das
/// Godot-Programm (sonst blitzt dessen Fenster wieder auf) und sonst das Godot-Programm daneben mit vollem Pfad.</summary>
public class StarterRegelTests
{
    [Theory]
    [InlineData("--veloapp-install", true)]
    [InlineData("--veloapp-updated", true)]
    [InlineData("--veloapp-obsolete", true)]
    [InlineData("--veloapp-uninstall", true)]
    [InlineData("--lernstart", false)]
    [InlineData("", false)]
    public void VelopackSchritt_Erkannt(string erstes, bool schritt)
    {
        Assert.Equal(schritt, StarterRegel.IstVelopackSchritt(erstes.Length == 0 ? [] : [erstes, "1.2.3"]));
    }

    [Fact]
    public void SpielPfad_VollUndNebenDemStarter()
    {
        var ordner = Path.Combine(Path.GetTempPath(), "starter_probe", "current") + Path.DirectorySeparatorChar;
        Assert.Equal(Path.Combine(Path.GetFullPath(ordner), "Spiel.exe"), StarterRegel.SpielPfad(ordner, windows: true));
        Assert.Equal(Path.Combine(Path.GetFullPath(ordner), "Spiel"), StarterRegel.SpielPfad(ordner, windows: false));
        Assert.True(Path.IsPathFullyQualified(StarterRegel.SpielPfad("relativ", windows: true)));
    }

    /// <summary>Regel "nie langsamer" (Meldung EE-16): der Starter bleibt NativeAOT, sonst kostet er je Start die .NET-Laufzeit
    /// mit JIT (Meldung EE-15: +250 bis 560 ms bis zur HAKEN-Zeile).</summary>
    [Fact]
    public void Starter_BleibtNativeAot()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        var projekt = File.ReadAllText(Path.Combine(ordner!.FullName, "src", "Lernplattform.Starter", "Lernplattform.Starter.csproj"));
        Assert.Contains("<PublishAot>true</PublishAot>", projekt, StringComparison.Ordinal);
    }

    /// <summary>U1 Schritt 2: je Starter eine eigene Uebergabe-Datei im Datenordner (voller Pfad).</summary>
    [Fact]
    public void UebergabePfad_ImDatenordner_JeStarterEigen()
    {
        var ordner = Path.Combine(Path.GetTempPath(), "starter_daten");
        Assert.Equal(Path.Combine(Path.GetFullPath(ordner), "starter-42.uebergabe"), StarterRegel.UebergabePfad(ordner, 42));
        Assert.NotEqual(StarterRegel.UebergabePfad(ordner, 42), StarterRegel.UebergabePfad(ordner, 43));
    }

    /// <summary>U1 Schritt 2: Starter und Godot-Dienst nennen dieselbe Umgebung (der Godot-Teil ist hier nicht eingebunden), und der
    /// Dienst steht als Autoload in project.godot.</summary>
    [Fact]
    public void Uebergabe_StarterUndGodotDienstGleich()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        var godot = Path.Combine(ordner!.FullName, "src", "Lernplattform.Godot");
        var dienst = File.ReadAllText(Path.Combine(godot, "src", "Start", "StarterDienst.cs"));
        Assert.Contains("UebergabeUmgebung = \"" + StarterRegel.UebergabeUmgebung + "\";", dienst, StringComparison.Ordinal);
        Assert.Contains("StarterDienst=\"*res://src/Start/StarterDienst.cs\"", File.ReadAllText(Path.Combine(godot, "project.godot")),
            StringComparison.Ordinal);
    }
}
