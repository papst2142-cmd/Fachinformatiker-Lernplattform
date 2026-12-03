using Lernplattform.Core.Daten;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Core.Suche;

namespace Lernplattform.Spiel;

/// <summary>
/// Phase 7, W6 (Weisung P7-11): das Spiel mit Spielstand in lernplattform.db, wie GameScreen.game
/// in mobile/src/spiel.py. Die Spielstaende verwaltet <see cref="Spielverwaltung"/> (Schreiben nur
/// ueber LernstandSchreiber und die Sperre der Vorgaenge, Weg aus W8); das Wissen fuer Tickets und
/// Abzeichen liest <see cref="SpielWissen"/> aus dem Lernstand. Die Stadt in 3D zeigt den aktiven
/// Durchgang (<see cref="Spiel"/>); solange keine Spielfigur angelegt ist, steht dahinter die
/// Probe-Stadt aus dem Arbeitsspeicher (nichts davon wird gespeichert).
/// </summary>
public sealed class SpielSitzung
{
    public SpielSitzung(Stadt stadt, GrafikBibliothek? grafik, PyObjekt? innenraeume, Lerninhalte? lernen, Suchtext? suche,
        LernstandSchreiber schreiber, string geraet, PyObjekt? geschaefte = null, PyObjekt? feste = null)
    {
        Stadt = stadt;
        Feste = feste;
        Geschaefte = geschaefte is null ? null : new Geschaefte(stadt.Inhalt, geschaefte);
        Grafik = grafik;
        Innenraeume = innenraeume;
        Lernen = lernen;
        Suche = suche;
        if (lernen is not null)
        {
            // Sammelliste 88: die Themen des Lernteils einmal fuer alle Spielstaende setzen
            SpielThemen.Standard ??= new SpielThemen(lernen);
            Wissen = new SpielWissen(schreiber.Lernstand.Pfad, lernen, SpielDaten.Objekt(stadt.Inhalt["balancing"]));
        }
        _schreiber = schreiber;
        // Weisung P7-17: Spielschritte im Hintergrund schreiben; ein Schreibfehler haelt das Spiel an
        Schlange.Fehler += fehler => Avalonia.Threading.Dispatcher.UIThread.Post(Schreibfehler);
        // Welle A 1.31.0 (Sammelliste 485, Nico 2b): die Spielstaende der gewaehlten Fachrichtung
        Verwaltung = new Spielverwaltung(schreiber, geraet, stadt.Inhalt, einrichten: Einrichten, schlange: Schlange,
            fachrichtung: Core.Pruefung.Ausbildung.Aktuell(schreiber), abschnitt: Programm.Zustand.SpielAbschnitt);
        Spiel = Neu();
    }

    /// <summary>Weisung P7-17: die Schlange der Spielschritte (ein Schreiber, feste Reihenfolge).</summary>
    public Spielschlange Schlange { get; } = new();

    /// <summary>
    /// Weisung P7-17: ein Spielschritt wurde nicht gespeichert (steht in fehler.log). Der Spielstand wird aus der
    /// Datenbank neu aufgebaut, das Spiel haelt an und zeigt den Hinweis.
    /// </summary>
    private void Schreibfehler()
    {
        try
        {
            Verwaltung.Ablauf?.Neuaufbau();
        }
        catch (Exception fehler)
        {
            // ein kaputtes Ereignis im Protokoll: die naechste Aktion wirft wie Python, der Hinweis bleibt
            Core.Diagnose.Fehlerprotokoll.Schreiben("Spiel: Neuaufbau nach Schreibfehler: " + fehler.GetType().Name,
                Path.Combine(Path.GetDirectoryName(_schreiber.Lernstand.Pfad)!, Core.Diagnose.Fehlerprotokoll.DateiName));
        }
        if (!Abgleichen())
        {
            Spiel.Anhalten(Core.Texte.SpielProbeTexte.SchrittNichtGespeichert);
        }
    }

    private readonly LernstandSchreiber _schreiber;

    public Stadt Stadt { get; }

    public GrafikBibliothek? Grafik { get; }

    public PyObjekt? Innenraeume { get; }

    /// <summary>W7: Sortiment und Preise von Moebelhaus und Elektromarkt (geschaefte.json).</summary>
    public Geschaefte? Geschaefte { get; }

    /// <summary>Phase 8 W6: Fest-Deko (festzeiten.json); die Festzeit fragt jede Ansicht beim Aufbau ueber <see cref="Festzeit.Heute"/>.</summary>
    public PyObjekt? Feste { get; }

    public Lerninhalte? Lernen { get; }

    public Suchtext? Suche { get; }

    public SpielWissen? Wissen { get; }

    public Spielverwaltung Verwaltung { get; }

    /// <summary>
    /// Der Spielinhalt des gewaehlten Spielstands (Welle A 1.38.0: FISI genau <see cref="Stadt"/>.Inhalt, eine andere Fachrichtung
    /// ihre gemeinsamen Aufgaben plus die Aufgaben ihres Pakets, <see cref="Spielverwaltung.SpielInhalt"/>), damit die Tafel jedes
    /// Ticket des Spielstands findet.
    /// </summary>
    public PyObjekt Inhalt => Verwaltung.SpielInhalt;

    /// <summary>
    /// Welle A 1.31.0 (Sammelliste 485, Plan P12-318 Abschnitt 1.4): beim Oeffnen des Spiels der Fachrichtung aus Optionen &gt;
    /// Ausbildung folgen. Vorher werden alle Spielschritte geschrieben; der Spielstand der bisherigen Fachrichtung bleibt, wie er
    /// ist. Nach einem Wechsel kommt die Platzwahl der neuen Fachrichtung. true = gewechselt.
    /// </summary>
    public bool FachrichtungFolgen()
    {
        Schlange.Leeren();
        if (!Verwaltung.FachrichtungSetzen(Core.Pruefung.Ausbildung.Aktuell(_schreiber)))
        {
            return false;
        }
        PlatzGewaehlt = false;
        FachrichtungWechsel = checked(FachrichtungWechsel + 1);
        return true;
    }

    /// <summary>Zaehlt die Wechsel der Fachrichtung (die Tafel schliesst danach ihre Seiten).</summary>
    public int FachrichtungWechsel { get; private set; }

    /// <summary>Fehlt das Fachrichtungs-Paket (von der Oberflaeche gesetzt; null = nie, Tests)?</summary>
    public Func<string, bool>? PaketFehlt { get; set; }

    /// <summary>Hinweis „Lade das Paket für deine Aufgaben“ (Bild 4): nur FIAE, FIDP, FIDV ohne ihr Paket.</summary>
    public bool PaketHinweis => Verwaltung.Fachrichtung != Spielstaende.Fisi && PaketFehlt?.Invoke(Verwaltung.Fachrichtung) == true;

    /// <summary>app.slot_chosen: in diesem Programmlauf schon einen Platz gewaehlt.</summary>
    public bool PlatzGewaehlt { get; set; }

    /// <summary>Die Stadt in 3D zum aktiven Durchgang (ohne Spielfigur die Probe).</summary>
    public StadtSpiel Spiel { get; private set; }

    /// <summary>true, solange die Stadt nur die Probe zeigt (keine Spielfigur im aktiven Durchgang).</summary>
    public bool IstProbe => !ReferenceEquals(Spiel.Ablauf, Verwaltung.Ablauf);

    /// <summary>Der Spielstand des aktiven Durchgangs (ohne Durchgang ein leerer).</summary>
    public Spielstand Stand => Verwaltung.Stand;

    /// <summary>Wird gerufen, wenn <see cref="Spiel"/> ersetzt wurde (anderer Durchgang, Figur angelegt).</summary>
    public event Action? SpielGewechselt;

    private void Einrichten(Spielablauf ablauf)
    {
        // Phase 9 W4 (Sammelliste 178): ein Umzug ohne Angabe nimmt den Schalter "Miete" aus den Optionen dieses Geraets
        ablauf.MieteSchalter = () => Wohnung.MieteGewaehlt(Programm.Zustand.Einstellungen.Laden());
        if (Wissen is { } wissen)
        {
            ablauf.Wissen = wissen.Fachbereiche;
            ablauf.ThemenWissen = wissen.Themen;
            ablauf.LernProjekte = wissen.Projekte;
        }
    }

    /// <summary>
    /// Welle A 1.2.0 (Weisung P12-334 Punkt 2): beim ersten Laden eines Spielstands mit A 1.2.0 die Moebel der Wohnungen auf die
    /// breiten Grundrisse umrechnen (Kopie vor_update_* vorher, angehaengte Zeilen; spaeter nie wieder). Ein Fehler haelt das
    /// Spiel nicht an: er steht im Fehlerprotokoll, der naechste Start versucht es wieder.
    /// </summary>
    private void GrundrisseUmrechnen()
    {
        var ordner = Path.GetDirectoryName(_schreiber.Lernstand.Pfad)!;
        try
        {
            var ergebnis = Verwaltung.GrundrisseUmrechnen(SpielStart.Breit());
            if (ergebnis.Protokoll.Length > 0)
            {
                Core.Update.Updateprotokoll.Schreiben(ergebnis.Protokoll, ordner);
            }
        }
        catch (Exception fehler) when (fehler is SpielBelegtAusnahme or SpielFehler or IOException or UnauthorizedAccessException or InvalidDataException
            or Microsoft.Data.Sqlite.SqliteException)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben("Spiel: Umrechnung breite Flure: " + fehler.GetType().Name,
                Path.Combine(ordner, Core.Diagnose.Fehlerprotokoll.DateiName));
        }
    }

    private StadtSpiel Neu()
    {
        if (Verwaltung.Ablauf is not { } ablauf || ablauf.Stand.Profil is null)
        {
            return SpielStart.Neu(Stadt, Grafik, Innenraeume, Geschaefte?.Daten, Feste, Festzeit.Heute, Jahreszeiten.Heute);
        }
        // Welle A 0.88.0: die Stadt, in der die Figur ist (Stadt 1 oder eine Paket-Stadt); fehlt das Paket, Stadt 1 mit dem Hinweis
        ablauf.Sperre = SperreGrund;
        GrundrisseUmrechnen();
        var kennung = StadtDerFigur(ablauf.Stand);
        _fehlt = null;
        StadtSpiel spiel;
        if (kennung is not null && PaketStadt(kennung) is { } paket)
        {
            spiel = new StadtSpiel(paket.Stadt, ablauf, Grafik, paket.Innenraeume, Geschaefte?.Daten, Feste, Festzeit.Heute, Jahreszeiten.Heute,
                vorbereitet: ZielNehmen(paket.Stadt));
        }
        else
        {
            spiel = new StadtSpiel(Stadt, ablauf, Grafik, Innenraeume, Geschaefte?.Daten, Feste, Festzeit.Heute, Jahreszeiten.Heute,
                vorbereitet: kennung is null ? ZielNehmen(Stadt) : null);
            if (kennung is not null)
            {
                _fehlt = (kennung, Core.Spiel.Stadt.StadtName(ablauf.Stand, kennung));
                spiel.PaketFehlt(_fehlt.Value.Kennung, _fehlt.Value.Name);
            }
        }
        spiel.Fahrplan = Fahrplan;
        spiel.ZugUmsteigen += () => ZugUmsteigen(spiel);
        if (_ankunft is { } an)
        {
            // Welle A 1.22.0: nach der Zugfahrt steht die Figur schon beim ersten Bild am Ziel-Bahnsteig (die Kamera folgt ihr dort)
            _ankunft = null;
            spiel.ZugAnkunft(an.Kennung, an.Name, an.Minuten);
        }
        return spiel;
    }

    // -- Welle A 0.88.0: Paket-Staedte ---------------------------------------------------------------------

    /// <summary>Die geladenen Staedte aus Paketen (Kopf, Pfad der Stadt-Datei); null = keine (Tests).</summary>
    public Func<IReadOnlyList<(Core.Pakete.PaketKopf Kopf, string Datei)>>? PaketStaedte { get; set; }

    /// <summary>Fahrplan am Bahnhof (von der Oberflaeche aus der Liste der Pakete); null = keiner.</summary>
    public Func<IReadOnlyList<FahrplanStadt>>? Fahrplan { get; set; }

    /// <summary>
    /// Welle A 1.22.0 (V2): zeichnet die Spielseite gerade die Stadt in 3D? Nur dann laeuft die Szene am Bahnhof (sie wird je Bild
    /// weitergezaehlt); ohne 3D (Ortsliste, Mac ohne OpenGL) und ohne Spielseite (null, Tests) faehrt der Zug wie bisher sofort.
    /// </summary>
    public Func<bool>? MitBild { get; set; }

    private readonly Dictionary<string, (long Stand, Stadt Stadt, PyObjekt Innenraeume)> _paketStaedte = new(StringComparer.Ordinal);

    private (string Kennung, string Name)? _fehlt;

    /// <summary>Warum eine Paket-Stadt nicht gebaut werden konnte (je Kennung), fuer den Fahrplan.</summary>
    public IReadOnlyDictionary<string, string> PaketFehler => _paketFehler;

    private readonly Dictionary<string, string> _paketFehler = new(StringComparer.Ordinal);

    /// <summary>Kennung der Paket-Stadt, in der die Figur ist (null = Stadt 1).</summary>
    public string? StadtDerFigur(Spielstand stand) => Core.Spiel.Stadt.StadtVon(Stadt.OrtGlobal(stand));

    /// <summary>Die Figur ist in einer Paket-Stadt, deren Paket hier fehlt (Kennung, Name), sonst null.</summary>
    public (string Kennung, string Name)? Fehlt => _fehlt;

    /// <summary>Kein Spielschritt, solange das Paket der Stadt fehlt, in der die Figur ist (Plan Abschnitt 5).</summary>
    private string? SperreGrund() => _fehlt is { } f ? Core.Texte.ZugTexte.Format(Core.Texte.ZugTexte.KeinSchritt, f.Name) : null;

    /// <summary>
    /// Die Stadt aus dem geladenen Paket <paramref name="kennung"/> (einmal je Stand gebaut, Vorsatz <c>kennung:</c>); null, wenn
    /// das Paket fehlt oder die Stadt nicht laedt (Grund in <see cref="PaketFehler"/>).
    /// </summary>
    public (Stadt Stadt, PyObjekt Innenraeume)? PaketStadt(string kennung)
    {
        if (PaketStaedte?.Invoke().FirstOrDefault(p => p.Kopf.Kennung == kennung) is not { Kopf: not null } eintrag)
        {
            _paketStaedte.Remove(kennung);
            return null;
        }
        if (_paketStaedte.TryGetValue(kennung, out var fertig) && fertig.Stand == eintrag.Kopf.Stand)
        {
            return (fertig.Stadt, fertig.Innenraeume);
        }
        if (PaketStadtBauen(kennung, eintrag) is not { } neu)
        {
            return null;
        }
        _paketStaedte[kennung] = (eintrag.Kopf.Stand, neu.Stadt, neu.Innenraeume);
        return neu;
    }

    /// <summary>
    /// Welle Grafik G3b (V5, Weisung P12-581): Kennungen der Paket-Staedte, die gerade im Speicher gehalten werden. Gehalten wird
    /// nur die Stadt, in der die Figur ist, und waehrend der Szene am Bahnhof das Ziel der Fahrt (Start-Test S2/S3).
    /// </summary>
    public IReadOnlyCollection<string> GehalteneStaedte => _paketStaedte.Keys;

    // Welle Grafik G3b (V5): fuer den Fahrplan je Kennung und Stand nur das Ergebnis „laedt“ (die Stadt selbst wird nicht gehalten)
    private readonly Dictionary<string, (long Stand, bool Gut)> _paketGeprueft = new(StringComparer.Ordinal);

    /// <summary>
    /// Welle Grafik G3b (V5): laedt die Paket-Stadt <paramref name="kennung"/>? Fuer den Fahrplan: wie <see cref="PaketStadt"/>,
    /// aber eine noch nicht gehaltene Stadt wird nur einmal je Stand zur Probe gebaut und gleich wieder freigegeben.
    /// </summary>
    public bool PaketStadtGut(string kennung)
    {
        if (_paketStaedte.ContainsKey(kennung) || FahrplanHaeltAltFuerTests)
        {
            return PaketStadt(kennung) is not null;
        }
        if (PaketStaedte?.Invoke().FirstOrDefault(p => p.Kopf.Kennung == kennung) is not { Kopf: not null } eintrag)
        {
            return false;
        }
        if (_paketGeprueft.TryGetValue(kennung, out var gemerkt) && gemerkt.Stand == eintrag.Kopf.Stand)
        {
            return gemerkt.Gut;
        }
        return PaketStadtBauen(kennung, eintrag) is not null;
    }

    private static readonly AsyncLocal<bool> _fahrplanHaeltAlt = new();

    /// <summary>Welle Grafik G3b: Gegenprobe S3 (wie bis A 1.46.0: der Fahrplan baut und haelt jede geladene Paket-Stadt).</summary>
    public static bool FahrplanHaeltAltFuerTests
    {
        get => _fahrplanHaeltAlt.Value;
        set => _fahrplanHaeltAlt.Value = value;
    }

    /// <summary>
    /// Welle Grafik G3b (V5): gibt jede gehaltene Paket-Stadt frei ausser der, in der die Figur jetzt ist (nach dem Umsteigen
    /// und nach einer abgebrochenen Fahrt). Die alte Stadt ist danach ganz frei (Stadt, Innenraeume; Szene und Netze gehen mit dem Spiel).
    /// </summary>
    internal void StaedteFreigebenFuerTests() => StaedteFreigeben();

    private void StaedteFreigeben()
    {
        var bleibt = Spiel.Stadt.Kennung;
        foreach (var k in _paketStaedte.Keys.Where(k => k != bleibt).ToList())
        {
            _paketStaedte.Remove(k);
        }
    }

    /// <summary>Baut die Paket-Stadt aus der Datei (ohne sie zu halten) und merkt das Ergebnis je Stand; null = laedt nicht (Grund in <see cref="PaketFehler"/>).</summary>
    private (Stadt Stadt, PyObjekt Innenraeume)? PaketStadtBauen(string kennung, (Core.Pakete.PaketKopf Kopf, string Datei) eintrag)
    {
        try
        {
            var (stadt, innen) = SpielStart.AusPaketDatei(File.ReadAllBytes(eintrag.Datei));
            stadt.AlsPaket(kennung, eintrag.Kopf.Name, Stadt);
            _paketFehler.Remove(kennung);
            _paketGeprueft[kennung] = (eintrag.Kopf.Stand, true);
            return (stadt, innen);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException or InvalidDataException or StadtbauFehler or SpielFehler or KeyNotFoundException or InvalidCastException)
        {
            _paketFehler[kennung] = fehler.Message;
            _paketGeprueft[kennung] = (eintrag.Kopf.Stand, false);
            Core.Diagnose.Fehlerprotokoll.Schreiben("Spiel: Paket-Stadt " + kennung + " laedt nicht: " + fehler.GetType().Name,
                Path.Combine(Path.GetDirectoryName(_schreiber.Lernstand.Pfad)!, Core.Diagnose.Fehlerprotokoll.DateiName));
            return null;
        }
    }

    /// <summary>
    /// Mit dem Zug in die Stadt <paramref name="kennung"/> (<see cref="StadtSpiel.ZugStadt1"/> = Stadt 1) fahren; danach die andere
    /// Stadt zeigen. Geht es nicht, steht der Grund in der Zeile.
    /// </summary>
    public StadtGrund ZugFahren(string kennung)
    {
        var name = kennung == StadtSpiel.ZugStadt1 ? Core.Texte.ZugTexte.Stadt1
            : PaketStaedte?.Invoke().FirstOrDefault(p => p.Kopf.Kennung == kennung).Kopf?.Name ?? kennung;
        if (kennung != StadtSpiel.ZugStadt1 && PaketStadt(kennung) is null)
        {
            return StadtGrund.Unbekannt;
        }
        if (Spiel.ZugszeneAktiv)
        {
            return StadtGrund.Ok;
        }
        // Welle A 1.22.0 (V2 „Zug sichtbar“): mit Zug in dieser Stadt erst die Szene (Einfahrt, Einsteigen, Abblenden); gefahren
        // wird ganz dunkel (ZugUmsteigen), die Zielstadt entsteht bis dahin im Hintergrund
        if (!IstProbe && MitBild?.Invoke() == true && Spiel.ZugszeneBeginnen(kennung, name) is var szene && szene != StadtGrund.Unbekannt)
        {
            if (szene == StadtGrund.Ok)
            {
                ZielVorbereiten(kennung);
            }
            return szene;
        }
        var grund = Spiel.ZugFahren(kennung, name);
        if (grund == StadtGrund.Ok)
        {
            Abgleichen();
            Spiel.FahrplanNeu(Core.Texte.ZugTexte.Format(Core.Texte.ZugTexte.Angekommen, name));
            // Welle Grafik G3b (V5): ohne Szene am Bahnhof (ohne 3D, Mac ohne OpenGL) gleich danach aufraeumen (kein Bild, auf das zu warten waere)
            if (!IstProbe)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(Aufraeumen, Avalonia.Threading.DispatcherPriority.Background);
            }
        }
        return grund;
    }

    private (Stadt Stadt, Task<StadtSzene> Aufgabe)? _zielVorrat;

    /// <summary>Welle A 1.22.0: Zeitpunkt (Stopwatch), als ganz dunkel gefahren wurde (Messpunkt „Zug: Aufblenden bis Bild“).</summary>
    public long? ZugUmgestiegenUm { get; private set; }

    /// <summary>
    /// Welle A 1.22.0 (Kurzplan P12-293 Punkt 3): die Zielstadt im Hintergrund bauen (aus einer Kopie des Spielstands, mit allen
    /// Netzen bzw. der Grundlage wie die jetzige Darstellung), solange der Zug einfaehrt; genommen wird sie nur, wenn sie zum
    /// Spielstand nach der Fahrt passt (<see cref="StadtSpiel"/> prueft das).
    /// </summary>
    private void ZielVorbereiten(string kennung)
    {
        var stadt = kennung == StadtSpiel.ZugStadt1 ? Stadt : PaketStadt(kennung)?.Stadt;
        if (stadt is null || Verwaltung.Ablauf is not { } ablauf)
        {
            _zielVorrat = null;
            return;
        }
        var (kopie, grafik, feste, nurGrundlage) = (ablauf.Stand.Kopie(), Grafik, Feste, Spiel.NurGrundlage);
        var (fest, jahreszeit) = (Festzeit.Heute(), Jahreszeiten.Heute());
        _zielVorrat = (stadt, Task.Run(() =>
        {
            var szene = StadtSzene.Bauen(stadt, kopie, grafik, fest, feste, jahreszeit);
            if (nurGrundlage)
            {
                szene.GrundlageVorbereiten();
            }
            else
            {
                szene.Vorbereiten();
            }
            szene.FertigWarten();
            return szene;
        }));
    }

    /// <summary>Die im Hintergrund gebaute Zielstadt, wenn sie fertig ist und zu <paramref name="stadt"/> gehoert (einmal), sonst null.</summary>
    private StadtSzene? ZielNehmen(Stadt stadt)
    {
        if (_zielVorrat is not { } v || !ReferenceEquals(v.Stadt, stadt) || !v.Aufgabe.IsCompletedSuccessfully)
        {
            return null;
        }
        _zielVorrat = null;
        return v.Aufgabe.Result;
    }

    /// <summary>Ganz dunkel: jetzt wie bisher fahren (ein Ereignis), die Zielstadt zeigen und dort aufblenden.</summary>
    private void ZugUmsteigen(StadtSpiel spiel)
    {
        if (!ReferenceEquals(spiel, Spiel) || spiel.ZugZiel is not { } ziel)
        {
            return;
        }
        var minuten = Core.Spiel.Stadt.ZugMinutenUm(spiel.Jetzt.Uhr);
        // Messpunkt „Zug: Aufblenden bis Bild“ beginnt ganz dunkel (vor dem Ereignis und dem Bau der Zielstadt)
        var um = System.Diagnostics.Stopwatch.GetTimestamp();
        var grund = spiel.ZugFahren(ziel.Kennung, ziel.Name);
        if (grund != StadtGrund.Ok)
        {
            _zielVorrat = null;
            StaedteFreigeben();
            spiel.ZugAbgebrochen(spiel.Zeile);
            return;
        }
        ZugUmgestiegenUm = um;
        _ankunft = (ziel.Kennung, ziel.Name, minuten);
        Abgleichen();
        _zielVorrat = null;
        _ankunft = null;
        // Welle Grafik G3b (V5, Nico P12-573 5a): nach dem ersten Bild der Zielstadt die alte ganz zurueckgeben
        _aufraeumen = true;
    }

    private bool _aufraeumen;

    /// <summary>
    /// Welle Grafik G3b (V5): nach jedem gezeichneten Bild der Stadt <paramref name="spiel"/>. Ist es das erste Bild nach dem
    /// Umsteigen, raeumt das Programm gleich danach einmal ganz auf (<see cref="Aufraeumen"/>): die alte Stadt ist dann nicht mehr
    /// erreichbar, ihr Speicher geht an das System zurueck (sonst bliebe er als freier Platz im Programm stehen).
    /// </summary>
    public void NachBild(StadtSpiel? spiel)
    {
        if (!_aufraeumen || !ReferenceEquals(spiel, Spiel))
        {
            return;
        }
        _aufraeumen = false;
        Avalonia.Threading.Dispatcher.UIThread.Post(Aufraeumen, Avalonia.Threading.DispatcherPriority.Background);
    }

    /// <summary>Welle Grafik G3b: das letzte Aufraeumen nach dem Umsteigen (Dauer, Arbeitsspeicher vorher und nachher in Bytes), fuer Start-Test und Bericht.</summary>
    public static (double Ms, long Vorher, long Nachher)? LetztesAufraeumen { get; internal set; }

    /// <summary>Volle Bereinigung mit Verdichten (auch grosse Felder); freier Speicher geht ans System zurueck.</summary>
    private static void Aufraeumen()
    {
        var vorher = Environment.WorkingSet;
        var t = System.Diagnostics.Stopwatch.GetTimestamp();
        System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
        try
        {
            GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        }
        catch (ArgumentException)
        {
            // eine Laufzeit ohne die Art „Aggressive“ (aeltere Mono-Stande): volle Bereinigung mit Verdichten wie bisher
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        }
        LetztesAufraeumen = (System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds, vorher, Environment.WorkingSet);
    }

    private (string Kennung, string Name, long Minuten)? _ankunft;

    /// <summary>Plan Abschnitt 5 (Nico 5a): Entfernen gesperrt, solange die Figur in dieser Stadt ist (Text mit dem Namen), sonst null.</summary>
    public string? EntfernenGrund(string kennung) =>
        Verwaltung.Ablauf is { } ablauf && ablauf.Stand.Profil is not null && StadtDerFigur(ablauf.Stand) == kennung
            ? Core.Texte.ZugTexte.Format(Core.Texte.ZugTexte.EntfernenGesperrt, Core.Spiel.Stadt.StadtName(ablauf.Stand, kennung))
            : null;

    /// <summary>Die Stadt, in der die Figur jetzt sein soll (Stadt 1, Paket-Stadt, oder Stadt 1 mit Hinweis, wenn das Paket fehlt).</summary>
    private bool StadtPasst(Spielablauf ablauf)
    {
        var kennung = StadtDerFigur(ablauf.Stand);
        if (kennung is null)
        {
            return _fehlt is null && ReferenceEquals(Spiel.Stadt, Stadt);
        }
        if (_fehlt is { } f)
        {
            return f.Kennung == kennung && PaketStadt(kennung) is null;
        }
        return Spiel.Stadt.Kennung == kennung && PaketStadt(kennung) is { } p && ReferenceEquals(p.Stadt, Spiel.Stadt);
    }

    /// <summary>
    /// Nach jeder Aenderung: gehoert die Stadt noch zum aktiven Durchgang (mit Figur), nur auffrischen,
    /// sonst eine neue Stadt bauen. true = <see cref="Spiel"/> wurde ersetzt.
    /// </summary>
    public bool Abgleichen()
    {
        var soll = Verwaltung.Ablauf is { } ablauf && ablauf.Stand.Profil is not null ? ablauf : null;
        if (soll is not null && ReferenceEquals(Spiel.Ablauf, soll) && StadtPasst(soll))
        {
            Spiel.Auffrischen();
            if (_fehlt is { } f)
            {
                Spiel.PaketFehlt(f.Kennung, f.Name);
            }
            return false;
        }
        if (soll is null && IstProbe)
        {
            return false;
        }
        Spiel = Neu();
        StaedteFreigeben();
        SpielGewechselt?.Invoke();
        return true;
    }

    /// <summary>knowledge(): Wissensstand je Fachbereich in Prozent (ohne Lernteil 0).</summary>
    public PyObjekt Fachwissen() => Verwaltung.Ablauf?.Wissen() ?? Wissen?.Fachbereiche() ?? [];

    /// <summary>records(): die Bestenliste aller Durchgaenge der gewaehlten Fachrichtung (Welle A 1.31.0, Nico 2b).</summary>
    public List<BestenZeile> Bestenliste()
    {
        Schlange.Leeren();
        return Spielstaende.BestenFuer(SpielDatenbank.Bestenzeilen(_schreiber.Lernstand), Verwaltung.Fachrichtung);
    }

    /// <summary>topic_knowledge()</summary>
    public PyObjekt Themenwissen() => Verwaltung.Ablauf?.ThemenWissen() ?? Wissen?.Themen() ?? [];
}
