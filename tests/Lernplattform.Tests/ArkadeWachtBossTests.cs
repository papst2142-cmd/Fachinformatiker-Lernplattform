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

    /// <summary>Wer mitten im Kampf hinausgeht, findet den Boss so verwundet wieder, wie er war; und eine Rolle an der Tuer fuehrt im Kampf nicht hinaus.</summary>
    [Fact]
    public void Kampfpause_BossBleibtVerwundet_RolleFuehrtNichtHinaus()
    {
        var (w, boss) = Kampf(0);
        boss.Leben /= 2;
        var soll = boss.Leben;
        var d = WachtGenerator.Dungeon(5, 0, 10, Bausteine);
        var nebenan = new WachtWelt(Zahlen, WachtRaum.AusPlan(d.Raeume[0], 0), new Gerade(), 7, true, w.Stand, d.Schwierigkeit);
        var wieder = new WachtWelt(Zahlen, w.Raum, new Gerade(), 7, false, nebenan.Stand, d.Schwierigkeit);
        Assert.Equal(soll, wieder.Gegner.Single(g => g.Boss).Leben);
        (w, boss) = Kampf(0);
        // erst nah beim Boss, bis er wach ist
        for (var i = 0; i < 60 && boss.Tun == AschlingTun.Wartet; i++) { w.Schritt(default); }
        var t = w.Raum.Plan!.Tueren[0];
        var hinaus = Vector2.Normalize(w.Raum.TuerOrt(0) - WachtRaum.HinterDerTuer(t));
        w.HinstellenFuerProbe(WachtRaum.HinterDerTuer(t) - (hinaus * 1.6f));
        for (var i = 0; i < 20; i++) { w.Schritt(default); }
        Assert.NotEqual(AschlingTun.Wartet, boss.Tun);
        w.Schritt(new WachtEingabe(Gehen: hinaus, Ausweichen: true));
        while (w.Tun == HeldTun.Weicht) { Assert.DoesNotContain(w.Ereignisse, e => e.Art == WachtArt.Tuer); w.Schritt(new WachtEingabe(Gehen: hinaus)); }
        // zu Fuss geht es weiter hinaus
        var draussen = false;
        for (var i = 0; i < 60 && !draussen; i++) { w.Schritt(new WachtEingabe(Gehen: hinaus)); draussen = w.Ereignisse.Any(e => e.Art == WachtArt.Tuer); }
        Assert.True(draussen);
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

    /// <summary>Zahlen wie vor ARK-46: der Boss haelt sich nur mit seinem Koerper (Radius) von Festem und anderen fern, nicht mit seiner ganzen Gestalt.</summary>
    private static WachtZahlen OhnePlatz() => Zahlen with { Bosse = Zahlen.Bosse.ToDictionary(b => b.Key, b => b.Value with { Platz = b.Value.Radius }) };

    /// <summary>
    /// Ein Kampf, in dem der Held von Saeule zu Saeule springt (der Boss folgt ihm dorthin, springt, stuerzt und landet): zaehlt die Takte, in denen der Boss
    /// am Boden mit seiner ganzen Gestalt (<paramref name="gestalt"/>) in einer Saeule, Mauer oder einem festen Ding steht.
    /// </summary>
    /// <summary>Erste Stelle, an der der Boss mit seiner Gestalt in Festem stand (fuer die Meldung des Tests).</summary>
    private static string? Erster;

    private static int TakteInFestem(WachtZahlen zahlen, int abschnitt, int startzahl, float gestalt)
    {
        var d = WachtGenerator.Dungeon(startzahl, abschnitt, 10, Bausteine);
        var raum = WachtRaum.AusPlan(d.Raeume[d.Hauptweg[^1]], 0);
        var w = new WachtWelt(zahlen, raum, new Gerade(), startzahl, stufe: d.Schwierigkeit);
        var boss = Assert.Single(w.Gegner, g => g.Boss);
        boss.Tun = AschlingTun.Kommt;
        var wuerfel = new Random(startzahl);
        var saeulen = raum.Kreise.ToList();
        var falsch = 0;
        for (var i = 0; i < 60 * 40; i++)
        {
            if (i % 120 == 0)
            {
                // neben eine zufaellige Saeule (oder ein festes Ding), auf die Seite zum Boss hin
                var (ort, r) = saeulen[wuerfel.Next(saeulen.Count)];
                var zum = boss.Ort - ort;
                w.HeldNach(ort + ((zum.Length() < 0.01f ? Vector2.UnitX : Vector2.Normalize(zum)) * (r + Zahlen.Held.Radius + 0.05f)));
                w.HeldAuffuellen();
            }
            w.Schritt(default);
            if (boss.Hoehe <= 0 && !raum.Frei(boss.Ort, gestalt - 0.02f))
            {
                falsch++;
                // die erste Stelle steht in der Meldung des Tests
                if (zahlen == Zahlen) { Erster ??= $"{boss.BossTun} bei {boss.Ort}, Takt {i}"; }
            }
        }
        return falsch;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Boss_StehtNieMitSeinerGestaltInEinerSaeule_MitGegenprobe(int abschnitt)
    {
        // Weisung ARK-46 Fund 2: Gloeckner und Engel standen mit Glocke, Koerper oder Fluegeln in Saeulen
        var gestalt = Zahlen.Bosse[WachtWelt.Schluessel(WachtWelt.BossFuer((abschnitt * 10) + 10))].Platz;
        Assert.True(gestalt > Zahlen.Bosse[WachtWelt.Schluessel(WachtWelt.BossFuer((abschnitt * 10) + 10))].Radius + 0.2f);
        var (neu, alt) = (0, 0);
        foreach (var startzahl in new[] { 3, 5, 8, 13 })
        {
            neu += TakteInFestem(Zahlen, abschnitt, startzahl, gestalt);
            alt += TakteInFestem(OhnePlatz(), abschnitt, startzahl, gestalt);
        }
        Assert.True(neu == 0, Erster);
        // Gegenprobe: haelt sich der Boss nur mit dem Koerper fern, steckt seine Gestalt oft in Festem; die Pruefung schlaegt also an
        Assert.True(alt > 50, $"Gegenprobe zu schwach: nur {alt} Takte");
    }

    /// <summary>
    /// Ein Kampf, in dem sich der Held immer HINTER eine Saeule stellt (vom Boss aus gesehen) und oft weit weg: so springt der Donnerfuerst und
    /// stuerzt der Engel ueber die Saeule hinweg zu ihm. Zaehlt die Takte, in denen die Gestalt des Bosses eine Saeule, Mauer oder ein festes Ding
    /// beruehrt, am Boden UND in der Luft (Sprung, Sturz, Lauf), dazu wie oft er gesprungen oder gestuerzt ist.
    /// </summary>
    private static (int Falsch, int Fluege) BeruehrtFestes(int abschnitt, int startzahl, bool alt)
    {
        WachtWelt.AlteSprungRegelFuerTests.Value = alt;
        try
        {
            var d = WachtGenerator.Dungeon(startzahl, abschnitt, 10, Bausteine);
            var raum = WachtRaum.AusPlan(d.Raeume[d.Hauptweg[^1]], 0);
            var w = new WachtWelt(Zahlen, raum, new Gerade(), startzahl, stufe: d.Schwierigkeit);
            var boss = Assert.Single(w.Gegner, g => g.Boss);
            boss.Tun = AschlingTun.Kommt;
            var wuerfel = new Random(startzahl * 7);
            var saeulen = raum.Kreise.ToList();
            var (falsch, fluege) = (0, 0);
            var flog = false;
            for (var i = 0; i < 60 * 60; i++)
            {
                if (i % 90 == 0)
                {
                    // hinter eine zufaellige Saeule, auf die vom Boss abgewandte Seite, mal dicht dahinter, mal weit weg
                    var (ort, r) = saeulen[wuerfel.Next(saeulen.Count)];
                    var weg = ort - boss.Ort;
                    var hin = weg.Length() < 0.01f ? Vector2.UnitX : Vector2.Normalize(weg);
                    w.HeldNach(ort + (hin * (r + Zahlen.Held.Radius + 0.1f + (wuerfel.NextSingle() * 4))));
                    w.HeldAuffuellen();
                }
                w.Schritt(default);
                var fliegt = boss.BossTun == WachtBossTun.Fliegt;
                if (fliegt && !flog) { fluege++; }
                flog = fliegt;
                if (!raum.Frei(boss.Ort, boss.Platz - 0.02f)) { falsch++; }
            }
            return (falsch, fluege);
        }
        finally { WachtWelt.AlteSprungRegelFuerTests.Value = false; }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Boss_BeruehrtImSprungSturzUndLaufKeineSaeule_MitGegenprobe(int abschnitt)
    {
        // Weisung ARK-56 Fund 2: der Donnerfuerst sprang mitten durch eine Saeule (ARK-46 Fund 2 gilt auch fuer Angriffswege)
        var (neu, alt, fluege) = (0, 0, 0);
        foreach (var startzahl in new[] { 3, 5, 8, 13, 21, 34 })
        {
            var n = BeruehrtFestes(abschnitt, startzahl, alt: false);
            (neu, fluege) = (neu + n.Falsch, fluege + n.Fluege);
            alt += BeruehrtFestes(abschnitt, startzahl, alt: true).Falsch;
        }
        // er springt bzw. stuerzt weiterhin oft: die Pruefung laeuft ueber echte Angriffswege
        Assert.True(fluege > 20, $"nur {fluege} Spruenge oder Stuerze");
        Assert.Equal(0, neu);
        // Gegenprobe: mit der alten Regel (nur der Landeplatz frei) fliegt er durch Saeulen
        Assert.True(alt > 500, $"Gegenprobe zu schwach: nur {alt} Takte");
    }

    /// <summary>Der Gloeckner ruft an einer Stelle nahe Saeulen und Mauer: wie oft steht danach ein gerufener Aschling in seiner Gestalt oder in Festem?</summary>
    private static int GerufeneInDerGestalt(WachtZahlen zahlen, int startzahl)
    {
        var d = WachtGenerator.Dungeon(startzahl, 0, 10, Bausteine);
        var raum = WachtRaum.AusPlan(d.Raeume[d.Hauptweg[^1]], 0);
        var gestalt = Zahlen.Bosse["gloeckner"].Platz;
        var r = Zahlen.Aschling.Radius;
        var falsch = 0;
        foreach (var (ort, kr) in raum.Kreise.Take(6))
        {
            var w = new WachtWelt(zahlen, raum, new Gerade(), startzahl, stufe: d.Schwierigkeit);
            var boss = Assert.Single(w.Gegner, g => g.Boss);
            // Boss dicht an die Saeule, der Held vor ihm
            w.BossNach(boss, ort + new Vector2(kr + gestalt, 0));
            w.HeldNach(boss.Ort + new Vector2(2.2f, 0.4f));
            w.HeldAuffuellen();
            var vorher = w.Gegner.Where(g => !g.Boss).Select(g => g.Nr).ToHashSet();
            w.Erzwingen(boss, "ruf");
            var e = new List<WachtEreignis>();
            for (var i = 0; i < 400 && !e.Any(x => x.Art == WachtArt.BossRuf); i++) { w.Schritt(default); e.AddRange(w.Ereignisse); }
            Assert.Contains(e, x => x.Art == WachtArt.BossRuf);
            // gleich nach dem Ruf und die zwei Sekunden danach, in denen sie zum Helden laufen
            for (var i = 0; i < 120; i++)
            {
                foreach (var g in w.Gegner.Where(g => !g.Boss && !vorher.Contains(g.Nr)))
                {
                    if (Vector2.Distance(g.Ort, boss.Ort) < gestalt + r - 0.02f || !raum.Frei(g.Ort, r - 0.02f)) { falsch++; }
                }
                w.Schritt(default);
                w.HeldAuffuellen();
            }
        }
        return falsch;
    }

    [Fact]
    public void Ruf_AschlingeErscheinenAufFreierStelle_NieImBoss_MitGegenprobe()
    {
        // Weisung ARK-46 Fund 3: die gerufenen Aschlinge erschienen im Koerper des Gloeckners
        var (neu, alt) = (0, 0);
        foreach (var startzahl in new[] { 3, 5, 8 })
        {
            neu += GerufeneInDerGestalt(Zahlen, startzahl);
            alt += GerufeneInDerGestalt(OhnePlatz(), startzahl);
        }
        Assert.Equal(0, neu);
        Assert.True(alt > 20, $"Gegenprobe zu schwach: nur {alt}");
    }
}
