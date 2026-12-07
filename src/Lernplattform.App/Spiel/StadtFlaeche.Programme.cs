using Avalonia.OpenGL;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// A 1.53.1 (Weisung P12-695, Lenovo TB311FU: 40-48 ms Grafikkarte je Bild): je Jahreszeit ein eigener Satz Programme (Stadt,
/// Autos, Saetze), die Jahreszeit steht fest im Pixel-Shader (<c>JZ</c>). Vorher kam sie als Uniform, und jedes Programm trug den
/// Code aller vier Jahreszeiten mit (Pixel-Shader: 1877 statt 1258 Befehle im Sommer, 40 statt 29 Texturabrufe; Mobil-Grafikkarten
/// planen die Register fuer den laengsten Weg). Ein Satz entsteht beim ersten Bild seiner Jahreszeit (beim Einrichten der Sommer,
/// den auch jeder Innenraum zeichnet); gewaehlt wird er zu Beginn jeder Szene. Gleiche Rechnung, gleiches Bild.
/// </summary>
public sealed partial class StadtFlaeche
{
    private (int Haupt, int Auto, int Instanz)[] _programmeJz = new (int, int, int)[4];
    private int _jzAktiv = -1;
    private bool _glEsMerk;
    private GlVersion _glVMerk;

    /// <summary>Messung und Tests: Jahreszeit (0 bis 3) des Programmsatzes, mit dem gerade gezeichnet wird; -1 = keiner.</summary>
    public int ProgrammJahreszeit => _jzAktiv;

    /// <summary>Messung und Tests: so viele Programmsaetze (je Jahreszeit einer) gibt es gerade.</summary>
    public int ProgrammSaetze => _programmeJz.Count(s => s.Haupt != 0);

    /// <summary>
    /// Problembericht (Weisung P12-697 Punkt 4): Zeile mit der Shader-Variante, mit der zuletzt gezeichnet wurde (Jahreszeit fest im
    /// Programm, Zahl der uebersetzten Saetze, mit oder ohne Texturteile); die Grafikstufe nennt die Zeile "Einstellungen".
    /// </summary>
    public static string ShaderZeile { get; private set; } = "Shader-Variante: noch keine (3D noch nicht gezeichnet)";

    private static readonly string[] JahreszeitNamen = ["Frühling", "Sommer", "Herbst", "Winter"];

    /// <summary>Nummer der Jahreszeit im Shader (0 Fruehling, 1 Sommer, 2 Herbst, 3 Winter); innen und ohne Szene Sommer.</summary>
    internal static int Jahreszeitnummer(bool draussen, StadtSzene? szene) =>
        !draussen || szene is null || JahreszeitenAusFuerFotos ? 1 : szene.Jahreszeit switch
        {
            Jahreszeit.Fruehling => 0,
            Jahreszeit.Herbst => 2,
            Jahreszeit.Winter => 3,
            _ => 1,
        };

    /// <summary>
    /// Den Programmsatz der Jahreszeit <paramref name="jz"/> nehmen (beim ersten Mal uebersetzen) und die Orte der Uniforms holen,
    /// die je Bild gesetzt werden. Danach ist das Stadt-Programm aktiv.
    /// </summary>
    private void ProgrammeWaehlen(GlInterface gl, int jz)
    {
        if (jz == _jzAktiv && _programm != 0)
        {
            return;
        }
        var satz = _programmeJz[jz];
        if (satz.Haupt == 0)
        {
            var (es, v) = (_glEsMerk, _glVMerk);
            satz = (Programm(gl, es, v, jz: jz), Programm(gl, es, v, autos: true, jz: jz), InstancingDa ? Programm(gl, es, v, instanzen: true, jz: jz) : 0);
            _programmeJz[jz] = satz;
        }
        _jzAktiv = jz;
        _programm = satz.Haupt;
        _ortMvp = gl.GetUniformLocationString(_programm, "uMvp");
        _ortModell = gl.GetUniformLocationString(_programm, "uModell");
        _ortHell = gl.GetUniformLocationString(_programm, "uHell");
        _ortDurch = gl.GetUniformLocationString(_programm, "uDurch");
        _lichtOrte = [.. LichtNamen.Select(n => gl.GetUniformLocationString(_programm, n))];
        _dunstOrte = DunstOrte(gl, _programm);
        _autoProgramm = satz.Auto;
        _autoOrtSichtProj = gl.GetUniformLocationString(_autoProgramm, "uSichtProj");
        _autoOrtLagen = gl.GetUniformLocationString(_autoProgramm, "uAutos");
        _autoOrtHell = gl.GetUniformLocationString(_autoProgramm, "uHell");
        _autoOrtDurch = gl.GetUniformLocationString(_autoProgramm, "uDurch");
        _autoLichtOrte = [.. LichtNamen.Select(n => gl.GetUniformLocationString(_autoProgramm, n))];
        _autoDunstOrte = DunstOrte(gl, _autoProgramm);
        _instanzProgramm = satz.Instanz;
        if (_instanzProgramm != 0)
        {
            _instanzOrtSichtProj = gl.GetUniformLocationString(_instanzProgramm, "uSichtProj");
            _instanzOrtHell = gl.GetUniformLocationString(_instanzProgramm, "uHell");
            _instanzOrtDurch = gl.GetUniformLocationString(_instanzProgramm, "uDurch");
            _instanzLichtOrte = [.. LichtNamen.Select(n => gl.GetUniformLocationString(_instanzProgramm, n))];
            _instanzDunstOrte = DunstOrte(gl, _instanzProgramm);
            _instanzTanneOrte = [.. new[] { "uTanneAn", "uTanneSaat", "uTanneB", "uTanneH", "uTanneFuss", "uLaubH" }.Select(n => gl.GetUniformLocationString(_instanzProgramm, n))];
        }
        gl.UseProgram(_programm);
        ShaderZeile = "Shader-Variante: Jahreszeit " + JahreszeitNamen[jz] + " fest im Programm (je Jahreszeit ein Satz, "
            + ProgrammSaetze.ToString(System.Globalization.CultureInfo.InvariantCulture) + " von 4 übersetzt), "
            + (ShaderOhneTex ? "ohne Texturteile (kein Grafikchip)" : "mit Texturteilen");
    }

    private static readonly string[] LichtNamen = ["uTag", "uTonR", "uTonG", "uTonB", "uNacht", "uAugeX", "uAugeY", "uAugeZ"];

    /// <summary>Alle Programmsaetze freigeben (gl null: Zusammenhang verloren, nur vergessen).</summary>
    private void ProgrammeFrei(GlInterface? gl)
    {
        if (gl is not null)
        {
            foreach (var (haupt, auto, instanz) in _programmeJz)
            {
                foreach (var p in (ReadOnlySpan<int>)[haupt, auto, instanz])
                {
                    if (p != 0)
                    {
                        gl.DeleteProgram(p);
                    }
                }
            }
        }
        _programmeJz = new (int, int, int)[4];
        _jzAktiv = -1;
        _programm = 0;
        _autoProgramm = 0;
        _instanzProgramm = 0;
    }
}
