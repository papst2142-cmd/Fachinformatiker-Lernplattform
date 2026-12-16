using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.65.0 (Weisung P12-954 Punkt 1, Chat 16.12.2026 14:15 MEZ): abgenommener Stand der Netz-Pruefung "selbst"
/// (Stoff ueberlappt sich selbst). Rot entscheidet die Bildpruefung "Innenseite je Teil"; die Netz-Zahlen bleiben im Bericht und
/// werden ROT, sobald eine Zahl gegenueber diesem Stand STEIGT. Je Koerper, Kleidung und Bewegung zwei Zahlen: Stellen tiefer als die
/// Grenze (ohne Paare der Ruhelage) und tiefste Stelle (0,1 mm). Der Stand ist der erste saubere Bau A 1.65.0; die Datei traegt eine
/// Pruefsumme, eine Aenderung nur mit Chat (geschrieben nur mit B2SELBSTSTAND=schreiben im Prueflauf, nie von Hand).
/// Ohne Godot (die Datei ist auch in den Tests eingebunden).
/// </summary>
public static class SelbstStand
{
    public const string Datei = "selbst_stand.json";

    /// <summary>Ein Eintrag: "koerper kleidung bewegung" -> (Stellen, tiefste Stelle in 0,1 mm).</summary>
    public readonly record struct Wert(int Stellen, int TiefeZehntelMm);

    public static string Schluessel(string koerper, string kleidung, string bewegung) => $"{koerper} {kleidung} {bewegung}";

    public static int Zehntel(float tiefeMeter) => (int)MathF.Round(tiefeMeter * 10000f, MidpointRounding.AwayFromZero);

    /// <summary>Pruefsumme (SHA-256, klein hex) ueber die nach Schluessel geordneten Zeilen "schluessel stellen zehntel\n".</summary>
    public static string Pruefsumme(IReadOnlyDictionary<string, Wert> stand)
    {
        var sb = new StringBuilder();
        foreach (var (k, w) in stand.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            sb.Append(k).Append(' ').Append(w.Stellen.ToString(CultureInfo.InvariantCulture)).Append(' ')
                .Append(w.TiefeZehntelMm.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }

    /// <summary>Laedt den Stand. Fehlt die Datei: null. Pruefsumme falsch: Fehler-Text gesetzt, Stand trotzdem geliefert.</summary>
    public static (Dictionary<string, Wert>? Stand, string? Fehler) Laden(string pfad)
    {
        if (!File.Exists(pfad)) { return (null, null); }
        using var d = JsonDocument.Parse(File.ReadAllText(pfad));
        var stand = new Dictionary<string, Wert>(StringComparer.Ordinal);
        foreach (var e in d.RootElement.GetProperty("stand").EnumerateObject())
        {
            var a = e.Value.EnumerateArray().Select(x => x.GetInt32()).ToArray();
            stand[e.Name] = new Wert(a[0], a[1]);
        }
        var soll = d.RootElement.GetProperty("pruefsumme").GetString();
        return soll == Pruefsumme(stand) ? (stand, null) : (stand, $"Pruefsumme passt nicht ({soll} statt {Pruefsumme(stand)})");
    }

    /// <summary>Text der Datei (geordnet, eine Zeile je Eintrag).</summary>
    public static string Text(IReadOnlyDictionary<string, Wert> stand, string zweck)
    {
        var sb = new StringBuilder();
        sb.Append("{\n  \"zweck\": ").Append(JsonSerializer.Serialize(zweck)).Append(",\n");
        sb.Append("  \"pruefsumme\": \"").Append(Pruefsumme(stand)).Append("\",\n  \"stand\": {\n");
        var zeilen = stand.OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => string.Create(CultureInfo.InvariantCulture, $"    {JsonSerializer.Serialize(x.Key)}: [{x.Value.Stellen}, {x.Value.TiefeZehntelMm}]"));
        sb.Append(string.Join(",\n", zeilen)).Append("\n  }\n}\n");
        return sb.ToString();
    }

    /// <summary>Gestiegene Zahlen gegenueber dem Stand (je Eintrag ein Text). Ein Eintrag, der im Stand fehlt, zaehlt mit Stand 0/0.</summary>
    public static List<string> Gestiegen(IReadOnlyDictionary<string, Wert> stand, IReadOnlyDictionary<string, Wert> jetzt)
    {
        var aus = new List<string>();
        foreach (var (k, w) in jetzt.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            var alt = stand.TryGetValue(k, out var s) ? s : new Wert(0, 0);
            if (w.Stellen > alt.Stellen || w.TiefeZehntelMm > alt.TiefeZehntelMm)
            {
                aus.Add(string.Create(CultureInfo.InvariantCulture,
                    $"{k}: {w.Stellen} Stellen (Stand {alt.Stellen}), tiefste {w.TiefeZehntelMm / 10.0:0.0} mm (Stand {alt.TiefeZehntelMm / 10.0:0.0} mm)"));
            }
        }
        return aus;
    }
}
