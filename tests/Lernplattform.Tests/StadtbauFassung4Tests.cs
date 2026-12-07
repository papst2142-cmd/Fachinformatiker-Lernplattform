using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.51.0 (Weisung P12-640, Nico 04.12.2026 12:19 MEZ, Sollwert-Aenderung Nr. 37): die Tueren sitzen seit P12-640 auf glatter Wand
/// (Tuerfeld, weg von Hausecke und Pfeiler); das gebackene Licht der Fassung 3 passte an den Tueren nicht mehr (Schatten und Saum
/// am Hausfuss der alten Tueren). Stadt 1 Fassung 4 = Fassung 2 bytegleich plus das Licht der Szene von heute; neu sind nur der
/// Kopf ("formatversion" 6, "fassung" 4), die Zeile "licht" und die Pruefsumme. Nicos Stadt (Fassung 2) bleibt unveraendert.
/// Neu schreiben nur mit <c>LERNPLATTFORM_FASSUNG4_SCHREIBEN=1</c> (nie von Hand).
/// Seit Weisung P12-648 (Sollwert-Aenderung Nr. 38) gilt Fassung 5 (Licht mit den Kaesten auf der Wand); Fassung 4 bleibt unveraendert
/// liegen, ihr Licht ist die Rechnung des Spiels mit den Kaesten an der Kante des Hauskastens (<see cref="StadtSzene.TorAltFuerTests"/>).
/// </summary>
public sealed class StadtbauFassung4Tests
{
    private const string Datei4 = AktiveFassung.Ordner + "stadt1_fassung4.fistadt";
    private const string Datei3 = AktiveFassung.Ordner + "stadt1_fassung3.fistadt";
    private const string Datei2 = AktiveFassung.Ordner + "stadt1_fassung2.fistadt";
    private const string Kopie = "tests/Stadtbau.Tests/Testdaten/stadt1_fassung4_S0.78.0.fistadt";

    private static byte[] Bytes(string pfad) => File.ReadAllBytes(Path.Combine(Pfade.Wurzel, pfad));

    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    internal static readonly Lazy<StadtFassung> Fassung4 = new(() => AktiveFassung.LadenNummer(Lesen, 4));

    /// <summary>Szene des Spiels zu einer Fassung (neuer Spielstand, Sommer, ohne Fest), wie das Spiel sie zeichnet.</summary>
    private static StadtSzene Szene(StadtFassung f) =>
        StadtSzene.Bauen(f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt)), null, SpielGrafikTests.Bibliothek.Value, null, FestDekoTests.Daten.Value);

    /// <summary>A 1.51.0: Rechnung mit den Kaesten wie vor Weisung P12-648 (so entstand das Licht der Fassung 4).</summary>
    internal static T MitKaestenVorP12648<T>(Func<T> rechnung)
    {
        StadtSzene.TorAltFuerTests = true;
        try
        {
            return rechnung();
        }
        finally
        {
            StadtSzene.TorAltFuerTests = false;
        }
    }

    /// <summary>
    /// A 1.52.0: das Licht der festen Dateien gilt mit den Fassaden bis A 1.51.0 (das Tuerfeld unter dem Deckel, P12-665, wirft
    /// einen anderen Schatten); die neuen Fassaden pruefen Baupruefung677Tests bis Baupruefung683Tests mit Gegenprobe.
    /// </summary>
    internal static T BisA151<T>(Func<T> rechnung)
    {
        var vorher = Gegenprobe.OhneFuerTests;
        Gegenprobe.OhneFuerTests = (vorher is null ? "" : vorher + ",") + Gegenprobe.BisA151;
        try
        {
            return rechnung();
        }
        finally
        {
            Gegenprobe.OhneFuerTests = vorher;
        }
    }

    [Fact]
    public void Schreiben_NurMitSchalter()
    {
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_FASSUNG4_SCHREIBEN") != "1")
        {
            return;
        }
        var neu = StadtFassung.MitLichtDatei(Bytes(Datei2), 4, MitKaestenVorP12648(() => Lichtkarte.Rechnen(Szene(StadtbauFassung2Tests.Fassung2.Value))!));
        File.WriteAllBytes(Path.Combine(Pfade.Wurzel, Datei4), neu);
        File.WriteAllBytes(Path.Combine(Pfade.Wurzel, Kopie), neu);
    }

    [Fact]
    public void Fassung4_FormatOhneFund()
    {
        var f = Fassung4.Value;
        Assert.Equal(4, f.Nummer);
        Assert.Equal(AktiveFassung.Stadt1, f.StadtId);
        Assert.Empty(StadtbauPruefung.Format(Py.Lesen(Bytes(Datei4))));
        Assert.Empty(StadtbauPruefung.Inhalt(Fassung4.Value, SpielInhaltTests.Inhalt));
        Assert.Equal(Bytes(Datei4), Bytes(Kopie));
        Assert.NotNull(f.Licht);
    }

    /// <summary>Jede Zeile von Fassung 3 steht gleich in Fassung 4, ausser "fassung", "licht" und Pruefsumme (also Fassung 2 plus Licht).</summary>
    [Fact]
    public void Fassung4_GleichFassung3_BisAufNummerLichtUndPruefsumme()
    {
        var alt = Encoding.UTF8.GetString(Bytes(Datei3)).Split('\n');
        var neu = Encoding.UTF8.GetString(Bytes(Datei4)).Split('\n');
        Assert.Equal(alt.Length, neu.Length);
        var anders = Enumerable.Range(0, alt.Length).Where(i => alt[i] != neu[i]).ToList();
        Assert.Equal(3, anders.Count);
        Assert.Contains("\"fassung\": 4,", neu[anders[0]], StringComparison.Ordinal);
        Assert.StartsWith(" \"licht\": ", neu[anders[1]], StringComparison.Ordinal);
        Assert.StartsWith(" \"pruefsumme\": ", neu[anders[2]], StringComparison.Ordinal);
        var f2 = StadtbauFassung2Tests.Fassung2.Value;
        Assert.True(Py.Gleich(f2.Stadtdaten, Fassung4.Value.Stadtdaten));
        Assert.True(Py.Gleich(f2.Karte, Fassung4.Value.Karte));
        Assert.True(Py.Gleich(f2.Innenraeume, Fassung4.Value.Innenraeume));
    }

    /// <summary>
    /// Datei = Spiel (bis Weisung P12-648): das Licht der Datei ist genau das, was die Szene des Spiels zu Fassung 4 mit den Kaesten
    /// an der Kante des Hauskastens rechnet; mit den Kaesten von heute gilt Fassung 5 (<see cref="StadtbauFassung5Tests"/>).
    /// Gegenprobe: das Licht der Fassung 3 weicht davon ab (an den Tueren aus P12-640).
    /// </summary>
    [Fact]
    public void Licht_GleichDerRechnungDesSpiels_KaestenVorP12648_GegenprobeFassung3()
    {
        var sz = MitKaestenVorP12648(() => Szene(Fassung4.Value));
        var datei = Fassung4.Value.Licht!;
        var gerechnet = BisA151(() => MitKaestenVorP12648(() => Lichtkarte.Rechnen(Szene(Fassung4.Value))!));
        Assert.Equal((gerechnet.Breite, gerechnet.Hoehe, gerechnet.X, gerechnet.Z), (datei.Breite, datei.Hoehe, datei.X, datei.Z));
        Assert.True(gerechnet.Rg.AsSpan().SequenceEqual(datei.Rg), "Licht der Datei weicht von der Rechnung des Spiels ab");
        Assert.Same(datei, sz.GebackenesLicht);
        Assert.False(StadtbauFassung3Tests.Fassung3.Value.Licht!.Rg.AsSpan().SequenceEqual(datei.Rg), "Fassung 3 hat schon das neue Licht");
    }

    /// <summary>Schreiben ueber <see cref="StadtFassung.Schreiben"/> ergibt dieselben Bytes wie die Datei (Werkzeug schreibt gleich).</summary>
    [Fact]
    public void Schreiben_GleichDerDatei()
    {
        Assert.Equal(Bytes(Datei4), Fassung4.Value.Schreiben());
    }
}
