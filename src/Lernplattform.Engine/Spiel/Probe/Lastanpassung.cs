using System.Globalization;
using System.Text.Json.Nodes;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle Engine Grafik G1 (A 1.43.0, Weisung P12-561, Nico 3a): passt die Zeichnung der Stadt an Waerme und Last an, ohne die
/// gewaehlte Stufe zu aendern. Reine Rechnung ohne Uhr und ohne Geraet (alle Zeiten kommen als Sekunden herein), darum in Tests
/// voll pruefbar.
/// <list type="bullet">
/// <item>Waerme (Android <c>PowerManager.CurrentThermalStatus</c>): ab <see cref="WaermeAufloesung"/> („maessig“) zeichnet die
/// Stadt mit 75 %, ab <see cref="WaermeBilder"/> („schwer“) zusaetzlich hoechstens 30 Bilder je Sekunde. Kommt
/// <see cref="WaermeRuheSekunden"/> lang keine solche Meldung mehr, gilt wieder die Stufe.</item>
/// <item>Last: kommen <see cref="LastBilder"/> Bilder hintereinander spaeter als 1,5 Takte, zeichnet die Stadt mit 75 %. Zurueck
/// auf 100 % erst, wenn seit dem Wechsel mindestens <see cref="MindestSekunden"/> vergangen sind und die letzten
/// <see cref="RuheSekunden"/> kein Bild zu spaet kam. Faellt sie danach binnen <see cref="RueckfallSekunden"/> wieder auf 75 %,
/// verdoppelt sich die Ruhezeit (hoechstens <see cref="RuheHoechstens"/>), damit es nicht flackert.</item>
/// <item>Hat die Stufe schon 75 % (Niedrig), aendert sich an der Aufloesung nichts; die Bildbremse wird nie gelockert, nur enger.</item>
/// <item>Welle Ruckeln 2 (A 1.48.0, Weisung P12-585, Nico 2a): Dauerlast auch ohne 10 zu spaete Bilder am Stueck. In einem Fenster
/// von <see cref="FensterSekunden"/> sind mehr als 10 % der Bilder zu spaet oder die Grafikkarte braucht im 95-%-Wert mehr als
/// 90 % des Takts: 75 %. Reicht das <see cref="TaktStufeSekunden"/> lang nicht, zusaetzlich halber Takt. Zurueck in Stufen mit
/// derselben Ruhezeit: erst der volle Takt, dann die Aufloesung.</item>
/// <item>Welle Ruckeln 2 (A 1.48.0, Weisung P12-582 Punkt 2): Bilder mit Laden (Vorladen beim Betreten, Hochladen von Netzen,
/// Einsetzen des Spielstands) zaehlen nicht als Last: sie gehen weder als zu spaet noch als puenktlich in die Rechnung ein
/// (A9+ und S24 schalteten in A 1.43.0 bis A 1.46.0 beim Betreten auf 75 % und erst 13 s spaeter zurueck).</item>
/// </list>
/// Jede Umschaltung steht mit Zeit und Grund in <see cref="Wechsel"/> (fuer den Bericht).
/// </summary>
public sealed class Lastanpassung
{
    /// <summary>Android-Waermestatus „maessig“ (THERMAL_STATUS_MODERATE).</summary>
    public const int WaermeAufloesung = 2;

    /// <summary>Android-Waermestatus „schwer“ (THERMAL_STATUS_SEVERE).</summary>
    public const int WaermeBilder = 3;

    /// <summary>So lange ohne Waermemeldung ab „maessig“, dann wieder die Stufe.</summary>
    public const double WaermeRuheSekunden = 60;

    /// <summary>So viele zu spaete Bilder hintereinander schalten auf 75 %.</summary>
    public const int LastBilder = 10;

    /// <summary>Ein Bild gilt als zu spaet ab diesem Vielfachen des gewollten Abstands.</summary>
    public const double ZuSpaetAb = 1.5;

    /// <summary>Hoechstens alle so viele Sekunden ein Wechsel der Aufloesung wegen Last.</summary>
    public const double MindestSekunden = 2;

    /// <summary>Erste Ruhezeit ohne zu spaetes Bild vor dem Wechsel zurueck auf 100 %.</summary>
    public const double RuheSekunden = 5;

    /// <summary>Faellt die Last binnen so vieler Sekunden nach dem Wechsel zurueck wieder auf 75 %, verdoppelt sich die Ruhezeit.</summary>
    public const double RueckfallSekunden = 10;

    /// <summary>Groesste Ruhezeit.</summary>
    public const double RuheHoechstens = 60;

    /// <summary>Aufloesung bei Waerme oder Last in Prozent.</summary>
    public const int AufloesungKlein = Grafikstufen.AufloesungNiedrig;

    /// <summary>Welle Ruckeln 2 (Weisung P12-585, Nico 2a): Laenge des Fensters fuer Dauerlast.</summary>
    public const double FensterSekunden = 2;

    /// <summary>Mehr als dieser Anteil zu spaeter Bilder im Fenster = Dauerlast.</summary>
    public const double FensterAnteil = 0.10;

    /// <summary>So viele Bilder braucht das Fenster mindestens fuer ein Urteil (sonst zu wenig Grundlage).</summary>
    public const int FensterMindestBilder = 20;

    /// <summary>Zeit der Grafikkarte im 95-%-Wert ueber diesem Anteil des Takts = Dauerlast.</summary>
    public const double GpuAnteil = 0.90;

    /// <summary>So viele GPU-Zeiten braucht das Fenster mindestens.</summary>
    public const int GpuMindestBilder = 10;

    /// <summary>Reicht die kleinere Aufloesung so lange nicht, kommt der halbe Takt dazu.</summary>
    public const double TaktStufeSekunden = 5;

    /// <summary>Bilder je Sekunde hoechstens bei grosser Waerme.</summary>
    public const int BilderKlein = Grafikstufen.BilderNiedrig;

    private bool _last;
    private int _zuSpaet;
    private double _lastWechsel = double.NegativeInfinity;
    private double _letztesZuSpaet = double.NegativeInfinity;
    private double _ruhe = RuheSekunden;
    private double _zurueckUm = double.NegativeInfinity;
    private int _waerme = -1;
    private double _waermeZuletzt = double.NegativeInfinity;
    private bool _waermeKlein;
    private bool _waermeBilder;
    private readonly List<string> _wechsel = [];
    private readonly Queue<(double Zeit, bool Spaet)> _fenster = new();
    private int _fensterSpaet;
    private double _fensterBeginn = double.NegativeInfinity;
    private readonly Queue<(double Zeit, double Ms)> _gpu = new();
    private double _sollMs;
    private double _vollMs;
    private bool _halb;
    private double _halbWechsel = double.NegativeInfinity;
    private double _ueberlastSeit = double.NegativeInfinity;
    private double _letzteUeberlast = double.NegativeInfinity;
    private long _bilderGesamt;
    private long _zuSpaetGesamt;
    private long _ladenGesamt;

    /// <summary>Welle Ruckeln 2: Bilder mit Laden, die nicht als Last zaehlten (Bericht).</summary>
    public long LadenAusgenommen => _ladenGesamt;

    /// <summary>Takt-Treue dieser Sitzung: gemeldete Bilder und davon zu spaet (ueber 1,5 Takte).</summary>
    public (long Bilder, long ZuSpaet) Takttreue => (_bilderGesamt, _zuSpaetGesamt);

    /// <summary>Merker in einstellungen.json: false = Schalter „Bei Wärme oder Last automatisch anpassen“ aus (fehlt = an, Nico 2a).</summary>
    public const string Schluessel = "grafik_anpassen";

    /// <summary>Schalter aus dem Merker (fehlt oder unbekannt = an).</summary>
    public static bool Lesen(JsonObject werte) => werte[Schluessel] is not JsonValue v || !v.TryGetValue<bool>(out var b) || b;

    /// <summary>Merker setzen (nur ueber <c>Einstellungen.Aendern</c> aufrufen).</summary>
    public static void Wert(JsonObject werte, bool an) => werte[Schluessel] = an;

    private bool _an = true;

    /// <summary>Anpassung an (Schalter in den Optionen); aus = immer die Werte der Stufe, alles zurueckgesetzt.</summary>
    public bool An
    {
        get => _an;
        set
        {
            if (_an == value)
            {
                return;
            }
            _an = value;
            Zuruecksetzen();
        }
    }

    /// <summary>Wegen Last gerade 75 %.</summary>
    public bool Last => An && _last;

    /// <summary>Welle Ruckeln 2: wegen Dauerlast gerade halber Takt.</summary>
    public bool HalberTakt => An && _halb;

    /// <summary>Bilder je Sekunde beim halben Takt (Haelfte des vollen Takts, mindestens 1).</summary>
    public int HalbBilder => _vollMs > 0 ? Math.Max(1, (int)Math.Round(1000.0 / _vollMs / 2)) : 30;

    /// <summary>Wegen Waerme gerade 75 %.</summary>
    public bool Warm => An && _waermeKlein;

    /// <summary>Wegen grosser Waerme gerade hoechstens 30 Bilder.</summary>
    public bool Heiss => An && _waermeBilder;

    /// <summary>Aktuelle Ruhezeit vor dem Wechsel zurueck (Tests, Bericht).</summary>
    public double Ruhe => _ruhe;

    /// <summary>Alle Umschaltungen dieser Sitzung (Zeit in Sekunden seit Beginn, Grund), hoechstens 50, die aeltesten fallen weg.</summary>
    public IReadOnlyList<string> Wechsel => _wechsel;

    private long _wechselGesamt;

    /// <summary>
    /// A 1.67.10 (Weisung GU-45bv Punkt 1/7): Zahl aller Umschaltungen dieser Sitzung (auch die, die aus <see cref="Wechsel"/> schon
    /// herausgefallen sind); der Bericht nennt diese Zahl, nie die gekappte Laenge der Liste.
    /// </summary>
    public long WechselGesamt => _wechselGesamt;

    /// <summary>
    /// A 1.67.10 (Weisung GU-45bv Punkt 1): wird bei jeder Umschaltung einmal gerufen (Zeit in Sekunden, Grund), nie je Bild; so
    /// kann das Spiel den Wechsel mit der Zeit der Bildzeiten in den Bericht schreiben.
    /// </summary>
    public Action<double, string>? BeiWechsel { get; set; }

    /// <summary>Werte zum Zeichnen: die der Stufe, bei Waerme oder Last mit 75 % bzw. hoechstens 30 Bildern.</summary>
    public Grafikwerte Anwenden(Grafikwerte stufe)
    {
        if (!An)
        {
            return stufe;
        }
        var w = stufe;
        if ((_last || _waermeKlein) && w.Aufloesung > AufloesungKlein)
        {
            w = w with { Aufloesung = AufloesungKlein };
        }
        if (_waermeBilder && (w.BilderHoechstens <= 0 || w.BilderHoechstens > BilderKlein))
        {
            w = w with { BilderHoechstens = BilderKlein };
        }
        if (_halb && (w.BilderHoechstens <= 0 || w.BilderHoechstens > HalbBilder))
        {
            w = w with { BilderHoechstens = HalbBilder };
        }
        return w;
    }

    /// <summary>Waermestatus melden (etwa einmal je Sekunde; -1 = das Geraet meldet keinen).</summary>
    public void Waerme(double jetzt, int status)
    {
        _waerme = status;
        if (!An)
        {
            return;
        }
        if (status >= WaermeAufloesung)
        {
            _waermeZuletzt = jetzt;
            if (!_waermeKlein)
            {
                _waermeKlein = true;
                Merken(jetzt, "Wärme " + status.ToString(CultureInfo.InvariantCulture) + ": Auflösung 75 %");
            }
            if (status >= WaermeBilder && !_waermeBilder)
            {
                _waermeBilder = true;
                Merken(jetzt, "Wärme " + status.ToString(CultureInfo.InvariantCulture) + ": höchstens 30 Bilder");
            }
            return;
        }
        if ((_waermeKlein || _waermeBilder) && jetzt - _waermeZuletzt >= WaermeRuheSekunden)
        {
            _waermeKlein = false;
            _waermeBilder = false;
            Merken(jetzt, "Wärme vorbei: wieder die Stufe");
        }
    }

    /// <summary>
    /// Ein gezeigtes Bild melden: <paramref name="abstandMs"/> = Zeit seit dem vorigen Bild, <paramref name="sollMs"/> = gewollter
    /// Abstand (ein Takt bzw. 1/Bilder der Bremse). Nicht melden, wenn das Spiel ruhte (nach einer Pause kommt immer ein langes Bild).
    /// </summary>
    public void Bild(double jetzt, double abstandMs, double sollMs) => Bild(jetzt, abstandMs, sollMs, false);

    /// <summary>
    /// Wie <see cref="Bild(double, double, double)"/>; <paramref name="laden"/> = vor oder in diesem Bild wurde geladen (Welle
    /// Ruckeln 2, Weisung P12-582 Punkt 2): dann zaehlt es weder als zu spaet noch als puenktlich (die Reihe zu spaeter Bilder
    /// bleibt, wie sie war).
    /// </summary>
    public void Bild(double jetzt, double abstandMs, double sollMs, bool laden)
    {
        if (!An || sollMs <= 0)
        {
            return;
        }
        if (laden)
        {
            _ladenGesamt++;
            return;
        }
        if (!_halb)
        {
            _vollMs = sollMs;
        }
        _sollMs = sollMs;
        _bilderGesamt++;
        var spaet = abstandMs > sollMs * ZuSpaetAb;
        if (double.IsNegativeInfinity(_fensterBeginn))
        {
            _fensterBeginn = jetzt;
        }
        FensterAuffrischen(jetzt);
        _fenster.Enqueue((jetzt, spaet));
        _fensterSpaet += spaet ? 1 : 0;
        if (spaet)
        {
            _zuSpaetGesamt++;
            _zuSpaet++;
            _letztesZuSpaet = jetzt;
            if (!_last && _zuSpaet >= LastBilder && jetzt - _lastWechsel >= MindestSekunden)
            {
                LastAn(jetzt, string.Create(CultureInfo.InvariantCulture, $"Last ({_zuSpaet} Bilder zu spät): Auflösung 75 %"));
                return;
            }
        }
        else
        {
            _zuSpaet = 0;
        }
        // Welle Ruckeln 2 (A 1.48.0, Weisung P12-585, Nico 2a): Fenster von 2 s; mehr als 10 % zu spaet oder GPU im 95-%-Wert ueber
        // 90 % des Takts = Dauerlast
        // geurteilt wird erst, wenn das Fenster ganz gefuellt ist (sonst entscheiden die ersten Bilder zufaellig)
        var (grund, gpu) = jetzt - _fensterBeginn >= FensterSekunden ? FensterGrund() : (null, false);
        if (grund is not null)
        {
            _ueberlastSeit = double.IsNegativeInfinity(_ueberlastSeit) ? jetzt : _ueberlastSeit;
            if (gpu)
            {
                // zu spaete Bilder merkt sich _letztesZuSpaet schon; die Ruhezeit zaehlt auch ab der letzten GPU-Ueberlast
                _letzteUeberlast = jetzt;
            }
            if (!_last && jetzt - _lastWechsel >= MindestSekunden)
            {
                LastAn(jetzt, grund + ": Auflösung 75 %");
                return;
            }
            if (_last && !_halb && jetzt - _lastWechsel >= TaktStufeSekunden && jetzt - _ueberlastSeit >= TaktStufeSekunden)
            {
                // reicht die kleinere Aufloesung 5 s lang nicht, zusaetzlich halber Takt
                _halb = true;
                _halbWechsel = jetzt;
                FensterLeeren();
                Merken(jetzt, grund + string.Create(CultureInfo.InvariantCulture, $" nach {TaktStufeSekunden:0} s mit 75 %: höchstens {HalbBilder} Bilder"));
            }
            return;
        }
        _ueberlastSeit = double.NegativeInfinity;
        if (spaet)
        {
            return;
        }
        var ruhig = jetzt - _letztesZuSpaet >= _ruhe && jetzt - _letzteUeberlast >= _ruhe;
        if (_halb && ruhig && jetzt - _halbWechsel >= MindestSekunden)
        {
            // zurueck in Stufen: erst der volle Takt, die Aufloesung nach einer weiteren Ruhezeit
            _halb = false;
            _halbWechsel = jetzt;
            FensterLeeren();
            _zurueckUm = jetzt;
            _letzteUeberlast = jetzt;
            _letztesZuSpaet = jetzt;
            Merken(jetzt, "Last geringer: wieder voller Takt");
            return;
        }
        if (_last && !_halb && ruhig && jetzt - _lastWechsel >= MindestSekunden)
        {
            _last = false;
            _lastWechsel = jetzt;
            _zurueckUm = jetzt;
            Merken(jetzt, "Last vorbei: Auflösung wie die Stufe");
        }
    }

    private void LastAn(double jetzt, string grund)
    {
        _last = true;
        if (jetzt - _zurueckUm < RueckfallSekunden)
        {
            _ruhe = Math.Min(_ruhe * 2, RuheHoechstens);
        }
        _lastWechsel = jetzt;
        Merken(jetzt, grund);
    }

    /// <summary>
    /// Welle Ruckeln 2 (Weisung P12-585): Zeit der Grafikkarte fuer das 3D-Bild melden (kommt einige Bilder spaeter an; Geraete ohne
    /// Zeitabfrage melden nie, dann gilt nur der Anteil zu spaeter Bilder). <paramref name="laden"/> wie bei <see cref="Bild(double, double, double, bool)"/>.
    /// </summary>
    public void Gpu(double jetzt, double ms, bool laden = false)
    {
        if (!An || laden || !(ms >= 0) || !double.IsFinite(ms))
        {
            return;
        }
        FensterAuffrischen(jetzt);
        _gpu.Enqueue((jetzt, ms));
    }

    /// <summary>Grund fuer Dauerlast im Fenster (null = keine): Anteil zu spaeter Bilder oder Zeit der Grafikkarte.</summary>
    private (string? Grund, bool Gpu) FensterGrund()
    {
        if (_fenster.Count >= FensterMindestBilder && _fensterSpaet > _fenster.Count * FensterAnteil)
        {
            return (string.Create(CultureInfo.InvariantCulture, $"Last ({_fensterSpaet} von {_fenster.Count} Bildern in {FensterSekunden:0} s zu spät)"), false);
        }
        if (_gpu.Count >= GpuMindestBilder && _sollMs > 0)
        {
            var werte = _gpu.Select(g => g.Ms).Order().ToArray();
            var p95 = werte[(int)Math.Ceiling(werte.Length * 0.95) - 1];
            if (p95 > _sollMs * GpuAnteil)
            {
                return (string.Create(CultureInfo.InvariantCulture, $"Last (GPU 95 % {p95:0.0} ms bei {_sollMs:0.0} ms Takt)"), true);
            }
        }
        return (null, false);
    }

    /// <summary>Neuer Takt: die Werte des alten Takts gelten nicht mehr, geurteilt wird erst nach einem vollen neuen Fenster.</summary>
    private void FensterLeeren()
    {
        _fenster.Clear();
        _fensterSpaet = 0;
        _gpu.Clear();
        _fensterBeginn = double.NegativeInfinity;
    }

    private void FensterAuffrischen(double jetzt)
    {
        while (_fenster.Count > 0 && _fenster.Peek().Zeit < jetzt - FensterSekunden)
        {
            _fensterSpaet -= _fenster.Dequeue().Spaet ? 1 : 0;
        }
        while (_gpu.Count > 0 && _gpu.Peek().Zeit < jetzt - FensterSekunden)
        {
            _gpu.Dequeue();
        }
    }

    /// <summary>Alles zuruecksetzen (Schalter aus, neue Stadt); die Liste der Wechsel bleibt.</summary>
    public void Zuruecksetzen()
    {
        _last = false;
        _halb = false;
        _halbWechsel = double.NegativeInfinity;
        _ueberlastSeit = double.NegativeInfinity;
        _letzteUeberlast = double.NegativeInfinity;
        FensterLeeren();
        _zuSpaet = 0;
        _lastWechsel = double.NegativeInfinity;
        _letztesZuSpaet = double.NegativeInfinity;
        _ruhe = RuheSekunden;
        _zurueckUm = double.NegativeInfinity;
        _waermeKlein = false;
        _waermeBilder = false;
        _waermeZuletzt = double.NegativeInfinity;
    }

    /// <summary>Zeile fuer den Bericht.</summary>
    public string Text()
    {
        if (!An)
        {
            return "Anpassung an Wärme und Last: aus";
        }
        var waerme = _waerme < 0 ? "nicht verfügbar" : _waerme.ToString(CultureInfo.InvariantCulture);
        var text = string.Create(CultureInfo.InvariantCulture,
            $"Anpassung an Wärme und Last: an; jetzt {(Last || Warm ? "75 %" : "wie die Stufe")}{(Heiss ? ", höchstens 30 Bilder" : "")}{(HalberTakt ? ", höchstens " + HalbBilder + " Bilder (halber Takt)" : "")}; Wärmestatus {waerme}; Takt-Treue {_bilderGesamt - _zuSpaetGesamt} von {_bilderGesamt} Bildern im Takt{(_ladenGesamt > 0 ? $" (dazu {_ladenGesamt} Bilder mit Laden, zählen nicht)" : "")}; Wechsel {_wechselGesamt}");
        return _wechsel.Count > 0 ? text + (_wechselGesamt > 5 ? " (die letzten 5: " : " (") + string.Join("; ", _wechsel.TakeLast(5)) + ")" : text;
    }

    private void Merken(double jetzt, string grund)
    {
        if (_wechsel.Count >= 50)
        {
            _wechsel.RemoveAt(0);
        }
        _wechsel.Add(string.Create(CultureInfo.InvariantCulture, $"{jetzt:0.0} s {grund}"));
        _wechselGesamt++;
        BeiWechsel?.Invoke(jetzt, grund);
    }
}
