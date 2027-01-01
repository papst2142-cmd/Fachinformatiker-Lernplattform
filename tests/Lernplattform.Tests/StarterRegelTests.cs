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

    /// <summary>
    /// A 1.69.1 (Weisung EE-W62j F3 a): unter Linux ohne Tongeraet startet der Starter Godot gleich mit dem stillen Treiber (kein
    /// ERR_CANT_OPEN im Protokoll), mit Tongeraet, unter Windows/Mac und bei schon gewaehltem Treiber nie. Gegenprobe: ein Starter, der
    /// nie still startet (Stand bis 19c0503), erfuellt den ersten Fall nicht.
    /// </summary>
    [Fact]
    public void OhneTongeraet_StillerTreiber_SonstNie()
    {
        string[] keine = [];
        Assert.True(StarterRegel.StillerTon(linux: true, snd: null, keine));
        Assert.True(StarterRegel.StillerTon(linux: true, snd: ["/dev/snd/seq", "/dev/snd/timer"], keine));
        Assert.False(StarterRegel.StillerTon(linux: true, snd: ["/dev/snd/controlC0", "/dev/snd/pcmC0D0p"], keine));
        Assert.False(StarterRegel.StillerTon(linux: false, snd: null, keine));
        Assert.False(StarterRegel.StillerTon(linux: true, snd: null, ["--audio-driver", "PulseAudio"]));
        Assert.False(StarterRegel.StillerTon(linux: true, snd: null, ["--audio-driver=ALSA"]));
        static bool Alt(bool linux, IEnumerable<string>? snd, IReadOnlyList<string> args) => false;
        Assert.NotEqual(StarterRegel.StillerTon(true, null, keine), Alt(true, null, keine));

        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        var programm = File.ReadAllText(Path.Combine(ordner!.FullName, "src", "Lernplattform.Starter", "Program.cs"));
        Assert.Matches(@"if \(StarterRegel.StillerTon\(OperatingSystem.IsLinux\(\), TonEintraege\(\), args\)\)\s*\{\s*start.ArgumentList.Add\(""--audio-driver""\);\s*start.ArgumentList.Add\(""Dummy""\);", programm);
        // die Treiberwahl steht vor den Argumenten des Aufrufs (Godot liest Engine-Schalter nur vor "--")
        Assert.True(programm.IndexOf("StarterRegel.StillerTon(", StringComparison.Ordinal) < programm.IndexOf("foreach (var a in args)", StringComparison.Ordinal));
        var diagnose = File.ReadAllText(Path.Combine(ordner.FullName, "src", "Lernplattform.Godot", "Lernen", "Seiten", "OptionenSeite.Diagnose.cs"));
        Assert.Contains("TonGeraetUmgebung = \"" + StarterRegel.TonGeraetUmgebung + "\";", diagnose, StringComparison.Ordinal);
        Assert.Contains("geraet == \"" + StarterRegel.KeinTongeraet + "\" ? \"Ton: kein Gerät (ohne Ton gestartet)\"", diagnose, StringComparison.Ordinal);
    }
}
