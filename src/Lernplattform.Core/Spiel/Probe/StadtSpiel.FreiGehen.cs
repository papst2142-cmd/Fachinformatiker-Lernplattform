using System.Globalization;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Core.Texte;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 0.95.0 (Sammelliste 385 „frei gehen“, Weisung P12-306, Nico 1c 2a 3a 4a 5a): die Figur geht mit gehaltenen Tasten
/// (W/A/S/D am PC, spaeter der Stick am Handy) frei durch die Stadt und die Innenraeume. Die Rechnung der Richtung und des
/// Schritts mit Gleiten macht der Engine-Baustein <see cref="Steuerung"/>; hier steht nur das Spielwissen:
/// <list type="bullet">
/// <item>Sperre draussen wie die Wegsuche (Laufraster mit feiner Sperre: Haeuser, Wasser, Fahrbahn und Gleis nur an Uebergaengen,
/// Regel 342), dazu Questgeber (stehen bleiben auf <see cref="VorDemQuestgeber"/>) und noch nicht geladene Kacheln;
/// drinnen das Raster der Wege (Waende, Moebel, Tresen) und Personen (nie naeher als <see cref="AnsprechAbstand"/>).</item>
/// <item>Spielzeit (Antwort 3a): draussen wird die gegangene Strecke gezaehlt; steht die Figur (keine Taste, <see cref="HaltNach"/>
/// still) oder passiert etwas anderes, schreibt das Spiel EIN Ereignis „gelaufen“ (<see cref="Stadt.Laufen"/>) mit den
/// Schritten wie beim Antippen (Strecke in Rasterfeldern, aufgerundet). Steht sie dabei vor einer Tuer (<see cref="VorDerTuer"/>),
/// ist es stattdessen der Weg zu diesem Ort (<see cref="Stadt.Gehen"/> mit denselben Schritten): die Tafel zeigt den Ort wie nach
/// dem Antippen, „Hineingehen“ geht. Drinnen kostet Gehen keine Zeit. Keine neue Ereignisart, der Spiel-Kern bleibt unberuehrt.</item>
/// <item>Ein angetippter Weg endet bei einer Gehtaste an der Stelle der Figur (geschriebene Schritte zaehlen); sitzend oder
/// liegend steht sie auf, Ducken und Kriechen enden; im Bus und auf dem Weg zum Bus geht nichts.</item>
/// </list>
/// </summary>
public sealed partial class StadtSpiel
{
    /// <summary>So lange (Sekunden) ohne Gehtaste, bis der Halt das Ereignis schreibt (kurzer Wechsel der Taste ist kein Halt).</summary>
    public const double HaltNach = 0.3;

    /// <summary>Draussen rastet die Figur an einem Uebergang hoechstens so weit seitlich ein (Kurzplan P12-187 Abschnitt 8).</summary>
    public const double EinrastenDraussen = 0.1;

    /// <summary>Steht die Figur beim Halt hoechstens so weit vom Stehplatz eines Orts, steht sie vor dessen Tuer.</summary>
    public const double VorDerTuer = 0.5;

    /// <summary>Bis zu dieser Weite nennt die Ansage beim Halt den naechsten Ort („Vor dir: …“).</summary>
    public const double AnsageWeite = 3.0;

    private readonly Steuerung.Zustand _steuerung = new();

    /// <summary>Draussen frei gegangene Strecke seit dem letzten Halt (noch nicht als Ereignis geschrieben).</summary>
    private double _freiStrecke;

    private double _freiStill;

    private bool _freiBewegt;

    private bool _angestossenGesagt;

    /// <summary>Die Figur geht gerade frei (Taste gehalten und sie kommt voran): Bewegungsbilder und Kamera wie beim Gehen.</summary>
    public bool FreiUnterwegs { get; private set; }

    /// <summary>Frei gegangen, der Halt (Ereignis) steht noch aus.</summary>
    public bool FreiOffen => _freiBewegt;

    /// <summary>Ansagen fuer den Screenreader beim freien Gehen (Anstossen einmal je Halt, beim Halt der Ort davor).</summary>
    public event Action<string>? GehAnsage;

    /// <summary>
    /// Nachladen (grosse Karte): ist die Stelle auf einer geladenen Kachel? null = alles geladen (setzt die Darstellung).
    /// Eine nicht geladene Kachel zaehlt beim freien Gehen als gesperrt.
    /// </summary>
    public Func<double, double, bool>? GeladenAn { get; set; }

    private static readonly AsyncLocal<bool> FreiAlt = new();

    /// <summary>Nur Gegenprobe: freies Gehen ohne jede Sperre (Figur geht durch Waende, ueber die Fahrbahn, in Personen).</summary>
    public static bool FreiGehenAltFuerTests { get => FreiAlt.Value; set => FreiAlt.Value = value; }

    private static readonly AsyncLocal<bool> HaltTuerAlt = new();

    /// <summary>Nur Gegenprobe (Patch A 1.20.1): beim Halt vor einer Tuer geht die Figur wie bis A 1.20.0 auf den Stehplatz.</summary>
    public static bool HaltVorTuerAltFuerTests { get => HaltTuerAlt.Value; set => HaltTuerAlt.Value = value; }

    private static readonly AsyncLocal<bool> HaltAlt = new();

    /// <summary>Nur Gegenprobe: jedes Bild mit Weg schreibt sofort sein eigenes Ereignis (statt eines je Halt).</summary>
    public static bool FreiHaltAltFuerTests { get => HaltAlt.Value; set => HaltAlt.Value = value; }

    /// <summary>
    /// Je Bild: frei gehen in Richtung (<paramref name="rx"/>, <paramref name="rz"/>) am Boden (Laenge hoechstens 1, aus
    /// <see cref="Steuerung.Richtung"/>; 0 = keine Gehtaste). <paramref name="blick"/> (Grad wie <see cref="FigurRichtung"/>)
    /// dreht die Figur in der Ich-Sicht in den Blick statt in die Gehrichtung. true = es ist noch etwas zu tun (Bild noetig).
    /// </summary>
    public bool FreiGehen(double rx, double rz, double sekunden, float? blick = null)
    {
        _imBild = true;
        try
        {
            return FreiGehenOhneMessung(rx, rz, sekunden, blick);
        }
        finally
        {
            _imBild = false;
        }
    }

    /// <summary>
    /// Patch A 1.20.4 (Weisung P12-457 Punkt 4, nur Bericht): hielt eine Sperre den letzten Schritt des freien Gehens auf (die Figur
    /// glitt an ihr entlang oder rastete seitlich ein)? Dabei kann sie ein Stueck gegen die Richtung des Bilds davor gehen.
    /// </summary>
    public bool ZuletztAngestossen { get; private set; }

    private bool FreiGehenOhneMessung(double rx, double rz, double sekunden, float? blick)
    {
        ZuletztAngestossen = false;
        if (Math.Abs(rx) + Math.Abs(rz) < 1e-9)
        {
            FreiUnterwegs = false;
            if (!_freiBewegt)
            {
                _angestossenGesagt = false;
                return false;
            }
            if (_freiStill <= 0 && !ImInnenraum)
            {
                // Patch A 1.20.2 (Weisung P12-451 Punkt 4): steht die Figur vor einer Tuer, rechnet die Wegsuche fuer den Halt schon
                // jetzt im Hintergrund (in den HaltNach Sekunden bis zum Halt), nicht mehr mitten in einem Bild
                VorWegStarten();
            }
            _freiStill += Math.Max(0, sekunden);
            if (_freiStill >= HaltNach)
            {
                if (NachDemBild is { } nachher && !HaltImBildAlt.Value)
                {
                    // Patch A 1.20.3 (Weisung P12-454 Punkt 2): das Ereignis des Halts nicht mitten im Bild schreiben (am Tab A8 bis
                    // 42 ms Logik in einem Bild), sondern gleich nach dem Bild; dasselbe Ereignis, nur nicht im Bild
                    if (!_haltFaellig)
                    {
                        _haltFaellig = true;
                        nachher(HaltNachDemBild);
                    }
                    return true;
                }
                FreiHalt();
                return false;
            }
            return true;
        }
        _freiStill = 0;
        // eine Gehtaste vor dem verschobenen Halt: die Figur geht weiter, der Halt entfaellt (wie ein kurzer Wechsel der Taste)
        _haltFaellig = false;
        if (MitfahrtAktiv)
        {
            // im Bus (selbst gefahren) geht kein freies Gehen; der Hinweis steht einmal in der Zeile
            if (Zeile != SpielProbeTexte.ErstAussteigen)
            {
                ErstAussteigen();
            }
            return false;
        }
        if (MitBusUnterwegs || Einrichten)
        {
            return false;
        }
        Aufstehen();
        // Welle A 0.99.0 (Sammelliste 400): geduckt und kriechend geht die Figur weiter (langsamer); bis A 0.98.0 stand sie auf
        var haltung = HaltungGehenAlt.Value ? Koerperhaltung.Stehen : Koerper;
        if (haltung == Koerperhaltung.Stehen)
        {
            _koerper = Koerperhaltung.Stehen;
        }
        if (Geht)
        {
            // ein angetippter Weg endet hier (die geschriebenen Schritte zaehlen); draussen steht die Figur dann im Freien
            WegLeeren();
            _danach = null;
            _danachZu = null;
            _setzenNach = null;
            if (!ImInnenraum && _zielOrt is not null)
            {
                _zielOrt = null;
                ImFreien = true;
                Knoepfe = [];
            }
        }
        var draussen = !ImInnenraum;
        _steuerung.Neu((rx, rz), draussen ? EinrastenDraussen : 0);
        var (vonX, vonZ) = ((double)FigurX, (double)FigurZ);
        var richtung = blick ?? (float)(Math.Atan2(rx, rz) * 180 / Math.PI);
        if (haltung != Koerperhaltung.Stehen && !KoerperFreiBei(FigurX, FigurZ, richtung, haltung))
        {
            // in der Haltung reicht der Platz fuer diese Richtung nicht (die Figur wuerde sich in eine Wand drehen): sie bleibt
            FreiUnterwegs = false;
            if (!_angestossenGesagt)
            {
                _angestossenGesagt = true;
                GehAnsage?.Invoke(SpielProbeTexte.NichtWeiter);
            }
            return _freiBewegt;
        }
        var schritt = Steuerung.Schritt(vonX, vonZ, rx, rz, Math.Max(0, sekunden) * Tempo * TempoFaktor * HaltungTempo(haltung),
            (x, z) => Frei(x, z, vonX, vonZ) && (haltung == Koerperhaltung.Stehen || KoerperFreiBei((float)x, (float)z, richtung, haltung)),
            _steuerung, draussen ? Szene.AnUebergang : null);
        ZuletztAngestossen = schritt.Angestossen;
        FigurRichtung = richtung;
        if (schritt.Weg <= 1e-9)
        {
            FreiUnterwegs = false;
            if (schritt.Angestossen && !_angestossenGesagt)
            {
                _angestossenGesagt = true;
                GehAnsage?.Invoke(SpielProbeTexte.NichtWeiter);
            }
            return _freiBewegt;
        }
        var halbVorher = Math.Floor(Schrittweg / (Zyklus / 2));
        FigurX = (float)schritt.X;
        FigurZ = (float)schritt.Z;
        if (haltung != Koerperhaltung.Stehen)
        {
            // die Haltung geht mit (der Schritt hat ihren Platz schon geprueft)
            _koerperStelle = (Innen, FigurX, FigurZ);
        }
        Schrittweg += schritt.Weg;
        if (Ton is not null && Math.Floor(Schrittweg / (Zyklus / 2)) != halbVorher)
        {
            Ton.Invoke(new Tonanlass(Anlass.Schritt, Boden));
        }
        FreiUnterwegs = true;
        if (!_freiBewegt)
        {
            _freiBewegt = true;
            if (draussen && !ImFreien)
            {
                // vom Stehplatz eines Orts losgegangen: jetzt im Freien (die Tafel des Orts faellt weg)
                ImFreien = true;
                Knoepfe = [];
                Zeile = SpielProbeTexte.ImFreien;
                Geaendert?.Invoke();
            }
        }
        if (draussen)
        {
            _freiStrecke += schritt.Weg;
            if (HaltAlt.Value || Stadt.Gehminuten(0, (long)Math.Ceiling(_freiStrecke / Stadt.Zelle)) >= Stadt.TagMinuten / 2)
            {
                // sehr lange ohne Halt (oder Gegenprobe): zwischendurch schreiben, die Figur geht weiter
                FreiHalt(ohneTuer: true);
                _freiBewegt = true;
                FreiUnterwegs = true;
            }
        }
        return true;
    }

    /// <summary>
    /// Patch A 1.20.3 (Weisung P12-454 Punkt 2): setzt die Darstellung. Eine Aufgabe, die gleich nach dem laufenden Bild im Faden der
    /// Oberflaeche laufen soll (null = alles sofort im Bild wie bis A 1.20.2, auch in Tests ohne Darstellung).
    /// </summary>
    public Action<Action>? NachDemBild { get; set; }

    private bool _haltFaellig;

    private static readonly AsyncLocal<bool> HaltImBildAlt = new();

    /// <summary>Nur Gegenprobe (Patch A 1.20.3): der Halt beim freien Gehen schreibt sein Ereignis wie bis A 1.20.2 mitten im Bild.</summary>
    public static bool HaltImBildAltFuerTests { get => HaltImBildAlt.Value; set => HaltImBildAlt.Value = value; }

    /// <summary>Patch A 1.20.3: ist der Halt noch faellig (keine Gehtaste seitdem, kein anderer Halt), jetzt schreiben (als Aktion gemessen).</summary>
    private void HaltNachDemBild()
    {
        if (!_haltFaellig)
        {
            return;
        }
        _haltFaellig = false;
        if (_freiBewegt && _freiStill >= HaltNach)
        {
            Gemessen(() =>
            {
                FreiHalt();
                return 0;
            });
        }
    }

    /// <summary>Darf die Figur von (<paramref name="vonX"/>, <paramref name="vonZ"/>) aus auf (x, z) stehen?</summary>
    private bool Frei(double x, double z, double vonX, double vonZ)
    {
        if (FreiAlt.Value)
        {
            return true;
        }
        if (Innen is { } innen)
        {
            // Welle A 1.6.0 (Sammelliste 443): eine geschlossene Tuer ist ein Hindernis
            return FreiDrinnen(innen, x, z, vonX, vonZ) && TuerFrei(x, z, vonX, vonZ);
        }
        if (GeladenAn is { } geladen && !geladen(x, z))
        {
            return false;
        }
        if (!Szene.Laufraster.KannStehen(x, z) || Szene.Laufraster.FeinGesperrt(x, z))
        {
            return false;
        }
        foreach (var q in Szene.Questgeber)
        {
            var neu = Abstand(x, z, q.X, q.Z);
            if (neu < VorDemQuestgeber && neu < Abstand(vonX, vonZ, q.X, q.Z))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Drinnen frei: das Raster der Wege (Waende, Moebel, Tresen, Personen) und keiner Person naeher als
    /// <see cref="AnsprechAbstand"/> (wer schon naeher steht, darf nur weg von ihr).
    /// </summary>
    internal static bool FreiDrinnen(Innenraum innen, double x, double z, double vonX, double vonZ)
    {
        if (!Wege.KannStehen(x, z, innen.Lauf))
        {
            return false;
        }
        foreach (var p in innen.Personen)
        {
            var neu = Abstand(x, z, p.X, p.Z);
            if (neu < AnsprechAbstand && neu < Abstand(vonX, vonZ, p.X, p.Z))
            {
                return false;
            }
        }
        return true;
    }

    private static double Abstand(double ax, double az, double bx, double bz) => Math.Sqrt(((ax - bx) * (ax - bx)) + ((az - bz) * (az - bz)));

    /// <summary>
    /// Halt: das frei Gegangene abschliessen (vor jeder anderen Aktion und wenn die Figur steht). Draussen genau ein Ereignis
    /// (gelaufen, oder vor einer Tuer der Weg zu diesem Ort), drinnen nur Text und Knoepfe zum Platz. Nichts frei gegangen: nichts.
    /// </summary>
    public void FreiHalt() => FreiHalt(ohneTuer: false);

    private void FreiHalt(bool ohneTuer)
    {
        if (!_freiBewegt)
        {
            return;
        }
        _freiBewegt = false;
        _haltFaellig = false;
        FreiUnterwegs = false;
        _freiStill = 0;
        _angestossenGesagt = false;
        if (ImInnenraum)
        {
            _freiStrecke = 0;
            InnenText();
            Geaendert?.Invoke();
            return;
        }
        var strecke = _freiStrecke;
        _freiStrecke = 0;
        if (!ohneTuer && TuerNahe() is { } tuer)
        {
            // vor einer Tuer stehen geblieben: der Weg zu diesem Ort mit allen Schritten (ein Ereignis), dann wie nach dem Antippen
            if (GeheZuOrt(tuer.Id, strecke) == StadtGrund.Ok)
            {
                if (!HaltTuerAlt.Value && Geht && _zielOrt == tuer.Id)
                {
                    // Patch A 1.20.1 (Sammelliste 477, Weisung P12-449 Punkt 3): die Figur bleibt, wo sie stehen geblieben ist (sie
                    // steht schon hoechstens VorDerTuer vor der Tuer). Bis A 1.20.0 ging sie das kurze Stueck bis auf den Stehplatz,
                    // oft zurueck gegen die Laufrichtung, und die Kamera ging mit („springt nach hinten“). Das Ereignis (der Weg zu
                    // diesem Ort mit denselben Schritten) bleibt gleich; „Hineingehen“ geht wie nach dem Antippen.
                    WegLeeren();
                    Ankommen();
                }
                GehAnsage?.Invoke(string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.VorDir, tuer.Name));
                return;
            }
        }
        if (strecke <= 1e-9)
        {
            return;
        }
        var schritte = Math.Max(1, (long)Math.Ceiling((strecke / Stadt.Zelle) - 1e-9));
        var ergebnis = Schreiben(() => Stadt.Laufen(Ablauf, schritte));
        if (ergebnis is null)
        {
            return;
        }
        if (!ergebnis.Ok)
        {
            Zeile = StadtTexte.Grund(ergebnis.Grund);
            Geaendert?.Invoke();
            return;
        }
        if (ohneTuer)
        {
            return;
        }
        if (!QuestgeberImFreien())
        {
            Zeile = MitUhrHinweis(SpielProbeTexte.ImFreien);
            Knoepfe = [];
        }
        if (Szene.Orte.Select(o => (o, a: Abstand(FigurX, FigurZ, o.StehX, o.StehZ))).Where(t => t.a <= AnsageWeite).OrderBy(t => t.a)
                .Select(t => t.o).FirstOrDefault() is { } nah)
        {
            GehAnsage?.Invoke(string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.VorDir, nah.Name));
        }
        Geaendert?.Invoke();
    }

    /// <summary>Der Ort, vor dessen Tuer die Figur steht (Stehplatz hoechstens <see cref="VorDerTuer"/> weit, der naechste), sonst null.</summary>
    private StadtOrt? TuerNahe() =>
        Szene.Orte.Select(o => (o, a: Abstand(FigurX, FigurZ, o.StehX, o.StehZ))).Where(t => t.a <= VorDerTuer).OrderBy(t => t.a)
            .Select(t => t.o).FirstOrDefault();

    /// <summary>
    /// Steht die Figur hoechstens <see cref="VorDerTuer"/> vor dem Stehplatz des Orts und ist die gerade Linie dorthin frei
    /// (Laufraster mit feiner Sperre, je <see cref="Steuerung.Teilschritt"/>)?
    /// </summary>
    private bool GeradeVorDieTuer(StadtOrt ort)
    {
        var a = Abstand(FigurX, FigurZ, ort.StehX, ort.StehZ);
        if (a > VorDerTuer)
        {
            return false;
        }
        var teile = Math.Max(1, (int)Math.Ceiling(a / Steuerung.Teilschritt));
        for (var i = 1; i <= teile; i++)
        {
            var x = FigurX + ((ort.StehX - FigurX) * i / teile);
            var z = FigurZ + ((ort.StehZ - FigurZ) * i / teile);
            if (!Szene.Laufraster.KannStehen(x, z) || Szene.Laufraster.FeinGesperrt(x, z))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Vor dem Hineingehen nach freiem Gehen: den restlichen kurzen Weg vor die Tuer (hoechstens <see cref="VorDerTuer"/>) gleich
    /// zu Ende gehen, damit „Hineingehen“ sofort geht.
    /// </summary>
    private void TuerWegBeenden()
    {
        FreiHalt();
        if (Geht && !ImInnenraum && _zielOrt is not null && !MitBusUnterwegs
            && Wegsuche.Laenge((FigurX, FigurZ), _weg) <= VorDerTuer + 0.2)
        {
            SofortAnkommen();
        }
    }

    private (StadtSzene Szene, double X, double Z, double ZielX, double ZielZ, Task<IReadOnlyList<(double X, double Y)>> Weg)? _vorWeg;

    private static readonly AsyncLocal<bool> VorWegAlt = new();

    /// <summary>Nur Gegenprobe (Patch A 1.20.2): die Wegsuche beim Halt vor einer Tuer laeuft wie bis A 1.20.1 erst im Halt (im Bild).</summary>
    public static bool HaltWegsucheAltFuerTests { get => VorWegAlt.Value; set => VorWegAlt.Value = value; }

    /// <summary>Patch A 1.20.2: wurde der Weg dieses Halts im Hintergrund vorab gerechnet? (Tests)</summary>
    internal int VorabGenommen { get; private set; }

    /// <summary>
    /// Patch A 1.20.2 (Weisung P12-451 Punkt 4): die Wegsuche vom Stand der Figur bis vor die nahe Tuer im Hintergrund beginnen.
    /// Die Wegsuche ist dieselbe Rechnung (gleiche Eingaben, gleiches Ergebnis, sie sperrt sich selbst), nur frueher.
    /// </summary>
    private void VorWegStarten()
    {
        if (VorWegAlt.Value || TuerNahe() is not { } ort)
        {
            return;
        }
        var (x, z) = ((double)FigurX, (double)FigurZ);
        var szene = Szene;
        if (_vorWeg is { } v && ReferenceEquals(v.Szene, szene) && v.X == x && v.Z == z && v.ZielX == ort.StehX && v.ZielZ == ort.StehZ)
        {
            return;
        }
        var (zx, zz) = ((double)ort.StehX, (double)ort.StehZ);
        _vorWeg = (szene, x, z, zx, zz, Task.Run(() => szene.LaufWeg((x, z), (zx, zz))));
    }

    /// <summary>
    /// Patch A 1.20.4 (Weisung P12-457 Punkt 5): beim Druecken auf einen Ort der Karte im Spiel-Handy schon den Weg dorthin im
    /// Hintergrund rechnen (dieselbe Rechnung wie beim Loslassen, gleiche Eingaben, gleiches Ergebnis); beim Loslassen liegt er dann
    /// meist schon vor (am Tab A8 kostete die Wegsuche beim Antippen der Karte 22 bis 49 ms). Nur draussen, nicht im Bus.
    /// </summary>
    public void WegVorbereiten(string ziel)
    {
        if (VorWegAlt.Value || KarteVorabAlt.Value || ImInnenraum || ImBus || Szene.Ort(ziel) is not { } ort)
        {
            return;
        }
        var (x, z) = ((double)FigurX, (double)FigurZ);
        var (zx, zz) = ((double)ort.StehX, (double)ort.StehZ);
        var szene = Szene;
        if (_vorWeg is { } v && ReferenceEquals(v.Szene, szene) && v.X == x && v.Z == z && v.ZielX == zx && v.ZielZ == zz)
        {
            return;
        }
        _vorWeg = (szene, x, z, zx, zz, Task.Run(() => szene.LaufWeg((x, z), (zx, zz))));
    }

    private StadtSzene? _angewaermt;

    /// <summary>
    /// Welle Ruckeln 2 (Weisung P12-582 Punkt 5): die erste Wegsuche einer Szene kostete im Oberflaechen-Faden 64 ms (PC, erstes
    /// Antippen nach dem Start; Tab A9+ mehr): sie wartete auf das Laufraster, das neben der Grundlage entsteht, und die Wegsuche
    /// lief zum ersten Mal (danach rund 1 ms). Darum je Szene einmal eine Wegsuche im Hintergrund (zwischen zwei Orten, Ergebnis
    /// verworfen, nichts im Spiel aendert sich); die Wegsuche sperrt sich selbst. Gibt die Aufgabe zurueck (Tests), sonst null.
    /// </summary>
    public Task? WegsucheAnwaermen()
    {
        var szene = Szene;
        if (ReferenceEquals(_angewaermt, szene) || szene.Orte.Count < 2)
        {
            return null;
        }
        _angewaermt = szene;
        var (a, b) = (szene.Orte[0], szene.Orte[^1]);
        return Task.Run(() => szene.LaufWeg((a.StehX, a.StehZ), (b.StehX, b.StehZ)));
    }

    private static readonly AsyncLocal<bool> KarteVorabAlt = new();

    /// <summary>Nur Gegenprobe (Patch A 1.20.4): ohne Vorab-Weg beim Druecken auf die Karte (wie bis A 1.20.3).</summary>
    public static bool KarteVorabAltFuerTests { get => KarteVorabAlt.Value; set => KarteVorabAlt.Value = value; }

    /// <summary>Weg zu Fuss (wie <see cref="StadtSzene.LaufWeg"/>); liegt er fuer genau diese Stellen schon vorab vor, dieser.</summary>
    private IReadOnlyList<(double X, double Y)> LaufWegVorab((double X, double Y) start, (double X, double Y) ziel)
    {
        if (_vorWeg is { } v)
        {
            _vorWeg = null;
            if (ReferenceEquals(v.Szene, Szene) && v.X == start.X && v.Z == start.Y && v.ZielX == ziel.X && v.ZielZ == ziel.Y)
            {
                VorabGenommen++;
                return v.Weg.GetAwaiter().GetResult();
            }
        }
        return Szene.LaufWeg(start, ziel);
    }

    /// <summary>Nur Tests: die Figur draussen ohne Weg und ohne Ereignis an die Stelle setzen (im Freien).</summary>
    internal void StelleFuerTests(double x, double z)
    {
        WegLeeren();
        _zielOrt = null;
        FigurX = (float)x;
        FigurZ = (float)z;
        ImFreien = !ImInnenraum;
    }

    /// <summary>Alle laufenden Spiele: vor dem Programmende und im Hintergrund (Android) den Halt schreiben.</summary>
    private static readonly List<WeakReference<StadtSpiel>> Alle = [];

    private void Anmelden()
    {
        lock (Alle)
        {
            Alle.RemoveAll(w => !w.TryGetTarget(out _));
            Alle.Add(new WeakReference<StadtSpiel>(this));
        }
    }

    /// <summary>Den Halt aller laufenden Spiele schreiben (nur im Faden der Oberflaeche aufrufen).</summary>
    public static void AlleFreiHalten()
    {
        List<StadtSpiel> lebend;
        lock (Alle)
        {
            lebend = [.. Alle.Select(w => w.TryGetTarget(out var s) ? s : null).OfType<StadtSpiel>()];
        }
        foreach (var spiel in lebend)
        {
            spiel.FreiHalt();
        }
    }
}
