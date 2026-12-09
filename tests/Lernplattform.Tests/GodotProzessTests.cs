using Lernplattform.Desktop;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 1 Welle 2 (Weisung GP-58): der Godot-Teil liegt unter Windows als <c>spiel/Spiel.exe</c>, unter Linux als
/// <c>spiel/Spiel</c> (ausfuehrbar) und am Mac als <c>spiel/Spiel.app</c> mit genau einem Programm in <c>Contents/MacOS/</c>.
/// Fehlt er oder fehlt das Ausfuehrungsrecht, gibt es keinen Starter (Wahl ausgegraut, kein toter Knopf).
/// </summary>
public class GodotProzessTests
{
    private static string Ordner()
    {
        var o = Path.Combine(Path.GetTempPath(), "godotprozess_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(o, GodotProzess.Ordner));
        return o;
    }

    private static void Ausfuehrbar(string pfad, bool ja)
    {
        File.WriteAllText(pfad, "x");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(pfad, ja ? UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute : UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    [Fact]
    public void Windows_SpielExe()
    {
        var o = Ordner();
        Assert.Null(GodotProzess.Programm(o, windows: true, mac: false));
        File.WriteAllText(Path.Combine(o, "spiel", "Spiel.exe"), "x");
        Assert.Equal(Path.Combine(o, "spiel", "Spiel.exe"), GodotProzess.Programm(o, windows: true, mac: false));
        Directory.Delete(o, true);
    }

    [Fact]
    public void Linux_NurAusfuehrbar()
    {
        if (OperatingSystem.IsWindows())
        {
            return;   // Ausfuehrungsrecht gibt es nur unter Linux/Mac
        }
        var o = Ordner();
        var p = Path.Combine(o, "spiel", "Spiel");
        Assert.Null(GodotProzess.Programm(o, windows: false, mac: false));
        Ausfuehrbar(p, false);
        Assert.Null(GodotProzess.Programm(o, windows: false, mac: false));   // Gegenprobe: ohne Recht kein Starter
        Ausfuehrbar(p, true);
        Assert.Equal(p, GodotProzess.Programm(o, windows: false, mac: false));
        // die Windows-Datei zaehlt unter Linux nicht
        Assert.Null(GodotProzess.Programm(Ordner(), windows: false, mac: false));
        Directory.Delete(o, true);
    }

    [Fact]
    public void Mac_ProgrammImBuendel()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }
        var o = Ordner();
        var macos = Path.Combine(o, "spiel", "Spiel.app", "Contents", "MacOS");
        Assert.Null(GodotProzess.Programm(o, windows: false, mac: true));
        Directory.CreateDirectory(macos);
        Assert.Null(GodotProzess.Programm(o, windows: false, mac: true));
        var p = Path.Combine(macos, "Fachinformatiker Lernplattform Spiel");
        Ausfuehrbar(p, true);
        Assert.Equal(p, GodotProzess.Programm(o, windows: false, mac: true));
        // Linux-Datei gilt am Mac nicht, zwei Programme im Buendel sind kein eindeutiger Godot-Teil
        Ausfuehrbar(Path.Combine(macos, "zweites"), true);
        Assert.Null(GodotProzess.Programm(o, windows: false, mac: true));
        Directory.Delete(o, true);
    }

    [Fact]
    public void Name_OhneExe_UndLangerName()
    {
        Assert.Equal("Spiel", GodotProzess.Name(Path.Combine("a", "spiel", "Spiel.exe")));
        Assert.Equal("Spiel", GodotProzess.Name(Path.Combine("a", "spiel", "Spiel")));
        Assert.Equal("Fachinformatiker Lernplattform Spiel", GodotProzess.Name(Path.Combine("a", "Contents", "MacOS", "Fachinformatiker Lernplattform Spiel")));
    }
}
