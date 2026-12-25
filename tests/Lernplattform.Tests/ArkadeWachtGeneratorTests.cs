using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.Tests;

/// <summary>
/// Raum-Generator der Laternenwacht (Plan AR-9, Weisung ARK-26): erreichbar, Grenze der Grafik, keine Art zweimal im Dungeon, gleiche Startzahl =
/// gleicher Raum, genug verschiedene Kammern. Viele Startzahlen, damit ein seltener Fehlwurf auffaellt.
/// </summary>
public sealed class ArkadeWachtGeneratorTests
{
    private static readonly WachtBausteine Bausteine = WachtBausteine.Lesen(File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "daten", "wacht_bausteine.json")));

    private static string Bild(WachtPlan p)
    {
        var s = new System.Text.StringBuilder($"{p.Signatur} {p.Name} {p.Licht}\n");
        for (var j = 0; j < p.Tiefe; j++)
        {
            for (var i = 0; i < p.Breite; i++)
            {
                s.Append(!p.Boden[i, j] ? ' ' : p.Tueren.Any(t => t.I == i && t.J == j) ? 'T' : p.Saeulen.Any(x => x.I == i && x.J == j) ? 'o' : p.Grube.Contains((i, j)) ? '~'
                    : p.Treppe.Contains((i, j)) ? '^' : p.Hoch.Contains((i, j)) ? '=' : p.Innenwand.Contains((i, j)) ? '#' : p.Dinge.FirstOrDefault(d => d.I == i && d.J == j) is { } d ? d.Art[0] : '.');
            }
            s.Append('\n');
        }
        return s.ToString();
    }

    private static IEnumerable<WachtDungeon> AlleDungeons(int startzahlen)
    {
        for (var s = 1; s <= startzahlen; s++)
        {
            for (var a = 0; a < 3; a++)
            {
                for (var n = 1; n <= 10; n++) { yield return WachtGenerator.Dungeon(s, a, n, Bausteine); }
            }
        }
    }

    [Fact]
    public void GleicheStartzahl_GleicherDungeon_AndereStartzahl_Anders()
    {
        var a = WachtGenerator.Dungeon(42, 0, 3, Bausteine);
        var b = WachtGenerator.Dungeon(42, 0, 3, Bausteine);
        Assert.Equal(a.Raeume.Select(Bild), b.Raeume.Select(Bild));
        Assert.Equal(a.Lage, b.Lage);
        Assert.NotEqual(a.Raeume.Select(Bild), WachtGenerator.Dungeon(43, 0, 3, Bausteine).Raeume.Select(Bild));
    }

    /// <summary>Feste Probe: aendert sich die Folge des Zufalls (z. B. durch eine andere .NET-Fassung), wird das hier rot.</summary>
    [Fact]
    public void Zufall_FesteFolge()
    {
        var z = new WachtZufall(1);
        Assert.Equal([10451216379200822465UL, 13757245211066428519UL, 17911839290282890590UL], new[] { z.Naechste(), z.Naechste(), z.Naechste() });
    }

    [Fact]
    public void AlleRaeume_Erreichbar_UnterDerGrenze_KeineArtDoppelt()
    {
        var zahl = 0;
        foreach (var d in AlleDungeons(20))
        {
            Assert.InRange(d.Raeume.Count, 10, 12);
            Assert.InRange(d.Hauptweg.Count, 6, 7);
            Assert.InRange(d.Raeume.Count - d.Hauptweg.Count, 4, 5);
            Assert.Equal(d.Raeume.Count, d.Raeume.Select(r => r.Signatur).Distinct().Count());
            Assert.Equal(d.Nummer == 10 ? WachtRaumArt.Boss : WachtRaumArt.Treppe, d.Raeume[d.Hauptweg[^1]].Art);
            Assert.Equal((d.Abschnitt * 10) + d.Nummer, d.Schwierigkeit);
            for (var r = 0; r < d.Raeume.Count; r++)
            {
                var p = d.Raeume[r];
                var weg = p.Erreichbar();
                foreach (var t in p.Tueren)
                {
                    Assert.Contains((t.I, t.J), weg);
                    // jede Tuer fuehrt in einen Raum, der zurueckfuehrt
                    if (t.Ziel >= 0) { Assert.Contains(d.Raeume[t.Ziel].Tueren, u => u.Ziel == r && u.Seite == WachtGenerator.Gegenueber(t.Seite)); }
                }
                foreach (var x in p.Dinge.Where(x => x.Art is "truhe" or "schnipsel" or "aschling" or "fresser" or "boss")) { Assert.Contains((x.I, x.J), weg); }
                Assert.InRange(p.Kosten.Aufrufe, 1, Bausteine.Grenze.Aufrufe);
                Assert.InRange(p.Kosten.Dreiecke, 1, Bausteine.Grenze.Dreiecke);
                Assert.Equal(p.Kosten, Bausteine.Rechnen(p.Zaehlen()));
                zahl++;
            }
        }
        Assert.True(zahl > 6000);
    }

    /// <summary>Fund AR-9: kleine Kammern wiederholten sich zu oft (455 von 600). Jetzt aus 600 Kammern hoechstens ein Viertel gleich im Grundriss.</summary>
    [Fact]
    public void Kammern_GenugVerschieden()
    {
        var bilder = Enumerable.Range(1, 600).Select(s => WachtGenerator.Raum(s, WachtRaumArt.Kammer, 5, [WachtSeite.O], Bausteine)).Select(Bild).ToList();
        var doppelt = bilder.Count - bilder.Distinct().Count();
        Assert.True(doppelt <= 150, $"{doppelt} von 600 Kammern doppelt");
    }

    [Fact]
    public void UnbekannterBaustein_IstFehler()
    {
        Assert.Throws<InvalidOperationException>(() => Bausteine.Rechnen(new Dictionary<string, int> { ["drache"] = 1 }));
    }
}
