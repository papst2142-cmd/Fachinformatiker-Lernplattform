using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Lernplattform.Core.Diagnose;

/// <summary>
/// Sammelliste 490 (Weisung P12-512, Nicos Testberichte PC und Tab A9+ mit A 1.35.0): Luecken im Block „Gerät und Hardware“
/// am PC (W1 Kerne, W2 Bildschirm, W3 Energie, W4 System „Windows 11 (Build …)“, W5 Platzhalter statt Hersteller/Modell) und
/// „Tablet“ statt „Handy“ in Kopfzeile und Dateiname (T1). Die Texte sind reine Rechnung (Unit-Tests mit festen Werten); das
/// Lesen am Geraet steht darunter und faengt jeden Fehler ab (Wert unbekannt).
/// Datenschutz wie P12-499: gelesen werden nur Hersteller und Produkt (auch des Mainboards), nie eine Seriennummer, eine
/// Kennung (UUID, Asset-Tag) oder der Rechnername.
/// </summary>
public static partial class Hardware
{
    // -- T1: Tablet oder Handy ---------------------------------------------------------------------------------------------

    /// <summary>Kleinste Breite, ab der ein Android-Geraet als Tablet gilt (dp, wie die Regel von Android fuer sw600dp).</summary>
    public const int TabletAbDp = 600;

    /// <summary>Android: kleinste Breite des Bildschirms in dp (Configuration.SmallestScreenWidthDp), von der App gesetzt; sonst null.</summary>
    public static Func<int?>? KleinsteBreiteDp { get; set; }

    /// <summary>T1: „PC“ am Rechner; auf Android „Tablet“ ab <see cref="TabletAbDp"/> kleinster Breite, sonst (auch unbekannt) „Handy“.</summary>
    public static string GeraetArt(bool pc, int? kleinsteBreiteDp) =>
        pc ? "PC" : kleinsteBreiteDp is >= TabletAbDp ? "Tablet" : "Handy";

    /// <summary>T1: Geraeteart dieses Geraets fuer Kopfzeile und Dateiname des Problemberichts.</summary>
    public static string GeraetArt(bool pc) => GeraetArt(pc, pc ? null : Sicher(() => KleinsteBreiteDp?.Invoke(), null));

    // -- W5: Platzhalter statt Hersteller und Modell -----------------------------------------------------------------------

    /// <summary>
    /// Feste Liste der Platzhalter, die Mainboard-Hersteller statt eines echten Namens ins BIOS schreiben (ohne Gross/klein,
    /// ohne Leerzeichen am Rand). Neue Funde nur anhaengen.
    /// </summary>
    public static readonly IReadOnlyList<string> Platzhalter =
    [
        "System Product Name", "System manufacturer", "System Name", "System Version", "To Be Filled By O.E.M.",
        "To be filled by OEM", "Default string", "Default", "Not Applicable", "Not Specified", "Not Available", "None", "OEM",
        "O.E.M.", "Unknown", "All Series", "Type1ProductConfigId", "Undefined", "Base Board Product Name",
    ];

    /// <summary>Ist der Text ein bekannter Platzhalter (oder leer)?</summary>
    public static bool IstPlatzhalter(string? text) =>
        string.IsNullOrWhiteSpace(text) || Platzhalter.Any(p => p.Equals(text.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// W5: Hersteller und Modell des Systems; ist einer davon ein Platzhalter und das Mainboard hat echte Namen, dann
    /// Hersteller und Produkt des Mainboards mit „(Mainboard)“. Ohne Mainboard werden Platzhalter weggelassen (null).
    /// </summary>
    public static (string? Hersteller, string? Modell) HerstellerModellWaehlen(string? hersteller, string? modell,
        string? boardHersteller, string? boardProdukt)
    {
        if (!IstPlatzhalter(hersteller) && !IstPlatzhalter(modell))
        {
            return (hersteller!.Trim(), modell!.Trim());
        }
        if (!IstPlatzhalter(boardProdukt))
        {
            return (IstPlatzhalter(boardHersteller) ? null : boardHersteller!.Trim(), boardProdukt!.Trim() + " (Mainboard)");
        }
        return (IstPlatzhalter(hersteller) ? null : hersteller!.Trim(), IstPlatzhalter(modell) ? null : modell!.Trim());
    }

    // -- W4: System am PC ----------------------------------------------------------------------------------------------------

    /// <summary>W4: „Windows 11 (Build 26300)“ (Build ab 22000 = Windows 11, wie die Kopfzeile), sonst „Windows 10 (Build …)“.</summary>
    public static string WindowsSystemText(Version v)
    {
        var name = v.Major == 10 && v.Build >= 22000 ? "11" : v.Major.ToString(CultureInfo.InvariantCulture);
        return "Windows " + name + (v.Build > 0 ? " (Build " + v.Build.ToString(CultureInfo.InvariantCulture) + ")" : "");
    }

    // -- W1: physische Kerne unter Windows -----------------------------------------------------------------------------------

    /// <summary>
    /// W1: Zahl der Kerne aus dem Puffer von GetLogicalProcessorInformationEx(RelationProcessorCore): je Kern ein Eintrag
    /// (Relationship 0 an Stelle 0, Groesse des Eintrags an Stelle 4). Unlesbarer Puffer: null.
    /// </summary>
    public static int? KerneAusProzessorInfo(byte[] puffer, int laenge)
    {
        var kerne = 0;
        var stelle = 0;
        while (stelle + 8 <= laenge && stelle + 8 <= puffer.Length)
        {
            var art = BitConverter.ToInt32(puffer, stelle);
            var groesse = BitConverter.ToInt32(puffer, stelle + 4);
            if (groesse < 8)
            {
                return null;
            }
            if (art == 0)
            {
                kerne++;
            }
            stelle += groesse;
        }
        return kerne > 0 ? kerne : null;
    }

    // -- W3: Energie am PC -------------------------------------------------------------------------------------------------

    /// <summary>
    /// W3: Energie am PC. Ohne Akku „Netzbetrieb, kein Akku“, mit Akku wie Android „Akku 80 %, lädt“ (dazu „Netzbetrieb“, wenn
    /// das Netzteil steckt), dahinter der Energiesparmodus; null = unbekannt.
    /// </summary>
    public static string EnergieTextPc(bool? netz, bool? akkuDa, int? akkuProzent, bool? laedt, bool? sparmodus)
    {
        string strom;
        if (akkuDa == false)
        {
            strom = netz == false ? "kein Akku" : "Netzbetrieb, kein Akku";
        }
        else if (akkuDa == true)
        {
            strom = "Akku " + (akkuProzent is >= 0 and <= 100 ? akkuProzent.Value.ToString(CultureInfo.InvariantCulture) + " %" : Unbekannt)
                + ", " + (laedt is { } l ? (l ? "lädt" : "lädt nicht") : "Laden " + Unbekannt) + (netz == true ? ", Netzbetrieb" : "");
        }
        else
        {
            strom = "Akku " + Unbekannt;
        }
        return strom + " · Energiesparmodus " + (sparmodus is { } s ? (s ? "an" : "aus") : Unbekannt);
    }

    /// <summary>W3: Werte von GetSystemPowerStatus (ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag) als Text.</summary>
    public static string EnergieWindows(byte netzteil, byte akkuFlag, byte prozent, byte sparFlag)
    {
        bool? akkuDa = akkuFlag == 255 ? null : (akkuFlag & 128) == 0;
        bool? netz = netzteil switch { 0 => false, 1 => true, _ => null };
        bool? laedt = akkuDa == true ? (akkuFlag & 8) != 0 : null;
        bool? spar = sparFlag switch { 0 => false, 1 => true, _ => null };
        return EnergieTextPc(netz, akkuDa, prozent <= 100 ? prozent : null, laedt, spar);
    }

    /// <summary>
    /// W3 unter Linux: Akkus und Netzteil aus <c>/sys/class/power_supply</c> (Akkus von Maus oder Tastatur mit scope „Device“
    /// zaehlen nicht), Energiesparmodus aus <c>platform_profile</c> („low-power“ = an). Fehlt der Ordner: null.
    /// </summary>
    public static string? EnergieLinux(string powerSupply, string? plattformProfil)
    {
        if (!Directory.Exists(powerSupply))
        {
            return null;
        }
        bool? netz = null;
        bool akkuDa = false;
        int? prozent = null;
        bool? laedt = null;
        foreach (var ordner in Directory.GetDirectories(powerSupply).Order(StringComparer.Ordinal))
        {
            var art = Sicher(() => Datei(Path.Combine(ordner, "type")), null);
            if (string.Equals(Sicher(() => Datei(Path.Combine(ordner, "scope")), null), "Device", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (art == "Mains")
            {
                var online = Sicher(() => Datei(Path.Combine(ordner, "online")), null);
                if (online == "1")
                {
                    netz = true;
                }
                else if (online == "0")
                {
                    netz ??= false;
                }
            }
            else if (art == "Battery" && !akkuDa)
            {
                akkuDa = true;
                prozent = int.TryParse(Sicher(() => Datei(Path.Combine(ordner, "capacity")), null), NumberStyles.Integer, CultureInfo.InvariantCulture, out var p) ? p : null;
                laedt = Sicher(() => Datei(Path.Combine(ordner, "status")), null) switch
                {
                    "Charging" => true,
                    "Discharging" or "Full" or "Not charging" => false,
                    _ => null,
                };
            }
        }
        bool? spar = plattformProfil is null ? null : plattformProfil.Trim() is "low-power" or "quiet" or "cool";
        return EnergieTextPc(netz, akkuDa, prozent, laedt, spar);
    }

    [GeneratedRegex(@"(\d{1,3})%")]
    private static partial Regex Prozent();

    [GeneratedRegex(@"^\s*lowpowermode\s+(\d)", RegexOptions.Multiline)]
    private static partial Regex SparMac();

    /// <summary>
    /// W3 am Mac: Ausgabe von <c>pmset -g batt</c> (Netzteil, Akku, Laden) und <c>pmset -g</c> (lowpowermode); gelesen werden
    /// nur Quelle, Prozent und Zustand, nie die Kennung des Akkus.
    /// </summary>
    public static string EnergieMac(string batt, string? einstellungen)
    {
        bool? netz = batt.Contains("'AC Power'", StringComparison.Ordinal) ? true
            : batt.Contains("'Battery Power'", StringComparison.Ordinal) ? false : null;
        var akku = batt.Split('\n').FirstOrDefault(z => z.Contains("InternalBattery", StringComparison.Ordinal));
        bool akkuDa = akku is not null;
        int? prozent = null;
        bool? laedt = null;
        if (akku is not null)
        {
            // die Kennung „(id=…)“ steht vor dem Tabulator; Prozent und Zustand nur dahinter lesen
            var rest = akku.Contains('\t', StringComparison.Ordinal) ? akku[(akku.IndexOf('\t', StringComparison.Ordinal) + 1)..] : akku;
            var m = Prozent().Match(rest);
            prozent = m.Success ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : null;
            laedt = rest.Contains("discharging", StringComparison.Ordinal) || rest.Contains("charged", StringComparison.Ordinal)
                || rest.Contains("not charging", StringComparison.Ordinal) ? false
                : rest.Contains("charging", StringComparison.Ordinal) ? true : null;
        }
        var spar = einstellungen is null ? null : SparMac().Match(einstellungen) is { Success: true } s ? s.Groups[1].Value != "0" : (bool?)null;
        return EnergieTextPc(netz, akkuDa, prozent, laedt, spar);
    }

    // -- W2: Bildschirm am PC ----------------------------------------------------------------------------------------------

    /// <summary>
    /// W2: Bildschirm, auf dem das Fenster steht: „2560 × 1440 Bildpunkte, Skalierung 150 %, 165 Hz, quer“, bei mehreren
    /// Bildschirmen dazu „2 Bildschirme“. Werte ≤ 0 zaehlen als unbekannt.
    /// </summary>
    public static string BildschirmPcText(int breite, int hoehe, double skalierung, double hz, int anzahl)
    {
        var teile = new List<string>
        {
            breite > 0 && hoehe > 0 ? string.Create(CultureInfo.InvariantCulture, $"{breite} × {hoehe} Bildpunkte") : "Bildpunkte " + Unbekannt,
            skalierung > 0 ? "Skalierung " + PyRunden(skalierung * 100).ToString(CultureInfo.InvariantCulture) + " %" : "Skalierung " + Unbekannt,
            hz > 0 ? PyRunden(hz).ToString(CultureInfo.InvariantCulture) + " Hz" : "Bildrate " + Unbekannt,
        };
        if (breite > 0 && hoehe > 0)
        {
            teile.Add(breite >= hoehe ? "quer" : "hoch");
        }
        if (anzahl > 1)
        {
            teile.Add(anzahl.ToString(CultureInfo.InvariantCulture) + " Bildschirme");
        }
        return string.Join(", ", teile);
    }

    // -- Lesen am Geraet (jeder Fehler = unbekannt) --------------------------------------------------------------------------

    private static int? KerneWindows()
    {
        uint laenge = 0;
        _ = GetLogicalProcessorInformationEx(0, null, ref laenge);
        if (laenge == 0 || laenge > 1 << 22)
        {
            return null;
        }
        var puffer = new byte[laenge];
        return GetLogicalProcessorInformationEx(0, puffer, ref laenge) ? KerneAusProzessorInfo(puffer, (int)laenge) : null;
    }

    private static string? EnergieHier()
    {
        if (OperatingSystem.IsWindows())
        {
            return GetSystemPowerStatus(out var s) ? EnergieWindows(s.Netzteil, s.AkkuFlag, s.Prozent, s.Spar) : null;
        }
        if (OperatingSystem.IsLinux())
        {
            return EnergieLinux("/sys/class/power_supply", Sicher(() => Datei("/sys/firmware/acpi/platform_profile"), null));
        }
        if (OperatingSystem.IsMacOS())
        {
            var batt = Befehl("/usr/bin/pmset", "-g", "batt");
            return batt is null ? null : EnergieMac(batt, Befehl("/usr/bin/pmset", "-g"));
        }
        return null;
    }

    /// <summary>W5: Hersteller und Produkt des Mainboards (nie Seriennummer oder Asset-Tag).</summary>
    private static (string?, string?) Mainboard()
    {
        if (OperatingSystem.IsLinux())
        {
            return (Datei("/sys/class/dmi/id/board_vendor"), Datei("/sys/class/dmi/id/board_name"));
        }
        if (OperatingSystem.IsWindows())
        {
            using var bios = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS");
            return (bios?.GetValue("BaseBoardManufacturer") as string, bios?.GetValue("BaseBoardProduct") as string);
        }
        return (null, null);
    }

    /// <summary>Ausgabe eines Befehls (nur Mac: pmset), hoechstens 2 s.</summary>
    private static string? Befehl(string programm, params string[] argumente)
    {
        using var p = Process.Start(new ProcessStartInfo(programm, argumente) { RedirectStandardOutput = true, UseShellExecute = false });
        if (p is null)
        {
            return null;
        }
        var text = p.StandardOutput.ReadToEnd().Trim();
        return p.WaitForExit(2000) && text.Length > 0 ? text : null;
    }

    /// <summary>
    /// W2 unter Windows: Bildrate des Bildschirms, auf dem das Fenster (<paramref name="fenster"/> = HWND) steht
    /// (MonitorFromWindow, GetMonitorInfo, EnumDisplaySettings); 0 = unbekannt.
    /// </summary>
    public static double WindowsBildrate(IntPtr fenster)
    {
        if (!OperatingSystem.IsWindows() || fenster == IntPtr.Zero)
        {
            return 0;
        }
        return Sicher(() =>
        {
            var monitor = MonitorFromWindow(fenster, 2);
            var info = new MonitorInfoEx { Groesse = (uint)Marshal.SizeOf<MonitorInfoEx>(), Geraet = "" };
            if (monitor == IntPtr.Zero || !GetMonitorInfoW(monitor, ref info))
            {
                return 0;
            }
            var modus = new DevMode { Groesse = (ushort)Marshal.SizeOf<DevMode>(), Name = "", Form = "" };
            return EnumDisplaySettingsW(info.Geraet, -1, ref modus) && modus.Frequenz > 1 ? (double)modus.Frequenz : 0;
        }, 0.0);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Energiestatus
    {
        public byte Netzteil;
        public byte AkkuFlag;
        public byte Prozent;
        public byte Spar;
        public int Restzeit;
        public int Vollzeit;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfoEx
    {
        public uint Groesse;
        public int L1, O1, R1, U1;
        public int L2, O2, R2, U2;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Geraet;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Name;
        public ushort Spezifikation;
        public ushort Treiber;
        public ushort Groesse;
        public ushort TreiberZusatz;
        public uint Felder;
        public int X;
        public int Y;
        public uint Ausrichtung;
        public uint Ausgabe;
        public short Farbe;
        public short Duplex;
        public short YAufloesung;
        public short TtOption;
        public short Sortieren;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Form;
        public ushort LogPixel;
        public uint Bits;
        public uint Breite;
        public uint Hoehe;
        public uint AnzeigeFlags;
        public uint Frequenz;
        public uint IcmMethode;
        public uint IcmAbsicht;
        public uint Medium;
        public uint Raster;
        public uint Reserve1;
        public uint Reserve2;
        public uint SchwenkBreite;
        public uint SchwenkHoehe;
    }

#pragma warning disable SYSLIB1054 // LibraryImport braeuchte unsicheren Code im Core; die Aufrufe sind einfach und nur unter Windows
#pragma warning disable CA1838 // byte[] als Puffer ist hier gewollt
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLogicalProcessorInformationEx(int beziehung, byte[]? puffer, ref uint laenge);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out Energiestatus status);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr fenster, uint art);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfoEx info);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplaySettingsW(string geraet, int modus, ref DevMode werte);
#pragma warning restore CA1838
#pragma warning restore SYSLIB1054
}
