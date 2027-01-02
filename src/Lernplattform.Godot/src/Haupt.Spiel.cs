using System.Diagnostics;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Welle 1 (Weisungen GP-57/GP-58, Kurzplan GP-44 A1 bis A3): der Spielkern im Godot-Teil. Aus der App gestartet oeffnet
/// der Godot-Teil nach dem Aufbau der Stadt im Hintergrund den Spielstand (<see cref="SpielAnbindung"/>: lernplattform.db des
/// Datenordners, dieselben Kern-Objekte wie die bisherige Spielseite). Danach geht die Figur nach den Regeln des Kerns: gehaltene
/// Tasten/Stick = frei gehen, Antippen/Klicken = Weg des Kerns; Uhr, Geld und Ort laufen im Spielstand weiter. Vor dem Ende
/// schreibt <see cref="SpielKernBeenden"/> alle Schritte, dann liest die App neu. Ohne Figur, mit anderer Fachrichtung oder in
/// einer Paket-Stadt bleibt es bei Phase 1 (frei ansehen, nichts geschrieben). Gegenprobe/Messung: <c>--ohne-spielkern</c>.
/// </summary>
public partial class Haupt
{
    // ---------- Schnittstelle fuer die Teile P2-B, P2-C, P2-D (Weisung GP-59; Regeln: Meldung GP-45) ----------
    // Jeder Teil baut nur in eigenen Dateien (partial class Haupt) und haengt sich ueber diese Haken ein. Ohne Umsetzung tut ein
    // Haken nichts (C# partial-Methoden). Haupt.cs und diese Datei aendert nur GP-P2 im Sammelzweig.

    /// <summary>Der Spielkern (null bis er offen ist; <see cref="SpielAnbindung.NurAnsehen"/> sagt, ob gespielt wird).</summary>
    private SpielAnbindung? Kern => _kern;

    /// <summary>Einmal, sobald der Kern offen ist (auch bei "nur ansehen", z. B. ohne Figur -> Figur-Anlage, P2-C).</summary>
    partial void SpielKernGeoeffnet(SpielAnbindung kern);

    /// <summary>Je Bild nach dem Gehen der Figur (Tafel, Kopfzeile, Innenraum, Questlog auffrischen).</summary>
    partial void SpielBildTakt(double dt);

    /// <summary>Je Bild statt der Kamera der Probe: setzt <paramref name="erledigt"/>, wenn der Teil die Kamera gesetzt hat (P2-B).</summary>
    partial void KameraFuehren(float dt, ref bool erledigt);

    /// <summary>Vor jeder Eingabe in der Stadt, zuerst die Tafel (P2-C): <paramref name="verbraucht"/> = genommen (kein Tippen,
    /// kein Drehen).</summary>
    partial void EingabeVorherTafel(InputEvent e, ref bool verbraucht);

    /// <summary>Danach Karte und Kamera-Gesten (P2-B), dann Knoepfe in der Welt (P2-D); jeweils nur, wenn noch nicht verbraucht.</summary>
    partial void EingabeVorherKarte(InputEvent e, ref bool verbraucht);

    /// <summary>Knoepfe und Questgeber in der Welt (P2-D).</summary>
    partial void EingabeVorherWelt(InputEvent e, ref bool verbraucht);

    /// <summary>Je Bild fuer Innenraum, Tueren und Quests in der Welt (P2-D), nach <see cref="SpielBildTakt"/>.</summary>
    partial void InnenraumTakt(double dt);

    /// <summary>Die Figur ist hinein- oder hinausgegangen (<paramref name="drinnen"/>; P2-D baut die Szene um, P2-B die Kamera).</summary>
    partial void SzeneGewechselt(bool drinnen);

    /// <summary>Wie <see cref="SzeneGewechselt"/>, fuer die Kamera (P2-B).</summary>
    partial void KameraSzeneGewechselt(bool drinnen);

    private bool _warDrinnen;

    /// <summary>Alle Haken eines Bilds nach dem Gehen (aus Haupt.cs).</summary>
    private void SpielHakenTakt(double dt)
    {
        if (_kern?.Spiel is { } spiel && spiel.ImInnenraum != _warDrinnen)
        {
            _warDrinnen = spiel.ImInnenraum;
            using (Zeitbuch.Abschnitt("Logik/Haken/Szene gewechselt"))
            {
                SzeneGewechselt(_warDrinnen);
                KameraSzeneGewechselt(_warDrinnen);
            }
        }
        using (Zeitbuch.Abschnitt("Logik/Haken/Bildtakt"))
        {
            SpielBildTakt(dt);
        }
        BilderprobeSchritt();
        using (Zeitbuch.Abschnitt("Logik/Haken/Innenraum"))
        {
            InnenraumTakt(dt);
        }
        // Phase 3 T0: Zug, Schranken, Verkehr, Mitfahrt in festen Schritten, dann zeichnen die Teile (Haupt.Bewegt.cs)
        using (Zeitbuch.Abschnitt("Logik/Haken/Bewegt"))
        {
            BewegtSchritt(dt);
        }
        using (Zeitbuch.Abschnitt("Logik/Haken/Bus"))
        {
            BusVorabTakt();
        }
        // Umstieg Godot (GU-02, Luecke L3): Ton und Musik nach dem Gehen (Haupt.Ton.cs)
        using (Zeitbuch.Abschnitt("Logik/Haken/Ton"))
        {
            TonTakt();
        }
    }

    /// <summary>Alle Eingabe-Haken (aus Haupt.cs); true = verbraucht.</summary>
    private bool SpielHakenEingabe(InputEvent e)
    {
        // Luecke L4 Teil 2: im Bearbeiten-Modus „Knöpfe anordnen“ geht keine Eingabe ins Spiel (Escape = Abbrechen)
        if (AnordnenEingabe(e))
        {
            return true;
        }
        // Patch 2a (SL 631): Knoepfe und Abzuege des Controllers als Aufgaben (derselbe Weg wie die Tasten), nie an Karte oder Welt
        if (ControllerEreignis(e))
        {
            return true;
        }
        var verbraucht = false;
        EingabeVorherTafel(e, ref verbraucht);
        if (!verbraucht)
        {
            EingabeVorherKarte(e, ref verbraucht);
        }
        if (!verbraucht)
        {
            EingabeVorherWelt(e, ref verbraucht);
        }
        return verbraucht;
    }

    /// <summary>Den Spielstand neu oeffnen (nach Figur-Anlage, Platzwahl, Fachrichtungswechsel): schreibt alles, oeffnet neu.</summary>
    /// <param name="stadt1">A 1.67.0 (GU-45b Punkt 1): nach der Zugfahrt die schon im Hintergrund frisch gelesenen Daten von Stadt 1
    /// (zu ihnen gehoert die vorbereitete Zielstadt), sonst null.</param>
    private void SpielKernNeuOeffnen(SpielGrundlage.Daten? stadt1 = null)
    {
        // GU-16: hatte der alte Kern kein Spiel (ohne Figur, Platzwahl), hat niemand die Inhalte benutzt: der neue nimmt dieselben
        // (vorher las er alle Dateien ein zweites Mal); mit Spiel wie bisher neu gelesen
        _datenUnbenutzt = stadt1 ?? (_kern is { Spiel: null } ? _stadt1Daten : null);
        SpielKernBeenden();
        _kern = null;
        _kernGemeldet = false;
        KameraNeuFuerNeuenKern();
        SpielKernStarten();
    }

    private bool _kernGemeldet;

    /// <summary>GU-16: Inhalte, die ein Kern ohne Spiel geladen hat (nur fuer das naechste Oeffnen).</summary>
    private SpielGrundlage.Daten? _datenUnbenutzt;

    /// <summary>GU-16: beim Start ohne Figur im Hintergrund gebaute Szene fuer die neue Figur (<see cref="SpielAnbindung.SzeneFuerNeueFigur"/>).</summary>
    private StadtSzene? _szeneNeueFigur;

    /// <summary>GU-16: im Strang des Oeffnens gerechneter Verkehr und Zug fuer genau diese Szene (nimmt BewegtSchritt einmal).</summary>
    private (StadtSzene Szene, Verkehr Verkehr, ZugAnsicht Zug)? _bewegtVorab;

    /// <summary>GU-16: Dauer des letzten Oeffnens im Hintergrund (nur Angabe im Start-Test).</summary>
    private double _kernOeffnenMs;

    private SpielAnbindung? _kern;
    private Task<(SpielAnbindung Kern, SpielGrundlage.Daten Daten)>? _kernLaden;

    /// <summary>A 1.58.4 (P12-863 Punkt 2): ein Spielstand wird geoeffnet (das Startbild wartet auf ihn, <see cref="LadeFolge"/>).</summary>
    private bool _kernErwartet;

    /// <summary>A 1.58.4: das Oeffnen ist gescheitert (das Startbild wartet dann nicht weiter, Fehler wie bisher gemeldet).</summary>
    private bool _kernFehler;
    private Vector2 _tippStart;
    private ulong _tippAb;
    private bool _tippen;

    /// <summary>Spielstand im Hintergrund oeffnen (nur aus der App, nie im Messlauf). A 1.58.4 (P12-863 Punkt 2): beim Start gleich
    /// neben dem Rechnen der Stadt (er braucht sie nicht), vorher erst nach ihrem Aufbau (die Wartezeiten addierten sich).</summary>
    private void SpielKernStarten()
    {
        // A 1.58.4: nie waehrend der Grafikweg-Messung (sonst lag das Menue der Spielstand-Wahl mitten in der Messung ueber dem
        // Startbild, liess sich antippen und verschwand mit dem Neustart wieder; das Oeffnen kostete die Messung Rechenzeit).
        // Bleibt der gemessene Weg der Sieger, oeffnet GrafikwegSchritt den Spielstand nach der Messung.
        if (!AusApp || Arg("--ohne-spielkern") || Arg("--messlauf") || MessungLaeuft || AustauschOrdner() is not { } ordner
            || Path.GetDirectoryName(Path.GetFullPath(ordner).TrimEnd(Path.DirectorySeparatorChar)) is not { } datenordner)
        {
            return;
        }
        var geraet = _uebergabe?.Geraet is { Length: > 0 } g ? g : (OS.GetName() == "Android" ? "Handy" : "PC");
        var fehlerLog = Path.Combine(datenordner, Core.Diagnose.Fehlerprotokoll.DateiName);
        _kernErwartet = true;
        _kernFehler = false;
        // nur Proben (Bildfolge, ladefolge.py): --spielkern-verzoegern <ms> oeffnet so langsam wie am Lenovo (dort mehrere
        // Sekunden), damit die Gegenprobe --ladefolge-alt die Luecke zwischen Stadt und Menue im Bild zeigt
        var verzoegern = ArgZahl("--spielkern-verzoegern");
        var vorhanden = _datenUnbenutzt;
        _datenUnbenutzt = null;
        var vorbereitet = _szeneNeueFigur;
        _szeneNeueFigur = null;
        // Gegenprobe GU-16: --figur-ohne-vorbereitung = wie bisher (Inhalte neu lesen, Szene erst nach "Los geht's" bauen)
        var ohneVorbereitung = Arg("--figur-ohne-vorbereitung");
        _kernLaden = Task.Run(() =>
        {
            var uhr = Stopwatch.StartNew();
            if (verzoegern > 0)
            {
                Thread.Sleep(verzoegern);
            }
            var daten = !ohneVorbereitung && vorhanden is not null ? vorhanden : SpielGrundlage.Laden(Quelle.Lesen);
            var ladenMs = uhr.Elapsed.TotalMilliseconds;
            // A 1.67.0 (GU-45b Punkt 1 = a): ist die Figur in einer Paket-Stadt, spielt der Kern dort (Daten aus dem Paket)
            var a = SpielAnbindung.Oeffnen(datenordner, geraet, daten, Festzeit.Heute, Jahreszeiten.Heute, fehlerLog,
                pakete: _uebergabe?.SpielPakete, vorbereitet: ohneVorbereitung ? null : vorbereitet,
                stadtVon: k => k is null ? daten : PaketDaten(k, daten, fehlerLog));
            // GU-16: noch keine Figur: die Szene der neuen Figur gleich hier bauen (dieser Strang gehoert zum Start, das Startbild
            // wartet auf ihn), damit "Los geht's" sie nicht ein zweites Mal rechnen muss
            if (!ohneVorbereitung && a.NurAnsehen == SpielAnbindung.GrundOhneFigur)
            {
                var szeneAb = uhr.Elapsed.TotalMilliseconds;
                _szeneNeueFigur = SpielAnbindung.SzeneFuerNeueFigur(daten, Festzeit.Heute, Jahreszeiten.Heute);
                GD.Print($"SPIELKERN Szene fuer neue Figur gebaut in {uhr.Elapsed.TotalMilliseconds - szeneAb:0} ms");
            }
            if (a.Spiel is { } sp)
            {
                GD.Print("SPIELKERN Szene vorbereitet genommen: " + (sp.ZielVorbereitetGenommen ? "ja" : "nein"));
                // GU-16: die reinen Rechnungen fuer Verkehr und Zug (vorher im ersten Spielbild auf dem Haupt-Strang, 76 und 130 ms)
                // gleich hier im Strang des Oeffnens; das Spiel wartet auf ihn, die Zeit steht im Messpunkt. Gleiches Ergebnis: beide
                // haengen nur von der Szene ab (BewegtSchritt nimmt sie nur fuer genau diese Szene)
                if (!ohneVorbereitung)
                {
                    var vorabAb = uhr.Elapsed.TotalMilliseconds;
                    _bewegtVorab = (sp.Szene, Verkehr.Fuer(sp.Szene), new ZugAnsicht(sp.Szene));
                    GD.Print($"SPIELKERN Verkehr und Zug vorab in {uhr.Elapsed.TotalMilliseconds - vorabAb:0} ms");
                }
            }
            GD.Print($"SPIELKERN offen in {uhr.ElapsedMilliseconds} ms (Inhalte laden {ladenMs:0} ms), nur ansehen: {a.NurAnsehen ?? "nein"}");
            _kernOeffnenMs = uhr.Elapsed.TotalMilliseconds;
            if (a.Fehlt is { } fehlt)
            {
                GD.Print($"ZUGREISE Figur in {fehlt.Kennung}, Paket fehlt hier: Stadt 1 mit Hinweis");
            }
            else if (a.StadtDerFigur is { } in_)
            {
                GD.Print($"ZUGREISE Spielkern in der Paket-Stadt {in_}");
            }
            return (a, daten);
        });
    }

    /// <summary>Ganze Zahl nach einem Argument (0 = fehlt oder keine Zahl).</summary>
    private int ArgZahl(string name)
    {
        var a = AlleArgs();
        var i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var z) ? z : 0;
    }

    /// <summary>Je Bild: fertig geoeffneten Spielkern uebernehmen; true = der Kern fuehrt die Figur.</summary>
    private bool SpielKernBereit()
    {
        if (_kern is null && _kernLaden is { IsCompleted: true } t)
        {
            _kernLaden = null;
            if (t.IsCompletedSuccessfully)
            {
                _kern = t.Result.Kern;
                // A 1.58.4: die Tafel nimmt dieselben Spiel-Inhalte (vorher lud SpielKernGeoeffnet sie ein zweites Mal auf dem
                // Haupt-Strang, genau beim Wechsel ins Menue)
                // A 1.67.0 (GU-45b Punkt 1): die Daten der Stadt, in der gespielt wird (nach der Zugfahrt eine andere)
                _stadt1Daten = t.Result.Daten;
                _spielDaten = t.Result.Kern.Spiel is not null ? t.Result.Kern.Daten : _spielDaten ?? t.Result.Daten;
            }
            else
            {
                _kernFehler = true;
                var f = t.Exception?.GetBaseException();
                GD.PrintErr("SPIELKERN_FEHLER " + f);
                Fehler.Melden("Spielkern oeffnen: " + f);
            }
        }
        // A 1.58.4: der Spielstand kann jetzt vor der Stadt fertig sein; Tafel und Kopfzeile erst mit der Stadt
        if (_kern is { } k && !_kernGemeldet && _d is not null)
        {
            _kernGemeldet = true;
            using (Zeitbuch.Abschnitt("Logik/Bewegen/Kern geoeffnet"))
            {
                SpielKernGeoeffnet(k);
            }
            if (_imProzess)
            {
                // Eine Engine U5 A3 (b): wo die Figur nach dem (Wieder-)Oeffnen der Stadt steht (Probe vergleicht mit "STADT ende")
                if (StadtImProzess.Platz is { } platz && k.Spiel is { } sp)
                {
                    StadtImProzess.Platz = null;
                    var zurueck = sp.PlatzWiederherstellen(platz);
                    GD.Print("STADT figur_zurueck " + (zurueck ? "ja" : "nein") + " gemerkt=" + platz.Ort + "/" + platz.Flaeche);
                    if (zurueck)
                    {
                        _ort = new Vector3(sp.FigurX, sp.ImInnenraum ? InnenAnsicht.FigurY : _d!.BodenAn(sp.FigurX, sp.FigurZ), sp.FigurZ);
                    }
                }
                GD.Print("STADT figur_start runde=" + StadtImProzess.Runden + " " + FigurZeile());
            }
        }
        return _kern?.Spiel is not null;
    }

    /// <summary>Ein Bild mit dem Spielkern: Eingabe wie <see cref="Bewegen"/> (vor = weg von der Kamera), Figur aus dem Kern.</summary>
    private void SpielKernBewegen(Vector2 ein, float dt)
    {
        var spiel = _kern!.Spiel!;
        // A 1.62.0 (Weisung P12-861, B2P-31 F1/F2/F4): Tempo der 3D-Figur; Tasten = Gehen, mit Umschalttaste Joggen, Stick stufenlos
        // bis 3,0 m/s, angetippte Wege joggen. Der Kern bekommt nur die Richtung (Laenge 1) und den Faktor auf sein Tempo.
        var innen = spiel.ImInnenraum;
        if (ein.LengthSquared() >= 0.01f)
        {
            var wunsch = FigurGang.Wunsch(TastenEingabe().Length(), _stick.Length(), Input.IsKeyPressed(Key.Shift), _spielfigur?.GehMs ?? 0.98f);
            _gehMs = FigurGang.Naeher(Math.Max(_gehMs, FigurGang.Anlauf), wunsch, dt);
            spiel.TempoFaktor = FigurGang.Faktor(_gehMs, innen);
            ein = ein.Normalized();
            _gehLetzte = ein;
            _auslauf = 0f;
        }
        else if (_gehMs > 0f && !spiel.Geht && _auslauf < FigurGang.AuslaufHoechstens)
        {
            // Auslauf (Fuss-Halt beim Anhalten): langsamer werden und erst stehen bleiben, wenn der schwingende Fuss neben dem
            // stehenden ist; so rutscht beim Anhalten kein Fuss (hoechstens AuslaufHoechstens Sekunden)
            _auslauf += dt;
            _gehMs = Math.Max(FigurGang.Anlauf, FigurGang.Naeher(_gehMs, 0f, dt * FigurGang.Bremsen / FigurGang.Beschleunigung));
            if (_gehMs <= FigurGang.Anlauf + 1e-3f && _spielfigur?.KannStehen != false)
            {
                _gehMs = 0f;
                spiel.TempoFaktor = FigurGang.WegFaktor(innen);
            }
            else
            {
                spiel.TempoFaktor = FigurGang.Faktor(_gehMs, innen);
                ein = _gehLetzte;
            }
        }
        else
        {
            _gehMs = 0f;
            _auslauf = 0f;
            spiel.TempoFaktor = FigurGang.WegFaktor(innen);
        }
        spiel.GroesseFaktor = SpielfigurGroesseFaktor(innen);
        _kern.Takt(dt, -ein.Y, ein.X, _drehung, _kameraFuehrung?.GehBlick);
        var x = spiel.FigurX;
        var z = spiel.FigurZ;
        _ort = new Vector3(x, _d!.BodenAn(x, z), z);
    }

    /// <summary>Antippen/Klicken ohne Ziehen: Bodenpunkt unter dem Finger (Ebene in Hoehe der Figur), dorthin gehen.</summary>
    private void SpielKernTippen(Vector2 bild)
    {
        if (!SpielKernBereit())
        {
            return;
        }
        var von = _kamera.ProjectRayOrigin(bild);
        var richtung = _kamera.ProjectRayNormal(bild);
        if (Mathf.Abs(richtung.Y) < 1e-4f)
        {
            return;
        }
        var t = (_ort.Y - von.Y) / richtung.Y;
        if (t <= 0)
        {
            return;
        }
        var p = von + (richtung * t);
        GD.Print($"SPIELKERN tippen {p.X:0.00} {p.Z:0.00} -> {_kern!.Tippen(p.X, p.Z)}");
    }

    /// <summary>Tippen erkennen: kurz (unter 300 ms) und kaum bewegt (unter 12 Bildpunkte), linke Maustaste oder ein Finger.</summary>
    // Wunsch P2-B (GP-46/GP-60): gehaltene Gehtasten nach der Tastenbelegung der Optionen (Aufgaben geh_*), wie _gehTasten der App
    private readonly HashSet<string> _gehTasten = new(StringComparer.Ordinal);

    /// <summary>Die Geh-Aufgabe der Taste nach der Tastenbelegung (null = keine Gehtaste).</summary>
    private static string? GehAufgabe(InputEventKey k) =>
        KameraTasten.Name(OS.GetKeycodeString(k.Keycode)) is { } name && Tastenbelegung.Aktuell.AufgabeFuer(name) is { } a
            && Tastenbelegung.Gehen.Contains(a) ? a : null;

    /// <summary>Losgelassen wird immer gezaehlt (auch wenn die Tafel die Taste nimmt), sonst bliebe eine Gehtaste haengen.</summary>
    public override void _Input(InputEvent e)
    {
        // Patch 2a (GU-45ax): wartet die Tafel „Controller“ auf einen Knopf, nimmt sie ihn vor der Oberflaeche
        if (ControllerBelegenEingabe(e))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        HudEingabeArt(e);
        if (e is InputEventKey { Pressed: false } k && GehAufgabe(k) is { } a)
        {
            _gehTasten.Remove(a);
        }
    }

    /// <summary>Fenster verliert den Fokus: keine Taste mehr gehalten (wie die App).</summary>
    private void GehTastenLoslassen() => _gehTasten.Clear();

    /// <summary>Gehrichtung aus den gehaltenen Gehtasten und dem linken Stick, im Format von <see cref="Bewegen"/> (vor = -Y).</summary>
    private Vector2 GehEingabe() => TastenEingabe() + _stick;

    /// <summary>Gehrichtung nur aus den gehaltenen Gehtasten (vor = -Y).</summary>
    private Vector2 TastenEingabe()
    {
        var (vor, seit) = Steuerung.AusTasten(_gehTasten.Contains(Tastenbelegung.GehVor), _gehTasten.Contains(Tastenbelegung.GehZurueck),
            _gehTasten.Contains(Tastenbelegung.GehLinks), _gehTasten.Contains(Tastenbelegung.GehRechts));
        return new Vector2((float)seit, (float)-vor);
    }

    /// <summary>Gewuenschtes Tempo der Figur (m/s), weich nachgefuehrt.</summary>
    private float _gehMs;

    /// <summary>Letzte Gehrichtung (fuer den Auslauf) und Dauer des Auslaufs (s).</summary>
    private Vector2 _gehLetzte;
    private float _auslauf;

    private void SpielKernEingabe(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } taste && GehAufgabe(taste) is { } geh)
        {
            _gehTasten.Add(geh);
        }
        // je System nur eine Art (Android meldet einen Finger sonst zusaetzlich als Maus: zwei Wege, zwei Ereignisse)
        var handy = FingerWieHandy;
        if (!handy && e is InputEventMouseButton { ButtonIndex: MouseButton.Left } m)
        {
            TippenMelden(m.Pressed, m.Position);
        }
        else if (handy && e is InputEventScreenTouch t)
        {
            TippenMelden(t.Pressed, t.Position);
        }
    }

    private void TippenMelden(bool gedrueckt, Vector2 wo)
    {
        if (gedrueckt)
        {
            _tippStart = wo;
            _tippAb = Time.GetTicksMsec();
            _tippen = true;
        }
        else
        {
            TippenEnde(wo);
        }
    }

    private void TippenEnde(Vector2 wo)
    {
        if (_tippen && Time.GetTicksMsec() - _tippAb < 300 && wo.DistanceTo(_tippStart) < 12f)
        {
            SpielKernTippen(wo);
        }
        _tippen = false;
    }

    /// <summary>Vor jedem Ende (Zurueck, Fenster zu, Zurueck-Taste): offenen Halt und alle Spielschritte schreiben. Wartet auf ein
    /// noch laufendes Oeffnen, damit nie ein Schreiber uebrig bleibt.</summary>
    private void SpielKernBeenden()
    {
        try
        {
            if (_kern is null && _kernLaden is { } t)
            {
                t.Wait(TimeSpan.FromSeconds(30));
                SpielKernBereit();
            }
            _kern?.Beenden();
        }
        catch (Exception f) when (f is AggregateException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            GD.PrintErr("SPIELKERN_ENDE_FEHLER " + f);
            Fehler.Melden("Spielkern beenden: " + f);
        }
    }
}
