using System.Diagnostics;
using System.Globalization;
using System.Text;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Godot-Probe Stufe 0 (Weisung GP-01): Stadt 1 aus unserer Engine (fertige Netze, bytegleich), Shader des Spiels als
/// Godot-Shader, Winter, Tag/Nacht mit Laternenlicht, Figur geht frei, Kamera wie im Spiel (Abstand 8, Neigung 52 Grad,
/// Sichtfeld 40 Grad), Messung und "Bericht senden". Renderer "Mobile" (Vulkan) oder "Compatibility" (OpenGL ES 3) waehlbar.
/// </summary>
public partial class Haupt : StadtBild
{
    private const float Tempo = 1.0f;

    private Node3D _figur = null!;
    private Label _anzeige = null!;
    private Label _status = null!;
    private double _zeit;
    private readonly Stopwatch _uhr = Stopwatch.StartNew();
    private long _logikAb;
    private double _letztes;
    private Messung _laufend = new();
    private readonly List<Messung.Ergebnis> _ergebnisse = [];
    private double _ersteBildMs = -1;
    private Vector2 _stick, _stickStart;
    private int _stickFinger = -1, _drehFinger = -1;
    private float _drehStartX;
    private bool _messlauf;
    private int _abschnitt;
    private double _abschnittAb;
    private string _letzterBericht = "";

    // EE-W29 Punkt 2: setzt auch der Startbildschirm (Hauptszene), wenn er beim ersten Start bleibt
    internal static bool _lernstartGezeigt;

    public override void _Ready()
    {
        // A 1.67.4 (Weisung EE-W7, Lenovo-Mess-Release): Optionen > "Probe: Lernen in Godot (Messung)" der App (Uebergabe lern_probe)
        // oder --lernstart (Oberflaechen-Probe, EE-W1; ein Export nimmt keine Szene von der Befehlszeile an) oeffnen einmal den
        // Probe-Startbildschirm; "Spielen" kommt hierher zurueck und spielt wie immer
        if (!_lernstartGezeigt && LernProbeGewuenscht())
        {
            _lernstartGezeigt = true;
            SetProcess(false);
            SetPhysicsProcess(false);
            SetProcessInput(false);
            SetProcessUnhandledInput(false);
            GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://Lernen/LernStart.tscn");
            return;
        }
        // Welle A 1.58.0 (Nico P12-777): neue Schranke am Bahnuebergang (hinter dem Gehweg, langer Baum) nur im Godot-Spiel
        Lernplattform.Core.Spiel.Probe.Bahnuebergang.NeuImProzess();
        // Phase 2: die Zurueck-Taste des Handys beendet Godot nicht selbst (zuerst schliesst sie die Tafel, Haupt.Austausch)
        GetTree().QuitOnGoBack = false;
        // A 1.67.7 (GU-45bh): das Fenster-X beendet nicht Godot selbst, sondern ueber GodotEnde (Schlange der Hilfsarbeiter leeren, sonst
        // haengt Godot unter Vulkan beim Beenden); siehe _Notification in Haupt.Austausch.cs
        GetTree().AutoAcceptQuit = false;
        // GU-45bj 2a: nur fuer die Ende-Probe (Schalter --schlange-messen) den Stand der Schlange melden, sonst nichts
        GodotEnde.SchlangeMessenFallsVerlangt(GetTree());
        // Meldung GU-93: auf jedem Weg zum Ende gibt der Ton seine Godot-Dinge frei, bevor GodotEnde wartet, bis Godot sie losgelassen hat
        GodotEnde.VorDemEnde += TonEnde;
        // Patch 2a (SL 631): Controller abgezogen = alles los
        Input.JoyConnectionChanged += ControllerVerbindung;
        if (AustauschStart())
        {
            return;
        }
        // A 1.62.0 (P12-861): Werkzeug-Laeufe der Figurteile (Bau, Pruefung), nur aus der Befehlszeile
        if (Figuren.FigurWerkzeug.Start(this))
        {
            return;
        }
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        UmgebungUndKameraBauen();
        _g.Laden(OS.GetCmdlineUserArgs().Concat(OS.GetCmdlineArgs()).ToArray());
        StufeAusUebergabe();
        SonneBauen();
        OberflaecheBauen();
        Laden();
        // A 1.58.4 (P12-863 Punkt 2): den Spielstand gleich neben der Stadt oeffnen; das Startbild wartet auf beide (LadeFolge)
        SpielKernStarten();
        // A 1.68.0 (EE-W43): das Startbild steht schon vor dem ersten Bild dieser Stadt (nicht erst im ersten Logik-Schritt)
        StartbildVorab();
        // Weisung GU-45cp Frage 2 a: Beginn der Ladefolge dieser Stadt (Grenze der Bildfolge in werkzeuge/godot/ladefolge.py; frueher die
        // Zeile "LPSPIEL spiel_start" des eigenen Prozesses ":spiel"), Frage 1 a: Systemleisten beim Startbild
        GD.Print($"LADEFOLGE spiel_start ms={Time.GetTicksMsec()} uhr={DateTime.UtcNow:HH:mm:ss.fff} runde={StadtImProzess.Runden} pid={OS.GetProcessId()}");
        LadeZeichnungAn();   // A 1.69.0 (EE-W60 B): je gezeichnetem Bild eine Zeile LADEZEICHNUNG (Beleg der Bildfolge)
        // A 1.68.2 (EE-W49/49a): die Stadt laeuft am Handy und Tablet immer quer und ohne Systemleisten (wie die alte App im Spiel);
        // auch wenn sie ohne den Lern-Start beginnt. Vor LeistenStart (die Gegenprobe dort zeigt die Leisten danach wieder).
        GodotLernen.LernGeraet.Setzen(GodotTeil.Bereich.Spiel, null);
        LeistenStart();
        GD.Print("GPBERICHT bereit args=" + string.Join(" ", AlleArgs()));
    }

    /// <summary>Nach dem Aufbau der Stadt: Laeufe aus der Befehlszeile starten (Messlauf, Tor 1).</summary>
    private void NachDemAufbau()
    {
        if (Arg("--messlauf") && Arg("--tor1"))
        {
            Tor1Starten(Arg("--takt-alt"));
        }
        else if (Arg("--messlauf"))
        {
            MesslaufStarten(Arg("--kosten"), Arg("--kaufhaus"));
        }
    }

    // ---------- GP-23: Messlauf Tor 1 = genau Voreinstellung niedrig (V1), nur Aufloesung 100 %, am Kaufhaus ----------
    private Grafik? _vorTor1;
    private bool _augeGesetzt;
    private Vector3 _letztesAuge;
    private float _letzteZeit;
    private static readonly StringName NameAugeX = "uAugeX", NameAugeY = "uAugeY", NameAugeZ = "uAugeZ", NameZeit = "uZeit";
    private bool _tor1Lauf;

    private void Tor1Starten() => Tor1Starten(false);

    /// <summary>GP-27: <paramref name="alterTakt"/> = Gegenprobe mit den Ablaeufen von APK 31 (Fernnetz je Sichtkegel neu,
    /// Instanz-Lagen jedes Bild), sonst wie heute.</summary>
    private void Tor1Starten(bool alterTakt)
    {
        if (_d is null || _messlauf)
        {
            return;
        }
        _vorTor1 = _g.Kopie();
        _g.BodenZuerst = false;
        _g.MitDurch = false;
        _g.TaktFernSichtkegel = alterTakt;
        _g.TaktInstanzenJedesBild = alterTakt;
        _g.TaktAugeFest = false;
        _g.TaktAltUniforms = alterTakt;
        _g.TaktOhneProtokoll = false;
        _g.Variante = 1;
        _g.Voreinstellung(0);
        _g.Aufloesung = 100;
        _g.OhneTeile = false;
        _g.OhneSparen = false;
        _g.OhneFestwerte = false;
        _g.ShaderProbe = 0;
        _g.Bereinigen();
        GrafikAnwenden();
        _tor1Lauf = true;
        MesslaufStarten(false, true);
    }

    private string Tor1Zeile(List<Messung.Ergebnis> alle)
    {
        var schlecht = alle.Min(e => e.Mitte > 0 ? 1000 / e.Mitte : 0);
        return string.Create(CultureInfo.InvariantCulture,
            $"Tor 1: niedrig bei 100 % (Voreinstellung niedrig: Netze und Kleingruen wie niedrig, Normal-Maps aus, Filter aus; nur Aufloesung 100 %), Kaufhaus-Ecke; Ziel 30 Bilder/s im schlechtesten Abschnitt (aus Mitte): {schlecht:0.0} -> {(schlecht >= 30 ? "ERREICHT" : "nicht erreicht")}\n");
    }

    private Task<Stadtdaten>? _rechnen;

    /// <summary>GU-15 Schritt 1: Pruefzeilen und Schreiben des Zwischenspeichers nach dem Rechnen (null = aus dem Speicher gelesen).</summary>
    private Task? _pruefzeilen;

    /// <summary>GU-23: Pruefzeilen rechnen gerade (Hintergrund) und wie oft sie mit --pruefzeilen-dauernd fertig wurden.</summary>
    private volatile bool _pruefzeilenAktiv;
    private int _pruefzeilenLaeufe;

    /// <summary>Phase 1 (Frage 2a): die Stadt im Hintergrund mit unserer Engine rechnen; das Bild bleibt waehrenddessen
    /// bedienbar (kein schwarzer Bildschirm). Fertig baut <see cref="Aufbauen"/> die Szene im naechsten Bild.</summary>
    private void Laden()
    {
        _status.Text = "Die Stadt wird vorbereitet …";
        // Gegenproben: --ohne-schere (Netze bytegleich mit der Probe), --schere-ohne-stellen (Dinge auf alter Hoehe wie im Entwurf)
        var args = AlleArgs();
        var schere = !args.Contains("--ohne-schere");
        var stellen = !args.Contains("--schere-ohne-stellen");
        // Phase 2 (GP-59 Antwort 3a): aus der App gestartet die fertige Stadt im Austausch-Ordner des Datenordners zwischenspeichern
        // und beim naechsten Start nur lesen (StadtSpeicher; Gegenprobe --ohne-speicher rechnet immer neu)
        // L12 / GU-24: die Testkarte mit eigenem Schluessel (Pruefsumme der Datei), damit ihr zweiter Start wie bei Stadt 1 nur liest
        // GU-24: die Testkarten-Probe gibt ihren Ordner mit --stadt-speicher (ohne den Ablauf der App)
        var sp = Array.IndexOf(args, "--stadt-speicher");
        var speicher = (AustauschOrdner() ?? (sp >= 0 && sp + 1 < args.Length ? args[sp + 1] : null)) is { } ordner && !args.Contains("--ohne-speicher") ? ordner : null;
        // P2-A: Fest und Jahreszeit stehen im Schluessel (ein anderer Wert rechnet die Stadt neu)
        // A 1.58.3: die Rueckschritt-Bilderprobe waehlt beide (--fest, --jahreszeit). Umstieg Godot (GU-02, L1, Sammelliste 595):
        // das Spiel nimmt beide vom Datum wie die App (vorher immer Weihnachten im Winter), der Messlauf bleibt Weihnachten im Winter;
        // die Shader bekommen die Jahreszeit (vorher fest #define JZ 3, Schnee auch im Sommer)
        var (fest, jahreszeit) = StadtJahreszeit.Fuer(BilderprobeAn ? StadtJahreszeit.Anlass.Bilderprobe
            : Arg("--messlauf") ? StadtJahreszeit.Anlass.Messlauf : StadtJahreszeit.Anlass.Spiel,
            BilderprobeFest(), BilderprobeJahreszeit(), Festzeit.Heute, Jahreszeiten.Heute);
        _shaderJahreszeit = StadtJahreszeit.ShaderNummer(jahreszeit, innen: false);
        GD.Print($"Stadt: Fest {fest ?? "kein"}, Jahreszeit {jahreszeit} (Shader JZ {_shaderJahreszeit})");
        // S 0.82.0 (Weisung P12-964 G2): im Bildvergleich mit dem Werkzeug (--nur-stadt) alle Orte wie das Werkzeug; der Schluessel
        // bleibt ohne den Schalter unveraendert (alter Zwischenspeicher gilt weiter)
        var alleOrte = BilderprobeNurStadt;
        // Weisung P12-978: im Bildvergleich mit dem Werkzeug (nur --nur-stadt) auch ohne Dunst wie das Werkzeug
        _ohneDunst = alleOrte;
        var schluessel = alleOrte
            ? StadtSpeicher.Schluessel(StadtRechnen.Rechner, "schere=" + schere, "stellen=" + stellen, "fest=" + fest, "jahreszeit=" + jahreszeit, "alleorte=True")
            : StadtSpeicher.Schluessel(StadtRechnen.Rechner, "schere=" + schere, "stellen=" + stellen, "fest=" + fest, "jahreszeit=" + jahreszeit);
        // Umstieg Godot (GU-02, L2): Eingaben fuer die Stadt mit den Orten des Spielstands (Haupt.Orte.cs); beim Start gleich die
        // zuletzt gezeigte Stadt mit Orten, wenn sie zum Grund-Schluessel passt (sonst wie bisher die Stadt des neuen Stands)
        if (TestkarteDatei() is { } tkDatei)
        {
            schluessel = StadtSpeicher.Schluessel(StadtRechnen.Rechner, "schere=" + schere, "stellen=" + stellen, "fest=" + fest, "jahreszeit=" + jahreszeit,
                "testkarte=" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(tkDatei))));
        }
        string[] teile = ["schere=" + schere, "stellen=" + stellen, "fest=" + fest, "jahreszeit=" + jahreszeit];
        _stadtEingaben = (teile, schluessel, speicher, schere, stellen, fest, jahreszeit);
        var zuletzt = speicher is not null && !alleOrte && !OrteAus && TestkarteDatei() is null ? StadtSpeicher.ZuletztLesen(speicher, schluessel) : null;
        string[] behalten = zuletzt is { } zb ? [zb.Schluessel] : [];
        _rechnen = Task.Run(() =>
        {
            var uhr = Stopwatch.StartNew();
            // GU-15 Schritt 2: die Teilbau-Probe (--stadtteile-pruefen, Start-Test Runde 1) rechnet immer
            // GU-15 Schritt 5: die Stadt des Spiels liegt je Stadtteil im Speicher (Grundlage + nahe Stadtteile jetzt, Rest im Hintergrund)
            Stadtdaten? jeTeil = null;
            if (speicher is not null && !Arg("--stadtteile-pruefen") && (OrteZuletzt(speicher, zuletzt) ?? (jeTeil = StadtSpeicher.GrundlageLesen(speicher, schluessel)) ?? StadtSpeicher.Lesen(speicher, schluessel)) is { } fertig)
            {
                if (jeTeil is not null && ReferenceEquals(jeTeil, fertig))
                {
                    NachladenAusSpeicher(fertig, speicher, schluessel);
                }
                _ausSpeicherMs = uhr.Elapsed.TotalMilliseconds;
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"Stadt aus dem Zwischenspeicher: {fertig.Titel}; gelesen in {_ausSpeicherMs:0} ms (erstes Rechnen {fertig.GesamtMs} ms), Schluessel {schluessel}"));
                if (fertig.Abgesenkt.Length > 0)
                {
                    GD.Print("Abgesenkt (soll/ist): " + fertig.Abgesenkt);
                }
                if (fertig.Tuerwege.Length > 0)
                {
                    GD.Print("Tuerwege: " + fertig.Tuerwege);
                }
                if (fertig.Tuerplatten.Length > 0)
                {
                    GD.Print("Tuerplatten: " + fertig.Tuerplatten);
                }
                if (fertig.WegeStoss.Length > 0)
                {
                    GD.Print("Wege-Stoss: " + fertig.WegeStoss);
                }
                if (fertig.Modelle.Length > 0)
                {
                    GD.Print("Modelle: " + fertig.Modelle);
                }
                if (fertig.Bodenflicken.Length > 0)
                {
                    GD.Print("Bodenflicken: " + fertig.Bodenflicken);
                }
                if (fertig.Parks.Length > 0)
                {
                    GD.Print("Parks: " + fertig.Parks);
                }
                // Zeiten dieses Starts (Bericht, Ladezeit der Rueckgabe, erwartete Ladezeit des Startbilds)
                fertig.LadenMs = 0;
                fertig.BauenMs = 0;
                fertig.SchereMs = 0;
                fertig.GesamtMs = (long)Math.Ceiling(_ausSpeicherMs);
                return fertig;
            }
            // Umstieg Godot (L12): mit --testkarte die Stadt aus dieser Datei (Nachlade-Probe, Haupt.Testkarte.cs); im Hintergrund
            // gelesen, damit ein Lesefehler wie jeder Rechenfehler als STADT_FEHLER endet
            var testkarte = TestkarteFassung();
            // GU-15 Schritt 3/4 (Nachladen): die Grundlage und die Stadtteile um den Start rechnen, der Rest im Hintergrund nach
            // dem Ladeplan (Haupt.Nachladen.cs); Pruefzeilen und Zwischenspeicher danach. Mit --stadtteile-pruefen (Probe) oder
            // --ohne-nachladen alles vorab wie bis GU-15 Schritt 2
            var (neu, arbeit) = StadtRechnen.Vorbereiten(Quelle.Lesen, GD.Print, schere, stellen, fest, jahreszeit, fassung: testkarte, alleOrte: alleOrte);
            NachladenBeginnen(neu, arbeit, speicher, schluessel, behalten, alles: Arg("--stadtteile-pruefen") || Arg("--ohne-nachladen"));
            return neu;
        });
    }

    /// <summary>Lesezeit der Stadt aus dem Zwischenspeicher (ms; -1 = gerechnet).</summary>

    /// <summary>Prueft je Bild, ob das Rechnen fertig ist; true, solange die Stadt noch nicht da ist.</summary>
    private bool NochAmRechnen()
    {
        if (_d is not null)
        {
            return false;
        }
        if (_rechnen is not { IsCompleted: true } r)
        {
            return true;
        }
        if (r.IsFaulted)
        {
            var f = r.Exception?.GetBaseException();
            _status.Text = "Die Stadt konnte nicht geladen werden: " + f?.GetType().Name + " " + f?.Message;
            GD.PrintErr("STADT_FEHLER " + f);
            Fehler.Melden("Stadt rechnen: " + f);
            _rechnen = null;
            // L12: mit --testkarte gleich mit Bericht beenden (Lauf 82 hing sonst bis zum Zeitlimit)
            TestkarteAbbruch("Stadt rechnen: " + f?.GetType().Name + " " + f?.Message);
            return true;
        }
        _rechnen = null;
        StartAbschnitt("Stadt gerechnet");
        // Beleg "bytegleich" (Tests/CI): Pruefsummen je Netz wie stadt1_pruefsummen.txt des Auslesers der Probe; GU-15 Schritt 4:
        // erst wenn alle Stadtteile da sind (PruefsummenSchreiben, Haupt.Nachladen.cs)
        _teilDa = _nachArbeit is { } na && !na.AlleDa ? Enumerable.Range(0, na.Anzahl).Select(na.Da).ToArray() : null;
        _nachladen = !Arg("--ohne-nachladen");
        PruefsummenSchreiben(r.Result);
        Aufbauen(r.Result);
        StartAbschnitt("aufgebaut");
        SpieltestStarten();
        BilderprobeStarten();
        _status.Text = "";
        NachDemAufbau();
        return _d is null;
    }

    /// <summary>
    /// S 0.83.0 (Weisung P12-1043 Fund H3): Pruefung "Kamera" fuer den Start-Test (nur mit --pruefsummen): Kamerafahrt um alle
    /// Zellen des Gelaendes der aktiven Fassung mit dem Gelaende, das die Spielkamera draussen bekommt (<see cref="KameraHang.Fuer"/>,
    /// wie KameraFuehrung.Aktuell); Bereich des Spiels und freie Kamera wie die Bilderprobe. Soll: nie im Gelaende; Gegenprobe
    /// GP_KAMERA_HANG_ALT=1 = rot.
    /// </summary>
    private static void KameraHangPruefen(Stadtdaten d)
    {
        var fassung = Lernplattform.Core.Stadtbau.AktiveFassung.Laden(Quelle.Lesen);
        if (Lernplattform.Core.Spiel.Probe.Gelaende.Aus(fassung.Stadtdaten) is not { } g)
        {
            GD.Print("KAMERA_HANG kein Gelaende");
            return;
        }
        var uhr = Stopwatch.StartNew();
        var kennt = KameraHang.Fuer(g, false);
        var spiel = KameraHang.Fahren(g, d.Breite, d.Tiefe, kennt, KameraHang.SpielAbstaende, KameraHang.SpielNeigungen);
        var frei = KameraHang.Fahren(g, d.Breite, d.Tiefe, kennt, KameraHang.FreiAbstaende, KameraHang.FreiNeigungen);
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"KAMERA_HANG Zellen {spiel.Zellen}, Spiel: Blicke {spiel.Blicke}, im Gelaende {spiel.ImGelaende}, gerueckt {spiel.Gerueckt}; frei: Blicke {frei.Blicke}, im Gelaende {frei.ImGelaende}, gerueckt {frei.Gerueckt}, kleinster Abstand {frei.KleinsterAbstand:0.###}, {uhr.ElapsedMilliseconds} ms"));
    }

    /// <summary>A 1.61.0: Figur als Kapsel in Groesse und Augenhoehe der Spielfigur (GP-37: Kapsel bleibt in Phase 1, Masse aus
    /// der Engine); die Darstellung ruft das nach den Instanz-Saetzen (gleiche Stelle im Baum wie bis A 1.60.0).</summary>
    private protected override void NachDenSaetzen()
    {
        // A 1.62.0 (Weisung P12-861 E2): die Spielfigur als 3D-Modell statt der Kapsel (GP-37), Haupt.Spielfigur.cs
        // Umstieg Godot (GU-02, L2): beim Tausch der Stadt bleibt die Figur (gleiche Stelle im Baum: nach den neuen Saetzen)
        if (TauschLaeuft && _figur is not null && IsInstanceValid(_figur))
        {
            MoveChild(_figur, GetChildCount() - 1);
            return;
        }
        _figur = new Node3D { Name = "Figur" };
        AddChild(_figur);
    }

    private protected override void MaterialFuerBewegtes(Func<Shader, int, ShaderMaterial> material) => BewegtMaterialMerken(material);

    /// <remarks>Umstieg Godot (GU-02, L2): nach einem Tausch der Stadt kein Vorwaermen (gleiche Programme, die Figur ist schon unterwegs).</remarks>
    private protected override void AufbauFertig()
    {
        if (!TauschLaeuft)
        {
            VorwaermenStarten();
        }
    }

    public override void _Process(double delta)
    {
        // Umstieg Godot (GU-16 Punkt 1): Zerlegung der Bildzeit im Start-Test (nur Messung, Haupt.StartMessung.cs)
        ZeitbuchBildAnfang();
        using (Zeitbuch.Abschnitt("Logik"))
        {
            ProzessInnen(delta);
        }
    }

    private void ProzessInnen(double delta)
    {
        // A 1.58.1 (P12-814 Punkt 1 (1)): Beginn der Spiel-Logik dieses Bilds (Spalte "Logik" im Godot-Bericht)
        _logikAb = Stopwatch.GetTimestamp();
        LebtSchritt();
        if (UebergabeSchritt())
        {
            // GP-51 Punkt 2: alter Prozess wartet auf den neuen; Ring dreht weiter, die Zahl bleibt stehen
            StartbildDrehen();
            return;
        }
        StartbildSchritt();
        // A 1.59.1 (P12-875): Diagnose der Bildfolge beim Laden (nur aus der App, nur Protokoll)
        if (AusApp)
        {
            LadeBildMelden();
        }
        UebernahmeSchritt();
        using (Zeitbuch.Abschnitt("Logik/TafelSchritt"))
        {
            TafelSchritt();
        }
        if (NochAmRechnen())
        {
            return;
        }
        var jetzt = _uhr.Elapsed.TotalMilliseconds;
        var abstand = _letztes > 0 ? jetzt - _letztes : 0;
        _letztes = jetzt;
        if (_ersteBildMs < 0 && _d is not null)
        {
            _ersteBildMs = Time.GetTicksMsec();
            StartAbschnitt("erstes Stadtbild");
        }
        // A 1.58.3: in der Bilderprobe fester Takt (bildgleich wiederholbar)
        delta = BilderprobeTakt(delta);
        _zeit += delta;
        SpieltestSchritt(delta);
        // Umstieg Godot (L12): Gang ueber die Testkarte (nur mit --testkarte)
        TestkarteSchritt(delta);
        // A 1.58.4 (P12-863 Punkt 2): bis alles geladen ist (Stadt, Spielstand, erstes Bild des Menues) geht keine Eingabe ins Spiel
        if (LadenFertig())
        {
            Bewegen((float)delta);
        }
        using (Zeitbuch.Abschnitt("Logik/Haken"))
        {
            SpielHakenTakt(delta);
        }
        using (Zeitbuch.Abschnitt("Logik/Kamera"))
        {
            KameraSetzen((float)delta);
        }
        using (Zeitbuch.Abschnitt("Logik/Vorwaermen"))
        {
            VorwaermSchritt();
            // GU-25 F2: zweite Fassung der Programme fuer 75 % (Haupt.Nachwaermen.cs)
            NachwaermSchritt();
        }
        // Umstieg Godot (GU-02, L2): freigespielte Orte des Spielstands (Haupt.Orte.cs)
        using (Zeitbuch.Abschnitt("Logik/Orte"))
        {
            OrteTakt();
        }
        // Wunsch P2-D (GP-49/GP-56): drinnen steht _ort in Raumkoordinaten und die Stadt ist nicht sichtbar, also keine Stadtteile nachladen
        // S 0.82.0 (Weisung P12-964 G2): im Bildvergleich mit dem Werkzeug (nur --nur-stadt) Stadtteile um das Ziel der Kamera
        // wie das Werkzeug (die Kamera des Werkzeugs ist frei, im Spiel folgt sie der Figur); ohne den Schalter unveraendert
        if (BilderprobeNurStadt && _kameraFuehrung?.Aktuell is { } nk && _d is not null)
        {
            _ort = new Vector3(nk.ZielX, _d.BodenAn(nk.ZielX, nk.ZielZ), nk.ZielZ);
        }
        if (_kern?.Spiel?.ImInnenraum != true)
        {
            using (Zeitbuch.Abschnitt("Logik/Kacheln"))
            {
                using (Zeitbuch.Abschnitt("Logik/Kacheln/Einsetzen"))
                {
                    NachladenSchritt();
                }
                using (Zeitbuch.Abschnitt("Logik/Kacheln/Bauen"))
                {
                    KachelnNachladen();
                }
                using (Zeitbuch.Abschnitt("Logik/Kacheln/Anwenden"))
                {
                    GruenNachAbstand();
                    KachelnAnwenden(false);
                }
            }
        }
        using (Zeitbuch.Abschnitt("Logik/Instanzen"))
        {
            InstanzenAuswaehlen();
        }
        // S 0.82.0 (P12-959): Bildvergleich mit dem Werkzeug, nach allem Bewegten dieses Bilds (nur mit --nur-stadt)
        if (BilderprobeNurStadt)
        {
            NurStadtZeigen();
        }
        var rid = GetViewport().GetViewportRid();
        var gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid);
        var cpu = RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid) + RenderingServer.GetFrameSetupTimeCpu();
        // GP-10/11: Dreiecke und Aufrufe nur der 3D-Szene (Hauptdurchgang); die Monitore "RenderTotal..." zaehlen die
        // 2D-Bedienelemente mit (eine grosse Textanzeige gab bis zu 904 Aufrufe)
        var sicht = RenderingServer.ViewportRenderInfoType.Visible;
        var dreiecke = RenderingServer.ViewportGetRenderInfo(rid, sicht, RenderingServer.ViewportRenderInfo.PrimitivesInFrame);
        var aufrufe = RenderingServer.ViewportGetRenderInfo(rid, sicht, RenderingServer.ViewportRenderInfo.DrawCallsInFrame);
        var schattenAufrufe = RenderingServer.ViewportGetRenderInfo(rid, RenderingServer.ViewportRenderInfoType.Shadow, RenderingServer.ViewportRenderInfo.DrawCallsInFrame);
        var aufrufeGesamt = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        // GP-27 Takt: je Bild nur schreiben, was sich aendert, und mit festen Namen (StringName). Vorher legte jeder Aufruf aus
        // dem Text "uAugeX" einen neuen StringName an: ~10 KB verwalteter Speicher je Bild, unter Android (Mono) danach alle
        // ~300 Bilder eine Speicherbereinigung = der Ruckler im festen Takt. Gegenprobe --takt-alt-uniforms.
        var auge = _kamera.GlobalPosition;
        var zeitWert = _g.Stufe == 0 ? 0f : (float)(_zeit % 3600.0);
        if (_g.TaktAltUniforms)
        {
            foreach (var m in _materialien)
            {
                m.SetShaderParameter("uAugeX", auge.X);
                m.SetShaderParameter("uAugeY", auge.Y);
                m.SetShaderParameter("uAugeZ", auge.Z);
                m.SetShaderParameter("uZeit", zeitWert);
            }
            _augeGesetzt = false;
        }
        else if (!(_g.TaktAugeFest && _augeGesetzt))
        {
            var augeNeu = !_augeGesetzt || auge != _letztesAuge;
            var zeitNeu = !_augeGesetzt || zeitWert != _letzteZeit;
            if (augeNeu || zeitNeu)
            {
                foreach (var m in _materialien)
                {
                    if (augeNeu)
                    {
                        m.SetShaderParameter(NameAugeX, auge.X);
                        m.SetShaderParameter(NameAugeY, auge.Y);
                        m.SetShaderParameter(NameAugeZ, auge.Z);
                    }
                    if (zeitNeu)
                    {
                        m.SetShaderParameter(NameZeit, zeitWert);
                    }
                }
            }
            _letztesAuge = auge;
            _letzteZeit = zeitWert;
            _augeGesetzt = _materialien.Count > 0;
        }
        if (abstand > 0)
        {
            _laufend.Bild(abstand, gpu, cpu, dreiecke, aufrufe, aufrufeGesamt, schattenAufrufe);
        }
        BildLogSchritt(jetzt, abstand, Stopwatch.GetElapsedTime(_logikAb).TotalMilliseconds, cpu, gpu);
        FotoSchritt();
        GrafikwegSchritt(jetzt, abstand, gpu, cpu, dreiecke, aufrufe);
        AnpassungTakt(jetzt, abstand, gpu); // Umstieg Godot GU-02 L5
        BelastungTakt(jetzt, abstand, cpu, gpu); // A 1.67.0 GU-45b Punkt 4
        if (_messlauf)
        {
            MesslaufSchritt(jetzt);
        }
        else if (_laufend.Anzahl >= 120)
        {
            var e = _laufend.Fertig("laufend");
            _anzeige.Text = Kopf() + "\n" + Messung.Zeile(e);
            _laufend = new Messung();
        }
    }

    private string Kopf() => string.Create(CultureInfo.InvariantCulture,
        $"{Renderer()} | {RenderingServer.GetVideoAdapterName()} | {GetViewport().GetVisibleRect().Size.X:0}x{GetViewport().GetVisibleRect().Size.Y:0} | {(_minute >= Nacht ? "Nacht" : "Tag")}\n{_g.Zeile()}");

    private static string Renderer() =>
        RenderingServer.GetCurrentRenderingMethod() switch { "mobile" => "Mobile (Vulkan)", "gl_compatibility" => "Compatibility (OpenGL)", var x => x }
        + " " + RenderingServer.GetCurrentRenderingDriverName();

    private void Bewegen(float dt)
    {
        // GU-16: Abschnitt der Zerlegung (nur im Start-Test gemessen)
        using var zeitbuch = Zeitbuch.Abschnitt("Logik/Bewegen");
        if (_d is null || _messlauf)
        {
            return;
        }
        // Phase 2 Welle 1 (GP-44 A1): mit Spielstand fuehrt der Kern die Figur (auch ohne Eingabe: angetippter Weg, Halt).
        // Wunsch P2-B: Gehtasten nach der Tastenbelegung, Drehen macht nur die Kamera des Spiels (Q/E dort, sonst doppelt)
        if (SpielKernBereit())
        {
            var geh = GehEingabe();
            SpielKernBewegen(geh.LengthSquared() < 0.01f ? Vector2.Zero : geh.LimitLength(1f), dt);
            return;
        }
        var ein = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        if (Input.IsKeyPressed(Key.A)) { ein.X -= 1; }
        if (Input.IsKeyPressed(Key.D)) { ein.X += 1; }
        if (Input.IsKeyPressed(Key.W)) { ein.Y -= 1; }
        if (Input.IsKeyPressed(Key.S)) { ein.Y += 1; }
        if (Input.IsKeyPressed(Key.Q)) { _drehung += 90f * dt; }
        if (Input.IsKeyPressed(Key.E)) { _drehung -= 90f * dt; }
        ein += _stick;
        if (ein.LengthSquared() < 0.01f)
        {
            return;
        }
        ein = ein.LimitLength(1f);
        var d = Mathf.DegToRad(_drehung);
        // vorwaerts = von der Kamera weg (Kamera steht bei Drehung 0 auf +Z)
        var vor = new Vector3(-Mathf.Sin(d), 0, -Mathf.Cos(d));
        var rechts = new Vector3(Mathf.Cos(d), 0, -Mathf.Sin(d));
        var schritt = ((vor * -ein.Y) + (rechts * ein.X)) * Tempo * dt;
        var neu = _ort + schritt;
        if (_d.KannStehen(neu.X, neu.Z))
        {
            _ort = new Vector3(neu.X, _d.BodenAn(neu.X, neu.Z), neu.Z);
        }
        else if (_d.KannStehen(neu.X, _ort.Z))
        {
            _ort = new Vector3(neu.X, _d.BodenAn(neu.X, _ort.Z), _ort.Z);
        }
        else if (_d.KannStehen(_ort.X, neu.Z))
        {
            _ort = new Vector3(_ort.X, _d.BodenAn(_ort.X, neu.Z), neu.Z);
        }
    }

    private void KameraSetzen(float dt = 0f)
    {
        if (_figur is null)
        {
            return;
        }
        SpielfigurTakt(dt);
        // Phase 2 (GP-59, Teil P2-B): Kamera wie im Spiel, sobald der Teil sie fuehrt
        var erledigt = false;
        KameraFuehren(dt, ref erledigt);
        if (erledigt)
        {
            return;
        }
        KameraAufZiel(_kamZiel ?? _ort);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        // A 1.58.4 (P12-863 Punkt 2): waehrend des Ladens steht das Startbild vorn, keine Eingabe geht ins Spiel
        if (!_ladeFertig)
        {
            LadeEingabeGesperrt(e);
            LoslassenNachziehen(e);
            return;
        }
        if (SpielHakenEingabe(e))
        {
            LoslassenNachziehen(e);
            return;
        }
        SpielKernEingabe(e);
        var breite = GetViewport().GetVisibleRect().Size.X;
        switch (e)
        {
            case InputEventScreenTouch t when t.Pressed && t.Position.X < breite / 2 && _stickFinger < 0:
                _stickFinger = t.Index;
                _stickStart = t.Position;
                break;
            case InputEventScreenTouch t when t.Pressed && t.Position.X >= breite / 2 && _drehFinger < 0:
                _drehFinger = t.Index;
                _drehStartX = t.Position.X;
                break;
            case InputEventScreenTouch t when !t.Pressed:
                if (t.Index == _stickFinger) { _stickFinger = -1; _stick = Vector2.Zero; }
                if (t.Index == _drehFinger) { _drehFinger = -1; }
                break;
            case InputEventScreenDrag g when g.Index == _stickFinger:
                _stick = ((g.Position - _stickStart) / 120f).LimitLength(1f);
                break;
            case InputEventScreenDrag g when g.Index == _drehFinger:
                _drehung -= (g.Position.X - _drehStartX) * 0.3f;
                _drehStartX = g.Position.X;
                break;
            case InputEventMouseMotion m when (m.ButtonMask & MouseButtonMask.Right) != 0:
                _drehung -= m.Relative.X * 0.3f;
                _neigung = Math.Clamp(_neigung + (m.Relative.Y * 0.25f), 35f, 70f);
                break;
        }
    }

    // ---------- Oberflaeche ----------

    private void OberflaecheBauen()
    {
        var ebene = new CanvasLayer();
        AddChild(ebene);
        // Vergleichsbilder ohne Bedienelemente (Pixelvergleich nur auf der Bildflaeche)
        ebene.Visible = !OS.GetCmdlineUserArgs().Contains("--foto");
        var kasten = new VBoxContainer { Position = new Vector2(12, 12) };
        ebene.AddChild(kasten);
        _anzeige = new Label { Text = "Godot-Probe: lädt …", Visible = !Arg("--anzeige-aus") };
        _anzeige.AddThemeColorOverride("font_color", Colors.White);
        _anzeige.AddThemeColorOverride("font_outline_color", Colors.Black);
        _anzeige.AddThemeConstantOverride("outline_size", 6);
        kasten.AddChild(_anzeige);
        var reihe = new HBoxContainer();
        kasten.AddChild(reihe);
        if (AusApp)
        {
            // Phase 1: aus der App nur "Zurueck" (Probe-Knoepfe nur ohne App, fuer Entwicklung und Tests)
            _anzeige.Visible = false;
            Knopf(reihe, "Zurück", Zurueck);
        }
        else
        {
            ProbeKnoepfe(reihe);
        }
        _status = new Label { Text = "" };
        _status.AddThemeColorOverride("font_color", Colors.Yellow);
        _status.AddThemeColorOverride("font_outline_color", Colors.Black);
        _status.AddThemeConstantOverride("outline_size", 6);
        kasten.AddChild(_status);
        MenueBauen(ebene);
    }

    private void ProbeKnoepfe(HBoxContainer reihe)
    {
        Knopf(reihe, "Anzeige ein/aus", AnzeigeUmschalten);
        Knopf(reihe, "Tag/Nacht", () => { _minute = _minute >= Nacht ? Tag : Nacht; LichtSetzen(); });
        Knopf(reihe, "Grafik", () => _menue.Visible = !_menue.Visible);
        Knopf(reihe, "Renderer wechseln", RendererWechseln);
        Knopf(reihe, "Messlauf", () => MesslaufStarten(false, false));
        Knopf(reihe, "Messlauf Kaufhaus", () => MesslaufStarten(false, true));
        Knopf(reihe, "Messlauf Tor 1", Tor1Starten);
        Knopf(reihe, "Tor 1 alter Takt", () => Tor1Starten(true));
        Knopf(reihe, "Kosten messen", () => MesslaufStarten(true, false));
    }

    private static void Knopf(Container c, string text, Action wenn)
    {
        var k = new Button { Text = text, CustomMinimumSize = new Vector2(150, 64), FocusMode = Control.FocusModeEnum.None };
        k.Pressed += wenn;
        c.AddChild(k);
    }

    /// <summary>Renderer fuer den naechsten Start in user://renderer.cfg (project_settings_override), dann Neustart.</summary>
    private void RendererWechseln()
    {
        var neu = RendererFuerNaechstenStart();
        _status.Text = "Renderer beim nächsten Start: " + (neu == "mobile" ? "Mobile (Vulkan)" : "Compatibility (OpenGL)") + ". Startet neu …";
        OS.SetRestartOnExit(true, OS.GetCmdlineArgs());
        GodotEnde.Beenden(GetTree());
    }

    // ---------- Messlauf (GP-04): feste Kamerarunde 60 s um den Startpunkt, jedes Mal gleich ----------
    // 1 s Einschwingen, dann 8 Abschnitte je 7,5 s: Tag (4) und Nacht (4), die Kamera dreht sich je Abschnitt um 90 Grad
    // (zwei Abschnitte Neigung 52 wie beim Start, zwei Neigung 35 mit weiterem Blick). Die Lage haengt nur von der Zeit ab.

    /// <summary>Mitte zwischen Kaufhaus (11..12,8 / 9,3..12,5), Elektromarkt (12,1..13,9 / 2,9..5,9) und Moebelhaus
    /// (17,2..19,2 / 7,3..10,7) in Stadt 1.</summary>
    private const float KaufhausX = 15.0f, KaufhausZ = 7.8f;
    private string _messOrt = "Start (vor Zuhause)";

    private const double AbschnittMs = 7500, EinschwingenMs = 1000, KostenMs = 5000;
    private bool _kostenlauf;
    private int _bilderLauf;
    private int _bilderSeitWechsel;
    private Grafik? _vorKosten;
    private readonly List<Messung.Ergebnis> _kosten = [];

    private static readonly string[] RundenNamen = [.. Enumerable.Range(0, 8).Select(i => (i < 4 ? "Tag" : "Nacht") + $" Runde {(i % 4) + 1} (Neigung {((i % 4) < 2 ? 52 : 35)})")];

    // GP-27: Namen fest (vorher je Bild ein neuer Text)
    private static (string Name, int Minute, float Neigung) RundeAbschnitt(int i) => i >= 8
        ? (MessLeuteNamen[Math.Clamp(i - 8, 0, MessLeute.Length - 1)], Tag, 52f)
        : (RundenNamen[Math.Clamp(i, 0, 7)], i < 4 ? Tag : Nacht, (i % 4) < 2 ? 52f : 35f);

    private void MesslaufStarten(bool kosten, bool kaufhaus)
    {
        if (_d is null || _messlauf)
        {
            return;
        }
        if (_vorwaermen >= 0)
        {
            // GP-18: erst nach dem Vorwaermen messen (sonst zaehlen die Vorwaerm-Bilder als Ausreisser)
            _messlaufWartet = (kosten, kaufhaus);
            return;
        }
        // GP-22 Punkt 3: vor jedem Messlauf (nicht Kosten) noch einmal vorwaermen; die Stufe kann seit dem Laden gewechselt sein
        // (Niedrig hat eigene Programme ohne Normal-Maps, ohne Kleingruen andere Netze)
        if (!_vorMesslaufGewaermt && !Arg("--ohne-vorwaermen"))
        {
            _vorMesslaufGewaermt = true;
            if (kosten)
            {
                // GP-29 (Nico Lenovo: Grundlage 1049 ms = Uebersetzen der V3-Programme im ersten Fall): vor dem Kostenlauf mit
                // der Grundlage vorwaermen; die uebrigen Faelle uebersetzen in ihrer Einschwingzeit, Ausreisser zeigt der Bericht
                _vorKostenWaermen = _g.Kopie();
                var grund = KostenGrundlage(_vorKostenWaermen);
                grund.Bereinigen();
                GrafikUebernehmen(grund);
            }
            VorwaermenStarten();
            _messlaufWartet = (kosten, kaufhaus);
            return;
        }
        _vorMesslaufGewaermt = false;
        AusreisserNeuerLauf();
        _kostenlauf = kosten;
        if (kosten)
        {
            _kosten.Clear();
            _vorKosten = _vorKostenWaermen ?? _g.Kopie();
            _vorKostenWaermen = null;
        }
        else
        {
            _ergebnisse.Clear();
            _leuteErgebnisse.Clear();
        }
        _messlauf = true;
        _abschnitt = -1;
        _abschnittAb = _uhr.Elapsed.TotalMilliseconds;
        // Nico 07.12.: zweiter Messort an der teuersten Stelle (Kaufhaus, Elektromarkt, Moebelhaus dicht beieinander)
        var (mx, mz) = kaufhaus ? _d.NaechsteFrei(KaufhausX, KaufhausZ) : (_d.StartX, _d.StartZ);
        _messOrt = kaufhaus ? string.Create(CultureInfo.InvariantCulture, $"Kaufhaus-Ecke (zwischen Kaufhaus, Elektromarkt und Moebelhaus) bei {mx:0.0} / {mz:0.0}") : "Start (vor Zuhause)";
        _ort = new Vector3(mx, _d.BodenAn(mx, mz), mz);
        _kamZiel = null;
        _abstand = Abstand;
        // wie ein frischer Start im Spiel: geladen genau die Stadtteile im Kreis Nah um den Start
        _geladen.Clear();
        KachelnAnwenden(true);
        // GP-11: waehrend der Messung keine wechselnde Anzeige; nur ein fester Hinweis mit Restzeit (einmal je Sekunde)
        _anzeigeVorMessung = _anzeige.Visible;
        _anzeige.Visible = Arg("--gegenprobe-anzeige");
        if (_anzeige.Visible)
        {
            // Gegenprobe GP-11: Zustand wie bis b27d4aa nach einem Messlauf (ganzer Bericht als grosse Anzeige)
            _anzeige.Text = Godot.FileAccess.FileExists("user://bericht_godotprobe.md") ? Godot.FileAccess.GetFileAsString("user://bericht_godotprobe.md") : BerichtText();
        }
        _menue.Visible = false;
        _status.Visible = true;
        _offenGesehen.Clear();
        _restSek = -1;
        _laufStart = DateTime.Now;
        HinweisSetzen(_abschnittAb);
        GD.Print("GPBERICHT messlauf_start kosten=" + kosten + " kaufhaus=" + kaufhaus + " renderer=" + RenderingServer.GetCurrentRenderingMethod());
    }

    private bool _vorMesslaufGewaermt;
    private Grafik? _vorKostenWaermen;

    private void MesslaufSchritt(double jetzt)
    {
        var anzahl = _kostenlauf ? KostenFaelle.Length : 8 + (MitMessLeute ? MessLeute.Length : 0);
        var dauer = Dauer;
        var seit = jetzt - _abschnittAb;
        if (_abschnitt < 0 ? seit >= EinschwingenMs : seit >= dauer)
        {
            if (_abschnitt >= 0)
            {
                (_kostenlauf ? _kosten : _abschnitt >= 8 ? _leuteErgebnisse : _ergebnisse).Add(_laufend.Fertig(_kostenlauf ? KostenFaelle[_abschnitt].Name : RundeAbschnitt(_abschnitt).Name));
            }
            _abschnitt++;
            _abschnittAb = jetzt;
            seit = 0;
            if (_abschnitt >= anzahl)
            {
                MesslaufEnde();
                return;
            }
            if (_kostenlauf)
            {
                var g = KostenGrundlage(_vorKosten!);
                KostenFaelle[_abschnitt].Setzen(g);
                g.Bereinigen();
                GrafikUebernehmen(g);
                _minute = Tag;
                _neigung = 35f;
                _drehung = 0f;
                LichtSetzen();
            }
            else
            {
                var a = RundeAbschnitt(_abschnitt);
                _minute = a.Minute;
                _neigung = a.Neigung;
                LichtSetzen();
                if (_abschnitt >= 8)
                {
                    // A 1.62.0 (E3): Messpunkt Leute
                    MessLeuteSetzen(_abschnitt - 8);
                }
            }
            _laufend = new Messung();
            _bilderSeitWechsel = 0;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"GPBERICHT abschnitt {_abschnitt} ms={jetzt:0}"));
        }
        if (_abschnitt == 0 && _bilderSeitWechsel <= 12)
        {
            // Lauf 17: im Emulator blieb Mobile nach Abschnitt 0 stehen; die ersten Bilder einzeln
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"GPBERICHT bild {_bilderSeitWechsel} ms={jetzt:0} drehung={_drehung:0.0}"));
        }
        if (++_bilderLauf % 30 == 0 && !_g.TaktOhneProtokoll)
        {
            Ereignis(TaktEreignis.Protokoll);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"GPBERICHT bilder {_bilderLauf} ms={jetzt:0}"));
        }
        _bilderSeitWechsel++;
        if (!_g.TaktOhneProtokoll)
        {
            HinweisSetzen(jetzt);
        }
        if (_abschnitt >= 0)
        {
            if (_anzeige.Visible) { _offenGesehen.Add("Messwerte-Anzeige"); }
            if (_menue.Visible) { _offenGesehen.Add("Grafik-Menue"); }
        }
        if (_abschnitt >= 8)
        {
            MessLeuteTakt(1f / 60f);
        }
        if (!_kostenlauf)
        {
            var i = Math.Max(0, _abschnitt);
            _drehung = _abschnitt < 0 ? 0f : (90f * (i % 4)) + (float)(90.0 * Math.Min(seit, Dauer) / Dauer);
            if (_abschnitt < 0)
            {
                _minute = Tag;
                _neigung = 52f;
            }
        }
        // Einschwingen: in der ersten Sekunde und den ersten 15 Bildern eines Kostenfalls nicht messen (Godot baut beim
        // Umschalten Shader-Pipelines, z. B. MSAA 4x: ein Bild von 5,8 s unter Software-Grafik)
        if (_abschnitt < 0 || (_kostenlauf && (seit < Math.Min(1000, Dauer / 5) || _bilderSeitWechsel < 15)))
        {
            _laufend = new Messung();
            _letztesBildMs = jetzt;
        }
        else if (!_kostenlauf)
        {
            AusreisserBild(jetzt, _abschnitt, RundeAbschnitt(_abschnitt).Name, seit);
        }
    }

    private void GrafikUebernehmen(Grafik g)
    {
        _g.Variante = g.Variante; _g.Stufe = g.Stufe; _g.Schatten = g.Schatten; _g.Kanten = g.Kanten; _g.Aufloesung = g.Aufloesung; _g.Fsr = g.Fsr;
        _g.Leuchten = g.Leuchten; _g.Filter = g.Filter; _g.Sicht = g.Sicht; _g.Nebel = g.Nebel; _g.Gruen = g.Gruen; _g.Teil = g.Teil;
        _g.ShaderProbe = g.ShaderProbe; _g.OhneTeile = g.OhneTeile; _g.OhneSparen = g.OhneSparen; _g.OhneFestwerte = g.OhneFestwerte; _g.NormalMapsAn = g.NormalMapsAn; _g.BodenZuerst = g.BodenZuerst; _g.MitDurch = g.MitDurch;
        _g.TaktFernSichtkegel = g.TaktFernSichtkegel; _g.TaktInstanzenJedesBild = g.TaktInstanzenJedesBild; _g.TaktAugeFest = g.TaktAugeFest; _g.TaktAltUniforms = g.TaktAltUniforms; _g.Schere = g.Schere; _g.OhneAuflagen = g.OhneAuflagen; _g.TaktOhneProtokoll = g.TaktOhneProtokoll;
        GrafikAnwenden();
    }

    private void MesslaufEnde()
    {
        _messlauf = false;
        MessLeuteWeg();
        if (_kostenlauf && _vorKosten is not null)
        {
            GrafikUebernehmen(_vorKosten);
            MenueZeigen();
        }
        _letzterBericht = BerichtText();
        _anzeige.Visible = _anzeigeVorMessung;
        var datei = LaufSpeichern(_letzterBericht);
        if (_tor1Lauf && _vorTor1 is not null)
        {
            // GP-23: nach dem Tor-1-Lauf wieder die Einstellungen von vorher
            _tor1Lauf = false;
            GrafikUebernehmen(_vorTor1);
            _g.Speichern();
            MenueZeigen();
        }
        _status.Text = (_kostenlauf ? "Kostenmessung" : "Messlauf") + " fertig und gespeichert (" + LaeufeOffen().Count + " Läufe für den nächsten Bericht) - jetzt \"Bericht senden\".";
        GD.Print("GPBERICHT lauf_gespeichert " + datei + " renderer=" + RenderingServer.GetCurrentRenderingMethod());
        MesslaufBeendetAusStartzeile();
    }

    // ---------- Fotos fuer die Vergleichsbilder: --foto <ordner> [--nur <nr>] ----------
    // 8 Ansichten wie GP-02 (4 Blickwinkel x Tag/Nacht, Abstand 8, Neigung 52) plus 3 Nahaufnahmen (GP-06):
    // Fassade links vom Start (Tag), Gehweg (Tag), naechste Laterne (Nacht). Ziel-Orte stehen im Protokoll (fuer das Spiel-Foto).

    private int _fotoNr = -1, _fotoWarten;

    private (string Name, int Minute, float Drehung, float Abstand, float Neigung, Vector3? Ziel)[] FotoListe()
    {
        var s = new Vector3(_d!.StartX, 0, _d.StartZ);
        var lampe = _d.Lampen.OrderBy(l => new Vector2(l.X - s.X, l.Z - s.Z).LengthSquared()).Select(l => new Vector3(l.X, l.Y, l.Z)).FirstOrDefault(s);
        Vector3 Boden(float x, float z) => new(x, _d.BodenAn(x, z), z);
        float Wert(string name, int k, float vorgabe)
        {
            var e = System.Environment.GetEnvironmentVariable(name);
            return e is null ? vorgabe : float.Parse(e.Split(',')[k], CultureInfo.InvariantCulture);
        }
        return
        [
            ("1_tag_blick1", Tag, 0f, Abstand, NeigungStart, null), ("2_tag_blick2", Tag, 90f, Abstand, NeigungStart, null),
            ("3_tag_blick3", Tag, 180f, Abstand, NeigungStart, null), ("4_tag_blick4", Tag, 270f, Abstand, NeigungStart, null),
            ("5_nacht_blick1", Nacht, 0f, Abstand, NeigungStart, null), ("6_nacht_blick2", Nacht, 90f, Abstand, NeigungStart, null),
            ("7_nacht_blick3", Nacht, 180f, Abstand, NeigungStart, null), ("8_nacht_blick4", Nacht, 270f, Abstand, NeigungStart, null),
            // GP_NAH_FASSADE / GP_NAH_GEHWEG = "dx,dz,abstand,neigung,drehung" (nur zum Einrichten der Nahaufnahmen)
            ("9_nah_fassade_tag", Tag, Wert("GP_NAH_FASSADE", 4, 0f), Wert("GP_NAH_FASSADE", 2, 4f), Wert("GP_NAH_FASSADE", 3, 35f),
                Boden(s.X + Wert("GP_NAH_FASSADE", 0, -1.6f), s.Z + Wert("GP_NAH_FASSADE", 1, 2.3f))),
            ("10_nah_gehweg_tag", Tag, Wert("GP_NAH_GEHWEG", 4, 0f), Wert("GP_NAH_GEHWEG", 2, 3f), Wert("GP_NAH_GEHWEG", 3, 52f),
                Boden(s.X + Wert("GP_NAH_GEHWEG", 0, 1.2f), s.Z + Wert("GP_NAH_GEHWEG", 1, 0f))),
            ("11_nah_laterne_nacht", Nacht, 0f, 3.5f, 35f, Boden(lampe.X, lampe.Z)),
            // GP-25 Punkt 1: Zuhause (Ort "zuhause" der Stadt bei 34,5 / 28,5) aussen, Tag, 4 Blickwinkel nah
            ("12_zuhause_blick1", Tag, 0f, 6f, 30f, Boden(34.5f, 28.5f)), ("13_zuhause_blick2", Tag, 90f, 6f, 30f, Boden(34.5f, 28.5f)),
            ("14_zuhause_blick3", Tag, 180f, 6f, 30f, Boden(34.5f, 28.5f)), ("15_zuhause_blick4", Tag, 270f, 6f, 30f, Boden(34.5f, 28.5f)),
            // GP-27 1c: Kaufhaus-Ecke (Ort des Messlaufs Kaufhaus) und Zuhause je Tag und Nacht, zwei Blickwinkel
            ("16_kaufhaus_tag_blick1", Tag, 0f, Abstand, NeigungStart, Boden(KaufhausX, KaufhausZ)), ("17_kaufhaus_tag_blick3", Tag, 180f, Abstand, NeigungStart, Boden(KaufhausX, KaufhausZ)),
            ("18_kaufhaus_nacht_blick1", Nacht, 0f, Abstand, NeigungStart, Boden(KaufhausX, KaufhausZ)), ("19_kaufhaus_nacht_blick3", Nacht, 180f, Abstand, NeigungStart, Boden(KaufhausX, KaufhausZ)),
            ("20_zuhause_nacht_blick1", Nacht, 0f, 6f, 30f, Boden(34.5f, 28.5f)), ("21_zuhause_nacht_blick3", Nacht, 180f, 6f, 30f, Boden(34.5f, 28.5f)),
            // GP-25 Punkt 2 (Schere): Strasse nah von der Seite (flach), Tuerweg flach, Uebergang, Gehweg-Kante, je Tag und Nacht
            ("22_strasse_seite_tag", Tag, 90f, 2.2f, 10f, Boden(40.5f, 27.5f)), ("23_strasse_seite_nacht", Nacht, 90f, 2.2f, 10f, Boden(40.5f, 27.5f)),
            ("24_tuerweg_flach_tag", Tag, 0f, 2.5f, 14f, Boden(38.6f, 28.6f)), ("25_tuerweg_flach_nacht", Nacht, 0f, 2.5f, 14f, Boden(38.6f, 28.6f)),
            ("26_uebergang_tag", Tag, 0f, 4f, 40f, Boden(40.5f, 30.3f)), ("27_uebergang_nacht", Nacht, 0f, 4f, 40f, Boden(40.5f, 30.3f)),
            ("28_bordstein_nah_tag", Tag, 45f, 1.4f, 20f, Boden(39.9f, 28.0f)),
            // GP-31 F2: Stelle, an der der Tuerweg auf den Gehweg trifft (x 39,7 / z 28,6), von der Seite und schraeg
            ("29_tuerweg_an_gehweg_seite_tag", Tag, 180f, 1.0f, 12f, Boden(39.6f, 28.6f)),
            ("30_tuerweg_an_gehweg_schraeg_tag", Tag, 270f, 1.4f, 15f, Boden(39.6f, 28.6f)),
            // GP-33: abgesenkte Dinge nah (Laterne am Start, Haltestelle 21,3 / 46,4), flach von der Seite
            ("31_laterne_fuss_tag", Tag, 90f, 1.6f, 8f, Boden(lampe.X, lampe.Z)), ("32_haltestelle_tag", Tag, 180f, 2.2f, 12f, Boden(21.1f, 46.6f)),
            ("33_bahnuebergang_tag", Tag, 90f, 3f, 20f, Boden(32f, 17f)), ("34_bahnuebergang_seite_tag", Tag, 0f, 2.5f, 8f, Boden(32f, 17f)),
            // GP-34 Frage 1a: Rampe vor dem Bahnuebergang, Tag, 4 Blickwinkel flach (Rampe sichtbar) und einmal von oben
            ("35_bahnuebergang_blick1_tag", Tag, 0f, 3.5f, 14f, Boden(32f, 17f)), ("36_bahnuebergang_blick2_tag", Tag, 90f, 3.5f, 14f, Boden(32f, 17f)),
            ("37_bahnuebergang_blick3_tag", Tag, 180f, 3.5f, 14f, Boden(32f, 17f)), ("38_bahnuebergang_blick4_tag", Tag, 270f, 3.5f, 14f, Boden(32f, 17f)),
            ("39_bahnuebergang_oben_tag", Tag, 0f, 4.5f, 60f, Boden(32f, 17f)),
            // GP-36 R1: Nahaufnahmen der Ecken des Belags (31,851..32,516 / 16,64..17,36) am hinteren Rand, je aus der Richtung
            // von Bild 35 (Drehung 0) und Bild 37 (Drehung 180)
            ("40_ecke_links_blick1_tag", Tag, 0f, 1.3f, 22f, Boden(31.85f, 16.64f)), ("41_ecke_rechts_blick1_tag", Tag, 0f, 1.3f, 22f, Boden(32.52f, 16.64f)),
            ("42_ecke_links_blick3_tag", Tag, 180f, 1.3f, 22f, Boden(32.52f, 17.36f)), ("43_ecke_rechts_blick3_tag", Tag, 180f, 1.3f, 22f, Boden(31.85f, 17.36f)),
        ];
    }

    private bool? _fotoModus;

    private void FotoSchritt()
    {
        // GP-27: Argumente nicht jedes Bild neu holen (legte je Bild Speicher an)
        _fotoModus ??= AlleArgs().Contains("--foto");
        if (_fotoModus == false)
        {
            return;
        }
        var args = OS.GetCmdlineUserArgs().Concat(OS.GetCmdlineArgs()).ToArray();
        var i = Array.IndexOf(args, "--foto");
        if (i < 0 || i + 1 >= args.Length || _d is null)
        {
            return;
        }
        var liste = FotoListe();
        if (_fotoNr < 0)
        {
            _fotoNr = 0;
            _fotoWarten = 0;
            var j = Array.IndexOf(args, "--nur");
            if (j >= 0 && j + 1 < args.Length)
            {
                _fotoNr = int.Parse(args[j + 1], CultureInfo.InvariantCulture) - 1;
            }
        }
        if (_fotoNr >= liste.Length)
        {
            return;
        }
        var a = liste[_fotoNr];
        if (_fotoWarten == 0)
        {
            _drehung = a.Drehung;
            _minute = a.Minute;
            _abstand = a.Abstand;
            _neigung = a.Neigung;
            _kamZiel = a.Ziel;
            // Fassade: Figur vor die Fassade stellen (sonst steht das Haus zwischen Kamera und Figur und das Spiel macht es
            // durchsichtig); sonst Figur am Start
            _ort = (a.Name.Contains("fassade", StringComparison.Ordinal) || a.Name.Contains("kaufhaus", StringComparison.Ordinal)) && a.Ziel is { } fz ? fz : new Vector3(_d.StartX, _d.BodenAn(_d.StartX, _d.StartZ), _d.StartZ);
            if (FotoTafelWeg() is not null)
            {
                // GP-38 Bau-Bilder der Mess-Tafel: Ort und Blick wie bei der Messung (Kaufhaus-Ecke, Haupt.Austausch.cs)
                var (mx, mz) = _d.NaechsteFrei(KaufhausX, KaufhausZ);
                _ort = new Vector3(mx, _d.BodenAn(mx, mz), mz);
                _kamZiel = null;
                _abstand = Abstand;
                _neigung = NeigungStart;
                _drehung = 0;
            }
            LichtSetzen();
            if (a.Ziel is { } z)
            {
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"Fotoziel {a.Name} {z.X:R} {z.Z:R} Abstand {a.Abstand} Neigung {a.Neigung} Drehung {a.Drehung}"));
            }
        }
        // nach dem Setzen einige Bilder warten (Shader, Texturen, Schatten da), dann aufnehmen
        if (++_fotoWarten < 40)
        {
            return;
        }
        var bild = GetViewport().GetTexture().GetImage();
        var name = $"{args[i + 1]}/{a.Name}.png";
        bild.SavePng(name);
        GD.Print("Foto " + name);
        _fotoNr++;
        _fotoWarten = 0;
        if (_fotoNr >= liste.Length || args.Contains("--nur"))
        {
            GodotEnde.Beenden(GetTree());
        }
    }

    private string BerichtText()
    {
        var s = new StringBuilder();
        s.Append("Godot-Probe Stadt 1 (Weisungen GP-01..11) - ").Append(_kostenlauf ? "Kostenmessung" : "Messlauf").Append(Arg("--kurz") ? " (kurz, Emulator-Probe)" : "").Append('\n');
        s.Append("Zeit: ").Append(_laufStart.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append('\n');
        s.Append("Godot: ").Append(Engine.GetVersionInfo()["string"]).Append(", .NET ").Append(System.Environment.Version).Append('\n');
        s.Append("Geraet: ").Append(OS.GetModelName()).Append(", ").Append(OS.GetName()).Append(' ').Append(OS.GetVersion()).Append('\n');
        s.Append("Grafikchip: ").Append(RenderingServer.GetVideoAdapterName()).Append(" (").Append(RenderingServer.GetVideoAdapterVendor()).Append("), API ").Append(RenderingServer.GetVideoAdapterApiVersion()).Append('\n');
        s.Append("Renderer: ").Append(Renderer()).Append('\n');
        var g = GetViewport().GetVisibleRect().Size;
        s.Append(string.Create(CultureInfo.InvariantCulture, $"Bildflaeche: {g.X:0}x{g.Y:0}, 3D gezeichnet in {g.X * _g.Aufloesung / 100f:0}x{g.Y * _g.Aufloesung / 100f:0} ({_g.Aufloesung} %), Bildschirm {DisplayServer.ScreenGetSize()}, Bildwiederholrate {DisplayServer.ScreenGetRefreshRate():0.#} Hz, VSync {DisplayServer.WindowGetVsyncMode()}\n"));
        s.Append("Einstellungen: ").Append(_g.Zeile()).Append('\n');
        s.Append("Anzeigen waehrend der Messung: ").Append(AnzeigeText()).Append('\n');
        if (RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility" && _g.Variante == 3 && _g.Schatten > 0)
        {
            // gemessen (GP-10): Compatibility zaehlt die Schattenkarte in den 3D-Aufrufen mit und zeichnet die Sonne mit Schatten
            // als eigenen Durchgang je Netz; Mobile zaehlt die Schattenkarte getrennt
            s.Append("Hinweis: unter Compatibility enthalten die 3D-Aufrufe mit Schatten auch Schattenkarte und Licht-Durchgang der Sonne (Mobile zaehlt die Schattenkarte getrennt)\n");
        }
        s.Append(Grafik.KoennenText()).Append('\n');
        s.Append(string.Create(CultureInfo.InvariantCulture, $"Start bis erstes Stadtbild: {_ersteBildMs:0} ms (ab Start der Engine)\n"));
        s.Append(_ladeZeilen).Append('\n').Append(VorwaermZeile()).Append('\n').Append(SparZeile()).Append('\n').Append(FestZeile()).Append('\n').Append(TexturZeile()).Append('\n');
        if (!_kostenlauf && _ergebnisse.Count > 0)
        {
            s.Append("Messort: ").Append(_messOrt).Append('\n');
            s.Append("Messlauf: feste Kamerarunde 60 s um den Messort (Abstand 8, Sichtfeld 40 Grad), 1 s Einschwingen, 8 Abschnitte je 7,5 s, Kamera dreht 90 Grad je Abschnitt\n");
            foreach (var e in _ergebnisse)
            {
                s.Append(Messung.Zeile(e)).Append('\n');
            }
            s.Append(AusreisserText());
            if (_tor1Lauf)
            {
                s.Append(Tor1Zeile(_ergebnisse));
            }
            var alle = _ergebnisse;
            s.Append(string.Create(CultureInfo.InvariantCulture,
                $"Zusammen: schlechteste Bilder/s {alle.Min(e => e.BilderJeS):0.0}, Bilder/s aus Mitte (schlechtester Abschnitt) {alle.Min(e => e.Mitte > 0 ? 1000 / e.Mitte : 0):0.0}, aus 95 % {alle.Min(e => e.P95 > 0 ? 1000 / e.P95 : 0):0.0}, hoechste GPU-Mitte {alle.Max(e => e.GpuMitte):0.00} ms, hoechste GPU 95 % {alle.Max(e => e.GpuP95):0.00} ms, Halbtakt-Bilder {alle.Sum(e => e.Halbtakt)}; 3D hoechstens {alle.Max(e => e.Dreiecke)} Dreiecke / {(alle.Max(e => e.Aufrufe) > 0 ? alle.Max(e => e.Aufrufe).ToString(CultureInfo.InvariantCulture) + " Aufrufe" : "Aufrufe nicht messbar (Renderer meldet 0), gesamt " + alle.Max(e => e.AufrufeGesamt).ToString(CultureInfo.InvariantCulture))} = wie Stufe {WieStufe(alle.Max(e => e.Dreiecke), alle.Max(e => e.Aufrufe))} der Lernplattform\n"));
        }
        s.Append(MessLeuteText());
        if (_kostenlauf && _kosten.Count > 0)
        {
            s.Append("Kosten je Merkmal (V3, fester Blick Tag, Neigung 35, je 1 s Einschwingen + 4 s Messen; Differenz zur Grundlage):\n");
            foreach (var e in _kosten)
            {
                s.Append(KostenZeile(e, _kosten[0])).Append('\n');
            }
            if (_probeFehlt.Count > 0)
            {
                s.Append("Shader-Proben NICHT angewandt (Fall misst wie das Spiel): ").Append(string.Join(", ", _probeFehlt)).Append('\n');
            }
        }
        return s.ToString();
    }

}
