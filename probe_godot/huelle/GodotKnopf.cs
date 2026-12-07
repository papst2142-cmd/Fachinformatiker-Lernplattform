// Huellen-Beweis (Weisung GP-04 Frage 1 = c). Nur im Lauf godot_probe in die Lernplattform-App eingehaengt (Huelle.targets),
// nie in der echten App. Legt im Hauptfenster der Lernplattform einen kleinen Knopf "Spiel (Godot-Probe)" ueber die
// Oberflaeche; er startet Godot als Activity "Spiel" im eigenen Prozess ":spiel". Uebergabe wie in der Wechselprobe:
// uebergabe.json (Auszug, keine echten Lernstand-Daten) hin, rueckgabe.json und ende.txt zurueck. Mit dem Intent-Zusatz
// "godotprobe_auto" (Zahl) laeuft der Wechsel in der CI n-mal von selbst; Zeitmarken im Systemprotokoll unter GPWECHSEL.
using Android.App;
using Android.Content;
using Android.Database;
using Android.OS;
using Android.Views;
using Android.Widget;

namespace Lernplattform.Android.GodotHuelle;

[ContentProvider(["io.github.papst2142cmd.godothuelle.knopf"], Exported = false)]
public sealed class GodotKnopfStart : ContentProvider
{
    public override bool OnCreate()
    {
        if (Context?.ApplicationContext is global::Android.App.Application app)
        {
            app.RegisterActivityLifecycleCallbacks(new GodotKnopf());
            global::Android.Util.Log.Info("GPWECHSEL", $"huelle_start pid={Process.MyPid()}");
        }
        return true;
    }

    public override int Delete(global::Android.Net.Uri uri, string? selection, string[]? selectionArgs) => 0;

    public override string? GetType(global::Android.Net.Uri uri) => null;

    public override global::Android.Net.Uri? Insert(global::Android.Net.Uri uri, ContentValues? values) => null;

    public override ICursor? Query(global::Android.Net.Uri uri, string[]? projection, string? selection, string[]? selectionArgs, string? sortOrder) => null;

    public override int Update(global::Android.Net.Uri uri, ContentValues? values, string? selection, string[]? selectionArgs) => 0;
}

internal sealed class GodotKnopf : Java.Lang.Object, global::Android.App.Application.IActivityLifecycleCallbacks
{
    private const string Tag = "GPWECHSEL";
    private static long _klickMs = -1;
    private static int _auto, _runde;
    private static bool _autoGelesen;
    private static Activity? _aktuell;
    private static readonly Handler Weiter = new(Looper.MainLooper!);

    public void OnActivityCreated(Activity activity, Bundle? savedInstanceState)
    {
    }

    public void OnActivityResumed(Activity activity)
    {
        if (activity.GetType().Name != "MainActivity")
        {
            return;
        }
        _aktuell = activity;
        if (activity.FindViewById(0x6f6b0001) is null)
        {
            var knopf = new Button(activity) { Id = 0x6f6b0001, Text = "Spiel (Godot-Probe)" };
            knopf.Click += (_, _) => SpielStarten(_auto > 0 && _runde < _auto);
            activity.AddContentView(knopf, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent, GravityFlags.Bottom | GravityFlags.End));
        }
        if (!_autoGelesen)
        {
            _autoGelesen = true;
            _auto = activity.Intent?.GetIntExtra("godotprobe_auto", 0) ?? 0;
            global::Android.Util.Log.Info(Tag, $"huelle_menue pid={Process.MyPid()} auto={_auto}");
            if (_auto > 0)
            {
                // Avalonia braucht nach dem Start einen Moment fuer die erste Seite
                Weiter.PostDelayed(() => SpielStarten(true), 15000);
            }
            return;
        }
        if (_klickMs < 0)
        {
            return;
        }
        var jetzt = Java.Lang.JavaSystem.CurrentTimeMillis();
        var rueck = Lesen(activity, "rueckgabe.json");
        var ende = Lesen(activity, "ende.txt").Trim();
        global::Android.Util.Log.Info(Tag, $"menue_zurueck runde={_runde + 1} klick_ms={_klickMs} zurueck_ms={jetzt} ende_ms={(ende.Length == 0 ? "-" : ende)} lernplattform_pid={Process.MyPid()} rueckgabe={(rueck.Length == 0 ? "-" : rueck)}");
        _klickMs = -1;
        _runde++;
        if (_auto > 0 && _runde < _auto)
        {
            Weiter.PostDelayed(() => SpielStarten(true), 3000);
        }
        else if (_auto > 0)
        {
            global::Android.Util.Log.Info(Tag, $"menue_fertig runden={_runde}");
        }
    }

    private static void SpielStarten(bool automatisch)
    {
        var a = _aktuell;
        if (a is null)
        {
            return;
        }
        try
        {
            var ordner = a.FilesDir!.AbsolutePath;
            File.WriteAllText(Path.Combine(ordner, "uebergabe.json.neu"), $"{{\"lernstand\":{{\"punkte\":{1200 + _runde},\"runde\":{_runde}}},\"menue_pid\":{Process.MyPid()},\"quelle\":\"Lernplattform-Huelle\"}}");
            File.Move(Path.Combine(ordner, "uebergabe.json.neu"), Path.Combine(ordner, "uebergabe.json"), true);
            File.Delete(Path.Combine(ordner, "rueckgabe.json"));
            File.Delete(Path.Combine(ordner, "ende.txt"));
        }
        catch (Exception e)
        {
            global::Android.Util.Log.Error(Tag, "uebergabe_fehler " + e.Message);
        }
        var i = new Intent();
        i.SetClassName(a, "com.godot.game.Spiel");
        if (automatisch)
        {
            i.PutExtra("command_line_params", new[] { "--wechselprobe" });
        }
        _klickMs = Java.Lang.JavaSystem.CurrentTimeMillis();
        global::Android.Util.Log.Info(Tag, $"menue_klick ms={_klickMs} lernplattform_pid={Process.MyPid()}");
        a.StartActivity(i);
    }

    private static string Lesen(Activity a, string name)
    {
        try
        {
            var p = Path.Combine(a.FilesDir!.AbsolutePath, name);
            return File.Exists(p) ? File.ReadAllText(p) : "";
        }
        catch (Exception e)
        {
            return "FEHLER " + e.Message;
        }
    }

    public void OnActivityDestroyed(Activity activity)
    {
    }

    public void OnActivityPaused(Activity activity)
    {
    }

    public void OnActivitySaveInstanceState(Activity activity, Bundle outState)
    {
    }

    public void OnActivityStarted(Activity activity)
    {
    }

    public void OnActivityStopped(Activity activity)
    {
    }
}
