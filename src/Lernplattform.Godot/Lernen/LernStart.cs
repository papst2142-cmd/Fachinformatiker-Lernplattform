using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Weisung EE-W1 (gemeinsame Oberflaechen-Probe, Teil Lernen; Plan GU-79 Abschnitt 5, Nico 2a/4a): Startbildschirm
/// "Lernen | Spielen" in Godot, rein 2D, ohne Stadt. "Lernen" oeffnet sofort das Fragen-Lernen (<see cref="FragenLernen"/>) mit
/// dem echten Core; "Spielen" laedt die Stadt wie heute (<c>res://Haupt.tscn</c>). Nur Probe: gestartet mit der Szene
/// <c>res://Lernen/LernStart.tscn</c> auf der Befehlszeile; das Spiel und die App bleiben unveraendert.
/// <para>Schalter nach <c>--</c>: <c>--skala 1|1.5|2</c>, <c>--dunkel</c>, <c>--schrift normal|gross|sehr_gross|extra_gross|riesig</c>, <c>--lernen</c> (selbst "Lernen" tippen), <c>--ap1</c> (Weg der App am Tablet: Trainer eingebettet in AP1, EE-W6 F6), <c>--messen</c> (selbst "Lernen" tippen, drei Fragen
/// beantworten, Zeiten messen, beenden), <c>--aus &lt;datei&gt;</c> (JSON-Zeile anhaengen), <c>--bild &lt;praefix&gt;</c> (Bilder
/// Startbildschirm, Frage, Antwort speichern), <c>--uhr &lt;s&gt;</c> (vor den Bildern s Sekunden warten, EE-W3 F2), <c>--lernstand &lt;db&gt;</c> (Lernstand, Vorgabe die Datei im Datenordner; immer
/// nur eine Kopie wird gelesen, nie geschrieben).</para>
/// </summary>
public partial class LernStart : Control
{
    private static readonly double ProzessStart = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;
    private readonly Stopwatch _uhr = Stopwatch.StartNew();
    private string[] _args = [];
    private Palette _palette = null!;
    private Theme _thema = null!;

    private string? Wert(string schalter)
    {
        var i = Array.IndexOf(_args, schalter);
        return i >= 0 && i + 1 < _args.Length ? _args[i + 1] : null;
    }

    /// <summary>Millisekunden seit dem Start des Prozesses.</summary>
    private double SeitStart => ProzessStart + _uhr.Elapsed.TotalMilliseconds;

    // EE-W29 Punkt 2: erster Start dieses Prozesses (danach ist jeder Startbildschirm der Rueckweg aus der Stadt)
    private static bool _prozessGestartet;
    private static bool _weiterZurStadt;

    private Color? _alteLoeschfarbe;

    public override void _ExitTree()
    {
        // die Stadt und die Arkade behalten ihre eigene Loeschfarbe
        if (_alteLoeschfarbe is { } farbe)
        {
            RenderingServer.SetDefaultClearColor(farbe);
        }
    }

    public override async void _Ready()
    {
        // EE-W29 Punkt 2: Hauptszene ist der Startbildschirm; ohne Lern-Wunsch sofort weiter zur Stadt, bevor hier etwas gebaut wird
        var ersterStart = !_prozessGestartet;
        _prozessGestartet = true;
        if (ersterStart)
        {
            // A 1.69.1 (EE-W62i Auflage 4, F10): ohne Tonkarte (CI-Rechner) meldet Godots ALSA-Treiber beim Start "ERR_CANT_OPEN"
            // (snd_pcm_open scheitert, vor jedem Code der App) und nimmt dann selbst den stillen Treiber "Dummy". Diese Zeile sagt,
            // welcher Treiber spielt; die Proben starten ohne Ton mit --audio-driver Dummy, dann steht kein Fehler im Protokoll.
            GD.Print("LERNPROBE ton treiber=" + AudioServer.GetDriverName() + " geraet=" + AudioServer.OutputDevice);
        }
        if (!StartSzene.LernStartBleibt(ersterStart, OS.GetCmdlineArgs(), ProbeArgumente.Lesen(), GodotSpiel.Haupt.LernProbeGewuenscht()))
        {
            _weiterZurStadt = true;
            GD.Print("STARTSZENE weiter zur Stadt");
            GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, StartSzene.Stadt);
            return;
        }
        if (ersterStart)
        {
            // die Stadt soll beim spaeteren "Spielen" nicht noch einmal hierher wechseln (Haupt._Ready)
            GodotSpiel.Haupt._lernstartGezeigt = true;
            GD.Print("STARTSZENE startbildschirm");
        }
        BildProbe.Bereit();   // EE-W28 Punkt 3: nur mit LERNPLATTFORM_BILD_PROBE
        _args = ProbeArgumente.Lesen();
        // A 1.67.4 (Weisung EE-W7): aus der App (Optionen > "Probe: Lernen in Godot (Messung)") ohne Schalter: Skala des Geraets,
        // Farbwelt der App, Freitextfeld, am Handy/Tablet der Weg der App (AP1); Nico tippt selbst, die Zeiten gehen in den Bericht
        _appOrdner = GodotSpiel.Haupt.LernProbeOrdner();
        // EE-W22 Antwort 3: in der Mess-Probe aus der App keine Arkade-Karte (eine Stelle: ArkadeListe.KarteZeigen)
        _arkadeKarte = ArkadeListe.KarteZeigen(_appOrdner is not null, _args.Contains(ArkadeListe.ProbeSchalter));
        GD.Print("LERNPROBE arkade karte=" + (_arkadeKarte ? "ja" : "nein") + " mess_probe=" + (_appOrdner is not null ? "ja" : "nein"));
        // A 1.67.7 (GU-45bh): das Fenster-X beendet nie Godot selbst, sondern ueber GodotEnde (_Notification), auch ohne App
        GetTree().AutoAcceptQuit = false;
        // A 1.68.4 (Lauf 52891410467): auch im Programm beendet Godot sich nie selbst ueber die Zurueck-Geste (vorher Godot-Vorgabe:
        // die Geste in einem Arkade-Spiel beendete die ganze App, logcat "Sending signal ... SIG: 9"); _Notification entscheidet
        GetTree().QuitOnGoBack = false;
        if (_appOrdner is not null)
        {
            // Datenordner wie das Spiel (Haupt.Datenordner): der Ordner ueber dem Austausch; LernDaten liest daraus nur eine Kopie
            // des Lernstands und die Pakete (Ablage.Datenordner folgt LERNPLATTFORM_DATEN, nur in diesem Godot-Prozess gesetzt)
            if (Path.GetDirectoryName(Path.GetFullPath(_appOrdner).TrimEnd(Path.DirectorySeparatorChar)) is { } datenordner
                && string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("LERNPLATTFORM_DATEN")))
            {
                System.Environment.SetEnvironmentVariable("LERNPLATTFORM_DATEN", datenordner);
            }
        }
        // A 1.67.6 (EE-W8 A3): am Handy Systemleisten wie in der App (Schalter der App, Spiel.java): sonst nimmt Android den ersten
        // Wisch der Zurueck-Geste nur zum Zeigen der ausgeblendeten Leisten, und die Geste beendet die Probe scheinbar nicht
        if (_appOrdner is not null && OS.GetName() == "Android" && OS.GetCmdlineArgs().Contains("--leisten-wie-app"))
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            GD.Print("LERNPROBE leisten wie_app: Systemleisten an");
        }
        // A 1.67.6 (EE-W8 A5): Zeichenzeit je Bild (Hauptprozessor und Grafikchip) fuer die Bildlauf-Messung
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        LogoRing.AltFuerGegenprobe = _args.Contains("--logo-alt");
        AppStil.KopfAltFuerGegenprobe = _args.Contains("--kopf-alt");
        // A 1.68.3 (EE-W50a Fund 3): --x-oben zeigt das X wie am Handy auch am PC (lokale Probe der Kopfzeile), --kopf-fueller-aus ist
        // die Gegenprobe zum Stand A 1.68.2 (ohne Fueller rutschen die Symbole nach links, Tor symbole_rechts muss rot werden)
        if (_args.Contains("--x-oben"))
        {
            LernRahmen.BeendenAmGeraet = true;
        }
        LernRahmen.KopfFuellerAusFuerGegenprobe = _args.Contains("--kopf-fueller-aus");
        Seiten.KartenKopf.UnterAltFuerGegenprobe = _args.Contains("--unter-alt");   // EE-W50a Fund 4a, Gegenprobe
        AppStil.LeisteAltFuerGegenprobe = _args.Contains("--leiste-alt");   // EE-W50a Fund 4b, Gegenprobe
        LernRahmen.LeisteRollenAusFuerGegenprobe = _args.Contains("--leiste-oben");   // EE-W50a Fund 5, Gegenprobe
        LernRahmen.LeisteUeberTastaturFuerGegenprobe = _args.Contains("--leiste-ueber-tastatur");   // EE-W51 Fund 2, Gegenprobe
        // A 1.68.3 (EE-W52): EINE Stelle fuer das Wischen auf allen Lernseiten (auch spaeter gebaute); --wischen-alt = Stand A 1.68.2
        FingerWischen.AusFuerGegenprobe = _args.Contains("--wischen-alt");
        FingerWischen.Anmelden(this);
        var messen = _args.Contains("--messen");
        if (messen)
        {
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        }
        // A 1.68.2 (EE-W46 b): auch das Programm rechnet auf Android mit der Dichte des Geraets (vorher immer 1, LernSkala)
        var skala = LernSkala.Waehlen(_appOrdner is not null, OS.GetName(), DisplayServer.ScreenGetDpi(), Wert("--skala"));
        _skala = (float)skala;
        GetWindow().ContentScaleFactor = (float)skala;
        GD.Print("LERNPROBE skala " + skala.ToString("0.###", CultureInfo.InvariantCulture) + " dpi " + DisplayServer.ScreenGetDpi());
        LernSymbol.Skala = (float)skala;   // vor dem Thema: Schrift-Varianten und Symbole haengen an der Skala
        // EE-W11 U1: Uebergabe der App, sonst Probe-Schalter, sonst einstellungen.json im Datenordner (nur lesen), sonst Hell
        var wahl = LernEinstellungen.Farbwahl(_args, GodotSpiel.Haupt.LernProbeFarbwelt(), Core.Daten.Ablage.Datenordner());
        _palette = Farbwelt.Berechne(wahl.Darstellung, wahl.Grundfarbe, wahl.Hintergrund);
        // A 1.68.3 (EE-W50a Fund 6): hinter der Lernplattform die Hintergrundfarbe der App (Fenster-Hintergrund bg wie in der App).
        // Godot rundet Lagen bei der Geraeteskala nicht auf ganze Bildpunkte (S24: Kopfleiste 56 x 2,8125 = 157,5): an der halben Kante
        // schien Godots graue Standard-Loeschfarbe (0,3) als heller Strich unter der Kopfleiste durch; die App rundet auf ganze Punkte
        _alteLoeschfarbe = RenderingServer.GetDefaultClearColor();
        RenderingServer.SetDefaultClearColor(AppStil.F(_palette, "bg"));
        // EE-W11 U1: Schriftstufe wie die Option "Schriftgroesse" der App (Schalter --schrift, sonst einstellungen.json, nur lesen),
        // vor dem Bau der Oberflaeche: alle Bausteine rechnen ihre Groessen ueber AppStil.G/M um
        var schrift = LernEinstellungen.Schriftwahl(_args, Core.Daten.Ablage.Datenordner());
        AppStil.Faktor = schrift.Faktor;
        _messung["schrift"] = schrift.Stufe;
        GD.Print($"LERNPROBE schrift {schrift.Stufe} faktor {schrift.Faktor.ToString(CultureInfo.InvariantCulture)} quelle {schrift.Quelle}");
        _thema = LernThema.Bauen(_palette);
        Theme = _thema;
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Lerninhalte und Lernstand laden schon im Hintergrund, waehrend der Startbildschirm steht
        // EE-W2: --fragen <datei> = feste Fragen (eine je Zeile) und fester Zufall der Antworten, gleiche Frage wie das App-Bild
        var feste = Wert("--fragen") is { } fragenDatei ? File.ReadAllLines(fragenDatei).Where(z => z.Length > 0).ToList() : null;
        // EE-W5 Punkt 1 (Emulator-Bildpaare): --frage-b64 = Fragetext, wie ihn die Texterkennung im Bild der App las (Base64, UTF-8);
        // die Probe nimmt die aehnlichste Frage des Katalogs; --optionen-b64 = Antworten in der Reihenfolge der App (Zeilen)
        var frageHinweis = B64(Wert("--frage-b64"));
        // U1 Schritt 3 (EE-W31): ohne Uebergabe der alten App und ohne --lernstand ist dies das Programm: Lernstand und Einstellungen
        // schreibend ueber den Zustand (LernProgramm); die Mess-Probe der alten App und --lernstand lesen weiter eine Kopie
        var festerZufall = feste is not null || frageHinweis is not null;
        var programm = _appOrdner is null && Wert("--lernstand") is null;
        if (programm)
        {
            // Mac-Fix A 1.68.1 (Vorprobe 52430409642, osx-arm64): startet das Programm, waehrend Velopack sein Buendel ersetzt, wirft
            // VelopackApp.Run ("Could not determine process path"). In der alten App beendete eine Ausnahme beim Start den Prozess;
            // hier fing Godot sie im async _Ready nur ab und das Programm lief ohne Inhalt weiter (Probe: 30 Minuten, Hauptfaden in
            // CAMetalLayer nextDrawable). Jetzt wie dort: Fehler ins Fehlerprotokoll, dann Ende mit Rueckgabe 1 (nie haengen).
            try
            {
                LernProgramm.Starten();
            }
            catch (Exception fehler)
            {
                GD.PrintErr("LERNPROGRAMM start_fehler " + fehler.GetType().Name + ": " + fehler.Message);
                Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
                GodotEnde.Beenden(GetTree(), 1);
                return;
            }
            if (LernProgramm.ProbeFertig)
            {
                GodotEnde.Beenden(GetTree(), LernProgramm.AutoRueckgabe);
                return;
            }
            // U4 (EE-W33): gemerktes Vollbild wie App.axaml.cs (vor dem ersten Bild); F11 kennt die App nicht, darum auch hier nicht
            LernVollbild.Starten();
            // A 1.68.2 (EE-W49/49a): am Handy Hochformat, Systemleisten und sichere Flaeche wie die alte App (LernGeraet)
            LernGeraet.Setzen(GodotTeil.Bereich.Lernen, this);
            // Fund GU 76 (28.12.): Fenstertitel wie die App (MainWindow.axaml), nicht der Projektname des Godot-Teils. Der Projektname
            // bleibt unveraendert, weil Godot aus ihm den Ordner user:// bildet (Daten des Spiels nie verschieben).
            if (!OperatingSystem.IsAndroid())
            {
                DisplayServer.WindowSetTitle("Fachinformatiker Lernplattform");
            }
            // U6 (GU 69): Layoutpruefung und Messpunkte ueber alle Seiten der Seitenwahl (LernStart.Layout.cs)
            if (LayoutProbe && _args.Contains("--seiten"))
            {
                await SeitenLayoutLauf();
                return;
            }
            // A 1.68.3 (EE-W50 Punkt 1): --ueberspringen wie die Probe der alten App (MainActivity.AltSeiteProbe schliesst die Frage
            // "Deine Ausbildung" wie die Zurueck-Geste = Ueberspringen): Merker "noch keine Fachrichtung gewaehlt" setzen, dann die Seite
            if (_args.Contains("--ueberspringen") && Wert("--seite") is not null)
            {
                var (_, _, merker) = Core.Hilfe.AusbildungFrage.FrageAntwort(Programm.Zustand.Schreiber, -1, null, DateOnly.FromDateTime(DateTime.Now));
                Programm.Zustand.Aendere(merker);
                Programm.Zustand.OffenNeu();
            }
            // A 1.69.1 (EE-W62i Auflage 1): Funktionsprobe, jeder Knopf der Seite einmal echt geklickt (FunktionsProbe.cs)
            if (_args.Contains("--funktionsprobe") && Wert("--seite") is { } probeSeite)
            {
                await FunktionsProbe.LaufAsync(this, probeSeite, _palette, r => _lernSeite = r, _args.Contains("--funktionsprobe-controller"));
                GodotEnde.Beenden(GetTree());
                return;
            }
            // U2 (EE-W31): Seiten-Probe fuer die Bildpaare (SeitenProbe.cs)
            if (Wert("--seite") is { } seitenId && SeitenProbe.Bauen(seitenId, _palette, () => GodotEnde.Beenden(GetTree())) is { } rahmen)
            {
                // EE-W51 Fund 2 (Lauf 52677209037): die Seiten-Probe nimmt denselben Weg wie die App (_lernSeite), sonst erreicht die
                // Bildschirmtastatur (_Process -> LernRahmen.TastaturSetzen) den Rahmen der Probe nicht (bis A 1.68.2 wurde LernStart
                // selbst verschoben, das traf auch die Probe)
                _lernSeite = rahmen;
                AddChild(rahmen);
                if (Wert("--bild") is { } bild)
                {
                    await SeitenProbe.BildAsync(this, rahmen, bild);
                    SeitenProbe.KrumenZeile(rahmen, seitenId);
                    GodotEnde.Beenden(GetTree());
                }
                else
                {
                    // A 1.68.2 (EE-W49 Punkt 3): ohne --bild bleibt die Seite stehen; die Emulator-Probe macht nach dieser Zeile das
                    // Bildschirmfoto des Geraets (mit Leisten und Aussparung) und liest die Zeile AUSSPARUNG dieser Seite
                    await SeitenProbe.BereitAsync(this, rahmen, seitenId);
                    if (_args.Contains("--lupe") && rahmen is LernRahmen r)
                    {
                        await TippProbe.LupeAsync(this, r);
                    }
                    if (_args.Contains("--wischen") && rahmen is LernRahmen w)
                    {
                        await WischProbe.Async(this, w, seitenId, _args.Contains("--tastatur-lassen"));   // A 1.68.3 (EE-W52): Wischen wie ein Mensch
                    }
                }
                return;
            }
        }
        var laden = Task.Run(() => programm ? LernDaten.AusProgramm(festerZufall) : LernDaten.Laden(Wert("--lernstand"), festerZufall));
        var start = StartBildschirm(out var lernen, out var spielen);
        _start = start;
        AddChild(start);
        await Bild();
        var startbild = SeitStart;
        _messung["startbild_ms"] = Ms(startbild);
        if (programm && OS.GetName() == "Android")
        {
            // A 1.68.2 (EE-W49a Punkt 4): Waechter auf dem Startbildschirm, wenn Drehen und Leisten gesetzt sind (Emulator-Probe)
            GetTree().CreateTimer(2.0, processAlways: true).Timeout += () =>
            {
                LernGeraet.Pruefen(this, "start");
                GD.Print("STARTSEITE bereit");
            };
        }
        // EE-W27 (Plan EE-18 Abschnitt 2): erstes fertiges Bild fuer die Erststart-Probe, nur mit LERNPLATTFORM_BILD_PROBE
        BildProbe.Schreiben(startbild);
        KartenPruefen("start", _startKarten);
        KopfPruefen("start", start);
        // Eine Engine U6 (Teil GU): Layoutpruefung und Messpunkte auf dem Godot-Baum (LernStart.Layout.cs)
        LayoutGegenprobeEinbauen(start);
        await LayoutPruefen("start", start);
        if (Wert("--bild") is { } praefix)
        {
            Speichern(praefix + "_1_start.png");
        }
        // EE-W11: --arkade zeigt gleich die Arkade-Seite (Bild "_1b_arkade.png" mit --bild)
        // EE-W14: aus der App ueber Optionen > "Arkade" (Uebergabe arkade) gleich die Arkade-Liste; "Zurueck" dort fuehrt in die App
        _arkadeAusApp = _appOrdner is not null && _arkadeKarte && GodotSpiel.Haupt.ArkadeAusApp();
        if ((_args.Contains("--arkade") && _arkadeKarte) || _arkadeAusApp)
        {
            ArkadeZeigen();
            await Bild();
            await Bild();
            // A 1.69.0 (Weisung EE-W60 H): Waechter Kamera-Aussparung auch fuer die Arkade-Liste (Zeile "AUSSPARUNG anlass=arkade",
            // nur Android; ausgewertet von handy_emulator.sh mit eingeschalteter Aussparung)
            LernGeraet.Pruefen(this, "arkade");
            if (Wert("--bild") is { } praefixArkade)
            {
                Speichern(praefixArkade + "_1b_arkade.png");
            }
            // EE-W14 Probe: --arkade-start <kennung> startet das Spiel wie der Knopf "Spielen"; nach --arkade-sekunden <s> (Vorgabe 8)
            // ein Bild (mit --bild) und der Rueckweg zur Arkade-Liste wie nach dem Spielende, dann ein Bild der Liste
            if (Wert("--arkade-start") is { } kennung && ArkadeListe.Spiele.FirstOrDefault(s => s.Kennung == kennung) is { } spiel)
            {
                await ArkadeProbe(spiel, Wert("--bild"), double.Parse(Wert("--arkade-sekunden") ?? "8", CultureInfo.InvariantCulture));
            }
        }
        if (HauptwegGewuenscht(programm))
        {
            // U6 (EE-W34, Job M3): Update mit dem ersten Bild wie die App, nicht erst nach "Lernen" (LernStart.Hauptweg.cs)
            UpdateStarten();
        }
        var getippt = new TaskCompletionSource();
        // A 1.67.6 (EE-W8 A3): nach "Zurueck" vom Fragen-Lernen zum Startbildschirm oeffnet "Lernen" die Seite wieder (sie bleibt gebaut)
        _lernenKnopf = lernen;
        lernen.Pressed += () =>
        {
            if (_lernSeite is not null)
            {
                SeiteZeigen(lernen: true);
            }
            getippt.TrySetResult();
        };
        if (_appOrdner is not null)
        {
            // A 1.67.6 (EE-W8 A4): Messzeile schon jetzt, danach alle 5 s ueberschreibend (auch ein hartes Ende hinterlaesst sie)
            LaufendSchreiben();
            await Bild();
            GD.Print("LERNPROBE bereit seite=start lernen " + TippProbe.Text(TippProbe.Bildpunkte(lernen)) + " zurueck_zur_app " + TippProbe.Text(TippProbe.Bildpunkte(_zurueckKnopf!)));
        }
        // A 1.68.4 (EE-W56e 4): ist beim letzten Mal ein Arkade-Spiel abgestuerzt, fragt die App jetzt nach dem Arkade-Bericht
        _ = ArkadeDienst.AbsturzFragen(this, _palette);
        if (_appOrdner is null)
        {
            // EE-W62h 11 (Nico 01.01.): der Knopf im Lernbereich, der bisher die Stadt oeffnete (Seite "game"), fuehrt zum Home-Bildschirm
            // (Spielen | Arkade | Lernen); von dort Spiel oder Arkade. Bis A 1.69.0: SpielTeil.Oeffnen = StadtOeffnen.
            SpielTeil.Oeffnen = () => HomeZeigen("lernbereich");
        }
        spielen.Pressed += () =>
        {
            if (_appOrdner is null)
            {
                // Eine Engine U5 A1 (GU-109): in der einen App laeuft die Stadt im selben Prozess, "Zurueck" kommt hierher zurueck
                StadtOeffnen();
                return;
            }
            // A 1.67.4: aus der App spielt "Spielen" wie immer weiter (die Stadt schreibt dann selbst Rueckgabe und Ende; das
            // Fenster-X bleibt seit A 1.67.7 ohne AutoAcceptQuit, Haupt beendet ueber GodotEnde)
            _appOrdner = null;
            GetTree().ChangeSceneToFile("res://Haupt.tscn");
        };
        _spielenKnopf = spielen;   // EE-W62h 11: auch die Home-Probe tippt ihn (StadtProbeWeiter prueft selbst, ob eine Stadt-Probe laeuft)
        if (StadtProbeRunden() > 0)
        {
            // Eine Engine U5 A1: Probe "zwei Wechsel, ein Prozess" (mit --ende-nach endet jede Runde der Stadt von selbst)
            _spielenKnopf = spielen;
            if (!StadtProbeNachTausch())
            {
                // wie ein Tippen; der Start wartet danach weiter auf "Lernen" wie ohne Probe (A3 braucht diesen Weg)
                spielen.CallDeferred(BaseButton.MethodName.EmitSignal, BaseButton.SignalName.Pressed);
            }
        }
        else if (messen || _args.Contains("--lernen") || LayoutProbe || HauptwegProbe || HomeProbe)
        {
            lernen.EmitSignal(BaseButton.SignalName.Pressed);
        }
        else if (ControllerProbe)
        {
            // A 1.69.1 (EE-W62k): nur Controller bedient Startbildschirm, Arkade-Liste und Lernbereich (LernStart.ControllerProbe.cs)
            Callable.From(() => { _ = ControllerProbeAsync(); }).CallDeferred();
        }
        else if (_args.Contains("--lern-eingabeprobe"))
        {
            // Eine Engine U5 A4: nur Controller-Knoepfe bedienen Start und Lernseite (LernStart.Eingabe.cs)
            Callable.From(LernEingabeProbe).CallDeferred();
        }
        await getippt.Task;
        // U1-4 (EE-W34): das Programm ohne Probe-Schalter oeffnet den Lernteil wie das Fenster der App (LernStart.Hauptweg.cs)
        if (HauptwegGewuenscht(programm))
        {
            await HauptwegZeigen();
            return;
        }
        var tipp = SeitStart;
        var daten = await laden;
        _messung["daten_ms"] = Ms(daten.LadenMs);
        _messung["fragen"] = daten.Fragen;
        _messung["lernstand"] = daten.Lernstand;
        if (frageHinweis is not null)
        {
            var gewaehlt = TippProbe.Aehnlichste(frageHinweis, daten.Fragetexte);
            GD.Print("LERNPROBE frage gewaehlt: " + gewaehlt);
            feste = [gewaehlt];
        }
        var seite = new FragenLernen(daten, _palette, _appOrdner is not null || _args.Contains("--tastatur") || _args.Contains("--tippen"));
        _rollen = seite;
        if (B64(Wert("--optionen-b64")) is { } optionen)
        {
            seite.OptionenVorgabe = optionen.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        }
        if (_appOrdner is null && _lernZurueck is null && !_args.Contains("--lern-eingabeprobe") && !LayoutProbe)
        {
            start.QueueFree();
            _start = null;
        }
        else
        {
            start.Visible = false;
        }
        if (_args.Contains("--ap1") || (_appOrdner is not null && OS.GetName() == "Android"))
        {
            // EE-W6 F6: Weg der App am Tablet (Seitenleiste "Prüfung" = AP1, "Prüfungsfragen" Üben): Pruefungstrainer eingebettet
            // unter dem Kopf der Seite AP1, die Uebung startet sofort mit hoechstens 50 Fragen (Uebung.RundeMax) wie in der App;
            // mit der Probe-Frage zuerst, danach die uebrigen in der Reihenfolge des Katalogs
            var fr = Lernplattform.Core.Pruefung.Fachrichtung.Nach("si");
            var teil = Lernplattform.Core.Texte.Pruefungsteile.Teil1;
            var huelle = new VBoxContainer();
            huelle.AddThemeConstantOverride("separation", 0);
            huelle.AddChild(Ap1Kopf.Bauen(_palette, fr, EineSeiteZurueck));
            seite.Eingebettet();
            seite.SizeFlagsVertical = SizeFlags.ExpandFill;
            huelle.AddChild(seite);
            _lernSeite = new LernRahmen(_palette, Lernplattform.Core.Texte.Pruefungsteile.Kopf(teil, fr, pc: true)!, huelle, teil, ZurueckZurAppKnopf(), Beenden,
                Lernplattform.Core.Texte.Pruefungsteile.Kopf(teil, fr, pc: false));
            AddChild(_lernSeite);
            if (feste is { Count: > 0 })
            {
                feste = [.. feste, .. daten.Fragetexte.Where(f => !feste.Contains(f))];
            }
        }
        else
        {
            _lernSeite = new LernRahmen(_palette, Lernplattform.Core.Texte.Navigation.KopfPc.First(k => k.Id == "quiz"), seite, null, ZurueckZurAppKnopf(), Beenden,
                Lernplattform.Core.Texte.Navigation.KopfHandy.First(k => k.Id == "quiz"));
            AddChild(_lernSeite);
        }
        seite.Starten(feste);
        await Bild();
        var ersteFrage = SeitStart;
        _messung["erste_frage_nach_tipp_ms"] = Ms(ersteFrage - tipp);
        KopfPruefen("frage", _lernSeite);
        if (LayoutProbe)
        {
            await LayoutLauf(seite, Ms(ersteFrage - tipp));
            return;
        }
        if (_appOrdner is not null)
        {
            // Nico bedient selbst; gemessen wird weiter bis zum Ende (Bilder je Sekunde, Bildschirmtastatur, Bildlauf), siehe _Process
            await Bild();
            GD.Print("LERNPROBE bereit seite=lernen zurueck_zur_app " + TippProbe.Text(TippProbe.Bildpunkte(_zurueckKnopf!))
                + " rollen " + TippProbe.Text(TippProbe.Bildpunkte(seite))
                + " rollen_max " + (int)Math.Max(0, seite.GetVScrollBar().MaxValue - seite.GetVScrollBar().Page)
                + " fenster " + DisplayServer.WindowGetSize().X + " " + DisplayServer.WindowGetSize().Y
                + " lage " + DisplayServer.WindowGetPosition().X + " " + DisplayServer.WindowGetPosition().Y
                + (_lernSeite is LernRahmen { BeendenKnopf: { } b } ? " programm_beenden " + TippProbe.Text(TippProbe.Bildpunkte(b)) : ""));
            return;
        }
        if (Wert("--bild") is { } p2)
        {
            Speichern(p2 + "_2_frage.png");
        }
        if (!messen)
        {
            await HandProben(seite);
            if (seite.ErsteOption is { } o1)
            {
                GD.Print("LERNPROBE knoepfe option1 " + TippProbe.Text(TippProbe.Bildpunkte(o1)) + " einreichen " + TippProbe.Text(TippProbe.Bildpunkte(seite.EinreichenKnopf)));
                GD.Print("LERNPROBE option1 text: " + seite.ErsteOptionText);
            }
            GD.Print("LERNPROBE hand: Startbild " + Ms(startbild) + " ms, erste Frage " + Ms(ersteFrage - tipp) + " ms nach dem Tippen");
            if (_args.Contains("--ende"))
            {
                GodotEnde.Beenden(GetTree());
            }
            return;
        }
        // drei Fragen beantworten (immer die erste Option), je Schritt bis zum Bild messen
        var schritte = new List<double>();
        for (var i = 0; i < 3; i++)
        {
            var t0 = SeitStart;
            seite.ErsteOptionWaehlenUndEinreichen();
            await Bild();
            schritte.Add(SeitStart - t0);
            if (i == 0 && Wert("--bild") is { } p3)
            {
                Speichern(p3 + "_3_antwort.png");
            }
            t0 = SeitStart;
            seite.Weiter();
            await Bild();
            schritte.Add(SeitStart - t0);
        }
        schritte.Sort();
        var zeile = new Dictionary<string, object>
        {
            ["teil"] = "lernen",
            ["weg"] = "godot",
            ["system"] = OS.GetName(),
            ["grafik"] = RenderingServer.GetVideoAdapterName(),
            ["startbild_ms"] = Ms(startbild),
            ["erste_frage_nach_tipp_ms"] = Ms(ersteFrage - tipp),
            ["start_bis_erste_frage_ms"] = Ms(ersteFrage),
            ["daten_ms"] = Ms(daten.LadenMs),
            ["fragen"] = daten.Fragen,
            ["lernstand"] = daten.Lernstand,
            ["sicht"] = daten.Sicht,
            ["pakete"] = daten.Pakete,
            ["schritt_mittel_ms"] = Ms(schritte.Average()),
            ["schritt_max_ms"] = Ms(schritte[^1]),
            ["knoten"] = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount),
            ["speicher_godot_mb"] = Math.Round(OS.GetStaticMemoryUsage() / 1048576.0, 2),
            ["speicher_verwaltet_mb"] = Math.Round(GC.GetTotalMemory(false) / 1048576.0, 2),
        };
        var text = JsonSerializer.Serialize(zeile);
        GD.Print("LERNPROBE " + text);
        if (Wert("--aus") is { } aus)
        {
            // Lauf 1 der Probe (Windows): ein falscher Pfad warf hier, das Programm endete nie und lief bis zur Zeitgrenze;
            // jetzt endet es sofort mit Rueckgabe 1 und nennt den Pfad
            try
            {
                File.AppendAllText(aus, text + "\n");
            }
            catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
            {
                GD.PrintErr("FEHLER: Ergebnis nicht geschrieben: " + Path.GetFullPath(aus) + ": " + fehler.Message);
                GodotEnde.Beenden(GetTree(), 1);
                return;
            }
        }
        GodotEnde.Beenden(GetTree());
    }

    /// <summary>
    /// Proben fuer die Bilder "von Hand" (ohne Messung): <c>--markieren</c> markiert den Fragetext und kopiert ihn in die
    /// Zwischenablage (Godot fertig: RichTextLabel.SelectAll, Zwischenablage des Systems), <c>--tastatur</c> setzt den Fokus in das
    /// Freitextfeld (am Tablet oeffnet Godot die Bildschirmtastatur selbst). Danach ein Bild <c>_4_hand.png</c>.
    /// </summary>
    private async Task HandProben(FragenLernen seite)
    {
        if (_args.Contains("--aufrufe-zerlegen"))
        {
            await AufrufeZerlegen();
        }
        if (Wert("--rollprobe") is { } zuege)
        {
            await RollProbe(seite, int.Parse(zuege, CultureInfo.InvariantCulture));
        }
        if (_args.Contains("--markieren"))
        {
            var kopiert = seite.FrageMarkierenUndKopieren();
            GD.Print("LERNPROBE markiert und kopiert: " + kopiert.Length + " Zeichen, Zwischenablage gleich: " + (DisplayServer.ClipboardGet() == kopiert));
        }
        if (_args.Contains("--einreichen"))
        {
            seite.ErsteOptionWaehlenUndEinreichen();
            await Bild();
        }
        if (_args.Contains("--tippen"))
        {
            // EE-W5 Punkt 2: kein GrabFocus; die Probe nennt das Feld in Bildpunkten, emulator.sh tippt hinein (adb shell input tap)
            seite.FreitextVorbereiten();
            await TippProbe.Ablauf(this, "LERNPROBE", () => seite.Freitext);
        }
        if (_args.Contains("--tastatur"))
        {
            seite.FreitextFokus();
            for (var i = 0; i < 90; i++)
            {
                await Bild();
            }
            GD.Print("LERNPROBE Tastatur: Hoehe " + DisplayServer.VirtualKeyboardGetHeight() + " px");
        }
        // EE-W3 F2: --uhr <s> wartet s Sekunden vor den Bildern (wie das Foto-Werkzeug der App, das zwischen den Bildern ruht);
        // die Uhr der Sitzung laeuft dabei weiter (Zeile im Protokoll vorher und nachher)
        if (Wert("--uhr") is { } warten)
        {
            GD.Print("LERNPROBE Uhr vorher: " + seite.UhrText);
            await ToSignal(GetTree().CreateTimer(double.Parse(warten, System.Globalization.CultureInfo.InvariantCulture)), SceneTreeTimer.SignalName.Timeout);
            await Bild();
            await Bild();
            GD.Print("LERNPROBE Uhr nach " + warten + " s: " + seite.UhrText);
        }
        await Bild();
        if (Wert("--bild") is { } praefix)
        {
            if (_args.Contains("--antwort"))
            {
                // EE-W2: Bildpaar nach dem Einreichen (erste Antwort, wie das App-Bild) und ganz unten
                Speichern(praefix + "_2_frage.png");
                seite.NachUnten();
                await Bild();
                await Bild();
                Speichern(praefix + "_2b_frage_unten.png");
                seite.ScrollVertical = 0;
                seite.ErsteOptionWaehlenUndEinreichen();
                await Bild();
                await Bild();
                Speichern(praefix + "_3_antwort.png");
                seite.NachUnten();
                await Bild();
                await Bild();
                Speichern(praefix + "_3b_antwort_unten.png");
            }
            else
            {
                Speichern(praefix + "_4_hand.png");
            }
        }
    }

    /// <summary>
    /// A 1.67.6 (EE-W8 A5): Bildlauf ohne Geraet, wie ein Finger ihn ausloest: je Zug 0,6 s lang je Bild die Lage um 900 Bildpunkte je
    /// Sekunde weiter (das tut der ScrollContainer bei jedem Fingerzug, ScrollContainer.gui_input -> scroll_to), danach 0,5 s Ruhe;
    /// abwechselnd nach unten und oben. Danach die Zeile "LERNPROBE rollen {...}" mit den Werten von <see cref="GodotTeil.RollMessung"/>.
    /// Mit <c>--uhr-aus</c> steht die Uhr der Sitzung still (Gegenprobe: kostet ihr Weiterzaehlen beim Bildlauf Zeit?).
    /// </summary>
    private async Task RollProbe(FragenLernen seite, int zuege)
    {
        if (_args.Contains("--uhr-aus"))
        {
            seite.UhrAnhalten = true;
        }
        for (var z = 0; z < zuege; z++)
        {
            var richtung = z % 2 == 0 ? 1 : -1;
            double lage = seite.ScrollVertical;
            for (var t = 0.0; t < 0.6;)
            {
                var d = GetProcessDeltaTime();
                t += d;
                lage += richtung * 900 * d;
                seite.ScrollVertical = (int)Math.Round(lage);
                await Bild();
            }
            await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        }
        var zeile = new JsonObject { ["knoten"] = (long)Performance.GetMonitor(Performance.Monitor.ObjectNodeCount) };
        _rollMessung.Eintragen(zeile);
        GD.Print("LERNPROBE rollen " + zeile.ToJsonString());
    }

    /// <summary>
    /// A 1.67.6 (EE-W8 A5, Ursache suchen): Zeichenaufrufe je Bild der Lernseite, und wie viele davon jeder Teil kostet: je Teil
    /// (zwei Ebenen tief) unsichtbar schalten, zwei Bilder warten, Aufrufe lesen, wieder sichtbar. Zeilen "LERNPROBE aufrufe ...".
    /// </summary>
    private async Task AufrufeZerlegen()
    {
        async Task<int> Aufrufe()
        {
            await Bild();
            await Bild();
            await Bild();
            return (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        }
        var alle = await Aufrufe();
        GD.Print("LERNPROBE aufrufe alle " + alle);
        async Task Teile(Node knoten, string pfad, int tiefe)
        {
            foreach (var k in knoten.GetChildren())
            {
                if (k is not CanvasItem c || !c.Visible)
                {
                    continue;
                }
                var name = pfad + "/" + k.GetType().Name + "#" + k.GetIndex();
                c.Visible = false;
                var ohne = await Aufrufe();
                c.Visible = true;
                if (alle - ohne >= 5)
                {
                    GD.Print("LERNPROBE aufrufe " + (alle - ohne) + " " + name);
                    if (tiefe > 0)
                    {
                        await Teile(k, name, tiefe - 1);
                    }
                }
            }
        }
        await Teile(_lernSeite!, "rahmen", 6);
    }

    private static string? B64(string? wert) => wert is null ? null : System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(wert));

    private int _tastatur;

    /// <summary>A 1.67.4 (EE-W7): Austausch-Ordner der App, wenn die Probe aus den Optionen der App kam, sonst null.</summary>
    private string? _appOrdner;
    private bool _arkadeKarte;

    /// <summary>
    /// A 1.67.4 (EE-W7): Messwerte der Probe aus der App, als eine Zeile in den Bericht (godot_start.log). A 1.67.6 (EE-W8 A4): als
    /// JsonObject (ohne Reflexion, auf Android sicher) und laufend ueberschrieben, nicht erst beim Ende.
    /// </summary>
    private readonly JsonObject _messung = [];

    /// <summary>A 1.67.6 (EE-W8): Kennung dieses Laufs; die laufende Messzeile wird ueber sie gefunden und ersetzt.</summary>
    private readonly string _lauf = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);

    private readonly object _schreibSperre = new();
    private volatile bool _schreibtGerade;
    private double _schreibTakt;
    private int _schreibZaehler;
    private double _schreibMsMax;

    /// <summary>A 1.67.6 (EE-W8 A3): Startbildschirm und Lernseite (beide bleiben gebaut, Zurueck schaltet um).</summary>
    private Control? _start, _lernSeite;

    /// <summary>A 1.67.6 (EE-W8 A1): der Knopf "Zurueck zur App" der zuletzt gebauten Seite (fuer die Emulator-Probe: Lage in Bildpunkten).</summary>
    private Button? _zurueckKnopf;

    /// <summary>A 1.67.6 (EE-W8 A5): Bildlauf des Fragen-Lernens, gemessen in <see cref="_Process"/>.</summary>
    private ScrollContainer? _rollen;
    private readonly GodotTeil.RollMessung _rollMessung = new();

    /// <summary>
    /// A 1.67.6 (EE-W8 A5): wie viele Fingerdruecke und wie viele Bildpunkte Fingerzug Godot bekommen hat (nur gezaehlt, nichts
    /// behandelt). So trennt die Messzeile "der Finger kam nicht an" von "der Finger kam an, aber der Bildlauf bewegte sich nicht".
    /// </summary>
    private int _beruehrungen;
    private double _zugPx;

    private readonly List<double> _bilderJeS = [];
    private double _sekunde;
    private int _tastaturMax;
    private bool _beendet;

    /// <summary>Skala der Lernseiten (<see cref="LernSkala.Waehlen"/>), gesetzt in <c>_Ready</c>.</summary>
    private float _skala = 1;

    /// <summary>
    /// A 1.68.2 (EE-W46 b): die Stadt und die Arkade-Spiele liegen im selben Fenster, haben aber eigene Groessen und liefen bis A 1.68.1
    /// immer mit Skala 1; nur die Lernseiten rechnen mit der Geraete-Skala. <paramref name="fremd"/> = Stadt oder Spiel beginnt.
    /// </summary>
    /// <summary>Gegenprobe zu <see cref="QuerAbwarten"/>: Spiel sofort bauen wie bis A 1.69.0 (Fenster noch hoch).</summary>
    public const string QuerGegenprobe = "--quer-nicht-abwarten";

    /// <summary>A 1.69.1 (EE-39a F9): am Handy im Hochformat vor dem Bau eines Spiels auf das Drehen warten? (Regel <see cref="EingabeWeg.QuerAbwarten"/>)</summary>
    private bool QuerNoetig()
    {
        var f = GetWindow().Size;
        return EingabeWeg.QuerAbwarten(OS.GetName() == "Android", LernGeraet.Tablet, f.X, f.Y,
            ProbeArgumente.Lesen().Contains(QuerGegenprobe) || OS.GetCmdlineArgs().Contains(QuerGegenprobe));
    }

    /// <summary>
    /// A 1.69.1 (EE-39a F9, Weisung EE-W62e/EE-W62i Auflage 3): quer ist angefordert (<see cref="SkalaFuer"/>); warten, bis Godot das
    /// quer gemeldete Fenster hat (Signal <c>SizeChanged</c> des Fensters, Breite &gt; Hoehe), hoechstens <see cref="EingabeWeg.QuerWartenMs"/>.
    /// Danach ein Bild mehr, damit Godot die neue Groesse an alle Teile gegeben hat. Zeile <c>LERNPROBE quer_gewartet ...</c>; ohne
    /// Drehen in der Zeit eine Fehlerzeile (kein stilles Weiter).
    /// </summary>
    private async Task QuerAbwarten(string was)
    {
        var t = Time.GetTicksMsec();
        var fenster = GetWindow();
        while (!EingabeWeg.IstQuer(fenster.Size.X, fenster.Size.Y) && Time.GetTicksMsec() - t < EingabeWeg.QuerWartenMs)
        {
            var zeit = GetTree().CreateTimer(0.25, processAlways: true);
            var fertig = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void Weiter() => fertig.TrySetResult();
            fenster.SizeChanged += Weiter;
            zeit.Timeout += Weiter;
            await fertig.Task;
            fenster.SizeChanged -= Weiter;
        }
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var quer = EingabeWeg.IstQuer(fenster.Size.X, fenster.Size.Y);
        GD.Print("LERNPROBE quer_gewartet was=" + was + " quer=" + (quer ? "ja" : "nein") + " fenster=" + fenster.Size.X + "x" + fenster.Size.Y
            + " ms=" + (Time.GetTicksMsec() - t));
        if (!quer)
        {
            GD.PushError("Spielstart " + was + ": Fenster nach " + EingabeWeg.QuerWartenMs + " ms nicht quer (" + fenster.Size.X + "x" + fenster.Size.Y + ")");
        }
    }

    /// <summary>A 1.69.1: Ort fuer die Messdatei (gezeigte Seite), gesetzt von den Seiten.</summary>
    internal static string? SeitenOrt { get; set; }

    private void SkalaFuer(bool fremd)
    {
        GetWindow().ContentScaleFactor = fremd ? 1f : _skala;
        if (_appOrdner is null)
        {
            // A 1.68.2 (EE-W49/49a): Stadt und Arkade quer im Vollbild, zurueck in der Lernplattform wieder wie die alte App
            LernGeraet.Setzen(fremd ? GodotTeil.Bereich.Spiel : GodotTeil.Bereich.Lernen, this);
        }
        GD.Print("LERNPROBE skala_fenster " + GetWindow().ContentScaleFactor.ToString("0.###", CultureInfo.InvariantCulture) + (fremd ? " fremd" : " lernen"));
    }

    /// <summary>
    /// A 1.67.4 (EE-W7): Fenster schliessen beendet die Probe. A 1.67.6 (EE-W8 A3): die Zurueck-Taste und -Geste blaettert wie
    /// in der App eine Seite zurueck (Fragen-Lernen -> Startbildschirm); auf dem Startbildschirm beendet sie die Probe.
    /// </summary>
    public override void _Input(InputEvent e)
    {
        FingerWischen.Eingabe(e);   // EE-W52: ein neuer Druck ist wieder ein Tippen (nur lesen, nichts behandelt)
        FokusEingabe(e);            // A 1.69.1 (EE-W62k): letzte Eingabe Zeiger oder Controller/Tastatur (nur lesen)
        LernMessung.Eingabe(e);     // A 1.69.1 (EE-39a F4): Scrollen fuer lernteil_bilder.log (nur lesen)
        if (ListeZuerst(e))         // A 1.69.1 (EE-W62k): hoch/runter bleibt in der Bildlauf-Liste, solange dort noch ein Feld kommt
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e is InputEventScreenTouch { Pressed: true } t)
        {
            _beruehrungen++;
            if (_appOrdner is not null && _beruehrungen <= 20)
            {
                // A 1.67.6 (EE-W8 A5): welches Control den Finger bekommt und ob er bis zum Bildlauf durchgereicht wird
                GD.Print("LERNPROBE beruehrung " + (int)t.Position.X + " " + (int)t.Position.Y + " kette " + Kette(t.Position));
            }
        }
        else if (e is InputEventScreenDrag d)
        {
            _zugPx += d.Relative.Length();
        }
    }

    /// <summary>
    /// Nur Probe: das oberste sichtbare Control unter dem Punkt (wie Godot es fuer den Finger waehlt: spaetere Kinder liegen oben,
    /// Filter "Ignore" zaehlt nicht) und seine Eltern bis zum ersten ScrollContainer, je "Typ:Filter".
    /// </summary>
    private string Kette(Vector2 punkt)
    {
        Control? Treffer(Control c)
        {
            if (!c.IsVisibleInTree() || (c.ClipContents && !c.GetGlobalRect().HasPoint(punkt)))
            {
                return null;
            }
            for (var i = c.GetChildCount() - 1; i >= 0; i--)
            {
                if (c.GetChild(i) is Control k && Treffer(k) is { } tief)
                {
                    return tief;
                }
            }
            return c.MouseFilter != MouseFilterEnum.Ignore && c.GetGlobalRect().HasPoint(punkt) ? c : null;
        }
        var teile = new List<string>();
        for (Node? n = Treffer(this); n is Control c && teile.Count < 12; n = n.GetParent())
        {
            teile.Add(c.GetType().Name + ":" + c.MouseFilter);
            if (c is ScrollContainer)
            {
                break;
            }
        }
        return string.Join(" > ", teile);
    }

    public override void _Notification(int what)
    {
        if (_appOrdner is null)
        {
            if (what == (int)NotificationWMCloseRequest)
            {
                // EE-W57 Punkt 2 (Beleg): das Fenster-X beendet das Programm sauber, auch waehrend ein Arkade-Spiel laeuft
                GD.Print("LERNPROBE fenster_x programm_ende arkade=" + (_arkadeKennung ?? "keins"));
                GodotEnde.Beenden(GetTree());
            }
            else if (what == (int)NotificationApplicationPaused)
            {
                // U5 (GU 69): Handy im Hintergrund wie leben.Deactivated der App (der Lern-Start bleibt auch bei offener Stadt im Baum)
                SpielTeil.Hintergrund();
            }
            else if (what == (int)NotificationWMGoBackRequest)
            {
                ProgrammZurueckGeste();
            }
            else if (what == (int)NotificationApplicationResumed && OperatingSystem.IsAndroid())
            {
                // U6 (EE-W34): wie MainActivity.OnResume der App: beim Zurueckholen hoechstens alle 30 Minuten nach Updates suchen
                Programm.UpdateDienst.Zurueck();
            }
            return;
        }
        if (what == (int)NotificationWMGoBackRequest)
        {
            // U2 (GU 70): ein offener Rundgang wird wie in der App mit der Zurueck-Geste uebersprungen
            if (RundgangEbene.Offen is { } rundgang)
            {
                rundgang.Ueberspringen();
                return;
            }
            if (ArkadeGesteImSpiel())
            {
                return;
            }
            GD.Print("LERNPROBE zurueck_taste seite=" + (LernenSichtbar ? "lernen" : "start"));
            EineSeiteZurueck();
        }
        else if (what == (int)NotificationWMCloseRequest)
        {
            Beenden();
        }
    }

    private bool LernenSichtbar => _lernSeite is { Visible: true } && _start is not { Visible: true };

    /// <summary>A 1.67.6 (EE-W8 A3): eine Seite zurueck; auf dem Startbildschirm das Ende der Probe.</summary>
    /// <summary>
    /// A 1.68.4: Zurueck-Geste im Programm (ohne App). Laeuft ein Arkade-Spiel, fuehrt sie zur Arkade-Liste zurueck
    /// (<see cref="ArkadeGesteImSpiel"/>, EE-W57 Punkt 1), die App bleibt offen. Ist der Lern-Start verborgen (Stadt offen), entscheidet die Stadt (Haupt). Sonst wie bisher die
    /// Godot-Vorgabe: Programmende, jetzt ueber die eine Stelle GodotEnde.
    /// </summary>
    private void ProgrammZurueckGeste()
    {
        if (ArkadeGesteImSpiel())
        {
            return;
        }
        if (StadtImProzess.Aktiv || !IsVisibleInTree())
        {
            return;
        }
        GD.Print("LERNPROBE zurueck_taste programm_ende seite=" + (LernenSichtbar ? "lernen" : "start"));
        GodotEnde.Beenden(GetTree());
    }

    private void EineSeiteZurueck()
    {
        if (ArkadeZurueck() || LernWegZurueck())
        {
            return;
        }
        if (_lernSeite is not null && _start is not null && LernenSichtbar)
        {
            SeiteZeigen(lernen: false);
            return;
        }
        Beenden();
    }

    /// <summary>
    /// EE-W62h 11: zum Home-Bildschirm (Startbildschirm mit Spielen, Arkade, Lernen). Aus dem Lernbereich (Knopf "Spiel") und nach
    /// "Zurueck" aus der Stadt; ein offener Rueckweg aus der Stadt in den Lernteil gilt danach nicht mehr. false = kein Home da (Probe).
    /// </summary>
    private bool HomeZeigen(string von)
    {
        if (_start is null)
        {
            GD.Print("LERNPROBE home von=" + von + " da=nein");
            return false;
        }
        _lernZurueck = null;
        if (_lernSeite is not null)
        {
            _lernSeite.Visible = false;
        }
        _start.Visible = true;
        GD.Print("LERNPROBE home von=" + von + " da=ja");
        return true;
    }

    private void SeiteZeigen(bool lernen)
    {
        _lernSeite!.Visible = lernen;
        _start!.Visible = !lernen;
        GD.Print("LERNPROBE seite=" + (lernen ? "lernen" : "start"));
    }

    /// <summary>
    /// A 1.67.6 (EE-W8 A1, vorlaeufig, nur in der Probe): Knopf "Zurueck zur App" oben auf jeder Seite der Probe. Ein Druck schreibt
    /// die Messzeile und beendet die Probe; die App ist wieder da. U6 (EE-W34 Punkt 3): nur noch, wenn die alte App den Godot-Teil
    /// gestartet hat; im Programm (eine App) gibt es keine App, zu der es zurueckginge, darum keinen Knopf (null).
    /// </summary>
    private Button? ZurueckZurAppKnopf()
    {
        if (_appOrdner is null)
        {
            return null;
        }
        var k = AppStil.Knopf(ZurueckZurAppText, true, _palette);
        k.CustomMinimumSize = new Vector2(0, AppStil.KnopfHoehe);
        k.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        k.Pressed += () =>
        {
            GD.Print("LERNPROBE knopf zurueck_zur_app");
            if (LernWegZurueck())
            {
                return;
            }
            Beenden();
        };
        _zurueckKnopf = k;
        return k;
    }

    /// <summary>A 1.67.6 (EE-W8 A1): Beschriftung des Knopfs (eindeutig, Vorschlag der Weisung), gleich dem Hinweis in den Optionen der App.</summary>
    public const string ZurueckZurAppText = GodotTeil.LernProbeTexte.ZurueckZurApp;

    /// <summary>
    /// Ende der Probe aus der App: Messzeile in den Bericht, Ende-Datei fuer die App, Programmende. A 1.67.6 (EE-W8): jeder Schritt
    /// fuer sich abgesichert; das Programmende kommt immer (vorher konnte ein Fehler beim Schreiben das Ende verhindern).
    /// </summary>
    private void Beenden()
    {
        if (_beendet || _appOrdner is not { } ordner)
        {
            return;
        }
        _beendet = true;
        try
        {
            var zeile = MessZeile(ende: true);
            lock (_schreibSperre)
            {
                GodotTeil.GodotStartLog.Ersetzen(ordner, Kennung, "Lern-Probe " + zeile);
            }
            GD.Print("LERNPROBE ende " + zeile);
        }
        catch (Exception f)
        {
            GD.PrintErr("LERNPROBE ende_fehler messzeile " + f.GetType().Name + ": " + f.Message);
        }
        try
        {
            GodotTeil.Austausch.Schreiben(Path.Combine(ordner, GodotTeil.Austausch.EndeDatei), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception f)
        {
            GD.PrintErr("LERNPROBE ende_fehler ende_datei " + f.GetType().Name + ": " + f.Message);
        }
        GodotEnde.Beenden(GetTree());
    }

    /// <summary>Teil jeder Messzeile dieses Laufs, ueber den <see cref="GodotTeil.GodotStartLog.Ersetzen"/> sie wiederfindet.</summary>
    private string Kennung => "\"lauf\":\"" + _lauf + "\"";

    /// <summary>Messzeile (JSON, eine Zeile) mit allen Werten bis jetzt; <paramref name="ende"/> = sauberes Ende der Probe.</summary>
    private string MessZeile(bool ende)
    {
        _messung["lauf"] = _lauf;
        _messung["stand"] = ende ? "ende" : "laufend";
        _messung["sekunden_seit_start"] = Math.Round(SeitStart / 1000, 1);
        _messung["system"] = OS.GetName() + " " + OS.GetVersion();
        _messung["grafik"] = RenderingServer.GetVideoAdapterName();
        _messung["skala"] = Math.Round(GetWindow().ContentScaleFactor, 2);
        _messung["akzent"] = "#" + AppStil.Akzent().ToHtml(false);
        _messung["tastatur_max_px"] = _tastaturMax;
        if (_bilderJeS.Count > 0)
        {
            _messung["bilder_je_s_mittel"] = Math.Round(_bilderJeS.Average(), 1);
            _messung["bilder_je_s_min"] = Math.Round(_bilderJeS.Min(), 1);
            _messung["sekunden"] = _bilderJeS.Count;
        }
        _rollMessung.Eintragen(_messung);
        _messung["beruehrungen"] = _beruehrungen;
        _messung["zug_px"] = (long)_zugPx;
        _messung["schreiben_n"] = _schreibZaehler;
        _messung["schreiben_ms_max"] = Math.Round(_schreibMsMax, 1);
        return _messung.ToJsonString();
    }

    /// <summary>
    /// A 1.67.6 (EE-W8 A4): Messzeile laufend sichern. Die Zeile entsteht im Hauptfaden (wenige Werte), geschrieben wird in einem
    /// Hintergrund-Faden, damit kein Bild auf die Platte wartet; laeuft noch ein Schreiben, faellt dieser Takt aus.
    /// </summary>
    private void LaufendSchreiben()
    {
        if (_beendet || _appOrdner is not { } ordner || _schreibtGerade)
        {
            return;
        }
        string zeile;
        try
        {
            zeile = MessZeile(ende: false);
        }
        catch (Exception f)
        {
            GD.PrintErr("LERNPROBE laufend_fehler " + f.GetType().Name + ": " + f.Message);
            return;
        }
        _schreibtGerade = true;
        var kennung = Kennung;
        _ = Task.Run(() =>
        {
            var uhr = Stopwatch.StartNew();
            try
            {
                lock (_schreibSperre)
                {
                    if (!_beendet)
                    {
                        GodotTeil.GodotStartLog.Ersetzen(ordner, kennung, "Lern-Probe " + zeile);
                        _schreibZaehler++;
                    }
                }
            }
            catch (Exception f) when (f is IOException or UnauthorizedAccessException)
            {
                GD.PrintErr("LERNPROBE laufend_fehler " + f.Message);
            }
            finally
            {
                _schreibMsMax = Math.Max(_schreibMsMax, uhr.Elapsed.TotalMilliseconds);
                _schreibtGerade = false;
            }
        });
    }

    /// <summary>
    /// EE-W5 Punkt 2: die Bildschirmtastatur verkleinert die Flaeche (wie <c>Buehne</c> im Werkzeug), das Feld mit dem Fokus rollt
    /// dann in den sichtbaren Teil. Godot zeichnet auf Android ueber den ganzen Bildschirm, die Tastatur liegt darueber.
    /// </summary>
    public override void _Process(double delta)
    {
        FokusSperre();   // A 1.69.1 (EE-W62k): bei offenem Fenster oder Rundgang kein Fokus auf der Seite darunter
        if (Visible)
        {
            LernMessung.Bild(this, SeitenOrt ?? "lernen");   // A 1.69.1 (EE-39a F4/F6): Messdateien und Messanzeige aus Godot
        }
        if (_appOrdner is not null)
        {
            _sekunde += delta;
            if (_sekunde >= 1)
            {
                _sekunde -= 1;
                _bilderJeS.Add(Engine.GetFramesPerSecond());
            }
            _schreibTakt += delta;
            if (_schreibTakt >= 5)
            {
                _schreibTakt = 0;
                LaufendSchreiben();
            }
        }
        if (_rollen is { } rollen && rollen.IsVisibleInTree())
        {
            var vp = GetViewport().GetViewportRid();
            _rollMessung.Bild(rollen.ScrollVertical, delta, (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame),
                RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp), RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp));
        }
        if (!DisplayServer.HasFeature(DisplayServer.Feature.VirtualKeyboard))
        {
            return;
        }
        var hoehe = DisplayServer.VirtualKeyboardGetHeight();
        if (hoehe == _tastatur)
        {
            return;
        }
        _tastatur = hoehe;
        _tastaturMax = Math.Max(_tastaturMax, hoehe);
        // EE-W51 Fund 2: nur die Seite weicht der Tastatur (Kopf, Seitenleiste und untere Leiste bleiben stehen wie in der alten App,
        // die Tastatur deckt sie zu); bis A 1.68.2 wurde hier die ganze Lernplattform hochgeschoben (OffsetBottom)
        if (_lernSeite is LernRahmen rahmen)
        {
            rahmen.TastaturSetzen(hoehe / GetWindow().ContentScaleFactor);
        }
        if (GetViewport().GuiGetFocusOwner() is { } fokus)
        {
            Callable.From(() => SichtbarRollen(fokus)).CallDeferred();
        }
    }

    private static void SichtbarRollen(Control fokus)
    {
        for (var n = fokus.GetParent(); n is not null; n = n.GetParent())
        {
            if (n is ScrollContainer rollen)
            {
                rollen.EnsureControlVisible(fokus);
                return;
            }
        }
    }

    /// <summary>U6 (EE-W34 Punkt 3): steht irgendwo unter der Wurzel ein sichtbarer Knopf mit der Beschriftung "Zurueck zur App"?</summary>
    private static bool KnopfImBaum(Node? wurzel)
    {
        if (wurzel is null)
        {
            return false;
        }
        if (wurzel is Button b && b.Text == ZurueckZurAppText && b.IsVisibleInTree())
        {
            return true;
        }
        foreach (var kind in wurzel.GetChildren())
        {
            if (KnopfImBaum(kind))
            {
                return true;
            }
        }
        return false;
    }

    private static double Ms(double ms) => Math.Round(ms, 1);

    private void Speichern(string datei) => GetViewport().GetTexture().GetImage().SavePng(datei);

    /// <summary>
    /// EE-W14 (Fund U1): Knopf "Zurueck zur App" frei von Fensterrand und Nachbarn (<see cref="KopfRand"/>). Nachbarn sind alle
    /// sichtbaren Bausteine der Seite ohne sichtbare Kinder (Text, Bilder, Knoepfe, Flaechen wie das Band), ohne den Knopf selbst und
    /// ohne leere Platzhalter. Zeile <c>LERNPROBE kopf &lt;seite&gt; frei</c> oder je Fund <c>LERNPROBE FEHLER kopf &lt;seite&gt;: ...</c>.
    /// </summary>
    private void KopfPruefen(string name, Control? wurzel)
    {
        if (_appOrdner is null)
        {
            // U6 (EE-W34 Punkt 3): im Programm gibt es den Knopf nicht (Gegenprobe: er darf nirgends im Baum stehen)
            GD.Print(KnopfImBaum(wurzel) ? $"LERNPROBE FEHLER kopf {name}: Knopf {ZurueckZurAppText} im Programm sichtbar" : $"LERNPROBE kopf {name} ohne knopf");
            return;
        }
        if (wurzel is null || _zurueckKnopf is not { } knopf || !knopf.IsVisibleInTree())
        {
            GD.Print($"LERNPROBE FEHLER kopf {name}: Knopf {ZurueckZurAppText} nicht sichtbar");
            return;
        }
        static KopfLage Lage(Control c, string n) => new(n, c.GlobalPosition.X, c.GlobalPosition.Y, c.Size.X, c.Size.Y);
        var andere = new List<KopfLage>();
        void Sammeln(Node n)
        {
            if (n == knopf)
            {
                return;
            }
            var kinder = n.GetChildren().OfType<Control>().Where(c => c.Visible).ToList();
            if (n is Control c && c.IsVisibleInTree() && kinder.Count == 0 && c.GetType() != typeof(Control))
            {
                andere.Add(Lage(c, c is Label l ? "Text \"" + l.Text + "\"" : c is Button b && b.Text.Length > 0 ? "Knopf \"" + b.Text + "\"" : c.GetType().Name));
            }
            foreach (var k in kinder)
            {
                Sammeln(k);
            }
        }
        Sammeln(wurzel);
        var fenster = GetViewport().GetVisibleRect().Size;
        var funde = KopfRand.Fehler(Lage(knopf, "Knopf"), fenster.X, fenster.Y, andere);
        var r = knopf.GetGlobalRect();
        GD.Print(funde.Count == 0
            ? $"LERNPROBE kopf {name} frei (Knopf {r.Position.X:0} {r.Position.Y:0} {r.Size.X:0}x{r.Size.Y:0}, {andere.Count} Nachbarn)"
            : string.Join("\n", funde.Select(f => $"LERNPROBE FEHLER kopf {name}: {f}")));
    }

    private async Task Bild() => await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

    /// <summary>
    /// EE-W2: Startbildschirm "Lernen | Spielen" im Stil der heutigen App (keine eigene Gestaltung): Logo-Zeile wie die
    /// Seitenleiste, Banner mit dem Verlauf "hero" wie "Dein Lernstand" auf dem Dashboard, darunter zwei Karten wie "Deine
    /// Abschlusspruefung" (Kopf mit Strich 4 x 14 und Titel 11 fett in Grossbuchstaben, Symbol aus Satz 3, Knopf mit Verlauf).
    /// </summary>
    private Control StartBildschirm(out Button lernen, out Button spielen)
    {
        var p = _palette;
        Color F(string n) => AppStil.F(p, n);
        var flaeche = new PanelContainer();
        flaeche.SetAnchorsPreset(LayoutPreset.FullRect);
        flaeche.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = F("bg") });
        // EE-W3: wie die Seiten der App ueber die ganze Breite, Rand 16 rundum, oben beginnend (vorher mittig hoechstens 760 breit)
        var mitte = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var seite in (string[])["left", "right", "top", "bottom"])
        {
            mitte.AddThemeConstantOverride("margin_" + seite, 16);
        }
        // A 1.69.1 (Lauf 53198656082, S24 quer): der Startbildschirm braucht am Handy quer mehr Hoehe als die sichere Flaeche (Karten
        // 998 statt 944 Bildpunkte) und ragte ohne Bildlauf unter die Navigationsleiste; wie die Arkade-Liste und jede Seite der App
        // rollt er jetzt, wenn der Platz nicht reicht (passt alles, sieht er unveraendert aus)
        var rollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        flaeche.AddChild(rollen);
        rollen.AddChild(mitte);
        AppStil.RandNebenLeiste(rollen, mitte);   // Leiste ueber dem rechten Rand wie jede Seite: gleiche Kartenbreite
        var stapel = AppStil.Stapel(14);
        stapel.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        mitte.AddChild(stapel);
        var logo = new HBoxContainer();
        logo.AddThemeConstantOverride("separation", 0);
        logo.AddChild(new LogoRing(p, 34) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
        logo.AddChild(new Control { CustomMinimumSize = new Vector2(12, 0) });
        logo.AddChild(AppStil.Zeile(Lernplattform.Core.Texte.Navigation.Logo, 21, true, F("text")));
        logo.AddChild(new Control { CustomMinimumSize = new Vector2(7, 0) });
        var logoRechts = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        logoRechts.AddThemeConstantOverride("separation", 0);
        logoRechts.AddChild(AppStil.Zeile(Lernplattform.Core.Texte.Navigation.LogoZusatz, AppStil.Winzig, false, F("muted")));
        logoRechts.AddChild(AppStil.Zeile(Lernplattform.Core.Texte.Beschriftungen.Einsetzen(Lernplattform.Core.Texte.Navigation.Fusszeile, LernRahmen.Version()), AppStil.Winzig, false, F("muted")));
        logo.AddChild(logoRechts);
        // EE-W14 (Fund U1): die Logo-Zeile waechst mit dem Knopf "Zurueck zur App" mit (KopfRand), damit er oben 10 vom Rand und
        // unten 8 vom Band bleibt; bei Stufe normal (Knopf 46) bleibt sie 34 hoch wie bisher
        if (!AppStil.KopfAltFuerGegenprobe)
        {
            logo.CustomMinimumSize = new Vector2(0, Math.Max(34, AppStil.KnopfHoehe - 12));
        }
        stapel.AddChild(logo);
        // Banner wie "Dein Lernstand" (Verlauf hero schraeg, Ecken 16, Titel 22 fett und Zeile 12 in on_accent)
        var banner = new PanelContainer();
        banner.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        var verlauf = new Verlauf(p.Verlaeufe["hero"], waagerecht: false, ecke: 16);
        banner.AddChild(verlauf);
        var bannerText = AppStil.Stapel(6);
        bannerText.AddChild(AppStil.Text("Fachinformatiker Lernplattform", AppStil.Titel, true, F("on_accent")));
        bannerText.AddChild(AppStil.Text(_arkadeKarte ? "Lernen für die Abschlussprüfung, in der Stadt spielen oder ein Spiel in der Arkade" : "Lernen für die Abschlussprüfung oder in der Stadt spielen", AppStil.Klein, false, F("on_accent")));
        var bannerRand = new MarginContainer();
        foreach (var (seite, wert) in (ReadOnlySpan<(string, int)>)[("left", 20), ("right", 20), ("top", 18), ("bottom", 18)])
        {
            bannerRand.AddThemeConstantOverride("margin_" + seite, wert);
        }
        bannerRand.AddChild(bannerText);
        banner.AddChild(bannerRand);
        stapel.AddChild(banner);
        // EE-W11: drei Karten; auf schmalen Bildschirmen (Handy hochkant) brechen sie um statt ueber den Rand zu ragen
        var karten = AppStil.Umbruch(14, 14);
        lernen = AppStil.Knopf("Lernen", true, p);
        spielen = AppStil.Knopf("Spielen", true, p);
        _startKarten.Clear();
        karten.AddChild(StartKarte("LERNEN", "Lernen", "Prüfungstrainer, Karteikarten und Prüfungen", lernen, _startKarten));
        karten.AddChild(StartKarte("SPIEL", "Spielen", "Die Stadt erkunden und Aufgaben lösen", spielen, _startKarten));
        // EE-W11 (Nico 25.12. 14:55): dritte gleichwertige Wahl "Arkade" mit den fertigen Arkade-Spielen (LernStart.Arkade.cs);
        // EE-W12 (Nico 15:57): nur bis Stadt 3, dann faellt sie hier weg (eine Stelle: ArkadeListe.ImStartbildschirm);
        // EE-W22 Antwort 3: nie in der Mess-Probe aus der App (ArkadeListe.KarteZeigen)
        if (_arkadeKarte)
        {
            var arkade = AppStil.Knopf("Arkade", true, p);
            arkade.Pressed += ArkadeZeigen;
            karten.AddChild(StartKarte(ArkadeSymbol, "Arkade", "Fertige Arkade-Spiele, jedes füllt den Bildschirm", arkade, _startKarten));
        }
        stapel.AddChild(karten);
        lernen.CallDeferred(Control.MethodName.GrabFocus, true);   // Fokus ohne Ring (Ring nur nach Tastatur, wie die App)
        // A 1.67.6 (EE-W8 A1): "Zurueck zur App" oben rechts ueber dem Startbildschirm, mittig zur Logo-Zeile (Rand 16, Logo 34 hoch),
        // ohne Bildlauf erreichbar; liegt ueber der Flaeche, damit der Startbildschirm sonst unveraendert bleibt
        var huelle = new Control { MouseFilter = MouseFilterEnum.Ignore };
        huelle.SetAnchorsPreset(LayoutPreset.FullRect);
        huelle.AddChild(flaeche);
        if (ZurueckZurAppKnopf() is not { } knopf)
        {
            huelle.AddChild(BeendenKnopf(rollen));
            return huelle;
        }
        huelle.AddChild(knopf);
        knopf.SetAnchorsPreset(LayoutPreset.TopRight);
        knopf.GrowHorizontal = GrowDirection.Begin;
        knopf.OffsetRight = -16;
        // EE-W14 (Fund U1): oben nie naeher als 10 am Rand (Stufe normal: genau 10), mittig zur mitgewachsenen Logo-Zeile
        knopf.OffsetTop = AppStil.KopfAltFuerGegenprobe ? 16 + 34 / 2 - AppStil.KnopfHoehe / 2 : Math.Max(10, 16 + 34 / 2 - AppStil.KnopfHoehe / 2);
        return huelle;
    }

    /// <summary>Kleines X oben rechts (Probe und Bilder).</summary>
    public Button? StartBeendenKnopf { get; private set; }

    /// <summary>
    /// A 1.68.4 (Weisung EE-W56d Punkt 2, Nico 30.12. 21:37 "aus diesem Bildschirm gibt es kein Beenden ... oben rechts ein kleines X"):
    /// kleines X oben rechts auf der Startuebersicht, gleicher Baustein wie das X der Lern-App (LernRahmen.BeendenOben: Symbol
    /// "Schliessen" 24 in text_dim, Flaeche 48 x 48 ohne Rahmen). Beendet das Programm ganz, nur ueber <see cref="GodotEnde"/>.
    /// Liegt in der Logo-Zeile (Rand 16 oben und rechts, mittig zur Zeile) und damit wie die ganze Startuebersicht in der sicheren
    /// Flaeche (nie unter der Kamera-Aussparung).
    /// </summary>
    private Button BeendenKnopf(ScrollContainer rollen)
    {
        var name = Lernplattform.Core.Texte.Navigation.ProgrammBeenden;
        var k = new Button
        {
            Icon = LernSymbol.Pfad(LernSymbol.Schliessen, AppStil.F(_palette, "text_dim"), 24),
            ExpandIcon = true,
            IconAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(48, 48),
            TooltipText = name,
            AccessibilityName = name,
        };
        var leer = new StyleBoxEmpty();
        leer.SetContentMarginAll(12);
        AppStil.Flaechen(k, leer);
        k.SetAnchorsPreset(LayoutPreset.TopRight);
        k.GrowHorizontal = GrowDirection.Begin;
        k.OffsetRight = -4;   // Rand 16 bis zum Symbol: 4 Rand + 12 Innenabstand der Flaeche
        // A 1.69.1 (Lauf 53265278592, Layoutpruefung Regel 6): seit der Startbildschirm rollt (2c22010), steht seine Scrollleiste
        // (6 breit) am rechten Rand, wenn der Platz nicht reicht (schmal 384x832 ab Schrift "gross"); das X lag dann mit 2 Bildpunkten
        // unter ihr (ein Tipp dort traf die Leiste). Sichtbare Leiste: das X rueckt links neben sie (Symbol 18 statt 16 vom Rand),
        // sonst unveraendert; Gegenprobe --leiste-alt wie AppStil.RandNebenLeiste
        var leiste = rollen.GetVScrollBar();
        void Lage() => k.OffsetRight = leiste.Visible && !AppStil.LeisteAltFuerGegenprobe ? -leiste.Size.X : -4;
        leiste.VisibilityChanged += Lage;
        leiste.Resized += Lage;
        Lage();
        k.OffsetTop = 16 + 34 / 2 - 24;
        k.Pressed += () =>
        {
            GD.Print("LERNPROBE knopf programm_beenden seite=start");
            GodotEnde.Beenden(GetTree());
        };
        StartBeendenKnopf = k;
        return k;
    }

    /// <summary>Karte mit Kopf wie Schrift.KopfKarte (Strich 4 x 14 accent, Titel 11 fett accent), Symbol 40, Titel 16 fett, Zeile 12 muted, Knopf.</summary>
    private Control StartKarte(string symbol, string titel, string zeile, Button knopf, List<(Control Karte, Button Knopf)> reihe,
        string? kopfText = null, string? bildPfad = null)
    {
        var p = _palette;
        Color F(string n) => AppStil.F(p, n);
        var inhalt = AppStil.Stapel(12);
        // EE-W12 Fund 3: Kartenbild aus dem Spiel (Paket bringt karte.png mit), oben ueber die ganze Breite
        if (bildPfad is not null && Image.LoadFromFile(bildPfad) is { } bild && !bild.IsEmpty())
        {
            inhalt.AddChild(new TextureRect
            {
                Texture = ImageTexture.CreateFromImage(bild),
                CustomMinimumSize = new Vector2(0, 120),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                ClipContents = true,
            });
        }
        var kopf = new HBoxContainer();
        kopf.AddThemeConstantOverride("separation", 8);
        kopf.AddChild(new ColorRect { Color = F("accent"), CustomMinimumSize = new Vector2(4, 14), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        kopf.AddChild(AppStil.Zeile((kopfText ?? titel).ToUpperInvariant(), AppStil.Winzig, true, F("accent")));
        inhalt.AddChild(kopf);
        var zeileOben = new HBoxContainer();
        zeileOben.AddThemeConstantOverride("separation", 12);
        zeileOben.AddChild(new TextureRect
        {
            Texture = symbol == ArkadeSymbol ? LernSymbol.Automat(F("muted"), F("accent2"), F("card"), 40)
                : ArkadeListe.Spiele.Any(s => s.Symbol == symbol) ? LernSymbol.Spiel(symbol, F("muted"), F("accent2"), F("card"), 40)
                : LernSymbol.Satz(symbol, F("muted"), F("accent2"), F("card"), 40),
            CustomMinimumSize = new Vector2(40, 40),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        });
        var texte = AppStil.Stapel(2);
        texte.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var titelText = AppStil.Text(titel, AppStil.Mittel, true, F("text"));
        // A 1.68.4 (Layoutpruefung voller Lauf 1828: "Laternenwacht" bei Schrift extra gross/riesig mitten im Wort getrennt): der Titel ist
        // mindestens so breit wie sein laengstes Wort, die Karte waechst dann mit und der Umbruch stellt weniger Karten in eine Reihe
        var schrift = titelText.GetThemeFont("font");
        var groesse = titelText.GetThemeFontSize("font_size");
        var wort = titel.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => schrift.GetStringSize(w, HorizontalAlignment.Left, -1, groesse).X).DefaultIfEmpty(0).Max();
        titelText.CustomMinimumSize = new Vector2(Mathf.Ceil(wort) + 1, 0);
        texte.AddChild(titelText);
        if (zeile.Length > 0)   // A 1.68.4: Arkade-Karten tragen nur Name und "Testfassung" (im Kopf), keine zweite Zeile
        {
            texte.AddChild(AppStil.Text(zeile, AppStil.Klein, false, F("muted")));
        }
        zeileOben.AddChild(texte);
        inhalt.AddChild(zeileOben);
        // EE-W12 Fund 1: Luecke schiebt den Knopf an den unteren Rand; die Karten einer Reihe sind gleich hoch (Umbruch fuellt die
        // Reihenhoehe), so liegen die Knoepfe auch bei umbrochenem Text auf einer Linie (geprueft von KartenPruefen)
        inhalt.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        knopf.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        knopf.CustomMinimumSize = new Vector2(140, AppStil.KnopfHoehe);
        inhalt.AddChild(knopf);
        var karte = AppStil.Karte(inhalt, p);
        karte.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        karte.CustomMinimumSize = new Vector2(KarteMinBreite, 0);
        reihe.Add((karte, knopf));
        return karte;
    }
}
