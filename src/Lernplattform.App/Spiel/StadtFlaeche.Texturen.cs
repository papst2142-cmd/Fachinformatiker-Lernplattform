using System.Diagnostics;
using System.Globalization;
using Avalonia.OpenGL;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle G5a (A 1.50.0, Weisungen P12-590/P12-591): Texturen laden und in zwei Textur-Felder (Farbe, Tiefe = Normal-Map)
/// hochladen. Die gepackte Datei liegt neben dem Programm (<c>texturen/texturen_pc.fltx</c>, am Handy als Asset
/// <c>texturen_handy.fltx</c> und Rueckfall <c>texturen_klein.fltx</c>), gepackt beim Bau (<c>werkzeuge/texturen</c>).
/// Gelesen wird im Hintergrund vor dem ersten Bild; hochgeladen im GL-Faden, sobald die Datei da ist. Fehlt sie oder lehnt der
/// Treiber das Format ab, zeichnet das Spiel wie bisher (Farben ohne Textur) und der Problembericht nennt den Grund.
/// </summary>
public sealed partial class StadtFlaeche
{
    /// <summary>Gelesene Datei: Art (1 BC, 2 ASTC, 3 RGBA8), Kante, Schichten, Stufen, Daten je Stufe (Farbe, Tiefe).</summary>
    public sealed record TexturDatei(int Art, int Kante, int Schichten, int Stufen, byte[][] Farbe, byte[][]? Tiefe, string Name, double LadeMs);

    /// <summary>Oeffnet eine Texturdatei nach Namen (Plattform: Programmordner bzw. Android-Assets); null = nicht da.</summary>
    public static Func<string, Stream?> TexturenQuelle { get; set; } = name =>
    {
        var pfad = Path.Combine(AppContext.BaseDirectory, "texturen", name);
        return File.Exists(pfad) ? new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20) : null;
    };

    /// <summary>Dateien in der Reihenfolge, in der sie versucht werden (Handy: ASTC zuerst, dann Rueckfall).</summary>
    public static string[] TexturenDateien { get; set; } = ["texturen_pc.fltx"];

    /// <summary>Gegenprobe und Notschalter: keine Texturen (Farben wie bis A 1.49.0), nur Tests und Messung.</summary>
    public static bool TexturenAusFuerTests { get => TexturenAusLokal.Value; set => TexturenAusLokal.Value = value; }
    private static readonly AsyncLocal<bool> TexturenAusLokal = new();

    /// <summary>Zeile fuer den Problembericht (Datei, Format, Zeit oder Grund ohne Texturen).</summary>
    public static string TexturenZeile { get; private set; } = "Texturen: noch nicht geladen";

    private static Task<TexturDatei?>? _texturenLesen;
    private static readonly object TexturenSperre = new();
    private int _texFarbe, _texTiefe;

    /// <summary>F2: zuletzt gesetzte Stufe der anisotropen Filterung (<see cref="Grafikstufen.Anisotropie"/>).</summary>
    private int _texAniso;
    private bool _texturenDa;
    private int _texVersuchtDatei = -1;

    /// <summary>Startet das Lesen im Hintergrund (einmal je Programmlauf, beim Oeffnen des Spiels).</summary>
    public static void TexturenVorladen()
    {
        lock (TexturenSperre)
        {
            // ohne Grafikkarte (einmal erkannt) nicht bei jedem Oeffnen des Spiels die Datei neu lesen
            if (!_ohneKarteErkannt)
            {
                _texturenLesen ??= Task.Run(() => TexturenLesen(0));
            }
        }
    }

    /// <summary>Liest die <paramref name="ab"/>-te Datei aus <see cref="TexturenDateien"/> (oder die naechste vorhandene).</summary>
    internal static TexturDatei? TexturenLesen(int ab)
    {
        if (TexturenAusFuerTests || Environment.GetEnvironmentVariable("LERNPLATTFORM_TEXTUREN") == "aus")
        {
            TexturenZeile = "Texturen: aus (Schalter)";
            return null;
        }
        for (var i = ab; i < TexturenDateien.Length; i++)
        {
            var uhr = Stopwatch.StartNew();
            try
            {
                using var s = TexturenQuelle(TexturenDateien[i]);
                if (s is null)
                {
                    continue;
                }
                var datei = Lesen(s, TexturenDateien[i], uhr);
                if (datei is not null)
                {
                    return datei;
                }
            }
            catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                TexturenZeile = "Texturen: Fehler beim Lesen von " + TexturenDateien[i] + " (" + e.GetType().Name + ")";
            }
        }
        if (!TexturenZeile.Contains("Fehler", StringComparison.Ordinal))
        {
            TexturenZeile = "Texturen: keine Datei gefunden, Farben wie bisher";
        }
        return null;
    }

    private static TexturDatei? Lesen(Stream s, string name, Stopwatch uhr)
    {
        using var r = new BinaryReader(s);
        if (!r.ReadBytes(4).AsSpan().SequenceEqual("FLTX"u8) || r.ReadInt32() != 1)
        {
            throw new InvalidDataException("kein FLTX 1");
        }
        var (art, kante, schichten, stufen, mitTiefe) = (r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32() == 1);
        var liste = r.ReadBytes(32);
        if (schichten != Texturen.Gepackt.Count || !liste.AsSpan().SequenceEqual(Texturen.ListenPruefsumme()))
        {
            TexturenZeile = "Texturen: " + name + " passt nicht zur Liste im Programm, Farben wie bisher";
            return null;
        }
        var farbe = new byte[stufen][];
        var tiefe = mitTiefe ? new byte[stufen][] : null;
        for (var st = 0; st < stufen; st++)
        {
            farbe[st] = r.ReadBytes(r.ReadInt32());
            if (tiefe is not null)
            {
                tiefe[st] = r.ReadBytes(r.ReadInt32());
            }
        }
        return new TexturDatei(art, kante, schichten, stufen, farbe, tiefe, name, uhr.Elapsed.TotalMilliseconds);
    }

    private const int GlTexture2DArray = 0x8C1A, GlBc1 = 0x83F0, GlRgtc2 = 0x8DBD, GlAstc6 = 0x93B4, TexRgba8 = 0x8058, TexRgba = 0x1908,
        TexUnsignedByte = 0x1401, TexEinheit0 = 0x84C0, EinheitFarbe = 2, EinheitTiefe = 3;

    /// <summary>
    /// Je Bild im GL-Faden: ist die Datei gelesen, zuerst beide Felder anlegen (ohne Inhalt), dann je Bild eine Schicht (alle
    /// Stufen, Farbe und Tiefe) hochladen, damit kein Bild lange haengt (PC rund 8 MB je Bild statt 200 MB auf einmal). Erst
    /// wenn alle Schichten da sind, schaltet der Shader die Texturen ein. Lehnt der Treiber das Format ab (GL-Fehler), wird die
    /// naechste Datei versucht.
    /// </summary>
    private unsafe void TexturenBinden(GlInterface gl, bool draussen)
    {
        var aktiv = (delegate* unmanaged[Stdcall]<int, void>)GlFunktion(gl, "glActiveTexture");
        if (!_texOhneKarte && !_texturenDa && !Grafikstufen.TexturenErlaubt(GlRenderer, out var grund))
        {
            // A 1.50.0 (Nico, Option 0): ohne Grafikkarte zeichnet der Prozessor jedes Texturbild selbst (llvmpipe rund 45 %
            // langsamer); dann bleiben die Farben wie bis A 1.49.0, die gelesene Datei wird frei
            _texOhneKarte = true;
            TexturenZeile = grund;
            lock (TexturenSperre)
            {
                _ohneKarteErkannt = true;
                _texturenLesen = null;
            }
        }
        if (!_texOhneKarte && !_texturenDa && _texInArbeit is null && _texturenLesen is { IsCompletedSuccessfully: true } aufgabe && aufgabe.Result is { } datei
            && _texVersuchtDatei != Array.IndexOf(TexturenDateien, datei.Name))
        {
            _texVersuchtDatei = Array.IndexOf(TexturenDateien, datei.Name);
            var uhr = Stopwatch.StartNew();
            if (Anlegen(gl, datei))
            {
                _texInArbeit = datei;
                _texSchicht = 0;
                _texHochMs = _texHochMax = uhr.Elapsed.TotalMilliseconds;
            }
            else
            {
                Rueckfall();
            }
        }
        else if (_texInArbeit is { } d)
        {
            var uhr = Stopwatch.StartNew();
            var gut = SchichtHochladen(gl, d, _texSchicht);
            var ms = uhr.Elapsed.TotalMilliseconds;
            _texHochMs += ms;
            _texHochMax = Math.Max(_texHochMax, ms);
            _texSchicht++;
            if (!gut)
            {
                Verwerfen(gl);
                Rueckfall();
            }
            else if (_texSchicht == d.Schichten)
            {
                _texInArbeit = null;
                _texturenDa = true;
                // die Daten liegen jetzt in der Grafik; die Kopie im Speicher (PC rund 200 MB) wird frei, nach einem Verlust des
                // GL-Kontexts liest TexturenVorladen sie neu
                lock (TexturenSperre)
                {
                    _texturenLesen = null;
                }
                TexturenZeile = string.Create(CultureInfo.InvariantCulture,
                    $"Texturen: {d.Name} ({FormatName(d.Art)}, {d.Kante} px, {d.Schichten} Schichten, lesen {d.LadeMs:F0} ms, hochladen {_texHochMs:F0} ms in {d.Schichten + 1} Bildern, laengstes {_texHochMax:F0} ms)");
                TexturenHochladenLaengstesMs = _texHochMax;
            }
        }
        var an = _texturenDa ? 1f : 0f;
        foreach (var p in (ReadOnlySpan<int>)[_instanzProgramm, _autoProgramm, _programm])
        {
            if (p == 0)
            {
                continue;
            }
            gl.UseProgram(p);
            gl.Uniform1f(gl.GetUniformLocationString(p, "uTexAn"), an);
            gl.Uniform1f(gl.GetUniformLocationString(p, "uTiefeAn"), _texturenDa && _texTiefe != 0 ? 1f : 0f);
            gl.Uniform1f(gl.GetUniformLocationString(p, "uMeter"), draussen ? StadtSzene.Meter : Innenraum.Meter);
        }
        gl.UseProgram(_programm);
        if (_texturenDa)
        {
            // F2: wechselt die Stufe, die Filterung beider Felder nachziehen (der Fehler ohne Erweiterung wird verworfen)
            var aniso = Grafikstufen.Anisotropie(_grafikWunsch);
            var neuAniso = aniso != _texAniso;
            _texAniso = aniso;
            aktiv(TexEinheit0 + EinheitFarbe);
            gl.BindTexture(GlTexture2DArray, _texFarbe);
            if (neuAniso)
            {
                gl.TexParameteri(GlTexture2DArray, 0x84FE, aniso);
            }
            aktiv(TexEinheit0 + EinheitTiefe);
            gl.BindTexture(GlTexture2DArray, _texTiefe);
            if (neuAniso && _texTiefe != 0)
            {
                gl.TexParameteri(GlTexture2DArray, 0x84FE, aniso);
            }
            if (neuAniso)
            {
                gl.GetError();
            }
            aktiv(TexEinheit0);
        }
    }

    /// <summary>Laengster Hochlade-Schritt in einem Bild (ms) der zuletzt fertig hochgeladenen Texturen; null = noch keine.</summary>
    public static double? TexturenHochladenLaengstesMs { get; private set; }

    /// <summary>True, sobald diese Flaeche die Texturen ganz hochgeladen hat und zeichnet (fuer die Messung).</summary>
    public bool TexturenAn => _texturenDa;

    /// <summary>
    /// Welle G5a: solange die Texturen gelesen oder schichtweise hochgeladen werden, zeichnet die Flaeche weiter (auch wenn die
    /// Szene sonst ruht), damit das Hochladen nicht bis zur naechsten Bewegung stehen bleibt.
    /// </summary>
    private bool TexturenWarten => !_texOhneKarte && (_texInArbeit is not null || (!_texturenDa && _texturenLesen is { } t
        && (!t.IsCompleted || (t.IsCompletedSuccessfully && t.Result is { } d && _texVersuchtDatei != Array.IndexOf(TexturenDateien, d.Name)))));

    private TexturDatei? _texInArbeit;

    /// <summary>True, wenn diese Flaeche ohne Grafikkarte zeichnet und darum keine Texturen nimmt.</summary>
    private bool _texOhneKarte;
    private static bool _ohneKarteErkannt;

    private int _texSchicht;
    private double _texHochMs, _texHochMax;

    private void Rueckfall()
    {
        if (_texVersuchtDatei + 1 < TexturenDateien.Length)
        {
            // Rueckfall (Handy ohne ASTC): naechste Datei im Hintergrund lesen
            var naechste = _texVersuchtDatei + 1;
            lock (TexturenSperre)
            {
                _texturenLesen = Task.Run(() => TexturenLesen(naechste));
            }
        }
    }

    private static string FormatName(int art) => art switch { 1 => "BC1/BC5", 2 => "ASTC 6x6", _ => "ungepackt" };

    private static (int Farbe, int Tiefe) Formate(int art) => art switch { 1 => (GlBc1, GlRgtc2), 2 => (GlAstc6, GlAstc6), _ => (TexRgba8, TexRgba8) };

    /// <summary>Beide Felder mit allen Stufen ohne Inhalt anlegen (Speicher reservieren); false = Treiber lehnt ab.</summary>
    private unsafe bool Anlegen(GlInterface gl, TexturDatei d)
    {
        var aktiv = (delegate* unmanaged[Stdcall]<int, void>)GlFunktion(gl, "glActiveTexture");
        var gepackt = (delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, IntPtr, void>)GlFunktion(gl, "glCompressedTexImage3D");
        var roh = (delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, int, IntPtr, void>)GlFunktion(gl, "glTexImage3D");
        var gepacktTeil = GlFunktion(gl, "glCompressedTexSubImage3D");
        var rohTeil = GlFunktion(gl, "glTexSubImage3D");
        if ((d.Art != 3 && (gepackt == null || gepacktTeil == IntPtr.Zero)) || (d.Art == 3 && (roh == null || rohTeil == IntPtr.Zero)))
        {
            TexturenZeile = "Texturen: Treiber ohne Textur-Felder, Farben wie bisher";
            return false;
        }
        while (gl.GetError() != 0)
        {
        }
        int Feld(byte[][] stufen, int format, int einheit)
        {
            var tex = gl.GenTexture();
            aktiv(TexEinheit0 + einheit);
            gl.BindTexture(GlTexture2DArray, tex);
            for (var st = 0; st < d.Stufen; st++)
            {
                var k = Math.Max(1, d.Kante >> st);
                if (d.Art == 3)
                {
                    roh(GlTexture2DArray, st, TexRgba8, k, k, d.Schichten, 0, TexRgba, TexUnsignedByte, IntPtr.Zero);
                }
                else
                {
                    gepackt(GlTexture2DArray, st, format, k, k, d.Schichten, 0, stufen[st].Length, IntPtr.Zero);
                }
            }
            gl.TexParameteri(GlTexture2DArray, 0x2801, 0x2703); // GL_TEXTURE_MIN_FILTER = GL_LINEAR_MIPMAP_LINEAR
            gl.TexParameteri(GlTexture2DArray, 0x2800, 0x2601); // GL_TEXTURE_MAG_FILTER = GL_LINEAR
            gl.TexParameteri(GlTexture2DArray, 0x2802, 0x2901); // GL_TEXTURE_WRAP_S = GL_REPEAT
            gl.TexParameteri(GlTexture2DArray, 0x2803, 0x2901); // GL_TEXTURE_WRAP_T = GL_REPEAT
            gl.TexParameteri(GlTexture2DArray, 0x813D, d.Stufen - 1); // GL_TEXTURE_MAX_LEVEL
            _texAniso = Grafikstufen.Anisotropie(_grafikWunsch);
            gl.TexParameteri(GlTexture2DArray, 0x84FE, _texAniso); // GL_TEXTURE_MAX_ANISOTROPY (ohne Erweiterung ein Fehler, der unten gelesen wird)
            return tex;
        }
        var (formatFarbe, formatTiefe) = Formate(d.Art);
        _texFarbe = Feld(d.Farbe, formatFarbe, EinheitFarbe);
        var fehler = gl.GetError();
        // Anisotrope Filterung fehlt manchem Treiber: dieser Fehler (GL_INVALID_ENUM 0x500) ist kein Grund gegen die Textur
        if (fehler == 0x500)
        {
            fehler = 0;
        }
        _texTiefe = d.Tiefe is { } tiefe && fehler == 0 ? Feld(tiefe, formatTiefe, EinheitTiefe) : 0;
        var fehler2 = gl.GetError();
        aktiv(TexEinheit0);
        if (fehler != 0 || (fehler2 != 0 && fehler2 != 0x500))
        {
            TexturenZeile = string.Create(CultureInfo.InvariantCulture, $"Texturen: {d.Name} vom Treiber abgelehnt (GL-Fehler 0x{(fehler != 0 ? fehler : fehler2):X}), Farben wie bisher");
            Verwerfen(gl);
            return false;
        }
        foreach (var p in (ReadOnlySpan<int>)[_instanzProgramm, _autoProgramm, _programm])
        {
            if (p != 0)
            {
                gl.UseProgram(p);
                gl.Uniform1i(gl.GetUniformLocationString(p, "uTexFarbe"), EinheitFarbe);
                gl.Uniform1i(gl.GetUniformLocationString(p, "uTexTiefe"), EinheitTiefe);
            }
        }
        gl.UseProgram(_programm);
        return true;
    }

    /// <summary>Schicht <paramref name="schicht"/> (alle Stufen) in beide Felder hochladen; false = GL-Fehler.</summary>
    private unsafe bool SchichtHochladen(GlInterface gl, TexturDatei d, int schicht)
    {
        var aktiv = (delegate* unmanaged[Stdcall]<int, void>)GlFunktion(gl, "glActiveTexture");
        var gepacktTeil = (delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, int, int, IntPtr, void>)GlFunktion(gl, "glCompressedTexSubImage3D");
        var rohTeil = (delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, int, int, IntPtr, void>)GlFunktion(gl, "glTexSubImage3D");
        while (gl.GetError() != 0)
        {
        }
        void Feld(int tex, byte[][] stufen, int format, int einheit)
        {
            aktiv(TexEinheit0 + einheit);
            gl.BindTexture(GlTexture2DArray, tex);
            for (var st = 0; st < d.Stufen; st++)
            {
                var k = Math.Max(1, d.Kante >> st);
                // je Stufe liegen die Schichten hintereinander, alle gleich gross
                var je = stufen[st].Length / d.Schichten;
                fixed (byte* p = stufen[st])
                {
                    var q = (IntPtr)(p + ((long)je * schicht));
                    if (d.Art == 3)
                    {
                        rohTeil(GlTexture2DArray, st, 0, 0, schicht, k, k, 1, TexRgba, TexUnsignedByte, q);
                    }
                    else
                    {
                        gepacktTeil(GlTexture2DArray, st, 0, 0, schicht, k, k, 1, format, je, q);
                    }
                }
            }
        }
        var (formatFarbe, formatTiefe) = Formate(d.Art);
        Feld(_texFarbe, d.Farbe, formatFarbe, EinheitFarbe);
        if (_texTiefe != 0 && d.Tiefe is { } tiefe)
        {
            Feld(_texTiefe, tiefe, formatTiefe, EinheitTiefe);
        }
        aktiv(TexEinheit0);
        var fehler = gl.GetError();
        if (fehler != 0)
        {
            TexturenZeile = string.Create(CultureInfo.InvariantCulture, $"Texturen: {d.Name} Schicht {schicht} vom Treiber abgelehnt (GL-Fehler 0x{fehler:X}), Farben wie bisher");
            return false;
        }
        return true;
    }

    private void Verwerfen(GlInterface gl)
    {
        if (_texFarbe != 0)
        {
            gl.DeleteTexture(_texFarbe);
        }
        if (_texTiefe != 0)
        {
            gl.DeleteTexture(_texTiefe);
        }
        _texFarbe = _texTiefe = 0;
        _texInArbeit = null;
    }

    /// <summary>Beim Verlust des GL-Kontexts (Android im Hintergrund): Felder vergessen, beim naechsten Bild neu hochladen.</summary>
    private void TexturenVergessen()
    {
        _texFarbe = _texTiefe = 0;
        _texInArbeit = null;
        _texturenDa = false;
        _texVersuchtDatei = -1;
    }
}
