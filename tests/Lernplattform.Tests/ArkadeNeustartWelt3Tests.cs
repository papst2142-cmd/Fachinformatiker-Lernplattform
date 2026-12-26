using Lernplattform.GodotSpiel.Arkade.Jumprun;

namespace Lernplattform.Tests;

/// <summary>Weisung ARK-11, Automatenspiel „Neustart“: Bausteine der dritten Welt und des Finales. Zu jedem Beleg gehoert eine Gegenprobe.</summary>
public sealed class ArkadeNeustartWelt3Tests
{
    private static readonly string Ordner = Path.Combine(Pfade.Wurzel, "arkade", "arkade_neustart");
    private static readonly Werte W = Werte.Lesen(File.ReadAllText(Path.Combine(Ordner, "werte.json")));
    private static readonly Level Leer = new() { Name = "Test", StartX = 0, StartY = 0, Abgrund = -7, Boeden = [new(-50, 200, 0)] };
    private const int Pistole = 0, Schrotflinte = 1, Maschinengewehr = 2;

    private static List<Was> Laufen(Lauf l, float sekunden, float x = 0, bool schiessen = false)
    {
        List<Was> alles = [];
        for (var i = 0; i < (int)MathF.Round(sekunden * Lauf.Takt); i++)
        {
            l.Schritt(new(x, false, false, schiessen, false, false));
            alles.AddRange(l.Ereignisse.Select(e => e.Was));
        }
        return alles;
    }

    // ---------- Dampf ----------

    /// <summary>Er zischt, bevor er kommt, trifft nur im Strahl, und in der Pause kommt man im Laufen hindurch.</summary>
    [Fact]
    public void Dampf_KuendigtSichAn_UndLaesstSichDurchlaufen()
    {
        var d = new Dampf(4, 0, 3.6f, 3, 1.1f);
        Assert.All(Enumerable.Range(1, 900).Select(i => i / 100f).Where(z => d.Heiss(z) && !d.Heiss(z - 0.01f)), z => Assert.True(d.Warnt(z - 0.05f), $"{z}"));
        Assert.True(3 - 1.1f > 2 * (Dampf.Halb + Lauf.Halb) / W.LaufTempo);
        var level = Leer with { Daempfe = [d] };
        var drin = new Lauf(level, W) { X = 4 };
        Assert.Contains(Was.Dampf, Laufen(drin, 3));
        Assert.True(drin.Treffer > 0);
        var daneben = new Lauf(level, W) { X = 4 - Dampf.Halb - Lauf.Halb - 0.05f };
        Laufen(daneben, 9);
        var darueber = new Lauf(level with { Platten = [new(4, 3.7f, 3)] }, W) { X = 4, Y = 3.7f };
        Laufen(darueber, 9);
        Assert.Equal((0, 0), (daneben.Treffer, darueber.Treffer));
        var durch = new Lauf(level, W) { X = 1 };
        Laufen(durch, 1.2f);
        Laufen(durch, 1.2f, 1);
        Assert.Equal((0, true), (durch.Treffer, durch.X > 5));
    }

    // ---------- Stoersignal ----------

    /// <summary>Im Stoersignal faengt Ping nichts ab, davor und danach schon; endet es mit einem Pult, ist er sofort wieder voll da und bleibt es.</summary>
    [Fact]
    public void Stoersignal_NimmtPingDenSchild()
    {
        var level = Leer with { Ping = true, Stoerungen = [new(10, 20, "pult1")], Dinge = [new("pult", 15, 0)] };
        var l = new Lauf(level, W) { X = 5 };
        Laufen(l, 0.1f);
        Assert.Equal((false, l.PingMax), (l.PingGestoert, (int)l.PingLadung));
        l.X = 15;
        Assert.Contains(Was.PingGestoert, Laufen(l, 6));
        Assert.Equal((true, 0f), (l.PingGestoert, l.PingLadung));
        l.X = 25;
        Assert.Contains(Was.PingFrei, Laufen(l, 0.1f));
        Assert.Equal(l.PingMax, (int)l.PingLadung);
        l.X = 15;
        Laufen(l, 0.1f);
        Assert.True(l.PingGestoert);
        l.Schritt(new(0, false, false, false, true, false));
        Laufen(l, 0.1f);
        Assert.Equal((false, l.PingMax), (l.PingGestoert, (int)l.PingLadung));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Stoersignal_SchussTrifftDieFigur(bool gestoert)
    {
        var l = new Lauf(Leer with { Ping = true, Gegner = [new("krabbler", 8, 8.1f, 0)], Stoerungen = gestoert ? [new(-5, 5)] : [] }, W);
        Laufen(l, 4);
        Assert.Equal(gestoert, l.Treffer > 0);
    }

    // ---------- Wachkoloss ----------

    private static Lauf Kampf(int waffe, float x = 12) => new(Leer with
    {
        Boeden = [new(-1, 41, 0)],
        Sperren = [new("balken", -1, 0, 0, 20), new("schott", 40, 41, 0, 20, "riese")],
        Waffen = [0, 1, 2],
        Stampfen = true,
        Gegner = [new("koloss", 0, 40, 0, Salve: 2)],
    }, W with { Unverwundbar = 0, Herzen = 9999 })
    { X = x, WaffeNr = waffe };

    private static void Bis(Lauf l, Koloss was, bool schiessen = false)
    {
        for (var i = 0; l.Gegner[0].Macht != was; i++)
        {
            Assert.True(i < 40 * Lauf.Takt, $"nie {was}, haengt bei {l.Gegner[0].Macht}");
            var hin = Math.Sign(l.Gegner[0].X - l.X);
            l.Schritt(new(schiessen && l.Blick != hin ? 0.25f * hin : 0, false, false, schiessen, false, false));
        }
    }

    private static List<Was> Drauf(Lauf l, bool stampfen)
    {
        (l.X, l.Y, l.Vy, l.AmBoden) = (l.Gegner[0].X, l.Gegner[0].Oben + 0.6f, -1, false);
        List<Was> alles = [];
        for (var i = 0; i < 0.4f * Lauf.Takt; i++)
        {
            l.Schritt(new(0, false, false, false, stampfen && i > 0, false));
            alles.AddRange(l.Ereignisse.Select(e => e.Was));
        }
        return alles;
    }

    /// <summary>Ohne Gegenwehr immer dasselbe: gehen, Bein heben, stampfen; er kniet nie von selbst. Das Heben ist lang genug, um zu springen.</summary>
    [Fact]
    public void Koloss_HatEinenFestenAblauf()
    {
        var l = Kampf(Pistole);
        List<Koloss> folge = [];
        while (folge.Count < 7)
        {
            l.Schritt(default);
            if (folge.Count == 0 || folge[^1] != l.Gegner[0].Macht)
            {
                folge.Add(l.Gegner[0].Macht);
            }
        }
        Assert.Equal([Koloss.Erwacht, Koloss.Geht, Koloss.Hebt, Koloss.Geht, Koloss.Hebt, Koloss.Geht, Koloss.Hebt], folge);
    }

    /// <summary>Nur das Maschinengewehr legt seine Beine lahm.</summary>
    [Theory]
    [InlineData(Pistole, false)]
    [InlineData(Schrotflinte, false)]
    [InlineData(Maschinengewehr, true)]
    public void Koloss_KnietNurVorDemMaschinengewehr(int waffe, bool geht)
    {
        var l = Kampf(waffe);
        Bis(l, Koloss.Geht);
        var gesehen = new List<Was>();
        for (var i = 0; i < 20 * Lauf.Takt && !gesehen.Contains(Was.KolossKniet); i++)
        {
            var hin = Math.Sign(l.Gegner[0].X - l.X);
            l.Schritt(new(l.Blick != hin ? 0.25f * hin : 0, false, false, true, false, false));
            gesehen.AddRange(l.Ereignisse.Select(e => e.Was));
        }
        Assert.Equal((geht, geht), (gesehen.Contains(Was.KolossKniet), gesehen.Contains(Was.BeinTreffer)));
        Assert.Equal(!geht, gesehen.Contains(Was.Abprall) && l.Gegner[0].Beine == W.KolossBeine);
    }

    /// <summary>Nur ein Stampfer auf die Kanzel, waehrend er kniet, trifft; ein Sprung prallt ab. Nach dem dritten Mal ist er aus und das Tor offen.</summary>
    [Fact]
    public void Koloss_DreiStampferAufDieKanzel()
    {
        var l = Kampf(Maschinengewehr);
        for (var n = 1; n <= 3; n++)
        {
            Bis(l, Koloss.Geht);
            Assert.DoesNotContain(Was.RieseTreffer, Drauf(l, true));
            l.X = l.Gegner[0].X > 20 ? l.Gegner[0].X - 8 : l.Gegner[0].X + 8;
            Bis(l, Koloss.Kniet, true);
            Assert.True(l.Gegner[0].Oben - l.Gegner[0].Y < 4, "kniend mit einem Doppelsprung nicht zu erreichen");
            Assert.DoesNotContain(Was.RieseTreffer, Drauf(l, false));
            Assert.False(l.SperreOffen[1]);
            Assert.Contains(Was.RieseTreffer, Drauf(l, true));
            Assert.Equal(W.RieseLeben - n, l.Gegner[0].Leben);
            l.X = l.Gegner[0].X > 20 ? l.Gegner[0].X - 8 : l.Gegner[0].X + 8;
        }
        Assert.True(l.Gegner[0].Aus && l.SperreOffen[1]);
    }

    /// <summary>Die Stoßwelle laeuft nach beiden Seiten; wer stehen bleibt, verliert ein Herz, wer in der Luft ist, nicht.</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(1.2f, false)]
    public void Koloss_Stosswelle_KannManUeberspringen(float hoch, bool trifft)
    {
        var l = Kampf(Pistole);
        Bis(l, Koloss.Hebt);
        Bis(l, Koloss.Geht);
        Assert.Equal([-1, 1], l.Wellen.Select(w => w.Richtung).Order());
        l.Schuesse.Clear();
        var getroffen = false;
        for (var i = 0; i < Lauf.Takt && !getroffen; i++)
        {
            var w = l.Wellen.Find(w => w.Richtung == -1);
            if (w is null)
            {
                break;
            }
            (l.X, l.Y, l.Vy) = (l.Gegner[0].X - 9, hoch, 0);
            l.Schritt(default);
            getroffen |= l.Ereignisse.Any(e => e.Was == Was.Getroffen) && Math.Abs(w.X - l.X) < 1;
        }
        Assert.Equal(trifft, getroffen);
    }

    // ---------- NULL ----------

    private static readonly Level Finale = Texte.Lesen(File.ReadAllText(Path.Combine(Ordner, "texte.json"))).Einsetzen("Finale", Level.Lesen(File.ReadAllText(Path.Combine(Ordner, "level", "Finale.json"))));

    private static Lauf Kernraum(int raus)
    {
        var l = new Lauf(Finale, W with { Unverwundbar = 0, Herzen = 99 }) { X = 50, Y = 0 };
        foreach (var g in l.Gegner.Where(g => g.IstSicherung).Take(raus))
        {
            g.Aus = true;
        }
        return l;
    }

    /// <summary>Seine drei Sicherungen: eine schießt man heraus, eine zieht man, eine zertritt man. Jede fuellt die Herzen, die dritte schaltet ihn aus und oeffnet das Tor.</summary>
    [Fact]
    public void Null_DreiSicherungen_DreiWege()
    {
        var l = Kernraum(0);
        var (erste, zweite, dritte) = (l.Gegner.Find(g => g is { IstSicherung: true, Angabe.Weg: "" })!, l.Gegner.Find(g => g.Angabe.Weg == "ziehen")!, l.Gegner.Find(g => g.Angabe.Weg == "stampfen")!);
        l.Herzen = 1;
        (l.X, l.Y, l.WaffeNr) = (51, 3.6f, Maschinengewehr);
        Laufen(l, 9, 0.01f, schiessen: true);
        Assert.Equal((true, false, false), (erste.Aus, zweite.Aus, dritte.Aus));
        Assert.True(l.Herzen > 1);
        // Schuesse helfen bei den anderen beiden nicht
        (l.X, l.Y) = (69, 6.3f);
        Laufen(l, 3, -0.01f, schiessen: true);
        Assert.False(zweite.Aus);
        (l.X, l.Y) = (zweite.X, 6.3f);
        Laufen(l, 0.1f);
        Assert.True(zweite.Aus);
        (l.X, l.Y, l.Vy, l.AmBoden) = (dritte.X, dritte.Oben + 0.3f, -3, false);
        Laufen(l, 0.2f);
        Assert.False(dritte.Aus);
        (l.X, l.Y, l.Vy, l.AmBoden) = (dritte.X, dritte.Oben + 0.6f, -1, false);
        for (var i = 0; i < 40; i++)
        {
            l.Schritt(new(0, false, false, false, i > 0, false));
        }
        Assert.True(dritte.Aus && l.Gegner.Find(g => g.IstNull)!.Aus && l.SperreOffen[^2]);
    }

    /// <summary>Der Arm greift erst nach der ersten Sicherung an, kuendigt sich an, und solange er feststeckt, traegt er die Figur.</summary>
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void Null_ArmKommtNachDerErstenSicherung(int raus, bool kommt)
    {
        var l = Kernraum(raus);
        var gesehen = new List<Was>();
        for (var i = 0; i < 12 * Lauf.Takt && !l.ArmLiegt; i++)
        {
            l.Schritt(default);
            gesehen.AddRange(l.Ereignisse.Select(e => e.Was));
        }
        Assert.Equal((kommt, kommt), (gesehen.Contains(Was.ArmZielt), l.ArmLiegt));
        if (!kommt)
        {
            return;
        }
        (l.X, l.Y, l.Vy, l.AmBoden) = (l.Arm.X, l.Arm.Y + Lauf.ArmHoch + 0.3f, 0, false);
        Laufen(l, 0.4f);
        Assert.Equal((true, l.Arm.Y + Lauf.ArmHoch), (l.AmBoden, l.Y), (a, b) => a.Item1 == b.Item1 && Math.Abs(a.Item2 - b.Item2) < 0.01f);
        Laufen(l, W.ArmSteckt + 1);
        Assert.Equal((false, 0f), (l.ArmLiegt, MathF.Round(l.Y, 2)));
    }

    /// <summary>Der Arm schlaegt nie durch eine Plattform: wer darunter steht, sieht ihn neben ihrem naeheren Rand aufschlagen. Wer frei steht, wird genau getroffen (Gegenprobe).</summary>
    [Fact]
    public void Null_ArmSchlaegtNebenDerPlattformAuf()
    {
        var unterPlatten = 0;
        for (var x = 47f; x <= 73; x += 0.5f)
        {
            var l = Kernraum(1);
            l.X = x;
            for (var i = 0; i < 12 * Lauf.Takt && l.Arm.Tut != Greifarm.Zielt; i++)
            {
                l.Schritt(default);
            }
            Assert.True(l.Arm.Tut == Greifarm.Zielt, $"kein Arm bei {x}");
            Assert.DoesNotContain(l.Level.Platten, p => p.Y > 0.1f && Math.Abs(l.Arm.X - p.X) < (p.Breite / 2) + Lauf.ArmHalb);
            var drunter = l.Level.Platten.Any(p => Math.Abs(l.X - p.X) < p.Breite / 2);
            unterPlatten += drunter ? 1 : 0;
            if (!l.Level.Platten.Any(p => Math.Abs(l.X - p.X) < (p.Breite / 2) + Lauf.ArmHalb + 0.2f))
            {
                Assert.Equal(l.X, l.Arm.X, 1);
            }
        }
        Assert.True(unterPlatten > 5);
    }

    /// <summary>Ohne den Arm kommt man nicht auf die rechte Platte, mit ihm schon: dafuer schlaegt er zu.</summary>
    [Fact]
    public void Null_RechtePlatte_NurUeberDenArm()
    {
        var platte = Finale.Platten[^1];
        // Doppelsprung vom Boden 4,6 m, vom festgefahrenen Arm 2,3 m hoeher
        Assert.InRange(platte.Y, 4.7f, 4 + Lauf.ArmHoch);
    }
}
