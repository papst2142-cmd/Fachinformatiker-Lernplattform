#if UPDATEPROBE
using Avalonia.Threading;

namespace Lernplattform.Android;

/// <summary>
/// Welle A 0.98.0 (Weisung P12-315, Sammelliste 391): Touch-Probe im Emulator, NUR in der Probe-APK der CI
/// (<c>-p:UpdateProbe=true</c>, nie ausgeliefert). Start mit <c>--ez touch_probe true</c> (dazu <c>--ez touch_umkehren true</c>
/// fuer den zweiten Start mit „Umsehen links/rechts umkehren“). Das Programm oeffnet das Spiel (<see cref="Lernplattform.Messung.AutoMessung.TouchProbeAsync"/>)
/// und schreibt jede Zeile mit „TOUCHPROBE:“ ins Android-Protokoll; <c>werkzeuge/android/touch_probe.sh</c> setzt die Finger und liest sie.
/// </summary>
internal static class TouchProbe
{
    public const string Schalter = "touch_probe";

    public const string Umkehren = "touch_umkehren";

    /// <summary>Die Probe laeuft in diesem Start (die Update-Probe sucht dann nicht).</summary>
    public static bool An { get; private set; }

    private static void Log(string text) => global::Android.Util.Log.Info("TOUCHPROBE", "TOUCHPROBE: " + text);

    public static void Starten(global::Android.Content.Intent? intent)
    {
        if (intent is null || !intent.GetBooleanExtra(Schalter, false))
        {
            return;
        }
        An = true;
        var umkehren = intent.GetBooleanExtra(Umkehren, false);
        _ = Task.Run(async () =>
        {
            // auf die Ansicht warten (sie entsteht in base.OnCreate, Inhalte laden im Hintergrund)
            for (var i = 0; i < 120 && Lernplattform.Views.MainView.Zuletzt is null; i++)
            {
                await Task.Delay(500);
            }
            await Task.Delay(3000);
            if (Lernplattform.Views.MainView.Zuletzt is not { } ansicht)
            {
                Log("FEHLER keine Ansicht");
                return;
            }
            var probe = Dispatcher.UIThread.InvokeAsync(() => Lernplattform.Messung.AutoMessung.TouchProbeAsync(ansicht, Log, umkehren));
            // Weisung P12-499: Beispiel des Blocks „Gerät und Hardware“ aus dem Emulator (Zeilen HARDWARE, nur Angabe, kein Urteil).
            // A 1.35.0 (P12-506, Befund Lauf 1363): nicht erst nach der Probe (ihre Schleife laeuft 300 s, touch_probe.sh wartet
            // nach BEREIT nur 30 s), sondern sobald das Spiel offen ist (Grafik gesetzt), hoechstens 120 s
            for (var i = 0; i < 240 && Lernplattform.Programm.HardwareDienst.Grafik is null && !probe.IsCompleted; i++)
            {
                await Task.Delay(500);
            }
            // der Bildschirm wird wie beim Oeffnen der Diagnose gemerkt
            await Dispatcher.UIThread.InvokeAsync(() => Lernplattform.Programm.HardwareDienst.BildschirmMerken(ansicht));
            // Weisung P12-506 Punkt 1 (Sammelliste 490 T1: Tablet oder Handy): dazu die Kopfzeile „Gerät:“ des Berichts (Android-Version und Architektur)
            Log("HARDWARE Gerät: " + Lernplattform.Core.Diagnose.Problembericht.GeraetText(Lernplattform.Core.Diagnose.Hardware.GeraetArt(false)));
            foreach (var zeile in Lernplattform.Programm.HardwareDienst.Zeilen())
            {
                Log("HARDWARE " + zeile);
            }
            Log("HARDWARE ENDE");
            await probe;
        });
    }
}
#endif
