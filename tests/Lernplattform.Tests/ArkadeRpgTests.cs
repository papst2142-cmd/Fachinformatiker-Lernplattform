using System.Numerics;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Rpg;

namespace Lernplattform.Tests;

/// <summary>
/// Arkade-Prototyp „Laternenwacht“, erster Abschnitt (Weisung ARK-1, Konzept Schritt 3). Geprueft wird mit den echten Dateien des Pakets:
/// Zahlen aus dem Konzept, Seelen immer zwischen 0 und der Grenze, nie mehr als 3 Krieger, jeder Platz erreichbar, gleiche Eingaben =
/// gleiches Ergebnis, kaputte Dateien werden abgelehnt.
/// </summary>
public sealed class ArkadeRpgTests
{
    private static string Datei(string name) =>
        File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "daten", name));

    private static readonly RpgZahlen Zahlen = RpgZahlen.Lesen(Datei("zahlen.json"));

    private static RpgRaum EchterRaum() => RpgRaum.Lesen(Datei("raum_kreuzgang.json"));

    /// <summary>Leerer Raum 16 x 12 mit einem Riss in der Ecke; ein Daemon der Art je Welle.</summary>
    private static RpgRaum Leer(int aschlinge = 1, int seelenfresser = 0)
    {
        var karte = Enumerable.Range(0, 12).Select(y => y is 0 or 11 ? new string('#', 16) : "#" + new string('.', 14) + "#").ToArray();
        karte[1] = "#R............R#";
        karte[6] = "#......H.......#";
        return RpgRaum.Lesen($$"""{"name":"Leer","wellen_pause":0.5,"karte":[{{string.Join(",", karte.Select(k => "\"" + k + "\""))}}],"wellen":[{"aschlinge":{{aschlinge}},"seelenfresser":{{seelenfresser}}}]}""");
    }

    private static RpgWelt Welt(RpgRaum raum, int startzahl = 1, RpgZahlen? zahlen = null) => new(zahlen ?? Zahlen, raum, new RasterWege(raum), startzahl);

    private static readonly RpgEingabe Nichts = default;

    /// <summary>Kleine Wegsuche nur fuer die Tests (im Spiel rechnet Godots AStarGrid2D).</summary>
    private sealed class RasterWege(RpgRaum raum) : IRpgWege
    {
        public Vector2 Naechster(Vector2 von, Vector2 nach)
        {
            var (ziel, start) = (((int)nach.X, (int)nach.Y), ((int)von.X, (int)von.Y));
            var vor = new Dictionary<(int X, int Y), (int X, int Y)> { [ziel] = ziel };
            var offen = new Queue<(int X, int Y)>();
            offen.Enqueue(ziel);
            while (offen.TryDequeue(out var p) && p != start)
            {
                foreach (var n in new[] { (p.X + 1, p.Y), (p.X - 1, p.Y), (p.X, p.Y + 1), (p.X, p.Y - 1) })
                {
                    if (raum.Frei(n.Item1, n.Item2) && vor.TryAdd(n, p)) { offen.Enqueue(n); }
                }
            }
            return vor.TryGetValue(start, out var w) && w != start ? RpgRaum.Mitte(w.X, w.Y) : nach;
        }
    }

    private static void Bis(RpgWelt w, Func<bool> fertig, Func<RpgEingabe>? eingabe = null, float hoechstens = 30f)
    {
        for (var t = 0f; t < hoechstens && !fertig(); t += RpgWelt.Takt) { w.Schritt(eingabe?.Invoke() ?? Nichts); }
        Assert.True(fertig(), "nicht erreicht nach " + hoechstens + " s");
    }

    /// <summary>Tasten und Knoepfe ab Werk.</summary>
    private static IEnumerable<string> AbWerk(string aufgabe) => ArkadeBelegung.Aufgaben.Where(a => a.Id == aufgabe)
        .SelectMany(a => a.Tasten.Select(t => "Taste " + t).Append(a.Knopf.Length > 0 ? "Knopf " + a.Knopf : ""));

    /// <summary>Weisung ARK-4: in jeder Lage hat jede Taste nur eine Aufgabe.</summary>
    [Fact]
    public void Tasten_HabenJeLageNurEineAufgabe()
    {
        Assert.Empty(RpgAufgaben.Doppelt(AbWerk));
        Assert.Contains("Taste Q", AbWerk(ArkadeBelegung.Kraft1));
        Assert.Equal(["im Kampf, Taste Q: Krieger rufen und heilen"], RpgAufgaben.Doppelt(a => a == ArkadeBelegung.Laterne ? AbWerk(a).Append("Taste Q") : AbWerk(a)));
    }

    /// <summary>Nico 24.12.2026: Steuerungshinweise nur auf der Tafel in der Ruine und in der Pause, nie eingeblendet.</summary>
    [Fact]
    public void Texte_NennenKeineTaste()
    {
        var texte = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(Datei("texte.json"))!;
        var namen = ArkadeBelegung.Aufgaben.SelectMany(a => a.Tasten.Append(a.Knopf)).Concat(["Leertaste", "Esc", "Maustaste", "Maus"]).ToList();
        // nur die Uebersicht in der Pause darf es
        Assert.All(texte.Where(t => !t.Key.StartsWith("steuer_", StringComparison.Ordinal)), t => Assert.False(ArkadeBelegung.NenntTaste(t.Value, namen), t.Value));
        Assert.True(ArkadeBelegung.NenntTaste(texte["steuer_maus"], namen));
    }

    [Fact]
    public void Tafel_LiegtNebenDemStart_AufFreiemBoden()
    {
        var r = EchterRaum();
        var (ort, breite) = Assert.NotNull(r.Tafel);
        var halb = new Vector2(breite / 2f, breite * 4.72f / 5.8f / 2f);
        for (var y = (int)(ort.Y - halb.Y); y <= (int)(ort.Y + halb.Y); y++)
        {
            for (var x = (int)(ort.X - halb.X); x <= (int)(ort.X + halb.X); x++) { Assert.True(r.Frei(x, y), $"Feld {x}/{y}"); }
        }
        Assert.InRange(Vector2.Distance(ort, r.HeldStart), 2f, 5f);
        Assert.Throws<FormatException>(() => RpgRaum.Lesen(Datei("raum_kreuzgang.json").Replace("\"x\": 12.5", "\"x\": 0.5", StringComparison.Ordinal)));
    }

    [Fact]
    public void Zahlen_StehenWieImKonzept()
    {
        Assert.Equal((100f, 4, 10), (Zahlen.Held.Leben, Zahlen.Held.SeelenStart, Zahlen.Held.SeelenGrenze));
        Assert.Equal((6f, 0.6f), (Zahlen.Funken.Schaden, Zahlen.Funken.Alle));
        Assert.Equal((3, 30f), (Zahlen.Laterne.Seelen, Zahlen.Laterne.Heilt));
        Assert.Equal((2, 3, 40f), (Zahlen.Krieger.Seelen, Zahlen.Krieger.Hoechstens, Zahlen.Krieger.Leben));
        // 6 Schaden je Sekunde
        Assert.Equal(6f, Zahlen.Krieger.Schaden / Zahlen.Krieger.SchlagAlle, 3);
        Assert.Equal((20f, 40f), (Zahlen.Aschling.Leben, Zahlen.Seelenfresser.Leben));
        Assert.Equal(("feuer", "eis"), (Zahlen.Seelenfresser.SchwachGegen, Zahlen.Seelenfresser.StarkGegen));
        Assert.Equal(0f, Zahlen.Aschling.Fressen);
        Assert.True(Zahlen.Seelenfresser.Fressen > 0);
    }

    [Fact]
    public void EchterRaum_AllesErreichbar_NieZuVieleGegner()
    {
        var r = EchterRaum();
        Assert.Empty(r.Unerreichbar());
        Assert.All(r.Wellen, w => Assert.True(w.Aschlinge + w.Seelenfresser <= RpgWelt.HoechstensGegner));
        Assert.Contains(r.Wellen, w => w.Seelenfresser > 0);
        Assert.Equal(0, r.Wellen[0].Seelenfresser);
    }

    [Theory]
    [InlineData("####|#H.#|#R.#|###", "gleich lang")]
    [InlineData("#####|#H#R#|#.#.#|#####", "nicht erreichbar")]
    [InlineData("####|#HR.|#..#|####", "Rand ist offen")]
    [InlineData("####|#R.#|#..#|####", "Startplatz")]
    [InlineData("####|#H.#|#..#|####", "Riss")]
    [InlineData("####|#HR#|#.?#|####", "unbekanntes Zeichen")]
    public void KaputteKarte_WirdAbgelehnt(string karte, string grund)
    {
        var json = $$"""{"name":"x","wellen_pause":1,"karte":[{{string.Join(",", karte.Split('|').Select(k => "\"" + k + "\""))}}],"wellen":[{"aschlinge":1,"seelenfresser":0}]}""";
        Assert.Contains(grund, Assert.Throws<FormatException>(() => RpgRaum.Lesen(json)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void KaputteZahlen_WerdenAbgelehnt()
    {
        Assert.Throws<FormatException>(() => RpgZahlen.Lesen(Datei("zahlen.json").Replace("\"leben\": 100", "\"leben\": 0", StringComparison.Ordinal)));
        Assert.Throws<FormatException>(() => RpgZahlen.Lesen(Datei("zahlen.json").Replace("\"seelen_start\": 4", "\"seelen_start\": 11", StringComparison.Ordinal)));
        Assert.Throws<System.Text.Json.JsonException>(() => RpgZahlen.Lesen(Datei("zahlen.json").Replace("\"heilt\"", "\"heillt\"", StringComparison.Ordinal)));
    }

    [Fact]
    public void Krieger_KostenZweiSeelen_HoechstensDrei_OhneSeelenKeiner()
    {
        var reich = Zahlen with { Held = Zahlen.Held with { SeelenStart = 10 } };
        var w = Welt(Leer(), zahlen: reich);
        for (var i = 0; i < 6; i++) { w.Schritt(Nichts with { Kraft1 = true }); w.Schritt(Nichts); }
        Assert.Equal((3, 4), (w.Krieger, w.Vorrat));
        // arm: 4 Seelen = zwei Krieger, der dritte Ruf kostet nichts und sagt warum
        var arm = Welt(Leer());
        for (var i = 0; i < 2; i++) { arm.Schritt(Nichts with { Kraft1 = true }); }
        arm.Schritt(Nichts with { Kraft1 = true });
        Assert.Equal((2, 0), (arm.Krieger, arm.Vorrat));
        Assert.Contains(arm.Ereignisse, e => e.Art == EreignisArt.ZuWenigSeelen);
    }

    [Fact]
    public void Laterne_HeiltDreissig_BeiVollemLebenKostetSieNichts()
    {
        var w = Welt(Leer());
        w.Schritt(Nichts with { Laterne = true });
        Assert.Equal((100f, 4), (w.Held.Leben, w.Vorrat));
        w.Held.Leben = 50;
        w.Schritt(Nichts with { Laterne = true });
        Assert.Equal((80f, 1), (w.Held.Leben, w.Vorrat));
        w.Schritt(Nichts with { Laterne = true });
        Assert.Equal((80f, 1), (w.Held.Leben, w.Vorrat));
    }

    [Fact]
    public void Funken_AlleNullKommaSechsSekunden_VierTreffer_DannLiegtEineSeele()
    {
        var w = Welt(Leer());
        Bis(w, () => w.Alle.Any(x => x.IstGegner && x.Tun != WesenTun.Erscheint));
        var g = w.Alle.First(x => x.IstGegner);
        var (schuesse, treffer) = (new List<float>(), 0);
        Bis(w, () => !g.Lebt, () =>
        {
            schuesse.AddRange(w.Ereignisse.Where(e => e.Art == EreignisArt.Funke).Select(_ => w.Zeit));
            treffer += w.Ereignisse.Count(e => e.Art == EreignisArt.Treffer);
            return Nichts with { Zielen = g.Ort - w.Held.Ort, Angriff = true };
        });
        treffer += w.Ereignisse.Count(e => e.Art == EreignisArt.Treffer);
        Assert.Equal(4, treffer);
        Assert.All(schuesse.Zip(schuesse.Skip(1)), p => Assert.InRange(p.Second - p.First, 0.599f, 0.634f));
        Assert.Single(w.Seelen);
        Assert.Equal(Zahlen.Aschling.Punkte, w.Punkte);
        Bis(w, () => w.Vorrat == 5, () => Nichts with { Gehen = w.Seelen.Count > 0 ? w.Seelen[0].Ort - w.Held.Ort : default });
        Bis(w, () => w.Stand == RundenStand.Gewonnen);
    }

    [Fact]
    public void Vorrat_VolleLaterne_LaesstSeeleLiegen()
    {
        var w = Welt(Leer(), zahlen: Zahlen with { Held = Zahlen.Held with { SeelenStart = 10 } });
        w.Seelen.Add(new Seele { Nr = 999, Ort = w.Held.Ort });
        for (var i = 0; i < 60; i++) { w.Schritt(Nichts); }
        Assert.Equal(10, w.Vorrat);
        Assert.Single(w.Seelen);
    }

    [Fact]
    public void Seelenfresser_FrisstLiegendeSeele_AschlingNicht()
    {
        foreach (var (aschlinge, fresser, gefressen) in new[] { (0, 1, 1), (1, 0, 0) })
        {
            // der Held steht weit weg, die Seele liegt am Riss
            var w = Welt(Leer(aschlinge, fresser));
            foreach (var r in w.Raum.Risse) { w.Seelen.Add(new Seele { Nr = 900 + (int)r.X, Ort = r + new Vector2(0, 1.5f) }); }
            for (var i = 0; i < 240; i++) { w.Schritt(Nichts); }
            Assert.Equal(gefressen, w.Gefressen);
        }
    }

    [Fact]
    public void Ausweichen_SchuetztVorSchaden()
    {
        // ohne Ausweichen trifft der Aschling, mit Ausweichen im Vorlauf nicht
        foreach (var weichen in new[] { false, true })
        {
            var w = Welt(Leer());
            Bis(w, () => w.Alle.Any(x => x.Tun == WesenTun.HoltAus && x.Ziel == w.Held.Nr));
            var g = w.Alle.First(x => x.Tun == WesenTun.HoltAus);
            Bis(w, () => g.Tun != WesenTun.HoltAus, () => Nichts with { Ausweichen = weichen && g.Zeit > 0.3f, Gehen = weichen ? w.Held.Ort - g.Ort : default });
            Assert.Equal(weichen ? 100f : 100f - Zahlen.Aschling.Schaden, w.Held.Leben);
        }
    }

    [Fact]
    public void AutoZiel_NurUngefaehrInBlickrichtung()
    {
        var w = Welt(Leer());
        Bis(w, () => w.Alle.Any(x => x.IstGegner && x.Tun != WesenTun.Erscheint && Vector2.Distance(x.Ort, w.Held.Ort) < 7f));
        var g = w.Alle.First(x => x.IstGegner);
        var hin = Vector2.Normalize(g.Ort - w.Held.Ort);
        Vector2 Gedreht(float grad) => Vector2.Transform(hin, Matrix3x2.CreateRotation(grad * MathF.PI / 180f));
        w.Held.Blick = Gedreht(25);
        Assert.Same(g, w.AutoZiel());
        w.Held.Blick = Gedreht(60);
        Assert.Null(w.AutoZiel());
        // freies Zielen (Maus, Controller) hilft nie nach
        w.Schritt(Nichts with { Zielen = Gedreht(25), Angriff = true });
        Assert.InRange(Vector2.Dot(Vector2.Normalize(w.Funken[0].Tempo), Gedreht(25)), 0.9999f, 1.0001f);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void GanzeRunde_GrenzenHaltenImmer_UndGleicheEingabenGleichesErgebnis(int startzahl)
    {
        var raum = EchterRaum();
        string Lauf()
        {
            var w = Welt(raum, startzahl);
            var s = new RpgProbespieler(new RasterWege(raum));
            for (var i = 0; i < 60 * 60 * 5 && w.Stand == RundenStand.Laeuft; i++)
            {
                w.Schritt(s.Naechste(w));
                Assert.InRange(w.Vorrat, 0, Zahlen.Held.SeelenGrenze);
                Assert.InRange(w.Krieger, 0, 3);
                Assert.InRange(w.Gegner, 0, RpgWelt.HoechstensGegner);
                Assert.All(w.Alle, x => Assert.True(raum.FreiBei(x.Ort), $"{x.Art} steht in einer Wand bei {x.Ort}"));
            }
            Assert.NotEqual(RundenStand.Laeuft, w.Stand);
            return w.Abdruck() + " " + w.Stand;
        }
        Assert.Equal(Lauf(), Lauf());
    }

    /// <summary>Niemand steht im anderen, auch nicht im Gedraenge, beim Rollen, beim Auftauchen und bei Zerfallenden; und niemand haelt sich fuer immer fest.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GanzeRunde_NiemandStehtImAnderen_UndKeineRundeHaengt(bool nutztSeelen)
    {
        var raum = EchterRaum();
        Parallel.For(1, 41, new ParallelOptions { CancellationToken = TestContext.Current.CancellationToken }, n =>
        {
            var w = Welt(raum, n);
            var s = new RpgProbespieler(new RasterWege(raum)) { NutztSeelen = nutztSeelen };
            var asche = new List<(Wesen Wer, float Bis)>();
            while (w.Stand == RundenStand.Laeuft)
            {
                w.Schritt(s.Naechste(w));
                Assert.True(w.Zeit < 300, $"Startzahl {n}: Runde endet nicht");
                asche.RemoveAll(a => a.Bis <= w.Zeit);
                asche.AddRange(w.Alle.Where(x => !x.Lebt && x != w.Held && asche.All(a => a.Wer != x)).Select(x => (x, w.Zeit + RpgWelt.ZerfallDauer - 0.05f)));
                Wesen[] alle = [.. w.Alle.Where(x => x.Lebt), .. asche.Select(a => a.Wer)];
                for (var i = 0; i < alle.Length; i++)
                {
                    for (var j = i + 1; j < alle.Length; j++)
                    {
                        var (a, b) = (alle[i], alle[j]);
                        var frei = Vector2.Distance(a.Ort, b.Ort) - a.Radius - b.Radius;
                        Assert.True(frei > (a.Lebt && b.Lebt ? 0f : -0.05f), $"Startzahl {n}, {w.Zeit:0.0} s: {a.Art} und {b.Art} {frei * 100:0} cm");
                    }
                }
            }
        });
    }

    [Fact]
    public void KaputterPlatz_WirdAbgelehnt() =>
        Assert.Throws<FormatException>(() => RpgZahlen.Lesen(Datei("zahlen.json").Replace("\"platz\": 0.50", "\"platz\": 0.10", StringComparison.Ordinal)));

    [Fact]
    public void KriegerRufen_ImGedraenge_KostetNichts_WennKeinPlatzIst()
    {
        // Gang von einem Meter Breite: der erste Krieger passt, fuer weitere ist irgendwann kein Platz mehr
        var raum = RpgRaum.Lesen("""{"name":"Gang","wellen_pause":60,"karte":["######","#H..R#","######"],"wellen":[{"aschlinge":1,"seelenfresser":0}]}""");
        var w = Welt(raum, zahlen: Zahlen with { Held = Zahlen.Held with { SeelenStart = 10 } });
        for (var i = 0; i < 6; i++) { w.Schritt(Nichts with { Kraft1 = true, Zielen = new Vector2(1, 0) }); }
        Assert.InRange(w.Krieger, 1, 2);
        Assert.Equal(10 - (w.Krieger * Zahlen.Krieger.Seelen), w.Vorrat);
        Assert.Contains(w.Ereignisse, e => e.Art == EreignisArt.KeinPlatz);
    }

    /// <summary>Faellt der Held, machen die Umstehenden ihm Platz: niemand steht dort, wo er hinfaellt.</summary>
    [Fact]
    public void HeldFaellt_UmstehendeWeichenZurueck()
    {
        var raum = EchterRaum();
        var w = Welt(raum, 3);
        while (w.Stand == RundenStand.Laeuft) { w.Schritt(Nichts); }
        Assert.Equal(RundenStand.Verloren, w.Stand);
        for (var i = 0; i < 60; i++) { w.Schritt(Nichts); }
        var mitte = w.Held.Ort - (w.Held.Blick * 0.85f);
        Assert.All(w.Alle.Where(x => x.Lebt), x => Assert.True(Vector2.Distance(x.Ort, mitte) > 1.05f, $"{x.Art} steht {Vector2.Distance(x.Ort, mitte):0.00} m neben dem Gefallenen"));
    }

    /// <summary>Kern des Konzepts: Seelen ausgeben muss sich lohnen. Gegenprobe ist derselbe Spieler, der nie eine ausgibt.</summary>
    [Fact]
    public void SeelenAusgeben_LohntSich()
    {
        var raum = EchterRaum();
        int Siege(bool nutzt) => Enumerable.Range(1, 12).Count(n =>
        {
            var w = Welt(raum, n);
            var s = new RpgProbespieler(new RasterWege(raum)) { NutztSeelen = nutzt };
            while (w.Stand == RundenStand.Laeuft && w.Zeit < 300) { w.Schritt(s.Naechste(w)); }
            TestContext.Current.SendDiagnosticMessage($"nutzt={nutzt} n={n}: {w.Stand} Welle {w.WelleNr} {w.Zeit:0} s Leben {w.Held.Leben} Gefressen {w.Gefressen} Punkte {w.Punkte}");
            return w.Stand == RundenStand.Gewonnen;
        });
        var (mit, ohne) = (Siege(true), Siege(false));
        Assert.True(mit > ohne, $"mit Seelen {mit} Siege, ohne {ohne}");
    }
}
