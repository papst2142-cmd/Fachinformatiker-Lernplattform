using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// EE-W62h 10 (Nicos Lenovo ohne Tastatur zeigte WASD-Tastenbilder): die gemeinsame Erkennung in <c>ArkadeGeraet</c> schaltet nur bei Tasten einer echten Tastatur auf
/// Tasten um. Lautstaerke (Bildschirmfoto am Tablet = Ein/Aus + Leiser), Zurueck-Geste und Medientasten schalten nicht um, ohne angeschlossene Tastatur keine Taste.
/// Gemeinsamer Test: prueft nur die gemeinsame Datei. Am laufenden Godot prueft es der Wirt mit <c>--geraetprobe</c> (Gegenprobe <c>--geraetprobe-alt</c>).
/// </summary>
public sealed class ArkadeGeraetTests
{
    private static string Lesen() => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "ArkadeGeraet.cs"));

    internal static bool NurEchteTastatur(string text)
    {
        var faelle = Regex.Matches(text, @"case InputEventKey[^\n]*").Select(m => m.Value).ToList();
        var i = text.IndexOf("public static bool IstTastatur(", StringComparison.Ordinal);
        var regel = i < 0 ? "" : text[i..text.IndexOf(';', i)];
        return faelle is [var fall] && fall.Contains("IstTastatur(k.Keycode, DisplayServer.HasHardwareKeyboard())", StringComparison.Ordinal)
            && regel.StartsWith("public static bool IstTastatur(Key taste, bool tastaturDa) => tastaturDa && taste is not (", StringComparison.Ordinal)
            && new[] { "Key.Volumedown", "Key.Volumeup", "Key.Volumemute", "Key.Back", "Key.Mediaplay" }.All(k => Regex.IsMatch(regel, Regex.Escape(k) + @"\b"));
    }

    [Fact]
    public void Umschalten_NurBeiEchterTastatur() => Assert.True(NurEchteTastatur(Lesen()));

    /// <summary>So war es bis A 1.69.0: jede Taste schaltete auf Tasten, auch die Leiser-Taste des Bildschirmfotos.</summary>
    [Theory]
    [InlineData("case InputEventKey { Pressed: true } k when IstTastatur(k.Keycode, DisplayServer.HasHardwareKeyboard()):", "case InputEventKey { Pressed: true }:")]
    [InlineData("IstTastatur(k.Keycode, DisplayServer.HasHardwareKeyboard())", "IstTastatur(k.Keycode, true)")]
    [InlineData("or Key.Volumedown ", "or ")]
    [InlineData("=> tastaturDa && taste", "=> taste")]
    public void Gegenprobe_JedeTasteSchaltet(string alt, string neu)
    {
        var text = Lesen().Replace(alt, neu, StringComparison.Ordinal);
        Assert.NotEqual(Lesen(), text);
        Assert.False(NurEchteTastatur(text));
    }
}
