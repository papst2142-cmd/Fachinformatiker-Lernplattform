using System.Runtime.InteropServices;
using System.Text;
using static Lernplattform.Spiel.VulkanRoh;

namespace Lernplattform.Spiel.Vulkan;

/// <summary>Fehler im Vulkan-Weg (Anlegen, Geraet verloren, Zeitueberschreitung): die Flaeche zeichnet danach mit OpenGL.</summary>
internal sealed class VulkanFehler(string text) : Exception(text);

/// <summary>Wie das 3D-Bild an die Oberflaeche geht (je System).</summary>
internal enum VulkanTeilen
{
    /// <summary>Linux: Speicher als Datei-Griff (external_memory_fd) in eine OpenGL-Textur.</summary>
    Fd,

    /// <summary>Android: AHardwareBuffer, in OpenGL ES als EGL-Bild.</summary>
    AndroidPuffer,

    /// <summary>Windows: geteilte Direct3D-11-Textur, in ANGLE als Pbuffer.</summary>
    D3d11,

    /// <summary>Mac: IOSurface (MoltenVK), in OpenGL als Rechteck-Textur.</summary>
    IoSurface,

    /// <summary>Ohne Teilen: das Bild geht ueber einen sichtbaren Puffer als Kopie in die Textur der Oberflaeche.</summary>
    Kopie,
}

/// <summary>
/// Welle Grafik G4b (A 1.52.0, Weisung P12-684, Nico 1a, 4a): das Vulkan-Geraet des Zeichenwegs mit eigenen Aufrufen (keine
/// Fremdbibliothek). Haelt Instanz, Geraet, Warteschlange, Speicher und die Abschnitte (je abgeschickter Folge von Befehlen ein
/// Zaun; hoechstens <see cref="Abschnitte"/> gleichzeitig unterwegs). Jeder Fehler wirft <see cref="VulkanFehler"/>.
/// </summary>
internal sealed unsafe partial class VulkanGeraet : IDisposable
{
    /// <summary>So viele Abschnitte (Bilder) duerfen gleichzeitig unterwegs sein (wie der Ring: 3).</summary>
    public const int Abschnitte = 3;

    /// <summary>Hoechstens so lange wird auf die Grafikkarte gewartet (danach Fehler „Zeitueberschreitung“, Rueckfall auf OpenGL).</summary>
    public static readonly TimeSpan Wartegrenze = TimeSpan.FromSeconds(3);

    private nint _bib;
    private delegate* unmanaged<nint, byte*, nint> _gipa;
    private delegate* unmanaged<nint, byte*, nint> _gdpa;
    private readonly Dictionary<string, nint> _funktionen = [];

    public nint Instanz { get; private set; }

    public nint Physisch { get; private set; }

    public nint Geraet { get; private set; }

    public nint Schlange { get; private set; }

    public uint Familie { get; private set; }

    /// <summary>Name des Geraets und Treiber fuer Bericht und Zeile „Zeichenweg“.</summary>
    public string Name { get; private set; } = "";

    /// <summary>Vulkan-Version des Geraets.</summary>
    public string ApiVersion { get; private set; } = "";

    /// <summary>Geraet ist ein Prozessor (lavapipe, SwiftShader).</summary>
    public bool OhneGrafikkarte { get; private set; }

    public bool Anisotropie { get; private set; }

    public bool Bc { get; private set; }

    public bool Astc { get; private set; }

    /// <summary>Tiefenformat (24 Bit oder mehr) und seine Bits.</summary>
    public uint Tiefenformat { get; private set; }

    public int TiefeBits { get; private set; }

    public VulkanTeilen Teilen { get; }

    /// <summary>UUID von Geraet und Treiber (Linux: muss zu OpenGL passen) und LUID (Windows: Adapter fuer Direct3D 11).</summary>
    public byte[] GeraetUuid { get; } = new byte[16];

    public byte[] TreiberUuid { get; } = new byte[16];

    public byte[] Luid { get; } = new byte[8];

    public bool LuidGueltig { get; private set; }

    private readonly uint[] _speicherArten = new uint[32];
    private uint _speicherArtenZahl;

    /// <summary>Ist das Geraet verloren (oder ein anderer schwerer Fehler)? Dann nur noch freigeben.</summary>
    public string? Kaputt { get; private set; }

    public VulkanGeraet(VulkanTeilen teilen)
    {
        Teilen = teilen;
        try
        {
            Anlegen();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    // ---- Funktionen ------------------------------------------------------------------------------------------------------

    /// <summary>Funktion der Instanz (vkGetInstanceProcAddr); 0 = fehlt.</summary>
    public nint FI(string name)
    {
        var b = Encoding.ASCII.GetBytes(name + "\0");
        fixed (byte* p = b)
        {
            return _gipa(Instanz, p);
        }
    }

    /// <summary>Funktion des Geraets (gemerkt); fehlt sie, Fehler.</summary>
    public nint F(string name)
    {
        lock (_funktionen)
        {
            if (_funktionen.TryGetValue(name, out var f))
            {
                return f;
            }
            var b = Encoding.ASCII.GetBytes(name + "\0");
            fixed (byte* p = b)
            {
                f = Geraet != 0 && _gdpa != null ? _gdpa(Geraet, p) : 0;
                if (f == 0)
                {
                    f = _gipa(Instanz, p);
                }
            }
            if (f == 0)
            {
                throw new VulkanFehler("Funktion fehlt: " + name);
            }
            _funktionen[name] = f;
            return f;
        }
    }

    /// <summary>Ergebnis pruefen: Fehler wirft, Geraet verloren merkt sich das Geraet.</summary>
    public void P(int rc, string was)
    {
        if (rc >= 0)
        {
            return;
        }
        var text = was + " (" + Fehlername(rc) + ")";
        if (rc == -4)
        {
            Kaputt = "Geraet verloren: " + text;
        }
        throw new VulkanFehler(text);
    }

    public static string Fehlername(int rc) => rc switch
    {
        -1 => "kein Speicher (Rechner)",
        -2 => "kein Speicher (Grafik)",
        -3 => "Anlegen fehlgeschlagen",
        -4 => "Geraet verloren",
        -6 => "Schicht fehlt",
        -7 => "Erweiterung fehlt",
        -8 => "Eigenschaft fehlt",
        -9 => "Treiber zu alt",
        -11 => "Format nicht unterstuetzt",
        2 => "Zeitueberschreitung",
        _ => "Fehler " + rc.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    // ---- Anlegen ---------------------------------------------------------------------------------------------------------

    /// <summary>Noetige Geraete-Erweiterungen je Weg (Rest optional).</summary>
    public static string[] Pflicht(VulkanTeilen teilen) => teilen switch
    {
        VulkanTeilen.Fd => ["VK_KHR_external_memory", "VK_KHR_external_memory_fd"],
        VulkanTeilen.AndroidPuffer => ["VK_KHR_external_memory", "VK_ANDROID_external_memory_android_hardware_buffer", "VK_EXT_queue_family_foreign",
            "VK_KHR_sampler_ycbcr_conversion", "VK_KHR_dedicated_allocation"],
        VulkanTeilen.D3d11 => ["VK_KHR_external_memory", "VK_KHR_external_memory_win32", "VK_KHR_dedicated_allocation"],
        VulkanTeilen.IoSurface => ["VK_EXT_metal_objects"],
        _ => [],
    };

    private void Anlegen()
    {
        foreach (var name in Bibliotheken())
        {
            if (NativeLibrary.TryLoad(name, out _bib)
                || (name == MoltenVk && NativeLibrary.TryLoad(name, typeof(VulkanGeraet).Assembly, null, out _bib)))
            {
                break;
            }
        }
        if (_bib == 0 || !NativeLibrary.TryGetExport(_bib, "vkGetInstanceProcAddr", out var gipa))
        {
            throw new VulkanFehler("keine Vulkan-Bibliothek");
        }
        _gipa = (delegate* unmanaged<nint, byte*, nint>)gipa;
        InstanzAnlegen();
        GeraetWaehlen();
        GeraetAnlegen();
        AbschnitteAnlegen();
    }

    private List<string> InstanzErweiterungen()
    {
        var liste = new List<string>();
        var f = (delegate* unmanaged<byte*, uint*, byte*, int>)FI("vkEnumerateInstanceExtensionProperties");
        if (f == null)
        {
            return liste;
        }
        uint n = 0;
        f(null, &n, null);
        var daten = new byte[(int)n * 260];
        fixed (byte* p = daten)
        {
            f(null, &n, p);
            for (var i = 0; i < n; i++)
            {
                liste.Add(Text(p + (i * 260), 256));
            }
        }
        return liste;
    }

    private void InstanzAnlegen()
    {
        var vorhanden = InstanzErweiterungen();
        var wunsch = new List<string>();
        uint flags = 0;
        if (vorhanden.Contains("VK_KHR_portability_enumeration"))
        {
            // MoltenVK (Mac): Geraete mit Teil-Vulkan nur mit dieser Erweiterung sichtbar
            wunsch.Add("VK_KHR_portability_enumeration");
            flags |= 1;
        }
        foreach (var e in new[] { "VK_KHR_get_physical_device_properties2", "VK_KHR_external_memory_capabilities" })
        {
            if (vorhanden.Contains(e))
            {
                wunsch.Add(e);
            }
        }
        var frei = new List<nint>();
        try
        {
            var app = Marshal.StringToHGlobalAnsi("Fachinformatiker Lernplattform");
            frei.Add(app);
            var ai = new ApplicationInfo { SType = StApplicationInfo, PApplicationName = app, PEngineName = app, ApiVersion = MachVersion(1, 1) };
            var ici = new InstanceCreateInfo
            {
                SType = StInstanceCreateInfo, Flags = flags, PApplicationInfo = &ai, EnabledExtensionCount = (uint)wunsch.Count,
            };
            var namen = stackalloc nint[Math.Max(1, wunsch.Count)];
            for (var i = 0; i < wunsch.Count; i++)
            {
                namen[i] = Marshal.StringToHGlobalAnsi(wunsch[i]);
                frei.Add(namen[i]);
            }
            ici.PpEnabledExtensionNames = wunsch.Count > 0 ? (nint)namen : 0;
            nint inst;
            var rc = ((delegate* unmanaged<InstanceCreateInfo*, nint, nint*, int>)FI("vkCreateInstance"))(&ici, 0, &inst);
            P(rc, "vkCreateInstance");
            Instanz = inst;
        }
        finally
        {
            foreach (var p in frei)
            {
                Marshal.FreeHGlobal(p);
            }
        }
    }

    private List<string> GeraetErweiterungen(nint pd)
    {
        var liste = new List<string>();
        var f = (delegate* unmanaged<nint, byte*, uint*, byte*, int>)FI("vkEnumerateDeviceExtensionProperties");
        uint n = 0;
        f(pd, null, &n, null);
        var daten = new byte[(int)n * 260];
        fixed (byte* p = daten)
        {
            f(pd, null, &n, p);
            for (var i = 0; i < n; i++)
            {
                liste.Add(Text(p + (i * 260), 256));
            }
        }
        return liste;
    }

    private List<string> _erweiterungen = [];

    private void GeraetWaehlen()
    {
        var aufzaehlen = (delegate* unmanaged<nint, uint*, nint*, int>)FI("vkEnumeratePhysicalDevices");
        uint n = 0;
        P(aufzaehlen(Instanz, &n, null), "vkEnumeratePhysicalDevices");
        if (n == 0)
        {
            throw new VulkanFehler("kein Vulkan-Geraet");
        }
        var geraete = new nint[n];
        fixed (nint* g = geraete)
        {
            P(aufzaehlen(Instanz, &n, g), "vkEnumeratePhysicalDevices");
        }
        var eigenschaften = (delegate* unmanaged<nint, byte*, void>)FI("vkGetPhysicalDeviceProperties");
        var pflicht = Pflicht(Teilen);
        string? grund = null;
        // Reihenfolge: eigene Grafik, eingebaute Grafik, sonst der Rest (Prozessor zuletzt)
        foreach (var art in new uint[] { 2, 1, 3, 4, 0 })
        {
            foreach (var pd in geraete)
            {
                var props = stackalloc byte[1024];
                eigenschaften(pd, props);
                if (*(uint*)(props + 16) != art)
                {
                    continue;
                }
                var erw = GeraetErweiterungen(pd);
                var fehlt = pflicht.FirstOrDefault(e => !erw.Contains(e));
                if (fehlt is not null)
                {
                    grund ??= Text(props + 20, 256) + ": Erweiterung " + fehlt + " fehlt";
                    continue;
                }
                Physisch = pd;
                _erweiterungen = erw;
                Name = Text(props + 20, 256);
                ApiVersion = Version(*(uint*)props);
                OhneGrafikkarte = art == 4;
                return;
            }
        }
        throw new VulkanFehler(grund ?? "kein passendes Vulkan-Geraet");
    }

    private void GeraetAnlegen()
    {
        // Familie mit Grafik
        var familien = (delegate* unmanaged<nint, uint*, QueueFamilyProperties*, void>)FI("vkGetPhysicalDeviceQueueFamilyProperties");
        uint fn = 0;
        familien(Physisch, &fn, null);
        var fam = stackalloc QueueFamilyProperties[(int)fn];
        familien(Physisch, &fn, fam);
        var familie = -1;
        for (var i = 0; i < fn; i++)
        {
            if ((fam[i].QueueFlags & 1) != 0)
            {
                familie = i;
                break;
            }
        }
        if (familie < 0)
        {
            throw new VulkanFehler("keine Grafik-Warteschlange");
        }
        Familie = (uint)familie;
        // Eigenschaften: Anisotropie, BC, ASTC
        var merkmale = stackalloc uint[64];
        ((delegate* unmanaged<nint, uint*, void>)FI("vkGetPhysicalDeviceFeatures"))(Physisch, merkmale);
        Anisotropie = merkmale[19] != 0;
        Astc = merkmale[21] != 0;
        Bc = merkmale[22] != 0;
        var an = stackalloc uint[64];
        an[19] = merkmale[19];
        an[21] = merkmale[21];
        an[22] = merkmale[22];
        // UUID und LUID (fuer das Teilen mit OpenGL bzw. Direct3D 11)
        var p2f = FI("vkGetPhysicalDeviceProperties2");
        if (p2f == 0)
        {
            p2f = FI("vkGetPhysicalDeviceProperties2KHR");
        }
        if (p2f != 0)
        {
            var id = new PhysicalDeviceIdProperties { SType = StPhysicalDeviceIdProperties };
            var p2 = stackalloc byte[1024];
            *(uint*)p2 = StPhysicalDeviceProperties2;
            *(nint*)(p2 + 8) = (nint)(&id);
            ((delegate* unmanaged<nint, byte*, void>)p2f)(Physisch, p2);
            for (var i = 0; i < 16; i++)
            {
                GeraetUuid[i] = id.DeviceUuid[i];
                TreiberUuid[i] = id.DriverUuid[i];
            }
            for (var i = 0; i < 8; i++)
            {
                Luid[i] = id.DeviceLuid[i];
            }
            LuidGueltig = id.DeviceLuidValid != 0;
        }
        var wunsch = new List<string>(Pflicht(Teilen));
        foreach (var e in new[] { "VK_KHR_portability_subset" })
        {
            if (_erweiterungen.Contains(e))
            {
                wunsch.Add(e);
            }
        }
        var frei = new List<nint>();
        try
        {
            var prio = 1f;
            var qci = new DeviceQueueCreateInfo { SType = StDeviceQueueCreateInfo, QueueFamilyIndex = Familie, QueueCount = 1, PQueuePriorities = &prio };
            var namen = (nint*)NativeMemory.Alloc((nuint)(wunsch.Count * sizeof(nint)));
            try
            {
                for (var i = 0; i < wunsch.Count; i++)
                {
                    namen[i] = Marshal.StringToHGlobalAnsi(wunsch[i]);
                    frei.Add(namen[i]);
                }
                var dci = new DeviceCreateInfo
                {
                    SType = StDeviceCreateInfo, QueueCreateInfoCount = 1, PQueueCreateInfos = &qci, EnabledExtensionCount = (uint)wunsch.Count,
                    PpEnabledExtensionNames = (nint)namen, PEnabledFeatures = (nint)an,
                };
                nint g;
                P(((delegate* unmanaged<nint, DeviceCreateInfo*, nint, nint*, int>)FI("vkCreateDevice"))(Physisch, &dci, 0, &g), "vkCreateDevice");
                Geraet = g;
            }
            finally
            {
                NativeMemory.Free(namen);
            }
        }
        finally
        {
            foreach (var p in frei)
            {
                Marshal.FreeHGlobal(p);
            }
        }
        var gdpaName = "vkGetDeviceProcAddr\0"u8;
        fixed (byte* p = gdpaName)
        {
            _gdpa = (delegate* unmanaged<nint, byte*, nint>)_gipa(Instanz, p);
        }
        nint q;
        ((delegate* unmanaged<nint, uint, uint, nint*, void>)F("vkGetDeviceQueue"))(Geraet, Familie, 0, &q);
        Schlange = q;
        // Speicherarten
        var mp = stackalloc byte[528];
        ((delegate* unmanaged<nint, byte*, void>)FI("vkGetPhysicalDeviceMemoryProperties"))(Physisch, mp);
        _speicherArtenZahl = *(uint*)mp;
        for (var i = 0; i < _speicherArtenZahl; i++)
        {
            _speicherArten[i] = *(uint*)(mp + 4 + (i * 8));
        }
        // Tiefe: 24 Bit, sonst 32 Bit Gleitkomma
        foreach (var (format, bits) in new[] { (FmtX8D24, 24), (FmtD24S8, 24), (FmtD32, 32) })
        {
            if ((Formatmerkmale(format) & FormatDepthAttachment) != 0)
            {
                Tiefenformat = format;
                TiefeBits = bits;
                break;
            }
        }
        if (Tiefenformat == 0)
        {
            throw new VulkanFehler("kein Tiefenformat mit 24 Bit");
        }
        if ((Formatmerkmale(Teilen == VulkanTeilen.IoSurface ? FmtBgra8 : FmtRgba8) & (FormatColorAttachment | FormatBlitDst)) != (FormatColorAttachment | FormatBlitDst))
        {
            throw new VulkanFehler("Farbformat RGBA8 nicht als Ziel");
        }
    }

    /// <summary>Merkmale eines Formats bei optimaler Anordnung (VkFormatFeatureFlags).</summary>
    public uint Formatmerkmale(uint format)
    {
        var fp = stackalloc uint[3];
        ((delegate* unmanaged<nint, uint, uint*, void>)FI("vkGetPhysicalDeviceFormatProperties"))(Physisch, format, fp);
        return fp[1];
    }

    /// <summary>Speicherart mit den Merkmalen <paramref name="will"/> unter den erlaubten <paramref name="bits"/>; -1 = keine.</summary>
    public int Speicherart(uint bits, uint will, uint lieber = 0)
    {
        if (lieber != 0)
        {
            for (var i = 0; i < _speicherArtenZahl; i++)
            {
                if ((bits & (1u << i)) != 0 && (_speicherArten[i] & (will | lieber)) == (will | lieber))
                {
                    return i;
                }
            }
        }
        for (var i = 0; i < _speicherArtenZahl; i++)
        {
            if ((bits & (1u << i)) != 0 && (_speicherArten[i] & will) == will)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Ist die Speicherart fuer den Prozessor sichtbar?</summary>
    public bool Sichtbar(int art) => (_speicherArten[art] & MemHostVisible) != 0;

    public void Dispose()
    {
        try
        {
            if (Geraet != 0)
            {
                if (Kaputt is null)
                {
                    ((delegate* unmanaged<nint, int>)F("vkDeviceWaitIdle"))(Geraet);
                }
                AbschnitteFrei();
                SpeicherFrei();
                ((delegate* unmanaged<nint, nint, void>)F("vkDestroyDevice"))(Geraet, 0);
                Geraet = 0;
            }
            if (Instanz != 0)
            {
                ((delegate* unmanaged<nint, nint, void>)FI("vkDestroyInstance"))(Instanz, 0);
                Instanz = 0;
            }
        }
        catch (VulkanFehler)
        {
            // Freigeben nach einem schweren Fehler: Rest bleibt dem Treiber
        }
    }
}
