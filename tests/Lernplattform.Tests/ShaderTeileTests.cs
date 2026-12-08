using System.Numerics;
using System.Text.Json;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Merkmal = Lernplattform.Core.Spiel.Probe.ShaderTeile.Merkmal;

namespace Lernplattform.Tests;

/// <summary>
/// B-08 Punkt 1 (B3, Lenovo TB311FU Mali-G52): getrennte Programme fuer Boden, Haus und Baum. Jedes Netz bekommt den kleinsten Teil,
/// der keinen Code weglaesst, den einer seiner Bildpunkte braucht (Farbmarken, auch zwischen den Ecken gemischt). Bildgleich nach
/// Bauart; der Pixelvergleich alt gegen neu steht in der Meldung (OpenGL und Vulkan, vier Jahreszeiten, Tag und Nacht).
/// </summary>
public sealed class ShaderTeileTests
{
    private static float Gruen(int mat, float farbe = 0.5f) => (16f * (mat + 1)) + farbe;

    /// <summary>Netz aus Dreiecken mit je drei Farben (Gruen, Blau) je Ecke; Ort und Normale egal.</summary>
    private static ShaderTeil Teil(params (float G, float B)[][] dreiecke)
    {
        var ecken = new List<float>();
        var idx = new List<uint>();
        foreach (var d in dreiecke)
        {
            foreach (var (g, b) in d)
            {
                idx.Add((uint)(ecken.Count / Netz.Zahlen));
                ecken.AddRange([0, 0, 0, 0, 1, 0, 0.4f, g, b]);
            }
        }
        return ShaderTeile.Fuer(ecken.ToArray(), idx.ToArray(), Netz.Zahlen);
    }

    private static (float, float)[] Flach(int mat) => [(Gruen(mat), 0.3f), (Gruen(mat), 0.3f), (Gruen(mat), 0.3f)];

    private static int Gras => Texturen.Schicht("acg_Grass004");

    private static int Ziegel => Enumerable.Range(0, Texturen.Alle.Count).First(i => Texturen.Alle[i].Art == "ziegel");

    [Fact]
    public void Merkmale_JeMarke()
    {
        Assert.Equal(Merkmal.Keins, ShaderTeile.MerkmalVon(-1));
        Assert.Equal(Merkmal.Boden, ShaderTeile.MerkmalVon(Texturen.Wasser));
        Assert.Equal(Merkmal.Boden, ShaderTeile.MerkmalVon(Gras));
        Assert.Equal(Merkmal.Boden, ShaderTeile.MerkmalVon(Texturen.Schicht("acg_PavingStones081")));
        Assert.Equal(Merkmal.Boden, ShaderTeile.MerkmalVon(Texturen.Schicht("ph_clean_asphalt")));
        Assert.Equal(Merkmal.Fenster, ShaderTeile.MerkmalVon(ShaderTeile.Fenster));
        Assert.Equal(Merkmal.Fenster, ShaderTeile.MerkmalVon(ShaderTeile.Glas));
        Assert.Equal(Merkmal.Keins, ShaderTeile.MerkmalVon(Ziegel));
        Assert.Equal(Merkmal.Keins, ShaderTeile.MerkmalVon(Texturen.Dach));
        for (var t = 0; t < 4; t++)
        {
            Assert.Equal(Merkmal.Baum, ShaderTeile.MerkmalVon(Tannenersatz.Nadel + t));
        }
        for (var l = Laubersatz.Blatt; l <= Laubersatz.BlattFransen + 7; l++)
        {
            Assert.Equal(Merkmal.Baum, ShaderTeile.MerkmalVon(l));
        }
        // unbekannt hohe Marken: alles (volles Programm)
        Assert.Equal(Merkmal.Baum | Merkmal.Boden | Merkmal.Fenster, ShaderTeile.MerkmalVon(500));
    }

    [Fact]
    public void Wahl_KleinsterTeil()
    {
        Assert.Equal(ShaderTeil.Haus, ShaderTeile.AusMerkmalen(Merkmal.Keins));
        Assert.Equal(ShaderTeil.Haus, ShaderTeile.AusMerkmalen(Merkmal.Fenster));
        Assert.Equal(ShaderTeil.Boden, ShaderTeile.AusMerkmalen(Merkmal.Boden));
        Assert.Equal(ShaderTeil.Baum, ShaderTeile.AusMerkmalen(Merkmal.Baum));
        Assert.Equal(ShaderTeil.Voll, ShaderTeile.AusMerkmalen(Merkmal.Boden | Merkmal.Fenster));
        Assert.Equal(ShaderTeil.Voll, ShaderTeile.AusMerkmalen(Merkmal.Baum | Merkmal.Fenster));
        Assert.Equal(ShaderTeil.Voll, ShaderTeile.AusMerkmalen(Merkmal.Baum | Merkmal.Boden));
        // jeder Teil laesst genau die Merkmale weg, die er nicht hat
        Assert.Equal(Merkmal.Baum | Merkmal.Boden, ShaderTeile.Ohne(ShaderTeil.Haus));
        Assert.Equal(Merkmal.Keins, ShaderTeile.Ohne(ShaderTeil.Voll));
    }

    [Fact]
    public void Netz_FlacheMarken()
    {
        Assert.Equal(ShaderTeil.Haus, Teil(Flach(Ziegel), Flach(ShaderTeile.Fenster), [(0.2f, 0.3f), (0.4f, 0.1f), (0.9f, 0.9f)]));
        Assert.Equal(ShaderTeil.Boden, Teil(Flach(Gras), Flach(Texturen.Wasser), Flach(Ziegel)));
        Assert.Equal(ShaderTeil.Baum, Teil(Flach(Tannenersatz.Nadel), Flach(Laubersatz.Rinde + 3)));
        Assert.Equal(ShaderTeil.Voll, Teil(Flach(Gras), Flach(ShaderTeile.Fenster)));
        Assert.Equal(ShaderTeil.Voll, Teil(Flach(Laubersatz.Blatt), Flach(Gras)));
        // leeres Netz: Haus (kein Code wird gebraucht)
        Assert.Equal(ShaderTeil.Haus, Teil());
    }

    /// <summary>Gemischte Ecken: die Grafikkarte rechnet jede Marke dazwischen; Uferrand (zweite Marke auf Blau) ist Boden.</summary>
    [Fact]
    public void Netz_GemischteEcken_ZaehlenAlleMarkenDazwischen()
    {
        // Ziegel zu Dach-Marke (42): dazwischen liegen Glas und Fenster (40, 41), aber kein Boden (Wasser 43 liegt darueber) und kein Baum
        var zuDach = Teil([(Gruen(Ziegel), 0.3f), (Gruen(Texturen.Dach), 0.3f), (Gruen(Ziegel), 0.3f)]);
        Assert.Equal(ShaderTeil.Haus, zuDach);
        // ohne Marke (Farbe 0,4) zu Tanne: alle Marken 0 bis 44 moeglich -> Boden, Fenster und Baum -> voll
        Assert.Equal(ShaderTeil.Voll, Teil([(0.4f, 0.3f), (Gruen(Tannenersatz.Nadel), 0.3f), (0.4f, 0.3f)]));
        // Rand der Rechengenauigkeit: Farbe 0 genau an der Grenze (Marke Gras + 1) zaehlt die Marke darunter (Gras) mit
        var grenze = 16f * (Gras + 2);
        Assert.Equal(ShaderTeile.Merkmal.Keins, ShaderTeile.MerkmalVon(ShaderTeile.MarkeVon(grenze)));
        Assert.Equal(ShaderTeil.Boden, Teil([(grenze, 0.3f), (grenze, 0.3f), (grenze, 0.3f)]));
        Assert.Equal(ShaderTeil.Boden, Teil([(Gruen(Ziegel), 16f * (Gras + 1) + 0.5f), (Gruen(Ziegel), 0.3f), (Gruen(Ziegel), 0.3f)]));
        // Gegenprobe: dieselben Ecken einzeln flach waeren Haus
        Assert.Equal(ShaderTeil.Haus, Teil(Flach(Ziegel), Flach(Texturen.Dach)));
    }

    /// <summary>
    /// B-08 (1a, Weisung B-09): Kacheln teilen. Die Dreiecke, die nur Baum brauchen, kommen als eigene Gruppe hinter den Rest;
    /// ein Lauf geht nie ueber die Grenze, so zeichnet die Gruppe mit dem Baum-Programm und der Rest mit dem kleineren Teil.
    /// Gegenprobe: ohne Gruppe ist alles ein Lauf (wie bisher).
    /// </summary>
    [Fact]
    public void Kachel_BaeumeEigeneGruppe()
    {
        Netz Bauen()
        {
            var n = new Netz();
            void D(float x, int mat) => n.HinzuGitter([new(x, 0, 0), new(x + 1, 0, 0), new(x, 0, 1)], [Vector3.UnitY, Vector3.UnitY, Vector3.UnitY],
                new Vector3(0.4f, Gruen(mat), 0.3f), [0, 1, 2]);
            D(0, Tannenersatz.Nadel);
            D(0.2f, Gras);
            D(20, Gras);
            D(20.3f, Laubersatz.Rinde);
            return n;
        }
        var laeufe = new List<(int Start, int Anzahl)>();
        var geteilt = Bauen();
        geteilt.NachZellenOrdnen(8f, ShaderTeile.BaumGruppe);
        Assert.Equal([0, 0, 1, 1], geteilt.Zellen!.Select(z => z.Gruppe).ToArray());
        Netz.Laeufe(geteilt.Zellen, geteilt.Indizes.Count, Matrix4x4.Identity, true, laeufe);
        Assert.Equal([(0, 6), (6, 6)], laeufe);
        var ab = geteilt.Zellen![2].Start;
        Assert.Equal(ShaderTeil.Boden, ShaderTeile.Fuer(geteilt.EckenFeld, geteilt.IndizesFeld[..ab], Netz.Zahlen));
        Assert.Equal(ShaderTeil.Baum, ShaderTeile.Fuer(geteilt.EckenFeld, geteilt.IndizesFeld[ab..], Netz.Zahlen));
        // Gegenprobe: eine Gruppe, alle Zellen in einem Lauf, ganzes Netz voll
        var ganz = Bauen();
        ganz.NachZellenOrdnen(8f);
        Netz.Laeufe(ganz.Zellen, ganz.Indizes.Count, Matrix4x4.Identity, true, laeufe);
        Assert.Equal([(0, 12)], laeufe);
        Assert.Equal(ShaderTeil.Voll, ShaderTeile.Fuer(ganz.EckenFeld, ganz.IndizesFeld, Netz.Zahlen));
    }

    /// <summary>
    /// Fund im Pixelvergleich (B-08): das halb durchsichtige Haus war mit dem Haus-Programm unter Vulkan dunkler. Halb durchsichtige
    /// Netze nehmen darum immer das volle Programm (danach 80/80 Ansichten bytegleich, OpenGL und Vulkan).
    /// </summary>
    [Fact]
    public void Durchsichtig_ImmerVoll()
    {
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "StadtFlaeche.ShaderTeile.cs"));
        var teil = quelle[quelle.IndexOf("private HauptOrte? TeilAktiv(", StringComparison.Ordinal)..];
        teil = teil[..teil.IndexOf("_aufrufeTeil[t]++", StringComparison.Ordinal)];
        Assert.Contains("if (_hauptTeile[t] is null || _durchJetzt > 0.5f)", teil, StringComparison.Ordinal);
        Assert.Contains("t = 0;", teil, StringComparison.Ordinal);
    }

    /// <summary>Teilprogramme lassen nur Code weg: die Schalter sind nur "#define OHNE_..." vor der Jahreszeit (Quelle sonst gleich).</summary>
    [Fact]
    public void Schalter_NurWeglassen()
    {
        Assert.Equal("", ShaderTeile.Schalter(ShaderTeil.Voll));
        foreach (var t in new[] { ShaderTeil.Boden, ShaderTeil.Haus, ShaderTeil.Baum })
        {
            var zeilen = ShaderTeile.Schalter(t).Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(2, zeilen.Length);
            Assert.All(zeilen, z => Assert.Matches("^#define OHNE_(BAUM|BODEN|FENSTER) 1$", z));
        }
        var quelle = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "StadtFlaeche.Shader.cs"));
        Assert.Contains("ShaderTeile.Schalter(teil) + \"#define JZ \"", quelle, StringComparison.Ordinal);
        // jeder Schalter steht im Pixel-Shader nur als #ifndef (Code weglassen), nie als #ifdef (Code dazu)
        foreach (var name in new[] { "OHNE_BAUM", "OHNE_BODEN", "OHNE_FENSTER" })
        {
            Assert.Contains("#ifndef " + name, quelle, StringComparison.Ordinal);
            Assert.DoesNotContain("#ifdef " + name, quelle, StringComparison.Ordinal);
            Assert.DoesNotContain("#if defined(" + name, quelle, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Stadt 1 in allen Jahreszeiten: jedes Haus zeichnet mit dem Haus-Programm (Ziel von B3), die Baum-Saetze mit dem Baum-Programm,
    /// die Stadt (Boden, Strassen, Wasser) mit Boden oder voll. Die Zahlen je Teil stehen in der Ausgabe.
    /// </summary>
    [Theory]
    [MemberData(nameof(SpielInstanzenTests.Zeiten), MemberType = typeof(SpielInstanzenTests))]
    public void Stadt1_TeileJeNetz(Jahreszeit j, string? fest)
    {
        var szene = SpielInstanzenTests.Szene(j, fest);
        var f = szene.Vorbereiten();
        static ShaderTeil T(Netz n) => ShaderTeile.Fuer(n.EckenFeld, n.IndizesFeld, Netz.Zahlen);
        var haeuser = f.Haeuser.Values.Select(T).ToList();
        var saetze = f.Instanzen!.Saetze;
        var ausgabe = TestContext.Current.TestOutputHelper;
        ausgabe?.WriteLine($"{j}: Stadt {T(f.Stadt)}, fern {(f.StadtFern is { } sf ? T(sf) : null)}, Gruen {(f.Gruen is { } g ? T(g) : null)}, "
            + $"Haeuser {string.Join(", ", haeuser.GroupBy(t => t).Select(g2 => g2.Key + " " + g2.Count()))}, "
            + $"Saetze {string.Join(", ", saetze.Select(s => s.Modell + "=" + T(s.Nah)))}");
        Assert.All(f.Haeuser, h => Assert.True(T(h.Value) == ShaderTeil.Haus, h.Key.Id + ": " + T(h.Value)));
        Assert.All(saetze.Where(s => Tannenersatz.Streckung(s.Modell) is not null || Laubersatz.SatzHoehe(s.Modell) is not null),
            s => Assert.Equal(ShaderTeil.Baum, T(s.Nah)));
    }

    /// <summary>Vulkan: zu jedem Teilprogramm ein eingebautes SPIR-V; das Budget je Teil liegt unter dem des vollen Programms.</summary>
    [Fact]
    public void Spirv_TeileDa_UndKleiner()
    {
        var ordner = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "Vulkan", "spirv");
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(ordner, "programme.json")));
        var budgets = json.RootElement.GetProperty("programme").EnumerateObject()
            .Select(p => p.Value.GetProperty("budget"))
            .Select(b => (Teil: b.GetProperty("teil").GetString()!, Jz: b.GetProperty("jahreszeit").GetInt32(), Ohne: b.GetProperty("ohne_tex").GetBoolean(),
                Befehle: b.GetProperty("befehle").GetInt32(), OhneNm: b.GetProperty("ohne_nm").GetBoolean()))
            .ToList();
        // B-13: dieselbe Pruefung fuer die Programme ohne Normal-Maps (Niedrig), je gegen ihr eigenes volles Programm
        foreach (var nm in new[] { false, true })
        {
            for (var jz = 0; jz < 4; jz++)
            {
                var voll = budgets.Where(b => b.Jz == jz && !b.Ohne && b.OhneNm == nm && b.Teil == "voll").Max(b => b.Befehle);
                foreach (var t in new[] { "boden", "haus", "baum" })
                {
                    var teil = budgets.Where(b => b.Jz == jz && !b.Ohne && b.OhneNm == nm && b.Teil == t).ToList();
                    Assert.Equal(2, teil.Count);
                    Assert.All(teil, b => Assert.True(b.Befehle < voll * 0.8, $"{t} Jahreszeit {jz} (ohne Normal-Maps {nm}): {b.Befehle} nicht deutlich unter voll {voll}"));
                }
            }
        }
        // ohne Texturteile keine Teilprogramme
        Assert.All(budgets.Where(b => b.Ohne), b => Assert.Equal("voll", b.Teil));
    }
}
