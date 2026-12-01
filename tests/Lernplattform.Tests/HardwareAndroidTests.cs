using System.Runtime.InteropServices;
using Lernplattform.Core.Diagnose;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung P12-506 (Nicos Testbericht S24 Ultra, A 1.33.0): Luecken im Block „Gerät und Hardware“ auf Android.
/// Je Punkt ein Test mit festen Werten (die Rohwerte liest auf dem Geraet <c>GeraetZusatz.cs</c>, hier nur der Text-Aufbau):
/// (1) Kopfzeile „Handy · Android 17 (API 37) · arm64“ statt „Handy · Linux (API (aarch64)“,
/// (2) Chip aus SOC_MANUFACTURER/SOC_MODEL/HARDWARE, Kerne und hoechster Takt je Kern aus /sys,
/// (3) freier Speicher ueber StatFs (mit Gesamtgroesse), (4) Bildschirm mit Bildpunkten, dpi, Hz aktuell/hoechstens, Schriftfaktor,
/// (5) letzte Grafik aus spiel_bilder.log „aus früherer Sitzung“, (6) Energiesparmodus, Waermestufe, Akku und Laden.
/// Datenschutz wie P12-499: kein Geraetename, keine Seriennummer, keine Kennung (Quelltext-Pruefung mit Gegenprobe).
/// </summary>
public class HardwareAndroidTests
{
    private const long Gb = 1024L * 1024 * 1024;

    private static Hardware.Angaben Leer() => new(null, null, null, null, null, null, null, null, null, null, null, null, null, null);

    [Fact]
    public void Punkt1_Kopfzeile_AndroidVersionUndArchitektur()
    {
        var text = Problembericht.GeraetTextAndroid("Handy", "Android 17 (API 37)", Architecture.Arm64);
        Assert.Equal("Handy · Android 17 (API 37) · arm64", text);
        Assert.DoesNotContain("Linux", text, StringComparison.Ordinal);
        Assert.Equal("Android 16 (API 36) · x64", Problembericht.GeraetTextAndroid("", " Android 16 (API 36) ", Architecture.X64));
        // Gegenprobe: der alte Weg ueber die uname-Teile ergab mit den Teilen von Android die kaputte Zeile aus Nicos Bericht
        Assert.Equal("Handy · Linux (API (aarch64)", Problembericht.GeraetText("Handy", ("Linux", "(API", "aarch64")));
    }

    [Fact]
    public void Punkt2_ChipText()
    {
        Assert.Equal("QTI SM8650 (Hardware qcom)", Hardware.ProzessorText("QTI", "SM8650", "qcom"));
        Assert.Equal("Samsung s5e8835 (Hardware s5e8835)", Hardware.ProzessorText("Samsung", "s5e8835", "s5e8835"));
        Assert.Equal("Hardware ranchu", Hardware.ProzessorText(null, "unknown", "ranchu"));
        Assert.Equal("QTI SM8650", Hardware.ProzessorText(" QTI ", "SM8650", " "));
        Assert.Null(Hardware.ProzessorText("unknown", "UNKNOWN", null));
    }

    [Fact]
    public void Punkt2_KerneUndTakt_AusSys()
    {
        using var temp = new TempOrdner();
        File.WriteAllText(Path.Combine(temp.Pfad, "present"), "0-7\n");
        // S24 Ultra (Snapdragon 8 Gen 3): 2 kleine, 3+2 mittlere, 1 grosser Kern (kHz wie in cpuinfo_max_freq)
        long[] khz = [2_265_600, 2_265_600, 2_956_800, 2_956_800, 2_956_800, 3_148_800, 3_148_800, 3_398_400];
        for (var i = 0; i < khz.Length; i++)
        {
            var ordner = Directory.CreateDirectory(Path.Combine(temp.Pfad, "cpu" + i, "cpufreq")).FullName;
            File.WriteAllText(Path.Combine(ordner, "cpuinfo_max_freq"), khz[i] + "\n");
        }
        var (kerne, takt) = Hardware.KerneAusSys(temp.Pfad);
        Assert.Equal(8, kerne);
        Assert.Equal("1× 3,4 GHz, 2× 3,1 GHz, 3× 3,0 GHz, 2× 2,3 GHz", takt);
        // ein Kern ohne Wert zaehlt als unbekannt
        File.Delete(Path.Combine(temp.Pfad, "cpu7", "cpufreq", "cpuinfo_max_freq"));
        Assert.Equal("2× 3,1 GHz, 3× 3,0 GHz, 2× 2,3 GHz, 1× unbekannt", Hardware.KerneAusSys(temp.Pfad).Takt);
        // ohne present: nichts bekannt, kein Absturz
        File.Delete(Path.Combine(temp.Pfad, "present"));
        Assert.Equal((null, null), Hardware.KerneAusSys(temp.Pfad));
    }

    [Fact]
    public void Punkt2_Bereiche()
    {
        Assert.Equal([0, 1, 2, 3, 6, 7], Hardware.Bereiche("0-3,6-7"));
        Assert.Equal([0], Hardware.Bereiche("0"));
        Assert.Null(Hardware.Bereiche("a-b"));
        Assert.Null(Hardware.Bereiche("5-2"));
        Assert.Null(Hardware.TaktText([null, null]));
    }

    /// <summary>
    /// Sammelliste 489 (Lauf 1380): der Emulator meldet einen winzigen Takt, der Block zeigte „2× 0,0 GHz“. Werte unter 0,1 GHz
    /// zaehlen als unbekannt; Gegenprobe: genau 0,1 GHz und echte Werte bleiben.
    /// </summary>
    [Fact]
    public void Sammelliste489_TaktUnter0_1GHz_Unbekannt_MitGegenprobe()
    {
        Assert.Null(Hardware.TaktText([1_000, 1]));
        Assert.Null(Hardware.TaktText([99_999, null]));
        Assert.Equal("1× 3,1 GHz, 1× unbekannt", Hardware.TaktText([3_100_000, 50_000]));
        // Gegenprobe: an der Grenze und darueber ein echter Wert
        Assert.Equal("1× 0,1 GHz", Hardware.TaktText([100_000]));
        Assert.Equal("2× 2,3 GHz", Hardware.TaktText([2_300_000, 2_300_000]));
    }

    [Fact]
    public void Punkt2_Prozessorzeile_MitTakt()
    {
        var z = Hardware.Zeilen(Leer() with { Prozessor = "QTI SM8650 (Hardware qcom)", Kerne = 8, Threads = 8, Architektur = "arm64", Takt = "1× 3,4 GHz, 7× 3,0 GHz" }, []);
        Assert.Contains("Prozessor: QTI SM8650 (Hardware qcom) · 8 Kerne, 8 Threads · arm64 · höchster Takt 1× 3,4 GHz, 7× 3,0 GHz", z);
        // ohne Takt bleibt die Zeile wie bisher (PC)
        Assert.Contains("Prozessor: unbekannt · Kerne unbekannt, Threads unbekannt · unbekannt", Hardware.Zeilen(Leer(), []));
    }

    [Fact]
    public void Punkt3_Speicher_MitGesamt_UndZusatzGehtVor()
    {
        var a = Leer() with { PlatteFrei = 5 * Gb, PlatteGesamt = 10 * Gb };
        var z = Hardware.MitZusatz(a, new Hardware.Zusatz(PlatteFrei: 180 * Gb + Gb / 2, PlatteGesamt: 476 * Gb));
        Assert.Contains("Freier Speicher im Datenordner: 180,5 GB von 476,0 GB", Hardware.Zeilen(z, []));
        // Android gibt nichts her: der gesammelte Wert bleibt
        Assert.Contains("Freier Speicher im Datenordner: 5,0 GB von 10,0 GB", Hardware.Zeilen(Hardware.MitZusatz(a, new Hardware.Zusatz()), []));
        // ohne Gesamtgroesse wie bisher
        Assert.Contains("Freier Speicher im Datenordner: 5,0 GB", Hardware.Zeilen(Leer() with { PlatteFrei = 5 * Gb }, []));
    }

    [Fact]
    public void Punkt4_Bildschirm()
    {
        Assert.Equal("1440 × 3120 Bildpunkte, 505 dpi (Skalierung 316 %), 120 Hz (höchstens 120 Hz), Systemschrift 100 %, hoch",
            Hardware.BildschirmText(1440, 3120, 505, 120.00001, 120, 1.0f));
        Assert.Equal("1920 × 1200 Bildpunkte, 240 dpi (Skalierung 150 %), 60 Hz (höchstens 60 Hz), Systemschrift 115 %, quer",
            Hardware.BildschirmText(1920, 1200, 240, 59.999, 60.0, 1.15f));
        Assert.Equal("Bildpunkte unbekannt, Dichte unbekannt, Bildrate unbekannt, Systemschrift unbekannt", Hardware.BildschirmText(0, 0, 0, 0, 0, 0));
        // der Bildschirm von Android geht vor dem der Oberflaeche
        var z = Hardware.MitZusatz(Leer() with { Bildschirm = "Fenster 400 × 800" }, new Hardware.Zusatz(Bildschirm: "1440 × 3120 Bildpunkte"));
        Assert.Contains("Bildschirm: 1440 × 3120 Bildpunkte", Hardware.Zeilen(z, []));
    }

    [Fact]
    public void Punkt5_LetzteGrafik_AusFruehererSitzung()
    {
        const string Log = "Bilder des Spiels\nGPU 3D = …\nGrafik: OpenGL ES 3.2 · Adreno (TM) 750 · OpenGL ES 3.2 V@0762.10 · Bild im Oberflächen-Thread: nein · 3D-Ausgabe: Ring ohne Kopie\r\n"
            + "Android 17 (API 37), Bildwiederholrate 120 Hz\n12:00:00 60 Bilder\n";
        Assert.Equal("OpenGL ES 3.2 · Adreno (TM) 750 · OpenGL ES 3.2 V@0762.10 (aus früherer Sitzung)", Hardware.LetzteGrafik(Log));
        Assert.Null(Hardware.LetzteGrafik("ohne Grafik-Zeile\n"));
        Assert.Null(Hardware.LetzteGrafik(null));
        using var temp = new TempOrdner();
        // ohne Datei: der Hinweis der App
        Assert.Equal("noch nicht geöffnet", Hardware.GrafikOderFrueher(null, temp.Pfad, "noch nicht geöffnet"));
        File.WriteAllText(Path.Combine(temp.Pfad, Core.Spiel.Probe.BildZeiten.DateiName), Log);
        Assert.Equal("OpenGL ES 3.2 · Adreno (TM) 750 · OpenGL ES 3.2 V@0762.10 (aus früherer Sitzung)",
            Hardware.GrafikOderFrueher(null, temp.Pfad, "noch nicht geöffnet"));
        // diese Sitzung geht vor
        Assert.Equal("OpenGL ES 3.2 · Mali-G68", Hardware.GrafikOderFrueher("OpenGL ES 3.2 · Mali-G68", temp.Pfad, "noch nicht geöffnet"));
    }

    [Fact]
    public void Punkt6_Energie()
    {
        Assert.Equal("Energiesparmodus aus · Wärmestufe 0 (keine) · Akku 85 %, lädt", Hardware.EnergieText(false, 0, 85, true));
        Assert.Equal("Energiesparmodus an · Wärmestufe 3 (stark) · Akku 7 %, lädt nicht", Hardware.EnergieText(true, 3, 7, false));
        Assert.Equal("Energiesparmodus unbekannt · Wärmestufe unbekannt · Akku unbekannt, Laden unbekannt", Hardware.EnergieText(null, null, null, null));
        Assert.Equal("Akku unbekannt, lädt", Hardware.EnergieText(null, null, -1, true).Split(" · ")[2]);
        Assert.Equal("6 (Abschaltung)", Hardware.WaermeName(6));
        Assert.Equal("9 (unbekannt)", Hardware.WaermeName(9));
        // PC: die Zeile steht da, sagt aber „unbekannt“
        Assert.Contains("Energie: unbekannt", Hardware.Zeilen(Leer(), []));
    }

    /// <summary>Der ganze Block, wie er auf Nicos S24 Ultra aussehen soll (feste Werte; Liste fuer die Meldung).</summary>
    [Fact]
    public void Beispiel_S24Ultra_GanzerBlock()
    {
        var a = Hardware.MitZusatz(
            new Hardware.Angaben("samsung", "SM-S928B", "Android 17 (API 37)", null, 8, 8, "arm64", 12 * Gb, 5 * Gb, null,
                Hardware.LetzteGrafik("Grafik: OpenGL ES 3.2 · Adreno (TM) 750 · OpenGL ES 3.2 · Bild im Oberflächen-Thread: nein"),
                null, "Grafikstufe mittel", "in dieser Sitzung noch nicht gespielt", Takt: "1× 3,4 GHz, 2× 3,1 GHz, 3× 3,0 GHz, 2× 2,3 GHz"),
            new Hardware.Zusatz(Hardware.ProzessorText("QTI", "SM8650", "qcom"), 180 * Gb, 476 * Gb,
                Hardware.BildschirmText(1440, 3120, 505, 120, 120, 1.0), Hardware.EnergieText(false, 0, 85, false)));
        Assert.Equal(
        [
            "",
            Hardware.Titel,
            "Hersteller und Modell: samsung SM-S928B",
            "System: Android 17 (API 37)",
            "Prozessor: QTI SM8650 (Hardware qcom) · 8 Kerne, 8 Threads · arm64 · höchster Takt 1× 3,4 GHz, 2× 3,1 GHz, 3× 3,0 GHz, 2× 2,3 GHz",
            "Arbeitsspeicher: 12,0 GB gesamt, 5,0 GB frei",
            "Freier Speicher im Datenordner: 180,0 GB von 476,0 GB",
            "Grafik: OpenGL ES 3.2 · Adreno (TM) 750 · OpenGL ES 3.2 (aus früherer Sitzung)",
            "Bildschirm: 1440 × 3120 Bildpunkte, 505 dpi (Skalierung 316 %), 120 Hz (höchstens 120 Hz), Systemschrift 100 %, hoch",
            "Energie: Energiesparmodus aus · Wärmestufe 0 (keine) · Akku 85 %, lädt nicht",
            "Einstellungen: Grafikstufe mittel",
            "Spiel: in dieser Sitzung noch nicht gespielt",
        ], Hardware.Zeilen(a, []));
    }

    /// <summary>
    /// Datenschutz (P12-499/P12-506): der Android-Teil liest keine Kennung. Verboten im Quelltext sind Seriennummer, ANDROID_ID,
    /// Settings.Secure, Build.Device/Host/Fingerprint/Id/User/Board, Telefon- und Netz-Kennungen. Gegenprobe: die Pruefung findet sie.
    /// </summary>
    [Fact]
    public void Datenschutz_AndroidTeil_OhneKennung_MitGegenprobe()
    {
        var pfad = Path.Combine(Wurzel(), "src", "Lernplattform.Android", "GeraetZusatz.cs");
        var quelltext = File.ReadAllText(pfad);
        Assert.Empty(Verboten(quelltext));
        Assert.Contains("Build.SocModel", quelltext, StringComparison.Ordinal);
        Assert.Contains("StatFs", quelltext, StringComparison.Ordinal);
        Assert.Equal(["Serial", "ANDROID_ID"], Verboten("var s = Build.Serial; var k = Settings.Secure.ANDROID_ID;").Take(2));
        // beide Android-Projekte nutzen den Teil (Werkzeug ueber eine verknuepfte Datei)
        Assert.Contains("GeraetZusatz.Einrichten(this)", File.ReadAllText(Path.Combine(Wurzel(), "src", "Lernplattform.Android", "MainActivity.cs")), StringComparison.Ordinal);
        Assert.Contains("GeraetZusatz.Einrichten(this)", File.ReadAllText(Path.Combine(Wurzel(), "src", "Stadtbau.Android", "MainActivity.cs")), StringComparison.Ordinal);
        Assert.Contains("GeraetZusatz.cs", File.ReadAllText(Path.Combine(Wurzel(), "src", "Stadtbau.Android", "Stadtbau.Android.csproj")), StringComparison.Ordinal);
    }

    private static List<string> Verboten(string text) =>
    [
        .. new[]
        {
            "Serial", "ANDROID_ID", "AndroidId", "Settings.Secure", "Build.Device", "Build.Host", "Build.Fingerprint", "Build.Id",
            "Build.User", "Build.Board", "Imei", "DeviceId", "TelephonyManager", "WifiManager", "BluetoothAdapter", "AccountManager",
        }.Where(w => text.Contains(w, StringComparison.Ordinal)),
    ];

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
