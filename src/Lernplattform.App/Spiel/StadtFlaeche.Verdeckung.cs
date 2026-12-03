using System.Diagnostics;
using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle Grafik G3a (A 1.46.0 / S 0.75.0, Weisung P12-578, Kurzplan P12-350): Verdeckung im Spiel und im Werkzeug. Vorn (Teil
/// „Darstellung rechnen“) entsteht je Bild draussen ein kleines Tiefenbild aus den inneren Kaesten der Haeuser
/// (<see cref="Tiefenbild"/>); das Zeichnen laesst ein Haus, eine Zelle am Ende eines Laufs des Paket-Netzes oder der Kacheln
/// und ein Stueck des Instancing weg, wenn es dort in jedem Bildpunkt sicher dahinter liegt. Das Bild bleibt gleich.
/// Die Zaehler des Bilds (<see cref="LetzteStadtDreiecke"/> usw.) zaehlen weiter OHNE Verdeckung (Nico P12-573 Antwort 2a,
/// Grenzen und Leistungsprobe unveraendert); was wegfiel, steht in <see cref="LetzteVerdecktDreiecke"/> und
/// <see cref="LetzteVerdecktAufrufe"/> (nur zur Info). Aus: Notschalter <see cref="Verdeckung.NotschalterName"/>,
/// Fernbild, drinnen, Zwischenbilder, Gegenprobe der Tests.
/// </summary>
public sealed partial class StadtFlaeche
{
    private readonly Tiefenbild _tiefe = new();

    /// <summary>Tiefenbild des Bilds, das gerade gezeichnet wird (nur im Zeichnen gesetzt, sonst null).</summary>
    private Tiefenbild? _zeichenTiefe;

    private long _verdecktDreiecke;
    private int _verdecktAufrufe;

    /// <summary>Durchsichtige Haeuser des letzten Bilds mit Verdeckung (Vergleich der Zaehlung im Start-Test).</summary>
    private readonly HashSet<StadtHaus> _tiefeDurchsichtig = [];

    /// <summary>Rechenzeiten der Verdeckung (ms) je Bild mit Verdeckung, Ring fuer die Messung (keine neuen Felder je Bild).</summary>
    private readonly double[] _verdeckungZeiten = new double[4096];
    private int _verdeckungZahl;

    /// <summary>Welle G3a: nur Messung im Start-Test: diese Flaeche zeichnet ohne Verdeckung (Vergleich mit und ohne).</summary>
    public bool VerdeckungAusFuerMessung { get; set; }

    /// <summary>Welle G3a: nur Messung: groesserer Verdecker als erlaubt (Gegenprobe: der Bildvergleich muss Unterschiede finden).</summary>
    public bool VerdeckungZuGrossFuerMessung { get; set; }

    /// <summary>Welle G3a: hatte das letzte Bild ein Tiefenbild (Verdeckung gerechnet und etwas deckt)?</summary>
    public bool LetzteVerdeckungAn { get; private set; }

    /// <summary>Welle G3a: Dreiecke, die das letzte Bild durch Verdeckung weniger zeichnete (in den Zaehlern enthalten).</summary>
    public long LetzteVerdecktDreiecke { get; private set; }

    /// <summary>Welle G3a: Aufrufe, die das letzte Bild durch Verdeckung weniger machte (in den Zaehlern enthalten).</summary>
    public int LetzteVerdecktAufrufe { get; private set; }

    /// <summary>Welle G3a: Verdecker im letzten Bild.</summary>
    public int LetzteVerdecker { get; private set; }

    /// <summary>Welle G3a, nur Messung: warum das letzte gerechnete Bild kein Tiefenbild hat (leer = es hat eins).</summary>
    public string LetzteVerdeckungGrund { get; private set; } = "";

    /// <summary>Welle G3a: Rechenzeit der Verdeckung im letzten Bild (ms, vorn auf der Oberflaeche).</summary>
    public double LetzteVerdeckungMs { get; private set; }

    /// <summary>Welle G3a: Auge des letzten Bilds (Vergleich der Zaehlung mit Verdeckung).</summary>
    public Vector3 LetztesAuge { get; private set; }

    /// <summary>Welle G3a: durchsichtige Haeuser des letzten Bilds (keine Verdecker).</summary>
    public IReadOnlySet<StadtHaus> LetzteDurchsichtig => _tiefeDurchsichtig;

    /// <summary>Welle G3a, nur Messung: Verdecker eines Blicks, nachgerechnet mit den Huellen der Flaeche, und Huellen mit innerem Kasten.</summary>
    public (int Verdecker, int MitInnen) VerdeckerPruefen(Matrix4x4 sichtProj, Vector3 auge, ISet<StadtHaus>? durchsichtig)
    {
        var t = new Tiefenbild().Fuellen(sichtProj, auge, _hausHuelle, durchsichtig, warten: true);
        return (t?.Verdecker ?? 0, _hausHuelle.Values.Count(h => h.InnenWarten() is not null));
    }

    /// <summary>Welle G3a: sind die inneren Kaesten aller geladenen Haeuser gerechnet?</summary>
    public bool VerdeckungBereit => _hausHuelle.Values.All(h => h.Fertig);

    /// <summary>Welle G3a: Rechenzeiten seit dem letzten Abholen (ms je Bild mit Verdeckung) und leeren.</summary>
    public double[] VerdeckungZeitenAbholen()
    {
        var n = Math.Min(_verdeckungZahl, _verdeckungZeiten.Length);
        var r = _verdeckungZeiten[..n];
        _verdeckungZahl = 0;
        return r;
    }

    private TaskCompletionSource<byte[]>? _lesen;
    private long _lesenAb;
    private IntPtr _glLesen;

    /// <summary>
    /// Welle G3a, nur Messung (Start-Test, Bildvergleich mit und ohne Verdeckung): die Bildpunkte (RGBA, Zeilen von unten) des
    /// naechsten Bilds, dessen Rechnen nach diesem Aufruf beginnt; leer, wenn der Treiber nicht lesen kann.
    /// </summary>
    public Task<byte[]> BildLesenAsync()
    {
        var t = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        _lesenAb = _vorneZahl;
        Volatile.Write(ref _lesen, t);
        AnfordernBild();
        return t.Task;
    }

    /// <summary>Im Zeichnen nach dem Bild: einen Leseauftrag der Messung erfuellen (sonst nichts).</summary>
    private unsafe void LesenNachBild(Avalonia.OpenGL.GlInterface gl, int fb, int breite, int hoehe)
    {
        if (Volatile.Read(ref _lesen) is not { } t || _schritte.Nummer <= _lesenAb)
        {
            return;
        }
        Volatile.Write(ref _lesen, null);
        if (_glLesen == IntPtr.Zero)
        {
            _glLesen = gl.GetProcAddress("glReadPixels");
        }
        if (_glLesen == IntPtr.Zero || _glBindFb == 0 || breite <= 0 || hoehe <= 0)
        {
            t.TrySetResult([]);
            return;
        }
        ((delegate* unmanaged[Stdcall]<int, int, void>)_glBindFb)(GlFramebuffer, fb);
        var punkte = new byte[breite * hoehe * 4];
        fixed (byte* p = punkte)
        {
            // GL_RGBA, GL_UNSIGNED_BYTE
            ((delegate* unmanaged[Stdcall]<int, int, int, int, int, int, IntPtr, void>)_glLesen)(0, 0, breite, hoehe, 0x1908, 0x1401, (IntPtr)p);
        }
        t.TrySetResult(punkte);
    }

    private void HuelleSetzen(StadtHaus haus, Huelle huelle)
    {
        _hausHuelle[haus] = huelle;
        if (Verdeckung.An)
        {
            huelle.Starten();
        }
    }

    /// <summary>Teil von „Darstellung rechnen“ (draussen, nach den durchsichtigen Haeusern): Tiefenbild dieses Bilds oder null.</summary>
    private void VerdeckungRechnen(BildLage l, Kamera kam, Matrix4x4 sichtProj)
    {
        l.Tiefe = null;
        LetztesAuge = kam.Auge;
        if (!Verdeckung.An || VerdeckungAusFuerMessung || OhneSparenFuerTests || l.FernBild || !l.Draussen || _hausHuelle.Count == 0)
        {
            LetzteVerdeckungGrund = !Verdeckung.An ? "Notschalter" : VerdeckungAusFuerMessung ? "Messung ohne" : OhneSparenFuerTests ? "ohne Sparen"
                : l.FernBild ? "Fernbild" : !l.Draussen ? "drinnen" : "keine Haeuser";
            LetzteVerdecker = 0;
            LetzteVerdeckungMs = 0;
            return;
        }
        var beginn = Stopwatch.GetTimestamp();
        _tiefeDurchsichtig.Clear();
        _tiefeDurchsichtig.UnionWith(_verdeckt);
        _tiefe.ZuGrossFuerTests = VerdeckungZuGrossFuerMessung;
        l.Tiefe = _tiefe.Fuellen(sichtProj, kam.Auge, _hausHuelle, _tiefeDurchsichtig);
        LetzteVerdecker = _tiefe.Verdecker;
        LetzteVerdeckungGrund = l.Tiefe is not null ? "" : FormattableString.Invariant(
            $"kein Verdecker im Bild ({_hausHuelle.Values.Count(h => h.Fertig)} von {_hausHuelle.Count} Huellen fertig, {_tiefeDurchsichtig.Count} durchsichtig)");
        var ms = Stopwatch.GetElapsedTime(beginn).TotalMilliseconds;
        LetzteVerdeckungMs = ms;
        _verdeckungZeiten[_verdeckungZahl % _verdeckungZeiten.Length] = ms;
        _verdeckungZahl++;
    }

    /// <summary>Im Zeichnen: Verdecktes zaehlt in den Zaehlern des Bilds mit (wie ohne Verdeckung) und gesondert als gespart.</summary>
    private void VerdecktZaehlen(long dreiecke, int aufrufe)
    {
        _aufrufe += aufrufe;
        _dreiecke += dreiecke;
        _festAufrufe += aufrufe;
        _festDreiecke += dreiecke;
        _verdecktAufrufe += aufrufe;
        _verdecktDreiecke += dreiecke;
    }

    /// <summary>Im Zeichnen: ist dieses Haus (nahes Netz) sicher verdeckt? Dann zaehlt es als gezeichnet und gespart.</summary>
    private bool HausVerdeckt(StadtHaus haus, GlNetz netz)
    {
        if (_zeichenTiefe is not { } tiefe || !_hausHuelle.TryGetValue(haus, out var h) || !tiefe.Verdeckt(h.Min, h.Max))
        {
            return false;
        }
        VerdecktZaehlen(netz.Anzahl / 3, 1);
        return true;
    }
}
