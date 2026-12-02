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
    private long _bilderGesamt;
    private long _zuSpaetGesamt;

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

    /// <summary>Wegen Waerme gerade 75 %.</summary>
    public bool Warm => An && _waermeKlein;

    /// <summary>Wegen grosser Waerme gerade hoechstens 30 Bilder.</summary>
    public bool Heiss => An && _waermeBilder;

    /// <summary>Aktuelle Ruhezeit vor dem Wechsel zurueck (Tests, Bericht).</summary>
    public double Ruhe => _ruhe;

    /// <summary>Alle Umschaltungen dieser Sitzung (Zeit in Sekunden seit Beginn, Grund), hoechstens 50, die aeltesten fallen weg.</summary>
    public IReadOnlyList<string> Wechsel => _wechsel;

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
    public void Bild(double jetzt, double abstandMs, double sollMs)
    {
        if (!An || sollMs <= 0)
        {
            return;
        }
        _bilderGesamt++;
        if (abstandMs > sollMs * ZuSpaetAb)
        {
            _zuSpaetGesamt++;
            _zuSpaet++;
            _letztesZuSpaet = jetzt;
            if (!_last && _zuSpaet >= LastBilder && jetzt - _lastWechsel >= MindestSekunden)
            {
                _last = true;
                if (jetzt - _zurueckUm < RueckfallSekunden)
                {
                    _ruhe = Math.Min(_ruhe * 2, RuheHoechstens);
                }
                _lastWechsel = jetzt;
                Merken(jetzt, string.Create(CultureInfo.InvariantCulture, $"Last ({_zuSpaet} Bilder zu spät): Auflösung 75 %"));
            }
            return;
        }
        _zuSpaet = 0;
        if (_last && jetzt - _lastWechsel >= MindestSekunden && jetzt - _letztesZuSpaet >= _ruhe)
        {
            _last = false;
            _lastWechsel = jetzt;
            _zurueckUm = jetzt;
            Merken(jetzt, "Last vorbei: Auflösung wie die Stufe");
        }
    }

    /// <summary>Alles zuruecksetzen (Schalter aus, neue Stadt); die Liste der Wechsel bleibt.</summary>
    public void Zuruecksetzen()
    {
        _last = false;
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
            $"Anpassung an Wärme und Last: an; jetzt {(Last || Warm ? "75 %" : "wie die Stufe")}{(Heiss ? ", höchstens 30 Bilder" : "")}; Wärmestatus {waerme}; Takt-Treue {_bilderGesamt - _zuSpaetGesamt} von {_bilderGesamt} Bildern im Takt; Wechsel {_wechsel.Count}");
        return _wechsel.Count > 0 ? text + " (" + string.Join("; ", _wechsel.TakeLast(5)) + ")" : text;
    }

    private void Merken(double jetzt, string grund)
    {
        if (_wechsel.Count >= 50)
        {
            _wechsel.RemoveAt(0);
        }
        _wechsel.Add(string.Create(CultureInfo.InvariantCulture, $"{jetzt:0.0} s {grund}"));
    }
}
