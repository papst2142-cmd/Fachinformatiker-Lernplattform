using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.51.0 Tannen nach Nicos Vorbild (Weisungen P12-638 bis P12-644, Nico 04.12.2026: A1, A2, B1, B2 gemischt, Schnee und
/// Groesse abwechselnd, Verteilung P12-382 "a) Ja, so wie im Bild"). Abnahmesaetze:
/// <list type="bullet">
/// <item>"Nie mehr!": jedes Ersatzmodell hat hoechstens so viele Dreiecke wie heute, die Summe der Stadt auch, und die
/// gezeichneten Netze nah und fern sind nicht groesser als heute (Gegenprobe <see cref="Tannenersatz.AusFuerTests"/>).</item>
/// <item>Feste Zuteilung je Baum: gleiche Stadt = gleiche Wahl, alle vier Arten, beide Schnee-Stufen und beide Formen kommen
/// vor; die zwei grossen Gruppen behalten je eine Art (gy-pine A1, Nadelbaum B2) und werden weiter gemeinsam gezeichnet.</item>
/// <item>Instancing-Saetze unveraendert (gleiche Zahl, gleich viele Stuecke je Satz).</item>
/// <item>Die Marke der Nadeln steht nur an Tannen.</item>
/// <item>Die Wahl der grossen Gruppen rechnet der Shader mit derselben Formel wie <see cref="Tannenersatz.LageHash"/>.</item>
/// </list>
/// </summary>
public sealed class TannenersatzTests
{
    private static readonly string[] Modelle = ["gy-pine", "gy-pine-crooked", "wd-tree_4_a", "tree_large", "tree_small"];

    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static StadtSzene Szene(Jahreszeit j)
    {
        var f = AktiveFassung.Laden(Lesen);
        return StadtSzene.Bauen(f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt)), null, SpielGrafikTests.Bibliothek.Value, jahreszeit: j);
    }

    private static StadtSzene SzeneHeute(Jahreszeit j)
    {
        Tannenersatz.AusFuerTests = true;
        try
        {
            return Szene(j);
        }
        finally
        {
            Tannenersatz.AusFuerTests = false;
        }
    }

    private static List<ModellStueck> Tannen(StadtSzene sz) =>
        [.. sz.Stuecke.Concat(sz.GruenKlein?.Baeume ?? []).Where(s => Tannenersatz.IstTanne(s.Name))];

    private static bool IstNadel(float g) => g >= Texturen.Marke(Texturen.Tanne) && g < Texturen.Marke(Texturen.Tanne + 4);

    private static int Nadelecken(Netz n)
    {
        var e = n.EckenFeld;
        var zahl = 0;
        for (var i = 7; i < e.Length; i += 9)
        {
            zahl += IstNadel(e[i]) ? 1 : 0;
        }
        return zahl;
    }

    [Fact]
    public void JedesErsatzmodell_HoechstensSovielDreieckeWieHeute()
    {
        var g = SpielGrafikTests.Bibliothek.Value;
        foreach (var name in Modelle)
        {
            GrafikModell original;
            Tannenersatz.AusFuerTests = true;
            try
            {
                original = g.Modell(Tannenmodelle.Zeichnen(name))!;
            }
            finally
            {
                Tannenersatz.AusFuerTests = false;
            }
            foreach (var art in Tannenersatz.Arten)
            {
                foreach (var (mehr, schlank, wahl) in new[] { (false, false, false), (true, false, false), (false, true, false), (true, true, false), (false, false, true) })
                {
                    var m = Tannenersatz.Ersatz(original, art, mehr, schlank, wahl);
                    Assert.True(m.Dreiecke <= original.Dreiecke, $"{name} {Tannenersatz.Name(art)} mehr={mehr} schlank={schlank}: {m.Dreiecke} > {original.Dreiecke}");
                    Assert.True(m.Dreiecke > original.Dreiecke / 3, $"{name} {Tannenersatz.Name(art)}: nur {m.Dreiecke}");
                    // gleicher Fuss (Bueschel der untersten Lage haengen bis 0,1 tiefer, unter dem Boden)
                    Assert.True(m.Min.Y <= original.Min.Y + 0.001f && m.Min.Y >= original.Min.Y - 0.1f, $"{name}: Fuss {m.Min.Y}, heute {original.Min.Y}");
                    // Spitze nie ueber heute (Saeulen: runde Kuppe mit Spitze wie in P12-381 freigegeben, hoechstens 12 % hoeher)
                    Assert.True(m.Max.Y <= (original.Max.Y * (name.StartsWith("tree_", StringComparison.Ordinal) ? 1.12f : 1f)) + 0.001f, $"{name}: {m.Max.Y} > {original.Max.Y}");
                }
            }
        }
    }

    [Theory]
    [InlineData(Jahreszeit.Sommer)]
    [InlineData(Jahreszeit.Winter)]
    public void Stadt1_NieMehrAlsHeute_SaetzeGleich(Jahreszeit j)
    {
        var heute = SzeneHeute(j);
        var neu = Szene(j);
        var g = SpielGrafikTests.Bibliothek.Value;
        long summeHeute;
        Tannenersatz.AusFuerTests = true;
        try
        {
            summeHeute = Tannen(heute).Sum(s => (long)g.Modell(StadtSzene.TanneIn(s.Name, Jahreszeit.Sommer))!.Dreiecke);
        }
        finally
        {
            Tannenersatz.AusFuerTests = false;
        }
        var summeNeu = Tannen(neu).Sum(s => (long)neu.Zeichenmodell(s.Name, g.Modell(s.Name)!, s.Lage).Dreiecke);
        Assert.Equal(Tannen(heute).Count, Tannen(neu).Count);
        Assert.True(summeNeu <= summeHeute, $"Summe {summeNeu} > {summeHeute}");

        Tannenersatz.AusFuerTests = true;
        Instanzplan planHeute;
        int nahHeute, fernHeute;
        try
        {
            planHeute = heute.InstanzplanBauen();
            nahHeute = heute.NetzBauen(false, planHeute).Indizes.Count + (int)planHeute.Saetze.Sum(s => (long)s.DreieckeNah * s.Lagen.Length * 3);
            fernHeute = heute.NetzBauen(true, planHeute).Indizes.Count + (int)planHeute.Saetze.Sum(s => (long)s.DreieckeFern * s.Lagen.Length * 3);
        }
        finally
        {
            Tannenersatz.AusFuerTests = false;
        }
        var plan = neu.InstanzplanBauen();
        var nah = neu.NetzBauen(false, plan).Indizes.Count + (int)plan.Saetze.Sum(s => (long)s.DreieckeNah * s.Lagen.Length * 3);
        var fern = neu.NetzBauen(true, plan).Indizes.Count + (int)plan.Saetze.Sum(s => (long)s.DreieckeFern * s.Lagen.Length * 3);
        TestContext.Current.SendDiagnosticMessage($"{j}: Tannen {summeHeute} -> {summeNeu}, nah {nahHeute / 3} -> {nah / 3}, fern {fernHeute / 3} -> {fern / 3}, Saetze {planHeute.Saetze.Count} -> {plan.Saetze.Count}");
        Assert.True(nah <= nahHeute, $"nah {nah / 3} > {nahHeute / 3}");
        Assert.True(fern <= fernHeute, $"fern {fern / 3} > {fernHeute / 3}");
        // Instancing unveraendert: gleich viele Saetze mit gleich vielen Stuecken, die Tannen-Saetze bleiben Tannen
        Assert.Equal(planHeute.Saetze.Select(s => s.Lagen.Length), plan.Saetze.Select(s => s.Lagen.Length));
        Assert.Equal(planHeute.Saetze.Select(s => Tannenersatz.IstTanne(s.Modell)), plan.Saetze.Select(s => Tannenersatz.IstTanne(s.Modell)));
    }

    [Fact]
    public void Zuteilung_FestJeBaum_AllesKommtVor_GrosseGruppenGemeinsam()
    {
        var a = Szene(Jahreszeit.Sommer);
        var b = Szene(Jahreszeit.Winter);
        var namenA = Tannen(a).Select(s => (s.Name, Platz: Tannenersatz.Platz(s.Lage), Wahl: a.TannenWahl[Tannenersatz.Platz(s.Lage)])).ToList();
        Assert.Equal(namenA, Tannen(b).Select(s => (s.Name, Platz: Tannenersatz.Platz(s.Lage), Wahl: b.TannenWahl[Tannenersatz.Platz(s.Lage)])).ToList());
        Assert.Equal(42, namenA.Count);
        Assert.Equal(42, a.TannenWahl.Count);
        // eine Tanne steht im Garten von Zuhause und gehoert zum Netz des Hauses: sie bleibt wie heute (sonst aendert sich das
        // gebackene Licht der Stadt-Datei, Sollwert); alle anderen zeichnet das Spiel neu
        var imHaus = a.Haeuser.SelectMany(h => Enumerable.Range(h.StueckeVon, h.StueckeBis - h.StueckeVon))
            .Where(i => Tannenersatz.IstTanne(a.Stuecke[i].Name) && !a.Stuecke[i].Name.StartsWith("gy-", StringComparison.Ordinal)).ToList();
        Assert.Equal(["wd-tree_4_a"], imHaus.Select(i => a.Stuecke[i].Name));
        Assert.Equal(Tannenersatz.Arten, namenA.Select(n => n.Wahl.Art).Distinct().Order());
        // Namen bleiben (Pruefungen, Laternen, Licht sehen die heutigen Modelle)
        Assert.All(namenA, n => Assert.DoesNotContain("#", n.Name, StringComparison.Ordinal));
        // grosse Gruppen: gy-pine alle A1, Nadelbaum alle B2, Schnee und Form nach der Lage (wie die Grafikkarte)
        var gross = namenA.Where(n => n.Name is "gy-pine" or "wd-tree_4_a").ToList();
        Assert.Equal(22, gross.Count);
        Assert.All(gross, n => Assert.Equal(n.Name == "gy-pine" ? 11 : 22, n.Wahl.Art));
        Assert.All(gross, n => Assert.Equal(Tannenersatz.NachLage(n.Platz.X, n.Platz.Y), (n.Wahl.Mehr, n.Wahl.Schlank)));
        foreach (var teil in new[] { namenA, gross })
        {
            Assert.Contains(teil, n => n.Wahl.Mehr);
            Assert.Contains(teil, n => !n.Wahl.Mehr);
            Assert.Contains(teil, n => n.Wahl.Schlank);
            Assert.Contains(teil, n => !n.Wahl.Schlank);
        }
        // die Nadelbaeume werden weiter gemeinsam gezeichnet, im gemeinsamen Netz ihrer Art (ein Satz wie heute)
        var plan = a.InstanzplanBauen();
        var info = string.Join("; ", plan.Saetze.Select(s => $"{s.Ziel} {s.Modell} {s.Lagen.Length}"));
        var satz = Assert.Single(plan.Saetze, s => Tannenersatz.Streckung(s.Modell) is not null);
        Assert.True(satz.Modell == "wd-tree_4_a#W" && satz.Lagen.Length >= Instanzen.MindestLagen, info);
        // Nachbarn: der naechste Nachbar hat hoechstens bei einem Viertel der Baeume dieselbe Art
        var gleich = namenA.Count(n => namenA.Where(m => m != n).MinBy(m => Vector2.DistanceSquared(m.Platz, n.Platz)).Wahl.Art == n.Wahl.Art);
        Assert.True(gleich * 4 <= namenA.Count, $"gleiche Art beim naechsten Nachbarn: {gleich}");
    }

    [Fact]
    public void Marke_NurAnTannen()
    {
        foreach (var j in new[] { Jahreszeit.Sommer, Jahreszeit.Winter })
        {
            var heute = SzeneHeute(j);
            Tannenersatz.AusFuerTests = true;
            try
            {
                Assert.Equal(0, Nadelecken(heute.NetzBauen(false, Instanzplan.Leer)));
                Assert.Equal(0, Nadelecken(heute.NetzBauen(true, Instanzplan.Leer)));
            }
            finally
            {
                Tannenersatz.AusFuerTests = false;
            }
            var neu = Szene(j);
            var plan = neu.InstanzplanBauen();
            foreach (var s in plan.Saetze)
            {
                Assert.Equal(Tannenersatz.IstTanne(s.Modell), Nadelecken(s.Nah) > 0);
            }
            // im festen Netz: hoechstens die Ecken aller Tannen
            var tannenEcken = Tannen(neu).Sum(t => 3 * neu.Zeichenmodell(t.Name, SpielGrafikTests.Bibliothek.Value.Modell(t.Name)!, t.Lage).Dreiecke);
            var fest = Nadelecken(neu.NetzBauen(false, plan));
            Assert.True(fest > 0 && fest <= tannenEcken, $"{j}: {fest} Nadelecken, Tannen {tannenEcken}");
        }
    }

    [Fact]
    public void Shader_RechnetDieWahlWieDasProgramm()
    {
        // Umstieg Godot (GU-02): der Ecken-Shader der Saetze liegt in der Engine (StadtShaderQuellen.cs)
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Engine", "Spiel", "Probe", "StadtShaderQuellen.cs"));
        foreach (var teil in new[]
        {
            "ivec2 q = ivec2(floor(aLage3.xz * 8.0 + 0.5));",
            "uint h = ((uint(q.x) * 73856093u) ^ (uint(q.y) * 19349663u));",
            "h = (h + uint(uTanneSaat + 0.5)) * 2654435761u;",
            "((h >> 12u) & 1u) == 1u && m >= 45.0 && m <= 46.0",
            "((h >> 13u) & 1u) == 1u",
        })
        {
            Assert.Contains(teil, quelle, StringComparison.Ordinal);
        }
        // dieselbe Rechnung in C#: ganze Achtel (auch negativ), Ueberlauf wie die Grafikkarte (uint)
        var qx = -8;
        var qz = 3;
        var soll = unchecked(((((uint)qx * 73856093u) ^ ((uint)qz * 19349663u)) + 5u) * 2654435761u);
        Assert.Equal(soll, Tannenersatz.LageHash(-1f, 0.375f, 5));
        Assert.Equal(16f * 45, Texturen.Marke(Texturen.Tanne));
        Assert.True(Texturen.Wasser < Texturen.Tanne);
    }
}
