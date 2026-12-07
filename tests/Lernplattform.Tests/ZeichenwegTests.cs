using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Welle Grafik G4b (A 1.52.0, Weisung P12-684, P12-636 2a, P12-637, P12-679): Wahl des Zeichenwegs. Feste Reihenfolge:
/// Notschalter aus, Optionen „OpenGL“, Vulkan-Fehler der Sitzung, Absturz-Merker, Test-Schalter an, Automatik. Jede Wahl von
/// OpenGL nennt ihren Grund (Bericht-Zeile „Zeichenweg: …“). Je Regel eine Gegenprobe (ohne den Ausloeser Vulkan).
/// </summary>
public class ZeichenwegTests
{
    private static readonly GrafikwegWahl AutoVulkan = new(GrafikwegArt.Vulkan, "Vulkan-Probe ja");
    private static readonly GrafikwegWahl AutoOpenGl = new(GrafikwegArt.OpenGl, "Vulkan-Probe: nein (kein Vulkan-Treiber)");

    private static ZeichenwegWahl W(ZeichenwegOption o = ZeichenwegOption.Automatisch, string? schalter = null, string? fehler = null,
        string? merker = null, GrafikwegWahl? auto = null) => Zeichenweg.Waehlen(o, schalter, fehler, merker, auto ?? AutoVulkan);

    [Fact]
    public void Automatik_VulkanBeiProbeJa_SonstOpenGlMitGrund()
    {
        var ja = W();
        Assert.True(ja.Vulkan);
        Assert.Equal(Zeichenweg.ZurzeitVulkan, ja.Zurzeit);
        Assert.False(ja.Prozessor);
        var nein = W(auto: AutoOpenGl);
        Assert.False(nein.Vulkan);
        Assert.Equal("Zeichenweg: OpenGL (Vulkan-Probe: nein (kein Vulkan-Treiber))", Zeichenweg.Zeile(nein.Vulkan, nein.Grund));
        Assert.Equal(Zeichenweg.ZurzeitOpenGlAutomatik, nein.Zurzeit);
    }

    [Fact]
    public void Notschalter_Aus_ErzwingtOpenGl_Gegenprobe()
    {
        var aus = W(schalter: "aus");
        Assert.False(aus.Vulkan);
        Assert.Equal("Notschalter LERNPLATTFORM_VULKAN=aus", aus.Grund);
        Assert.False(W(schalter: "AUS").Vulkan);
        // Gegenprobe: anderer Wert schaltet nicht ab
        Assert.True(W(schalter: "egal").Vulkan);
        Assert.True(W(schalter: "").Vulkan);
    }

    [Fact]
    public void Optionen_OpenGl_VorAllemAusserNotschalter()
    {
        var gl = W(ZeichenwegOption.OpenGl, schalter: "an");
        Assert.False(gl.Vulkan);
        Assert.Equal(Zeichenweg.ZurzeitOpenGlGewaehlt, gl.Zurzeit);
        Assert.Equal("Zeichenweg: OpenGL (in den Optionen gewaehlt)", Zeichenweg.Zeile(false, gl.Grund));
        Assert.True(W(ZeichenwegOption.Automatisch).Vulkan);
    }

    [Fact]
    public void Sitzungsfehler_UndAbsturzMerker_OpenGlMitGrund_Gegenprobe()
    {
        var f = W(fehler: "Geraet verloren");
        Assert.False(f.Vulkan);
        Assert.Equal("Vulkan-Fehler: Geraet verloren", f.Grund);
        Assert.Equal(Zeichenweg.ZurzeitOpenGlFehler, f.Zurzeit);
        var m = W(merker: "Vulkan angelegt 2026-12-06 09:00:00Z\n");
        Assert.False(m.Vulkan);
        Assert.Equal("Absturz beim letzten Start mit Vulkan (Vulkan angelegt 2026-12-06 09:00:00Z)", m.Grund);
        // Fehler und Merker gelten auch gegen den Test-Schalter
        Assert.False(W(schalter: "an", fehler: "x").Vulkan);
        Assert.False(W(schalter: "an", merker: "x").Vulkan);
        // Gegenprobe: ohne Fehler und Merker Vulkan
        Assert.True(W(fehler: null, merker: null).Vulkan);
    }

    [Fact]
    public void TestSchalter_An_VulkanOhneProbe_AuchAufDemProzessor()
    {
        var an = W(schalter: "an", auto: AutoOpenGl);
        Assert.True(an.Vulkan);
        Assert.True(an.Prozessor);
        // Gegenprobe: ohne Schalter entscheidet die Probe, und der Prozessor ist nicht erlaubt
        Assert.False(W(auto: AutoOpenGl).Vulkan);
        Assert.False(W().Prozessor);
    }

    [Fact]
    public void Optionen_Merker_LesenUndSchreiben()
    {
        var werte = new JsonObject();
        Assert.Equal(ZeichenwegOption.Automatisch, Zeichenweg.OptionLesen(werte));
        Zeichenweg.OptionWert(werte, ZeichenwegOption.OpenGl);
        Assert.Equal("{\"zeichenweg\":\"opengl\"}", werte.ToJsonString());
        Assert.Equal(ZeichenwegOption.OpenGl, Zeichenweg.OptionLesen(werte));
        Zeichenweg.OptionWert(werte, ZeichenwegOption.Automatisch);
        Assert.Equal("{}", werte.ToJsonString());
        Assert.Equal(ZeichenwegOption.Automatisch, Zeichenweg.OptionLesen(new JsonObject { ["zeichenweg"] = "unbekannt" }));
    }

    /// <summary>
    /// A 1.53.2 (Weisung P12-704 Punkt 2, Nico 07.12.2026): OpenGL, weil Vulkan gemessen langsamer ist, hat einen eigenen Text;
    /// Probe nein (und jede andere Wahl von OpenGL durch die Automatik) bleibt bei „nicht sicher“ (Gegenprobe).
    /// </summary>
    [Fact]
    public void Automatik_VulkanLangsamer_EigenerText_Gegenprobe()
    {
        Assert.Equal("Zurzeit: OpenGL, weil Vulkan auf diesem Gerät langsamer ist.", Zeichenweg.ZurzeitOpenGlLangsamer);
        Assert.Equal("Zurzeit: OpenGL, weil Vulkan auf diesem Gerät nicht sicher ist. Der Problembericht nennt den Grund.", Zeichenweg.ZurzeitOpenGlAutomatik);
        string[] ja = ["Vulkan-Probe: ja (Dreieck gezeichnet und zurueckgelesen)"];
        var langsam = W(auto: Grafikweg.Waehlen(false, false, true, ja, (16.7, 8.3)));
        Assert.False(langsam.Vulkan);
        Assert.Equal(Zeichenweg.ZurzeitOpenGlLangsamer, langsam.Zurzeit);
        Assert.StartsWith("Vulkan-Probe ja, aber Vulkan langsamer", langsam.Grund, StringComparison.Ordinal);
        // Gegenproben: Probe nein, Probe falsch, noch ohne Ergebnis und Vergleich noch nicht gemessen = „nicht sicher“
        Assert.Equal(Zeichenweg.ZurzeitOpenGlAutomatik, W(auto: Grafikweg.Waehlen(false, false, true, ["Vulkan-Probe: nein (kein Vulkan-Treiber)"], (6.0, 8.3))).Zurzeit);
        Assert.Equal(Zeichenweg.ZurzeitOpenGlAutomatik, W(auto: Grafikweg.Waehlen(false, false, true, ["Vulkan-Probe: nein (Dreieck falsch)"], null)).Zurzeit);
        Assert.Equal(Zeichenweg.ZurzeitOpenGlAutomatik, W(auto: Grafikweg.Waehlen(false, false, true, [], null)).Zurzeit);
        Assert.Equal(Zeichenweg.ZurzeitOpenGlAutomatik, W(auto: Grafikweg.Waehlen(false, false, true, ja, null)).Zurzeit);
        // gleich schnell oder schneller: Vulkan
        Assert.Equal(Zeichenweg.ZurzeitVulkan, W(auto: Grafikweg.Waehlen(false, false, true, ja, (8.3, 8.3))).Zurzeit);
        // Optionen und Fehler gehen vor (auch wenn Vulkan langsamer waere)
        var langsamWahl = Grafikweg.Waehlen(false, false, true, ja, (16.7, 8.3));
        Assert.Equal(Zeichenweg.ZurzeitOpenGlGewaehlt, W(ZeichenwegOption.OpenGl, auto: langsamWahl).Zurzeit);
        Assert.Equal(Zeichenweg.ZurzeitOpenGlFehler, W(fehler: "x", auto: langsamWahl).Zurzeit);
    }

    [Fact]
    public void Texte_WieWeisungP12_637()
    {
        Assert.Equal("Nutzt Vulkan, wenn dein Gerät es sicher beherrscht. Vulkan ist neuer und schont Akku und Wärme, das Bild bleibt gleich. Sonst wird OpenGL genutzt.",
            Zeichenweg.TextAutomatisch);
        Assert.Equal("Läuft auf fast allen Geräten, auch auf älteren und schwächeren. Wähle es, wenn mit „Automatisch“ Fehler im Bild auftreten.",
            Zeichenweg.TextOpenGl);
        Assert.Equal("Zurzeit: OpenGL, weil Vulkan auf diesem Gerät einen Fehler hatte. Der Problembericht nennt den Grund.", Zeichenweg.ZurzeitOpenGlFehler);
    }

    [Fact]
    public void Vergleich_ErstOpenGlDannVulkanMessen_DannEntscheidet()
    {
        Assert.Equal((null, false), Zeichenweg.Vergleich((null, null)));
        Assert.Equal((null, true), Zeichenweg.Vergleich((null, 8.0)));
        var (v, messen) = Zeichenweg.Vergleich((6.0, 8.0));
        Assert.Equal((6.0, 8.0), v);
        Assert.False(messen);
        var zeilen = Zeichenweg.VergleichSchreiben("A 1.52.0", 6.25, 8.5);
        Assert.Equal(["Version A 1.52.0", "vulkan 6.250", "opengl 8.500"], zeilen);
        Assert.Equal((6.25, 8.5), Zeichenweg.VergleichLesen(zeilen, "A 1.52.0"));
        // Gegenprobe: andere Version zaehlt nicht
        Assert.Equal((null, null), Zeichenweg.VergleichLesen(zeilen, "A 1.52.1"));
        // A 1.53.1 (P12-702 Punkt 3): der Bericht nennt beide Zeiten, soweit gemessen
        Assert.Equal("gemessen: Vulkan noch nicht, OpenGL 8.3 ms", Zeichenweg.VergleichStand((null, 8.33)));
        Assert.Equal("gemessen: Vulkan 16.7 ms, OpenGL 8.3 ms", Zeichenweg.VergleichStand((16.7, 8.33)));
    }

    [Fact]
    public void Messwert_AlleBilderOhneAusreisser_ErstAbGenugBildern()
    {
        var wenig = Enumerable.Repeat(5.0, Zeichenweg.VergleichBilder - 1).ToList();
        Assert.Null(Zeichenweg.Messwert(wenig));
        var genug = Enumerable.Repeat(5.0, Zeichenweg.VergleichBilder).ToList();
        // ein einzelner Ausreisser (Nachladen) zaehlt nicht
        genug[0] = 1000;
        Assert.Equal(5.0, Zeichenweg.Messwert(genug));
        Assert.Equal("120 Bilder/s", Zeichenweg.BilderJeSekunde(8.33));
    }

    /// <summary>
    /// A 1.53.2 (Weisung P12-710 Punkt 3): Nicos Weg mit dem S24. Frische Installation bzw. Update, keine Handwahl (Automatisch),
    /// Stadt betreten. Beim ersten Betreten zeichnet OpenGL und wird gemessen (8,3 ms = 120 Bilder/s); beim naechsten Betreten
    /// zeichnet Vulkan zum Messen. Der Vulkan-Zeichenweg kommt wie in Nicos Bericht (A 1.53.1: 57-70 Bilder/s, gemessen 9,8 ms) mit
    /// vielen langen Bildern: drei Viertel 7 ms, ein Viertel 40 ms. Am Ende steht Zeichenweg OpenGL mit dem Text "langsamer", und
    /// zwar sofort in derselben Sitzung. Gegenproben: das Mass bis A 1.53.1 (mittlere Haelfte) haette Vulkan gewaehlt; ein schneller
    /// Vulkan-Zeichenweg bleibt Vulkan.
    /// </summary>
    [Fact]
    public void NicosWeg_S24_LangsamerVulkanZeichenweg_EndetBeiOpenGl()
    {
        static ZeichenwegWahl Betreten((double? V, double? O) gelesen)
        {
            var (vergleich, vulkanMessen) = Zeichenweg.Vergleich(gelesen);
            var automatik = Grafikweg.Waehlen(false, false, true, ["Vulkan-Probe: ja (Adreno 750)"], vergleich);
            if (vulkanMessen)
            {
                // wie ZeichenwegJetzt.Automatik: OpenGL gemessen, Vulkan noch nicht -> dieses Betreten zeichnet Vulkan zum Messen
                automatik = new(GrafikwegArt.Vulkan, "Vergleich: Vulkan wird jetzt gemessen");
            }
            return Zeichenweg.Waehlen(ZeichenwegOption.Automatisch, null, null, null, automatik);
        }
        var openGl = Enumerable.Repeat(8.33, Zeichenweg.VergleichBilder).ToList();
        var nico = Enumerable.Range(0, Zeichenweg.VergleichBilder).Select(i => i % 4 == 3 ? 40.0 : 7.0).ToList();

        // 1. Betreten: noch nichts gemessen -> OpenGL, OpenGL wird gemessen
        Assert.False(Betreten((null, null)).Vulkan);
        var o = Zeichenweg.Messwert(openGl);
        Assert.Equal(8.33, o!.Value, 2);
        // 2. Betreten: OpenGL gemessen -> Vulkan zum Messen
        Assert.True(Betreten((null, o)).Vulkan);
        var v = Zeichenweg.Messwert(nico);
        Assert.True(v > 14 && v < 16, "Vulkan " + v);
        // sofort in derselben Sitzung auf OpenGL (nicht erst beim naechsten Betreten)
        Assert.True(Zeichenweg.SofortAufOpenGl(true, v, o));
        var ende = Betreten((v, o));
        Assert.False(ende.Vulkan);
        Assert.Equal(Zeichenweg.ZurzeitOpenGlLangsamer, ende.Zurzeit);
        Assert.Contains("Vulkan langsamer", ende.Grund, StringComparison.Ordinal);

        // Gegenprobe 1: Mass bis A 1.53.1 (Mittel der mittleren Haelfte) -> 7,0 ms, Vulkan "nicht langsamer" (Nicos 58 Bilder/s)
        var s = nico.Order().ToArray();
        var alt = s[(s.Length / 4)..(s.Length - s.Length / 4)].Average();
        Assert.Equal(7.0, alt, 3);
        Assert.True(Betreten((alt, o)).Vulkan);
        Assert.False(Zeichenweg.SofortAufOpenGl(true, alt, o));

        // Gegenprobe 2: schneller Vulkan-Zeichenweg (6 ms) bleibt Vulkan
        var schnell = Zeichenweg.Messwert(Enumerable.Repeat(6.0, Zeichenweg.VergleichBilder).ToList());
        Assert.False(Zeichenweg.SofortAufOpenGl(true, schnell, o));
        var bleibt = Betreten((schnell, o));
        Assert.True(bleibt.Vulkan);
        Assert.Equal(Zeichenweg.ZurzeitVulkan, bleibt.Zurzeit);
        // Gegenprobe 3: OpenGL-Messung schaltet nie um
        Assert.False(Zeichenweg.SofortAufOpenGl(false, v, o));
    }
}
