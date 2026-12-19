using System.Collections.Concurrent;

namespace Lernplattform.Core.Spiel.Ton;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L3): die Toene des Spiels ohne Oberflaeche, fuer den Godot-Teil. Gleiche Regeln wie der
/// <c>TonDienst</c> der App (Phase 8 W8, Weisungen P8-17 bis P8-24): Einzeltoene je <see cref="Tonanlass"/> (Schritt je Boden, Tuer,
/// Kasse, Melodien), Schleifen der Stadt je Bild (Grundklang je Jahreszeit, Fluss und Autos nach Naehe, innen still), Vogelrufe je
/// Jahreszeit (im Winter keine), eigene Lieder nach der Wahl „Musik an“ (innen, Stadt, ueberall). Anders als der Dienst der App ist
/// er ein Objekt mit eigener Uhr von aussen (<see cref="Pflege"/> statt eines Zeitgebers) und oeffnet das Geraet sofort (die Ausgabe
/// des Godot-Teils ist ein Puffer, kein Geraet). Der TonDienst der App bleibt bis zum Ende der alten Darstellung (A 1.67.0) und
/// danach nur fuer die Hoerprobe der Optionen.
/// </summary>
public sealed class Spielton
{
    private readonly object _sperre = new();
    private readonly Random _zufall;
    private readonly Func<ITonausgabe> _fabrik;
    private readonly Func<Dictionary<string, List<TonDaten>>> _lesen;
    private readonly Func<Stream, string, ITonStrom>? _liedOeffnen;
    private readonly Tonschalter _schalter = new();
    private readonly Dictionary<string, int> _letzte = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _autos = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> _autoLaut = new(StringComparer.Ordinal);

    private ITonausgabe? _ausgabe;
    private Dictionary<string, List<TonDaten>>? _toene;
    private TonWerte _werte = TonEinstellungen.Lesen([]);
    private Jahreszeit _jahreszeit = Jahreszeit.Sommer;
    private bool _innen;
    private Stadtlage? _lage;
    private string? _grundSchluessel;
    private int _grund;
    private int _fluss;
    private float _flussLaut = -1;
    private int _lied;
    private string? _liedStill;
    private double _naechsterRuf = -1;
    private double _letzterTakt;
    private double _jetzt;

    /// <param name="fabrik">Ausgabe (Godot: Puffer); wirft sie, bleibt der Ton still (nur gezaehlt).</param>
    /// <param name="lesen">Alle Toene je Schluessel (toene.json); nur gerufen, wenn die Ausgabe klingt.</param>
    /// <param name="lieder">Eigene Lieder (Datenordner/musik) oder null.</param>
    /// <param name="liedOeffnen">Decoder fuer eigene Lieder (null = <see cref="Tondekoder.Strom"/>).</param>
    /// <param name="schalter">Wert von <c>LERNPLATTFORM_TON</c> (aus = still, Pruefstand).</param>
    public Spielton(Func<ITonausgabe> fabrik, Func<Dictionary<string, List<TonDaten>>> lesen, EigeneLieder? lieder = null,
        Func<Stream, string, ITonStrom>? liedOeffnen = null, string? schalter = null, Random? zufall = null)
    {
        _fabrik = fabrik;
        _lesen = lesen;
        Lieder = lieder;
        _liedOeffnen = liedOeffnen;
        _zufall = zufall ?? new Random();
        Schalter = schalter;
    }

    /// <summary>Der Mischer (die Ausgabe fuellt ihren Puffer daraus).</summary>
    public Mischer Mischer { get; } = new();

    public EigeneLieder? Lieder { get; }

    private string? Schalter { get; }

    /// <summary>Anlaesse je Schluessel (Tonplan), auch still (Proben).</summary>
    public ConcurrentDictionary<string, int> Anlaesse { get; } = new(StringComparer.Ordinal);

    /// <summary>Anlaesse, die wirklich klingen wuerden (Regler ueber 0, Ton an); still nur gezaehlt.</summary>
    public ConcurrentDictionary<string, int> Gespielt { get; } = new(StringComparer.Ordinal);

    /// <summary>Zeile fuer Diagnose und Proben (Ausgabe oder warum still).</summary>
    public string Zeile { get; private set; } = "";

    /// <summary>Fertig, sobald alle Toene gelesen sind (im Hintergrund; bis dahin klingen nur die Zaehler).</summary>
    public Task Bereit { get; private set; } = Task.CompletedTask;

    /// <summary>Wie lange das Lesen aller Toene dauerte (ms; -1 = nie).</summary>
    public double GeladenMs { get; private set; } = -1;

    public bool Still => _ausgabe is null or StilleAusgabe;

    /// <summary>Laeuft der Ton (im Spiel, nicht im Hintergrund, Gesamt ueber 0)?</summary>
    public bool Laeuft
    {
        get
        {
            lock (_sperre)
            {
                return _schalter.Laeuft;
            }
        }
    }

    /// <summary>Wie oft der Ton nach dem Hintergrund von selbst wieder anging.</summary>
    public int Wiederanlaeufe
    {
        get
        {
            lock (_sperre)
            {
                return _schalter.Wiederanlaeufe;
            }
        }
    }

    /// <summary>Jahreszeit des Grundklangs (gesetzt beim Betreten).</summary>
    public Jahreszeit Zeit => _jahreszeit;

    /// <summary>Lied, das gerade laeuft (Nummer im Mischer, 0 = keins).</summary>
    public bool LiedLaeuft
    {
        get
        {
            lock (_sperre)
            {
                return _lied != 0 && Mischer.Laeuft(_lied);
            }
        }
    }

    /// <summary>Regler aus einstellungen.json (Gesamt, Musik, Umgebung, Orte der Musik).</summary>
    public void Regler(TonWerte werte)
    {
        lock (_sperre)
        {
            if (werte == _werte && _ausgabe is not null)
            {
                return;
            }
            _werte = werte;
            Mischer.Regler(werte.GesamtFaktor, werte.MusikFaktor, werte.UmgebungFaktor);
            Anwenden(_schalter.Setzen(gesamt: werte.Gesamt));
            if (!_schalter.Laeuft && !Pausiert)
            {
                Leeren();
            }
            MusikPruefen();
        }
    }

    /// <summary>Spiel betreten: Ausgabe oeffnen (einmal), Toene lesen, Grundklang der <paramref name="jahreszeit"/>.</summary>
    public void Betreten(Jahreszeit jahreszeit, double jetzt)
    {
        lock (_sperre)
        {
            _jetzt = jetzt;
            Vorbereiten();
            _jahreszeit = jahreszeit;
            Anwenden(_schalter.Setzen(imSpiel: true));
        }
    }

    /// <summary>Spiel verlassen: alles sofort aus.</summary>
    public void Verlassen()
    {
        lock (_sperre)
        {
            _lage = null;
            Anwenden(_schalter.Setzen(imSpiel: false));
            Leeren();
        }
    }

    /// <summary>Hintergrund (Android pausiert, PC minimiert); zurueck geht der Ton an derselben Stelle weiter.</summary>
    public void Hintergrund(bool an)
    {
        lock (_sperre)
        {
            Anwenden(_schalter.Setzen(hintergrund: an));
        }
    }

    /// <summary>Ein Einzelton (Schritt, Tuer, Kasse, Melodie, Vogelruf).</summary>
    public void Anlass(Tonanlass anlass)
    {
        var schluessel = Tonplan.Schluessel(anlass);
        var gruppe = Tonplan.Gruppe(anlass.Art);
        lock (_sperre)
        {
            Zaehlen(schluessel, gruppe);
            if (!_schalter.Laeuft || Mischer.Faktor(gruppe) <= 0 || _toene is null || !_toene.TryGetValue(schluessel, out var liste) || liste.Count == 0)
            {
                return;
            }
            var wahl = Tonplan.Variante(liste.Count, _letzte.GetValueOrDefault(schluessel, -1), _zufall);
            _letzte[schluessel] = wahl;
            var laut = anlass.Art == Ton.Anlass.Vogelruf ? Tonplan.RufeFuer(_jahreszeit)?.Laut ?? 0f : Tonplan.Laut(anlass.Art);
            Mischer.Starten(liste[wahl], gruppe, laut);
        }
    }

    /// <summary>Je Bild: innen still, sonst Schleifen der Stadt nach <paramref name="lage"/>; beim Wechsel innen/aussen die Musik.</summary>
    public void Takt(bool innen, Stadtlage? lage, double jetzt)
    {
        lock (_sperre)
        {
            var wechsel = innen != _innen;
            _jetzt = jetzt;
            _letzterTakt = jetzt;
            _innen = innen;
            _lage = innen ? null : lage;
            Schleifen();
            if (wechsel)
            {
                MusikPruefen();
            }
        }
    }

    /// <summary>
    /// Etwa jede Sekunde (auch ohne Bild): Lied zu Ende -> naechstes, Vogelrufe, Autos aus, wenn seit einer Sekunde kein Takt kam.
    /// </summary>
    public void Pflege(double jetzt)
    {
        lock (_sperre)
        {
            _jetzt = jetzt;
            if (_lied != 0 && Mischer.Beendet(_lied))
            {
                _lied = 0;
            }
            MusikPruefen();
            if (_schalter.Laeuft && _autos.Count > 0 && jetzt - _letzterTakt > 1.0)
            {
                foreach (var id in _autos.Values)
                {
                    Mischer.Beenden(id);
                }
                _autos.Clear();
                _autoLaut.Clear();
            }
            if (_schalter.Laeuft && _lage is { VogelNah: true } && Tonplan.RufeFuer(_jahreszeit) is { } rufe)
            {
                if (_naechsterRuf < 0)
                {
                    _naechsterRuf = jetzt + Tonplan.NaechsterRuf(_zufall, rufe);
                }
                else if (jetzt >= _naechsterRuf)
                {
                    _naechsterRuf = jetzt + Tonplan.NaechsterRuf(_zufall, rufe);
                    Anlass(new Tonanlass(Ton.Anlass.Vogelruf));
                }
            }
        }
    }

    /// <summary>Lieder haben sich geaendert: neu waehlen.</summary>
    public void LiederGeaendert()
    {
        lock (_sperre)
        {
            if (_lied != 0)
            {
                Mischer.Beenden(_lied);
                _lied = 0;
            }
            _liedStill = null;
            MusikPruefen();
        }
    }

    /// <summary>Ende des Spiels: Ausgabe schliessen.</summary>
    public void Schliessen()
    {
        lock (_sperre)
        {
            Verlassen();
            _ausgabe?.Dispose();
            _ausgabe = new StilleAusgabe("geschlossen");
        }
    }

    private bool Pausiert => !_schalter.Laeuft && _schalter.ImHintergrund && _schalter.ImSpiel && _schalter.Gesamt > 0;

    private void Vorbereiten()
    {
        if (_ausgabe is not null)
        {
            return;
        }
        _ausgabe = Tonwahl.Oeffnen(Mischer, _fabrik, Schalter);
        Zeile = Tonwahl.Zeile;
        if (_ausgabe is StilleAusgabe)
        {
            return;
        }
        // Lesen und Entpacken aller Toene im Hintergrund (im Container ~750 ms; auf dem Faden des Spiels waere das ein Haenger)
        Bereit = Task.Run(() =>
        {
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            Dictionary<string, List<TonDaten>> toene;
            try
            {
                toene = _lesen();
            }
            catch (Exception fehler)
            {
                Diagnose.Fehlerprotokoll.Schreiben("Ton: Toene nicht lesbar: " + fehler.GetType().Name);
                toene = new Dictionary<string, List<TonDaten>>(StringComparer.Ordinal);
            }
            lock (_sperre)
            {
                _toene = toene;
                GeladenMs = uhr.Elapsed.TotalMilliseconds;
            }
        });
        // erst klingen, wenn das Spiel betreten ist
        _ausgabe.Anhalten();
    }

    private void Anwenden(bool? aenderung)
    {
        if (aenderung is not { } an)
        {
            return;
        }
        if (!an && Pausiert)
        {
            Geraet(false);
            return;
        }
        if (!an)
        {
            Leeren();
            Geraet(false);
            return;
        }
        _letzterTakt = _jetzt;
        Geraet(true);
        MusikPruefen();
    }

    private void Geraet(bool an)
    {
        if (_ausgabe is not { } ausgabe || ausgabe is StilleAusgabe)
        {
            return;
        }
        try
        {
            if (an)
            {
                ausgabe.Starten(Mischer);
            }
            else
            {
                ausgabe.Anhalten();
            }
        }
        catch (Exception)
        {
            // Geraet weg: still weiter
            _ausgabe = new StilleAusgabe("Gerät verloren");
            Zeile = "Ton: Gerät verloren";
        }
    }

    private void Leeren()
    {
        Mischer.AllesBeenden();
        _grund = _fluss = _lied = 0;
        _grundSchluessel = null;
        _flussLaut = -1;
        _liedStill = null;
        _autos.Clear();
        _autoLaut.Clear();
    }

    private void Zaehlen(string schluessel, Tongruppe gruppe)
    {
        Anlaesse.AddOrUpdate(schluessel, 1, (_, n) => n + 1);
        if (Mischer.Faktor(gruppe) > 0 && _schalter.Laeuft)
        {
            Gespielt.AddOrUpdate(schluessel, 1, (_, n) => n + 1);
        }
    }

    private void Schleifen()
    {
        if (!_schalter.Laeuft)
        {
            return;
        }
        var lage = _lage;
        var grund = Tonplan.StadtGrundFuer(_jahreszeit);
        if (lage is not null && grund != _grundSchluessel)
        {
            if (_grund != 0)
            {
                Mischer.Beenden(_grund);
                _grund = 0;
            }
            _grundSchluessel = grund;
            Zaehlen(grund, Tongruppe.Umgebung);
        }
        if (_toene is null)
        {
            return;
        }
        _grund = Schleife(_grund, grund, lage is null ? 0 : Tonplan.StadtGrund);
        var fluss = lage is null ? 0 : Tonplan.Fluss * lage.Fluss;
        if (Math.Abs(fluss - _flussLaut) > 0.005f)
        {
            _fluss = Schleife(_fluss, Tonplan.FlussSchluessel, fluss);
            _flussLaut = fluss;
        }
        foreach (var modell in _autos.Keys.ToList())
        {
            if (lage is null || lage.Autos.All(a => a.Modell != modell))
            {
                Mischer.Beenden(_autos[modell]);
                _autos.Remove(modell);
                _autoLaut.Remove(modell);
            }
        }
        foreach (var (modell, laut) in lage?.Autos ?? [])
        {
            var soll = Tonplan.Auto * laut;
            if (_autoLaut.TryGetValue(modell, out var alt) && Math.Abs(alt - soll) <= 0.005f)
            {
                continue;
            }
            _autoLaut[modell] = soll;
            _autos[modell] = Schleife(_autos.GetValueOrDefault(modell), Tonplan.AutoSchluessel(modell), soll);
        }
    }

    private int Schleife(int id, string schluessel, float laut)
    {
        if (laut <= 0)
        {
            if (id != 0)
            {
                Mischer.Beenden(id);
            }
            return 0;
        }
        if (id != 0 && Mischer.Laeuft(id))
        {
            Mischer.Lautstaerke(id, laut);
            return id;
        }
        if (_toene is null || !_toene.TryGetValue(schluessel, out var liste) || liste.Count == 0)
        {
            return 0;
        }
        return Mischer.Starten(liste[0], Tongruppe.Umgebung, laut, schleife: true);
    }

    /// <summary>Eigene Lieder (P8-17b): ohne Lieder keine Musik; je Ort ein Lied nach dem anderen.</summary>
    private void MusikPruefen()
    {
        if (Pausiert)
        {
            return;
        }
        var ort = _innen ? "innen" : "stadt";
        var soll = _schalter.Laeuft && _schalter.ImSpiel && Lieder is not null && TonEinstellungen.MusikHier(_werte.MusikOrte, _innen)
            && Mischer.Faktor(Tongruppe.Musik) > 0;
        if (!soll)
        {
            if (_lied != 0)
            {
                Mischer.Beenden(_lied);
                _lied = 0;
            }
            _liedStill = null;
            return;
        }
        if (_lied != 0)
        {
            Mischer.Lautstaerke(_lied, _innen ? Tonplan.LiedInnen : Tonplan.LiedStadt);
            return;
        }
        if (_liedStill == ort)
        {
            return;
        }
        // Oeffnen eines Lieds liest nur den Kopf der Datei (der Strom dekodiert beim Abspielen)
        if (Lieder!.Naechstes(_liedOeffnen) is not { } lied)
        {
            _liedStill = ort;
            return;
        }
        Zaehlen("musik:" + ort, Tongruppe.Musik);
        if (Still)
        {
            lied.Strom.Dispose();
            _liedStill = ort;
            return;
        }
        _lied = Mischer.StromStarten(lied.Strom, Tongruppe.Musik, _innen ? Tonplan.LiedInnen : Tonplan.LiedStadt);
    }
}
