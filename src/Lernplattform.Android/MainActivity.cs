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
        SystemmessungEinrichten();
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
#if UPDATEPROBE
        // Welle A 0.98.0 (Weisung P12-315, Sammelliste 391): Touch-Probe im Emulator (Start mit "--ez touch_probe true")
        TouchProbe.Starten(Intent);
#endif
#if PROBE
        // Weisung P8-16 a: Ton-Probe mit SoundFlow (nur Probe-APK)
        Lernplattform.Spiel.TonProbe.Geraet = _tonprobe;
        // Weisung P8-52: Leistungsprobe (nur Probe-APK)
        Lernplattform.Spiel.Leistungsprobe.An = true;
        // Welle Nachladen A 0.82.0 (Weisung P12-280): grosse Testkarte (nur Probe-APK, eingebettet)
        Lernplattform.Spiel.Nachladeprobe.Quelle = () =>
        {
            using var strom = typeof(MainActivity).Assembly.GetManifestResourceStream("testkarte_256.fistadt");
            if (strom is null)
            {
                return null;
            }
            using var puffer = new MemoryStream();
            strom.CopyTo(puffer);
            return puffer.ToArray();
        };
        // A 0.87.0: Testquelle der Inhaltspakete = Cache-Ordner mit dem eingebetteten Probe-Paket (nie der Datenordner)
        PaketProbeEinrichten();
        Lernplattform.Spiel.Leistungsprobe.BildschirmAn = an => RunOnUiThread(() =>
        {
            if (an)
            {
                Window?.AddFlags(global::Android.Views.WindowManagerFlags.KeepScreenOn);
            }
            else
            {
                Window?.ClearFlags(global::Android.Views.WindowManagerFlags.KeepScreenOn);
            }
        });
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
            _messung?.Setzen(an);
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
#if !PROBE
        UpdateEinrichten();
#endif
    }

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
        if (!TouchProbe.An && !KonfigProbe.An)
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

    private Systemmessung? _messung;

    /// <summary>
    /// Weisung P7-16: Werte von Android fuer langsame Bilder im Spiel (Speicherbereinigung von Java,
    /// Waermezustand, ausgelassene Takte, Beruehrungen), nur gemessen, solange das Spiel offen ist.
    /// </summary>
    private void SystemmessungEinrichten()
    {
        var power = GetSystemService(PowerService) as global::Android.OS.PowerManager;
        double hertz = 0;
        if (OperatingSystem.IsAndroidVersionAtLeast(30) && Display is { } anzeige)
        {
            hertz = anzeige.RefreshRate;
        }
        int Waerme()
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(29) && power is not null)
            {
                return (int)power.CurrentThermalStatus;
            }
            return -1;
        }
        _messung = new Systemmessung(Waerme, hertz);
        // Welle G1 A 1.43.0 (Weisung P12-566, Nico 1a): Waermestatus fuer die Anpassung der Stadt
        Lernplattform.Spiel.Systemwerte.Waerme = Waerme;
        // Patch A 1.20.1 (Weisung P12-449): Bildbremse und Zeitschritt im Takt der Anzeige
        Lernplattform.Spiel.Systemwerte.Bildwiederholrate = hertz;
        var messung = _messung;
        // global:: nicht in der Interpolation: der Doppelpunkt waere dort der Beginn einer Formatangabe
        var version = global::Android.OS.Build.VERSION.Release;
        var api = (int)global::Android.OS.Build.VERSION.SdkInt;
        Lernplattform.Spiel.Systemwerte.Kopf = () => string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"Android {version} (API {api}), Bildwiederholrate {messung.Hertz:0} Hz");
        Lernplattform.Spiel.Systemwerte.Seit = messung.Seit;
        // Weisung P12-499/P12-506: Hersteller, Modell, Android-Version, Chip, Speicher, Bildschirm und Energie fuer den Block
        // „Gerät und Hardware“ im Problembericht (nie Seriennummer, Geraete- oder Werbe-ID)
        GeraetZusatz.Einrichten(this);
        // Welle G5a (A 1.50.0): Texturen aus den Assets der APK
        HandyTexturen.Einrichten(this);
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

    public override bool DispatchTouchEvent(global::Android.Views.MotionEvent? e)
    {
        var art = e?.ActionMasked;
        if (_messung is { } messung && art == global::Android.Views.MotionEventActions.Down)
        {
            messung.Beruehrungen++;
        }
        if (art is global::Android.Views.MotionEventActions.Down or global::Android.Views.MotionEventActions.Up)
        {
            // Weisung P7-17: Zeitpunkt fuer die Eingabe vor einem langsamen Bild
            Lernplattform.Spiel.Systemwerte.Finger = System.Diagnostics.Stopwatch.GetTimestamp();
        }
        // Patch A 1.20.2 (Weisung P12-451 Punkt 3): wie lange die App selbst den Finger bearbeitet (Avalonia und alle Handler)
        var beginn = System.Diagnostics.Stopwatch.GetTimestamp();
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        var ergebnis = base.DispatchTouchEvent(e);
        var ms = System.Diagnostics.Stopwatch.GetElapsedTime(beginn).TotalMilliseconds;
        if (art is global::Android.Views.MotionEventActions.Down or global::Android.Views.MotionEventActions.Up || ms >= 8)
        {
            Lernplattform.Spiel.Systemwerte.FingerArbeit = (ms, GC.GetAllocatedBytesForCurrentThread() - bytes,
                art == global::Android.Views.MotionEventActions.Down ? "auf" : art == global::Android.Views.MotionEventActions.Up ? "ab" : "bewegt");
        }
        return ergebnis;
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
