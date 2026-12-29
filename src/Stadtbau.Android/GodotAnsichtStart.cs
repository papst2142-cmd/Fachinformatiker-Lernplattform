using Android.App;
using Android.Content;
using Android.Content.PM;
using Stadtbau.Core;

namespace Stadtbau.Android;

/// <summary>
/// S 0.84.0 (Weisung P12-1008, Werkzeug in Godot auf Android): Start der 3D-Ansicht in Godot als Activity "Ansicht" im Prozess
/// ":ansicht" derselben APK (Vorbild <c>GodotSpielStart</c> der Lernplattform). Nur verfuegbar, wenn die APK sie enthaelt (Bau mit
/// Godot, Godot/Godot.targets); sonst bleibt <see cref="GodotAnsicht.Starter"/> leer. Seit Teil T7 ist das Godot-Fenster das ganze
/// Werkzeug (<see cref="Werkzeug"/>); die Start-Activity wartet, bis es ende.txt geschrieben hat oder sein Prozess fehlt (Absturz: nie
/// endlos warten), und beantwortet bis dahin seine Fragen (<see cref="TabletBote"/>).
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
    /// Teil T7: das Werkzeug selbst (das ganze Godot-Fenster, <c>--fenster</c>) starten und bis zu seinem Ende die Fragen des Fensters
    /// beantworten (<see cref="TabletBote"/>); danach <paramref name="ende"/> (die App endet mit dem Fenster).
    /// </summary>
    public static void Werkzeug(global::Android.App.Activity a, Func<string, string[], Task<string[]>> antworten, Action ende)
    {
        if (GodotAnsicht.Starter is not { } starter)
        {
            // nur ein Bau ohne Godot-Teil (Update-Probe der CI); ausgeliefert wird nie ohne
            global::Android.Util.Log.Error(Tag, "werkzeug_ohne_godot");
            return;
        }
        var wurzel = a.FilesDir!.AbsolutePath;
        _antworten = antworten;
        _zusatz = Zusatz(a);
        _ = Task.Run(async () =>
        {
            TabletBote.Aufraeumen(GodotAnsicht.AustauschOrdner(wurzel));
            // EE-W40 (werkzeug android, Lauf 52351188591): _laeuft setzt erst Starten, NACHDEM das Fenster mit seinen Angaben
            // (command_line_params) gestartet ist. Stand es hier davor, kam OnResume -> NachVorn manchmal zuerst und legte das Fenster
            // OHNE Angaben an (ohne --fenster, --austausch, ende.txt); der echte Start ging dann nur noch an das schon offene Fenster.
            _werkzeug = true;
            var rueck = await starter(["--", "--fenster", "--daten", wurzel]).ConfigureAwait(false);
            _werkzeug = false;
            _laeuft = false;
            global::Android.Util.Log.Info(Tag, "werkzeug_ende rueckgabe=" + rueck);
            ende();
        });
    }

    /// <summary>Nur Konfig-Probe (Start-Zusatz konfig_probe, dichte_gegenprobe): an das Fenster weiterreichen.</summary>
    private static string[] Zusatz(global::Android.App.Activity a)
    {
        var z = new List<string>();
        if (a.Intent?.GetBooleanExtra("konfig_probe", false) == true)
        {
            z.Add("--konfigprobe");
        }
        if (a.Intent?.GetBooleanExtra("dichte_gegenprobe", false) == true)
        {
            z.Add("--dichte-gegenprobe");
        }
        return [.. z];
    }

    /// <summary>true = das Fenster des Werkzeugs ist gestartet (erst nach StartActivity mit den Angaben, siehe <see cref="Werkzeug"/>).</summary>
    private static volatile bool _laeuft;

    /// <summary>true = <see cref="Werkzeug"/> wartet auf sein Fenster (nur dann setzt <see cref="Starten"/> <see cref="_laeuft"/>).</summary>
    private static volatile bool _werkzeug;
    private static Func<string, string[], Task<string[]>>? _antworten;

    /// <summary>Ueber das Symbol in die App, waehrend das Fenster laeuft: das Fenster nach vorn (die Start-Activity zeigt nichts).</summary>
    public static void NachVorn(Context kontext)
    {
        if (!_laeuft)
        {
            return;
        }
        var i = new Intent();
        i.SetClassName(kontext.ApplicationContext ?? kontext, Activity);
        i.AddFlags(ActivityFlags.NewTask | ActivityFlags.ReorderToFront);
        kontext.StartActivity(i);
    }

    /// <summary>
    /// Emulator-Probe (CI, werkzeuge/stadtbau/ansicht_emulator.sh), nur mit dem Start-Zusatz <c>--ei ansicht_runden n</c>; true = die
    /// Probe laeuft statt des Werkzeugs. Zeilen "STADTBAU_ANSICHT ..." im Systemprotokoll, Grafikstufe niedrig wie die Emulator-Probe
    /// des Spiels:
    /// B1 (Weisung GU-45n) n Runden App -> 3D-Fenster (geltende Fassung von Stadt 1 laut aktiv.json, nur ansehen) -> App; das Fenster
    /// endet je Runde 8 s nach dem Aufbau der Stadt wie die Zurueck-Taste, in der ersten Runde nach der Rechenprobe.
    /// B2 (<c>--ez ansicht_finger true</c>) eine Aenderung per Finger: das Fenster legt das Projekt „Fingerprobe“ an, Baum mit dem Finger
    /// setzen, „Speichern“, Zurueck-Taste (getippt von aussen); danach liest ein neuer Fenster-Prozess dieselbe Datei frisch
    /// (<c>--baeume-zaehlen</c>). Bis S 0.83.0 legte das alte Fenster der App das Projekt an und las es danach neu.
    /// </summary>
    public static bool Probe(global::Android.App.Activity a)
    {
        var n = a.Intent?.GetIntExtra("ansicht_runden", 0) ?? 0;
        var finger = a.Intent?.GetBooleanExtra("ansicht_finger", false) ?? false;
        if (n <= 0 && !finger)
        {
            return false;
        }
        if (Interlocked.Exchange(ref _probeGestartet, 1) == 1)
        {
            global::Android.Util.Log.Info(Tag, "probe_schon_gestartet");
            return true;
        }
        if (GodotAnsicht.Starter is not { } starter)
        {
            global::Android.Util.Log.Error(Tag, "probe_ohne_godot");
            return true;
        }
        var wurzel = a.FilesDir!.AbsolutePath;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(10000).ConfigureAwait(false);
                var fassung = GeltendeFassung().ToString(System.Globalization.CultureInfo.InvariantCulture);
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
                    await FingerAsync(starter, wurzel).ConfigureAwait(false);
                }
            }
            catch (Exception e)
            {
                global::Android.Util.Log.Error(Tag, "probe_fehler " + e);
            }
            global::Android.Util.Log.Info(Tag, $"probe_fertig runden={n}");
        });
        return true;
    }

    /// <summary>Geltende Fassung von Stadt 1 (aktiv.json, in die App eingebettet wie in das Fenster).</summary>
    private static long GeltendeFassung()
    {
        using var s = typeof(GodotAnsichtStart).Assembly.GetManifestResourceStream("aktiv.json")
            ?? throw new InvalidOperationException("aktiv.json fehlt in der App");
        using var j = System.Text.Json.JsonDocument.Parse(s);
        return j.RootElement.GetProperty("stadt1").GetInt64();
    }

    private static async Task FingerAsync(Func<IReadOnlyList<string>, Task<int>> starter, string wurzel)
    {
        var austausch = GodotAnsicht.AustauschOrdner(wurzel);
        File.Delete(Path.Combine(austausch, "finger.txt"));
        _zusatz = ["--fingerprobe", "--stufe", "niedrig"];
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var rueck = await starter(["--", "--daten", wurzel]).ConfigureAwait(false);
        var ms = uhr.ElapsedMilliseconds;
        // Zeilen des ersten Fensters: Projekt und Baeume beim Anlegen und beim Ende (das Fenster schreibt sie auch ins Protokoll)
        var (vorher, nachher, datei, _) = FingerZeilen(austausch);
        global::Android.Util.Log.Info(Tag, $"finger_runde rueckgabe={rueck} datei={datei}");
        var gelesen = -1;
        if (datei is not null)
        {
            _zusatz = ["--baeume-zaehlen", "--stufe", "niedrig"];
            await starter(["--", "--daten", wurzel, "--projekt", datei]).ConfigureAwait(false);
            gelesen = FingerZeilen(austausch).Gelesen;
        }
        global::Android.Util.Log.Info(Tag, $"finger_ergebnis ms={ms} baeume_vorher={vorher} baeume_werkzeug={nachher} baeume_datei={gelesen}");
        _zusatz = [];
    }

    /// <summary>Was das Fenster der Fingerprobe gemeldet hat (Zeilen aus finger.txt im Austausch-Ordner).</summary>
    private static (int Vorher, int Nachher, string? Datei, int Gelesen) FingerZeilen(string austausch)
    {
        var d = Path.Combine(austausch, "finger.txt");
        var z = File.Exists(d) ? File.ReadAllLines(d) : [];
        int Zahl(string vor) => z.LastOrDefault(l => l.StartsWith(vor, StringComparison.Ordinal)) is { } l
            && int.TryParse(l[vor.Length..].Split(' ')[0], out var x) ? x : -1;
        var datei = z.LastOrDefault(l => l.StartsWith("projekt ", StringComparison.Ordinal))?["projekt ".Length..];
        return (Zahl("vorher "), Zahl("nachher "), datei, Zahl("gelesen "));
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
        // erst jetzt darf NachVorn das Fenster nach vorn holen (vorher legte es ein Fenster ohne Angaben an)
        _laeuft = _werkzeug;
        // wie GodotSpielStart (GP-85): gezaehlt wird nur Zeit, in der die App prueft (eingefroren zaehlt nicht), und immer erst
        // nach der Frage nach dem Prozess
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var letzte = TimeSpan.Zero;
        var ohne = TimeSpan.Zero;
        var antworten = _antworten;
        Task? offen = null;
        var herz = TimeSpan.MinValue;
        while (!File.Exists(ende))
        {
            var jetzt = uhr.Elapsed;
            // Teil T7: Herzschlag jede Sekunde und die Fragen des Fensters; eine lange Antwort (APK laden) haelt den Herzschlag nicht an
            if (antworten is not null)
            {
                if (jetzt - herz >= TimeSpan.FromSeconds(1))
                {
                    herz = jetzt;
                    TabletBote.Lebt(ordner);
                }
                if (offen is null || offen.IsCompleted)
                {
                    offen = Task.Run(() => TabletBote.BeantwortenAsync(ordner, antworten));
                }
            }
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
