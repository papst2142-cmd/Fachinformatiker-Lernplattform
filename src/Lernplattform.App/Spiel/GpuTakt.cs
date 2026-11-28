using System.Globalization;

namespace Lernplattform.Spiel;

/// <summary>
/// Patch A 1.20.4 (Weisung P12-457 Punkt 3): Takt der Grafikkarte laut System, hoechstens einmal je Sekunde gelesen (fuer den
/// Bericht). Android senkt den Takt, wenn die Grafikkarte wenig zu tun hat (z. B. bei 30 Bildern je Sekunde); dann dauert dasselbe
/// 3D-Bild laenger. Gelesen wird nur, was das System ohne besondere Rechte zeigt; sonst -1 (der Bericht nennt dann keinen Takt).
/// Nur Messung.
/// </summary>
internal static class GpuTakt
{
    /// <summary>Bekannte Stellen des Takts (Samsung, Mali, devfreq); Hz, kHz oder MHz werden erkannt.</summary>
    private static readonly string[] Stellen =
    [
        "/sys/kernel/gpu/gpu_clock",
        "/sys/class/misc/mali0/device/clock",
        "/sys/class/misc/mali0/device/cur_freq",
        "/sys/class/devfreq/gpufreq/cur_freq",
    ];

    private static readonly bool Lesbar = OperatingSystem.IsAndroid();

    private static string? _stelle;
    private static bool _gesucht;
    private static double _zuletzt = double.NegativeInfinity;
    private static int _wert = -1;

    /// <summary>Takt in MHz (-1 = nicht lesbar); <paramref name="jetzt"/> in Sekunden, gelesen hoechstens einmal je Sekunde.</summary>
    public static int Jetzt(double jetzt)
    {
        if (!Lesbar || jetzt - _zuletzt < 1)
        {
            return Lesbar ? _wert : -1;
        }
        _zuletzt = jetzt;
        if (!_gesucht)
        {
            _gesucht = true;
            _stelle = Stellen.Concat(Devfreq()).FirstOrDefault(s => Lesen(s) > 0);
        }
        _wert = _stelle is null ? -1 : Lesen(_stelle);
        return _wert;
    }

    /// <summary>Weitere devfreq-Stellen, deren Name nach Grafik klingt (gpu, mali).</summary>
    private static IEnumerable<string> Devfreq()
    {
        try
        {
            return Directory.Exists("/sys/class/devfreq")
                ? Directory.GetDirectories("/sys/class/devfreq")
                    .Where(d => Path.GetFileName(d).Contains("gpu", StringComparison.OrdinalIgnoreCase) || Path.GetFileName(d).Contains("mali", StringComparison.OrdinalIgnoreCase))
                    .Select(d => Path.Combine(d, "cur_freq"))
                    .ToArray()
                : [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>Wert einer Stelle in MHz (Hz ab 10 Mio., kHz ab 10 000), -1 = nicht lesbar.</summary>
    internal static int Lesen(string stelle)
    {
        try
        {
            return Umrechnen(File.ReadAllText(stelle));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return -1;
        }
    }

    /// <summary>Erste Zahl des Texts in MHz (Hz ab 10 Mio., kHz ab 10 000), -1 = keine Zahl.</summary>
    internal static int Umrechnen(string text)
    {
        var ziffern = new string([.. text.SkipWhile(c => !char.IsAsciiDigit(c)).TakeWhile(char.IsAsciiDigit)]);
        if (!long.TryParse(ziffern, NumberStyles.None, CultureInfo.InvariantCulture, out var zahl) || zahl <= 0)
        {
            return -1;
        }
        return zahl >= 10_000_000 ? (int)(zahl / 1_000_000) : zahl >= 10_000 ? (int)(zahl / 1000) : (int)Math.Min(zahl, int.MaxValue);
    }
}
