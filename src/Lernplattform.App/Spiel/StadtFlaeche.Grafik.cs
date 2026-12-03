using System.Diagnostics;
using Avalonia.OpenGL;
using Avalonia.Threading;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle Grafik G1 (Weisung P12-182): die Grafikstufe beim Zeichnen. Werte der Stufe (<see cref="GrafikWerte"/>; ohne
/// Angabe Mittel = Stand vor G1, auch im Werkzeug), Bildaufloesung unter 100 % (die Stadt wird in einen eigenen
/// Bildspeicher gezeichnet und dann weich auf das ganze Bild gestreckt), Bildbremse (naechstes Bild erst nach
/// 1 / Bilder-hoechstens Sekunden) und die Messung der Belastung (<see cref="Belastung"/>, GPU-Zeit ueber die Zeitabfrage
/// der Grafik, ein bis zwei Bilder spaeter gelesen, wartet nie). Bei Mittel laeuft genau der Weg vor G1 (kein eigener
/// Bildspeicher, keine Bremse); die Zeitabfrage aendert kein Bild.
/// </summary>
public sealed partial class StadtFlaeche
{
    private const int GlFramebuffer = 0x8D40;
    private const int GlReadFramebuffer = 0x8CA8;
    private const int GlDrawFramebuffer = 0x8CA9;
    private const int GlRenderbuffer = 0x8D41;
    private const int GlRgba8 = 0x8058;
    private const int GlDepth24 = 0x81A6;
    private const int GlColorAttachment0 = 0x8CE0;
    private const int GlDepthAttachment = 0x8D00;
    private const int GlFramebufferComplete = 0x8CD5;
    private const int GlLinear = 0x2601;
    private const int GlTimeElapsed = 0x88BF;
    private const int GlQueryResult = 0x8866;
    private const int GlQueryResultAvailable = 0x8867;
    private const int GlGpuDisjoint = 0x8FBB;
    private const int GlExtensions = 0x1F03;
    private const int GlTimestamp = 0x8E28;

    private volatile Grafikwerte _grafikWunsch = Grafikstufen.Mittel;

    /// <summary>Werte des laufenden Bilds (zu Beginn jedes Bilds aus <see cref="GrafikWerte"/> uebernommen).</summary>
    private Grafikwerte _gw = Grafikstufen.Mittel;

    /// <summary>
    /// Welle Ruckeln 2 (Punkt 6, Nico 1a): Stufe fuer die Grenze der Aufloesung am Mac (<see cref="Grafikstufen.MacHoechstens"/>);
    /// null = keine Grenze (Werkzeug, Tests). Setzt die Spielseite mit der Grafikstufe.
    /// </summary>
    public Grafikstufe? MacStufe { get; set; }

    /// <summary>Nur Tests: so tun, als liefe das Programm am Mac (je Ablauf).</summary>
    public static bool MacFuerTests { get => MacTest.Value; set => MacTest.Value = value; }
    private static readonly AsyncLocal<bool> MacTest = new();

    /// <summary>Hoechste Aufloesung in Prozent fuer das naechste Bild (vorn gerechnet, 100 = keine Grenze).</summary>
    private volatile int _aufloesungHoechstens = 100;

    /// <summary>Hoechste Aufloesung in Prozent aus Stufe und Skalierung (vorn, Oberflaeche); Start-Test und Tests lesen sie.</summary>
    public int AufloesungHoechstens(double skalierung) =>
        MacStufe is { } stufe ? Grafikstufen.MacHoechstens(stufe, skalierung, OperatingSystem.IsMacOS() || MacFuerTests) : 100;

    /// <summary>Werte der Grafikstufe; ohne Angabe Mittel (Werkzeug, Tests). Wirkt ab dem naechsten Bild.</summary>
    public Grafikwerte GrafikWerte
    {
        get => _grafikWunsch;
        set
        {
            if (_grafikWunsch == value)
            {
                return;
            }
            _grafikWunsch = value;
            Anfordern();
        }
    }

    /// <summary>
    /// Welle G1 A 1.43.0 (Weisung P12-566, Nico 1a): Anpassung an Waerme und Last; aus, bis die Spielseite den Merker setzt
    /// (Werkzeug und Tests zeichnen immer genau die Stufe).
    /// </summary>
    public Lastanpassung Anpassung { get; } = new() { An = false };

    /// <summary>
    /// Start-Test: Anpassung gesperrt (der PC ohne Grafikkarte zeichnet langsam; die Messpunkte pruefen die Stufen selbst). Die
    /// Wirkung prueft ein eigener Schritt des Start-Tests mit gemeldeter Waerme.
    /// </summary>
    public static bool AnpassungGesperrt { get; set; }

    /// <summary>Anpassung der zuletzt im Spiel benutzten Stadt (fuer den Bericht), null = noch keine.</summary>
    public static Lastanpassung? AnpassungImSpiel { get; set; }

    private double _waermeGelesen = double.NegativeInfinity;

    /// <summary>Bild an die Anpassung melden und hoechstens einmal je Sekunde den Waermestatus lesen (am Anfang jedes Bilds).</summary>
    private void AnpassungMelden(double jetzt, double abstandMs, bool ruhte)
    {
        if (!Anpassung.An)
        {
            return;
        }
        if (jetzt - _waermeGelesen >= 1 && Systemwerte.Waerme is { } waerme)
        {
            _waermeGelesen = jetzt;
            Anpassung.Waerme(jetzt, waerme());
        }
        if (ruhte || abstandMs <= 0)
        {
            return;
        }
        // Welle Ruckeln 2 (Weisung P12-585): der Takt, mit dem das letzte Bild gezeichnet wurde (mit Bremse der Anpassung, sonst
        // zaehlte beim halben Takt jedes Bild als zu spaet)
        var bilder = _gw.BilderHoechstens;
        var hz = Systemwerte.Bildwiederholrate > 0 ? Systemwerte.Bildwiederholrate : 60;
        var sollMs = 1000.0 / (bilder > 0 ? Math.Min(bilder, hz) : hz);
        // Welle Ruckeln 2 (A 1.48.0, Weisung P12-582 Punkt 2): Vorladen, Hochladen seit dem letzten Bild und das Einsetzen des
        // Spielstands sind Laden, keine Last (das lange Bild kommt nach dem Bild, in dem geladen wurde)
        var hoch = GlNetz.HochgeladenZahl;
        var laden = _laedtVor || _ladenVorher || hoch != _hochBeiMeldung || Startphase;
        _ladenVorher = _laedtVor;
        _hochBeiMeldung = hoch;
        Anpassung.Bild(jetzt, abstandMs, sollMs, laden);
        while (_gpuFuerAnpassung.TryDequeue(out var gpu))
        {
            Anpassung.Gpu(jetzt, gpu, laden);
        }
    }

    /// <summary>Welle Ruckeln 2: GPU-Zeiten aus dem Zeichen-Strang fuer die Anpassung (die Oberflaeche holt sie ab).</summary>
    private readonly System.Collections.Concurrent.ConcurrentQueue<double> _gpuFuerAnpassung = new();

    private long _hochBeiMeldung = -1;
    private bool _ladenVorher;

    /// <summary>
    /// Welle Ruckeln 2 (Weisung P12-582 Punkt 2): die Spielseite setzt den Spielstand ein (vom Bau der Seite bis die Tafel steht);
    /// so lange zaehlt kein Bild als Last.
    /// </summary>
    public bool Startphase { get; set; }

    /// <summary>Messung der Belastung (Mittel der letzten Sekunden; <see cref="Belastung.Letzte"/> fuer die Optionen-Karte).</summary>
    public Belastung Belastung { get; } = new();

    /// <summary>Name der Grafik laut Treiber (fuer die automatische Wahl der Stufe), leer vor dem ersten Start.</summary>
    public string GlRenderer { get; private set; } = "";

    /// <summary>Der Treiber kann einen eigenen Bildspeicher und das Strecken (Aufloesung unter 100 %).</summary>
    public bool AufloesungDa { get; private set; }

    /// <summary>Der Treiber kann die Zeitabfrage der GPU (sonst GPU-Zeit „nicht verfuegbar“).</summary>
    public bool ZeitabfrageDa { get; private set; }

    /// <summary>Breite und Hoehe des letzten gezeichneten 3D-Bilds in Bildpunkten (Start-Test: Aufloesung).</summary>
    public (int Breite, int Hoehe) LetzteBildgroesse { get; private set; }

    private bool _autosHalbGeladen;

    // eigener Bildspeicher
    private IntPtr _glGenFb, _glBindFb, _glGenRb, _glBindRb, _glRbStorage, _glFbRb, _glFbStatus, _glBlit, _glDelFb, _glDelRb, _glInvalidate;
    private int _bildFb, _bildFarbe, _bildTiefe, _bildB, _bildH;

    // Zeitabfrage
    private IntPtr _glGenQ, _glBeginQ, _glEndQ, _glQObjiv, _glQObjui64v, _glGetIntegerv;
    private bool _abfrageEs;
    private readonly int[] _abfragen = new int[3];
    private readonly bool[] _abfrageLaeuft = new bool[3];

    /// <summary>Patch A 1.20.3 (Weisung P12-454 Punkt 1): Zeit (Beginn) des Bilds jeder laufenden Abfrage, fuer den Bericht.</summary>
    private readonly double[] _abfrageZeit = new double[3];

    /// <summary>Patch A 1.20.3: Beginn des laufenden Bilds (Sekunden auf <c>_uhr</c>), Schluessel fuer Werte, die spaeter kommen.</summary>
    private double _bildZeit;
    private int _abfrageNaechste;
    private int _abfrageAktiv = -1;

    // Patch A 1.20.4 (Weisung P12-457 Punkt 2): Zeitstempel der Grafikkarte am Beginn des 3D-Bilds (Warteschlange der GPU)
    private IntPtr _glQCounter, _glGetI64;
    private bool _stempelDa;
    private readonly int[] _stempel = new int[3];
    private readonly long[] _stempelAbgeschickt = new long[3];

    /// <summary>Patch A 1.20.4: der Treiber liefert Zeitstempel der Grafikkarte (Warteschlange vor dem 3D-Bild messbar).</summary>
    public bool StempelDa => _stempelDa;

    private int _bremseWartet;

    /// <summary>Beginn des letzten gezeichneten Bilds (Sekunden auf <c>_uhr</c>) fuer die Bildbremse.</summary>
    private double _bremseBildBeginn = double.NegativeInfinity;

    private unsafe void GrafikEinrichten(GlInterface gl, bool es, GlVersion v)
    {
        GlRenderer = gl.Renderer ?? "";
        var ab3 = v.Major >= 3;
        _glGenFb = GlFunktion(gl, "glGenFramebuffers");
        _glBindFb = GlFunktion(gl, "glBindFramebuffer");
        _glGenRb = GlFunktion(gl, "glGenRenderbuffers");
        _glBindRb = GlFunktion(gl, "glBindRenderbuffer");
        _glRbStorage = GlFunktion(gl, "glRenderbufferStorage");
        _glFbRb = GlFunktion(gl, "glFramebufferRenderbuffer");
        _glFbStatus = GlFunktion(gl, "glCheckFramebufferStatus");
        _glBlit = GlFunktion(gl, "glBlitFramebuffer");
        _glDelFb = GlFunktion(gl, "glDeleteFramebuffers");
        _glDelRb = GlFunktion(gl, "glDeleteRenderbuffers");
        // Patch A 1.20.4 (Weisung P12-457 Punkt 3): Verwerfen von Inhalten, die nach dem Bild niemand mehr liest (OpenGL ES 3.0,
        // OpenGL 4.3); ohne die Funktion wie bisher
        _glInvalidate = ab3 && !VerwerfenAlt.Value ? GlFunktion(gl, "glInvalidateFramebuffer") : 0;
        AufloesungDa = ab3 && _glGenFb != 0 && _glBindFb != 0 && _glGenRb != 0 && _glBindRb != 0 && _glRbStorage != 0
            && _glFbRb != 0 && _glFbStatus != 0 && _glBlit != 0 && _glDelFb != 0 && _glDelRb != 0;
        _bildFb = _bildFarbe = _bildTiefe = _bildB = _bildH = 0;
        // Zeitabfrage: OpenGL ab 3.3 im Kern, OpenGL ES nur mit GL_EXT_disjoint_timer_query
        _abfrageEs = es;
        _glGetIntegerv = GlFunktion(gl, "glGetIntegerv");
        if (es)
        {
            var erweiterungen = "";
            var getString = GlFunktion(gl, "glGetString");
            if (getString != 0)
            {
                var p = ((delegate* unmanaged[Stdcall]<int, IntPtr>)getString)(GlExtensions);
                erweiterungen = p == 0 ? "" : System.Runtime.InteropServices.Marshal.PtrToStringAnsi(p) ?? "";
            }
            var da = erweiterungen.Contains("GL_EXT_disjoint_timer_query", StringComparison.Ordinal);
            _glGenQ = da ? GlFunktion(gl, "glGenQueriesEXT", "glGenQueries") : 0;
            _glBeginQ = da ? GlFunktion(gl, "glBeginQueryEXT", "glBeginQuery") : 0;
            _glEndQ = da ? GlFunktion(gl, "glEndQueryEXT", "glEndQuery") : 0;
            _glQObjiv = da ? GlFunktion(gl, "glGetQueryObjectuivEXT", "glGetQueryObjectuiv") : 0;
            _glQObjui64v = da ? GlFunktion(gl, "glGetQueryObjectui64vEXT") : 0;
            _glQCounter = da ? GlFunktion(gl, "glQueryCounterEXT") : 0;
            _glGetI64 = da ? GlFunktion(gl, "glGetInteger64vEXT", "glGetInteger64v") : 0;
        }
        else
        {
            var da = v.Major > 3 || (v.Major == 3 && v.Minor >= 3);
            _glGenQ = da ? GlFunktion(gl, "glGenQueries") : 0;
            _glBeginQ = da ? GlFunktion(gl, "glBeginQuery") : 0;
            _glEndQ = da ? GlFunktion(gl, "glEndQuery") : 0;
            _glQObjiv = da ? GlFunktion(gl, "glGetQueryObjectiv") : 0;
            _glQObjui64v = da ? GlFunktion(gl, "glGetQueryObjectui64v") : 0;
            _glQCounter = da ? GlFunktion(gl, "glQueryCounter") : 0;
            _glGetI64 = da ? GlFunktion(gl, "glGetInteger64v") : 0;
        }
        ZeitabfrageDa = _glGenQ != 0 && _glBeginQ != 0 && _glEndQ != 0 && _glQObjiv != 0 && _glQObjui64v != 0;
        if (ZeitabfrageDa)
        {
            fixed (int* ids = _abfragen)
            {
                ((delegate* unmanaged[Stdcall]<int, int*, void>)_glGenQ)(_abfragen.Length, ids);
            }
            Array.Clear(_abfrageLaeuft);
            _abfrageAktiv = -1;
            _abfrageNaechste = 0;
        }
        _stempelDa = ZeitabfrageDa && _glQCounter != 0 && _glGetI64 != 0;
        if (_stempelDa)
        {
            fixed (int* ids = _stempel)
            {
                ((delegate* unmanaged[Stdcall]<int, int*, void>)_glGenQ)(_stempel.Length, ids);
            }
        }
    }

    /// <summary>Eigenen Bildspeicher und Abfragen freigeben (Zusammenhang endet oder geht verloren).</summary>
    private unsafe void GrafikFrei(GlInterface? gl)
    {
        if (gl is not null && _bildFb != 0)
        {
            BildspeicherFrei();
        }
        _bildFb = _bildFarbe = _bildTiefe = _bildB = _bildH = 0;
        ZeitabfrageDa = false;
        _stempelDa = false;
        AufloesungDa = false;
        _abfrageAktiv = -1;
        Array.Clear(_abfrageLaeuft);
    }

    private unsafe void BildspeicherFrei()
    {
        var fb = _bildFb;
        var rb = stackalloc int[2] { _bildFarbe, _bildTiefe };
        ((delegate* unmanaged[Stdcall]<int, int*, void>)_glDelFb)(1, &fb);
        ((delegate* unmanaged[Stdcall]<int, int*, void>)_glDelRb)(2, rb);
        _bildFb = _bildFarbe = _bildTiefe = 0;
    }

    /// <summary>
    /// Zu Beginn eines Bilds: Werte der Stufe uebernehmen; bei Aufloesung unter 100 % den eigenen Bildspeicher binden.
    /// Rueckgabe: Groesse, in die gezeichnet wird (bei 100 % genau die des Bilds).
    /// </summary>
    private unsafe (int Breite, int Hoehe) GrafikBildBeginnen(GlInterface gl, int breite, int hoehe)
    {
        // Welle Ruckeln 2 (Punkt 6): am Mac bei Niedrig und Mittel hoechstens die logischen Bildpunkte
        var prozent = Math.Min(_gw.Aufloesung, _aufloesungHoechstens);
        _bildFbAktiv = false;
        // Welle A 0.92.0 (Weisung P12-301 Punkt 5): in der Ich-Sicht liegt die nahe Ebene sehr nah; hat das Bild nur 16 Bit Tiefe
        // (Handy), zeichnet die Flaeche in den eigenen Bildspeicher mit 24 Bit (sonst flimmern ferne Flaechen)
        // Welle Grafik G2b: beides vorn in der Lage gerechnet (der Zeichen-Strang liest weder Spiel noch Kamera)
        var ichTiefe = _lage.IchTiefe;
        if ((prozent >= 100 && !ichTiefe) || !AufloesungDa || !_lage.MitSpiel)
        {
            LetzteBildgroesse = (breite, hoehe);
            return (breite, hoehe);
        }
        prozent = Math.Min(prozent, 100);
        var b = Math.Max(1, (breite * prozent) / 100);
        var h = Math.Max(1, (hoehe * prozent) / 100);
        if (_bildFb == 0 || _bildB != b || _bildH != h)
        {
            if (_bildFb != 0)
            {
                BildspeicherFrei();
            }
            int fb, farbe, tiefe;
            ((delegate* unmanaged[Stdcall]<int, int*, void>)_glGenFb)(1, &fb);
            ((delegate* unmanaged[Stdcall]<int, int*, void>)_glGenRb)(1, &farbe);
            ((delegate* unmanaged[Stdcall]<int, int*, void>)_glGenRb)(1, &tiefe);
            var bindRb = (delegate* unmanaged[Stdcall]<int, int, void>)_glBindRb;
            var speicher = (delegate* unmanaged[Stdcall]<int, int, int, int, void>)_glRbStorage;
            bindRb(GlRenderbuffer, farbe);
            speicher(GlRenderbuffer, GlRgba8, b, h);
            bindRb(GlRenderbuffer, tiefe);
            speicher(GlRenderbuffer, GlDepth24, b, h);
            bindRb(GlRenderbuffer, 0);
            ((delegate* unmanaged[Stdcall]<int, int, void>)_glBindFb)(GlFramebuffer, fb);
            var anhaengen = (delegate* unmanaged[Stdcall]<int, int, int, int, void>)_glFbRb;
            anhaengen(GlFramebuffer, GlColorAttachment0, GlRenderbuffer, farbe);
            anhaengen(GlFramebuffer, GlDepthAttachment, GlRenderbuffer, tiefe);
            var status = ((delegate* unmanaged[Stdcall]<int, int>)_glFbStatus)(GlFramebuffer);
            (_bildFb, _bildFarbe, _bildTiefe, _bildB, _bildH) = (fb, farbe, tiefe, b, h);
            if (status != GlFramebufferComplete)
            {
                // der Treiber kann diesen Bildspeicher nicht: ab jetzt volle Aufloesung
                ((delegate* unmanaged[Stdcall]<int, int, void>)_glBindFb)(GlFramebuffer, _zielFb);
                BildspeicherFrei();
                AufloesungDa = false;
                LetzteBildgroesse = (breite, hoehe);
                return (breite, hoehe);
            }
        }
        ((delegate* unmanaged[Stdcall]<int, int, void>)_glBindFb)(GlFramebuffer, _bildFb);
        _bildFbAktiv = true;
        LetzteBildgroesse = (b, h);
        return (b, h);
    }

    /// <summary>Welle A 0.92.0: in diesem Bild zeichnet die Flaeche in den eigenen Bildspeicher (Aufloesung oder Ich-Sicht).</summary>
    private bool _bildFbAktiv;

    /// <summary>Welle A 0.92.0: Bits des Tiefenpuffers des Bilds (0 = noch nicht gelesen oder unbekannt).</summary>
    public int TiefeBits { get; private set; }

    /// <summary>Welle A 0.92.0: nur fuer Tests und Fotos: den eigenen 24-Bit-Bildspeicher auch bei 24 Bit Tiefe nehmen.</summary>
    public static bool IchTiefeImmerFuerTests { get; set; }

    /// <summary>Welle A 0.92.0: Ich-Sicht (auch auf dem Weg hinein) und weniger als 24 Bit Tiefe im Bild.</summary>
    private bool IchTiefeNoetig => _spiel is not null && _kameras.TryGetValue(_spiel.FlaecheId, out var k) && k.IchAnteil > 0f
        && (IchTiefeImmerFuerTests || (TiefeBits is > 0 and < 24));

    /// <summary>Welle A 0.92.0: zeichnete das letzte Bild in den eigenen Bildspeicher mit 24 Bit (Start-Test)?</summary>
    public bool LetztesBildEigeneTiefe { get; private set; }

    /// <summary>Ziel-Bildspeicher von Avalonia fuer dieses Bild.</summary>
    private int _zielFb;

    /// <summary>
    /// Am Ende eines Bilds: den eigenen Bildspeicher weich auf das ganze Bild strecken. Patch A 1.20.4 (Weisung P12-457 Punkt 3):
    /// Inhalte, die danach niemand mehr liest, verwirft die Grafikkarte (Kachel-Grafik wie Mali: sonst schreibt sie Tiefe und Farbe
    /// jedes Bilds in den Speicher bzw. liest das alte Ziel vor dem Strecken ein). Das gezeigte Bild bleibt gleich: die Tiefe liest
    /// nach dem Bild niemand (das naechste Bild loescht sie), der eigene Bildspeicher ist nach dem Strecken fertig gelesen, und das
    /// Strecken ueberschreibt das ganze Ziel (gleiche Groesse wie die Flaeche).
    /// </summary>
    private unsafe void GrafikBildEnde(int breite, int hoehe)
    {
        LetztesBildEigeneTiefe = _bildFbAktiv;
        var verwerfen = (delegate* unmanaged[Stdcall]<int, int, int*, void>)_glInvalidate;
        if (!_bildFbAktiv || _bildFb == 0)
        {
            if (verwerfen is not null)
            {
                var tiefe = stackalloc int[1] { GlDepthAttachment };
                verwerfen(GlFramebuffer, 1, tiefe);
                VerworfenZahl++;
            }
            return;
        }
        var binden = (delegate* unmanaged[Stdcall]<int, int, void>)_glBindFb;
        binden(GlReadFramebuffer, _bildFb);
        binden(GlDrawFramebuffer, _zielFb);
        var beide = stackalloc int[2] { GlColorAttachment0, GlDepthAttachment };
        if (verwerfen is not null)
        {
            // das Ziel wird ganz ueberschrieben: altes Ziel nicht einlesen
            verwerfen(GlDrawFramebuffer, 2, beide);
        }
        ((delegate* unmanaged[Stdcall]<int, int, int, int, int, int, int, int, int, int, void>)_glBlit)(
            0, 0, _bildB, _bildH, 0, 0, breite, hoehe, 0x4000, GlLinear);
        if (verwerfen is not null)
        {
            // eigener Bildspeicher ist gelesen; die Tiefe des Ziels brauchte nur das Strecken nicht
            verwerfen(GlReadFramebuffer, 2, beide);
            var tiefe = stackalloc int[1] { GlDepthAttachment };
            verwerfen(GlDrawFramebuffer, 1, tiefe);
            VerworfenZahl++;
        }
        binden(GlFramebuffer, _zielFb);
    }

    /// <summary>Patch A 1.20.4: Bilder, in denen verworfen wurde (Start-Test, Tests).</summary>
    public long VerworfenZahl { get; private set; }

    private static readonly AsyncLocal<bool> VerwerfenAlt = new();

    /// <summary>Nur Gegenprobe und Fotos (Patch A 1.20.4): ohne Verwerfen wie bis A 1.20.3 (wirkt beim Einrichten der Grafik).</summary>
    public static bool VerwerfenAltFuerTests { get => VerwerfenAlt.Value; set => VerwerfenAlt.Value = value; }

    /// <summary>Zeitabfrage: fertige Ergebnisse lesen (wartet nie), dann eine neue beginnen, wenn eine frei ist.</summary>
    /// <summary>Welle A 1.41.0 (Weisung P12-551): Dauer des Lesens der GPU-Uhr in diesem Bild (-1 = nicht gelesen).</summary>
    private double _uhrMs = -1;

    /// <summary>Patch A 1.42.0: die Uhr der Grafikkarte wird in jedem so vielten Bild gelesen.</summary>
    public const int UhrJedesNteBild = 30;

    private long _uhrZaehler;

    private unsafe void ZeitabfrageBeginnen()
    {
        // Welle Grafik G2b: Zwischenbilder messen die Grafikkarte nicht (sie gehoeren zu keinem Bild der Bildzeiten)
        if (!ZeitabfrageDa || _imZwischenbild)
        {
            return;
        }
        var lesenIv = (delegate* unmanaged[Stdcall]<int, int, int*, void>)_glQObjiv;
        var lesen64 = (delegate* unmanaged[Stdcall]<int, int, ulong*, void>)_glQObjui64v;
        var gestoert = false;
        if (_abfrageEs && _glGetIntegerv != 0)
        {
            int d;
            ((delegate* unmanaged[Stdcall]<int, int*, void>)_glGetIntegerv)(GlGpuDisjoint, &d);
            gestoert = d != 0;
        }
        for (var i = 0; i < _abfragen.Length; i++)
        {
            if (!_abfrageLaeuft[i] || i == _abfrageAktiv)
            {
                continue;
            }
            int fertig;
            lesenIv(_abfragen[i], GlQueryResultAvailable, &fertig);
            if (fertig == 0)
            {
                continue;
            }
            ulong ns;
            lesen64(_abfragen[i], GlQueryResult, &ns);
            _abfrageLaeuft[i] = false;
            var warteMs = double.NaN;
            if (_stempelDa && _stempelAbgeschickt[i] > 0)
            {
                // Patch A 1.20.4: Zeitstempel am Beginn des 3D-Bilds minus Uhr der Grafikkarte beim Abschicken = Warteschlange
                int stempelFertig;
                lesenIv(_stempel[i], GlQueryResultAvailable, &stempelFertig);
                if (stempelFertig != 0)
                {
                    ulong beginn;
                    lesen64(_stempel[i], GlQueryResult, &beginn);
                    warteMs = BildZeiten.GpuWarte((long)beginn, _stempelAbgeschickt[i]);
                }
                _stempelAbgeschickt[i] = 0;
            }
            if (!gestoert)
            {
                Belastung.GpuZeit(ns / 1_000_000.0);
                if (Anpassung.An && _gpuFuerAnpassung.Count < 512)
                {
                    _gpuFuerAnpassung.Enqueue(ns / 1_000_000.0);
                }
                Zeiten.Nachtragen(_abfrageZeit[i], gpuMs: ns / 1_000_000.0, gpuWarteMs: warteMs);
            }
        }
        if (!_abfrageLaeuft[_abfrageNaechste])
        {
            // Patch A 1.42.0 (Weisung P12-557 Punkt 2): die Uhr der Grafikkarte zu lesen wartet auf den Treiber (S24 Adreno 750
            // 1,1 bis 1,5 ms, einmal 6,6 ms je Bild; PC 0,01 ms). Sie wird darum nur noch in jedem UhrJedesNteBild-ten Bild gelesen
            // (im Mittel unter 0,1 ms je Bild); die Warteschlange der GPU im Bericht stammt dann aus diesen Bildern
            var uhrLesen = _stempelDa && _uhrZaehler++ % UhrJedesNteBild == 0;
            if (uhrLesen)
            {
                // Patch A 1.20.4 (Weisung P12-457 Punkt 2): Uhr der Grafikkarte jetzt (die Befehle sind abgeschickt, aber noch nicht
                // gezeichnet) und ein Zeitstempel, den die Grafikkarte erst schreibt, wenn sie an diese Stelle kommt
                // Welle A 1.41.0 (Weisung P12-551): was das Lesen der Uhr selbst kostet (steht im langsamen Bild, nur Angabe)
                var uhrBeginn = Stopwatch.GetTimestamp();
                long jetzt;
                ((delegate* unmanaged[Stdcall]<int, long*, void>)_glGetI64)(GlTimestamp, &jetzt);
                _stempelAbgeschickt[_abfrageNaechste] = jetzt;
                ((delegate* unmanaged[Stdcall]<int, int, void>)_glQCounter)(_stempel[_abfrageNaechste], GlTimestamp);
                _uhrMs = Stopwatch.GetElapsedTime(uhrBeginn).TotalMilliseconds;
            }
            ((delegate* unmanaged[Stdcall]<int, int, void>)_glBeginQ)(GlTimeElapsed, _abfragen[_abfrageNaechste]);
            _abfrageZeit[_abfrageNaechste] = _bildZeit;
            _abfrageAktiv = _abfrageNaechste;
            _abfrageLaeuft[_abfrageNaechste] = true;
            _abfrageNaechste = (_abfrageNaechste + 1) % _abfragen.Length;
        }
    }

    private unsafe void ZeitabfrageEnde()
    {
        if (_abfrageAktiv < 0 || !ZeitabfrageDa)
        {
            return;
        }
        ((delegate* unmanaged[Stdcall]<int, void>)_glEndQ)(GlTimeElapsed);
        _abfrageAktiv = -1;
    }

    /// <summary>
    /// Naechstes Bild anfordern; mit Bildbremse (Bilder je Sekunde hoechstens) erst, wenn seit dem Beginn dieses Bilds
    /// volle 1 / Bilder Sekunden vergangen sind (nie frueher, auch nicht um wenige Millisekunden: sonst kamen bei 30
    /// rund 32 bis 33 Bilder in einer Sekunde, PR-Lauf 829). Ohne Bremse wie vor G1 sofort.
    /// </summary>
    private void NaechstesBildAnfordern(double bildBeginn)
    {
        _bremseBildBeginn = bildBeginn;
        GebremstAnfordern();
    }

    /// <summary>
    /// Jede Anforderung eines Bilds bei Bildbremse (auch aus <see cref="Anfordern"/>): vor Ablauf von 1 / Bilder Sekunden
    /// seit dem Beginn des letzten Bilds wird gewartet, eine wartende Anforderung genuegt. Ohne Bremse sofort.
    /// </summary>
    private static readonly AsyncLocal<bool> BildtaktAlt = new();

    /// <summary>Nur Gegenprobe (Patch A 1.20.1): Bildbremse und Zeitschritt wie bis A 1.20.0 (ohne den Takt des Bildschirms).</summary>
    public static bool BildtaktAltFuerTests { get => BildtaktAlt.Value; set => BildtaktAlt.Value = value; }

    private void GebremstAnfordern()
    {
        var bilder = _gw.BilderHoechstens;
        if (bilder <= 0)
        {
            RequestNextFrameRendering();
            return;
        }
        if (MitTakt)
        {
            // Patch A 1.20.2 (Weisung P12-451 Punkt 1/2): ganze Takte des Bildschirms zaehlen (Takt-Rueckruf), nicht Zeit
            _taktzaehler.Setzen(bilder, TaktHertz);
            if (_taktzaehler.Anfordern(Sekunden(Stopwatch.GetTimestamp())))
            {
                AnforderungMerken();
                RequestNextFrameRendering();
            }
            else if (_taktzaehler.Wartet)
            {
                NotfallWecken();
            }
            return;
        }
        // Patch A 1.20.1 (Weisung P12-449 Punkt 1): im Takt des Bildschirms (am PC unbekannt: wie bisher)
        var warten = BildtaktAlt.Value
            ? _bremseBildBeginn + (1.0 / bilder) - _uhr.Elapsed.TotalSeconds
            : Bildtakt.Warten(_uhr.Elapsed.TotalSeconds - _bremseBildBeginn, bilder, Systemwerte.Bildwiederholrate);
        if (warten <= 0)
        {
            RequestNextFrameRendering();
            return;
        }
        if (Interlocked.Exchange(ref _bremseWartet, 1) == 1)
        {
            return;
        }
        _ = Task.Delay(TimeSpan.FromSeconds(warten)).ContinueWith(_ => Dispatcher.UIThread.Post(() =>
        {
            Interlocked.Exchange(ref _bremseWartet, 0);
            GebremstAnfordern();
        }), TaskScheduler.Default);
    }

    private static readonly AsyncLocal<bool> TaktAlt = new();

    /// <summary>Nur Gegenprobe (Patch A 1.20.2): Bildbremse und Zeitschritt wie A 1.20.1 (Zeit statt Takte), auch mit Takt-Rueckruf.</summary>
    public static bool TaktAltFuerTests { get => TaktAlt.Value; set => TaktAlt.Value = value; }

    /// <summary>
    /// Patch A 1.20.2: Bildbremse und Zeitschritt zaehlen Takte (mit Takt-Rueckruf der Plattform, also am Handy). Welle Grafik G2b:
    /// am PC mit Bremse auch, wenn der gemessene Takt gleichmaessig ist (<see cref="PcTaktGilt"/>).
    /// </summary>
    private bool MitTakt => !TaktAlt.Value && !BildtaktAlt.Value && _taktAn && (SystemTakt || PcTaktGilt);

    private readonly Taktzaehler _taktzaehler = new();
    private bool _taktAn;
    private int _notfallWartet;

    /// <summary>Zeitstempel (Stopwatch) der letzten Anforderung eines Bilds (Bericht: Anforderung nach dem Takt).</summary>
    private long _anforderungTakt;

    private static double Sekunden(long stempel) => stempel / (double)Stopwatch.Frequency;

    private void AnforderungMerken() => _anforderungTakt = Stopwatch.GetTimestamp();

    /// <summary>Patch A 1.20.2: Takt-Rueckruf anmelden (beim Einrichten von OpenGL) bzw. abmelden.</summary>
    private void TaktAnmelden(bool an)
    {
        if (an == _taktAn)
        {
            return;
        }
        _taktAn = an;
        if (an)
        {
            Systemwerte.Takt += AmTakt;
            FingerZielAnmelden();
        }
        else
        {
            Systemwerte.Takt -= AmTakt;
            _pcTaktWeiter = false;
            FingerZielAbmelden();
        }
    }

    /// <summary>Takt-Rueckruf (Oberflaechen-Faden): ist das wartende Bild faellig, jetzt anfordern (es erscheint zum naechsten Takt).</summary>
    private void AmTakt(long stempel)
    {
        if (_taktzaehler.Takten(Sekunden(stempel)) && MitTakt)
        {
            AnforderungMerken();
            RequestNextFrameRendering();
        }
    }

    /// <summary>Sicherung: kommt kein Takt-Rueckruf mehr, wird das wartende Bild trotzdem angefordert.</summary>
    private void NotfallWecken()
    {
        if (Interlocked.Exchange(ref _notfallWartet, 1) == 1)
        {
            return;
        }
        var warten = TimeSpan.FromSeconds((Taktzaehler.NotfallNachTakten + 1) * _taktzaehler.Takt);
        _ = Task.Delay(warten).ContinueWith(_ => Dispatcher.UIThread.Post(() =>
        {
            Interlocked.Exchange(ref _notfallWartet, 0);
            if (_taktzaehler.Notfall(Sekunden(Stopwatch.GetTimestamp())))
            {
                AnforderungMerken();
                RequestNextFrameRendering();
            }
            else if (_taktzaehler.Wartet)
            {
                NotfallWecken();
            }
        }), TaskScheduler.Default);
    }

    /// <summary>
    /// Zu Beginn eines Bilds: Werte der Stufe uebernehmen; aendert sich „Autos halb“, laufender Uebergang sofort fertig und
    /// die Netze der Autos aus dem laufenden Verkehr neu (die Autos fahren weiter, nur die Zahl der gezeichneten aendert sich).
    /// </summary>
    private void GrafikWerteUebernehmen(GlInterface gl)
    {
        _gw = Anpassung.Anwenden(_grafikWunsch);
        if (_autosHalbGeladen == _gw.AutosHalb)
        {
            return;
        }
        _autosHalbGeladen = _gw.AutosHalb;
        if (_uebergang is { } u)
        {
            u.Abschliessen();
            UebergangAbschliessen(gl);
        }
        AutoNetzeNeu(gl);
    }

    /// <summary>Netze der Autos bzw. Gestalten aus dem laufenden Verkehr mit „Autos halb“ der Stufe neu hochladen.</summary>
    private void AutoNetzeNeu(GlInterface gl)
    {
        foreach (var alt in _autoNetze.Values.Concat(_neuNetze.Values))
        {
            alt.Freigeben(gl);
        }
        _autoNetze.Clear();
        _neuNetze.Clear();
        if (_verkehr is { } verkehr && _spiel?.Grafik is { } grafik)
        {
            _autoNetze[false] = GlNetz.LadenMitNummern(gl, AutoNetze(verkehr, _gestalten, grafik, false, _gw.AutosHalb));
            _autoNetze[true] = GlNetz.LadenMitNummern(gl, AutoNetze(verkehr, _gestalten, grafik, true, _gw.AutosHalb));
        }
    }
}
