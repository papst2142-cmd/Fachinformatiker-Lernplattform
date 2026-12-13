using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.58.0 (Phase 3 Welle 3a, Nico P12-747 "15 Minuten Gehen = ein Tag", Weisung P12-790 A, Sollwert-Aenderung Nr. 41): die Uhr der
/// Stadt 1 laeuft 13 Spielminuten je 105 Schritte (Tag 07:00-20:00 = 6 300 Schritte = 15 min Gehen) statt 1 Minute je Schritt.
/// Stadt 1 Fassung 7 = Fassung 6 bytegleich bis auf "formatversion" (8, Nenner der Uhr), "fassung", die Uhr in "stadtdaten"
/// (<c>"minuten_je_schritt": 13</c>, neu <c>"schritte_je_minuten": 105</c>) und die Pruefsumme. Karte, Innenraeume, Laternen, Beete und
/// das gebackene Licht bleiben. Neu schreiben nur mit <c>LERNPLATTFORM_FASSUNG7_SCHREIBEN=1</c> (nie von Hand).
/// </summary>
public sealed class StadtbauFassung7Tests
{
    private const string Datei7 = AktiveFassung.Ordner + "stadt1_fassung7.fistadt";
    private const string Datei6 = AktiveFassung.Ordner + "stadt1_fassung6.fistadt";
    private const string Kopie = "tests/Stadtbau.Tests/Testdaten/stadt1_fassung7_S0.81.0.fistadt";

    private static byte[] Bytes(string pfad) => File.ReadAllBytes(Path.Combine(Pfade.Wurzel, pfad));

    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    internal static readonly Lazy<StadtFassung> Fassung7 = new(() => AktiveFassung.LadenNummer(Lesen, 7));

    /// <summary>Fassung 6 frisch geladen, Uhr 13 je 105, Nummer 7 (so entsteht die Datei).</summary>
    private static StadtFassung Neu()
    {
        var f6 = AktiveFassung.LadenNummer(Lesen, 6);
        var uhr = (PyObjekt)f6.Stadtdaten["uhr"]!;
        Py.Setzen(uhr, "minuten_je_schritt", 13L);
        Py.Setzen(uhr, Gehuhr.NennerSchluessel, 105L);
        return new StadtFassung
        {
            StadtId = f6.StadtId,
            Nummer = 7,
            Basis = f6.Basis,
            Werkzeug = f6.Werkzeug,
            Erstellt = f6.Erstellt,
            Nachricht = f6.Nachricht,
            Karte = f6.Karte,
            Stadtdaten = f6.Stadtdaten,
            Innenraeume = f6.Innenraeume,
            Laternen = f6.Laternen,
            Beete = f6.Beete,
            Licht = f6.Licht,
        };
    }

    [Fact]
    public void Schreiben_NurMitSchalter()
    {
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_FASSUNG7_SCHREIBEN") != "1")
        {
            return;
        }
        var neu = Neu().Schreiben();
        File.WriteAllBytes(Path.Combine(Pfade.Wurzel, Datei7), neu);
        File.WriteAllBytes(Path.Combine(Pfade.Wurzel, Kopie), neu);
    }

    /// <summary>Seit A 1.62.0 (Weisung P12-876, Nr. 43) gilt Fassung 8; Fassung 7 bleibt unveraendert liegen.</summary>
    [Fact]
    public void Fassung7_FormatOhneFund()
    {
        var f = Fassung7.Value;
        Assert.Equal(7, f.Nummer);
        Assert.Equal(AktiveFassung.Stadt1, f.StadtId);
        var d = Py.Lesen(Bytes(Datei7));
        Assert.Empty(StadtbauPruefung.Format(d));
        Assert.Equal(8L, Py.Int(((PyObjekt)d!)["formatversion"]));
        Assert.Empty(StadtbauPruefung.Inhalt(Fassung7.Value, SpielInhaltTests.Inhalt));
        Assert.Equal(Bytes(Datei7), Bytes(Kopie));
        Assert.NotNull(f.Licht);
    }

    /// <summary>Jede Zeile von Fassung 6 steht gleich in Fassung 7, ausser Formatversion, Nummer, Stadtdaten (nur die Uhr) und Pruefsumme.</summary>
    [Fact]
    public void Fassung7_GleichFassung6_BisAufFormatNummerUhrUndPruefsumme()
    {
        var alt = Encoding.UTF8.GetString(Bytes(Datei6)).Split('\n');
        var neu = Encoding.UTF8.GetString(Bytes(Datei7)).Split('\n');
        Assert.Equal(alt.Length, neu.Length);
        var anders = Enumerable.Range(0, alt.Length).Where(i => alt[i] != neu[i]).ToList();
        Assert.Equal(4, anders.Count);
        Assert.Equal(" \"formatversion\": 8,", neu[anders[0]]);
        Assert.Contains("\"fassung\": 7,", neu[anders[1]], StringComparison.Ordinal);
        Assert.StartsWith(" \"stadtdaten\": ", neu[anders[2]], StringComparison.Ordinal);
        Assert.Equal(alt[anders[2]].Replace("\"minuten_je_schritt\": 1, \"heim\": \"zuhause\"}", "\"minuten_je_schritt\": 13, \"heim\": \"zuhause\", \"schritte_je_minuten\": 105}", StringComparison.Ordinal), neu[anders[2]]);
        Assert.StartsWith(" \"pruefsumme\": ", neu[anders[3]], StringComparison.Ordinal);
        var f6 = StadtbauFassung6Tests.Fassung6.Value;
        var f7 = Fassung7.Value;
        Assert.True(Py.Gleich(f6.Karte, f7.Karte));
        Assert.True(Py.Gleich(f6.Innenraeume, f7.Innenraeume));
        Assert.True(f6.Licht!.Rg.AsSpan().SequenceEqual(f7.Licht!.Rg));
    }

    /// <summary>Die Uhr der Fassung 7: 13 je 105; Gegenprobe Fassung 6 = 1 Minute je Schritt.</summary>
    [Fact]
    public void Uhr_13Je105_GegenprobeFassung6()
    {
        var inhalt7 = Fassung7.Value.MitKarte(SpielInhaltTests.Inhalt);
        Assert.Equal(new Gehuhr(13, 105), Fassung7.Value.StadtFuer(inhalt7).Gehuhr);
        var f6 = StadtbauFassung6Tests.Fassung6.Value;
        Assert.Equal(Gehuhr.EineMinuteJeSchritt, f6.StadtFuer(f6.MitKarte(SpielInhaltTests.Inhalt)).Gehuhr);
    }

    /// <summary>Schreiben ueber <see cref="StadtFassung.Schreiben"/> ergibt dieselben Bytes wie die Datei (Werkzeug schreibt gleich).</summary>
    [Fact]
    public void Schreiben_GleichDerDatei()
    {
        Assert.Equal(Bytes(Datei7), Fassung7.Value.Schreiben());
        Assert.Equal(Bytes(Datei7), Neu().Schreiben());
    }
}
