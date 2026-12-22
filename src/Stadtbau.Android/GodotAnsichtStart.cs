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

    /// <summary>Weitere Startargumente (nur Emulator-Probe: <c>--ende-nach</c>).</summary>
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
    /// Emulator-Probe (CI): Start mit <c>--ei ansicht_runden n</c> oeffnet n-mal Werkzeug -> Godot-Werkzeug (Stadt 1, Fassung 0, nur
    /// ansehen, Grafikstufe niedrig wie die Emulator-Probe des Spiels) -> Werkzeug; das Godot-Werkzeug endet je Runde 8 s nach dem Aufbau der Stadt wie die Zurueck-Taste. Zeilen
    /// "STADTBAU_ANSICHT runde=..." im Systemprotokoll (werkzeuge/stadtbau/ansicht_emulator.sh). Ohne den Zusatz geschieht nichts.
    /// </summary>
    public static void Probe(global::Android.App.Activity a)
    {
        var n = a.Intent?.GetIntExtra("ansicht_runden", 0) ?? 0;
        if (n <= 0)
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
        _zusatz = ["--ende-nach", "8"];
        var wurzel = a.FilesDir!.AbsolutePath;
        _ = Task.Run(async () =>
        {
            await Task.Delay(10000).ConfigureAwait(false);
            for (var r = 1; r <= n; r++)
            {
                var uhr = System.Diagnostics.Stopwatch.StartNew();
                var rueck = await starter(["--", "--daten", wurzel, "--fassung", "0", "--stufe", "niedrig"]).ConfigureAwait(false);
                var pid = global::Android.OS.Process.MyPid();
                global::Android.Util.Log.Info(Tag, $"runde={r} ms={uhr.ElapsedMilliseconds} pid={pid} rueckgabe={rueck}");
                await Task.Delay(3000).ConfigureAwait(false);
            }
            global::Android.Util.Log.Info(Tag, $"probe_fertig runden={n}");
        });
    }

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
        global::Android.Util.Log.Info(Tag, $"ansicht_weg ende={(fertig ? "ja" : "nein")} nachlauf_ms={nachlauf.ElapsedMilliseconds}");
        return fertig ? 0 : 1;
    }

    private static bool AnsichtLaeuft(Context app) =>
        ((app.GetSystemService(Context.ActivityService) as ActivityManager)?.RunningAppProcesses ?? [])
            .Any(p => p.ProcessName?.EndsWith(":ansicht", StringComparison.Ordinal) == true
                || p.ProcessName?.EndsWith(":phoenix", StringComparison.Ordinal) == true);
}
