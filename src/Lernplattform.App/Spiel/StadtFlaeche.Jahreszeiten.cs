using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Numerics;
using Avalonia.OpenGL;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// A 1.51.0 (Weisungen P12-606, P12-609, P12-610): Jahreszeiten und Wasser im Shader, nur Darstellung, keine Dreiecke und keine
/// Aufrufe mehr. Je Bild: Jahreszeit (<c>uJz</c>: 0 Fruehling, 1 Sommer, 2 Herbst, 3 Winter), nasse Strasse im Herbst mit dem
/// Schein der Laternen, Zeit der Wellen (bei „Niedrig“ steht das Wasser), dazu die <see cref="Bodenkarte"/> (Laub, Tiefe des
/// Wassers) auf Einheit 5, im Hintergrund gerechnet. Innen gilt immer Sommer ohne Wasser (Innenraeume Tageslicht wie bisher).
/// </summary>
public sealed partial class StadtFlaeche
{
    private const int EinheitBoden = 5;

    /// <summary>Hoechstens so viele Laternen spiegeln sich in der nassen Strasse (wie im Entwurf; Stadt 1 hat 22).</summary>
    internal const int LampenHoechstens = 22;

    /// <summary>Gegenprobe der Bilder: Jahreszeiten und Wasser wie bis A 1.50.0 (Shader zeichnet die Farben ohne Ueberlagerung).</summary>
    public static bool JahreszeitenAusFuerFotos { get; set; }

    private static readonly Stopwatch WellenUhr = Stopwatch.StartNew();

    /// <summary>Feste Zeit der Wellen fuer Bilder (null = laufende Uhr).</summary>
    public static float? WellenZeitFuerFotos { get; set; }

    private int _bodenTex;
    private Bodenkarte? _bodenGeladen;
    // nur schwach gehalten: die Flaeche darf eine verlassene Stadt nicht festhalten (Start-Test Speicher V5 „alte Stadt frei“)
    private WeakReference<StadtSzene>? _bodenFuer;
    private Task<Bodenkarte?>? _bodenRechnen;
    private readonly Vector4[] _lampen = new Vector4[LampenHoechstens];
    private WeakReference<StadtSzene>? _lampenFuer;

    /// <summary>Zeile fuer Problembericht und Messung: Bodenkarte (Zellen, Laub, Wasser, Rechenzeit).</summary>
    public static string BodenkarteZeile { get; private set; } = "";

    /// <summary>True, sobald die Bodenkarte der aktuellen Szene hochgeladen ist (fuer Bilder und Messung).</summary>
    public bool BodenkarteDa => _bodenGeladen is not null && Ist(_bodenFuer, _spiel?.Szene);

    /// <summary>
    /// True, solange die Bodenkarte der aktuellen Szene noch aussteht (Rechnung laeuft oder ist noch nicht angestossen; nur fuer
    /// den Start-Test). Speicher V5 wartet darauf: die Rechnung haelt zeitweise Zwischenfelder in der Groesse der Karte (Stadt 1
    /// rund 100 MB, Testkarte mehr), die sonst zufaellig in „vorher“ oder „zurueck“ mitgemessen werden. Ohne OpenGL (Mac im
    /// Start-Test: „ohne 3D, Ortsliste sichtbar“) wird keine Bodenkarte angestossen, dann steht auch keine aus (Lauf 1447: V5
    /// wartete dort 600 Mal auf ein Bild, Intel-Mac 968 s statt 61 s, beide Mac-Jobs liefen in den Wachhund).
    /// </summary>
    public bool BodenkarteAussteht => _bodenRechnen is { IsCompleted: false } || (GlBereit && Bodenkarte.Noetig(true, ShaderOhneTex) && _spiel?.Szene is { } sz && !Ist(_bodenFuer, sz));

    private unsafe void JahreszeitBinden(GlInterface gl, bool draussen, StadtSzene? szene)
    {
        var aktiv = (delegate* unmanaged[Stdcall]<int, void>)GlFunktion(gl, "glActiveTexture");
        if (_bodenTex == 0)
        {
            _bodenTex = gl.GenTexture();
            aktiv(TexEinheit0 + EinheitBoden);
            gl.BindTexture(GlTexture2D, _bodenTex);
            var leer = new byte[] { 0, 0 };
            ((delegate* unmanaged[Stdcall]<int, int, void>)GlFunktion(gl, "glPixelStorei"))(0x0CF5, 1);
            fixed (byte* w = leer)
            {
                gl.TexImage2D(GlTexture2D, 0, GlRg8, 1, 1, 0, GlRg, TexUnsignedByte, (IntPtr)w);
            }
            LichtFilter(gl);
            _bodenGeladen = null;
            foreach (var p in (ReadOnlySpan<int>)[_instanzProgramm, _autoProgramm, _programm])
            {
                if (p != 0)
                {
                    gl.UseProgram(p);
                    gl.Uniform1i(gl.GetUniformLocationString(p, "uBodenKarte"), EinheitBoden);
                }
            }
            gl.UseProgram(_programm);
        }
        // Bodenkarte: je Szene einmal im Hintergrund rechnen, danach hochladen
        // Sammelliste 515 A: nur mit Texturteilen im Shader (Bodenkarte.Noetig)
        if (Bodenkarte.Noetig(draussen, ShaderOhneTex) && szene is not null && !Ist(_bodenFuer, szene))
        {
            // die Karte der verlassenen Szene zeichnet niemand mehr (uKarteAn 0): gleich freigeben, nicht erst mit der neuen
            if (_bodenGeladen is not null)
            {
                _bodenGeladen = null;
                aktiv(TexEinheit0 + EinheitBoden);
                gl.BindTexture(GlTexture2D, _bodenTex);
                var leer1 = new byte[] { 0, 0 };
                ((delegate* unmanaged[Stdcall]<int, int, void>)GlFunktion(gl, "glPixelStorei"))(0x0CF5, 1);
                fixed (byte* w1 = leer1)
                {
                    gl.TexImage2D(GlTexture2D, 0, GlRg8, 1, 1, 0, GlRg, TexUnsignedByte, (IntPtr)w1);
                }
            }
            if (_bodenRechnen is null)
            {
                var uhr = Stopwatch.StartNew();
                var halter = new StrongBox<StadtSzene?>(szene);
                _bodenRechnen = Task.Run(() =>
                {
                    var s = halter.Value!;
                    halter.Value = null;
                    var k = s.BodenkarteRechnen();
                    if (k is not null)
                    {
                        var (l, w) = k.Zaehlen();
                        BodenkarteZeile = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                            $"Bodenkarte: {k.Breite}x{k.Hoehe}, Laub {l}, Wasser {w}, gerechnet in {uhr.Elapsed.TotalMilliseconds:F0} ms");
                    }
                    return k;
                });
                _bodenRechnenFuer = new WeakReference<StadtSzene>(szene);
            }
            else if (_bodenRechnen.IsCompleted)
            {
                var fertig = _bodenRechnen.IsCompletedSuccessfully ? _bodenRechnen.Result : null;
                var fuer = _bodenRechnenFuer;
                _bodenRechnen = null;
                if (Ist(fuer, szene))
                {
                    _bodenFuer = new WeakReference<StadtSzene>(szene);
                    _bodenGeladen = fertig;
                    if (fertig is not null)
                    {
                        aktiv(TexEinheit0 + EinheitBoden);
                        gl.BindTexture(GlTexture2D, _bodenTex);
                        ((delegate* unmanaged[Stdcall]<int, int, void>)GlFunktion(gl, "glPixelStorei"))(0x0CF5, 1);
                        fixed (byte* q = fertig.Rg)
                        {
                            gl.TexImage2D(GlTexture2D, 0, GlRg8, fertig.Breite, fertig.Hoehe, 0, GlRg, TexUnsignedByte, (IntPtr)q);
                        }
                        LichtFilter(gl);
                    }
                }
            }
        }
        aktiv(TexEinheit0 + EinheitBoden);
        gl.BindTexture(GlTexture2D, _bodenTex);
        aktiv(TexEinheit0);
        var jz = !draussen || szene is null || JahreszeitenAusFuerFotos ? 1f : szene.Jahreszeit switch
        {
            Jahreszeit.Fruehling => 0f,
            Jahreszeit.Herbst => 2f,
            Jahreszeit.Winter => 3f,
            _ => 1f,
        };
        var karte = draussen && szene is not null && Ist(_bodenFuer, szene) && !JahreszeitenAusFuerFotos ? _bodenGeladen : null;
        if (draussen && szene is not null && !Ist(_lampenFuer, szene))
        {
            Array.Fill(_lampen, new Vector4(0f, -100f, 0f, 0f));
            var ls = szene.Laternen;
            for (var i = 0; i < Math.Min(ls.Count, LampenHoechstens); i++)
            {
                _lampen[i] = new Vector4(ls[i].Ort.X + (ls[i].Richtung.X * 0.15f), 0.75f, ls[i].Ort.Y + (ls[i].Richtung.Y * 0.15f), 1f);
            }
            _lampenFuer = new WeakReference<StadtSzene>(szene);
        }
        var zeit = _gw == Grafikstufen.Niedrig ? 0f : WellenZeitFuerFotos ?? (float)(WellenUhr.Elapsed.TotalSeconds % 3600.0);
        var u4f = (delegate* unmanaged[Stdcall]<int, float, float, float, float, void>)GlFunktion(gl, "glUniform4f");
        var u4v = (delegate* unmanaged[Stdcall]<int, int, float*, void>)GlFunktion(gl, "glUniform4fv");
        foreach (var p in (ReadOnlySpan<int>)[_instanzProgramm, _autoProgramm, _programm])
        {
            if (p == 0)
            {
                continue;
            }
            gl.UseProgram(p);
            gl.Uniform1f(gl.GetUniformLocationString(p, "uJz"), jz);
            gl.Uniform1f(gl.GetUniformLocationString(p, "uWasserAn"), draussen && !JahreszeitenAusFuerFotos ? 1f : 0f);
            gl.Uniform1f(gl.GetUniformLocationString(p, "uZeit"), zeit);
            gl.Uniform1f(gl.GetUniformLocationString(p, "uKarteAn"), karte is null ? 0f : 1f);
            if (karte is not null)
            {
                u4f(gl.GetUniformLocationString(p, "uKarteRahmen"), karte.X, karte.Z, karte.Breite * karte.Groesse, karte.Hoehe * karte.Groesse);
            }
            fixed (Vector4* l = _lampen)
            {
                u4v(gl.GetUniformLocationString(p, "uLampen"), LampenHoechstens, (float*)l);
            }
        }
        gl.UseProgram(_programm);
    }

    private WeakReference<StadtSzene>? _bodenRechnenFuer;

    private static bool Ist(WeakReference<StadtSzene>? merker, StadtSzene? szene) =>
        merker is not null && szene is not null && merker.TryGetTarget(out var s) && ReferenceEquals(s, szene);

    /// <summary>Beim Verlust des GL-Kontexts: Textur der Bodenkarte vergessen (beim naechsten Bild neu hochladen).</summary>
    private void BodenkarteVergessen()
    {
        _bodenTex = 0;
        _bodenGeladen = null;
        _bodenFuer = null;
    }
}
