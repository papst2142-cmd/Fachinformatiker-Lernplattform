using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-159: aus der Lernplattform hoch gestartet war die Lichtleiter-Tafel nach dem Drehen doppelt so gross und abgeschnitten, weil sie nur einmal fuer die
/// Groesse beim Oeffnen gebaut wurde. Jede offene Tafel wird bei jedem Groessenwechsel neu gebaut, und alles flach ueber dem Meer misst sich an
/// <c>Anzeige.Einheit</c> (auf Bildern schmaler als 4:3 nach der Breite). Der Beleg im laufenden Spiel sind die Zeilen „TAFELNEU“ im Arkade-Bericht und die
/// Knopfprobe im Hochformat (Meldung SS-38b).
/// </summary>
public sealed class ArkadeLichtleiterGroesseTests
{
    private static string Datei(string name) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "sidescroller", name));

    private static string Rumpf(string text, string kopf)
    {
        var start = text.IndexOf(kopf, StringComparison.Ordinal);
        if (start < 0)
        {
            return "";
        }
        var rest = text[start..];
        var ende = rest.IndexOf("\n    }\n", StringComparison.Ordinal);
        var pfeil = rest.IndexOf(") =>", StringComparison.Ordinal);
        // Ausdruckskoerper enden mit dem ersten Semikolon am Zeilenende
        if (pfeil >= 0 && (ende < 0 || pfeil < rest.IndexOf('{')))
        {
            return rest[..(rest.IndexOf(";\n", StringComparison.Ordinal) + 1)];
        }
        return ende < 0 ? rest : rest[..ende];
    }

    /// <summary>Jede Tafel merkt sich, wie sie gebaut wurde, und ein Groessenwechsel baut sie damit neu.</summary>
    internal static bool TafelnMerkenIhrenBau(string anzeige)
    {
        string[] neu =
        [
            "public void TafelZeigen(string titel, IReadOnlyList<string> zeilen, Func<float, float, Control>? zusatz, bool mitBedienung, params Tafelknopf[][] reihen)",
            "public void ErgebnisZeigen(",
            "public void WissenZeigen(",
        ];
        var karte = Rumpf(anzeige, "public void KarteZeigen(");
        var anordnen = Rumpf(anzeige, "private void Anordnen()");
        var nachbauen = Rumpf(anzeige, "private void Nachbauen()");
        return neu.All(k => Rumpf(anzeige, k).Contains("Neu(() =>", StringComparison.Ordinal))
            && karte.Contains("_aufbau.Add(", StringComparison.Ordinal)
            && anzeige.Contains("GetViewport().SizeChanged += Anordnen;", StringComparison.Ordinal)
            && anordnen.Contains("Callable.From(Nachbauen).CallDeferred()", StringComparison.Ordinal)
            && nachbauen.Contains("foreach (var bau in _aufbau.ToList())", StringComparison.Ordinal)
            // nur eine der drei oeffentlichen Tafeln darf am Neubau vorbei bauen: keine
            && Regex.Matches(anzeige, @"public void \w+Zeigen\(").Count == 5;
    }

    /// <summary>Tafeln, Leiste und Schilder messen sich an der Einheit, nie mehr an der Hoehe allein.</summary>
    internal static bool EineEinheit(string anzeige, string welt, string schilder) =>
        anzeige.Contains("public static float Einheit(Vector2 bild) => Mathf.Min(bild.Y / 720f, bild.X / 960f);", StringComparison.Ordinal)
        && anzeige.Contains("private float Mass => Mathf.Max(0.6f, Einheit(GetViewport().GetVisibleRect().Size));", StringComparison.Ordinal)
        && welt.Contains("SchildOben * Anzeige.Einheit(", StringComparison.Ordinal)
        && schilder.Contains("Hoch * Anzeige.Einheit(bild)", StringComparison.Ordinal)
        && !new[] { anzeige, welt, schilder }.Any(t => Regex.IsMatch(t, @"(Size|bild)\.Y\s*/\s*720f?\b(?!.*bild\.X / 960f)"));

    [Fact]
    public void Tafel_WirdBeiJedemGroessenwechselNeuGebaut() => Assert.True(TafelnMerkenIhrenBau(Datei("Anzeige.cs")));

    [Fact]
    public void Anzeige_MisstSichAnEinerEinheit() => Assert.True(EineEinheit(Datei("Anzeige.cs"), Datei("Meereswelt.cs"), Datei("Schilder.cs")));

    [Fact]
    public void Gegenprobe_TafelOhneNeubau()
    {
        var anzeige = Datei("Anzeige.cs");
        Assert.False(TafelnMerkenIhrenBau(anzeige.Replace("Neu(() => ErgebnisBauen(", "(() => ErgebnisBauen(", StringComparison.Ordinal)));
        Assert.False(TafelnMerkenIhrenBau(anzeige.Replace("Callable.From(Nachbauen).CallDeferred()", "_ = 0", StringComparison.Ordinal)));
        Assert.False(TafelnMerkenIhrenBau(anzeige.Replace("_aufbau.Add(() => KarteBauen(", "((Action)(() => KarteBauen(", StringComparison.Ordinal)));
    }

    [Fact]
    public void Gegenprobe_MassNachDerHoehe()
    {
        var (anzeige, welt, schilder) = (Datei("Anzeige.cs"), Datei("Meereswelt.cs"), Datei("Schilder.cs"));
        // so war es vor ARK-159
        Assert.False(EineEinheit(anzeige.Replace("Mathf.Max(0.6f, Einheit(GetViewport().GetVisibleRect().Size))", "Mathf.Max(0.6f, GetViewport().GetVisibleRect().Size.Y / 720f)", StringComparison.Ordinal), welt, schilder));
        Assert.False(EineEinheit(anzeige, welt, schilder.Replace("Hoch * Anzeige.Einheit(bild)", "Hoch * bild.Y / 720f", StringComparison.Ordinal)));
        Assert.False(EineEinheit(anzeige, welt.Replace("SchildOben * Anzeige.Einheit(GetViewport().GetVisibleRect().Size)", "SchildOben / 720f * GetViewport().GetVisibleRect().Size.Y", StringComparison.Ordinal), schilder));
    }
}
