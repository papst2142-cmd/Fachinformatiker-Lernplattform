using System.Security.Cryptography;
using System.Text;
using Avalonia.OpenGL;

namespace Lernplattform.Spiel.Vulkan;

/// <summary>
/// Welle Grafik G4b (A 1.52.0, Weisung P12-684, Nico 1a): die Shader des Vulkan-Wegs kommen aus derselben Quelle wie unter OpenGL
/// (<c>StadtFlaeche.Quellen</c>). Unter Vulkan meldet die Zeichen-Schicht OpenGL ES 3.0, darum entstehen genau diese Quelltexte.
/// Das Werkzeug <c>werkzeuge/shader/spirv.py</c> uebersetzt sie mit glslang in SPIR-V (nur beim Erzeugen, nicht ausgeliefert);
/// die Zeichen-Schicht findet das SPIR-V ueber die Pruefsumme des Quelltexts. Passt eine Quelle nicht (Shader geaendert, Werkzeug
/// nicht gelaufen), zeichnet das Geraet mit OpenGL und der Start-Test meldet FEHLER.
/// </summary>
public static class VulkanShaderQuellen
{
    /// <summary>Umgebungsschalter: Wert = Ordner, in den das Programm alle Quelltexte schreibt und dann endet.</summary>
    public const string Schalter = "LERNPLATTFORM_SPIRV_QUELLEN";

    /// <summary>Die Version, die die Zeichen-Schicht unter Vulkan meldet.</summary>
    public static readonly GlVersion Version = new(GlProfileType.OpenGLES, 3, 0);

    /// <summary>Alle Programme (Ecke und Pixel), die das Spiel unter Vulkan uebersetzen kann.</summary>
    public static IEnumerable<(string Ecke, string Pixel)> Alle()
    {
        foreach (var ohneTex in new[] { false, true })
        {
            foreach (var (autos, instanzen) in new[] { (false, false), (true, false), (false, true) })
            {
                // A 1.53.1 (Weisung P12-695): je Jahreszeit ein Programm (Jahreszeit fest im Pixel-Shader)
                for (var jz = 0; jz < 4; jz++)
                {
                    yield return StadtFlaeche.Quellen(true, Version, autos, instanzen, ohneTex, jz);
                    // B-08 (B3): Teilprogramme Boden, Haus, Baum (nur Stadt und Saetze mit Texturteilen)
                    for (var teil = 1; teil < 4 && !ohneTex && !autos; teil++)
                    {
                        yield return StadtFlaeche.Quellen(true, Version, autos, instanzen, ohneTex, jz, (Lernplattform.Core.Spiel.Probe.ShaderTeil)teil);
                    }
                    // B-13: Grafikstufe Niedrig ohne Normal-Maps (nur mit Texturteilen), voll und je Teil
                    for (var teil = 0; teil < 4 && !ohneTex && (teil == 0 || !autos); teil++)
                    {
                        yield return StadtFlaeche.Quellen(true, Version, autos, instanzen, ohneTex, jz, (Lernplattform.Core.Spiel.Probe.ShaderTeil)teil, ohneNormalMaps: true);
                    }
                }
            }
        }
    }

    /// <summary>Pruefsumme eines Quelltexts (SHA-256, Kleinbuchstaben).</summary>
    public static string Summe(string quelle) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(quelle)));

    /// <summary>Name eines Programms: Summe der Ecke, Unterstrich, Summe des Pixel-Shaders (je die ersten 16 Zeichen).</summary>
    public static string Name(string ecke, string pixel) => Summe(ecke)[..16] + "_" + Summe(pixel)[..16];

    /// <summary>Schalter-Lauf: je Programm ein Ordner &lt;Name&gt; mit a.vert und a.frag. Rueckgabe 0.</summary>
    public static int Schreiben(string ordner)
    {
        foreach (var (ecke, pixel) in Alle())
        {
            var ziel = Path.Combine(ordner, Name(ecke, pixel));
            Directory.CreateDirectory(ziel);
            File.WriteAllText(Path.Combine(ziel, "a.vert"), ecke, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(ziel, "a.frag"), pixel, new UTF8Encoding(false));
        }
        return 0;
    }

    /// <summary>Test und Start-Test: fehlt zu einer Quelle das eingebaute SPIR-V? Grund oder null (alles passt).</summary>
    public static string? SpirvFehlt() => VulkanProgramme.Fehlt();

    /// <summary>Test (Gegenprobe): gibt es eingebautes SPIR-V genau zu diesen Quellen?</summary>
    public static bool SpirvDa(string ecke, string pixel) => VulkanProgramme.Finden(ecke, pixel) is not null;

    /// <summary>Test: Zahl der eingebauten Programme.</summary>
    public static int SpirvZahl => VulkanProgramme.Zahl;
}
