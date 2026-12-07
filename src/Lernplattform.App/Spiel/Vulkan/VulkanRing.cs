using System.Runtime.InteropServices;
using Avalonia.OpenGL;
using static Lernplattform.Spiel.VulkanRoh;

namespace Lernplattform.Spiel.Vulkan;

/// <summary>
/// Welle Grafik G4b (A 1.52.0, Weisung P12-684, Nico 1a „Weg A“): die Bilder des Rings kommen aus Vulkan. Die Oberflaeche bleibt
/// OpenGL; je Platz des Rings gibt es ein Vulkan-Bild, das die Oberflaeche als OpenGL-Textur zeigt:
/// <list type="bullet">
/// <item>Linux: geteilter Speicher (Datei-Griff, GL_EXT_memory_object_fd), ohne Kopie.</item>
/// <item>Android: AHardwareBuffer (in Vulkan eingebunden, in OpenGL ES als EGL-Bild), ohne Kopie.</item>
/// <item>Sonst (und wenn das Teilen fehlt): Kopie ueber einen sichtbaren Puffer in die Textur der Oberflaeche.</item>
/// </list>
/// Das erste Bild wird geprueft (Vulkan liest sein Bild, OpenGL liest die Textur; ungleich = Fehler, Rueckfall auf OpenGL).
/// Jeder Fehler wirft <see cref="VulkanFehler"/>; die Flaeche zeichnet dann fuer die Sitzung mit OpenGL.
/// </summary>
internal sealed unsafe class VulkanRing : IDisposable
{
    private const int GlTexture2D = 0x0DE1, GlTextureBinding2D = 0x8069, GlFramebuffer = 0x8D40, GlFramebufferBinding = 0x8CA6,
        GlColorAttachment0 = 0x8CE0, GlRgba = 0x1908, GlRgba8 = 0x8058, GlUnsignedByte = 0x1401, GlUnpackAlignment = 0x0CF5,
        GlPackAlignment = 0x0D05;

    public enum Art
    {
        Kopie,
        Fd,
        AndroidPuffer,
    }

    private sealed class Platz
    {
        public int Tex;
        public GlAufVulkan.Anhang? A;
        public int Fb;
        public int B;
        public int H;
        public ulong Speicher;
        public uint GlSpeicher;
        public nint Ahb;
        public nint EglBild;
        public long Erzeugung;
        public ulong KopiePuffer;
        public Speicherstueck? KopieSpeicher;
    }

    private readonly GlInterface _ogl;
    private readonly Platz[] _plaetze;
    private bool _geprueft;

    public GlAufVulkan Schicht { get; }

    public VulkanGeraet G => Schicht.G;

    public Art Weg { get; }

    /// <summary>Fuer Bericht und Zeile „Zeichenweg“: Geraet und Weg zur Oberflaeche.</summary>
    public string Text => G.Name + ", Vulkan " + G.ApiVersion + ", " + Weg switch
    {
        Art.Fd => "geteilter Speicher",
        Art.AndroidPuffer => "AHardwareBuffer",
        _ => "Kopie",
    };

    private VulkanRing(GlInterface ogl, GlAufVulkan schicht, Art weg, int plaetze)
    {
        _ogl = ogl;
        Schicht = schicht;
        Weg = weg;
        _plaetze = new Platz[plaetze];
        for (var i = 0; i < plaetze; i++)
        {
            _plaetze[i] = new Platz();
        }
    }

    /// <summary>
    /// Nur Start-Test (Gegenproben): naechster Fehler, einmal. „anlegen“ = Erweiterung fehlt beim Anlegen, „verloren“ = Geraet
    /// verloren beim Abgeben eines Bilds, „probe“ = Probe des ersten Bilds ungleich.
    /// </summary>
    internal static string? FehlerFuerTests;

    private static bool Fehler(string art) => Interlocked.CompareExchange(ref FehlerFuerTests, null, art) == art;

    /// <summary>
    /// Weisung B-06 / P12-702 Punkt 1 (nur Messung, kein Verhalten): Zeit je Bild fuer das Abgeben (Aufzeichnung schliessen,
    /// vkQueueSubmit), die Zeit vom Abgeben bis zum Abschluss (in ihr zeichnet die Grafikkarte, waehrend der Prozessor schon
    /// weiterarbeitet) und das Warten des Prozessors auf die Grafikkarte (vkWaitForFences) im Ring.
    /// </summary>
    internal static readonly SchrittZeiten Schritte = new();

    /// <summary>Letzte Zeiten je Bild (Ringpuffer), nur fuer Start-Test und Bericht.</summary>
    internal sealed class SchrittZeiten
    {
        private const int Zahl = 512;
        private readonly double[] _abgeben = new double[Zahl];
        private readonly double[] _warten = new double[Zahl];
        private readonly double[] _frei = new double[Zahl];
        private int _n;

        /// <summary>Bilder, die der Strang schickte, sobald die Grafikkarte fertig war (nicht erst mit dem naechsten Bild).</summary>
        public int SofortGeschickt;

        /// <summary>Stempel: Beginn Abgeben, Ende Abgeben, Beginn Abschluss, Ende Warten.</summary>
        public void Merken(long t0, long t1, long t2, long t3)
        {
            lock (this)
            {
                var i = _n++ % Zahl;
                _abgeben[i] = System.Diagnostics.Stopwatch.GetElapsedTime(t0, t1).TotalMilliseconds;
                _frei[i] = System.Diagnostics.Stopwatch.GetElapsedTime(t1, t2).TotalMilliseconds;
                _warten[i] = System.Diagnostics.Stopwatch.GetElapsedTime(t2, t3).TotalMilliseconds;
            }
        }

        public int Anzahl { get { lock (this) { return _n; } } }

        /// <summary>Mitte (Median) von Abgeben, Zeit bis zum Abschluss und Warten der Bilder ab Nummer <paramref name="ab"/>.</summary>
        public (double Abgeben, double BisAbschluss, double Warten, int Bilder) Mitte(int ab)
        {
            lock (this)
            {
                var von = Math.Max(ab, _n - Zahl);
                var a = new List<double>();
                var f = new List<double>();
                var w = new List<double>();
                for (var k = von; k < _n; k++)
                {
                    a.Add(_abgeben[k % Zahl]);
                    f.Add(_frei[k % Zahl]);
                    w.Add(_warten[k % Zahl]);
                }
                return (MitteVon(a), MitteVon(f), MitteVon(w), a.Count);
            }
        }

        private static double MitteVon(List<double> l)
        {
            if (l.Count == 0)
            {
                return double.NaN;
            }
            l.Sort();
            return l[l.Count / 2];
        }
    }

    /// <summary>Test-Schalter: Weg vorgeben (Gegenprobe Kopie-Weg auf Linux).</summary>
    internal static Art? WegFuerTests { get; set; }

    /// <summary>Vulkan-Ring anlegen (im geteilten OpenGL-Kontext, der gerade gilt). Wirft <see cref="VulkanFehler"/>.</summary>
    public static VulkanRing Anlegen(GlInterface ogl, int plaetze)
    {
        var weg = WegFuerTests ?? (OperatingSystem.IsAndroid() ? Art.AndroidPuffer
            : OperatingSystem.IsLinux() && GlErweiterung(ogl, "GL_EXT_memory_object_fd") ? Art.Fd : Art.Kopie);
        VulkanGeraet? g = null;
        GlAufVulkan? s = null;
        if (Fehler("anlegen"))
        {
            throw new VulkanFehler("Test: Erweiterung fehlt (VK_KHR_external_memory vorgetaeuscht)");
        }
        try
        {
            try
            {
                g = new VulkanGeraet(weg switch
                {
                    Art.Fd => VulkanTeilen.Fd,
                    Art.AndroidPuffer => VulkanTeilen.AndroidPuffer,
                    _ => VulkanTeilen.Kopie,
                });
            }
            catch (VulkanFehler) when (weg != Art.Kopie && WegFuerTests is null)
            {
                // Teilen fehlt am Geraet: dann mit Kopie
                weg = Art.Kopie;
                g = new VulkanGeraet(VulkanTeilen.Kopie);
            }
            if (weg == Art.Fd && !GleichesGeraet(ogl, g))
            {
                // OpenGL zeichnet auf einem anderen Geraet als Vulkan: Speicher laesst sich nicht teilen
                g.Dispose();
                weg = Art.Kopie;
                g = new VulkanGeraet(VulkanTeilen.Kopie);
            }
            s = new GlAufVulkan(g);
            return new VulkanRing(ogl, s, weg, plaetze);
        }
        catch
        {
            s?.Dispose();
            g?.Dispose();
            throw;
        }
    }

    private static bool GlErweiterung(GlInterface gl, string name)
    {
        var gi = gl.GetProcAddress("glGetStringi");
        if (gi == 0)
        {
            return false;
        }
        gl.GetIntegerv(0x821D, out var zahl);
        for (var i = 0; i < zahl; i++)
        {
            var p = ((delegate* unmanaged[Stdcall]<int, int, byte*>)gi)(0x1F03, i);
            if (p != null && Marshal.PtrToStringAnsi((nint)p) == name)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Linux: haben OpenGL und Vulkan dasselbe Geraet und denselben Treiber (UUID)?</summary>
    private static bool GleichesGeraet(GlInterface gl, VulkanGeraet g)
    {
        var geraete = gl.GetProcAddress("glGetUnsignedBytei_vEXT");
        var treiber = gl.GetProcAddress("glGetUnsignedBytevEXT");
        if (geraete == 0 || treiber == 0)
        {
            return false;
        }
        var t = stackalloc byte[16];
        ((delegate* unmanaged[Stdcall]<int, byte*, void>)treiber)(0x9598, t);
        if (!new ReadOnlySpan<byte>(t, 16).SequenceEqual(g.TreiberUuid))
        {
            return false;
        }
        gl.GetIntegerv(0x9596, out var zahl);
        var u = stackalloc byte[16];
        for (var i = 0; i < Math.Max(1, zahl); i++)
        {
            ((delegate* unmanaged[Stdcall]<int, uint, byte*, void>)geraete)(0x9597, (uint)i, u);
            if (new ReadOnlySpan<byte>(u, 16).SequenceEqual(g.GeraetUuid))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>OpenGL-Textur eines Platzes (zeigt die Oberflaeche).</summary>
    public int Textur(int platz) => _plaetze[platz].Tex;

    /// <summary>Groesse eines Platzes.</summary>
    public (int B, int H) Groesse(int platz) => (_plaetze[platz].B, _plaetze[platz].H);

    /// <summary>Erzeugung der Textur eines Platzes (neu bei jeder neuen Textur).</summary>
    public long Erzeugung(int platz) => _plaetze[platz].Erzeugung;

    private static long _naechsteErzeugung;

    /// <summary>Haben alle Plaetze schon diese Groesse?</summary>
    public bool AlleInGroesse(int b, int h)
    {
        foreach (var p in _plaetze)
        {
            if (p.Tex == 0 || p.B != b || p.H != h)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Platz in Groesse bringen (noch nie benutzte gleich mit); Rueckgabe Bildspeicher der Schicht.</summary>
    public int Vorbereiten(int platz, int b, int h, out int neu)
    {
        neu = 0;
        var p = _plaetze[platz];
        if (p.Tex == 0 || p.B != b || p.H != h)
        {
            PlatzAnlegen(p, b, h);
            neu = 1;
            foreach (var q in _plaetze)
            {
                if (q.Tex == 0)
                {
                    PlatzAnlegen(q, b, h);
                    neu++;
                }
            }
        }
        if (Schicht.Fehler is { } f)
        {
            throw new VulkanFehler(f);
        }
        // wie der OpenGL-Ring: der Bildspeicher des Platzes ist gebunden, wenn der 3D-Teil zu zeichnen beginnt
        Schicht.Gl.BindFramebuffer(0x8D40, p.Fb);
        return p.Fb;
    }

    /// <summary>Bild fertig: an die Oberflaeche geben und warten, bis Vulkan es gezeichnet hat (OpenGL-Kontext gilt).</summary>
    public void Abschicken(int platz) => Fertig(Abgeben(platz));

    /// <summary>
    /// Ein abgegebenes Bild, dessen Zeichnen die Grafikkarte noch ausfuehren kann: Platz des Rings, Nummer des Abschnitts
    /// (darauf wartet <see cref="Fertig"/>), Bildpunkte der Probe des ersten Bilds (sonst null) und Zeitstempel von Beginn und
    /// Ende des Abgebens (Messung).
    /// </summary>
    public sealed record Unterwegs(int Platz, ulong Nummer, byte[]? Probe, long Beginn, long Abgegeben);

    /// <summary>
    /// A 1.53.2 (Weisung B-06 / P12-702 Punkt 1): Bild an die Grafikkarte geben, ohne zu warten (OpenGL-Kontext gilt). Bis
    /// <see cref="Fertig"/> gerufen ist, darf die Oberflaeche den Platz nicht zeigen und der Ring ihn nicht neu beschreiben.
    /// </summary>
    public Unterwegs Abgeben(int platz)
    {
        var p = _plaetze[platz];
        byte[]? probe = null;
        if (!_geprueft)
        {
            probe = Schicht.Lesen(p.Fb, 0, 0, p.B, p.H);
        }
        var (lage, familie) = Weg switch
        {
            Art.Fd => (LayoutGeneral, QueueFamilyExternal),
            Art.AndroidPuffer => (LayoutGeneral, QueueFamilyForeign),
            _ => (LayoutGeneral, QueueFamilyIgnored),
        };
        if (Fehler("verloren"))
        {
            throw new VulkanFehler("Test: Geraet verloren (VK_ERROR_DEVICE_LOST vorgetaeuscht)");
        }
        var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        var nummer = Schicht.Abgeben(p.Fb, lage, familie, p.KopiePuffer, 0);
        return new Unterwegs(platz, nummer, probe, t0, System.Diagnostics.Stopwatch.GetTimestamp());
    }

    /// <summary>
    /// A 1.53.2 (Weisung B-06 / P12-702 Punkt 1): ist das abgegebene Bild schon gezeichnet? Wartet hoechstens
    /// <paramref name="hoechstensNs"/> (0 = nur fragen).
    /// </summary>
    public bool IstFertig(Unterwegs u, ulong hoechstensNs = 0) => G.IstFertig(u.Nummer, hoechstensNs);

    /// <summary>
    /// Abgegebenes Bild abschliessen (OpenGL-Kontext gilt): warten, bis Vulkan es gezeichnet hat (ist es schon fertig, kostet das
    /// nichts), im Kopie-Weg in die Textur laden, beim ersten Bild die Probe vergleichen.
    /// </summary>
    public void Fertig(Unterwegs u)
    {
        var p = _plaetze[u.Platz];
        var t1 = System.Diagnostics.Stopwatch.GetTimestamp();
        G.Warten(u.Nummer);
        Schritte.Merken(u.Beginn, u.Abgegeben, t1, System.Diagnostics.Stopwatch.GetTimestamp());
        if (Weg == Art.Kopie)
        {
            _ogl.GetIntegerv(GlTextureBinding2D, out var alt);
            _ogl.GetIntegerv(GlUnpackAlignment, out var ausrAlt);
            _ogl.BindTexture(GlTexture2D, p.Tex);
            PixelStore(GlUnpackAlignment, 4);
            var sub = (delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, void*, void>)_ogl.GetProcAddress("glTexSubImage2D");
            sub(GlTexture2D, 0, 0, 0, p.B, p.H, GlRgba, GlUnsignedByte, p.KopieSpeicher!.Zeiger);
            PixelStore(GlUnpackAlignment, ausrAlt);
            _ogl.BindTexture(GlTexture2D, alt);
        }
        if (u.Probe is { } probe)
        {
            var gl = GlLesen(p);
            if (Fehler("probe") && gl.Length > 0)
            {
                gl[0] ^= 0xFF;
            }
            if (!probe.AsSpan().SequenceEqual(gl))
            {
                throw new VulkanFehler("Probe des ersten Bilds: OpenGL sieht ein anderes Bild als Vulkan (" + Text + ")");
            }
            _geprueft = true;
        }
    }

    private void PixelStore(int was, int wert) =>
        ((delegate* unmanaged[Stdcall]<int, int, void>)_ogl.GetProcAddress("glPixelStorei"))(was, wert);

    /// <summary>Textur eines Platzes ueber OpenGL lesen (Probe des ersten Bilds).</summary>
    private byte[] GlLesen(Platz p)
    {
        _ogl.GetIntegerv(GlFramebufferBinding, out var fbAlt);
        _ogl.GetIntegerv(GlPackAlignment, out var ausrAlt);
        var fb = _ogl.GenFramebuffer();
        var daten = new byte[p.B * p.H * 4];
        try
        {
            _ogl.BindFramebuffer(GlFramebuffer, fb);
            _ogl.FramebufferTexture2D(GlFramebuffer, GlColorAttachment0, GlTexture2D, p.Tex, 0);
            PixelStore(GlPackAlignment, 4);
            fixed (byte* d = daten)
            {
                ((delegate* unmanaged[Stdcall]<int, int, int, int, int, int, void*, void>)GlPflicht("glReadPixels"))(0, 0, p.B, p.H, GlRgba, GlUnsignedByte, d);
            }
        }
        finally
        {
            PixelStore(GlPackAlignment, ausrAlt);
            _ogl.BindFramebuffer(GlFramebuffer, fbAlt);
            _ogl.DeleteFramebuffer(fb);
        }
        return daten;
    }

    private void PlatzAnlegen(Platz p, int b, int h)
    {
        PlatzWeg(p, true);
        p.B = b;
        p.H = h;
        switch (Weg)
        {
            case Art.Fd:
                FdAnlegen(p, b, h);
                break;
            case Art.AndroidPuffer:
                AndroidAnlegen(p, b, h);
                break;
            default:
                KopieAnlegen(p, b, h);
                break;
        }
        p.Fb = Schicht.Ringbildspeicher(p.A!);
        p.Erzeugung = Interlocked.Increment(ref _naechsteErzeugung);
        if (Schicht.Fehler is { } f)
        {
            throw new VulkanFehler(f);
        }
    }

    private static ImageCreateInfo Bildinfo(int b, int h, nint pNext) => new()
    {
        SType = StImageCreateInfo, PNext = pNext, ImageType = 1, Format = FmtRgba8, W = (uint)b, H = (uint)h, D = 1, MipLevels = 1,
        ArrayLayers = 1, Samples = 1, Tiling = 0, Usage = ImgColor | ImgTransferSrc | ImgTransferDst | ImgSampled, InitialLayout = LayoutUndefined,
    };

    private ulong BildAnlegen(ImageCreateInfo ici)
    {
        ulong bild;
        G.P(((delegate* unmanaged<nint, ImageCreateInfo*, nint, ulong*, int>)G.F("vkCreateImage"))(G.Geraet, &ici, 0, &bild), "vkCreateImage (Ring)");
        return bild;
    }

    private void Binden(ulong bild, ulong speicher) =>
        G.P(((delegate* unmanaged<nint, ulong, ulong, ulong, int>)G.F("vkBindImageMemory"))(G.Geraet, bild, speicher, 0), "vkBindImageMemory (Ring)");

    // ---- Kopie -----------------------------------------------------------------------------------------------------------

    private void KopieAnlegen(Platz p, int b, int h)
    {
        var (bild, speicher) = G.Bild(Bildinfo(b, h, 0));
        p.A = Schicht.Fremd(bild, FmtRgba8, b, h);
        var s = speicher;
        _kopieBildSpeicher[p] = s;
        (p.KopiePuffer, p.KopieSpeicher) = G.Puffer((ulong)b * (ulong)h * 4, BufTransferDst, true);
        p.Tex = GlTexturLeer(b, h);
    }

    private readonly Dictionary<Platz, Speicherstueck> _kopieBildSpeicher = [];

    private int GlTexturLeer(int b, int h)
    {
        _ogl.GetIntegerv(GlTextureBinding2D, out var alt);
        var t = _ogl.GenTexture();
        _ogl.BindTexture(GlTexture2D, t);
        _ogl.TexImage2D(GlTexture2D, 0, GlRgba8, b, h, 0, GlRgba, GlUnsignedByte, 0);
        Filter();
        _ogl.BindTexture(GlTexture2D, alt);
        return t;
    }

    private void Filter()
    {
        _ogl.TexParameteri(GlTexture2D, 0x2800, 0x2600);
        _ogl.TexParameteri(GlTexture2D, 0x2801, 0x2600);
    }

    // ---- Linux: geteilter Speicher (Datei-Griff) -------------------------------------------------------------------------

    private void FdAnlegen(Platz p, int b, int h)
    {
        var emi = new ExternalMemoryImageCreateInfo { SType = StExternalMemoryImageCreateInfo, HandleTypes = HandleOpaqueFd };
        var bild = BildAnlegen(Bildinfo(b, h, (nint)(&emi)));
        MemoryRequirements anf;
        ((delegate* unmanaged<nint, ulong, MemoryRequirements*, void>)G.F("vkGetImageMemoryRequirements"))(G.Geraet, bild, &anf);
        var ded = new MemoryDedicatedAllocateInfo { SType = StMemoryDedicatedAllocateInfo, Image = bild };
        var exp = new ExportMemoryAllocateInfo { SType = StExportMemoryAllocateInfo, PNext = (nint)(&ded), HandleTypes = HandleOpaqueFd };
        var art = G.Speicherart(anf.MemoryTypeBits, MemDeviceLocal);
        if (art < 0)
        {
            throw new VulkanFehler("kein Speicher fuer das Ring-Bild");
        }
        var speicher = G.EigenerSpeicher(anf.Size, art, (nint)(&exp));
        Binden(bild, speicher);
        var gfi = new MemoryGetFdInfo { SType = StMemoryGetFdInfo, Memory = speicher, HandleType = HandleOpaqueFd };
        int fd;
        G.P(((delegate* unmanaged<nint, MemoryGetFdInfo*, int*, int>)G.F("vkGetMemoryFdKHR"))(G.Geraet, &gfi, &fd), "vkGetMemoryFdKHR");
        p.A = Schicht.Fremd(bild, FmtRgba8, b, h);
        p.Speicher = speicher;

        // OpenGL: Speicher-Objekt aus dem Griff (OpenGL uebernimmt ihn), Textur darauf
        uint mem;
        ((delegate* unmanaged[Stdcall]<int, uint*, void>)GlPflicht("glCreateMemoryObjectsEXT"))(1, &mem);
        var eins = 1;
        ((delegate* unmanaged[Stdcall]<uint, int, int*, void>)GlPflicht("glMemoryObjectParameterivEXT"))(mem, 0x9581, &eins);
        ((delegate* unmanaged[Stdcall]<uint, ulong, int, int, void>)GlPflicht("glImportMemoryFdEXT"))(mem, anf.Size, 0x9586, fd);
        _ogl.GetIntegerv(GlTextureBinding2D, out var alt);
        var t = _ogl.GenTexture();
        _ogl.BindTexture(GlTexture2D, t);
        _ogl.TexParameteri(GlTexture2D, 0x9580, 0x9584);
        ((delegate* unmanaged[Stdcall]<int, int, int, int, int, uint, ulong, void>)GlPflicht("glTexStorageMem2DEXT"))(GlTexture2D, 1, GlRgba8, b, h, mem, 0);
        Filter();
        _ogl.BindTexture(GlTexture2D, alt);
        p.Tex = t;
        p.GlSpeicher = mem;
        if (_ogl.GetError() is var e and not 0)
        {
            throw new VulkanFehler("OpenGL nimmt den geteilten Speicher nicht an (Fehler " + e + ")");
        }
    }

    private nint GlPflicht(string name) => _ogl.GetProcAddress(name) is var p and not 0 ? p : throw new VulkanFehler("OpenGL-Funktion fehlt: " + name);

    // ---- Android: AHardwareBuffer ----------------------------------------------------------------------------------------

    [StructLayout(LayoutKind.Sequential)]
    private struct AHardwareBufferDesc
    {
        public uint Width; public uint Height; public uint Layers; public uint Format; public ulong Usage; public uint Stride; public uint Rfu0; public ulong Rfu1;
    }

    private static nint _android;
    private static nint _egl;

    private static nint Android(string name)
    {
        if (_android == 0)
        {
            _android = NativeLibrary.Load("libandroid.so");
        }
        return NativeLibrary.GetExport(_android, name);
    }

    private static nint Egl(string name)
    {
        if (_egl == 0)
        {
            _egl = NativeLibrary.Load("libEGL.so");
        }
        if (NativeLibrary.TryGetExport(_egl, name, out var p))
        {
            return p;
        }
        var b = System.Text.Encoding.ASCII.GetBytes(name + "\0");
        fixed (byte* n = b)
        {
            return ((delegate* unmanaged<byte*, nint>)NativeLibrary.GetExport(_egl, "eglGetProcAddress"))(n);
        }
    }

    private void AndroidAnlegen(Platz p, int b, int h)
    {
        // RGBA8, als Textur lesbar und als Zeichenziel nutzbar
        var desc = new AHardwareBufferDesc { Width = (uint)b, Height = (uint)h, Layers = 1, Format = 1, Usage = 0x100 | 0x200 };
        nint ahb;
        if (((delegate* unmanaged<AHardwareBufferDesc*, nint*, int>)Android("AHardwareBuffer_allocate"))(&desc, &ahb) != 0 || ahb == 0)
        {
            throw new VulkanFehler("AHardwareBuffer_allocate");
        }
        p.Ahb = ahb;
        var eig = new AndroidHardwareBufferProperties { SType = StAndroidHardwareBufferProperties };
        G.P(((delegate* unmanaged<nint, nint, AndroidHardwareBufferProperties*, int>)G.F("vkGetAndroidHardwareBufferPropertiesANDROID"))(G.Geraet, ahb, &eig),
            "vkGetAndroidHardwareBufferPropertiesANDROID");
        var emi = new ExternalMemoryImageCreateInfo { SType = StExternalMemoryImageCreateInfo, HandleTypes = HandleAndroidBuffer };
        var bild = BildAnlegen(Bildinfo(b, h, (nint)(&emi)));
        var ded = new MemoryDedicatedAllocateInfo { SType = StMemoryDedicatedAllocateInfo, Image = bild };
        var imp = new ImportAndroidHardwareBufferInfo { SType = StImportAndroidHardwareBufferInfo, PNext = (nint)(&ded), Buffer = ahb };
        var art = G.Speicherart(eig.MemoryTypeBits, 0);
        if (art < 0)
        {
            throw new VulkanFehler("kein Speicher fuer den AHardwareBuffer");
        }
        var speicher = G.EigenerSpeicher(eig.AllocationSize, art, (nint)(&imp));
        Binden(bild, speicher);
        p.A = Schicht.Fremd(bild, FmtRgba8, b, h);
        p.Speicher = speicher;

        // OpenGL ES: EGL-Bild aus dem Puffer, Textur darauf
        var anzeige = ((delegate* unmanaged<nint>)Egl("eglGetCurrentDisplay"))();
        var kunde = ((delegate* unmanaged<nint, nint>)Egl("eglGetNativeClientBufferANDROID"))(ahb);
        var attr = stackalloc int[3] { 0x30D2, 1, 0x3038 };
        var eglBild = ((delegate* unmanaged<nint, nint, int, nint, int*, nint>)Egl("eglCreateImageKHR"))(anzeige, 0, 0x3140, kunde, attr);
        if (eglBild == 0)
        {
            throw new VulkanFehler("eglCreateImageKHR (AHardwareBuffer)");
        }
        p.EglBild = eglBild;
        _ogl.GetIntegerv(GlTextureBinding2D, out var alt);
        var t = _ogl.GenTexture();
        _ogl.BindTexture(GlTexture2D, t);
        ((delegate* unmanaged[Stdcall]<int, nint, void>)GlPflicht("glEGLImageTargetTexture2DOES"))(GlTexture2D, eglBild);
        Filter();
        _ogl.BindTexture(GlTexture2D, alt);
        p.Tex = t;
        if (_ogl.GetError() is var e and not 0)
        {
            throw new VulkanFehler("OpenGL ES nimmt den AHardwareBuffer nicht an (Fehler " + e + ")");
        }
    }

    // ---- Abbau -----------------------------------------------------------------------------------------------------------

    /// <summary>Platz freigeben; OpenGL-Teile nur mit <paramref name="mitGl"/> (Kontext gilt).</summary>
    private void PlatzWeg(Platz p, bool mitGl)
    {
        if (p.Fb != 0)
        {
            Schicht.RingbildspeicherWeg(p.Fb);
            p.Fb = 0;
        }
        if (mitGl && p.Tex != 0)
        {
            _ogl.DeleteTexture(p.Tex);
            if (p.GlSpeicher != 0)
            {
                var m = p.GlSpeicher;
                ((delegate* unmanaged[Stdcall]<int, uint*, void>)_ogl.GetProcAddress("glDeleteMemoryObjectsEXT"))(1, &m);
            }
        }
        if (mitGl && p.EglBild != 0)
        {
            ((delegate* unmanaged<nint, nint, int>)Egl("eglDestroyImageKHR"))(((delegate* unmanaged<nint>)Egl("eglGetCurrentDisplay"))(), p.EglBild);
        }
        p.Tex = 0;
        p.GlSpeicher = 0;
        p.EglBild = 0;
        if (p.A is { } a)
        {
            var ahb = p.Ahb;
            _kopieBildSpeicher.Remove(p, out var stueck);
            Schicht.FremdWeg(a, p.Speicher, () =>
            {
                if (stueck is not null)
                {
                    G.Zurueck(stueck);
                }
                if (ahb != 0)
                {
                    ((delegate* unmanaged<nint, void>)Android("AHardwareBuffer_release"))(ahb);
                }
            });
        }
        if (p.KopieSpeicher is { } ks)
        {
            G.PufferWeg(p.KopiePuffer, ks);
        }
        p.A = null;
        p.Speicher = 0;
        p.Ahb = 0;
        p.KopiePuffer = 0;
        p.KopieSpeicher = null;
        p.B = p.H = 0;
    }

    /// <summary>Alles freigeben; <paramref name="mitGl"/> nur, wenn der OpenGL-Kontext noch gilt (und gerade gilt).</summary>
    public void Abbauen(bool mitGl)
    {
        try
        {
            foreach (var p in _plaetze)
            {
                PlatzWeg(p, mitGl);
            }
        }
        catch (Exception ex) when (ex is VulkanFehler or InvalidOperationException)
        {
            // nach einem schweren Fehler bleibt der Rest dem Treiber
        }
        Dispose();
    }

    public void Dispose()
    {
        Schicht.Dispose();
        G.Dispose();
    }
}
