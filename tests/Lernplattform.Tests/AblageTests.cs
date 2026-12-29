using Lernplattform.Core.Daten;

namespace Lernplattform.Tests;

/// <summary>
/// Eine Engine U1 (Fund M2, Meldung EE-14): das Godot-Programm als eigene APK muss denselben Datenordner finden wie die heutige
/// .NET-Android-App (dort LocalApplicationData = getFilesDir()), sonst waere Nicos Lernstand nach dem Update scheinbar weg.
/// </summary>
public class AblageTests
{
    private const string Files = "/data/user/0/io.github.papst2142cmd.lernplattform/files";

    private static Func<Environment.SpecialFolder, string> Ordner(string lad, string appData = "C:/AppData") =>
        f => f == Environment.SpecialFolder.LocalApplicationData ? lad : f == Environment.SpecialFolder.ApplicationData ? appData : "";

    [Fact]
    public void Android_GodotMitAppOrdner_GleicherOrdnerWieDieDotnetApp()
    {
        // heutige App: HOME gesetzt, LocalApplicationData = files, kein App-Ordner angemeldet
        var app = Ablage.Rechnen(null, windows: false, linux: false, appOrdner: null, Ordner(Files));
        // Godot-Programm: HOME leer, .NET rechnet /data; Godot meldet getFilesDir() an
        var godot = Ablage.Rechnen(null, windows: false, linux: false, appOrdner: Files, Ordner("/data"));
        // Trenner wie das System, auf dem der Test laeuft (auf Android immer "/"; Fund voller Lauf 52306839792: Windows trennt mit Backslash)
        Assert.Equal(Path.Combine(Files, "Fachinformatiker-Lernplattform"), app);
        Assert.Equal(app, godot);
    }

    [Fact]
    public void Android_GodotOhneAppOrdner_IstDerFalscheOrdnerAusMessungM2()
    {
        // Gegenprobe zum Fund: ohne Anmeldung landet das Godot-Programm in /data (Lauf eine_engine_u1 Nr. 2)
        Assert.Equal(Path.Combine("/data", "Fachinformatiker-Lernplattform"), Ablage.Rechnen(null, false, false, null, Ordner("/data")));
    }

    [Fact]
    public void EigenerOrdner_GehtVor()
    {
        Assert.Equal("/tmp/eigen", Ablage.Rechnen("/tmp/eigen", false, false, Files, Ordner("/data")));
        Assert.Equal("/tmp/eigen", Ablage.Rechnen("/tmp/eigen", true, false, null, Ordner("x")));
    }

    [Fact]
    public void WindowsUndLinux_Unveraendert()
    {
        Assert.Equal(Path.Combine("C:/AppData", "Fachinformatiker-Lernplattform"), Ablage.Rechnen(null, true, false, null, Ordner("x")));
        Assert.Equal(Path.Combine("/home/n/.local/share", "fachinformatiker-lernplattform"),
            Ablage.Rechnen(null, false, true, null, Ordner("/home/n/.local/share")));
        // leerer App-Ordner zaehlt nicht
        Assert.Equal(Path.Combine("/home/n/.local/share", "fachinformatiker-lernplattform"),
            Ablage.Rechnen(null, false, true, "", Ordner("/home/n/.local/share")));
    }
}
