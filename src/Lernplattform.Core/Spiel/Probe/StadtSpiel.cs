using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Texte;

using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Phase 7, W4 (Weisung P7-9): Ablauf der 3D-Stadt ohne Oberflaeche, auf dem gemergten Stadt-Kern
/// (<see cref="Spiel.Stadt"/>: Raster, Wege von Tuer zu Tuer, Tagesuhr, Oeffnungszeiten) und einem
/// <see cref="Spielablauf"/>. Ein Weg wird sofort als Ereignis <c>stadt_gegangen</c> geschrieben
/// (die Uhr springt), die Figur geht ihn danach sichtbar Zelle fuer Zelle ab. Seit W5 (Weisung P7-10)
/// hat jeder Ort mit Ansicht (Buero, Zuhause, Kunde, Filiale, Serverfarm) einen begehbaren
/// <see cref="Innenraum"/> mit Wegen, Personen und Texten wie Python; in der Wohnung stellt
/// "Einrichten" Moebel um (Aktionen wie place_furniture_at, rotate_furniture, box_furniture).
/// Jede Aenderung am Spielstand laeuft ueber <see cref="Spielablauf"/>; ist ein anderer Vorgang am
/// Werk (<see cref="SpielBelegtAusnahme"/>), steht <see cref="AbgleichTexte.Belegt"/> in der Zeile.
/// Die Darstellung ruft <see cref="Fortschreiten"/> je Bild.
/// </summary>
public sealed partial class StadtSpiel
{
    /// <summary>Gehgeschwindigkeit in Karteneinheiten je Sekunde (fisi_game_gui 7.0 / 2).</summary>
    public const float Tempo = 3.5f;

    /// <summary>
    /// A 1.62.0 (Weisung P12-861, B2P-31 F1 = a): Anteil von <see cref="Tempo"/>, mit dem die Figur geht (frei und auf einem
    /// angetippten Weg). Nur das Godot-Spiel setzt ihn (Hoechsttempo der 3D-Figur, Gehen und Joggen), die App laesst 1.
    /// Die Uhr zaehlt weiter den Weg (Schritte), nicht die Zeit.
    /// </summary>
    public double TempoFaktor { get; set; } = 1;

    /// <summary>
    /// A 1.62.0 (Weisung P12-861 E2: "Kamera mit Figurhoehe je Koerper"): Groesse der gezeigten Figur durch die Groesse der
    /// alten Figur (draussen 1,8 m, drinnen 1,75 m); die Ich-Sicht setzt das Auge in diese Hoehe. Nur das Godot-Spiel setzt ihn.
    /// </summary>
    public float GroesseFaktor { get; set; } = 1f;

    private readonly List<(double X, double Y)> _weg = [];

    /// <summary>Patch A 1.20.3 (Weisung P12-454 Punkt 3, nur Messung): naechster Punkt des angetippten Wegs (null = kein Weg).</summary>
    public (double X, double Y)? NaechsterWegpunkt => _weg.Count > 0 ? _weg[0] : null;

    /// <summary>Patch A 1.20.3 (nur Messung): Zahl der restlichen Punkte des angetippten Wegs.</summary>
    public int Wegpunkte => _weg.Count;

    /// <summary>
    /// Welle Nachladen A 0.82.0 (Weisung P12-280, 5b, Ankunft mit Bus oder Zug): Ende des Wegs der Figur (null = kein Weg). Nur
    /// fuer die Darstellung (die Kacheln am Ziel werden vorher vorbereitet); aendert nichts am Spiel.
    /// </summary>
    public (float X, float Z)? WegEnde => _weg.Count > 0 ? ((float)_weg[^1].X, (float)_weg[^1].Y) : null;
    private string? _zielOrt;
    private string? _danachZu;
    private object? _danach;   // Nachtrag 1 zu P7-12: naechstes Ziel (Ort-Id oder Bodenpunkt), erst nach der Ankunft

    /// <remarks>
    /// Phase 8 W6: <paramref name="feste"/> = Inhalt von festzeiten.json, <paramref name="festzeit"/> liefert die
    /// Festzeit beim Aufbau einer Ansicht (Spiel oeffnen, Stadt betreten, Innenraum betreten), in der App
    /// <see cref="Festzeit.Heute"/>; ohne (Tests) nie eine Festzeit.
    /// </remarks>
    public StadtSpiel(Stadt stadt, Spielablauf ablauf, GrafikBibliothek? grafik = null, PyObjekt? innenraeume = null, PyObjekt? geschaefte = null,
        PyObjekt? feste = null, Func<string?>? festzeit = null, Func<Jahreszeit>? jahreszeit = null, StadtSzene.Vorrat? vorrat = null,
        string? fehlerLog = null, StadtSzene? vorbereitet = null)
    {
        _fehlerLog = fehlerLog;
        Anmelden();
        Stadt = stadt;
        Ablauf = ablauf;
        Grafik = grafik;
        Innenraeume = innenraeume;
        GeschaefteDaten = geschaefte;
        Feste = feste;
        _festzeit = festzeit;
        _jahreszeit = jahreszeit;
        // Phase 13 W3 (Weisung P12-21): Vorrat nur im Stadtbau-Werkzeug (Teilbau), das Spiel baut ohne
        // Welle A 1.22.0 (V2 „Zug sichtbar“): die Zielstadt einer Zugfahrt hat die Sitzung schon im Hintergrund gebaut; genommen
        // wird sie nur, wenn sie zum Spielstand nach der Fahrt passt (Signatur, Fest, Jahreszeit, Spieltag), sonst wie bisher
        Szene = Passend(vorbereitet, stadt, ablauf.Stand) ?? StadtSzene.Bauen(stadt, ablauf.Stand, grafik, FestJetzt(), feste, JahreszeitJetzt(), vorrat);
        var hier = Szene.Ort(Jetzt.Ort);
        FigurX = hier?.StehX ?? 0;
        FigurZ = hier?.StehZ ?? 0;
        // Beim Oeffnen erklaert die Zeile die Bedienung (Weisung P7-9 Punkt 1); ab dem ersten Schritt Ort und Uhr.
        Zeile = SpielProbeTexte.HinweisFuer(Tastenbelegung.Aktuell);
        Vorbereiten(Jetzt.Ort);
        // Sammelliste 298: steht die Figur beim Start schon an einem Ort, sprechen seine Questgeber draussen wie beim Ankommen
        if (!StartOhneQuestgeber.Value)
        {
            QuestgeberAmOrt(Jetzt.Ort);
        }
        // Phase 8 W8: Toene erst nach dem geschriebenen Ereignis (Kasse, Melodien), nur Darstellung
        ablauf.NachEreignis = (art, daten) =>
        {
            if (Tonplan.AusEreignis(art, daten) is { } anlass)
            {
                Ton?.Invoke(new Tonanlass(anlass));
            }
        };
        // Phase 13 Welle 5 (Nico 2b): stand die Figur zuletzt auf einer Etage, steht sie nach dem Neustart wieder dort
        EtageNachNeustart();
    }

    /// <summary>Phase 8 W8: Anlass fuer einen Ton (Schritt, Tuer, Kasse, Melodie); nur Darstellung.</summary>
    public event Action<Tonanlass>? Ton;

    /// <summary>Boden unter der Figur (Schritte).</summary>
    public Untergrund Boden => Tonplan.Boden(Innen?.Ansicht, !ImInnenraum && Tonplan.ImPark(Szene, FigurX, FigurZ));

    public Stadt Stadt { get; }

    /// <summary>CC0-Modelle der Stadt (null = eigene Geometrie).</summary>
    public GrafikBibliothek? Grafik { get; }

    public Spielablauf Ablauf { get; }

    /// <summary>Inhalt von inhalte_csharp/spiel/innenraeume.json (Serverfarm), null = ohne.</summary>
    public PyObjekt? Innenraeume { get; }

    /// <summary>Phase 8 W5: Inhalt von geschaefte.json (Kleidung im Kaufhaus), null = ohne.</summary>
    public PyObjekt? GeschaefteDaten { get; }

    /// <summary>Phase 8 W6: Inhalt von festzeiten.json, null = ohne Fest-Deko.</summary>
    public PyObjekt? Feste { get; }

    private readonly Func<string?>? _festzeit;

    /// <summary>Phase 8 W6: die Festzeit jetzt (nur beim Aufbau einer Ansicht gefragt).</summary>
    private string? FestJetzt() => _festzeit?.Invoke();

    /// <summary>Phase 8 W9: Jahreszeit der Farben, gefragt wie die Festzeit beim Aufbau einer Ansicht (ohne: Sommer).</summary>
    private readonly Func<Jahreszeit>? _jahreszeit;

    private Jahreszeit JahreszeitJetzt() => _jahreszeit?.Invoke() ?? Jahreszeit.Sommer;

    private (Spielstand? Stand, IReadOnlyList<Figur.Stueck> Stuecke) _kleidung = (null, []);

    /// <summary>Phase 8 W5: was die Spielfigur traegt (je Spielstand einmal berechnet; dieselbe Liste, solange er gilt).</summary>
    public IReadOnlyList<Figur.Stueck> Kleidung
    {
        get
        {
            var stand = Ablauf.Stand;
            if (!ReferenceEquals(_kleidung.Stand, stand))
            {
                var neu = GeschaefteDaten is null ? [] : Spiel.Kleidung.Angezogen(stand, GeschaefteDaten).Values.Select(k => new Figur.Stueck(k.Slot, k.Form, k.Farbe)).ToList();
                _kleidung = (stand, _kleidung.Stuecke.SequenceEqual(neu) ? _kleidung.Stuecke : neu);
            }
            return _kleidung.Stuecke;
        }
    }

    public StadtSzene Szene { get; private set; }

    /// <summary>Der Innenraum, in dem die Figur ist (null = Stadt).</summary>
    public Innenraum? Innen { get; private set; }

    public bool ImInnenraum => Innen is not null;

    /// <summary>Knoepfe unter dem Text im Innenraum (Aktion, Beschriftung), nur die, die schon gehen.</summary>
    public IReadOnlyList<(string Aktion, string Name)> Knoepfe { get; private set; } = [];

    /// <summary>Wird gerufen, wenn sich der Innenraum (oder seine Einrichtung) geaendert hat.</summary>
    public event Action? InnenGeaendert;

    /// <summary>
    /// Die Figur steht frei in der Stadt (hingetippt, Nachtrag 1 Wunsch 3), nicht vor dem Ort, an dem
    /// sie zuletzt war: dann kein Hineingehen und kein Warten, bis sie wieder an einem Ort ankommt.
    /// </summary>
    public bool ImFreien { get; private set; }

    /// <summary>"stadt" oder die Ansicht des Innenraums (welche Flaeche die Darstellung zeigt).</summary>
    public string FlaecheId => Innen?.Ansicht ?? ProbeWelt.Stadt;

    public float FigurX { get; private set; }

    public float FigurZ { get; private set; }

    /// <summary>Blickrichtung der Figur in Grad um die Hochachse (0 = nach +Z).</summary>
    public float FigurRichtung { get; private set; }

    public string Zeile { get; private set; }

    public bool Geht => _weg.Count > 0;

    public (double X, double Y)? Ziel => _weg.Count > 0 ? _weg[^1] : null;

    /// <summary>Stand der Stadt aus dem Ereignisprotokoll (Tag, Ort, Uhr).</summary>
    public StadtStand Jetzt => Stadt.Stand(Ablauf.Stand);

    public string Kopfzeile
    {
        get
        {
            var jetzt = Jetzt;
            return string.Format(CultureInfo.InvariantCulture, StadtTexte.Kopfzeile, jetzt.Tag, Stadt.Uhrzeit(Tageslicht.FesteUhr ?? jetzt.Uhr));
        }
    }

    /// <summary>Wird bei jeder Aenderung von Ort, Uhr oder Zeile gerufen (Oberflaeche neu beschriften).</summary>
    public event Action? Geaendert;

    /// <summary>Wird gerufen, wenn sich die sichtbaren Orte oder Modellteile geaendert haben (Szene neu laden).</summary>
    public event Action? SzeneGeaendert;

    public string Name(string id) => Szene.Ort(id)?.Name ?? id;

    /// <summary>Zum Ort gehen: Ereignis schreiben (Uhr springt), dann den Weg sichtbar abgehen.</summary>
    public StadtGrund GeheZu(string ziel) => Gemessen(() => GeheZuOrt(ziel));

    private StadtGrund GeheZuOrt(string ziel) => GeheZuOrt(ziel, 0);

    /// <summary>
    /// Wie oben; <paramref name="vorStrecke"/> = draussen schon frei gegangene, noch nicht geschriebene Strecke (Welle A 0.95.0,
    /// Halt vor einer Tuer): sie zaehlt zu den Schritten dieses einen Wegs.
    /// </summary>
    private StadtGrund GeheZuOrt(string ziel, double vorStrecke)
    {
        // Welle A 0.95.0: frei Gegangenes zuerst abschliessen (ein Ereignis), dann der neue Weg
        FreiHalt();
        if (ErstAussteigen())
        {
            // Welle A 0.73.0: im Bus (selbst gefahren) geht nur „Aussteigen“
            return StadtGrund.KeinWeg;
        }
        if (ImBus)
        {
            // Welle A 0.67.0 (Nico 5a): Antippen ueberspringt die Fahrt im Zeitraffer
            BusUeberspringen();
            return StadtGrund.Ok;
        }
        if (Etage > 0)
        {
            // Phase 13 Welle 5: hinaus geht es nur im Erdgeschoss an der Tuer
            Zeile = Etagen.NurUnten;
            Geaendert?.Invoke();
            return StadtGrund.KeinWeg;
        }
        // Welle A 0.81.0: wer zu einem Ort geht, steht vorher auf
        Aufstehen();
        if (ImInnenraum)
        {
            Verlassen();
        }
        if (Geht)
        {
            // Nachtrag 1 zu P7-12 (Wunsch 5): kein Sprung. Der laufende Weg steht schon ganz im
            // Protokoll (Uhr), darum geht die Figur ihn zu Ende und erst dann zum neuen Ziel
            _danach = ziel;
            Zeile = string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.DanachZu, Name(ziel));
            Geaendert?.Invoke();
            return StadtGrund.Ok;
        }
        var von = Jetzt.Ort;
        // von einem freien Punkt: Weg ueber das Laufraster bis vor die Tuer, die Schritte zaehlt dieser Weg
        List<(double X, double Y)>? frei = null;
        if (ImFreien && Szene.Ort(ziel) is { } zielOrt)
        {
            // Patch A 1.20.2: beim Halt vor einer Tuer liegt der Weg meist schon vorab vor (im Hintergrund gerechnet)
            frei = [.. MitWeg(() => LaufWegVorab((FigurX, FigurZ), (zielOrt.StehX, zielOrt.StehZ)))];
            if (frei.Count == 0 && vorStrecke > 0 && GeradeVorDieTuer(zielOrt))
            {
                // Welle A 0.95.0: frei bis kurz vor die Tuer gegangen (die Wegsuche findet so nah keinen Weg): das letzte Stueck gerade
                frei.Add((zielOrt.StehX, zielOrt.StehZ));
            }
            if (frei.Count == 0 && !(Math.Abs(FigurX - zielOrt.StehX) < 0.01 && Math.Abs(FigurZ - zielOrt.StehZ) < 0.01))
            {
                Zeile = SpielProbeTexte.NichtErreichbar;
                Geaendert?.Invoke();
                return StadtGrund.KeinWeg;
            }
        }
        var ergebnis = Schreiben(() => frei is null ? Stadt.Gehen(Ablauf, ziel) : Stadt.Gehen(Ablauf, ziel, Schritte(frei, vorStrecke)));
        if (ergebnis is null)
        {
            return StadtGrund.KeinProfil;
        }
        if (!ergebnis.Ok)
        {
            Zeile = StadtTexte.Grund(ergebnis.Grund);
            Geaendert?.Invoke();
            return ergebnis.Grund;
        }
        WegLeeren();
        Knoepfe = [];
        if (frei is not null)
        {
            _weg.AddRange(frei);
        }
        else if (!StadtSzene.QuerenAltFuerTests && Szene.Ort(ziel) is { } zielOrt2
            && MitWeg(() => LaufWegVorab((FigurX, FigurZ), (zielOrt2.StehX, zielOrt2.StehZ))) is { Count: > 0 } lauf)
        {
            // Patch A 0.75.1 (Sammelliste 342): von Ort zu Ort zeichnet die Figur den Weg ueber Gehwege und Uebergaenge
            // (Laufraster). Bis A 0.75.0 ging sie die Zellen des Stadt-Rasters ab und lief dabei mitten ueber Strassen. Die
            // Schritte und die Spielzeit rechnet weiter das Stadt-Raster (Regel des Spiels unveraendert), nur der Weg im Bild ist neu.
            _weg.AddRange(lauf);
        }
        else
        {
            var zellen = Stadt.Weg(von, ziel)!.Zellen;
            _weg.AddRange(zellen.Skip(1).Select(z => ((z.X + 0.5) * Stadt.Zelle, (z.Y + 0.5) * Stadt.Zelle)));
            if (Szene.Ort(ziel) is { } o)
            {
                // die letzten Meter von der Tuerzelle auf den Stehplatz vor der Tuer
                _weg.Add((o.StehX, o.StehZ));
            }
        }
        ImFreien = false;
        _zielOrt = ziel;
        Vorbereiten(ziel);
        var daten = ergebnis.Daten!;
        Zeile = string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.Unterwegs, Name(ziel)) + " "
            + string.Format(CultureInfo.InvariantCulture, StadtTexte.Wegdauer, daten["schritte"], daten["minuten"]);
        if (_weg.Count == 0)
        {
            Ankommen();
        }
        Geaendert?.Invoke();
        return StadtGrund.Ok;
    }

    /// <summary>Schritte eines freien Wegs: seine Laenge in Zellen des Stadt-Rasters, aufgerundet.</summary>
    public long Schritte(IReadOnlyList<(double X, double Y)> weg) => Schritte(weg, 0);

    /// <summary>Wie oben mit <paramref name="vorStrecke"/> davor (Welle A 0.95.0: frei gegangen bis vor die Tuer).</summary>
    private long Schritte(IReadOnlyList<(double X, double Y)> weg, double vorStrecke) =>
        (long)Math.Ceiling(((Wegsuche.Laenge((FigurX, FigurZ), weg) + vorStrecke) / Stadt.Zelle) - 1e-9);

    /// <summary>
    /// Zum Bodenpunkt gehen. Im Innenraum ohne Spielzeit; in der Stadt (Nachtrag 1, Wunsch 3) ueber
    /// Strassen, Wege, Wiese und Parks, nicht durch Haeuser, Wasser und Gleis (nur Bruecken und
    /// Uebergaenge). Die Schritte kosten Spielzeit wie ein Weg zu einem Ort (Ereignis stadt_gelaufen).
    /// </summary>
    public bool GeheZu(double x, double z) => Gemessen(() => GeheZuPunkt(x, z));

    private bool GeheZuPunkt(double x, double z)
    {
        FreiHalt();
        if (ErstAussteigen())
        {
            // Welle A 0.73.0 (E1): Antippen der Stadt waehrend der Fahrt aendert nichts
            return false;
        }
        if (ImBus)
        {
            BusUeberspringen();
            return true;
        }
        // Welle A 0.81.0: woanders hin getippt = aufstehen und dorthin gehen
        Aufstehen();
        if (Innen is not { } innen)
        {
            return InDerStadtGehen(x, z);
        }
        if (Einrichten)
        {
            return EinrichtenTippen(x, z);
        }
        if (ZumPlatzTippen(innen, x, z, out var zumPlatz))
        {
            // Welle A 0.81.0 (Nico 1b, 3a): Stuhl am Schreibtisch oder Bett angetippt: hingehen, dann setzen bzw. hinlegen
            _zielInnen = innen;
            return zumPlatz;
        }
        // auf eine Person getippt: bis auf Reichweite heran (walk_path mit REACH), sonst zum Punkt
        var person = innen.PersonBei(x, z);
        var (zx, zz, reichweite) = person is not null ? (person.X, person.Z, Wege.Reichweite) : (x, z, 0d);
        if (person is null && RaumRegel && Wohnung.MoebelBei(Ablauf.Stand, x, z) is { } mr
            && WegInDenRaum(innen, mr.X, mr.Y, Py.F(mr.W), Py.F(mr.H), Wohnung.Vorn(mr.Dreh), Wohnung.Begehbar.Contains(mr.Typ)) is { } raumWeg)
        {
            // Sammelliste 383: durch die Tuer vor die Vorderseite (nie ueber die Wand), erst dort oeffnet es sich
            WegLeeren();
            _weg.AddRange(raumWeg);
            if (raumWeg.Count == 0)
            {
                InnenText();
            }
            Geaendert?.Invoke();
            return raumWeg.Count > 0;
        }
        if (person is null && Ort == SpielDaten.OrtZuhause && Wohnung.MoebelBei(Ablauf.Stand, x, z) is { } m)
        {
            // auf ein Moebel: bis neben das Moebel (furniture_near prueft 0,9 vom Rand)
            (zx, zz) = (m.X + (Py.F(m.W) / 2), m.Y + (Py.F(m.H) / 2));
            reichweite = Wohnung.MoebelReichweite + (Math.Min(Py.F(m.W), Py.F(m.H)) / 2);
        }
        else if (person is null && innen.WareBei(x, z) is { } ware)
        {
            // W7: auf eine Ware im Geschaeft: bis neben die Auslage
            (zx, zz) = (Py.F(ware["x"]) + (Py.F(ware["w"]) / 2), Py.F(ware["y"]) + (Py.F(ware["h"]) / 2));
            reichweite = Wohnung.MoebelReichweite + (Math.Min(Py.F(ware["w"]), Py.F(ware["h"])) / 2);
        }
        var weg = MitWeg(() => innen.Weg(FigurX, FigurZ, zx, zz, reichweite));
        if (person is not null && weg.Count == 0 && AbstandsPunkt(innen, person) is { } abstand)
        {
            // Weisung P12-197: steht die Figur schon zu nah an der Person, tritt sie bis auf AnsprechAbstand zurueck
            weg = MitWeg(() => innen.Weg(FigurX, FigurZ, abstand.X, abstand.Z));
        }
        else if (person is null && !BodenAlt.Value)
        {
            // Weisung P12-253 (Bild 11): endet der Weg zu einem Bodenpunkt naeher als AnsprechAbstand an einer Person (Wege
            // sperrt nur deren Halbmesser 0,5), durchdringen sich beide; die Figur bleibt dann auf AnsprechAbstand stehen
            var (ex, ez) = weg.Count > 0 ? weg[^1] : (FigurX, FigurZ);
            if (innen.Personen.Where(p => Math.Sqrt(((p.X - ex) * (p.X - ex)) + ((p.Z - ez) * (p.Z - ez))) < AnsprechAbstand)
                    .OrderBy(p => ((p.X - ex) * (p.X - ex)) + ((p.Z - ez) * (p.Z - ez))).FirstOrDefault() is { } nah
                && AbstandsPunkt(innen, nah, ex, ez) is { } zurueck)
            {
                weg = MitWeg(() => innen.Weg(FigurX, FigurZ, zurueck.X, zurueck.Z));
            }
        }
        WegLeeren();
        _weg.AddRange(weg);
        if (weg.Count == 0)
        {
            // schon da (oder nicht erreichbar): Text zum Platz
            if (Math.Abs(FigurX - x) + Math.Abs(FigurZ - z) > 1.5 && person is null)
            {
                Zeile = SpielProbeTexte.NichtErreichbar;
                Knoepfe = [];
            }
            else
            {
                InnenText();
            }
        }
        Geaendert?.Invoke();
        return weg.Count > 0;
    }

    /// <summary>
    /// Weisung P12-197: so weit (Mitte zu Mitte) steht die Figur beim Ansprechen mindestens von einer Person weg. Zwei stehende
    /// Figuren reichen je <see cref="FigurHalbmesser"/> von ihrer Mitte (Arme), dazu 0,02 Spielraum wie bei den Sitzenden.
    /// </summary>
    public const double AnsprechAbstand = (2 * FigurHalbmesser) + 0.02 + 0.03;

    /// <summary>Groesster waagrechter Abstand einer Ecke der stehenden Figur von ihrer Mitte im Innenraum (gemessen 0,515, Test).</summary>
    public const double FigurHalbmesser = 0.52;

    private static readonly AsyncLocal<bool> AnsprechenAlt = new();

    /// <summary>Nur Gegenprobe: ohne Zuruecktreten (Stand A 0.65.0).</summary>
    public static void AnsprechenAltFuerTests(bool an) => AnsprechenAlt.Value = an;

    private static readonly AsyncLocal<bool> BodenAlt = new();

    /// <summary>Nur Gegenprobe: ein Bodenpunkt nah an einer Person ohne Zuruecktreten (Stand A 0.75.0 vor Weisung P12-253).</summary>
    public static void BodenAltFuerTests(bool an) => BodenAlt.Value = an;

    /// <summary>Stelle mit <see cref="AnsprechAbstand"/> zur Person, wenn die Figur naeher steht (zuerst auf der Seite der Figur, dann gedreht), sonst null.</summary>
    private (double X, double Z)? AbstandsPunkt(Innenraum innen, InnenPerson person) => AbstandsPunkt(innen, person, FigurX, FigurZ);

    /// <summary>Wie oben, von der Stelle (<paramref name="vonX"/>, <paramref name="vonZ"/>) aus statt von der Figur.</summary>
    private static (double X, double Z)? AbstandsPunkt(Innenraum innen, InnenPerson person, double vonX, double vonZ)
    {
        var (dx, dz) = (vonX - person.X, vonZ - person.Z);
        var a = Math.Sqrt((dx * dx) + (dz * dz));
        if (AnsprechenAlt.Value || a >= AnsprechAbstand)
        {
            return null;
        }
        var grund = a > 1e-6 ? Math.Atan2(dz, dx) : Math.PI / 2;
        foreach (var schritt in new[] { 0, 1, -1, 2, -2, 3, -3, 4 })
        {
            var w = grund + (schritt * Math.PI / 4);
            var (x, z) = (person.X + (Math.Cos(w) * AnsprechAbstand), person.Z + (Math.Sin(w) * AnsprechAbstand));
            // Weisung P12-253: auch keiner anderen Person naeher als AnsprechAbstand
            if (Wege.KannStehen(x, z, innen.Lauf)
                && innen.Personen.All(q => ReferenceEquals(q, person) || Math.Sqrt(((q.X - x) * (q.X - x)) + ((q.Z - z) * (q.Z - z))) >= AnsprechAbstand - 1e-9))
            {
                return (x, z);
            }
        }
        return null;
    }

    /// <summary>Python site des Innenraums (buero, zuhause, filiale, Kundenort, serverfarm), null in der Stadt.</summary>
    public string? Ort => Innen?.Ort;

    private bool InDerStadtGehen(double x, double z)
    {
        if (Geht)
        {
            // Nachtrag 1 zu P7-12 (Wunsch 5): wie bei einem Ort erst nach der Ankunft weiter
            _danach = (x, z);
            Zeile = SpielProbeTexte.DanachDorthin;
            Geaendert?.Invoke();
            return true;
        }
        // Welle Q2: auf einen Questgeber draussen getippt: bis vor ihn
        (x, z) = ZielBeimQuestgeber(x, z);
        // Welle A 0.73.0: auf eine Haltestelle getippt: bis auf ihren Wartplatz
        (x, z) = ZielAnHaltestelle(x, z);
        var weg = MitWeg(() => Szene.LaufWeg((FigurX, FigurZ), (x, z)));
        if (weg.Count == 0 && QuestgeberImFreien())
        {
            // schon beim Questgeber
            Geaendert?.Invoke();
            return false;
        }
        if (weg.Count == 0)
        {
            Zeile = SpielProbeTexte.NichtErreichbar;
            Geaendert?.Invoke();
            return false;
        }
        var schritte = Math.Max(1, Schritte(weg));
        var ergebnis = Schreiben(() => Stadt.Laufen(Ablauf, schritte));
        if (ergebnis is null)
        {
            return false;
        }
        if (!ergebnis.Ok)
        {
            Zeile = StadtTexte.Grund(ergebnis.Grund);
            Geaendert?.Invoke();
            return false;
        }
        WegLeeren();
        _weg.AddRange(weg);
        _zielOrt = null;
        ImFreien = true;
        Knoepfe = [];
        Zeile = string.Format(CultureInfo.InvariantCulture, StadtTexte.Wegdauer, ergebnis.Daten!["schritte"], ergebnis.Daten["minuten"]) + ".";
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Figur um <paramref name="sekunden"/> weiterbewegen; true, solange sie geht.</summary>
    public bool Fortschreiten(double sekunden)
    {
        // Welle A 0.93.0: Gehen beendete Ducken und Kriechen; seit A 0.99.0 (Sammelliste 400) geht die Haltung langsamer mit
        KoerperBeimGehen();
        if (_weg.Count == 0)
        {
            return false;
        }
        _imBild = true;
        var haltung = Koerper;
        try
        {
            return Weiter(sekunden * HaltungTempo(haltung));
        }
        finally
        {
            _imBild = false;
            KoerperNachSchritt(haltung);
        }
    }

    // ---- Messung (Weisung P7-15) ----

    private double _aktionenMs;
    private bool _imBild;
    private bool _inAktion;

    /// <summary>
    /// Zeit in Aktionen der Oberflaeche (Gehen zu einem Ort oder Punkt, Warten, Betreten, Knopf, Verlassen) seit dem
    /// letzten Abruf, ohne die Aktionen, die beim Zeichnen eines Bildes entstehen (die zaehlen dort als Logik).
    /// </summary>
    public double AktionenMessen()
    {
        var wert = _aktionenMs;
        _aktionenMs = 0;
        return wert;
    }

    private double _wegMs;
    private double _ereignisMs;

    /// <summary>
    /// Weisung P7-16: Teile der Aktionen seit dem letzten Abruf: Wegsuche (Stadt und Innenraum) und
    /// Ereignis schreiben (Pruefen, Spielablauf, Datenbank). Sie stecken schon in <see cref="AktionenMessen"/>.
    /// </summary>
    public (double WegMs, double EreignisMs, double LesenMs) TeileMessen()
    {
        // Welle A 1.41.0 (Weisung P12-548 Punkt 4): dazu die Zeit mit Lesen aus der Datenbank (und Warten auf den Schreiber)
        var wert = (_wegMs, _ereignisMs, SpielDatenbank.LesenMsAbholen());
        _wegMs = 0;
        _ereignisMs = 0;
        return wert;
    }

    private T MitEreignis<T>(Func<T> schreiben)
    {
        var beginn = System.Diagnostics.Stopwatch.GetTimestamp();
        try
        {
            return schreiben();
        }
        finally
        {
            _ereignisMs += System.Diagnostics.Stopwatch.GetElapsedTime(beginn).TotalMilliseconds;
        }
    }

    private T MitWeg<T>(Func<T> suche)
    {
        var beginn = System.Diagnostics.Stopwatch.GetTimestamp();
        try
        {
            return suche();
        }
        finally
        {
            _wegMs += System.Diagnostics.Stopwatch.GetElapsedTime(beginn).TotalMilliseconds;
        }
    }

    private T Gemessen<T>(Func<T> aktion)
    {
        if (_imBild || _inAktion)
        {
            return aktion();
        }
        var beginn = System.Diagnostics.Stopwatch.GetTimestamp();
        _inAktion = true;
        try
        {
            return aktion();
        }
        finally
        {
            _inAktion = false;
            _aktionenMs += System.Diagnostics.Stopwatch.GetElapsedTime(beginn).TotalMilliseconds;
        }
    }

    /// <summary>
    /// Zurueckgelegter Weg der Figur (Sammelliste 125): nur er bestimmt das Bild der Schrittbewegung, nie die Uhr.
    /// Setzen nur im Start-Test (fester Weg fuer gleiche Bilder).
    /// </summary>
    public double Schrittweg { get; set; }

    /// <summary>Weg eines Doppelschritts in der Stadt (bei Tempo 3,5 rund 2,5 Doppelschritte je Sekunde).</summary>
    public const double ZyklusStadt = 1.4;

    /// <summary>Weg eines Doppelschritts: in der Stadt <see cref="ZyklusStadt"/>, innen 1,5 Figurhoehen.</summary>
    public double Zyklus => ImInnenraum ? 1.5 * Probe.Innenraum.FigurHoehe : ZyklusStadt;

    /// <summary>Bewegung der Figur: in der Stadt Rennen, in den Innenraeumen Gehen (Nico 1a, Weisung P8-14).</summary>
    public string Bewegung => ImInnenraum ? Figur.Gehen : Figur.Rennen;

    /// <summary>Bild der Schrittbewegung (0 bis <see cref="Figur.Bilder"/> - 1) nach dem Weg, -1 = steht.</summary>
    public int SchrittBild => (Geht && !ImBus) || FreiUnterwegs || ZugFigurGeht || Mitfahrt is MitfahrtStufe.SteigtEin or MitfahrtStufe.SteigtAus ? BildNachWeg(Schrittweg, Zyklus) : -1;

    /// <summary>Bild der Bewegung nach dem Weg <paramref name="weg"/> bei Doppelschritt <paramref name="zyklus"/>.</summary>
    public static int BildNachWeg(double weg, double zyklus) =>
        (int)((((weg / zyklus) % 1.0) + 1.0) % 1.0 * Figur.Bilder) % Figur.Bilder;

    private bool Weiter(double sekunden)
    {
        if (ImBus)
        {
            return BusWeiter(sekunden);
        }
        // Welle A 1.6.0 (Sammelliste 443): vor einer geschlossenen Tuer bleibt die Figur stehen
        if (ImInnenraum)
        {
            WegVorTuerKuerzen();
        }
        var rest = sekunden * Tempo * TempoFaktor;
        var halbVorher = Math.Floor(Schrittweg / (Zyklus / 2));
        Schrittweg += rest;
        while (rest > 0 && _weg.Count > 0)
        {
            var (zx, zz) = _weg[0];
            var dx = zx - FigurX;
            var dz = zz - FigurZ;
            var weite = Math.Sqrt((dx * dx) + (dz * dz));
            if (weite > 1e-6)
            {
                FigurRichtung = (float)(Math.Atan2(dx, dz) * 180 / Math.PI);
            }
            if (weite <= rest)
            {
                FigurX = (float)zx;
                FigurZ = (float)zz;
                rest -= weite;
                _weg.RemoveAt(0);
                if (BusPunktErreicht())
                {
                    // Welle A 0.67.0: an der Haltestelle angekommen, ab dem naechsten Bild faehrt der Bus
                    rest = 0;
                }
            }
            else
            {
                FigurX += (float)(dx / weite * rest);
                FigurZ += (float)(dz / weite * rest);
                rest = 0;
            }
        }
        Schrittweg -= rest;
        // Phase 8 W8: zwei Schritte je Doppelschritt (Bild 0 und 8 von 16)
        if (Ton is not null && Math.Floor(Schrittweg / (Zyklus / 2)) != halbVorher)
        {
            Ton.Invoke(new Tonanlass(Anlass.Schritt, Boden));
        }
        if (_weg.Count == 0)
        {
            Ankommen();
        }
        return _weg.Count > 0;
    }

    /// <summary>Sofort ans Ziel (ohne 3D und im Start-Test).</summary>
    public void SofortAnkommen()
    {
        while (Fortschreiten(1000))
        {
        }
    }

    /// <summary>Tag, an dem der Hinweis "Es ist 23 Uhr …" schon stand (einmal je Tag).</summary>
    private long _uhrStehtTag = -1;

    /// <summary>W10 (Weisung P8-34, Nico 2c): steht die Uhr seit diesem Weg, einmal je Tag den Hinweis davor.</summary>
    private string MitUhrHinweis(string zeile)
    {
        var jetzt = Jetzt;
        if (jetzt.Uhr < Stadt.UhrSteht || _uhrStehtTag == jetzt.Tag)
        {
            return zeile;
        }
        _uhrStehtTag = jetzt.Tag;
        return StadtTexte.UhrSteht + "\n" + zeile;
    }

    private void Ankommen()
    {
        if (ImInnenraum)
        {
            // Welle A 0.81.0: war ein Stuhl oder Bett das Ziel, setzt bzw. legt sich die Figur
            if (!AmPlatzAngekommen())
            {
                InnenText();
            }
        }
        else if (_zielOrt is { } ort)
        {
            Zeile = MitUhrHinweis(OrtZeile(ort));
            _zielOrt = null;
            AussenKnoepfe(ort);
            NeueSzene();
            Vorbereiten(ort);
            if (_danachZu is { } weiter && weiter == ort)
            {
                // "Zur Arbeit" / "Zurueck ins Buero": am Ziel gleich hinein
                _danachZu = null;
                Betreten();
            }
        }
        else if (ImFreien && !QuestgeberImFreien())
        {
            Zeile = MitUhrHinweis(SpielProbeTexte.ImFreien);
        }
        Geaendert?.Invoke();
        if (_danach is { } naechstes)
        {
            // das beim Gehen getippte Ziel: von hier aus weiter (nicht, wenn die Figur hineingegangen ist)
            _danach = null;
            if (!ImInnenraum && naechstes is string naechsterOrt)
            {
                GeheZu(naechsterOrt);
            }
            else if (!ImInnenraum && naechstes is ValueTuple<double, double> punkt)
            {
                InDerStadtGehen(punkt.Item1, punkt.Item2);
            }
        }
    }

    /// <summary>Zeile vor einem Ort: offen bis, immer offen, geschlossen (oeffnet um / heute nicht mehr).</summary>
    public string OrtZeile(string id)
    {
        var inv = CultureInfo.InvariantCulture;
        var name = Name(id);
        var uhr = Jetzt.Uhr;
        if (Stadt.Oeffnungszeit(id) is not { } zeit)
        {
            return string.Format(inv, SpielProbeTexte.ImmerOffen, name) + Innenraum(id);
        }
        if (Stadt.Offen(id, uhr))
        {
            return string.Format(inv, SpielProbeTexte.Offen, name, Stadt.Uhrzeit(zeit.Zu)) + Innenraum(id);
        }
        var oeffnet = zeit.Auf > uhr && zeit.Auf <= Stadt.Abend;
        return name + ": " + (oeffnet ? StadtTexte.Grund(StadtGrund.Geschlossen, Stadt.Uhrzeit(zeit.Auf)) : StadtTexte.OeffnetNichtMehr);
    }

    // der Ortsname steht schon vorn in der Zeile (Nachtrag 1: nicht doppelt)
    private string Innenraum(string id) => HatInnenraum(id) ? "" : " " + SpielProbeTexte.KeinInnenraum;

    /// <summary>Hat der Ort einen Innenraum (W5: Buero, Zuhause, Kunde, Filiale, Serverfarm)?</summary>
    public bool HatInnenraum(string id) =>
        !Stadt.OhneInnenraum(id) && Szene.Ort(id)?.Ansicht is { } ansicht && Probe.Innenraum.OrtFuer(ansicht) is { } ort
        && (ort != Probe.Innenraum.Serverfarm || Innenraeume is not null)
        && (ort != SpielDaten.OrtZuhause || Wohnung.Bleibe(Ablauf.Stand.Wohnung, Ablauf.Stand.Inhalt) is not null);

    public bool KannWarten => !ImInnenraum && !ImFreien && !Geht && Stadt.WartenPruefen(Ablauf.Stand).Ok;

    public bool KannBetreten => !ImInnenraum && !ImFreien && !Geht && HatInnenraum(Jetzt.Ort) && Stadt.Betreten(Ablauf.Stand) == StadtGrund.Ok;

    /// <summary>Vor dem geschlossenen Ort bis zur Oeffnung warten (Ereignis stadt_gewartet).</summary>
    public StadtGrund Warten() => Gemessen(WartenOhneMessung);

    private StadtGrund WartenOhneMessung()
    {
        FreiHalt();
        if (Schreiben(() => Stadt.Warten(Ablauf)) is not { } ergebnis)
        {
            return StadtGrund.KeinProfil;
        }
        Zeile = ergebnis.Ok ? OrtZeile(Jetzt.Ort) : StadtTexte.Grund(ergebnis.Grund);
        Geaendert?.Invoke();
        return ergebnis.Grund;
    }

    public bool Betreten() => Gemessen(BetretenOhneMessung);

    private bool BetretenOhneMessung()
    {
        // Welle A 0.95.0: nach freiem Gehen vor der Tuer den kurzen Rest gleich zu Ende gehen
        // Welle A 1.22.0 (V2, E1): waehrend der Szene am Bahnhof nicht hineingehen
        if (ZugszeneAktiv && !ZugSperreAus.Value)
        {
            return false;
        }
        TuerWegBeenden();
        if (!KannBetreten)
        {
            return false;
        }
        var ansicht = Szene.Ort(Jetzt.Ort)?.Ansicht;
        var fest = FestJetzt();
        var innen = Vorbereitet(ansicht, fest);
        if (innen is null && Probe.Innenraum.Bauen(ansicht, Sicht(Ablauf.Stand), Innenraeume, Grafik, GeschaefteDaten, fest, Feste, Szene.Jahreszeit) is { } gebaut)
        {
            innen = gebaut;
            InDenVorrat(gebaut);
        }
        if (innen is null)
        {
            return false;
        }
        WegLeeren();
        Innen = innen;
        EinrichtenBeenden();
        FigurX = innen.StartX;
        FigurZ = innen.StartZ;
        FigurRichtung = 90;
        InnenText();
        Ton?.Invoke(new Tonanlass(Anlass.TuerAuf));
        InnenGeaendert?.Invoke();
        Geaendert?.Invoke();
        SzeneVorbereiten();
        // Phase 13 W5: die Etagen, die man von hier aus erreicht, im Hintergrund vorbereiten (ohne Etagen: nichts)
        EtagenVorbereiten();
        return true;
    }

    /// <summary>
    /// Weisung P8-55 (W12): vorbereitete Innenraeume je Ansicht mit ihrer Inhalts-Signatur
    /// (<see cref="Probe.Innenraum.InhaltSignatur"/>). Ein Eintrag bleibt, bis ein anderer Inhalt ihn ersetzt.
    /// </summary>
    private readonly Dictionary<string, (string Signatur, Task<Innenraum?> Aufgabe)> _vorrat = new(StringComparer.Ordinal);

    /// <summary>Inhalts-Signatur des Innenraums zur Ansicht beim jetzigen Spielstand, Festzeit und Jahreszeit (null = keiner).</summary>
    /// <summary>Welle A 1.41.0: liegt zur Ansicht schon ein Innenraum mit dieser Signatur im Vorrat? (unter Sperre, der Vorrat wird auch im Hintergrund gefuellt)</summary>
    private bool ImVorrat(string ansicht, string signatur)
    {
        lock (_vorrat)
        {
            return _vorrat.TryGetValue(ansicht, out var da) && da.Signatur == signatur;
        }
    }

    private string? InnenSignatur(string? ansicht, string? fest) =>
        Probe.Innenraum.OrtFuer(ansicht) is null ? null
        : Probe.Innenraum.InhaltSignatur(ansicht, Sicht(Ablauf.Stand), Innenraeume, GeschaefteDaten, fest, Szene.Jahreszeit);

    /// <summary>
    /// Weisung P7-16: den Innenraum eines Orts ausserhalb des Oberflaechen-Threads vorbereiten (Grundriss,
    /// Netze, Laufraster), solange die Figur hingeht oder davor steht. Gebaut wird aus einer Kopie des
    /// Spielstands. Weisung P8-55 (W12): wiedererkannt wird er an seiner Inhalts-Signatur (vorher nur bei
    /// demselben Spielstand, nach jedem Ereignis passte die Vorbereitung nicht mehr); ist schon ein Innenraum
    /// mit derselben Signatur da, geschieht nichts.
    /// </summary>
    public void Vorbereiten(string? ort)
    {
        var ansicht = ort is null ? null : Szene.Ort(ort)?.Ansicht;
        var fest = FestJetzt();
        if (InnenSignatur(ansicht, fest) is not { } signatur || ImVorrat(ansicht!, signatur))
        {
            return;
        }
        var kopie = Ablauf.Stand.Kopie();
        var (innenraeume, grafik, geschaefte, feste, jahreszeit) = (Innenraeume, Grafik, GeschaefteDaten, Feste, Szene.Jahreszeit);
        var aufgabe = Task.Run(() =>
        {
            var innen = Probe.Innenraum.Bauen(ansicht, Sicht(kopie), innenraeume, grafik, geschaefte, fest, feste, jahreszeit);
            innen?.Vorbereiten();
            return innen;
        });
        lock (_vorrat)
        {
            _vorrat[ansicht!] = (signatur, aufgabe);
        }
    }

    /// <summary>
    /// Weisung P8-55 (W12): alle Innenraeume der Stadt vorbereiten (beim Oeffnen der Spielseite), nacheinander in
    /// einem Hintergrund-Faden aus einer Kopie des Spielstands; fertig, wenn alle gebaut sind. Schon vorbereitete
    /// mit gleicher Signatur bleiben. Welle A 1.41.0 (Weisung P12-548 Punkt 2): auch die Signaturen rechnet der
    /// Hintergrund-Faden (aus derselben Kopie, aus der gebaut wird); im Oberflaechen-Faden bleibt nur die Kopie
    /// (vorher bis 33 ms je Betreten im Oberflaechen-Faden). Die Aufgabe scheitert nie (ein fehlerhafter Innenraum wird
    /// beim Betreten wie bisher neu gebaut).
    /// </summary>
    public Task AlleVorbereiten()
    {
        var fest = FestJetzt();
        var ansichten = Szene.Orte.Select(o => o.Ansicht).Where(a => Probe.Innenraum.OrtFuer(a) is not null)
            .Distinct(StringComparer.Ordinal).Select(a => a!).ToList();
        var kopie = Ablauf.Stand.Kopie();
        var sicht = Sicht(kopie);
        var (innenraeume, grafik, geschaefte, feste, jahreszeit) = (Innenraeume, Grafik, GeschaefteDaten, Feste, Szene.Jahreszeit);
        return Task.Run(async () =>
        {
            var neu = new List<(string Ansicht, TaskCompletionSource<Innenraum?> Fertig)>();
            List<Task> alle = [];
            try
            {
                foreach (var ansicht in ansichten)
                {
                    if (Probe.Innenraum.InhaltSignatur(ansicht, sicht, innenraeume, geschaefte, fest, jahreszeit) is not { } signatur)
                    {
                        continue;
                    }
                    lock (_vorrat)
                    {
                        if (_vorrat.TryGetValue(ansicht, out var da) && da.Signatur == signatur)
                        {
                            continue;
                        }
                        var quelle = new TaskCompletionSource<Innenraum?>(TaskCreationOptions.RunContinuationsAsynchronously);
                        _vorrat[ansicht] = (signatur, quelle.Task);
                        neu.Add((ansicht, quelle));
                    }
                }
            }
            finally
            {
                lock (_vorrat)
                {
                    alle = [.. _vorrat.Values.Select(v => (Task)v.Aufgabe)];
                }
            }
            foreach (var (ansicht, fertig) in neu)
            {
                try
                {
                    var innen = Probe.Innenraum.Bauen(ansicht, Sicht(kopie), innenraeume, grafik, geschaefte, fest, feste, jahreszeit);
                    innen?.Vorbereiten();
                    fertig.TrySetResult(innen);
                }
                catch (Exception e)
                {
                    fertig.TrySetException(e);
                }
            }
            try
            {
                await Task.WhenAll(alle).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // ein fehlerhafter Innenraum haelt das Vorladen nicht auf (er wird beim Betreten wie bisher neu gebaut)
            }
        });
    }

    /// <summary>Weisung P8-55 (W12): die schon gebauten Innenraeume des Vorrats (fuer das Hochladen in die Grafikkarte).</summary>
    /// <remarks>Darf aus dem Faden der Grafik gelesen werden (Abzug unter Sperre).</remarks>
    public IReadOnlyList<Innenraum> Vorrat
    {
        get
        {
            lock (_vorrat)
            {
                return [.. _vorrat.Values.Where(v => v.Aufgabe.IsCompletedSuccessfully && v.Aufgabe.Result is not null).Select(v => v.Aufgabe.Result!)];
            }
        }
    }

    /// <summary>Der vorbereitete Innenraum zur Ansicht, wenn sein Inhalt zum jetzigen Stand, Fest und Jahreszeit passt (sonst null).</summary>
    private Innenraum? Vorbereitet(string? ansicht, string? fest)
    {
        (string Signatur, Task<Innenraum?> Aufgabe) da;
        lock (_vorrat)
        {
            if (ansicht is null || !_vorrat.TryGetValue(ansicht, out da))
            {
                return null;
            }
        }
        if (InnenSignatur(ansicht, fest) != da.Signatur)
        {
            return null;
        }
        try
        {
            // laeuft sie noch, ist Warten nie laenger als neu bauen
            var innen = da.Aufgabe.GetAwaiter().GetResult();
            if (innen is not null)
            {
                VorbereitetGenommen++;
            }
            return innen;
        }
        catch (Exception)
        {
            lock (_vorrat)
            {
                _vorrat.Remove(ansicht);
            }
            return null;
        }
    }

    /// <summary>Weisung P8-55 (W12): einen eben gebauten Innenraum in den Vorrat legen (Betreten ohne Vorbereitung, Einrichten).</summary>
    private void InDenVorrat(Innenraum innen)
    {
        if (Probe.Innenraum.InhaltSignatur(innen.Ansicht, Sicht(Ablauf.Stand), Innenraeume, GeschaefteDaten, innen.Fest, innen.Jahreszeit) is { } signatur)
        {
            lock (_vorrat)
            {
                _vorrat[innen.Ansicht] = (signatur, Task.FromResult<Innenraum?>(innen));
            }
        }
    }

    /// <summary>Wie oft das Betreten den vorbereiteten Innenraum genommen hat (Start-Test, Tests).</summary>
    public int VorbereitetGenommen { get; private set; }

    /// <summary>Text und Knoepfe zum Platz der Figur im Innenraum (place_message/home_message).</summary>
    private void InnenText()
    {
        if (Innen is not { } innen)
        {
            return;
        }
        // Welle A 0.81.0: sitzend oder liegend gilt der Platz (am PC-Stuhl: direkt am Tisch)
        var (fx, fz) = MeinPlatz is { } platz && ReferenceEquals(innen, _platzInnen) ? (platz.Ort.X, platz.Ort.Z) : (FigurX, FigurZ);
        // Sammelliste 383: zu Hause nur Moebel aus dem Raum der Figur (Filter Nutzbar), sonst wie bisher
        var (titel, text, knoepfe) = RaumRegel ? Wohnung.Nachricht(fx, fz, Ablauf.Stand, Nutzbar(fx, fz)) : innen.Nachricht(fx, fz, Sicht(Ablauf.Stand));
        Zeile = text.Length > 0 ? titel + "\n" + text : titel;
        if (_notiz is { } notiz)
        {
            // W6: Hinweis einmal ueber dem Text (Python notices, z. B. "Feierabend nach Arbeitstag 3")
            Zeile = notiz.Titel + "\n" + notiz.Text + "\n\n" + Zeile;
            _notiz = null;
        }
        // Phase 12 Welle 1 (Nico 3b): am aufgestellten Kleiderschrank Text und Knopf (Name und Aussehen aendern)
        if (Ort == SpielDaten.OrtZuhause && Charakter.SchrankNahe(Ablauf.Stand, fx, fz, Nutzbar(fx, fz)) is not null)
        {
            if (knoepfe.Count == 0)
            {
                Zeile = Charakter.Ueberschrift + "\n" + Charakter.TextAmSchrank;
            }
            knoepfe = [.. knoepfe, (Charakter.Aktion, Charakter.KnopfOeffnen)];
        }
        // Welle A 1.6.0 (Sammelliste 443): an einer Raumtuer zuerst „Tür öffnen“/„Tür schließen“
        Knoepfe = [.. EtagenKnoepfe(TuerKnoepfe(innen, GlastuerKnoepfe(innen, HaltungKnoepfe(innen, SpielweltKnoepfe(innen, knoepfe, fx, fz)))))];
    }

    /// <summary>
    /// Phase 12 Welle 2 (Weisungen P12-3/P12-4): Knoepfe der Spielwelt im Innenraum. Zu Hause am Schreibtisch mit PC
    /// „PC benutzen“ (neben „Lernen“), am Buecherregal „Meine Reise“, an der Wohnungstuer mit angekommenen Paketen
    /// „Paket mitnehmen“; im eigenen Buero (und in der Filiale) an einem freien Schreibtisch „Firma öffnen“.
    /// </summary>
    private List<(string Aktion, string Name)> SpielweltKnoepfe(Innenraum innen, List<(string Aktion, string Name)> knoepfe, float fx, float fz)
    {
        var stand = Ablauf.Stand;
        if (Ort == SpielDaten.OrtZuhause)
        {
            if (Spielwelt.Nahe(stand, Spielwelt.PcTyp, fx, fz, Nutzbar(fx, fz)) is not null)
            {
                knoepfe = [.. knoepfe, (Spielwelt.AktionComputer, Spielwelt.KnopfComputer)];
            }
            if (Spielwelt.Nahe(stand, Spielwelt.RegalTyp, fx, fz, Nutzbar(fx, fz)) is not null)
            {
                if (knoepfe.Count == 0)
                {
                    Zeile = Zeile + "\n" + Spielwelt.AmRegalText;
                }
                knoepfe = [.. knoepfe, (Spielwelt.AktionReise, Spielwelt.KnopfReise)];
            }
            if (knoepfe.Any(k => k.Aktion == "buero") && Spielwelt.Angekommen(stand).Count is > 0 and var pakete)
            {
                // an der Wohnungstuer: das Paket steht draussen davor
                Zeile = Zeile + "\n" + Spielwelt.PaketText(pakete);
                knoepfe = [.. knoepfe, (Spielwelt.AktionPaket, Spielwelt.KnopfPaket)];
            }
        }
        else if ((Ort == SpielDaten.OrtBuero || Ort == SpielDaten.OrtFiliale) && Py.Wahr(stand.Firma) && knoepfe.Count == 0
            && innen.DekoNahe(Spielwelt.BueroTischTyp, fx, fz) is not null)
        {
            Zeile = Spielwelt.BueroTischTitel + "\n" + Spielwelt.AmBueroTischText;
            knoepfe = [(Spielwelt.AktionFirma, Spielwelt.KnopfFirma)];
        }
        return knoepfe;
    }

    /// <summary>Phase 12 Welle 2 (Nico 4a): Zahl der angekommenen Pakete vor der Haustuer (3D: Stapel, sonst 0).</summary>
    public int PaketeVorDerTuer => Spielwelt.Angekommen(Ablauf.Stand).Count;

    /// <summary>
    /// Phase 12 Welle 2: draussen vor der Wohnung mit angekommenen Paketen die Zeile „Paket vor der Haustür“ und der Knopf
    /// „Paket mitnehmen“; sonst keine Knoepfe (die Stadt hat ihre eigenen Knoepfe Betreten und Warten).
    /// </summary>
    private void AussenKnoepfe(string ort)
    {
        Knoepfe = [];
        if (Szene.Ort(ort)?.Ansicht == SpielDaten.OrtZuhause && PaketeVorDerTuer is > 0 and var pakete)
        {
            Zeile = Zeile + "\n" + Spielwelt.PaketText(pakete);
            Knoepfe = [(Spielwelt.AktionPaket, Spielwelt.KnopfPaket)];
        }
        // Welle Q2: Questgeber draussen, die zu diesem Ort gehoeren
        QuestgeberAmOrt(ort);
        // Welle A 0.88.0: am Bahnhof der Fahrplan
        FahrplanKnoepfe();
    }

    /// <summary>
    /// Phase 12 Welle 2: Pakete mitgenommen; im Haus Text und Knoepfe neu, draussen die Zeile mit dem Hinweis.
    /// </summary>
    public void PaketGenommen(int anzahl)
    {
        if (ImInnenraum)
        {
            InnenText();
            Zeile = Spielwelt.Mitgenommen(anzahl) + "\n\n" + Zeile;
        }
        else
        {
            Zeile = Spielwelt.Mitgenommen(anzahl);
            Knoepfe = [];
        }
        Geaendert?.Invoke();
    }

    private (string Titel, string Text)? _notiz;

    /// <summary>W6: Hinweis, der einmal ueber dem Text des Innenraums steht (Python self.notices).</summary>
    public void NotizSetzen(string titel, string text)
    {
        _notiz = (titel, text);
        InnenText();
        Geaendert?.Invoke();
    }

    /// <summary>Aktion eines Knopfs, die die Oberflaeche ausfuehrt (Auftrag, Feierabend, Lernen, Schlafen, Personal).</summary>
    public event Action<string>? Aktion;

    /// <summary>
    /// W6: nach einer Aenderung ausserhalb der Stadt (Ticket geloest, Firma, Abgleich) Szene, Innenraum,
    /// Text und Knoepfe neu bestimmen; die Figur bleibt stehen.
    /// </summary>
    public void Auffrischen()
    {
        NeueSzene();
        InnenNeu();
        InnenText();
        DraussenText();
        Geaendert?.Invoke();
    }

    /// <summary>
    /// Weisung P7-17: ein Spielschritt wurde nicht gespeichert, der Spielstand ist aus der Datenbank neu
    /// aufgebaut. Die Figur bleibt stehen (draussen am Ort des gespeicherten Stands), der Hinweis steht in der Zeile.
    /// </summary>
    public void Anhalten(string hinweis)
    {
        Aufstehen();
        WegLeeren();
        _danachZu = null;
        _danach = null;
        _zielOrt = null;
        if (!ImInnenraum)
        {
            ImFreien = false;
            var hier = Szene.Ort(Jetzt.Ort);
            FigurX = hier?.StehX ?? FigurX;
            FigurZ = hier?.StehZ ?? FigurZ;
        }
        NeueSzene();
        InnenNeu();
        Zeile = hinweis;
        Geaendert?.Invoke();
    }

    /// <summary>
    /// W6: nach dem Feierabend beginnt der neue Arbeitstag um 07:00 zu Hause (Stadt.Stand): hinaus,
    /// die Figur steht vor der Wohnung und geht gleich hinein.
    /// </summary>
    public void Neubeginn()
    {
        Aufstehen();
        WegLeeren();
        _danachZu = null;
        _danach = null;
        _zielOrt = null;
        ImFreien = false;
        Innen = null;
        EinrichtenBeenden();
        Knoepfe = [];
        NeueSzene();
        InnenGeaendert?.Invoke();
        var hier = Szene.Ort(Jetzt.Ort);
        FigurX = hier?.StehX ?? 0;
        FigurZ = hier?.StehZ ?? 0;
        FigurRichtung = 0;
        Zeile = OrtZeile(Jetzt.Ort);
        if (!Betreten())
        {
            Geaendert?.Invoke();
        }
    }

    /// <summary>
    /// Einen Knopf aus <see cref="Knoepfe"/> ausfuehren: "buero"/"zuhause" hinaus und zum Ort gehen (dort
    /// gleich hinein), alle anderen meldet <see cref="Aktion"/> an die Oberflaeche.
    /// </summary>
    public bool Knopf(string aktion) => Gemessen(() => KnopfOhneMessung(aktion));

    private bool KnopfOhneMessung(string aktion)
    {
        FreiHalt();
        if (!Knoepfe.Any(k => k.Aktion == aktion))
        {
            return false;
        }
        if (HaltungAktion(aktion))
        {
            // Welle A 0.81.0: Hinsetzen, Hinlegen, Aufstehen
            return true;
        }
        if (GlastuerAktion(aktion))
        {
            // Welle A 0.99.0: Glastuer am Serverschrank (nur Darstellung)
            return true;
        }
        if (TuerAktion(aktion))
        {
            // Welle A 1.6.0 (Sammelliste 443): Raumtuer oeffnen oder schliessen (nur Darstellung und Sperre)
            return true;
        }
        if (MitfahrtAktion(aktion))
        {
            // Welle A 0.73.0: Einsteigen, Aussteigen
            return true;
        }
        if (aktion.StartsWith(Etagen.AktionEtage, StringComparison.Ordinal) || aktion.StartsWith(Etagen.AktionFahrstuhl, StringComparison.Ordinal))
        {
            // Welle A 0.81.0: Treppe und Fahrstuhl nur stehend
            Aufstehen();
        }
        if (EtagenAktion(aktion))
        {
            // Phase 13 Welle 5: Treppe sofort, Fahrstuhl ueber das Fenster der Oberflaeche (Aktion)
            return true;
        }
        if (aktion is not ("zuhause" or "buero"))
        {
            // W6: Auftrag, Feierabend, Lernen, Schlafen, Personal fuehrt die Oberflaeche aus (run_action)
            Aktion?.Invoke(aktion);
            return true;
        }
        var ziel = aktion == "zuhause"
            ? Szene.Orte.FirstOrDefault(o => o.Ansicht == "zuhause")
            : Szene.Orte.FirstOrDefault(o => o.Ansicht == "buero");
        Verlassen();
        if (ziel is null)
        {
            return true;
        }
        if (GeheZu(ziel.Id) == StadtGrund.Ok)
        {
            _danachZu = ziel.Id;
            if (!Geht && Jetzt.Ort == ziel.Id)
            {
                _danachZu = null;
                Betreten();
            }
        }
        return true;
    }

    public void Verlassen() => Gemessen(() => { VerlassenOhneMessung(); return true; });

    private void VerlassenOhneMessung()
    {
        FreiHalt();
        if (!ImInnenraum)
        {
            return;
        }
        if (Etage > 0)
        {
            // Phase 13 Welle 5 (Plan P12-23b Abschnitt 5): hinaus geht es nur im Erdgeschoss an der Tuer
            Zeile = Etagen.NurUnten;
            Geaendert?.Invoke();
            return;
        }
        Aufstehen();
        AufenthaltDraussen();
        WegLeeren();
        Innen = null;
        Ton?.Invoke(new Tonanlass(Anlass.TuerZu));
        EinrichtenBeenden();
        Knoepfe = [];
        // Phase 8 W6: Stadt betreten = Aufbau einer Ansicht, die Festzeit neu fragen
        // Phase 8 W9: ebenso die Jahreszeit der Farben
        // Phase 9 W5: nach einem Umzug zeigt die Stadt die neue Wohnung (Modellteile mit Bedingung "wohnung")
        if ((FestJetzt() is var fest && fest != Szene.Fest) | (JahreszeitJetzt() is var jahreszeit && jahreszeit != Szene.Jahreszeit) | _szeneNachUmzug)
        {
            // Weisung P8-55 (W12): im Haus schon im Hintergrund gebaut (SzeneVorbereiten), sonst wie bisher jetzt
            Szene = SzeneVorbereitet(fest, jahreszeit) ?? StadtSzene.Bauen(Stadt, Ablauf.Stand, Grafik, fest, Feste, jahreszeit);
            SzeneGeaendert?.Invoke();
        }
        _szeneVorbereitung = null;
        _szeneNachUmzug = false;
        InnenGeaendert?.Invoke();
        var hier = Szene.Ort(Jetzt.Ort);
        FigurX = hier?.StehX ?? 0;
        FigurZ = hier?.StehZ ?? 0;
        FigurRichtung = 0;
        Zeile = OrtZeile(Jetzt.Ort);
        AussenKnoepfe(Jetzt.Ort);
        Geaendert?.Invoke();
    }

    private (string? Fest, Jahreszeit Jahreszeit, string Signatur, Task<StadtSzene> Aufgabe)? _szeneVorbereitung;

    /// <summary>Phase 9 W5: im Haus umgezogen, die Szene draussen ist neu zu bauen (im Hintergrund vorbereitet).</summary>
    private bool _szeneNachUmzug;

    /// <summary>
    /// Weisung P8-55 (W12, Teilplan 3.5): hat sich im Haus die Festzeit oder die Jahreszeit geaendert (Geraetedatum
    /// ueber Mitternacht), die Szene fuer das Hinausgehen schon jetzt im Hintergrund bauen (aus einer Kopie des
    /// Spielstands, mit allen Netzen). Draussen oder ohne Wechsel geschieht nichts. Die Oberflaeche ruft das im Takt.
    /// </summary>
    /// <summary>
    /// Welle Nachladen A 0.82.0 (Weisung P12-280): die Darstellung laedt Kacheln nach; im Hintergrund wird dann nur die
    /// Grundlage der naechsten Szene vorbereitet (<see cref="StadtSzene.GrundlageVorbereiten"/>), nie alle Netze auf einmal.
    /// </summary>
    public bool NurGrundlage { get; set; }

    public void SzeneVorbereiten()
    {
        if (!ImInnenraum)
        {
            return;
        }
        var fest = FestJetzt();
        var jahreszeit = JahreszeitJetzt();
        if (fest == Szene.Fest && jahreszeit == Szene.Jahreszeit && !_szeneNachUmzug)
        {
            return;
        }
        var signatur = StadtSzene.SignaturFuer(Stadt, Ablauf.Stand, fest);
        if (_szeneVorbereitung is { } da && da.Fest == fest && da.Jahreszeit == jahreszeit && da.Signatur == signatur)
        {
            return;
        }
        var (stadt, kopie, grafik, feste, nurGrundlage) = (Stadt, Ablauf.Stand.Kopie(), Grafik, Feste, NurGrundlage);
        _szeneVorbereitung = (fest, jahreszeit, signatur, Task.Run(() =>
        {
            var szene = StadtSzene.Bauen(stadt, kopie, grafik, fest, feste, jahreszeit);
            if (nurGrundlage)
            {
                // Welle Nachladen A 0.82.0: nur das immer Geladene, die Kacheln kommen beim Gehen
                szene.GrundlageVorbereiten();
            }
            else
            {
                szene.Vorbereiten();
            }
            // Engine-Welle A 1.4.0: ganz fertig (auch das Laufraster), ein Fehler bleibt in der Aufgabe wie bisher
            szene.FertigWarten();
            return szene;
        }));
    }

    /// <summary>
    /// Weisung P8-55 (W12): die Szene, die beim Hinausgehen voraussichtlich gezeigt wird (die im Haus fertig vorbereitete,
    /// sonst die jetzige); die Darstellung bereitet dafuer die Festgestalten vor.
    /// </summary>
    public StadtSzene SzeneDraussen => _szeneVorbereitung is { Aufgabe.IsCompletedSuccessfully: true } v ? v.Aufgabe.Result : Szene;

    /// <summary>Weisung P8-55 (W12): Szenen, die im Hintergrund schon gebaut waren und beim Hinausgehen genommen wurden.</summary>
    public int SzeneVorbereitetGenommen { get; private set; }

    /// <summary>Die im Haus vorbereitete Szene, wenn sie zu Festzeit, Jahreszeit und Spielstand passt (sonst null).</summary>
    /// <summary>Welle A 1.22.0: die vorbereitete Szene, wenn sie genau zu Stadt und Spielstand passt, sonst null.</summary>
    private StadtSzene? Passend(StadtSzene? vorbereitet, Stadt stadt, Spielstand stand)
    {
        if (vorbereitet is null)
        {
            return null;
        }
        var fest = FestJetzt();
        if (vorbereitet.Fest != fest || vorbereitet.Jahreszeit != JahreszeitJetzt() || vorbereitet.Spieltag != (stadt.VerkehrTag ?? stand.Tag)
            || vorbereitet.Signatur != StadtSzene.SignaturFuer(stadt, stand, fest))
        {
            return null;
        }
        ZielVorbereitetGenommen = true;
        return vorbereitet;
    }

    /// <summary>Welle A 1.22.0: wurde die im Hintergrund gebaute Zielstadt genommen (Tests und Start-Test)?</summary>
    public bool ZielVorbereitetGenommen { get; private set; }

    private StadtSzene? SzeneVorbereitet(string? fest, Jahreszeit jahreszeit)
    {
        if (_szeneVorbereitung is not { } da || da.Fest != fest || da.Jahreszeit != jahreszeit
            || da.Signatur != StadtSzene.SignaturFuer(Stadt, Ablauf.Stand, fest))
        {
            return null;
        }
        try
        {
            var szene = da.Aufgabe.GetAwaiter().GetResult();
            SzeneVorbereitetGenommen++;
            return szene;
        }
        catch (Exception)
        {
            return null;
        }
    }

    // ---- Einrichten der Wohnung (W5) -----------------------------------------

    /// <summary>Modus "Einrichten" in der Wohnung: Tippen waehlt Moebel und stellt sie auf.</summary>
    public bool Einrichten { get; private set; }

    /// <summary>Das gewaehlte Moebelstueck (Schluessel wie Python "stueck"), null = keins.</summary>
    public string? Ausgewaehlt { get; private set; }

    /// <summary>Vorschau beim Aufstellen (placement_preview) oder null.</summary>
    public PyObjekt? Vorschau { get; private set; }

    /// <summary>Farbe der Vorschau: "gruen" passt, "gelb" versperrt einen Weg, "rot" geht nicht.</summary>
    public string VorschauFarbe { get; private set; } = "";

    private (double X, double Y)? _vorschauPunkt;
    private long _vorschauDreh;

    public bool KannEinrichten => Ort == SpielDaten.OrtZuhause && !Geht;

    /// <summary>"Einrichten" / "Fertig".</summary>
    public void EinrichtenUmschalten()
    {
        if (Einrichten)
        {
            EinrichtenBeenden();
            InnenText();
        }
        else if (KannEinrichten)
        {
            // Welle A 0.81.0: zum Einrichten steht die Figur auf
            Aufstehen();
            Einrichten = true;
            Zeile = Wohnung.Bleibe(Ablauf.Stand.Wohnung, Ablauf.Stand.Inhalt)?["name"] as string ?? "";
            Knoepfe = [];
        }
        Geaendert?.Invoke();
    }

    private void EinrichtenBeenden()
    {
        Einrichten = false;
        Ausgewaehlt = null;
        Vorschau = null;
        _vorschauPunkt = null;
    }

    /// <summary>Moebel im Karton (stueck, Name), wie boxed_furniture.</summary>
    public List<(string Stueck, string Name)> ImKarton() =>
        Ort != SpielDaten.OrtZuhause ? [] : [.. Wohnung.ImKarton(Ablauf.Stand).Select(k =>
            (Py.Str(k.Stueck), Py.Str(Wohnung.MoebelStueck(k.Moebel, Ablauf.Stand.Inhalt)?["name"] ?? k.Stueck)))];

    /// <summary>Name des gewaehlten Moebels.</summary>
    public string? AusgewaehltName =>
        Ausgewaehlt is { } s && Ablauf.Stand.Moebel.Get(s) is { } id ? Wohnung.MoebelStueck(id, Ablauf.Stand.Inhalt)?["name"] as string : null;

    /// <summary>Steht das gewaehlte Moebel in der Wohnung (sonst im Karton)?</summary>
    public bool AusgewaehltSteht => Ausgewaehlt is { } s && Py.Hat(SpielDaten.Objekt(Wohnung.Einrichtung(Ablauf.Stand)["moebel"]), s);

    /// <summary>Ein Moebel waehlen (aus dem Karton: "Aufstellen", dann auf den Boden tippen).</summary>
    public void Waehlen(string stueck)
    {
        if (!Einrichten || Ablauf.Stand.Moebel.Get(stueck) is null)
        {
            return;
        }
        Ausgewaehlt = stueck;
        Vorschau = null;
        _vorschauPunkt = null;
        _vorschauDreh = Platz(stueck) is { } p ? Py.Int(p[2]) : 0;
        Zeile = (AusgewaehltName ?? stueck) + "\n" + (AusgewaehltSteht ? SpielProbeTexte.EinrichtenVerschieben : SpielProbeTexte.EinrichtenAufstellen);
        Geaendert?.Invoke();
    }

    private List<object?>? Platz(string stueck) =>
        SpielDaten.Get(SpielDaten.Objekt(Wohnung.Einrichtung(Ablauf.Stand)["moebel"]), stueck) as List<object?>;

    /// <summary>Liegt (x, z) in der Vorschau des gewaehlten Stuecks (dann stellt ein Tipp dort auf)?</summary>
    public bool InVorschau(double x, double z) => Vorschau is { } v && Ausgewaehlt is not null
        && Py.F(v["x"]) <= x && x <= Py.F(v["x"]) + Py.F(v["w"]) && Py.F(v["y"]) <= z && z <= Py.F(v["y"]) + Py.F(v["h"]);

    private bool EinrichtenTippen(double x, double z)
    {
        if (InVorschau(x, z))
        {
            // zweites Tippen auf die Vorschau stellt auf
            return Aufstellen();
        }
        var moebel = Wohnung.MoebelBei(Ablauf.Stand, x, z);
        if (moebel is not null && moebel.Stueck != Ausgewaehlt && Vorschau is null)
        {
            Waehlen(moebel.Stueck);
            return true;
        }
        if (Ausgewaehlt is not { } stueck)
        {
            if (moebel is not null)
            {
                Waehlen(moebel.Stueck);
                return true;
            }
            return false;
        }
        _vorschauPunkt = (x, z);
        VorschauRechnen(stueck);
        return true;
    }

    private void VorschauRechnen(string stueck)
    {
        if (_vorschauPunkt is not var (x, z))
        {
            return;
        }
        Vorschau = Wohnung.Vorschau(Ablauf.Stand, stueck, x, z, _vorschauDreh);
        var (text, farbe) = Wohnung.VorschauText(Vorschau);
        VorschauFarbe = farbe;
        Zeile = (AusgewaehltName ?? stueck) + "\n" + text;
        Geaendert?.Invoke();
    }

    /// <summary>"Aufstellen": die Vorschau wird zur Einrichtung (place_furniture_at).</summary>
    public bool Aufstellen()
    {
        if (Ausgewaehlt is not { } stueck || _vorschauPunkt is not var (x, z) || Vorschau is null || Py.Wahr(Vorschau["problem"]))
        {
            return false;
        }
        var dreh = _vorschauDreh;
        if (!Aendern(() => SpielAktionen.AufstellenBei(Ablauf.Stand, stueck, x, z, dreh)))
        {
            return false;
        }
        Vorschau = null;
        _vorschauPunkt = null;
        Waehlen(stueck);
        return true;
    }

    /// <summary>"Drehen": in der Vorschau eine Vierteldrehung, sonst das aufgestellte Moebel (rotate_furniture).</summary>
    public bool Drehen()
    {
        if (Ausgewaehlt is not { } stueck)
        {
            return false;
        }
        _vorschauDreh = (_vorschauDreh + 1) % 4;
        if (Vorschau is not null || !AusgewaehltSteht)
        {
            VorschauRechnen(stueck);
            return true;
        }
        var ok = Aendern(() => SpielAktionen.Drehen(Ablauf.Stand, stueck));
        if (ok)
        {
            Waehlen(stueck);
        }
        return ok;
    }

    /// <summary>
    /// Sammelliste 382 (Weisung P12-298, Nico): „Übernehmen“ gibt es, wenn das gewaehlte Moebel aufgestellt ist und keine
    /// Vorschau offen ist.
    /// </summary>
    public bool KannUebernehmen => Einrichten && Ausgewaehlt is not null && AusgewaehltSteht && Vorschau is null;

    /// <summary>
    /// Sammelliste 382: „Übernehmen“ bestaetigt den Platz: die Auswahl ist aufgehoben, das Einrichten bleibt offen („Fertig“
    /// verlaesst es erst). Nur Bedienung: der Platz ist schon mit „Aufstellen“ gespeichert, es entsteht kein Ereignis.
    /// </summary>
    public bool Uebernehmen()
    {
        if (!KannUebernehmen || UebernehmenAltFuerTests.Value)
        {
            return false;
        }
        var name = AusgewaehltName ?? Ausgewaehlt!;
        Ausgewaehlt = null;
        Vorschau = null;
        _vorschauPunkt = null;
        Zeile = PyFormat.Prozent(SpielProbeTexte.Uebernommen, name);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Gegenprobe Sammelliste 382 (AsyncLocal): wie bis A 0.89.0, es gibt kein „Übernehmen“.</summary>
    public static readonly AsyncLocal<bool> UebernehmenAltFuerTests = new();

    /// <summary>"In den Karton" (box_furniture).</summary>
    public bool InDenKarton()
    {
        if (Ausgewaehlt is not { } stueck || !AusgewaehltSteht)
        {
            return false;
        }
        var ok = Aendern(() => SpielAktionen.Einpacken(Ablauf.Stand, stueck));
        if (ok)
        {
            Waehlen(stueck);
        }
        return ok;
    }

    /// <summary>
    /// Phase 12 Welle 1 (Nico 3b): Rueckkaufpreis des gewaehlten Moebels (halber Preis, abgerundet wie Python sell_furniture);
    /// null, wenn nichts gewaehlt ist (die Startmatratze bringt 0 EUR, Weisung P12-7 1b).
    /// </summary>
    public long? AusgewaehltRueckkauf =>
        Einrichten && Ausgewaehlt is { } s && Wohnung.MoebelStueck(Ablauf.Stand.Moebel.Get(s), Ablauf.Stand.Inhalt) is { } m
            ? Wohnung.Rueckkauf(m, Ablauf.Stand.Inhalt) : null;

    /// <summary>
    /// Phase 12 Welle 1 (Nico 3b): das gewaehlte Moebel zum halben Preis zurueckverkaufen (aufgestellt oder im Karton,
    /// Ereignis moebel_verkauft wie Python). Danach ist nichts gewaehlt; Fehler stehen in der Zeile.
    /// </summary>
    public bool Verkaufen()
    {
        if (AusgewaehltRueckkauf is null || Ausgewaehlt is not { } stueck)
        {
            return false;
        }
        var name = AusgewaehltName ?? stueck;
        if (!AendernMit(() => Ablauf.MoebelVerkaufen(stueck)))
        {
            return false;
        }
        Ausgewaehlt = null;
        Vorschau = null;
        _vorschauPunkt = null;
        Zeile = PyFormat.Prozent(SpielProbeTexte.Verkauft, name);
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>
    /// W6: Weg oder Warten schreiben (Spielstand in der Datenbank). Laeuft ein anderer Vorgang, steht
    /// AbgleichTexte.Belegt in der Zeile und nichts ist geschrieben (null); ebenso bei einem Fehler des Spiels.
    /// </summary>
    private StadtErgebnis? Schreiben(Func<StadtErgebnis> aktion)
    {
        try
        {
            return MitEreignis(aktion);
        }
        catch (SpielBelegtAusnahme)
        {
            Zeile = AbgleichTexte.Belegt;
        }
        catch (SpielFehler e)
        {
            Zeile = e.Message;
        }
        Geaendert?.Invoke();
        return null;
    }

    /// <summary>
    /// Eine Aenderung des Spielstands ausfuehren (Ereignisse ueber den Spielablauf, also ueber den Weg
    /// aus W8). Fehler des Spiels stehen in der Zeile; laeuft ein anderer Vorgang, AbgleichTexte.Belegt.
    /// </summary>
    private bool Aendern(Func<List<(string Art, PyObjekt Daten)>> aktion) => AendernMit(() =>
    {
        var ereignisse = aktion();
        return ereignisse.Count > 0 ? Ablauf.Ausfuehren(ereignisse) : null;
    });

    /// <summary>Wie <see cref="Aendern"/>, aber mit einer Aktion des Spielablaufs (z. B. <see cref="Spielablauf.Umziehen"/>).</summary>
    private bool AendernMit(Func<PyObjekt?> schreiben)
    {
        try
        {
            MitEreignis(schreiben);
        }
        catch (SpielBelegtAusnahme)
        {
            Zeile = AbgleichTexte.Belegt;
            Geaendert?.Invoke();
            return false;
        }
        catch (SpielFehler e)
        {
            Zeile = e.Message;
            Geaendert?.Invoke();
            return false;
        }
        InnenNeu();
        return true;
    }

    // ---- Umziehen (Phase 9 W5, Weisung P9-11 Teil B, Sammelliste 179) ------------

    /// <summary>
    /// Umzug beim Einrichten wie Python _move (fisi_game_gui.py, mobile/src/spiel.py): <paramref name="miete"/> ist
    /// der Schalter aus Optionen &gt; Spiel, den die Oberflaeche einmal liest und auch fuer die Rueckfrage nimmt.
    /// Der Umzug laeuft ueber <see cref="Spielablauf.Umziehen"/> (Ereignis move_home); danach stehen alle Moebel
    /// im Karton, die Figur steht wieder an der Wohnungstuer (positions.pop(SITE_HOME)), nichts ist gewaehlt und
    /// der Modus "Einrichten" bleibt an. Fehler (zu wenig Geld) stehen in der Zeile.
    /// </summary>
    public bool Umziehen(object? wohnung, bool miete)
    {
        if (!Einrichten || Ort != SpielDaten.OrtZuhause)
        {
            return false;
        }
        if (!AendernMit(() => Ablauf.Umziehen(wohnung, miete)))
        {
            return false;
        }
        Ausgewaehlt = null;
        Vorschau = null;
        _vorschauPunkt = null;
        if (Innen is { } innen)
        {
            WegLeeren();
            FigurX = innen.StartX;
            FigurZ = innen.StartZ;
            FigurRichtung = 90;
        }
        // die Stadt zeigt die neue Wohnung erst beim Hinausgehen: Szene jetzt im Hintergrund bauen (wie W12)
        _szeneNachUmzug = true;
        SzeneVorbereiten();
        Zeile = Wohnung.Bleibe(Ablauf.Stand.Wohnung, Ablauf.Stand.Inhalt)?["name"] as string ?? "";
        Geaendert?.Invoke();
        return true;
    }

    /// <summary>Innenraum nach einer Aenderung neu bauen (Einrichtung, Boden), Figur bleibt stehen.</summary>
    private void InnenNeu()
    {
        if (Innen is not { } alt)
        {
            return;
        }
        // Phase 8 W6: dieselbe Festzeit wie beim Betreten (nie mitten in einer Ansicht wechseln)
        Innen = Probe.Innenraum.Bauen(alt.Ansicht, Sicht(Ablauf.Stand), Innenraeume, Grafik, GeschaefteDaten, alt.Fest, Feste, alt.Jahreszeit) ?? alt;
        if (!ReferenceEquals(Innen, alt))
        {
            InDenVorrat(Innen);
        }
        InnenGeaendert?.Invoke();
    }

    /// <summary>Szene neu bauen, wenn sich sichtbare Orte oder Modellteile geaendert haben.</summary>
    private void NeueSzene()
    {
        // Nachtrag 1 zu P7-13 (Wunsch 4): erst die Signatur vergleichen, nur bei einer Aenderung neu bauen
        // Phase 8 W6: die Festzeit der Szene bleibt (neu gefragt wird nur beim Betreten der Stadt)
        if (StadtSzene.SignaturFuer(Stadt, Ablauf.Stand, Szene.Fest) != Szene.Signatur)
        {
            Szene = StadtSzene.Bauen(Stadt, Ablauf.Stand, Grafik, Szene.Fest, Feste, Szene.Jahreszeit);
            SzeneGeaendert?.Invoke();
        }
    }
}
