using System.Text.RegularExpressions;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.7 (Weisung GU-45bh, Meldung GU-90): Godot wird nur ueber <c>GodotEnde.Beenden</c> beendet (sonst haengt Godot 4.8 unter Vulkan
/// beim Beenden, solange die Grafik noch Auftraege in der Schlange der Hilfsarbeiter hat). Gegenliste: kein <c>Quit(</c> im Godot-Teil
/// des Spiels und in der gemeinsamen Engine ausser in <c>GodotEnde.cs</c>; das Fenster-X beendet nicht Godot selbst
/// (<c>AutoAcceptQuit = false</c> in <c>Haupt.cs</c>, die Benachrichtigung ruft <c>GodotEnde.Beenden</c>). Den Werkzeug-Teil prueft
/// <c>Stadtbau.Tests.GodotEndeTests</c>.
/// </summary>
public class GodotEndeTests
{

    private static readonly Regex QuitAufruf = new(@"\.Quit\s*\(", RegexOptions.Compiled);
    private static readonly Regex AutoAcceptTrue = new(@"AutoAcceptQuit\s*=\s*true", RegexOptions.Compiled);

    private static string Wurzel()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        return ordner!.FullName;
    }

    /// <summary>Funde fuer Quelltexte (relativer Pfad -> Inhalt): jede Zeile mit <c>Quit(</c> ausser in GodotEnde.cs und jedes
    /// <c>AutoAcceptQuit = true</c> (seit A 1.67.7 ohne Ausnahme, auch die Lern-Probe beendet ueber GodotEnde).</summary>
    public static List<string> Funde(IReadOnlyDictionary<string, string> quellen)
    {
        var funde = new List<string>();
        foreach (var (pfad, code) in quellen.OrderBy(q => q.Key, StringComparer.Ordinal))
        {
            var zeilen = code.Split('\n');
            for (var i = 0; i < zeilen.Length; i++)
            {
                var z = zeilen[i].TrimStart();
                if (z.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }
                if (QuitAufruf.IsMatch(z) && !pfad.EndsWith("GodotEnde.cs", StringComparison.Ordinal))
                {
                    funde.Add($"{pfad}:{i + 1}: Quit( direkt, bitte GodotEnde.Beenden(GetTree(), code): {z.Trim()}");
                }
                if (AutoAcceptTrue.IsMatch(z))
                {
                    funde.Add($"{pfad}:{i + 1}: AutoAcceptQuit = true (Fenster-X beendete Godot dann ohne GodotEnde): {z.Trim()}");
                }
            }
        }
        return funde;
    }

    private static Dictionary<string, string> Quellen(params string[] ordner)
    {
        var w = Wurzel();
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var o in ordner)
        {
            foreach (var f in Directory.EnumerateFiles(Path.Combine(w, o), "*.cs", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(Path.Combine(w, o), f).Replace('\\', '/');
                if (rel.StartsWith("obj/", StringComparison.Ordinal) || rel.StartsWith("bin/", StringComparison.Ordinal) || rel.StartsWith(".godot/", StringComparison.Ordinal))
                {
                    continue;
                }
                d[o + "/" + rel] = File.ReadAllText(f);
            }
        }
        return d;
    }

    [Fact]
    public void Spiel_UndEngine_BeendenNurUeberGodotEnde()
    {
        var q = Quellen("src/Lernplattform.Godot", "src/Lernplattform.GodotEngine");
        Assert.True(q.Keys.Any(k => k.EndsWith("GodotEnde.cs", StringComparison.Ordinal)), "GodotEnde.cs fehlt in src/Lernplattform.GodotEngine");
        var funde = Funde(q);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
    }

    [Fact]
    public void Spiel_FensterX_UeberGodotEnde()
    {
        var w = Wurzel();
        var haupt = File.ReadAllText(Path.Combine(w, "src/Lernplattform.Godot/src/Haupt.cs"));
        Assert.Matches(@"GetTree\(\)\.AutoAcceptQuit = false;", haupt);
        var austausch = File.ReadAllText(Path.Combine(w, "src/Lernplattform.Godot/src/Haupt.Austausch.cs"));
        var a = austausch.IndexOf("what == NotificationWMCloseRequest", StringComparison.Ordinal);
        Assert.True(a >= 0, "Benachrichtigung NotificationWMCloseRequest fehlt in Haupt.Austausch.cs");
        var block = austausch[a..austausch.IndexOf('}', a)];
        Assert.Contains("GodotEnde.Beenden(GetTree())", block, StringComparison.Ordinal);
    }

    /// <summary>Mac-Fix A 1.68.1 (Vorprobe 52430409642, osx-arm64): ein Fehler in <c>LernProgramm.Starten</c> (dort VelopackApp.Run,
    /// waehrend Velopack das Buendel ersetzte) liess das Programm 30 Minuten ohne Inhalt laufen. Der Start steht darum in einem
    /// try, dessen catch ins Fehlerprotokoll schreibt und ueber GodotEnde mit Rueckgabe 1 endet. Verhalten belegt die Update-Probe
    /// (pakete_und_update.sh, Gegenprobe (d)).</summary>
    [Fact]
    public void LernStart_FehlerBeimStart_EndetUeberGodotEnde()
    {
        var code = File.ReadAllText(Path.Combine(Wurzel(), "src/Lernplattform.Godot/Lernen/LernStart.cs"));
        var aufruf = code.IndexOf("LernProgramm.Starten();", StringComparison.Ordinal);
        Assert.True(aufruf > 0, "LernProgramm.Starten fehlt in LernStart.cs");
        Assert.Equal(-1, code.IndexOf("LernProgramm.Starten();", aufruf + 1, StringComparison.Ordinal));
        var vorher = code[..aufruf];
        Assert.EndsWith("try\n            {\n                ", vorher.Replace("\r\n", "\n"), StringComparison.Ordinal);
        var c = code.IndexOf("catch (Exception fehler)", aufruf, StringComparison.Ordinal);
        Assert.True(c > aufruf, "catch nach LernProgramm.Starten fehlt");
        var block = code[c..code.IndexOf('}', c)];
        Assert.Contains("Fehlerprotokoll.Schreiben(fehler);", block, StringComparison.Ordinal);
        Assert.Contains("GodotEnde.Beenden(GetTree(), 1);", block, StringComparison.Ordinal);
        Assert.Contains("return;", block, StringComparison.Ordinal);
        var probe = File.ReadAllText(Path.Combine(Wurzel(), "werkzeuge/pakete/pakete_und_update.sh"));
        Assert.Contains("LERNPLATTFORM_UPDATE_GEGENPROBE_STARTFEHLER=1", probe, StringComparison.Ordinal);
    }

    [Fact]
    public void LernProbe_FensterX_UeberGodotEnde()
    {
        var code = File.ReadAllText(Path.Combine(Wurzel(), "src/Lernplattform.Godot/Lernen/LernStart.cs"));
        var bereit = code.IndexOf("public override async void _Ready()", StringComparison.Ordinal);
        var aus = code.IndexOf("GetTree().AutoAcceptQuit = false;", StringComparison.Ordinal);
        var app = code.IndexOf("if (_appOrdner is not null)", StringComparison.Ordinal);
        Assert.True(aus > 0 && (bereit < 0 || aus > bereit) && aus < app, "LernStart muss AutoAcceptQuit immer (vor dem App-Zweig) abschalten");
        var n = code.IndexOf("public override void _Notification(int what)", StringComparison.Ordinal);
        Assert.True(n > 0, "_Notification fehlt in LernStart.cs");
        var ohneApp = code[n..code.IndexOf("return;", n)];
        Assert.Contains("NotificationWMCloseRequest", ohneApp, StringComparison.Ordinal);
        Assert.Contains("GodotEnde.Beenden(GetTree())", ohneApp, StringComparison.Ordinal);
    }

    [Fact]
    public void GodotEnde_LeertVorDemBeenden()
    {
        var code = File.ReadAllText(Path.Combine(Wurzel(), "src/Lernplattform.GodotEngine/GodotEnde.cs"));
        // Weg mit Leeren: Zeichnen und Verarbeitung aus, dann im naechsten Bild (ProcessFrame, einmal) erst leeren, dann beenden
        var aus = code.IndexOf("RenderingServer.RenderLoopEnabled = false;", StringComparison.Ordinal);
        var halt = code.IndexOf("baum.Root.ProcessMode = Node.ProcessModeEnum.Disabled;", StringComparison.Ordinal);
        var bild = code.IndexOf("SceneTree.SignalName.ProcessFrame", StringComparison.Ordinal);
        var leeren = code.IndexOf("Leeren();", StringComparison.Ordinal);
        var quit = code.LastIndexOf("baum.Quit(code);", StringComparison.Ordinal);
        Assert.True(aus > 0 && halt > aus && bild > halt && leeren > bild && quit > leeren,
            "GodotEnde.Beenden muss Zeichnen und Verarbeitung anhalten, im naechsten Bild erst leeren, dann beenden");
        foreach (var teil in new[] { "ConnectFlags.OneShot", "highPriority: false", "WorkerThreadPool.WaitForTaskCompletion(", "if (_laeuft)" })
        {
            Assert.Contains(teil, code, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Gegenprobe_FindetDirektesQuit_UndAutoAccept()
    {
        var funde = Funde(new Dictionary<string, string>
        {
            ["src/Lernplattform.Godot/src/A.cs"] = "class A {\n  void B() { GetTree().Quit(1); }\n  // GetTree().Quit(); nur Kommentar\n}",
            ["src/Lernplattform.Godot/src/C.cs"] = "GetTree().AutoAcceptQuit = true;",
            ["src/Lernplattform.Godot/Lernen/LernStart.cs"] = "GetTree().AutoAcceptQuit = true;",
            ["src/Lernplattform.GodotEngine/GodotEnde.cs"] = "baum.Quit(code);",
        });
        Assert.Equal(3, funde.Count);
        Assert.StartsWith("src/Lernplattform.Godot/Lernen/LernStart.cs:1:", funde[0], StringComparison.Ordinal);
        Assert.StartsWith("src/Lernplattform.Godot/src/A.cs:2:", funde[1], StringComparison.Ordinal);
        Assert.StartsWith("src/Lernplattform.Godot/src/C.cs:1:", funde[2], StringComparison.Ordinal);
    }
}
