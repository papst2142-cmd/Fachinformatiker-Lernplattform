using System.Numerics;
using Lernplattform.Core;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using E = Lernplattform.GodotTeil.SpielHudEinrichten;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.59.1 (Weisung P12-867, Nico am Lenovo: "Man kann Dinge zwar setzen, aber nicht wieder aufheben"). Abnahmesatz: jedes
/// aufgestellte Stueck laesst sich durch Antippen seiner sichtbaren Flaeche (Finger und Maus enden beide in
/// <see cref="KameraFuehrung.Tippen"/>) waehlen und in den Karton legen, danach wieder aufstellen; nach Neuladen stimmt beides.
/// Bis A 1.58.3 zaehlte nur der Bodenpunkt unter dem Finger: ein Tipp auf die Oberseite traf den Boden dahinter.
/// </summary>
public sealed class GodotWohnungAufhebenTests
{
    private const float B = 1280, H = 800;

    private static void Daheim(SpielAnbindung a, KameraFuehrung f)
    {
        var spiel = a.Spiel!;
        if (!spiel.ImInnenraum)
        {
            if (spiel.Jetzt.Ort != SpielDaten.OrtZuhause)
            {
                Assert.Equal(StadtGrund.Ok, spiel.GeheZu(SpielDaten.OrtZuhause));
                spiel.SofortAnkommen();
            }
            Assert.True(spiel.Betreten() || (spiel.Warten() == StadtGrund.Ok && spiel.Betreten()));
        }
        if (!spiel.Einrichten)
        {
            spiel.EinrichtenUmschalten();
        }
        f.Takt(1 / 30.0);
    }

    /// <summary>
    /// Ein Bildpunkt auf der Oberseite des Stuecks <paramref name="stueck"/>, unter dem der Boden AUSSERHALB seiner Grundflaeche liegt
    /// (dort lag bis A 1.58.3 der Fehler), oder null.
    /// </summary>
    private static (float X, float Y)? OberseiteDanebenBoden(StadtSpiel spiel, KameraFuehrung f, string stueck)
    {
        var u = spiel.Innen!.DekoUmrisse.Single(d => d.Deko["stueck"] as string == stueck);
        var (x1, z1, x2, z2, oben) = u.Flaeche;
        for (var i = 1; i < 20; i++)
        {
            for (var j = 1; j < 20; j++)
            {
                var p = new Vector3(x1 + ((x2 - x1) * i / 20f), oben, z1 + ((z2 - z1) * j / 20f));
                if (f.Aktuell.Bildpunkt(p, B, H) is not { } bp || bp.X < 0 || bp.Y < 0 || bp.X > B || bp.Y > H)
                {
                    continue;
                }
                if (f.Aktuell.Boden(bp.X, bp.Y, B, H) is { } boden && (boden.X < x1 || boden.X > x2 || boden.Y < z1 || boden.Y > z2))
                {
                    return bp;
                }
            }
        }
        return null;
    }

    private static E.Knopf Knopf(StadtSpiel s, string aufgabe, string? wert = null) =>
        E.Tafel(s).SelectMany(t => (t.Reihe ?? []).Concat(t.Rechts is { } r ? [r] : [])).Single(k => k.Aufgabe == aufgabe && (wert is null || k.Wert == wert));

    /// <summary>Waehlt ein Tipp auf die Oberseite (Boden dahinter ausserhalb) das Stueck? Danach Auswahl wieder aufheben.</summary>
    private static bool TippAufOberseiteWaehlt(StadtSpiel spiel, KameraFuehrung f, string stueck)
    {
        if (spiel.Ausgewaehlt is not null && spiel.KannUebernehmen)
        {
            spiel.Uebernehmen();
        }
        Assert.Null(spiel.Ausgewaehlt);
        var bp = OberseiteDanebenBoden(spiel, f, stueck);
        Assert.True(bp is not null, "kein Bildpunkt auf der Oberseite mit Boden daneben");
        f.Tippen(bp!.Value.X, bp.Value.Y);
        return spiel.Ausgewaehlt == stueck;
    }

    [Fact]
    public void Setzen_Aufheben_Setzen_MitNeuladen()
    {
        using var ordner = new TempOrdner();
        var a = GodotP2KameraTests.SpielMitFigur(ordner.Pfad);
        var f = new KameraFuehrung(a.Spiel!) { Breite = B, Hoehe = H };
        Daheim(a, f);
        var stueck = Wohnung.AufgestellteMoebel(a.Spiel!.Ablauf.Stand)[0].Stueck;

        // 1. Tipp auf die sichtbare Oberseite waehlt, "In den Karton" legt es weg
        Assert.True(TippAufOberseiteWaehlt(a.Spiel!, f, stueck));
        Assert.True(E.Ausfuehren(a.Spiel!, Knopf(a.Spiel!, E.Karton)));
        Assert.Contains(a.Spiel!.ImKarton(), k => k.Stueck == stueck);
        a.Beenden();

        // 2. neu laden: im Karton; wieder aufstellen (Karton-Knopf, Tipp auf freien Boden = Vorschau, zweiter Tipp stellt auf)
        a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", GodotP2KameraTests.Grundlage.Value, sperre: Core.Daten.Vorgaenge.Sperren);
        f = new KameraFuehrung(a.Spiel!) { Breite = B, Hoehe = H };
        Daheim(a, f);
        Assert.Contains(a.Spiel!.ImKarton(), k => k.Stueck == stueck);
        Assert.DoesNotContain(Wohnung.AufgestellteMoebel(a.Spiel!.Ablauf.Stand), m => m.Stueck == stueck);
        Assert.True(E.Ausfuehren(a.Spiel!, Knopf(a.Spiel!, E.Waehlen, stueck)));
        var innen = a.Spiel!.Innen!;
        var gestellt = false;
        for (var zi = 2; zi < 9 && !gestellt; zi++)
        {
            for (var xi = 2; xi < 9 && !gestellt; xi++)
            {
                var (x, z) = (innen.Breite * xi / 10f, innen.Tiefe * zi / 10f);
                if (f.Aktuell.Bildpunkt(new Vector3(x, 0f, z), B, H) is not { } bp)
                {
                    continue;
                }
                f.Tippen(bp.X, bp.Y);
                if (a.Spiel!.Vorschau is not null && a.Spiel!.VorschauFarbe == "gruen")
                {
                    f.Tippen(bp.X, bp.Y);
                    gestellt = a.Spiel!.AusgewaehltSteht;
                }
            }
        }
        Assert.True(gestellt, "kein Platz zum Aufstellen");
        a.Beenden();

        // 3. neu laden: steht; ein Tipp auf die Oberseite waehlt es wieder
        a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", GodotP2KameraTests.Grundlage.Value, sperre: Core.Daten.Vorgaenge.Sperren);
        f = new KameraFuehrung(a.Spiel!) { Breite = B, Hoehe = H };
        Daheim(a, f);
        Assert.Contains(Wohnung.AufgestellteMoebel(a.Spiel!.Ablauf.Stand), m => m.Stueck == stueck);
        Assert.True(TippAufOberseiteWaehlt(a.Spiel!, f, stueck));
        a.Beenden();
    }

    /// <summary>Gegenprobe: mit der alten Regel (nur Bodenpunkt) waehlt derselbe Tipp auf die Oberseite nichts.</summary>
    [Fact]
    public void Gegenprobe_NurBodenpunkt_WaehltNicht()
    {
        using var ordner = new TempOrdner();
        var a = GodotP2KameraTests.SpielMitFigur(ordner.Pfad);
        var f = new KameraFuehrung(a.Spiel!) { Breite = B, Hoehe = H };
        Daheim(a, f);
        var stueck = Wohnung.AufgestellteMoebel(a.Spiel!.Ablauf.Stand)[0].Stueck;
        InnenTreffer.NurBodenFuerTests.Value = true;
        try
        {
            Assert.False(TippAufOberseiteWaehlt(a.Spiel!, f, stueck));
        }
        finally
        {
            InnenTreffer.NurBodenFuerTests.Value = false;
        }
        a.Beenden();
    }

    /// <summary>Strahl gegen Quader: vorn Eintritt, daneben und hinter dem Auge kein Treffer.</summary>
    [Fact]
    public void Schnitt_Quader()
    {
        var (min, max) = (new Vector3(0, 0, 0), new Vector3(1, 1, 1));
        Assert.Equal(1f, InnenTreffer.Schnitt(new Vector3(0.5f, 0.5f, -1f), Vector3.UnitZ, min, max)!.Value, 4);
        Assert.Null(InnenTreffer.Schnitt(new Vector3(2f, 0.5f, -1f), Vector3.UnitZ, min, max));
        Assert.Null(InnenTreffer.Schnitt(new Vector3(0.5f, 0.5f, -1f), -Vector3.UnitZ, min, max));
        Assert.Equal(0f, InnenTreffer.Schnitt(new Vector3(0.5f, 0.5f, 0.5f), Vector3.UnitY, min, max)!.Value, 4);
    }
}
