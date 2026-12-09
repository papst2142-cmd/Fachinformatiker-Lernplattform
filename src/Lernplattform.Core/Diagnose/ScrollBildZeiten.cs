using System.Globalization;
using System.Text;

namespace Lernplattform.Core.Diagnose;

/// <summary>
/// A 1.53.1 (Weisung P12-696, Nico 07.12.2026: "selbst das Scrollen in der Lernplattform hakt leicht", Lenovo TB311FU): Bildzeiten
/// beim Scrollen ausserhalb des Spiels fuer den Problembericht (Datei <see cref="DateiName"/>), wie <c>spiel_bilder.log</c> im Spiel:
/// je 10 s Scrollen eine Zeile (Bilder, Abstand Mitte/95 %/hoechster, Speicherbereinigungen, Speicher je Bild, langsame Bilder), dazu
/// die langsamsten Bilder einzeln mit Ort und Speicherbereinigung. Gemessen wird nur, solange gescrollt wird (das erste Bild nach einer
/// Pause hat keinen Abstand). Nur Messung, sie aendert kein Bild. Ohne Oberflaeche: die App liefert Zeitpunkte und Zaehler.
/// </summary>
public sealed class ScrollBildZeiten
{
    public const string DateiName = "lernteil_bilder.log";
    public const int DateiMax = 16 * 1024;

    /// <summary>Laenge eines Fensters (eine Zeile) in Sekunden.</summary>
    public const double FensterSekunden = 10;

    /// <summary>Ab diesem Abstand (ms) zaehlt ein Bild als langsam (bei 60 Hz mehr als ein Takt verpasst).</summary>
    public const double LangsamAbMs = 20;

    /// <summary>So viele langsamste Bilder stehen einzeln in der Datei.</summary>
    public const int LangsamHoechstens = 12;

    /// <summary>
    /// Weisung L-49: Arbeit im Oberflaechen-Faden ab dieser Dauer (ms) steht in einem eigenen Abschnitt, auch ohne Scrollen
    /// (am Lenovo sind 50 ms drei verpasste Bilder bei 60 Hz).
    /// </summary>
    public const double ArbeitAbMs = 50;

    private readonly List<string> _zeilen = [];
    private readonly List<(double Zeit, double Ms, string Ort, int Gc0, int Gc1, int Gc2, long Bytes, string Teile)> _langsamste = [];
    private readonly List<(double Zeit, double Ms, string Name)> _arbeit = [];
    private readonly List<double> _abstaende = [];
    private double _fensterAb = -1;
    private string _fensterOrt = "";
    private int _gc0, _gc1, _gc2;
    private long _bytes;

    /// <summary>Kopfzeile (Geraet, Bildwiederholrate); von der App gesetzt.</summary>
    public string Kopf { get; set; } = "";

    /// <summary>
    /// Weisung L-49: Zeilen zum Bildtakt (Taktgeber der Bildschleife, Bildraten der Bildschirme, Aufloesung der Windows-Uhr);
    /// von der App gesetzt, leer = keine.
    /// </summary>
    public string Takt { get; set; } = "";

    /// <summary>Zaehlt jede Aenderung (Bild oder Arbeit); die App schreibt nur, wenn er sich bewegt hat.</summary>
    public long Stand { get; private set; }

    /// <summary>Bilder mit Abstand seit dem Start.</summary>
    public long Gesamt { get; private set; }

    /// <summary>
    /// Ein Bild beim Scrollen: <paramref name="zeitSekunden"/> seit Programmstart, <paramref name="abstandMs"/> zum Bild davor
    /// (null = erstes Bild nach einer Pause, zaehlt nicht), Speicherbereinigungen je Stufe und angelegte Bytes seit dem Bild davor.
    /// Rueckgabe true, wenn ein Fenster abgeschlossen wurde (dann lohnt Schreiben).
    /// </summary>
    /// <param name="teile">Weisung L-49: was im Oberflaechen-Faden seit dem Bild davor lief (Layout, benannte Arbeit,
    /// Ereignisse wie eine neue Fenstergroesse); steht beim langsamen Bild in Klammern, leer = nichts bekannt.</param>
    public bool Bild(double zeitSekunden, double? abstandMs, string ort, int gc0, int gc1, int gc2, long bytes, string teile = "")
    {
        Stand++;
        var fertig = false;
        if (_fensterAb >= 0 && zeitSekunden - _fensterAb >= FensterSekunden)
        {
            FensterSchliessen();
            fertig = true;
        }
        if (abstandMs is not { } ms)
        {
            return fertig;
        }
        if (_fensterAb < 0)
        {
            _fensterAb = zeitSekunden;
            _fensterOrt = ort;
        }
        _abstaende.Add(ms);
        (_gc0, _gc1, _gc2, _bytes) = (_gc0 + gc0, _gc1 + gc1, _gc2 + gc2, _bytes + bytes);
        Gesamt++;
        if (ms > LangsamAbMs)
        {
            _langsamste.Add((zeitSekunden, ms, ort, gc0, gc1, gc2, bytes, teile));
            _langsamste.Sort((a, b) => b.Ms.CompareTo(a.Ms));
            if (_langsamste.Count > LangsamHoechstens)
            {
                _langsamste.RemoveAt(_langsamste.Count - 1);
            }
        }
        return fertig;
    }

    /// <summary>
    /// Weisung L-49: eine benannte Arbeit im Oberflaechen-Faden (<paramref name="zeitSekunden"/> seit Programmstart). Ab
    /// <see cref="ArbeitAbMs"/> kommt sie in den Abschnitt der laengsten Arbeiten (hoechstens <see cref="LangsamHoechstens"/>),
    /// auch wenn dabei niemand scrollt. Rueckgabe true, wenn sie aufgenommen wurde (dann lohnt Schreiben).
    /// </summary>
    public bool Arbeit(double zeitSekunden, string name, double ms)
    {
        if (ms < ArbeitAbMs)
        {
            return false;
        }
        Stand++;
        _arbeit.Add((zeitSekunden, ms, name));
        _arbeit.Sort((a, b) => b.Ms.CompareTo(a.Ms));
        if (_arbeit.Count > LangsamHoechstens)
        {
            _arbeit.RemoveAt(_arbeit.Count - 1);
        }
        return true;
    }

    private void FensterSchliessen()
    {
        if (_abstaende.Count > 0)
        {
            _zeilen.Add(FensterZeile());
        }
        _abstaende.Clear();
        _fensterAb = -1;
        (_gc0, _gc1, _gc2, _bytes) = (0, 0, 0, 0);
    }

    private string FensterZeile()
    {
        var feld = _abstaende.Order().ToArray();
        var n = feld.Length;
        var langsam = feld.Count(x => x > LangsamAbMs);
        return string.Create(CultureInfo.InvariantCulture,
            $"{Uhr(_fensterAb)} Scrollen {_fensterOrt}: {n} Bilder, Abstand {Ms(feld[n / 2])}/{Ms(feld[Math.Min(n - 1, (int)(n * 0.95))])}/{Ms(feld[^1])} ms, GC {_gc0}/{_gc1}/{_gc2}, {_bytes / 1024.0 / n:F1} KB je Bild, {langsam} langsam");
    }

    private static string Uhr(double sekunden) => TimeSpan.FromSeconds(Math.Floor(sekunden)).ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);

    private static string Ms(double ms) => ms.ToString("F1", CultureInfo.GetCultureInfo("de-DE"));

    /// <summary>Der ganze Text (auch das laufende Fenster); hoechstens <see cref="DateiMax"/> Bytes (aelteste Zeilen fallen weg).</summary>
    public string Text()
    {
        var zeilen = new List<string>
        {
            "Bildzeiten beim Scrollen außerhalb des Spiels (je 10 s Scrollen; Abstand Mitte/95 %/höchster in ms; GC = Speicherbereinigungen Stufe 0/1/2)",
        };
        if (Kopf.Length > 0)
        {
            zeilen.Add(Kopf);
        }
        if (Takt.Length > 0)
        {
            zeilen.Add(Takt);
        }
        zeilen.Add(string.Create(CultureInfo.InvariantCulture, $"Bilder gesamt: {Gesamt}"));
        var fenster = new List<string>(_zeilen);
        if (_abstaende.Count > 0)
        {
            fenster.Add(FensterZeile());
        }
        var langsam = new List<string>();
        if (_langsamste.Count > 0)
        {
            langsam.Add(string.Create(CultureInfo.InvariantCulture, $"Langsamste Bilder (über {Ms(LangsamAbMs)} ms):"));
            langsam.AddRange(_langsamste.Select(l => string.Create(CultureInfo.InvariantCulture,
                $"  {Uhr(l.Zeit)} {l.Ort}: {Ms(l.Ms)} ms (GC {l.Gc0}/{l.Gc1}/{l.Gc2}, {l.Bytes / 1024} KB{(l.Teile.Length > 0 ? "; " + l.Teile : "")})")));
        }
        if (_arbeit.Count > 0)
        {
            langsam.Add(string.Create(CultureInfo.InvariantCulture, $"Längste Arbeit im Oberflächen-Faden (über {ArbeitAbMs:F0} ms, auch ohne Scrollen):"));
            langsam.AddRange(_arbeit.Select(a => string.Create(CultureInfo.InvariantCulture, $"  {Uhr(a.Zeit)} {a.Name}: {Ms(a.Ms)} ms")));
        }
        string Zusammen() => string.Join("\n", zeilen.Concat(fenster).Concat(langsam)) + "\n";
        var text = Zusammen();
        while (fenster.Count > 1 && Encoding.UTF8.GetByteCount(text) > DateiMax)
        {
            fenster.RemoveAt(0);
            text = Zusammen();
        }
        return Encoding.UTF8.GetByteCount(text) <= DateiMax ? text : text[..(DateiMax / 4)];
    }
}
