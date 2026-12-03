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
        ];
        Assert.Equal(soll, Texturen.Alle.Select(t => t.Kennung));
        Assert.True(Texturen.Alle.Count < Texturen.Grenze, "Schichten reichen bis an die Sondermarken (Glas)");
        Assert.All(Texturen.Alle, t => Assert.True(t.KachelMeter > 0 && t.Quelle is "Poly Haven" or "ambientCG", t.Kennung));
        Assert.All(Texturen.Alle, t => Assert.Equal(t.Quelle == "Poly Haven", t.Kennung.StartsWith("ph_", StringComparison.Ordinal)));
    }

    /// <summary>Jede Textur hat Farbbild und Normal-Map als Quelle im Repo (der Bau packt daraus), keine Datei ohne Eintrag.</summary>
    [Fact]
    public void Quellen_JeTexturFarbeUndNormal_KeineUebrig()
    {
        var soll = Texturen.Alle.SelectMany(t => new[] { t.Kennung + "_farbe.jpg", t.Kennung + "_normal.jpg" }).Order(StringComparer.Ordinal);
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
        foreach (var s in Enumerable.Range(0, Texturen.Alle.Count).Append(Texturen.Glas))
        {
            var (schicht, ohne) = Texturen.Lesen(farbe with { Y = farbe.Y + Texturen.Marke(s) });
            Assert.Equal(s, schicht);
            Assert.Equal(0.6f, ohne.Y, 3);
        }
        Assert.Equal((-1, farbe), Texturen.Lesen(farbe));
    }
}
