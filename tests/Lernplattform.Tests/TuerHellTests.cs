using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung P12-1045 (Nico 19.12.2026 12:28 MEZ, Variante b „Tueren heller zeichnen“): jedes Tuerblatt ohne den DunkelFaktor, ueber
/// denselben Weg wie Schnee (Marke +2 an den Ecken, der Shader nimmt dann uTag statt uHell = 0,72 * uTag), kein neuer Zeichenaufruf.
/// Hier Stadt 1 des Spiels: ihre Stadt-Modelle haben Glastueren (Nico P12-1030) und ohne gewaehlte Tuer-Farbe kein Tuerblatt, darum
/// bleibt jedes Netz bitgleich. Editor-Haeuser und Stadt-Modelle mit gewaehlter Tuer-Farbe (dann Tuerblatt) pruefen
/// <c>Stadtbau.Tests.TuerFarbeTests.P12_1045_*</c>. Gegenprobe: <see cref="Netz.TuerDunkelAltFuerTests"/> wie bis S 0.83.0.
/// </summary>
public class TuerHellTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static readonly Lazy<Stadt> AktiveStadt = new(() =>
    {
        var f = AktiveFassung.Laden(Lesen);
        return f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt));
    });

    /// <summary>
    /// Vergleicht ein Netz mit seiner Gegenprobe: alle Zahlen bitgleich ausser den Farben markierter Tuerblatt-Ecken, die genau um
    /// die Schnee-Marke hoeher liegen. Rueckgabe: Zahl der markierten Ecken (Fehler als Text in <paramref name="funde"/>).
    /// </summary>
    internal static int Markiert(Netz neu, Netz alt, string name, List<string> funde)
    {
        if (neu.Ecken.Count != alt.Ecken.Count || !neu.Indizes.SequenceEqual(alt.Indizes))
        {
            funde.Add(name + ": Ecken oder Indizes anders");
            return 0;
        }
        var markiert = 0;
        for (var k = 0; k < neu.AnzahlEcken; k++)
        {
            var o = k * Netz.Zahlen;
            for (var i = 0; i < Netz.Zahlen; i++)
            {
                if (BitConverter.SingleToInt32Bits(neu.Ecken[o + i]) == BitConverter.SingleToInt32Bits(alt.Ecken[o + i]))
                {
                    continue;
                }
                var farbe = i is 6 or 7 or 8;
                var plus = neu.Ecken[o + i] - alt.Ecken[o + i];
                if (!farbe || MathF.Abs(plus - Jahreszeitfarben.SchneeMarke) > 1e-5f || alt.Ecken[o + 6] >= Jahreszeitfarben.SchneeMarke - 0.5f)
                {
                    funde.Add($"{name}: Ecke {k} Zahl {i} {alt.Ecken[o + i]} -> {neu.Ecken[o + i]}");
                    return markiert;
                }
            }
            var alle = Enumerable.Range(6, 3).All(i => MathF.Abs(neu.Ecken[o + i] - alt.Ecken[o + i] - Jahreszeitfarben.SchneeMarke) <= 1e-5f);
            var keine = Enumerable.Range(6, 3).All(i => neu.Ecken[o + i] == alt.Ecken[o + i]);
            if (!alle && !keine)
            {
                funde.Add($"{name}: Ecke {k} nur teilweise markiert");
            }
            markiert += alle ? 1 : 0;
        }
        return markiert;
    }

    /// <summary>
    /// Stadt 1 (alle Staende von <see cref="TuerenNicoStadtTests.Stufen"/>, Sommer und Winter): jedes Hausnetz und das Stadtnetz
    /// (Wege, Gehwege, Boden, Fenster) bitgleich zur Gegenprobe; Stadt 1 aendert sich durch P12-1045 nicht.
    /// </summary>
    [Theory]
    [InlineData(Jahreszeit.Sommer)]
    [InlineData(Jahreszeit.Winter)]
    public void Stadt1_OhneTuerblatt_Bitgleich(Jahreszeit j)
    {
        var funde = new List<string>();
        var markiert = 0;
        foreach (var st in TuerenNicoStadtTests.Stufen)
        {
            Pruefen(StadtSzene.Bauen(AktiveStadt.Value, TuerenNicoStadtTests.Stand(st), SpielGrafikTests.Bibliothek.Value, null, null, j), st.Name);
        }
        Assert.Empty(funde);
        Assert.Equal(0, markiert);

        void Pruefen(StadtSzene sz, string stand)
        {
            foreach (var haus in sz.Haeuser)
            {
                var neu = sz.HausNetz(haus);
                Netz alt;
                Netz.TuerDunkelAltFuerTests = true;
                try
                {
                    alt = sz.HausNetz(haus);
                }
                finally
                {
                    Netz.TuerDunkelAltFuerTests = false;
                }
                markiert += Markiert(neu, alt, stand + " " + haus.Id, funde);
            }
            var stadtNeu = sz.NetzBauen();
            Netz.TuerDunkelAltFuerTests = true;
            Netz stadtAlt;
            try
            {
                stadtAlt = sz.NetzBauen();
            }
            finally
            {
                Netz.TuerDunkelAltFuerTests = false;
            }
            markiert += Markiert(stadtNeu, stadtAlt, stand + " Stadtnetz", funde);
        }
    }
}
