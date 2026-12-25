namespace Lernplattform.GodotEngine;

/// <summary>
/// Raster der Durchsicht im Godot-Teil (A 1.58.3, Sammelliste 579, Weisung P12-844: Nico Frage 1 = b). Bis A 1.58.2 fiel bei einem
/// durchsichtigen Haus jedes zweite Pixel weg (Schachbrett 1x1). Die Grafikkarte rechnet Pixel aber in kleinen Bloecken: mit dem
/// feinen Schachbrett musste sie Haus UND Szene dahinter fast ganz rechnen (Messung P3-15: Bild 144 statt 94 ms). Jetzt fallen
/// Felder von 4x4 Pixeln im Wechsel weg; ganze Bloecke entfallen, das Bild kostet etwa so viel wie ohne Durchsicht (96 ms).
/// Die App (Avalonia) bleibt beim Schachbrett 1x1. Ohne Godot (Tests in Lernplattform.Tests). Seit A 1.67.9 ohne discard
/// (<see cref="OhneDiscard"/>); <see cref="Block"/> mit discard bleibt nur fuer die Gegenprobe <c>--durch-discard</c> (Weg bis A 1.67.8).
/// </summary>
public static class DurchRaster
{
    /// <summary>
    /// Nur Gegenprobe <c>--durch-discard</c> (seit A 1.67.9). A 1.59.1 (Weisung P12-863 Punkt 1): Zeichen-Rang der Durchsicht-Variante (Godot RenderPriority, -128 = vor allen anderen
    /// undurchsichtigen Flaechen). Ein Programm mit discard laesst die Grafikkarte verdeckte Bildpunkte nicht vorab verwerfen; wird das
    /// durchsichtige Haus zuerst gezeichnet, liegen seine undurchsichtigen Bildpunkte schon in der Tiefe, wenn die Szene dahinter kommt,
    /// und die Grafikkarte verwirft sie dort wieder vorab. Gleiches Bild (Pixelvergleich), nur die Reihenfolge.
    /// </summary>
    public const int Rang = -128;

    /// <summary>Kantenlaenge eines Felds in Pixeln.</summary>
    public const int Feld = 4;

    /// <summary>Block des erzeugten Stadt-Shaders (Schachbrett 1x1, wie die App).</summary>
    public const string AlterBlock = "    if (uDurch > 0.5 && mod(floor(FRAGCOORD.x) + floor(FRAGCOORD.y), 2.0) < 0.5) {\n        discard;\n    }\n";

    /// <summary>Block des Godot-Teils: Felder von <see cref="Feld"/> x <see cref="Feld"/> Pixeln im Wechsel.</summary>
    public const string Block = "    if (uDurch > 0.5 && mod(floor(FRAGCOORD.x * 0.25) + floor(FRAGCOORD.y * 0.25), 2.0) < 0.5) {\n        discard;\n    }\n";

    /// <summary>Shader-Text mit Raster: ein vorhandener alter Block wird ersetzt, fehlt er, kommt der Block an den Anfang von fragment().</summary>
    public static string Einsetzen(string code)
    {
        code = code.Replace("\r", "", StringComparison.Ordinal).Replace(AlterBlock, Block, StringComparison.Ordinal);
        if (code.Contains("uDurch > 0.5", StringComparison.Ordinal))
        {
            return code;
        }
        const string Anfang = "void fragment() {\n";
        var a = code.IndexOf(Anfang, StringComparison.Ordinal);
        return a < 0 ? code : code.Insert(a + Anfang.Length, Block);
    }

    /// <summary>
    /// A 1.67.9 (Weisung GU-45br, Nico 25.12.2026 20:53 MEZ "im Kern beheben"): Durchsicht OHNE discard. Bis A 1.67.8 warf das
    /// Programm der Durchsicht-Variante die Bildpunkte der Felder mit discard weg (<see cref="Block"/>). Lenovo-Bericht A 1.67.8: mit
    /// Durchsicht steigt die GPU-Zeit von 21-22 auf 30-36 ms, die CPU nur um 1-2 ms, auf jedem der vier Gitter-Wege und im Guckloch;
    /// die Reihenfolge (Haus zuerst) und der Tiefen-Vorpass aendern daran wenig (bester Weg 83 %). Ein Programm mit discard nimmt
    /// Grafikchips wie dem Mali die fruehe Tiefenpruefung und das fruehe Verwerfen verdeckter Bildpunkte (Mali: "late ZS",
    /// Forward Pixel Kill aus) fuer das ganze Haus mit allen seinen Schichten (Aussenwand, Innenwaende, Decken). Jetzt nimmt das
    /// Haus Godots eigenen Weg fuer Durchsichtiges: das Programm setzt ALPHA (1 = Haus, 0 = Feld frei), Godot zeichnet es damit im
    /// Durchgang fuer Durchsichtiges NACH allen undurchsichtigen Flaechen (Figur, Strasse, Haeuser dahinter sind dann schon im Bild)
    /// und mischt: in den freien Feldern bleibt das Bild dahinter, sonst steht das Haus (ALPHA 1 = genau seine Farbe). Kein discard
    /// mehr im Programm, die Tiefe schreibt das Haus sofort (<c>depth_draw_always</c>, seine eigenen hinteren Waende werden so frueh
    /// verworfen). In den freien Feldern rechnet das Programm nichts (Rest des Programms im else-Zweig). Gleiche Felder wie bis A 1.67.8
    /// (<see cref="Weg"/>), gleiches Bild (Bildvergleich <c>bilderprobe.sh durchsicht</c> gegen <c>--durch-discard</c>).
    /// </summary>
    public const string AlphaBlock =
        "    ALPHA = 1.0;\n" +
        "    if (uDurch > 0.5 && mod(floor(FRAGCOORD.x * 0.25) + floor(FRAGCOORD.y * 0.25), 2.0) < 0.5) {\n" +
        "        ALPHA = 0.0;\n" +
        "    } else {\n";

    /// <summary>Ende des else-Zweigs von <see cref="AlphaBlock"/>, direkt vor der schliessenden Klammer von fragment().</summary>
    public const string AlphaEnde = "    }\n";

    /// <summary>
    /// Shader-Text der Durchsicht ohne discard (<see cref="AlphaBlock"/>): ein vorhandener Raster-Block mit discard (<see cref="AlterBlock"/>,
    /// <see cref="Block"/>) faellt weg, der ganze Rumpf von fragment() kommt in den else-Zweig, in render_mode wird
    /// <c>depth_draw_opaque</c> zu <c>depth_draw_always</c> (sonst schriebe Godot im Durchgang fuer Durchsichtiges keine Tiefe, und
    /// hintere Waende des Hauses ueberdeckten vordere). Ohne fragment() oder bei unpaarigen Klammern unveraendert.
    /// </summary>
    public static string OhneDiscard(string code)
    {
        code = code.Replace("\r", "", StringComparison.Ordinal);
        if (code.Contains(AlphaBlock, StringComparison.Ordinal))
        {
            return code;
        }
        code = code.Replace(AlterBlock, "", StringComparison.Ordinal).Replace(Block, "", StringComparison.Ordinal);
        const string Anfang = "void fragment() {\n";
        var a = code.IndexOf(Anfang, StringComparison.Ordinal);
        if (a < 0 || RumpfEnde(code, a + Anfang.Length) is not { } ende)
        {
            return code;
        }
        code = code.Insert(ende, AlphaEnde).Insert(a + Anfang.Length, AlphaBlock);
        var r = code.IndexOf("render_mode ", StringComparison.Ordinal);
        var re = r < 0 ? -1 : code.IndexOf(';', r);
        if (re < 0)
        {
            return code;
        }
        var zeile = code[r..re];
        var neu = zeile.Contains("depth_draw_", StringComparison.Ordinal)
            ? zeile.Replace("depth_draw_opaque", "depth_draw_always", StringComparison.Ordinal).Replace("depth_draw_never", "depth_draw_always", StringComparison.Ordinal)
            : zeile + ", depth_draw_always";
        return code[..r] + neu + code[re..];
    }

    /// <summary>Index der schliessenden Klammer des Rumpfs, der bei <paramref name="start"/> beginnt (Kommentare zaehlen nicht), sonst null.</summary>
    private static int? RumpfEnde(string code, int start)
    {
        var tiefe = 1;
        for (var i = start; i < code.Length; i++)
        {
            if (code[i] == '/' && i + 1 < code.Length && code[i + 1] == '/')
            {
                var nl = code.IndexOf('\n', i);
                if (nl < 0)
                {
                    return null;
                }
                i = nl;
                continue;
            }
            if (code[i] == '/' && i + 1 < code.Length && code[i + 1] == '*')
            {
                var ze = code.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (ze < 0)
                {
                    return null;
                }
                i = ze + 1;
                continue;
            }
            if (code[i] == '{')
            {
                tiefe++;
            }
            else if (code[i] == '}' && --tiefe == 0)
            {
                return i;
            }
        }
        return null;
    }

    /// <summary>Faellt das Pixel (x, y) bei Durchsicht weg? Gleiche Rechnung wie <see cref="Block"/>.</summary>
    public static bool Weg(int x, int y) => ((x / Feld) + (y / Feld)) % 2 == 0;
}
