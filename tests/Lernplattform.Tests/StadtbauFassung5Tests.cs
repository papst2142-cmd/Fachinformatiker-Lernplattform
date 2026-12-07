using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.51.0 (Weisung P12-648, Sollwert-Aenderung Nr. 38): die Kaesten aus Nicos Stadt-Datei (blaue Fenster der Betriebswerkstatt)
/// sitzen seit P12-648 auf der echten Wand; das gebackene Licht der Fassung 4 passte am Fuss der Betriebswerkstatt nicht mehr (Saum
/// unter der alten Lage der Kaesten). Stadt 1 Fassung 5 = Fassung 2 bytegleich plus das Licht der Szene von heute; neu sind nur der
/// Kopf ("formatversion" 6, "fassung" 5), die Zeile "licht" und die Pruefsumme. Nicos Stadt (Fassung 2) bleibt unveraendert.
/// Neu schreiben nur mit <c>LERNPLATTFORM_FASSUNG5_SCHREIBEN=1</c> (nie von Hand).
/// Seit Weisung P12-693 (Sollwert-Aenderung Nr. 39) gilt Fassung 6 (Licht mit dem Tuerplatten-Deckel P12-665); Fassung 5 bleibt
/// unveraendert liegen, ihr Licht ist die Rechnung des Spiels mit den Fassaden bis A 1.51.0 (<see cref="StadtbauFassung4Tests.BisA151"/>).
/// </summary>
public sealed class StadtbauFassung5Tests
{
    private const string Datei5 = AktiveFassung.Ordner + "stadt1_fassung5.fistadt";
    private const string Datei4 = AktiveFassung.Ordner + "stadt1_fassung4.fistadt";
    private const string Datei2 = AktiveFassung.Ordner + "stadt1_fassung2.fistadt";
    private const string Kopie = "tests/Stadtbau.Tests/Testdaten/stadt1_fassung5_S0.78.0.fistadt";

    private static byte[] Bytes(string pfad) => File.ReadAllBytes(Path.Combine(Pfade.Wurzel, pfad));

    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    internal static readonly Lazy<StadtFassung> Fassung5 = new(() => AktiveFassung.LadenNummer(Lesen, 5));

    /// <summary>Szene des Spiels zu einer Fassung (neuer Spielstand, Sommer, ohne Fest), wie das Spiel sie zeichnet.</summary>
    private static StadtSzene Szene(StadtFassung f) =>
        StadtSzene.Bauen(f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt)), null, SpielGrafikTests.Bibliothek.Value, null, FestDekoTests.Daten.Value);

    [Fact]
    public void Schreiben_NurMitSchalter()
    {
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_FASSUNG5_SCHREIBEN") != "1")
        {
            return;
        }
        var neu = StadtFassung.MitLichtDatei(Bytes(Datei2), 5, StadtbauFassung4Tests.BisA151(() => Lichtkarte.Rechnen(Szene(StadtbauFassung2Tests.Fassung2.Value))!));
        File.WriteAllBytes(Path.Combine(Pfade.Wurzel, Datei5), neu);
        File.WriteAllBytes(Path.Combine(Pfade.Wurzel, Kopie), neu);
    }

    [Fact]
    public void Fassung5_FormatOhneFund()
    {
        var f = Fassung5.Value;
        Assert.Equal(5, f.Nummer);
        Assert.Equal(AktiveFassung.Stadt1, f.StadtId);
        Assert.Empty(StadtbauPruefung.Format(Py.Lesen(Bytes(Datei5))));
        Assert.Empty(StadtbauPruefung.Inhalt(Fassung5.Value, SpielInhaltTests.Inhalt));
        Assert.Equal(Bytes(Datei5), Bytes(Kopie));
        Assert.NotNull(f.Licht);
    }

    /// <summary>Jede Zeile von Fassung 4 steht gleich in Fassung 5, ausser "fassung", "licht" und Pruefsumme (also Fassung 2 plus Licht).</summary>
    [Fact]
    public void Fassung5_GleichFassung4_BisAufNummerLichtUndPruefsumme()
    {
        var alt = Encoding.UTF8.GetString(Bytes(Datei4)).Split('\n');
        var neu = Encoding.UTF8.GetString(Bytes(Datei5)).Split('\n');
        Assert.Equal(alt.Length, neu.Length);
        var anders = Enumerable.Range(0, alt.Length).Where(i => alt[i] != neu[i]).ToList();
        Assert.Equal(3, anders.Count);
        Assert.Contains("\"fassung\": 5,", neu[anders[0]], StringComparison.Ordinal);
        Assert.StartsWith(" \"licht\": ", neu[anders[1]], StringComparison.Ordinal);
        Assert.StartsWith(" \"pruefsumme\": ", neu[anders[2]], StringComparison.Ordinal);
        var f2 = StadtbauFassung2Tests.Fassung2.Value;
        Assert.True(Py.Gleich(f2.Stadtdaten, Fassung5.Value.Stadtdaten));
        Assert.True(Py.Gleich(f2.Karte, Fassung5.Value.Karte));
        Assert.True(Py.Gleich(f2.Innenraeume, Fassung5.Value.Innenraeume));
    }

    /// <summary>
    /// Datei = Spiel: das Licht der Datei ist genau das, was die Szene des Spiels zu Fassung 5 rechnet. Gegenprobe: das Licht der
    /// Fassung 4 weicht davon ab (am Fuss der Betriebswerkstatt, P12-648).
    /// </summary>
    [Fact]
    public void Licht_GleichDerRechnungDesSpiels_GegenprobeFassung4()
    {
        var sz = StadtbauFassung4Tests.BisA151(() => Szene(Fassung5.Value));
        var datei = Fassung5.Value.Licht!;
        // A 1.52.0: mit den Fassaden bis A 1.51.0 (siehe StadtbauFassung4Tests.BisA151)
        var gerechnet = StadtbauFassung4Tests.BisA151(() => Lichtkarte.Rechnen(sz)!);
        Assert.Equal((gerechnet.Breite, gerechnet.Hoehe, gerechnet.X, gerechnet.Z), (datei.Breite, datei.Hoehe, datei.X, datei.Z));
        Assert.True(gerechnet.Rg.AsSpan().SequenceEqual(datei.Rg), "Licht der Datei weicht von der Rechnung des Spiels ab");
        Assert.Same(datei, sz.GebackenesLicht);
        Assert.False(StadtbauFassung4Tests.Fassung4.Value.Licht!.Rg.AsSpan().SequenceEqual(datei.Rg), "Fassung 4 hat schon das neue Licht");
    }

    /// <summary>Schreiben ueber <see cref="StadtFassung.Schreiben"/> ergibt dieselben Bytes wie die Datei (Werkzeug schreibt gleich).</summary>
    [Fact]
    public void Schreiben_GleichDerDatei()
    {
        Assert.Equal(Bytes(Datei5), Fassung5.Value.Schreiben());
    }
}
