using System.Globalization;
using System.Text;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.66.1 (Weisung GU-29 Punkt 1, Nico 19.12.2026 13:27 MEZ "Erst Messung in A 1.66.1": ein Lenovo-Test soll alles liefern).
/// Mess-Fassung der Durchsicht: im echten Spiel wechselt die Zeichenart der durchsichtigen Hausteile nach je <see cref="WechselS"/>
/// Sekunden mit Durchsicht zur naechsten bildgleichen Art ("Weg"), immer im Kreis. Bildgleich heisst: dieselben Bildpunkte, nur
/// eine andere Reihenfolge bzw. ein Hilfsdurchgang, den niemand liest (Beleg Pixelvergleich, <c>bilderprobe.sh durchwege</c>).
/// Je Weg zaehlt der Bericht (godot_bilder.log) Bilder, Bilder je Sekunde, Mitte und 95 % der Bildzeit; dazu dieselben Werte ohne
/// Durchsicht als Vergleich. Ohne Durchsicht wirkt nichts (der Weg gilt nur fuer die Durchsicht-Variante).
/// <list type="bullet">
/// <item>Vorpass an/aus: Zeile <c>DurchRaster.Vorpass</c> im Programm der Durchsicht-Variante (Godot zeichnet dann zuerst nur die
/// Tiefe). Nur auf Geraeten, auf denen Godot den Vorpass sonst abschaltet (Mali, Adreno, PowerVR, Apple); am PC laeuft er immer.</item>
/// <item>Rang vorn/normal: durchsichtiges Haus vor allen undurchsichtigen Flaechen zeichnen (<c>DurchRaster.Rang</c>) oder in der
/// normalen Reihenfolge (Rang 0, wie bis A 1.59.0).</item>
/// </list>
/// Weg 1 ist immer der Weg ohne Messung (wie A 1.66.1 ohne Mess-Fassung). Der Start-Test und die Bilderprobe wechseln nicht (fester
/// Weg, Schalter <c>--durch-weg &lt;n&gt;</c>). Reine Logik ohne Godot, je Bild keine Speicheranforderung.
/// </summary>
public sealed class DurchWege
{
    /// <summary>Sekunden mit Durchsicht je Weg, dann der naechste.</summary>
    public const double WechselS = 10;

    /// <summary>Haeufigkeit der Bildzeiten in Schritten von 0,1 ms bis 1000 ms (alles darueber zaehlt als 1000 ms).</summary>
    public const double Schritt = 0.1, Bis = 1000;

    /// <summary>Ein Weg: Name im Bericht, Vorpass-Zeile im Programm, Rang vorn.</summary>
    public readonly record struct Weg(string Name, bool Vorpass, bool RangVorn);

    /// <summary>Wege auf einem Geraet mit Vorpass der Durchsicht (erster = heutiger Weg).</summary>
    public static readonly Weg[] MitVorpass =
    [
        new("Vorpass an, Rang vorn", true, true),
        new("Vorpass an, Rang normal", true, false),
        new("Vorpass aus, Rang vorn", false, true),
        new("Vorpass aus, Rang normal", false, false),
    ];

    /// <summary>Wege auf allen anderen Geraeten (Godot macht den Vorpass dort selbst; erster = heutiger Weg).</summary>
    public static readonly Weg[] OhneVorpass =
    [
        new("Rang vorn", false, true),
        new("Rang normal", false, false),
    ];

    private sealed class Zahlen
    {
        public readonly long[] Fach = new long[(int)(Bis / Schritt) + 1];
        public long N;
        public double SummeMs;

        public void Dazu(double ms)
        {
            Fach[(int)Math.Min(Math.Round(ms / Schritt), Fach.Length - 1)]++;
            N++;
            SummeMs += ms;
        }

        public double Anteil(double anteil)
        {
            var ziel = Math.Max(1, (long)Math.Ceiling(N * anteil));
            long summe = 0;
            for (var i = 0; i < Fach.Length; i++)
            {
                summe += Fach[i];
                if (summe >= ziel)
                {
                    return i * Schritt;
                }
            }
            return Bis;
        }
    }

    private readonly Zahlen[] _je;
    private readonly Zahlen _ohne = new();
    private readonly bool _wechseln;
    private double _aufWegMs;
    private bool _vorigesMit, _ersteNachWechsel;
    private int _wechsel;

    /// <param name="vorpassGeraet">Geraet mit Vorpass der Durchsicht (<c>DurchRaster.VorpassNoetig</c>): vier Wege, sonst zwei.</param>
    /// <param name="fest">Fester Weg (0-basiert, kein Wechsel) oder null (Wechsel alle <see cref="WechselS"/> s).</param>
    public DurchWege(bool vorpassGeraet, int? fest)
    {
        Wege = vorpassGeraet ? MitVorpass : OhneVorpass;
        if (fest is { } f && (f < 0 || f >= Wege.Count))
        {
            throw new ArgumentOutOfRangeException(nameof(fest), f, "Weg unbekannt (es gibt " + Wege.Count + ")");
        }
        Aktuell = fest ?? 0;
        _wechseln = fest is null;
        _je = [.. Wege.Select(_ => new Zahlen())];
    }

    /// <summary>Alle Wege dieses Geraets.</summary>
    public IReadOnlyList<Weg> Wege { get; }

    /// <summary>Nummer (0-basiert) des Wegs, der jetzt gilt.</summary>
    public int Aktuell { get; private set; }

    /// <summary>Der Weg, der jetzt gilt.</summary>
    public Weg Jetzt => Wege[Aktuell];

    /// <summary>Zahl der Wechsel seit dem Start.</summary>
    public int Wechsel => _wechsel;

    /// <summary>
    /// Ein Bild: Abstand zum vorigen Bild (ms) und ob in diesem Bild ein Haus durchsichtig war. Das erste Bild mit Durchsicht nach
    /// Bildern ohne und das erste Bild nach einem Wechsel zaehlen nicht (Umschalten wirkt im Bild danach). Gibt true zurueck, wenn der
    /// Weg jetzt gewechselt hat (das naechste Bild zeichnet mit dem neuen).
    /// </summary>
    public bool Bild(double abstandMs, bool mitDurchsicht)
    {
        if (abstandMs <= 0)
        {
            return false;
        }
        if (!mitDurchsicht)
        {
            _ohne.Dazu(abstandMs);
            _vorigesMit = false;
            return false;
        }
        var zaehlt = _vorigesMit && !_ersteNachWechsel;
        _vorigesMit = true;
        _ersteNachWechsel = false;
        if (zaehlt)
        {
            _je[Aktuell].Dazu(abstandMs);
        }
        _aufWegMs += abstandMs;
        if (!_wechseln || _aufWegMs < WechselS * 1000)
        {
            return false;
        }
        _aufWegMs = 0;
        Aktuell = (Aktuell + 1) % Wege.Count;
        _wechsel++;
        _ersteNachWechsel = true;
        return true;
    }

    private static string Werte(Zahlen z) => z.N == 0 || z.SummeMs <= 0
        ? "noch kein Bild"
        : string.Create(CultureInfo.InvariantCulture,
            $"{z.N} Bilder in {z.SummeMs / 1000:0.0} s, {z.N * 1000 / z.SummeMs:0.0} B/s, Mitte {z.Anteil(0.5):0.0} ms, 95 % {z.Anteil(0.95):0.0} ms");

    /// <summary>
    /// Zeilen fuer den Bericht: eine Kopfzeile, je Weg eine eigene Zeile und eine Zeile ohne Durchsicht. Leer, solange es kein Bild
    /// mit Durchsicht gab.
    /// </summary>
    public IReadOnlyList<string> Zeilen()
    {
        if (_je.All(z => z.N == 0))
        {
            return [];
        }
        var z = new List<string>
        {
            string.Create(CultureInfo.InvariantCulture,
                $"Durchsicht-Wege (Messung, gleiches Bild, {(_wechseln ? $"Wechsel alle {WechselS:0} s mit Durchsicht, {_wechsel} Wechsel" : "fester Weg")}, jetzt Weg {Aktuell + 1}):"),
        };
        for (var i = 0; i < Wege.Count; i++)
        {
            z.Add(string.Create(CultureInfo.InvariantCulture, $"  Weg {i + 1} ({Wege[i].Name}): {Werte(_je[i])}"));
        }
        z.Add("  ohne Durchsicht (Vergleich): " + Werte(_ohne));
        return z;
    }

    /// <summary>Mitte der Bildzeit eines Wegs (ms, 0 ohne Bild), fuer Probe und Tests.</summary>
    public double Mitte(int weg) => _je[weg].N == 0 ? 0 : _je[weg].Anteil(0.5);

    /// <summary>Bilder eines Wegs, fuer Probe und Tests.</summary>
    public long Bilder(int weg) => _je[weg].N;

    /// <summary>Weg von Hand setzen (nur Start-Test-Probe; zaehlt nicht als Wechsel, das naechste Bild zaehlt nicht).</summary>
    public void Setzen(int weg)
    {
        if (weg < 0 || weg >= Wege.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(weg));
        }
        Aktuell = weg;
        _ersteNachWechsel = true;
        _aufWegMs = 0;
    }

    /// <summary>Schalter <c>--durch-weg &lt;n&gt;</c> (1-basiert) als fester Weg (0-basiert), null ohne Schalter.</summary>
    public static int? FesterWeg(IReadOnlyList<string> args)
    {
        for (var i = 0; i + 1 < args.Count; i++)
        {
            if (args[i] == "--durch-weg")
            {
                return int.Parse(args[i + 1], CultureInfo.InvariantCulture) - 1;
            }
        }
        return null;
    }
}
