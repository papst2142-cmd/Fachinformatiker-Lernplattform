using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Lernplattform.Spiel.Godot;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.0 (Weisung GU-45b Punkt 3 = a, Nico: „die Wahl wirkt“): die Einzelwerte der Grafik (Stufe „Eigene“: Einfache Formen ab
/// Entfernung, Kleingrün, Autos, Auflösung, Bilder je Sekunde höchstens) gehen mit der Uebergabe ins Godot-Spiel und bestimmen dort
/// die Werte. Je Wert ein Nachweis, dass er im Godot-Spiel ankommt und die Rechnung des Spiels aendert.
/// </summary>
public sealed class GodotGrafikwerteTests
{
    private static readonly Grafikwerte Eigen = new(Grafikstufen.FernAbNiedrig, Grafikstufen.GruenBisHoch, true, Grafikstufen.AufloesungNiedrig, 60);

    private static JsonObject Einstellungen(Grafikstufe stufe, Grafikwerte? eigene = null)
    {
        var o = new JsonObject();
        Grafikstufen.Wert(o, stufe);
        if (eigene is not null)
        {
            Grafikstufen.EigeneWert(o, eigene);
        }
        return o;
    }

    [Fact]
    public void Eigene_GehtMitDerUebergabe_HinUndZurueck()
    {
        var u = GodotStart.UebergabeFuer(Einstellungen(Grafikstufe.Eigene, Eigen), handy: true, "1.67.0");
        Assert.Equal("mittel", u.Stufe);
        Assert.Equal(Eigen, u.Werte);
        Assert.Contains("\"grafik_werte\"", u.Json(), StringComparison.Ordinal);
        var zurueck = Uebergabe.Lesen(u.Json())!;
        Assert.Equal(u, zurueck);
        Assert.Equal(Eigen, zurueck.Werte);
    }

    [Theory]
    [InlineData(Grafikstufe.Niedrig)]
    [InlineData(Grafikstufe.Mittel)]
    [InlineData(Grafikstufe.Hoch)]
    public void FesteStufe_OhneEinzelwerte_SpielBleibtWieBisher(Grafikstufe stufe)
    {
        var u = GodotStart.UebergabeFuer(Einstellungen(stufe, Eigen), handy: false, "1.67.0");
        Assert.Null(u.Werte);
        Assert.DoesNotContain("grafik_werte", u.Json(), StringComparison.Ordinal);
        Assert.Equal(BewegtTakt.StufeWerte(u.Stufe, 1), BewegtTakt.Werte(u, 1));
    }

    [Fact]
    public void UnbekannterWert_GiltWieMittel_NieStillFalsch()
    {
        var u = Uebergabe.Lesen("{\"format\":1,\"stufe\":\"mittel\",\"datum\":\"2026-12-21\",\"geraet\":\"PC\",\"app_version\":\"1.67.0\","
            + "\"grafik_werte\":{\"fern_ab\":7,\"gruen_bis\":30,\"autos_halb\":true,\"aufloesung\":33,\"bilder\":30}}")!;
        Assert.Equal(new Grafikwerte(Grafikstufen.Mittel.FernAb, 30f, true, 100, 30), u.Werte);
    }

    [Fact]
    public void Autos_HalbSoViele_WirktImSpiel()
    {
        var alle = Mit(Grafikstufen.Mittel with { AutosHalb = false });
        var halb = Mit(Grafikstufen.Mittel with { AutosHalb = true });
        Assert.False(BewegtTakt.Werte(alle, 1).AutosHalb);
        Assert.True(BewegtTakt.Werte(halb, 1).AutosHalb);
    }

    [Fact]
    public void EinfacheFormen_AbEntfernung_WirktImSpiel()
    {
        // Autos und Bus zeichnen ab dem Abstand der Spielkamera die Fernform (Haupt.Verkehr/Haupt.Bus: Werte.Fern(abstand))
        var nah = BewegtTakt.Werte(Mit(Grafikstufen.Mittel with { FernAb = Grafikstufen.FernAbNiedrig }), 1);
        var nie = BewegtTakt.Werte(Mit(Grafikstufen.Mittel with { FernAb = Kamera.AbstandMax }), 1);
        Assert.True(nah.Fern(20f));
        Assert.False(nie.Fern(20f));
        Assert.False(nie.Fern(Kamera.AbstandMax));
    }

    [Fact]
    public void Kleingruen_NachAbstand_WirktImSpiel()
    {
        var aus = Mit(Grafikstufen.Mittel with { GruenBis = 0f });
        var mittel = Mit(Grafikstufen.Mittel with { GruenBis = Grafikstufen.Mittel.GruenBis });
        var weit = Mit(Grafikstufen.Mittel with { GruenBis = Grafikstufen.GruenBisHoch });
        Assert.False(BewegtTakt.Gruen(aus, 5f, vorgabe: true));
        Assert.True(BewegtTakt.Gruen(mittel, 10f, vorgabe: false));
        Assert.False(BewegtTakt.Gruen(mittel, 25f, vorgabe: true));
        Assert.True(BewegtTakt.Gruen(weit, 25f, vorgabe: false));
        // ohne Einzelwerte bleibt die Voreinstellung des Godot-Spiels
        Assert.True(BewegtTakt.Gruen(null, 25f, vorgabe: true));
    }

    [Fact]
    public void Aufloesung_UndBilderHoechstens_SindDieGrundwerteDerAnpassung()
    {
        // Haupt.Anpassung: mit Einzelwerten sind sie die Grundwerte (auch ohne Anpassung gesetzt); die Anpassung senkt nur von dort
        var w = BewegtTakt.Werte(Mit(Eigen), 1);
        Assert.Equal(Grafikstufen.AufloesungNiedrig, w.Aufloesung);
        Assert.Equal(60, w.BilderHoechstens);
        var a = new Lastanpassung { An = false };
        Assert.Equal(w, a.Anwenden(w));
    }

    private static Uebergabe Mit(Grafikwerte w) => new("mittel", "2026-12-21", "PC", "1.67.0") { Werte = w };
}
