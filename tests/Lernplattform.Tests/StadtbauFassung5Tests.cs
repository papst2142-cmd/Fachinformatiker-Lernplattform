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
/// Seit A 1.56.1 (Weisung GP-75, Sollwert-Aenderung Nr. 40) gilt Fassung 6 (Licht mit den kleineren Tuerplatten); Fassung 5 bleibt
/// unveraendert liegen, ihr Licht ist die Rechnung des Spiels mit den Tuerplatten bis A 1.55.4 (<see cref="Tuerfeld.PlatteAltFuerProbe"/>).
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

    /// <summary>A 1.56.1 (GP-75): Rechnung mit den Tuerplatten bis A 1.55.4 (so entstand das Licht der Fassungen 4 und 5).</summary>
    internal static T MitPlattenBisA1554<T>(Func<T> rechnung)
    {
        Tuerfeld.PlatteAltFuerProbe = true;
        try
        {
            return rechnung();
        }
        finally
        {
            Tuerfeld.PlatteAltFuerProbe = false;
        }
    }

    [Fact]
    public void Schreiben_NurMitSchalter()
    {
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_FASSUNG5_SCHREIBEN") != "1")
        {
            return;
        }
        var neu = StadtFassung.MitLichtDatei(Bytes(Datei2), 5, MitPlattenBisA1554(() => Lichtkarte.Rechnen(Szene(StadtbauFassung2Tests.Fassung2.Value))!));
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
    /// Datei = Spiel (bis A 1.55.4): das Licht der Datei ist genau das, was die Szene des Spiels zu Fassung 5 mit den Tuerplatten bis
    /// A 1.55.4 rechnet; mit den Tuerplatten von heute gilt Fassung 6 (<see cref="StadtbauFassung6Tests"/>). Gegenprobe: das Licht der
    /// Fassung 4 weicht davon ab (am Fuss der Betriebswerkstatt, P12-648).
    /// </summary>
    [Fact]
    public void Licht_GleichDerRechnungDesSpiels_PlattenBisA1554_GegenprobeFassung4()
    {
        var sz = MitPlattenBisA1554(() => Szene(Fassung5.Value));
        var datei = Fassung5.Value.Licht!;
        var gerechnet = MitPlattenBisA1554(() => Lichtkarte.Rechnen(Szene(Fassung5.Value))!);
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
