using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.68.3 (Weisung EE-W52, Nico 30.12.2026 09:59 "Das Scrollen muss ueberall auf dem Display funktionieren"). Abnahmesatz: auf
/// jeder Lernseite rollt ein Fingerzug an jeder Stelle (Text, Karte, Knopf, Liste) die Seite; ein Tippen loest weiter nur den
/// Knopf aus, ein Wischen ueber einem Knopf loest ihn nicht aus. Godot laeuft hier nicht: geprueft wird der Quelltext, dass es EINE
/// Stelle gibt (FingerWischen, angemeldet im LernStart und in den Schichten von Dialog und Rundgang) und dass jede eigene
/// Tipp-Flaeche der Lernseiten das Loslassen ueber <c>FingerWischen.Tippen</c> auswertet. Am Geraet prueft dasselbe die
/// Emulator-Probe (werkzeuge/godot/handy_emulator.sh, Zeilen "WISCH ergebnis", Gegenprobe <c>--wischen-alt</c>).
/// </summary>
public sealed class GodotLernWischenTests
{
    private static string Lernen => Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "Lernen");

    /// <summary>Loslassen der linken Taste ohne <c>FingerWischen.Tippen</c>: nur Zeichenflaechen und Griffe, die den Finger halten.</summary>
    private static readonly string[] ZiehenErlaubt =
    [
        "Seiten/EchtFormen2026Teil.Netzplan.cs", "Seiten/EchtFormen2026Teil.Sequenz.cs", "Seiten/Zeichnen/EchtBilder2026.cs",
        "Seiten/Zeichnen/EchtAnlagenBlatt.cs",
    ];

    private static readonly Regex Loslassen = new(@"InputEventMouseButton\s*\{\s*ButtonIndex:\s*(GD\.)?MouseButton\.Left,\s*Pressed:\s*false\s*\}", RegexOptions.Compiled);

    internal static List<string> Fehler(IReadOnlyDictionary<string, string> dateien)
    {
        var fehler = new List<string>();
        string D(string name) => dateien.TryGetValue(name, out var s) ? s : "";
        if (!D("FingerWischen.cs").Contains("c.MouseFilter = Control.MouseFilterEnum.Pass;", StringComparison.Ordinal)
            || !D("FingerWischen.cs").Contains("b.ActionMode = BaseButton.ActionModeEnum.Release;", StringComparison.Ordinal)
            || !D("FingerWischen.cs").Contains("baum.NodeAdded += Neu;", StringComparison.Ordinal))
        {
            fehler.Add("keine zentrale Stelle fuer spaeter gebaute Knoten");
        }
        if (!D("LernStart.cs").Contains("FingerWischen.Anmelden(this);", StringComparison.Ordinal)
            || !D("LernStart.cs").Contains("FingerWischen.Eingabe(e);", StringComparison.Ordinal))
        {
            fehler.Add("LernStart meldet sich nicht an");
        }
        if (!D("Seiten/Dialoge.cs").Contains("FingerWischen.Anmelden(schicht);", StringComparison.Ordinal)
            || !D("RundgangEbene.cs").Contains("FingerWischen.Anmelden(rundgang._schicht);", StringComparison.Ordinal))
        {
            fehler.Add("Dialog oder Rundgang nicht angemeldet");
        }
        foreach (var (name, text) in dateien.OrderBy(d => d.Key, StringComparer.Ordinal))
        {
            if (name.Contains("FingerDurchlassen(", StringComparison.Ordinal) || text.Contains("FingerDurchlassen(", StringComparison.Ordinal))
            {
                fehler.Add("eigener Sonderweg je Seite: " + name);
            }
            if (!ZiehenErlaubt.Contains(name) && name != "FingerWischen.cs"
                && text.Split('\n').Any(z => Loslassen.IsMatch(z) && !z.Contains("FingerWischen.Tippen(", StringComparison.Ordinal)))
            {
                fehler.Add("Tippen ohne FingerWischen.Tippen: " + name);
            }
        }
        return fehler;
    }

    private static Dictionary<string, string> Alle() =>
        Directory.EnumerateFiles(Lernen, "*.cs", SearchOption.AllDirectories)
            .ToDictionary(f => Path.GetRelativePath(Lernen, f).Replace('\\', '/'), f => File.ReadAllText(f).Replace("\r", "", StringComparison.Ordinal));

    [Fact]
    public void Lernseiten_WischenUeberall_EineStelle()
    {
        Assert.Empty(Fehler(Alle()));
    }

    /// <summary>Gegenprobe: der Stand A 1.68.2 (nur das Fragen-Lernen liess den Finger durch, Kacheln werten das Loslassen selbst aus).</summary>
    [Fact]
    public void Gegenprobe_StandA1682_Rot()
    {
        var alt = new Dictionary<string, string>
        {
            ["FragenLernen.cs"] = "FingerDurchlassen(liste);",
            ["LernStart.cs"] = "public override void _Input(InputEvent e)",
            ["Seiten/LernenSeite.cs"] = "case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } when gedrueckt:",
        };
        Assert.Equal(
            ["keine zentrale Stelle fuer spaeter gebaute Knoten", "LernStart meldet sich nicht an", "Dialog oder Rundgang nicht angemeldet",
                "eigener Sonderweg je Seite: FragenLernen.cs", "Tippen ohne FingerWischen.Tippen: Seiten/LernenSeite.cs"],
            Fehler(alt));
    }
}
