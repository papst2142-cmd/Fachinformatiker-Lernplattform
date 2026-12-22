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

    /// <summary>
    /// A 1.67.0 (Weisung GU-45f, Nico 21.12.2026 17:40 MEZ: GU-49 Frage 1 a): Guckloch um die Figur. Nur in einem Kreis fester
    /// Bildgroesse (Radius <c>uLochR</c> als Anteil der Bildhoehe, Mitte <c>uLochMitte</c> in Bildkoordinaten 0..1, je Bild aus der
    /// Lage der Figur) fallen Felder des Rasters weg; aussen bleibt das Haus voll. Der Preis haengt so am Kreis, nicht an der
    /// Bildflaeche des Hauses (waechst beim Heranzoomen nicht). Rand weich (<c>uLochWeich</c> = 1): im aeusseren Viertel faellt nur
    /// jedes vierte Feld weg; hart (0): bis zum Rand das volle Raster. Ohne Vorpass-Zeile (GU-45f Punkt 1).
    /// </summary>
    public const string LochUniforms = "uniform vec2 uLochMitte = vec2(0.5, 0.5);\nuniform float uLochR = 1000.0;\nuniform float uLochWeich = 1.0;\n";

    /// <summary>Block des Gucklochs am Anfang von fragment() (ersetzt <see cref="Block"/>).</summary>
    public const string LochBlock =
        "    if (uDurch > 0.5) {\n" +
        "        float lochD = length((SCREEN_UV - uLochMitte) * VIEWPORT_SIZE) / (uLochR * VIEWPORT_SIZE.y);\n" +
        "        vec2 lochF = floor(FRAGCOORD.xy * 0.25);\n" +
        "        bool lochRaster = mod(lochF.x + lochF.y, 2.0) < 0.5;\n" +
        "        bool lochDuenn = mod(lochF.x, 2.0) < 0.5 && mod(lochF.y, 2.0) < 0.5;\n" +
        "        if (lochD < 1.0 && (lochD < 1.0 - 0.25 * uLochWeich ? lochRaster : lochDuenn)) {\n" +
        "            discard;\n" +
        "        }\n" +
        "    }\n";

    /// <summary>Vorgaben des Gucklochs: Radius als Anteil der Bildhoehe, Rand weich.</summary>
    public const float LochRadius = 0.22f;

    /// <summary>
    /// Radius ohne Guckloch (A 1.67.0, Lauf 1705): das Programm ohne Vorpass-Zeile hat den Guckloch-Block immer; ohne Guckloch ist der
    /// Kreis so gross, dass jeder Bildpunkt weit innen liegt und das volle Raster gilt (gleiche Felder wie <see cref="Block"/>). So
    /// braucht das Guckloch kein eigenes Programm (vorher 8 Programme mehr vorzuwaermen: der kalte Start war nicht mehr vor dem ersten
    /// Gehen fertig, ein Bild stand 469/609 ms). Das Guckloch setzt nur den Radius.
    /// </summary>
    public const float LochAus = 1000f;

    /// <summary>Shader-Text mit Guckloch statt Raster (aus dem Text mit <see cref="Block"/>, sonst unveraendert).</summary>
    public static string MitLoch(string code)
    {
        code = Einsetzen(code);
        if (!code.Contains(Block, StringComparison.Ordinal))
        {
            return code;
        }
        code = code.Replace(Block, LochBlock, StringComparison.Ordinal);
        const string Anfang = "void fragment() {\n";
        var a = code.IndexOf(Anfang, StringComparison.Ordinal);
        return a < 0 ? code : code.Insert(a, LochUniforms);
    }

    /// <summary>Faellt das Pixel (x, y) im Guckloch weg? Gleiche Rechnung wie <see cref="LochBlock"/> (Abstand d zur Mitte in
    /// Radien).</summary>
    public static bool LochWeg(int x, int y, double d, bool weich)
    {
        var (fx, fy) = (x / Feld, y / Feld);
        return d < 1 && (d < 1 - (weich ? 0.25 : 0) ? (fx + fy) % 2 == 0 : fx % 2 == 0 && fy % 2 == 0);
    }

    /// <summary>Faellt das Pixel (x, y) bei Durchsicht weg? Gleiche Rechnung wie <see cref="Block"/>.</summary>
    public static bool Weg(int x, int y) => ((x / Feld) + (y / Feld)) % 2 == 0;
}
