using System.Security.Cryptography;
using System.Text.Json;
using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.65.0 (Weisung P12-931 Bausteine 4, 5, 6; P12-932). Abnahmesaetze:
/// <list type="bullet">
/// <item>(5) Die Pruefszene laeuft im echten Godot-Spiel (Renderer "mobile" wie auf Geraeten, Tag, Figurlicht) und deckt ab: Hautton
/// je Hautstufe (Gesicht, Hals, Hand), gewaehlte = gezeigte Farbe je Outfit und Haarfarbe, Loecher und Durchstiche je Koerper, Outfit,
/// mehreren Bewegungen und rundum (Plan <see cref="FigurprobePlan.Voll"/>).</item>
/// <item>(5) Der Bericht <c>figuren/figurprobe.json</c> gehoert zu genau diesen Figurteilen (Pruefsummen), ist aus dem Renderer
/// "mobile", vollstaendig, und jede Gegenprobe (alter falscher Stand) ist rot wie erwartet (sonst ist die Probe blind).</item>
/// <item>(4) Jedes Rot hat ein Pruefbild (Foto im Spiel und Messung nebeneinander).</item>
/// <item>(6) Jede Referenz eines abgenommenen Stands nennt Stand und Abnahme-Nachweis, ihre Bilder liegen bei.</item>
/// </list>
/// Ob der Bericht gruen sein muss (oder rot nur mit Liste), legt der Haupt-Thread fest (Ziel A 1.65.0: alles gruen).
/// </summary>
public class FigurprobeTests
{
    private static string Figuren => Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", FigurTabelle.Ordner);
    private static string Daten => Path.Combine(Pfade.Wurzel, "werkzeuge", "godot", "figurprobe_daten");

    [Fact]
    public void PlanVoll_DecktKoerperOutfitsBewegungenUndHautstufenAb()
    {
        var plan = FigurprobePlan.Voll();
        Assert.Equal(plan.Count, plan.Select(a => a.Name).Distinct().Count());
        foreach (var k in new[] { "mann", "frau" })
        {
            foreach (var h in FigurprobePlan.Hautstufen)
            {
                Assert.Contains(plan, a => a.Name == $"haut_{k}_{h}_kopf" && a.Zweck == "hautbild" && a.Rahmen == "nah:Head");
                Assert.Contains(plan, a => a.Name == $"haut_{k}_{h}_hand" && a.Zweck == "hautbild" && a.Rahmen == "nah:hand_r");
            }
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                // jedes Outfit in jeder Bewegung rundum (vorn, links, hinten, rechts)
                var loch = plan.Where(a => a.Zweck == "loch" && (string?)a.Aussehen["kleidung"] == kl && (string?)a.Aussehen["koerper"] == k).ToList();
                Assert.Equal(FigurprobePlan.LochBewegungen.Length + 2 * FigurprobePlan.Haltungen.Length, loch.Count);
                Assert.All(loch, a => Assert.Equal(a.Name.StartsWith("haltung_", StringComparison.Ordinal) && a.Rahmen != "ganz"
                    ? FigurprobePlan.HaltungRumpfBlicke(kl, a.Tun[5..]) : FigurprobePlan.Rundum, a.Blicke));
                // P12-992: jede Haltung (Sitzen, Hocke, Kriechen) ganz und Rumpf nah
                foreach (var h in FigurprobePlan.Haltungen)
                {
                    Assert.Contains(loch, a => a.Tun == "anim:" + h && a.Rahmen == "ganz");
                    Assert.Contains(loch, a => a.Tun == "anim:" + h && a.Rahmen == "nah:spine_02");
                }
            }
        }
        Assert.Contains(plan, a => a.Zweck == "farbe" && a.Name.StartsWith("haar_", StringComparison.Ordinal));
        Assert.Contains(plan, a => a.Zweck == "farbe" && a.Name.StartsWith("farbe_", StringComparison.Ordinal));
    }

    [Fact]
    public void Referenzen_MitStandNachweisUndBildern()
    {
        var p = Path.Combine(Daten, "referenz", "referenz.json");
        var json = File.ReadAllText(p);
        using var d = JsonDocument.Parse(json);
        var refs = d.RootElement.GetProperty("referenzen").EnumerateArray().ToList();
        Assert.NotEmpty(refs);
        foreach (var r in refs)
        {
            var name = r.GetProperty("name").GetString()!;
            Assert.False(string.IsNullOrWhiteSpace(r.GetProperty("stand").GetString()), name);
            Assert.False(string.IsNullOrWhiteSpace(r.GetProperty("nachweis").GetString()), name);
            var bild = r.GetProperty("bild").GetString()!;
            Assert.True(File.Exists(Path.Combine(Daten, "referenz", bild + ".png")), bild);
            Assert.True(File.Exists(Path.Combine(Daten, "referenz", bild + "_maske.png")), bild);
        }
        // jede Referenz wird im vollen Lauf mit genau ihrem Blick aufgenommen
        var auf = FigurprobePlan.Referenzen(json);
        foreach (var r in refs.Where(r => !r.TryGetProperty("ersetzt_durch", out var e) || e.ValueKind != JsonValueKind.String))
        {
            var bild = r.GetProperty("bild").GetString()!;
            Assert.Contains(auf, a => a.Blicke.Any(b => $"{a.Name}_b{b:000}" == bild));
        }
    }

    [Fact]
    public void Bericht_PasstZuDenFigurteilen_GegenprobenRot_JedesRotMitPruefbild()
    {
        using var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Figuren, "figurprobe.json")));
        var b = d.RootElement;
        Assert.Equal(1, b.GetProperty("format").GetInt32());
        Assert.StartsWith("mobile", b.GetProperty("renderer").GetString(), StringComparison.Ordinal);
        Assert.True(b.GetProperty("fertig").GetBoolean(), "Lauf nicht fertig");
        Assert.True(b.GetProperty("bilder").GetInt32() >= FigurprobePlan.Voll().Sum(a => a.Blicke.Length), "Bilder fehlen");
        // Pruefsummen = heutige Figurteile (jeder neue Figurbau braucht einen neuen Lauf: werkzeuge/godot/figurprobe.sh)
        var summen = b.GetProperty("figuren").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString());
        var dateien = Directory.GetFiles(Figuren, "*.glb").Select(x => Path.GetFileName(x)).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(dateien, summen.Keys.Order(StringComparer.Ordinal).ToList());
        foreach (var f in dateien)
        {
            Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(Figuren, f)))), summen[f]);
        }
        // Gegenproben: jeder Ordner unter figurprobe_daten/gegenproben steht im Bericht und ist rot wie erwartet
        var gp = b.GetProperty("gegenproben").EnumerateArray().ToDictionary(x => x.GetProperty("name").GetString()!, x => x.GetProperty("ergebnis").GetString());
        var ordner = Directory.GetDirectories(Path.Combine(Daten, "gegenproben")).Select(x => Path.GetFileName(x)).ToList();
        Assert.NotEmpty(ordner);
        foreach (var o in ordner)
        {
            Assert.True(gp.TryGetValue(o, out var e), "Gegenprobe fehlt im Bericht: " + o);
            Assert.Equal("rot wie erwartet", e);
        }
        foreach (var r in b.GetProperty("rot").EnumerateArray().Where(r => r.GetProperty("art").GetString() != "Gegenprobe"))
        {
            Assert.True(r.GetProperty("pruefbild").ValueKind == JsonValueKind.String, "ohne Pruefbild: " + r.GetProperty("text").GetString());
        }
    }

    /// <summary>
    /// A 1.65.0 (Weisung P12-951 Punkt 2, Nico 16.12.: das Bein darf nie aus dem Rock "durchglitschen"): die Rock-Probe im Bild deckt
    /// jedes Outfit mit Rock, jede Bewegung des Spiels am Anfang, in der Mitte und am Ende und sechs Blicke 15 Grad von oben ab.
    /// </summary>
    [Fact]
    public void PlanRock_DecktRockOutfitsBewegungenUndBlickeAb()
    {
        var plan = FigurprobePlan.Rock();
        Assert.Equal(plan.Count, plan.Select(a => a.Name).Distinct().Count());
        foreach (var kl in FigurprobePlan.RockKleidungen)
        {
            Assert.Contains(kl, FigurTabelle.KleidungenVon("frau"));
            foreach (var bn in FigurTabelle.Bewegungen)
            {
                foreach (var t in new[] { "0%", "50%", "100%" })
                {
                    var a = Assert.Single(plan, x => (string?)x.Aussehen["kleidung"] == kl && x.Tun == $"anim:{bn}@{t}");
                    Assert.Equal("rock", a.Zweck);
                    Assert.Equal([0, 40, 320, 90, 270, 180], a.Blicke);
                    Assert.Equal(15f, a.Neigung);
                }
            }
        }
    }

    /// <summary>
    /// Bericht der Rock-Probe <c>figuren/figurprobe_rock.json</c>: gehoert zu genau diesen Figurteilen, Renderer "mobile", fertig, alle
    /// Bilder des Plans, die Gegenprobe ohne Rock ist je Outfit rot (sonst blind), jedes Rot hat ein Pruefbild.
    /// </summary>
    [Fact]
    public void BerichtRock_PasstZuDenFigurteilen_GegenprobeRot_JedesRotMitPruefbild()
    {
        using var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Figuren, "figurprobe_rock.json")));
        var b = d.RootElement;
        Assert.Equal(1, b.GetProperty("format").GetInt32());
        Assert.StartsWith("mobile", b.GetProperty("renderer").GetString(), StringComparison.Ordinal);
        Assert.True(b.GetProperty("fertig").GetBoolean(), "Lauf nicht fertig");
        Assert.Equal(FigurprobePlan.Rock().Sum(a => a.Blicke.Length), b.GetProperty("bilder").GetInt32());
        Assert.Equal(2, b.GetProperty("grenze_bildpunkte").GetInt32());
        var summen = b.GetProperty("figuren").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString());
        var dateien = Directory.GetFiles(Figuren, "*.glb").Select(x => Path.GetFileName(x)).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(dateien, summen.Keys.Order(StringComparer.Ordinal).ToList());
        foreach (var f in dateien)
        {
            Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(Figuren, f)))), summen[f]);
        }
        Assert.Empty(b.GetProperty("gegenprobe_blind").EnumerateArray());
        foreach (var kl in FigurprobePlan.RockKleidungen)
        {
            var je = b.GetProperty("outfits").GetProperty(kl).EnumerateObject().ToList();
            Assert.Equal(FigurTabelle.Bewegungen.Length, je.Count);
            Assert.True(je.Sum(x => x.Value.GetProperty("gegenprobe_rot").GetInt32()) > 0, $"{kl}: Gegenprobe ohne Rock nicht rot");
        }
        foreach (var r in b.GetProperty("rot_liste").EnumerateArray())
        {
            Assert.True(r.GetProperty("pruefbild").ValueKind == JsonValueKind.String, "ohne Pruefbild: " + r.GetProperty("text").GetString());
        }
    }

    /// <summary>
    /// A 1.65.0 (Weisung P12-956, Fehlerart Schritt-Lappen/Zacken): der Plan "schritt" deckt jedes Outfit mit Hose (alle ausser Rock
    /// und Kleid) beider Koerper ab, jede Bewegung des Spiels zu vier Zeiten, nah am Becken, von vorn und beiden Seiten.
    /// </summary>
    [Fact]
    public void PlanSchritt_DecktHosenOutfitsBewegungenUndBlickeAb()
    {
        var plan = FigurprobePlan.Schritt();
        Assert.Equal(plan.Count, plan.Select(a => a.Name).Distinct().Count());
        foreach (var k in new[] { "mann", "frau" })
        {
            var hosen = FigurTabelle.KleidungenVon(k).Where(x => !FigurprobePlan.RockKleidungen.Contains(x)).ToList();
            Assert.NotEmpty(hosen);
            foreach (var kl in hosen)
            {
                foreach (var bn in FigurTabelle.Bewegungen)
                {
                    foreach (var t in new[] { "0%", "25%", "50%", "75%" })
                    {
                        var a = Assert.Single(plan, x => (string?)x.Aussehen["koerper"] == k && (string?)x.Aussehen["kleidung"] == kl && x.Tun == $"anim:{bn}@{t}");
                        Assert.Equal("schritt", a.Zweck);
                        Assert.Equal([0, 90, 270], a.Blicke);
                        Assert.Equal("nah:pelvis", a.Rahmen);
                    }
                }
            }
        }
        Assert.DoesNotContain(plan, a => FigurprobePlan.RockKleidungen.Contains((string?)a.Aussehen["kleidung"] ?? ""));
    }

    /// <summary>
    /// Bericht der Schritt-Probe <c>figuren/figurprobe_schritt.json</c>: gehoert zu genau diesen Figurteilen, Renderer "mobile", fertig,
    /// alle Bilder des Plans, feste Grenzen (3,5-fach, 1 000 Bildpunkte am Stueck), jedes Bild der Gegenprobe (Chats Funde T1-T4) rot, jedes Rot mit
    /// Pruefbild.
    /// </summary>
    [Fact]
    public void BerichtSchritt_PasstZuDenFigurteilen_GegenprobeRot_JedesRotMitPruefbild()
    {
        using var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Figuren, "figurprobe_schritt.json")));
        var b = d.RootElement;
        Assert.Equal(1, b.GetProperty("format").GetInt32());
        Assert.StartsWith("mobile", b.GetProperty("renderer").GetString(), StringComparison.Ordinal);
        Assert.True(b.GetProperty("fertig").GetBoolean(), "Lauf nicht fertig");
        Assert.Equal(FigurprobePlan.Schritt().Sum(a => a.Blicke.Length), b.GetProperty("bilder").GetInt32());
        Assert.Equal(3.5, b.GetProperty("grenze_dehnung").GetDouble());
        Assert.Equal(1000, b.GetProperty("grenze_bildpunkte").GetInt32());
        var summen = b.GetProperty("figuren").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString());
        var dateien = Directory.GetFiles(Figuren, "*.glb").Select(x => Path.GetFileName(x)).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(dateien, summen.Keys.Order(StringComparer.Ordinal).ToList());
        foreach (var f in dateien)
        {
            Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(Figuren, f)))), summen[f]);
        }
        Assert.Empty(b.GetProperty("gegenprobe_blind").EnumerateArray());
        Assert.Equal(4, b.GetProperty("gegenprobe").EnumerateObject().Count());
        foreach (var r in b.GetProperty("rot_liste").EnumerateArray())
        {
            Assert.True(r.GetProperty("pruefbild").ValueKind == JsonValueKind.String, "ohne Pruefbild: " + r.GetProperty("text").GetString());
        }
    }
}
