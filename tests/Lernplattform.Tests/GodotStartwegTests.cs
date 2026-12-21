using Lernplattform.GodotTeil;
using Lernplattform.Spiel.Godot;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.66.2 (Weisung GU-39 Frage 2 = a): Absturz beim ersten Godot-Start abfangen. Abnahmesaetze: (1) stirbt der Godot-Teil
/// beim Start, bevor er etwas schreibt (Intel-Mac: Vulkan/MoltenVK bricht beim Anlegen der Grafik ab), startet die App ihn
/// genau einmal mit OpenGL neu und merkt sich das (startweg.txt); (2) nie in einer Schleife (stuerzt auch OpenGL ab, kein
/// weiterer Neustart, auch nicht in der naechsten Runde); (3) der Grund steht im Bericht ("Bericht senden"); (4) der Godot-Teil
/// misst Vulkan danach nicht mehr; (5) Gegenproben: ohne die Regel endet die Runde ohne Spiel; schrieb er etwas, lief er mit
/// OpenGL oder fehlt der Desktop-Starter, gibt es keinen Neustart.
/// Der Godot-Teil ist nachgestellt (Plan und Messung wie Haupt.Austausch.cs, Neustarts fuer die Messung im selben Starter).
/// In der Sammlung "Haenger" (GodotStart.Starter und StartwegMoeglich sind prozessweit).
/// </summary>
[Collection("Haenger")]
public sealed class GodotStartwegTests
{
    private const string App = "1.66.2", Heute = "21.12.2026", TreiberG = "opengl3 4.1 | Apple Software Renderer", TreiberV = "vulkan 1.4 | Apple Paravirtual device";

    /// <summary>Nachgestellter Godot-Teil eines Intel-Macs. Gibt die Argumente jedes Prozessstarts der App zurueck.</summary>
    private sealed class Mac(bool vulkanStuerzt, bool openGlStuerzt, bool schreibtVorAbsturz = false)
    {
        public List<IReadOnlyList<string>> Starts { get; } = [];

        /// <summary>user://renderer.cfg: Vorgabe des Projekts "mobile" = Vulkan.</summary>
        public string Renderer { get; set; } = GrafikwegStand.Vulkan;

        public bool VulkanVersucht { get; private set; }

        public Task Starten(string ordner)
        {
            // wie GodotProzess.Starten: Argumente aus startweg.txt
            var args = Startweg.Argumente(Startweg.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.StartwegDatei))), App);
            Starts.Add(args);
            for (var prozess = 0; prozess < 10; prozess++)
            {
                var aktuell = args.Count > 0 ? GrafikwegStand.OpenGl : Renderer;
                VulkanVersucht |= aktuell == GrafikwegStand.Vulkan;
                if ((aktuell == GrafikwegStand.Vulkan && vulkanStuerzt) || (aktuell == GrafikwegStand.OpenGl && openGlStuerzt))
                {
                    if (schreibtVorAbsturz)
                    {
                        Austausch.Schreiben(Path.Combine(ordner, Austausch.LebtDatei), "0");
                    }
                    return Task.CompletedTask;
                }
                var datei = Path.Combine(ordner, Austausch.GrafikwegDatei);
                var gesperrt = Startweg.Gueltig(Startweg.Lesen(Austausch.Lesen(Path.Combine(ordner, Austausch.StartwegDatei))), App)?.Grund;
                var plan = GrafikwegPlan.Planen(GrafikwegStand.Lesen(Austausch.Lesen(datei)), aktuell, App, Treiber(aktuell), "macOS 15.7", Heute, null, gesperrt);
                Austausch.Schreiben(datei, plan.Stand.Json());
                if (plan.Tun == GrafikwegTun.Messen)
                {
                    plan = GrafikwegPlan.NachMessung(plan.Stand, aktuell, new WegWert(30, 40, 33, Treiber(aktuell)), Heute, gesperrt);
                    Austausch.Schreiben(datei, plan.Stand.Json());
                }
                if (plan.Tun == GrafikwegTun.Neustart)
                {
                    Renderer = plan.Weg;
                    continue;
                }
                Austausch.Schreiben(Path.Combine(ordner, Austausch.RueckgabeDatei), new Rueckgabe(aktuell, 1000, 33, 30, 40, "zurueck").Json());
                Austausch.Schreiben(Path.Combine(ordner, Austausch.EndeDatei), "zurueck");
                return Task.CompletedTask;
            }
            throw new InvalidOperationException("Neustart-Schleife im Godot-Teil");
        }

        private static string Treiber(string weg) => weg == GrafikwegStand.OpenGl ? TreiberG : TreiberV;
    }

    private static async Task<(Rueckgabe? R, Mac M, string Daten)> Runde(Mac m, bool moeglich = true, bool ohneRegel = false, string? daten = null)
    {
        daten ??= Path.Combine(Path.GetTempPath(), "godotstartweg_" + Guid.NewGuid().ToString("N"));
        var alt = GodotStart.Starter;
        var altMoeglich = GodotStart.StartwegMoeglich;
        try
        {
            GodotStart.Starter = m.Starten;
            GodotStart.StartwegMoeglich = moeglich;
            GodotStart.OhneStartwegRegelFuerTests = ohneRegel;
            var (r, gestartet) = await GodotStart.RundeMitStart(daten, new Uebergabe("mittel", "2026-12-21", "PC", App));
            LetzteGestartet = gestartet;
            return (r, m, daten);
        }
        finally
        {
            GodotStart.Starter = alt;
            GodotStart.StartwegMoeglich = altMoeglich;
            GodotStart.OhneStartwegRegelFuerTests = false;
        }
    }

    /// <summary>Gestartet der letzten <see cref="Runde"/> (<see cref="GodotStart.RundeMitStart"/>).</summary>
    private static bool LetzteGestartet;

    private static Startweg? Gemerkt(string daten) => Startweg.Lesen(Austausch.Lesen(Path.Combine(Austausch.Ordner(daten), Austausch.StartwegDatei)));

    [Fact]
    public async Task VulkanStuerztBeimStart_GenauEinNeustartMitOpenGl_Gemerkt_GrundImBericht()
    {
        var (r, m, daten) = await Runde(new Mac(vulkanStuerzt: true, openGlStuerzt: false));
        try
        {
            Assert.Equal(2, m.Starts.Count);
            Assert.Empty(m.Starts[0]);
            Assert.Equal(Startweg.OpenGlArgumente, m.Starts[1]);
            Assert.Equal(GrafikwegStand.OpenGl, r!.Weg);
            var sw = Gemerkt(daten)!;
            Assert.Equal(GrafikwegStand.OpenGl, sw.Weg);
            Assert.Equal(App, sw.AppVersion);
            var bericht = GodotStart.BerichtZeile(daten);
            Assert.Contains("Start mit OpenGL erzwungen (App 1.66.2): Absturz: der Godot-Teil endete mit Vulkan beim Start ohne Rueckmeldung (die App startete ihn einmal mit OpenGL neu)", bericht);
            Assert.Contains("Vulkan nicht verfügbar, Grund: Absturz: der Godot-Teil endete mit Vulkan beim Start", bericht);
            Assert.Contains("OpenGL, gemessen am 21.12.2026", bericht);

            // naechste Runde: gleich mit OpenGL, kein Neustart, Vulkan nie wieder versucht
            var m2 = new Mac(vulkanStuerzt: true, openGlStuerzt: false) { Renderer = m.Renderer };
            var (r2, _, _) = await Runde(m2, daten: daten);
            Assert.Single(m2.Starts);
            Assert.Equal(Startweg.OpenGlArgumente, m2.Starts[0]);
            Assert.False(m2.VulkanVersucht);
            Assert.Equal(GrafikwegStand.OpenGl, r2!.Weg);
        }
        finally
        {
            Directory.Delete(daten, true);
        }
    }

    [Fact]
    public async Task OpenGlStuerztAuch_KeineSchleife_AuchNichtInDerNaechstenRunde()
    {
        var (r, m, daten) = await Runde(new Mac(vulkanStuerzt: true, openGlStuerzt: true));
        try
        {
            Assert.Null(r);
            Assert.Equal(2, m.Starts.Count);
            var m2 = new Mac(vulkanStuerzt: true, openGlStuerzt: true);
            var (r2, _, _) = await Runde(m2, daten: daten);
            Assert.Null(r2);
            Assert.Single(m2.Starts);
        }
        finally
        {
            Directory.Delete(daten, true);
        }
    }

    /// <summary>Gegenprobe: ohne die Regel endet die Runde ohne Spiel (der erste Test waere rot).</summary>
    [Fact]
    public async Task Gegenprobe_OhneRegel_KeinSpiel()
    {
        var (r, m, daten) = await Runde(new Mac(vulkanStuerzt: true, openGlStuerzt: false), ohneRegel: true);
        try
        {
            Assert.Null(r);
            Assert.Single(m.Starts);
            Assert.Null(Gemerkt(daten));
        }
        finally
        {
            Directory.Delete(daten, true);
        }
    }

    [Theory]
    [InlineData("schrieb")]
    [InlineData("android")]
    [InlineData("laeuft")]
    public async Task Gegenprobe_KeinNeustart(string fall)
    {
        var m = new Mac(vulkanStuerzt: fall != "laeuft", openGlStuerzt: false, schreibtVorAbsturz: fall == "schrieb");
        var (r, _, daten) = await Runde(m, moeglich: fall != "android");
        try
        {
            Assert.Single(m.Starts);
            Assert.Null(Gemerkt(daten));
            Assert.Equal(fall == "laeuft", r is not null);
            Assert.DoesNotContain("erzwungen", GodotStart.BerichtZeile(daten));
        }
        finally
        {
            Directory.Delete(daten, true);
        }
    }

    /// <summary>Stuerzte OpenGL (offene OpenGL-Messung), hilft OpenGL nicht: kein Neustart.</summary>
    [Fact]
    public async Task Gegenprobe_AbsturzMitOpenGl_KeinNeustart()
    {
        var daten = Path.Combine(Path.GetTempPath(), "godotstartweg_" + Guid.NewGuid().ToString("N"));
        try
        {
            Austausch.Schreiben(Path.Combine(Austausch.Ordner(daten), Austausch.GrafikwegDatei),
                new GrafikwegStand { Laeuft = GrafikwegStand.OpenGl, AppVersion = App, Datum = Heute }.Json());
            var m = new Mac(vulkanStuerzt: false, openGlStuerzt: true) { Renderer = GrafikwegStand.OpenGl };
            var (r, _, _) = await Runde(m, daten: daten);
            Assert.Null(r);
            Assert.Single(m.Starts);
            Assert.Null(Gemerkt(daten));
        }
        finally
        {
            Directory.Delete(daten, true);
        }
    }

    /// <summary>Nach einem Update (andere App-Version) gilt der alte Startweg nicht mehr; stuerzt Vulkan wieder, genau ein Neustart.</summary>
    [Fact]
    public async Task NachUpdate_AlterStartwegGiltNicht_WiederEinmal()
    {
        var daten = Path.Combine(Path.GetTempPath(), "godotstartweg_" + Guid.NewGuid().ToString("N"));
        try
        {
            Austausch.Schreiben(Path.Combine(Austausch.Ordner(daten), Austausch.StartwegDatei),
                new Startweg(GrafikwegStand.OpenGl, "1.66.1", Startweg.GrundFuer(GrafikwegStand.Vulkan)).Json());
            Assert.Empty(Startweg.Argumente(Gemerkt(daten), App));
            var (r, m, _) = await Runde(new Mac(vulkanStuerzt: true, openGlStuerzt: false), daten: daten);
            Assert.Equal(2, m.Starts.Count);
            Assert.Equal(App, Gemerkt(daten)!.AppVersion);
            Assert.Equal(GrafikwegStand.OpenGl, r!.Weg);
        }
        finally
        {
            Directory.Delete(daten, true);
        }
    }

    [Fact]
    public void Plan_VulkanGesperrt_NieMessen()
    {
        const string grund = "Absturz: Probe";
        // schon gemessen mit Vulkan als Sieger: neu messen, Vulkan nicht verfuegbar
        var vulkanSieger = new GrafikwegStand
        {
            Weg = GrafikwegStand.Vulkan, WertOpenGl = new WegWert(30, 40, 33, TreiberG), WertVulkan = new WegWert(10, 12, 100, TreiberV),
            AppVersion = App, Datum = Heute, System = "macOS 15.7",
        };
        var p = GrafikwegPlan.Planen(vulkanSieger, GrafikwegStand.OpenGl, App, TreiberG, "macOS 15.7", Heute, null, grund);
        Assert.Equal(GrafikwegTun.Messen, p.Tun);
        Assert.Equal("Vulkan stuerzt beim Start ab", p.Grund);
        var n = GrafikwegPlan.NachMessung(p.Stand, GrafikwegStand.OpenGl, new WegWert(30, 40, 33, TreiberG), Heute, grund);
        Assert.Equal(GrafikwegTun.Spielen, n.Tun);
        Assert.Equal(GrafikwegStand.OpenGl, n.Stand.Weg);
        Assert.Equal(new WegWert(0, 0, 0, grund, true), n.Stand.WertVulkan);
        // danach: spielen ohne neue Messung
        Assert.Equal(GrafikwegTun.Spielen, GrafikwegPlan.Planen(n.Stand, GrafikwegStand.OpenGl, App, TreiberG, "macOS 15.7", Heute, null, grund).Tun);
        // offene Vulkan-Messung (Neustart dafuer stuerzte ab): sofort nicht verfuegbar, OpenGL spielt
        var offen = n.Stand with { Laeuft = GrafikwegStand.Vulkan, Neustarts = 1, Weg = "" };
        var o = GrafikwegPlan.Planen(offen, GrafikwegStand.OpenGl, App, TreiberG, "macOS 15.7", Heute, null, grund);
        Assert.Equal(GrafikwegTun.Spielen, o.Tun);
        Assert.True(o.Stand.WertVulkan!.NichtVerfuegbar);
        // Gegenprobe ohne Sperre: Vulkan wird gemessen (Neustart mit Vulkan)
        var ohne = GrafikwegPlan.NachMessung(p.Stand, GrafikwegStand.OpenGl, new WegWert(30, 40, 33, TreiberG), Heute);
        Assert.Equal(GrafikwegTun.Neustart, ohne.Tun);
        Assert.Equal(GrafikwegStand.Vulkan, ohne.Weg);
    }

    [Fact]
    public void Startweg_JsonHinUndZurueck_Gueltigkeit()
    {
        var s = new Startweg(GrafikwegStand.OpenGl, App, "Grund ä");
        Assert.Equal(s, Startweg.Lesen(s.Json()));
        Assert.Null(Startweg.Lesen(null));
        Assert.Null(Startweg.Lesen("{"));
        Assert.Null(Startweg.Gueltig(s with { Weg = GrafikwegStand.Vulkan }, App));
        Assert.Null(Startweg.Gueltig(s, "1.66.1"));
        Assert.Equal(["--rendering-method", "gl_compatibility"], Startweg.Argumente(s, App));
        Assert.Equal(GrafikwegStand.Vulkan, Startweg.AbsturzWeg(null));
        Assert.Equal(GrafikwegStand.OpenGl, Startweg.AbsturzWeg(new GrafikwegStand { Weg = GrafikwegStand.OpenGl }));
        Assert.Equal(GrafikwegStand.Vulkan, Startweg.AbsturzWeg(new GrafikwegStand { Weg = GrafikwegStand.OpenGl, Laeuft = GrafikwegStand.Vulkan }));
    }

    /// <summary>
    /// A 1.67.0 (Weisung GU-45b Punkt 2 = a): laeuft der Godot-Teil gar nicht an (auch nicht mit OpenGL: keine 3D-Grafik), meldet
    /// die Runde "nicht gestartet" (die App zeigt den Hinweis „Das Spiel braucht 3D-Grafik“); lief er an (auch erst nach dem
    /// Neustart mit OpenGL) oder stuerzte er erst spaeter ab, nie.
    /// </summary>
    [Theory]
    [InlineData(true, true, false, false)]
    [InlineData(true, false, false, true)]
    [InlineData(false, false, false, true)]
    [InlineData(true, true, true, true)]
    public async Task OhneDreiD_NichtGestartet_SonstGestartet(bool vulkanStuerzt, bool openGlStuerzt, bool schreibt, bool gestartet)
    {
        var (_, _, daten) = await Runde(new Mac(vulkanStuerzt, openGlStuerzt, schreibt));
        try
        {
            Assert.Equal(gestartet, LetzteGestartet);
        }
        finally
        {
            Directory.Delete(daten, true);
        }
    }
}
