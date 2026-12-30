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
                foreach (var x in p.Dinge.Where(x => x.Art is "truhe" or "schnipsel" or "aschling" or "fresser" or "boss" or "abgang")) { Assert.Contains((x.I, x.J), weg); }
                // genau eine Treppe hinab, nur im letzten Raum des Hauptwegs (Treppen- oder Bossraum)
                Assert.Equal(r == d.Hauptweg[^1] ? 1 : 0, p.Dinge.Count(x => x.Art == "abgang"));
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

/// <summary>Gewuerfelte Raeume im Spiel: der Held kommt von jeder Eingangstuer zu jeder anderen Tuer und geht dort hinaus (Raumwechsel).</summary>
public sealed class ArkadeWachtRaumTests
{
    private static string Datei(string name) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "daten", name));

    private static readonly WachtBausteine Bausteine = WachtBausteine.Lesen(Datei("wacht_bausteine.json"));
    private static readonly WachtZahlen Zahlen = WachtZahlen.Lesen(Datei("wacht_zahlen.json"));

    /// <summary>Wegsuche auf einem 0,25-m-Raster ueber <see cref="WachtRaum.Frei"/> (im Spiel macht das Godots Navigation).</summary>
    private sealed class Raster(WachtRaum r, float radius) : IWachtWege
    {
        private const float F = 0.25f;

        public IReadOnlyList<System.Numerics.Vector2> Weg(System.Numerics.Vector2 von, System.Numerics.Vector2 nach)
        {
            (int, int) Z(System.Numerics.Vector2 p) => ((int)(p.X / F), (int)(p.Y / F));
            System.Numerics.Vector2 M((int X, int Y) z) => new((z.X + 0.5f) * F, (z.Y + 0.5f) * F);
            var (a, b) = (Z(von), Z(nach));
            var vor = new Dictionary<(int, int), (int, int)> { [a] = a };
            var q = new Queue<(int X, int Y)>([a]);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (c == b) { break; }
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var n = (c.X + dx, c.Y + dy);
                    if (vor.ContainsKey(n) || !r.Frei(M(n), radius)) { continue; }
                    vor[n] = c;
                    q.Enqueue(n);
                }
            }
            if (!vor.ContainsKey(b)) { return []; }
            var weg = new List<System.Numerics.Vector2> { nach };
            for (var c = vor[b]; c != a; c = vor[c]) { weg.Add(M(c)); }
            weg.Reverse();
            return weg;
        }
    }

    [Fact]
    public void VonJederTuerZuJederTuer_UndHinaus()
    {
        var geprueft = 0;
        foreach (var s in new[] { 1, 2, 3, 4, 5 })
        {
            foreach (var nr in new[] { 1, 5, 10 })
            {
                var d = WachtGenerator.Dungeon(s, nr == 10 ? 2 : 0, nr, Bausteine);
                foreach (var p in d.Raeume)
                {
                    for (var rein = 0; rein < p.Tueren.Count; rein++)
                    {
                        var raum = WachtRaum.AusPlan(p, rein);
                        Assert.True(raum.Frei(WachtRaum.Punkt(raum.Start), Zahlen.Held.Radius), "Start in etwas Festem");
                        // die Treppe hinab zaehlt als letzte Tuer (Nummer = Zahl der Tueren)
                        var ausgaenge = p.Tueren.Count + (p.Dinge.Any(x => x.Art == "abgang") ? 1 : 0);
                        for (var raus = 0; raus < ausgaenge; raus++)
                        {
                            if (raus == rein) { continue; }
                            var w = new WachtWelt(Zahlen, raum, new Raster(raum, Zahlen.Held.Radius), 1, ohneGegner: true);
                            var ziel = raum.TuerOrt(raus);
                            var ging = -1;
                            for (var i = 0; i < 60 * 40 && ging < 0; i++)
                            {
                                w.Schritt(new WachtEingabe(Zeiger: ziel, Klick: i % 30 == 0, Halten: true));
                                if (w.Ereignisse.FirstOrDefault(e => e.Art == WachtArt.Tuer) is { Art: WachtArt.Tuer } e) { ging = e.Nr; }
                            }
                            Assert.True(ging == raus, $"Startzahl {s}, Dungeon {nr}, {p.Signatur}: von Tuer {rein} nicht hinaus durch Tuer {raus} (stand bei {w.Ort}, Ziel {ziel})");
                            geprueft++;
                        }
                    }
                }
            }
        }
        Assert.True(geprueft > 150, geprueft.ToString());
    }

    [Fact]
    public void Podest_NurUeberDieTreppe()
    {
        var p = Enumerable.Range(1, 400).Select(s => WachtGenerator.Raum(s, WachtRaumArt.Haupt, 5, [WachtSeite.S, WachtSeite.N], Bausteine)).First(x => x.Hoch.Count >= 4);
        var r = WachtRaum.AusPlan(p, 0);
        var (ti, tj) = p.Treppe[0];
        // von unten durch die Treppe frei, quer ueber eine andere Kante nicht
        Assert.True(r.FreieLinie(WachtRaum.Mitte(ti, tj + 1), WachtRaum.Mitte(ti, tj), 0.3f));
        var kante = p.Hoch.First(h => p.Innen(h.I - 1, h.J) && !p.Hoch.Contains((h.I - 1, h.J)) && !p.Gesperrt(h.I - 1, h.J));
        Assert.False(r.FreieLinie(WachtRaum.Mitte(kante.I - 1, kante.J), WachtRaum.Mitte(kante.I, kante.J), 0.3f));
        Assert.Equal(WachtRaum.Podest, r.Hoehe(WachtRaum.Mitte(kante.I, kante.J)));
    }

    [Fact]
    public void Bossraum_JederAbschnittSeinEigener()
    {
        // Weisung ARK-46 Fund 5: Klosterruine, Gruft und Glutschlund zeigten im Bosskampf denselben Raum
        foreach (var startzahl in Enumerable.Range(1, 12))
        {
            var raeume = Enumerable.Range(0, 3).Select(a => { var d = WachtGenerator.Dungeon(startzahl, a, 10, Bausteine); return d.Raeume[d.Hauptweg[^1]]; }).ToList();
            Assert.Equal(["apsis", "kreuz", "achteck"], raeume.Select(r => r.Form));
            Assert.Equal(["reihen", "ring", "keine"], raeume.Select(r => r.Muster));
            Assert.Equal(3, raeume.Select(r => r.Signatur).Distinct().Count());
            // Gruft mit Saergen und Graebern, Glutschlund mit Glutspalt und Feuerschalen, die Klosterruine wie bisher ohne
            Assert.True(raeume[1].Dinge.Count(x => x.Art == "sarg") >= 3, $"Startzahl {startzahl}: zu wenig Saerge");
            Assert.NotEmpty(raeume[2].Grube);
            Assert.True(raeume[2].Dinge.Count(x => x.Art == "feuerschale") >= 2, $"Startzahl {startzahl}: zu wenig Feuerschalen");
            Assert.Empty(raeume[0].Grube);
        }
    }

    [Fact]
    public void JederRaum_TraegtDenAbschnittSeinesDungeons()
    {
        // Weisung ARK-56 Fund 6: Stein und Licht gelten fuer den ganzen Abschnitt, nicht nur fuer den Bossraum (WachtBild nimmt WachtPlan.Abschnitt)
        var zahl = 0;
        foreach (var startzahl in Enumerable.Range(1, 4))
        {
            for (var a = 0; a < 3; a++)
            {
                for (var n = 1; n <= 10; n++)
                {
                    var d = WachtGenerator.Dungeon(startzahl, a, n, Bausteine);
                    foreach (var r in d.Raeume) { Assert.Equal(a, r.Abschnitt); zahl++; }
                }
            }
        }
        Assert.True(zahl > 1000, $"nur {zahl} Raeume");
        var bild = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "Wacht", "WachtBild.cs"));
        Assert.Contains("private int Abschnitt => _welt.Raum.Plan?.Abschnitt ?? 0;", bild);
    }
}
