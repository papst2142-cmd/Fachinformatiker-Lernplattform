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
        var alle = new List<(string, BauFund)>();
        var schon = new HashSet<(char, string, int, int)>();
        // A 1.52.0 (Weisung P12-688): die Hausnetze aller Staende aus einem gemeinsamen Vorrat (Schluessel mit den Gegenproben),
        // gleich wie ohne Vorrat (Test Stadt1_Vorrat_BytegleichOhneVorrat)
        var alt = StadtSzene.HausNetzVorratFuerTests;
        StadtSzene.HausNetzVorratFuerTests = true;
        try
        {
            foreach (var (name, sz) in Stadt1Szenen())
            {
                foreach (var f in sz.Baupruefen())
                {
                    if (schon.Add((f.Art, f.Haus, (int)MathF.Round(f.Ort.X * 20), (int)MathF.Round(f.Ort.Z * 20))))
                    {
                        alle.Add((name, f));
                    }
                }
            }
        }
        finally
        {
            StadtSzene.HausNetzVorratFuerTests = alt;
        }
        return alle;
    }

    /// <summary>
    /// Alle Orte von Stadt 1: die Staende der Wohnungen und Stufen und der Probestand des Werkzeugs (zeigt jeden Ort, auch das
    /// Stellwerk), je Stand die Szene (Sommer).
    /// </summary>
    private static IEnumerable<(string Name, StadtSzene Szene)> Stadt1Szenen()
    {
        var bib = SpielGrafikTests.Bibliothek.Value;
        var f0 = AktiveFassung.Laden(Lesen);
        var stadt = f0.StadtFuer(f0.MitKarte(SpielInhaltTests.Inhalt));
        foreach (var (name, stand) in DaecherTests.Staende().Select(x => (x.Name, (ISpielSicht)x.Stand))
            .Append(("Probestand (alle Orte)", SpielKern.Regeln.Probestand(stadt.Inhalt))))
        {
            yield return (name, StadtSzene.Bauen(stadt, stand, bib, null, null));
        }
    }

    /// <summary>
    /// A 1.52.0 (Weisung P12-688): der Vorrat der Hausnetze aendert nichts. Je Stand von Stadt 1, Sommer und Winter, jedes Haus: das
    /// Netz aus dem Vorrat ist bytegleich zum frisch gebauten (Ecken und Indizes). Gegenprobe: mit abgeschaltetem Fix (P682T, offene
    /// Stufen) gibt der Vorrat nicht das Netz mit Fix zurueck (die Gegenproben gehoeren zum Schluessel).
    /// </summary>
    [Fact]
    public void Stadt1_Vorrat_BytegleichOhneVorrat()
    {
        // die Zahl aus dem Vorrat haengt sonst davon ab, welche Tests den prozessweiten Vorrat vorher fuellten (Lauf 1477)
        StadtSzene.PruefVorratLeerenFuerTests();
        var alt = StadtSzene.HausNetzVorratFuerTests;
        StadtSzene.HausNetzVorratFuerTests = true;
        try
        {
            var netze = 0;
            var uebernommen = 0;
            var gesehen = new HashSet<Netz>(ReferenceEqualityComparer.Instance);
            StadtSzene? erste = null;
            StadtSzene? letzte = null;
            foreach (var (name, sommer) in Stadt1Szenen())
            {
                erste ??= sommer;
                letzte = sommer;
                foreach (var sz in (StadtSzene[])[sommer, sommer.MitJahreszeit(Jahreszeit.Winter)])
                {
                    foreach (var haus in sz.Haeuser)
                    {
                        var ausVorrat = sz.PruefNetzFuerTests(haus);
                        uebernommen += gesehen.Add(ausVorrat) ? 0 : 1;
                        NetzGleich(sz.HausNetz(haus), ausVorrat, $"{name}, {sz.Jahreszeit}, {haus.Id}");
                        netze++;
                    }
                }
            }
            Assert.True(netze > 100 && uebernommen > netze / 2, $"{netze} Netze, {uebernommen} aus dem Vorrat");
            // Gegenprobe: ohne Fix P682T ein anderes Netz (nicht das gemerkte mit Fix), gleich dem frisch gebauten ohne Fix
            var anders = 0;
            foreach (var haus in erste!.Haeuser)
            {
                var mit = erste.PruefNetzFuerTests(haus);
                var ohne = Ohne("P682T", () => erste.PruefNetzFuerTests(haus));
                Ohne("P682T", () => { NetzGleich(erste.HausNetz(haus), ohne, "ohne P682T, " + haus.Id); return 0; });
                anders += mit.EckenFeld.SequenceEqual(ohne.EckenFeld) && mit.IndizesFeld.SequenceEqual(ohne.IndizesFeld) ? 0 : 1;
            }
            Assert.True(anders > 0, "ohne P682T kein Haus anders: der Vorrat gaebe das Netz mit Fix zurueck");
            // Funde (Probestand, alle Orte): mit Vorrat (schon gefuellt) gleich wie ohne, auch mit abgeschalteten Fixen
            static string Text(List<BauFund> f) => string.Join("\n", f.Select(x => x.ToString()));
            foreach (var ohne in (string?[])[null, "P680K", "P682T"])
            {
                var mitVorrat = Ohne(ohne ?? "", () => Text(letzte!.Baupruefen()));
                StadtSzene.HausNetzVorratFuerTests = false;
                var ohneVorrat = Ohne(ohne ?? "", () => Text(letzte!.Baupruefen()));
                StadtSzene.HausNetzVorratFuerTests = true;
                Assert.Equal(ohneVorrat, mitVorrat);
            }
            Assert.NotEqual(Text(letzte!.Baupruefen()), Ohne("P680K", () => Text(letzte!.Baupruefen())));
        }
        finally
        {
            StadtSzene.HausNetzVorratFuerTests = alt;
        }
    }

    private static void NetzGleich(Netz a, Netz b, string fall)
    {
        Assert.True(System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.EckenFeld).SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.EckenFeld)), fall + ": Ecken");
        Assert.True(System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.IndizesFeld).SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.AsBytes(b.IndizesFeld)), fall + ": Indizes");
    }
}
