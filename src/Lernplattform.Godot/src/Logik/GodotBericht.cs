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

    private readonly BildZeiten _zeiten = new();
    private readonly List<double> _fenster = new(1024);
    private double _fensterAb = -1;
    private long _ruckler;
    private double _gemesseneS;
    private int _gc0, _gc1, _gc2;

    /// <summary>
    /// Welle A 1.59.0 (P12-776 Frage 2 = a): Zeile "Bewegtes ms" dieser Runde (Rechenzeit fuer Zug, Schranken, Verkehr je Bild, Mitte
    /// und 95 %), null = nichts bewegt.
    /// </summary>
    public string? Bewegtes { get; set; }

    /// <summary>Welle A 1.59.0: Text der Zeile "Bewegtes ms" (Werte in ms).</summary>
    public static string BewegtesZeile(double mitte, double p95, long bilder) => string.Create(CultureInfo.InvariantCulture,
        $"Bewegtes ms (Zug, Schranken, Verkehr je Bild, ganze Runde): Mitte {mitte:0.000}, 95 % {p95:0.000} ({bilder} Bilder)");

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
    /// Ein Bild: <paramref name="zeitS"/> Sekunden seit dem Start, Abstand zum vorigen Bild, Hauptschleife (CPU), GPU-Zeit
    /// (unter 0 = nicht messbar), Speicherbereinigungen je Stufe in diesem Bild, angelegte Bytes, Bildtakt des Bildschirms.
    /// </summary>
    public void Aufnehmen(double zeitS, double abstandMs, double logikMs, double gpuMs, int gc0, int gc1, int gc2, long bytes, double taktMs)
    {
        _letzteZeit = zeitS;
        _letzterTakt = taktMs;
        _zeiten.Aufnehmen(new BildZeiten.Bild(zeitS, abstandMs, logikMs, 0, 0, 0, gc0, gc1, gc2, bytes, false, GpuMs: gpuMs > 0 ? gpuMs : -1));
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
        var (ruckler, sekunden) = MitLaufendem();
        var jeMinute = sekunden > 0 ? ruckler * 60.0 / sekunden : 0;
        _zeiten.Probe.Add(string.Create(CultureInfo.InvariantCulture,
            $"Ruckler je Minute: {BildZeiten.Ms(jeMinute)} ({ruckler} Ruckler in {sekunden:0} s; Ruckler = Bild mindestens einen Bildtakt länger als die Mitte seines 10-s-Abschnitts)"));
        _zeiten.Probe.Add(string.Create(CultureInfo.InvariantCulture, $"Speicherbereinigungen im ganzen Lauf (Stufe 0/1/2): {_gc0}/{_gc1}/{_gc2}"));
        if (Bewegtes is { Length: > 0 } b)
        {
            _zeiten.Probe.Add(b);
        }
        return _zeiten.Text();
    }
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
