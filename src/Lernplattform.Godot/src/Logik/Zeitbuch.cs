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

    /// <summary>Ein Bild als Text: "<c>1157 ms: Logik 1100; Logik/Haken 900; Rest Godot 57 (Shader neu 3)</c>" (Abschnitte ab 1 ms
    /// absteigend; Rest = Bilddauer minus Summe der Hauptabschnitte).</summary>
    public static string BildText(Bild b)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        var haupt = b.Teile.Where(t => !t.Key.Contains('/', StringComparison.Ordinal)).Sum(t => t.Value);
        sb.Append(inv, $"{b.Ms:0} ms:");
        foreach (var (n, ms) in b.Teile.Where(t => t.Value >= 1).OrderByDescending(t => t.Value))
        {
            sb.Append(inv, $" {n} {ms:0};");
        }
        sb.Append(inv, $" Rest Godot {Math.Max(0, b.Ms - haupt):0}");
        if (b.Pipelines > 0)
        {
            sb.Append(inv, $" (Shader neu {b.Pipelines})");
        }
        return sb.ToString();
    }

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
            sb.Append(inv, $" | Bild {i + 1} ").Append(BildText(b));
        }
        if (klein > 0)
        {
            sb.Append(inv, $" | {klein} Bilder unter 20 ms zusammen {kleinMs:0} ms");
        }
        return sb.ToString();
    }
}

/// <summary>
/// A 1.66.1 (Weisung GU-29 Punkt 2, Nico 19.12.2026: GU-18 Frage 3 = a; Lenovo A 1.66.0: ein Bild von 1,16 s etwa 7,5 s nach dem ersten
/// Stadtbild, Teil unbekannt). Im echten Spiel laeuft das <see cref="Zeitbuch"/> die ersten <see cref="DauerS"/> Sekunden ab dem ersten
/// Stadtbild; jedes Bild ab <see cref="AbMs"/> ms steht zerlegt (Abschnitte der Spiel-Logik, Rest Godot, neu uebersetzte Programme) im
/// Bericht (godot_bilder.log). Nur Messung: aendert keinen Ablauf. Hoechstens <see cref="Max"/> Bilder (die ersten bleiben).
/// </summary>
public sealed class ZeitbuchStart
{
    public const double DauerS = 30, AbMs = 300;
    public const int Max = 40;

    private readonly List<string> _bilder = [];
    private int _weitere, _gesehen;

    /// <summary>Sind die <see cref="DauerS"/> Sekunden vorbei?</summary>
    public bool Fertig { get; private set; }

    /// <summary>
    /// Ein Bild: Sekunden ab Prozessstart und ab dem ersten Stadtbild (Ende des Bilds) und das Bild. Gibt false zurueck, sobald die Zeit
    /// vorbei ist (dann zaehlt das Bild nicht mehr).
    /// </summary>
    public bool Bild(double abProzessS, double abStadtbildS, Zeitbuch.Bild b)
    {
        if (Fertig)
        {
            return false;
        }
        if (abStadtbildS > DauerS)
        {
            Fertig = true;
            return false;
        }
        _gesehen++;
        if (b.Ms < AbMs)
        {
            return true;
        }
        if (_bilder.Count >= Max)
        {
            _weitere++;
            return true;
        }
        _bilder.Add(string.Create(CultureInfo.InvariantCulture, $"  {abStadtbildS:0.00} s nach erstem Stadtbild ({abProzessS:0.00} s ab Prozessstart): ") + Zeitbuch.BildText(b));
        return true;
    }

    /// <summary>Zeilen fuer den Bericht (Kopf und je Bild eine Zeile); leer, bevor ein Bild gemessen wurde.</summary>
    public IReadOnlyList<string> Zeilen()
    {
        if (_gesehen == 0)
        {
            return [];
        }
        var z = new List<string>
        {
            string.Create(CultureInfo.InvariantCulture,
                $"Zeitbuch Start (erste {DauerS:0} s ab erstem Stadtbild{(Fertig ? "" : ", laeuft noch")}, {_gesehen} Bilder, {_bilder.Count + _weitere} ab {AbMs:0} ms{(_weitere > 0 ? $", davon {_weitere} nicht aufgefuehrt" : "")}; Logik = Spiel-Logik mit Unterabschnitten, Rest Godot = Zeichnen, Treiber, Shader):"),
        };
        z.AddRange(_bilder);
        return z;
    }
}
