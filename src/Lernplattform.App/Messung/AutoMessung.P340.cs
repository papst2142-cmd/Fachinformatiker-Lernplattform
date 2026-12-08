using System.Text.RegularExpressions;
using Avalonia.OpenGL;
using Lernplattform.Spiel;
using Lernplattform.Views;

namespace Lernplattform.Messung;

/// <summary>
/// Patch A 0.75.1 (Sammelliste 340, Pixelfehler am Galaxy Tab A8 mit Mali-G52): unter OpenGL ES bekommt jeder Ecken-Shader
/// (Stadt, Autos, Instanzen) den Kopf <c>precision highp float;</c> und nie mediump; der Pixel-Shader bleibt mediump, am
/// PC (Desktop-GLSL) bleibt jeder Kopf wie bis A 0.75.0. Gegenprobe: der Kopf bis A 0.75.0 (mediump vor dem Ecken-Shader)
/// wird erkannt. Dazu steht nach dem ersten Bild die Zeile „Tiefe: &lt;n&gt; Bit“ im Kopf von spiel_bilder.log.
/// </summary>
public static partial class AutoMessung
{
    private static async Task<int> GenauigkeitAsync(MainView ansicht)
    {
        var funde = 0;
        void Pruefe(string punkt, bool ok, string wert)
        {
            Messwerte.Notiere("Spiel: Genauigkeit " + punkt + ": " + wert);
            if (!ok)
            {
                Messwerte.Notiere("  FEHLER: Spiel Genauigkeit " + punkt + ": " + wert);
                funde++;
            }
        }
        var es = new GlVersion(GlProfileType.OpenGLES, 3, 0);
        var pc = new GlVersion(GlProfileType.OpenGL, 3, 3);
        const string pixelKopfEs = "#version 300 es\nprecision mediump float;\n";
        foreach (var (name, autos, instanzen) in new[] { ("Stadt", false, false), ("Autos", true, false), ("Instanzen", false, true) })
        {
            var (ecke, pixel) = StadtFlaeche.Quellen(true, es, autos, instanzen);
            var fehler = StadtFlaeche.EckenKopfFehler(ecke);
            Pruefe("Ecken-Shader ES " + name, fehler is null, fehler ?? "highp, kein mediump");
            Pruefe("Pixel-Shader ES " + name, pixel.StartsWith(pixelKopfEs, StringComparison.Ordinal), pixel.StartsWith(pixelKopfEs, StringComparison.Ordinal) ? "mediump wie bis A 0.75.0" : "Kopf geaendert");
            var (eckePc, pixelPc) = StadtFlaeche.Quellen(false, pc, autos, instanzen);
            var pcGleich = eckePc.StartsWith("#version 330 core\n", StringComparison.Ordinal) && pixelPc.StartsWith("#version 330 core\n", StringComparison.Ordinal)
                && !eckePc.Contains("precision", StringComparison.Ordinal) && !pixelPc.Contains("precision", StringComparison.Ordinal)
                && eckePc[eckePc.IndexOf('\n')..] == ecke[ecke.IndexOf('\n', ecke.IndexOf('\n') + 1)..]
                && pixelPc[pixelPc.IndexOf('\n')..] == pixel[pixel.IndexOf('\n', pixel.IndexOf('\n') + 1)..];
            Pruefe("PC unveraendert " + name, pcGleich, pcGleich ? "Kopf #version 330 core ohne precision, Rumpf gleich ES" : "Kopf oder Rumpf am PC anders");
            // Gegenprobe: der Kopf bis A 0.75.0 (mediump auch vor dem Ecken-Shader) faellt auf
            var alt = "#version 300 es\nprecision mediump float;\n" + ecke[ecke.IndexOf('\n', ecke.IndexOf('\n') + 1)..].TrimStart('\n');
            var altFehler = StadtFlaeche.EckenKopfFehler(alt);
            Pruefe("Gegenprobe Kopf bis A 0.75.0 " + name, altFehler is not null, altFehler ?? "NICHT erkannt");
            // A 1.51.0 (Lauf 1447): ohne Grafikkarte fallen alle Texturteile schon beim Uebersetzen weg; mit Grafikkarte ist der
            // Rumpf nach dem Vorverarbeiten Zeile fuer Zeile der volle Shader (nur die OHNE_TEX-Zeilen kommen hinzu)
            var (_, ohne) = StadtFlaeche.Quellen(true, es, autos, instanzen, ohneTex: true);
            var ohneTex = OhneTexVorverarbeiten(ohne, definiert: true);
            var ohneOk = ohne.Contains("#define OHNE_TEX", StringComparison.Ordinal) && !ohneTex.Contains("texture(uTexFarbe", StringComparison.Ordinal)
                && !ohneTex.Contains("texture(uTexTiefe", StringComparison.Ordinal) && ohneTex.Contains("bool mitTex = false;", StringComparison.Ordinal);
            Pruefe("Shader ohne Texturteile " + name, ohneOk, ohneOk ? "keine Textur-Lesung, mitTex fest aus" : "Texturteile bleiben");
            var vollTex = OhneTexVorverarbeiten(pixel, definiert: false);
            var vollOk = !pixel.Contains("#define OHNE_TEX", StringComparison.Ordinal) && pixel.Contains("\n#define JZ 1\n", StringComparison.Ordinal)
                && !vollTex.Contains("#define", StringComparison.Ordinal) && vollTex.Contains("texture(uTexFarbe", StringComparison.Ordinal)
                && vollTex.Contains("bool mitTex = uTexAn > 0.5;", StringComparison.Ordinal) && !vollTex.Contains("bool mitTex = false;", StringComparison.Ordinal)
                && vollTex == string.Join('\n', NurNiedrigWeg(pixel).Split('\n').Where(z => !z.TrimStart().StartsWith('#') || z.StartsWith("#version", StringComparison.Ordinal))
                    .Where(z => z.Trim() != "bool mitTex = false;"));
            Pruefe("Shader mit Texturen voll " + name, vollOk, vollOk ? "alle Texturteile da" : "Texturteile fehlen");
        }
        var seite = await SpielSeiteAsync(ansicht);
        if (seite?.Spiel is null)
        {
            Messwerte.Notiere("  FEHLER: Spiel Genauigkeit: Spielseite nicht gebaut");
            return funde + 1;
        }
        if (!await GlAbwartenAsync(seite))
        {
            Messwerte.Notiere("Spiel: Genauigkeit Zeile Tiefe nicht geprueft (ohne 3D kein Bild)");
            return funde;
        }
        for (var i = 0; i < 3; i++)
        {
            await seite.Flaeche.NaechstesBildAsync();
        }
        var zeilen = seite.Flaeche.GenauigkeitZeilen;
        // die Stadt zeichnet mit Tiefenpruefung: 0 Bit oder „unbekannt“ hiesse, die Abfrage selbst ist falsch
        var treffer = Regex.Match(zeilen, @"^Tiefe: (\d+) Bit", RegexOptions.Multiline);
        var tiefeOk = treffer.Success && int.Parse(treffer.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) >= 16
            && seite.Flaeche.Zeiten.Text().Contains(zeilen, StringComparison.Ordinal);
        Pruefe("spiel_bilder.log", tiefeOk, "\"" + zeilen.Replace("\n", " | ", StringComparison.Ordinal) + "\"");
        var ohneKarte = !Core.Spiel.Probe.Grafikstufen.TexturenErlaubt(seite.Flaeche.GlRenderer, out _);
        Pruefe("Shader dieser Flaeche", seite.Flaeche.ShaderOhneTex == ohneKarte,
            (seite.Flaeche.ShaderOhneTex ? "ohne Texturteile" : "voll") + " (Renderer \"" + seite.Flaeche.GlRenderer + "\", ohne Grafikkarte " + (ohneKarte ? "ja" : "nein") + ")");
        return funde;
    }

    private static string NurNiedrigWeg(string pixel) =>
        // B-13: der Block "#ifdef OHNE_NORMALMAPS" (Schnee-Fund F1) gehoert nur zur Grafikstufe Niedrig, nie zum vollen Shader
        Regex.Replace(pixel, @"\n[ \t]*#ifdef OHNE_NORMALMAPS\n.*?\n[ \t]*#endif(?=\n)", "", RegexOptions.Singleline);

    /// <summary>
    /// A 1.51.0: die OHNE_TEX-Zeilen des Pixel-Shaders wie der Treiber vorverarbeiten (#ifdef/#ifndef/#else/#endif;
    /// #version bleibt, #define OHNE_* und #define JZ fallen weg). A 1.53.3 (B-08 B3): verschachtelt ueber einen Stapel,
    /// weil die Teilprogramme (OHNE_BODEN, OHNE_BAUM, OHNE_FENSTER) innerhalb der OHNE_TEX-Bloecke liegen; diese gelten hier
    /// als nicht definiert (volles Programm).
    /// </summary>
    private static string OhneTexVorverarbeiten(string quelle, bool definiert)
    {
        var aus = new List<string>();
        var stapel = new List<bool>();
        foreach (var z in quelle.Split('\n'))
        {
            var t = z.Trim();
            if (t.StartsWith("#ifdef OHNE_", StringComparison.Ordinal))
            {
                stapel.Add(t == "#ifdef OHNE_TEX" && definiert);
                continue;
            }
            if (t.StartsWith("#ifndef OHNE_", StringComparison.Ordinal))
            {
                stapel.Add(!(t == "#ifndef OHNE_TEX" && definiert));
                continue;
            }
            if (t == "#else" && stapel.Count > 0) { stapel[^1] = !stapel[^1]; continue; }
            if (t == "#endif" && stapel.Count > 0) { stapel.RemoveAt(stapel.Count - 1); continue; }
            if (t.StartsWith("#define OHNE_", StringComparison.Ordinal)) { continue; }
            // A 1.53.1 (Lauf 1462): die Jahreszeit steht seit B1 als "#define JZ <n>" im Pixel-Shader; auch sie faellt beim
            // Vorverarbeiten weg (sonst fehlte der Vergleich unten, obwohl alle Texturteile da sind)
            if (t.StartsWith("#define JZ ", StringComparison.Ordinal)) { continue; }
            if (!stapel.Contains(false)) { aus.Add(z); }
        }
        return string.Join('\n', aus);
    }
}
