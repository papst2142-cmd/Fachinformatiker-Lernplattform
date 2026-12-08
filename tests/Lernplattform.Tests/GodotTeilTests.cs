using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 1 (Weisungen GP-31 B, GP-32 Nico 3b): Austausch-Dateien zwischen App und Godot-Teil und der Plan der
/// Grafikweg-Messung beim ersten Start (beide Wege messen, schnelleren nehmen, absturzfest, neu messen nach Update,
/// Treiberwechsel und Knopf). Prueft Nicos Ziel: Lenovo (OpenGL schneller) waehlt OpenGL, S24 (Vulkan schneller) Vulkan.
/// </summary>
public sealed class GodotTeilTests
{
    private const string App = "1.55.0", Heute = "08.12.2026", TreiberG = "opengl3 ES 3.2 | Mali-G57", TreiberV = "vulkan 1.3 | Mali-G57";
    private const string G = GrafikwegStand.OpenGl, V = GrafikwegStand.Vulkan;

    private static string T(string weg) => weg == G ? TreiberG : TreiberV;

    /// <summary>Spielt Starts durch wie Godot: Plan schreiben, bei Neustart mit dem verlangten Weg weiter, bei Messen den Wert
    /// des Geraets eintragen. <paramref name="kann"/> = Wege, mit denen das Geraet wirklich startet (sonst faellt es auf OpenGL).</summary>
    private static (GrafikwegStand Stand, int Starts, List<string> Ablauf) Durchspielen(Func<string, double> mitte, string start = V,
        GrafikwegStand? stand = null, string? marke = null, string[]? kann = null, string? absturzBei = null)
    {
        kann ??= [G, V];
        var weg = start;
        var ablauf = new List<string>();
        for (var starts = 1; starts <= 12; starts++)
        {
            var aktuell = kann.Contains(weg) ? weg : G;
            var plan = GrafikwegPlan.Planen(stand, aktuell, App, T(aktuell), marke, Heute);
            stand = GrafikwegStand.Lesen(plan.Stand.Json());
            Assert.NotNull(stand);
            ablauf.Add($"{plan.Tun} {plan.Weg}");
            if (plan.Tun == GrafikwegTun.Spielen)
            {
                return (stand!, starts, ablauf);
            }
            if (plan.Tun == GrafikwegTun.Neustart)
            {
                weg = plan.Weg;
                continue;
            }
            if (absturzBei == aktuell)
            {
                // Absturz waehrend der Messung: der naechste Start findet "laeuft" + "mess_beginn" vor
                absturzBei = null;
                continue;
            }
            var m = mitte(aktuell);
            var nach = GrafikwegPlan.NachMessung(stand!, aktuell, new WegWert(m, m * 1.2, 1000 / m, T(aktuell)), Heute);
            stand = GrafikwegStand.Lesen(nach.Stand.Json());
            ablauf.Add($"gemessen {aktuell} -> {nach.Tun} {nach.Weg}");
            if (nach.Tun == GrafikwegTun.Spielen)
            {
                return (stand!, starts, ablauf);
            }
            weg = nach.Weg;
        }
        throw new InvalidOperationException("kein Ende: " + string.Join(" | ", ablauf));
    }

    [Fact]
    public void Lenovo_WaehltOpenGl_S24_WaehltVulkan()
    {
        // Werte aus Tor 1 (GP-30): Lenovo OpenGL 55,0 / Vulkan ~31; S24 Vulkan 120 / OpenGL ~60
        var lenovo = Durchspielen(w => w == G ? 1000 / 55.0 : 1000 / 31.0);
        Assert.Equal(G, lenovo.Stand.Weg);
        Assert.Equal("", lenovo.Stand.Laeuft);
        Assert.NotNull(lenovo.Stand.WertOpenGl);
        Assert.NotNull(lenovo.Stand.WertVulkan);
        var s24 = Durchspielen(w => w == V ? 1000 / 120.0 : 1000 / 60.0);
        Assert.Equal(V, s24.Stand.Weg);
        // Bericht nennt beide Werte und die Wahl
        Assert.Equal("Vulkan, gemessen am 08.12.2026 (OpenGL 60,0, Vulkan 120,0 Bilder je Sekunde)", s24.Stand.Zeile());
    }

    [Fact]
    public void Gleichstand_InnerhalbFuenfProzent_NimmtOpenGl()
    {
        Assert.Equal(G, Durchspielen(w => w == V ? 19.5 : 20.0).Stand.Weg);
        Assert.Equal(V, Durchspielen(w => w == V ? 18.9 : 20.0).Stand.Weg);
    }

    [Fact]
    public void Gemessen_StartetDirektOhneNeueMessung()
    {
        var (stand, _, _) = Durchspielen(w => w == G ? 18.0 : 32.0);
        var plan = GrafikwegPlan.Planen(stand, G, App, TreiberG, null, Heute);
        Assert.Equal(GrafikwegTun.Spielen, plan.Tun);
        // startet Godot ohne Einstellung mit Vulkan, geht es ohne Messung auf den gewaehlten Weg
        var falsch = GrafikwegPlan.Planen(stand, V, App, TreiberV, null, Heute);
        Assert.Equal((GrafikwegTun.Neustart, G), (falsch.Tun, falsch.Weg));
    }

    [Theory]
    [InlineData("1.56.0", TreiberG, null, "neue App-Version")]
    [InlineData(App, "opengl3 ES 3.2 V2 | Mali-G57", null, "neuer Treiber oder anderer Grafikchip")]
    [InlineData(App, TreiberG, "2026-12-09 10:00", "Knopf \"Grafikweg neu messen\"")]
    public void NeuMessen_NachUpdateTreiberOderKnopf(string app, string treiber, string? marke, string grund)
    {
        var (stand, _, _) = Durchspielen(w => w == G ? 18.0 : 32.0);
        var plan = GrafikwegPlan.Planen(stand, G, app, treiber, marke, Heute);
        Assert.Equal(grund, plan.Grund);
        Assert.Equal((GrafikwegTun.Messen, G), (plan.Tun, plan.Weg));
        Assert.True(plan.Stand.MessBeginn);
        // dieselbe Marke ein zweites Mal loest keine Messung mehr aus (die App schreibt nur die Marke, Godot nur das Ergebnis)
        if (marke is not null)
        {
            var fertig = Durchspielen(w => w == G ? 18.0 : 32.0, G, stand, marke).Stand;
            Assert.Equal(marke, fertig.NeuMessenGesehen);
            Assert.Equal(GrafikwegTun.Spielen, GrafikwegPlan.Planen(fertig, G, App, TreiberG, marke, Heute).Tun);
        }
    }

    [Fact]
    public void AbsturzBeiVulkan_VulkanNichtVerfuegbar_NieZweimalHaengen()
    {
        var (stand, _, ablauf) = Durchspielen(w => w == V ? 8.0 : 18.0, absturzBei: V);
        Assert.Equal(G, stand.Weg);
        Assert.True(stand.WertVulkan!.NichtVerfuegbar);
        Assert.Contains("nicht verfügbar", stand.Zeile());
        // nach dem Absturz genau eine Messung Vulkan, nie eine zweite
        Assert.Single(ablauf, a => a == "Messen vulkan");
    }

    [Fact]
    public void OhneVulkan_FaelltGodotZurueck_OpenGlOhneEndlosNeustart()
    {
        var (stand, starts, _) = Durchspielen(w => 18.0, kann: [G]);
        Assert.Equal(G, stand.Weg);
        Assert.True(stand.WertVulkan!.NichtVerfuegbar);
        Assert.True(starts <= 2 + GrafikwegPlan.NeustartsJeWeg + 1, "Starts " + starts);
    }

    [Fact]
    public void KaputteOderFremdeDateien_MessenNeu()
    {
        Assert.Null(GrafikwegStand.Lesen("{kaputt"));
        Assert.Null(GrafikwegStand.Lesen("{\"format\":99}"));
        Assert.Equal(GrafikwegTun.Neustart, GrafikwegPlan.Planen(GrafikwegStand.Lesen(null), V, App, TreiberV, null, Heute).Tun);
        Assert.Null(Uebergabe.Lesen("{\"format\":1,\"stufe\":\"ultra\"}"));
    }

    /// <summary>GP-44 Frage 1 = b: Ringfarben der App gehen mit; ohne Farben bleibt die Datei wie bisher; falsche Farbe = leer.</summary>
    [Fact]
    public void Uebergabe_RingFarben()
    {
        var ohne = new Uebergabe("niedrig", "2026-12-08", "Handy", App);
        Assert.DoesNotContain("ring_", ohne.Json(), StringComparison.Ordinal);
        var mit = ohne with { RingA = "#22D3EE", RingB = "#F472B6", RingGrund = "#2C1A4D" };
        Assert.Equal(mit, Uebergabe.Lesen(mit.Json()));
        var falsch = Uebergabe.Lesen(mit.Json().Replace("#22D3EE", "rot", StringComparison.Ordinal))!;
        Assert.Equal("", falsch.RingA);
        Assert.Equal("#F472B6", falsch.RingB);
        Assert.Equal("", Uebergabe.Farbe("#12345G"));
        Assert.Equal("#ABCDEF", Uebergabe.Farbe("#ABCDEF"));
    }

    [Fact]
    public void Uebergabe_Rueckgabe_HinUndZurueck()
    {
        var u = new Uebergabe("niedrig", "2026-12-08", "Handy", App);
        Assert.Equal(u, Uebergabe.Lesen(u.Json()));
        var r = new Rueckgabe(V, 1234.5, 119.9, 8.34, 9.1, "zurueck");
        Assert.Equal(r, Rueckgabe.Lesen(r.Json()));
        var ordner = Path.Combine(Path.GetTempPath(), "godotteil_" + Guid.NewGuid().ToString("N"));
        try
        {
            var pfad = Path.Combine(Austausch.Ordner(ordner), Austausch.UebergabeDatei);
            Austausch.Schreiben(pfad, u.Json());
            Assert.Equal(u, Uebergabe.Lesen(Austausch.Lesen(pfad)));
            Assert.False(File.Exists(pfad + ".neu"));
        }
        finally
        {
            Directory.Delete(ordner, true);
        }
    }

    /// <summary>
    /// GP-37 (Nico F4 = a): die Kapsel hat Groesse und Augenhoehe der Spielfigur (Masse aus der Engine), damit die neue Figur
    /// spaeter nur eingesetzt wird. Gegenprobe: der Godot-Teil nimmt die Kapsel-Masse, keine eigenen Zahlen (vorher 0,36/0,06/0,18).
    /// </summary>
    [Fact]
    public void Kapsel_GroesseUndAugenhoeheDerSpielfigur()
    {
        Assert.Equal(1.8f * 0.2f, Kapsel.Hoehe, 5);
        Assert.Equal(Lernplattform.Core.Spiel.Probe.Figur.StadtHoehe, Kapsel.Hoehe);
        Assert.Equal((float)Lernplattform.Core.Spiel.Probe.StadtSzene.FigurRadius, Kapsel.Radius);
        Assert.Equal(Lernplattform.Core.Spiel.IchSicht.AugeAnteil * Kapsel.Hoehe, Kapsel.AugeY);
        Assert.InRange(Kapsel.AugeY, Kapsel.MitteY, Kapsel.Hoehe - Kapsel.Radius);
        var haupt = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Haupt.cs"));
        Assert.Contains("new CapsuleMesh { Radius = Kapsel.Radius, Height = Kapsel.Hoehe }", haupt);
        Assert.Contains("new Vector3(0, Kapsel.MitteY, 0)", haupt);
        Assert.DoesNotContain("Height = 0.36f", haupt);
    }
}
