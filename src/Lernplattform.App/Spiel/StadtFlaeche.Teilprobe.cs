using Avalonia.OpenGL;
using Lernplattform.Core.Spiel.Probe;
using static Avalonia.OpenGL.GlConsts;

namespace Lernplattform.Spiel;

/// <summary>
/// Weisung B-08 Punkt 2 / B-09 (2a): Teilprobe, GPU-Zeit je Teil des Bilds (<see cref="Teilprobe"/>). Einmal je Version, nach
/// <see cref="Teilprobe.NachBildern"/> Bildern draussen, nur mit eigenem Bildspeicher (Aufloesung unter 100 %, so bleibt das
/// gezeigte Bild unberuehrt: es ist schon gestreckt), mit Zeitabfrage und OpenGL. Gezeichnet wird nach dem Bild in den eigenen
/// Bildspeicher, den das naechste Bild ohnehin neu loescht. Kostet einmal rund 8 Bilder Zeichenzeit. Im Start-Test nur auf
/// Anforderung (<see cref="TeilprobeFuerTests"/>), damit seine Zeitmessungen gleich bleiben.
/// </summary>
public sealed partial class StadtFlaeche
{
    /// <summary>Zeile im Problembericht (letzte Teilprobe dieser Version).</summary>
    public static string TeilprobeZeile { get; private set; } = Teilprobe.NochNicht;

    /// <summary>Start-Test und Fotos: Teilprobe auch mit LERNPLATTFORM_MESSUNG_AUTO=1 (sonst dort aus).</summary>
    public static bool TeilprobeFuerTests { get; set; }

    /// <summary>Teil, dessen Netze gerade nicht gezeichnet werden (-1 = alle zeichnen).</summary>
    private int _teilprobeOhne = -1;

    private int _teilprobeBilder;
    private bool _teilprobeErledigt;
    private readonly int[] _teilprobeAbfragen = new int[4 * Teilprobe.Runden];

    /// <summary>Netz mit diesem Teil in der Teilprobe weglassen?</summary>
    private bool TeilprobeWeg(ShaderTeil teil) => _teilprobeOhne > 0 && (int)teil == _teilprobeOhne;

    private static string? TeilprobeDatei() =>
        Vulkan.ZeichenwegJetzt.Ordner is { } o && Vulkan.ZeichenwegJetzt.Version.Length > 0 ? Path.Combine(o, Teilprobe.Datei) : null;

    /// <summary>Nach dem Bild: faellig? Dann messen (nur im Zeichnen-Faden, nach allen Zaehlern des Bilds).</summary>
    private void TeilprobeNachBild(GlInterface gl)
    {
        if (_teilprobeErledigt)
        {
            return;
        }
        if (!_lage.Szene || !_lage.Draussen || _lage.Innen is not null || _laedtVor)
        {
            _teilprobeBilder = 0;
            return;
        }
        if (++_teilprobeBilder < Teilprobe.NachBildern)
        {
            return;
        }
        _teilprobeErledigt = true;
        var datei = TeilprobeDatei();
        var version = Vulkan.ZeichenwegJetzt.Version;
        if (datei is null || (Environment.GetEnvironmentVariable("LERNPLATTFORM_MESSUNG_AUTO") == "1" && !TeilprobeFuerTests))
        {
            return;
        }
        try
        {
            if (File.Exists(datei) && Teilprobe.Gespeichert(File.ReadAllText(datei), version) is { } alt)
            {
                TeilprobeZeile = alt;
                return;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }
        if (ZeichnetMitVulkan || !ZeitabfrageDa || !_bildFbAktiv || _bildFb == 0 || _hauptTeile[1] is null || _glSchicht is null)
        {
            TeilprobeZeile = "Teilprobe (GPU-Zeit je Teil): nicht möglich (" + (ZeichnetMitVulkan ? "zeichnet mit Vulkan, nur mit OpenGL"
                : !ZeitabfrageDa ? "Treiber ohne Zeitabfrage"
                : _hauptTeile[1] is null ? "ohne Teilprogramme" : "Auflösung 100 %, kein eigener Bildspeicher") + ")";
            return;
        }
        TeilprobeZeile = TeilprobeMessen(gl, version);
        try
        {
            File.WriteAllText(datei, Teilprobe.Inhalt(version, TeilprobeZeile));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        Messung.Messwerte.Notiere(TeilprobeZeile);
    }

    private unsafe string TeilprobeMessen(GlInterface gl, string version)
    {
        var gen = (delegate* unmanaged[Stdcall]<int, int*, void>)_glGenQ;
        var beginn = (delegate* unmanaged[Stdcall]<int, int, void>)_glBeginQ;
        var ende = (delegate* unmanaged[Stdcall]<int, void>)_glEndQ;
        var lesen = (delegate* unmanaged[Stdcall]<int, int, ulong*, void>)_glQObjui64v;
        var binden = (delegate* unmanaged[Stdcall]<int, int, void>)_glBindFb;
        var fertig = (delegate* unmanaged[Stdcall]<void>)GlFunktion(gl, "glFinish");
        fixed (int* ids = _teilprobeAbfragen)
        {
            gen(_teilprobeAbfragen.Length, ids);
        }
        binden(GlFramebuffer, _bildFb);
        var himmel = _lage.Himmel;
        Span<double> wand = [double.MaxValue, double.MaxValue, double.MaxValue, double.MaxValue];
        try
        {
            for (var runde = 0; runde < Teilprobe.Runden; runde++)
            {
                for (var art = 0; art < 4; art++)
                {
                    // art 0 = ganz, 1 = ohne Boden, 2 = ohne Haus, 3 = ohne Baum (wie ShaderTeil)
                    _teilprobeOhne = art == 0 ? -1 : art;
                    gl.Viewport(0, 0, _bildB, _bildH);
                    gl.ClearColor(himmel.X, himmel.Y, himmel.Z, 1f);
                    gl.ClearDepth(1f);
                    gl.Enable(GL_DEPTH_TEST);
                    gl.DepthFunc(GlLequal);
                    gl.DepthMask(1);
                    gl.Clear(GL_COLOR_BUFFER_BIT | GL_DEPTH_BUFFER_BIT);
                    if (fertig is not null)
                    {
                        fertig();
                    }
                    var uhr = System.Diagnostics.Stopwatch.GetTimestamp();
                    beginn(GlTimeElapsed, _teilprobeAbfragen[(runde * 4) + art]);
                    SzeneZeichnen(_glSchicht!, _lage);
                    // Sammelliste 529 (Lenovo A 1.53.3: Boden/Haeuser/Baeume je 0.0 ms, Rest 158.6 ms): Kachel-Grafikkarten (Mali) und
                    // llvmpipe zeichnen erst beim Abschicken; ohne Warten lag die Arbeit ausserhalb der Zeitabfrage (und das naechste
                    // Loeschen verwarf sie). Darum jede Messung innerhalb der Abfrage fertig zeichnen lassen.
                    if (fertig is not null)
                    {
                        fertig();
                    }
                    wand[art] = Math.Min(wand[art], System.Diagnostics.Stopwatch.GetElapsedTime(uhr).TotalMilliseconds);
                    ende(GlTimeElapsed);
                }
            }
        }
        finally
        {
            _teilprobeOhne = -1;
            gl.Disable(GL_DEPTH_TEST);
            binden(GlFramebuffer, _zielFb);
        }
        Span<double> beste = [double.MaxValue, double.MaxValue, double.MaxValue, double.MaxValue];
        for (var i = 0; i < _teilprobeAbfragen.Length; i++)
        {
            ulong ns = 0;
            lesen(_teilprobeAbfragen[i], GlQueryResult, &ns);
            beste[i % 4] = Math.Min(beste[i % 4], ns / 1e6);
        }
        var loeschen = GlFunktion(gl, "glDeleteQueries", "glDeleteQueriesEXT");
        if (loeschen != 0)
        {
            fixed (int* ids = _teilprobeAbfragen)
            {
                ((delegate* unmanaged[Stdcall]<int, int*, void>)loeschen)(_teilprobeAbfragen.Length, ids);
            }
        }
        return Teilprobe.Zeile(version, _bildB, _bildH, beste[0], beste[1], beste[2], beste[3])
            + (fertig is not null ? Teilprobe.WandAnhang(wand[0], wand[1], wand[2], wand[3]) : "");
    }
}
