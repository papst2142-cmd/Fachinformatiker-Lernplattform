using System.Globalization;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.66.1 (Weisung GU-29 Punkt 1, Nico 19.12.2026 13:27 MEZ "Erst Messung in A 1.66.1": ein Lenovo-Test soll alles liefern).
/// Mess-Fassung der Durchsicht: im echten Spiel wechselt die Zeichenart der durchsichtigen Hausteile ("Weg") reihum, immer im Kreis.
/// <list type="bullet">
/// <item>Vorpass an/aus: Zeile <c>DurchRaster.Vorpass</c> im Programm der Durchsicht-Variante (Godot zeichnet dann zuerst nur die
/// Tiefe). Nur auf Geraeten, auf denen Godot den Vorpass sonst abschaltet (Mali, Adreno, PowerVR, Apple); am PC laeuft er immer.</item>
/// <item>Haus zuerst/normal: durchsichtiges Haus vor allen undurchsichtigen Flaechen zeichnen (<c>DurchRaster.Rang</c>) oder in der
/// normalen Reihenfolge (Rang 0, wie bis A 1.59.0). Die Gitter-Wege sind bildgleich (Pixelvergleich, <c>bilderprobe.sh durchwege</c>).</item>
/// <item>A 1.67.0 (Weisung GU-45f, Nico 21.12.2026 17:40 MEZ "das A nehmen"): letzter Weg "Guckloch" (<c>DurchRaster.LochBlock</c>):
/// nur ein Kreis fester Bildgroesse um die Figur ist durchsichtig, ohne Vorpass-Zeile, Haus zuerst. Er sieht anders aus als das
/// Gitter; Vorgabe-Weg bleibt bis zu Nicos Zahlen das Gitter (Weg 1).</item>
/// </list>
/// A 1.67.0 (Weisung GU-45h, Nico 21.12.2026 18:37 MEZ: "Eine Sekunde ist schon sehr schnell ... Ich gehe ja sowieso zum Gebaeude
/// hin, gucke da hin, warte ... guck wieder weg"): ein Weg je Durchsicht-ABSCHNITT. Waehrend eine Durchsicht laeuft, bleibt ihr Weg
/// fest; endet sie, gilt ab dem naechsten Abschnitt der naechste Weg (so zeichnet schon das erste Bild des Abschnitts mit ihm). Je
/// Weg getrennt: Beginn (erste <see cref="BeginnS"/> s des Abschnitts, Einbruch), Dauer (danach), Ende (erste <see cref="EndeS"/> s
/// nach dem Abschnitt ohne Durchsicht, Erholung) und die Erholungszeit bis die Bilder wieder normal sind (<see cref="NormalFaktor"/>
/// x Mitte ohne Durchsicht, <see cref="NormalBilder"/> Bilder in Folge). Weisung GU-45e: je Bild die Klasse des Bildanteils des
/// Hauses (<see cref="KlassenGrenzen"/>); neben Mitte und 95 % Mittel und Streuung von Bildabstand, GPU- und CPU-Zeit (Godots
/// Messung der Zeichenzeit ohne Takt-Rundung, laeuft im Spiel ohnehin). Die ersten <see cref="Ruhe"/> Bilder eines Abschnitts zaehlen
/// nur zum Beginn, nicht zur Dauer. Weg 1 ist immer der Weg ohne Messung. Der Start-Test und die Bilderprobe wechseln nicht (fester
/// Weg, Schalter <c>--durch-weg &lt;n&gt;</c>). Reine Logik ohne Godot, je Bild keine Speicheranforderung.
/// </summary>
public sealed class DurchWege
{
    /// <summary>Sekunden ab Beginn eines Abschnitts, die als "Beginn" (Einbruch) zaehlen.</summary>
    public const double BeginnS = 2;

    /// <summary>Sekunden nach dem Ende eines Abschnitts, die als "Ende" (Erholung) zaehlen und nicht als ohne Durchsicht.</summary>
    public const double EndeS = 3;

    /// <summary>Erholung: Bildabstand hoechstens dieser Faktor mal Mitte ohne Durchsicht ...</summary>
    public const double NormalFaktor = 1.25;

    /// <summary>... in so vielen Bildern in Folge.</summary>
    public const int NormalBilder = 5;

    /// <summary>Hoechstens so lange (s) wird nach dem Ende auf die Erholung gewartet (sonst "nicht erholt").</summary>
    public const double ErholungBisS = 15;

    /// <summary>
    /// A 1.67.8 (Weisung GU-45bo Punkt 2, Meldung GU-95 Befund B1): Sekunden VOR einem Abschnitt, die als "Vorher" (gleicher Ort ohne
    /// Durchsicht) zaehlen. Der Vergleich "ohne Durchsicht" sammelt Bilder an allen anderen Orten (Lenovo A 1.67.7: CPU ohne 9,4 ms,
    /// direkt nach der Durchsicht am gleichen Ort schon 11,8-12,6 ms); vorher/nachher vergleichen am selben Ort.
    /// </summary>
    public const double VorherS = 3;

    /// <summary>Platz des Rings der letzten Bilder ohne Durchsicht (fest, keine Speicheranforderung je Bild; 3 s bei 120 Hz = 360).</summary>
    public const int VorherPlatz = 512;

    /// <summary>Bilder am Anfang eines Abschnitts, die nicht zur Dauer zaehlen (Umschalten wirkt im Bild danach, GPU-Zeit ein Bild spaeter).</summary>
    public const int Ruhe = 3;

    /// <summary>Haeufigkeit der Bildzeiten in Schritten von 0,1 ms bis 1000 ms (alles darueber zaehlt als 1000 ms).</summary>
    public const double Schritt = 0.1, Bis = 1000;

    /// <summary>Grenzen der Klassen des Bildanteils (Anteil des durchsichtigen Hauses an der Bildflaeche): unter 15 %, 15-35 %,
    /// 35-60 %, ab 60 %.</summary>
    public static readonly double[] KlassenGrenzen = [0.15, 0.35, 0.60];

    /// <summary>Namen der Klassen im Bericht.</summary>
    public static readonly string[] KlassenNamen = ["Bildanteil unter 15 %", "Bildanteil 15-35 %", "Bildanteil 35-60 %", "Bildanteil ab 60 %"];

    /// <summary>Ein Weg: Name (Bericht und Anzeige, fuer Nico ohne Kuerzel), Vorpass-Zeile im Programm, Haus zuerst, Guckloch.</summary>
    public readonly record struct Weg(string Name, bool Vorpass, bool RangVorn, bool Loch = false);

    /// <summary>Wege auf einem Geraet mit Vorpass der Durchsicht (erster = heutiger Weg).</summary>
    public static readonly Weg[] MitVorpass =
    [
        new("Gitter, Vorpass an, Haus zuerst", true, true),
        new("Gitter, Vorpass an, Haus normal", true, false),
        new("Gitter, Vorpass aus, Haus zuerst", false, true),
        new("Gitter, Vorpass aus, Haus normal", false, false),
        new("Guckloch", false, true, true),
    ];

    /// <summary>Wege auf allen anderen Geraeten (Godot macht den Vorpass dort selbst; erster = heutiger Weg).</summary>
    public static readonly Weg[] OhneVorpass =
    [
        new("Gitter, Haus zuerst", false, true),
        new("Gitter, Haus normal", false, false),
        new("Guckloch", false, true, true),
    ];

    /// <summary>Summen fuer Mittel und Streuung eines Werts.</summary>
    private struct Summe
    {
        public double S, Q;

        public void Dazu(double v)
        {
            S += v;
            Q += v * v;
        }

        public readonly (double Mittel, double Streuung) Werte(long n)
        {
            var m = S / n;
            return (m, Math.Sqrt(Math.Max(0, Q / n - m * m)));
        }
    }

    /// <summary>Zahlen einer Gruppe (Weg, Weg und Klasse, ohne Durchsicht).</summary>
    private sealed class Zahlen(bool haeufigkeit)
    {
        public readonly long[]? Fach = haeufigkeit ? new long[(int)(Bis / Schritt) + 1] : null;
        public long N;
        public Summe Abstand, Gpu, Cpu, Aufrufe;

        public void Dazu(double ms, double gpu, double cpu, double aufrufe = 0)
        {
            if (Fach is not null)
            {
                Fach[(int)Math.Min(Math.Round(ms / Schritt), Fach.Length - 1)]++;
            }
            N++;
            Abstand.Dazu(ms);
            Gpu.Dazu(gpu);
            Cpu.Dazu(cpu);
            Aufrufe.Dazu(aufrufe);
        }

        public double Anteil(double anteil)
        {
            var ziel = Math.Max(1, (long)Math.Ceiling(N * anteil));
            long summe = 0;
            for (var i = 0; i < Fach!.Length; i++)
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

    private readonly Zahlen[] _dauer, _beginn, _ende, _vorher;

    /// <summary>Ring der letzten Bilder ohne Durchsicht: Abstand, GPU, CPU, Aufrufe (fuer "Vorher").</summary>
    private readonly double[] _ringAbstand = new double[VorherPlatz], _ringGpu = new double[VorherPlatz], _ringCpu = new double[VorherPlatz], _ringAufrufe = new double[VorherPlatz];
    private int _ringNeu, _ringZahl;
    private readonly Zahlen[,] _jeKlasse;
    private readonly int[] _abschnitte, _erholt, _nichtErholt;
    private readonly double[] _erholungSumme, _erholungMax;
    private readonly Zahlen _ohne = new(true);
    private readonly bool _wechseln;
    private bool _mit;
    private double _imAbschnittMs, _nachEndeMs = -1, _erholungMs, _erholGrenze;
    private int _imAbschnittBilder, _normalInFolge, _endeWeg;
    private int _wechsel;

    /// <param name="vorpassGeraet">Geraet mit Vorpass der Durchsicht (<c>DurchRaster.VorpassNoetig</c>): fuenf Wege, sonst drei.</param>
    /// <param name="fest">Fester Weg (0-basiert, kein Wechsel) oder null (naechster Weg je Durchsicht-Abschnitt).</param>
    public DurchWege(bool vorpassGeraet, int? fest)
    {
        Wege = vorpassGeraet ? MitVorpass : OhneVorpass;
        if (fest is { } f && (f < 0 || f >= Wege.Count))
        {
            throw new ArgumentOutOfRangeException(nameof(fest), f, "Weg unbekannt (es gibt " + Wege.Count + ")");
        }
        Aktuell = fest ?? 0;
        _wechseln = fest is null;
        _dauer = [.. Wege.Select(_ => new Zahlen(true))];
        _beginn = [.. Wege.Select(_ => new Zahlen(false))];
        _ende = [.. Wege.Select(_ => new Zahlen(false))];
        _vorher = [.. Wege.Select(_ => new Zahlen(false))];
        _abschnitte = new int[Wege.Count];
        _erholt = new int[Wege.Count];
        _nichtErholt = new int[Wege.Count];
        _erholungSumme = new double[Wege.Count];
        _erholungMax = new double[Wege.Count];
        _jeKlasse = new Zahlen[Wege.Count, KlassenNamen.Length];
        for (var w = 0; w < Wege.Count; w++)
        {
            for (var k = 0; k < KlassenNamen.Length; k++)
            {
                _jeKlasse[w, k] = new Zahlen(false);
            }
        }
    }

    /// <summary>Alle Wege dieses Geraets.</summary>
    public IReadOnlyList<Weg> Wege { get; }

    /// <summary>Nummer (0-basiert) des Wegs, der jetzt gilt (bzw. im naechsten Abschnitt gilt).</summary>
    public int Aktuell { get; private set; }

    /// <summary>Der Weg, der jetzt gilt.</summary>
    public Weg Jetzt => Wege[Aktuell];

    /// <summary>Zahl der Wechsel seit dem Start.</summary>
    public int Wechsel => _wechsel;

    /// <summary>Laeuft gerade ein Abschnitt mit Durchsicht?</summary>
    public bool Mit => _mit;

    /// <summary>Wechselt die Mess-Fassung (kein fester Weg)? Nur dann gibt es die Anzeige im Bild.</summary>
    public bool Wechselnd => _wechseln;

    /// <summary>Klasse (0-basiert) eines Bildanteils (0 bis 1).</summary>
    public static int Klasse(double anteil)
    {
        var k = 0;
        while (k < KlassenGrenzen.Length && anteil >= KlassenGrenzen[k])
        {
            k++;
        }
        return k;
    }

    /// <summary>
    /// Ein Bild: Abstand zum vorigen Bild (ms), ob in diesem Bild ein Haus durchsichtig war, GPU- und CPU-Zeit (ms, Godots Messung)
    /// und Bildanteil des durchsichtigen Hauses. Gibt true zurueck, wenn sich Durchsicht an/aus oder der Weg geaendert hat (fuer
    /// Anzeige und Ereignis; der neue Weg gilt ab dem naechsten Abschnitt).
    /// </summary>
    public bool Bild(double abstandMs, bool mitDurchsicht, double gpuMs = 0, double cpuMs = 0, double anteil = 0, double aufrufe = 0)
    {
        if (abstandMs <= 0)
        {
            return false;
        }
        if (mitDurchsicht)
        {
            var neu = !_mit;
            if (neu)
            {
                // ein neuer Abschnitt beginnt mit dem Weg, der jetzt gilt; eine laufende Erholung des vorigen endet ohne Wert
                ErholungAbbrechen();
                _mit = true;
                (_imAbschnittMs, _imAbschnittBilder) = (0, 0);
                _abschnitte[Aktuell]++;
                VorherUebernehmen(_vorher[Aktuell]);
            }
            _imAbschnittMs += abstandMs;
            _imAbschnittBilder++;
            if (_imAbschnittMs <= BeginnS * 1000 || _imAbschnittBilder <= Ruhe)
            {
                _beginn[Aktuell].Dazu(abstandMs, gpuMs, cpuMs, aufrufe);
            }
            else
            {
                _dauer[Aktuell].Dazu(abstandMs, gpuMs, cpuMs, aufrufe);
                _jeKlasse[Aktuell, Klasse(anteil)].Dazu(abstandMs, gpuMs, cpuMs, aufrufe);
            }
            return neu;
        }
        var ende = _mit;
        if (ende)
        {
            // Abschnitt zu Ende: Erholung des Wegs messen, naechster Abschnitt mit dem naechsten Weg
            _mit = false;
            (_nachEndeMs, _erholungMs, _normalInFolge, _endeWeg) = (0, -1, 0, Aktuell);
            // einmal je Ende (die Haeufigkeit ist gross): normal = hoechstens NormalFaktor x Mitte ohne Durchsicht bisher
            _erholGrenze = _ohne.N > 0 ? _ohne.Anteil(0.5) * NormalFaktor : double.MaxValue;
            if (_wechseln)
            {
                Aktuell = (Aktuell + 1) % Wege.Count;
                _wechsel++;
            }
        }
        RingDazu(abstandMs, gpuMs, cpuMs, aufrufe);
        if (_nachEndeMs >= 0)
        {
            _nachEndeMs += abstandMs;
            if (_nachEndeMs <= EndeS * 1000)
            {
                _ende[_endeWeg].Dazu(abstandMs, gpuMs, cpuMs, aufrufe);
            }
            else if (_erholungMs >= 0)
            {
                // Erholung schon festgestellt und Ende-Zeit vorbei: wieder normale Bilder
                _nachEndeMs = -1;
            }
            if (_erholungMs < 0)
            {
                _normalInFolge = abstandMs <= _erholGrenze ? _normalInFolge + 1 : 0;
                if (_normalInFolge >= NormalBilder)
                {
                    _erholungMs = _nachEndeMs;
                    _erholt[_endeWeg]++;
                    _erholungSumme[_endeWeg] += _erholungMs;
                    _erholungMax[_endeWeg] = Math.Max(_erholungMax[_endeWeg], _erholungMs);
                }
                else if (_nachEndeMs > ErholungBisS * 1000)
                {
                    _nichtErholt[_endeWeg]++;
                    _nachEndeMs = -1;
                }
            }
            if (_nachEndeMs >= 0 && _nachEndeMs <= EndeS * 1000)
            {
                return ende;
            }
        }
        _ohne.Dazu(abstandMs, gpuMs, cpuMs, aufrufe);
        return ende;
    }

    private long _uebersLetzt = -1, _uebersOhne;
    private long[]? _uebers;

    /// <summary>
    /// Patch 2a (Weisung GU-45aw "Fuer 2a besonders"): Godots Zaehler der Shader-Uebersetzungen (<c>Monitore.Uebersetzungen</c>),
    /// nur gelesen, wenn <see cref="Bild"/> true lieferte (Durchsicht an oder aus, nie je Bild). Der Zuwachs seit dem letzten Aufruf
    /// gehoert zu dem, was davor lief: beim Beginn einer Durchsicht zu "ohne", bei ihrem Ende zum Weg, der gerade endete.
    /// </summary>
    public void Uebersetzungen(long zaehler)
    {
        _uebers ??= new long[Wege.Count];
        if (_uebersLetzt >= 0)
        {
            var zuwachs = Math.Max(0, zaehler - _uebersLetzt);
            if (_mit)
            {
                _uebersOhne += zuwachs;
            }
            else
            {
                _uebers[_endeWeg] += zuwachs;
            }
        }
        _uebersLetzt = zaehler;
    }

    /// <summary>Neue Shader-Uebersetzungen waehrend der Abschnitte dieses Wegs (Zuwachs, siehe <see cref="Uebersetzungen"/>).</summary>
    public long UebersetzungenWeg(int weg) => _uebers?[weg] ?? 0;

    /// <summary>Neue Shader-Uebersetzungen ohne Durchsicht (Zuwachs, siehe <see cref="Uebersetzungen"/>).</summary>
    public long UebersetzungenOhne => _uebersOhne;

    /// <summary>Ein Bild ohne Durchsicht in den Ring (ueberschreibt das aelteste).</summary>
    private void RingDazu(double abstandMs, double gpuMs, double cpuMs, double aufrufe)
    {
        _ringNeu = (_ringNeu + 1) % VorherPlatz;
        (_ringAbstand[_ringNeu], _ringGpu[_ringNeu], _ringCpu[_ringNeu], _ringAufrufe[_ringNeu]) = (abstandMs, gpuMs, cpuMs, aufrufe);
        _ringZahl = Math.Min(_ringZahl + 1, VorherPlatz);
    }

    /// <summary>Beim Beginn eines Abschnitts: die Bilder der letzten <see cref="VorherS"/> s ohne Durchsicht (vom neuesten zurueck) zu
    /// "Vorher"; danach ist der Ring leer (ein Bild zaehlt nur zu einem Abschnitt).</summary>
    private void VorherUebernehmen(Zahlen z)
    {
        var summe = 0.0;
        for (var n = 0; n < _ringZahl; n++)
        {
            var i = (_ringNeu - n + VorherPlatz) % VorherPlatz;
            summe += _ringAbstand[i];
            if (summe > VorherS * 1000)
            {
                break;
            }
            z.Dazu(_ringAbstand[i], _ringGpu[i], _ringCpu[i], _ringAufrufe[i]);
        }
        _ringZahl = 0;
    }

    private void ErholungAbbrechen()
    {
        _nachEndeMs = -1;
    }

    private static string Streu(Zahlen z)
    {
        var (am, astr) = z.Abstand.Werte(z.N);
        var (gm, gs) = z.Gpu.Werte(z.N);
        var (cm, cs) = z.Cpu.Werte(z.N);
        var (rm, rs) = z.Aufrufe.Werte(z.N);
        return string.Create(CultureInfo.InvariantCulture,
            $"Abstand Mittel {am:0.0} ms (Streuung {astr:0.0}), GPU Mittel {gm:0.00} ms (Streuung {gs:0.00}), CPU Mittel {cm:0.00} ms (Streuung {cs:0.00}), Aufrufe Mittel {rm:0.0} (Streuung {rs:0.0})");
    }

    private static string Kurz(Zahlen z) => z.N == 0 ? "kein Bild" : string.Create(CultureInfo.InvariantCulture, $"{z.N} Bilder, ") + Streu(z);

    private static string Werte(Zahlen z) => z.N == 0 || z.Abstand.S <= 0
        ? "noch kein Bild"
        : string.Create(CultureInfo.InvariantCulture,
            $"{z.N} Bilder in {z.Abstand.S / 1000:0.0} s, {z.N * 1000 / z.Abstand.S:0.0} B/s, Mitte {z.Anteil(0.5):0.0} ms, 95 % {z.Anteil(0.95):0.0} ms, ") + Streu(z);

    /// <summary>
    /// Zeilen fuer den Bericht: Kopfzeile; je Weg eine Zeile (Abschnitte, Dauer), darunter Beginn, Ende, Erholung und je Klasse des
    /// Bildanteils mit Bildern eine Zeile; zuletzt ohne Durchsicht. Leer, solange es keinen Abschnitt mit Durchsicht gab.
    /// </summary>
    public IReadOnlyList<string> Zeilen()
    {
        if (_abschnitte.All(a => a == 0))
        {
            return [];
        }
        var inv = CultureInfo.InvariantCulture;
        var z = new List<string>
        {
            string.Create(inv,
                $"Durchsicht-Wege (Messung, {(_wechseln ? $"naechster Weg je Durchsicht-Abschnitt, {_wechsel} Wechsel" : "fester Weg")}, jetzt Weg {Aktuell + 1}; Beginn = erste {BeginnS:0} s, Ende = erste {EndeS:0} s danach, erholt = {NormalBilder} Bilder in Folge hoechstens {NormalFaktor:0.00} x Mitte ohne):"),
        };
        for (var i = 0; i < Wege.Count; i++)
        {
            z.Add(string.Create(inv, $"  Weg {i + 1} ({Wege[i].Name}): {_abschnitte[i]} Abschnitte, Dauer {Werte(_dauer[i])}, neue Shader-Uebersetzungen {UebersetzungenWeg(i)}"));
            z.Add(string.Create(inv, $"    Vorher (gleicher Ort, letzte {VorherS:0} s ohne Durchsicht): ") + Kurz(_vorher[i]));
            z.Add("    Beginn (Einbruch): " + Kurz(_beginn[i]));
            z.Add("    Ende (Erholung): " + Kurz(_ende[i]));
            z.Add(string.Create(inv, $"    Erholung bis normal: {_erholt[i]} mal, ")
                + (_erholt[i] > 0 ? string.Create(inv, $"Mittel {_erholungSumme[i] / _erholt[i] / 1000:0.00} s, hoechstens {_erholungMax[i] / 1000:0.00} s") : "kein Wert")
                + string.Create(inv, $", nicht erholt in {ErholungBisS:0} s: {_nichtErholt[i]} mal"));
            for (var k = 0; k < KlassenNamen.Length; k++)
            {
                var zk = _jeKlasse[i, k];
                if (zk.N > 0)
                {
                    z.Add(string.Create(inv, $"    {KlassenNamen[k]}: ") + Kurz(zk));
                }
            }
        }
        z.Add("  ohne Durchsicht (Vergleich): " + Werte(_ohne) + string.Create(inv, $", neue Shader-Uebersetzungen {_uebersOhne}"));
        return z;
    }

    /// <summary>
    /// A 1.67.0 (Weisung GU-45h Punkt 2, nur Mess-Fassung, kommt im naechsten Patch wieder raus): Text der Anzeige oben im Bild, fuer
    /// Nico ohne Kuerzel. Mit Durchsicht der Weg, der gerade misst; ohne der Weg, der beim naechsten Hinsehen kommt; dazu die
    /// aktuelle Bildrate.
    /// </summary>
    public string Anzeige(double bilderJeSekunde) => _mit
        ? string.Create(CultureInfo.InvariantCulture, $"Messung Durchsicht AN - Weg {Aktuell + 1} von {Wege.Count}: {Jetzt.Name} - {bilderJeSekunde:0} Bilder pro Sekunde")
        : string.Create(CultureInfo.InvariantCulture, $"Messung Durchsicht AUS - beim nächsten Hinsehen Weg {Aktuell + 1} von {Wege.Count}: {Jetzt.Name} - {bilderJeSekunde:0} Bilder pro Sekunde");

    /// <summary>Mitte der Bildzeit eines Wegs (Dauer, ms, 0 ohne Bild), fuer Probe und Tests.</summary>
    public double Mitte(int weg) => _dauer[weg].N == 0 ? 0 : _dauer[weg].Anteil(0.5);

    /// <summary>Bilder eines Wegs (Dauer), fuer Probe und Tests.</summary>
    public long Bilder(int weg) => _dauer[weg].N;

    /// <summary>Bilder eines Wegs in einer Klasse des Bildanteils, fuer Tests.</summary>
    public long Bilder(int weg, int klasse) => _jeKlasse[weg, klasse].N;

    /// <summary>Abschnitte eines Wegs, fuer Tests.</summary>
    public int Abschnitte(int weg) => _abschnitte[weg];

    /// <summary>Erholungen eines Wegs (Zahl, Mittel ms), fuer Tests.</summary>
    public (int Zahl, double MittelMs) Erholung(int weg) => (_erholt[weg], _erholt[weg] == 0 ? 0 : _erholungSumme[weg] / _erholt[weg]);

    /// <summary>Weg von Hand setzen (nur Start-Test-Probe; zaehlt nicht als Wechsel, beginnt einen neuen Abschnitt).</summary>
    public void Setzen(int weg)
    {
        if (weg < 0 || weg >= Wege.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(weg));
        }
        Aktuell = weg;
        _mit = false;
        ErholungAbbrechen();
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
