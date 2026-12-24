using Lernplattform.GodotSpiel.Arkade.Jumprun;

namespace Lernplattform.Tests;

/// <summary>Weisung ARK-1, Automatenspiel „Neustart“: Sprungwerte des Konzepts, Schuesse, Ping, Herzen und ganze Durchlaeufe mit Gegenproben.</summary>
public sealed class ArkadeNeustartTests
{
    private static readonly string Ordner = Path.Combine(Pfade.Wurzel, "arkade", "arkade_neustart");
    private static readonly Werte W = Werte.Lesen(File.ReadAllText(Path.Combine(Ordner, "werte.json")));
    private static readonly Level Probe = Level.Lesen(File.ReadAllText(Path.Combine(Ordner, "level", "probe.json")));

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

    // ---------- ganze Durchlaeufe ----------

    /// <summary>Gespeicherte Eingaben (von der Suche gefunden) erreichen den Hauptschalter nur mit der Handpistole und ohne einen Treffer.</summary>
    [Theory]
    [InlineData("mit_ping", false)]
    [InlineData("ohne_ping", true)]
    public void ProbeLevel_GespeicherterLauf_SchafftEsOhneTreffer(string datei, bool ohnePing)
    {
        var l = new Lauf(Probe, W) { OhnePing = ohnePing };
        foreach (var g in ArkadeNeustartSuche.Lesen(File.ReadAllText(Path.Combine(Pfade.Wurzel, "tests", "Lernplattform.Tests", "Testdaten", "arkade_neustart", datei + ".txt"))))
        {
            ArkadeNeustartSuche.Spielen(l, g);
        }
        Assert.True(l.Geschafft, $"stehen geblieben bei x {l.X}");
        Assert.Equal((0, 0, 0), (l.Treffer, l.Stuerze, l.WaffeNr));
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

    /// <summary>Alle Karten, Zellen und Truhen des Probe-Levels liegen dort, wo man mit dem Doppelsprung hinkommt.</summary>
    [Fact]
    public void ProbeLevel_AllesLiegtInReichweite()
    {
        float Unter(float x) => Probe.Boeden.Where(b => x > b.Von - 5 && x < b.Bis + 5).Select(b => b.Y)
            .Concat(Probe.Platten.Where(p => Math.Abs(p.X - x) < (p.Breite / 2) + 3).Select(p => p.Y))
            .Concat(Probe.Luefter.Where(l => Math.Abs(l.X - x) < 6).Select(l => l.Y + l.Hoehe)).Max();
        var l = new Lauf(Probe, W);
        Assert.All(l.ZellenOrte.Concat(Probe.Dinge.Select(d => (d.X, d.Y))), o => Assert.True(o.Item2 < Unter(o.Item1) + 5, $"{o}"));
    }
}
