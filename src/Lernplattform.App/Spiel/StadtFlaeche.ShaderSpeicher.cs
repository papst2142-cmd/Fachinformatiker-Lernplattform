using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Avalonia.OpenGL;

namespace Lernplattform.Spiel;

/// <summary>
/// A 1.52.0 Sammelliste 512 (Weisung P12-657/684): jedes Shader-Programm wird je Programmlauf nur einmal uebersetzt. Das fertige
/// Programm (GL-Programm-Binaerdaten, <c>glGetProgramBinary</c>) bleibt im Speicher; jede weitere 3D-Flaeche mit demselben
/// Grafiktreiber und denselben Quellen laedt es mit <c>glProgramBinary</c> (Werkzeug: 3D-Ansicht, Gebaeude entwerfen, Innenraum
/// 3D; Spiel: Betreten nach Verlassen). Lehnt der Treiber die Daten ab (kein Format, Fehler beim Laden), wird wie bisher
/// uebersetzt; das Bild ist in jedem Fall dasselbe Programm. Schluessel = Treiber (Hersteller, Renderer, Version) + Quellen + Art.
/// </summary>
public sealed partial class StadtFlaeche
{
    private static readonly ConcurrentDictionary<string, (int Format, byte[] Daten)> ProgrammSpeicher = new();

    /// <summary>Zaehler fuer Tests und Messung: Programme aus dem Speicher geladen bzw. neu uebersetzt (je Programmlauf).</summary>
    public static int ProgrammeGeladen => _programmeGeladen;

    /// <inheritdoc cref="ProgrammeGeladen"/>
    public static int ProgrammeUebersetzt => _programmeUebersetzt;

    private static int _programmeGeladen, _programmeUebersetzt;

    /// <summary>Gegenprobe 512: Speicher fuer diese Ablaufkette aus (jede Flaeche uebersetzt neu, Stand A 1.51.0).</summary>
    public static bool ShaderSpeicherAusFuerTests { get => SpeicherAus.Value; set => SpeicherAus.Value = value; }
    private static readonly AsyncLocal<bool> SpeicherAus = new();

    private const int GlLinkStatus = 0x8B82, GlProgramBinaryLength = 0x8741, GlNumProgramBinaryFormats = 0x87FE,
        GlProgramBinaryRetrievableHint = 0x8257;

    private static string ProgrammSchluessel(GlInterface gl, string ecke, string pixel, bool autos, bool instanzen)
    {
        var text = string.Join('\n', gl.Vendor ?? "", gl.Renderer ?? "", gl.Version ?? "",
            autos ? "A" : "-", instanzen ? "I" : "-", ecke, pixel);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    /// <summary>Programm aus dem Speicher laden; 0 = nicht da oder vom Treiber abgelehnt (dann uebersetzen).</summary>
    private static unsafe int ProgrammAusSpeicher(GlInterface gl, string schluessel)
    {
        if (SpeicherAus.Value || !ProgrammSpeicher.TryGetValue(schluessel, out var eintrag))
        {
            return 0;
        }
        var laden = GlFunktion(gl, "glProgramBinary", "glProgramBinaryOES");
        var holeIv = GlFunktion(gl, "glGetProgramiv");
        if (laden == 0 || holeIv == 0)
        {
            return 0;
        }
        var p = gl.CreateProgram();
        fixed (byte* d = eintrag.Daten)
        {
            ((delegate* unmanaged[Stdcall]<int, int, void*, int, void>)laden)(p, eintrag.Format, d, eintrag.Daten.Length);
        }
        var ok = 0;
        ((delegate* unmanaged[Stdcall]<int, int, int*, void>)holeIv)(p, GlLinkStatus, &ok);
        gl.GetError();
        if (ok == 0)
        {
            gl.DeleteProgram(p);
            ProgrammSpeicher.TryRemove(schluessel, out _);
            return 0;
        }
        Interlocked.Increment(ref _programmeGeladen);
        return p;
    }

    /// <summary>Vor dem Linken: Treiber bitten, die Binaerdaten aufzuheben (Desktop-GL; unter GLES ohne Wirkung).</summary>
    private static unsafe void ProgrammAufhebenBitten(GlInterface gl, int p)
    {
        var setzen = GlFunktion(gl, "glProgramParameteri");
        if (setzen != 0)
        {
            ((delegate* unmanaged[Stdcall]<int, int, int, void>)setzen)(p, GlProgramBinaryRetrievableHint, 1);
            gl.GetError();
        }
    }

    /// <summary>Nach dem Linken: Binaerdaten fuer weitere Flaechen merken (still ohne Wirkung, wenn der Treiber keine liefert).</summary>
    private static unsafe void ProgrammMerken(GlInterface gl, int p, string schluessel)
    {
        Interlocked.Increment(ref _programmeUebersetzt);
        if (SpeicherAus.Value)
        {
            return;
        }
        var holen = GlFunktion(gl, "glGetProgramBinary", "glGetProgramBinaryOES");
        var holeIv = GlFunktion(gl, "glGetProgramiv");
        if (holen == 0 || holeIv == 0)
        {
            return;
        }
        var holeI = GlFunktion(gl, "glGetIntegerv");
        var formate = 0;
        if (holeI != 0)
        {
            ((delegate* unmanaged[Stdcall]<int, int*, void>)holeI)(GlNumProgramBinaryFormats, &formate);
        }
        var laenge = 0;
        ((delegate* unmanaged[Stdcall]<int, int, int*, void>)holeIv)(p, GlProgramBinaryLength, &laenge);
        if (gl.GetError() != 0 || formate <= 0 || laenge <= 0)
        {
            return;
        }
        var daten = new byte[laenge];
        int geschrieben = 0, format = 0;
        fixed (byte* d = daten)
        {
            ((delegate* unmanaged[Stdcall]<int, int, int*, int*, void*, void>)holen)(p, laenge, &geschrieben, &format, d);
        }
        if (gl.GetError() == 0 && geschrieben > 0)
        {
            ProgrammSpeicher[schluessel] = (format, geschrieben == laenge ? daten : daten[..geschrieben]);
        }
    }
}
