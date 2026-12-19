using System.Collections.Concurrent;
using System.Diagnostics;
using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Avalonia.Rendering;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Core.Texte;
using static Avalonia.OpenGL.GlConsts;

namespace Lernplattform.Spiel;

/// <summary>
/// Engine festigen 3 (A 1.16.0, Weisung P12-395/P12-399): Teil von <see cref="StadtFlaeche"/> mit den Shader-Quellen und dem
/// Uebersetzen der Programme. Reiner Umzug aus StadtFlaeche.cs, nichts geaendert.
/// </summary>
public sealed partial class StadtFlaeche
{
    /// <summary>Umstieg Godot (GU-02): Quellen liegen in der Engine (<see cref="StadtShaderQuellen"/>); hier nur Weiterleitungen.</summary>
    internal static string Kopf(bool es, GlVersion v, bool ecke) => StadtShaderQuellen.Kopf(es, v.Major, v.Minor, ecke);

    internal static (string Ecke, string Pixel) Quellen(bool es, GlVersion v, bool autos = false, bool instanzen = false, bool ohneTex = false, int jz = 1,
        ShaderTeil teil = ShaderTeil.Voll) => StadtShaderQuellen.Quellen(es, v.Major, v.Minor, autos, instanzen, ohneTex, jz, teil);

    /// <summary>A 1.51.0 (Lauf 1447): true = diese Flaeche zeichnet ohne Grafikkarte, die Shader ohne Texturteile (<see cref="Quellen"/>).</summary>
    public bool ShaderOhneTex { get; private set; }

    /// <summary>Gegenprobe Lauf 1447: auch ohne Grafikkarte den vollen Shader uebersetzen (Stand fd726a5; nur Tests und Start-Test).</summary>
    public static bool ShaderVollFuerTests { get => ShaderVoll.Value; set => ShaderVoll.Value = value; }
    private static readonly AsyncLocal<bool> ShaderVoll = new();

    /// <summary>
    /// Ein Programm uebersetzen (oder aus dem Speicher laden) und seine Textur-Einheiten setzen. A 1.53.1 (Weisung P12-695): je
    /// Jahreszeit ein eigenes Programm, das auch spaeter (beim ersten Bild einer anderen Jahreszeit) entstehen kann; darum stehen die
    /// festen Einheiten gleich hier und nicht erst beim Anlegen der Texturen (dort werden sie weiter fuer alle gesetzt).
    /// </summary>
    private int Programm(GlInterface gl, bool es, GlVersion v, bool autos = false, bool instanzen = false, int jz = 1, ShaderTeil teil = ShaderTeil.Voll)
    {
        var p = ProgrammBauen(gl, es, v, autos, instanzen, jz, teil);
        gl.UseProgram(p);
        foreach (var (name, einheit) in (ReadOnlySpan<(string, int)>)[("uTexFarbe", EinheitFarbe), ("uTexTiefe", EinheitTiefe), ("uSchatten", EinheitLicht), ("uBodenKarte", EinheitBoden)])
        {
            var ort = gl.GetUniformLocationString(p, name);
            if (ort >= 0)
            {
                gl.Uniform1i(ort, einheit);
            }
        }
        return p;
    }

    private int ProgrammBauen(GlInterface gl, bool es, GlVersion v, bool autos, bool instanzen, int jz, ShaderTeil teil)
    {
        var (eckeQuelle, pixelQuelle) = Quellen(es, v, autos, instanzen, ShaderOhneTex, jz, teil);
        // Sammelliste 512: schon einmal in diesem Programmlauf uebersetzt -> fertiges Programm laden
        var schluessel = ProgrammSchluessel(gl, eckeQuelle, pixelQuelle, autos, instanzen);
        if (ProgrammAusSpeicher(gl, schluessel) is var gespeichert and not 0)
        {
            return gespeichert;
        }
        var vs = gl.CreateShader(GL_VERTEX_SHADER);
        var fehler = gl.CompileShaderAndGetError(vs, eckeQuelle);
        if (fehler is not null)
        {
            throw new InvalidOperationException("Ecken-Shader: " + fehler);
        }
        var fs = gl.CreateShader(GL_FRAGMENT_SHADER);
        fehler = gl.CompileShaderAndGetError(fs, pixelQuelle);
        if (fehler is not null)
        {
            throw new InvalidOperationException("Pixel-Shader: " + fehler);
        }
        var p = gl.CreateProgram();
        gl.AttachShader(p, vs);
        gl.AttachShader(p, fs);
        gl.BindAttribLocationString(p, 0, "aOrt");
        gl.BindAttribLocationString(p, 1, "aNormale");
        gl.BindAttribLocationString(p, 2, "aFarbe");
        if (autos)
        {
            gl.BindAttribLocationString(p, 3, "aNummer");
        }
        if (instanzen)
        {
            for (var k = 0; k < 4; k++)
            {
                gl.BindAttribLocationString(p, 4 + k, "aLage" + k);
            }
        }
        ProgrammAufhebenBitten(gl, p);
        fehler = gl.LinkProgramAndGetError(p);
        gl.DeleteShader(vs);
        gl.DeleteShader(fs);
        if (fehler is not null)
        {
            throw new InvalidOperationException("Programm: " + fehler);
        }
        ProgrammMerken(gl, p, schluessel);
        return p;
    }
}
