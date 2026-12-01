using Android.App;
using Android.Content;
using Android.OS;
using Lernplattform.Core.Diagnose;

namespace Lernplattform.Android;

/// <summary>
/// Weisung P12-506 (Nicos Testbericht S24 Ultra): Rohwerte von Android fuer den Block „Gerät und Hardware“ im Problembericht
/// der Lernplattform und in der Hardware-Datei des Stadtbau-Werkzeugs (Datei ist in beide Android-Projekte eingebunden).
/// Gelesen werden nur: Hersteller, Modell, Android-Version, Chip (SOC_MANUFACTURER, SOC_MODEL, HARDWARE), Speicher des
/// Datenordners (StatFs), Bildschirm (Modus, Dichte, Bildraten, Schriftfaktor), Energiesparmodus, Waermestufe, Akku.
/// Nie Geraetename, Seriennummer, Android-Kennung oder eine andere Kennung. Die Texte baut der Kern (<see cref="Hardware"/>).
/// </summary>
public static class GeraetZusatz
{
    /// <summary>Im OnCreate der Activity aufrufen; die Werte werden erst beim Bericht gelesen (auch im Hintergrund).</summary>
    public static void Einrichten(Activity activity)
    {
        var hersteller = Build.Manufacturer;
        var modell = Build.Model;
        var version = Build.VERSION.Release;
        var api = (int)Build.VERSION.SdkInt;
        var system = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Android {version} (API {api})");
        Hardware.Plattform = () => (hersteller, modell, system);
        Hardware.PlattformZusatz = ordner => Lesen(activity, ordner);
        // Sammelliste 490 T1: kleinste Breite in dp (ab 600 dp ein Tablet, Regel von Android fuer sw600dp)
        Hardware.KleinsteBreiteDp = () => activity.Resources?.Configuration?.SmallestScreenWidthDp;
    }

    private static T? Sicher<T>(Func<T> lesen)
    {
        try
        {
            return lesen();
        }
        catch (Exception)
        {
            // jeder Lesefehler: Wert unbekannt, der Bericht geht trotzdem
            return default;
        }
    }

    private static Hardware.Zusatz Lesen(Activity a, string ordner)
    {
        // Punkt 2: Chip (SOC_* gibt es ab Android 12)
        var prozessor = Sicher(() => Hardware.ProzessorText(
            OperatingSystem.IsAndroidVersionAtLeast(31) ? Build.SocManufacturer : null,
            OperatingSystem.IsAndroidVersionAtLeast(31) ? Build.SocModel : null,
            Build.Hardware));
        // Punkt 3: Speicher des Datenordners
        var (frei, gesamt) = Sicher(() =>
        {
            var statFs = new StatFs(ordner);
            return ((long?)statFs.AvailableBytes, (long?)statFs.TotalBytes);
        });
        return new Hardware.Zusatz(prozessor, frei, gesamt, Sicher(() => Bildschirm(a)), Sicher(() => Energie(a)));
    }

    /// <summary>Punkt 4: Bildpunkte des aktuellen Modus (in der Lage des Geraets), Dichte, Bildraten, Schriftfaktor.</summary>
    private static string Bildschirm(Activity a)
    {
#pragma warning disable CA1422 // DefaultDisplay nur vor Android 11, dort gibt es Activity.Display noch nicht
        var anzeige = OperatingSystem.IsAndroidVersionAtLeast(30) ? a.Display : a.WindowManager?.DefaultDisplay;
#pragma warning restore CA1422
        var modus = anzeige?.GetMode();
        int breite = modus?.PhysicalWidth ?? 0, hoehe = modus?.PhysicalHeight ?? 0;
        var quer = a.Resources?.Configuration?.Orientation == global::Android.Content.Res.Orientation.Landscape;
        if (quer ? breite < hoehe : breite > hoehe)
        {
            (breite, hoehe) = (hoehe, breite);
        }
        double hoechstens = 0;
        foreach (var m in anzeige?.GetSupportedModes() ?? [])
        {
            hoechstens = Math.Max(hoechstens, m.RefreshRate);
        }
        var dpi = (int)(a.Resources?.DisplayMetrics?.DensityDpi ?? 0);
        return Hardware.BildschirmText(breite, hoehe, dpi, anzeige?.RefreshRate ?? 0, hoechstens, a.Resources?.Configuration?.FontScale ?? 0);
    }

    /// <summary>Punkt 6: Energiesparmodus, Waermestufe (ab Android 10), Akkustand und Laden.</summary>
    private static string Energie(Activity a)
    {
        var power = a.GetSystemService(Context.PowerService) as PowerManager;
        var akku = a.GetSystemService(Context.BatteryService) as BatteryManager;
        bool? sparen = power is null ? null : Sicher(() => (bool?)power.IsPowerSaveMode);
        int? waerme = power is null ? null : Sicher(() => OperatingSystem.IsAndroidVersionAtLeast(29) ? (int?)(int)power.CurrentThermalStatus : null);
        int? stand = akku is null ? null : Sicher(() => (int?)akku.GetIntProperty((int)BatteryProperty.Capacity));
        bool? laedt = akku is null ? null : Sicher(() => (bool?)akku.IsCharging);
        return Hardware.EnergieText(sparen, waerme, stand, laedt);
    }
}
