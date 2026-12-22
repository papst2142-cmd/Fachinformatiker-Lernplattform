using Android.App;
using Android.Content.PM;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Update;
using Stadtbau.Core;
using Stadtbau.Oberflaeche;

namespace Stadtbau.Android;

/// <summary>
/// S 0.84.0 (Teil T7, Plan GU-55: „Android: Start-Activity, klein, reines Android“): Start des Werkzeugs am Tablet. Das ganze Werkzeug
/// ist das Godot-Fenster (Activity „Ansicht“ im Prozess ":ansicht", <see cref="GodotAnsichtStart"/>); diese Activity zeigt nichts
/// Eigenes. Sie bleibt, weil das Symbol auf dem Startbildschirm an ihrem Namen haengt (Klassenname und Namensraum unveraendert) und
/// weil nur sie Android fragen kann: Update-APK laden, pruefen und einspielen, Erlaubnis „Unbekannte Apps installieren“, WLAN,
/// Geraeteangaben fuer „Bericht senden“. Das Fenster fragt sie ueber <see cref="TabletBote"/>. Endet das Fenster, endet die App.
/// Projekte liegen im privaten Ordner der App (<see cref="Werkzeugordner.Standard"/>).
/// </summary>
[Activity(
    Label = "Fachinformatiker Stadtbau",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    // S 0.61.1 (Weisung P12-350, Sammelliste 435): Konfigurationswechsel selbst behandeln (Bildschirm-Aufbau, kleinste Breite, Tastatur,
    // Dichte), sonst baut Android die Activity neu; das Fenster (Ansicht) behandelt sie ebenso (AndroidManifest.Ansicht.xml)
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Density)]
public class MainActivity : Activity
{
    private static readonly Lazy<System.Net.Http.HttpClient> Netz = new(() => new System.Net.Http.HttpClient());
    private Lernplattform.Android.HandyInstaller? _installer;
    private Lernplattform.Android.HandyInstaller.Empfaenger? _empfaenger;
    private UpdateAngebot? _angebot;

    /// <summary>Aktion des Broadcasts mit dem Ergebnis der Installation (eigene des Werkzeugs, nur an dieses Paket).</summary>
    public const string UpdateAktion = "io.github.papst2142cmd.stadtbau.UPDATE_ERGEBNIS";

    private static Werkzeugordner Ordner => StadtbauApp.Ordner;

    private static string Austausch => GodotAnsicht.AustauschOrdner(Ordner.Wurzel);

    protected override void OnCreate(global::Android.OS.Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        // S 0.70.0 (Nico P12-504, Antwort 3a) und P12-506: Hersteller, Modell, Android-Version, Chip, Speicher, Bildschirm und Energie
        // fuer „Gerät und Hardware“ (nie Seriennummer, Geraete- oder Werbe-ID); das Fenster fragt sie ueber TabletBote.Hardware
        Lernplattform.Android.GeraetZusatz.Einrichten(this);
        UpdateEinrichten();
        GodotAnsichtStart.Einrichten(this);
        // Emulator-Probe (nur mit Start-Zusatz ansicht_runden / ansicht_finger): statt des Werkzeugs die Runden der Probe
        if (GodotAnsichtStart.Probe(this))
        {
            return;
        }
#if UPDATEPROBE
        // die Update-Probe der CI (Bau ohne Godot-Teil) sucht und aktualisiert selbst, ohne Fenster
        UpdateProbe.Starten(_installer!);
#else
        GodotAnsichtStart.Werkzeug(this, Antworten, () => RunOnUiThread(Beenden));
#endif
    }

    /// <summary>Das Fenster ist zu: Aufgabe schliessen (auch aus der Liste der letzten Apps) und den Prozess beenden (Patch S 0.5.1,
    /// Weisung P12-35, wie „Programm beenden“ der Lernplattform).</summary>
    private void Beenden()
    {
        FinishAndRemoveTask();
        new global::Android.OS.Handler(global::Android.OS.Looper.MainLooper!).PostDelayed(
            () => global::Android.OS.Process.KillProcess(global::Android.OS.Process.MyPid()), 500);
    }

    /// <summary>Antworten auf die Fragen des Fensters (<see cref="TabletBote"/>).</summary>
    private async Task<string[]> Antworten(string was, string[] angaben)
    {
        var installer = _installer!;
        switch (was)
        {
            case TabletBote.Suchen:
                var e = await UpdateSuche.SuchenAsync(TabletUpdate.SuchenAsync).ConfigureAwait(false);
                _angebot = e.Angebot;
                return [.. TabletBote.ErgebnisZeilen(e), installer.ImWlan is { } w ? (w ? "ja" : "nein") : "", installer.DarfInstallieren ? "ja" : "nein"];
            case TabletBote.ErlaubnisHolen:
                Updateprotokoll.Schreiben("Erlaubnis „Unbekannte Apps installieren“ fehlt, Erklärung gezeigt.", Ordner.Wurzel);
                var erlaubt = await installer.ErlaubnisHolenAsync().ConfigureAwait(false);
                Updateprotokoll.Schreiben(erlaubt ? "Erlaubnis erteilt." : "Erlaubnis nicht erteilt.", Ordner.Wurzel);
                return [erlaubt ? "ja" : "nein"];
            case TabletBote.Einspielen:
                if (_angebot is not { } angebot)
                {
                    return ["nein", "Erst nach Updates suchen."];
                }
                var problem = await TabletUpdate.UebergebenAsync(TabletUpdate.Quelle!(), angebot, text => Ordner.Fehler("Update: " + text)).ConfigureAwait(false);
                return problem is null ? ["ok"] : ["nein", problem];
            case TabletBote.Hardware:
                return TabletBote.HardwareZeilen(Hardware.Plattform?.Invoke() ?? (null, null, null), Hardware.KleinsteBreiteDp?.Invoke(),
                    Hardware.PlattformZusatz?.Invoke(Ordner.Wurzel) ?? new Hardware.Zusatz());
            default:
                return ["fehler", "unbekannte Frage " + was];
        }
    }

    /// <summary>
    /// S 0.6.0 (Weisung P12-42 Punkt 2): das Werkzeug aktualisiert sich am Tablet selbst, nur aus Releases der Linie vS (HandyQuelle mit
    /// Linie Stadtbau), gleiche Pruefungen wie die Lernplattform (TabletUpdate). Die Fenster dazu zeigt seit S 0.84.0 das Godot-Fenster.
    /// </summary>
    private void UpdateEinrichten()
    {
        var ordner = Ordner;
        _installer = new Lernplattform.Android.HandyInstaller(this, UpdateAktion, "stadtbau.apk", Rueckmeldung,
            e => ordner.Fehler("Update: " + e.GetType().Name + ": " + e.Message));
        var installer = _installer;
        var url = GithubSuche.ListeUrl;
        var fingerabdruck = HandyPruefung.Fingerabdruck;
#if UPDATEPROBE
        (url, fingerabdruck) = UpdateProbe.Ziel();
#endif
        TabletUpdate.Geraet = installer;
        TabletUpdate.Quelle = () => TabletAktualisierung.Quelle(Netz.Value, installer, ordner.Wurzel, url, fingerabdruck);
        _empfaenger = new Lernplattform.Android.HandyInstaller.Empfaenger(this, installer);
        var filter = new global::Android.Content.IntentFilter(installer.Aktion);
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            RegisterReceiver(_empfaenger, filter, global::Android.Content.ReceiverFlags.NotExported);
        }
        else
        {
            RegisterReceiver(_empfaenger, filter);
        }
    }

    /// <summary>Rueckmeldung von Android zur Installation: Zeile in update.log, bei einem Fehler das Fenster mit „Zur Download-Seite“
    /// (im Godot-Fenster, als Meldung ueber <see cref="TabletBote.Melden"/>).</summary>
    private void Rueckmeldung(int status, string? meldung)
    {
        try
        {
            var text = TabletAktualisierung.Rueckmeldung(status, meldung, _angebot?.Groesse ?? 0, _installer!.LadeOrdner, Ordner.Wurzel);
            if (text is not null)
            {
                TabletBote.Melden(Austausch, text, _angebot?.Seite ?? "");
            }
        }
        catch (Exception e)
        {
            Ordner.Fehler("Update: " + e);
        }
    }

    protected override void OnResume()
    {
        base.OnResume();
        // Rueckkehr aus der Einstellung "Unbekannte Apps installieren"
        _installer?.Zurueck();
        // ueber das Symbol zurueck in die App, waehrend das Fenster laeuft: das Fenster nach vorn (diese Activity zeigt nichts)
        GodotAnsichtStart.NachVorn(this);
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
}
