namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Patch A 1.20.2 (Weisung P12-451 Punkt 1, 2 und 5, Nachtrag P12-452): Bildbremse und Zeitschritt zaehlen ganze Takte des
/// Bildschirms (Android: Takt-Rueckruf des Choreographers), nicht mehr Zeit. So laeuft ein Bild auf dem Geraet ab (gelesen in
/// Avalonia 12.1.4): Das Spiel zeichnet, sobald es ein Bild anfordert und der Bildschirm das vorige Bild uebernommen hat; gezeigt
/// wird es zum naechsten Takt. Bis A 1.20.1 forderte die Bremse das Bild nach einer Wartezeit ab dem Beginn des letzten Bilds
/// an. Da dieser Beginn selbst wandert, kam das Bild bei 30 FPS mal nach einem, mal nach zwei Takten (16,7 und 33,3 ms, rund
/// 40 Bilder je Sekunde, so im Bericht vom 28.11. 13:25), bei 60 FPS verpasste es ab und zu einen Takt (Wecker zu spaet).
/// Jetzt:
/// <list type="bullet">
/// <item>Ist jedes Takt ein Bild (60 FPS bei 60 Hz), fordert die Bremse sofort an; den Takt haelt der Bildschirm selbst.</item>
/// <item>Sonst (30 FPS bei 60 Hz = jedes 2. Takt) fordert sie genau im Takt-Rueckruf an, wenn seit dem letzten Bild die
/// Zahl der Takte erreicht ist; das Bild erscheint dann immer zum folgenden Takt, alle Bilder gleich weit auseinander.</item>
/// <item>Der Zeitschritt fuer Gehen, Kamera und Verkehr ist die Zahl der Takte zwischen zwei Bildern mal die Taktdauer, also
/// genau die Zeit zwischen zwei gezeigten Bildern (bis A 1.20.1 die gerundete gemessene Zeit zwischen zwei Zeichenbeginnen,
/// die um bis zu einen Takt danebenlag: die Figur ging mal doppelt, mal gar nicht weit).</item>
/// </list>
/// Alle Zeiten in Sekunden auf derselben Uhr (am Geraet <c>Stopwatch</c>). Ohne Takt-Rueckruf (PC) wird diese Klasse nicht benutzt.
/// </summary>
public sealed class Taktzaehler
{
    /// <summary>Kommt so lange kein Takt-Rueckruf (in Takten), fordert die Bremse trotzdem an (Sicherung, z. B. Rueckruf gestoppt).</summary>
    public const int NotfallNachTakten = 3;

    private double _takt = 1.0 / 60;
    private double _letzterTakt = double.NaN;
    private long _taktNummer;
    private long _bildTakt = long.MinValue;
    private long _angefordertTakt = long.MinValue;

    /// <summary>Takte je Bild (1 = jedes Takt ein Bild).</summary>
    public int TakteJeBild { get; private set; } = 1;

    /// <summary>Taktdauer in Sekunden.</summary>
    public double Takt => _takt;

    /// <summary>Ein Bild ist gewuenscht, wartet aber noch auf seinen Takt.</summary>
    public bool Wartet { get; private set; }

    /// <summary>Zeitpunkt (Sekunden) des letzten Takt-Rueckrufs, NaN = noch keiner.</summary>
    public double LetzterTakt => _letzterTakt;

    /// <summary>Zahl der Takte zwischen den letzten zwei Bildern (0 = noch kein zweites Bild).</summary>
    public long TakteZuletzt { get; private set; }

    /// <summary>
    /// Takte je Bild fuer <paramref name="bilder"/> Bilder je Sekunde hoechstens (0 oder weniger = ohne Bremse) bei
    /// <paramref name="hertz"/> Hz: so viele ganze Takte, dass nie mehr Bilder kommen als gewaehlt (60 Hz: 60 FPS = 1, 30 FPS = 2,
    /// 45 FPS = 2; 120 Hz: 60 FPS = 2, 30 FPS = 4).
    /// </summary>
    public static int Takte(int bilder, double hertz)
    {
        if (bilder <= 0 || hertz <= 0)
        {
            return 1;
        }
        return Math.Max(1, (int)Math.Ceiling((hertz / bilder) - 1e-6));
    }

    /// <summary>Bremse und Takt des Bildschirms setzen (bei jedem Bild, die Wahl kann sich aendern).</summary>
    public void Setzen(int bilder, double hertz)
    {
        if (hertz > 0)
        {
            _takt = 1.0 / hertz;
        }
        TakteJeBild = Takte(bilder, hertz);
    }

    /// <summary>
    /// Takt-Rueckruf des Systems: <paramref name="zeit"/> = Zeitpunkt des Takts (Sekunden). true = jetzt das gewuenschte Bild
    /// anfordern (es erscheint zum naechsten Takt). Kommt ein Rueckruf spaet (Faden belegt), zaehlen die ausgelassenen Takte mit.
    /// </summary>
    public bool Takten(double zeit)
    {
        if (double.IsNaN(_letzterTakt))
        {
            _taktNummer = 0;
        }
        else
        {
            var takte = (long)Math.Round((zeit - _letzterTakt) / _takt);
            if (takte <= 0)
            {
                return false;
            }
            _taktNummer += takte;
        }
        _letzterTakt = zeit;
        if (Wartet && Faellig(_taktNummer))
        {
            Wartet = false;
            _angefordertTakt = _taktNummer;
            return true;
        }
        return false;
    }

    /// <summary>Nummer des letzten Takts vor <paramref name="zeit"/> (auf dem Raster der Takt-Rueckrufe).</summary>
    public long TaktBei(double zeit)
    {
        if (double.IsNaN(_letzterTakt))
        {
            return 0;
        }
        return _taktNummer + (long)Math.Floor((zeit - _letzterTakt) / _takt);
    }

    private bool Faellig(long takt) => _bildTakt == long.MinValue || takt - _bildTakt >= TakteJeBild;

    /// <summary>
    /// Ein Bild wird gewuenscht (Ende des Zeichnens, Eingabe, Ansage): true = sofort anfordern; false = es wartet auf seinen
    /// Takt (<see cref="Takten"/> fordert es an).
    /// </summary>
    public bool Anfordern(double jetzt)
    {
        if (TakteJeBild <= 1 || double.IsNaN(_letzterTakt))
        {
            Wartet = false;
            return true;
        }
        var takt = TaktBei(jetzt);
        if (_angefordertTakt != long.MinValue && _angefordertTakt > _bildTakt)
        {
            // schon angefordert, das Bild kommt gleich
            return false;
        }
        if (Faellig(takt))
        {
            Wartet = false;
            _angefordertTakt = takt;
            return true;
        }
        Wartet = true;
        return false;
    }

    /// <summary>
    /// Sicherung: seit <see cref="NotfallNachTakten"/> Takten kein Rueckruf, das Bild wartet noch: true = jetzt anfordern.
    /// </summary>
    public bool Notfall(double jetzt)
    {
        if (!Wartet || (!double.IsNaN(_letzterTakt) && jetzt - _letzterTakt < NotfallNachTakten * _takt))
        {
            return false;
        }
        Wartet = false;
        _angefordertTakt = TaktBei(jetzt);
        return true;
    }

    private long _gezeigtTakt = long.MinValue;

    /// <summary>
    /// Ein Bild beginnt (Zeichnen) um <paramref name="beginn"/>: Zeitschritt in Sekunden = Takte vom gezeigten Bild davor bis zu
    /// dem Takt, zu dem dieses Bild gezeigt wird, mal Taktdauer (mindestens ein Takt; 0 beim ersten Bild). Gezeigt wird es zum
    /// ersten Takt nach dem Ende des Zeichnens (geschaetzt mit <paramref name="dauer"/> = Dauer des Zeichnens zuletzt). Wann das
    /// Bild davor wirklich gezeigt wurde, sagt <paramref name="gezeigtVorher"/> (Zeitpunkt des Pufferwechsels, NaN = unbekannt,
    /// dann die Schaetzung); so wird eine falsche Schaetzung beim naechsten Bild wieder ausgeglichen.
    /// </summary>
    public double Bild(double beginn, double dauer = 0, double gezeigtVorher = double.NaN)
    {
        _bildTakt = TaktBei(beginn);
        var gezeigt = TaktBei(beginn + Math.Max(0, dauer)) + 1;
        if (!double.IsNaN(gezeigtVorher) && _gezeigtTakt != long.MinValue)
        {
            _gezeigtTakt = TaktBei(gezeigtVorher);
        }
        var vorher = _gezeigtTakt;
        _gezeigtTakt = gezeigt;
        if (vorher == long.MinValue)
        {
            TakteZuletzt = 0;
            return 0;
        }
        TakteZuletzt = Math.Max(1, gezeigt - vorher);
        return TakteZuletzt * _takt;
    }

    /// <summary>Wie weit (ms) nach seinem Takt liegt <paramref name="zeit"/> (Bericht); NaN ohne Takt.</summary>
    public double NachTaktMs(double zeit)
    {
        if (double.IsNaN(_letzterTakt))
        {
            return double.NaN;
        }
        var seit = zeit - _letzterTakt;
        return (seit - (Math.Floor(seit / _takt) * _takt)) * 1000;
    }
}
