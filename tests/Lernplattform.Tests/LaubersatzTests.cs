using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.51.0 Laubbaeume (Weisungen P12-643 und P12-646, Nico 04.12.2026 16:01 MEZ: alle sechs Entwuerfe gemischt, Kanten glatt,
/// 8 von 15 bluehen). Abnahmesaetze:
/// <list type="bullet">
/// <item>"Nie mehr!": jedes Ersatzmodell hat hoechstens so viele Dreiecke wie heute (wd-tree_1_a 530, wd-tree_3_a 978), die Summe
/// der Stadt auch, und die gezeichneten Netze nah und fern sind nicht groesser als heute (Gegenprobe
/// <see cref="Laubersatz.AusFuerTests"/>).</item>
/// <item>Feste Zuteilung je Baum aus der Lage: gleiche Stadt = gleiche Wahl, in Stadt 1 kommen alle sechs Formen vor, genau 8 von
/// 15 Baeumen bluehen (4 rosa, 4 weiss), gut verteilt.</item>
/// <item>Instancing-Saetze unveraendert (gleiche Zahl, gleich viele Stuecke je Satz): die grosse Gruppe der Rundkronen behaelt
/// eine Form.</item>
/// <item>Die Marken der Laubbaeume stehen nur an Laubbaeumen.</item>
/// <item>Ton und Bluete im Instancing rechnet der Shader mit derselben Formel wie <see cref="Laubersatz.LageHash"/>.</item>
/// <item>Rueckfall ohne Grafikchip: ohne Texturen faellt nichts weg (kein Ausfransen), nur Farben.</item>
/// </list>
/// </summary>
public sealed class LaubersatzTests
{
    private static readonly string[] Modelle = ["wd-tree_1_a", "wd-tree_3_a"];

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

    private static T Heute<T>(Func<T> f)
    {
        Laubersatz.AusFuerTests = true;
        try
        {
            return f();
        }
        finally
        {
            Laubersatz.AusFuerTests = false;
        }
    }

    private static List<ModellStueck> Laub(StadtSzene sz) =>
        [.. sz.Stuecke.Concat(sz.GruenKlein?.Baeume ?? []).Where(s => Laubersatz.IstLaub(s.Name))];

    private static bool IstLaubMarke(float g) => g >= Texturen.Marke(Laubersatz.Blatt) && g < Texturen.Marke(Laubersatz.BlattFransen + 8);

    private static int Laubecken(Netz n)
    {
        var e = n.EckenFeld;
        var zahl = 0;
        for (var i = 7; i < e.Length; i += 9)
        {
            zahl += IstLaubMarke(e[i]) ? 1 : 0;
        }
        return zahl;
    }

    [Fact]
    public void JedesErsatzmodell_HoechstensSovielDreieckeWieHeute()
    {
        var g = SpielGrafikTests.Bibliothek.Value;
        Assert.Equal([530, 978], Modelle.Select(n => g.Modell(n)!.Dreiecke));
        foreach (var name in Modelle)
        {
            var original = g.Modell(name)!;
            for (var v = 1; v <= 6; v++)
            {
                var m = Laubersatz.Ersatz(original, v);
                Assert.True(m.Dreiecke <= original.Dreiecke, $"{name} {Laubersatz.Name(v)}: {m.Dreiecke} > {original.Dreiecke}");
                // gleicher Name, Stamm und Krone, kein Kugel-Netz: viele Bueschel (mindestens 40)
                Assert.Equal(name, m.Name);
                Assert.Same(original, Laubersatz.FuerFernform(m));
                Assert.Equal(v, Laubersatz.FormVon(m));
                Assert.True(m.Dreiecke >= original.Dreiecke - 40, $"{name} {Laubersatz.Name(v)}: nur {m.Dreiecke}");
            }
        }
    }

    [Theory]
    [InlineData(Jahreszeit.Fruehling)]
    [InlineData(Jahreszeit.Sommer)]
    [InlineData(Jahreszeit.Herbst)]
    [InlineData(Jahreszeit.Winter)]
    public void Stadt1_NieMehrAlsHeute_SaetzeGleich(Jahreszeit j)
    {
        var heute = Heute(() => Szene(j));
        var neu = Szene(j);
        var g = SpielGrafikTests.Bibliothek.Value;
        var summeHeute = Laub(heute).Sum(s => (long)g.Modell(s.Name)!.Dreiecke);
        var summeNeu = Laub(neu).Sum(s => (long)neu.Zeichenmodell(s.Name, g.Modell(s.Name)!, s.Lage).Dreiecke);
        Assert.Equal(15, Laub(neu).Count);
        Assert.Equal(10190, summeHeute);
        Assert.True(summeNeu <= summeHeute, $"Summe {summeNeu} > {summeHeute}");

        var (planHeute, nahHeute, fernHeute) = Heute(() =>
        {
            var p = heute.InstanzplanBauen();
            return (p, heute.NetzBauen(false, p).Indizes.Count + (int)p.Saetze.Sum(s => (long)s.DreieckeNah * s.Lagen.Length * 3),
                heute.NetzBauen(true, p).Indizes.Count + (int)p.Saetze.Sum(s => (long)s.DreieckeFern * s.Lagen.Length * 3));
        });
        var plan = neu.InstanzplanBauen();
        var nah = neu.NetzBauen(false, plan).Indizes.Count + (int)plan.Saetze.Sum(s => (long)s.DreieckeNah * s.Lagen.Length * 3);
        var fern = neu.NetzBauen(true, plan).Indizes.Count + (int)plan.Saetze.Sum(s => (long)s.DreieckeFern * s.Lagen.Length * 3);
        TestContext.Current.SendDiagnosticMessage($"{j}: Laub {summeHeute} -> {summeNeu}, nah {nahHeute / 3} -> {nah / 3}, fern {fernHeute / 3} -> {fern / 3}, Saetze {planHeute.Saetze.Count} -> {plan.Saetze.Count}");
        Assert.True(nah <= nahHeute, $"nah {nah / 3} > {nahHeute / 3}");
        Assert.True(fern <= fernHeute, $"fern {fern / 3} > {fernHeute / 3}");
        // Instancing unveraendert: gleich viele Saetze mit gleich vielen Stuecken, die Laub-Saetze bleiben Laub
        Assert.Equal(planHeute.Saetze.Select(s => s.Lagen.Length), plan.Saetze.Select(s => s.Lagen.Length));
        Assert.Equal(planHeute.Saetze.Select(s => Laubersatz.IstLaub(s.Modell)), plan.Saetze.Select(s => Laubersatz.IstLaub(s.Modell)));
        // im Sommer und Winter zeichnet die Grafikkarte die Rundkronen gemeinsam (wie heute), im Fruehling und Herbst keine
        Assert.Equal(j is Jahreszeit.Sommer or Jahreszeit.Winter, plan.Saetze.Any(s => Laubersatz.IstLaub(s.Modell)));
    }

    [Fact]
    public void Zuteilung_FestJeBaum_AlleSechsFormen_AchtBluehen()
    {
        var a = Szene(Jahreszeit.Sommer);
        var b = Szene(Jahreszeit.Winter);
        static Vector2 Platz(ModellStueck s) => new(s.Lage.M41, s.Lage.M43);
        var wahlA = Laub(a).Select(s => (s.Name, Platz: Platz(s), Form: a.LaubWahl[Platz(s)])).ToList();
        Assert.Equal(wahlA, Laub(b).Select(s => (s.Name, Platz: Platz(s), Form: b.LaubWahl[Platz(s)])).ToList());
        Assert.Equal(15, wahlA.Count);
        Assert.Equal(15, a.LaubWahl.Count);
        // gezeichnet wird die zugeteilte Form
        var g = SpielGrafikTests.Bibliothek.Value;
        Assert.All(Laub(a), s => Assert.Equal(a.LaubWahl[Platz(s)], Laubersatz.FormVon(a.Zeichenmodell(s.Name, g.Modell(s.Name)!, s.Lage))));
        // P12-650 (Nico a): alle 15 gemischt, auch die 10 Rundkronen der grossen Gruppe; jede Form hoechstens 4 Mal, alle sechs
        // kommen vor, auch in der Gruppe selbst; nahe Nachbarn (unter 4 m) haben verschiedene Formen
        static int HoechstensGleich(IEnumerable<int> formen) => formen.GroupBy(x => x).Max(x => x.Count());
        Assert.Equal([1, 2, 3, 4, 5, 6], wahlA.Select(w => w.Form).Distinct().Order());
        Assert.True(HoechstensGleich(wahlA.Select(w => w.Form)) <= 4, string.Join(",", wahlA.Select(w => w.Form)));
        Assert.Equal([1, 2, 3, 4, 5, 6], wahlA.Where(w => w.Name == "wd-tree_1_a").Select(w => w.Form).Distinct().Order());
        Assert.All(wahlA, w => Assert.Equal(Laubersatz.Variante(w.Platz.X, w.Platz.Y), w.Form));
        foreach (var p in wahlA)
        {
            Assert.DoesNotContain(wahlA, q => q != p && Vector2.Distance(p.Platz, q.Platz) < 4f && q.Form == p.Form);
        }
        // Gegenprobe Stand 808e878: dort behielt die grosse Gruppe der Rundkronen eine Form (10 x L2), das waere hier rot
        Assert.True(HoechstensGleich(wahlA.Select(w => w.Name == "wd-tree_1_a" ? 2 : w.Form)) > 4);
        // Bluete: genau 8 von 15, 4 rosa, 4 weiss, mehr als 6 m auseinander
        var bluete = wahlA.Select(w => (w.Platz, B: Laubersatz.Bluete(w.Platz.X, w.Platz.Y))).Where(w => w.B > 0).ToList();
        Assert.Equal(8, bluete.Count);
        Assert.Equal(4, bluete.Count(w => w.B == 1));
        Assert.Equal(4, bluete.Count(w => w.B == 2));
        foreach (var p in bluete)
        {
            foreach (var q in bluete.Where(q => q != p))
            {
                Assert.True(Vector2.Distance(p.Platz, q.Platz) > 6f, $"{p.Platz} {q.Platz}");
            }
        }
        // Herbstfarbe: mindestens sechs verschiedene Toene
        Assert.True(wahlA.Select(w => Laubersatz.Ton(w.Platz.X, w.Platz.Y)).Distinct().Count() >= 6);
        // die Saat ist die kleinste mit diesen Eigenschaften (siehe Laubersatz.Saat)
        Assert.Equal(77u, Laubersatz.Saat);
    }

    [Fact]
    public void Marke_NurAnLaubbaeumen()
    {
        foreach (var j in new[] { Jahreszeit.Sommer, Jahreszeit.Winter })
        {
            var heute = Heute(() => Szene(j));
            Heute(() =>
            {
                Assert.Equal(0, Laubecken(heute.NetzBauen(false, Instanzplan.Leer)));
                Assert.Equal(0, Laubecken(heute.NetzBauen(true, Instanzplan.Leer)));
                return 0;
            });
            var neu = Szene(j);
            var plan = neu.InstanzplanBauen();
            foreach (var s in plan.Saetze)
            {
                Assert.Equal(Laubersatz.IstLaub(s.Modell), Laubecken(s.Nah) > 0);
            }
            var laubEcken = Laub(neu).Sum(t => 3 * neu.Zeichenmodell(t.Name, SpielGrafikTests.Bibliothek.Value.Modell(t.Name)!, t.Lage).Dreiecke);
            var fest = Laubecken(neu.NetzBauen(false, plan));
            Assert.True(fest > 0 && fest <= laubEcken, $"{j}: {fest} Laubecken, Laubbaeume {laubEcken}");
            // die Haeuser (gebackenes Licht der Stadt-Datei) bleiben wie heute: keine Laub-Marke im Hausnetz
            foreach (var h in neu.Haeuser)
            {
                Assert.Equal(0, Laubecken(neu.HausNetz(h)));
            }
        }
    }

    /// <summary>
    /// P12-650: im gemeinsamen Netz der grossen Gruppe waehlt die Grafikkarte die Form je Baum wie <see cref="Laubersatz.Variante"/>
    /// und verformt die Krone mit den Werten der Form (Tabelle aus <see cref="Laubersatz.Verformung"/>); das Netz des Satzes ist
    /// die <see cref="Laubersatz.Satzform"/> (gleiche Dreiecke wie bisher).
    /// </summary>
    [Fact]
    public void Satz_WaehltFormJeBaumWieDasProgramm()
    {
        // Umstieg Godot (GU-02): der Ecken-Shader der Saetze liegt in der Engine (StadtShaderQuellen.cs), das Binden in der alten Zeichenflaeche (Kopie) bzw. in StadtRechnen (Godot)
        var quelle = AltesSpiel.FlaecheLesen("StadtFlaeche.Instanzen.cs")
            + File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Engine", "Spiel", "Probe", "StadtShaderQuellen.cs"));
        foreach (var teil in new[]
        {
            "hf = (hf + " + Laubersatz.Saat + "u) * 2654435761u;",
            "int lf = int(((hf >> 20u) & 15u) % 6u);",
            "private static readonly string InstanzEcke = LaubFormenQuelle() + ",
            "gl.Uniform1f(tanneOrte[5], !fern && Laubersatz.SatzHoehe(s.Satz.Modell) is { } lh ? lh : 0f);",
        })
        {
            Assert.Contains(teil, quelle, StringComparison.Ordinal);
        }
        // das Godot-Spiel gibt dieselbe Hoehe je Satz weiter
        Assert.Contains("Laubersatz.SatzHoehe(s.Modell) ?? 0f",
            File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "StadtRechnen.cs")), StringComparison.Ordinal);
        var g = SpielGrafikTests.Bibliothek.Value;
        foreach (var o in Modelle)
        {
            var original = g.Modell(o)!;
            for (var v = 1; v <= 6; v++)
            {
                Assert.Same(Laubersatz.Ersatz(original, Laubersatz.Satzform), Laubersatz.FuerSatz(Laubersatz.Ersatz(original, v)));
            }
            Assert.Equal(original.Max.Y, Laubersatz.SatzHoehe(o));
        }
        Assert.Null(Laubersatz.SatzHoehe("gy-pine"));
        // Tabelle = Werte der Formen (Breite, Ansatz, Oben, Unten; Ei, Lappen, Fransen L5/L6)
        var f = Enumerable.Range(1, 6).Select(Laubersatz.Verformung).ToList();
        Assert.Equal(6, f.Select(x => (x.Breite, x.KroneUnten, x.Oben, x.Unten, x.Ei, x.Lappen)).Distinct().Count());
        Assert.Equal([false, false, false, false, true, true], f.Select(x => x.Fransen));
    }

    [Fact]
    public void Shader_RechnetTonUndBlueteWieDasProgramm()
    {
        // Umstieg Godot (GU-02): der Ecken-Shader der Saetze liegt in der Engine (StadtShaderQuellen.cs), das Binden in der alten Zeichenflaeche (Kopie) bzw. in StadtRechnen (Godot)
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Engine", "Spiel", "Probe", "StadtShaderQuellen.cs"));
        foreach (var teil in new[]
        {
            "if (lm >= 47.5 && lm <= 71.5 && mod(lm - 48.0, 8.0) < 0.5) {",
            "h = (h + " + Laubersatz.Saat + "u) * 2654435761u;",
            "farbe.g += 16.0 * float((h >> 16u) & 7u);",
            "if (((h >> 24u) & 1u) == 1u) { farbe.b += ((h >> 25u) & 1u) == 1u ? 4.0 : 8.0; }",
        })
        {
            Assert.Contains(teil, quelle, StringComparison.Ordinal);
        }
        // dieselbe Rechnung in C#: ganze Achtel (auch negativ), Ueberlauf wie die Grafikkarte (uint)
        var qx = -8;
        var qz = 3;
        var soll = unchecked(((((uint)qx * 73856093u) ^ ((uint)qz * 19349663u)) + Laubersatz.Saat) * 2654435761u);
        Assert.Equal(soll, Laubersatz.LageHash(-1f, 0.375f));
        Assert.Equal((int)((soll >> 16) & 7u), Laubersatz.Ton(-1f, 0.375f));
        Assert.Equal(((soll >> 24) & 1u) == 0 ? 0 : ((soll >> 25) & 1u) == 1 ? 1 : 2, Laubersatz.Bluete(-1f, 0.375f));
        // Marken ueber den Tannen, alle Marken einer Ecke bleiben unter den Zusatz-Schichten nie belegt
        Assert.True(Texturen.Tanne + 3 < Laubersatz.Blatt && Laubersatz.Blatt + 8 == Laubersatz.Rinde && Laubersatz.Rinde + 8 == Laubersatz.BlattFransen);
    }

    [Fact]
    public void Rueckfall_OhneGrafikchip_NurFarbenOhneAusfransen()
    {
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Engine", "Spiel", "Probe", "StadtShaderQuellen.cs"));
        var von = quelle.IndexOf("if (mat >= cLaubBlatt && mat <= cLaubFransen + 7) {", StringComparison.Ordinal);
        Assert.True(von > 0);
        var mitTex = quelle.IndexOf("if (mitTex) {", von, StringComparison.Ordinal);
        var farben = quelle.IndexOf("vec3 tief0 = vec3(0.10, 0.20, 0.05);", von, StringComparison.Ordinal);
        Assert.True(mitTex > von && farben > mitTex);
        var block = quelle[von..farben];
        // jedes Wegfallen (Ausfransen, kahle Krone im Winter) liegt im Teil mit Texturen; ohne Grafikchip bleibt die Krone voll
        var discard = 0;
        for (var i = block.IndexOf("discard", StringComparison.Ordinal); i >= 0; i = block.IndexOf("discard", i + 1, StringComparison.Ordinal))
        {
            Assert.True(von + i > mitTex, "discard vor if (mitTex)");
            discard++;
        }
        Assert.Equal(2, discard);
    }
}
