using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.54.0 (Weisung H-05, Weg a3): das Licht eines Hauses kommt erst nach dem Bau (leuchtende Scheiben der Modelle nach dem Wuerfel je
/// Hausnummer, leuchtende Fenster der eigenen Teile nach ihrer Lage). Das fertige Hausnetz hat dieselbe Form und nachts dasselbe Licht
/// wie der Bau mit dem Licht vor den Schritten (Gegenprobe <see cref="StadtSzene.LichtImBauFuerTests"/>): Stadt 1 in jeder Jahreszeit
/// mit den Festen und die Testkarte, jedes Haus nah und fern. Anders darf nur die Farbe der Scheiben sein, die leuchten koennen: im Bau
/// leuchten sie alle und bekommen alle die Glasmarke (bisher nur die leuchtenden). Dazu: es leuchtet wirklich etwas.
/// </summary>
[Collection("Hausvorrat")]
public sealed class HausLichtNachBauTests
{
    private static readonly Lazy<Stadt> NicoStadt = new(() =>
    {
        var f = AktiveFassung.Laden(n => File.Exists(Path.Combine(Pfade.Wurzel, n)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, n)) : null);
        return f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt));
    });

    public static TheoryData<string> Faelle => ["Sommer", "Winter|Weihnachten", "Winter", "Herbst|Halloween", "Fruehling|Ostern", "Herbst", "Fruehling", "Testkarte"];

    [Theory]
    [MemberData(nameof(Faelle))]
    public void LichtNachBau_GleichLichtImBau(string fall)
    {
        StadtSzene sz;
        if (fall == "Testkarte")
        {
            var spiel = SpielTestkarteTests.Testkarte.Value;
            sz = StadtSzene.Bauen(spiel.Stadt, spiel.Ablauf.Stand, SpielGrafikTests.Bibliothek.Value, null, null, Jahreszeit.Sommer);
        }
        else
        {
            var teile = fall.Split('|');
            var jz = Enum.Parse<Jahreszeit>(teile[0]);
            var fest = teile.Length > 1 ? teile[1] : null;
            var st = TuerenNicoStadtTests.Stufen[^1];
            sz = StadtSzene.Bauen(NicoStadt.Value, TuerenNicoStadtTests.Stand(st), SpielGrafikTests.Bibliothek.Value, fest, FestDekoTests.Daten.Value, jz);
        }
        Assert.True(sz.Haeuser.Count > 0, fall + ": keine Haeuser");
        var leuchtend = 0;
        var farbeAnders = 0;
        var fehler = new List<string>();
        foreach (var h in sz.Haeuser)
        {
            foreach (var fern in (bool[])[false, true])
            {
                var nachher = sz.HausNetz(h, fern);
                Netz vorher;
                StadtSzene.LichtImBauFuerTests = true;
                try
                {
                    vorher = sz.HausNetz(h, fern);
                }
                finally
                {
                    StadtSzene.LichtImBauFuerTests = false;
                }
                if (Abweichung(vorher, nachher) is { } was)
                {
                    fehler.Add($"{h.Id} {(fern ? "fern" : "nah")}: {was}");
                }
                farbeAnders += FarbeAnders(vorher, nachher);
                leuchtend += Enumerable.Range(0, nachher.AnzahlEcken).Count(e => Nachtlicht.Leuchtet(nachher.FarbeAn(e)));
                if (!fern && sz.HatEigeneFenster(h))
                {
                    Assert.True(nachher.LeuchtFenster.Count == Math.Min(Netz.LeuchtJeHaus, nachher.FensterScheiben), $"{fall}, {h.Id}: {nachher.LeuchtFenster.Count} Fenster mit Licht");
                }
            }
        }
        Assert.True(fehler.Count == 0, fall + ": " + string.Join("; ", fehler.Take(8)));
        Assert.True(leuchtend > 0, fall + ": nichts leuchtet");
        TestContext.Current.SendDiagnosticMessage($"{fall}: Ecken mit Licht {leuchtend}, Ecken mit anderer Farbe {farbeAnders}");
    }

    /// <summary>
    /// Was weicht ab (null = nichts): Orte, Normalen und Indizes bitgleich, jede Ecke leuchtet nachts genau wie im Bau mit Licht,
    /// gleiche Fenster mit Licht; von der Farbe darf nur die Texturmarke (Gruen) abweichen (Glasmarke, siehe Klasse).
    /// </summary>
    private static string? Abweichung(Netz a, Netz b)
    {
        if (a.AnzahlEcken != b.AnzahlEcken || !a.IndizesFeld.SequenceEqual(b.IndizesFeld))
        {
            return $"Ecken {a.AnzahlEcken}/{b.AnzahlEcken}, Indizes {a.Indizes.Count}/{b.Indizes.Count}";
        }
        var ea = a.EckenFeld;
        var eb = b.EckenFeld;
        for (var e = 0; e < a.AnzahlEcken; e++)
        {
            if (Nachtlicht.Leuchtet(a.FarbeAn(e)) != Nachtlicht.Leuchtet(b.FarbeAn(e)))
            {
                return $"Ecke {e} leuchtet {Nachtlicht.Leuchtet(a.FarbeAn(e))} / {Nachtlicht.Leuchtet(b.FarbeAn(e))}: {a.FarbeAn(e)} / {b.FarbeAn(e)}";
            }
            for (var k = 0; k < Netz.Zahlen; k++)
            {
                var i = (e * Netz.Zahlen) + k;
                // Ort und Normale bitgleich; Rot und Blau der Farbe bis auf Rundung (Leuchtmarke ab und wieder dazu); das Gruen traegt
                // die Texturmarke, sie darf an den Scheiben, die leuchten koennen, und an Flaechen, die ihr Aussehen von ihnen
                // uebernehmen, anders sein
                var anders = BitConverter.SingleToInt32Bits(ea[i]) != BitConverter.SingleToInt32Bits(eb[i]);
                if (anders && (k < 6 || (k != 7 && MathF.Abs(ea[i] - eb[i]) > 1e-5f)))
                {
                    return $"Ecke {e} Stelle {k}: {ea[i]} / {eb[i]}";
                }
            }
        }
        return a.FensterScheiben != b.FensterScheiben || !a.LeuchtFenster.SequenceEqual(b.LeuchtFenster)
            ? $"Fenster {a.FensterScheiben}/{b.FensterScheiben}, Licht {a.LeuchtFenster.Count}/{b.LeuchtFenster.Count}"
            : null;
    }

    private static int FarbeAnders(Netz a, Netz b)
    {
        var n = 0;
        for (var e = 0; e < Math.Min(a.AnzahlEcken, b.AnzahlEcken); e++)
        {
            n += a.FarbeAn(e) != b.FarbeAn(e) ? 1 : 0;
        }
        return n;
    }
}
