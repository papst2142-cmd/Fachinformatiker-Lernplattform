using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Welle G5b (A 1.50.0, Weisung P12-597 Punkt 4, Fund von Chat „Gittermuster an den braunen Unterseiten des Nadelbaums“):
/// Baeume, Deko, Figuren und Fahrzeuge bekommen nie eine Textur. Kein Textur-Bit (Materialmarke auf dem Gruenanteil, ab 16)
/// auf Netzen, die keine Haeuser oder Boden sind (Gruen, Paket-Netze), und im Netz eines Hauses keines auf den Ecken eines Baums
/// oder einer Deko; im Netz der Stadt tragen nur Ecken am Boden eine Marke. Je Jahreszeit und mit Fest-Deko.
/// </summary>
public sealed class TexturMarkenNurHausTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static readonly Lazy<StadtFassung> Fassung = new(() => AktiveFassung.Laden(Lesen));

    private static StadtSzene Szene(string? fest, Jahreszeit j)
    {
        var f = Fassung.Value;
        return StadtSzene.Bauen(f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt)), null, SpielGrafikTests.Bibliothek.Value, fest, FestDekoTests.Daten.Value, j);
    }

    /// <summary>Ecken mit Materialmarke (Gruenanteil ab 15,5) eines Netzes, mit Ort.</summary>
    private static List<Vector3> Markiert(Netz? netz)
    {
        var aus = new List<Vector3>();
        if (netz is null)
        {
            return aus;
        }
        var e = netz.EckenFeld;
        for (var i = 0; i + Netz.Zahlen <= e.Length; i += Netz.Zahlen)
        {
            if (e[i + 7] > 15.5f)
            {
                aus.Add(new Vector3(e[i], e[i + 1], e[i + 2]));
            }
        }
        return aus;
    }

    /// <summary>Alle Ecken eines Modells an seiner Lage.</summary>
    private static IEnumerable<Vector3> Ecken(GrafikModell m, Matrix4x4 lage)
    {
        for (var i = 0; i + 2 < m.Ecken.Length; i += 3)
        {
            yield return Vector3.Transform(new Vector3(m.Ecken[i], m.Ecken[i + 1], m.Ecken[i + 2]), lage);
        }
    }

    private static bool KeinHausModell(string name) =>
        name.Contains("tree", StringComparison.Ordinal) || name.Contains("bush", StringComparison.Ordinal) || name.Contains("plant", StringComparison.Ordinal)
        || name.Contains("flower", StringComparison.Ordinal) || name.Contains("grass", StringComparison.Ordinal) || name.Contains("rock", StringComparison.Ordinal)
        || name.StartsWith("hw-", StringComparison.Ordinal) || name.StartsWith("xm-", StringComparison.Ordinal) || name.StartsWith("gy-", StringComparison.Ordinal)
        || name.StartsWith("figur", StringComparison.Ordinal);

    public static TheoryData<string?, Jahreszeit> Faelle => new()
    {
        { null, Jahreszeit.Sommer }, { null, Jahreszeit.Herbst }, { null, Jahreszeit.Winter }, { null, Jahreszeit.Fruehling },
        { "weihnachten", Jahreszeit.Winter }, { "halloween", Jahreszeit.Herbst },
    };

    [Theory]
    [MemberData(nameof(Faelle))]
    public void KeinTexturBit_AufNichtHausNetzen(string? fest, Jahreszeit j)
    {
        var sz = Szene(fest, j);
        var f = sz.Vorbereiten();
        // Gruen (Baeume, Buesche, Graeser der Stadt) und Paket-Netze (Laternen, Graveyard, Fest-Deko): nie eine Marke
        Assert.Empty(Markiert(f.Gruen));
        Assert.Empty(Markiert(f.PaketNah));
        Assert.Empty(Markiert(f.PaketFern));
        // Stadt: nur Boden (Strasse, Gehweg, Wiese, Park), also nur Ecken am Boden
        var hoch = Markiert(f.Stadt).Where(p => p.Y - sz.BodenHoehe(p.X, p.Z) > 0.12f).ToList();
        Assert.True(hoch.Count == 0, $"{hoch.Count} markierte Ecken im Netz der Stadt ueber dem Boden, erste {hoch.FirstOrDefault()}");
        // Haeuser: keine Marke auf den Ecken eines Baums oder einer Deko am Haus
        var grafik = SpielGrafikTests.Bibliothek.Value;
        var funde = new List<string>();
        foreach (var haus in sz.Haeuser)
        {
            var markiert = Markiert(f.Haeuser[haus]);
            if (markiert.Count == 0)
            {
                continue;
            }
            var raster = markiert.Select(p => (MathF.Round(p.X * 2000), MathF.Round(p.Y * 2000), MathF.Round(p.Z * 2000))).ToHashSet();
            for (var i = haus.StueckeVon; i < haus.StueckeBis; i++)
            {
                if (KeinHausModell(sz.Stuecke[i].Name) && grafik.Modell(sz.Stuecke[i].Name) is { } m)
                {
                    var treffer = Ecken(m, sz.Stuecke[i].Lage).Count(p => raster.Contains((MathF.Round(p.X * 2000), MathF.Round(p.Y * 2000), MathF.Round(p.Z * 2000))));
                    if (treffer > 0)
                    {
                        funde.Add($"{haus.Id}: {sz.Stuecke[i].Name} {treffer} Ecken");
                    }
                }
            }
        }
        Assert.True(funde.Count == 0, string.Join("\n", funde));
    }

    /// <summary>
    /// Gegenproben: die Pruefung findet Marken, wo welche sind (Boden der Stadt, Haeuser); mit den Marken wie vor dem Fund
    /// bekam im Winter der Nadelbaum am Haus „zuhause“ Dach- und Wandmarken (so wurde der Fund belegt).
    /// </summary>
    [Fact]
    public void Gegenprobe_MarkenSindDa_UndAlterFundAmBaum()
    {
        var sz = Szene(null, Jahreszeit.Sommer);
        var f = sz.Vorbereiten();
        Assert.NotEmpty(Markiert(f.Stadt));
        Assert.Contains(sz.Haeuser, h => Markiert(f.Haeuser[h]).Count > 0);
        StadtSzene.TexturAlteMarkenFuerTests = true;
        try
        {
            var alt = Szene(null, Jahreszeit.Winter);
            var fa = alt.Vorbereiten();
            var haus = alt.Haeuser.Single(h => h.Id == "zuhause");
            var raster = Markiert(fa.Haeuser[haus]).Select(p => (MathF.Round(p.X * 2000), MathF.Round(p.Y * 2000), MathF.Round(p.Z * 2000))).ToHashSet();
            var baum = Enumerable.Range(haus.StueckeVon, haus.StueckeBis - haus.StueckeVon).First(i => alt.Stuecke[i].Name == "wd-tree_4_a");
            var m = SpielGrafikTests.Bibliothek.Value.Modell("wd-tree_4_a")!;
            Assert.Contains(Ecken(m, alt.Stuecke[baum].Lage), p => raster.Contains((MathF.Round(p.X * 2000), MathF.Round(p.Y * 2000), MathF.Round(p.Z * 2000))));
        }
        finally
        {
            StadtSzene.TexturAlteMarkenFuerTests = false;
        }
    }

    /// <summary>Die Liste der Modelle ohne Textur: Baeume, Deko, Figuren, Fahrzeuge ja; Haeuser und Bauteile nein.</summary>
    [Fact]
    public void OhneTextur_BaeumeDekoFigurenFahrzeuge_NichtHaeuser()
    {
        foreach (var n in new[] { "wd-tree_4_a", "tree_large", "xm-christmas_tree_decorated", "hw-pumpkin", "gy-lantern", "figur", "figur-sitzen00", "car-taxi", "bus", "pottedPlant", "fest-x", "train-lok" })
        {
            Assert.True(Texturen.OhneTextur(n), n);
        }
        foreach (var n in new[] { "house_type03", "building-a", "kaufhaus", "desk" })
        {
            Assert.False(Texturen.OhneTextur(n), n);
        }
    }
    /// <summary>Bitumen-Schichten (Marke ueber den Gruenanteil, Texturen.Lesen) in allen Hausnetzen einer Szene.</summary>
    private static int BitumenEcken(StadtSzene sz)
    {
        var f = sz.Vorbereiten();
        var zahl = 0;
        foreach (var haus in sz.Haeuser)
        {
            if (f.Haeuser[haus] is not { } netz)
            {
                continue;
            }
            var e = netz.EckenFeld;
            for (var i = 0; i + Netz.Zahlen <= e.Length; i += Netz.Zahlen)
            {
                zahl += Texturen.Lesen(new Vector3(e[i + 6], e[i + 7], e[i + 8])).Schicht == Texturen.Bitumen ? 1 : 0;
            }
        }
        return zahl;
    }

    /// <summary>
    /// A 1.50.0 (Nico 03.12.2026 20:01 MEZ, Karte „Ohne Bitumen, Daecher wie heute“): kein Dach bekommt von selbst Bitumen; alle
    /// Daecher richtet A 1.51.0 (Weisung P12-609). Gegenprobe: mit der alten Regel (BitumenFuerTests) gibt es Bitumen-Ecken.
    /// </summary>
    [Fact]
    public void KeinBitumen_AufDaechern_GegenprobeAlteRegel()
    {
        Assert.Equal(0, BitumenEcken(Szene(null, Jahreszeit.Sommer)));
        StadtSzene.BitumenFuerTests = true;
        try
        {
            Assert.True(BitumenEcken(Szene(null, Jahreszeit.Sommer)) > 100);
        }
        finally
        {
            StadtSzene.BitumenFuerTests = false;
        }
    }
}
