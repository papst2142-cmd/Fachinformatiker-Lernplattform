using Godot;
using Lernplattform.Core.Update;

namespace Lernplattform.Programm;

/// <summary>
/// Eine Engine U6 (EE-W33 Frage 1 = a, EE-W34): Geraetezugriffe fuer das Update am Handy in der einen Godot-APK. Gleiche Aufgaben wie
/// <c>Lernplattform.Android.HandyInstaller</c> der App (WLAN, Erlaubnis "Unbekannte Apps installieren", eigenes Paket und
/// Versionscode, Angaben einer APK, Installieren ueber eine PackageInstaller-Sitzung ohne Rueckfrage), hier ueber das Android-Plugin
/// <c>LernUpdate</c> (Java, <c>android_plugin/</c>, beim Export eingebaut). Ergebnis der Installation und Rueckkehr in die App kommen
/// als Signale des Plugins; sie laufen verzoegert im Oberflaechen-Faden (wie <c>RunOnUiThread</c> der App).
/// </summary>
public sealed class HandyGeraet : IHandyGeraet
{
    /// <summary>Name des Plugins (Singleton) im Godot-Programm.</summary>
    public const string PluginName = "LernUpdate";

    private readonly GodotObject _plugin;
    private readonly Action<int, string?> _rueckmeldung;
    private readonly Action<Exception> _fehler;
    private TaskCompletionSource<bool>? _erlaubnis;

    private HandyGeraet(GodotObject plugin, Action<int, string?> rueckmeldung, Action<Exception> fehler)
    {
        _plugin = plugin;
        _rueckmeldung = rueckmeldung;
        _fehler = fehler;
        _plugin.Connect("ergebnis", Callable.From<int, string>((status, meldung) => _rueckmeldung(status, meldung)),
            (uint)GodotObject.ConnectFlags.Deferred);
        _plugin.Connect("zurueck", Callable.From(Zurueck), (uint)GodotObject.ConnectFlags.Deferred);
    }

    /// <summary>Das Geraet, wenn das Plugin da ist (nur in der Android-APK), sonst null.</summary>
    public static HandyGeraet? Holen(Action<int, string?> rueckmeldung, Action<Exception> fehler) =>
        Engine.HasSingleton(PluginName) ? new HandyGeraet(Engine.GetSingleton(PluginName), rueckmeldung, fehler) : null;

    /// <summary>Nach der Rueckkehr aus der Einstellung: neuen Zustand der Erlaubnis melden (wie <c>HandyInstaller.Zurueck</c>).</summary>
    public void Zurueck() => _erlaubnis?.TrySetResult(DarfInstallieren);

    public string LadeOrdner => _plugin.Call("ladeOrdner").AsString();

    public long FreierSpeicher => _plugin.Call("freierSpeicher").AsInt64();

    public bool? ImWlan => _plugin.Call("imWlan").AsInt32() switch { 1 => true, 0 => false, _ => null };

    public bool DarfInstallieren => _plugin.Call("darfInstallieren").AsBool();

    public Task<bool> ErlaubnisHolenAsync()
    {
        if (DarfInstallieren)
        {
            return Task.FromResult(true);
        }
        _erlaubnis = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _plugin.Call("erlaubnisOeffnen");
        return _erlaubnis.Task;
    }

    public string EigenesPaket => _plugin.Call("eigenesPaket").AsString();

    public long EigenerVersionscode => _plugin.Call("eigenerVersionscode").AsInt64();

    public ApkAngaben? ApkLesen(string pfad)
    {
        try
        {
            return Zerlegen(_plugin.Call("apkLesen", pfad).AsString());
        }
        catch (Exception e)
        {
            _fehler(e);
            return null;
        }
    }

    /// <summary>Zeile "paket|versionscode|sha256,sha256" des Plugins; leer oder kaputt = null (Android kann die APK nicht lesen).</summary>
    public static ApkAngaben? Zerlegen(string zeile)
    {
        var teile = zeile.Split('|');
        if (teile.Length != 3 || teile[0].Length == 0 || !long.TryParse(teile[1], System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture, out var code))
        {
            return null;
        }
        return new ApkAngaben(teile[0], code, teile[2].Split(',', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Zeile ins Android-Protokoll (logcat) mit eigener Kennung (Proben der CI).</summary>
    public void Protokoll(string kennung, string text) => _plugin.Call("protokoll", kennung, text);

    public void Installieren(string pfad)
    {
        // wie HandyInstaller: Fehler beim Uebergeben werfen, das Ergebnis der Installation kommt spaeter als Signal "ergebnis"
        var fehler = _plugin.Call("installieren", pfad, true).AsString();
        if (fehler.Length > 0)
        {
            throw new IOException("Installieren: " + fehler);
        }
    }
}
