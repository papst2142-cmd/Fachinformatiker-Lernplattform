using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.56.1 (Weisungen GP-71/GP-74, Nico 09.12.2026 17:29 MEZ Weisung GP-75, Sollwert-Aenderung Nr. 40): die Tuerplatten sind nur
/// noch so gross wie Tuer samt Rahmen und enden unter Obergeschoss und Band; das gebackene Licht der Fassung 5 passte an diesen Tueren
/// nicht mehr (Schatten und Saum der alten, breiten Platten). Stadt 1 Fassung 6 = Fassung 5 bytegleich bis auf "fassung", "licht" und
/// die Pruefsumme (also Fassung 2 plus das Licht der Szene von heute). Nicos Stadt (Fassung 2) bleibt unveraendert.
/// Neu schreiben nur mit <c>LERNPLATTFORM_FASSUNG6_SCHREIBEN=1</c> (nie von Hand). Seit A 1.59.0 (Weisung P12-790, Sollwert-Aenderung
/// Nr. 41) gilt Fassung 7 (Uhr 13 je 105 Schritte); Fassung 6 bleibt unveraendert liegen.
/// </summary>
public sealed class StadtbauFassung6Tests
{
    private const string Datei6 = AktiveFassung.Ordner + "stadt1_fassung6.fistadt";
    private const string Datei5 = AktiveFassung.Ordner + "stadt1_fassung5.fistadt";
    private const string Datei2 = AktiveFassung.Ordner + "stadt1_fassung2.fistadt";
    private const string Kopie = "tests/Stadtbau.Tests/Testdaten/stadt1_fassung6_S0.80.4.fistadt";

    private static byte[] Bytes(string pfad) => File.ReadAllBytes(Path.Combine(Pfade.Wurzel, pfad));

    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    internal static readonly Lazy<StadtFassung> Fassung6 = new(() => AktiveFassung.LadenNummer(Lesen, 6));

    /// <summary>Szene des Spiels zu einer Fassung (neuer Spielstand, Sommer, ohne Fest), wie das Spiel sie zeichnet.</summary>
    private static StadtSzene Szene(StadtFassung f) =>
        StadtSzene.Bauen(f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt)), null, SpielGrafikTests.Bibliothek.Value, null, FestDekoTests.Daten.Value);

    [Fact]
    public void Schreiben_NurMitSchalter()
    {
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_FASSUNG6_SCHREIBEN") != "1")
        {
            return;
        }
        var neu = StadtFassung.MitLichtDatei(Bytes(Datei2), 6, Lichtkarte.Rechnen(Szene(StadtbauFassung2Tests.Fassung2.Value))!);
        File.WriteAllBytes(Path.Combine(Pfade.Wurzel, Datei6), neu);
        File.WriteAllBytes(Path.Combine(Pfade.Wurzel, Kopie), neu);
    }

    [Fact]
    public void Fassung6_FormatOhneFund()
    {
        var f = Fassung6.Value;
        Assert.Equal(6, f.Nummer);
        Assert.Equal(AktiveFassung.Stadt1, f.StadtId);
        Assert.Empty(StadtbauPruefung.Format(Py.Lesen(Bytes(Datei6))));
        Assert.Empty(StadtbauPruefung.Inhalt(Fassung6.Value, SpielInhaltTests.Inhalt));
        Assert.Equal(Bytes(Datei6), Bytes(Kopie));
        Assert.NotNull(f.Licht);
    }

    /// <summary>Jede Zeile von Fassung 5 steht gleich in Fassung 6, ausser "fassung", "licht" und Pruefsumme (also Fassung 2 plus Licht).</summary>
    [Fact]
    public void Fassung6_GleichFassung5_BisAufNummerLichtUndPruefsumme()
    {
        var alt = Encoding.UTF8.GetString(Bytes(Datei5)).Split('\n');
        var neu = Encoding.UTF8.GetString(Bytes(Datei6)).Split('\n');
        Assert.Equal(alt.Length, neu.Length);
        var anders = Enumerable.Range(0, alt.Length).Where(i => alt[i] != neu[i]).ToList();
        Assert.Equal(3, anders.Count);
        Assert.Contains("\"fassung\": 6,", neu[anders[0]], StringComparison.Ordinal);
        Assert.StartsWith(" \"licht\": ", neu[anders[1]], StringComparison.Ordinal);
        Assert.StartsWith(" \"pruefsumme\": ", neu[anders[2]], StringComparison.Ordinal);
        var f2 = StadtbauFassung2Tests.Fassung2.Value;
        Assert.True(Py.Gleich(f2.Stadtdaten, Fassung6.Value.Stadtdaten));
        Assert.True(Py.Gleich(f2.Karte, Fassung6.Value.Karte));
        Assert.True(Py.Gleich(f2.Innenraeume, Fassung6.Value.Innenraeume));
    }

    /// <summary>
    /// Datei = Spiel: das Licht der Datei ist genau das, was die Szene des Spiels zu Fassung 6 rechnet. Gegenprobe: das Licht der
    /// Fassung 5 weicht davon ab (an den Tueren mit den alten, breiten Platten).
    /// </summary>
    [Fact]
    public void Licht_GleichDerRechnungDesSpiels_GegenprobeFassung5()
    {
        var sz = Szene(Fassung6.Value);
        var datei = Fassung6.Value.Licht!;
        var gerechnet = Lichtkarte.Rechnen(sz)!;
        Assert.Equal((gerechnet.Breite, gerechnet.Hoehe, gerechnet.X, gerechnet.Z), (datei.Breite, datei.Hoehe, datei.X, datei.Z));
        Assert.True(gerechnet.Rg.AsSpan().SequenceEqual(datei.Rg), "Licht der Datei weicht von der Rechnung des Spiels ab");
        Assert.Same(datei, sz.GebackenesLicht);
        Assert.False(StadtbauFassung5Tests.Fassung5.Value.Licht!.Rg.AsSpan().SequenceEqual(datei.Rg), "Fassung 5 hat schon das neue Licht");
    }

    /// <summary>Schreiben ueber <see cref="StadtFassung.Schreiben"/> ergibt dieselben Bytes wie die Datei (Werkzeug schreibt gleich).</summary>
    [Fact]
    public void Schreiben_GleichDerDatei()
    {
        Assert.Equal(Bytes(Datei6), Fassung6.Value.Schreiben());
    }
}
