using Android.App;
using Android.Content;
using Android.Content.PM;
using Stadtbau.Core;

namespace Stadtbau.Android;

/// <summary>
/// S 0.84.0 (Weisung P12-1008, Werkzeug in Godot auf Android): Start der 3D-Ansicht in Godot als Activity "Ansicht" im Prozess
/// ":ansicht" derselben APK (Vorbild <c>GodotSpielStart</c> der Lernplattform). Nur verfuegbar, wenn die APK sie enthaelt (Bau mit
/// Godot, Godot/Godot.targets); sonst bleibt <see cref="GodotAnsicht.Starter"/> leer und die Wahl ausgegraut. Das Werkzeug wartet, bis
/// das Godot-Werkzeug ende.txt geschrieben hat oder sein Prozess fehlt (Absturz: nie endlos warten), danach liest es das Projekt neu.
/// </summary>
internal static class GodotAnsichtStart
{
    public const string Activity = "io.github.papst2142cmd.stadtbau.ansicht.Ansicht";

    private const string Tag = "STADTBAU_ANSICHT";

    /// <summary>So lange ohne Prozess ":ansicht" = Absturz (gleich <c>SpielWarten.Grenze</c> des Spiels, nicht lockern).</summary>
    internal static readonly TimeSpan Grenze = TimeSpan.FromSeconds(20);

    /// <summary>Nach dem Ende hoechstens so lange warten, bis der Prozess weg ist (wie <c>SpielWarten.NachlaufGrenze</c>).</summary>
    internal static readonly TimeSpan Nachlauf = TimeSpan.FromSeconds(5);

    /// <summary>Weitere Startargumente (nur Emulator-Probe).</summary>
    private static string[] _zusatz = [];

    private static int _probeGestartet;

    public static void Einrichten(Context kontext)
    {
        var app = kontext.ApplicationContext ?? kontext;
        try
        {
            app.PackageManager?.GetActivityInfo(new ComponentName(app, Activity), PackageInfoFlags.Activities);
        }
        catch (PackageManager.NameNotFoundException)
        {
            return;
        }
        GodotAnsicht.Starter = argumente => Starten(app, argumente);
    }

    /// <summary>
    /// Emulator-Probe (CI, werkzeuge/stadtbau/ansicht_emulator.sh), nur mit dem Start-Zusatz <c>--ei ansicht_runden n</c>, sonst ohne
    /// Wirkung; Zeilen "STADTBAU_ANSICHT ..." im Systemprotokoll, Grafikstufe niedrig wie die Emulator-Probe des Spiels:
    /// B1 (Weisung GU-45n) n Runden Werkzeug -> 3D-Fenster (geltende Fassung von Stadt 1, nur ansehen) -> Werkzeug; das Fenster endet je
    /// Runde 8 s nach dem Aufbau der Stadt wie die Zurueck-Taste, in der ersten Runde nach der Rechenprobe.
    /// B2 (<c>--ez ansicht_finger true</c>) eine Runde ueber die Oberflaeche des Werkzeugs: neues Projekt, 3D-Ansicht, Baum mit dem Finger
    /// setzen, „Speichern“, Zurueck-Taste (getippt von aussen); danach steht der Baum im offenen Projekt des Werkzeugs.
    /// </summary>
    public static void Probe(global::Android.App.Activity a)
    {
        var n = a.Intent?.GetIntExtra("ansicht_runden", 0) ?? 0;
        var finger = a.Intent?.GetBooleanExtra("ansicht_finger", false) ?? false;
        if (n <= 0 && !finger)
        {
            return;
        }
        if (Interlocked.Exchange(ref _probeGestartet, 1) == 1)
        {
            global::Android.Util.Log.Info(Tag, "probe_schon_gestartet");
            return;
        }
        if (GodotAnsicht.Starter is not { } starter)
        {
            global::Android.Util.Log.Error(Tag, "probe_ohne_godot");
            return;
        }
        var wurzel = a.FilesDir!.AbsolutePath;
        _ = Task.Run(async () =>
        {
            await Task.Delay(10000).ConfigureAwait(false);
            if (_werkzeug is not { Daten: { } daten } ansicht)
            {
                global::Android.Util.Log.Error(Tag, "probe_fehler Werkzeug ohne Daten");
                return;
            }
            var fassung = daten.Fassung.Nummer.ToString(System.Globalization.CultureInfo.InvariantCulture);
            for (var r = 1; r <= n; r++)
            {
                _zusatz = r == 1 ? ["--ende-nach", "8", "--rechenprobe"] : ["--ende-nach", "8"];
                var uhr = System.Diagnostics.Stopwatch.StartNew();
                var rueck = await starter(["--", "--daten", wurzel, "--fassung", fassung, "--stufe", "niedrig"]).ConfigureAwait(false);
                var pid = global::Android.OS.Process.MyPid();
                global::Android.Util.Log.Info(Tag, $"runde={r} ms={uhr.ElapsedMilliseconds} pid={pid} rueckgabe={rueck} fassung={fassung}");
                await Task.Delay(3000).ConfigureAwait(false);
            }
            if (finger)
            {
                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => FingerAsync(ansicht));
            }
            global::Android.Util.Log.Info(Tag, $"probe_fertig runden={n}");
        });
    }

    private static global::Stadtbau.Oberflaeche.Hauptansicht? _werkzeug;

    /// <summary>Vor dem Aufbau der Oberflaeche: das Werkzeug fuer <see cref="Probe"/> merken (eine Activity, ein Werkzeug).</summary>
    public static void WerkzeugMerken()
    {
        var vorher = StadtbauApp.NachStart;
        StadtbauApp.NachStart = (ansicht, fenster) =>
        {
            _werkzeug = ansicht;
            vorher?.Invoke(ansicht, fenster);
        };
    }

    /// <summary>Nur Fingerprobe: Inhalt der Projektdatei ins Protokoll (vor dem Fenster, gleich danach, nach dem neuen Laden).</summary>
    private static Action<string>? _nachFenster;

    private static async Task FingerAsync(global::Stadtbau.Oberflaeche.Hauptansicht a)
    {
        try
        {
            _zusatz = ["--fingerprobe", "--stufe", "niedrig"];
            a.NeuAnlegen("Fingerprobe", null);
            var vorher = Baeume(a);
            var (pfad, ablage, daten) = (a.Projekt!.Datei, a.Ablage, a.Daten!);
            _nachFenster = wann => global::Android.Util.Log.Info(Tag, "finger_datei " + wann + ": " + GodotAnsicht.DateiKurz(pfad, daten, ablage));
            _nachFenster("vorher");
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            await a.GodotAnsichtAsync();
            var nachher = Baeume(a);
            _nachFenster("neu geladen");
            _nachFenster = null;
            // dieselbe Datei frisch von der Platte gelesen
            var datei = Baeume(Projekt.Oeffnen(a.Projekt!.Datei, a.Daten!, a.Ablage));
            global::Android.Util.Log.Info(Tag, $"finger_ergebnis ms={uhr.ElapsedMilliseconds} baeume_vorher={vorher} baeume_werkzeug={nachher} baeume_datei={datei} meldung={a.StatusText}");
        }
        catch (Exception e)
        {
            global::Android.Util.Log.Error(Tag, "probe_fehler " + e);
        }
    }

    private static int Baeume(global::Stadtbau.Oberflaeche.Hauptansicht a) => Baeume(a.Projekt!);

    private static int Baeume(Projekt p) => AussenBearbeitung.Alle(p.AussenStand).Count(z => z.Stelle.Art == AussenArt.Baum);

    /// <summary>Startet die Activity und wartet auf ihr Ende; 0 = ende.txt geschrieben, 1 = Prozess ohne ende.txt weg (Absturz).</summary>
    private static async Task<int> Starten(Context app, IReadOnlyList<string> argumente)
    {
        var wurzel = GodotAnsicht.DatenAus(argumente) ?? app.FilesDir!.AbsolutePath;
        var ordner = GodotAnsicht.AustauschOrdner(wurzel);
        Directory.CreateDirectory(ordner);
        var ende = Path.Combine(ordner, GodotAnsicht.EndeDatei);
        File.Delete(ende);
        var i = new Intent();
        i.SetClassName(app, Activity);
        i.AddFlags(ActivityFlags.NewTask);
        i.PutExtra("command_line_params", (string[])[.. argumente, GodotAnsicht.AustauschSchalter, ordner, .. _zusatz]);
        app.StartActivity(i);
        // wie GodotSpielStart (GP-85): gezaehlt wird nur Zeit, in der die App prueft (eingefroren zaehlt nicht), und immer erst
        // nach der Frage nach dem Prozess
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var letzte = TimeSpan.Zero;
        var ohne = TimeSpan.Zero;
        while (!File.Exists(ende))
        {
            var jetzt = uhr.Elapsed;
            var schritt = jetzt - letzte;
            letzte = jetzt;
            if (AnsichtLaeuft(app))
            {
                ohne = TimeSpan.Zero;
            }
            else
            {
                ohne += schritt > TimeSpan.FromSeconds(1) ? TimeSpan.Zero : schritt;
                if (ohne >= Grenze)
                {
                    break;
                }
            }
            await Task.Delay(250).ConfigureAwait(false);
        }
        var fertig = File.Exists(ende);
        var nachlauf = System.Diagnostics.Stopwatch.StartNew();
        while (AnsichtLaeuft(app) && nachlauf.Elapsed < Nachlauf)
        {
            await Task.Delay(100).ConfigureAwait(false);
        }
        _nachFenster?.Invoke("nach dem Fenster");
        global::Android.Util.Log.Info(Tag, $"ansicht_weg ende={(fertig ? "ja" : "nein")} nachlauf_ms={nachlauf.ElapsedMilliseconds}");
        return fertig ? 0 : 1;
    }

    private static bool AnsichtLaeuft(Context app) =>
        ((app.GetSystemService(Context.ActivityService) as ActivityManager)?.RunningAppProcesses ?? [])
            .Any(p => p.ProcessName?.EndsWith(":ansicht", StringComparison.Ordinal) == true
                || p.ProcessName?.EndsWith(":phoenix", StringComparison.Ordinal) == true);
}
