using Android.App;
using Android.Content;
using Android.Content.PM;

namespace Lernplattform.Android;

/// <summary>
/// Phase 1 (GP-31 B, Plan GP-14 Abschnitt 2): Start des Godot-Teils als Activity "Spiel" im Prozess ":spiel" derselben APK.
/// Nur verfuegbar, wenn die APK sie enthaelt (Bau mit Godot, Godot/Godot.targets). Wartet, bis der Godot-Teil ende.txt
/// geschrieben hat oder sein Prozess fehlt (Absturz: nie endlos warten). Die App selbst bleibt im Hauptprozess.
/// </summary>
internal static class GodotSpielStart
{
    public const string Activity = "io.github.papst2142cmd.lernplattform.spiel.Spiel";

    /// <summary>Weitere Startargumente (nur Emulator-Probe: <c>--ende-nach</c>).</summary>
    private static string[] Zusatz = [];

    private static int _probeGestartet;

    /// <summary>Nur Emulator-Probe (letzte Runde der Lern-Probe): Systemleisten wie im Spiel (Gegenprobe der Zurueck-Geste).</summary>
    private static bool LeistenAltFuerGegenprobe;

    /// <summary>
    /// Emulator-Probe (CI, Lauf godot_spiel): Start mit <c>--ei godot_runden n</c> spielt n Runden App -> Godot -> App von
    /// selbst (Godot endet je Runde nach 8 s wie "Zurueck"); Zeilen "LPSPIEL runde=..." im Systemprotokoll. Die letzte Runde
    /// ist die Gegenprobe der Leisten-Pruefung (GP-56 Fund 1: Systemleisten bleiben an). Ohne den
    /// Zusatz geschieht nichts.
    /// </summary>
    public static void Probe(Activity a)
    {
        var n = a.Intent?.GetIntExtra("godot_runden", 0) ?? 0;
        // A 1.67.6 (Weisung EE-W8 A3/A4): Emulator-Probe der Lern-Probe wie aus den Optionen (Uebergabe lern_probe)
        var lern = a.Intent?.GetIntExtra("godot_lernprobe", 0) ?? 0;
        if (lern > 0)
        {
            LernProbeRunden(lern);
            return;
        }
        // nur einmal je App-Prozess: wird die MainActivity neu erzeugt (Lauf 48150110545: zwei Probe-Schleifen, "Runden: 4 von 3"),
        // liefe sonst eine zweite Schleife mit
        if (n > 0 && Interlocked.Exchange(ref _probeGestartet, 1) == 1)
        {
            global::Android.Util.Log.Info("LPSPIEL", "probe_schon_gestartet");
            return;
        }
        if (n <= 0 || !Lernplattform.Spiel.Godot.GodotStart.Verfuegbar)
        {
            if (n > 0)
            {
                global::Android.Util.Log.Error("LPSPIEL", "probe_ohne_godot");
            }
            return;
        }
        Zusatz = ["--ende-nach", "8"];
        _ = Task.Run(async () =>
        {
            await Task.Delay(15000).ConfigureAwait(false);
            var daten = Core.Daten.Ablage.Datenordner();
            var version = typeof(GodotSpielStart).Assembly.GetName().Version?.ToString(3) ?? "";
            for (var r = 1; r <= n; r++)
            {
                // GP-56 Fund 1: die letzte Runde (ab 2 Runden) laesst die Systemleisten an (Gegenprobe der Leisten-Pruefung)
                Zusatz = n >= 2 && r == n ? new[] { "--ende-nach", "8", "--leisten-gegenprobe" } : new[] { "--ende-nach", "8" };
                var uhr = System.Diagnostics.Stopwatch.StartNew();
                var u = Lernplattform.Spiel.Godot.GodotFarben.MitRingFarben(new GodotTeil.Uebergabe("niedrig", "2026-12-08", "Handy", version));
                // GP-50 Fund 5: wie der Spiel-Knopf (MainView.GodotSpielAsync) vor jeder Runde Speicher freigeben
                Lernplattform.Spiel.Godot.GodotStart.SpeicherFreigeben();
                global::Android.Util.Log.Info("LPSPIEL", $"speicher_frei runde={r} verwaltet={GC.GetTotalMemory(false) / 1024} KB");
                var rueck = await Lernplattform.Spiel.Godot.GodotStart.Runde(daten, u).ConfigureAwait(false);
                // pid vorab: "::" in einer {}-Luecke liest C# als Formatangabe (Lauf 48078358280: CS0103 'global')
                var pid = global::Android.OS.Process.MyPid();
                global::Android.Util.Log.Info("LPSPIEL", $"runde={r} ms={uhr.ElapsedMilliseconds} pid={pid} rueckgabe={(rueck is null ? "-" : rueck.Json().ReplaceLineEndings(" "))}");
                global::Android.Util.Log.Info("LPSPIEL", "grafikweg " + Lernplattform.Spiel.Godot.GodotStart.BerichtZeile(daten));
                await Task.Delay(3000).ConfigureAwait(false);
            }
            global::Android.Util.Log.Info("LPSPIEL", $"probe_fertig runden={n}");
        });
    }

    /// <summary>
    /// A 1.67.6 (Weisung EE-W8 A3/A4, nur Probe-APK der CI): Start mit <c>--ei godot_lernprobe n</c> oeffnet n-mal die Lern-Probe
    /// wie Optionen &gt; „Probe: Lernen in Godot (Messung)“ (Uebergabe mit der Farbwelt, ohne Zeitgrenze). Beendet wird sie von
    /// aussen (werkzeuge/godot/lernprobe_emulator.sh: Zurueck-Taste, Geste, Knopf, hartes Ende). Je Runde eine Zeile
    /// "LPSPIEL lernprobe_runde=..." mit Dauer, Ende-Datei und der Messzeile der Probe aus godot_start.log.
    /// </summary>
    private static void LernProbeRunden(int n)
    {
        if (Interlocked.Exchange(ref _probeGestartet, 1) == 1 || !Lernplattform.Spiel.Godot.GodotStart.Verfuegbar)
        {
            global::Android.Util.Log.Error("LPSPIEL", "lernprobe_nicht_gestartet");
            return;
        }
        Zusatz = [];
        _ = Task.Run(async () =>
        {
            await Task.Delay(15000).ConfigureAwait(false);
            var daten = Core.Daten.Ablage.Datenordner();
            var version = typeof(GodotSpielStart).Assembly.GetName().Version?.ToString(3) ?? "";
            var farbwelt = string.Join("|", Core.Design.Farbwelt.Hell, Core.Design.Farbwelt.StandardGrundfarbe, Core.Design.Farbwelt.StandardHintergrund);
            for (var r = 1; r <= n; r++)
            {
                // letzte Runde: Gegenprobe der Zurueck-Geste mit den Systemleisten wie im Spiel (A 1.67.4)
                LeistenAltFuerGegenprobe = r == n;
                var uhr = System.Diagnostics.Stopwatch.StartNew();
                var u = Lernplattform.Spiel.Godot.GodotFarben.MitRingFarben(new GodotTeil.Uebergabe("niedrig", "2026-12-08", "Handy", version)) with { LernProbe = farbwelt };
                global::Android.Util.Log.Info("LPSPIEL", $"lernprobe_start runde={r}");
                var (rueck, gestartet) = await Lernplattform.Spiel.Godot.GodotStart.RundeMitStart(daten, u).ConfigureAwait(false);
                var ordner = GodotTeil.Austausch.Ordner(daten);
                var log = GodotTeil.Austausch.Lesen(Path.Combine(ordner, GodotTeil.GodotStartLog.DateiName)) ?? "";
                var zeile = log.Split('\n').LastOrDefault(z => z.StartsWith("Lern-Probe ", StringComparison.Ordinal)) ?? "-";
                global::Android.Util.Log.Info("LPSPIEL", $"lernprobe_runde={r} ms={uhr.ElapsedMilliseconds} gestartet={gestartet} ende={File.Exists(Path.Combine(ordner, GodotTeil.Austausch.EndeDatei))} rueckgabe={(rueck is null ? "-" : "ja")}");
                global::Android.Util.Log.Info("LPSPIEL", $"lernprobe_messzeile runde={r} {zeile}");
                await Task.Delay(3000).ConfigureAwait(false);
            }
            global::Android.Util.Log.Info("LPSPIEL", $"probe_fertig lernprobe={n}");
        });
    }

    public static void Einrichten(Context kontext)
    {
        var app = kontext.ApplicationContext ?? kontext;
        var name = new ComponentName(app, Activity);
        try
        {
            app.PackageManager?.GetActivityInfo(name, PackageInfoFlags.Activities);
        }
        catch (PackageManager.NameNotFoundException)
        {
            return;
        }
        Lernplattform.Spiel.Godot.GodotStart.Starter = ordner => Starten(app, ordner);
        Lernplattform.Spiel.Godot.GodotStart.ProzessEnden = () => ProzessEndenLesen(app);
        // A 1.67.0 (Weisung GU-45 Teil 4): beim Start einmal die Enden des Systems lesen und dauerhaft merken, im Hintergrund mit
        // niedrigem Vorrang (der Start wartet nicht darauf); jeder Fehler nur ins Fehlerprotokoll
        _ = Task.Factory.StartNew(() =>
        {
            System.Threading.Thread.CurrentThread.Priority = System.Threading.ThreadPriority.BelowNormal;
            try
            {
                Lernplattform.Spiel.Godot.GodotStart.ProzessEndenMerken(Core.Daten.Ablage.Datenordner());
            }
            catch (Exception e)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(e);
            }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    /// <summary>
    /// A 1.66.3 (Weisung GU-41 Punkt 1): die Enden der Prozesse dieser App (seit A 1.67.0 alle, die das System noch hat; die App
    /// merkt sie dauerhaft, GodotStart.ProzessEndenMerken) (Hauptprozess, ":spiel", ":phoenix") aus
    /// <c>ActivityManager.GetHistoricalProcessExitReasons</c> (ab Android 11). Nur Grund, Zeit, Status und Speicher; keine
    /// Kennungen. Fuer den Problembericht (<c>GodotStart.ProzessEnden</c>).
    /// </summary>
    private static IReadOnlyList<string> ProzessEndenLesen(Context app)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(30) || app.GetSystemService(Context.ActivityService) is not ActivityManager am)
        {
            return [];
        }
        var zeilen = new List<string>();
        foreach (var e in am.GetHistoricalProcessExitReasons(app.PackageName, 0, 0) ?? [])
        {
            var zeit = DateTimeOffset.FromUnixTimeMilliseconds(e.Timestamp).LocalDateTime;
            zeilen.Add(Lernplattform.Spiel.Godot.GodotStart.ProzessEndeZeile(e.ProcessName ?? "", zeit, e.Reason, e.Status, e.Description, e.Pss, e.Rss));
            // GU-41b: bei Absturz im Programmcode (5) oder Haenger (6) die aufbewahrte Spur (Stelle des Absturzes), hoechstens 512 KB
            if (e.Reason is 5 or 6)
            {
                try
                {
                    using var s = e.TraceInputStream;
                    if (s is not null)
                    {
                        using var ms = new MemoryStream();
                        var puffer = new byte[16384];
                        int n;
                        while (ms.Length < 512 * 1024 && (n = s.Read(puffer, 0, puffer.Length)) > 0)
                        {
                            ms.Write(puffer, 0, n);
                        }
                        foreach (var z in Lernplattform.Spiel.Godot.GodotStart.AbsturzSpur(ms.ToArray()))
                        {
                            zeilen.Add("    Spur: " + z);
                        }
                    }
                }
                catch (Exception ex)
                {
                    zeilen.Add("    Spur: nicht lesbar (" + ex.GetType().Name + ")");
                }
            }
        }
        return zeilen;
    }

    private static async Task Starten(Context app, string ordner)
    {
        var i = new Intent();
        i.SetClassName(app, Activity);
        i.AddFlags(ActivityFlags.NewTask);
        // A 1.67.6 (Weisung EE-W8 A3): Lern-Probe (Uebergabe lern_probe) -> Systemleisten wie in der App (Spiel.java, Zurueck-Geste)
        var lernProbe = GodotTeil.Uebergabe.Lesen(GodotTeil.Austausch.Lesen(Path.Combine(ordner, GodotTeil.Austausch.UebergabeDatei))) is { LernProbe.Length: > 0 };
        string[] wieApp = lernProbe && !LeistenAltFuerGegenprobe ? ["--leisten-wie-app"] : [];
        i.PutExtra("command_line_params", (string[])[GodotTeil.Austausch.Schalter, ordner, .. Zusatz, .. wieApp]);
        app.StartActivity(i);
        var ende = Path.Combine(ordner, GodotTeil.Austausch.EndeDatei);
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var waechter = new GodotTeil.Waechter();
        // bis ende.txt da ist; laeuft 20 s lang kein Prozess ":spiel"/":phoenix" (Absturz), Ende. Lauf 48089091411: der Neustart
        // fuer die Messung brauchte im Emulator 14 s ohne Spielprozess (10 s reichten nicht). GP-85: gezaehlt wird nur Zeit, in der
        // die App prueft (SpielWarten; eingefroren zaehlt nicht), und immer erst nach der Frage nach dem Prozess.
        var warten = new GodotTeil.SpielWarten();
        while (!File.Exists(ende) && !warten.Aufgeben(uhr.Elapsed, SpielLaeuft(app)))
        {
            // GP-36 Punkt 4: Messung haengt (20 s ohne Fortschritt) -> Godot-Teil beenden; GodotStart.Runde startet ihn neu
            if (Lernplattform.Spiel.Godot.GodotStart.WaechterSchritt(waechter, ordner, uhr.Elapsed))
            {
                global::Android.Util.Log.Warn("LPSPIEL", "waechter " + GodotTeil.Waechter.Grund(waechter.HaengenderWeg));
                SpielBeenden(app);
            }
            await Task.Delay(250).ConfigureAwait(false);
        }
        // GP-85: erst zurueck, wenn der Spielprozess weg ist (hoechstens 5 s); sonst landet ein Neustart im sterbenden Prozess
        // (Laeufe 48410686568, 48427372527: "spiel_start" in derselben pid, danach "app died", Runde ohne Rueckgabe)
        var nachlauf = System.Diagnostics.Stopwatch.StartNew();
        while (GodotTeil.SpielWarten.NachlaufWarten(nachlauf.Elapsed, SpielLaeuft(app)))
        {
            await Task.Delay(100).ConfigureAwait(false);
        }
        global::Android.Util.Log.Info("LPSPIEL", $"spiel_weg nachlauf_ms={nachlauf.ElapsedMilliseconds} ohne_prozess_ms={(long)warten.OhneProzess.TotalMilliseconds}");
    }

    private static IEnumerable<ActivityManager.RunningAppProcessInfo> SpielProzesse(Context app) =>
        ((app.GetSystemService(Context.ActivityService) as ActivityManager)?.RunningAppProcesses ?? [])
            .Where(p => p.ProcessName?.EndsWith(":spiel", StringComparison.Ordinal) == true
                // Neustart fuer die Grafikweg-Messung: Godot startet sich ueber ":phoenix" neu (Lauf 48089091411)
                || p.ProcessName?.EndsWith(":phoenix", StringComparison.Ordinal) == true);

    private static bool SpielLaeuft(Context app) => SpielProzesse(app).Any();

    /// <summary>Beendet die Prozesse ":spiel" und ":phoenix" (gleiche App, darum erlaubt).</summary>
    private static void SpielBeenden(Context app)
    {
        foreach (var p in SpielProzesse(app).ToList())
        {
            global::Android.OS.Process.KillProcess(p.Pid);
        }
    }
}
