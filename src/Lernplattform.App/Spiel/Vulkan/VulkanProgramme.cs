using System.Text.Json;

namespace Lernplattform.Spiel.Vulkan;

/// <summary>Ein Uniform eines Programms (Lage im gemeinsamen Block oder Bindung eines Samplers).</summary>
internal sealed record VulkanUniform(string Name, string Typ, int Versatz, int Anzahl, int Schritt, int Bindung)
{
    public bool IstSampler => Typ.StartsWith("sampler", StringComparison.Ordinal);

    /// <summary>Groesse eines Elements in Byte (std140).</summary>
    public int Elementgroesse => Typ switch { "mat4" => 64, "vec4" => 16, "vec3" => 12, "vec2" => 8, _ => 4 };
}

/// <summary>Ein uebersetztes Programm: SPIR-V beider Stufen, Groesse des Uniform-Blocks, Uniforms, Eingaenge der Ecken.</summary>
internal sealed class VulkanProgrammDaten
{
    public required string Name { get; init; }
    public required uint[] Ecke { get; init; }
    public required uint[] Pixel { get; init; }
    public required int Blockgroesse { get; init; }
    public required IReadOnlyList<VulkanUniform> Uniforms { get; init; }

    /// <summary>Eingaenge des Ecken-Shaders: Name → Lage (location) im SPIR-V.</summary>
    public required IReadOnlyDictionary<string, uint> Eingaenge { get; init; }
}

/// <summary>
/// Welle Grafik G4b: die eingecheckten SPIR-V-Programme (<c>Spiel/Vulkan/spirv/</c>, erzeugt von <c>werkzeuge/shader/spirv.py</c>).
/// Gefunden wird ein Programm ueber die Pruefsummen der beiden Quelltexte, die das Spiel uebersetzen will.
/// </summary>
internal static class VulkanProgramme
{
    private static readonly Lazy<Dictionary<(string, string), VulkanProgrammDaten>> Alle = new(Laden);

    /// <summary>Programm zu den Quelltexten oder null (Quelle geaendert, SPIR-V nicht neu erzeugt).</summary>
    public static VulkanProgrammDaten? Finden(string ecke, string pixel) =>
        Alle.Value.TryGetValue((VulkanShaderQuellen.Summe(ecke), VulkanShaderQuellen.Summe(pixel)), out var p) ? p : null;

    /// <summary>Zahl der eingecheckten Programme.</summary>
    public static int Zahl => Alle.Value.Count;

    /// <summary>
    /// Fehlt zu einer Quelle des Spiels das SPIR-V? Rueckgabe Grund oder null (alles passt). Prueft der Start-Test und jedes
    /// Einrichten des Vulkan-Wegs (sonst OpenGL).
    /// </summary>
    public static string? Fehlt()
    {
        foreach (var (ecke, pixel) in VulkanShaderQuellen.Alle())
        {
            if (Finden(ecke, pixel) is null)
            {
                return "SPIR-V passt nicht zur Shader-Quelle (" + VulkanShaderQuellen.Name(ecke, pixel) + "; werkzeuge/shader/spirv.py schreiben)";
            }
        }
        return null;
    }

    private static byte[] Lesen(string name)
    {
        using var s = typeof(VulkanProgramme).Assembly.GetManifestResourceStream("vulkan/spirv/" + name)
            ?? throw new VulkanFehler("SPIR-V fehlt: " + name);
        using var m = new MemoryStream();
        s.CopyTo(m);
        return m.ToArray();
    }

    private static Dictionary<(string, string), VulkanProgrammDaten> Laden()
    {
        var erg = new Dictionary<(string, string), VulkanProgrammDaten>();
        using var doc = JsonDocument.Parse(Lesen("programme.json"));
        foreach (var p in doc.RootElement.GetProperty("programme").EnumerateObject())
        {
            var e = p.Value;
            var uniforms = new List<VulkanUniform>();
            foreach (var u in e.GetProperty("uniforms").EnumerateObject())
            {
                var w = u.Value;
                uniforms.Add(new VulkanUniform(u.Name, w.GetProperty("typ").GetString()!, w.GetProperty("offset").GetInt32(), w.GetProperty("anzahl").GetInt32(),
                    w.GetProperty("schritt").GetInt32(), w.GetProperty("binding").GetInt32()));
            }
            var ecke = Woerter(Lesen(e.GetProperty("vert").GetProperty("datei").GetString()!));
            var daten = new VulkanProgrammDaten
            {
                Name = p.Name,
                Ecke = ecke,
                Pixel = Woerter(Lesen(e.GetProperty("frag").GetProperty("datei").GetString()!)),
                Blockgroesse = e.GetProperty("block").GetProperty("groesse").GetInt32(),
                Uniforms = uniforms,
                Eingaenge = Eingaenge(ecke),
            };
            erg[(e.GetProperty("ecke").GetString()!, e.GetProperty("pixel").GetString()!)] = daten;
        }
        return erg;
    }

    private static uint[] Woerter(byte[] b)
    {
        if (b.Length % 4 != 0 || b.Length < 20 || BitConverter.ToUInt32(b, 0) != 0x07230203)
        {
            throw new VulkanFehler("SPIR-V kaputt");
        }
        var w = new uint[b.Length / 4];
        Buffer.BlockCopy(b, 0, w, 0, b.Length);
        return w;
    }

    /// <summary>Eingaenge (Storage Class Input) mit Namen und Lage aus dem SPIR-V lesen.</summary>
    internal static Dictionary<string, uint> Eingaenge(uint[] w)
    {
        var namen = new Dictionary<uint, string>();
        var lagen = new Dictionary<uint, uint>();
        var eingabe = new HashSet<uint>();
        for (var i = 5; i < w.Length;)
        {
            var laenge = (int)(w[i] >> 16);
            var op = w[i] & 0xFFFF;
            if (laenge == 0)
            {
                break;
            }
            switch (op)
            {
                case 5: // OpName id "name"
                    namen[w[i + 1]] = Zeichen(w, i + 2, laenge - 2);
                    break;
                case 71 when w[i + 2] == 30: // OpDecorate id Location n
                    lagen[w[i + 1]] = w[i + 3];
                    break;
                case 59 when w[i + 3] == 1: // OpVariable typ id Input
                    eingabe.Add(w[i + 2]);
                    break;
            }
            i += laenge;
        }
        var erg = new Dictionary<string, uint>();
        foreach (var id in eingabe)
        {
            if (namen.TryGetValue(id, out var n) && lagen.TryGetValue(id, out var l))
            {
                erg[n] = l;
            }
        }
        return erg;
    }

    private static string Zeichen(uint[] w, int von, int woerter)
    {
        var b = new byte[woerter * 4];
        Buffer.BlockCopy(w, von * 4, b, 0, b.Length);
        var ende = Array.IndexOf(b, (byte)0);
        return System.Text.Encoding.UTF8.GetString(b, 0, ende < 0 ? b.Length : ende);
    }
}
