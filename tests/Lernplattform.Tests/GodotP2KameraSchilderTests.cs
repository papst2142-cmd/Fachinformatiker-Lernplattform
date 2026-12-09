using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 2, Teil P2-B (Weisung GP-64 Punkt 2): Namensschilder ueber den Haeusern im Godot-Spiel wie im bisherigen Spiel
/// (<c>SpielSeite.SchilderListe</c>/<c>SchilderSetzen</c>): gleiche Schilder, gleiche Lage, gleiche Regeln fuer Rand und Sichtbarkeit.
/// </summary>
public sealed class GodotP2KameraSchilderTests
{
    private const float Breite = 1280f;
    private const float Hoehe = 720f;

    /// <summary>Alle Orte und Zierhaeuser tragen ein Schild mit ihrem Namen (Kennung wie die App), Tippen fuehrt hin.</summary>
    [Fact]
    public void Liste_OrteUndZierhaeuserWieDieApp()
    {
        using var ordner = new TempOrdner();
        var spiel = GodotP2KameraTests.SpielMitFigur(ordner.Pfad).Spiel!;
        var liste = KameraSchilder.Liste(spiel);
        var soll = spiel.Szene.Orte.Select(o => (o.Id, o.Name)).Concat(spiel.Szene.Zierhaeuser.Select(z => ("zier:" + z.Name, z.Name))).ToList();
        Assert.Equal(soll, liste.Select(s => (s.Id, s.Name)).ToList());
        Assert.Equal(spiel.Szene.Orte.Select(o => o.Schild), liste.Take(spiel.Szene.Orte.Count).Select(s => s.Punkt));
        var ziel = liste.First(s => s.Id != spiel.Jetzt.Ort && !s.Id.StartsWith("zier:", StringComparison.Ordinal));
        ziel.Gehe();
        Assert.True(spiel.Geht);
    }

    /// <summary>Mitte unten des Schilds am Bildpunkt des Schild-Punkts, auf ganze Bildpunkte gerundet; sichtbar nur ganz im Bild.</summary>
    [Fact]
    public void Lage_MitteUntenAmSchildpunkt()
    {
        using var ordner = new TempOrdner();
        var spiel = GodotP2KameraTests.SpielMitFigur(ordner.Pfad).Spiel!;
        var f = new KameraFuehrung(spiel) { Breite = Breite, Hoehe = Hoehe };
        var k = f.Aktuell;
        var gesehen = 0;
        foreach (var s in KameraSchilder.Liste(spiel))
        {
            var lage = KameraSchilder.Lage(spiel, k, s, Breite, Hoehe, 80, 24, (0, 0), 2);
            if (k.Bildpunkt(s.Punkt, Breite, Hoehe) is not { } p)
            {
                Assert.Null(lage);
                continue;
            }
            Assert.NotNull(lage);
            var (links, oben, sichtbar) = lage!.Value;
            Assert.Equal(Math.Round((p.X - 40) * 2) / 2, links, 6);
            Assert.True(oben >= 0 || !sichtbar);
            Assert.Equal(links >= 0 && oben >= 0 && links + 80 <= Breite && oben + 24 <= Hoehe, sichtbar);
            gesehen += sichtbar ? 1 : 0;
        }
        Assert.True(gesehen > 0, "am Start ist kein Schild ganz zu sehen");
    }

    /// <summary>Liegt das Schild ueber dem freien Bereich, die Front des Hauses aber darin, haengt es am oberen Rand des freien Bereichs.</summary>
    [Fact]
    public void Lage_HaengtUnterDerKopfzeile()
    {
        using var ordner = new TempOrdner();
        var spiel = GodotP2KameraTests.SpielMitFigur(ordner.Pfad).Spiel!;
        var f = new KameraFuehrung(spiel) { Breite = Breite, Hoehe = Hoehe };
        var k = f.Aktuell;
        var gefunden = false;
        for (var d = 0f; d < 360f && !gefunden; d += 10f)
        {
            k.Drehung = d;
            foreach (var s in KameraSchilder.Liste(spiel))
            {
                if (k.Bildpunkt(s.Punkt, Breite, Hoehe) is not { } p
                    || k.Bildpunkt(new Vector3((s.KastenMin.X + s.KastenMax.X) / 2, 0, s.KastenMax.Z), Breite, Hoehe) is not { } front)
                {
                    continue;
                }
                var frei = p.Y - 24 + 30;
                if (front.Y < frei + 24 || front.Y > Hoehe)
                {
                    continue;
                }
                var lage = KameraSchilder.Lage(spiel, k, s, Breite, Hoehe, 80, 24, (frei, 0), 1)!.Value;
                Assert.Equal(Math.Round(frei), lage.Oben, 6);
                gefunden = true;
                break;
            }
        }
        Assert.True(gefunden);
    }

    /// <summary>Drinnen keine Schilder.</summary>
    [Fact]
    public void Lage_DrinnenKeine()
    {
        using var ordner = new TempOrdner();
        var spiel = GodotP2KameraTests.SpielMitFigur(ordner.Pfad).Spiel!;
        var liste = KameraSchilder.Liste(spiel);
        var grund = spiel.GeheZu("moebelhaus");
        Assert.True(grund is StadtGrund.Ok or StadtGrund.SchonDa, grund.ToString());
        spiel.SofortAnkommen();
        if (!spiel.KannBetreten)
        {
            Assert.Equal(StadtGrund.Ok, spiel.Warten());
        }
        Assert.True(spiel.Betreten());
        var k = new KameraFuehrung(spiel) { Breite = Breite, Hoehe = Hoehe }.Aktuell;
        Assert.All(liste, s => Assert.Null(KameraSchilder.Lage(spiel, k, s, Breite, Hoehe, 80, 24, (0, 0), 1)));
    }
}
