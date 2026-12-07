using Avalonia.OpenGL;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle G5b (A 1.50.0, Weisung P12-594, Entwurf P12-364 a): das gebackene Licht des Bodens (<see cref="Lichtkarte"/>) als
/// Textur mit zwei Kanaelen (RG8) auf Einheit 4. Der Shader dunkelt damit nur Bodenflaechen; ohne Karte (innen, waehrend der
/// Rechnung, Schalter aus) bleibt das Bild wie bis A 1.49.0. Jedes Programm bekommt die Einheit, damit der Sampler nie auf
/// Einheit 0 (Textur-Feld) zeigt.
/// </summary>
public sealed partial class StadtFlaeche
{
    private const int GlTexture2D = 0x0DE1, GlRg8 = 0x822B, GlRg = 0x8227, EinheitLicht = 4;
    private int _lichtTex;
    private Lichtkarte? _lichtGeladen;

    /// <summary>Zeile fuer den Problembericht: Groesse und Zeit des Hochladens der Lichtkarte.</summary>
    public static string LichtZeile { get; private set; } = "Licht: noch keine Karte";

    private unsafe void LichtkarteBinden(GlInterface gl, Lichtkarte? karte)
    {
        var aktiv = (delegate* unmanaged[Stdcall]<int, void>)GlFunktion(gl, "glActiveTexture");
        var ausrichten = (delegate* unmanaged[Stdcall]<int, int, void>)GlFunktion(gl, "glPixelStorei");
        if (_lichtTex == 0)
        {
            _lichtTex = gl.GenTexture();
            aktiv(TexEinheit0 + EinheitLicht);
            gl.BindTexture(GlTexture2D, _lichtTex);
            var weiss = new byte[] { 255, 255 };
            ausrichten(0x0CF5, 1); // GL_UNPACK_ALIGNMENT
            fixed (byte* w = weiss)
            {
                gl.TexImage2D(GlTexture2D, 0, GlRg8, 1, 1, 0, GlRg, TexUnsignedByte, (IntPtr)w);
            }
            LichtFilter(gl);
            _lichtGeladen = null;
            foreach (var p in AlleProgramme())
            {
                if (p != 0)
                {
                    gl.UseProgram(p);
                    gl.Uniform1i(gl.GetUniformLocationString(p, "uSchatten"), EinheitLicht);
                }
            }
            ProgrammNormal(gl);
        }
        if (karte is not null && !ReferenceEquals(karte, _lichtGeladen))
        {
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            aktiv(TexEinheit0 + EinheitLicht);
            gl.BindTexture(GlTexture2D, _lichtTex);
            ausrichten(0x0CF5, 1);
            fixed (byte* p = karte.Rg)
            {
                gl.TexImage2D(GlTexture2D, 0, GlRg8, karte.Breite, karte.Hoehe, 0, GlRg, TexUnsignedByte, (IntPtr)p);
            }
            LichtFilter(gl);
            _lichtGeladen = karte;
            LichtZeile = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"Licht: Karte {karte.Breite}x{karte.Hoehe} hochgeladen in {uhr.Elapsed.TotalMilliseconds:F0} ms");
        }
        aktiv(TexEinheit0 + EinheitLicht);
        gl.BindTexture(GlTexture2D, _lichtTex);
        aktiv(TexEinheit0);
        var an = karte is not null && ReferenceEquals(karte, _lichtGeladen);
        // B-08 (B3): jedes Stadt-Programm (voll und Teile) bekommt die Lichtkarte, die Saetze wie bisher nicht
        var familie = HauptFamilie().ToList();
        foreach (var o in familie)
        {
            if (familie.Count > 1)
            {
                gl.UseProgram(o.Programm);
            }
            gl.Uniform1f(gl.GetUniformLocationString(o.Programm, "uSchattenAn"), an ? 1f : 0f);
            if (an)
            {
                var ort = gl.GetUniformLocationString(o.Programm, "uSchattenRahmen");
                var u4f = (delegate* unmanaged[Stdcall]<int, float, float, float, float, void>)GlFunktion(gl, "glUniform4f");
                u4f(ort, karte!.X, karte.Z, karte.Breite * Lichtkarte.Zelle, karte.Hoehe * Lichtkarte.Zelle);
            }
        }
        if (familie.Count > 1)
        {
            ProgrammNormal(gl);
        }
    }

    private static void LichtFilter(GlInterface gl)
    {
        gl.TexParameteri(GlTexture2D, 0x2801, 0x2601); // MIN_FILTER = LINEAR
        gl.TexParameteri(GlTexture2D, 0x2800, 0x2601); // MAG_FILTER = LINEAR
        gl.TexParameteri(GlTexture2D, 0x2802, 0x812F); // WRAP_S = CLAMP_TO_EDGE
        gl.TexParameteri(GlTexture2D, 0x2803, 0x812F); // WRAP_T = CLAMP_TO_EDGE
    }

    /// <summary>Beim Verlust des GL-Kontexts: Textur vergessen, beim naechsten Bild neu anlegen.</summary>
    private void LichtVergessen()
    {
        _lichtTex = 0;
        _lichtGeladen = null;
    }
}
