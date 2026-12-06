using System.Runtime.InteropServices;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.52.0 (Weisung P12-684, schneller Hausbau): die Suchen T-Stoesse (<see cref="Baupruefung.TStoesse"/>), Kaesten vor Scheiben
/// (<see cref="Baupruefung.KaestenVorScheiben"/>), Deckungen (<see cref="Baupruefung.Deckungen"/>) und offene Stufen (<see cref="Baupruefung.OffeneStufen"/>) rechnen schneller, mit
/// demselben Ergebnis wie vorher (<see cref="Baupruefung.SucheAltFuerTests"/>): jedes Hausnetz nah und fern ist bytegleich (Ecken und
/// Indizes), und die Suchen liefern auf jedem fertigen Hausnetz dieselben Listen (Pruefung). Stadt 1 in allen Staenden (Sommer,
/// Winter mit Weihnachten), die anderen Feste in ihrer Jahreszeit, dazu die Testkarte.
/// </summary>
public sealed class HausBauSchnellTests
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
            AlleHaeuserGleich(() => StadtSzene.Bauen(NicoStadt.Value, TuerenNicoStadtTests.Stand(st), SpielGrafikTests.Bibliothek.Value, fest,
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
            AlleHaeuserGleich(() => StadtSzene.Bauen(NicoStadt.Value, TuerenNicoStadtTests.Stand(st), SpielGrafikTests.Bibliothek.Value, fest,
                FestDekoTests.Daten.Value, jz), $"{fest}, {jz}");
        }
    }

    [Fact]
    public void Testkarte_SommerUndWinter_Bytegleich()
    {
        var spiel = SpielTestkarteTests.Testkarte.Value;
        foreach (var jz in (Jahreszeit[])[Jahreszeit.Sommer, Jahreszeit.Winter])
        {
            AlleHaeuserGleich(() => StadtSzene.Bauen(spiel.Stadt, spiel.Ablauf.Stand, SpielGrafikTests.Bibliothek.Value, null, null, jz), $"Testkarte, {jz}");
        }
    }

    /// <summary>
    /// Die Probe prueft wirklich etwas: in Stadt 1 finden die alten Suchen auf den Hausnetzen vor dem Schliessen T-Stoesse und offene
    /// Stufen (sonst waere der Vergleich leer gruen), und der Vergleich findet ein Netz, das sich in einem Bit unterscheidet.
    /// </summary>
    [Fact]
    public void Gegenprobe_SuchenFindenEtwas_UndEinBitAndersGefunden()
    {
        var sz = SpielInstanzenTests.Szene(Jahreszeit.Sommer, null);
        var stoesse = 0;
        var stufen = 0;
        var deckungen = 0;
        Gegenprobe.OhneFuerTests = "P682T,P682Z";
        try
        {
            foreach (var h in sz.Haeuser.Take(40))
            {
                var netz = sz.HausNetz(h);
                var (alt, neu) = Beide(() => Baupruefung.TStoesse(netz).Select(x => (x.D, x.K, string.Join(",", x.Ecken))).ToList());
                Assert.Equal(alt, neu);
                stoesse += alt.Count;
                var (sa, sn) = Beide(() => Baupruefung.OffeneStufen(netz));
                Assert.Equal(sa, sn);
                stufen += sa.Count;
                var (da, dn) = Beide(() => DeckungenListe(netz, true));
                Assert.Equal(da, dn);
                deckungen += da.Count;
            }
        }
        finally
        {
            Gegenprobe.OhneFuerTests = null;
        }
        Assert.True(stoesse > 0, "keine T-Stoesse gefunden");
        Assert.True(stufen > 0, "keine offenen Stufen gefunden");
        Assert.True(deckungen > 0, "keine Deckungen gefunden");
        var haus = sz.Haeuser.First(h => sz.HausNetz(h).AnzahlEcken > 0);
        var a = sz.HausNetz(haus);
        var b = sz.HausNetz(haus);
        Gleich(a.EckenFeld, a.IndizesFeld, b.EckenFeld, b.IndizesFeld, "gleich");
        var ecken = b.EckenFeld.ToArray();
        ecken[^1] = BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(ecken[^1]) ^ 1);
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Gleich(a.EckenFeld, a.IndizesFeld, ecken, b.IndizesFeld, "ein Bit Ecken"));
        var indizes = b.IndizesFeld.ToArray();
        indizes[0] ^= 1;
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => Gleich(a.EckenFeld, a.IndizesFeld, b.EckenFeld, indizes, "ein Bit Indizes"));
    }

    /// <summary>Szene zweimal bauen (alte Suchen, neue Suchen): jedes Hausnetz nah und fern bytegleich, die Suchen darauf gleich.</summary>
    private static void AlleHaeuserGleich(Func<StadtSzene> bauen, string fall)
    {
        var alt = bauen();
        var neu = bauen();
        Assert.True(neu.Haeuser.Count > 0, fall + ": keine Haeuser");
        Assert.Equal(alt.Haeuser.Select(h => h.Id), neu.Haeuser.Select(h => h.Id));
        for (var i = 0; i < neu.Haeuser.Count; i++)
        {
            foreach (var fern in (bool[])[false, true])
            {
                Baupruefung.SucheAltFuerTests = true;
                Netz a;
                try
                {
                    a = alt.HausNetz(alt.Haeuser[i], fern);
                }
                finally
                {
                    Baupruefung.SucheAltFuerTests = false;
                }
                var n = neu.HausNetz(neu.Haeuser[i], fern);
                var was = $"{fall}, {neu.Haeuser[i].Id} {(fern ? "fern" : "nah")}";
                Gleich(a.EckenFeld, a.IndizesFeld, n.EckenFeld, n.IndizesFeld, was);
                var (ta, tn) = Beide(() => Baupruefung.TStoesse(n).Select(x => (x.D, x.K, string.Join(",", x.Ecken))).ToList());
                Assert.True(ta.SequenceEqual(tn), was + ": T-Stoesse verschieden");
                var (sa, sn) = Beide(() => Baupruefung.OffeneStufen(n));
                Assert.True(sa.SequenceEqual(sn), was + ": offene Stufen verschieden");
                var (ka, kn) = Beide(() => Baupruefung.KaestenVorScheiben(n).Select(k => string.Join(",", k)).ToList());
                Assert.True(ka.SequenceEqual(kn), was + ": Kaesten verschieden");
                foreach (var gleich in (bool[])[false, true])
                {
                    var (da, dn) = Beide(() => DeckungenListe(n, gleich));
                    Assert.True(da.SequenceEqual(dn), was + ": Deckungen verschieden");
                }
            }
        }
    }

    private static List<(int Klein, int Gross)> DeckungenListe(Netz netz, bool auchGleich) =>
        Baupruefung.Deckungen(netz, Baupruefung.Teile(netz), auchGleich).Select(x => (x.Klein.D, x.Gross.D)).ToList();

    private static (T Alt, T Neu) Beide<T>(Func<T> rechnen)
    {
        Baupruefung.SucheAltFuerTests = true;
        T alt;
        try
        {
            alt = rechnen();
        }
        finally
        {
            Baupruefung.SucheAltFuerTests = false;
        }
        return (alt, rechnen());
    }

    private static void Gleich(ReadOnlySpan<float> eckenA, ReadOnlySpan<uint> indizesA, ReadOnlySpan<float> eckenB, ReadOnlySpan<uint> indizesB, string fall)
    {
        Assert.True(MemoryMarshal.AsBytes(eckenA).SequenceEqual(MemoryMarshal.AsBytes(eckenB)), fall + ": Ecken verschieden");
        Assert.True(indizesA.SequenceEqual(indizesB), fall + ": Indizes verschieden");
    }
}
