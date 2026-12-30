using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-81 L1 (Nico, TP6: eine Kiste versperrte den Gang zum Boss): ueber alle 30 Dungeons und viele Startzahlen ist von jeder Tuer jedes
/// Ziel erreichbar, gemessen mit der Spielflaeche des Helden (<see cref="WachtLaufweg"/>). Gegenproben: eine Truhe vor die Tuer gestellt wird rot,
/// und die alte Zellen-Pruefung haette solche Raeume durchgelassen.
/// </summary>
public sealed class ArkadeWachtLaufwegTests
{
    private static string Datei(string name) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "daten", name));

    private static readonly WachtBausteine Bausteine = WachtBausteine.Lesen(Datei("wacht_bausteine.json"));
    private static readonly WachtZahlen Zahlen = WachtZahlen.Lesen(Datei("wacht_zahlen.json"));

    [Fact]
    public void JederDungeon_VonJederTuerAllesErreichbar()
    {
        var (raeume, fehler) = (0, new List<string>());
        for (var s = 1; s <= 40; s++)
        {
            for (var a = 0; a < 3; a++)
            {
                for (var n = 1; n <= 10; n++)
                {
                    var d = WachtGenerator.Dungeon(s, a, n, Bausteine);
                    foreach (var p in d.Raeume)
                    {
                        raeume++;
                        fehler.AddRange(WachtLaufweg.Fehlt(p, Zahlen.Held.Radius + WachtLaufweg.Luft).Select(f => $"Startzahl {s} Abschnitt {a} Dungeon {n} {p.Signatur}: {f}"));
                    }
                }
            }
        }
        Assert.True(raeume > 12000, raeume.ToString());
        Assert.True(fehler.Count == 0, $"{fehler.Count} Ziele nicht erreichbar:\n" + string.Join("\n", fehler.Take(20)));
    }

    /// <summary>
    /// Gegenprobe (Nicos Fall, so auch in Startzahl 17, Klosterruine Dungeon 6 gefunden): eine Halle mit Trennwand, im Durchgang (zwei Zellen)
    /// wird auf eine Zelle verengt, und dort steht die Truhe. Die alte Zellen-Pruefung sieht die Truhe nicht als Sperre und laesst den
    /// Durchgang offen; der Laufweg-Pruefer meldet die Tuer der anderen Halle.
    /// </summary>
    [Fact]
    public void Gegenprobe_TruheImDurchgang_IstRot()
    {
        var p = Enumerable.Range(1, 4000).Select(s => WachtGenerator.Raum(s, WachtRaumArt.Haupt, 5, [WachtSeite.W, WachtSeite.O], Bausteine))
            .First(x => x.Form == "zweihallen");
        Assert.Empty(WachtLaufweg.Fehlt(p, Zahlen.Held.Radius));
        var (mi, j) = (p.Breite / 2, p.Tiefe / 2);
        Assert.DoesNotContain((mi, j), p.Innenwand);
        p.Dinge.RemoveAll(d => d.I == mi);
        p.Dinge.Add(new WachtDing("truhe", mi, j));
        p.Innenwand.Add((mi, j - 1));
        var fehlt = WachtLaufweg.Fehlt(p, Zahlen.Held.Radius);
        Assert.True(fehlt.Any(f => f.StartsWith("Tuer 1 von Tuer 0", StringComparison.Ordinal)), $"{p.Breite}x{p.Tiefe} Tueren {string.Join(" ", p.Tueren)}: " + string.Join(", ", fehlt));
        // die alte Zellen-Pruefung haette den Raum durchgelassen
        Assert.Contains((p.Tueren[1].I, p.Tueren[1].J), p.Erreichbar());
    }

    [Fact]
    public void Generator_KenntDenRadiusDesHelden() => Assert.Equal(WachtLaufweg.HeldRadius, Zahlen.Held.Radius);

    /// <summary>
    /// ARK-81 L2: jedes Podest hat oben eine Truhe (Grund hinaufzusteigen), und von jeder Stelle, die man mit dem Sprung von der Kante erreicht,
    /// fuehrt ein Weg zurueck: der Sprung bringt nur dorthin, wo man auch zu Fuss hinkommt (die Treppe geht in beide Richtungen).
    /// </summary>
    [Fact]
    public void Podest_HatTruhe_UndSprungEndetNieOhneRueckweg()
    {
        var podeste = 0;
        _ = WachtLaufweg.Feld;
        for (var s = 1; s <= 25; s++)
        {
            for (var a = 0; a < 3; a++)
            {
                for (var n = 1; n <= 10; n++)
                {
                    foreach (var p in WachtGenerator.Dungeon(s, a, n, Bausteine).Raeume.Where(p => p.Hoch.Count > 0))
                    {
                        podeste++;
                        Assert.Contains(p.Dinge, d => d.Art == "truhe" && p.Hoch.Contains((d.I, d.J)) && !p.Treppe.Contains((d.I, d.J)));
                        var r = WachtRaum.AusPlan(p, 0);
                        Assert.NotNull(r.OhneKanten);
                        var start = WachtRaum.Punkt(r.Start);
                        var zuFuss = new WachtLaufweg(r, Zahlen.Held.Radius, start);
                        var landungen = WachtLaufweg.Landungen(r, Zahlen.Held.Radius).ToList();
                        Assert.NotEmpty(landungen);
                        foreach (var (von, nach) in landungen.Where(l => zuFuss.Erreicht(l.Von, WachtLaufweg.Feld)))
                        {
                            Assert.True(zuFuss.Erreicht(nach, WachtLaufweg.Feld), $"Startzahl {s} {a} {n} {p.Signatur}: Landung {nach} ohne Weg zurueck");
                        }
                    }
                }
            }
        }
        Assert.True(podeste > 300, podeste.ToString());
    }

    /// <summary>
    /// ARK-81 L2 im Spiel (Regeln wie im Takt): oben auf dem Podest an die Kante gehen und ausweichen, dann steht der Held unten. Gegenprobe: unten
    /// an derselben Kante hinauf ausweichen bleibt unten (hinauf nur ueber die Treppe), und ohne Ausweichen haelt die Kante.
    /// </summary>
    [Fact]
    public void RolleVonDerKante_Hinab_NieHinauf()
    {
        var geprueft = 0;
        foreach (var p in Enumerable.Range(1, 600).Select(s => WachtGenerator.Raum(s, WachtRaumArt.Haupt, 5, [WachtSeite.S, WachtSeite.N], Bausteine)).Where(x => x.Hoch.Count > 0).Take(25))
        {
            var r = WachtRaum.AusPlan(p, 0);
            foreach (var (von, nach) in WachtLaufweg.Landungen(r, Zahlen.Held.Radius).Take(2))
            {
                var hin = System.Numerics.Vector2.Normalize(nach - von);
                // oben: ausweichen Richtung Kante
                var w = new WachtWelt(Zahlen, r, new Gerade(), 1, ohneGegner: true);
                w.Hinstellen(von);
                Assert.Equal(WachtRaum.Podest, r.Hoehe(w.Ort));
                for (var i = 0; i < 30; i++) { w.Schritt(new WachtEingabe()); }
                w.Schritt(new WachtEingabe(Gehen: hin, Ausweichen: true));
                Assert.Equal(HeldTun.Weicht, w.Tun);
                for (var i = 0; i < 40; i++) { w.Schritt(new WachtEingabe()); }
                Assert.True(r.Hoehe(w.Ort) == 0, $"{p.Signatur}: nach der Rolle noch oben bei {w.Ort}");
                // ohne Ausweichen: gegen die Kante laufen haelt
                var g = new WachtWelt(Zahlen, r, new Gerade(), 1, ohneGegner: true);
                g.Hinstellen(von);
                for (var i = 0; i < 60; i++) { g.Schritt(new WachtEingabe(Gehen: hin)); }
                Assert.True(r.Hoehe(g.Ort) > 0, $"{p.Signatur}: zu Fuss ueber die Kante bei {g.Ort}");
                // unten: hinauf ausweichen bleibt unten
                var u = new WachtWelt(Zahlen, r, new Gerade(), 1, ohneGegner: true);
                u.Hinstellen(nach);
                for (var i = 0; i < 30; i++) { u.Schritt(new WachtEingabe()); }
                u.Schritt(new WachtEingabe(Gehen: -hin, Ausweichen: true));
                Assert.Equal(HeldTun.Weicht, u.Tun);
                for (var i = 0; i < 40; i++) { u.Schritt(new WachtEingabe()); }
                Assert.True(r.Hoehe(u.Ort) == 0, $"{p.Signatur}: hinauf gerollt bei {u.Ort}");
                geprueft++;
            }
        }
        Assert.True(geprueft >= 20, geprueft.ToString());
    }

    /// <summary>
    /// Nico, 28.12.: an der Treppe steckte der Held fest und kam nicht mehr los. Ueber viele Raeume mit Podest: an jeder Stelle rund um Podest und Treppe in
    /// jede Richtung rollen oder gehen, danach muss er in mindestens drei der acht Richtungen wieder vom Fleck kommen.
    /// </summary>
    [Fact]
    public void PodestUndTreppe_NirgendsFest()
    {
        var (geprueft, fest) = (0, new List<string>());
        foreach (var p in Enumerable.Range(1, 600).Select(s => WachtGenerator.Raum(s, WachtRaumArt.Haupt, 5, [WachtSeite.S, WachtSeite.N], Bausteine)).Where(x => x.Hoch.Count > 0).Take(30))
        {
            var r = WachtRaum.AusPlan(p, 0);
            var (i0, i1, j0, j1) = (p.Hoch.Min(h => h.I), p.Hoch.Max(h => h.I) + 1, p.Hoch.Min(h => h.J), p.Hoch.Max(h => h.J) + 1);
            for (var x = (i0 * WachtPlan.Zelle) - 0.6f; x <= (i1 * WachtPlan.Zelle) + 0.6f; x += 0.3f)
            {
                for (var y = (j0 * WachtPlan.Zelle) - 0.6f; y <= (j1 * WachtPlan.Zelle) + 0.6f; y += 0.3f)
                {
                    var von = new System.Numerics.Vector2(x, y);
                    if (!r.Frei(von, Zahlen.Held.Radius)) { continue; }
                    for (var k = 0; k < 16; k++)
                    {
                        var w = new WachtWelt(Zahlen, r, new Gerade(), 1, ohneGegner: true);
                        w.Hinstellen(von);
                        var hin = Richtung(k / 16f);
                        w.Schritt(new WachtEingabe(Gehen: hin, Ausweichen: k % 2 == 0));
                        for (var t = 0; t < 45; t++) { w.Schritt(new WachtEingabe(Gehen: hin)); }
                        var ort = w.Ort;
                        geprueft++;
                        var los = 0;
                        for (var q = 0; q < 8 && los < 3; q++)
                        {
                            // genau dorthin, ohne ihn dabei zurechtzuruecken
                            w.HinstellenFuerProbe(ort);
                            for (var t = 0; t < 12; t++) { w.Schritt(new WachtEingabe(Gehen: Richtung(q / 8f))); }
                            if (System.Numerics.Vector2.Distance(w.Ort, ort) > 0.2f) { los++; }
                        }
                        if (los < 3) { fest.Add($"{p.Signatur} Treppe {p.Treppe[0]}: von {von} nach {hin} {(k % 2 == 0 ? "gerollt" : "gegangen")}, steht {ort} Hoehe {r.Hoehe(ort):0.00}, nur {los} Richtungen"); }
                    }
                }
            }
        }
        Assert.True(geprueft > 20000, geprueft.ToString());
        Assert.True(fest.Count == 0, $"{fest.Count} von {geprueft} fest:\n" + string.Join("\n", fest.Take(12)));
    }

    private static System.Numerics.Vector2 Richtung(float anteil) => new(MathF.Cos(anteil * MathF.Tau), MathF.Sin(anteil * MathF.Tau));

    private sealed class Gerade : IWachtWege
    {
        public IReadOnlyList<System.Numerics.Vector2> Weg(System.Numerics.Vector2 von, System.Numerics.Vector2 nach) => [nach];
    }
}
