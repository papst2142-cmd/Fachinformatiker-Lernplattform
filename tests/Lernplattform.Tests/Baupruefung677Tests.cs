using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>A 1.52.0 (Weisungen P12-677, P12-682): Bauprüfung aller Gebaeude von Stadt 1 (alle Staende, Sommer und Winter) und Gegenproben.</summary>
[Collection("Einzelstart")]
public sealed class Baupruefung677Tests
{
    private static Teil Q(float x1, float y1, float z1, float x2, float y2, float z2, Vector3 f) => new(TeilArt.Quader, x1, y1, z1, x2, y2, z2, f);
    private static readonly Vector3 Wand = new(0.69f, 0.66f, 0.62f);
    private static Netz N(params Teil[] teile)
    {
        var n = new Netz();
        foreach (var t in teile)
        {
            n.Hinzu(t);
        }
        return n;
    }
    private static Vector3 M(Vector3 f, int schicht) => f + new Vector3(0, Texturen.Marke(schicht), 0);
    private static List<char> Arten(Netz n, Jahreszeit j, IReadOnlyList<StadtTuer>? t = null, Netz? sommer = null) =>
        Baupruefung.Pruefen("probe", n, j, t, null, sommer).Select(f => f.Art).ToList();

    [Fact]
    public void Art_c_Schnee_GanzOderGarNicht()
    {
        var schnee = Jahreszeitfarben.Schnee(0.95f);
        Assert.DoesNotContain('c', Arten(N(Q(0, 0, 0, 1, 1, 1, schnee), Q(1, 0, 0, 2, 1, 1, schnee)), Jahreszeit.Winter));
        // Gegenprobe: eine Dachflaeche halb weiss, halb ohne Schnee
        Assert.Contains('c', Arten(N(Q(0, 0, 0, 1, 1, 1, schnee), Q(1, 0, 0, 2, 1, 1, Wand)), Jahreszeit.Winter));
    }

    [Fact]
    public void Art_d_Pflanzen_ImWinterMitSchnee()
    {
        var gruen = new Vector3(0.2f, 0.6f, 0.25f);
        var sommer = N(Q(0, 0, 0, 0.3f, 0.3f, 0.3f, gruen));
        Assert.DoesNotContain('d', Arten(N(Q(0, 0, 0, 0.3f, 0.3f, 0.3f, Jahreszeitfarben.Schnee(0.95f))), Jahreszeit.Winter, null, sommer));
        // Gegenprobe: Busch im Winter oben gruen
        Assert.Contains('d', Arten(N(Q(0, 0, 0, 0.3f, 0.3f, 0.3f, gruen)), Jahreszeit.Winter, null, sommer));
    }

    [Fact]
    public void Art_e_Nische_NebenDerTuer()
    {
        // Wand nach +x bei x = 1; Tuer bei z = 0; neben ihr (z 0,5 bis 0,8) eine 3 cm tiefe Nische, 0,5 hoch
        var tuer = new StadtTuer("probe", new Vector2(1, 0), new Vector2(1, 0), new Vector2(3, 0), false, 0.44f);
        var glatt = N(Q(0, 0, -1, 1, 1, 1, Wand));
        Assert.DoesNotContain('e', Arten(glatt, Jahreszeit.Sommer, [tuer]));
        var nische = N(Q(0, 0, -1, 1, 1, 0.5f, Wand), Q(0, 0.5f, 0.5f, 1, 1, 0.8f, Wand), Q(0, 0, 0.5f, 0.97f, 0.5f, 0.8f, Wand), Q(0, 0, 0.8f, 1, 1, 1, Wand));
        Assert.Contains('e', Arten(nische, Jahreszeit.Sommer, [tuer]));
    }

    [Fact]
    public void Art_f_SchwebendesTeil()
    {
        Assert.DoesNotContain('f', Arten(N(Q(0, 0, 0, 1, 1, 1, Wand), Q(0.2f, 1, 0.2f, 0.4f, 1.3f, 0.4f, Wand)), Jahreszeit.Sommer));
        // Gegenprobe: Kasten 5 cm vor der Wand in der Luft
        Assert.Contains('f', Arten(N(Q(0, 0, 0, 1, 1, 1, Wand), Q(1.05f, 0.5f, 0.2f, 1.1f, 0.8f, 0.4f, Wand)), Jahreszeit.Sommer));
    }

    [Fact]
    public void Art_g_GlasNieWand()
    {
        var glas = new Vector3(0.4f, 0.55f, 0.9f);
        var wand = Texturen.Schicht("acg_Plaster003");
        Assert.DoesNotContain('g', Arten(N(Q(0, 0, 0, 1, 1, 1, M(Wand, wand)), Q(1, 0.2f, 0.2f, 1.01f, 0.6f, 0.6f, M(glas, Texturen.Glas))), Jahreszeit.Sommer));
        Assert.Contains('g', Arten(N(Q(0, 0, 0, 1, 1, 1, M(glas, wand))), Jahreszeit.Sommer));
        Assert.Contains('g', Arten(N(Q(0, 0, 0, 1, 1, 1, M(Wand * 0.5f, Texturen.Glas))), Jahreszeit.Sommer));
    }

    [Fact]
    public void Art_h_RandOhneDachtextur()
    {
        var dach = new Vector3(0.3f, 0.3f, 0.32f);
        // Variante b: nur die Oberseite traegt Bitumen
        Assert.DoesNotContain('h', Arten(N(Q(0, 0, 0, 1, 0.05f, 1, dach)), Jahreszeit.Sommer));
        Assert.Contains('h', Arten(N(Q(0, 0, 0, 1, 0.05f, 1, M(dach, Texturen.Bitumen))), Jahreszeit.Sommer));
    }

    /// <summary>Gegenprobe (Regel P12-678): die Fixe <paramref name="ohne"/> (durch Komma getrennt) abgeschaltet, dann <paramref name="tun"/>.</summary>
    internal static T Ohne<T>(string ohne, Func<T> tun)
    {
        var alt = Gegenprobe.OhneFuerTests;
        Gegenprobe.OhneFuerTests = ohne;
        try
        {
            return tun();
        }
        finally
        {
            Gegenprobe.OhneFuerTests = alt;
        }
    }

    [Fact]
    public void Stadt1_AlleGebaeude_SommerUndWinter_KeinFehler()
    {
        var funde = Stadt1();
        var rot = funde.Where(f => !f.Fund.Modell).Select(f => $"{f.Fund.Art} {f.Fund.Haus} [{f.Stand}] {f.Fund.Text} bei {f.Fund.Ort}").ToList();
        Assert.True(rot.Count == 0, string.Join("\n", rot.Take(40)));
        // Modellfehler, die nur Nico im Werkzeug loesen kann (Hinweis, nicht rot): genau diese
        Assert.Equal(["f gewerbehof", "f gewerbehof"], funde.Where(f => f.Fund.Modell).Select(f => $"{f.Fund.Art} {f.Fund.Haus}").ToList());
    }

    [Fact]
    public void Stadt1_Gegenprobe_a_b_OhneFlaechenregel()
    {
        // P12-680: ohne die Regel "eine Flaeche, ein Aussehen" (P680K), sonst repariert sie die Flaechen schon
        var arten = Ohne("P680K,c", () => Stadt1().Select(f => f.Fund.Art).ToList());
        Assert.Contains('a', arten);
        Assert.Contains('b', arten);
    }

    [Fact]
    public void Stadt1_Gegenprobe_B3_BuschOhneEckenregel()
    {
        // P12-676 B3 (Regel P12-678): ohne die Pflanzen-Regel am Haus (p3) hat der Busch am Loft einen Verlauf weiss-gruen
        Assert.Contains(Ohne("p3", Stadt1), f => f.Fund.Haus == "zuhause" && f.Fund.Art is 'c' or 'd' && f.Stand.Contains("loft", StringComparison.Ordinal));
    }

    [Fact]
    public void Stadt1_Gegenprobe_i_TraufeImWinterGruen()
    {
        // Rueckfall Entwurf 3 (Bildpruefung): die Pflanzen-Regel B3 auch fuer Unterseiten (i) faerbt Traufen am Gewerbehof im Winter gruen.
        // P12-684: die Traufe hat eine Dachfarbe der Modelle; seit P684D (Dachfarbe nie Pflanze unten) deckt diese Regel den Fall mit,
        // darum beide aus (seit dem Bauvorrat-Schluessel mit Gegenproben rechnet die Gegenprobe wirklich neu)
        Assert.Contains(Ohne("i,P684D", Stadt1), f => f.Fund.Art == 'i' && f.Fund.Haus == "gewerbehof");
    }

    [Fact]
    public void Stadt1_Gegenprobe_P684K_SockelleisteHalbGedeckt()
    {
        // P12-684 (Regel P12-678): ohne "ganze kleine Flaeche nimmt das Aussehen des deckenden Teils" hat die Sockelleiste am
        // Gewerbehof (Stufe 4, 8 cm hoch) zwei Aussehen (Putz und ohne Textur)
        Assert.Contains(Ohne("P684K", Stadt1), f => f.Fund.Art == 'k' && f.Fund.Haus == "gewerbehof" && f.Fund.Ort.Y < 0.3f);
    }

    [Fact]
    public void Stadt1_Gegenprobe_c_AlteSchneeregel()
    {
        Assert.Contains('c', Ohne("P676ALT", Stadt1).Select(f => f.Fund.Art));
    }

    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    internal static List<(string Stand, BauFund Fund)> Stadt1()
    {
        var bib = SpielGrafikTests.Bibliothek.Value;
        var f0 = AktiveFassung.Laden(Lesen);
        var stadt = f0.StadtFuer(f0.MitKarte(SpielInhaltTests.Inhalt));
        var alle = new List<(string, BauFund)>();
        var schon = new HashSet<(char, string, int, int)>();
        // alle Orte: die Staende der Wohnungen und Stufen und der Probestand des Werkzeugs (zeigt jeden Ort, auch das Stellwerk)
        foreach (var (name, stand) in DaecherTests.Staende().Select(x => (x.Name, (ISpielSicht)x.Stand))
            .Append(("Probestand (alle Orte)", SpielKern.Regeln.Probestand(stadt.Inhalt))))
        {
            var sz = StadtSzene.Bauen(stadt, stand, bib, null, null);
            foreach (var f in sz.Baupruefen())
            {
                if (schon.Add((f.Art, f.Haus, (int)MathF.Round(f.Ort.X * 20), (int)MathF.Round(f.Ort.Z * 20))))
                {
                    alle.Add((name, f));
                }
            }
        }
        return alle;
    }
}
