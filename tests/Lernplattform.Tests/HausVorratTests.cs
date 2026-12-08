using System.Reflection;
using System.Security.Cryptography;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.54.0 (Weisung P12-693 Abschnitt 3, Hausbau schneller): der <see cref="HausVorrat"/> gibt nur ein Hausnetz zurueck, das dem
/// frisch gebauten in allem gleich ist (Ecken, Indizes, jedes weitere Feld, Merklisten der Baupruefung). Geprueft ueber alle Stufen
/// von Stadt 1 (andere Orte, andere Tueren: gleiche Haeuser kommen aus dem Vorrat, geaenderte nicht), Winter mit Weihnachten, die
/// anderen Feste und die Testkarte; dazu: jedes Feld des Netzes ist im Abbild, und mit Gegenprobe oder Test-Schalter gibt es nie
/// ein Netz aus dem Vorrat, das ohne Schalter gebaut wurde.
/// </summary>
[Collection("Hausvorrat")]
public sealed class HausVorratTests
{
    private static readonly Lazy<Stadt> NicoStadt = new(() =>
    {
        var f = AktiveFassung.Laden(n => File.Exists(Path.Combine(Pfade.Wurzel, n)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, n)) : null);
        return f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt));
    });

    /// <summary>Kommt ein Feld zum Netz dazu, muss es ins Abbild (<see cref="Netz.AbbildNehmen"/>, <see cref="Netz.AusAbbild"/>).</summary>
    [Fact]
    public void Netz_JedesFeld_ImAbbild()
    {
        var felder = typeof(Netz).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Select(f => f.Name).Order().ToList();
        Assert.Equal(Netz.Felder.Order().ToList(), felder);
    }

    [Fact]
    public void Stadt1_AlleStufen_AusVorratGleichFrisch()
    {
        HausVorrat.Leeren();
        var zweite = 0;
        foreach (var st in TuerenNicoStadtTests.Stufen)
        {
            zweite += Vergleichen(() => StadtSzene.Bauen(NicoStadt.Value, TuerenNicoStadtTests.Stand(st), SpielGrafikTests.Bibliothek.Value, null,
                FestDekoTests.Daten.Value, Jahreszeit.Sommer), st.Name);
        }
        // ueber die Stufen bleiben viele Haeuser gleich: mehr Treffer als die zweiten Bauten allein
        Assert.True(HausVorrat.Treffer > zweite, $"Treffer {HausVorrat.Treffer}, zweite Bauten {zweite}");
    }

    [Fact]
    public void Stadt1_FesteUndJahreszeiten_UndTestkarte_AusVorratGleichFrisch()
    {
        HausVorrat.Leeren();
        var st = TuerenNicoStadtTests.Stufen[^1];
        var zweite = 0;
        foreach (var (jz, fest) in new (Jahreszeit, string?)[]
        {
            (Jahreszeit.Winter, Festzeit.Weihnachten), (Jahreszeit.Winter, null), (Jahreszeit.Herbst, Festzeit.Halloween),
            (Jahreszeit.Winter, Festzeit.Silvester), (Jahreszeit.Fruehling, Festzeit.Ostern), (Jahreszeit.Herbst, null), (Jahreszeit.Fruehling, null),
        })
        {
            zweite += Vergleichen(() => StadtSzene.Bauen(NicoStadt.Value, TuerenNicoStadtTests.Stand(st), SpielGrafikTests.Bibliothek.Value, fest,
                FestDekoTests.Daten.Value, jz), $"{fest}, {jz}");
        }
        var spiel = SpielTestkarteTests.Testkarte.Value;
        zweite += Vergleichen(() => StadtSzene.Bauen(spiel.Stadt, spiel.Ablauf.Stand, SpielGrafikTests.Bibliothek.Value, null, null, Jahreszeit.Sommer), "Testkarte");
        Assert.True(HausVorrat.Treffer >= zweite, $"Treffer {HausVorrat.Treffer}, zweite Bauten {zweite}");
    }

    [Fact]
    public void Gegenprobe_UndSchalter_NieEinNetzOhneSchalter()
    {
        HausVorrat.Leeren();
        var sz = SpielInstanzenTests.Szene(Jahreszeit.Sommer, null);
        var haus = sz.Haeuser.First(h => h.Id == "kaufhaus");
        HausVorrat.AnFuerTests = true;
        try
        {
            var normal = Stand(sz.HausNetz(haus));
            // Weisung H-06: je Haus zwei Eintraege, die Form und das fertige Netz (zweite Stufe)
            Assert.Equal(2, HausVorrat.Anzahl);
            Assert.Equal(normal, Stand(sz.HausNetz(haus)));
            Assert.Equal(1, HausVorrat.Treffer);
            // Gegenprobe an: kein Vorrat (weder holen noch merken)
            Gegenprobe.OhneFuerTests = "P682T";
            try
            {
                var ohneT = Stand(sz.HausNetz(haus));
                Assert.NotEqual(normal, ohneT);
                Assert.Equal(1, HausVorrat.Treffer);
                Assert.Equal(2, HausVorrat.Anzahl);
            }
            finally
            {
                Gegenprobe.OhneFuerTests = null;
            }
            // Schalter eines Tests: eigener Schluessel, gleich dem frischen Bau mit Schalter
            StadtSzene.TexturenAusFuerTests = true;
            try
            {
                var mit = Stand(sz.HausNetz(haus));
                Assert.NotEqual(normal, mit);
                HausVorrat.AnFuerTests = false;
                Assert.Equal(Stand(sz.HausNetz(haus)), mit);
            }
            finally
            {
                StadtSzene.TexturenAusFuerTests = false;
                HausVorrat.AnFuerTests = true;
            }
            Assert.Equal(4, HausVorrat.Anzahl);
            // der Vergleich findet ein anderes Haus
            Assert.NotEqual(normal, Stand(sz.HausNetz(sz.Haeuser.First(h => h.Id == "bank"))));
        }
        finally
        {
            HausVorrat.AnFuerTests = false;
        }
    }

    /// <summary>
    /// Jedes Hausnetz nah und fern: frisch (ohne Vorrat), dann zweimal mit Vorrat; alle drei im ganzen Stand gleich. Rueckgabe: Zahl
    /// der zweiten Bauten (die muessen aus dem Vorrat kommen).
    /// </summary>
    private static int Vergleichen(Func<StadtSzene> bauen, string fall)
    {
        var sz = bauen();
        Assert.True(sz.Haeuser.Count > 0, fall + ": keine Haeuser");
        var zweite = 0;
        foreach (var h in sz.Haeuser)
        {
            foreach (var fern in (bool[])[false, true])
            {
                var frisch = Stand(sz.HausNetz(h, fern));
                HausVorrat.AnFuerTests = true;
                try
                {
                    var treffer = HausVorrat.Treffer;
                    var eins = Stand(sz.HausNetz(h, fern));
                    var zwei = Stand(sz.HausNetz(h, fern));
                    var was = $"{fall}, {h.Id} {(fern ? "fern" : "nah")}";
                    Assert.True(frisch == eins, was + ": erster Bau mit Vorrat anders als frisch");
                    Assert.True(frisch == zwei, was + ": Netz aus dem Vorrat anders als frisch");
                    Assert.True(HausVorrat.Treffer > treffer, was + ": zweiter Bau nicht aus dem Vorrat");
                    zweite++;
                }
                finally
                {
                    HausVorrat.AnFuerTests = false;
                }
            }
        }
        return zweite;
    }

    /// <summary>Ganzer Stand eines Netzes als SHA-256 (alle Felder und Merklisten, siehe <see cref="Netz.InSchluessel"/>).</summary>
    private static string Stand(Netz n)
    {
        using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        n.InSchluessel(h);
        return Convert.ToHexString(h.GetHashAndReset());
    }
}
