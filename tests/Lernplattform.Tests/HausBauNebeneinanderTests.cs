using System.Runtime.InteropServices;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.52.0: die Hausnetze entstehen nebeneinander auf allen Kernen (<see cref="StadtSzene.Vorbereiten"/> und
/// <see cref="StadtSzene.KachelVorbereiten(Stadtteile.Kachel)"/>). Jedes Netz ist bytegleich mit dem Bau nacheinander
/// (<see cref="StadtSzene.HausBauNacheinanderFuerTests"/>): Stadt 1 in allen Staenden (Sommer, Winter mit Weihnachten), die
/// anderen Feste in ihrer Jahreszeit, dazu die Testkarte (ganze Stadt und jede Kachel).
/// </summary>
public sealed class HausBauNebeneinanderTests
{
    private static readonly Lazy<Stadt> NicoStadt = new(() =>
    {
        var f = AktiveFassung.Laden(n => File.Exists(Path.Combine(Pfade.Wurzel, n)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, n)) : null);
        return f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt));
    });

    public static TheoryData<int> StufenNummern()
    {
        var d = new TheoryData<int>();
        for (var i = 0; i < TuerenNicoStadtTests.Stufen.Count; i++)
        {
            d.Add(i);
        }
        return d;
    }

    [Theory]
    [MemberData(nameof(StufenNummern))]
    public void Stadt1_JedeStufe_SommerUndWinter_Bytegleich(int stufe)
    {
        var st = TuerenNicoStadtTests.Stufen[stufe];
        foreach (var (jz, fest) in new (Jahreszeit, string?)[] { (Jahreszeit.Sommer, null), (Jahreszeit.Winter, Festzeit.Weihnachten) })
        {
            VorbereitenGleich(() => StadtSzene.Bauen(NicoStadt.Value, TuerenNicoStadtTests.Stand(st), SpielGrafikTests.Bibliothek.Value, fest,
                FestDekoTests.Daten.Value, jz), $"{st.Name}, {jz}");
        }
    }

    [Fact]
    public void Stadt1_AndereFesteUndJahreszeiten_Bytegleich()
    {
        var st = TuerenNicoStadtTests.Stufen[^1];
        foreach (var (jz, fest) in new (Jahreszeit, string?)[]
        {
            (Jahreszeit.Herbst, Festzeit.Halloween), (Jahreszeit.Winter, Festzeit.Silvester), (Jahreszeit.Fruehling, Festzeit.Ostern),
            (Jahreszeit.Herbst, null), (Jahreszeit.Fruehling, null),
        })
        {
            VorbereitenGleich(() => StadtSzene.Bauen(NicoStadt.Value, TuerenNicoStadtTests.Stand(st), SpielGrafikTests.Bibliothek.Value, fest,
                FestDekoTests.Daten.Value, jz), $"{fest}, {jz}");
        }
    }

    [Fact]
    public void Testkarte_GanzUndJedeKachel_Bytegleich()
    {
        var spiel = SpielTestkarteTests.Testkarte.Value;
        foreach (var jz in (Jahreszeit[])[Jahreszeit.Sommer, Jahreszeit.Winter])
        {
            StadtSzene Neu() => StadtSzene.Bauen(spiel.Stadt, spiel.Ablauf.Stand, SpielGrafikTests.Bibliothek.Value, null, null, jz);
            VorbereitenGleich(Neu, $"Testkarte, {jz}");
            var (alt, neu) = (Neu(), Neu());
            var kacheln = Stadtteile.Alle(neu.Breite, neu.Tiefe).ToList();
            var mitHaus = 0;
            foreach (var k in kacheln)
            {
                var n = neu.KachelVorbereiten(k);
                StadtSzene.HausBauNacheinanderFuerTests = true;
                try
                {
                    var a = alt.KachelVorbereiten(k);
                    Assert.Equal(a.Haeuser.Select(h => h.Item1.Id), n.Haeuser.Select(h => h.Item1.Id));
                    for (var i = 0; i < a.Haeuser.Count; i++)
                    {
                        Gleich(a.Haeuser[i].Item2, n.Haeuser[i].Item2, $"Testkarte {jz}, Kachel {k}, {a.Haeuser[i].Item1.Id}");
                    }
                    mitHaus += a.Haeuser.Count > 0 ? 1 : 0;
                }
                finally
                {
                    StadtSzene.HausBauNacheinanderFuerTests = false;
                }
            }
            // die Probe prueft wirklich Kacheln mit Haeusern (sonst waere sie leer gruen)
            Assert.True(mitHaus > 0, "keine Kachel mit Haus");
        }
    }

    /// <summary>Gegenprobe: der Vergleich findet ein Netz, das sich in einem einzigen Byte unterscheidet.</summary>
    [Fact]
    public void Gegenprobe_EinBitAnders_Gefunden()
    {
        var sz = SpielInstanzenTests.Szene(Jahreszeit.Sommer, null);
        var haus = sz.Haeuser.First(h => sz.HausNetz(h).AnzahlEcken > 0);
        var a = sz.HausNetz(haus);
        var b = sz.HausNetz(haus);
        Gleich(a, b, "gleich");
        var ecken = b.EckenFeld.ToArray();
        ecken[^1] = BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(ecken[^1]) ^ 1);
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Gleich(a.EckenFeld, a.IndizesFeld, ecken, b.IndizesFeld, "ein Bit Ecken"));
        var indizes = b.IndizesFeld.ToArray();
        indizes[0] ^= 1;
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Gleich(a.EckenFeld, a.IndizesFeld, b.EckenFeld, indizes, "ein Bit Indizes"));
    }

    /// <summary>Szene zweimal bauen (nacheinander, nebeneinander): alle Hausnetze nah und fern in gleicher Reihenfolge bytegleich.</summary>
    private static void VorbereitenGleich(Func<StadtSzene> bauen, string fall)
    {
        StadtSzene.HausBauNacheinanderFuerTests = true;
        StadtSzene.Fertig alt;
        try
        {
            alt = bauen().Vorbereiten();
        }
        finally
        {
            StadtSzene.HausBauNacheinanderFuerTests = false;
        }
        var neu = bauen().Vorbereiten();
        Assert.True(alt.Haeuser.Count > 0, fall + ": keine Haeuser");
        Assert.Equal(alt.Haeuser.Keys.Select(h => h.Id), neu.Haeuser.Keys.Select(h => h.Id));
        Assert.Equal(alt.HaeuserFern!.Keys.Select(h => h.Id), neu.HaeuserFern!.Keys.Select(h => h.Id));
        foreach (var (a, n) in alt.Haeuser.Zip(neu.Haeuser))
        {
            Gleich(a.Value, n.Value, $"{fall}, {a.Key.Id} nah");
        }
        foreach (var (a, n) in alt.HaeuserFern.Zip(neu.HaeuserFern))
        {
            Gleich(a.Value, n.Value, $"{fall}, {a.Key.Id} fern");
        }
    }

    private static void Gleich(Netz a, Netz b, string fall) => Gleich(a.EckenFeld, a.IndizesFeld, b.EckenFeld, b.IndizesFeld, fall);

    private static void Gleich(ReadOnlySpan<float> eckenA, ReadOnlySpan<uint> indizesA, ReadOnlySpan<float> eckenB, ReadOnlySpan<uint> indizesB, string fall)
    {
        Assert.True(MemoryMarshal.AsBytes(eckenA).SequenceEqual(MemoryMarshal.AsBytes(eckenB)), fall + ": Ecken verschieden");
        Assert.True(indizesA.SequenceEqual(indizesB), fall + ": Indizes verschieden");
    }
}
