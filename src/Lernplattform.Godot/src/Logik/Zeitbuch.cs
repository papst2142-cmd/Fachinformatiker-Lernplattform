using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Umstieg Godot (Weisung GU-16 Punkt 1): wo bleibt die Zeit eines Start-Test-Schritts? Benannte Abschnitte der Spiel-Logik
/// (Stoppuhr um einen Aufruf) werden je Bild gesammelt; der Start-Test schreibt fuer jeden Schritt die Bilder mit ihrer Dauer,
/// den gemessenen Abschnitten und dem Rest (Godot selbst: Anordnen der Bedienelemente, Zeichnen, Treiber, Shader uebersetzen).
/// Nur eine Messung: aendert kein Ergebnis und keinen Ablauf; aus ist sie ohne <see cref="An"/> (nichts wird gesammelt).
/// </summary>
public static class Zeitbuch
{
    private static readonly Dictionary<string, double> s_bild = new(StringComparer.Ordinal);

    /// <summary>Nur im Start-Test an (nur Haupt-Strang).</summary>
    public static bool An { get; set; }

    /// <summary>Abschnitt messen: <c>using (Zeitbuch.Abschnitt("Tafel bauen")) { ... }</c>.</summary>
    public static Messer Abschnitt(string name) => An ? new Messer(name, Stopwatch.GetTimestamp()) : default;

    /// <summary>Eine Dauer von aussen eintragen (z. B. ein Hintergrund-Strang, der fertig wurde).</summary>
    public static void Eintragen(string name, double ms)
    {
        if (An)
        {
            s_bild[name] = s_bild.GetValueOrDefault(name) + ms;
        }
    }

    /// <summary>Die Abschnitte des letzten Bilds nehmen und leeren.</summary>
    public static IReadOnlyDictionary<string, double> BildNehmen()
    {
        var kopie = new Dictionary<string, double>(s_bild, StringComparer.Ordinal);
        s_bild.Clear();
        return kopie;
    }

    /// <summary>Stoppuhr eines Abschnitts (Struktur, ohne Speicher je Aufruf).</summary>
    public readonly struct Messer(string? name, long ab) : IDisposable
    {
        public void Dispose()
        {
            if (name is not null)
            {
                Eintragen(name, Stopwatch.GetElapsedTime(ab).TotalMilliseconds);
            }
        }
    }

    /// <summary>Ein Bild eines Schritts: Dauer, gemessene Abschnitte, Zahl neu uebersetzter Shader-Pipelines.</summary>
    public sealed record Bild(double Ms, IReadOnlyDictionary<string, double> Teile, long Pipelines);

    /// <summary>
    /// Zeile je Schritt: alle Bilder ab 20 ms (sonst nur gezaehlt), je Bild die Abschnitte ab 1 ms absteigend und der Rest
    /// (Bilddauer minus Summe der Abschnitte). Hauptabschnitte (ohne "/") zaehlen zur Summe; Unterabschnitte "a/b" liegen in
    /// ihrem Hauptabschnitt und werden nur gezeigt.
    /// </summary>
    public static string Zerlegung(string schritt, IReadOnlyList<Bild> bilder)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        var summe = bilder.Sum(b => b.Ms);
        sb.Append(inv, $"ZERLEGUNG {schritt}: {bilder.Count} Bilder, {summe:0} ms");
        var klein = 0;
        var kleinMs = 0.0;
        for (var i = 0; i < bilder.Count; i++)
        {
            var b = bilder[i];
            if (b.Ms < 20)
            {
                klein++;
                kleinMs += b.Ms;
                continue;
            }
            var haupt = b.Teile.Where(t => !t.Key.Contains('/', StringComparison.Ordinal)).Sum(t => t.Value);
            sb.Append(inv, $" | Bild {i + 1} {b.Ms:0} ms:");
            foreach (var (n, ms) in b.Teile.Where(t => t.Value >= 1).OrderByDescending(t => t.Value))
            {
                sb.Append(inv, $" {n} {ms:0};");
            }
            sb.Append(inv, $" Rest Godot {Math.Max(0, b.Ms - haupt):0}");
            if (b.Pipelines > 0)
            {
                sb.Append(inv, $" (Shader neu {b.Pipelines})");
            }
        }
        if (klein > 0)
        {
            sb.Append(inv, $" | {klein} Bilder unter 20 ms zusammen {kleinMs:0} ms");
        }
        return sb.ToString();
    }
}
