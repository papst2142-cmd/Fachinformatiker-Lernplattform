using System.Text.RegularExpressions;
using Lernplattform.Core.Diagnose;

namespace Lernplattform.Tests;

/// <summary>
/// Sammelliste 490 (Weisung P12-512, Nicos Testberichte PC und Tab A9+ mit A 1.35.0): Luecken im Block „Gerät und Hardware“ am PC
/// und „Tablet“ statt „Handy“. Je Punkt ein Test mit festen Werten und Gegenprobe; dazu ein Test auf dem laufenden System, der in
/// den Windows-Jobs die Windows-Teile wirklich liest (Kerne, System, Energie), auf Linux und Mac deren Teile.
/// </summary>
public class HardwarePcTests
{
    private const long Gb = 1024L * 1024 * 1024;

    [Fact]
    public void T1_Tablet_AbKleinsterBreite520dp_SonstHandy()
    {
        Assert.Equal("Tablet", Hardware.GeraetArt(false, 800));   // Tab A9+: 1920 × 1200 bei 240 dpi = 800 dp
        // A 1.69.1 (EE-39a F5, P12-506): eine Grenze mit der Ansicht des Programms (GeraetAnsicht.TabletAbDp = 520); bis A 1.69.0 600,
        // dann meldete der Bericht das Lenovo TB311FU (533 dp) als Handy, waehrend das Programm es als Tablet zeigte
        Assert.Equal(GodotTeil.GeraetAnsicht.TabletAbDp, (double)Hardware.TabletAbDp);
        Assert.Equal("Tablet", Hardware.GeraetArt(false, 533));
        Assert.Equal("Tablet", Hardware.GeraetArt(false, 520));
        // Gegenprobe: knapp darunter, Handy (S24 Ultra 412 dp) und unbekannt bleiben „Handy“, PC bleibt „PC“
        Assert.Equal("Handy", Hardware.GeraetArt(false, 519));
        Assert.Equal("Handy", Hardware.GeraetArt(false, 412));
        Assert.Equal("Handy", Hardware.GeraetArt(false, null));
        Assert.Equal("PC", Hardware.GeraetArt(true, 800));
        // Kopfzeile und Dateiname nehmen das Wort
        Assert.Equal("Tablet · Android 16 (API 36) · arm64",
            Problembericht.GeraetTextAndroid(Hardware.GeraetArt(false, 800), "Android 16 (API 36)", System.Runtime.InteropServices.Architecture.Arm64));
        Assert.Equal("berichte/2026-12-01_120000_Tablet_A1.37.0.md",
            BerichtVersand.DateiName(new DateTime(2026, 12, 1, 12, 0, 0), Hardware.GeraetArt(false, 800), "A 1.37.0"));
    }

    [Fact]
    public void T1_DiagnoseUndProbe_NehmenDieRegel()
    {
        var diagnose = File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.App", "Views", "DiagnoseTeil.cs"));
        Assert.Equal(2, Regex.Count(diagnose, @"Hardware\.GeraetArt\(Pc\)"));
        Assert.DoesNotContain("Pc ? \"PC\" : \"Handy\"", diagnose, StringComparison.Ordinal);
        Assert.Contains("Hardware.KleinsteBreiteDp = () => activity.Resources?.Configuration?.SmallestScreenWidthDp",
            File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.Android", "GeraetZusatz.cs")), StringComparison.Ordinal);
    }

    [Fact]
    public void W1_KerneAusProzessorInfo_MitGegenprobe()
    {
        // 16 Eintraege RelationProcessorCore (0) zu je 48 Byte, wie am Ryzen 9 9950X3D (16 Kerne, 32 Threads)
        Assert.Equal(16, Hardware.KerneAusProzessorInfo(Puffer(Enumerable.Repeat((0, 48), 16)), 16 * 48));
        // Gegenproben: andere Beziehungen zaehlen nicht, kaputte Groesse und leerer Puffer = unbekannt
        Assert.Equal(2, Hardware.KerneAusProzessorInfo(Puffer([(0, 48), (2, 80), (0, 48)]), 176));
        Assert.Null(Hardware.KerneAusProzessorInfo(Puffer([(0, 4)]), 8));
        Assert.Null(Hardware.KerneAusProzessorInfo([], 0));
        Assert.Null(Hardware.KerneAusProzessorInfo(Puffer([(3, 48)]), 48));
    }

    [Fact]
    public void W2_Bildschirm_MitBildrateUndAnzahl()
    {
        Assert.Equal("3840 × 2160 Bildpunkte, Skalierung 150 %, 240 Hz, quer", Hardware.BildschirmPcText(3840, 2160, 1.5, 239.76, 1));
        Assert.Equal("1440 × 2560 Bildpunkte, Skalierung 100 %, 60 Hz, hoch, 2 Bildschirme", Hardware.BildschirmPcText(1440, 2560, 1.0, 60, 2));
        // Gegenprobe: ohne Werte steht jedes Teil als unbekannt da, nie die ganze Zeile
        Assert.Equal("Bildpunkte unbekannt, Skalierung unbekannt, Bildrate unbekannt", Hardware.BildschirmPcText(0, 0, 0, 0, 0));
        // die App nimmt den Text auch im Werkzeug, und der Bericht merkt den Bildschirm vor dem Senden (am PC stand „unbekannt“)
        var dienst = File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.App", "Programm", "HardwareDienst.cs"));
        Assert.Contains("?? Hauptfenster()", dienst, StringComparison.Ordinal);
        Assert.Contains("Hardware.BildrateDesBildschirms(", dienst, StringComparison.Ordinal);
        Assert.Contains("HardwareDienst.BildschirmMerken(null)", File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.App", "Views", "DiagnoseTeil.cs")), StringComparison.Ordinal);
        // S 0.84.0: das Werkzeug ist das Godot-Fenster (Stadtbau.App geloescht); es nimmt denselben Text ueber seine Plattform
        Assert.Contains("Plattform.Aktuell?.BildschirmText(top)", File.ReadAllText(Path.Combine(Wurzel(), "src", "Stadtbau.Flaeche", "Oberflaeche", "Hauptansicht.Hardware.cs")), StringComparison.Ordinal);
        Assert.Contains("Hardware.BildschirmPcText(", File.ReadAllText(Path.Combine(Wurzel(), "src", "Stadtbau.Godot", "src", "Flaeche", "GodotPlattform.cs")), StringComparison.Ordinal);
    }

    [Fact]
    public void W3_Energie_Windows_MitGegenprobe()
    {
        // GetSystemPowerStatus am Desktop: Netzteil 1, BatteryFlag 128 (kein Akku), Prozent 255, Sparmodus 0
        Assert.Equal("Netzbetrieb, kein Akku · Energiesparmodus aus", Hardware.EnergieWindows(1, 128, 255, 0));
        // Notebook: laedt (Flag 8), 80 %, Energiesparmodus an
        Assert.Equal("Akku 80 %, lädt, Netzbetrieb · Energiesparmodus an", Hardware.EnergieWindows(1, 8, 80, 1));
        Assert.Equal("Akku 45 %, lädt nicht · Energiesparmodus aus", Hardware.EnergieWindows(0, 0, 45, 0));
        // Gegenprobe: unbekannte Werte (255) bleiben unbekannt
        Assert.Equal("Akku unbekannt · Energiesparmodus unbekannt", Hardware.EnergieWindows(255, 255, 255, 255));
    }

    [Fact]
    public void W3_Energie_Linux_MitGegenprobe()
    {
        var wurzel = Directory.CreateTempSubdirectory("p490_").FullName;
        try
        {
            var ps = Path.Combine(wurzel, "power_supply");
            Assert.Null(Hardware.EnergieLinux(ps, null));   // Ordner fehlt: unbekannt
            Directory.CreateDirectory(ps);
            Assert.Equal("Netzbetrieb, kein Akku · Energiesparmodus aus", Hardware.EnergieLinux(ps, "balanced"));
            Schreiben(ps, "hidpp_battery_0", ("type", "Battery"), ("scope", "Device"), ("capacity", "30"), ("status", "Discharging"));
            Schreiben(ps, "AC", ("type", "Mains"), ("online", "1"));
            // Maus-Akku (scope Device) zaehlt nicht
            Assert.Equal("Netzbetrieb, kein Akku · Energiesparmodus an", Hardware.EnergieLinux(ps, "low-power"));
            Schreiben(ps, "BAT0", ("type", "Battery"), ("capacity", "77"), ("status", "Charging"));
            Assert.Equal("Akku 77 %, lädt, Netzbetrieb · Energiesparmodus unbekannt", Hardware.EnergieLinux(ps, null));
        }
        finally
        {
            Directory.Delete(wurzel, true);
        }
    }

    [Fact]
    public void W3_Energie_Mac_OhneAkkuKennung()
    {
        const string batt = "Now drawing from 'AC Power'\n -InternalBattery-0 (id=12345678)\t85%; charging; 0:40 remaining present: true";
        Assert.Equal("Akku 85 %, lädt, Netzbetrieb · Energiesparmodus aus", Hardware.EnergieMac(batt, "System-wide power settings:\n lowpowermode         0\n"));
        Assert.Equal("Akku 100 %, lädt nicht · Energiesparmodus an",
            Hardware.EnergieMac("Now drawing from 'Battery Power'\n -InternalBattery-0 (id=99)\t100%; discharging; 5:00 remaining", " lowpowermode 1"));
        Assert.Equal("Netzbetrieb, kein Akku · Energiesparmodus unbekannt", Hardware.EnergieMac("Now drawing from 'AC Power'", null));
        // Gegenprobe: die Kennung des Akkus steht nie im Text
        Assert.DoesNotContain("12345678", Hardware.EnergieMac(batt, null), StringComparison.Ordinal);
    }

    [Fact]
    public void W4_WindowsSystem_WieDieKopfzeile()
    {
        Assert.Equal("Windows 11 (Build 26300)", Hardware.WindowsSystemText(new Version(10, 0, 26300)));
        Assert.Equal("Windows 11 (Build 22000)", Hardware.WindowsSystemText(new Version(10, 0, 22000)));
        // Gegenprobe: knapp unter 22000 ist Windows 10, genau wie die Kopfzeile (Problembericht.Systemangaben)
        Assert.Equal("Windows 10 (Build 21999)", Hardware.WindowsSystemText(new Version(10, 0, 21999)));
        Assert.Contains("v.Build >= 22000 ? \"11\"", File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.Core", "Diagnose", "Problembericht.cs")), StringComparison.Ordinal);
    }

    [Fact]
    public void W5_Platzhalter_Mainboard_MitGegenprobe()
    {
        Assert.Equal(("ASUSTeK COMPUTER INC.", "ROG STRIX X870E-E GAMING WIFI (Mainboard)"),
            Hardware.HerstellerModellWaehlen("ASUS", "System Product Name", "ASUSTeK COMPUTER INC.", "ROG STRIX X870E-E GAMING WIFI"));
        Assert.Equal(("Micro-Star International Co., Ltd.", "MAG B650 TOMAHAWK WIFI (MS-7D75) (Mainboard)"),
            Hardware.HerstellerModellWaehlen("To Be Filled By O.E.M.", "to be filled by o.e.m. ", "Micro-Star International Co., Ltd.", "MAG B650 TOMAHAWK WIFI (MS-7D75)"));
        Assert.Equal(("Gigabyte", null), Hardware.HerstellerModellWaehlen("Gigabyte", "Default string", "Default string", "Default string"));
        // Gegenprobe: echte Namen bleiben, auch wenn ein Mainboard bekannt ist
        Assert.Equal(("LENOVO", "21K5CTO1WW"), Hardware.HerstellerModellWaehlen("LENOVO", "21K5CTO1WW", "LENOVO", "21K5CTO1WW"));
        Assert.True(Hardware.IstPlatzhalter(" system product name "));
        Assert.False(Hardware.IstPlatzhalter("ROG STRIX"));
        var a = new Hardware.Angaben("ASUSTeK COMPUTER INC.", "ROG STRIX X870E-E GAMING WIFI (Mainboard)", "Windows 11 (Build 26300)",
            "AMD Ryzen 9 9950X3D 16-Core Processor", 16, 32, "x64", 62 * Gb, 40 * Gb, null, null, null, null, null);
        Assert.Contains("Hersteller und Modell: ASUSTeK COMPUTER INC. ROG STRIX X870E-E GAMING WIFI (Mainboard)", Hardware.Zeilen(a, []));
    }

    [Fact]
    public void M1_MacKopfzeile_macOS_WieZeileSystem()
    {
        Assert.Equal("PC · macOS 15.8.2 (x86_64)", Problembericht.GeraetText("PC", ("macOS", "15.8.2", "x86_64")));
        var quelle = File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.Core", "Diagnose", "Problembericht.cs"));
        Assert.Contains("OperatingSystem.IsMacOS() ? \"macOS\" : \"Linux\"", quelle, StringComparison.Ordinal);
        // Gegenprobe: das alte „Darwin“ steht nicht mehr in der Kopfzeile
        Assert.DoesNotContain("? \"Darwin\" :", quelle, StringComparison.Ordinal);
    }

    [Fact]
    public void M2_MacArbeitsspeicherFrei_AusVmStat()
    {
        const string vm = "Mach Virtual Memory Statistics: (page size of 4096 bytes)\nPages free:                               12345.\n"
            + "Pages active:                            400000.\nPages inactive:                          200000.\nPages speculative:                        5000.\n";
        Assert.Equal((12345L + 200000 + 5000) * 4096, Hardware.VmStatFrei(vm));
        Assert.Equal(16384L * 10, Hardware.VmStatFrei("(page size of 16384 bytes)\nPages free: 10."));
        // Gegenproben: ohne Seitengroesse oder ohne freie Seiten unbekannt
        Assert.Null(Hardware.VmStatFrei("Pages free: 10."));
        Assert.Null(Hardware.VmStatFrei("(page size of 4096 bytes)\nPages active: 10."));
        Assert.Null(Hardware.VmStatFrei(null));
    }

    [Fact]
    public void M3L4_Bildrate_MacUndLinux()
    {
        Assert.Equal(164.96, Hardware.XrandrBildrate("Screen 0: minimum 16 x 16\nDP-1 connected primary 2560x1440+0+0\n   2560x1440    164.96*+  59.95  \n   1920x1080     60.00 "));
        Assert.Equal(60, Hardware.XrandrBildrate("   1920x1080     60.00*+"));
        // Gegenprobe: ohne aktiven Modus (kein „*“) unbekannt
        Assert.Equal(0, Hardware.XrandrBildrate("   1920x1080     60.00 +  50.00"));
        Assert.Equal(0, Hardware.XrandrBildrate(null));
        var dienst = File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.App", "Programm", "HardwareDienst.cs"));
        Assert.Contains("Hardware.BildrateDesBildschirms(", dienst, StringComparison.Ordinal);
    }

    [Fact]
    public void L1_SystemZeile_Distribution_FilterNurEchteNamen()
    {
        const string osRelease = "NAME=\"Bazzite\"\nVERSION_ID=\"43\"\nID=bazzite\nPRETTY_NAME=\"Bazzite 43 (FROM Fedora Kinoite)\"\n";
        Assert.Equal("Bazzite 43 (FROM Fedora Kinoite)", Hardware.DistributionAus(osRelease));
        Assert.Equal("Bazzite 43", Hardware.DistributionAus("NAME=Bazzite\nVERSION_ID=43"));
        Assert.Null(Hardware.DistributionAus(""));
        var system = Hardware.LinuxSystemText(Hardware.DistributionAus(osRelease), "6.17.7-ogc3.1.fc43.x86_64");
        Assert.Equal("Bazzite 43 (FROM Fedora Kinoite) (Kernel 6.17.7-ogc3.1.fc43.x86_64)", system);
        // Benutzer „bazzite“ = Wort des Systems: die Zeile bleibt (vorher stand dort „<entfernt>“)
        var woerter = new[] { "bazzite", "Bazzite", "43", "FROM", "Fedora", "Kinoite" };
        Assert.Empty(Hardware.Verboten("bazzite", woerter));
        var a = new Hardware.Angaben("QEMU", "Standard PC", system, null, 8, 8, "x64", null, null, null, null, null, null, null);
        Assert.Contains("System: " + system, Hardware.Zeilen(a, Hardware.Verboten("bazzite", woerter)));
        // Gegenprobe: ein echter Benutzername in der Zeile faellt weiter
        Assert.Equal(["nico"], Hardware.Verboten("nico", woerter));
        Assert.Contains("System: Bazzite <entfernt> (Kernel 6.17.7)", Hardware.Zeilen(a with { System = "Bazzite nico (Kernel 6.17.7)" }, Hardware.Verboten("nico", woerter)));
        Assert.Empty(Hardware.Verboten("ab", []));
    }

    [Fact]
    public void L2_LinuxKopfzeile_MitDistribution()
    {
        Assert.Equal("PC · Linux Bazzite 43 (FROM Fedora Kinoite) (x86_64)", Problembericht.GeraetText("PC", ("Linux", "Bazzite 43 (FROM Fedora Kinoite)", "x86_64")));
        Assert.Contains("kern = Hardware.Distribution() ?? string.Join(' ', teile);",
            File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.Core", "Diagnose", "Problembericht.cs")), StringComparison.Ordinal);
    }

    [Fact]
    public void L3_FreierSpeicher_LaengsterEinhaengepunkt_UndVerweise()
    {
        (string, long, long)[] laufwerke = [("/", 0, 0), ("/var", 300 * Gb, 900 * Gb), ("/var/home", 400 * Gb, 950 * Gb), ("/boot", 1 * Gb, 2 * Gb)];
        Assert.Equal((400 * Gb, 950 * Gb), Hardware.LaufwerkFuer("/var/home/nico/.local/share/fachinformatiker-lernplattform", laufwerke));
        Assert.Equal((300 * Gb, 900 * Gb), Hardware.LaufwerkFuer("/var/lib", laufwerke));
        // Gegenproben: „/var/homex“ gehoert nicht zu „/var/home“; „/“ ohne Groesse zaehlt nicht
        Assert.Equal((300 * Gb, 900 * Gb), Hardware.LaufwerkFuer("/var/homex/a", laufwerke));
        Assert.Null(Hardware.LaufwerkFuer("/home/nico", laufwerke));
        // Verweis /home -> /var/home wird aufgeloest (nur Linux und Mac: dort ruft Platte PfadAufloesen auf, Pfade mit „/“;
        // Windows nutzt den Laufwerksbuchstaben, Lauf 1387 Windows Einzeltests)
        if (OperatingSystem.IsWindows())
        {
            var text = File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.Core", "Diagnose", "Hardware.cs"));
            var zweig = text.IndexOf("if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())", text.IndexOf("Platte(string ordner)", StringComparison.Ordinal), StringComparison.Ordinal);
            Assert.True(zweig > 0 && zweig < text.IndexOf("PfadAufloesen(", zweig, StringComparison.Ordinal), "PfadAufloesen nur im Zweig Linux/Mac");
            return;
        }
        var wurzel = Directory.CreateTempSubdirectory("p490_pfad_").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(wurzel, "var", "home", "nico"));
            Directory.CreateSymbolicLink(Path.Combine(wurzel, "home"), Path.Combine(wurzel, "var", "home"));
            // der Ordner fuer Temporaeres kann selbst ein Verweis sein (Mac: /var -> /private/var, Lauf 1389)
            var echt = Hardware.PfadAufloesen(wurzel);
            Assert.Equal(Path.Combine(echt, "var", "home", "nico", "daten"), Hardware.PfadAufloesen(Path.Combine(wurzel, "home", "nico", "daten")));
            Assert.Equal(Path.Combine(echt, "var", "home"), Hardware.PfadAufloesen(Path.Combine(wurzel, "var", "home")));
            Assert.NotEqual(Path.Combine(echt, "home", "nico", "daten"), Hardware.PfadAufloesen(Path.Combine(wurzel, "home", "nico", "daten")));
        }
        finally
        {
            Directory.Delete(wurzel, true);
        }
    }

    [Fact]
    public void L6_VirtuelleMaschine_MitGegenprobe()
    {
        Assert.True(Hardware.IstVirtuell("QEMU", "Standard PC (Q35 + ICH9, 2009)"));
        Assert.True(Hardware.IstVirtuell("innotek GmbH", "VirtualBox"));
        Assert.True(Hardware.IstVirtuell("VMware, Inc.", "VMware20,1"));
        Assert.True(Hardware.IstVirtuell("Microsoft Corporation", "Virtual Machine"));
        // Gegenproben: echte Geraete (auch Microsoft Surface) ohne Zusatz
        Assert.False(Hardware.IstVirtuell("Microsoft Corporation", "Surface Laptop 7"));
        Assert.False(Hardware.IstVirtuell("ASUSTeK COMPUTER INC.", "ROG STRIX X870E-E GAMING WIFI (Mainboard)"));
        Assert.False(Hardware.IstVirtuell("Apple", "MacBookPro13,2"));
        var a = new Hardware.Angaben("QEMU", "Standard PC (Q35 + ICH9, 2009) " + Hardware.VirtuellZusatz, null, null, null, null, null, null, null, null, null, null, null, null);
        Assert.Contains("Hersteller und Modell: QEMU Standard PC (Q35 + ICH9, 2009) · virtuelle Maschine", Hardware.Zeilen(a, []));
    }

    [Fact]
    public void T2_Geraetename_NichtGelesen()
    {
        // T2 (P12-515) bewusst weggelassen: Settings.Global.DEVICE_NAME ist der Name, den der Nutzer vergibt („Nicos Tablet“),
        // und laesst sich nicht sicher von einem Werksnamen trennen; der Block liest nie einen Geraetenamen (P12-499)
        var android = File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.Android", "GeraetZusatz.cs"));
        Assert.DoesNotContain("DEVICE_NAME", android, StringComparison.Ordinal);
        Assert.DoesNotContain("DeviceName", android, StringComparison.Ordinal);
    }

    /// <summary>
    /// Datenschutz (A3, P12-512 W5): der PC-Teil liest nie Seriennummer, UUID, Asset-Tag oder Rechnernamen. Gegenprobe: die
    /// Pruefung findet jedes verbotene Wort.
    /// </summary>
    [Fact]
    public void Datenschutz_PcTeil_OhneSeriennummer_MitGegenprobe()
    {
        foreach (var datei in new[] { "Hardware.cs", "Hardware.Pc.cs" })
        {
            var text = File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.Core", "Diagnose", datei));
            Assert.Empty(Verboten(text));
        }
        var pc = File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.Core", "Diagnose", "Hardware.Pc.cs"));
        Assert.Contains("BaseBoardProduct", pc, StringComparison.Ordinal);
        Assert.Contains("board_name", pc, StringComparison.Ordinal);
        Assert.Equal(["BaseBoardSerial", "product_uuid", "board_asset_tag", "MachineName"],
            Verboten("BaseBoardSerial product_uuid board_asset_tag Environment.MachineName"));
    }

    /// <summary>
    /// Auf dem laufenden System (in den Windows-Jobs Windows, sonst Linux bzw. Mac): die Teile des eigenen Systems liefern Werte.
    /// </summary>
    [Fact]
    public void Live_DiesesSystem_LiefertSeineTeile()
    {
        var ordner = Directory.CreateTempSubdirectory("p490_live_").FullName;
        try
        {
            var a = Hardware.Sammeln(ordner, null, null, null, null);
            var zeilen = Hardware.Zeilen(a, []);
            if (OperatingSystem.IsWindows())
            {
                Assert.NotNull(a.Kerne);
                Assert.InRange(a.Kerne!.Value, 1, a.Threads ?? int.MaxValue);
                Assert.Matches(@"^Windows 1[01] \(Build \d+\)$", a.System);
                Assert.Matches(@"Energiesparmodus (an|aus)$", a.Energie);
                Assert.False(Hardware.IstPlatzhalter(a.Modell) && a.Modell is not null);
            }
            else if (OperatingSystem.IsLinux())
            {
                Assert.Equal(Directory.Exists("/sys/class/power_supply"), a.Energie is not null);
            }
            else if (OperatingSystem.IsMacOS())
            {
                Assert.Contains("Energiesparmodus", a.Energie, StringComparison.Ordinal);
            }
            Assert.Contains(zeilen, z => z.StartsWith("Energie: ", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(ordner, true);
        }
    }

    private static List<string> Verboten(string text) =>
    [
        .. new[]
        {
            "BaseBoardSerial", "SystemSerial", "SerialNumber", "product_serial", "board_serial", "chassis_serial", "product_uuid",
            "board_asset_tag", "chassis_asset_tag", "IOPlatformUUID", "IOPlatformSerialNumber", "MachineName", "ComputerName",
            "GetComputerName", "Win32_BIOS",
        }.Where(w => text.Contains(w, StringComparison.Ordinal)),
    ];

    private static byte[] Puffer(IEnumerable<(int Art, int Groesse)> eintraege)
    {
        var liste = new List<byte>();
        foreach (var (art, groesse) in eintraege)
        {
            var e = new byte[Math.Max(groesse, 8)];
            BitConverter.GetBytes(art).CopyTo(e, 0);
            BitConverter.GetBytes(groesse).CopyTo(e, 4);
            liste.AddRange(e);
        }
        return [.. liste];
    }

    private static void Schreiben(string ps, string name, params (string Datei, string Wert)[] werte)
    {
        var o = Path.Combine(ps, name);
        Directory.CreateDirectory(o);
        foreach (var (datei, wert) in werte)
        {
            File.WriteAllText(Path.Combine(o, datei), wert + "\n");
        }
    }

    private static string Wurzel()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        return ordner!.FullName;
    }
}
