using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Welle G5a (A 1.50.0, Weisungen P12-591 und P12-594): Liste der Texturen, Quellen im Repo, Zuordnung der Boeden innen
/// (Teppich je Gebaeude, Beton Muster 1) und der Waende von Stadt 1.
/// </summary>
public class TexturenTests
{
    private static readonly string Quelle = Path.Combine(Pfade.Wurzel, "inhalte_csharp", "texturen", "quelle");

    /// <summary>Feste Reihenfolge (Schicht = Platz, Marken in Daten zeigen darauf): nur anhaengen, nie umsortieren.</summary>
    [Fact]
    public void Liste_FesteReihenfolge_NurAnhaengen()
    {
        string[] soll =
        [
            "ph_beige_wall_001", "ph_plastered_wall", "acg_Plaster001", "ph_red_brick", "ph_red_brick_03", "acg_Bricks060",
            "ph_concrete_wall_008", "acg_Concrete034", "acg_Concrete031", "ph_bitumen", "acg_PavingStones081", "ph_clean_asphalt",
            "acg_Grass004", "ph_laminate_floor_02", "acg_WoodFloor051", "ph_floor_tiles_04", "ph_tiled_floor_001", "acg_Tiles107",
            "acg_RoofingTiles006", "acg_RoofingTiles008", "ph_clay_roof_tiles_02", "ph_clay_roof_tiles_03", "ph_grey_roof_tiles_02",
            "ph_roof_09", "acg_Carpet012", "acg_Carpet006", "acg_Carpet014", "ph_concrete_floor_worn_001",
            "acg_Gravel022",
            // A 1.51.0 Jahreszeiten und Wasser
            "acg_Grass008", "eigen_Blumen", "eigen_Blumenm", "eigen_LaubBunt", "eigen_LaubBuntm", "acg_Snow001", "acg_Snow002",
            "acg_Ice002", "eigen_Wellen", "eigen_Nadeln",
        ];
        Assert.Equal(soll, Texturen.Alle.Select(t => t.Kennung));
        Assert.True(Texturen.Alle.Count < Texturen.Grenze, "Schichten reichen bis an die Sondermarken (Glas)");
        Assert.All(Texturen.Alle, t => Assert.True(t.KachelMeter > 0 && t.Quelle is "Poly Haven" or "ambientCG" or "eigenes Werk" or "eigenes Werk aus ambientCG", t.Kennung));
        Assert.All(Texturen.Alle, t => Assert.Equal(t.Quelle == "Poly Haven", t.Kennung.StartsWith("ph_", StringComparison.Ordinal)));
        Assert.All(Texturen.Alle, t => Assert.Equal(t.Quelle == "ambientCG", t.Kennung.StartsWith("acg_", StringComparison.Ordinal)));
        Assert.All(Texturen.Alle, t => Assert.Equal(t.Quelle.StartsWith("eigenes Werk", StringComparison.Ordinal), t.Kennung.StartsWith("eigen_", StringComparison.Ordinal)));
        // A 1.51.0 (Laubbaeume P12-646): Zusatz-Schichten nur ueber den Namen, in der Datei nach Alle; eigene Werke
        Assert.Equal(["eigen_Blattwerk", "eigen_Blattwerkm"], Texturen.Zusatz.Select(t => t.Kennung));
        Assert.Equal(Texturen.Alle.Count, Texturen.ZusatzSchicht("eigen_Blattwerk"));
        Assert.Equal(Texturen.Alle.Count + 1, Texturen.ZusatzSchicht("eigen_Blattwerkm"));
        Assert.All(Texturen.Zusatz, t => Assert.True(t.KachelMeter > 0 && t.Quelle == "eigenes Werk" && t.Kennung.StartsWith("eigen_", StringComparison.Ordinal), t.Kennung));
        Assert.All(Texturen.Zusatz, t => Assert.Equal(-1, Texturen.Schicht(t.Kennung)));
        // Sondermarken liegen ueber allen Schichten
        Assert.True(Texturen.Alle.Count <= Texturen.Glas && Texturen.Glas < Texturen.Fenster && Texturen.Fenster < Texturen.Dach && Texturen.Dach < Texturen.Wasser);
    }

    /// <summary>Jede Textur hat Farbbild und Normal-Map als Quelle im Repo (der Bau packt daraus), keine Datei ohne Eintrag.</summary>
    [Fact]
    public void Quellen_JeTexturFarbeUndNormal_KeineUebrig()
    {
        var soll = Texturen.Gepackt.SelectMany(t => new[] { t.Kennung + "_farbe.jpg", t.Kennung + "_normal.jpg" }).Order(StringComparer.Ordinal);
        var ist = Directory.GetFiles(Quelle).Select(Path.GetFileName).Order(StringComparer.Ordinal);
        Assert.Equal(soll, ist);
    }

    /// <summary>Weisung P12-594: Teppich Amt Carpet012, Bitweiche Carpet006, Zuhause Carpet014, sonst Carpet012; Beton Muster 1.</summary>
    [Theory]
    [InlineData("amt", "teppichboden", "acg_Carpet012")]
    [InlineData("bitweiche", "teppichboden", "acg_Carpet006")]
    [InlineData("zuhause", "teppichboden", "acg_Carpet014")]
    [InlineData("serverfarm", "teppichboden", "acg_Carpet012")]
    [InlineData("serverfarm", "beton", "ph_concrete_floor_worn_001")]
    [InlineData("bitweiche", "beton", "ph_concrete_floor_worn_001")]
    [InlineData("bank", "fliesen", "ph_floor_tiles_04")]
    [InlineData("kaufhaus", "parkett", "ph_laminate_floor_02")]
    public void InnenSchicht_NachNicosWahl(string ort, string boden, string kennung) =>
        Assert.Equal(Texturen.Schicht(kennung), Texturen.InnenSchicht(ort, boden));

    /// <summary>Wahl aus dem Werkzeug (bodentextur) gilt nur fuer dieselbe Bodenart; unbekannte Kennung = Vorgabe.</summary>
    [Fact]
    public void InnenSchicht_WahlNurGleicheArt()
    {
        Assert.Equal(Texturen.Schicht("acg_Carpet014"), Texturen.InnenSchicht("amt", "teppichboden", "acg_Carpet014"));
        Assert.Equal(Texturen.Schicht("acg_Carpet012"), Texturen.InnenSchicht("amt", "teppichboden", "ph_floor_tiles_04"));
        Assert.Equal(Texturen.Schicht("acg_Carpet012"), Texturen.InnenSchicht("amt", "teppichboden", "gibt_es_nicht"));
        Assert.Equal(-1, Texturen.InnenSchicht("amt", null, "acg_Carpet014"));
    }

    /// <summary>Stadt 1: jede der 9 Wandtexturen genau einmal in der Vorgabe (Kurzplan P12-363).</summary>
    [Fact]
    public void WandVorgabe_JedeWandtexturGenauEinmal()
    {
        var wand = Texturen.Alle.Where(t => t.Art == "wand").Select(t => t.Kennung).Order(StringComparer.Ordinal);
        Assert.Equal(wand, Texturen.WandVorgabe.Values.Order(StringComparer.Ordinal));
    }

    /// <summary>Marke und Lesen sind umkehrbar fuer jede Schicht und Glas; Farben ohne Marke bleiben unberuehrt.</summary>
    [Fact]
    public void Marke_Lesen_Umkehrbar()
    {
        var farbe = new System.Numerics.Vector3(0.3f, 0.6f, 0.9f);
        foreach (var s in Enumerable.Range(0, Texturen.Alle.Count).Append(Texturen.Glas).Append(Texturen.Fenster).Append(Texturen.Dach).Append(Texturen.Wasser))
        {
            var (schicht, ohne) = Texturen.Lesen(farbe with { Y = farbe.Y + Texturen.Marke(s) });
            Assert.Equal(s, schicht);
            Assert.Equal(0.6f, ohne.Y, 3);
        }
        Assert.Equal((-1, farbe), Texturen.Lesen(farbe));
    }

    /// <summary>
    /// Welle G5a (Weisung P12-575: Dachziegel fuer schraege Daecher): ein Haus aus Wand und schraeger Dachflaeche. Mit Ziegelwahl
    /// tragen genau die schraegen Dreiecke den Ziegel, die Wand ihre Wandtextur; ohne Wahl (Gegenprobe) bleibt das schraege Dach
    /// ohne Marke wie bisher. Wand -1 (Wahl „Farbe“): die Wand ohne Marke.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HausMarkieren_SchraegesDach_NurMitZiegelwahl(bool mitWand)
    {
        var ziegel = Texturen.Schicht("ph_roof_09");
        var wandSchicht = mitWand ? Texturen.Schicht("ph_red_brick") : -1;
        Dictionary<int, int> Zaehlen(int z)
        {
            var netz = new Netz();
            var w = new System.Numerics.Vector3(0.75f, 0.63f, 0.5f);
            var d = new System.Numerics.Vector3(0.63f, 0.25f, 0.19f);
            var n = System.Numerics.Vector3.Normalize(new(0, 1, 1));
            netz.HinzuGitter([new(0, 0, 0), new(2, 0, 0), new(2, 3, 0), new(0, 3, 0)], [.. Enumerable.Repeat(new System.Numerics.Vector3(0, 0, 1), 4)], w, [0, 1, 2, 0, 2, 3]);
            netz.HinzuGitter([new(0, 3, 0), new(2, 3, 0), new(2, 4, -1), new(0, 4, -1)], [.. Enumerable.Repeat(n, 4)], d, [0, 1, 2, 0, 2, 3]);
            netz.HausMarkieren(wandSchicht, Texturen.Bitumen, z);
            var zahl = new Dictionary<int, int>();
            for (var e = 0; e < netz.AnzahlEcken; e++)
            {
                var s = Texturen.Lesen(netz.FarbeAn(e)).Schicht;
                zahl[s] = zahl.GetValueOrDefault(s) + 1;
            }
            return zahl;
        }
        var mit = Zaehlen(ziegel);
        Assert.Equal(4, mit[ziegel]);
        // Wand: mit Wahl 4 Ecken mit der Wandtextur, ohne (Wahl „Farbe“) 4 Ecken ohne Marke
        Assert.Equal(4, mit[wandSchicht]);
        Assert.DoesNotContain(mit.Keys, k => k >= 0 && Texturen.Alle[k].Art == "wand" && k != wandSchicht);
        var ohne = Zaehlen(-1);
        Assert.False(ohne.ContainsKey(ziegel));
        Assert.Equal(mitWand ? 4 : 8, ohne[-1]);
    }

    /// <summary>Wahl aus <c>stadtdaten.texturen</c>: gueltige Werte zaehlen, ungueltige nicht, ohne Eintrag die Vorgabe.</summary>
    [Fact]
    public void HausWahl_Lesen_VorgabeUndUngueltig()
    {
        var sd = new Lernplattform.Core.Daten.PyObjekt
        {
            {
                Texturen.Schluessel, new Lernplattform.Core.Daten.PyObjekt
                {
                    { "bank", new Lernplattform.Core.Daten.PyObjekt { { "wand", "farbe" }, { "dach", "acg_RoofingTiles006" } } },
                    { "kaufhaus", new Lernplattform.Core.Daten.PyObjekt { { "wand", "acg_RoofingTiles006" } } },
                    { "eigen", new Lernplattform.Core.Daten.PyObjekt { { "wand", "ph_red_brick" } } },
                }
            },
        };
        var wahl = Texturen.HausWahl(sd);
        Assert.Equal((-1, Texturen.Schicht("acg_RoofingTiles006")), Texturen.FuerHaus(wahl, "bank"));
        Assert.Equal((Texturen.WandSchicht("kaufhaus"), -1), Texturen.FuerHaus(wahl, "kaufhaus"));
        Assert.Equal((Texturen.Schicht("ph_red_brick"), -1), Texturen.FuerHaus(wahl, "eigen#3"));
        Assert.Equal((Texturen.WandSchicht("amt"), -1), Texturen.FuerHaus(wahl, "amt"));
        Assert.True(Texturen.HatWahl(sd, null));
        Assert.False(Texturen.HatWahl(new Lernplattform.Core.Daten.PyObjekt(), new Lernplattform.Core.Daten.PyObjekt { { "x", new List<object?> { new Lernplattform.Core.Daten.PyObjekt { { "boden", "fliesen" } } } } }));
        Assert.True(Texturen.HatWahl(null, new Lernplattform.Core.Daten.PyObjekt { { "x", new List<object?> { new Lernplattform.Core.Daten.PyObjekt { { Texturen.BodenFeld, "acg_Tiles107" } } } } }));
    }

    /// <summary>
    /// A 1.50.0 (Nico, Option 0 zum langsamen Ubuntu-Bild): ohne Grafikkarte keine Texturen, Farben wie bis A 1.49.0. Gegenprobe:
    /// echte Grafikkarten an PC, Mac und Handy behalten die Texturen.
    /// </summary>
    [Theory]
    [InlineData("llvmpipe (LLVM 15.0.7, 256 bits)", false)]
    [InlineData("softpipe", false)]
    [InlineData("ANGLE (Google, Vulkan 1.3.0 (SwiftShader Device (Subzero) (0x0000C0DE)), SwiftShader driver)", false)]
    [InlineData("ANGLE (Microsoft, Microsoft Basic Render Driver Direct3D11 vs_5_0 ps_5_0, D3D11)", false)]
    [InlineData("GDI Generic Software", false)]
    [InlineData("ANGLE (NVIDIA, NVIDIA GeForce RTX 3060 Direct3D11 vs_5_0 ps_5_0, D3D11)", true)]
    [InlineData("AMD Radeon RX 6600 (radeonsi, navi23, LLVM 15.0.7, DRM 3.49)", true)]
    [InlineData("Mesa Intel(R) UHD Graphics 620 (KBL GT2)", true)]
    [InlineData("Apple M1", true)]
    [InlineData("Apple Paravirtual device", true)]
    [InlineData("Adreno (TM) 740", true)]
    [InlineData("Mali-G715-Immortalis MC11", true)]
    public void Texturen_NurMitGrafikkarte(string renderer, bool erlaubt)
    {
        Assert.Equal(erlaubt, Grafikstufen.TexturenErlaubt(renderer, out var grund));
        Assert.Equal(erlaubt, grund.Length == 0);
        Assert.Equal(!erlaubt, Grafikstufen.OhneGrafikkarte(renderer));
        if (!erlaubt)
        {
            Assert.StartsWith("Texturen: aus: kein Grafikchip (", grund, StringComparison.Ordinal);
            Assert.Contains(renderer, grund, StringComparison.Ordinal);
            // gleiche Regel wie Zeile 1 der automatischen Grafikwahl
            Assert.Equal(Grafikstufe.Niedrig, Grafikstufen.Automatisch(new Grafikstufen.Geraet(true, 32L << 30, 16, renderer)).Stufe);
        }
    }
}
