using System.Runtime.InteropServices;

namespace Lernplattform.Spiel.Vulkan;

/// <summary>Welle Grafik G4b: Abfragen der Zeichen-Schicht (Texte, Zahlen, Protokolle).</summary>
internal sealed unsafe partial class GlAufVulkan
{
    private readonly Dictionary<int, nint> _texte = [];
    private string[] _erweiterungen = [];

    /// <summary>Text fuer glGetString (bleibt fuer die Lebenszeit der Schicht gueltig).</summary>
    private nint Festtext(int schluessel, string text)
    {
        if (!_texte.TryGetValue(schluessel, out var p))
        {
            p = Marshal.StringToCoTaskMemUTF8(text);
            _texte[schluessel] = p;
        }
        return p;
    }

    private string[] Erweiterungen()
    {
        if (_erweiterungen.Length == 0)
        {
            var liste = new List<string> { "GL_OES_vertex_array_object" };
            if (G.Anisotropie)
            {
                liste.Add("GL_EXT_texture_filter_anisotropic");
            }
            if (G.Bc)
            {
                liste.Add("GL_EXT_texture_compression_s3tc");
                liste.Add("GL_EXT_texture_compression_rgtc");
            }
            if (G.Astc)
            {
                liste.Add("GL_KHR_texture_compression_astc_ldr");
            }
            _erweiterungen = [.. liste];
        }
        return _erweiterungen;
    }

    /// <summary>Name des Grafikchips wie unter OpenGL (Vulkan-Geraetename); der Bericht nennt zusaetzlich „Vulkan“.</summary>
    private nint GetString(int n) => n switch
    {
        0x1F00 => Festtext(n, "Vulkan"),
        0x1F01 => Festtext(n, G.Name),
        0x1F02 => Festtext(n, "OpenGL ES 3.0 (Vulkan " + G.ApiVersion + ")"),
        0x8B8C => Festtext(n, "OpenGL ES GLSL ES 3.00"),
        0x1F03 => Festtext(n, string.Join(' ', Erweiterungen())),
        _ => 0,
    };

    private nint GetStringi(int n, int i)
    {
        var e = Erweiterungen();
        return n == 0x1F03 && (uint)i < (uint)e.Length ? Festtext(0x10000 + i, e[i]) : 0;
    }

    private void GetIntegerv(int n, int* w)
    {
        switch (n)
        {
            case 0x821D: *w = Erweiterungen().Length; break;
            case 0x821B: *w = 3; break;
            case 0x821C: *w = 0; break;
            case 0x0D33: *w = 8192; break;
            case 0x88FF: *w = 2048; break;
            case 0x8CA6: *w = _drawFb; break;
            case 0x8CAA: *w = _readFb; break;
            case 0x8CA7: *w = _rb; break;
            case 0x8069: *w = _gebunden[_einheit, 0]; break;
            case 0x8C1D: *w = _gebunden[_einheit, 1]; break;
            case 0x84E0: *w = 0x84C0 + _einheit; break;
            case 0x8B8D: *w = _programm; break;
            case 0x8894: *w = _arrayPuffer; break;
            case 0x85B5: *w = _vao; break;
            case 0x0BA2: w[0] = _vx; w[1] = _vy; w[2] = _vb; w[3] = _vh; break;
            case 0x0D57 or 0x0D52 or 0x0D53 or 0x0D54 or 0x0D55: *w = 8; break;
            case 0x0D56: *w = G.TiefeBits; break;
            default: *w = 0; break;
        }
    }

    private void GetFloatv(int n, float* w) => *w = n == 0x84FF ? (G.Anisotropie ? 16f : 1f) : 0f;

    private void Flush()
    {
        // wie OpenGL: nichts zu tun (abgeschickt wird mit dem Bild)
    }

    private void PixelStore(int n, int w)
    {
        if (n == 0x0CF5)
        {
            _ausrichtung = w is 1 or 2 or 4 or 8 ? w : 4;
        }
    }

    private static void Log(string text, int max, int* n, byte* log)
    {
        var b = System.Text.Encoding.UTF8.GetBytes(text);
        var k = Math.Max(0, Math.Min(b.Length, max - 1));
        if (log != null && max > 0)
        {
            b.AsSpan(0, k).CopyTo(new Span<byte>(log, k));
            log[k] = 0;
        }
        if (n != null)
        {
            *n = k;
        }
    }

    private void GetProgramiv(int p, int n, int* w)
    {
        var prog = _programme.GetValueOrDefault(p);
        *w = n switch
        {
            0x8B82 => prog?.Daten is not null ? 1 : 0,
            0x8B84 => prog is null ? 0 : prog.Log.Length + 1,
            _ => 0,
        };
    }

    private void Uniform4(int ort, float a, float b, float c, float d)
    {
        var v = stackalloc float[4] { a, b, c, d };
        UniformSchreiben(ort, v, 1, 16);
    }

    private void DeleteProgram(int p)
    {
        if (_programme.Remove(p, out var prog))
        {
            ProgrammFrei(prog);
        }
        if (_programm == p)
        {
            _programm = 0;
        }
    }

    /// <summary>Genauigkeit: Vulkan rechnet highp mit 32 Bit (Mantisse 23); mediump meldet der Treiber nicht, darum wie highp.</summary>
    private static void Genauigkeit(int art, int* bereich, int* genau)
    {
        _ = art;
        bereich[0] = 127;
        bereich[1] = 127;
        *genau = 23;
    }
}
