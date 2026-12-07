using Avalonia.OpenGL;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>B-08 (B3): Teilprogramme (Orte der Uniforms, Wechsel beim Zeichnen).</summary>
public sealed partial class StadtFlaeche
{
    /// <summary>Gegenprobe B-08 (B3): ohne Teilprogramme, jedes Netz mit dem vollen Programm (Stand A 1.53.x).</summary>
    public const string GegenprobeTeile = "B08B3";

    /// <summary>Orte der Uniforms eines Stadt-Programms (je Teil).</summary>
    private sealed record HauptOrte(int Programm, int Mvp, int Modell, int Hell, int Durch, int[] Licht, int[] Dunst);

    /// <summary>Orte der Uniforms eines Satz-Programms (Instancing, je Teil).</summary>
    private sealed record InstanzOrte(int Programm, int SichtProj, int Hell, int Durch, int[] Licht, int[] Dunst, int[] Tanne);

    private HauptOrte?[] _hauptTeile = new HauptOrte?[ShaderTeile.Zahl];
    private InstanzOrte?[] _instanzTeile = new InstanzOrte?[ShaderTeile.Zahl];

    /// <summary>Teil des Stadt-Programms, das gerade benutzt wird (nur gueltig nach <see cref="ProgrammNormal"/>).</summary>
    private int _teilJetzt;

    /// <summary>Wert von uDurch, der fuer das naechste Netz gilt (geht beim Wechsel des Teils mit).</summary>
    private float _durchJetzt;

    /// <summary>Messung und Tests: Zeichenaufrufe dieses Bilds je Teil (Index = <see cref="ShaderTeil"/>).</summary>
    private readonly int[] _aufrufeTeil = new int[ShaderTeile.Zahl];

    /// <summary>Messung und Tests: Zeichenaufrufe des letzten Bilds je Teil (voll, Boden, Haus, Baum).</summary>
    public int[] LetzteAufrufeJeTeil { get; } = new int[ShaderTeile.Zahl];

    /// <summary>
    /// Zeile im Problembericht (B-08 Punkt 2): mit welchem Teil des Stadt-Programms die Netze des letzten 3D-Bilds gezeichnet wurden
    /// (Saetze mit Instancing nicht mitgezaehlt).
    /// </summary>
    public static string TeileZeile { get; private set; } = "Netze je Shader-Teil: noch kein 3D-Bild";

    private readonly int[] _teileZeileStand = [-1, -1, -1, -1];

    private void TeileZeileSetzen()
    {
        var a = _aufrufeTeil;
        // nur bei Aenderung neu (kein neuer Text je Bild)
        if (a.AsSpan().SequenceEqual(_teileZeileStand))
        {
            return;
        }
        a.CopyTo(_teileZeileStand, 0);
        TeileZeile = _hauptTeile[1] is null
            ? "Netze je Shader-Teil: ohne Teilprogramme, alle " + a[0] + " mit dem vollen Programm"
            : "Netze je Shader-Teil (letztes Bild): voll " + a[0] + ", Boden " + a[1] + ", Haus " + a[2] + ", Baum " + a[3];
    }

    /// <summary>Teilprogramme nur mit Texturteilen und ohne Gegenprobe.</summary>
    private bool TeileErlaubt => !ShaderOhneTex && !Lernplattform.Core.Spiel.Probe.Gegenprobe.Ohne(GegenprobeTeile);

    private static readonly string[] TanneNamen = ["uTanneAn", "uTanneSaat", "uTanneB", "uTanneH", "uTanneFuss", "uLaubH"];

    private void TeileOrteHolen(GlInterface gl, ProgrammSatz satz)
    {
        for (var t = 0; t < ShaderTeile.Zahl; t++)
        {
            var p = satz.Haupt[t];
            _hauptTeile[t] = p == 0 ? null : new HauptOrte(p, gl.GetUniformLocationString(p, "uMvp"), gl.GetUniformLocationString(p, "uModell"),
                gl.GetUniformLocationString(p, "uHell"), gl.GetUniformLocationString(p, "uDurch"),
                [.. LichtNamen.Select(n => gl.GetUniformLocationString(p, n))], DunstOrte(gl, p));
            var q = satz.Instanz[t];
            _instanzTeile[t] = q == 0 ? null : new InstanzOrte(q, gl.GetUniformLocationString(q, "uSichtProj"), gl.GetUniformLocationString(q, "uHell"),
                gl.GetUniformLocationString(q, "uDurch"), [.. LichtNamen.Select(n => gl.GetUniformLocationString(q, n))], DunstOrte(gl, q),
                [.. TanneNamen.Select(n => gl.GetUniformLocationString(q, n))]);
        }
    }

    private void TeileVergessen()
    {
        _hauptTeile = new HauptOrte?[ShaderTeile.Zahl];
        _instanzTeile = new InstanzOrte?[ShaderTeile.Zahl];
        _teilJetzt = 0;
    }

    /// <summary>Alle Programme des gewaehlten Satzes (Saetze, Autos, Stadt; je Teil), fuer Werte, die in jedem Programm gleich sind.</summary>
    private int[] AlleProgramme()
    {
        var satz = _jzAktiv >= 0 ? _programmeJz[_jzAktiv] : null;
        return satz is null ? [_instanzProgramm, _autoProgramm, _programm] : [.. satz.Instanz, satz.Auto, .. satz.Haupt];
    }

    /// <summary>Alle Stadt-Programme des gewaehlten Satzes (voll und Teile), fuer Werte, die bisher nur das Stadt-Programm bekam.</summary>
    private IEnumerable<HauptOrte> HauptFamilie() => _hauptTeile.Where(o => o is not null).Select(o => o!);

    /// <summary>Das volle Stadt-Programm benutzen (wie bisher <c>gl.UseProgram(_programm)</c>).</summary>
    private void ProgrammNormal(GlInterface gl)
    {
        gl.UseProgram(_programm);
        gl.Uniform1f(_ortDurch, _durchJetzt);
        _teilJetzt = 0;
    }

    /// <summary>uDurch fuer die folgenden Netze setzen (im Programm, das gerade benutzt wird; ein Wechsel nimmt den Wert mit).</summary>
    private void DurchSetzen(GlInterface gl, float wert)
    {
        _durchJetzt = wert;
        gl.Uniform1f(_hauptTeile[_teilJetzt]?.Durch ?? _ortDurch, wert);
    }

    /// <summary>Stadt-Programm fuer ein Netz waehlen; gibt die Orte zurueck, mit denen gezeichnet wird.</summary>
    private HauptOrte? TeilAktiv(GlInterface gl, ShaderTeil teil)
    {
        var t = (int)teil;
        // halb durchsichtige Netze (uDurch, Schachbrett) immer mit dem vollen Programm: mit dem Haus-Programm war das
        // durchsichtige Haus unter Vulkan dunkler (Pixelvergleich B-08, Gegenprobe Haus voll = bytegleich); betrifft
        // hoechstens die wenigen Haeuser vor der Figur
        if (_hauptTeile[t] is null || _durchJetzt > 0.5f)
        {
            t = 0;
        }
        if (t != _teilJetzt && _hauptTeile[t] is { } o)
        {
            gl.UseProgram(o.Programm);
            gl.Uniform1f(o.Durch, _durchJetzt);
            _teilJetzt = t;
        }
        _aufrufeTeil[t]++;
        return _hauptTeile[_teilJetzt];
    }

    /// <summary>Satz-Programm (Instancing) fuer ein Netz: Index des Teils, der gezeichnet wird (0 = voll).</summary>
    private int InstanzTeil(ShaderTeil teil) => _instanzTeile[(int)teil] is null ? 0 : (int)teil;
}
