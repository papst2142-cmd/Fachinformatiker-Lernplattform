using System.Numerics;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.Tests;

/// <summary>
/// Laternenwacht, echte Bosse (Weisung ARK-36): Gloeckner, Donnerfuerst und gefallener Engel. Jeder Angriff steht zuerst als Warnung am Boden und trifft
/// erst, wenn sie abgelaufen ist; wer hinausgeht oder ausweicht, bleibt heil. Der Kampf zeigt seine Regeln selbst (Nico 25.12. 08:43, Mechanik sichtbar).
/// </summary>
public sealed class ArkadeWachtBossTests
{
    private static string Datei(string name) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "daten", name));

    private static readonly WachtZahlen Zahlen = WachtZahlen.Lesen(Datei("wacht_zahlen.json"));
    private static readonly WachtBausteine Bausteine = WachtBausteine.Lesen(Datei("wacht_bausteine.json"));

    private sealed class Gerade : IWachtWege { public IReadOnlyList<Vector2> Weg(Vector2 von, Vector2 nach) => [nach]; }

    /// <summary>Bossraum des Abschnitts, Held in der Mitte, Boss zwei Meter daneben und wach.</summary>
    private static (WachtWelt Welt, Aschling Boss) Kampf(int abschnitt, float abstand = 2.2f)
    {
        var d = WachtGenerator.Dungeon(5, abschnitt, 10, Bausteine);
        var plan = d.Raeume[d.Hauptweg[^1]];
        var raum = WachtRaum.AusPlan(plan, 0);
        var w = new WachtWelt(Zahlen, raum, new Gerade(), 7, stufe: d.Schwierigkeit);
        var mitte = new Vector2(raum.Breite / 2, raum.Tiefe / 2);
        // eine freie Stelle nahe der Mitte, mit Platz fuer den Boss daneben
        var frei = Enumerable.Range(0, 200).Select(i => mitte + new Vector2((i % 14) - 7, (i / 14) - 7) * 0.7f)
            .First(p => raum.Frei(p, 1.2f) && raum.Frei(p + new Vector2(abstand, 0), 1.2f) && raum.FreieLinie(p, p + new Vector2(abstand, 0), 0.5f));
        w.HeldNach(frei);
        var boss = Assert.Single(w.Gegner, g => g.Boss);
        boss.Ort = frei + new Vector2(abstand, 0);
        return (w, boss);
    }

    /// <summary>Angriff erzwingen und bis zu seinem Ende laufen lassen; gibt die Ereignisse und die Zeit von der Warnung bis zum ersten Treffer zurueck.</summary>
    private static (List<WachtEreignis> Alle, float? BisTreffer, WachtGefahr Gefahr) Angriff(WachtWelt w, Aschling boss, string name, Func<WachtWelt, WachtGefahr, WachtEingabe>? tun = null)
    {
        w.Erzwingen(boss, name);
        var alle = new List<WachtEreignis>();
        float? warnung = null, treffer = null;
        WachtGefahr? gefahr = null;
        for (var i = 0; i < 600; i++)
        {
            var e = gefahr is not null && tun is not null ? tun(w, gefahr) : default;
            w.Schritt(e);
            alle.AddRange(w.Ereignisse);
            if (w.Ereignisse.FirstOrDefault(x => x.Art == WachtArt.BossHolt) is { Art: WachtArt.BossHolt } h && gefahr is null)
            {
                (warnung, gefahr) = (w.Uhr, w.Gefahren.First(f => f.Nr == h.Nr));
            }
            if (treffer is null && warnung is not null && w.Ereignisse.Any(x => x.Art == WachtArt.HeldGetroffen)) { treffer = w.Uhr - warnung; }
            if (gefahr is not null && w.Gefahren.Count == 0 && boss.BossTun is WachtBossTun.Geht) { break; }
        }
        Assert.NotNull(gefahr);
        return (alle, treffer, gefahr);
    }

    [Theory]
    [InlineData(0, WachtBossArt.Gloeckner, "Der Glöckner")]
    [InlineData(1, WachtBossArt.Donnerfuerst, "Der Donnerfürst")]
    [InlineData(2, WachtBossArt.Engel, "Der gefallene Engel")]
    public void JederAbschnitt_SeinBoss(int abschnitt, WachtBossArt art, string name)
    {
        var (w, boss) = Kampf(abschnitt);
        Assert.Equal(art, boss.Art);
        Assert.Equal(name, w.Raum.Name);
        Assert.True(boss.Radius > Zahlen.Aschling.Radius);
        // jeder Boss hat genau seine drei Angriffe mit Zahlen
        var angriffe = new Dictionary<WachtBossArt, string[]> { [WachtBossArt.Gloeckner] = ["glocke", "welle", "ruf"], [WachtBossArt.Donnerfuerst] = ["blitz", "kette", "sprung"], [WachtBossArt.Engel] = ["federn", "sturz", "feuerkreis"] };
        Assert.Equal(angriffe[art].Order(), Zahlen.Bosse[WachtWelt.Schluessel(art)].Angriffe.Keys.Order());
    }

    [Theory]
    [InlineData(0, "glocke")]
    [InlineData(0, "welle")]
    [InlineData(1, "blitz")]
    [InlineData(1, "sprung")]
    [InlineData(2, "federn")]
    [InlineData(2, "sturz")]
    [InlineData(2, "feuerkreis")]
    public void StehenBleiben_Trifft_ErstNachDerWarnung(int abschnitt, string name)
    {
        var (w, boss) = Kampf(abschnitt);
        var vorher = w.Leben;
        var (alle, bis, f) = Angriff(w, boss, name);
        Assert.True(w.Leben < vorher, $"{name}: wer stehen bleibt, muss getroffen werden");
        Assert.NotNull(bis);
        // die Warnung steht mindestens so lange wie in wacht_zahlen.json, und nie kuerzer als eine halbe Sekunde
        Assert.True(bis >= f.Warnung - WachtWelt.Takt && f.Warnung >= 0.5f, $"{name}: Treffer nach {bis:0.00} s, Warnung {f.Warnung} s");
        Assert.Contains(alle, x => x.Art == WachtArt.BossSchlag);
    }

    [Theory]
    [InlineData(0, "glocke")]
    [InlineData(1, "blitz")]
    [InlineData(1, "sprung")]
    [InlineData(2, "sturz")]
    public void AusDemKreisGehen_BleibtHeil(int abschnitt, string name)
    {
        var (w, boss) = Kampf(abschnitt);
        var vorher = w.Leben;
        // vom Kreis weg, den die Warnung zeigt (nach der Folgezeit des Sturzflugs)
        Angriff(w, boss, name, (welt, f) => f.Alter < f.Folgt ? default : new WachtEingabe(Gehen: Weg(welt, f)));
        Assert.Equal(vorher, w.Leben);
    }

    /// <summary>
    /// Wie ein Spieler, der die Warnungen sieht: von 16 Richtungen die, deren Punkt 1,5 m voraus frei ist und in keiner Warnung liegt, am liebsten weg
    /// von der Warnung <paramref name="f"/>.
    /// </summary>
    private static Vector2 Weg(WachtWelt w, WachtGefahr f)
    {
        var weg = w.Ort - f.Ort;
        var vorn = weg.Length() < 0.05f ? Vector2.UnitX : Vector2.Normalize(weg);
        return Enumerable.Range(0, 16).Select(i => new Vector2(MathF.Cos(i * MathF.Tau / 16), MathF.Sin(i * MathF.Tau / 16)))
            .Where(d => w.Raum.Frei(w.Ort + (d * 1.5f), 0.4f) && w.Raum.FreieLinie(w.Ort, w.Ort + (d * 1.5f), 0.36f))
            .OrderBy(d => w.Gefahren.Count(g => g.Form != WachtGefahrForm.Welle && g.Trifft(w.Ort + (d * 1.5f), 0.36f)))
            .ThenByDescending(d => Vector2.Dot(d, vorn)).DefaultIfEmpty(vorn).First();
    }

    [Fact]
    public void Welle_Ausweichen_RolltDurch_OhneSchaden()
    {
        var (w, boss) = Kampf(0, 3.2f);
        var vorher = w.Leben;
        var rollt = false;
        Angriff(w, boss, "welle", (welt, f) =>
        {
            // kurz bevor der Ring da ist: durch ihn hindurch auf den Gloeckner zu
            var bis = Vector2.Distance(welt.Ort, f.Ort) - f.Ring;
            if (rollt || !f.Scharf || bis > 0.95f) { return default; }
            rollt = true;
            return new WachtEingabe(Gehen: Vector2.Normalize(f.Ort - welt.Ort), Ausweichen: true);
        });
        Assert.True(rollt);
        Assert.Equal(vorher, w.Leben);
    }

    [Fact]
    public void Feuerkreis_LueckeNieDort_WoDerHeldSteht_UndInDerLueckeHeil()
    {
        var (w, boss) = Kampf(2);
        var (_, _, f) = Angriff(w, boss, "feuerkreis");
        Assert.Equal(WachtGefahrForm.Scheibe, f.Form);
        var (w2, boss2) = Kampf(2);
        var vorher = w2.Leben;
        WachtGefahr? kreis = null;
        Angriff(w2, boss2, "feuerkreis", (welt, g) =>
        {
            kreis ??= g;
            // die Luecke liegt weit vom Helden weg: er geht hinein
            Assert.True(WachtGefahr.Winkel(welt.Ort - g.Ort, g.Bis) > 90 || g.Alter > 0.05f);
            var ziel = g.Ort + (Vector2.Normalize(g.Bis) * 3.5f);
            return Vector2.Distance(ziel, welt.Ort) < 0.2f ? default : new WachtEingabe(Zeiger: ziel, Klick: g.Alter < 0.02f, Halten: true);
        });
        Assert.NotNull(kreis);
        Assert.Equal(vorher, w2.Leben);
    }

    [Fact]
    public void Blitzkette_ZwischenNahenEinschlaegen()
    {
        var (w, boss) = Kampf(1);
        var blitze = new List<WachtGefahr>();
        var ketten = new List<WachtGefahr>();
        Angriff(w, boss, "blitz", (welt, _) =>
        {
            blitze.AddRange(welt.Gefahren.Where(g => g.Angriff == "blitz" && !blitze.Contains(g)));
            ketten.AddRange(welt.Gefahren.Where(g => g.Angriff == "kette" && !ketten.Contains(g)));
            return default;
        });
        var paare = blitze.SelectMany((a, i) => blitze.Skip(i + 1).Where(b => Vector2.Distance(a.Ort, b.Ort) <= 5f)).Count();
        Assert.Equal(3, blitze.Count);
        Assert.Equal(paare, ketten.Count);
        Assert.All(ketten, k => Assert.Contains(blitze, b => b.Ort == k.Ort) );
    }

    [Fact]
    public void Gloeckner_Ruft_Bei70Und35Prozent_JeEinmal()
    {
        var (w, boss) = Kampf(0, 6);
        int Aschlinge() => w.Gegner.Count(g => !g.Boss);
        boss.Leben = (int)(boss.Voll * 0.69f);
        boss.Tun = AschlingTun.Kommt;
        var e = new List<WachtEreignis>();
        for (var i = 0; i < 300 && !e.Any(x => x.Art == WachtArt.BossRuf); i++) { w.Schritt(default); e.AddRange(w.Ereignisse); }
        Assert.Equal(3, Assert.Single(e, x => x.Art == WachtArt.BossRuf).Wert);
        Assert.Equal(3, Aschlinge());
        // zwischen 70 und 35 Prozent kein zweiter Ruf
        e.Clear();
        for (var i = 0; i < 600; i++) { w.Schritt(default); e.AddRange(w.Ereignisse); if (!w.Lebt) { break; } }
        Assert.DoesNotContain(e, x => x.Art == WachtArt.BossRuf);
    }

    [Fact]
    public void Engel_InDerLuft_Unverwundbar_Danach_Erschoepft_DoppelterSchaden()
    {
        var (w, boss) = Kampf(2, 1.6f);
        w.Erzwingen(boss, "sturz");
        w.Schritt(default);
        Assert.Equal(WachtBossTun.Fliegt, boss.BossTun);
        var leben = boss.Leben;
        for (var i = 0; i < 20; i++) { w.Schritt(new WachtEingabe(Zeiger: boss.Ort, Gegner: boss.Nr, Klick: i == 0, Halten: true)); }
        Assert.Equal(leben, boss.Leben);
        Assert.True(boss.Hoehe > 1);
        // landen lassen, ausser Reichweite
        for (var i = 0; i < 300 && boss.BossTun != WachtBossTun.Erschoepft; i++) { w.Schritt(new WachtEingabe(Gehen: Weg(w, w.Gefahren.FirstOrDefault() ?? new WachtGefahr { Nr = 0, Angriff = "", Form = WachtGefahrForm.Kreis, Ort = boss.Ort }))); }
        Assert.Equal(WachtBossTun.Erschoepft, boss.BossTun);
        Assert.Equal(0, boss.Hoehe);
        // jetzt hingehen und schlagen: doppelter Schaden
        leben = boss.Leben;
        var treffer = new List<WachtEreignis>();
        for (var i = 0; i < 200 && treffer.Count == 0; i++) { w.Schritt(new WachtEingabe(Zeiger: boss.Ort, Gegner: boss.Nr, Klick: i == 0, Halten: true)); treffer.AddRange(w.Ereignisse.Where(x => x.Art == WachtArt.Treffer)); }
        Assert.Equal(2 * (Zahlen.Schwert.Schaden + w.Besitz.MehrSchaden), Assert.Single(treffer).Wert);
        Assert.Equal(leben - treffer[0].Wert, boss.Leben);
    }

    [Fact]
    public void Boss_TaumeltNicht_UndOeffnetDieTreppeErstNachSeinemFall()
    {
        var (w, boss) = Kampf(0, 1.6f);
        var tun = boss.BossTun;
        for (var i = 0; i < 40; i++) { w.Schritt(new WachtEingabe(Zeiger: boss.Ort, Gegner: boss.Nr, Klick: i == 0, Halten: true)); }
        Assert.True(boss.Leben < boss.Voll);
        Assert.NotEqual(AschlingTun.Taumelt, boss.Tun);
        Assert.True(w.BossLebt);
        boss.Leben = 1;
        for (var i = 0; i < 200 && w.BossLebt; i++) { w.Schritt(new WachtEingabe(Zeiger: boss.Ort, Gegner: boss.Nr, Klick: i % 30 == 0, Halten: true)); }
        Assert.False(w.BossLebt);
        Assert.Empty(w.Gefahren);
        _ = tun;
    }
}
