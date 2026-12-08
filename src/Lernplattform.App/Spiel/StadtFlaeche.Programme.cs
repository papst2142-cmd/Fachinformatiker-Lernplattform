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
    /// <summary>
    /// Programmsatz einer Jahreszeit. B-08 (B3): je Art (Stadt, Saetze) ein Programm je Teil (<see cref="ShaderTeil"/>); Index 0 = voll
    /// (wie bisher), 1 bis 3 = Boden, Haus, Baum (0 = nicht uebersetzt, dann zeichnet das volle).
    /// </summary>
    private sealed class ProgrammSatz
    {
        public int[] Haupt { get; } = new int[ShaderTeile.Zahl];
        public int Auto { get; set; }
        public int[] Instanz { get; } = new int[ShaderTeile.Zahl];
    }

    /// <summary>
    /// Saetze je Platz: 0 bis 3 = Jahreszeit mit Normal-Maps (Mittel, Hoch, Werkzeug), 4 bis 7 = Jahreszeit ohne Normal-Maps
    /// (B-13: Grafikstufe Niedrig, <see cref="OhneNormalMaps"/>).
    /// </summary>
    private ProgrammSatz?[] _programmeJz = new ProgrammSatz?[8];
    private int _jzAktiv = -1;
    private bool _glEsMerk;
    private GlVersion _glVMerk;

    /// <summary>Messung und Tests: Jahreszeit (0 bis 3) des Programmsatzes, mit dem gerade gezeichnet wird; -1 = keiner.</summary>
    public int ProgrammJahreszeit => _jzAktiv < 0 ? -1 : _jzAktiv % 4;

    /// <summary>Messung und Tests: zeichnet der gewaehlte Programmsatz ohne Normal-Maps (Grafikstufe Niedrig)?</summary>
    public bool ProgrammOhneNormalMaps => _jzAktiv >= 4;

    /// <summary>
    /// B-13 (Nico: "Ja, Niedrig ohne Normal-Maps"): die gewaehlte Grafikstufe ist Niedrig (Wunsch, nicht die Anpassung an
    /// Waerme und Last, die nur Aufloesung und Bilder senkt); ohne Texturteile gibt es ohnehin keine Normal-Maps.
    /// </summary>
    private bool OhneNormalMaps => !ShaderOhneTex && _grafikWunsch == Grafikstufen.Niedrig;

    /// <summary>Messung und Tests: so viele Programmsaetze (je Jahreszeit einer, mit und ohne Normal-Maps) gibt es gerade.</summary>
    public int ProgrammSaetze => _programmeJz.Count(s => s is not null);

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
        // B-13: Niedrig zeichnet mit dem Satz ohne Normal-Maps (Platz 4 bis 7); ein Wechsel der Stufe wirkt ab der naechsten Szene
        var ohneNm = OhneNormalMaps;
        var platz = jz + (ohneNm ? 4 : 0);
        if (platz == _jzAktiv && _programm != 0)
        {
            return;
        }
        var satz = _programmeJz[platz];
        if (satz is null)
        {
            var (es, v) = (_glEsMerk, _glVMerk);
            satz = new ProgrammSatz();
            satz.Haupt[0] = Programm(gl, es, v, jz: jz, ohneNormalMaps: ohneNm);
            satz.Auto = Programm(gl, es, v, autos: true, jz: jz, ohneNormalMaps: ohneNm);
            satz.Instanz[0] = InstancingDa ? Programm(gl, es, v, instanzen: true, jz: jz, ohneNormalMaps: ohneNm) : 0;
            // B-08 (B3): Teilprogramme nur mit Texturteilen (ohne Grafikchip bleibt alles beim vollen Programm)
            if (TeileErlaubt)
            {
                for (var t = 1; t < ShaderTeile.Zahl; t++)
                {
                    satz.Haupt[t] = Programm(gl, es, v, jz: jz, teil: (ShaderTeil)t, ohneNormalMaps: ohneNm);
                    satz.Instanz[t] = InstancingDa ? Programm(gl, es, v, instanzen: true, jz: jz, teil: (ShaderTeil)t, ohneNormalMaps: ohneNm) : 0;
                }
            }
            _programmeJz[platz] = satz;
        }
        _jzAktiv = platz;
        _programm = satz.Haupt[0];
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
        _instanzProgramm = satz.Instanz[0];
        TeileOrteHolen(gl, satz);
        if (_instanzProgramm != 0)
        {
            var io = _instanzTeile[0]!;
            (_instanzOrtSichtProj, _instanzOrtHell, _instanzOrtDurch, _instanzLichtOrte, _instanzDunstOrte, _instanzTanneOrte) =
                (io.SichtProj, io.Hell, io.Durch, io.Licht, io.Dunst, io.Tanne);
        }
        ProgrammNormal(gl);
        ShaderZeile = "Shader-Variante: Jahreszeit " + JahreszeitNamen[jz] + " fest im Programm (je Jahreszeit ein Satz, "
            + ProgrammSaetze.ToString(System.Globalization.CultureInfo.InvariantCulture) + " von 8 übersetzt), "
            + (ShaderOhneTex ? "ohne Texturteile (kein Grafikchip)" : "mit Texturteilen")
            + (satz.Haupt[1] != 0 ? ", Teilprogramme Boden/Haus/Baum" : ", ohne Teilprogramme")
            + (ohneNm ? ", ohne Normal-Maps (Niedrig)" : "");
    }

    private static readonly string[] LichtNamen = ["uTag", "uTonR", "uTonG", "uTonB", "uNacht", "uAugeX", "uAugeY", "uAugeZ"];

    /// <summary>Alle Programmsaetze freigeben (gl null: Zusammenhang verloren, nur vergessen).</summary>
    private void ProgrammeFrei(GlInterface? gl)
    {
        if (gl is not null)
        {
            foreach (var satz in _programmeJz)
            {
                if (satz is null)
                {
                    continue;
                }
                foreach (var p in satz.Haupt.Append(satz.Auto).Concat(satz.Instanz))
                {
                    if (p != 0)
                    {
                        gl.DeleteProgram(p);
                    }
                }
            }
        }
        _programmeJz = new ProgrammSatz?[8];
        TeileVergessen();
        _jzAktiv = -1;
        _programm = 0;
        _autoProgramm = 0;
        _instanzProgramm = 0;
    }
}
