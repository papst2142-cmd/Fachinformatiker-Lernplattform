using Lernplattform.GodotTeil;
using Lernplattform.Spiel.Godot;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung GP-36 Punkt 4 (E2), Lauf 48108455469: Waechter der Grafikweg-Messung. Abnahmesaetze: (1) kommt waehrend einer
/// Messung 20 s kein Fortschritt, gilt der Weg als "nicht verfuegbar" und es geht mit OpenGL weiter; (2) nie zweimal haengen
/// (derselbe Weg wird nicht noch einmal gemessen, der Waechter schlaegt je Runde hoechstens einmal an); (3) der Grund steht im
/// Bericht; (4) ohne Haenger aendert der Waechter nichts (Gegenproben: Fortschritt, keine Messung, 19,9 s).
/// Der Haenger ist nachgestellt: ein Starter spielt den Godot-Teil, der nach dem Beginn der Vulkan-Messung nichts mehr schreibt.
/// In der Sammlung "Haenger" (GodotStart.Starter ist prozessweit).
/// </summary>
[Collection("Haenger")]
public sealed class GodotWaechterTests
{
    private const string App = "1.55.0", Heute = "08.12.2026", TreiberG = "opengl3 ES 3.2 | SwiftShader", TreiberV = "vulkan 1.3.0 | SwiftShader";

    private static TimeSpan S(double s) => TimeSpan.FromSeconds(s);

    /// <summary>Stand wie im Emulator: OpenGL gemessen, Vulkan-Messung begonnen.</summary>
    private static GrafikwegStand VulkanMisst() => new()
    {
        Laeuft = GrafikwegStand.Vulkan,
        MessBeginn = true,
        WertOpenGl = new WegWert(16.6, 18.0, 58.2, TreiberG),
        AppVersion = App,
        Datum = Heute,
    };

    [Fact]
    public void Haenger_NachZwanzigSekundenOhneFortschritt()
    {
        var json = VulkanMisst().Json();
        var w = new Waechter();
        Assert.False(w.Pruefen(json, "7", S(0)));
        Assert.False(w.Pruefen(json, "7", S(19.9)));
        Assert.True(w.Pruefen(json, "7", S(20)));
        Assert.Equal(GrafikwegStand.Vulkan, w.HaengenderWeg);
        // ohne lebt.txt (Godot haengt schon vor dem ersten Bild) ebenso
        var ohne = new Waechter();
        Assert.False(ohne.Pruefen(json, null, S(5)));
        Assert.True(ohne.Pruefen(json, null, S(25)));
    }

    /// <summary>Faden im Godot-Teil (Lauf 48117072826: Android friert die App ein): gleicher Blick ueber den Stand im Speicher.</summary>
    [Fact]
    public void FadenImGodotTeil_GleicheRegel()
    {
        var w = new Waechter();
        Assert.False(w.Pruefen(VulkanMisst(), 41, S(0)));
        Assert.False(w.Pruefen(VulkanMisst(), 42, S(10)));
        Assert.False(w.Pruefen(VulkanMisst(), 42, S(29.9)));
        Assert.True(w.Pruefen(VulkanMisst(), 42, S(30)));
        var ohne = new Waechter();
        Assert.False(ohne.Pruefen(VulkanMisst() with { MessBeginn = false }, 42, S(0)));
        Assert.False(ohne.Pruefen(VulkanMisst() with { MessBeginn = false }, 42, S(100)));
    }

    [Fact]
    public void Gegenprobe_Fortschritt_KeinHaenger()
    {
        var json = VulkanMisst().Json();
        var w = new Waechter();
        for (var t = 0; t <= 120; t++)
        {
            // Zaehler aendert sich alle 15 s (langsames Laden): nie 20 s gleich
            Assert.False(w.Pruefen(json, (t / 15).ToString(System.Globalization.CultureInfo.InvariantCulture), S(t)), "t=" + t);
        }
    }

    [Fact]
    public void Gegenprobe_KeineMessung_KeinHaenger()
    {
        var w = new Waechter();
        var gemessen = (VulkanMisst() with { Laeuft = "", MessBeginn = false, Weg = GrafikwegStand.OpenGl }).Json();
        var neustart = (VulkanMisst() with { MessBeginn = false }).Json();
        for (var t = 0; t <= 120; t += 5)
        {
            Assert.False(w.Pruefen(gemessen, "3", S(t)));
            Assert.False(w.Pruefen(neustart, "3", S(t)));
            Assert.False(w.Pruefen(null, null, S(t)));
        }
    }

    [Fact]
    public void NeueMessung_StartetUhrNeu()
    {
        var w = new Waechter();
        var openGl = (VulkanMisst() with { Laeuft = GrafikwegStand.OpenGl, WertOpenGl = null }).Json();
        Assert.False(w.Pruefen(openGl, "1", S(0)));
        Assert.False(w.Pruefen(openGl, "1", S(15)));
        // OpenGL fertig, Vulkan beginnt mit altem Zaehlerstand: Uhr beginnt neu
        Assert.False(w.Pruefen(VulkanMisst().Json(), "1", S(16)));
        Assert.False(w.Pruefen(VulkanMisst().Json(), "1", S(35)));
        Assert.True(w.Pruefen(VulkanMisst().Json(), "1", S(36)));
    }

    [Fact]
    public void Planen_MitGrundDesWaechters_VulkanNichtVerfuegbar_OpenGl()
    {
        var grund = Waechter.Grund(GrafikwegStand.Vulkan);
        var plan = GrafikwegPlan.Planen(VulkanMisst(), GrafikwegStand.Vulkan, App, TreiberV, "Android 16", Heute, grund);
        Assert.Equal(GrafikwegTun.Neustart, plan.Tun);
        Assert.Equal(GrafikwegStand.OpenGl, plan.Weg);
        Assert.Equal(GrafikwegStand.OpenGl, plan.Stand.Weg);
        Assert.Equal("", plan.Stand.Laeuft);
        Assert.True(plan.Stand.WertVulkan!.NichtVerfuegbar);
        Assert.Equal(grund, plan.Stand.WertVulkan.Treiber);
        Assert.Contains("Vulkan nicht verfügbar, Grund: Haenger: Vulkan kam waehrend der Messung 20 s lang nicht weiter", plan.Stand.BerichtZeile());
        // danach mit OpenGL: spielen, keine neue Messung (nie zweimal haengen)
        var danach = GrafikwegPlan.Planen(GrafikwegStand.Lesen(plan.Stand.Json()), GrafikwegStand.OpenGl, App, TreiberG, "Android 16", Heute, grund);
        Assert.Equal(GrafikwegTun.Spielen, danach.Tun);
        // Gegenprobe ohne Waechter-Grund: alter Text (Absturz)
        var ohne = GrafikwegPlan.Planen(VulkanMisst(), GrafikwegStand.Vulkan, App, TreiberV, "Android 16", Heute);
        Assert.Equal("Messung abgebrochen (Absturz oder Haenger)", ohne.Stand.WertVulkan!.Treiber);
    }

    /// <summary>
    /// Ende zu Ende ueber die Dateien: der nachgestellte Godot-Teil beginnt die Vulkan-Messung und schreibt danach nichts mehr.
    /// Der Starter ruft den Waechter wie die echten Starter (Android/Windows) mit fortlaufender Uhr; schlaegt er an, "beendet"
    /// er den Godot-Teil. Die Runde startet genau einmal neu; der Godot-Teil plant mit waechter.txt und spielt mit OpenGL.
    /// </summary>
    /// <summary>
    /// Spiel-Knopf (Plan GP-14 Schritt 4), seit A 1.67.0 (Liste GU-46 A1-A3): jeder Weg ins Spiel und „Knöpfe anordnen“ startet den
    /// Godot-Teil, eine Wahl gibt es nicht mehr; fehlt er im Paket, kommt der Hinweis ohne 3D statt der alten Spielseite.
    /// Gegenprobe im Quelltext: kein Rueckweg in eine Spielseite der App.
    /// </summary>
    [Fact]
    public void SpielKnopf_StartetImmerGodot()
    {
        var views = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Views");
        var godot = File.ReadAllText(Path.Combine(views, "MainView.Godot.cs")).ReplaceLineEndings("\n");
        var main = File.ReadAllText(Path.Combine(views, "MainView.axaml.cs")).ReplaceLineEndings("\n");
        Assert.Contains("internal static bool GodotStatt(string id) => id == Seiten.Spiel;", godot, StringComparison.Ordinal);
        Assert.Contains("if (!GodotStart.Verfuegbar)\n            {\n                throw new InvalidOperationException(", godot, StringComparison.Ordinal);
        Assert.Contains("        await GodotSpielAsync(anordnen: true);\n    }\n", main, StringComparison.Ordinal);
        foreach (var alt in new[] { "SpielSeite", "OhneGodot", "StattSpielseite", "SpielStart.Aktiv" })
        {
            Assert.DoesNotContain(alt, godot + main, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Runde_Haenger_NeustartMitOpenGl_GrundImBericht(bool haengt)
    {
        var daten = Path.Combine(Path.GetTempPath(), "godotwaechter_" + Guid.NewGuid().ToString("N"));
        var alt = GodotStart.Starter;
        var starts = 0;
        var angeschlagen = 0;
        try
        {
            GodotStart.Starter = ordner =>
            {
                starts++;
                var datei = Path.Combine(ordner, Austausch.GrafikwegDatei);
                var stand = GrafikwegStand.Lesen(Austausch.Lesen(datei)) ?? VulkanMisst() with { MessBeginn = false };
                var plan = GrafikwegPlan.Planen(stand, GrafikwegStand.Vulkan, App, TreiberV, "Android 16", Heute,
                    Austausch.Lesen(Path.Combine(ordner, Austausch.WaechterDatei)));
                Austausch.Schreiben(datei, plan.Stand.Json());
                if (plan.Tun == GrafikwegTun.Messen)
                {
                    // Godot zeichnet noch 3 s (lebt.txt zaehlt), dann haengt er (oder misst fertig)
                    var w = new Waechter();
                    for (var t = 0.0; t < 120; t += 0.25)
                    {
                        if (t < 3 || !haengt)
                        {
                            Austausch.Schreiben(Path.Combine(ordner, Austausch.LebtDatei), ((int)t).ToString(System.Globalization.CultureInfo.InvariantCulture));
                        }
                        if (!haengt && t >= 10)
                        {
                            var nach = GrafikwegPlan.NachMessung(plan.Stand, GrafikwegStand.Vulkan, new WegWert(8, 9, 120, TreiberV), Heute);
                            Austausch.Schreiben(datei, nach.Stand.Json());
                            break;
                        }
                        if (GodotStart.WaechterSchritt(w, ordner, TimeSpan.FromSeconds(t)))
                        {
                            angeschlagen++;
                            // letzte Aenderung des Zaehlers bei 2 s ("2"), danach 20 s gleich
                            Assert.InRange(t, 2 + 20, 2 + 20.25);
                            return Task.CompletedTask;
                        }
                    }
                }
                Austausch.Schreiben(Path.Combine(ordner, Austausch.RueckgabeDatei),
                    new Rueckgabe(GrafikwegStand.Lesen(Austausch.Lesen(datei))!.Weg, 1000, 58, 16.6, 18, "zurueck").Json());
                Austausch.Schreiben(Path.Combine(ordner, Austausch.EndeDatei), "zurueck");
                return Task.CompletedTask;
            };
            // vorige Runde hinterliess waechter.txt: die neue Runde loescht sie vor dem Start
            Austausch.Schreiben(Path.Combine(Austausch.Ordner(daten), Austausch.WaechterDatei), "alt");
            Austausch.Schreiben(Path.Combine(Austausch.Ordner(daten), Austausch.GrafikwegDatei), (VulkanMisst() with { MessBeginn = false }).Json());
            var r = await GodotStart.Runde(daten, new Uebergabe("niedrig", "2026-12-08", "Handy", App));
            var bericht = GodotStart.BerichtZeile(daten);
            if (haengt)
            {
                Assert.Equal(1, angeschlagen);
                Assert.Equal(2, starts);
                Assert.Equal(GrafikwegStand.OpenGl, r!.Weg);
                Assert.Contains("OpenGL, gemessen am 08.12.2026 (OpenGL 58,2 Bilder je Sekunde, Vulkan: nicht verfügbar)", bericht);
                Assert.Contains("Vulkan nicht verfügbar, Grund: Haenger: Vulkan kam waehrend der Messung 20 s lang nicht weiter (Waechter der App)", bericht);
            }
            else
            {
                Assert.Equal(0, angeschlagen);
                Assert.Equal(1, starts);
                Assert.DoesNotContain("nicht verfügbar", bericht);
                Assert.False(File.Exists(Path.Combine(Austausch.Ordner(daten), Austausch.WaechterDatei)));
            }
        }
        finally
        {
            GodotStart.Starter = alt;
            if (Directory.Exists(daten))
            {
                Directory.Delete(daten, true);
            }
        }
    }

    /// <summary>
    /// GP-50 Fund 3 (Nico PC 09.12.2026 05:33, Hauptfaden 27,4 s still): ein Start, der 30 s braucht (nachgestellt: der Starter
    /// haelt seinen Faden an, wie <c>Process.Start</c>, solange der Virenschutz das neue Programm prueft), haelt den Aufrufer
    /// nicht an. Die Runde kehrt sofort zurueck; erst wenn der Start fertig ist, endet sie. Gegenprobe: derselbe Starter direkt
    /// ueber <see cref="GodotStart.Runde"/> haelt den aufrufenden Faden an (so war es in A 1.55.0).
    /// A 1.56.1 (Sammelliste 556, Weisung GP-79 Punkt 3): "laeuft nicht im Aufrufer-Faden" heisst: der Starter laeuft nicht, solange
    /// der Aufrufer noch im Aufruf steckt, auf dessen Faden. Der Vergleich der Faden-Kennung allein war falsch: im ganzen Lauf ist der
    /// Pool voll, der Start wartet in der Schlange, bis der Testfaden beim ersten await frei wird, und laeuft dann (richtig im
    /// Hintergrund) auf demselben Pool-Faden (Kennung 9 = 9). Gegenprobe: direkt gerufen meldet dieselbe Pruefung "im Aufruf".
    /// </summary>
    [Fact]
    public async Task VerzoegerterStart_AppBleibtBedienbar()
    {
        var daten = Path.Combine(Path.GetTempPath(), "godotstart_" + Guid.NewGuid().ToString("N"));
        var alt = GodotStart.Starter;
        using var frei = new ManualResetEventSlim(false);
        var aufrufer = -1;
        var imAufruf = false;
        var startImAufruf = false;
        try
        {
            GodotStart.Starter = ordner =>
            {
                // laeuft der Starter, waehrend der Aufrufer noch im Aufruf steckt, auf dessen Faden, dann haelt er ihn an
                Volatile.Write(ref startImAufruf, Volatile.Read(ref imAufruf) && Environment.CurrentManagedThreadId == Volatile.Read(ref aufrufer));
                // haelt seinen Faden bis zu 30 s an (wie Process.Start waehrend der Pruefung durch den Virenschutz)
                Assert.True(frei.Wait(TimeSpan.FromSeconds(30)), "Start wurde nie freigegeben");
                Austausch.Schreiben(Path.Combine(ordner, Austausch.EndeDatei), "zurueck");
                return Task.CompletedTask;
            };
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            Volatile.Write(ref aufrufer, Environment.CurrentManagedThreadId);
            Volatile.Write(ref imAufruf, true);
            var runde = GodotStart.RundeImHintergrund(daten, new Uebergabe("niedrig", "2026-12-09", "PC", App));
            Volatile.Write(ref imAufruf, false);
            var zurueck = uhr.Elapsed;
            Assert.True(zurueck < TimeSpan.FromSeconds(1), "Aufrufer wartete " + zurueck.TotalMilliseconds + " ms");
            Assert.False(runde.IsCompleted);
            // der Aufrufer kann weiterarbeiten, waehrend der Start noch haengt
            await Task.Delay(300, TestContext.Current.CancellationToken);
            Assert.False(runde.IsCompleted);
            frei.Set();
            await runde.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
            Assert.False(Volatile.Read(ref startImAufruf), "Start lief im Aufrufer-Faden, waehrend der Aufrufer noch im Aufruf steckte");
            // Gegenprobe: direkt gerufen haelt derselbe Starter den aufrufenden Faden an
            frei.Reset();
            var direktUhr = System.Diagnostics.Stopwatch.StartNew();
            var loslassen = Task.Run(async () =>
            {
                await Task.Delay(1500).ConfigureAwait(false);
                frei.Set();
            }, TestContext.Current.CancellationToken);
            Volatile.Write(ref startImAufruf, false);
            Volatile.Write(ref aufrufer, Environment.CurrentManagedThreadId);
            Volatile.Write(ref imAufruf, true);
            var direkt = GodotStart.Runde(daten, new Uebergabe("niedrig", "2026-12-09", "PC", App));
            Volatile.Write(ref imAufruf, false);
            Assert.True(direktUhr.Elapsed >= TimeSpan.FromSeconds(1.4), "Gegenprobe: direkter Aufruf kehrte nach " + direktUhr.Elapsed.TotalMilliseconds + " ms zurueck");
            Assert.True(Volatile.Read(ref startImAufruf), "Gegenprobe: die Pruefung erkennt den Start im Aufrufer-Faden nicht");
            await direkt;
            await loslassen;
        }
        finally
        {
            frei.Set();
            GodotStart.Starter = alt;
            if (Directory.Exists(daten))
            {
                Directory.Delete(daten, true);
            }
        }
    }
}
