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

    /// <summary>
    /// Kleinste Breite, ab der ein Android-Geraet als Tablet gilt (dp). A 1.69.1 (Meldung EE-39a F5, Rueckfall-Test "Tablet ist
    /// Tablet"): dieselbe Grenze wie die Ansicht des Programms (<c>GeraetAnsicht.TabletAbDp</c> = 520), nicht mehr 600 (Android sw600dp):
    /// Nicos Lenovo TB311FU (1280 x 800) hat bei Dichte 240 nur 533 dp und zeigt die Lernplattform als Tablet; der Bericht nannte es
    /// "Handy". Groesste Handys liegen bei rund 480 dp.
    /// </summary>
    public const int TabletAbDp = 520;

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

    // -- L1/L2: Distribution unter Linux -----------------------------------------------------------------------------------

    /// <summary>Wert eines Schluessels aus /etc/os-release (Anfuehrungszeichen entfernt); null, wenn er fehlt oder leer ist.</summary>
    public static string? OsReleaseWert(string? text, string schluessel)
    {
        foreach (var zeile in (text ?? "").Split('\n'))
        {
            var z = zeile.Trim();
            if (z.StartsWith(schluessel + "=", StringComparison.Ordinal))
            {
                var wert = z[(schluessel.Length + 1)..].Trim().Trim('"', '\'').Trim();
                return wert.Length == 0 ? null : wert;
            }
        }
        return null;
    }

    /// <summary>L1/L2: Name der Distribution aus os-release (PRETTY_NAME, sonst NAME und VERSION_ID); null ohne Angabe.</summary>
    public static string? DistributionAus(string? osRelease) =>
        OsReleaseWert(osRelease, "PRETTY_NAME")
        ?? (OsReleaseWert(osRelease, "NAME") is { } n ? (n + " " + (OsReleaseWert(osRelease, "VERSION_ID") ?? "")).Trim() : null);

    /// <summary>L1: Zeile „System“ unter Linux, z. B. „Bazzite 43 (Kernel 6.17.7-ogc3.1.fc43.x86_64)“.</summary>
    public static string? LinuxSystemText(string? distribution, string? kern)
    {
        if (string.IsNullOrWhiteSpace(distribution) && string.IsNullOrWhiteSpace(kern))
        {
            return null;
        }
        var name = string.IsNullOrWhiteSpace(distribution) ? "Linux" : distribution.Trim();
        return string.IsNullOrWhiteSpace(kern) ? name : name + " (Kernel " + kern.Trim() + ")";
    }

    /// <summary>Distribution dieses Rechners (/etc/os-release, sonst /usr/lib/os-release); null ohne Angabe.</summary>
    public static string? Distribution() =>
        Sicher(() => DistributionAus(Datei("/etc/os-release") ?? Datei("/usr/lib/os-release")), null);

    // -- L6: virtuelle Maschine ----------------------------------------------------------------------------------------------

    /// <summary>Zusatz an der Modell-Zeile in einer virtuellen Maschine.</summary>
    public const string VirtuellZusatz = "· virtuelle Maschine";

    /// <summary>
    /// L6: Kennt man die Maschine als virtuell? Feste Hersteller der Hypervisoren (QEMU, VMware, innotek/VirtualBox, Xen, Parallels,
    /// Bochs, Red Hat/KVM) oder Microsoft mit Modell „Virtual Machine“ (Hyper-V). Ein echtes Geraet bleibt ohne Zusatz.
    /// </summary>
    public static bool IstVirtuell(string? hersteller, string? modell)
    {
        var h = (hersteller ?? "").Trim();
        var m = (modell ?? "").Trim();
        string[] hypervisor = ["QEMU", "VMware", "innotek", "Xen", "Parallels", "Bochs", "Red Hat", "KVM"];
        if (hypervisor.Any(v => h.StartsWith(v, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }
        return m.Contains("Virtual Machine", StringComparison.OrdinalIgnoreCase) || m.Contains("VirtualBox", StringComparison.OrdinalIgnoreCase)
            || m.Equals("KVM", StringComparison.OrdinalIgnoreCase) || m.StartsWith("VMware", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>L6 am Geraet: Hersteller/Modell oder unter Linux ein Eintrag in /sys/hypervisor/type.</summary>
    private static bool Virtuell(string? hersteller, string? modell) =>
        IstVirtuell(hersteller, modell)
        || (OperatingSystem.IsLinux() && !string.IsNullOrWhiteSpace(Sicher(() => Datei("/sys/hypervisor/type"), null)));

    // -- M2: freier Arbeitsspeicher am Mac -----------------------------------------------------------------------------------

    [GeneratedRegex(@"page size of (\d+) bytes")]
    private static partial Regex Seitengroesse();

    /// <summary>
    /// M2: freier Arbeitsspeicher aus der Ausgabe von <c>vm_stat</c>: freie, inaktive und spekulative Seiten mal Seitengroesse
    /// (das, was macOS ohne Auslagern hergeben kann); null bei unlesbarer Ausgabe.
    /// </summary>
    public static long? VmStatFrei(string? text)
    {
        if (string.IsNullOrEmpty(text) || Seitengroesse().Match(text) is not { Success: true } g)
        {
            return null;
        }
        var seite = long.Parse(g.Groups[1].Value, CultureInfo.InvariantCulture);
        long? Seiten(string name) => text.Split('\n').Where(z => z.TrimStart().StartsWith(name + ":", StringComparison.Ordinal))
            .Select(z => long.TryParse(z[(z.IndexOf(':', StringComparison.Ordinal) + 1)..].Trim().TrimEnd('.'), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var v) ? v : (long?)null).FirstOrDefault();
        var frei = Seiten("Pages free");
        if (frei is null)
        {
            return null;
        }
        return checked((frei.Value + (Seiten("Pages inactive") ?? 0) + (Seiten("Pages speculative") ?? 0)) * seite);
    }

    // -- L3: Laufwerk des Datenordners ---------------------------------------------------------------------------------------

    /// <summary>
    /// L3: das Laufwerk mit dem laengsten Einhaengepunkt, unter dem der (schon aufgeloeste) Pfad liegt und das eine Groesse hat;
    /// null, wenn keins passt.
    /// </summary>
    public static (long Frei, long Gesamt)? LaufwerkFuer(string pfad, IEnumerable<(string Wurzel, long Frei, long Gesamt)> laufwerke)
    {
        static string MitStrich(string p) => p.EndsWith('/') ? p : p + "/";
        var ziel = MitStrich(pfad);
        var treffer = laufwerke.Where(l => l.Gesamt > 0 && l.Wurzel.Length > 0 && ziel.StartsWith(MitStrich(l.Wurzel), StringComparison.Ordinal))
            .OrderByDescending(l => l.Wurzel.Length).FirstOrDefault();
        return treffer.Gesamt > 0 ? (treffer.Frei, treffer.Gesamt) : null;
    }

    /// <summary>L3: symbolische Verweise im Pfad Stueck fuer Stueck aufloesen (wie realpath); Teile, die es nicht gibt, bleiben.</summary>
    public static string PfadAufloesen(string pfad)
    {
        var teile = pfad.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var aktuell = "/";
        for (var i = 0; i < teile.Length; i++)
        {
            var weiter = Path.Combine(aktuell, teile[i]);
            var ziel = Sicher(() => new FileInfo(weiter).LinkTarget is { } t ? Path.GetFullPath(t, aktuell) : null, null);
            if (ziel is not null && i < 64)
            {
                // Ziel selbst kann wieder Verweise enthalten: den Rest daranhaengen und neu aufloesen
                return PfadAufloesen(Path.Combine([ziel, .. teile[(i + 1)..]]));
            }
            aktuell = weiter;
        }
        return aktuell;
    }

    // -- W2/M3/L4: Bildrate am PC ----------------------------------------------------------------------------------------------

    [GeneratedRegex(@"(\d+(?:\.\d+)?)\*")]
    private static partial Regex XrandrAktiv();

    /// <summary>L4: Bildrate des aktiven Modus aus <c>xrandr --current</c> (Wert mit „*“); 0 = unbekannt.</summary>
    public static double XrandrBildrate(string? text) =>
        text is not null && XrandrAktiv().Match(text) is { Success: true } m ? double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : 0;

    /// <summary>L4: Bildrate unter Linux ueber xrandr (wenn vorhanden, hoechstens 2 s); 0 = unbekannt.</summary>
    public static double LinuxBildrate() =>
        OperatingSystem.IsLinux() && File.Exists("/usr/bin/xrandr") ? Sicher(() => XrandrBildrate(Befehl("/usr/bin/xrandr", "--current")), 0.0) : 0;

    /// <summary>
    /// M3: Bildrate des Hauptbildschirms am Mac (CoreGraphics; eingebaute Bildschirme melden dort 0, dann die Nennrate von
    /// CoreVideo); 0 = unbekannt.
    /// </summary>
    public static double MacBildrate()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return 0;
        }
        return Sicher(() =>
        {
            var anzeige = CGMainDisplayID();
            var modus = CGDisplayCopyDisplayMode(anzeige);
            double hz = 0;
            if (modus != IntPtr.Zero)
            {
                hz = CGDisplayModeGetRefreshRate(modus);
                CGDisplayModeRelease(modus);
            }
            if (hz <= 0 && CVDisplayLinkCreateWithCGDisplay(anzeige, out var link) == 0 && link != IntPtr.Zero)
            {
                var zeit = CVDisplayLinkGetNominalOutputVideoRefreshPeriod(link);
                CVDisplayLinkRelease(link);
                hz = (zeit.Flags & 1) == 0 && zeit.Wert > 0 ? (double)zeit.Skala / zeit.Wert : 0;
            }
            return hz;
        }, 0.0);
    }

    /// <summary>Bildrate am PC je System (Windows: Bildschirm des Fensters <paramref name="fenster"/>); 0 = unbekannt oder Android.</summary>
    public static double BildrateDesBildschirms(IntPtr fenster) =>
        OperatingSystem.IsWindows() ? WindowsBildrate(fenster)
        : OperatingSystem.IsMacOS() ? MacBildrate()
        : OperatingSystem.IsLinux() && !OperatingSystem.IsAndroid() ? LinuxBildrate() : 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct CvZeit
    {
        public long Wert;
        public int Skala;
        public int Flags;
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

    /// <summary>
    /// Weisung L-49 (PC-Scrollen 31 ms): Bildrate jedes Bildschirms am Windows-Desktop und der Bildschirm des Fensters
    /// <paramref name="fenster"/>: „Bildschirme: DISPLAY1 144 Hz (Fenster), DISPLAY2 60 Hz“. Leer ausserhalb von Windows.
    /// </summary>
    public static string WindowsBildschirmeText(IntPtr fenster)
    {
        if (!OperatingSystem.IsWindows())
        {
            return "";
        }
        return Sicher(() =>
        {
            var hier = "";
            var monitor = fenster == IntPtr.Zero ? IntPtr.Zero : MonitorFromWindow(fenster, 2);
            var info = new MonitorInfoEx { Groesse = (uint)Marshal.SizeOf<MonitorInfoEx>(), Geraet = "" };
            if (monitor != IntPtr.Zero && GetMonitorInfoW(monitor, ref info))
            {
                hier = info.Geraet;
            }
            var teile = new List<string>();
            for (uint i = 0; i < 16; i++)
            {
                var geraet = new DisplayDevice { Groesse = (uint)Marshal.SizeOf<DisplayDevice>(), Name = "", Text = "", Kennung = "", Schluessel = "" };
                if (!EnumDisplayDevicesW(null, i, ref geraet, 0))
                {
                    break;
                }
                if ((geraet.Zustand & 1) == 0)
                {
                    continue;   // nicht am Desktop
                }
                var modus = new DevMode { Groesse = (ushort)Marshal.SizeOf<DevMode>(), Name = "", Form = "" };
                var hz = EnumDisplaySettingsW(geraet.Name, -1, ref modus) && modus.Frequenz > 1 ? modus.Frequenz.ToString(CultureInfo.InvariantCulture) + " Hz" : "Bildrate " + Unbekannt;
                var name = geraet.Name.Replace(@"\\.\", "", StringComparison.Ordinal);
                teile.Add(name + " " + hz + ((geraet.Zustand & 4) != 0 ? " Haupt" : "")
                    + (string.Equals(geraet.Name, hier, StringComparison.OrdinalIgnoreCase) ? " (Fenster)" : ""));
            }
            return teile.Count == 0 ? "" : "Bildschirme: " + string.Join(", ", teile);
        }, "");
    }

    /// <summary>
    /// Weisung L-49: Aufloesung der Windows-Uhr (Takt, in dem Warten und Schlafen enden) in ms: jetzt, groesste, kleinste;
    /// null ausserhalb von Windows oder wenn die Abfrage scheitert. Standard ist 15,625 ms.
    /// </summary>
    public static (double Jetzt, double Groesste, double Kleinste)? WindowsUhr()
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }
        return Sicher<(double, double, double)?>(() =>
            NtQueryTimerResolution(out var groesste, out var kleinste, out var jetzt) == 0
                ? (jetzt / 10000.0, groesste / 10000.0, kleinste / 10000.0) : null, null);
    }

    /// <summary>Text zu <see cref="WindowsUhr"/>: „Windows-Uhr: Takt 15,6 ms (moeglich 0,5 bis 15,6 ms)“; leer ohne Wert.</summary>
    public static string WindowsUhrText((double Jetzt, double Groesste, double Kleinste)? uhr) =>
        uhr is { } u ? string.Create(CultureInfo.GetCultureInfo("de-DE"), $"Windows-Uhr: Takt {u.Jetzt:F1} ms (möglich {u.Kleinste:F1} bis {u.Groesste:F1} ms)") : "";

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public uint Groesse;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Text;
        public uint Zustand;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Kennung;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Schluessel;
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

    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const string CoreVideo = "/System/Library/Frameworks/CoreVideo.framework/CoreVideo";

    [DllImport(CoreGraphics)]
    private static extern uint CGMainDisplayID();

    [DllImport(CoreGraphics)]
    private static extern IntPtr CGDisplayCopyDisplayMode(uint anzeige);

    [DllImport(CoreGraphics)]
    private static extern double CGDisplayModeGetRefreshRate(IntPtr modus);

    [DllImport(CoreGraphics)]
    private static extern void CGDisplayModeRelease(IntPtr modus);

    [DllImport(CoreVideo)]
    private static extern int CVDisplayLinkCreateWithCGDisplay(uint anzeige, out IntPtr link);

    [DllImport(CoreVideo)]
    private static extern CvZeit CVDisplayLinkGetNominalOutputVideoRefreshPeriod(IntPtr link);

    [DllImport(CoreVideo)]
    private static extern void CVDisplayLinkRelease(IntPtr link);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr fenster, uint art);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfoEx info);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplaySettingsW(string geraet, int modus, ref DevMode werte);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayDevicesW(string? geraet, uint nummer, ref DisplayDevice werte, uint flags);

    [DllImport("ntdll.dll")]
    private static extern int NtQueryTimerResolution(out uint groesste, out uint kleinste, out uint jetzt);
#pragma warning restore CA1838
#pragma warning restore SYSLIB1054
}
