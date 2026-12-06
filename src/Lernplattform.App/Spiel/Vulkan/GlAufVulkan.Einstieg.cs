using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Lernplattform.Spiel.Vulkan;

/// <summary>
/// Welle Grafik G4b: die Einstiegspunkte (OpenGL-ES-Namen) der Zeichen-Schicht. Jeder Aufruf geht an die aktive Schicht, unter
/// ihrer Sperre; nach einem Vulkan-Fehler tut er nichts mehr. Eine Ausnahme verlaesst nie den Aufruf (sie wuerde das Programm
/// beenden, weil der Aufruf ueber einen Funktionszeiger kommt). Erzeugt aus einer Liste (je Name eine Zeile), darum gleichfoermig.
/// </summary>
internal sealed unsafe partial class GlAufVulkan
{
    private static readonly Dictionary<string, nint> Einstiege = new()
    {
        ["glGetIntegerv"] = (nint)(delegate* unmanaged[Stdcall]<int, int*, void>)&glGetIntegerv,
        ["glGetFloatv"] = (nint)(delegate* unmanaged[Stdcall]<int, float*, void>)&glGetFloatv,
        ["glGetString"] = (nint)(delegate* unmanaged[Stdcall]<int, nint>)&glGetString,
        ["glGetStringi"] = (nint)(delegate* unmanaged[Stdcall]<int, int, nint>)&glGetStringi,
        ["glGetError"] = (nint)(delegate* unmanaged[Stdcall]<int>)&glGetError,
        ["glClearStencil"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glClearStencil,
        ["glClearColor"] = (nint)(delegate* unmanaged[Stdcall]<float, float, float, float, void>)&glClearColor,
        ["glClearDepth"] = (nint)(delegate* unmanaged[Stdcall]<double, void>)&glClearDepth,
        ["glClearDepthf"] = (nint)(delegate* unmanaged[Stdcall]<float, void>)&glClearDepthf,
        ["glDepthFunc"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glDepthFunc,
        ["glDepthMask"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glDepthMask,
        ["glClear"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glClear,
        ["glViewport"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, void>)&glViewport,
        ["glFlush"] = (nint)(delegate* unmanaged[Stdcall]<void>)&glFlush,
        ["glFinish"] = (nint)(delegate* unmanaged[Stdcall]<void>)&glFinish,
        ["glGenFramebuffers"] = (nint)(delegate* unmanaged[Stdcall]<int, int*, void>)&glGenFramebuffers,
        ["glDeleteFramebuffers"] = (nint)(delegate* unmanaged[Stdcall]<int, int*, void>)&glDeleteFramebuffers,
        ["glBindFramebuffer"] = (nint)(delegate* unmanaged[Stdcall]<int, int, void>)&glBindFramebuffer,
        ["glCheckFramebufferStatus"] = (nint)(delegate* unmanaged[Stdcall]<int, int>)&glCheckFramebufferStatus,
        ["glBlitFramebuffer"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, int, int, void>)&glBlitFramebuffer,
        ["glGenRenderbuffers"] = (nint)(delegate* unmanaged[Stdcall]<int, int*, void>)&glGenRenderbuffers,
        ["glDeleteRenderbuffers"] = (nint)(delegate* unmanaged[Stdcall]<int, int*, void>)&glDeleteRenderbuffers,
        ["glBindRenderbuffer"] = (nint)(delegate* unmanaged[Stdcall]<int, int, void>)&glBindRenderbuffer,
        ["glRenderbufferStorage"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, void>)&glRenderbufferStorage,
        ["glFramebufferRenderbuffer"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, void>)&glFramebufferRenderbuffer,
        ["glGetRenderbufferParameteriv"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int*, void>)&glGetRenderbufferParameteriv,
        ["glGenTextures"] = (nint)(delegate* unmanaged[Stdcall]<int, int*, void>)&glGenTextures,
        ["glDeleteTextures"] = (nint)(delegate* unmanaged[Stdcall]<int, int*, void>)&glDeleteTextures,
        ["glBindTexture"] = (nint)(delegate* unmanaged[Stdcall]<int, int, void>)&glBindTexture,
        ["glActiveTexture"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glActiveTexture,
        ["glTexImage2D"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, void*, void>)&glTexImage2D,
        ["glTexImage3D"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, int, void*, void>)&glTexImage3D,
        ["glCompressedTexImage3D"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, void*, void>)&glCompressedTexImage3D,
        ["glTexSubImage3D"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, int, int, void*, void>)&glTexSubImage3D,
        ["glCompressedTexSubImage3D"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, int, int, void*, void>)&glCompressedTexSubImage3D,
        ["glCopyTexSubImage2D"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, void>)&glCopyTexSubImage2D,
        ["glTexParameteri"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, void>)&glTexParameteri,
        ["glPixelStorei"] = (nint)(delegate* unmanaged[Stdcall]<int, int, void>)&glPixelStorei,
        ["glFramebufferTexture2D"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, int, void>)&glFramebufferTexture2D,
        ["glCreateShader"] = (nint)(delegate* unmanaged[Stdcall]<int, int>)&glCreateShader,
        ["glShaderSource"] = (nint)(delegate* unmanaged[Stdcall]<int, int, byte**, int*, void>)&glShaderSource,
        ["glCompileShader"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glCompileShader,
        ["glGetShaderiv"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int*, void>)&glGetShaderiv,
        ["glGetShaderInfoLog"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int*, byte*, void>)&glGetShaderInfoLog,
        ["glCreateProgram"] = (nint)(delegate* unmanaged[Stdcall]<int>)&glCreateProgram,
        ["glAttachShader"] = (nint)(delegate* unmanaged[Stdcall]<int, int, void>)&glAttachShader,
        ["glLinkProgram"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glLinkProgram,
        ["glGetProgramiv"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int*, void>)&glGetProgramiv,
        ["glGetProgramInfoLog"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int*, byte*, void>)&glGetProgramInfoLog,
        ["glBindAttribLocation"] = (nint)(delegate* unmanaged[Stdcall]<int, int, byte*, void>)&glBindAttribLocation,
        ["glGetAttribLocation"] = (nint)(delegate* unmanaged[Stdcall]<int, byte*, int>)&glGetAttribLocation,
        ["glGenBuffers"] = (nint)(delegate* unmanaged[Stdcall]<int, int*, void>)&glGenBuffers,
        ["glDeleteBuffers"] = (nint)(delegate* unmanaged[Stdcall]<int, int*, void>)&glDeleteBuffers,
        ["glBindBuffer"] = (nint)(delegate* unmanaged[Stdcall]<int, int, void>)&glBindBuffer,
        ["glBufferData"] = (nint)(delegate* unmanaged[Stdcall]<int, nint, void*, int, void>)&glBufferData,
        ["glVertexAttribPointer"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, int, nint, void>)&glVertexAttribPointer,
        ["glEnableVertexAttribArray"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glEnableVertexAttribArray,
        ["glDisableVertexAttribArray"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glDisableVertexAttribArray,
        ["glVertexAttribDivisor"] = (nint)(delegate* unmanaged[Stdcall]<int, int, void>)&glVertexAttribDivisor,
        ["glUseProgram"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glUseProgram,
        ["glDrawArrays"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, void>)&glDrawArrays,
        ["glDrawElements"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, nint, void>)&glDrawElements,
        ["glDrawElementsInstanced"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, nint, int, void>)&glDrawElementsInstanced,
        ["glGetUniformLocation"] = (nint)(delegate* unmanaged[Stdcall]<int, byte*, int>)&glGetUniformLocation,
        ["glUniform1f"] = (nint)(delegate* unmanaged[Stdcall]<int, float, void>)&glUniform1f,
        ["glUniform1i"] = (nint)(delegate* unmanaged[Stdcall]<int, int, void>)&glUniform1i,
        ["glUniform4f"] = (nint)(delegate* unmanaged[Stdcall]<int, float, float, float, float, void>)&glUniform4f,
        ["glUniform4fv"] = (nint)(delegate* unmanaged[Stdcall]<int, int, float*, void>)&glUniform4fv,
        ["glUniformMatrix4fv"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, float*, void>)&glUniformMatrix4fv,
        ["glEnable"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glEnable,
        ["glDisable"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glDisable,
        ["glDeleteProgram"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glDeleteProgram,
        ["glDeleteShader"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glDeleteShader,
        ["glGenVertexArrays"] = (nint)(delegate* unmanaged[Stdcall]<int, int*, void>)&glGenVertexArrays,
        ["glDeleteVertexArrays"] = (nint)(delegate* unmanaged[Stdcall]<int, int*, void>)&glDeleteVertexArrays,
        ["glBindVertexArray"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glBindVertexArray,
        ["glReadBuffer"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glReadBuffer,
        ["glDrawBuffer"] = (nint)(delegate* unmanaged[Stdcall]<int, void>)&glDrawBuffer,
        ["glInvalidateFramebuffer"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int*, void>)&glInvalidateFramebuffer,
        ["glGetFramebufferAttachmentParameteriv"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int*, void>)&glGetFramebufferAttachmentParameteriv,
        ["glGetShaderPrecisionFormat"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int*, int*, void>)&glGetShaderPrecisionFormat,
        ["glReadPixels"] = (nint)(delegate* unmanaged[Stdcall]<int, int, int, int, int, int, byte*, void>)&glReadPixels,
    };

    /// <summary>Adresse eines Einstiegs (0 = gibt es nicht, wie ein Treiber ohne die Funktion).</summary>
    private static nint Adresse(string name) => Einstiege.GetValueOrDefault(name);

    /// <summary>Namen aller Einstiege (Tests: der 3D-Teil nutzt nur diese).</summary>
    internal static IReadOnlyCollection<string> Namen => Einstiege.Keys;

    private static string Text(byte* p) => Marshal.PtrToStringUTF8((nint)p) ?? "";

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGetIntegerv(int n, int* w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.GetIntegerv(n, w);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGetFloatv(int n, float* w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.GetFloatv(n, w);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint glGetString(int n)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return 0;
        }
        lock (s._sperre)
        {
            try
            {
                return s.GetString(n);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
                return 0;
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint glGetStringi(int n, int i)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return 0;
        }
        lock (s._sperre)
        {
            try
            {
                return s.GetStringi(n, i);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
                return 0;
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int glGetError()
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return 0;
        }
        lock (s._sperre)
        {
            try
            {
                return s.GetError();
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
                return 0;
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glClearStencil(int w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                _ = w;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glClearColor(float r, float g, float b, float a)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                (s._c0, s._c1, s._c2, s._c3) = (r, g, b, a);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glClearDepth(double d)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s._cTiefe = (float)d;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glClearDepthf(float d)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s._cTiefe = d;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDepthFunc(int f)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s._tiefeFunk = f;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDepthMask(int m)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s._tiefeSchreiben = (m & 0xFF) != 0;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glClear(int m)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.Clear(m);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glViewport(int x, int y, int b, int h)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.Viewport(x, y, b, h);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glFlush()
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.Flush();
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glFinish()
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.G.AllesFertig();
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGenFramebuffers(int n, int* ids)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.GenFramebuffers(n, ids);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDeleteFramebuffers(int n, int* ids)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.DeleteFramebuffers(n, ids);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glBindFramebuffer(int z, int id)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.BindFramebuffer(z, id);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int glCheckFramebufferStatus(int z)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return 0;
        }
        lock (s._sperre)
        {
            try
            {
                return s.CheckFramebufferStatus(z);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
                return 0;
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glBlitFramebuffer(int a, int b, int c, int d, int e, int f, int g, int h, int m, int fi)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.Blit(a, b, c, d, e, f, g, h, m, fi);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGenRenderbuffers(int n, int* ids)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.GenRenderbuffers(n, ids);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDeleteRenderbuffers(int n, int* ids)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.DeleteRenderbuffers(n, ids);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glBindRenderbuffer(int z, int id)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s._rb = id;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glRenderbufferStorage(int z, int f, int b, int h)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.RenderbufferStorage(f, b, h);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glFramebufferRenderbuffer(int z, int a, int rz, int rb)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.FramebufferRenderbuffer(z, a, rb);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGetRenderbufferParameteriv(int z, int n, int* w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                *w = 0;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGenTextures(int n, int* ids)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.GenTextures(n, ids);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDeleteTextures(int n, int* ids)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.DeleteTextures(n, ids);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glBindTexture(int z, int id)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.BindTexture(z, id);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glActiveTexture(int e)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s._einheit = Math.Clamp(e - 0x84C0, 0, 31);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glTexImage2D(int z, int st, int i, int b, int h, int r, int f, int t, void* d)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.Festlegen(z, st, i, b, h, 0, d, 0, false);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glTexImage3D(int z, int st, int i, int b, int h, int t, int r, int f, int ty, void* d)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.Festlegen(z, st, i, b, h, t, d, 0, false);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glCompressedTexImage3D(int z, int st, int i, int b, int h, int t, int r, int n, void* d)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.Festlegen(z, st, i, b, h, t, d, n, true);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glTexSubImage3D(int z, int st, int x, int y, int zz, int b, int h, int t, int f, int ty, void* d)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.TexSub(z, st, x, y, zz, b, h, t, d, 0);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glCompressedTexSubImage3D(int z, int st, int x, int y, int zz, int b, int h, int t, int f, int n, void* d)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.TexSub(z, st, x, y, zz, b, h, t, d, n);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glCopyTexSubImage2D(int a, int b, int c, int d, int e, int f, int g, int h)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.GlFehlerSetzen(GlInvalidOperation);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glTexParameteri(int z, int n, int w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.TexParameteri(z, n, w);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glPixelStorei(int n, int w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.PixelStore(n, w);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glFramebufferTexture2D(int z, int a, int tz, int t, int st)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.FramebufferTexture2D(z, a, t);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int glCreateShader(int art)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return 0;
        }
        lock (s._sperre)
        {
            try
            {
                return s.CreateShader(art);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
                return 0;
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glShaderSource(int id, int n, byte** t, int* l)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.ShaderSource(id, n, t, l);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glCompileShader(int id)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                _ = id;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGetShaderiv(int id, int n, int* w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                *w = n == 0x8B81 ? 1 : 0;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGetShaderInfoLog(int id, int max, int* n, byte* log)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                Log("", max, n, log);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int glCreateProgram()
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return 0;
        }
        lock (s._sperre)
        {
            try
            {
                return s.CreateProgram();
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
                return 0;
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glAttachShader(int p, int sh)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.AttachShader(p, sh);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glLinkProgram(int p)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.LinkProgram(p);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGetProgramiv(int p, int n, int* w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.GetProgramiv(p, n, w);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGetProgramInfoLog(int p, int max, int* n, byte* log)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                Log(s._programme.GetValueOrDefault(p)?.Log ?? "", max, n, log);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glBindAttribLocation(int p, int i, byte* name)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.BindAttribLocation(p, i, Text(name));
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int glGetAttribLocation(int p, byte* name)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return -1;
        }
        lock (s._sperre)
        {
            try
            {
                return s._programme.GetValueOrDefault(p)?.Attribute.GetValueOrDefault(Text(name), -1) ?? -1;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
                return -1;
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGenBuffers(int n, int* ids)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.GenBuffers(n, ids);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDeleteBuffers(int n, int* ids)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.DeleteBuffers(n, ids);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glBindBuffer(int z, int id)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.BindBuffer(z, id);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glBufferData(int z, nint g, void* d, int n)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.BufferData(z, g, d, n);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glVertexAttribPointer(int i, int g, int t, int nrm, int sch, nint v)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.VertexAttribPointer(i, g, t, nrm, sch, v);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glEnableVertexAttribArray(int i)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.AttribAn(i, true);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDisableVertexAttribArray(int i)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.AttribAn(i, false);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glVertexAttribDivisor(int i, int t)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.Teiler(i, t);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glUseProgram(int p)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s._programm = p;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDrawArrays(int m, int f, int n)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.GlFehlerSetzen(GlInvalidOperation);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDrawElements(int m, int n, int t, nint i)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.DrawElements(m, n, t, i, 1);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDrawElementsInstanced(int m, int n, int t, nint i, int k)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.DrawElements(m, n, t, i, k);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int glGetUniformLocation(int p, byte* name)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return -1;
        }
        lock (s._sperre)
        {
            try
            {
                return s.GetUniformLocation(p, Text(name));
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
                return -1;
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glUniform1f(int o, float w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.UniformSchreiben(o, &w, 1, 4);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glUniform1i(int o, int w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.Uniform1i(o, w);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glUniform4f(int o, float a, float b, float c, float d)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.Uniform4(o, a, b, c, d);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glUniform4fv(int o, int n, float* w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.UniformSchreiben(o, w, n, 16);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glUniformMatrix4fv(int o, int n, int tr, float* w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.UniformSchreiben(o, w, n, 64);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glEnable(int w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.Enable(w, true);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDisable(int w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.Enable(w, false);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDeleteProgram(int p)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.DeleteProgram(p);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDeleteShader(int id)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s._shader.Remove(id);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGenVertexArrays(int n, int* ids)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.GenVertexArrays(n, ids);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDeleteVertexArrays(int n, int* ids)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.DeleteVertexArrays(n, ids);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glBindVertexArray(int id)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s._vao = id;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glReadBuffer(int w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                _ = w;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glDrawBuffer(int w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                _ = w;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glInvalidateFramebuffer(int z, int n, int* a)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                _ = n;
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGetFramebufferAttachmentParameteriv(int z, int a, int n, int* w)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.GetFramebufferAttachmentParameteriv(z, a, n, w);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glGetShaderPrecisionFormat(int art, int gen, int* bereich, int* genau)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                Genauigkeit(gen, bereich, genau);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void glReadPixels(int x, int y, int b, int h, int f, int t, byte* d)
    {
        var s = Aktiv;
        if (s is null || s.Fehler is not null)
        {
            return;
        }
        lock (s._sperre)
        {
            try
            {
                s.ReadPixels(x, y, b, h, f, t, d);
            }
            catch (Exception ex)
            {
                s.Kaputt(ex);
            }
        }
    }
}
