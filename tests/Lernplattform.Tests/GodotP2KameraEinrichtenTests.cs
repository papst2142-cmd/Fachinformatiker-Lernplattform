using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 2, Teil P2-B (Weisung GP-73 Punkt 3): Einrichten zuhause durch Tippen in den Raum ueber die Spielkamera wie die App
/// (<c>StadtFlaeche.Tippen</c> -> <c>StadtSpiel.GeheZu(x, z)</c> -> <c>EinrichtenTippen</c>): Moebel antippen waehlt es, Tippen auf
/// freien Boden setzt die Vorschau, Tippen auf die Vorschau stellt auf; die Markierung gleicht <c>StadtFlaeche.MarkierungRechnen</c>.
/// </summary>
public sealed class GodotP2KameraEinrichtenTests
{
    private static (float X, float Y) Punkt(KameraFuehrung f, float x, float z)
    {
        var p = f.Aktuell.Bildpunkt(new Vector3(x, 0f, z), (float)f.Breite, (float)f.Hoehe);
        Assert.NotNull(p);
        return p!.Value;
    }

    private static void Tippen(KameraFuehrung f, float x, float z)
    {
        var (px, py) = Punkt(f, x, z);
        f.Tippen(px, py);
    }

    [Fact]
    public void Einrichten_TippenWaehltSetztVorschauUndStelltAuf()
    {
        using var ordner = new TempOrdner();
        var a = GodotP2KameraTests.SpielMitFigur(ordner.Pfad);
        var spiel = a.Spiel!;
        var f = new KameraFuehrung(spiel) { Breite = 1280, Hoehe = 800 };
        if (spiel.Jetzt.Ort != SpielDaten.OrtZuhause)
        {
            Assert.Equal(StadtGrund.Ok, spiel.GeheZu(SpielDaten.OrtZuhause));
            spiel.SofortAnkommen();
        }
        Assert.True(spiel.Betreten() || (spiel.Warten() == StadtGrund.Ok && spiel.Betreten()));
        Assert.Null(KameraEinrichten.Markierung(spiel));
        spiel.EinrichtenUmschalten();
        Assert.True(spiel.Einrichten);
        f.Takt(1 / 30.0);
        Assert.Null(KameraEinrichten.Markierung(spiel));

        // 1. Moebel antippen: gewaehlt, Rahmen tuerkis 0,08 um das Moebel, flach (0,04 bis 0,07)
        var moebel = Wohnung.AufgestellteMoebel(spiel.Ablauf.Stand);
        Assert.NotEmpty(moebel);
        var m = moebel[0];
        float mw = (float)Py.F(m.W), mh = (float)Py.F(m.H);
        Tippen(f, (float)m.X + (mw / 2), (float)m.Y + (mh / 2));
        Assert.Equal(m.Stueck, spiel.Ausgewaehlt);
        var rahmen = KameraEinrichten.Markierung(spiel)!.Value.Teile.Single();
        Assert.Equal(new Teil(TeilArt.Quader, (float)m.X - 0.08f, 0.04f, (float)m.Y - 0.08f, (float)m.X + mw + 0.08f, 0.07f, (float)m.Y + mh + 0.08f,
            Netz.Farbe(KameraEinrichten.Auswahl)), rahmen);

        // 2. freien Boden antippen: Vorschau (gruen = passt), Quader 0,04 bis 0,9 in der Farbe der Vorschau
        var innen = spiel.Innen!;
        var gefunden = false;
        for (var zi = 1; zi < 10 && !gefunden; zi++)
        {
            for (var xi = 1; xi < 10 && !gefunden; xi++)
            {
                var (x, z) = (innen.Breite * xi / 10f, innen.Tiefe * zi / 10f);
                if (Wohnung.MoebelBei(spiel.Ablauf.Stand, x, z) is not null || Math.Abs(x - m.X) + Math.Abs(z - m.Y) < 1.5)
                {
                    continue;
                }
                Tippen(f, x, z);
                gefunden = spiel.Vorschau is not null && spiel.VorschauFarbe == "gruen";
            }
        }
        Assert.True(gefunden, "kein freier Platz fuer die Vorschau");
        var v = spiel.Vorschau!;
        float vx = (float)Py.F(v["x"]), vz = (float)Py.F(v["y"]), vw = (float)Py.F(v["w"]), vt = (float)Py.F(v["h"]);
        var (teile, schluessel) = KameraEinrichten.Markierung(spiel)!.Value;
        Assert.Equal(new Teil(TeilArt.Quader, vx, 0.04f, vz, vx + vw, 0.9f, vz + vt, Netz.Farbe(KameraEinrichten.Gruen)), teile.Single());
        Assert.Equal(string.Join(";", teile), schluessel);

        // 3. auf die Vorschau tippen: aufgestellt an der Stelle der Vorschau, Vorschau weg
        Tippen(f, vx + (vw / 2), vz + (vt / 2));
        Assert.Null(spiel.Vorschau);
        var neu = Wohnung.AufgestellteMoebel(spiel.Ablauf.Stand).Single(x => x.Stueck == m.Stueck);
        Assert.Equal(vx, (float)neu.X, 3);
        Assert.Equal(vz, (float)neu.Y, 3);
        Assert.False(spiel.Geht);
    }
}
