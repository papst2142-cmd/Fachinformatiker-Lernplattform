using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Lernplattform.Core.Dashboard;

namespace Lernplattform.Core.Diagnose;

/// <summary>
/// Weisung P12-499 (Nico 30.11.2026, Sammelliste 487): Block „Gerät und Hardware“ im Problembericht, damit man ohne Rueckfrage
/// sieht, welches Geraet es ist und wie gut das Programm dort laeuft. Der Block steht unter dem bisherigen Kopf (wie die
/// Ton-Zeile), der Kopf selbst bleibt wie die Sollwerte G38/G10. Was das System nicht hergibt, heisst „unbekannt“; kein
/// Lesefehler bricht den Bericht ab.
/// Datenschutz (fest, A3): nie Rechnername, Benutzername, Seriennummer, IMEI, Werbe- oder Geraete-ID, MAC- oder IP-Adresse,
/// Konten. Gelesen werden nur Hersteller/Modell, Prozessor, Speicher und Grafik (nie der Rechnername); <see cref="Sauber"/> entfernt zusaetzlich
/// den Benutzernamen sowie alles, was wie eine MAC-, IP-Adresse oder IMEI aussieht.
/// </summary>
public static partial class Hardware
{
    public const string Titel = "--- Gerät und Hardware ---";
    public const string Unbekannt = "unbekannt";
    public const string Entfernt = "<entfernt>";

    /// <summary>Angaben des Geraets; null = unbekannt. Texte, die nur die Oberflaeche kennt (Grafik, Bildschirm, Spiel), setzt die App.</summary>
    public sealed record Angaben(
        string? Hersteller, string? Modell, string? System, string? Prozessor, int? Kerne, int? Threads, string? Architektur,
        long? RamGesamt, long? RamFrei, long? PlatteFrei, string? Grafik, string? Bildschirm, string? Leistung, string? Spiel,
        long? PlatteGesamt = null, string? Takt = null, string? Energie = null);

    /// <summary>Die Zeilen des Blocks (mit Leerzeile davor), schon gesaeubert.</summary>
    public static List<string> Zeilen(Angaben a, IEnumerable<string>? verboten = null)
    {
        static string W(string? s) => string.IsNullOrWhiteSpace(s) ? Unbekannt : s.Trim();
        var modell = a.Hersteller is null && a.Modell is null ? Unbekannt : string.Join(" ", new[] { a.Hersteller, a.Modell }.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t!.Trim()));
        var kerne = (a.Kerne is { } k ? k.ToString(CultureInfo.InvariantCulture) + " Kerne" : "Kerne " + Unbekannt)
            + ", " + (a.Threads is { } t ? t.ToString(CultureInfo.InvariantCulture) + " Threads" : "Threads " + Unbekannt);
        var zeilen = new List<string>
        {
            "",
            Titel,
            "Hersteller und Modell: " + modell,
            "System: " + W(a.System),
            "Prozessor: " + W(a.Prozessor) + " · " + kerne + " · " + W(a.Architektur)
                + (string.IsNullOrWhiteSpace(a.Takt) ? "" : " · höchster Takt " + a.Takt.Trim()),
            "Arbeitsspeicher: " + Groesse(a.RamGesamt) + " gesamt, " + Groesse(a.RamFrei) + " frei",
            "Freier Speicher im Datenordner: " + Groesse(a.PlatteFrei) + (a.PlatteFrei is > 0 && a.PlatteGesamt is > 0 ? " von " + Groesse(a.PlatteGesamt) : ""),
            "Grafik: " + W(a.Grafik),
            "Bildschirm: " + W(a.Bildschirm),
            "Energie: " + W(a.Energie),
            "Einstellungen: " + W(a.Leistung),
            "Spiel: " + W(a.Spiel),
        };
        var liste = verboten?.ToList() ?? Verboten();
        return [.. zeilen.Select(z => Sauber(z, liste))];
    }

    /// <summary>Bytes als GB mit einer Nachkommastelle (Komma), unbekannt bei null.</summary>
    public static string Groesse(long? bytes) => bytes is { } b && b > 0
        ? Zahltext.Komma(b / 1024.0 / 1024.0 / 1024.0, 1) + " GB" : Unbekannt;

    /// <summary>
    /// Benutzername dieses Geraets (Texte unter 3 Zeichen zaehlen nicht, sie kaemen in normalen Woertern vor). Den Rechnernamen
    /// liest kein Programmteil (Sammelliste 24, <c>GeraetetexteTests.Geraet_OhneRechnername_AusnahmeVonPython</c>); keine der
    /// gelesenen Quellen (Hersteller/Modell, Prozessor, Speicher, Systembeschreibung) enthaelt ihn.
    /// </summary>
    public static List<string> Verboten()
    {
        try
        {
            return Verboten(Environment.UserName, Systemwoerter());
        }
        catch (Exception e) when (e is InvalidOperationException or PlatformNotSupportedException)
        {
            return [];
        }
    }

    /// <summary>
    /// Sammelliste 490 L1 (Bazzite: die ganze Zeile „System“ stand als „&lt;entfernt&gt;“ da, weil der Benutzername gleich dem Namen
    /// der Distribution ist): ein Benutzername, der ein Wort des Systems ist (ID, NAME, VARIANT_ID aus /etc/os-release), gilt
    /// nicht als persoenlich; jeder andere Benutzername ab 3 Zeichen wird weiter entfernt.
    /// </summary>
    public static List<string> Verboten(string? benutzer, IEnumerable<string> systemwoerter)
    {
        var s = (benutzer ?? "").Trim();
        if (s.Length < 3 || systemwoerter.Any(w => w.Trim().Equals(s, StringComparison.OrdinalIgnoreCase)))
        {
            return [];
        }
        return [s];
    }

    /// <summary>Woerter des Systems (nur Linux: ID, NAME, VARIANT_ID und PRETTY_NAME aus /etc/os-release, je Wort).</summary>
    private static List<string> Systemwoerter()
    {
        if (!OperatingSystem.IsLinux() || OperatingSystem.IsAndroid())
        {
            return [];
        }
        var text = Sicher(() => File.ReadAllText("/etc/os-release"), "");
        return [.. new[] { "ID", "NAME", "VARIANT_ID", "PRETTY_NAME" }.Select(k => OsReleaseWert(text, k))
            .Where(w => w is not null).SelectMany(w => w!.Split([' ', '-', '(', ')'], StringSplitOptions.RemoveEmptyEntries))];
    }

    [GeneratedRegex(@"\b[0-9A-Fa-f]{2}(?:[:-][0-9A-Fa-f]{2}){5}\b")]
    private static partial Regex MacAdresse();

    [GeneratedRegex(@"\b(?:\d{1,3}\.){3}\d{1,3}\b")]
    private static partial Regex IpV4();

    [GeneratedRegex(@"\b(?:[0-9A-Fa-f]{1,4}:){3,7}[0-9A-Fa-f]{1,4}\b")]
    private static partial Regex IpV6();

    [GeneratedRegex(@"\b\d{14,17}\b")]
    private static partial Regex LangeNummer();

    /// <summary>Entfernt verbotene Namen (ohne Gross/klein) und alles, was wie MAC-, IP-Adresse oder IMEI/Seriennummer aussieht.</summary>
    public static string Sauber(string text, IEnumerable<string> verboten)
    {
        foreach (var v in verboten.Where(v => v.Length >= 3))
        {
            text = text.Replace(v, Entfernt, StringComparison.OrdinalIgnoreCase);
        }
        text = MacAdresse().Replace(text, Entfernt);
        text = IpV4().Replace(text, Entfernt);
        text = IpV6().Replace(text, Entfernt);
        return LangeNummer().Replace(text, Entfernt);
    }

    // -- Sammeln (nur lesen, ohne Adminrechte) ----------------------------------------------------------------------------

    /// <summary>Android: Hersteller und Modell aus Build (von der App gesetzt), sonst null.</summary>
    public static Func<(string? Hersteller, string? Modell, string? System)>? Plattform { get; set; }

    /// <summary>
    /// Weisung P12-506 (Nicos Testbericht S24 Ultra): was nur Android selbst hergibt (Chip aus Build, Speicher ueber StatFs,
    /// Bildschirm ueber Display, Energie ueber PowerManager und BatteryManager), schon als Text oder Zahl; null = unbekannt.
    /// </summary>
    public sealed record Zusatz(string? Prozessor = null, long? PlatteFrei = null, long? PlatteGesamt = null, string? Bildschirm = null,
        string? Energie = null);

    /// <summary>Android: Zusatz-Angaben (Argument = Datenordner), von der App gesetzt; sonst null.</summary>
    public static Func<string, Zusatz>? PlattformZusatz { get; set; }

    /// <summary>
    /// Weisung P12-506 Punkt 5: Grafik-Zeile, solange das Spiel in dieser Sitzung nicht offen war: die letzte bekannte Grafik
    /// aus spiel_bilder.log (Datenordner) mit dem Hinweis „aus früherer Sitzung“, sonst <paramref name="ohne"/>.
    /// </summary>
    public static string GrafikOderFrueher(string? diesmal, string datenordner, string ohne)
    {
        if (!string.IsNullOrWhiteSpace(diesmal))
        {
            return diesmal;
        }
        var frueher = Sicher(() => LetzteGrafik(Datei(Path.Combine(datenordner, Spiel.Probe.BildZeiten.DateiName))), null);
        return frueher ?? ohne;
    }

    /// <summary>Angaben dieses Geraets; Grafik, Bildschirm, Leistung und Spiel kommen von der App.</summary>
    public static Angaben Sammeln(string datenordner, string? grafik, string? bildschirm, string? leistung, string? spiel)
    {
        var (hersteller, modell) = Sicher(HerstellerModell, (null, null));
        if (!OperatingSystem.IsAndroid() && (IstPlatzhalter(hersteller) || IstPlatzhalter(modell)))
        {
            // Sammelliste 490 W5: Platzhalter des Mainboard-Herstellers → Hersteller und Produkt des Mainboards
            var (boardHersteller, boardProdukt) = Sicher(Mainboard, (null, null));
            (hersteller, modell) = HerstellerModellWaehlen(hersteller, modell, boardHersteller, boardProdukt);
        }
        string? system = null;
        if (Plattform?.Invoke() is { } p)
        {
            hersteller = p.Hersteller ?? hersteller;
            modell = p.Modell ?? modell;
            system = p.System;
        }
        // Sammelliste 490 W4: unter Windows „Windows 11 (Build 26300)“ wie die Kopfzeile (statt „Microsoft Windows 10.0.26300“)
        system ??= OperatingSystem.IsWindows() ? Sicher(() => WindowsSystemText(Environment.OSVersion.Version), null) : null;
        // Sammelliste 490 L1: unter Linux Distribution und Kern („Bazzite (Kernel 6.17.7)“), statt nur des Namens aus .NET
        system ??= OperatingSystem.IsLinux() && !OperatingSystem.IsAndroid()
            ? Sicher(() => LinuxSystemText(Distribution(), Datei("/proc/sys/kernel/osrelease")), null) : null;
        system ??= Sicher(() => RuntimeInformation.OSDescription, null);
        if (!OperatingSystem.IsAndroid() && Sicher(() => Virtuell(hersteller, modell), false))
        {
            // Sammelliste 490 L6 (P12-514): eine virtuelle Maschine als solche kennzeichnen
            modell = (modell is null ? "" : modell + " ") + VirtuellZusatz;
        }
        var (prozessor, kerne) = Sicher(Prozessor, (null, null));
        if (OperatingSystem.IsWindows())
        {
            // Sammelliste 490 W1: physische Kerne (GetLogicalProcessorInformationEx, ohne WMI)
            kerne ??= Sicher(KerneWindows, null);
        }
        var (gesamt, frei) = Sicher(Speicher, (null, null));
        var (platteFrei, platteGesamt) = Sicher(() => Platte(datenordner), (null, null));
        string? takt = null;
        // Android: Energie kommt ueber den Zusatz; am PC Sammelliste 490 W3 (Netz/Akku und Energiesparmodus)
        var energie = OperatingSystem.IsAndroid() ? null : Sicher(EnergieHier, null);
        if (OperatingSystem.IsAndroid())
        {
            // Android: Kerne und hoechster Takt je Kern aus /sys (cpuinfo nennt dort weder Kerne noch Namen)
            var (sysKerne, sysTakt) = Sicher(() => KerneAusSys(SysCpu), (null, null));
            kerne ??= sysKerne;
            takt = sysTakt;
        }
        var angaben = new Angaben(hersteller, modell, system, prozessor, kerne, Environment.ProcessorCount,
            RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant(), gesamt, frei, platteFrei,
            grafik, bildschirm, leistung, spiel, platteGesamt, takt, energie);
        return PlattformZusatz is { } zusatzLesen && Sicher(() => zusatzLesen(datenordner), null) is { } z ? MitZusatz(angaben, z) : angaben;
    }

    /// <summary>Weisung P12-506: die Werte von Android gehen vor; was Android nicht hergibt (null), bleibt wie gesammelt.</summary>
    public static Angaben MitZusatz(Angaben a, Zusatz z) => a with
    {
        Prozessor = z.Prozessor ?? a.Prozessor,
        PlatteFrei = z.PlatteFrei ?? a.PlatteFrei,
        PlatteGesamt = z.PlatteFrei is null ? a.PlatteGesamt : z.PlatteGesamt,
        Bildschirm = z.Bildschirm ?? a.Bildschirm,
        Energie = z.Energie ?? a.Energie,
    };

    /// <summary>Ordner der Prozessoren unter Linux/Android.</summary>
    public const string SysCpu = "/sys/devices/system/cpu";

    private static T Sicher<T>(Func<T> lesen, T vorgabe)
    {
        try
        {
            return lesen();
        }
        catch (Exception)
        {
            // jede Art von Lesefehler: der Bericht geht trotzdem (Wert unbekannt)
            return vorgabe;
        }
    }

    private static string? Datei(string pfad)
    {
        if (!File.Exists(pfad))
        {
            return null;
        }
        var s = File.ReadAllText(pfad).Trim();
        return s.Length == 0 ? null : s;
    }

    private static (string?, string?) HerstellerModell()
    {
        if (OperatingSystem.IsLinux())
        {
            // nur Hersteller und Name des Geraets (fuer alle lesbar); Seriennummern liegen daneben und werden nie gelesen
            return (Datei("/sys/class/dmi/id/sys_vendor"), Datei("/sys/class/dmi/id/product_name"));
        }
        if (OperatingSystem.IsWindows())
        {
            using var bios = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS");
            return (bios?.GetValue("SystemManufacturer") as string, bios?.GetValue("SystemProductName") as string);
        }
        if (OperatingSystem.IsMacOS())
        {
            return ("Apple", Sysctl("hw.model"));
        }
        return (null, null);
    }

    private static (string?, int?) Prozessor()
    {
        if (OperatingSystem.IsLinux() || OperatingSystem.IsAndroid())
        {
            var zeilen = File.ReadAllLines("/proc/cpuinfo");
            string? Wert(string name) => zeilen.Where(z => z.StartsWith(name, StringComparison.Ordinal) && z.Contains(':', StringComparison.Ordinal))
                .Select(z => z[(z.IndexOf(':', StringComparison.Ordinal) + 1)..].Trim()).FirstOrDefault(z => z.Length > 0);
            var name = Wert("model name") ?? Wert("Hardware") ?? Wert("Processor");
            int? kerne = int.TryParse(Wert("cpu cores"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var k) ? k : null;
            return (name, kerne);
        }
        if (OperatingSystem.IsWindows())
        {
            using var cpu = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            return ((cpu?.GetValue("ProcessorNameString") as string)?.Trim(), null);
        }
        if (OperatingSystem.IsMacOS())
        {
            return (Sysctl("machdep.cpu.brand_string"), int.TryParse(Sysctl("hw.physicalcpu"), CultureInfo.InvariantCulture, out var k) ? k : null);
        }
        return (null, null);
    }

    private static (long?, long?) Speicher()
    {
        if (OperatingSystem.IsLinux() || OperatingSystem.IsAndroid())
        {
            long? Kb(string name) => File.ReadLines("/proc/meminfo").Where(z => z.StartsWith(name + ":", StringComparison.Ordinal))
                .Select(z => long.TryParse(z.Split(' ', StringSplitOptions.RemoveEmptyEntries)[1], CultureInfo.InvariantCulture, out var v) ? v * 1024 : (long?)null)
                .FirstOrDefault();
            return (Kb("MemTotal"), Kb("MemAvailable"));
        }
        if (OperatingSystem.IsWindows())
        {
            var status = new SpeicherStatus { Laenge = (uint)Marshal.SizeOf<SpeicherStatus>() };
            return GlobalMemoryStatusEx(ref status) ? ((long)status.Gesamt, (long)status.Frei) : (null, null);
        }
        if (OperatingSystem.IsMacOS())
        {
            // Sammelliste 490 M2: frei aus vm_stat (freie, inaktive und spekulative Seiten)
            return (long.TryParse(Sysctl("hw.memsize"), CultureInfo.InvariantCulture, out var b) ? b : null,
                Sicher(() => VmStatFrei(Befehl("/usr/bin/vm_stat")), null));
        }
        var gc = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        return (gc > 0 ? gc : null, null);
    }

    private static (long?, long?) Platte(string ordner)
    {
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            // Sammelliste 490 L3: Pfad aufloesen (Bazzite: /home -> /var/home) und das Laufwerk mit dem laengsten passenden
            // Einhaengepunkt messen; „/“ ist auf unveraenderlichen Systemen ein Abbild ohne freien Platz
            var echt = PfadAufloesen(Path.GetFullPath(ordner));
            var laufwerke = DriveInfo.GetDrives().Select(d => Sicher(() => (d.RootDirectory.FullName, d.AvailableFreeSpace, d.TotalSize), ("", 0L, 0L)));
            if (LaufwerkFuer(echt, laufwerke) is { } l)
            {
                return (l.Frei, l.Gesamt);
            }
        }
        var wurzel = Path.GetPathRoot(Path.GetFullPath(ordner));
        if (wurzel is null)
        {
            return (null, null);
        }
        var laufwerk = new DriveInfo(wurzel);
        return (laufwerk.AvailableFreeSpace, laufwerk.TotalSize);
    }

    /// <summary>Ein Wert von sysctl (nur Mac), hoechstens 2 s.</summary>
    private static string? Sysctl(string name)
    {
        using var p = Process.Start(new ProcessStartInfo("/usr/sbin/sysctl", ["-n", name]) { RedirectStandardOutput = true, UseShellExecute = false });
        if (p is null)
        {
            return null;
        }
        var text = p.StandardOutput.ReadToEnd().Trim();
        return p.WaitForExit(2000) && text.Length > 0 ? text : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SpeicherStatus
    {
        public uint Laenge;
        public uint Last;
        public ulong Gesamt;
        public ulong Frei;
        public ulong AuslagerungGesamt;
        public ulong AuslagerungFrei;
        public ulong VirtuellGesamt;
        public ulong VirtuellFrei;
        public ulong VirtuellErweitertFrei;
    }

#pragma warning disable SYSLIB1054 // LibraryImport braeuchte unsicheren Code im Core; der Aufruf ist einfach und nur unter Windows
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref SpeicherStatus status);
#pragma warning restore SYSLIB1054
}
