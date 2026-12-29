using System.Globalization;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 1 (GP-31 B, GP-32): Start aus der App. Die App startet den Godot-Teil mit <c>--austausch &lt;Datenordner&gt;/godot</c>;
/// ohne diesen Schalter laeuft er wie die Probe (Entwicklung, CI-Laeufe mit --messlauf/--foto). Mit Austausch:
/// <list type="number">
/// <item>Grafikweg (Nico 3b): Plan aus grafikweg.json (<see cref="GrafikwegPlan.Planen"/>); Neustart mit dem verlangten Weg
/// (user://renderer.cfg wie die Probe) oder Messung 5 s an der Kaufhaus-Ecke (Tor-1-Blick) nach dem Vorwaermen.</item>
/// <item>Uebergabe lesen (Grafikstufe der App), nur "Zurueck" als Knopf.</item>
/// <item>Beim Beenden rueckgabe.json (Weg, Ladezeit, Bilder/s) und ende.txt schreiben (Android-Activity schliesst daran).</item>
/// </list>
/// </summary>
public partial class Haupt
{
    private const double MessEinschwingenMs = 1000, MessDauerMs = 5000;

    private static string? _austausch;
    private static bool? _ausApp;

    /// <summary>Ordner des Austauschs oder null (nicht aus der App gestartet).</summary>
    private static string? AustauschOrdner()
    {
        // Eine Engine U5 A1 (GU-109): Stadt im selben Prozess wie der Lernteil = wie aus der App, Uebergabe im Speicher
        if (StadtImProzess.Aktiv)
        {
            return StadtImProzess.Ordner;
        }
        if (_ausApp is null)
        {
            var a = AlleArgs();
            var i = Array.IndexOf(a, Austausch.Schalter);
            _austausch = i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
            _ausApp = _austausch is not null;
        }
        return _austausch;
    }

    private static bool AusApp => AustauschOrdner() is not null;

    /// <summary>Uebergabe dieser Runde: im selben Prozess aus dem Speicher (<see cref="StadtImProzess"/>), sonst aus der Datei der App.</summary>
    private static Uebergabe? UebergabeAus(string ordner) =>
        StadtImProzess.Aktiv ? StadtImProzess.Uebergabe : Uebergabe.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.UebergabeDatei)));

    /// <summary>A 1.67.4 (EE-W7): Ordner des Austauschs, wenn die App die Lern-Probe wuenscht (Uebergabe lern_probe), sonst null.</summary>
    internal static string? LernProbeOrdner() =>
        AustauschOrdner() is { } ordner && UebergabeAus(ordner) is { LernProbe.Length: > 0 }
            ? ordner : null;

    /// <summary>A 1.67.4 (EE-W7): Farbwelt der App fuer die Lern-Probe ("darstellung|grundfarbe|hintergrund") oder null.</summary>
    internal static string? LernProbeFarbwelt() =>
        AustauschOrdner() is { } ordner && UebergabeAus(ordner) is { LernProbe: { Length: > 0 } f }
            ? f : null;

    /// <summary>EE-W14: die App wuenscht gleich die Arkade-Liste (Uebergabe arkade zusammen mit lern_probe).</summary>
    internal static bool ArkadeAusApp() =>
        AustauschOrdner() is { } ordner && UebergabeAus(ordner) is { LernProbe.Length: > 0, Arkade: true };

    // EE-W27: auch die Erststart-Probe des ersten Bilds (GodotLernen.BildProbe) oeffnet den Startbildschirm der einen App
    // Eine Engine U5 A1: die Stadt, die der Lern-Start im selben Prozess oeffnet, springt nie zurueck in den Lern-Start
    internal static bool LernProbeGewuenscht() => !StadtImProzess.Aktiv
        && (LernProbeOrdner() is not null || GodotLernen.ProbeArgumente.Lesen().Contains("--lernstart") || GodotLernen.BildProbe.Aktiv);

    private Uebergabe? _uebergabe;
    private GrafikwegStand? _grafikweg;
    private int _messPhase = -1;
    private double _messAb;
    private Messung _wegMessung = new();
    private string _grafikwegZeile = "";

    private static string AktuellerWeg() =>
        RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility" ? GrafikwegStand.OpenGl : GrafikwegStand.Vulkan;

    /// <summary>Treiberstand des laufenden Wegs mit Grafikchip (Name je Weg verschieden: OpenGL und Vulkan nennen den Chip
    /// unterschiedlich, darum nur mit dem gespeicherten Wert desselben Wegs vergleichen).</summary>
    private static string Treiber() => RenderingServer.GetCurrentRenderingDriverName() + " " + RenderingServer.GetVideoAdapterApiVersion()
        + " | " + RenderingServer.GetVideoAdapterName();

    /// <summary>GP-50 Fund 2: System und Version (Android-Version bzw. Windows-Build); ein Update des Systems misst neu.</summary>
    private static string SystemStand() => OS.GetName() + " " + OS.GetVersion();

    private static string Chip() => RenderingServer.GetVideoAdapterVendor() + " " + RenderingServer.GetVideoAdapterName();

    private static string Heute() => DateTime.Now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    /// <summary>"release" im ausgelieferten Export, "debug" im Editor oder in einem Debug-Export.</summary>
    public static string BauArt() => OS.IsDebugBuild() ? "debug" : "release";

    private static string AppVersion(Uebergabe? u) => u?.AppVersion is { Length: > 0 } v ? v : "unbekannt";

    /// <summary>A 1.66.2 (GU-39 Frage 2a): Grund aus startweg.txt, wenn die App diesen Godot-Teil nach einem Absturz beim
    /// Start mit OpenGL gestartet hat (dann Vulkan nie messen); sonst null.</summary>
    private string? VulkanGesperrt(string ordner) =>
        Startweg.Gueltig(Startweg.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.StartwegDatei))), AppVersion(_uebergabe)) is { } sw
            ? (sw.Grund.Length > 0 ? sw.Grund : Startweg.GrundFuer(GrafikwegStand.Vulkan)) : null;

    /// <summary>Beim Start vor dem Laden. true = Godot startet neu (nichts weiter tun).</summary>
    private bool AustauschStart()
    {
        if (AustauschOrdner() is not { } ordner)
        {
            return false;
        }
        StartAbschnitt("bereit");
        // GP-51 Punkt 4: ausgeliefert wird nur der Release-Export (Titel ohne "(DEBUG)"); CI prueft diese Zeile im Paket
        GD.Print("BAU " + BauArt() + " (Fenstertitel ohne \"(DEBUG)\" nur im Release-Export)");
        if (!StadtImProzess.Aktiv && !EinzigerStart(ordner))
        {
            // GP-50 Fund 2: laeuft schon ein Godot-Teil mit diesem Austausch (zweiter Druck, waehrend der erste noch startete),
            // beendet sich dieser zweite sofort: nie zwei Messungen nebeneinander, nichts wird geschrieben
            GD.Print("AUSTAUSCH zweiter_start beendet (es laeuft schon ein Godot-Teil)");
            GodotEnde.Beenden(GetTree());
            return true;
        }
        _uebergabe = UebergabeAus(ordner);
        GD.Print("AUSTAUSCH ordner=" + ordner + " uebergabe=" + (_uebergabe is null ? "fehlt oder ungueltig (Vorgaben)" : _uebergabe.ToString()));
        UebernahmeStart();
        if (StadtImProzess.Aktiv)
        {
            // Eine Engine U5 A1: das Fenster gehoert schon der einen App (kein zweites Fenster, keine Ende-Datei einer App)
            GD.Print("STADT im_prozess runde=" + StadtImProzess.Runden + " pid=" + OS.GetProcessId());
        }
        else
        {
            FensterWieApp();
            // alte Ende-Marke einer frueheren Runde nie als Ende dieser Runde lesen (die App loescht sie auch vor dem Start)
            try
            {
                File.Delete(Path.Combine(ordner, Austausch.EndeDatei));
            }
            catch (IOException e)
            {
                GD.PrintErr("AUSTAUSCH ende.txt nicht geloescht: " + e.Message);
            }
        }
        if (DisplayServer.GetName() == "headless")
        {
            // kopflos (CI ohne Grafik) zeichnet nichts: keine Messung, grafikweg.json bleibt unberuehrt
            GD.Print("GRAFIKWEG kopflos, keine Messung");
            return false;
        }
        var stand = GrafikwegStand.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.GrafikwegDatei)));
        // GP-36 Punkt 4: hat der Waechter der App die offene Messung als Haenger beendet, steht sein Grund in waechter.txt
        var waechter = Austausch.Lesen(Path.Combine(ordner, Austausch.WaechterDatei));
        var gesperrt = VulkanGesperrt(ordner);
        var plan = GrafikwegPlan.Planen(stand, AktuellerWeg(), AppVersion(_uebergabe), Treiber(), SystemStand(), Heute(), waechter, gesperrt);
        GD.Print($"GRAFIKWEG plan={plan.Tun} weg={plan.Weg} grund={plan.Grund} aktuell={AktuellerWeg()} chip={Chip()} treiber={Treiber()}"
            + (gesperrt is null ? "" : " startweg=opengl"));
        _startPlan = $"Plan {plan.Tun} {plan.Weg} ({plan.Grund})";
        if (StadtImProzess.Aktiv && plan.Tun != GrafikwegTun.Spielen)
        {
            // Eine Engine U5 A1: im selben Prozess wie der Lernteil misst die Stadt keinen Grafikweg und startet nie neu (ein Neustart
            // fiele in den Lern-Start, Probe GU-110: neue Prozess-ID); der Grafikweg der einen App wird beim Start des Programms
            // gewaehlt (U1). Nichts schreiben, mit dem jetzigen Weg spielen.
            GD.Print("GRAFIKWEG im_prozess ohne_messung plan=" + plan.Tun + " weg=" + AktuellerWeg());
            _grafikwegZeile = "Grafikweg: " + (stand ?? new GrafikwegStand()).Zeile();
            return false;
        }
        return PlanAusfuehren(ordner, plan);
    }

    /// <summary>Stand schreiben, dann neu starten, messen oder spielen. true = Neustart.</summary>
    private bool PlanAusfuehren(string ordner, GrafikwegPlan plan)
    {
        Austausch.Schreiben(Path.Combine(ordner, Austausch.GrafikwegDatei), plan.Stand.Json());
        _grafikweg = plan.Stand;
        AbschnittSetzen(ordner, plan);
        switch (plan.Tun)
        {
            case GrafikwegTun.Neustart:
                WegFuerNaechstenStart(plan.Weg);
                // Godot trennt Engine- und Benutzer-Argumente; beim Neustart beide weitergeben (sonst fehlt --austausch)
                // GP-50 Fund 6: nach der Wahl des Siegers zeigt der naechste Start den Ladebalken ab 80 % weiter
                AbschnittWeitergeben(ordner, plan);
                BerichtAbschluss("Neustart mit " + GrafikwegStand.Name(plan.Weg));
                // der neue Prozess startet noch vor dem Ende dieses Prozesses: Sperre vorher freigeben
                SperreFreigeben();
                // GP-51 Punkt 2: am PC startet dieser Prozess den neuen selbst und bleibt sichtbar, bis der neue Ring und Zahl zeigt
                if (UebergebenStarten(ordner))
                {
                    return true;
                }
                OS.SetRestartOnExit(true, [.. OS.GetCmdlineArgs(), "--", .. OS.GetCmdlineUserArgs()]);
                GodotEnde.Beenden(GetTree());
                return true;
            case GrafikwegTun.Messen:
                _messPhase = 0;
                WaechterStarten(ordner);
                break;
            default:
                _grafikwegZeile = "Grafikweg: " + plan.Stand.Zeile();
                break;
        }
        return false;
    }

    private double _lebtAb = -1;
    private long _lebtZaehler;

    /// <summary>
    /// GP-36 Punkt 4: waehrend einer Messung (Stand mit MessBeginn, auch beim Laden davor) etwa einmal je Sekunde den Zaehler
    /// nach lebt.txt schreiben; bleibt er 20 s gleich, beendet der Waechter der App den Godot-Teil (Haenger). Je Bild nur ein
    /// Zahlvergleich; geschrieben wird hoechstens einmal je Sekunde.
    /// </summary>
    private long _bilderGesamt;

    private void LebtSchritt()
    {
        Interlocked.Increment(ref _bilderGesamt);
        if (_grafikweg is not { MessBeginn: true } || AustauschOrdner() is not { } ordner)
        {
            return;
        }
        var jetzt = _uhr.Elapsed.TotalMilliseconds;
        if (_lebtAb >= 0 && jetzt - _lebtAb < 1000)
        {
            return;
        }
        _lebtAb = jetzt;
        Interlocked.Increment(ref _lebtZaehler);
        try
        {
            Austausch.Schreiben(Path.Combine(ordner, Austausch.LebtDatei), Interlocked.Read(ref _lebtZaehler).ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr("GRAFIKWEG lebt.txt: " + e.Message);
        }
    }

    /// <summary>
    /// GP-36 Punkt 4, Lauf 48117072826: auf Android friert das System den Hauptprozess der App ein, solange der Godot-Teil vorn
    /// ist; ihr Waechter kommt dann nicht zum Zug. Darum wacht waehrend einer Messung auch ein eigener Faden im Godot-Teil:
    /// bleibt der Zaehler (lebt.txt) 20 s gleich, weil das Bild haengt, schreibt er den Grund nach waechter.txt und beendet
    /// den Godot-Teil. Die App startet ihn neu; er traegt den Weg als "nicht verfuegbar" ein und nimmt OpenGL.
    /// </summary>
    private void WaechterStarten(string ordner)
    {
        var faden = new System.Threading.Thread(() =>
        {
            var w = new Waechter();
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            var datei = Path.Combine(ordner, Austausch.WaechterDatei);
            var blick = 0;
            while (true)
            {
                System.Threading.Thread.Sleep(250);
                var stand = _grafikweg;
                if (stand is not { MessBeginn: true })
                {
                    return;
                }
                // Protokoll alle 5 s (Emulator-Probe: sehen, wie weit die Messung kommt)
                if (++blick % 20 == 0)
                {
                    GD.Print(string.Create(CultureInfo.InvariantCulture,
                        $"GRAFIKWEG waechter_blick s={uhr.Elapsed.TotalSeconds:0} zaehler={Interlocked.Read(ref _lebtZaehler)} bilder={Interlocked.Read(ref _bilderGesamt)} stadt={(_d is null ? "rechnet" : "da")} vorwaermen={_vorwaermen} phase={_messPhase}"));
                }
                if (!w.Pruefen(stand, Interlocked.Read(ref _lebtZaehler), uhr.Elapsed))
                {
                    continue;
                }
                var grund = Waechter.Grund(w.HaengenderWeg);
                try
                {
                    // L-80 G8: eine waechter.txt eines frueheren Haengers (anderer Weg) nie stehen lassen, sonst traegt der
                    // naechste Start den falschen Grund ein; gleicher Grund (App-Waechter war schneller) bleibt unberuehrt
                    if (Austausch.Lesen(datei)?.Trim() != grund)
                    {
                        Austausch.Schreiben(datei, grund);
                    }
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    GD.PrintErr("GRAFIKWEG waechter.txt: " + e.Message);
                }
                GD.Print("GRAFIKWEG waechter " + grund);
                OS.Kill(OS.GetProcessId());
                return;
            }
        })
        { IsBackground = true, Name = "Grafikweg-Waechter" };
        faden.Start();
    }

    /// <summary>
    /// GP-50 Fund 1 (Nico PC 09.12.2026: das Spiel kam im Fenster, die App blieb im Vollbild dahinter): wie die App. Mit
    /// Vollbild: Vollbild auf dem Bildschirm der App (auch bei mehreren Bildschirmen); sonst Fenster an Stelle und Groesse des
    /// App-Fensters. Die Startargumente (--position, --fullscreen) setzen es schon beim ersten Bild; hier wird nur berichtigt,
    /// falls Godot einen anderen Bildschirm nahm. Android zeigt den Godot-Teil immer bildschirmfuellend (immersive).
    /// </summary>
    private void FensterWieApp()
    {
        // GP-56 Fund 1, Gegenprobe der Emulator-Probe: am Handy die Systemleisten an lassen (Fenstermodus statt Vollbild)
        if (OS.GetName() == "Android" && AlleArgs().Contains("--leisten-gegenprobe"))
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            GD.Print("FENSTER gegenprobe: Systemleisten an");
            return;
        }
        if (_uebergabe?.Fenster is not { } f || OS.GetName() == "Android" || DisplayServer.GetName() == "headless")
        {
            return;
        }
        var schirme = Enumerable.Range(0, DisplayServer.GetScreenCount())
            .Select(i => new FensterLage(DisplayServer.ScreenGetPosition(i).X, DisplayServer.ScreenGetPosition(i).Y,
                DisplayServer.ScreenGetSize(i).X, DisplayServer.ScreenGetSize(i).Y))
            .ToList();
        var ziel = f.Bildschirm(schirme);
        if (_uebergabe.Vollbild)
        {
            if (ziel >= 0 && DisplayServer.WindowGetCurrentScreen() != ziel)
            {
                DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
                DisplayServer.WindowSetCurrentScreen(ziel);
            }
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
        }
        else
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            DisplayServer.WindowSetSize(new Vector2I(f.Breite, f.Hoehe));
            DisplayServer.WindowSetPosition(new Vector2I(f.X, f.Y));
        }
        GD.Print($"FENSTER vollbild={_uebergabe.Vollbild} ziel={ziel} lage={f.Text()} jetzt={FensterText()}");
    }

    private static FileStream? _sperre;

    /// <summary>
    /// GP-50 Fund 2 (Nico 09.12.2026: zweimal gemessen): Sperrdatei <see cref="Austausch.SperreDatei"/> im Austausch-Ordner,
    /// ohne Teilen geoeffnet, solange dieser Godot-Teil laeuft. Ein zweiter Start bekommt sie nicht. Der Neustart fuer die
    /// Messung gibt sie vorher frei; der neue Prozess versucht es darum bis zu 5 s lang.
    /// </summary>
    private static bool EinzigerStart(string ordner)
    {
        var pfad = Path.Combine(ordner, Austausch.SperreDatei);
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                Directory.CreateDirectory(ordner);
                _sperre = new FileStream(pfad, FileMode.OpenOrCreate, System.IO.FileAccess.ReadWrite, FileShare.None);
                return true;
            }
            catch (IOException) when (uhr.Elapsed < TimeSpan.FromSeconds(5))
            {
                System.Threading.Thread.Sleep(100);
            }
            catch (IOException e)
            {
                GD.Print("AUSTAUSCH sperre belegt: " + e.Message);
                return false;
            }
        }
    }

    private static void SperreFreigeben()
    {
        _sperre?.Dispose();
        _sperre = null;
    }

    private static void WegFuerNaechstenStart(string weg)
    {
        var methode = weg == GrafikwegStand.OpenGl ? "gl_compatibility" : "mobile";
        var cfg = new ConfigFile();
        cfg.Load("user://renderer.cfg");
        cfg.SetValue("rendering", "renderer/rendering_method", methode);
        cfg.SetValue("rendering", "renderer/rendering_method.mobile", methode);
        cfg.Save("user://renderer.cfg");
    }

    /// <summary>Grafikstufe der App (Uebergabe): Voreinstellung wie Tor 1 (V1, Aufloesung 100 %).</summary>
    private void StufeAusUebergabe()
    {
        if (_uebergabe is null)
        {
            return;
        }
        _g.Variante = 1;
        _g.Voreinstellung(Array.IndexOf(Uebergabe.Stufen, _uebergabe.Stufe));
        _g.Aufloesung = 100;
        _g.Bereinigen();
    }

    /// <summary>Je Bild: Messung des Grafikwegs (nach dem Vorwaermen 1 s einschwingen, 5 s messen, Kaufhaus-Ecke, Tag).</summary>
    private void GrafikwegSchritt(double jetzt, double abstand, double gpu, double cpu, long dreiecke, long aufrufe)
    {
        EndeNachPruefen(jetzt);
        if (_messPhase < 0 || _d is null || _vorwaermen >= 0 || _messlaufWartet is not null)
        {
            return;
        }
        if (_messPhase == 0)
        {
            var (mx, mz) = _d.NaechsteFrei(KaufhausX, KaufhausZ);
            _ort = new Vector3(mx, _d.BodenAn(mx, mz), mz);
            _kamZiel = null;
            _abstand = Abstand;
            _neigung = NeigungStart;
            _drehung = 0;
            _minute = Tag;
            LichtSetzen();
            _geladen.Clear();
            KachelnAnwenden(true);
            _messAb = jetzt;
            _messPhase = 1;
            // GP-53: der Fortschritt steht im Startbild, das waehrend der Messung vorn bleibt (Haupt.Tafel.cs)
            return;
        }
        if (_messPhase == 1 && jetzt - _messAb >= MessEinschwingenMs)
        {
            _wegMessung = new Messung();
            _messAb = jetzt;
            _messPhase = 2;
            return;
        }
        if (_messPhase == 2)
        {
            if (abstand > 0)
            {
                // Welle A 1.58.0 (P12-776 Frage 2 = a): auch GPU-Zeit, Dreiecke und Aufrufe (hoechste) in den Bericht
                _wegMessung.Bild(abstand, gpu, cpu, dreiecke, aufrufe, 0, 0);
            }
            if (jetzt - _messAb < MessDauerMs)
            {
                return;
            }
            var e = _wegMessung.Fertig("Grafikweg " + AktuellerWeg());
            StartAbschnitt("gemessen");
            GD.Print("GRAFIKWEG messung " + Messung.Zeile(e));
            _messPhase = -1;
            var plan = GrafikwegPlan.NachMessung(_grafikweg!, AktuellerWeg(), new WegWert(e.Mitte, e.P95, e.BilderJeS, Treiber())
                { Dreiecke = e.Dreiecke, Aufrufe = e.Aufrufe, GpuMitte = e.GpuMitte }, Heute(), VulkanGesperrt(AustauschOrdner()!));
            GD.Print($"GRAFIKWEG nach_messung={plan.Tun} weg={plan.Weg} grund={plan.Grund}");
            if (!PlanAusfuehren(AustauschOrdner()!, plan))
            {
                // Sieger laeuft schon: zurueck zum Start, spielen
                _ort = new Vector3(_d.StartX, _d.BodenAn(_d.StartX, _d.StartZ), _d.StartZ);
                _status.Text = "";
                // A 1.58.4: erst jetzt den Spielstand oeffnen (waehrend der Messung nie); das Startbild wartet auf sein Menue
                SpielKernStarten();
            }
        }
    }

    private double _endeNachMs = -2;

    /// <summary>So lange wartet <c>--ende-nach</c> nach seiner Zeit hoechstens noch auf das fertige Laden bis zum Menue.</summary>
    private const double EndeNachSpaetestensMs = 120_000;

    /// <summary>Tests (Start-Test, Emulator): <c>--ende-nach &lt;s&gt;</c> beendet die Runde s Sekunden nach dem Aufbau wie
    /// "Zurueck" (nicht waehrend einer Grafikweg-Messung).</summary>
    private void EndeNachPruefen(double jetzt)
    {
        if (_endeNachMs == -2)
        {
            var i = Array.IndexOf(AlleArgs(), "--ende-nach");
            _endeNachMs = i >= 0 && i + 1 < AlleArgs().Length ? jetzt + (double.Parse(AlleArgs()[i + 1], CultureInfo.InvariantCulture) * 1000) : -1;
        }
        // Umstieg Godot (Lauf godot_spiel 90, Emulator Runde 2 rot "keine Zeile LADEFOLGE menue_gezeichnet"): die Runde endete gleich
        // nach dem Vorwaermen, bevor der Spielstand offen und sein Menue gezeichnet war (auf dem Emulator ist der Spielstand seit der
        // Figur-Szene im Start-Strang spaeter da als das Vorwaermen fertig ist). Jetzt endet sie erst, wenn auch das Laden bis zum
        // Menue fertig ist (LadenFertig); hoechstens EndeNachSpaetestensMs spaeter auf jeden Fall (kein Haengen ohne Bild).
        // GU-15 Schritt 1: auch die Pruefzeilen im Hintergrund samt Zwischenspeicher (sonst fehlte er der naechsten Runde)
        // S 0.83.0 (Lauf 1681): auch die Kamera-Fahrt der Pruefung (--pruefsummen), sonst fehlte ihre Zeile KAMERA_HANG
        if (_endeNachMs > 0 && jetzt >= _endeNachMs && _messPhase < 0 && _vorwaermen < 0
            && ((_ladeFertig && _pruefzeilen is null or { IsCompleted: true } && _kameraHang is null or { IsCompleted: true })
                || jetzt >= _endeNachMs + EndeNachSpaetestensMs))
        {
            _endeNachMs = -1;
            // Eine Engine U5 A3 (Probe): --ende-als-lernen endet wie "Lernen" am PC (Weg in den Lernteil) statt wie "Zurueck"
            if (StadtImProzess.Aktiv && Arg("--ende-als-lernen"))
            {
                // Probe A3 (b): in der ersten Runde die Figur vorher woanders hinstellen (wie nach einem Gang), damit die naechste
                // Runde zeigt, dass sie dorthin zurueckkommt und nicht am Eingang steht
                if (Arg("--stadt-platz-probe") && StadtImProzess.Runden == 1 && _kern?.Spiel is { } sp && _d is not null)
                {
                    var (px, pz) = _d.NaechsteFrei(sp.FigurX + 6f, sp.FigurZ - 6f);
                    sp.HinstellenFuerTests(px, pz);
                    GD.Print("STADT figur_probe hingestellt " + FigurZeile());
                }
                LernteilOeffnen(LernWeg.Karten(null, null));
                return;
            }
            Zurueck();
        }
    }

    /// <summary>"Zurueck": Rueckgabe und Ende schreiben, dann beenden.</summary>
    private void Zurueck() => RundeEnde("zurueck");

    /// <summary>Ende der Runde: im selben Prozess zurueck in den Lern-Start, sonst Rueckgabe und Ende schreiben und beenden.</summary>
    private void RundeEnde(string grund)
    {
        if (_imProzess)
        {
            // Eine Engine U5 A1 (GU-109): zurueck in den Lern-Start desselben Prozesses, kein Programmende; erst alle Spielschritte
            SpielKernBeenden();
            TonEnde();
            if (_endeGeschrieben)
            {
                return;
            }
            _endeGeschrieben = true;
            var r = RueckgabeJetzt(grund);
            // U5 A3: nur der Weg in den Lernteil kommt an denselben Platz zurueck
            StadtImProzess.Platz = _lernWeg is not null ? _kern?.Spiel?.PlatzJetzt() : null;
            BerichtAbschluss(grund);
            GD.Print("STADT ende grund=" + grund + " pid=" + OS.GetProcessId() + " ms=" + Time.GetTicksMsec() + " " + FigurZeile());
            QueueFree();
            StadtImProzess.Beenden(r);
            return;
        }
        AustauschEnde(grund);
        GodotEnde.Beenden(GetTree());
    }

    /// <summary>Rueckgabe dieser Runde (Weg, Ladezeit, Bilder/s der letzten Messung und die Wuensche an die App).</summary>
    private Rueckgabe RueckgabeJetzt(string grund)
    {
        var e = _laufend.Anzahl > 0 ? _laufend.Fertig("ende") : null;
        return new Rueckgabe(AktuellerWeg(), _d is null ? 0 : _d.GesamtMs + _aufbauMs, e?.BilderJeS ?? 0, e?.Mitte ?? 0, e?.P95 ?? 0, grund)
        {
            LernWeg = _lernWeg,
            UmbauGesehen = _umbau.Gesehen,
            Knoepfe = _anordnenErgebnis,
            Belastung = Lernplattform.Core.Spiel.Probe.Belastung.Letzte,
            FahrplanKnopf = _fahrplanKnopf,
        };
    }

    private bool _endeGeschrieben;

    /// <summary>Rueckgabe (Weg, Ladezeit, Bilder/s der letzten Messung) und ende.txt schreiben; einmal je Runde.</summary>
    private void AustauschEnde(string grund)
    {
        // Phase 2 Welle 1 (GP-44 A3): erst alle Spielschritte schreiben, dann ende.txt (danach liest die App den Spielstand neu)
        SpielKernBeenden();
        // Eine Engine U5 A1: im selben Prozess schreibt die Stadt keine Rueckgabe- und Ende-Datei (Fenster zu = ganze App endet)
        if (_endeGeschrieben || StadtImProzess.Aktiv || AustauschOrdner() is not { } ordner || _messPhase >= 0)
        {
            return;
        }
        _endeGeschrieben = true;
        try
        {
            var r = RueckgabeJetzt(grund);
            Austausch.Schreiben(Path.Combine(ordner, Austausch.RueckgabeDatei), r.Json());
            Austausch.Schreiben(Path.Combine(ordner, Austausch.EndeDatei), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
            GD.Print("AUSTAUSCH ende grund=" + grund);
            BerichtAbschluss(grund);
        }
        catch (Exception f) when (f is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr("AUSTAUSCH ende_fehler " + f.Message);
        }
    }

    private LernWeg? _lernWeg;

    /// <summary>Probezeile: Ort im Spielstand, drinnen (Innenraum) oder draussen, Lage der Figur auf einen Zentimeter.</summary>
    private string FigurZeile() => _kern?.Spiel is not { } s ? "figur=-"
        : string.Create(CultureInfo.InvariantCulture, $"ort={s.Jetzt.Ort} innen={(s.ImInnenraum ? "ja" : "nein")} figur={s.FigurX:0.00},{s.FigurZ:0.00} blick={s.FigurRichtung:0}");

    /// <summary>Diese Stadt lief im selben Prozess wie der Lernteil (auch nachdem ihre Runde beendet ist: nie ein Programmende).</summary>
    private readonly bool _imProzess = StadtImProzess.Aktiv;

    /// <summary>
    /// Eine Engine U5 (Fund GU-110: nach "Zurueck" blieb die Stadt im Speicher, .NET 71 -> 169 -> 371 MB nach 1 bzw. 3 Runden):
    /// statische Ereignisse und Rueckrufe, die auf diese Stadt zeigen, hielten sie nach dem Freigeben fest. Beim Verlassen des
    /// Baums abmelden; frueher endete mit der Stadt der ganze Prozess, darum fiel es nie auf.
    /// </summary>
    private void StatischeAbmelden()
    {
        GodotEnde.VorDemEnde -= TonEnde;
        Input.JoyConnectionChanged -= ControllerVerbindung;
        GodotTeil.TafelModell.Kurzhinweis.Gezeigt -= KurzhinweisZeigen;
        if (_eingabeKnoepfe)
        {
            HudRund.Gezaehlt -= _eingabe.Knopf;
            _eingabeKnoepfe = false;
        }
        if (GodotTeil.TafelModell.Dialog.Anzeige == DialogZeigen)
        {
            GodotTeil.TafelModell.Dialog.Anzeige = null;
        }
    }

    /// <summary>
    /// Phase 2 (Wunsch P2-C, Meldung GP-50): Weg aus der Tafel in den Lernteil. Wie in der App verlaesst der Spieler das Spiel:
    /// alle Spielschritte werden geschrieben, die Rueckgabe nennt den Weg, die App oeffnet ihn nach der Runde.
    /// </summary>
    internal void LernteilOeffnen(LernWeg weg)
    {
        _lernWeg = weg;
        RundeEnde("lernen");
    }

    /// <summary>Die Wege der Tafel in den Lernteil (wie <c>SpielWege</c> der App), fuer die Tafel des Godot-Teils.</summary>
    internal GodotTeil.TafelModell.SpielWege LernWege() =>
        new((fach, thema) => LernteilOeffnen(LernWeg.Karten(fach, thema)), t => LernteilOeffnen(LernWeg.Suchtreffer(t)));

    public override void _Notification(int what)
    {
        if (what == NotificationExitTree)
        {
            StatischeAbmelden();
            return;
        }
        // Phase 2 (Wunsch P2-C, Meldung GP-50): die Zurueck-Taste des Handys schliesst zuerst eine offene Seite der Tafel (wie
        // Escape); erst ohne offene Tafel geht es zurueck in die App. Darum beendet sich Godot nicht selbst (QuitOnGoBack aus).
        if (what == NotificationWMGoBackRequest)
        {
            if (TafelZurueckTaste())
            {
                return;
            }
            // Luecke L4 Teil 2: im Bearbeiten-Modus = „Abbrechen“ (Rueckfrage offen: nur die Rueckfrage zu)
            if (_anordnen is not null)
            {
                AnordnenEingabe(new InputEventKey { Pressed = true, Keycode = Key.Escape });
                return;
            }
            TonEnde();
            RundeEnde("zurueck");
        }
        else if (what == NotificationWMCloseRequest)
        {
            TonEnde();
            AustauschEnde("fenster");
            GodotEnde.Beenden(GetTree());
        }
        else if (what == NotificationApplicationPaused || what == NotificationApplicationResumed)
        {
            // Umstieg Godot (L3): Handy im Hintergrund = Ton aus, zurueck an derselben Stelle weiter (wie OnPause/OnResume der App)
            TonHintergrund(what == NotificationApplicationPaused);
            if (what == NotificationApplicationPaused)
            {
                FingerAlleLos(Eingabemessung.Grund.Fokus); // A 1.67.2 (GU-45al)
            }
        }
        else if (what == NotificationApplicationFocusIn)
        {
            _padFokusWeg = false;
            LeistenPruefen("fokus");   // GU-45cp Frage 1 a: zurueck im Vordergrund (z. B. nach den Benachrichtigungen)
        }
        else if (what == NotificationApplicationFocusOut)
        {
            // Patch 2a (SL 631): ohne Fokus zaehlt der Controller nicht (wie die Tastatur), gehaltene Knoepfe erst nach neuem Druck
            _padFokusWeg = !EingabeOhneLoesung;
            GehTastenLoslassen();
            // A 1.67.2 (GU-45al): auch Finger und Sticks (eine Systemgeste nimmt den Fokus mitten im Druck, ihr Loslassen kommt nie)
            FingerAlleLos(Eingabemessung.Grund.Fokus);
        }
    }
}
