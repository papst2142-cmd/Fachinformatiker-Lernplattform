using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace GodotProbe;

/// <summary>Befristeter Schluessel wie BerichtSchluessel der Lernplattform (gleiche Maske, nur beim Bau eingesetzt).</summary>
internal static partial class ProbeSchluessel
{
    internal static byte Maske(int stelle) => (byte)((0xA7 ^ (stelle * 151 + 29)) & 0xFF);

    public static string? Wert()
    {
        if (Daten.Length == 0)
        {
            return null;
        }
        var roh = new byte[Daten.Length];
        for (var i = 0; i < Daten.Length; i++)
        {
            roh[i] = (byte)(Daten[i] ^ Maske(i));
        }
        return Encoding.UTF8.GetString(roh);
    }
}

/// <summary>
/// "Bericht senden" wie die Lernplattform: ein Commit je Bericht in papst2142-cmd/fi-fehlerberichte (Zweig main, Ordner
/// berichte), Dateiname mit GodotProbe. Nur auf Knopfdruck. Der Bericht liegt ausserdem immer als Datei im Datenordner.
/// </summary>
public static class Bericht
{
    private const string Repo = "papst2142-cmd/fi-fehlerberichte";

    public static bool Verfuegbar => ProbeSchluessel.Wert() is not null;

    public static string DateiName(DateTime zeit, string geraet, int nummer) =>
        "berichte/" + zeit.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture) + "_GodotProbe_" + Sicher(geraet)
        + (nummer > 1 ? "_" + nummer.ToString(CultureInfo.InvariantCulture) : "") + ".md";

    private static string Sicher(string t)
    {
        var s = new StringBuilder();
        foreach (var z in t)
        {
            if (z is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '.' or '-' or '_')
            {
                s.Append(z);
            }
        }
        return s.Length == 0 ? "Geraet" : s.ToString();
    }

    /// <summary>Senden (im Hintergrund aufrufen). Rueckgabe: Text fuer die Anzeige.</summary>
    public static async Task<string> Senden(string text, string geraet)
    {
        var schluessel = ProbeSchluessel.Wert();
        if (schluessel is null)
        {
            return "Bericht senden nicht verfügbar (ohne Schlüssel gebaut).";
        }
        var inhalt = "```text\n" + text.TrimEnd('\n') + "\n```\n";
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        var jetzt = DateTime.Now;
        for (var n = 1; n <= 9; n++)
        {
            var name = DateiName(jetzt, geraet, n);
            var koerper = new JsonObject
            {
                ["message"] = "Godot-Probe Bericht " + name,
                ["content"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(inhalt)),
                ["branch"] = "main",
            };
            using var anfrage = new HttpRequestMessage(HttpMethod.Put, "https://api.github.com/repos/" + Repo + "/contents/" + name)
            {
                Content = new StringContent(koerper.ToJsonString(), Encoding.UTF8, "application/json"),
            };
            anfrage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", schluessel);
            anfrage.Headers.TryAddWithoutValidation("Accept", "application/vnd.github+json");
            anfrage.Headers.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
            anfrage.Headers.TryAddWithoutValidation("User-Agent", "Fachinformatiker-GodotProbe");
            try
            {
                using var antwort = await client.SendAsync(anfrage).ConfigureAwait(false);
                if (antwort.IsSuccessStatusCode)
                {
                    return "Bericht gesendet: " + name;
                }
                if ((int)antwort.StatusCode == 422)
                {
                    continue;
                }
                return "Bericht nicht gesendet (GitHub " + (int)antwort.StatusCode + ").";
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
            {
                return "Bericht nicht gesendet (keine Verbindung).";
            }
        }
        return "Bericht nicht gesendet (Name belegt).";
    }
}
