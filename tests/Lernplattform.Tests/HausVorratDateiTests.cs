using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.54.0 (Weisung H-01 Punkt 1a): die Vorrat-Datei <c>inhalte_csharp/spiel/stadtbau/hausnetze.fihv</c> haelt die fertigen
/// Hausnetze der aktiven Fassung von Stadt 1, nah und fern, fuer jede Stufe des Spielstands (andere Orte und Tueren) in jeder
/// Jahreszeit und jedem Fest. Fester Test: die Datei hat genau die Netze, die der frische Bau heute ergibt, jedes Byte fuer Byte
/// gleich; aendert jemand den Hausbau, ist er rot, bis die Datei neu geschrieben ist (werkzeuge/stadtbau/hausvorrat.sh, nie von
/// Hand). Dazu: ein Spiel ohne Programm-Vorrat holt alle Hausnetze aus der Datei, gleich dem frischen Bau.
/// </summary>
[Collection("Hausvorrat")]
public sealed class HausVorratDateiTests
{
    /// <summary>Jahreszeiten und Feste, die das Spiel zeigt (Feste nur in ihrer Jahreszeit).</summary>
    public static readonly (Jahreszeit Jahreszeit, string? Fest)[] Zeiten =
    [
        (Jahreszeit.Fruehling, null), (Jahreszeit.Fruehling, Festzeit.Ostern), (Jahreszeit.Sommer, null), (Jahreszeit.Herbst, null),
        (Jahreszeit.Herbst, Festzeit.Halloween), (Jahreszeit.Winter, null), (Jahreszeit.Winter, Festzeit.Weihnachten),
        (Jahreszeit.Winter, Festzeit.Silvester),
    ];

    private static readonly Lazy<Stadt> NicoStadt = new(() =>
    {
        var f = AktiveFassung.Laden(Lesen);
        return f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt));
    });

    private static byte[]? Lesen(string n) => File.Exists(Path.Combine(Pfade.Wurzel, n)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, n)) : null;

    private static string Pfad => Path.Combine(Pfade.Wurzel, AktiveFassung.Ordner, HausVorratDatei.Datei);

    /// <summary>Alle Hausnetze (nah und fern) aller Stufen und Zeiten frisch bauen; Schluessel -> Abbild (vor den Questgebern).</summary>
    private static Dictionary<string, Netz.Abbild> AlleFrisch()
    {
        var auftraege = TuerenNicoStadtTests.Stufen.SelectMany(st => Zeiten.Select(z => (st, z))).ToList();
        var teile = new Dictionary<string, Netz.Abbild>[auftraege.Count];
        Parallel.For(0, auftraege.Count, i =>
        {
            var (st, (jz, fest)) = auftraege[i];
            var sz = StadtSzene.Bauen(NicoStadt.Value, TuerenNicoStadtTests.Stand(st), SpielGrafikTests.Bibliothek.Value, fest, FestDekoTests.Daten.Value, jz);
            var sammler = new Dictionary<string, Netz.Abbild>(StringComparer.Ordinal);
            HausVorrat.SammlerFuerTests = sammler;
            try
            {
                foreach (var h in sz.Haeuser)
                {
                    _ = sz.HausNetz(h);
                    _ = sz.HausNetz(h, fern: true);
                }
            }
            finally
            {
                HausVorrat.SammlerFuerTests = null;
            }
            Assert.True(sammler.Count >= sz.Haeuser.Count, $"{st.Name}, {jz} {fest}: zu wenige Netze gesammelt ({sammler.Count})");
            teile[i] = sammler;
        });
        var alle = new Dictionary<string, Netz.Abbild>(StringComparer.Ordinal);
        foreach (var t in teile)
        {
            foreach (var (k, a) in t)
            {
                if (alle.TryGetValue(k, out var schon))
                {
                    // gleicher Schluessel aus einer anderen Stufe: dasselbe Netz (sonst waere der Schluessel unvollstaendig)
                    Assert.Equal(HausVorratDatei.AbbildBytes(schon), HausVorratDatei.AbbildBytes(a));
                    continue;
                }
                alle[k] = a;
            }
        }
        return alle;
    }

    [Fact]
    public void Schreiben_NurMitSchalter()
    {
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_HAUSVORRAT_SCHREIBEN") != "1")
        {
            return;
        }
        File.WriteAllBytes(Pfad, HausVorratDatei.Schreiben(AlleFrisch()));
    }

    [Fact]
    public void Datei_GenauDieNetzeDesFrischenBaus_Bytegleich()
    {
        Assert.True(File.Exists(Pfad), "Vorrat-Datei fehlt: werkzeuge/stadtbau/hausvorrat.sh");
        var datei = HausVorratDatei.Lesen(File.ReadAllBytes(Pfad));
        var frisch = AlleFrisch();
        var fehlt = frisch.Keys.Except(datei.Schluessel).Count();
        var zuviel = datei.Schluessel.Except(frisch.Keys).Count();
        Assert.True(fehlt == 0 && zuviel == 0,
            $"Vorrat-Datei passt nicht zum Hausbau: {fehlt} Netze fehlen, {zuviel} zu viel; neu schreiben mit werkzeuge/stadtbau/hausvorrat.sh");
        foreach (var (k, a) in frisch)
        {
            Assert.True(HausVorratDatei.AbbildBytes(a).AsSpan().SequenceEqual(datei.Roh(k)),
                $"Netz {k} der Vorrat-Datei anders als der frische Bau; neu schreiben mit werkzeuge/stadtbau/hausvorrat.sh");
        }
    }

    /// <summary>Ein Spiel (Winter, Weihnachten, letzte Stufe) ohne Programm-Vorrat: jedes Hausnetz aus der Datei, gleich dem frischen.</summary>
    [Fact]
    public void Spiel_HolenAlleHausnetzeAusDerDatei_GleichFrisch()
    {
        var datei = HausVorratDatei.Lesen(File.ReadAllBytes(Pfad));
        var st = TuerenNicoStadtTests.Stufen[^1];
        var sz = StadtSzene.Bauen(NicoStadt.Value, TuerenNicoStadtTests.Stand(st), SpielGrafikTests.Bibliothek.Value, Festzeit.Weihnachten,
            FestDekoTests.Daten.Value, Jahreszeit.Winter);
        var frisch = sz.Haeuser.SelectMany(h => (Netz[])[sz.HausNetz(h), sz.HausNetz(h, fern: true)]).ToList();
        HausVorrat.Leeren();
        HausVorrat.AnFuerTests = true;
        HausVorrat.DateiFuerTests = datei;
        try
        {
            var ausDatei = sz.Haeuser.SelectMany(h => (Netz[])[sz.HausNetz(h), sz.HausNetz(h, fern: true)]).ToList();
            Assert.Equal(frisch.Count, HausVorrat.AusDatei);
            Assert.Equal(0, HausVorrat.Neu);
            for (var i = 0; i < frisch.Count; i++)
            {
                Assert.Equal(HausVorratDatei.AbbildBytes(frisch[i].AbbildNehmen()), HausVorratDatei.AbbildBytes(ausDatei[i].AbbildNehmen()));
            }
        }
        finally
        {
            HausVorrat.AnFuerTests = false;
            HausVorrat.DateiFuerTests = null;
            HausVorrat.Leeren();
        }
    }

    [Fact]
    public void Datei_FalscherKopfOderNeueresFormat_KlarerFehler()
    {
        Assert.Throws<InvalidDataException>(() => HausVorratDatei.Lesen([1, 2, 3, 4, 0, 0, 0, 0, 0, 0, 0, 0]));
        var neuer = HausVorratDatei.Schreiben(new Dictionary<string, Netz.Abbild>());
        neuer[4] = HausVorratDatei.Format + 1;
        Assert.Contains("Format", Assert.Throws<InvalidDataException>(() => HausVorratDatei.Lesen(neuer)).Message, StringComparison.Ordinal);
        Assert.Equal(0, HausVorratDatei.Lesen(HausVorratDatei.Schreiben(new Dictionary<string, Netz.Abbild>())).Anzahl);
    }
}
