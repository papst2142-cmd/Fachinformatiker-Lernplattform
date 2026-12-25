using System.Globalization;
using System.Runtime.InteropServices;
using Godot;

namespace Lernplattform.GodotEngine;

/// <summary>
/// A 1.67.8 (Weisung GU-45bo Punkt 2, Meldung GU-95 Befund B3): GPU-Zeit je Bild unter OpenGL ES. Godot misst die Zeit der Grafikkarte im
/// Compatibility-Weg nur am Desktop-OpenGL (<c>drivers/gles3/storage/utilities.cpp</c>, <c>capture_timestamp</c>: <c>glQueryCounter</c> nur
/// <c>if (RasterizerGLES3::is_gles_over_gl())</c>); am Handy bleibt <c>ViewportGetMeasuredRenderTimeGpu</c> 0. Diese Uhr legt je Bild eine
/// Zeitabfrage der Grafikkarte (<c>GL_TIME_ELAPSED</c>, unter OpenGL ES aus der Erweiterung <c>GL_EXT_disjoint_timer_query</c>) um das
/// ganze Zeichnen eines Bilds: Beginn in Godots Signal <c>FramePreDraw</c> (vor <c>RenderingServer._draw</c>), Ende in
/// <c>FramePostDraw</c> (nach dem Abgeben des Bilds), beide auf dem Strang mit dem OpenGL-Kontext (Godot zeichnet im Weg "Safe" auf dem
/// Hauptstrang; mit eigenem Zeichen-Strang misst die Uhr nicht). Das Ergebnis wird 1-3 Bilder spaeter abgeholt, nur wenn es schon da
/// ist (nie warten); meldet der Treiber "disjoint" (Takt der Grafikkarte gewechselt), wird der Wert verworfen. Ring fester Groesse,
/// je Bild keine Speicheranforderung. Gemessen wird das ganze Bild (3D und Oberflaeche), wie Godots eigene Zahl am PC.
/// Gegenprobe am PC (Desktop-OpenGL, Godot misst selbst): Schalter <c>--gpu-uhr-gl</c>, beide Zahlen stehen im Bericht.
/// </summary>
public sealed class GpuUhrGl
{
    private const uint GlTimeElapsed = 0x88BF, GlQueryResult = 0x8866, GlQueryResultAvailable = 0x8867, GlGpuDisjoint = 0x8FBB;
    private const uint GlExtensions = 0x1F03, GlNumExtensions = 0x821D, GlVersion = 0x1F02;

    /// <summary>Abfragen im Ring (Ergebnis spaetestens nach so vielen Bildern abgeholt, sonst verworfen).</summary>
    public const int Platz = 4;

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void GenQueries(int n, [Out] uint[] ids);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void BeginQuery(uint ziel, uint id);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void EndQuery(uint ziel);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void GetQueryUi(uint id, uint name, out uint wert);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void GetQueryUi64(uint id, uint name, out ulong wert);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void GetIntegerv(uint name, out int wert);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate IntPtr GetString(uint name);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate IntPtr GetStringi(uint name, uint index);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate IntPtr GetCurrent();

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate IntPtr GetProcAddress([MarshalAs(UnmanagedType.LPStr)] string name);

    private BeginQuery? _begin;
    private EndQuery? _end;
    private GetQueryUi? _verfuegbar;
    private GetQueryUi64? _ergebnis;
    private GetIntegerv? _integer;
    private readonly uint[] _ids = new uint[Platz];
    private readonly bool[] _offen = new bool[Platz];
    private int _jetzt;
    private bool _laeuft, _versucht, _es;

    /// <summary>Grund, warum die Uhr nicht misst (leer = misst oder noch nicht begonnen).</summary>
    public string Grund { get; private set; } = "";

    /// <summary>Misst die Uhr?</summary>
    public bool Aktiv => _laeuft;

    /// <summary>Letzte abgeholte GPU-Zeit eines Bilds (ms; unter 0 = noch keine).</summary>
    public double LetzteMs { get; private set; } = -1;

    /// <summary>Abgeholte und verworfene Messungen (Bericht).</summary>
    public long Gemessen { get; private set; }

    /// <inheritdoc cref="Gemessen"/>
    public long Verworfen { get; private set; }

    /// <summary>Anschliessen an Godots Signale (einmal; die Uhr beginnt im ersten Bild, dort ist der OpenGL-Kontext sicher da).</summary>
    public void Anschliessen()
    {
        RenderingServer.FramePreDraw += Vor;
        RenderingServer.FramePostDraw += Nach;
    }

    /// <summary>Loesen (Szene endet).</summary>
    public void Loesen()
    {
        RenderingServer.FramePreDraw -= Vor;
        RenderingServer.FramePostDraw -= Nach;
    }

    /// <summary>Zeile fuer den Bericht.</summary>
    public string Zeile() => _laeuft
        ? string.Create(CultureInfo.InvariantCulture, $"GPU-Uhr OpenGL{(_es ? " ES" : "")} (eigene Zeitabfrage je Bild, ganzes Bild): misst, {Gemessen} Bilder gemessen, {Verworfen} verworfen, letzte {LetzteMs:0.00} ms")
        : "GPU-Uhr OpenGL (eigene Zeitabfrage je Bild): misst nicht (" + (Grund.Length > 0 ? Grund : "noch kein Bild") + ")";

    private void Vor()
    {
        if (!_versucht)
        {
            _versucht = true;
            try
            {
                Grund = Beginnen();
            }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or MarshalDirectiveException or InvalidOperationException)
            {
                Grund = "Fehler beim Anschliessen: " + e.GetType().Name;
            }
            _laeuft = Grund.Length == 0;
            if (!_laeuft)
            {
                Loesen();
                return;
            }
        }
        if (!_laeuft)
        {
            return;
        }
        if (_offen[_jetzt])
        {
            // Ergebnis nach Platz Bildern noch nicht da: Platz freigeben (Wert verworfen), nie warten
            _offen[_jetzt] = false;
            Verworfen++;
        }
        _begin!(GlTimeElapsed, _ids[_jetzt]);
    }

    private void Nach()
    {
        if (!_laeuft)
        {
            return;
        }
        _end!(GlTimeElapsed);
        _offen[_jetzt] = true;
        _jetzt = (_jetzt + 1) % Platz;
        // aelteste offene Abfragen zuerst abholen, solange ihr Ergebnis da ist
        var disjoint = false;
        if (_es)
        {
            _integer!(GlGpuDisjoint, out var d);
            disjoint = d != 0;
        }
        for (var n = 0; n < Platz - 1; n++)
        {
            var i = (_jetzt + n) % Platz;
            if (!_offen[i])
            {
                continue;
            }
            _verfuegbar!(_ids[i], GlQueryResultAvailable, out var da);
            if (da == 0)
            {
                break;
            }
            _ergebnis!(_ids[i], GlQueryResult, out var ns);
            _offen[i] = false;
            if (disjoint)
            {
                Verworfen++;
                continue;
            }
            LetzteMs = ns / 1_000_000.0;
            Gemessen++;
        }
    }

    /// <summary>Nur im OpenGL-Weg, nur auf dem Strang des Kontexts, nur mit Zeitabfragen des Treibers. Leer = laeuft.</summary>
    private string Beginnen()
    {
        var treiber = RenderingServer.GetCurrentRenderingDriverName();
        if (!treiber.StartsWith("opengl3", StringComparison.Ordinal))
        {
            return "kein OpenGL-Weg (" + treiber + ")";
        }
        if ((int)ProjectSettings.GetSetting("rendering/driver/threads/thread_model", 1) == 2)
        {
            return "eigener Zeichen-Strang";
        }
        var (lib, holen) = Lader();
        if (holen is null)
        {
            return "keine OpenGL-Bibliothek fuer dieses System";
        }
        IntPtr Fn(string name)
        {
            var p = holen(name);
            return p != IntPtr.Zero ? p : lib != IntPtr.Zero && NativeLibrary.TryGetExport(lib, name, out var q) ? q : IntPtr.Zero;
        }
        T? D<T>(string name) where T : Delegate => Fn(name) is var p && p != IntPtr.Zero ? Marshal.GetDelegateForFunctionPointer<T>(p) : null;
        var getString = D<GetString>("glGetString");
        var getStringi = D<GetStringi>("glGetStringi");
        _integer = D<GetIntegerv>("glGetIntegerv");
        if (getString is null || getStringi is null || _integer is null)
        {
            return "Grundfunktionen fehlen";
        }
        var version = Marshal.PtrToStringAnsi(getString(GlVersion)) ?? "";
        if (version.Length == 0)
        {
            return "kein OpenGL-Kontext auf diesem Strang";
        }
        _es = version.StartsWith("OpenGL ES", StringComparison.Ordinal);
        _integer(GlNumExtensions, out var zahl);
        var gesucht = _es ? "GL_EXT_disjoint_timer_query" : "GL_ARB_timer_query";
        var hat = false;
        for (var i = 0; i < zahl && !hat; i++)
        {
            hat = Marshal.PtrToStringAnsi(getStringi(GlExtensions, (uint)i)) == gesucht;
        }
        if (!hat)
        {
            return "Treiber ohne " + gesucht + " (" + version + ")";
        }
        var gen = D<GenQueries>(_es ? "glGenQueriesEXT" : "glGenQueries") ?? D<GenQueries>("glGenQueries");
        _begin = D<BeginQuery>(_es ? "glBeginQueryEXT" : "glBeginQuery") ?? D<BeginQuery>("glBeginQuery");
        _end = D<EndQuery>(_es ? "glEndQueryEXT" : "glEndQuery") ?? D<EndQuery>("glEndQuery");
        _verfuegbar = D<GetQueryUi>(_es ? "glGetQueryObjectuivEXT" : "glGetQueryObjectuiv") ?? D<GetQueryUi>("glGetQueryObjectuiv");
        _ergebnis = D<GetQueryUi64>(_es ? "glGetQueryObjectui64vEXT" : "glGetQueryObjectui64v");
        if (gen is null || _begin is null || _end is null || _verfuegbar is null || _ergebnis is null)
        {
            return "Funktionen der Zeitabfrage fehlen (" + version + ")";
        }
        gen(Platz, _ids);
        // bis hier fehlerfrei: ein alter "disjoint"-Zustand wird mit dem ersten Lesen geloescht
        _integer(GlGpuDisjoint, out _);
        return "";
    }

    /// <summary>OpenGL-Bibliothek und Funktion zum Holen der Erweiterungs-Funktionen: Android und Linux mit EGL, Linux sonst GLX.</summary>
    private static (IntPtr Lib, GetProcAddress? Holen) Lader()
    {
        if (OperatingSystem.IsAndroid())
        {
            var egl = NativeLibrary.Load("libEGL.so");
            var gles = NativeLibrary.TryLoad("libGLESv2.so", out var g) ? g : IntPtr.Zero;
            return (gles, Marshal.GetDelegateForFunctionPointer<GetProcAddress>(NativeLibrary.GetExport(egl, "eglGetProcAddress")));
        }
        if (OperatingSystem.IsLinux())
        {
            // EGL nur, wenn Godot seinen Kontext mit EGL angelegt hat (Wayland); sonst GLX (X11)
            if (NativeLibrary.TryLoad("libEGL.so.1", out var egl) && NativeLibrary.TryGetExport(egl, "eglGetCurrentContext", out var cur)
                && Marshal.GetDelegateForFunctionPointer<GetCurrent>(cur)() != IntPtr.Zero)
            {
                NativeLibrary.TryLoad("libGLESv2.so.2", out var gles);
                return (gles, Marshal.GetDelegateForFunctionPointer<GetProcAddress>(NativeLibrary.GetExport(egl, "eglGetProcAddress")));
            }
            if (NativeLibrary.TryLoad("libGL.so.1", out var gl) && NativeLibrary.TryGetExport(gl, "glXGetProcAddressARB", out var glx))
            {
                return (gl, Marshal.GetDelegateForFunctionPointer<GetProcAddress>(glx));
            }
        }
        return (IntPtr.Zero, null);
    }
}
