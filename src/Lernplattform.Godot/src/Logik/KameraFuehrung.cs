using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2, Teil P2-B1 (Weisung GP-59, Kurzplan GP-44 B1): die Kamera des Godot-Spiels nach denselben Regeln wie das bisherige
/// Spiel. Diese Klasse ist die Spielflaeche der App (<c>StadtFlaeche.Bedienung/Sticks/Rechnen/Gehen</c>) ohne Oberflaeche: sie haelt
/// je Flaeche eine <see cref="Kamera"/> der Engine (draussen <see cref="SpielKamera.Draussen"/>, drinnen
/// <see cref="SpielKamera.Drinnen"/>), gibt Maus, Mausrad, Tasten, Finger und Sticks an dieselben Regeln (<see cref="Kamerabedienung"/>,
/// <see cref="Kameragriff"/>, <see cref="Sticks"/>, <see cref="StickFilter"/>, <see cref="Empfindlichkeit"/>, <see cref="Umsehbedienung"/>),
/// folgt der Figur weich (<see cref="Kamera.Folgen"/>), fuehrt die Ich-Sicht (<see cref="IchSicht"/>) und rechnet das Antippen wie
/// <c>StadtFlaeche.Tippen</c> (Haus getroffen = Weg zum Ort, sonst genauer Bodenpunkt auf dem Gelaende). Keine Regel ist neu: jede
/// Zahl kommt aus der Engine bzw. dem Kern. Ohne Godot (Tests in Lernplattform.Tests, <c>GodotP2KameraTests</c>).
/// <para>Alle Bildschirmwerte in Punkten wie die App (Bildpunkte geteilt durch die Skalierung des Geraets), damit Drehen je Punkt
/// und die Stick-Groesse am Handy gleich wirken.</para>
/// </summary>
public sealed class KameraFuehrung
{
    /// <summary>Ab so vielen Punkten Weg ist ein Druck ein Ziehen (wie <c>StadtFlaeche.ZiehenAb</c>).</summary>
    public const double ZiehenAb = 8;

    /// <summary>So lange folgt die Kamera nach dem Gehen noch (wie die App: bis die Figur mittig steht).</summary>
    public const double NachlaufSekunden = 1.5;

    /// <summary>Drinnen: so lange folgt die Kamera nach eigenem Verschieben nicht (wie die App).</summary>
    public const double FolgenPauseSekunden = 3;

    private readonly Dictionary<string, Kamera> _kameras = [];
    private readonly IchSicht _ich = new();
    private readonly Kameragriff _griff = new(ZiehenAb);
    private readonly Sticks _sticks = new();
    private readonly StickFilter _stickFilter = new();
    private readonly Dictionary<long, (double X, double Y)> _zeiger = [];
    private readonly Dictionary<long, (double X, double Y)> _kandidatPunkt = [];
    private (double X, double Y) _druckStart;
    private bool _gezogen;
    private double _abstandZwei, _winkelZwei, _mitteZwei;
    private double _uhr, _folgenAb, _nachlaufBis;
    private (float X, float Z) _figurVorher = (float.NaN, float.NaN);
    private string? _flaecheVorher;
    private bool _ichWarAn;
    private string? _innenGeladen;

    public KameraFuehrung(StadtSpiel spiel)
    {
        Spiel = spiel;
        var k = SpielKamera.Draussen(spiel.FigurX, spiel.FigurZ, spiel.Szene.Breite, spiel.Szene.Tiefe);
        // wie StadtFlaeche.KameraAufFigur: auf die Figur und die Hoehe des Gelaendes unter ihr
        k.ZielY = spiel.Szene.Gelaende is null ? 0f : spiel.Szene.BodenHoehe(spiel.FigurX, spiel.FigurZ);
        _kameras[ProbeWelt.Stadt] = k;
    }

    public StadtSpiel Spiel { get; }

    /// <summary>Groesse der Flaeche in Punkten.</summary>
    public double Breite { get; set; } = 1280;

    /// <summary>Groesse der Flaeche in Punkten.</summary>
    public double Hoehe { get; set; } = 720;

    /// <summary>
    /// Von Kopfzeile (oben) und Tafel (unten) verdeckte Hoehe in Punkten (wie <c>StadtFlaeche.Frei</c>); setzt die Tafel (Teil P2-C).
    /// Ohne Tafel 0: die Figur steht in der Bildmitte.
    /// </summary>
    public (double Oben, double Unten) Frei { get; set; }

    /// <summary>Ich-Sicht an/aus oder neue Richtung (Text wie die App: <see cref="SpielProbeTexte.IchSichtAn"/> ...).</summary>
    public event Action<bool, string>? IchAnsage;

    /// <summary>Draussen gilt die feste Kamera (wie <c>StadtFlaeche.KameraFest</c>).</summary>
    public bool Fest => !Spiel.ImInnenraum;

    /// <summary>
    /// Der Bus faehrt die Figur (Zeitraffer "Mit dem Bus" oder Mitfahrt; setzt Haupt.Bewegt.cs je Bild): Ich-Sicht gesperrt wie in der
    /// App (<c>_ich.Takt(..., _busMitFigur)</c>, Wunsch P3-B).
    /// </summary>
    public bool BusFaehrtFigur { get; set; }

    /// <summary>In der Ich-Sicht oder auf dem Weg hinein (oder pausiert, z. B. beim Sitzen).</summary>
    public bool IchAn => SpielKamera.ImIch(Aktuell) || _ich.Pausiert;

    /// <summary>Die Sticks (Anzeige der Daumen; links gehen, rechts umsehen).</summary>
    public Sticks StickZustand => _sticks;

    /// <summary>Kamera der gezeigten Flaeche (wie <c>StadtFlaeche.AktuelleKamera</c>): Versatz und Bereich drinnen je Bild neu.</summary>
    public Kamera Aktuell
    {
        get
        {
            InnenPruefen();
            var k = _kameras[Spiel.FlaecheId];
            k.Versatz = SpielKamera.FreiVersatz(Hoehe, Frei.Oben, Frei.Unten);
            // S 0.83.0 (P12-1043 H3): naechste Ebene nie im Huegel
            k.HangBoden = KameraHang.Fuer(Spiel.Szene.Gelaende, Spiel.ImInnenraum);
            if (Spiel.ImInnenraum)
            {
                SpielKamera.InnenBereich(k, Hoehe, Frei.Oben, Frei.Unten, Innenraum.FigurHoehe);
            }
            return k;
        }
    }

    /// <summary>Neuer Innenraum (oder anderer Ort): neue Innenkamera wie <c>StadtFlaeche.InnenNeu</c>.</summary>
    private void InnenPruefen()
    {
        if (Spiel.Innen is { } innen && (!_kameras.ContainsKey(innen.Ansicht) || _innenGeladen != innen.Ansicht))
        {
            _kameras[innen.Ansicht] = SpielKamera.Drinnen(innen.Breite, innen.Tiefe, true);
            _innenGeladen = innen.Ansicht;
        }
        else if (Spiel.Innen is null)
        {
            _innenGeladen = null;
        }
    }

    // ---------- Maus ----------

    /// <summary>Mausrad um <paramref name="rasten"/> (positiv = naeher), wie <c>OnPointerWheelChanged</c>.</summary>
    public void Mausrad(double rasten) => Kamerabedienung.Mausrad(Aktuell, rasten);

    /// <summary>Maustaste gedrueckt (links oder rechts) an (x, y) in Punkten.</summary>
    public void MausDruecken(bool rechts, double x, double y) => _griff.Druecken(rechts, x, y);

    /// <summary>Maus bewegt (nur mit gedrueckter Taste wirksam).</summary>
    public void MausBewegen(double x, double y)
    {
        if (!_griff.Gedrueckt)
        {
            return;
        }
        if (Kamerabedienung.Maus(Aktuell, Fest, _griff.Bewegen(x, y), Hoehe) && !Fest)
        {
            _folgenAb = _uhr + FolgenPauseSekunden;
        }
    }

    /// <summary>A 1.67.2 (GU-45al): Maustaste ging an eine Tafel oder kam nie an: der Griff endet ohne Tippen.</summary>
    public void MausAbbrechen()
    {
        if (_griff.Gedrueckt)
        {
            _griff.Abbrechen();
        }
    }

    /// <summary>Maustaste los: ein Klick ohne Ziehen ist ein Antippen (dann <see cref="Tippen"/>); true = es wurde getippt.</summary>
    public bool MausLos(bool rechts, double x, double y)
    {
        if (_griff.Loslassen(rechts))
        {
            Tippen(x, y);
            return true;
        }
        return false;
    }

    // ---------- Tasten ----------

    /// <summary>
    /// Taste gedrueckt (Name wie die Avalonia-Tasten, siehe <see cref="Tastenbelegung"/>); true = die Kamera hat sie genommen.
    /// „Hineingehen“ geht wie in der App an das Spiel (<see cref="StadtSpiel.Betreten"/>).
    /// </summary>
    public bool Taste(string taste) => Aufgabe(Tastenbelegung.Aktuell.AufgabeFuer(taste));

    /// <summary>
    /// Patch 2a (SL 631): eine Aufgabe der Tastenbelegung ausfuehren, egal ob sie von einer Taste oder einem Controller-Knopf kommt
    /// (gleicher Weg wie <see cref="Taste"/>); true = die Kamera hat sie genommen.
    /// </summary>
    public bool Aufgabe(string? aufgabe)
    {
        if (aufgabe == Tastenbelegung.Hinein)
        {
            return Spiel.Betreten();
        }
        var fest = Fest;
        if (!Kamerabedienung.Taste(Aktuell, fest, aufgabe, Hoehe))
        {
            return false;
        }
        if (!fest)
        {
            _folgenAb = _uhr + FolgenPauseSekunden;
        }
        return true;
    }

    /// <summary>Ich-Sicht an oder aus (Knopf der Tafel, wie <c>StadtFlaeche.IchUmschalten</c>).</summary>
    public bool IchUmschalten() => SpielKamera.IchUmschalten(Aktuell);

    // ---------- Finger (wie StadtFlaeche.Sticks.cs) ----------

    /// <summary>
    /// Bereich der Sticks wie <c>StadtFlaeche.StickBereich</c> der App (Sperren der Knoepfe, feste Sticks am Handy); setzt das HUD
    /// (P2-C2) je Bild in denselben Punkten wie Finger und Flaeche. Ohne Angabe nur der freie Bereich zwischen Kopfzeile und Tafel.
    /// </summary>
    public Sticks.Bereich? StickBereichVorgabe { get; set; }

    /// <summary>Freier Bereich der Sticks (zwischen Kopfzeile und Tafel, oder die Vorgabe des HUD).</summary>
    public Sticks.Bereich StickBereich => StickBereichVorgabe ?? new(Breite, Hoehe, Frei.Oben, Frei.Unten);

    /// <summary>
    /// A 1.67.2 (Weisung GU-45al, Meldung GU-76): Zahl der Finger, deren Loslassen nie ankam und die erst ein neuer Druck mit
    /// derselben Nummer geloest hat (das System vergibt eine Nummer erst nach dem Loslassen neu). Bis A 1.67.1 blieb ein solcher Finger
    /// fuer immer gemerkt: kein Daumen wurde mehr zum Stick, zwei Daumen zoomten nur noch (Lenovo, Bericht 23.12.2026 11:02).
    /// </summary>
    public int VerloreneLoslassen { get; private set; }

    /// <summary>Nur fuer die Gegenprobe der Eingabe-Probe im Godot-Teil (<c>--eingabeprobe-ohne-loesung</c>): Finger wie bis A 1.67.1.</summary>
    public bool OhneLoesung { get; init; }

    /// <summary>Gerade gemerkte Finger (gewoehnliche Finger und Stick-Kandidaten, ohne laufende Sticks); fuer Messung und Proben.</summary>
    public int FingerGemerkt => _zeiger.Count + _kandidatPunkt.Count;

    /// <summary>Ist der Finger <paramref name="id"/> gemerkt (gewoehnlich, Kandidat oder Stick)?</summary>
    public bool FingerBekannt(long id) => _zeiger.ContainsKey(id) || _kandidatPunkt.ContainsKey(id) || _sticks.IstStick(id);

    /// <summary>
    /// A 1.67.2: Finger <paramref name="id"/> loesen, ohne dass er tippt (sein Loslassen ging an eine Tafel oder kam nie an). true =
    /// er war gemerkt.
    /// </summary>
    public bool FingerVerwerfen(long id)
    {
        var war = _sticks.Loslassen(id);
        war |= _kandidatPunkt.Remove(id);
        war |= _zeiger.Remove(id);
        if (war && _kandidatPunkt.Count == 0)
        {
            _sticks.KandidatenVergessen();
        }
        return war;
    }

    /// <summary>
    /// Finger setzt auf. <paramref name="langerDruck"/> = Godot meldet einen schon liegenden Finger nach etwa einer halben Sekunde
    /// Stillhalten noch einmal als Druck (Android, Godot 4.8 <c>GodotGestureHandler.onLongPress</c>, dieselbe Nummer, ohne Loslassen
    /// davor); das ist derselbe Finger und kein verlorenes Loslassen, darum bleibt er wie er ist (A 1.67.2, Weisung GU-45an Punkt 3).
    /// </summary>
    public void FingerAuf(long id, double x, double y, bool langerDruck = false)
    {
        if (langerDruck && FingerBekannt(id) && !OhneLoesung)
        {
            return;
        }
        // A 1.67.2 (GU-45al): dieselbe Nummer ist noch gemerkt = ihr Loslassen ging verloren; erst loesen, dann neu nehmen
        if (!OhneLoesung && FingerBekannt(id) && FingerVerwerfen(id))
        {
            VerloreneLoslassen++;
        }
        if (_zeiger.Count == 0 && _sticks.Druecken(id, x, y, StickBereich))
        {
            _kandidatPunkt[id] = (x, y);
            if (_kandidatPunkt.Count == 1 && !_sticks.Aktiv)
            {
                _gezogen = false;
            }
            return;
        }
        if (_kandidatPunkt.Count > 0)
        {
            // ein zweiter Finger, der kein Stick-Daumen ist: die Kandidaten werden gewoehnliche Finger (zwei Finger)
            foreach (var (k, kp) in _kandidatPunkt)
            {
                _zeiger[k] = kp;
            }
            _kandidatPunkt.Clear();
            _sticks.KandidatenVergessen();
        }
        _zeiger[id] = (x, y);
        if (_zeiger.Count == 1)
        {
            _druckStart = (x, y);
            _gezogen = false;
        }
        else if (_zeiger.Count == 2)
        {
            _abstandZwei = FingerAbstand();
            _winkelZwei = FingerWinkel();
            _mitteZwei = FingerMitteY();
            _gezogen = true;
        }
    }

    /// <summary>Finger bewegt sich.</summary>
    public void FingerBewegt(long id, double x, double y)
    {
        if (_sticks.IstStick(id) || _kandidatPunkt.ContainsKey(id))
        {
            if (_kandidatPunkt.ContainsKey(id))
            {
                _kandidatPunkt[id] = (x, y);
            }
            if (_sticks.Bewegen(id, x, y) is not null)
            {
                _kandidatPunkt.Remove(id);
                _gezogen = true;
            }
            return;
        }
        if (!_zeiger.TryGetValue(id, out var vorher))
        {
            return;
        }
        _zeiger[id] = (x, y);
        var kamera = Aktuell;
        if (_zeiger.Count >= 2)
        {
            var neu = FingerAbstand();
            var faktor = _abstandZwei > 1 && neu > 1 ? neu / _abstandZwei : 0;
            _abstandZwei = neu;
            var winkel = FingerWinkel();
            var dreh = winkel - _winkelZwei;
            dreh = dreh > 180 ? dreh - 360 : dreh < -180 ? dreh + 360 : dreh;
            _winkelZwei = winkel;
            var mitte = FingerMitteY();
            var fest = Fest;
            Kamerabedienung.ZweiFinger(kamera, fest, faktor, dreh, mitte - _mitteZwei);
            _mitteZwei = mitte;
            if (!fest)
            {
                _folgenAb = _uhr + FolgenPauseSekunden;
            }
            return;
        }
        if (!_gezogen && Math.Abs(x - _druckStart.X) + Math.Abs(y - _druckStart.Y) > ZiehenAb)
        {
            _gezogen = true;
        }
        if (_gezogen && Kamerabedienung.Ziehen(kamera, Fest, x - vorher.X, y - vorher.Y, Hoehe))
        {
            _folgenAb = _uhr + FolgenPauseSekunden;
        }
    }

    /// <summary>Finger hebt ab: ein Stick verschwindet; ein Tipp ohne Ziehen geht (nie, solange ein Stick da ist). true = getippt.</summary>
    public bool FingerAb(long id, double x, double y)
    {
        if (_sticks.Loslassen(id))
        {
            return false;
        }
        var warKandidat = _kandidatPunkt.Remove(id);
        var war = _zeiger.Remove(id) || warKandidat;
        if (war && _zeiger.Count == 0 && _kandidatPunkt.Count == 0 && !_gezogen && !_sticks.Aktiv)
        {
            Tippen(x, y);
            return true;
        }
        return false;
    }

    /// <summary>Alle Finger und Sticks los (Fenster verliert den Fokus, eine Tafel liegt darueber).</summary>
    public void FingerAlleLos()
    {
        _zeiger.Clear();
        _kandidatPunkt.Clear();
        _sticks.AlleLos();
        _griff.Abbrechen();
    }

    private double FingerAbstand()
    {
        var p = _zeiger.Values.Take(2).ToArray();
        return p.Length < 2 ? 0 : Math.Sqrt(Math.Pow(p[0].X - p[1].X, 2) + Math.Pow(p[0].Y - p[1].Y, 2));
    }

    private double FingerMitteY()
    {
        var p = _zeiger.Values.Take(2).ToArray();
        return p.Length < 2 ? 0 : (p[0].Y + p[1].Y) / 2;
    }

    private double FingerWinkel()
    {
        var p = _zeiger.Values.Take(2).ToArray();
        return p.Length < 2 ? 0 : Math.Atan2(p[1].Y - p[0].Y, p[1].X - p[0].X) * 180 / Math.PI;
    }

    /// <summary>
    /// Gehrichtung des linken Sticks (Vor, Seit je -1..1) nach Empfindlichkeit und Stick-Filter (wie <c>StadtFlaeche.GehRichtung</c>);
    /// die Gehtasten rechnet der Godot-Teil dazu. <paramref name="dt"/> &gt; 0 = je Bild.
    /// </summary>
    public (double Vor, double Seit) StickGehen(double dt)
    {
        // Patch 2a (SL 631): ohne Daumen auf dem Bildschirm-Stick geht der Gehen-Stick des Controllers denselben Weg (Empfindlichkeit,
        // Filter); der Daumen hat Vorrang (nie doppelt)
        var pad = _sticks.Links is null && PadAktiv(PadGehen);
        var stick = _sticks.Links is { } links ? Empfindlichkeit.Gehen(links.Eingabe) : pad ? Empfindlichkeit.Gehen(PadEingabe(PadGehen)) : (0, 0);
        if (_sticks.Links is null && !pad)
        {
            _stickFilter.Loslassen();
        }
        else if (dt > 0)
        {
            stick = _stickFilter.Filtern(stick, dt);
        }
        return stick;
    }

    /// <summary>
    /// Patch 2a (SL 631): Ausschlag des Controller-Sticks, der geht, wie Godot ihn meldet (X nach rechts, Y nach unten, je -1..1);
    /// setzt der Godot-Teil je Bild. Er geht durch dieselbe Rechnung wie ein Daumen auf dem Bildschirm-Stick (<see cref="Steuerung.AusStick"/>:
    /// Totzone, volles Tempo ab drei Vierteln, danach Empfindlichkeit und Filter).
    /// </summary>
    public (double X, double Y) PadGehen { get; set; }

    /// <summary>Patch 2a: Ausschlag des Controller-Sticks, der die Kamera bewegt (wie <see cref="PadGehen"/>), wie der rechte Bildschirm-Stick.</summary>
    public (double X, double Y) PadUmsehen { get; set; }

    private static bool PadAktiv((double X, double Y) p) => PadEingabe(p) is var (v, s) && Math.Abs(v) + Math.Abs(s) > 1e-9;

    /// <summary>Ausschlag als Eingabe (Vor, Seit), Rechnung wie der Bildschirm-Stick mit Radius 1.</summary>
    public static (double Vor, double Seit) PadEingabe((double X, double Y) p) => Steuerung.AusStick(p.X, p.Y, 1);

    /// <summary>Wie <see cref="Sticks.Drehen"/> fuer den Kamera-Stick des Controllers (gleiche Punkte je Sekunde).</summary>
    private (double Dx, double Dy) PadDrehen(double sekunden)
    {
        var (vor, seit) = PadEingabe(PadUmsehen);
        var weg = Sticks.PunkteJeSekunde * Math.Max(0, sekunden);
        return (-seit * weg, vor * weg);
    }

    /// <summary>Blickrichtung fuer das freie Gehen in der Ich-Sicht (wie <c>StadtFlaeche.FreiTakt</c>), sonst null.</summary>
    public float? GehBlick => Aktuell is var k && k.IchAnteil >= IchSicht.NahAb ? IchSicht.DrehungZu(k.Drehung) : null;

    // ---------- Antippen (wie StadtFlaeche.Tippen) ----------

    /// <summary>
    /// A 1.59.1 (Weisung P12-867): beim Einrichten zaehlt ein Tipp auf das sichtbare Stueck (Strahl gegen seinen Quader,
    /// <see cref="InnenTreffer"/>), nicht nur der Bodenpunkt dahinter. Liegt der Bodenpunkt in der Vorschau, bleibt er (zweites
    /// Tippen stellt auf). Wie <c>StadtFlaeche.Tippen</c> der App.
    /// </summary>
    public static System.Numerics.Vector2 EinrichtenTreffer(StadtSpiel spiel, (System.Numerics.Vector3 Start, System.Numerics.Vector3 Richtung)? strahl, System.Numerics.Vector2 boden)
    {
        if (!spiel.Einrichten || spiel.Innen is not { } innen || strahl is not { } s || spiel.InVorschau(boden.X, boden.Y))
        {
            return boden;
        }
        return InnenTreffer.Moebel(innen, s.Start, s.Richtung) ?? boden;
    }

    /// <summary>
    /// Antippen an (x, y) Punkten: drinnen Bodenpunkt, draussen zuerst ein getroffenes Haus (Weg zum Ort), sonst der genaue
    /// Punkt auf dem Gelaende. Ohne „Antippen zum Gehen“ (<see cref="Gehbedienung.AntippenAn"/>) geht die Figur nicht.
    /// </summary>
    public void Tippen(double x, double y)
    {
        if (!Gehbedienung.AntippenAn)
        {
            return;
        }
        var kamera = Aktuell;
        var (b, h) = ((float)Breite, (float)Hoehe);
        _folgenAb = 0;
        if (Spiel.ImInnenraum)
        {
            if (kamera.Boden((float)x, (float)y, b, h) is { } p)
            {
                p = EinrichtenTreffer(Spiel, kamera.Strahl((float)x, (float)y, b, h), p);
                Spiel.GeheZu(p.X, p.Y);
            }
        }
        else if (kamera.Strahl((float)x, (float)y, b, h) is { } strahl && Spiel.Szene.OrtBei(strahl.Start, strahl.Richtung) is { } ort)
        {
            Spiel.GeheZu(ort.Id);
        }
        else if (kamera.Boden((float)x, (float)y, b, h, Spiel.Szene.Gelaende is null ? null : Spiel.Szene.BodenHoehe) is { } boden)
        {
            Spiel.GeheZu(boden.X, boden.Y);
        }
    }

    // ---------- je Bild ----------

    /// <summary>
    /// Ein Bild (nach dem Gehen der Figur): rechter Stick dreht wie die rechte Maustaste, die Kamera folgt der Figur weich (und
    /// nach dem Gehen noch <see cref="NachlaufSekunden"/>), die Ich-Sicht laeuft weiter (wie <c>StadtFlaeche.KameraRechnen</c>).
    /// </summary>
    public void Takt(double dt)
    {
        dt = Math.Max(0, dt);
        _uhr += dt;
        var kamera = Aktuell;
        // Patch 2a (SL 631): ohne Daumen auf dem rechten Bildschirm-Stick dreht der Kamera-Stick des Controllers denselben Weg
        var (dx, dy) = Empfindlichkeit.Umsehen(_sticks.Rechts is null && PadAktiv(PadUmsehen) ? PadDrehen(dt) : _sticks.Drehen(dt));
        if (Math.Abs(dx) + Math.Abs(dy) > 1e-9)
        {
            Kamerabedienung.RechteMaus(kamera, Fest, new Kameragriff.Schritt(Kameragriff.Art.Drehen, Dy: dy, Grad: (float)dx * Kameragriff.GradJePunkt));
        }
        var figur = (Spiel.FigurX, Spiel.FigurZ);
        // Sprung der Figur beim Wechsel der Flaeche (Betreten, Verlassen) ist kein Gehen: die App folgt nur nach
        // Fortschreiten/Mitfahrt/Gehtasten, die neue Innenkamera bleibt so auf der Raummitte (StadtFlaeche.InnenNeu, Fund P2-D)
        var flaeche = Spiel.FlaecheId;
        var geht = Spiel.Geht || (figur != _figurVorher && flaeche == _flaecheVorher);
        _figurVorher = figur;
        _flaecheVorher = flaeche;
        if (geht)
        {
            _nachlaufBis = _uhr + NachlaufSekunden;
        }
        if ((geht || _uhr < _nachlaufBis) && _uhr >= _folgenAb)
        {
            var k = kamera.Folgen(Spiel.FigurX, Spiel.FigurZ, dt);
            if (!Spiel.ImInnenraum && Spiel.Szene.Gelaende is not null)
            {
                kamera.ZielY += (Spiel.Szene.BodenHoehe(Spiel.FigurX, Spiel.FigurZ) - kamera.ZielY) * k;
            }
        }
        _ich.Takt(kamera, Spiel, (float)dt, BusFaehrtFigur);
        if (kamera.Ich != _ichWarAn)
        {
            _ichWarAn = kamera.Ich;
            _ich.RichtungNeu(kamera);
            IchAnsage?.Invoke(kamera.Ich, kamera.Ich ? SpielProbeTexte.IchSichtAn + " " + IchSicht.Ansage(kamera, Spiel) : SpielProbeTexte.IchSichtAus);
        }
        else if (_ich.RichtungNeu(kamera))
        {
            IchAnsage?.Invoke(true, IchSicht.Ansage(kamera, Spiel));
        }
    }

    /// <summary>
    /// Lage der Kamera fuer die Darstellung: Auge, Achsen (rechts, hoch, zurueck; wie die Zeilen der umgekehrten Sichtmatrix der
    /// Engine), senkrechtes Sichtfeld in Grad, naechste Ebene und Bildversatz (Bildraum). So zeigt Godot genau das Bild der Engine.
    /// </summary>
    public readonly record struct Lage(Vector3 Auge, Vector3 Rechts, Vector3 Hoch, Vector3 Zurueck, float Sichtfeld, float Nah, float Versatz);

    /// <summary>Die <see cref="Lage"/> der aktuellen Kamera.</summary>
    public Lage LageJetzt()
    {
        var k = Aktuell;
        return LageVon(k, (float)(Breite / Math.Max(Hoehe, 1)));
    }

    /// <summary>Die <see cref="Lage"/> einer Kamera bei Seitenverhaeltnis <paramref name="seiten"/> (Breite durch Hoehe).</summary>
    public static Lage LageVon(Kamera k, float seiten)
    {
        Matrix4x4.Invert(k.Sicht, out var welt);
        return new Lage(new Vector3(welt.M41, welt.M42, welt.M43), new Vector3(welt.M11, welt.M12, welt.M13), new Vector3(welt.M21, welt.M22, welt.M23),
            new Vector3(welt.M31, welt.M32, welt.M33), k.SichtfeldJetzt(seiten), k.Nah, k.Versatz * (1f - k.IchAnteilBild));
    }

    /// <summary>
    /// Fuer die Darstellung mit Bildversatz: Groesse und Verschiebung eines Frustums (wie Godot <c>Camera3D.SetFrustum</c>, Hoehe
    /// fest) mit derselben Abbildung wie <see cref="Kamera.Projektion"/> (Perspektive, danach Bildraum um den Versatz nach oben).
    /// </summary>
    public static (float Groesse, float VersatzY) Frustum(Lage l)
    {
        var halb = l.Nah * MathF.Tan(l.Sichtfeld * MathF.PI / 360f);
        return (2f * halb, -l.Versatz * halb);
    }
}
