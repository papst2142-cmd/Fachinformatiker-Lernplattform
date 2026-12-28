using Lernplattform.GodotSpiel.Arkade.Jumprun;

namespace Lernplattform.Tests;

/// <summary>Weisung ARK-89, Automatenspiel „Neustart“: Bausteine der vierten Welt (Huelle) und der fuenften (Gedanken von NULL). Zu jedem Beleg gehoert eine Gegenprobe.</summary>
public sealed class ArkadeNeustartWelt4Tests
{
    private static readonly string Ordner = Path.Combine(Pfade.Wurzel, "arkade", "arkade_neustart");
    private static readonly Werte W = Werte.Lesen(File.ReadAllText(Path.Combine(Ordner, "werte.json")));
    private static readonly Level Leer = new() { Name = "Test", StartX = 0, StartY = 0, Abgrund = -7, Boeden = [new(-50, 200, 0)] };

    private static List<Was> Laufen(Lauf l, float sekunden, float x = 0, bool springen = false, bool schiessen = false, float? ziel = null)
    {
        List<Was> alles = [];
        for (var i = 0; i < (int)MathF.Round(sekunden * Lauf.Takt); i++)
        {
            l.Schritt(new(x, false, springen, schiessen, false, false, ziel));
            alles.AddRange(l.Ereignisse.Select(e => e.Was));
        }
        return alles;
    }

    // ---------- Kleine Schwerkraft ----------

    /// <summary>Halbe Schwere: doppelt so hoch und doppelt so lange in der Luft; ohne Angabe bleibt der Sprung wie immer.</summary>
    [Fact]
    public void Schwere_SpringtHoeherUndLaenger()
    {
        var (hoch1, lang1) = Sprung(Leer);
        var (hoch2, lang2) = Sprung(Leer with { Schwere = 0.5f });
        Assert.Equal(W.SprungHoehe, hoch1, 0.05f);
        Assert.Equal(2, hoch2 / hoch1, 0.05f);
        Assert.Equal(2, lang2 / lang1, 0.05f);

        static (float Hoch, float Lang) Sprung(Level level)
        {
            var l = new Lauf(level, W);
            Laufen(l, 0.1f);
            var (hoch, schritte) = (0f, 0);
            do
            {
                l.Schritt(new(0, false, true, false, false, false));
                hoch = Math.Max(hoch, l.Y);
                schritte++;
            }
            while (!l.AmBoden);
            return (hoch, schritte);
        }
    }

    // ---------- Sonnensturm ----------

    private static readonly Sturm Feld = new(0, 40, 0, 6, 8, 7);

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Sturm_TrifftNurOhneSchatten(bool tafel, bool trifft)
    {
        var l = new Lauf(Leer with { Stuerme = [Feld], Platten = tafel ? [new(20, 3, 4, "solar")] : [] }, W) { X = 20 };
        Assert.Contains(Was.Sonnensturm, Laufen(l, 7));
        Assert.Equal(trifft, l.Treffer > 0);
    }

    /// <summary>Auf der Tafel steht man im Licht, darunter nicht; vor dem Sturm ist das Feld frei, und er ist hinueber, bevor der naechste kommt.</summary>
    [Fact]
    public void Sturm_ZiehtHinueber_UndSchontNurDarunter()
    {
        var oben = new Lauf(Leer with { Stuerme = [Feld], Platten = [new(20, 3, 4, "solar")] }, W) { X = 20, Y = 3 };
        Laufen(oben, 7);
        Assert.True(oben.Treffer > 0);
        Assert.Null(Feld.Bahn(6.9f));
        Assert.Equal((8f, 14f), Feld.Bahn(14 / 8f));
        Assert.True(Feld.Warnt(6.5f));
        Assert.False(Feld.Warnt(1));
    }

    /// <summary>Jeder Takt meldet sich genau einmal, auch wo Zeit und Takt in der letzten Stelle nicht aufgehen (sonst bliebe eine Warnung oder ein Einschlag aus).</summary>
    [Theory]
    [InlineData(2.9f)]
    [InlineData(3)]
    [InlineData(4.1f)]
    [InlineData(7)]
    public void Takte_KeinerBleibtAus(float takt)
    {
        var l = new Lauf(Leer with { Meteore = [new(10, 0, takt)], Daempfe = [new(-10, 0, 3, takt, 1)], Stuerme = [new(5, 6, 0, 1, 8, takt)] }, W);
        var was = Laufen(l, (takt * 40) + 0.5f);
        Assert.Equal((40, 40, 40), (was.Count(w => w == Was.Meteor), was.Count(w => w == Was.Dampf), was.Count(w => w == Was.Sonnensturm)));
    }

    // ---------- Funkstrahl ----------

    [Fact]
    public void Funkstrahl_TraegtNurImTakt()
    {
        var f = new Luefter(0, 0, 8, 1.2f, 7, Takt: 4, An: 2, Art: "funk");
        var l = new Lauf(Leer with { Luefter = [f] }, W);
        Laufen(l, 1.5f);
        Assert.True(l.Y > 4, $"{l.Y}");
        Laufen(l, 2.2f);
        Assert.Equal(0, l.Y);
        Assert.True(f.Warnt(1.8f) && f.Warnt(3.8f) && !f.Warnt(1));
        var immer = new Lauf(Leer with { Luefter = [f with { Takt = 0 }] }, W);
        Laufen(immer, 3.7f);
        Assert.True(immer.Y > 4);
    }

    // ---------- Meteore ----------

    [Theory]
    [InlineData(20, 0, true)]
    [InlineData(20 + Meteor.Radius + Lauf.Halb + 0.05f, 0, false)]
    [InlineData(20, 3, false)]
    public void Meteor_TrifftImKreis_NichtUnterDemDach(float x, float aufschlag, bool trifft)
    {
        var m = new Meteor(20, aufschlag, 3);
        var l = new Lauf(Leer with { Meteore = [m], Platten = aufschlag > 0 ? [new(20, aufschlag, 5, "dach")] : [] }, W) { X = x };
        var was = Laufen(l, 7);
        Assert.Equal(2, was.Count(e => e == Was.Meteor));
        Assert.Equal(trifft, l.Treffer > 0);
        Assert.Equal(0, m.Naht(1));
        Assert.InRange(m.Naht(2.9f), 0.9f, 1);
    }

    // ---------- Schienenwagen ----------

    /// <summary>Er faehrt erst, wenn man draufsteht, nimmt einen mit und steht nach einem Absturz wieder am Anfang.</summary>
    [Fact]
    public void Wagen_WartetFaehrtUndKehrtZurueck()
    {
        var level = Leer with { Boeden = [new(-20, 2, 0), new(70, 90, 0)], Bahnen = [new(5, 0, 5, 60, 0, 10, Nach: "auf", Art: "wagen")] };
        var l = new Lauf(level, W);
        Laufen(l, 3);
        Assert.Equal(5, l.BahnOrt(0).X);
        l.X = 5;
        Assert.Contains(Was.WagenAb, Laufen(l, 5));
        Assert.Equal((l.BahnOrt(0).X, 0f), (l.X, l.Y));
        Assert.Equal(35, l.X, 0.5f);
        l.X = 50;
        Laufen(l, 1.5f);
        Assert.Equal((1, 5f), (l.Stuerze, l.BahnOrt(0).X));
        Laufen(l, 2);
        Assert.Equal(5, l.BahnOrt(0).X);
    }

    // ---------- Haftlaeufer ----------

    private static Lauf Haft(bool schiesst = false, float x = -20) => new(Leer with { Platten = [new(10, 4, 6)], Gegner = [new("haftlaeufer", 7, 13, 4, Schiesst: schiesst)] }, W) { X = x };

    [Fact]
    public void Haftlaeufer_LaeuftObenUndUnten()
    {
        var l = Haft();
        var g = l.Gegner[0];
        HashSet<(bool, float)> war = [];
        for (var i = 0; i < 12 * Lauf.Takt; i++)
        {
            l.Schritt(default);
            war.Add((g.Kopfunter, g.Y));
            Assert.InRange(g.X, 7, 13);
        }
        Assert.Equal([(false, 4f), (true, 4 - Umriss.PlatteUnten)], war.Order());
    }

    /// <summary>Kopfueber laesst er einen Schuss auf den fallen, der unter ihm steht; oben nicht, und wer nicht schiesst, nie.</summary>
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Haftlaeufer_SchiesstNurKopfueberNachUnten(bool schiesst, bool trifft)
    {
        var l = Haft(schiesst, 10);
        for (var i = 0; i < 12 * Lauf.Takt; i++)
        {
            l.Schritt(default);
            if (l.Ereignisse.Any(e => e.Was == Was.GegnerSchuss))
            {
                Assert.True(l.Gegner[0].Kopfunter);
                Assert.True(l.Schuesse[^1].Vy < 0);
            }
        }
        Assert.Equal(trifft, l.Treffer > 0);
    }

    [Fact]
    public void Haftlaeufer_KopfsprungNurVonOben()
    {
        var l = Haft();
        var g = l.Gegner[0];
        (l.X, l.Y, l.Vy) = (g.X, 6, -1);
        Assert.Contains(Was.Kopfsprung, Laufen(l, 0.5f));
        Assert.True(g.Aus);
        var unten = Haft();
        while (!unten.Gegner[0].Kopfunter)
        {
            unten.Schritt(default);
        }
        (unten.X, unten.Y) = (unten.Gegner[0].X, 1.8f);
        Laufen(unten, 0.1f);
        Assert.Equal((1, false), (unten.Treffer, unten.Gegner[0].Aus));
    }

    // ---------- Greifer ----------

    private static Lauf Werft() => new(Leer with
    {
        Boeden = [new(-1, 41, 0)],
        Sperren = [new("schott", 40, 41, 0, 20, "riese")],
        Waffen = [2],
        Gegner = [new("greifer", 0, 40, 0)],
    }, W with { Unverwundbar = 0, Herzen = 9999 })
    { X = 12 };

    /// <summary>Er wandert mit, haelt still, schnappt zu: wer stehen bleibt, wird getroffen, wer im letzten Augenblick losgeht, nicht.</summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Greifer_SchnapptDorthinWoManStand(bool weg, bool trifft)
    {
        var l = Werft();
        Bis(l, () => l.Arm.Tut == Greifarm.Zielt && l.Arm.Noch < 0.44f);
        Assert.Equal(12, l.Arm.X, 0.3f);
        Laufen(l, 0.7f, weg ? 1 : 0);
        Assert.Equal(trifft, l.Treffer > 0);
    }

    /// <summary>Nur solange die Finger lange stecken, ist das Auge offen. Je verlorenem Drittel schnappt er einmal oefter zu; nach dem dritten geht das Schott auf.</summary>
    [Fact]
    public void Greifer_DreiRunden_JedesMalEinSchlagMehr()
    {
        var l = Werft();
        var g = l.Gegner[0];
        for (var runde = 0; runde < 3; runde++)
        {
            var schlaege = 0;
            Bis(l, () =>
            {
                schlaege += l.Ereignisse.Count(e => e.Was == Was.ArmSchlaegt);
                return l.GreiferOffen(g);
            });
            Assert.Equal(runde + 1, schlaege);
            Schuss(l, g, 1);
            Assert.Equal(W.GreiferAuge - 1, g.Klappe);
            Schuss(l, g, W.GreiferAuge - 1);
            Assert.Equal(2 - runde, g.Leben);
        }
        Assert.True(g.Aus && l.SperreOffen[0]);
        // Gegenprobe: ein kurzer Schlag oeffnet das Auge nicht
        var zu = Werft();
        zu.Gegner[0].Leben = 2;
        Bis(zu, () => zu.ArmLiegt);
        Schuss(zu, zu.Gegner[0], 3);
        Assert.Equal(W.GreiferAuge, zu.Gegner[0].Klappe);
    }

    private static void Schuss(Lauf l, Gegner g, int schaden)
    {
        l.Schuesse.Add(new Schuss { X = g.X - 1.1f, Y = g.Y + 1, Vx = 24, Rest = 5, Eigen = true, Schaden = schaden });
        Laufen(l, 0.05f);
    }

    private static void Bis(Lauf l, Func<bool> da)
    {
        for (var i = 0; !da(); i++)
        {
            Assert.True(i < 40 * Lauf.Takt, "kommt nie");
            l.Schritt(default);
        }
    }

    // ---------- Nullen und Einsen ----------

    /// <summary>Jeder Absprung tauscht, auch der zweite in der Luft; laufen allein nicht.</summary>
    [Fact]
    public void Bits_TauschenBeiJedemSprung()
    {
        var level = Leer with { Boeden = [new(-50, -2, 0)], Bits = [new(0, 0, true, 4), new(0, -3, false, 4)] };
        var l = new Lauf(level, W);
        Laufen(l, 0.5f);
        Assert.Equal((0f, true, false), (l.Y, l.BitTraegt(0), l.BitTraegt(1)));
        Laufen(l, 0.1f, springen: true);
        Assert.Equal((false, true), (l.BitTraegt(0), l.BitTraegt(1)));
        Laufen(l, 1.5f);
        Assert.Equal((-3f, 0), (l.Y, l.Stuerze));
        Laufen(l, 0.1f, springen: true);
        Laufen(l, 0.1f);
        Laufen(l, 0.1f, springen: true);
        Assert.True(l.Getauscht);
    }

    // ---------- Sicherungskopie ----------

    /// <summary>Zwei Schalter, eine Figur: erst wenn die Kopie nachkommt, sind beide gedrueckt. Ohne Kopie bleibt das Tor zu.</summary>
    [Theory]
    [InlineData(2, true)]
    [InlineData(0, false)]
    public void Kopie_DruecktDenZweitenSchalter(float spaeter, bool auf)
    {
        var level = Leer with { Kopie = spaeter, Knoepfe = [new(0, 0, "a"), new(5, 0, "a")], Sperren = [new("schleuse", 12, 13, 0, 6, "a")] };
        var l = new Lauf(level, W);
        Laufen(l, 1.5f);
        while (l.X < 5)
        {
            l.Schritt(new(1, false, false, false, false, false));
        }
        Assert.False(l.SperreOffen[0] && spaeter == 0);
        Laufen(l, 3);
        Assert.Equal(auf, l.SperreOffen[0]);
    }

    /// <summary>Sie steht genau dort, wo die Figur vor zwei Sekunden war, auch in einer Kopie des Laufs.</summary>
    [Fact]
    public void Kopie_FolgtGenauZweiSekundenSpaeter()
    {
        var l = new Lauf(Leer with { Kopie = 2 }, W);
        List<float> orte = [];
        for (var i = 0; i < 600; i++)
        {
            l.Schritt(new(i % 200 < 130 ? 1 : -1, false, i % 90 < 20, false, false, false));
            orte.Add(l.X);
        }
        Assert.Equal(orte[^240], l.Doppel!.Value.X);
        var k = l.Kopie();
        Laufen(l, 1, 1);
        Assert.Equal(orte[^240], k.Doppel!.Value.X);
    }

    // ---------- Pakete ----------

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Paket_RoteZerfallenUnterDenFuessen(float zerfaellt, bool traegt)
    {
        var l = new Lauf(Leer with { Boeden = [new(-50, 200, -5)], Bahnen = [new(0, 0, 3, 40, 0, 10, Art: "paket", Zerfaellt: zerfaellt)] }, W);
        var was = Laufen(l, 1.6f);
        Assert.Equal(traegt, l.Y >= 0);
        Assert.Equal(!traegt, was.Contains(Was.PaketZerfaellt));
        if (!traegt)
        {
            Assert.False(l.BahnDa(0));
            Laufen(l, Bahn.Weg0 + 0.1f);
            Assert.True(l.BahnDa(0));
        }
    }

    /// <summary>Am Ende springt das Paket nach vorn; die Figur reist nicht mit zurueck.</summary>
    [Fact]
    public void Paket_LaeuftNurInEineRichtung()
    {
        var b = new Bahn(0, 0, 3, 40, 0, 10, Art: "paket");
        Assert.Equal((0.25f, 0f), (b.Weg(2.5f), b.Weg(10)));
        Assert.Equal(0.99f, b.Weg(9.9f), 0.001f);
        var l = new Lauf(Leer with { Boeden = [new(-50, 200, -5)], Bahnen = [b] }, W);
        Laufen(l, 10.5f);
        Assert.InRange(l.X, 39, 41);
    }

    // ---------- Brandmauer ----------

    [Theory]
    [InlineData("blau", true)]
    [InlineData("gelb", false)]
    [InlineData("", false)]
    public void Feuertor_LaesstNurDieEigeneFarbeDurch(string farbe, bool durch)
    {
        var l = new Lauf(Leer with { Sperren = [new("feuer", 8, 9, 0, 6, "blau")], Farben = farbe.Length > 0 ? [new(3, 0, farbe)] : [] }, W);
        Laufen(l, 3, 1);
        Assert.Equal((farbe, durch, 0), (l.Farbe, l.X > 10, l.Treffer));
    }

    // ---------- Umkehrung ----------

    private static readonly Level Kopf = Leer with { Sperren = [new("decke", 5, 60, 7, 9)], Umkehrungen = [new(8, 50)], Rutschen = true, Stampfen = true };

    /// <summary>In der Umkehrung faellt die Figur an die Decke, springt nach unten und faellt dahinter wieder auf den Boden.</summary>
    [Fact]
    public void Umkehr_LaeuftAnDerDecke()
    {
        var l = new Lauf(Kopf, W) { X = 12 };
        Assert.Contains(Was.Umkehr, Laufen(l, 2));
        Assert.Equal((true, true), (l.Kopfueber, l.AmBoden));
        Assert.Equal(7 - Lauf.Groesse, l.Y, 0.01f);
        Laufen(l, 1, 1);
        Assert.True(l.X > 15 && l.AmBoden);
        var tief = l.Y;
        for (var i = 0; i < 60; i++)
        {
            l.Schritt(new(0, false, true, false, false, false));
            tief = Math.Min(tief, l.Y);
        }
        Assert.Equal(7 - Lauf.Groesse - W.SprungHoehe, tief, 0.1f);
        l.X = 55;
        Laufen(l, 2);
        Assert.Equal((false, 0f), (l.Kopfueber, l.Y));
        var ohne = new Lauf(Kopf with { Umkehrungen = [] }, W) { X = 12 };
        Laufen(ohne, 2);
        Assert.Equal(0, ohne.Y);
    }

    /// <summary>Rutschen haelt die Fuesse an der Decke; wer in einem Loch der Decke nach oben faellt, stuerzt ab und steht wieder an der Decke.</summary>
    [Fact]
    public void Umkehr_RutschenUndAbsturz()
    {
        var l = new Lauf(Kopf, W) { X = 12 };
        Laufen(l, 2);
        Laufen(l, 0.3f, 1);
        l.Schritt(new(1, false, false, false, true, false));
        Assert.True(l.Rutscht);
        Laufen(l, 0.1f, 1);
        Assert.Equal(7, l.Y + l.Hoehe, 0.01f);
        var loch = new Lauf(Kopf with { Sperren = [new("decke", 5, 20, 7, 9), new("decke", 30, 60, 7, 9)] }, W) { X = 12 };
        Laufen(loch, 2);
        while (loch.Stuerze == 0)
        {
            loch.Schritt(new(1, false, false, false, false, false));
            Assert.True(loch.Zeit < 20);
        }
        Laufen(loch, 0.2f);
        Assert.Equal((7 - Lauf.Groesse, true), (loch.Y, loch.AmBoden && loch.X < 20));
    }

    // ---------- Endlosschleife ----------

    /// <summary>Der Flur beginnt immer wieder von vorn, bis die Blume gefunden ist.</summary>
    [Fact]
    public void Schleife_EndetErstMitDerBlume()
    {
        var l = new Lauf(Leer with { Schleifen = [new(10, 40, "blume1")], Dinge = [new("blume", 25, 0)] }, W);
        var was = Laufen(l, 20, 1);
        Assert.True(l.Runde >= 2 && l.X < 41, $"{l.Runde} {l.X}");
        Assert.Equal(l.Runde, was.Count(w => w == Was.Schleife));
        l.X = 25;
        Laufen(l, 0.1f);
        l.Schritt(new(0, false, false, false, true, false));
        Assert.Contains(l.Ereignisse, e => e.Was == Was.Blume);
        Laufen(l, 5, 1);
        Assert.True(l.X > 41);
    }

    // ---------- Spielstand ----------

    /// <summary>Wer das Finale schon geschafft hat, behaelt es, auch wenn davor neue Welten dazugekommen sind; wer nicht, kommt erst durch sie dorthin.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Spielstand_GeschafftesFinaleBleibtFrei(bool geschafft)
    {
        var reihe = new Reihe([new("Drei", ["3-7"]), new("Vier", ["4-1", "4-2"]), new("Fuenf", ["Finale"])]);
        Dictionary<string, LevelStand> level = new() { ["3-7"] = new(true) };
        if (geschafft)
        {
            level["Finale"] = new(true);
        }
        var f = new Fortschritt { Level = level };
        Assert.Equal((true, false, geschafft), (f.Frei(reihe, "4-1"), f.Frei(reihe, "4-2"), f.Frei(reihe, "Finale")));
    }
}
