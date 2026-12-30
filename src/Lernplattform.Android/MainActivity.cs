using Android.App;
using Android.Content.PM;
using Avalonia;
using Avalonia.Android;

namespace Lernplattform.Android;

[Activity(
#if PROBE
    Label = "Lernplattform Probe",
#else
    Label = "Fachinformatiker Lernplattform",
#endif
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    // Welle Fehlerpruefung Teil 2 (Weisung P12-345, Sammelliste 426): auch Bildschirm-Aufbau, kleinste Breite, Tastatur und
    // Dichte selbst behandeln. Sonst baut Android die Activity neu (neue Ansicht, die alte haengt noch an statischen Ereignissen),
    // etwa beim Wechsel in den Mehrfenster-Modus, beim Anstecken einer Tastatur oder bei anderer Anzeigegroesse.
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Density)]
public class MainActivity : AvaloniaMainActivity
{
    /// <summary>
    /// Phase 7 W4 (Weisung P7-9 Punkt 2, Wunsch Nico): im Spiel Querformat und Systemleisten aus
    /// (Wischen vom Rand zeigt sie kurz), Bild bis in die Kamera-Aussparung; beim Verlassen wieder die Einstellung des Geraets
    /// (Hochformat, wenn das Handy hochgehalten wird oder das automatische Drehen aus ist).
    /// </summary>
    protected override void OnCreate(global::Android.OS.Bundle? savedInstanceState)
    {
#if UPDATEPROBE
        // Patch A 0.41.1 (Sammelliste 218): Gegenprobe der Emulator-Probe, Start mit "--ez vollbild_gegenprobe true"
        // verhaelt sich wie vor dem Fix (Avalonia erfaehrt nichts vom Wunsch "Systemleisten aus"); vor base.OnCreate,
        // weil MainView dort schon in die Ansicht kommt
        if (Intent?.GetBooleanExtra(UpdateProbe.Gegenprobe, false) == true)
        {
            Lernplattform.Spiel.Vollbild.LeistenUeberAvalonia = false;
        }
#endif
        base.OnCreate(savedInstanceState);
        _dichte = Resources?.Configuration?.DensityDpi ?? 0;
#if UPDATEPROBE
        KonfigProbe.Ansicht = () => global::Lernplattform.Views.MainView.Zuletzt;
        KonfigProbe.OnCreate(this, Intent);
#endif
        SystemwerteEinrichten();
        // Weisung L-46 Frage 2a: kein Vorbauen von Seiten, wenn Android knappen Speicher meldet
        global::Lernplattform.Programm.Vorbauen.AndroidSpeicherKnapp = () =>
        {
            if (GetSystemService(ActivityService) is not ActivityManager verwalter)
            {
                return false;
            }
            using var info = new ActivityManager.MemoryInfo();
            verwalter.GetMemoryInfo(info);
            return info.LowMemory;
        };
        // Phase 1 (GP-31 B): Godot-Teil verfuegbar, wenn die APK die Activity "Spiel" enthaelt
        GodotSpielStart.Einrichten(this);
        GodotSpielStart.Probe(this);
#if PROBE
        // Weisung P8-16 a: Ton-Probe mit SoundFlow (nur Probe-APK)
        Lernplattform.Spiel.TonProbe.Geraet = _tonprobe;
        // A 0.87.0: Testquelle der Inhaltspakete = Cache-Ordner mit dem eingebetteten Probe-Paket (nie der Datenordner)
        PaketProbeEinrichten();
#endif
        // Patch A 0.37.0 (Sammelliste 206): "Programm beenden" schliesst die Aufgabe (auch aus der Liste der letzten Apps)
        // und beendet danach den Prozess, damit der naechste Start ein Kaltstart ist wie am PC
        Lernplattform.Programm.Programmende.Geraet = () => RunOnUiThread(() =>
        {
            FinishAndRemoveTask();
            new global::Android.OS.Handler(global::Android.OS.Looper.MainLooper!).PostDelayed(
                () => global::Android.OS.Process.KillProcess(global::Android.OS.Process.MyPid()), 500);
        });
        // Phase 8 W8 (Nico 3a): "leisten" = Systemleisten aus, im Spiel immer, sonst mit dem Schalter "Vollbild"
        Lernplattform.Spiel.Vollbild.Geraet = (an, leisten) => RunOnUiThread(() =>
        {
            RequestedOrientation = an ? ScreenOrientation.SensorLandscape : ScreenOrientation.Unspecified;
            if (OperatingSystem.IsAndroidVersionAtLeast(28) && Window is { } fenster && fenster.Attributes is { } lage)
            {
                // P7-10 Nachtrag 1: im Spiel bis an den Rand zeichnen, auch neben der Kamera-Aussparung
                // (sonst bleibt im Querformat ein schwarzer Streifen); die Knoepfe haelt die Spielseite
                // im sicheren Bereich (SafeAreaPadding)
                lage.LayoutInDisplayCutoutMode = an
                    ? global::Android.Views.LayoutInDisplayCutoutMode.ShortEdges
                    : global::Android.Views.LayoutInDisplayCutoutMode.Default;
                fenster.Attributes = lage;
            }
            if (OperatingSystem.IsAndroidVersionAtLeast(30) && Window?.InsetsController is { } steuerung)
            {
                if (leisten)
                {
                    // 2 = BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE (Leisten erscheinen beim Wischen vom Rand kurz)
                    steuerung.SystemBarsBehavior = 2;
                    steuerung.Hide(global::Android.Views.WindowInsets.Type.SystemBars());
                }
                else
                {
                    steuerung.Show(global::Android.Views.WindowInsets.Type.SystemBars());
                }
            }
        });
        // Phase 8 W8: Schalter "Vollbild" schon beim Start an
        Lernplattform.Spiel.Vollbild.GeraetAnwenden();
#if UPDATEPROBE
        AltSeiteProbe(Intent);
#endif
#if !PROBE
        UpdateEinrichten();
#endif
    }

#if UPDATEPROBE
    /// <summary>A 1.68.2 (Weisung EE-W49 Punkt 3): Seite fuer die Bildpaare alt | neu im Emulator (nur Probe-APK der CI).</summary>
    private static string? _altSeite;

    /// <summary>
    /// A 1.68.2 (Weisung EE-W49 Punkt 3, werkzeuge/godot/handy_emulator.sh): Start mit <c>--es alt_seite &lt;id&gt;</c> zeigt nach dem
    /// Start die Seite (wie ein Druck in der Navigation, <c>MainView.ZeigeAsync</c>) und meldet "ALTSEITE bereit &lt;id&gt;"; die Probe
    /// macht dann das Bildschirmfoto der alten App. Keine Update-Suche in diesem Start.
    /// </summary>
    private void AltSeiteProbe(global::Android.Content.Intent? intent)
    {
        _altSeite = intent?.GetStringExtra("alt_seite");
        if (string.IsNullOrEmpty(_altSeite))
        {
            return;
        }
        var id = _altSeite;
        _ = Task.Run(async () =>
        {
            for (var i = 0; i < 120 && global::Lernplattform.Views.MainView.Zuletzt is null; i++)
            {
                await Task.Delay(500);
            }
            await Task.Delay(3000);
            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(async () =>
            {
                // Frage "Deine Ausbildung" beim ersten Start schliessen wie die Zurueck-Geste (= Ueberspringen): die neue Probe
                // (SeitenProbe, --seite) zeigt die Seite ohne den Erststart-Dialog, sonst verdeckt er jedes alte Bild (Lauf 52546720390)
                global::Lernplattform.Views.Dialog.AlleSchliessen();
                // A 1.68.3 (EE-W52 Punkt 2): "search:such=<Begriff>" zeigt die Suche mit Treffern (wie SeitenProbe der neuen App),
                // damit die Probe ueber der Ergebnisliste wischen kann
                var teile = id.Split(':', 2);
                var seite = teile[0];
                var begriff = teile.Length > 1 && teile[1].StartsWith("such=", StringComparison.Ordinal) ? teile[1][5..] : null;
                if (global::Lernplattform.Views.MainView.Zuletzt is { } ansicht && seite != global::Lernplattform.Views.Seiten.Dashboard)
                {
                    await ansicht.ZeigeAsync(seite);
                    if (begriff is not null && ansicht.GebauteSeiten.TryGetValue(seite, out var gebaut)
                        && gebaut is global::Lernplattform.Views.SucheSeite suche)
                    {
                        await suche.SuchenAsync(begriff);
                        for (var i = 0; i < 200 && !suche.Fertig; i++)
                        {
                            await Task.Delay(50);
                        }
                        // wie in der neuen App (WischProbe): Bildschirmtastatur schliessen, sonst liegt der Zug auf ihr (Lauf 52752673632)
                        RunOnUiThread(() =>
                        {
                            var imm = GetSystemService(InputMethodService) as global::Android.Views.InputMethods.InputMethodManager;
                            imm?.HideSoftInputFromWindow(Window?.DecorView?.WindowToken, global::Android.Views.InputMethods.HideSoftInputFlags.None);
                        });
                    }
                }
            });
            await Task.Delay(1000);
            // ebenso den Rundgang danach (wie "Ueberspringen"; Lauf 52562718247: "Willkommen" verdeckte die alten Bilder)
            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                global::Lernplattform.Views.Dialog.AlleSchliessen();
                global::Lernplattform.Views.RundgangEbene.Offen?.Ueberspringen();
            });
            await Task.Delay(1500);
            global::Android.Util.Log.Info("ALTSEITE", "ALTSEITE bereit " + id);
        });
    }
#endif

#if PROBE
    private void PaketProbeEinrichten()
    {
        try
        {
            var ordner = System.IO.Path.Combine(CacheDir!.AbsolutePath, "paketquelle");
            System.IO.Directory.CreateDirectory(ordner);
            // A 1.5.0 (Weisung P12-358, Nico 4b): dazu die echten Fachrichtungs-Pakete (seit A 1.30.0 auch FISI) (Laden ohne Netz aus der Probe-APK)
            var gefunden = false;
            foreach (var name in new[] { "probe_testkarte_1.fipaket", "lernen_si_3.fipaket", "lernen_ae_9.fipaket", "lernen_dpa_6.fipaket", "lernen_dv_6.fipaket" })
            {
                using var strom = typeof(MainActivity).Assembly.GetManifestResourceStream(name);
                if (strom is null)
                {
                    continue;
                }
                using var ziel = System.IO.File.Create(System.IO.Path.Combine(ordner, name));
                strom.CopyTo(ziel);
                gefunden = true;
            }
            if (!gefunden)
            {
                return;
            }
            Lernplattform.Core.Pakete.PaketQuelle.ProbeOrdner = ordner;
        }
        catch (System.IO.IOException)
        {
            // ohne Probe-Paket zeigt die Karte "Quelle fehlt"; nie ein Absturz
        }
    }
#endif

#if !PROBE
    private static readonly Lazy<System.Net.Http.HttpClient> Netz = new(() => new System.Net.Http.HttpClient());
    private HandyInstaller? _installer;
    private HandyInstaller.Empfaenger? _empfaenger;

    /// <summary>Aktion des Broadcasts mit dem Ergebnis der Installation (seit A 0.39.0 unveraendert).</summary>
    public const string UpdateAktion = "io.github.papst2142cmd.lernplattform.UPDATE_ERGEBNIS";

    /// <summary>
    /// A 0.39.0 (Weisung P11-40): Update im Programm wie am PC. Die Probe-APK bleibt beim Weg ueber den Browser
    /// (eigene Kennung, die Pruefung des Paketnamens liesse ihr Update ohnehin nie zu).
    /// </summary>
    private void UpdateEinrichten()
    {
        _installer = new HandyInstaller(this, UpdateAktion, "lernplattform.apk", Lernplattform.Programm.UpdateDienst.HandyRueckmeldung,
            e => Lernplattform.Core.Diagnose.Fehlerprotokoll.Schreiben(e));
        var installer = _installer;
        var url = Lernplattform.Core.Update.GithubSuche.NeuesteUrl;
        var fingerabdruck = Lernplattform.Core.Update.HandyPruefung.Fingerabdruck;
#if UPDATEPROBE
        (url, fingerabdruck) = UpdateProbe.Ziel();
#endif
        Lernplattform.Aktualisierung.Aktualisierung.Handy = installer;
        Lernplattform.Aktualisierung.Aktualisierung.Quelle = () => new Lernplattform.Core.Update.HandyQuelle(Netz.Value, installer,
            Lernplattform.Aktualisierung.Aktualisierung.Anzeige, url, fingerabdruck);
        _empfaenger = new HandyInstaller.Empfaenger(this, installer);
        var filter = new global::Android.Content.IntentFilter(installer.Aktion);
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            RegisterReceiver(_empfaenger, filter, global::Android.Content.ReceiverFlags.NotExported);
        }
        else
        {
            RegisterReceiver(_empfaenger, filter);
        }
#if UPDATEPROBE
        if (!KonfigProbe.An && string.IsNullOrEmpty(_altSeite))
        {
            UpdateProbe.Starten(installer);
        }
#endif
    }

    protected override void OnDestroy()
    {
        if (_empfaenger is not null)
        {
            UnregisterReceiver(_empfaenger);
            _empfaenger = null;
        }
        base.OnDestroy();
    }
#endif

    /// <summary>Werte des Systems fuer die App: Bildwiederholrate der Anzeige und Angaben fuer „Gerät und Hardware“.</summary>
    private void SystemwerteEinrichten()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(30) && Display is { } anzeige)
        {
            // Patch A 1.20.1 (Weisung P12-449): Zeitschritt im Takt der Anzeige
            Lernplattform.Spiel.Systemwerte.Bildwiederholrate = anzeige.RefreshRate;
        }
        // Weisung P12-499/P12-506: Hersteller, Modell, Android-Version, Chip, Speicher, Bildschirm und Energie fuer den Block
        // „Gerät und Hardware“ im Problembericht (nie Seriennummer, Geraete- oder Werbe-ID)
        GeraetZusatz.Einrichten(this);
        // A 1.67.0 (GU-46 A5): keine Texturen mehr in der APK der Lernplattform (Spiel nur in Godot)
    }

    private int _dichte;

    /// <summary>
    /// Welle A 1.3.2 (Weisung P12-350, Sammelliste 434): nach einer reinen Dichte-Aenderung (Anzeigegroesse in den Einstellungen)
    /// die neue Skalierung sofort an Avalonia geben, nicht erst beim naechsten Groessenwechsel (<see cref="Dichte"/>).
    /// </summary>
    public override void OnConfigurationChanged(global::Android.Content.Res.Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        _dichte = Dichte.Nachziehen(this, newConfig, _dichte);
#if UPDATEPROBE
        KonfigProbe.Geaendert(newConfig);
#endif
    }

    /// <summary>
    /// Weisung P7-17: vor dem Wechsel in den Hintergrund alle Spielschritte fertig schreiben.
    /// Sammelliste 51 (_lifecycle main.py 5970): offene Eingaben in Klausur und Abschlussprojekt
    /// speichern, auch wenn Avalonia den Wechsel nicht als Deactivated meldet.
    /// </summary>
#if PROBE
    private readonly Tonprobe _tonprobe = new();
#endif

    protected override void OnPause()
    {
        Lernplattform.Core.Spiel.Spielschlange.AlleLeeren();
        Lernplattform.Programm.Zustand.EingabenSpeichern();
        // Phase 8 W8: im Hintergrund still
        Lernplattform.Spiel.TonDienst.Hintergrund(true);
#if PROBE
        _tonprobe.Aufraeumen();
#endif
        base.OnPause();
    }

    protected override void OnResume()
    {
        base.OnResume();
        Lernplattform.Spiel.TonDienst.Hintergrund(false);
#if !PROBE
        // A 0.39.0: Rueckkehr aus der Einstellung "Unbekannte Apps installieren"
        _installer?.Zurueck();
#endif
#if UPDATEPROBE
        UpdateProbe.LeistenMelden(this);
#endif
    }

    protected override void OnStop()
    {
        Lernplattform.Core.Spiel.Spielschlange.AlleLeeren();
        base.OnStop();
    }
}
