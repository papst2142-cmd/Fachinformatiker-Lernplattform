using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.66.3 (Weisung GU-41, Nicos Lenovo-Test 21.12.2026 09:22-09:27 MEZ): nach dem Update auf A 1.66.2 endete der erste
/// Spielstart waehrend der OpenGL-Messung ohne Meldung. Der naechste Start fand die offene Messung, trug OpenGL als "nicht
/// verfuegbar" ein ("Plan Neustart vulkan (Messung opengl offen)") und das Spiel lief bis zum naechsten Update mit Vulkan
/// (23 statt 54 Bilder je Sekunde). Nicos Ziel: ein Geraet mit funktionierendem OpenGL misst nach dem Update wieder OpenGL
/// und waehlt es; ein einmaliger Abbruch sperrt OpenGL nicht dauerhaft. Haenger (Grund des Waechters) und ein zweiter Abbruch
/// bleiben wie bisher "nicht verfuegbar" (nie eine Schleife).
/// </summary>
public sealed class GodotGrafikwegAbbruchTests
{
    private const string AppAlt = "1.66.1", AppNeu = "1.66.2", Sys = "Android 16", Heute = "21.12.2026";
    private const string G = GrafikwegStand.OpenGl, V = GrafikwegStand.Vulkan;
    private const string TreiberG = "opengl3 OpenGL ES 3.2 v1.r49p1 | Mali-G52 MC2", TreiberV = "vulkan 1.3.278 | Mali-G52 MC2";

    private static string T(string weg) => weg == G ? TreiberG : TreiberV;

    // Lenovo TB311FU (Bericht A 1.66.1, 20.12.2026): OpenGL 53,7 und Vulkan 23,1 Bilder je Sekunde
    private static double Mitte(string weg) => weg == G ? 1000 / 53.7 : 1000 / 23.1;

    /// <summary>Stand des Lenovo vor dem Update: mit A 1.66.1 gemessen, OpenGL gewaehlt.</summary>
    private static GrafikwegStand Vorher() => new()
    {
        Weg = G,
        WertOpenGl = new WegWert(Mitte(G), Mitte(G) * 1.1, 53.7, TreiberG),
        WertVulkan = new WegWert(Mitte(V), Mitte(V) * 1.1, 23.1, TreiberV),
        Datum = "20.12.2026",
        AppVersion = AppAlt,
        System = Sys,
    };

    /// <summary>
    /// Starts wie Godot: Plan lesen und schreiben (ueber JSON wie die Datei), bei Neustart mit dem verlangten Weg weiter, bei
    /// Messen den Wert eintragen. <paramref name="abbrueche"/> = so oft endet eine Messung dieses Wegs ohne Rueckmeldung
    /// (Prozess weg, der naechste Start findet "laeuft" + "mess_beginn").
    /// </summary>
    private static (GrafikwegStand Stand, List<string> Ablauf) Durchspielen(GrafikwegStand? stand, string start, string abbruchWeg, int abbrueche, string? waechter = null)
    {
        var weg = start;
        var ablauf = new List<string>();
        for (var i = 0; i < 12; i++)
        {
            var plan = GrafikwegPlan.Planen(stand, weg, AppNeu, T(weg), Sys, Heute, waechter);
            stand = GrafikwegStand.Lesen(plan.Stand.Json());
            Assert.NotNull(stand);
            ablauf.Add($"{plan.Tun} {plan.Weg} ({plan.Grund})");
            if (plan.Tun == GrafikwegTun.Spielen)
            {
                return (stand!, ablauf);
            }
            if (plan.Tun == GrafikwegTun.Neustart)
            {
                weg = plan.Weg;
                continue;
            }
            if (weg == abbruchWeg && abbrueche > 0)
            {
                abbrueche--;
                ablauf.Add("abgebrochen " + weg);
                continue;
            }
            var nach = GrafikwegPlan.NachMessung(stand!, weg, new WegWert(Mitte(weg), Mitte(weg) * 1.1, 1000 / Mitte(weg), T(weg)), Heute);
            stand = GrafikwegStand.Lesen(nach.Stand.Json());
            ablauf.Add($"gemessen {weg} -> {nach.Tun} {nach.Weg}");
            if (nach.Tun == GrafikwegTun.Spielen)
            {
                return (stand!, ablauf);
            }
            weg = nach.Weg;
        }
        throw new InvalidOperationException("kein Ende: " + string.Join(" | ", ablauf));
    }

    /// <summary>Gegenprobe-Test (GU-41 Punkt 2): genau Nicos Ablauf. Mit A 1.66.2 rot ("Neustart vulkan", OpenGL nicht verfuegbar).</summary>
    [Fact]
    public void Lenovo_NachUpdate_EinAbbruchDerOpenGlMessung_MisstNochmalUndWaehltOpenGl()
    {
        // erster Start nach dem Update: neue App-Version, OpenGL wird gemessen (Stand mit mess_beginn steht vorher in der Datei)
        var erster = GrafikwegPlan.Planen(Vorher(), G, AppNeu, TreiberG, Sys, Heute);
        Assert.Equal((GrafikwegTun.Messen, G, "neue App-Version"), (erster.Tun, erster.Weg, erster.Grund));
        Assert.True(erster.Stand.MessBeginn);
        // ... der Prozess endet ohne Rueckmeldung. Zweiter Start (Godot startet mit dem gewaehlten Weg OpenGL):
        var zweiter = GrafikwegPlan.Planen(GrafikwegStand.Lesen(erster.Stand.Json()), G, AppNeu, TreiberG, Sys, Heute);
        Assert.Equal((GrafikwegTun.Messen, G), (zweiter.Tun, zweiter.Weg));
        Assert.Equal(GrafikwegPlan.GrundWiederholung, zweiter.Grund);
        Assert.Null(zweiter.Stand.WertOpenGl);
        Assert.Equal(1, zweiter.Stand.Abbrueche);
        // ganzer Ablauf bis zur Wahl: OpenGL gemessen und gewaehlt, nicht "nicht verfuegbar"
        var (stand, ablauf) = Durchspielen(Vorher(), G, G, 1);
        Assert.Equal(G, stand.Weg);
        Assert.False(stand.WertOpenGl!.NichtVerfuegbar);
        Assert.False(stand.WertVulkan!.NichtVerfuegbar);
        Assert.Equal(0, stand.Abbrueche);
        Assert.Equal(2, ablauf.Count(a => a.StartsWith("Messen opengl", StringComparison.Ordinal)));
        Assert.DoesNotContain("nicht verfügbar", stand.Zeile());
        Assert.Equal(GrafikwegTun.Spielen, GrafikwegPlan.Planen(stand, G, AppNeu, TreiberG, Sys, Heute).Tun);
    }

    /// <summary>Startet Godot nach dem Abbruch mit Vulkan (Vorgabe des Projekts), geht es zur Wiederholung erst zurueck auf OpenGL.</summary>
    [Fact]
    public void Abbruch_StartMitVulkan_NeustartAufOpenGlZurWiederholung()
    {
        var erster = GrafikwegPlan.Planen(Vorher(), G, AppNeu, TreiberG, Sys, Heute);
        var plan = GrafikwegPlan.Planen(GrafikwegStand.Lesen(erster.Stand.Json()), V, AppNeu, TreiberV, Sys, Heute);
        Assert.Equal((GrafikwegTun.Neustart, G, GrafikwegPlan.GrundWiederholung), (plan.Tun, plan.Weg, plan.Grund));
        Assert.False(plan.Stand.MessBeginn);
        var (stand, _) = Durchspielen(GrafikwegStand.Lesen(erster.Stand.Json()), V, G, 0);
        Assert.Equal(G, stand.Weg);
        Assert.False(stand.WertOpenGl!.NichtVerfuegbar);
    }

    /// <summary>Nie eine Schleife: bricht auch die Wiederholung ab, gilt OpenGL wie bisher als nicht verfuegbar.</summary>
    [Fact]
    public void ZweiAbbrueche_OpenGlNichtVerfuegbar_KeineSchleife()
    {
        var (stand, ablauf) = Durchspielen(Vorher(), G, G, 2);
        Assert.Equal(V, stand.Weg);
        Assert.True(stand.WertOpenGl!.NichtVerfuegbar);
        Assert.Equal("Messung abgebrochen (Absturz oder Haenger)", stand.WertOpenGl.Treiber);
        Assert.Equal(2, ablauf.Count(a => a.StartsWith("Messen opengl", StringComparison.Ordinal)));
        // danach spielen, keine dritte Messung
        Assert.Equal(GrafikwegTun.Spielen, GrafikwegPlan.Planen(stand, V, AppNeu, TreiberV, Sys, Heute).Tun);
    }

    /// <summary>Haenger mit Grund des Waechters (GP-36: nie zweimal haengen): keine Wiederholung, sofort nicht verfuegbar.</summary>
    [Fact]
    public void Haenger_MitGrundDesWaechters_KeineWiederholung()
    {
        var erster = GrafikwegPlan.Planen(Vorher(), G, AppNeu, TreiberG, Sys, Heute);
        var grund = Waechter.Grund(G);
        var plan = GrafikwegPlan.Planen(GrafikwegStand.Lesen(erster.Stand.Json()), G, AppNeu, TreiberG, Sys, Heute, grund);
        Assert.Equal((GrafikwegTun.Neustart, V), (plan.Tun, plan.Weg));
        Assert.True(plan.Stand.WertOpenGl!.NichtVerfuegbar);
        Assert.Equal(grund, plan.Stand.WertOpenGl.Treiber);
    }

    /// <summary>Vulkan wird nach einem Abbruch nie wiederholt (OpenGL laeuft ueberall, GP-36 unveraendert).</summary>
    [Fact]
    public void AbbruchVulkan_KeineWiederholung()
    {
        var (stand, ablauf) = Durchspielen(Vorher(), G, V, 1);
        Assert.Equal(G, stand.Weg);
        Assert.True(stand.WertVulkan!.NichtVerfuegbar);
        Assert.Equal(1, ablauf.Count(a => a.StartsWith("Messen vulkan", StringComparison.Ordinal)));
    }

    /// <summary>Staende bis A 1.66.2 haben kein Feld "abbrueche" (= 0); das Feld geht ueber JSON mit.</summary>
    [Fact]
    public void Abbrueche_AlterStandOhneFeld_UndJson()
    {
        var alt = "{\"format\":1,\"weg\":\"\",\"laeuft\":\"opengl\",\"mess_beginn\":true,\"neustarts\":0,\"opengl\":null,\"vulkan\":null,\"datum\":\"21.12.2026\",\"app_version\":\"1.66.2\",\"system\":\"Android 16\"}";
        var s = GrafikwegStand.Lesen(alt);
        Assert.NotNull(s);
        Assert.Equal(0, s!.Abbrueche);
        Assert.Equal(1, GrafikwegStand.Lesen((s with { Abbrueche = 1 }).Json())!.Abbrueche);
    }

    /// <summary>GU-41 Punkt 1 (Beleg-Werkzeug): Zeile je Prozessende im Bericht nennt Prozess, Grund in Worten und Speicher.</summary>
    [Fact]
    public void ProzessEndeZeile_NenntProzessGrundUndSpeicher()
    {
        var z = Lernplattform.Spiel.Godot.GodotStart.ProzessEndeZeile("io.github.papst2142cmd.lernplattform:spiel",
            new DateTime(2026, 12, 21, 9, 22, 47), 3, 0, "lmk", 812 * 1024, 905 * 1024);
        Assert.Equal("21.12.2026 09:22:47 :spiel: vom System wegen Speichermangel beendet (Grund 3, Status 0, Speicher PSS 812 MB, RSS 905 MB; lmk)", z);
        Assert.StartsWith("21.12.2026 09:22:50 Hauptprozess: Absturz im Programmcode (nativ) (Grund 5, Status 11",
            Lernplattform.Spiel.Godot.GodotStart.ProzessEndeZeile("io.github.papst2142cmd.lernplattform", new DateTime(2026, 12, 21, 9, 22, 50), 5, 11, null, 0, 0));
        Assert.Equal("unbekannt", Lernplattform.Spiel.Godot.GodotStart.ProzessEndeGrund(99));
    }
}
