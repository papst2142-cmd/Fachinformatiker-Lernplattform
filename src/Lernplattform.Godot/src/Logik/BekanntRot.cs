using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.64.0 (Weisung P12-934, Nico 14.12.2026 21:46 MEZ, Antwort a auf B2P-46): befristete Liste "bekannt rot bis A 1.65.0" der
/// Figurpruefung. Jeder Eintrag ist eine rote Zeile der Pruefung, wie sie am 14.12. gemessen wurde; ihre Kennzahlen (Zahl roter Bilder,
/// groesste Zacke, groesstes Stueck, Inseln ...) sind feste Obergrenzen. Eine rote Zeile der Pruefung ist "gedeckt", wenn ein Eintrag
/// dieselbe Art und Figur hat (Text vor dem ersten Doppelpunkt) und keine Kennzahl groesser ist. Jedes neue oder groessere Rot bleibt rot.
/// Nichts wird gelockert, keine Grenze geaendert. Ab Version <see cref="Bis"/> muss die Liste leer sein (Test).
/// Kennzahlen = alle Zahlen hinter dem Doppelpunkt ausser Gesamtzahlen ("von 44") und Zeitpunkten ("0.47 s").
/// Ohne Godot (die Datei ist auch in den Tests eingebunden).
/// </summary>
public static class BekanntRot
{
    public const string Datei = "bekannt_rot.json";

    /// <summary>
    /// Ab dieser Version muss die Liste leer sein. A 1.65.0 (Weisung P12-958, Nico 16.12.2026 22:30 MEZ: Kleidung kommt jetzt in
    /// A 1.66.0): Frist von 1.65.0 auf 1.66.0, sonst nichts an der Liste. Weisung GU-11 (GU-05 Frage = a, Nico verschiebt die
    /// Kleidung auf A 1.68.0): Frist auf 1.68.0; die Liste waechst nie, kein Eintrag dazu. Weisung EE-W43/GU-45ct (Nico 28.12.2026
    /// 22:05 MEZ: der Umbau-Patch wird A 1.68.0): Frist auf 1.69.0, sonst nichts an der Liste. A 1.69.0 (Nico 29.12.2026 10:34,
    /// Weisung EE-W47a): die Liste hat beim Bau noch 20 Eintraege, Frist auf 1.70.0, sonst nichts an der Liste.
    /// </summary>
    public const string Bis = "1.70.0";

    private static readonly Regex Zahl = new(@"(?<![A-Za-z_\d.])\d+(?:\.\d+)?", RegexOptions.CultureInvariant);

    public static string Schluessel(string rot)
    {
        var i = rot.IndexOf(':', StringComparison.Ordinal);
        return i < 0 ? rot : rot[..i];
    }

    public static IReadOnlyList<double> Kennzahlen(string rot)
    {
        var i = rot.IndexOf(':', StringComparison.Ordinal);
        var rest = i < 0 ? "" : rot[(i + 1)..];
        var aus = new List<double>();
        foreach (Match m in Zahl.Matches(rest))
        {
            var davor = rest[..m.Index];
            var danach = rest[(m.Index + m.Length)..];
            if (davor.EndsWith("von ", StringComparison.Ordinal)) { continue; }
            if (Regex.IsMatch(danach, @"^\s*s\b", RegexOptions.CultureInvariant)) { continue; }
            aus.Add(double.Parse(m.Value, CultureInfo.InvariantCulture));
        }
        return aus;
    }

    /// <summary>Deckt <paramref name="eintrag"/> die rote Zeile <paramref name="rot"/> (gleicher Schluessel, keine Kennzahl groesser)?</summary>
    public static bool Deckt(string eintrag, string rot)
    {
        if (Schluessel(eintrag) != Schluessel(rot)) { return false; }
        var (e, r) = (Kennzahlen(eintrag), Kennzahlen(rot));
        if (e.Count != r.Count) { return false; }
        for (var i = 0; i < e.Count; i++)
        {
            if (r[i] > e[i]) { return false; }
        }
        return true;
    }

    /// <summary>Rote Zeilen, die kein Eintrag deckt.</summary>
    public static List<string> Ungedeckt(IEnumerable<string> rot, IReadOnlyList<string> eintraege) =>
        [.. rot.Where(r => !eintraege.Any(e => Deckt(e, r)))];

    /// <summary>Eintraege aus der Datei (fehlt sie: leer).</summary>
    public static List<string> Laden(string pfad)
    {
        if (!File.Exists(pfad)) { return []; }
        using var d = JsonDocument.Parse(File.ReadAllText(pfad));
        return [.. d.RootElement.GetProperty("eintraege").EnumerateArray().Select(x => x.GetString()!)];
    }
}
