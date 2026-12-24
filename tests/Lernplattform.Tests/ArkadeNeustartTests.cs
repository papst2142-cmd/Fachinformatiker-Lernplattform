using Lernplattform.GodotSpiel.Arkade.Jumprun;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>Weisung ARK-1, Automatenspiel „Neustart“: Sprungwerte des Konzepts, Schuesse, Ping, Herzen und ganze Durchlaeufe mit Gegenproben.</summary>
public sealed class ArkadeNeustartTests
{
    private static readonly string Ordner = Path.Combine(Pfade.Wurzel, "arkade", "arkade_neustart");
    private static readonly Werte W = Werte.Lesen(File.ReadAllText(Path.Combine(Ordner, "werte.json")));
    private static readonly Level Probe = Level.Lesen(File.ReadAllText(Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "arkade_neustart", "level_abschnitt1.json")));
    private static readonly Level Zweiter = Level.Lesen(File.ReadAllText(Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "arkade_neustart", "level_abschnitt2.json")));

    private static readonly Level Leer = new() { Name = "Test", StartX = 0, StartY = 0, Abgrund = -7, Boeden = [new(-50, 200, 0)] };

    private static void Laufen(Lauf l, float sekunden, float x = 0, bool springen = false, bool schiessen = false, bool hoch = false)
    {
        for (var i = 0; i < (int)MathF.Round(sekunden * Lauf.Takt); i++)
        {
            l.Schritt(new(x, hoch, springen, schiessen, false, false));
        }
    }

    private static void Aktion(Lauf l)
    {
        l.Schritt(default);
        l.Schritt(new(0, false, false, false, true, false));
    }

    /// <summary>Springt aus vollem Lauf; liefert Gipfelhoehe und Weite bis zur Landung.</summary>
    private static (float Hoch, float Weit) Sprung(bool doppelt, float gehalten = 9)
    {
        var l = new Lauf(Leer, W);
        Laufen(l, 1, 1);
        var (von, hoch, zeit, zweiter) = (l.X, 0f, 0f, false);
        do
        {
            zweiter |= doppelt && l.Vy < 0;
            // zwischen den Spruengen einen Schritt loslassen
            var gedrueckt = zeit < gehalten && !(doppelt && !zweiter && l.Vy is > 0 and < 0.4f);
            l.Schritt(new(1, false, gedrueckt, false, false, false));
            zeit += Lauf.Dt;
            hoch = Math.Max(hoch, l.Y);
        }
        while (!l.AmBoden);
        return (hoch, l.X - von);
    }

    [Fact]
    public void Spruenge_WieImKonzept()
    {
        var (hoch, weit) = Sprung(false);
        Assert.InRange(hoch, 2.95f, 3.05f);
        Assert.InRange(weit, 5.0f, 5.25f);
        Assert.InRange(Sprung(true).Hoch, 4.4f, 4.65f);
        Assert.InRange(Sprung(false, 0.05f).Hoch, 0.7f, 1.8f);
    }

    [Theory]
    [InlineData(0.08f, true)]
    [InlineData(0.14f, false)]
    public void KurzNachDerKante_ZaehltDerSprungNoch(float danach, bool voll)
    {
        var l = new Lauf(Leer with { Boeden = [new(-50, 3, 0)] }, W);
        while (l.AmBoden || l.Schritte < 5)
        {
            l.Schritt(new(1, false, false, false, false, false));
        }
        Laufen(l, danach, 1);
        l.Schritt(new(1, false, true, false, false, false));
        Assert.Equal(voll ? Was.Sprung : Was.Doppelsprung, Assert.Single(l.Ereignisse).Was);
    }

    [Fact]
    public void ZuFruehGedrueckt_SpringtBeiDerLandung()
    {
        var l = new Lauf(Leer, W);
        Laufen(l, 0.3f, 0);
        Laufen(l, 0.3f, 0, springen: true);
        Laufen(l, 0.02f);
        l.Schritt(new(0, false, true, false, false, false)); // Doppelsprung verbraucht
        while (l.Y > 0.8f || l.Vy > 0)
        {
            l.Schritt(new(0, false, l.Vy > 0, false, false, false));
        }
        l.Schritt(new(0, false, true, false, false, false));
        Assert.False(l.AmBoden);
        Laufen(l, 0.1f, 0, springen: true);
        Assert.True(l.Vy > 5, $"Vy {l.Vy}");
    }

    [Theory]
    [InlineData(0, 2, 2, 1)]
    [InlineData(1, 1.5f, 2, 3)]
    [InlineData(2, 6, 1, 1)]
    public void Waffen_NachNicosWunsch(int nr, float jeSekunde, int schaden, int strahlen)
    {
        var w = W.Waffen[nr];
        Assert.Equal((jeSekunde, schaden, strahlen), (w.JeSekunde, w.Schaden, w.Winkel.Count));
        var l = new Lauf(Leer, W, alleWaffen: true);
        for (var i = 0; i < nr; i++)
        {
            l.Schritt(new(0, false, false, false, false, true));
            l.Schritt(default);
        }
        var salven = 0;
        for (var i = 0; i < 10 * Lauf.Takt; i++)
        {
            l.Schritt(new(0, false, false, true, false, false));
            salven += l.Ereignisse.Count(e => e.Was == Was.Schuss);
        }
        Assert.InRange(salven, (10 * jeSekunde) - 1, (10 * jeSekunde) + 1);
        // Dreierschuss: gerade, leicht hoch, leicht runter
        if (strahlen == 3)
        {
            Assert.Equal([0, 1, -1], w.Winkel.Select(g => Math.Sign(g)));
        }
    }

    /// <summary>
    /// Nico 24.12.2026: die Schuesse kamen unter der Pistole heraus. Jeder Schuss beginnt an der Muendung und fliegt, wohin der Lauf zeigt, mit jeder
    /// Waffe, in jeder Lage und Richtung. Dass die gezeichnete Waffe genau dort liegt, misst <c>--muendungsprobe</c> am fertigen Spiel.
    /// </summary>
    [Fact]
    public void Schuss_BeginntAnDerMuendung_InJederLageUndRichtung()
    {
        var (gezaehlt, alt) = (0, 0);
        for (var waffe = 0; waffe < W.Waffen.Count; waffe++)
        {
            foreach (var (laufen, springen) in new[] { (0f, false), (1f, false), (-1f, false), (0f, true), (1f, true) })
            {
                for (var grad = -180; grad < 180; grad += 15)
                {
                    var l = new Lauf(Leer, W, alleWaffen: true) { WaffeNr = waffe };
                    Laufen(l, 0.2f, laufen, springen);
                    l.Schritt(new(laufen, false, springen, true, false, false, grad * MathF.PI / 180));
                    var (x, y) = l.Muendung();
                    var (dx, dy) = (x - l.X, y - l.Y - Lauf.Anschlag);
                    Assert.Equal(W.Waffen[waffe].Muendung, MathF.Sqrt((dx * dx) + (dy * dy)), 0.001f);
                    foreach (var (s, winkel) in l.Schuesse.Zip(W.Waffen[waffe].Winkel))
                    {
                        // im selben Schritt ist er schon ein Stueck geflogen: zurueckgerechnet liegt der Anfang auf der Muendung
                        var weg = W.Waffen[waffe].Weite - s.Rest;
                        var (c, n) = (s.Vx / W.Waffen[waffe].Tempo, s.Vy / W.Waffen[waffe].Tempo);
                        Assert.Equal((x, y), (s.X - (c * weg), s.Y - (n * weg)), Nah);
                        Assert.Equal(0, MathF.IEEERemainder(MathF.Atan2(n, c) - MathF.Atan2(dy, dx) - (winkel * MathF.PI / 180), MathF.Tau), 0.001f);
                        // Gegenprobe: der alte feste Punkt (1,25 m hoch, 0,6 m vor der Koerpermitte) faellt durch
                        alt += Nah.Equals((x, y), (l.X + (0.6f * l.Blick), l.Y + 1.25f)) ? 1 : 0;
                        gezaehlt++;
                    }
                }
            }
        }
        Assert.Equal((5 * 24 * 5, 0), (gezaehlt, alt));
    }

    private static readonly IEqualityComparer<(float X, float Y)> Nah = EqualityComparer<(float X, float Y)>.Create((a, b) => Math.Abs(a.X - b.X) < 0.005f && Math.Abs(a.Y - b.Y) < 0.005f);

    /// <summary>Die Muendung in <c>werte.json</c> ist das vordere Ende des Modells.</summary>
    [Fact]
    public void Muendung_IstDasLaufendeDesModells()
    {
        Assert.All(W.Waffen, w =>
        {
            using var modell = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(Ordner, "grafik", "roboter", w.Modell + ".gltf")));
            var vorn = modell.RootElement.GetProperty("accessors").EnumerateArray().Where(a => a.TryGetProperty("min", out var min) && min.GetArrayLength() == 3).Min(a => a.GetProperty("min")[0].GetSingle());
            Assert.Equal(-vorn, w.Lauf[0], 0.002f);
        });
    }

    /// <summary>Steckt der Lauf in der Wand, bleibt der Schuss davor; ein Gegner direkt vor der Figur wird trotzdem getroffen.</summary>
    [Fact]
    public void Schuss_KommtNichtHinterDerWandHeraus_UndTrifftGanzNah()
    {
        for (var waffe = 0; waffe < W.Waffen.Count; waffe++)
        {
            var l = new Lauf(Leer with { Sperren = [new("balken", 1, 1.3f, 0, 3)], Gegner = [new("krabbler", 3, 3.01f, 0, false)] }, W, alleWaffen: true) { WaffeNr = waffe };
            Laufen(l, 1, 1, schiessen: true);
            Assert.All(l.Schuesse.Where(s => s.Eigen), s => Assert.True(s.X <= 1.3f, $"Waffe {waffe}: {s.X}"));
            Assert.False(l.Gegner[0].Aus);
            l = new Lauf(Leer with { Gegner = [new("krabbler", 0.9f, 0.91f, 0, false)] }, W with { Unverwundbar = 9 }, alleWaffen: true) { WaffeNr = waffe };
            Laufen(l, 2.5f, schiessen: true);
            Assert.True(l.Gegner[0].Aus, $"Waffe {waffe}");
        }
    }

    /// <summary>Maus am PC (Nico 24.12.2026): frei zielen, die Figur dreht sich zum Ziel, laeuft aber weiter, wohin die Tasten zeigen.</summary>
    [Theory]
    [InlineData(1, 30, 30, 1)]
    [InlineData(1, -40, -40, 1)]
    [InlineData(1, 150, 150, -1)]
    [InlineData(-1, -20, -20, 1)]
    [InlineData(0, 90, 75, 1)]
    [InlineData(0, 95, 75, 1)]
    [InlineData(0, -100, -105, -1)]
    public void Maus_ZieltFrei_UndDieFigurSchautHin(float laufen, float maus, float schuss, int blick)
    {
        var l = new Lauf(Leer, W, alleWaffen: true);
        l.Schritt(new(laufen, false, false, true, false, false, maus * MathF.PI / 180));
        var s = Assert.Single(l.Schuesse);
        Assert.Equal(schuss, MathF.Atan2(s.Vy, s.Vx) * 180 / MathF.PI, 1);
        Assert.Equal(blick, l.Blick);
        Assert.Equal(Math.Sign(laufen), Math.Sign(l.Vx));
        // Gegenprobe: ohne Maus geht es geradeaus in Laufrichtung, ohne Waffe dreht die Maus die Figur nicht
        var ohne = new Lauf(Leer, W);
        ohne.Schritt(new(1, false, false, true, false, false, MathF.PI));
        Assert.Equal(1, ohne.Blick);
        Assert.Empty(ohne.Schuesse);
    }

    [Fact]
    public void Dauerfeuer_RuhtVorDemPultUndBeimReden()
    {
        var l = new Lauf(Leer with { Dinge = [new("pult", 0.5f, 0)], Sprueche = [new("Ping", "Hallo", 1, Nach: "pult1")] }, W, alleWaffen: true);
        Laufen(l, 1, schiessen: true);
        Assert.Empty(l.Schuesse);
        Aktion(l);
        Laufen(l, 0.9f, schiessen: true);
        Assert.Empty(l.Schuesse);
        Laufen(l, 0.3f, schiessen: true);
        Assert.NotEmpty(l.Schuesse);
    }

    [Fact]
    public void Gegner_KuendigenJedenSchussAn_UndNieVonAusserhalb()
    {
        var l = new Lauf(Leer with { Gegner = [new("krabbler", 14, 16, 0), new("auge", 14, 16, 4)] }, W, ruhig: true);
        Laufen(l, 6);
        Assert.Empty(l.Schuesse);
        var laedt = new Dictionary<int, int>();
        var schuesse = 0;
        while (l.X < 10)
        {
            l.Schritt(new(0.15f, false, false, false, false, false));
            foreach (var e in l.Ereignisse)
            {
                if (e.Was == Was.GegnerLaedt)
                {
                    laedt[e.Nr] = l.Schritte;
                    Assert.True(Math.Abs(l.Gegner[e.Nr].X - l.X) <= 9);
                }
                else if (e.Was == Was.GegnerSchuss)
                {
                    schuesse++;
                    Assert.True((l.Schritte - laedt[e.Nr]) * Lauf.Dt >= 0.5f);
                }
            }
        }
        Assert.True(schuesse > 2);
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 3)]
    public void Ping_FaengtZweiSchuesse_DannMussErLaden(bool mitPing, int treffer)
    {
        var l = new Lauf(Leer with { Gegner = [new("krabbler", 5, 5.01f, 0)] }, W with { Pause = 0.3f, Unverwundbar = 0 }) { PingDa = mitPing };
        var gefangen = 0;
        while (gefangen + l.Treffer < (mitPing ? 2 : 3) && l.Herzen > 0 && l.Schritte < 1200)
        {
            l.Schritt(default);
            gefangen += l.Ereignisse.Count(e => e.Was == Was.PingFaengt);
        }
        Assert.Equal(mitPing ? 2 : 0, gefangen);
        Assert.Equal(treffer, l.Treffer);
        if (mitPing)
        {
            Assert.True(l.PingLadung < 1);
            Laufen(l, 1.2f);
            Assert.Equal(1, l.Treffer);
        }
    }

    // ---------- Dreiersalven ----------

    /// <summary>Ein Krabbler, der bei x 8 fest steht und Salven abgibt.</summary>
    private static Lauf Salvenschuetze(int salve, Werte? werte = null, bool ping = false) => new(Leer with { Ping = ping, Gegner = [new("krabbler", 8, 8.01f, 0, Salve: salve)] }, werte ?? W);

    /// <summary>Konzept: drei Schuesse nach einer Ankuendigung, dazwischen eine Pause. Gegenprobe: ohne Angabe bleibt es beim Einzelschuss.</summary>
    [Theory]
    [InlineData(3)]
    [InlineData(1)]
    public void Salve_EineAnkuendigung_DannDieSchuesse_DannPause(int salve)
    {
        var l = Salvenschuetze(salve, W with { Unverwundbar = 0, Herzen = 99 });
        List<(Was Was, float Zeit)> folge = [];
        while (folge.Count < 2 * (salve + 1))
        {
            l.Schritt(default);
            folge.AddRange(l.Ereignisse.Where(e => e.Was is Was.GegnerLaedt or Was.GegnerSchuss).Select(e => (e.Was, l.Zeit)));
        }
        Assert.Equal([Was.GegnerLaedt, .. Enumerable.Repeat(Was.GegnerSchuss, salve)], folge.Take(salve + 1).Select(f => f.Was));
        Assert.Equal(W.Ankuendigung, folge[1].Zeit - folge[0].Zeit, 0.02f);
        for (var i = 2; i <= salve; i++)
        {
            Assert.Equal(W.SalvenAbstand, folge[i].Zeit - folge[i - 1].Zeit, 0.02f);
        }
        Assert.Equal((Was.GegnerLaedt, true), (folge[salve + 1].Was, folge[salve + 1].Zeit - folge[salve].Zeit >= W.Pause - 0.02f));
    }

    /// <summary>
    /// Ein einfacher Sprung reicht ueber die ganze Salve, im Stehen und im Lauf, und der Augenblick dafuer muss nicht genau stimmen: mindestens
    /// eine Zehntelsekunde Spielraum. Gegenproben: mit weiterem Abstand reicht kein einfacher Sprung mehr, und wer stehen bleibt, wird getroffen.
    /// </summary>
    [Theory]
    [InlineData(0, 0.18f, true)]
    [InlineData(1, 0.18f, true)]
    [InlineData(0, 0.4f, false)]
    public void Salve_EinSprungReichtUeberAlleDrei(float laufen, float abstand, bool reicht)
    {
        var werte = W with { SalvenAbstand = abstand, Pause = 60 };
        bool Getroffen(int warten)
        {
            var l = Salvenschuetze(3, werte);
            while (!l.Ereignisse.Any(e => e.Was == Was.GegnerSchuss))
            {
                l.Schritt(default);
            }
            for (var i = 0; i < 2.6f * Lauf.Takt && l.X < 5; i++)
            {
                l.Schritt(new(laufen, false, i >= warten && i < warten + 60, false, false, false));
            }
            return l.Treffer > 0;
        }
        var gut = Enumerable.Range(0, 120).Count(w => !Getroffen(w)) * Lauf.Dt;
        Assert.True(reicht ? gut >= 0.1f : gut == 0, $"Spielraum {gut:0.000} s");
        Assert.True(Getroffen(9999));
    }

    [Fact]
    public void Salve_PingFaengtZwei_DerDritteTrifft()
    {
        var l = Salvenschuetze(3, W with { Pause = 60 }, ping: true);
        var gefangen = 0;
        for (var i = 0; i < 3 * Lauf.Takt; i++)
        {
            l.Schritt(default);
            gefangen += l.Ereignisse.Count(e => e.Was == Was.PingFaengt);
        }
        Assert.Equal((2, 1), (gefangen, l.Treffer));
    }

    [Fact]
    public void Salve_HoertAuf_SobaldDerKrabblerAusIst()
    {
        var l = Salvenschuetze(3);
        while (!l.Ereignisse.Any(e => e.Was == Was.GegnerSchuss))
        {
            l.Schritt(default);
        }
        Assert.True(l.Gegner[0].Feuert);
        l.X = 5;
        l.Schuesse.Clear();
        l.Schuesse.Add(new Schuss { X = 7.5f, Y = 1, Vx = 24, Rest = 5, Eigen = true, Schaden = 99 });
        Laufen(l, 1);
        Assert.True(l.Gegner[0].Aus && !l.Gegner[0].Feuert);
        Assert.Empty(l.Schuesse);
    }

    /// <summary>Salven gibt es erst in Abschnitt 2 (Konzept: ab Welt 2), dort bei jedem Krabbler, und die Tafel dazu steht vor dem ersten.</summary>
    [Fact]
    public void Salven_NurInAbschnitt2_MitTafelDavor()
    {
        Assert.All(Probe.Gegner, g => Assert.Equal(1, g.Salve));
        Assert.All(Zweiter.Gegner, g => Assert.Equal(g.Art == "krabbler" ? 3 : 1, g.Salve));
        var tafel = Assert.Single(Zweiter.Schilder, s => s.Zeilen[0].Text == "Salve");
        Assert.True(tafel.X < Zweiter.Gegner.Where(g => g.Salve > 1).Min(g => g.Von) - W.Sicht);
    }

    /// <summary>Konzept: mit dem ersten Licht erscheint Nachtweih als Hologramm. Er steht frei auf festem Boden, nahe am Pult, hinter keiner Tafel.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Nachtweih_ErscheintAmErstenPult(int abschnitt)
    {
        var level = abschnitt == 1 ? Probe : Zweiter;
        Assert.All(level.Sprueche, s => Assert.Equal(s.Wer == "Dr. Nachtweih", s.Holo is not null));
        var holo = Assert.Single(level.Sprueche, s => s.Nach == "pult1").Holo!.Value;
        var pult = level.Dinge.First(d => d.Art == "pult").X;
        Assert.InRange(holo, pult + 1.5f, pult + 6);
        Assert.Contains(level.Boeden, b => b.Y == 0 && b.Von < holo - 1 && b.Bis > holo + 1);
        Assert.All(level.Schilder.Where(s => s.Y == 0), s => Assert.True(Math.Abs(s.X - holo) > (s.Breite / 2) + 0.4f, $"Tafel {s.X}"));
        Assert.DoesNotContain(level.Kisten, k => holo > k.X - 0.6f && holo < k.X + k.Breit + 0.6f);
    }

    [Fact]
    public void Kopfsprung_SchaltetAb_UndGibtPingEineLadung()
    {
        var l = new Lauf(Leer with { StartY = 3, Gegner = [new("krabbler", 0, 0.01f, 0, false)] }, W) { PingDa = true, PingLadung = 0 };
        l.AmBoden = false;
        Laufen(l, 1);
        Assert.True(l.Gegner[0].Aus);
        Assert.InRange(l.PingLadung, 1, 1.3f);
        Assert.Equal(0, l.Treffer);
        Laufen(l, 1);
        // der abgeschaltete Krabbler bleibt als Stufe liegen
        Assert.Equal(l.Gegner[0].Oben, l.Y);
    }

    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 5)]
    public void Absturz_KostetEinHerz_RuhigKeines(bool ruhig, int herzen)
    {
        var l = new Lauf(Leer with { Boeden = [new(-50, 3, 0)] }, W, ruhig);
        while (l.Stuerze == 0)
        {
            l.Schritt(new(1, false, false, false, false, false));
        }
        Assert.Equal(herzen, l.Herzen);
        Assert.True(l.AmBoden && l.X is > 1 and < 3, $"x {l.X}");
    }

    [Fact]
    public void OhneHerzen_GehtEsAmLetztenPultMitVollenHerzenWeiter()
    {
        var l = new Lauf(Leer with { Dinge = [new("pult", 0, 0)], Gegner = [new("krabbler", 4, 4.01f, 0), new("krabbler", -6, -5, 0)] }, W);
        Aktion(l);
        l.Gegner[1].Aus = true;
        while (!l.Ereignisse.Any(e => e.Was == Was.Zurueckgesetzt))
        {
            l.Schritt(new(1, false, false, false, false, false));
        }
        Assert.Equal((0f, 3), (l.X, l.Herzen));
        // Gegner hinter dem Pult bleiben aus
        Assert.True(l.Gegner[1].Aus);
    }

    // ---------- Rutschen, Stampfen, Minen, Tore ----------

    private static readonly Level Bewegt = Leer with { Rutschen = true, Stampfen = true };

    /// <summary>Unter einem Balken von einem Meter geht es nur rutschend durch, und aufstehen kann man darunter nicht.</summary>
    [Fact]
    public void Rutschen_GehtUnterDemBalkenDurch_LaufenUndSpringenNicht()
    {
        Level Mit(float bis, bool kann) => Bewegt with { Rutschen = kann, Sperren = [new("balken", 5, bis, 1, 9)] };
        float Weit(Level level, bool rutschen, bool springen)
        {
            var l = new Lauf(level, W);
            for (var i = 0; i < 4 * Lauf.Takt; i++)
            {
                l.Schritt(new(1, false, springen && i % 60 < 30, false, rutschen && l.X > 3 && i % 2 == 0, false));
                Assert.False(l.X is > 4.8f and < 5 && l.Hoehe > 1.7f && l.X + Lauf.Halb > 5.01f, "steht im Balken");
            }
            return l.X;
        }
        Assert.True(Weit(Mit(7, true), true, false) > 10);
        // laenger als ein Rutscher: er geht darunter einfach weiter
        Assert.True(Weit(Mit(20, true), true, false) > 21);
        // Gegenproben: laufen, springen, und ein Level ohne Rutschen
        Assert.InRange(Weit(Mit(7, true), false, false), 4.6f, 4.8f);
        Assert.InRange(Weit(Mit(7, true), false, true), 0, 4.8f);
        Assert.InRange(Weit(Mit(7, false), true, false), 4.6f, 4.8f);
    }

    [Theory]
    [InlineData(true, true, 0)]
    [InlineData(true, false, 1)]
    [InlineData(false, true, 1)]
    public void HoherSchuss_GehtUeberDieRutschendeFigur_TieferNicht(bool hoch, bool rutschen, int treffer)
    {
        var l = new Lauf(Bewegt with { Gegner = [new("krabbler", 8.9f, 8.91f, 0, Hoch: hoch)] }, W with { RutschZeit = 1.5f, RutschTempo = 3, Pause = 60 });
        while (!l.Ereignisse.Any(e => e.Was == Was.GegnerSchuss))
        {
            l.Schritt(default);
        }
        for (var i = 0; i < 1.2f * Lauf.Takt; i++)
        {
            l.Schritt(new(rutschen ? 1 : 0, false, false, false, rutschen && l.Vx > 2 && i % 2 == 0, false));
        }
        Assert.Equal(treffer, l.Treffer);
        Assert.Equal(rutschen, l.X > 2);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void MorscherBoden_BrichtNurBeimStampfen(bool stampfen, bool bricht)
    {
        var l = new Lauf(Bewegt with { Boeden = [new(-50, 200, -5)], Sperren = [new("boden", -2, 2, -0.7f, 0)] }, W);
        Laufen(l, 0.1f);
        Laufen(l, 0.3f, springen: true);
        Assert.False(l.AmBoden);
        if (stampfen)
        {
            Aktion(l);
            Assert.True(l.Stampft);
        }
        Laufen(l, 2);
        Assert.Equal((bricht, bricht ? -5f : 0f), (l.SperreOffen[0], l.Y));
        Assert.True(l.AmBoden && !l.Stampft);
    }

    [Fact]
    public void Stampfen_SchaltetKrabblerAb_OhneTreffer()
    {
        var l = new Lauf(Bewegt with { StartY = 4, Gegner = [new("krabbler", 0, 0.01f, 0, false)] }, W) { AmBoden = false };
        l.Schritt(new(0, false, false, false, true, false));
        Laufen(l, 0.6f);
        Assert.True(l.Gegner[0].Aus);
        Assert.Equal(0, l.Treffer);
    }

    /// <summary>Von weitem abgeschossen tut die Mine nichts, aus der Naehe kostet sie ein Herz, und Ping hilft nicht. Beruehren zuendet sie.</summary>
    [Theory]
    [InlineData(6, true, 0)]
    [InlineData(1.6f, true, 1)]
    [InlineData(1.6f, false, 0)]
    [InlineData(0.5f, false, 1)]
    public void Mine_VonWeitemUngefaehrlich_NahKostetSieEinHerz(float weg, bool schiessen, int treffer)
    {
        var l = new Lauf(Leer with { Waffen = [0], Ping = true, Gegner = [new("mine", weg, weg, 0)] }, W);
        Laufen(l, 1, schiessen: schiessen);
        Assert.Equal(schiessen || treffer > 0, l.Gegner[0].Aus);
        Assert.Equal((treffer, 0), (l.Treffer, l.Abgeschaltet));
        Assert.Equal(W.PingLadungen, l.PingLadung);
    }

    [Fact]
    public void Minen_ZuendenEinander_UndSchaltenKrabblerAus()
    {
        var l = new Lauf(Leer with { Waffen = [0], Gegner = [new("mine", 5, 5, 0), new("mine", 6.8f, 6.8f, 0), new("mine", 12, 12, 0), new("krabbler", 9, 9.01f, 0, false)] }, W);
        Laufen(l, 1, schiessen: true);
        // die dritte Mine liegt zu weit weg
        Assert.Equal([true, true, false, true], l.Gegner.Select(g => g.Aus));
        Assert.Equal((1, 0), (l.Abgeschaltet, l.Treffer));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Krabbler_LaesstSichInDieMineLocken(bool jagt)
    {
        var l = new Lauf(Leer with { Gegner = [new("mine", 5, 5, 0), new("krabbler", jagt ? 4 : 7.5f, 8, 0, false, Jagt: jagt)] }, W);
        Laufen(l, 4);
        Assert.Equal(jagt, l.Gegner[1].Aus);
        Assert.Equal(0, l.Treffer);
    }

    /// <summary>Das Tor geht erst mit der letzten Sicherung auf; draufspringen oder dagegenlaufen hilft nicht.</summary>
    [Fact]
    public void Tor_BrauchtAlleSicherungen()
    {
        var l = new Lauf(Leer with
        {
            Waffen = [0],
            Sperren = [new("tor", 8, 9, 0, 9, "a"), new("tor", 20, 21, 0, 9, "b")],
            Gegner = [new("sicherung", 5, 5, 1.25f, Gruppe: "a"), new("sicherung", 7, 7, 1.25f, Gruppe: "a"), new("sicherung", 19, 19, 1.25f, Gruppe: "b")],
        }, W);
        Laufen(l, 3, 1);
        Assert.Equal([false, false], l.SperreOffen);
        Assert.InRange(l.X, 7.6f, 7.8f);
        l.X = 0;
        while (!l.Gegner[0].Aus)
        {
            l.Schritt(new(0, false, false, true, false, false));
        }
        Assert.Equal([false, false], l.SperreOffen);
        Laufen(l, 3, schiessen: true);
        Assert.Equal([true, false], l.SperreOffen);
        Assert.Equal((0, 0), (l.Abgeschaltet, l.Treffer));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void MorscheWand_BrichtNurDieSchrotflinte(int waffe, bool bricht)
    {
        var l = new Lauf(Leer with { Sperren = [new("wand", 3, 4, 0, 3)] }, W, alleWaffen: true) { WaffeNr = waffe };
        Laufen(l, 5, schiessen: true);
        Assert.Equal(bricht, l.SperreOffen[0]);
    }

    [Fact]
    public void WaffeAufheben_HatManGleichInDerHand_UndKannZurueckwechseln()
    {
        var l = new Lauf(Leer with { Waffen = [0], Dinge = [new("waffe", 2, 0, Nr: 2)] }, W);
        Laufen(l, 1, 1);
        Assert.Equal((2, 2), (l.WaffeNr, l.WaffenAnzahl));
        l.Schritt(new(0, false, false, false, false, true));
        Assert.Equal(0, l.WaffeNr);
    }

    // ---------- Steuerung ----------

    /// <summary>Tasten und Knoepfe ab Werk, mit den Aenderungen dieses Spiels.</summary>
    private static IEnumerable<string> AbWerk(string aufgabe) => ArkadeBelegung.Aufgaben.Where(a => a.Id == aufgabe)
        .SelectMany(a => a.Tasten.Select(t => "Taste " + t).Append(Steuerung.Knoepfe.TryGetValue(aufgabe, out var k) || (k = a.Knopf).Length > 0 ? "Knopf " + k : ""));

    /// <summary>Weisung ARK-4: in jeder Lage hat jede Taste nur eine Aufgabe.</summary>
    [Fact]
    public void Tasten_HabenJeLageNurEineAufgabe()
    {
        Assert.Empty(Steuerung.Doppelt(AbWerk));
        Assert.Contains("Taste F", AbWerk(ArkadeBelegung.Handeln));
        // Gegenproben: F zusaetzlich aufs Schießen, und der Knopf, den das Spiel fuer die Aktion umlegt, bliebe sonst doppelt
        var f = Steuerung.Doppelt(a => a == ArkadeBelegung.Schiessen ? AbWerk(a).Append("Taste F") : AbWerk(a));
        Assert.Equal(["am Boden vor Pult, Kiste oder Schalter, Taste F: schießen und einschalten", "sonst am Boden, Taste F: schießen und rutschen", "in der Luft, Taste F: schießen und stampfen"], f);
        Assert.Equal(3, Steuerung.Doppelt(a => a == ArkadeBelegung.Handeln ? ["Knopf A"] : AbWerk(a)).Count);
    }

    /// <summary>Die Aktion tut in jeder Lage genau das eine, das <see cref="Steuerung.Lagen"/> nennt.</summary>
    [Theory]
    [InlineData(0, false, Was.Pult)]
    [InlineData(20, false, Was.Rutschen)]
    [InlineData(0, true, Was.Stampfen)]
    [InlineData(20, true, Was.Stampfen)]
    public void Aktion_TutJeLageGenauEines(float x, bool luft, Was was)
    {
        var l = new Lauf(Bewegt with { Dinge = [new("pult", 0, 0)] }, W) { X = x - 1.2f };
        Laufen(l, 0.15f, 1);
        Laufen(l, luft ? 0.1f : 0, 1, springen: true);
        Assert.Equal(!luft, l.AmBoden);
        l.Schritt(new(1, false, false, false, true, false));
        Assert.Equal([was], l.Ereignisse.Select(e => e.Was).Where(w => w is Was.Pult or Was.Rutschen or Was.Stampfen));
        Assert.Equal((was == Was.Rutschen, was == Was.Stampfen), (l.Rutscht, l.Stampft));
    }

    /// <summary>
    /// Nico 24.12.2026: Steuerungshinweise stehen auf Tafeln in der Spielwelt, nie eingeblendet. Darum hat alles, was auf die Aktion wartet, seine
    /// Tafel daneben, und kein Spruch nennt eine Taste.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Tafeln_StattEinblendungen(int abschnitt)
    {
        var level = abschnitt == 1 ? Probe : Zweiter;
        Assert.All(level.Dinge.Where(d => d.Art is "pult" or "schalter" or "ping" or "truhe"), d =>
            Assert.Contains(level.Schilder, s => s.Nach == "" && Math.Abs(s.X - d.X) < 4.5f && Math.Abs(s.Y - d.Y) < 1 && s.Zeilen.Any(z => z.Tasten?.Contains(ArkadeBelegung.Handeln) == true)));
        string[] namen = ["Leertaste", "Esc", "Maustaste", "Mausrad", "Stick", "Start", .. ArkadeBelegung.Aufgaben.SelectMany(a => a.Tasten.Append(a.Knopf))];
        Assert.All(level.Sprueche.Select(s => s.Text).Append(level.Name), t => Assert.False(ArkadeBelegung.NenntTaste(t, namen), t));
        // Tafeln verdecken einander nicht
        Assert.All(level.Schilder.SelectMany(a => level.Schilder.Where(b => a.X < b.X && Math.Abs(a.Y - b.Y) < 3).Select(b => (a, b))), p =>
            Assert.True(p.b.X - p.a.X >= (p.a.Breite + p.b.Breite) / 2, $"{p.a.X} und {p.b.X}"));
        // wo man rutschen oder stampfen muss, steht nichts, das die Aktion wegnimmt
        Assert.All(level.Sperren.Where(s => s.Art == "boden" || (s.Art == "balken" && s.Unten is >= 0.9f and < 1.5f)), s =>
            Assert.DoesNotContain(level.Dinge, d => d.Art is "pult" or "schalter" or "ping" or "truhe" && d.X > s.Von - 4 && d.X < s.Bis + 1.5f));
    }

    // ---------- ganze Durchlaeufe ----------

    /// <summary>
    /// Gespeicherte Eingaben (von der Suche gefunden) erreichen den Hauptschalter ohne einen Treffer: Abschnitt 1 nur mit der Handpistole, auch
    /// ganz ohne Schießen und ohne Ping (Nico 24.12.2026), Abschnitt 2 mit den Waffen, die dort liegen.
    /// </summary>
    [Theory]
    [InlineData("mit_ping", false, 0)]
    [InlineData("ohne_ping", true, 0)]
    [InlineData("ohne_schiessen", true, 0, false)]
    [InlineData("abschnitt2_mit_ping", false, 2)]
    [InlineData("abschnitt2_ohne_ping", true, 2)]
    public void GespeicherterLauf_SchafftEsOhneTreffer(string datei, bool ohnePing, int waffe, bool schiessen = true)
    {
        var l = new Lauf(waffe == 0 ? Probe : Zweiter, W) { OhnePing = ohnePing };
        foreach (var g in ArkadeNeustartSuche.Lesen(File.ReadAllText(Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "arkade_neustart", datei + ".txt"))))
        {
            ArkadeNeustartSuche.Spielen(l, g, schiessen);
            Assert.True(schiessen || l.Schuesse.All(s => !s.Eigen));
        }
        Assert.True(l.Geschafft, $"stehen geblieben bei x {l.X}");
        Assert.Equal((0, 0, waffe), (l.Treffer, l.Stuerze, l.WaffeNr));
        Assert.Equal(!ohnePing, l.PingDa);
    }

    /// <summary>Gegenproben: ein zu breiter Abgrund und ein Feuer, dem man nicht ausweichen kann, werden nicht als schaffbar gemeldet.</summary>
    [Theory]
    [InlineData(false, 44, 61)]
    [InlineData(true, 130, 160)]
    public void Suche_FindetInUnmoeglichenLevelnKeinenWeg(bool feuer, float von, float bis)
    {
        var level = feuer ? Probe : Probe with { Boeden = [.. Probe.Boeden.Select(b => b.Von == 47.5f ? b with { Von = 62 } : b)] };
        var werte = feuer ? W with { SchussRadius = 4, KrabblerLeben = 999, AugeLeben = 999 } : W;
        Assert.Null(ArkadeNeustartSuche.Suchen(new Lauf(level, werte) { OhnePing = true }, 40, 60, out var weit));
        Assert.InRange(weit, von, bis);
    }

    /// <summary>Ab dem zweiten Abschnitt braucht man das Schießen (Nico 24.12.2026): ohne ist am ersten Tor Schluss, mit Schießen nicht.</summary>
    [Theory]
    [InlineData(false, 65, 66.1f)]
    [InlineData(true, 72, 400)]
    public void Abschnitt2_OhneSchiessenIstAmErstenTorSchluss(bool schiessen, float von, float bis)
    {
        ArkadeNeustartSuche.Suchen(new Lauf(Zweiter, W), 40, 14, out var weit, schiessen);
        Assert.InRange(weit, von, bis);
    }

    /// <summary>Der Nebenweg mit Karte und Truhe ueber dem Gang: von der Platte am Ausgang zurueck nach links hinauf.</summary>
    [Fact]
    public void Abschnitt2_KarteUndTruhe_SindErreichbar()
    {
        var l = new Lauf(Zweiter with { Gegner = [] }, W) { X = 193.5f, Y = -2.6f };
        Laufen(l, 0.1f);
        Laufen(l, 0.3f, -1, springen: true);
        Laufen(l, 0.02f, -1);
        Laufen(l, 0.3f, -1, springen: true);
        Laufen(l, 1, -1);
        Assert.Equal((0f, 1), (l.Y, l.Karten));
        Assert.InRange(l.X, 180, 187);
    }

    /// <summary>Alle Karten, Zellen und Truhen liegen dort, wo man mit dem Doppelsprung hinkommt.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void AllesLiegtInReichweite(int abschnitt)
    {
        var level = abschnitt == 1 ? Probe : Zweiter;
        float Unter(float x) => level.Boeden.Where(b => x > b.Von - 5 && x < b.Bis + 5).Select(b => b.Y)
            .Concat(level.Platten.Where(p => Math.Abs(p.X - x) < (p.Breite / 2) + 3).Select(p => p.Y))
            .Concat(level.Sperren.Where(s => s.Art == "balken" && s.Oben < 1 && s.Von - 3 < x && s.Bis + 3 > x).Select(s => s.Oben))
            .Concat(level.Luefter.Where(l => Math.Abs(l.X - x) < 6).Select(l => l.Y + l.Hoehe)).Max();
        var l = new Lauf(level, W);
        Assert.All(l.ZellenOrte.Concat(level.Dinge.Select(d => (d.X, d.Y))), o => Assert.True(o.Item2 < Unter(o.Item1) + 5, $"{o}"));
    }
}
