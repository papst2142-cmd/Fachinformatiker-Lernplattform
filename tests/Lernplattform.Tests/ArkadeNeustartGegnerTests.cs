using Lernplattform.GodotSpiel.Arkade.Jumprun;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-42 (Nicos Antworten 1 bis 3): die drei neuen Gegner. Laeufer schiesst langsam und nur in Laufrichtung, springt ueber Kisten und Luecken;
/// Schilddrohne schuetzt einen anderen Gegner mit einer Kuppel, Schuesse prallen ab, besiegt von hinten oder per Kopfsprung; Suchdrohne sieht nur,
/// was in ihrem Lichtkegel steht, hohe Kisten werfen Schatten. Zu jedem Beleg gehoert eine Gegenprobe.
/// </summary>
public sealed class ArkadeNeustartGegnerTests
{
    private static readonly string Ordner = Path.Combine(Pfade.Wurzel, "arkade", "arkade_neustart");
    private static readonly Werte W = Werte.Lesen(File.ReadAllText(Path.Combine(Ordner, "werte.json"))) with { Unverwundbar = 0, Herzen = 9999 };
    private static readonly Level Leer = new() { Name = "Test", StartX = 0, StartY = 0, Abgrund = -7, Boeden = [new(-50, 200, 0)] };

    private static List<Was> Laufen(Lauf l, float sekunden, bool schiessen = false, float? ziel = null)
    {
        List<Was> alles = [];
        for (var i = 0; i < (int)MathF.Round(sekunden * Lauf.Takt); i++)
        {
            l.Schritt(new(0, false, false, schiessen, false, false, ziel));
            alles.AddRange(l.Ereignisse.Select(e => e.Was));
        }
        return alles;
    }

    // ---------- Laeufer ----------

    /// <summary>
    /// Er schiesst nur nach vorn: solange er von der Figur weg laeuft, kommt kein Schuss; erst nach dem Wenden, dann jeder Schuss in Laufrichtung und
    /// zwischen zwei Schuessen mindestens die lange Pause (langsam). Gegenprobe: dieselbe Figur vor ihm wird sofort beschossen.
    /// </summary>
    [Fact]
    public void Laeufer_SchiesstLangsam_UndNurInLaufrichtung()
    {
        var level = Leer with { Gegner = [new("laeufer", 0, 20, 0)] };
        var l = new Lauf(level, W) { X = 16 };
        var g = l.Gegner[0];
        g.X = 12; // laeuft nach links, die Figur steht rechts hinter ihm
        List<float> schuesse = [];
        var bisWende = -1f;
        for (var i = 0; i < 20 * Lauf.Takt; i++)
        {
            var vorher = l.Schuesse.Where(s => !s.Eigen).ToHashSet();
            l.Schritt(new(0, false, false, false, false, false));
            if (bisWende < 0 && g.Richtung > 0)
            {
                bisWende = l.Zeit;
            }
            foreach (var s in l.Schuesse.Where(s => !s.Eigen && !vorher.Contains(s)))
            {
                Assert.Equal(g.Richtung, Math.Sign(s.Vx));
                schuesse.Add(l.Zeit);
            }
        }
        Assert.True(bisWende > 3, $"Wende {bisWende}");
        Assert.NotEmpty(schuesse);
        Assert.All(schuesse, z => Assert.True(z > bisWende, $"Schuss bei {z} vor der Wende {bisWende}"));
        Assert.All(schuesse.Zip(schuesse.Skip(1)), p => Assert.True(p.Second - p.First >= W.LaeuferPause - 0.01f, $"{p.First} {p.Second}"));

        var vorn = new Lauf(level, W) { X = 6 };
        vorn.Gegner[0].X = 12;
        Assert.Contains(Was.GegnerSchuss, Laufen(vorn, 2.5f));
    }

    /// <summary>Er springt ueber eine Kiste und eine Luecke und kommt heil drueben an. Gegenprobe: eine drei Meter hohe Kiste schafft er nicht und kehrt um.</summary>
    [Fact]
    public void Laeufer_SpringtUeberKisteUndLuecke()
    {
        var level = Leer with { Boeden = [new(-50, 20, 0), new(22.5f, 80, 0)], Kisten = [new(9, 0, 1, 1)], Gegner = [new("laeufer", 2, 40, 0, Schiesst: false)] };
        var l = new Lauf(level, W) { X = -40 };
        var g = l.Gegner[0];
        (g.X, g.Richtung) = (4, 1); // links vor der Kiste, nach rechts
        var (hoechst, weitest) = (0f, 0f);
        for (var i = 0; i < 20 * Lauf.Takt; i++)
        {
            l.Schritt(new(0, false, false, false, false, false));
            (hoechst, weitest) = (Math.Max(hoechst, g.Y), Math.Max(weitest, g.X));
            Assert.False(g.Aus, $"abgestuerzt bei {g.X}");
        }
        Assert.True(weitest > 30, $"nur bis {weitest}");
        Assert.True(hoechst > 1, $"nie gesprungen ({hoechst})");

        var hoch = new Lauf(level with { Kisten = [new(9, 0, 1, 3)] }, W) { X = -40 };
        (hoch.Gegner[0].X, hoch.Gegner[0].Richtung) = (4, 1);
        var weit = 0f;
        for (var i = 0; i < 20 * Lauf.Takt; i++)
        {
            hoch.Schritt(new(0, false, false, false, false, false));
            weit = Math.Max(weit, hoch.Gegner[0].X);
        }
        Assert.True(weit < 9, $"durch die hohe Kiste bis {weit}");
    }

    /// <summary>
    /// ARK-55 (das blaue Ding in Bild 10 der Meldung JR-26): im Sprung abgeschaltet blieb der Laeufer in der Luft stehen und war dort eine Auflage fuer die Figur.
    /// Jetzt faellt er auf das, was unter ihm fest ist: vor der Kiste auf den Boden, ueber der Kiste auf die Kiste (Gegenprobe: er faellt nicht durch Festes).
    /// </summary>
    [Fact]
    public void Laeufer_ImSprungAbgeschaltet_FaelltAufFestes()
    {
        var level = Leer with { Kisten = [new(9, 0, 1, 1)], Gegner = [new("laeufer", 2, 40, 0, Schiesst: false)] };
        foreach (var (ab, boden) in new[] { ((Func<Gegner, bool>)(g => g.X < 8.4f && g.Y > 0.5f), 0f), (g => g.X > 9.2f && g.X < 9.8f && g.Y > 1.2f, 1f) })
        {
            var l = new Lauf(level, W) { X = -40 };
            var g = l.Gegner[0];
            (g.X, g.Richtung) = (4, 1);
            for (var i = 0; i < 10 * Lauf.Takt && !ab(g); i++)
            {
                l.Schritt(new(0, false, false, false, false, false));
            }
            Assert.True(ab(g), $"nie in der Luft an der Stelle (x {g.X}, y {g.Y})");
            var (x, y) = (g.X, g.Y);
            g.Aus = true;
            for (var i = 0; i < 3 * Lauf.Takt; i++)
            {
                l.Schritt(new(0, false, false, false, false, false));
            }
            Assert.Equal(boden, g.Y, 3);
            Assert.True(g.AmBoden);
            Assert.Equal(x, g.X);
            Assert.True(y > boden + 0.2f, $"war gar nicht in der Luft ({y})");
        }
    }

    // ---------- Schilddrohne ----------

    private static Level Geschuetzt(bool mitDrohne) => Leer with
    {
        Waffen = [0],
        Gegner = mitDrohne ? [new("krabbler", 12, 12, 0, Schiesst: false), new("schilddrohne", 12, 12, 3)] : [new("krabbler", 12, 12, 0, Schiesst: false)],
    };

    /// <summary>Unter der Kuppel prallt jeder Schuss am Krabbler ab. Gegenprobe: ohne Drohne faellt er nach wenigen Schuessen.</summary>
    [Fact]
    public void Schilddrohne_KuppelLaesstSchuesseAbprallen()
    {
        var mit = new Lauf(Geschuetzt(true), W) { X = 4 };
        var was = Laufen(mit, 6, schiessen: true);
        Assert.Contains(Was.Abprall, was);
        Assert.False(mit.Gegner[0].Aus);
        Assert.False(mit.Gegner[1].Aus);

        var ohne = new Lauf(Geschuetzt(false), W) { X = 4 };
        Laufen(ohne, 6, schiessen: true);
        Assert.True(ohne.Gegner[0].Aus);
    }

    /// <summary>Von hinten getroffen faellt die Drohne, dann die Kuppel, dann der Krabbler. Gegenprobe: von vorn bleibt sie heil (Schuesse prallen am Schild ab).</summary>
    [Fact]
    public void Schilddrohne_VonHintenBesiegbar_DannFaelltDieKuppel()
    {
        // die Drohne schaut nach links (Richtung -1); die Figur steht rechts hinter ihr und zielt schraeg hoch auf sie
        var hinten = new Lauf(Geschuetzt(true), W) { X = 16 };
        var ziel = MathF.Atan2(3.0f - 0.9f, 12 - 16f);
        Laufen(hinten, 1.0f, schiessen: true, ziel: ziel);
        Assert.True(hinten.Gegner[1].Leben < W.SchildLeben || hinten.Gegner[1].Aus, $"Leben {hinten.Gegner[1].Leben}");

        var vorn = new Lauf(Geschuetzt(true), W) { X = 8 };
        var zielVorn = MathF.Atan2(3.0f - 0.9f, 12 - 8f);
        var was = Laufen(vorn, 6, schiessen: true, ziel: zielVorn);
        Assert.Equal(W.SchildLeben, vorn.Gegner[1].Leben);
        Assert.Contains(Was.Abprall, was);
    }

    /// <summary>Ein Sprung auf die Drohne besiegt sie, danach faellt der Krabbler ohne Kuppel. Gegenprobe: neben ihr vorbeifallen besiegt sie nicht.</summary>
    [Fact]
    public void Schilddrohne_Kopfsprung_DanachOhneKuppel()
    {
        var l = new Lauf(Geschuetzt(true), W) { X = 12, Y = 6 };
        var g = l.Gegner[1];
        var aus = false;
        for (var i = 0; i < 3 * Lauf.Takt && !aus; i++)
        {
            l.X = g.X; // die Drohne folgt ihrem Schuetzling, die Figur faellt genau auf sie
            l.Schritt(new(0, false, false, false, false, false));
            aus = g.Leben < W.SchildLeben || g.Aus;
        }
        Assert.True(aus, "Kopfsprung wirkt nicht");
        for (var i = 0; i < 20 * Lauf.Takt && !g.Aus; i++)
        {
            l.Schritt(new(0, false, true, false, false, false));
        }
        Assert.True(g.Aus);
        l.X = 4;
        l.Y = 0;
        Laufen(l, 6, schiessen: true);
        Assert.True(l.Gegner[0].Aus, "Krabbler nach der Drohne noch geschuetzt");

        var daneben = new Lauf(Geschuetzt(true), W) { X = 6, Y = 6 };
        Laufen(daneben, 3);
        Assert.Equal(W.SchildLeben, daneben.Gegner[1].Leben);
    }

    // ---------- Suchdrohne ----------

    private static Level Suche(bool kiste) => Leer with
    {
        Kisten = kiste ? [new(10.6f, 0, 1, 2)] : [],
        Gegner = [new("spaeher", 10, 10, 6.4f, Salve: 3), new("krabbler", 18, 19, 0, Schiesst: false)],
    };

    /// <summary>Im Lichtkegel sieht sie die Figur, kuendigt die Salve an und ruft den Krabbler. Gegenprobe: hinter einer hohen Kiste liegt die Figur im Schatten.</summary>
    [Fact]
    public void Suchdrohne_SiehtImLicht_KisteWirftSchatten()
    {
        var hell = new Lauf(Suche(false), W) { X = 11.9f };
        Assert.True(hell.ImLicht(hell.Gegner[0]));
        var was = Laufen(hell, 1.5f);
        Assert.Contains(Was.Bemerkt, was);
        Assert.True(hell.Gegner[1].Alarm > 0);

        var schatten = new Lauf(Suche(true), W) { X = 11.9f };
        Assert.False(schatten.ImLicht(schatten.Gegner[0]));
        Assert.DoesNotContain(Was.Bemerkt, Laufen(schatten, 3));
        Assert.Equal(0, schatten.Gegner[1].Alarm);
    }

    /// <summary>
    /// Weisung ARK-55 (Nicos Ziel ist das Rufen, nicht nur die Farbe): sieht die Suchdrohne die Figur, ruft sie die gehenden Gegner in der Alarmweite
    /// (10 m um die Drohne) fuer die Alarmzeit (4 s): der Laeufer dreht um und laeuft auf die Figur zu; ein Krabbler weiter weg als 10 m hoert nichts. Ist
    /// die Figur danach fort, endet der Ruf nach 4 s. Gegenprobe: steht die Figur hinter der Kiste im Schatten, ruft niemand, der Laeufer laeuft weiter von
    /// ihr weg.
    /// </summary>
    [Fact]
    public void Suchdrohne_RuftGehendeGegner_InAlarmweite_FuerAlarmzeit()
    {
        Assert.Equal((10f, 4f), (W.AlarmWeite, W.AlarmZeit));
        Lauf Neu(bool kiste)
        {
            var level = Leer with
            {
                Kisten = kiste ? [new(10.6f, 0, 1, 2)] : [],
                Gegner = [new("spaeher", 10, 10, 6.4f, Salve: 3), new("laeufer", 14, 24, 0, Schiesst: false), new("krabbler", 26, 30, 0, Schiesst: false)],
            };
            var l = new Lauf(level, W) { X = 11.9f };
            // der Laeufer steht 8 m von der Drohne und laeuft von der Figur weg, der Krabbler steht 18 m weit
            (l.Gegner[1].X, l.Gegner[1].Richtung, l.Gegner[2].X) = (18, 1, 28);
            return l;
        }

        var hell = Neu(false);
        Assert.True(hell.ImLicht(hell.Gegner[0]));
        // bis sie die Figur bemerkt (nach ihrer Pause): im selben Schritt ruft sie
        for (var i = 0; i < 3 * Lauf.Takt && !Laufen(hell, 1f / Lauf.Takt).Contains(Was.Bemerkt); i++)
        {
        }
        Assert.Equal(W.AlarmZeit, hell.Gegner[1].Alarm, 0.05f);
        Assert.Equal(0, hell.Gegner[2].Alarm);
        Laufen(hell, 1);
        var (laeufer, krabbler) = (hell.Gegner[1], hell.Gegner[2]);
        Assert.Equal(-1, laeufer.Richtung);
        Assert.True(laeufer.X < 17.5f, $"der gerufene Laeufer laeuft auf die Figur zu, x {laeufer.X:0.00}");
        Assert.Equal(0, krabbler.Alarm);
        // die Figur ist fort (weit links, ausser Sicht): der Ruf haelt die Alarmzeit, dann ist er vorbei
        hell.X = -40;
        var rest = laeufer.Alarm;
        Laufen(hell, rest - 0.1f);
        Assert.True(laeufer.Alarm > 0);
        Laufen(hell, 0.2f);
        Assert.Equal(0, laeufer.Alarm);

        var schatten = Neu(true);
        Assert.False(schatten.ImLicht(schatten.Gegner[0]));
        Laufen(schatten, 1.2f);
        Assert.Equal(0, schatten.Gegner[1].Alarm);
        Assert.Equal(1, schatten.Gegner[1].Richtung);
        Assert.True(schatten.Gegner[1].X > 18.5f, $"ungerufen laeuft er weiter von der Figur weg, x {schatten.Gegner[1].X:0.00}");
    }
}
