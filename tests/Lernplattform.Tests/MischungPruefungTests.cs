using System.Security.Cryptography;
using System.Text.Json;
using Lernplattform.Core.Spiel;
using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.65.0 (Weisung P12-958 Pflicht, P12-961 Frage 3 = a). Abnahmesaetze:
/// <list type="bullet">
/// <item>Jede gemischte Kombination (beide Koerper) ist durch die Mischungs-Pruefung gelaufen; der eingecheckte Bericht
/// <c>figuren/mischung_pruefung.json</c> passt zu genau diesen Figurdateien.</item>
/// <item>Die Sperrliste im Spiel (<see cref="Kleidungsteile.Sperrliste"/>) ist genau die Liste der Kombinationen mit einer roten Zeile, die
/// die befristete Liste bekannt_rot.json nicht deckt (<see cref="MischungSperre"/>), mit demselben Grund; die Liste bekannt_rot waechst nicht.</item>
/// <item>Die feste Stichprobe der Godot-Probe hat je Koerper mindestens zwei gesperrte und zwei erlaubte Kombinationen.</item>
/// </list>
/// </summary>
public class MischungPruefungTests
{
    private static string Ordner => Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", FigurTabelle.Ordner);

    private static JsonElement Bericht() => JsonDocument.Parse(File.ReadAllText(Path.Combine(Ordner, MischungSperre.Datei))).RootElement.Clone();

    [Fact]
    public void Bericht_AlleKombinationen_PasstZuDenDateien()
    {
        var r = Bericht();
        var soll = new[] { "mann", "frau" }.SelectMany(k => FigurMischung.Alle(k).Select(kl => k + " " + kl)).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(soll, r.GetProperty("kombinationen").EnumerateArray().Select(x => x.GetString()!).Order(StringComparer.Ordinal).ToList());
        Assert.Equal(140, soll.Count);
        var summen = r.GetProperty("dateien");
        foreach (var d in FigurTabelle.Dateien())
        {
            var ist = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(Ordner, d))));
            Assert.True(ist == summen.GetProperty(d).GetString(), $"{d}: Bericht passt nicht zur Datei (Mischungs-Pruefung neu laufen lassen)");
        }
        // jede Kombination in jedem Abschnitt, der fuer sie gilt
        var figuren = r.GetProperty("figuren").EnumerateArray().Select(x => x.GetProperty("koerper").GetString() + " " + x.GetProperty("kleidung").GetString()).ToHashSet();
        Assert.True(soll.All(figuren.Contains));
        var bund = r.GetProperty("bund").EnumerateArray().Select(x => x.GetProperty("koerper").GetString() + " " + x.GetProperty("kleidung").GetString()).ToHashSet();
        Assert.True(soll.All(bund.Contains));
        Assert.All(r.GetProperty("bund").EnumerateArray(), x => Assert.True(x.GetProperty("fremd_gegenprobe").GetInt32() > 0, x.ToString()));
    }

    [Fact]
    public void Sperrliste_GleichDenUngedecktenRotenZeilen()
    {
        var rot = Bericht().GetProperty("rot").EnumerateArray().Select(x => x.GetString()!).ToList();
        var bekannt = BekanntRot.Laden(Path.Combine(Ordner, BekanntRot.Datei));
        var soll = MischungSperre.Berechnen(rot, bekannt);
        Assert.Equal(soll.Keys, Kleidungsteile.Sperrliste.Keys.Order(StringComparer.Ordinal));
        foreach (var (k, g) in soll) { Assert.Equal(g, Kleidungsteile.Sperrliste[k]); }
        // Gegenprobe: eine neue rote Zeile einer erlaubten Kombination sperrt sie
        var erlaubt = new[] { "mann", "frau" }.SelectMany(k => FigurMischung.Alle(k).Select(kl => k + " " + kl)).First(x => !soll.ContainsKey(x));
        var mehr = MischungSperre.Berechnen([.. rot, $"Saum gezackt {erlaubt}: 44 von 44 Bildern, groesste Zacke 99.9 mm (X Walk_Loop 0.00 s), Grenze 2.0 mm"], bekannt);
        Assert.Equal("ein Saum ist gezackt", mehr[erlaubt]);
        // Kennung im Kern = Kennung im Godot-Teil
        Assert.Equal(FigurMischung.Kennung("alltag", "anzug", "alltag"), Kleidungsteile.Kennung("alltag", "anzug", "alltag"));
    }

    /// <summary>
    /// A 1.65.0 (Weisung P12-965 M3, Gegenprobe): Frau Bluse + Anzughose + Turnschuhe, im Spiel stehend von hinten (Bild
    /// 5_Chat_Funde_P12-965/M3_Frau_Bluse_Anzughose_Bund.png): der Bund sticht durch die Bluse. Die Pruefung muss genau dieses Bild rot
    /// finden (Haltung wie im Spiel, Blick 180 Grad = von hinten), und die Mischung ist gesperrt, mit dem echten Stueck im Grund.
    /// </summary>
    [Fact]
    public void Gegenprobe_M3_BundImSpielStehendHintenRot_Gesperrt()
    {
        var zeile = Bericht().GetProperty("rot").EnumerateArray().Select(x => x.GetString()!)
            .Single(x => x.StartsWith("Fremder Stoff am Bund frau bluse_rock+hosenanzug+alltag:", StringComparison.Ordinal));
        Assert.Contains("(zuerst spiel stehen ", zeile, StringComparison.Ordinal);
        Assert.Contains(" blick 180)", zeile, StringComparison.Ordinal);
        Assert.Contains("die Anzughose sticht am Bund durch", Kleidungsteile.Gesperrt("frau", "bluse_rock+hosenanzug+alltag"), StringComparison.Ordinal);
    }

    /// <summary>A 1.65.0 (Weisung P12-965 S7): der Grund nennt das echte Unterteil (Rock, Jeans, Anzughose, Hose), nie pauschal "die Hose".</summary>
    [Fact]
    public void Grund_NenntDasEchteUnterteil()
    {
        Assert.Equal("der Rock", MischungSperre.Unterteil("frau", "alltag+bluse_rock+alltag"));
        Assert.Equal("die Jeans", MischungSperre.Unterteil("frau", "jacke+alltag+jacke"));
        Assert.Equal("die Anzughose", MischungSperre.Unterteil("mann", "hemd+anzug+alltag"));
        Assert.Equal("die Hose", MischungSperre.Unterteil("mann", "alltag+jacke+alltag"));
        Assert.Equal("das Kleid", MischungSperre.Unterteil("frau", "kleid+kleid+alltag"));
        var bekannt = BekanntRot.Laden(Path.Combine(Ordner, BekanntRot.Datei));
        var g = MischungSperre.Berechnen(["Fremder Stoff am Bund frau alltag+bluse_rock+jacke: 9 von 240 Bildern (zuerst Walk_Loop 0.00 s blick 0), groesstes Stueck 99 Strahlen"], bekannt);
        Assert.Equal("der Rock sticht am Bund durch", g["frau alltag+bluse_rock+jacke"]);
        Assert.All(Kleidungsteile.Sperrliste, kv => Assert.DoesNotContain("%u", kv.Value, StringComparison.Ordinal));
        Assert.All(Kleidungsteile.Sperrliste.Where(kv => kv.Key.Contains("+bluse_rock+", StringComparison.Ordinal)),
            kv => Assert.DoesNotContain("die Hose", kv.Value, StringComparison.Ordinal));
    }

    [Fact]
    public void Stichprobe_JeKoerperZweiGesperrteUndZweiErlaubte()
    {
        foreach (var k in new[] { "mann", "frau" })
        {
            var meine = FigurMischung.Stichprobe.Where(x => x.StartsWith(k + " ", StringComparison.Ordinal)).ToList();
            Assert.True(meine.All(x => FigurMischung.Alle(k).Contains(x[(k.Length + 1)..])), string.Join(",", meine));
            Assert.True(meine.Count(Kleidungsteile.Sperrliste.ContainsKey) >= 2, k + ": zu wenig gesperrte");
            Assert.True(meine.Count(x => !Kleidungsteile.Sperrliste.ContainsKey(x)) >= 2, k + ": zu wenig erlaubte");
        }
        Assert.Equal(8, FigurMischung.Stichprobe.Length);
    }
}
