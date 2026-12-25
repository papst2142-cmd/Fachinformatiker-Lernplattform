using System.Globalization;
using System.Text;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// GP-50 Fund 4 (Nico 09.12.2026: "Ohne diese Werte kann ich nicht messen"): Bildzeiten des Godot-Teils fuer "Bericht senden".
/// Gleiches Format wie <c>spiel_bilder.log</c> der App (<see cref="BildZeiten"/>: je 10 s Abstand Mitte/95 %/hoechster, GC je
/// Stufe, langsamste Bilder), dazu Ruckler je Minute (GP-24: Bild mindestens einen Bildtakt laenger als die Mitte seines
/// 10-s-Abschnitts) und die Speicherbereinigungen im ganzen Lauf. Der Godot-Teil schreibt die Datei
/// <see cref="DateiName"/> im Austausch-Ordner alle 10 s und beim Ende; die App liest sie nur. Reine Logik ohne Godot.
/// </summary>
public sealed class GodotBildLog
{
    public const string DateiName = "godot_bilder.log";

    /// <summary>
    /// A 1.58.1 (Weisung P12-814 Punkt 1 (1), Sammelliste 577): Name der Spalte mit der CPU-Zeit des Zeichnens (RenderingServer je
    /// Viewport plus Vorbereitung des Bilds). Bis A 1.58.0 stand diese Zeit unter „Logik“; „Logik“ ist jetzt die echte Spiel-Logik
    /// (Rechenzeit des Godot-Teils je Bild ohne Zeichnen).
    /// </summary>
    public const string CpuZeichnen = "CPU Zeichnen";

    /// <summary>Erklaerung der beiden Spalten (steht ueber den Bildzeiten).</summary>
    public const string SpaltenText = "Logik = Rechenzeit des Spiels je Bild (Kern, Figur, Kamera, Verkehr, Bedienelemente; ohne Zeichnen); "
        + CpuZeichnen + " = CPU-Zeit, die Godot für das Zeichnen des Bilds braucht (Grafiktreiber, Aufträge an die Grafikkarte)";

    /// <summary>
    /// A 1.67.2 (Weisung GU-45al Punkt 3): Grenze der Datei. Fasst den festen Kopf (alle Durchsicht-Wege mit Streuung, Zeitbuch,
    /// Eingabe-Messung, rund 25 KB), die langsamsten Bilder und gut drei Minuten Zeilen je 10 s; laengere Runden verlieren wie
    /// bisher die aeltesten Zeilen je 10 s zuerst. Bis A 1.67.1 galten die 16 KB der App (Bericht nach Weg 1 abgeschnitten).
    /// </summary>
    public const int DateiMax = 64 * 1024;

    private readonly BildZeiten _zeiten = new() { ZeichnenName = CpuZeichnen, Max = DateiMax };
    private readonly List<(double Aus, double? An)> _messAus = [];

    /// <summary>
    /// A 1.58.1 (Weisung P12-814 Punkt 1 (4)): Messschalter „Bedienelemente aus“ gewechselt (<paramref name="aus"/>) bei
    /// <paramref name="zeitS"/> Sekunden (wie die Bildzeiten). Jede Zeit ohne Bedienelemente steht im Text.
    /// </summary>
    public void MessSchalter(bool aus, double zeitS)
    {
        if (aus)
        {
            _messAus.Add((zeitS, null));
        }
        else if (_messAus.Count > 0 && _messAus[^1].An is null)
        {
            _messAus[^1] = (_messAus[^1].Aus, zeitS);
        }
    }

    /// <summary>
    /// A 1.63.0 (Weisung P12-902 Punkt 3b): Ereignisse mit Zeit (Sekunden wie die Bildzeiten), damit langsame Bilder einer Handlung
    /// zugeordnet werden: Handy auf/zu, Reiter (z. B. Karte), Ich-Sicht an/aus, Durchsicht an/aus, Innenraum betreten/verlassen.
    /// Hoechstens <see cref="EreignisseMax"/> (die neuesten bleiben).
    /// </summary>
    public void Ereignis(double zeitS, string text)
    {
        _ereignisse.Add((zeitS, text));
        if (_ereignisse.Count > EreignisseMax)
        {
            _ereignisse.RemoveAt(0);
            _ereignisseWeg++;
        }
    }

    public const int EreignisseMax = 400;

    /// <summary>Umstieg Godot (Weisung GU-22 Punkt 3): Zeit vom Knopfdruck auf der Tafel bis zum gezeichneten Ergebnis, im echten Spiel.</summary>
    public KnopfZeiten Knoepfe { get; } = new();
    private readonly List<(double ZeitS, string Text)> _ereignisse = [];
    private int _ereignisseWeg;

    /// <summary>Zeile mit allen Ereignissen (null = keins), Zeit wie die Abschnitte (hh:mm:ss,z).</summary>
    public string? EreignisZeile()
    {
        if (_ereignisse.Count == 0)
        {
            return null;
        }
        static string Uhr(double s) => TimeSpan.FromSeconds(s).ToString(@"hh\:mm\:ss\,f", CultureInfo.InvariantCulture);
        return "Ereignisse (Zeit wie die Bildzeiten" + (_ereignisseWeg > 0 ? $", die ersten {_ereignisseWeg} weggelassen" : "") + "): "
            + string.Join("; ", _ereignisse.Select(e => Uhr(e.ZeitS) + " " + e.Text));
    }

    /// <summary>Zeile zum Messschalter (null = nie aus).</summary>
    public string? MessSchalterZeile()
    {
        if (_messAus.Count == 0)
        {
            return null;
        }
        static string Uhr(double s) => TimeSpan.FromSeconds(s).ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);
        return "Messschalter „Bedienelemente aus“ (nur Messung): " + string.Join(", ",
            _messAus.Select(m => Uhr(m.Aus) + " bis " + (m.An is { } an ? Uhr(an) : "Ende")));
    }
    private readonly List<double> _fenster = new(1024);
    private double _fensterAb = -1;
    private long _ruckler;
    private double _gemesseneS;
    private int _gc0, _gc1, _gc2;

    /// <summary>
    /// Welle A 1.58.0 (P12-776 Frage 2 = a): Zeile "Bewegtes ms" dieser Runde (Rechenzeit fuer Zug, Schranken, Verkehr je Bild, Mitte
    /// und 95 %), null = nichts bewegt.
    /// </summary>
    public string? Bewegtes { get; set; }

    /// <summary>A 1.59.1 (Sammelliste 579): GPU-Zeit mit und ohne durchsichtiges Haus.</summary>
    public DurchsichtGpu Durchsicht { get; } = new();

    /// <summary>A 1.63.0 (P12-900 Punkt 1b): je 10-s-Abschnitt Anteil der Bilder mit Durchsicht, Hausteile/Dreiecke, B/s mit und ohne.</summary>
    public DurchsichtAbschnitte DurchsichtJe10s { get; } = new();

    /// <summary>Welle A 1.58.0: Text der Zeile "Bewegtes ms" (Werte in ms).</summary>
    public static string BewegtesZeile(double mitte, double p95, long bilder) => string.Create(CultureInfo.InvariantCulture,
        $"Bewegtes ms (Zug, Schranken, Verkehr je Bild, ganze Runde): Mitte {mitte:0.000}, 95 % {p95:0.000} ({bilder} Bilder)");

    /// <summary>A 1.66.1 (Weisung GU-29 Punkt 1): Zeilen der Mess-Fassung der Durchsicht (<see cref="DurchWege.Zeilen"/>).</summary>
    public IReadOnlyList<string> DurchWegeZeilen { get; set; } = [];

    /// <summary>A 1.67.2 (Weisung GU-45al Punkt 2): Zeilen der Eingabe-Messung (<see cref="Eingabemessung.Zeilen"/>).</summary>
    public IReadOnlyList<string> EingabeZeilen { get; set; } = [];

    /// <summary>Patch 2 Teil 1 (Weisung GU-45au): Zeilen der Godot-Monitore (<see cref="Lernplattform.GodotEngine.MonitorVerlauf.Zeilen"/>).</summary>
    public IReadOnlyList<string> MonitorZeilen { get; set; } = [];

    /// <summary>A 1.66.1 (Weisung GU-29 Punkt 2): Zeilen der Zeitbuch-Zerlegung im Spiel (<see cref="ZeitbuchStart.Zeilen"/>).</summary>
    public IReadOnlyList<string> ZeitbuchZeilen { get; set; } = [];

    /// <summary>Kopfzeilen (Godot-Version, Grafikweg, Fensterart, Stufe), stehen ueber den Bildzeiten.</summary>
    public List<string> Kopf { get; } = [];

    /// <summary>Ruckler seit dem Start (nur abgeschlossene 10-s-Abschnitte).</summary>
    public long Ruckler => _ruckler;

    /// <summary>Ruckler je Minute ueber alle abgeschlossenen Abschnitte (0 ohne Abschnitt).</summary>
    public double RucklerJeMinute => _gemesseneS > 0 ? _ruckler * 60.0 / _gemesseneS : 0;

    private double _letzteZeit, _letzterTakt = 1000.0 / 60.0;

    /// <summary>Ruckler und Sekunden einschliesslich des laufenden (noch nicht abgeschlossenen) Abschnitts.</summary>
    private (long Ruckler, double Sekunden) MitLaufendem()
    {
        if (_fenster.Count == 0 || _fensterAb < 0)
        {
            return (_ruckler, _gemesseneS);
        }
        var sortiert = _fenster.Order().ToList();
        var mitte = sortiert[sortiert.Count / 2];
        return (_ruckler + _fenster.Count(x => x >= mitte + _letzterTakt), _gemesseneS + Math.Max(0, _letzteZeit - _fensterAb));
    }

    /// <summary>
    /// Ein Bild: <paramref name="zeitS"/> Sekunden seit dem Start, Abstand zum vorigen Bild, echte Spiel-Logik (Rechenzeit ohne
    /// Zeichnen), CPU-Zeit des Zeichnens (<see cref="CpuZeichnen"/>), GPU-Zeit (unter 0 = nicht messbar), Speicherbereinigungen je
    /// Stufe in diesem Bild, angelegte Bytes, Bildtakt des Bildschirms.
    /// </summary>
    public void Aufnehmen(double zeitS, double abstandMs, double logikMs, double cpuZeichnenMs, double gpuMs, int gc0, int gc1, int gc2, long bytes,
        double taktMs)
    {
        _letzteZeit = zeitS;
        _letzterTakt = taktMs;
        _zeiten.Aufnehmen(new BildZeiten.Bild(zeitS, abstandMs, logikMs, 0, cpuZeichnenMs, 0, gc0, gc1, gc2, bytes, false, GpuMs: gpuMs > 0 ? gpuMs : -1));
        _gc0 += gc0;
        _gc1 += gc1;
        _gc2 += gc2;
        if (_fensterAb < 0)
        {
            _fensterAb = zeitS;
        }
        if (zeitS - _fensterAb >= BildZeiten.FensterSekunden)
        {
            FensterZaehlen(zeitS - _fensterAb, taktMs);
            _fensterAb = zeitS;
        }
        if (abstandMs > 0 && abstandMs < BildZeiten.PauseAb * 1000)
        {
            _fenster.Add(abstandMs);
        }
    }

    private void FensterZaehlen(double sekunden, double taktMs)
    {
        if (_fenster.Count > 0)
        {
            var sortiert = _fenster.Order().ToList();
            var mitte = sortiert[sortiert.Count / 2];
            _ruckler += _fenster.Count(x => x >= mitte + taktMs);
            _gemesseneS += sekunden;
        }
        _fenster.Clear();
    }

    /// <summary>Text der Datei: Kopf, Ruckler je Minute, GC, dann die Bildzeiten wie spiel_bilder.log.</summary>
    public string Text()
    {
        _zeiten.Kopf = string.Join("\n", Kopf);
        _zeiten.Probe.Clear();
        _zeiten.Probe.Add(SpaltenText);
        var (ruckler, sekunden) = MitLaufendem();
        var jeMinute = sekunden > 0 ? ruckler * 60.0 / sekunden : 0;
        _zeiten.Probe.Add(string.Create(CultureInfo.InvariantCulture,
            $"Ruckler je Minute: {BildZeiten.Ms(jeMinute)} ({ruckler} Ruckler in {sekunden:0} s; Ruckler = Bild mindestens einen Bildtakt länger als die Mitte seines 10-s-Abschnitts)"));
        _zeiten.Probe.Add(string.Create(CultureInfo.InvariantCulture, $"Speicherbereinigungen im ganzen Lauf (Stufe 0/1/2): {_gc0}/{_gc1}/{_gc2}"));
        if (Bewegtes is { Length: > 0 } b)
        {
            _zeiten.Probe.Add(b);
        }
        if (Durchsicht.Zeile() is { } d)
        {
            _zeiten.Probe.Add(d);
        }
        if (DurchsichtJe10s.Zeile() is { } dz)
        {
            _zeiten.Probe.Add(dz);
        }
        // A 1.66.1 (Weisung GU-29 Punkt 1): je Weg der Mess-Fassung eine eigene Zeile
        _zeiten.Probe.AddRange(DurchWegeZeilen);
        // A 1.66.1 (Weisung GU-29 Punkt 2): Zerlegung der langsamen Bilder der ersten 30 s im Spiel
        _zeiten.Probe.AddRange(ZeitbuchZeilen);
        if (MessSchalterZeile() is { } m)
        {
            _zeiten.Probe.Add(m);
        }
        if (Knoepfe.Zeile() is { } k)
        {
            _zeiten.Probe.Add(k);
        }
        if (EreignisZeile() is { } e)
        {
            _zeiten.Probe.Add(e);
        }
        // A 1.67.2 (Weisung GU-45al Punkt 2): Eingabe-Messung (Finger, Sticks, Knoepfe)
        _zeiten.Probe.AddRange(EingabeZeilen);
        // Patch 2 Teil 1 (Weisung GU-45au): Godot-Monitore (Speicher, Knoten, Shader-Uebersetzungen; alle 10 s gelesen)
        _zeiten.Probe.AddRange(MonitorZeilen);
        return _zeiten.Text();
    }
}

/// <summary>
/// A 1.59.1 (Weisung P12-863 Punkt 1, Sammelliste 579): GPU-Zeit je Bild getrennt nach "ein Haus ist gerade durchsichtig" und
/// "keins", gemessen auf dem Geraet selbst (der Container rechnet ohne Mali und zeigt den Einbruch nicht). Steht als Zeile im
/// Problembericht (godot_bilder.log), Wert und Gegenprobe aus demselben Spiel. Haeufigkeit in Schritten von 0,1 ms bis 250 ms.
/// </summary>
public sealed class DurchsichtGpu
{
    public const double Schritt = 0.1, Bis = 250;
    private readonly long[] _mit = new long[(int)(Bis / Schritt) + 1], _ohne = new long[(int)(Bis / Schritt) + 1];
    private long _nMit, _nOhne;

    /// <summary>Ein Bild: war ein Haus durchsichtig, GPU-Zeit (unter 0 = nicht messbar, zaehlt nicht).</summary>
    public void Aufnehmen(bool durchsicht, double gpuMs)
    {
        if (gpuMs <= 0)
        {
            return;
        }
        var i = (int)Math.Min(Math.Round(gpuMs / Schritt), _mit.Length - 1);
        if (durchsicht)
        {
            _mit[i]++;
            _nMit++;
        }
        else
        {
            _ohne[i]++;
            _nOhne++;
        }
    }

    private static double Anteil(long[] h, long n, double anteil)
    {
        var ziel = (long)Math.Ceiling(n * anteil);
        long summe = 0;
        for (var i = 0; i < h.Length; i++)
        {
            summe += h[i];
            if (summe >= Math.Max(1, ziel))
            {
                return i * Schritt;
            }
        }
        return Bis;
    }

    /// <summary>Zeile fuer den Bericht oder null (kein Bild mit Durchsicht).</summary>
    public string? Zeile() => _nMit == 0 ? null : string.Create(CultureInfo.InvariantCulture,
        $"Durchsicht GPU ms: mit Mitte {Anteil(_mit, _nMit, 0.5):0.0}, 95 % {Anteil(_mit, _nMit, 0.95):0.0} ({_nMit} Bilder); ohne Mitte {(_nOhne == 0 ? 0 : Anteil(_ohne, _nOhne, 0.5)):0.0}, 95 % {(_nOhne == 0 ? 0 : Anteil(_ohne, _nOhne, 0.95)):0.0} ({_nOhne} Bilder)");
}

/// <summary>
/// GP-50 Fund 4 und 6: je Start des Godot-Teils eine Zeile mit den Zeiten je Abschnitt (ab Prozessstart) und dem Plan des
/// Grafikwegs; hoechstens <see cref="ZeilenMax"/> Zeilen (aelteste fallen weg). Ein Neustart fuer die Messung ist ein eigener
/// Prozess und damit eine eigene Zeile.
/// </summary>
public static class GodotStartLog
{
    public const string DateiName = "godot_start.log";
    public const int ZeilenMax = 24;

    /// <summary>Haengt <paramref name="zeile"/> an (eine Zeile, Zeilenumbrueche werden zu " | ").</summary>
    public static void Anhaengen(string ordner, string zeile)
    {
        var pfad = Path.Combine(ordner, DateiName);
        var alt = Austausch.Lesen(pfad)?.Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList() ?? [];
        alt.Add(zeile.ReplaceLineEndings(" | "));
        Austausch.Schreiben(pfad, string.Join("\n", alt.Skip(Math.Max(0, alt.Count - ZeilenMax))) + "\n");
    }

    /// <summary>
    /// A 1.67.6 (Weisung EE-W8 A4): ersetzt die letzte Zeile, die <paramref name="kennung"/> enthaelt, durch <paramref name="zeile"/>;
    /// gibt es keine, wird <paramref name="zeile"/> angehaengt wie bei <see cref="Anhaengen"/>. So schreibt die Lern-Probe ihre
    /// Messzeile laufend neu, ohne dass der Bericht je Lauf mehr als eine Zeile bekommt. Schreiben wie immer ueber
    /// <see cref="Austausch.Schreiben"/> (erst neue Datei, dann umbenennen): ein hartes Ende laesst die alte oder die neue Datei.
    /// </summary>
    public static void Ersetzen(string ordner, string kennung, string zeile)
    {
        var pfad = Path.Combine(ordner, DateiName);
        var alt = Austausch.Lesen(pfad)?.Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList() ?? [];
        var neu = zeile.ReplaceLineEndings(" | ");
        var i = alt.FindLastIndex(z => z.Contains(kennung, StringComparison.Ordinal));
        if (i >= 0)
        {
            alt[i] = neu;
        }
        else
        {
            alt.Add(neu);
        }
        Austausch.Schreiben(pfad, string.Join("\n", alt.Skip(Math.Max(0, alt.Count - ZeilenMax))) + "\n");
    }
}

/// <summary>
/// GP-50 Fund 6: Zeiten je Abschnitt eines Starts des Godot-Teils (ms ab Prozessstart), fuer <see cref="GodotStartLog"/>.
/// </summary>
public sealed class StartZeiten
{
    private readonly List<(string Name, double Ms)> _teile = [];

    public void Merken(string name, double ms)
    {
        if (!_teile.Exists(t => t.Name == name))
        {
            _teile.Add((name, ms));
        }
    }

    public bool Hat(string name) => _teile.Exists(t => t.Name == name);

    /// <summary>Umstieg Godot (L11): ms ab Prozessstart eines Abschnitts (null = noch nicht erreicht), fuer den Start-Test.</summary>
    public double? Ms(string name) => _teile.FindIndex(t => t.Name == name) is >= 0 and var i ? _teile[i].Ms : null;

    public string Zeile() => string.Join(", ", _teile.Select(t => t.Name + " " + t.Ms.ToString("0", CultureInfo.InvariantCulture)));
}

/// <summary>GP-50 Fund 4: Abschnitt "Godot-Teil" im Problembericht der App (nur lesen).</summary>
public static class GodotBerichtTeil
{
    /// <summary>Zeilen des Abschnitts aus dem Austausch-Ordner: Grafikweg mit Grund, letzte Runde, Starts mit Zeiten je
    /// Abschnitt und die Bildzeiten des Godot-Teils. Ohne Ordner nur "nie gestartet".</summary>
    public static IReadOnlyList<string> Zeilen(string ordner, string grafikwegZeile)
    {
        var z = new List<string> { grafikwegZeile };
        if (!Directory.Exists(ordner))
        {
            return z;
        }
        if (Austausch.Lesen(Path.Combine(ordner, GodotStartLog.DateiName)) is { Length: > 0 } starts)
        {
            z.Add("Starts des Godot-Teils (ms ab Prozessstart je Abschnitt):");
            z.Add(starts.TrimEnd('\n'));
        }
        z.Add(Austausch.Lesen(Path.Combine(ordner, GodotBildLog.DateiName)) is { Length: > 0 } bilder
            ? bilder.TrimEnd('\n')
            : "Bildzeiten des Godot-Teils: noch keine (erst nach einer Runde in der neuen Darstellung)");
        return z;
    }
}

/// <summary>
/// A 1.63.0 (Weisung P12-900 Punkt 1b, Nico: Einbruch bei Durchsicht am Lenovo): je 10-s-Abschnitt (Zeit wie die Bildzeiten) mit
/// mindestens einem Bild mit Durchsicht: Anteil dieser Bilder, groesste Zahl durchsichtiger Hausteile (Flaechen) und ihrer Dreiecke,
/// Bilder je Sekunde mit und ohne Durchsicht getrennt (Bilder durch ihre Abstaende). Abschnitte ohne Durchsicht stehen nicht da.
/// </summary>
public sealed class DurchsichtAbschnitte
{
    /// <summary>So viele Abschnitte stehen hoechstens im Bericht (die ersten fallen weg, die Zahl steht dabei).</summary>
    public const int Max = 60;

    private readonly struct Abschnitt
    {
        public readonly double Ab;
        public readonly int Mit, Ohne, Teile, Dreiecke, GpuMit, GpuOhne;
        public readonly double MsMit, MsOhne, GpuMsMit, GpuMsOhne, Anteil;

        public Abschnitt(double ab, int mit, int ohne, double msMit, double msOhne, int teile, int dreiecke,
            int gpuMit, int gpuOhne, double gpuMsMit, double gpuMsOhne, double anteil)
        {
            (Ab, Mit, Ohne, MsMit, MsOhne, Teile, Dreiecke) = (ab, mit, ohne, msMit, msOhne, teile, dreiecke);
            (GpuMit, GpuOhne, GpuMsMit, GpuMsOhne, Anteil) = (gpuMit, gpuOhne, gpuMsMit, gpuMsOhne, anteil);
        }
    }

    private readonly List<Abschnitt> _fertig = [];
    private int _weg;
    private double _ab = -1, _msMit, _msOhne, _gpuMsMit, _gpuMsOhne, _anteil;
    private int _mit, _ohne, _teile, _dreiecke, _gpuMit, _gpuOhne;

    private Abschnitt Laufend() => new(_ab, _mit, _ohne, _msMit, _msOhne, _teile, _dreiecke, _gpuMit, _gpuOhne, _gpuMsMit, _gpuMsOhne, _anteil);

    /// <summary>Ein Bild: Zeit (s), Abstand zum vorigen (ms), durchsichtige Hausteile und ihre Dreiecke (0 = keine Durchsicht).
    /// A 1.67.0 (Weisung GU-45a, Einbruch beim Heranzoomen): dazu die GPU-Zeit des Bilds (ms, 0 = nicht gemessen) und der Anteil
    /// der durchsichtigen Haeuser an der Bildflaeche (0 bis 1); im Bericht GPU-Mitte mit/ohne und der hoechste Anteil je Abschnitt.</summary>
    public void Aufnehmen(double zeitS, double abstandMs, int teile, int dreiecke, double gpuMs = 0, double anteil = 0)
    {
        if (_ab < 0)
        {
            _ab = Math.Floor(zeitS / BildZeiten.FensterSekunden) * BildZeiten.FensterSekunden;
        }
        while (zeitS - _ab >= BildZeiten.FensterSekunden)
        {
            Abschliessen();
            _ab += BildZeiten.FensterSekunden;
        }
        if (abstandMs <= 0)
        {
            return;
        }
        if (teile > 0)
        {
            _mit++;
            _msMit += abstandMs;
            _teile = Math.Max(_teile, teile);
            _dreiecke = Math.Max(_dreiecke, dreiecke);
            _anteil = Math.Max(_anteil, anteil);
            if (gpuMs > 0)
            {
                _gpuMit++;
                _gpuMsMit += gpuMs;
            }
        }
        else
        {
            _ohne++;
            _msOhne += abstandMs;
            if (gpuMs > 0)
            {
                _gpuOhne++;
                _gpuMsOhne += gpuMs;
            }
        }
    }

    private void Abschliessen()
    {
        if (_mit > 0)
        {
            _fertig.Add(Laufend());
            if (_fertig.Count > Max)
            {
                _fertig.RemoveAt(0);
                _weg++;
            }
        }
        (_mit, _ohne, _msMit, _msOhne, _teile, _dreiecke) = (0, 0, 0, 0, 0, 0);
        (_gpuMit, _gpuOhne, _gpuMsMit, _gpuMsOhne, _anteil) = (0, 0, 0, 0, 0);
    }

    /// <summary>Zeile fuer den Bericht (abgeschlossene Abschnitte und der laufende) oder null (nie Durchsicht).</summary>
    public string? Zeile()
    {
        var alle = new List<Abschnitt>(_fertig);
        if (_mit > 0)
        {
            alle.Add(Laufend());
        }
        if (alle.Count == 0)
        {
            return null;
        }
        static string Bs(int n, double ms) => n == 0 || ms <= 0 ? "-" : (n * 1000.0 / ms).ToString("0.0", CultureInfo.InvariantCulture);
        static string Ms(int n, double ms) => n == 0 ? "-" : (ms / n).ToString("0.0", CultureInfo.InvariantCulture);
        // A 1.67.0 (GU-45a): GPU-Mitte mit/ohne und Bildanteil nur, wo gemessen (Bericht vor A 1.67.0 und Tests ohne Werte unveraendert)
        static string Zusatz(Abschnitt a) => (a.GpuMit + a.GpuOhne > 0 ? $", GPU mit {Ms(a.GpuMit, a.GpuMsMit)} ohne {Ms(a.GpuOhne, a.GpuMsOhne)} ms" : "")
            + (a.Anteil > 0 ? string.Create(CultureInfo.InvariantCulture, $", Bildanteil bis {100 * a.Anteil:0} %") : "");
        var teile = alle.Select(a => string.Create(CultureInfo.InvariantCulture,
            $"{TimeSpan.FromSeconds(a.Ab):hh\\:mm\\:ss} {100.0 * a.Mit / (a.Mit + a.Ohne):0} % ({a.Mit} von {a.Mit + a.Ohne} Bildern), {a.Teile} Hausteile, {a.Dreiecke} Dreiecke, B/s mit {Bs(a.Mit, a.MsMit)} ohne {Bs(a.Ohne, a.MsOhne)}{Zusatz(a)}"));
        return "Durchsicht je 10 s" + (_weg > 0 ? $" (die ersten {_weg} weggelassen)" : "") + ": " + string.Join("; ", teile);
    }
}

/// <summary>
/// Umstieg Godot (Weisung GU-22 Punkt 3, Nico 18.12.2026 "Erst Lenovo-Test abwarten"): im echten Spiel je Knopf der Tafel die Zeit
/// vom Druck bis zum gezeichneten Ergebnis (wie die Tafel-Schritte des Start-Tests: Uebersicht, Platzwahl, Firma, Innenraum,
/// Los geht's), dazu nach "Los geht's" die Zeit bis alles Bewegte gebaut ist. Nur Messen und Anzeigen im Bericht, keine Grenze.
/// Je Knopf Anzahl, Mitte, hoechstes und letztes Mal; hoechstens <see cref="KnoepfeMax"/> verschiedene Knoepfe (weitere zaehlen
/// unter "weitere").
/// </summary>
public sealed class KnopfZeiten
{
    public const int KnoepfeMax = 40;
    private readonly Dictionary<string, List<double>> _je = new(StringComparer.Ordinal);
    private readonly List<string> _folge = [];
    private int _weitere;

    public void Aufnehmen(string knopf, double ms)
    {
        if (ms < 0)
        {
            return;
        }
        if (!_je.TryGetValue(knopf, out var l))
        {
            if (_je.Count >= KnoepfeMax)
            {
                _weitere++;
                return;
            }
            _je[knopf] = l = [];
            _folge.Add(knopf);
        }
        l.Add(ms);
    }

    /// <summary>Zeile fuer den Bericht (null = kein Knopf gedrueckt).</summary>
    public string? Zeile()
    {
        if (_folge.Count == 0)
        {
            return null;
        }
        string Ein(string k)
        {
            var l = _je[k];
            var o = l.Order().ToList();
            var mitte = o[(o.Count - 1) / 2];
            return string.Create(CultureInfo.InvariantCulture, $"{k} {l.Count}x Mitte {mitte:0} hoechstes {o[^1]:0} zuletzt {l[^1]:0}");
        }
        return "Knopf bis Ergebnis (ms, keine Grenze bis zum Lenovo-Test): " + string.Join("; ", _folge.Select(Ein))
            + (_weitere > 0 ? string.Create(CultureInfo.InvariantCulture, $"; weitere {_weitere}x") : "");
    }
}
