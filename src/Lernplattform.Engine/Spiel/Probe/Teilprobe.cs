using System.Globalization;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Weisung B-08 Punkt 2 / B-09 (2a, Lenovo TB311FU Mali-G52): GPU-Zeit je Teil des Bilds. Auf einer Kachel-GPU misst eine
/// Zeitabfrage um einzelne Aufrufe im selben Durchgang nicht die Rechenzeit der Bildpunkte; darum zeichnet das Spiel einmal je
/// Version dasselbe Bild mehrmals in seinen eigenen Bildspeicher: ganz, ohne die Netze mit dem Boden-Programm, ohne die mit dem
/// Haus-Programm und ohne die mit dem Baum-Programm. Der Unterschied zum ganzen Bild ist der Anteil des Teils. Hier nur die Rechnung
/// und die Zeile im Bericht (ohne Grafikkarte pruefbar).
/// </summary>
public static class Teilprobe
{
    /// <summary>Datei im Datenordner: Version und Ergebniszeile (einmal je Version).</summary>
    public const string Datei = "shader_teilprobe.txt";

    /// <summary>So oft wird jede Art gezeichnet; gilt die kleinste Zeit (Ausreisser durch Takt oder Waerme nach oben).</summary>
    public const int Runden = 2;

    /// <summary>Erst nach so vielen Bildern draussen (Stadt geladen, Shader uebersetzt, Takt eingeschwungen).</summary>
    public const int NachBildern = 150;

    /// <summary>Zeile, solange nicht gemessen wurde.</summary>
    public const string NochNicht = "Teilprobe (GPU-Zeit je Teil): noch nicht gemessen (einmal je Version, draußen, Auflösung unter 100 %, OpenGL)";

    /// <summary>
    /// Zeile aus den Zeiten in Millisekunden: <paramref name="ganz"/> = ganzes Bild, die anderen = Bild ohne den Teil.
    /// Anteil = ganz minus ohne (nie unter 0); Rest = ganz minus die drei Anteile (Netze mit vollem Programm, Figuren, Saetze).
    /// </summary>
    public static string Zeile(string version, int breite, int hoehe, double ganz, double ohneBoden, double ohneHaus, double ohneBaum)
    {
        var boden = Math.Max(0, ganz - ohneBoden);
        var haus = Math.Max(0, ganz - ohneHaus);
        var baum = Math.Max(0, ganz - ohneBaum);
        var rest = Math.Max(0, ganz - boden - haus - baum);
        return string.Create(CultureInfo.InvariantCulture,
            $"Teilprobe (GPU-Zeit je Teil, {version}, {breite}x{hoehe}): ganzes Bild {ganz:0.0} ms; Anteil Boden {boden:0.0}, Häuser {haus:0.0}, Bäume {baum:0.0}, Rest {rest:0.0} ms (kleinste aus {Runden})");
    }

    /// <summary>
    /// Sammelliste 529: zweite Messung derselben Bilder als Wandzeit (Zeichnen bis glFinish fertig), Anhang an die Zeile. Sie
    /// zaehlt auch, wenn ein Treiber die Zeitabfrage falsch fuellt (Lenovo A 1.53.3: Anteile je 0.0 ms; llvmpipe misst sie fast 0).
    /// </summary>
    public static string WandAnhang(double ganz, double ohneBoden, double ohneHaus, double ohneBaum)
    {
        var boden = Math.Max(0, ganz - ohneBoden);
        var haus = Math.Max(0, ganz - ohneHaus);
        var baum = Math.Max(0, ganz - ohneBaum);
        var rest = Math.Max(0, ganz - boden - haus - baum);
        return string.Create(CultureInfo.InvariantCulture,
            $"; Wandzeit bis glFinish: ganzes Bild {ganz:0.0} ms; Anteil Boden {boden:0.0}, Häuser {haus:0.0}, Bäume {baum:0.0}, Rest {rest:0.0} ms");
    }

    /// <summary>Gespeicherte Zeile fuer <paramref name="version"/> aus dem Inhalt der Datei; null = fuer diese Version noch keine.</summary>
    public static string? Gespeichert(string? inhalt, string version)
    {
        if (inhalt is null)
        {
            return null;
        }
        var z = inhalt.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return z.Length >= 2 && z[0] == "Version " + version ? z[1] : null;
    }

    /// <summary>Inhalt der Datei.</summary>
    public static string Inhalt(string version, string zeile) => "Version " + version + "\n" + zeile + "\n";
}
