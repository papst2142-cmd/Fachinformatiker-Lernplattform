using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using static Lernplattform.Spiel.VulkanRoh;

namespace Lernplattform.Spiel;

/// <summary>Ergebnis der Vulkan-Probe: Ja/Nein, Grund und die Zeilen fuer das Protokoll.</summary>
public sealed record VulkanErgebnis(bool Ja, string Grund, IReadOnlyList<string> Zeilen);

/// <summary>
/// Welle Grafik G4a (A 1.49.0, Weisungen P12-561 Frage 4a, P12-580/588/589): Vulkan-Probe, nur Messung, nichts Sichtbares.
/// Laedt die Vulkan-Bibliothek des Systems, legt ein Vulkan-Geraet an, zeichnet ein Dreieck in ein unsichtbares Bild
/// (256 x 256) und liest es zurueck (Ja nur, wenn die Farbe stimmt), nennt die Erweiterungen fuer das Teilen eines Bilds
/// mit der Oberflaeche ohne Kopie (fd, Win32, Android-Hardware-Buffer) und misst die Prozessorzeit je Bild fuer 40 Aufrufe zu
/// je 4 000 Dreiecken und fuer 400 Aufrufe zu je 400 Dreiecken (gleiche Dreieckzahl, so zeigt sich der Preis je Aufruf).
/// Jeder Fehler wird zu "Nein" mit Grund; die Probe wirft nie. Shader (SPIR-V, aus GLSL 450 mit glslangValidator):
/// Ecke: <c>gl_Position = vec4(pos * p.lage.z + p.lage.xy, 0, 1)</c>; Farbe: <c>vec4(1, p.lage.w, 0, 1)</c>
/// (Push-Konstante <c>vec4 lage</c>).
/// </summary>
public static unsafe class VulkanProbe
{
    /// <summary>VK_SUBPASS_EXTERNAL.</summary>
    private const uint UeberDenPassHinaus = 0xFFFFFFFFu;

    /// <summary>VkSubpassDependency (A 1.53.0, Weisung P12-695).</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Teilabhaengigkeit
    {
        public uint Von; public uint Nach; public uint VonStufe; public uint NachStufe; public uint VonZugriff; public uint NachZugriff; public uint Merkmale;
    }

    /// <summary>Groesse des unsichtbaren Bilds.</summary>
    public const int Seite = 256;

    /// <summary>Bilder je Messstufe (nach 5 zum Aufwaermen).</summary>
    public const int Bilder = 60;

    /// <summary>Die zwei Messstufen: (Aufrufe je Bild, Dreiecke je Aufruf).</summary>
    public static readonly (int Aufrufe, int Dreiecke)[] Stufen = [(40, 4000), (400, 400)];

    private const string VertexSpirv =
        "AwIjBwAAAQALAAgAKAAAAAAAAAARAAIAAQAAAAsABgABAAAAR0xTTC5zdGQuNDUwAAAAAA4AAwAAAAAAAQAAAA8ABwAAAAAABAAAAG1haW4AAA"
        + "AADQAAABIAAAADAAMAAgAAAMIBAAAFAAQABAAAAG1haW4AAAAABQAGAAsAAABnbF9QZXJWZXJ0ZXgAAAAABgAGAAsAAAAAAAAAZ2xfUG9zaXRp"
        + "b24ABgAHAAsAAAABAAAAZ2xfUG9pbnRTaXplAAAAAAYABwALAAAAAgAAAGdsX0NsaXBEaXN0YW5jZQAGAAcACwAAAAMAAABnbF9DdWxsRGlzdG"
        + "FuY2UABQADAA0AAAAAAAAABQADABIAAABwb3MABQADABQAAABQAAAABgAFABQAAAAAAAAAbGFnZQAAAAAFAAMAFgAAAHAAAABHAAMACwAAAAIA"
        + "AABIAAUACwAAAAAAAAALAAAAAAAAAEgABQALAAAAAQAAAAsAAAABAAAASAAFAAsAAAACAAAACwAAAAMAAABIAAUACwAAAAMAAAALAAAABAAAAE"
        + "cABAASAAAAHgAAAAAAAABHAAMAFAAAAAIAAABIAAUAFAAAAAAAAAAjAAAAAAAAABMAAgACAAAAIQADAAMAAAACAAAAFgADAAYAAAAgAAAAFwAE"
        + "AAcAAAAGAAAABAAAABUABAAIAAAAIAAAAAAAAAArAAQACAAAAAkAAAABAAAAHAAEAAoAAAAGAAAACQAAAB4ABgALAAAABwAAAAYAAAAKAAAACg"
        + "AAACAABAAMAAAAAwAAAAsAAAA7AAQADAAAAA0AAAADAAAAFQAEAA4AAAAgAAAAAQAAACsABAAOAAAADwAAAAAAAAAXAAQAEAAAAAYAAAACAAAA"
        + "IAAEABEAAAABAAAAEAAAADsABAARAAAAEgAAAAEAAAAeAAMAFAAAAAcAAAAgAAQAFQAAAAkAAAAUAAAAOwAEABUAAAAWAAAACQAAACsABAAIAA"
        + "AAFwAAAAIAAAAgAAQAGAAAAAkAAAAGAAAAIAAEABwAAAAJAAAABwAAACsABAAGAAAAIQAAAAAAAAArAAQABgAAACIAAAAAAIA/IAAEACYAAAAD"
        + "AAAABwAAADYABQACAAAABAAAAAAAAAADAAAA+AACAAUAAAA9AAQAEAAAABMAAAASAAAAQQAGABgAAAAZAAAAFgAAAA8AAAAXAAAAPQAEAAYAAA"
        + "AaAAAAGQAAAI4ABQAQAAAAGwAAABMAAAAaAAAAQQAFABwAAAAdAAAAFgAAAA8AAAA9AAQABwAAAB4AAAAdAAAATwAHABAAAAAfAAAAHgAAAB4A"
        + "AAAAAAAAAQAAAIEABQAQAAAAIAAAABsAAAAfAAAAUQAFAAYAAAAjAAAAIAAAAAAAAABRAAUABgAAACQAAAAgAAAAAQAAAFAABwAHAAAAJQAAAC"
        + "MAAAAkAAAAIQAAACIAAABBAAUAJgAAACcAAAANAAAADwAAAD4AAwAnAAAAJQAAAP0AAQA4AAEA";

    private const string FragmentSpirv =
        "AwIjBwAAAQALAAgAFwAAAAAAAAARAAIAAQAAAAsABgABAAAAR0xTTC5zdGQuNDUwAAAAAA4AAwAAAAAAAQAAAA8ABgAEAAAABAAAAG1haW4AAA"
        + "AACQAAABAAAwAEAAAABwAAAAMAAwACAAAAwgEAAAUABAAEAAAAbWFpbgAAAAAFAAQACQAAAGZhcmJlAAAABQADAAsAAABQAAAABgAFAAsAAAAA"
        + "AAAAbGFnZQAAAAAFAAMADQAAAHAAAABHAAQACQAAAB4AAAAAAAAARwADAAsAAAACAAAASAAFAAsAAAAAAAAAIwAAAAAAAAATAAIAAgAAACEAAw"
        + "ADAAAAAgAAABYAAwAGAAAAIAAAABcABAAHAAAABgAAAAQAAAAgAAQACAAAAAMAAAAHAAAAOwAEAAgAAAAJAAAAAwAAACsABAAGAAAACgAAAAAA"
        + "gD8eAAMACwAAAAcAAAAgAAQADAAAAAkAAAALAAAAOwAEAAwAAAANAAAACQAAABUABAAOAAAAIAAAAAEAAAArAAQADgAAAA8AAAAAAAAAFQAEAB"
        + "AAAAAgAAAAAAAAACsABAAQAAAAEQAAAAMAAAAgAAQAEgAAAAkAAAAGAAAAKwAEAAYAAAAVAAAAAAAAADYABQACAAAABAAAAAAAAAADAAAA+AAC"
        + "AAUAAABBAAYAEgAAABMAAAANAAAADwAAABEAAAA9AAQABgAAABQAAAATAAAAUAAHAAcAAAAWAAAACgAAABQAAAAVAAAACgAAAD4AAwAJAAAAFg"
        + "AAAP0AAQA4AAEA";

    /// <summary>Der Treiber gibt keinen Speicher (Ergebnis „nein“, keine Ausnahme der Probe).</summary>
    private sealed class KeinSpeicherException(string text) : Exception(text);

    /// <summary>
    /// Die Probe; wirft nie. <paramref name="grenze"/> begrenzt die Messzeit (danach Abbruch mit den bis dahin gemessenen Stufen).
    /// <paramref name="schritt"/> bekommt vor jedem Schritt dessen Namen (A 1.51.0: stuerzt der Treiber ab, nennt der Bericht den
    /// letzten Schritt).
    /// </summary>
    public static VulkanErgebnis Messen(TimeSpan? grenze = null, Action<string>? schritt = null)
    {
        var zeilen = new List<string>();
        try
        {
            using var p = new Lauf(zeilen, grenze ?? TimeSpan.FromSeconds(20)) { Schritt = schritt };
            return p.Los();
        }
        catch (KeinSpeicherException e)
        {
            zeilen.Add("Fehler: " + e.Message);
            return new VulkanErgebnis(false, "kein Grafikspeicher (" + e.Message + ")", zeilen);
        }
        catch (Exception e)
        {
            zeilen.Add("Fehler: " + e.GetType().Name + " " + e.Message);
            return new VulkanErgebnis(false, "Ausnahme " + e.GetType().Name, zeilen);
        }
    }

    /// <summary>
    /// Ein Dreieck in einem Bild, das die Oberflaeche ohne Kopie uebernehmen kann (nur Start-Test und lokal, Fenster-Probe
    /// <see cref="VulkanFensterProbe"/>): Bild auf dem Geraet mit der Kennung <paramref name="uuid"/> (die der Oberflaeche),
    /// Speicher zum Teilen als Datei-Kennung (Linux) bzw. Windows-Handle. Bleibt gueltig bis <see cref="IDisposable.Dispose"/>.
    /// </summary>
    public sealed class TeilBild : IDisposable
    {
        internal TeilBild(VulkanErgebnis ergebnis, nint handle, ulong groesse, IDisposable? lauf)
        {
            (Ergebnis, Handle, Groesse, _lauf) = (ergebnis, handle, groesse, lauf);
        }

        private readonly IDisposable? _lauf;

        public VulkanErgebnis Ergebnis { get; }

        public nint Handle { get; }

        public ulong Groesse { get; }

        public void Dispose() => _lauf?.Dispose();
    }

    /// <summary>Siehe <see cref="TeilBild"/>; <paramref name="win32"/> = Windows-Handle statt Datei-Kennung.</summary>
    public static TeilBild Teilen(byte[]? uuid, bool win32)
    {
        var zeilen = new List<string>();
        Lauf? l = null;
        try
        {
            l = new Lauf(zeilen, TimeSpan.FromSeconds(20)) { Uuid = uuid, Export = win32 ? 2 : 1 };
            var e = l.Los();
            if (!e.Ja || l.ExportHandle == 0)
            {
                l.Dispose();
                return new TeilBild(e with { Ja = false }, 0, 0, null);
            }
            return new TeilBild(e, l.ExportHandle, l.ExportGroesse, l);
        }
        catch (KeinSpeicherException ex)
        {
            l?.Dispose();
            zeilen.Add("Fehler: " + ex.Message);
            return new TeilBild(new VulkanErgebnis(false, "kein Grafikspeicher (" + ex.Message + ")", zeilen), 0, 0, null);
        }
        catch (Exception ex)
        {
            l?.Dispose();
            zeilen.Add("Fehler: " + ex.GetType().Name + " " + ex.Message);
            return new TeilBild(new VulkanErgebnis(false, "Ausnahme " + ex.GetType().Name, zeilen), 0, 0, null);
        }
    }

    private static string Ms(double ms) => ms.ToString("F3", CultureInfo.InvariantCulture);

    private sealed class Lauf(List<string> zeilen, TimeSpan grenze) : IDisposable
    {
        private nint _bib;
        private delegate* unmanaged<nint, byte*, nint> _instanzAdresse;
        private delegate* unmanaged<nint, byte*, nint> _geraetAdresse;
        private nint _instanz;
        private nint _geraet;
        private Zeichner? _z;

        /// <summary>Meldet den Namen jedes Schritts, bevor er beginnt (null = niemand).</summary>
        public Action<string>? Schritt { get; init; }

        internal void Melde(string name) => Schritt?.Invoke(name);

        /// <summary>Kennung des gewuenschten Geraets (null = bestes).</summary>
        public byte[]? Uuid { get; init; }

        /// <summary>0 = nur Messung, 1 = Bild mit Datei-Kennung teilen, 2 = mit Windows-Handle.</summary>
        public int Export { get; init; }

        public nint ExportHandle { get; private set; }

        public ulong ExportGroesse { get; private set; }

        private nint F(string name)
        {
            var b = Encoding.ASCII.GetBytes(name + "\0");
            fixed (byte* n = b)
            {
                var a = _geraet != 0 && _geraetAdresse != null ? _geraetAdresse(_geraet, n) : 0;
                if (a == 0)
                {
                    a = _instanzAdresse(_instanz, n);
                }
                return a != 0 ? a : throw new InvalidOperationException("Funktion fehlt: " + name);
            }
        }

        private static void Pruefe(int rc, string was)
        {
            if (rc != Erfolg)
            {
                throw new InvalidOperationException(was + " = " + rc.ToString(CultureInfo.InvariantCulture));
            }
        }

        public VulkanErgebnis Los()
        {
            var uhr = Stopwatch.StartNew();
            // 1) Bibliothek
            Melde("Bibliothek laden");
            string? geladen = null;
            foreach (var name in Bibliotheken())
            {
                // A 1.50.0 (Weisung P12-590 Punkt 3): MoltenVK liegt neben dem Programm bzw. unter runtimes/osx/native; nur die
                // Suche ueber die Baugruppe findet es dort (die einfache Suche fragt am Mac nur die System-Pfade)
                if (NativeLibrary.TryLoad(name, out _bib)
                    || (name == MoltenVk && NativeLibrary.TryLoad(name, typeof(VulkanProbe).Assembly, null, out _bib)))
                {
                    geladen = name;
                    break;
                }
            }
            if (geladen is null)
            {
                zeilen.Add("Bibliothek: keine (" + string.Join(", ", Bibliotheken()) + ")");
                return new VulkanErgebnis(false, "kein Vulkan auf diesem System (Bibliothek fehlt)", zeilen);
            }
            if (!NativeLibrary.TryGetExport(_bib, "vkGetInstanceProcAddr", out var gipa))
            {
                return new VulkanErgebnis(false, "Bibliothek ohne vkGetInstanceProcAddr", zeilen);
            }
            _instanzAdresse = (delegate* unmanaged<nint, byte*, nint>)gipa;
            zeilen.Add("Bibliothek: " + geladen);

            // 2) Instanz (wenigstens 1.1, wie G4b es braucht)
            Melde("Instanz anlegen");
            uint version = MachVersion(1, 0);
            var aufzaehlen = AdresseOhneInstanz("vkEnumerateInstanceVersion");
            if (aufzaehlen != 0)
            {
                Pruefe(((delegate* unmanaged<uint*, int>)aufzaehlen)(&version), "vkEnumerateInstanceVersion");
            }
            zeilen.Add("Instanz-Version: " + Version(version));
            var app = Encoding.ASCII.GetBytes("Lernplattform Vulkan-Probe\0");
            fixed (byte* appName = app)
            {
                var info = new ApplicationInfo
                {
                    SType = StApplicationInfo, PApplicationName = (nint)appName, ApplicationVersion = 1, PEngineName = (nint)appName,
                    EngineVersion = 1, ApiVersion = version >= MachVersion(1, 1) ? MachVersion(1, 1) : MachVersion(1, 0),
                };
                var ci = new InstanceCreateInfo { SType = StInstanceCreateInfo, PApplicationInfo = &info };
                nint instanz;
                var rc = ((delegate* unmanaged<InstanceCreateInfo*, nint, nint*, int>)AdresseOhneInstanz("vkCreateInstance"))(&ci, 0, &instanz);
                if (rc != Erfolg)
                {
                    zeilen.Add("vkCreateInstance = " + rc.ToString(CultureInfo.InvariantCulture));
                    return new VulkanErgebnis(false, "keine Vulkan-Instanz (kein Treiber, Fehler " + rc.ToString(CultureInfo.InvariantCulture) + ")", zeilen);
                }
                _instanz = instanz;
            }

            // 3) Geraete
            Melde("Geraete abfragen");
            uint anzahl = 0;
            var geraete = (delegate* unmanaged<nint, uint*, nint*, int>)F("vkEnumeratePhysicalDevices");
            Pruefe(geraete(_instanz, &anzahl, null), "vkEnumeratePhysicalDevices");
            if (anzahl == 0)
            {
                return new VulkanErgebnis(false, "kein Vulkan-Geraet", zeilen);
            }
            var liste = new nint[anzahl];
            fixed (nint* l = liste)
            {
                Pruefe(geraete(_instanz, &anzahl, l), "vkEnumeratePhysicalDevices");
            }
            var eigenschaften = (delegate* unmanaged<nint, byte*, void>)F("vkGetPhysicalDeviceProperties");
            var arten = new[] { "andere", "integriert", "eigene Karte", "virtuell", "Prozessor" };
            nint wahl = 0;
            var wahlRang = -1;
            uint wahlApi = 0;
            var eig = new byte[1024];
            foreach (var pd in liste)
            {
                fixed (byte* e = eig)
                {
                    eigenschaften(pd, e);
                    var api = *(uint*)e;
                    var treiber = *(uint*)(e + 4);
                    var art = *(uint*)(e + 16);
                    var name = Text(e + 20, 256);
                    zeilen.Add($"Geraet: {name} ({(art < arten.Length ? arten[art] : "?")}), Vulkan {Version(api)}, Treiber {treiber}");
                    // eigene Karte vor integrierter vor anderen; Prozessor (Software) zuletzt
                    var rang = art switch { 2 => 3, 1 => 2, 4 => 0, _ => 1 };
                    if (rang > wahlRang)
                    {
                        (wahl, wahlRang, wahlApi) = (pd, rang, api);
                    }
                }
            }

            if (Uuid is not null)
            {
                wahl = 0;
                foreach (var pd in liste)
                {
                    var kennung = Kennung(pd);
                    zeilen.Add("Kennung Geraet: " + Convert.ToHexString(kennung) + (kennung.AsSpan().SequenceEqual(Uuid) ? " (gleich der Oberflaeche)" : ""));
                    if (kennung.AsSpan().SequenceEqual(Uuid))
                    {
                        wahl = pd;
                    }
                }
                if (wahl == 0)
                {
                    return new VulkanErgebnis(false, "kein Geraet mit der Kennung der Oberflaeche " + Convert.ToHexString(Uuid), zeilen);
                }
            }

            // 4) Erweiterungen fuer das Teilen ohne Kopie
            Melde("Erweiterungen abfragen");
            var erweiterungen = Erweiterungen(wahl);
            string[] wichtig =
            [
                "VK_KHR_external_memory_fd", "VK_KHR_external_memory_win32", "VK_ANDROID_external_memory_android_hardware_buffer",
                "VK_EXT_external_memory_dma_buf", "VK_KHR_external_semaphore_fd", "VK_KHR_external_semaphore_win32", "VK_KHR_swapchain",
            ];
            zeilen.Add("Teilen ohne Kopie: " + string.Join(", ", wichtig.Select(w => w.Replace("VK_", "", StringComparison.Ordinal) + "=" + (erweiterungen.Contains(w) ? "ja" : "nein"))));

            // 5) Geraet mit einer Grafik-Warteschlange
            Melde("Geraet anlegen");
            uint familien = 0;
            var familienAbfrage = (delegate* unmanaged<nint, uint*, QueueFamilyProperties*, void>)F("vkGetPhysicalDeviceQueueFamilyProperties");
            familienAbfrage(wahl, &familien, null);
            var fam = new QueueFamilyProperties[familien];
            fixed (QueueFamilyProperties* f = fam)
            {
                familienAbfrage(wahl, &familien, f);
            }
            var familie = Array.FindIndex(fam, x => (x.QueueFlags & 1) != 0);
            if (familie < 0)
            {
                return new VulkanErgebnis(false, "keine Grafik-Warteschlange", zeilen);
            }
            var vorrang = 1f;
            var qci = new DeviceQueueCreateInfo { SType = StDeviceQueueCreateInfo, QueueFamilyIndex = (uint)familie, QueueCount = 1, PQueuePriorities = &vorrang };
            var erweiterung = Encoding.ASCII.GetBytes((Export == 2 ? "VK_KHR_external_memory_win32" : "VK_KHR_external_memory_fd") + "\0");
            if (Export > 0 && !erweiterungen.Contains(Encoding.ASCII.GetString(erweiterung, 0, erweiterung.Length - 1)))
            {
                return new VulkanErgebnis(false, "Geraet ohne " + Encoding.ASCII.GetString(erweiterung, 0, erweiterung.Length - 1), zeilen);
            }
            nint geraet;
            int anlegen;
            fixed (byte* ew = erweiterung)
            {
                var namen = (nint)ew;
                var dci = new DeviceCreateInfo
                {
                    SType = StDeviceCreateInfo, QueueCreateInfoCount = 1, PQueueCreateInfos = &qci,
                    EnabledExtensionCount = Export > 0 ? 1u : 0u, PpEnabledExtensionNames = Export > 0 ? (nint)(&namen) : 0,
                };
                anlegen = ((delegate* unmanaged<nint, DeviceCreateInfo*, nint, nint*, int>)F("vkCreateDevice"))(wahl, &dci, 0, &geraet);
            }
            if (anlegen != Erfolg)
            {
                return new VulkanErgebnis(false, "vkCreateDevice = " + anlegen.ToString(CultureInfo.InvariantCulture), zeilen);
            }
            _geraet = geraet;
            _geraetAdresse = (delegate* unmanaged<nint, byte*, nint>)F("vkGetDeviceProcAddr");
            zeilen.Add("Anlegen bis Geraet: " + Ms(uhr.Elapsed.TotalMilliseconds) + " ms");

            // 6) Dreieck zeichnen, zurueck lesen, messen
            var z = _z = new Zeichner(this, wahl, (uint)familie, Export);
            Melde("Dreieck zeichnen und zuruecklesen");
            var (rot, gruen, blau, rand, mitteA, randA) = z.Dreieck();
            var richtig = rot == 255 && gruen is >= 126 and <= 129 && blau == 0 && rand == 0;
            zeilen.Add($"Dreieck: Mitte {rot},{gruen},{blau}, Ecke {rand} -> {(richtig ? "richtig" : "FALSCH")}");
            // A 1.53.0 (Weisung P12-695): Deckkraft und Speicherart, damit ein falsches Bild zeigt, ob gar nichts zurueckkam
            zeilen.Add($"Dreieck gelesen: Deckkraft Mitte {mitteA}, Ecke {randA} ({Core.Spiel.Probe.VulkanRegeln.Gelesen(mitteA, randA)}), Lese-Puffer {z.ZielArt}");
            if (!richtig)
            {
                return new VulkanErgebnis(false, "Dreieck falsch gezeichnet", zeilen);
            }
            if (Export > 0)
            {
                ExportGroesse = z.BildGroesse;
                ExportHandle = z.Teilen();
                zeilen.Add("Bild geteilt: " + (Export == 2 ? "Windows-Handle" : "Datei-Kennung") + ", " + ExportGroesse.ToString(CultureInfo.InvariantCulture) + " Bytes");
                return new VulkanErgebnis(ExportHandle != 0, ExportHandle != 0 ? "Bild geteilt" : "Bild nicht geteilt", zeilen);
            }
            foreach (var (aufrufe, dreiecke) in Stufen)
            {
                if (uhr.Elapsed > grenze)
                {
                    zeilen.Add("Messung abgebrochen (Zeitgrenze " + grenze.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " s)");
                    break;
                }
                Melde($"Messung {aufrufe} Aufrufe x {dreiecke} Dreiecke");
                var (aufzeichnen, ganz) = z.Messen(aufrufe, dreiecke);
                zeilen.Add($"Messung {aufrufe} Aufrufe x {dreiecke} Dreiecke: Prozessor je Bild Mitte {Ms(aufzeichnen.Mitte)} ms (95 % {Ms(aufzeichnen.P95)}), "
                    + $"je Aufruf {Ms(aufzeichnen.Mitte * 1000 / aufrufe)} us; ganzes Bild mit Grafikkarte Mitte {Ms(ganz.Mitte)} ms");
            }
            zeilen.Add("Dauer der Probe: " + Ms(uhr.Elapsed.TotalMilliseconds) + " ms");
            Melde("Aufraeumen");
            var api11 = wahlApi >= MachVersion(1, 1);
            return new VulkanErgebnis(api11, api11 ? "Vulkan " + Version(wahlApi) + " zeichnet richtig" : "nur Vulkan " + Version(wahlApi) + " (G4b braucht 1.1)", zeilen);
        }

        private nint AdresseOhneInstanz(string name)
        {
            var b = Encoding.ASCII.GetBytes(name + "\0");
            fixed (byte* n = b)
            {
                return _instanzAdresse(0, n);
            }
        }

        /// <summary>deviceUUID des Geraets (vkGetPhysicalDeviceProperties2 mit VkPhysicalDeviceIDProperties).</summary>
        private byte[] Kennung(nint pd)
        {
            var id = new byte[64];
            var p2 = new byte[1024];
            fixed (byte* i = id)
            fixed (byte* p = p2)
            {
                *(uint*)i = 1000071004;
                *(uint*)p = 1000059001;
                *(nint*)(p + 8) = (nint)i;
                ((delegate* unmanaged<nint, byte*, void>)F("vkGetPhysicalDeviceProperties2"))(pd, p);
            }
            return id[16..32];
        }

        private HashSet<string> Erweiterungen(nint pd)
        {
            var abfrage = (delegate* unmanaged<nint, byte*, uint*, byte*, int>)F("vkEnumerateDeviceExtensionProperties");
            uint n = 0;
            Pruefe(abfrage(pd, null, &n, null), "vkEnumerateDeviceExtensionProperties");
            var roh = new byte[n * 260];
            var menge = new HashSet<string>(StringComparer.Ordinal);
            fixed (byte* r = roh)
            {
                Pruefe(abfrage(pd, null, &n, r), "vkEnumerateDeviceExtensionProperties");
                for (var i = 0; i < n; i++)
                {
                    menge.Add(Text(r + (i * 260), 256));
                }
            }
            return menge;
        }

        public void Dispose()
        {
            _z?.Dispose();
            _z = null;
            if (_geraet != 0)
            {
                ((delegate* unmanaged<nint, nint, void>)F("vkDestroyDevice"))(_geraet, 0);
                _geraet = 0;
            }
            if (_instanz != 0)
            {
                ((delegate* unmanaged<nint, nint, void>)F("vkDestroyInstance"))(_instanz, 0);
                _instanz = 0;
            }
            if (_bib != 0)
            {
                // Bibliothek bleibt geladen (manche Treiber vertragen kein Entladen); nur der Merker wird geloescht
                _bib = 0;
            }
        }

        /// <summary>Alles zum Zeichnen in das unsichtbare Bild; raeumt in umgekehrter Reihenfolge auf.</summary>
        private sealed class Zeichner : IDisposable
        {
            private readonly Lauf _l;
            private readonly nint _g;
            private readonly nint _schlange;
            private readonly uint[] _speicherArten;
            private uint _letzteArt;
            private readonly List<(string Funktion, ulong Handle)> _weg = [];
            private readonly ulong _renderPass, _framebuffer, _pipeline, _layout, _ecken, _ziel, _fence;
            private readonly nint _befehle;
            private readonly byte* _zielDaten;

            private readonly int _export;
            private ulong _bildSpeicher;

            /// <summary>Groesse des Speichers des Bilds (fuer die Oberflaeche).</summary>
            public ulong BildGroesse { get; private set; }

            public Zeichner(Lauf l, nint pd, uint familie, int export)
            {
                _export = export;
                _l = l;
                _g = l._geraet;
                nint schlange;
                ((delegate* unmanaged<nint, uint, uint, nint*, void>)l.F("vkGetDeviceQueue"))(_g, familie, 0, &schlange);
                _schlange = schlange;
                var mp = new byte[600];
                fixed (byte* m = mp)
                {
                    ((delegate* unmanaged<nint, byte*, void>)l.F("vkGetPhysicalDeviceMemoryProperties"))(pd, m);
                    var n = *(uint*)m;
                    _speicherArten = new uint[n];
                    for (var i = 0; i < n; i++)
                    {
                        _speicherArten[i] = *(uint*)(m + 4 + (i * 8));
                    }
                }

                // Bild 256 x 256 RGBA8 mit Speicher der Grafikkarte
                l.Melde("Bild und Speicher anlegen");
                var extern1 = stackalloc uint[6] { 1000072001, 0, 0, 0, 0, 0 };
                *(uint*)((byte*)extern1 + 16) = export == 2 ? 0x2u : 0x1u;
                var ici = new ImageCreateInfo
                {
                    PNext = export > 0 ? (nint)extern1 : 0,
                    SType = StImageCreateInfo, ImageType = 1, Format = 37, W = Seite, H = Seite, D = 1, MipLevels = 1, ArrayLayers = 1,
                    Samples = 1, Tiling = 0, Usage = 0x10 | 0x1, SharingMode = 0, InitialLayout = 0,
                };
                ulong bild;
                Pruefe(((delegate* unmanaged<nint, ImageCreateInfo*, nint, ulong*, int>)l.F("vkCreateImage"))(_g, &ici, 0, &bild), "vkCreateImage");
                _weg.Add(("vkDestroyImage", bild));
                MemoryRequirements anf;
                ((delegate* unmanaged<nint, ulong, MemoryRequirements*, void>)l.F("vkGetImageMemoryRequirements"))(_g, bild, &anf);
                var bildSpeicher = _bildSpeicher = Speicher(anf, 0x1, 0, export > 0 ? bild : 0);
                BildGroesse = anf.Size;
                Pruefe(((delegate* unmanaged<nint, ulong, ulong, ulong, int>)l.F("vkBindImageMemory"))(_g, bild, bildSpeicher, 0), "vkBindImageMemory");
                var ivci = new ImageViewCreateInfo { SType = StImageViewCreateInfo, Image = bild, ViewType = 1, Format = 37, AspectMask = 1, LevelCount = 1, LayerCount = 1 };
                ulong sicht;
                Pruefe(((delegate* unmanaged<nint, ImageViewCreateInfo*, nint, ulong*, int>)l.F("vkCreateImageView"))(_g, &ivci, 0, &sicht), "vkCreateImageView");
                _weg.Add(("vkDestroyImageView", sicht));
                Bild = bild;

                // Render-Pass: loeschen, speichern, danach Quelle fuer die Kopie
                l.Melde("Render-Pass anlegen");
                var anh = new AttachmentDescription { Format = 37, Samples = 1, LoadOp = 1, StoreOp = 0, StencilLoadOp = 2, StencilStoreOp = 1, InitialLayout = 0, FinalLayout = 6 };
                var bezug = new AttachmentReference { Attachment = 0, Layout = 2 };
                var sub = new SubpassDescription { PipelineBindPoint = 0, ColorAttachmentCount = 1, PColorAttachments = &bezug };
                // A 1.53.0 (Weisung P12-695, Lenovo Mali-G52: Bild ganz schwarz): ausdrueckliche Abhaengigkeit vom Zeichnen zur Kopie
                // (ohne sie gilt nur die stille Abhaengigkeit zum Ende der Pipeline ohne Lesezugriff; Kachel-Grafikchips wie Mali
                // duerfen dann vor dem Zurueckschreiben der Kachel kopieren)
                var abh = new Teilabhaengigkeit
                {
                    Von = 0, Nach = UeberDenPassHinaus, VonStufe = StufeColorOutput, NachStufe = StufeTransfer,
                    VonZugriff = AccColorWrite, NachZugriff = AccTransferRead,
                };
                var rpci = new RenderPassCreateInfo
                {
                    SType = StRenderPassCreateInfo, AttachmentCount = 1, PAttachments = &anh, SubpassCount = 1, PSubpasses = &sub,
                    DependencyCount = 1, PDependencies = (nint)(&abh),
                };
                ulong rp;
                Pruefe(((delegate* unmanaged<nint, RenderPassCreateInfo*, nint, ulong*, int>)l.F("vkCreateRenderPass"))(_g, &rpci, 0, &rp), "vkCreateRenderPass");
                _weg.Add(("vkDestroyRenderPass", rp));
                _renderPass = rp;
                var fbci = new FramebufferCreateInfo { SType = StFramebufferCreateInfo, RenderPass = rp, AttachmentCount = 1, PAttachments = &sicht, Width = Seite, Height = Seite, Layers = 1 };
                ulong fb;
                Pruefe(((delegate* unmanaged<nint, FramebufferCreateInfo*, nint, ulong*, int>)l.F("vkCreateFramebuffer"))(_g, &fbci, 0, &fb), "vkCreateFramebuffer");
                _weg.Add(("vkDestroyFramebuffer", fb));
                _framebuffer = fb;

                // Pipeline
                l.Melde("Shader und Pipeline anlegen");
                var vs = Modul(VertexSpirv);
                var fs = Modul(FragmentSpirv);
                var pcr = new PushConstantRange { StageFlags = 0x1 | 0x10, Offset = 0, Size = 16 };
                var plci = new PipelineLayoutCreateInfo { SType = StPipelineLayoutCreateInfo, PushConstantRangeCount = 1, PPushConstantRanges = &pcr };
                ulong layout;
                Pruefe(((delegate* unmanaged<nint, PipelineLayoutCreateInfo*, nint, ulong*, int>)l.F("vkCreatePipelineLayout"))(_g, &plci, 0, &layout), "vkCreatePipelineLayout");
                _weg.Add(("vkDestroyPipelineLayout", layout));
                _layout = layout;
                var main = "main\0"u8.ToArray();
                fixed (byte* mainName = main)
                {
                    var stufen = stackalloc PipelineShaderStageCreateInfo[2];
                    stufen[0] = new PipelineShaderStageCreateInfo { SType = StPipelineShaderStageCreateInfo, Stage = 0x1, Module = vs, PName = mainName };
                    stufen[1] = new PipelineShaderStageCreateInfo { SType = StPipelineShaderStageCreateInfo, Stage = 0x10, Module = fs, PName = mainName };
                    var bind = new VertexInputBindingDescription { Binding = 0, Stride = 8, InputRate = 0 };
                    var attr = new VertexInputAttributeDescription { Location = 0, Binding = 0, Format = 103, Offset = 0 };
                    var vi = new PipelineVertexInputStateCreateInfo
                    {
                        SType = StPipelineVertexInputStateCreateInfo, VertexBindingDescriptionCount = 1, PVertexBindingDescriptions = &bind,
                        VertexAttributeDescriptionCount = 1, PVertexAttributeDescriptions = &attr,
                    };
                    var ia = new PipelineInputAssemblyStateCreateInfo { SType = StPipelineInputAssemblyStateCreateInfo, Topology = 3 };
                    var vp = new Viewport { Width = Seite, Height = Seite, MaxDepth = 1 };
                    var sc = new Rect2D { Width = Seite, Height = Seite };
                    var vps = new PipelineViewportStateCreateInfo { SType = StPipelineViewportStateCreateInfo, ViewportCount = 1, PViewports = &vp, ScissorCount = 1, PScissors = &sc };
                    var rs = new PipelineRasterizationStateCreateInfo { SType = StPipelineRasterizationStateCreateInfo, PolygonMode = 0, CullMode = 0, FrontFace = 0, LineWidth = 1 };
                    var ms = new PipelineMultisampleStateCreateInfo { SType = StPipelineMultisampleStateCreateInfo, RasterizationSamples = 1 };
                    var cba = new PipelineColorBlendAttachmentState { ColorWriteMask = 0xF };
                    var cb = new PipelineColorBlendStateCreateInfo { SType = StPipelineColorBlendStateCreateInfo, AttachmentCount = 1, PAttachments = &cba };
                    var gpci = new GraphicsPipelineCreateInfo
                    {
                        SType = StGraphicsPipelineCreateInfo, StageCount = 2, PStages = stufen, PVertexInputState = &vi, PInputAssemblyState = &ia,
                        PViewportState = &vps, PRasterizationState = &rs, PMultisampleState = &ms, PColorBlendState = &cb, Layout = layout,
                        RenderPass = rp, BasePipelineIndex = -1,
                    };
                    ulong pipe;
                    Pruefe(((delegate* unmanaged<nint, ulong, uint, GraphicsPipelineCreateInfo*, nint, ulong*, int>)l.F("vkCreateGraphicsPipelines"))(_g, 0, 1, &gpci, 0, &pipe), "vkCreateGraphicsPipelines");
                    _weg.Add(("vkDestroyPipeline", pipe));
                    _pipeline = pipe;
                }

                l.Melde("Puffer anlegen");
                // Ecken: 3 fuer das grosse Dreieck, dahinter ein Netz aus 4 000 kleinen Dreiecken
                const int netz = 4000;
                var ecken = new float[(3 + (netz * 3)) * 2];
                float[] gross = [-0.8f, 0.8f, 0.8f, 0.8f, 0f, -0.8f];
                gross.CopyTo(ecken, 0);
                for (var i = 0; i < netz; i++)
                {
                    var x = ((i % 80) / 40f) - 1f;
                    var y = ((i / 80) / 25f) - 1f;
                    var o = 6 + (i * 6);
                    (ecken[o], ecken[o + 1], ecken[o + 2], ecken[o + 3], ecken[o + 4], ecken[o + 5]) = (x, y, x + 0.02f, y, x, y + 0.03f);
                }
                (_ecken, var eckenDaten) = Puffer((ulong)(ecken.Length * 4), 0x80);
                Marshal.Copy(ecken, 0, eckenDaten, ecken.Length);
                (_ziel, var zielDaten) = Puffer(Seite * Seite * 4, 0x2);
                _zielDaten = (byte*)zielDaten;
                ZielArt = Core.Spiel.Probe.VulkanRegeln.SpeicherartText(_letzteArt, _speicherArten[_letzteArt]);

                var cpci = new CommandPoolCreateInfo { SType = StCommandPoolCreateInfo, Flags = 0x2, QueueFamilyIndex = familie };
                ulong pool;
                Pruefe(((delegate* unmanaged<nint, CommandPoolCreateInfo*, nint, ulong*, int>)l.F("vkCreateCommandPool"))(_g, &cpci, 0, &pool), "vkCreateCommandPool");
                _weg.Add(("vkDestroyCommandPool", pool));

                var cbai = new CommandBufferAllocateInfo { SType = StCommandBufferAllocateInfo, CommandPool = pool, Level = 0, CommandBufferCount = 1 };
                nint befehle;
                Pruefe(((delegate* unmanaged<nint, CommandBufferAllocateInfo*, nint*, int>)l.F("vkAllocateCommandBuffers"))(_g, &cbai, &befehle), "vkAllocateCommandBuffers");
                _befehle = befehle;
                var fci = new FenceCreateInfo { SType = StFenceCreateInfo };
                ulong fence;
                Pruefe(((delegate* unmanaged<nint, FenceCreateInfo*, nint, ulong*, int>)l.F("vkCreateFence"))(_g, &fci, 0, &fence), "vkCreateFence");
                _weg.Add(("vkDestroyFence", fence));
                _fence = fence;
            }

            private ulong Bild { get; }

            private uint Art(uint bits, uint wunsch)
            {
                for (var i = 0; i < _speicherArten.Length; i++)
                {
                    if ((bits & (1u << i)) != 0 && (_speicherArten[i] & wunsch) == wunsch)
                    {
                        return (uint)i;
                    }
                }
                throw new InvalidOperationException("keine passende Speicherart");
            }

            private ulong Speicher(MemoryRequirements anf, uint wunsch, uint rueckfall, ulong teilBild = 0)
            {
                uint art;
                try
                {
                    art = Art(anf.MemoryTypeBits, wunsch);
                }
                catch (InvalidOperationException)
                {
                    art = Art(anf.MemoryTypeBits, rueckfall);
                }
                _letzteArt = art;
                // zum Teilen: VkExportMemoryAllocateInfo, dahinter VkMemoryDedicatedAllocateInfo (eigener Speicher nur fuer das Bild)
                var eigen = stackalloc ulong[4] { 1000127001, 0, teilBild, 0 };
                var export = stackalloc ulong[3] { 1000072002, (ulong)(nint)eigen, _export == 2 ? 0x2u : 0x1u };
                var mai = new MemoryAllocateInfo
                {
                    SType = StMemoryAllocateInfo, PNext = teilBild != 0 ? (nint)export : 0, AllocationSize = anf.Size, MemoryTypeIndex = art,
                };
                ulong mem;
                var rc = ((delegate* unmanaged<nint, MemoryAllocateInfo*, nint, ulong*, int>)_l.F("vkAllocateMemory"))(_g, &mai, 0, &mem);
                // A 1.50.0 (Lauf 1440, Intel-Mac mit MoltenVK, Apple Paravirtual device): der Treiber gibt keinen Speicher
                // (VK_ERROR_OUT_OF_HOST_MEMORY -1, VK_ERROR_OUT_OF_DEVICE_MEMORY -2). Das Geraet kann die Probe dann nicht, wie
                // ohne Treiber: Ergebnis „nein“ mit Grund, kein Programmfehler
                if (rc is -1 or -2)
                {
                    throw new KeinSpeicherException("vkAllocateMemory = " + rc.ToString(CultureInfo.InvariantCulture));
                }
                Pruefe(rc, "vkAllocateMemory");
                _weg.Add(("vkFreeMemory", mem));
                return mem;
            }

            /// <summary>Puffer im Speicher, den der Prozessor sieht (sichtbar und stimmig), dauerhaft eingeblendet.</summary>
            private (ulong Puffer, nint Daten) Puffer(ulong groesse, uint nutzung)
            {
                var bci = new BufferCreateInfo { SType = StBufferCreateInfo, Size = groesse, Usage = nutzung };
                ulong puffer;
                Pruefe(((delegate* unmanaged<nint, BufferCreateInfo*, nint, ulong*, int>)_l.F("vkCreateBuffer"))(_g, &bci, 0, &puffer), "vkCreateBuffer");
                _weg.Add(("vkDestroyBuffer", puffer));
                MemoryRequirements anf;
                ((delegate* unmanaged<nint, ulong, MemoryRequirements*, void>)_l.F("vkGetBufferMemoryRequirements"))(_g, puffer, &anf);
                var mem = Speicher(anf, 0x2 | 0x4, 0x2 | 0x4);
                Pruefe(((delegate* unmanaged<nint, ulong, ulong, ulong, int>)_l.F("vkBindBufferMemory"))(_g, puffer, mem, 0), "vkBindBufferMemory");
                void* daten;
                Pruefe(((delegate* unmanaged<nint, ulong, ulong, ulong, uint, void**, int>)_l.F("vkMapMemory"))(_g, mem, 0, ulong.MaxValue, 0, &daten), "vkMapMemory");
                return (puffer, (nint)daten);
            }

            private ulong Modul(string base64)
            {
                var code = Convert.FromBase64String(base64);
                fixed (byte* c = code)
                {
                    var smci = new ShaderModuleCreateInfo { SType = StShaderModuleCreateInfo, CodeSize = (nuint)code.Length, PCode = (uint*)c };
                    ulong m;
                    Pruefe(((delegate* unmanaged<nint, ShaderModuleCreateInfo*, nint, ulong*, int>)_l.F("vkCreateShaderModule"))(_g, &smci, 0, &m), "vkCreateShaderModule");
                    _weg.Add(("vkDestroyShaderModule", m));
                    return m;
                }
            }

            /// <summary>Ein Bild aufzeichnen und abschicken; gibt die Prozessorzeit bis nach dem Abschicken und die ganze Zeit.</summary>
            private (double Aufzeichnen, double Ganz) EinBild(int aufrufe, int ecken, int erste, bool gross, bool kopieren)
            {
                var uhr = Stopwatch.StartNew();
                var cbbi = new CommandBufferBeginInfo { SType = StCommandBufferBeginInfo, Flags = 0x1 };
                Pruefe(((delegate* unmanaged<nint, CommandBufferBeginInfo*, int>)_l.F("vkBeginCommandBuffer"))(_befehle, &cbbi), "vkBeginCommandBuffer");
                var loeschen = stackalloc float[4] { 0f, 0f, 0f, 1f };
                var rpbi = new RenderPassBeginInfo
                {
                    SType = StRenderPassBeginInfo, RenderPass = _renderPass, Framebuffer = _framebuffer,
                    RenderArea = new Rect2D { Width = Seite, Height = Seite }, ClearValueCount = 1, PClearValues = loeschen,
                };
                var cmdPush = (delegate* unmanaged<nint, ulong, uint, uint, uint, void*, void>)_l.F("vkCmdPushConstants");
                var cmdDraw = (delegate* unmanaged<nint, uint, uint, uint, uint, void>)_l.F("vkCmdDraw");
                ((delegate* unmanaged<nint, RenderPassBeginInfo*, uint, void>)_l.F("vkCmdBeginRenderPass"))(_befehle, &rpbi, 0);
                ((delegate* unmanaged<nint, uint, ulong, void>)_l.F("vkCmdBindPipeline"))(_befehle, 0, _pipeline);
                var ecke = _ecken;
                ulong versatz = 0;
                ((delegate* unmanaged<nint, uint, uint, ulong*, ulong*, void>)_l.F("vkCmdBindVertexBuffers"))(_befehle, 0, 1, &ecke, &versatz);
                var lage = stackalloc float[4];
                for (var i = 0; i < aufrufe; i++)
                {
                    (lage[0], lage[1], lage[2], lage[3]) = gross ? (0f, 0f, 1f, 0.5f) : ((i % 7) * 0.01f, (i % 5) * 0.01f, 0.5f, (i % 10) / 10f);
                    cmdPush(_befehle, _layout, 0x1 | 0x10, 0, 16, lage);
                    cmdDraw(_befehle, (uint)ecken, 1, (uint)erste, 0);
                }
                ((delegate* unmanaged<nint, void>)_l.F("vkCmdEndRenderPass"))(_befehle);
                if (kopieren)
                {
                    var bic = new BufferImageCopy { AspectMask = 1, LayerCount = 1, W = Seite, H = Seite, D = 1 };
                    ((delegate* unmanaged<nint, ulong, uint, ulong, uint, BufferImageCopy*, void>)_l.F("vkCmdCopyImageToBuffer"))(_befehle, Bild, 6, _ziel, 1, &bic);
                    // A 1.53.0 (Weisung P12-695): die Kopie muss fuer den Prozessor sichtbar werden (wie der Ring in GlAufVulkan)
                    var mb = new MemoryBarrier { SType = StMemoryBarrier, SrcAccessMask = AccTransferWrite, DstAccessMask = AccHostRead };
                    ((delegate* unmanaged<nint, uint, uint, uint, uint, MemoryBarrier*, uint, nint, uint, nint, void>)_l.F("vkCmdPipelineBarrier"))(
                        _befehle, StufeTransfer, StufeHost, 0, 1, &mb, 0, 0, 0, 0);
                }
                Pruefe(((delegate* unmanaged<nint, int>)_l.F("vkEndCommandBuffer"))(_befehle), "vkEndCommandBuffer");
                var b = _befehle;
                var si = new SubmitInfo { SType = StSubmitInfo, CommandBufferCount = 1, PCommandBuffers = &b };
                var fence = _fence;
                Pruefe(((delegate* unmanaged<nint, uint, SubmitInfo*, ulong, int>)_l.F("vkQueueSubmit"))(_schlange, 1, &si, fence), "vkQueueSubmit");
                var aufgezeichnet = uhr.Elapsed.TotalMilliseconds;
                Pruefe(((delegate* unmanaged<nint, uint, ulong*, uint, ulong, int>)_l.F("vkWaitForFences"))(_g, 1, &fence, 1, 10_000_000_000UL), "vkWaitForFences");
                var ganz = uhr.Elapsed.TotalMilliseconds;
                Pruefe(((delegate* unmanaged<nint, uint, ulong*, int>)_l.F("vkResetFences"))(_g, 1, &fence), "vkResetFences");
                Pruefe(((delegate* unmanaged<nint, uint, int>)_l.F("vkResetCommandBuffer"))(_befehle, 0), "vkResetCommandBuffer");
                return (aufgezeichnet, ganz);
            }

            /// <summary>Speicher des Bilds als Datei-Kennung (Linux) oder Windows-Handle (0 = ging nicht).</summary>
            public nint Teilen()
            {
                if (_export == 2)
                {
                    var info = stackalloc ulong[4] { 1000073003, 0, _bildSpeicher, 0x2 };
                    nint h;
                    return ((delegate* unmanaged<nint, void*, nint*, int>)_l.F("vkGetMemoryWin32HandleKHR"))(_g, info, &h) == Erfolg ? h : 0;
                }
                var fdInfo = stackalloc ulong[4] { 1000074002, 0, _bildSpeicher, 0x1 };
                int fd;
                return ((delegate* unmanaged<nint, void*, int*, int>)_l.F("vkGetMemoryFdKHR"))(_g, fdInfo, &fd) == Erfolg ? fd : 0;
            }

            /// <summary>
            /// Grosses Dreieck zeichnen, Bild zurueck lesen: Farbe in der Mitte (R, G, B) und Rot in der Ecke oben links; dazu
            /// (A 1.53.0, Weisung P12-695) Deckkraft in der Mitte und in der Ecke: 255 in der Ecke = das Loeschen kam an (dann
            /// fehlt nur das Dreieck), 0 = gar nichts kam zurueck (Lesen oder Abhaengigkeit falsch).
            /// </summary>
            public (int R, int G, int B, int Rand, int MitteA, int RandA) Dreieck()
            {
                EinBild(1, 3, 0, true, true);
                var mitte = ((Seite / 2) * Seite * 4) + ((Seite / 2) * 4);
                var ecke = (2 * Seite * 4) + 8;
                return (_zielDaten[mitte], _zielDaten[mitte + 1], _zielDaten[mitte + 2], _zielDaten[ecke], _zielDaten[mitte + 3], _zielDaten[ecke + 3]);
            }

            /// <summary>Speicherart des Lese-Puffers als Text (Weisung P12-695: sichtbar/stimmig/zwischengespeichert).</summary>
            public string ZielArt { get; private set; } = "";

            public ((double Mitte, double P95) Aufzeichnen, (double Mitte, double P95) Ganz) Messen(int aufrufe, int dreiecke)
            {
                var a = new List<double>();
                var g = new List<double>();
                for (var i = 0; i < Bilder + 5; i++)
                {
                    var (x, y) = EinBild(aufrufe, dreiecke * 3, 3, false, false);
                    if (i >= 5)
                    {
                        a.Add(x);
                        g.Add(y);
                    }
                }
                return (Werte(a), Werte(g));
            }

            private static (double Mitte, double P95) Werte(List<double> w)
            {
                w.Sort();
                return (w[w.Count / 2], w[Math.Min(w.Count - 1, (int)Math.Ceiling(w.Count * 0.95) - 1)]);
            }

            public void Dispose()
            {
                if (_g != 0)
                {
                    ((delegate* unmanaged<nint, int>)_l.F("vkDeviceWaitIdle"))(_g);
                }
                for (var i = _weg.Count - 1; i >= 0; i--)
                {
                    ((delegate* unmanaged<nint, ulong, nint, void>)_l.F(_weg[i].Funktion))(_g, _weg[i].Handle, 0);
                }
            }
        }
    }

}
