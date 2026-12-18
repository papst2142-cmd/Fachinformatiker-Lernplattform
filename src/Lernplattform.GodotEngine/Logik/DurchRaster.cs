namespace Lernplattform.GodotEngine;

/// <summary>
/// Raster der Durchsicht im Godot-Teil (A 1.58.3, Sammelliste 579, Weisung P12-844: Nico Frage 1 = b). Bis A 1.58.2 fiel bei einem
/// durchsichtigen Haus jedes zweite Pixel weg (Schachbrett 1x1). Die Grafikkarte rechnet Pixel aber in kleinen Bloecken: mit dem
/// feinen Schachbrett musste sie Haus UND Szene dahinter fast ganz rechnen (Messung P3-15: Bild 144 statt 94 ms). Jetzt fallen
/// Felder von 4x4 Pixeln im Wechsel weg; ganze Bloecke entfallen, das Bild kostet etwa so viel wie ohne Durchsicht (96 ms).
/// Die App (Avalonia) bleibt beim Schachbrett 1x1. Ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public static class DurchRaster
{
    /// <summary>
    /// A 1.59.1 (Weisung P12-863 Punkt 1): Zeichen-Rang der Durchsicht-Variante (Godot RenderPriority, -128 = vor allen anderen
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
    /// A 1.66.0 (Weisung GU-09, Lenovo: ein durchsichtiges Haus halbiert die Bilder/s): Zeile, die das Programm der Durchsicht-Variante in
    /// den Schablonenpuffer schreiben laesst. Sie aendert kein Bild (niemand liest den Wert), aber Godot (Compatibility) zeichnet in jedem Bild
    /// mit einer solchen undurchsichtigen Flaeche zuerst nur die Tiefe aller undurchsichtigen Flaechen (Tiefen-Vorpass,
    /// <c>used_opaque_stencil</c> in <c>rasterizer_scene_gles3.cpp</c>). Am PC laeuft dieser Vorpass immer; fuer Mali, Adreno, PowerVR und
    /// Apple schaltet Godot ihn ab (<c>rendering/driver/depth_prepass/disable_for_vendors</c>). Ohne Vorpass rechnet die Grafikkarte in den
    /// Loechern des Rasters alles, was hinter dem Haus liegt, Schicht fuer Schicht (discard nimmt ihr die fruehe Tiefenpruefung am Haus);
    /// mit Vorpass rechnet sie je Bildpunkt nur noch die sichtbare Flaeche. Nur in Bildern mit Durchsicht.
    /// </summary>
    public const string Vorpass = "stencil_mode write, compare_always, 1;\n";

    /// <summary>Shader-Text mit <see cref="Vorpass"/> direkt nach der Zeile render_mode (einmal; ohne render_mode unveraendert).</summary>
    public static string MitVorpass(string code)
    {
        if (code.Contains(Vorpass, StringComparison.Ordinal))
        {
            return code;
        }
        var a = code.IndexOf("render_mode ", StringComparison.Ordinal);
        var e = a < 0 ? -1 : code.IndexOf(";\n", a, StringComparison.Ordinal);
        return e < 0 ? code : code.Insert(e + 2, Vorpass);
    }

    /// <summary>
    /// Weisung GU-12 Punkt 2 (Frage 1 = a): braucht dieses Geraet <see cref="Vorpass"/>? Genau dann, wenn Godot den Tiefen-Vorpass abschaltet,
    /// mit derselben Regel und derselben Liste wie Godot (<c>drivers/gles3/storage/config.cpp</c>, zur Laufzeit gelesen, nicht doppelt
    /// gepflegt): nur im Compatibility-Weg (Treiber <c>opengl3*</c>; Vulkan, Metal und D3D12 kennen die Liste nicht), wenn
    /// <c>rendering/driver/depth_prepass/enable</c> aus ist oder der Name des Grafikchips (GL_RENDERER) einen Eintrag aus
    /// <c>rendering/driver/depth_prepass/disable_for_vendors</c> enthaelt (Gross/klein egal, Leerzeichen am Rand weg, leere Eintraege nicht).
    /// Am PC (Vorpass laeuft ohnehin) bleibt die Durchsicht-Variante damit wie vor GU-09.
    /// </summary>
    public static bool VorpassNoetig(string treiber, string adapter, bool vorpassAn, string liste)
    {
        if (!treiber.StartsWith("opengl3", StringComparison.Ordinal))
        {
            return false;
        }
        if (!vorpassAn)
        {
            return true;
        }
        foreach (var eintrag in liste.Split(','))
        {
            var v = eintrag.Trim();
            if (v.Length > 0 && adapter.Contains(v, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Faellt das Pixel (x, y) bei Durchsicht weg? Gleiche Rechnung wie <see cref="Block"/>.</summary>
    public static bool Weg(int x, int y) => ((x / Feld) + (y / Feld)) % 2 == 0;
}
