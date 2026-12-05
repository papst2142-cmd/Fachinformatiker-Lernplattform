using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Welle G5b (A 1.50.0, Weisung P12-597, Nico 1a, Sollwert-Aenderung Nr. 35): Stadt 1 Fassung 3 = Fassung 2 bytegleich plus
/// gebackenes Licht (Zeile "licht" vor der Pruefsumme); neu sind nur der Kopf ("formatversion" 6, "fassung" 3) und die
/// Pruefsumme. Das Licht der Datei ist genau das Licht, das die Szene des Spiels aus ihren Haeusern rechnet (Datei = Spiel);
/// eine Datei ohne Licht zeichnet ohne Licht. Neu schreiben nur mit <c>LERNPLATTFORM_FASSUNG3_SCHREIBEN=1</c> (nie von Hand).
/// Seit A 1.51.0 (Weisung P12-640, Sollwert-Aenderung Nr. 37) gilt Fassung 4 (Licht mit den Tueren aus P12-640); Fassung 3 bleibt
/// unveraendert liegen, ihr Licht ist die Rechnung des Spiels mit den Tueren wie vor P12-640 (<see cref="Tuerfeld.AltFuerTests"/>).
/// </summary>
public sealed class StadtbauFassung3Tests
{
    private const string Datei3 = AktiveFassung.Ordner + "stadt1_fassung3.fistadt";
    private const string Datei2 = AktiveFassung.Ordner + "stadt1_fassung2.fistadt";
    private const string Kopie = "tests/Stadtbau.Tests/Testdaten/stadt1_fassung3_S0.77.0.fistadt";

    private static byte[] Bytes(string pfad) => File.ReadAllBytes(Path.Combine(Pfade.Wurzel, pfad));

    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    internal static readonly Lazy<StadtFassung> Fassung3 = new(() => AktiveFassung.LadenNummer(Lesen, 3));

    /// <summary>Szene des Spiels zu einer Fassung (neuer Spielstand, Sommer, ohne Fest), wie das Spiel sie zeichnet.</summary>
    private static StadtSzene Szene(StadtFassung f) =>
        StadtSzene.Bauen(f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt)), null, SpielGrafikTests.Bibliothek.Value, null, FestDekoTests.Daten.Value);

    /// <summary>Das Licht von Fassung 2 aus der Szene des Spiels (Grundlage der Fassung 3).</summary>
    private static readonly Lazy<Lichtkarte> Licht2 = new(() => MitTuerenVorP12640(() => Lichtkarte.Rechnen(Szene(StadtbauFassung2Tests.Fassung2.Value))!));

    /// <summary>
    /// A 1.51.0: Rechnung mit den Tueren wie vor Weisung P12-640 (so entstand das Licht der Fassung 3), dazu die Kaesten an der Kante
    /// des Hauskastens wie vor Weisung P12-648.
    /// </summary>
    private static T MitTuerenVorP12640<T>(Func<T> rechnung)
    {
        Tuerfeld.AltFuerTests = true;
        StadtSzene.TorAltFuerTests = true;
        try
        {
            return rechnung();
        }
        finally
        {
            StadtSzene.TorAltFuerTests = false;
            Tuerfeld.AltFuerTests = false;
        }
    }

    [Fact]
    public void Schreiben_NurMitSchalter()
    {
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_FASSUNG3_SCHREIBEN") != "1")
        {
            return;
        }
        var neu = StadtFassung.MitLichtDatei(Bytes(Datei2), 3, Licht2.Value);
        File.WriteAllBytes(Path.Combine(Pfade.Wurzel, Datei3), neu);
        File.WriteAllBytes(Path.Combine(Pfade.Wurzel, Kopie), neu);
    }

    [Fact]
    public void Fassung3_FormatOhneFund()
    {
        var f = Fassung3.Value;
        Assert.Equal(3, f.Nummer);
        Assert.Equal(AktiveFassung.Stadt1, f.StadtId);
        Assert.Empty(StadtbauPruefung.Format(Py.Lesen(Bytes(Datei3))));
        Assert.Empty(StadtbauPruefung.Inhalt(Fassung3.Value, SpielInhaltTests.Inhalt));
        Assert.Equal(Bytes(Datei3), Bytes(Kopie));
        Assert.NotNull(f.Licht);
    }

    /// <summary>Jede Zeile von Fassung 2 steht gleich in Fassung 3, ausser Formatnummer, Kopf und Pruefsumme; dazu genau die Zeile "licht".</summary>
    [Fact]
    public void Fassung3_GleichFassung2_BisAufKopfUndLicht()
    {
        var alt = Encoding.UTF8.GetString(Bytes(Datei2)).Split('\n');
        var neu = Encoding.UTF8.GetString(Bytes(Datei3)).Split('\n');
        Assert.Equal(alt.Length + 1, neu.Length);
        var lichtZeile = Array.FindIndex(neu, z => z.StartsWith(" \"licht\": ", StringComparison.Ordinal));
        Assert.Equal(neu.Length - 4, lichtZeile);
        var ohneLicht = neu.Where((_, i) => i != lichtZeile).ToArray();
        var anders = Enumerable.Range(0, alt.Length).Where(i => alt[i] != ohneLicht[i]).ToList();
        Assert.Equal(3, anders.Count);
        Assert.Equal(" \"formatversion\": 6,", ohneLicht[anders[0]]);
        Assert.Contains("\"fassung\": 3,", ohneLicht[anders[1]], StringComparison.Ordinal);
        Assert.StartsWith(" \"pruefsumme\": ", ohneLicht[anders[2]], StringComparison.Ordinal);
        // Gegenprobe: alles ausser Kopf und Licht ist inhaltlich Fassung 2
        var f2 = StadtbauFassung2Tests.Fassung2.Value;
        Assert.True(Py.Gleich(f2.Stadtdaten, Fassung3.Value.Stadtdaten));
        Assert.True(Py.Gleich(f2.Karte, Fassung3.Value.Karte));
        Assert.True(Py.Gleich(f2.Innenraeume, Fassung3.Value.Innenraeume));
        Assert.Null(f2.Licht);
    }

    /// <summary>
    /// Datei = Spiel (bis A 1.51.0): das Licht der Datei ist genau das, was die Szene des Spiels zu Fassung 3 mit den Tueren wie vor
    /// P12-640 rechnet; mit den Tueren von heute gilt Fassung 4 (<see cref="StadtbauFassung4Tests"/>).
    /// </summary>
    [Fact]
    public void Licht_GleichDerRechnungDesSpiels_TuerenVorP12640()
    {
        var sz = Szene(Fassung3.Value);
        var datei = Fassung3.Value.Licht!;
        var gerechnet = MitTuerenVorP12640(() => Lichtkarte.Rechnen(Szene(Fassung3.Value))!);
        Assert.Equal((gerechnet.Breite, gerechnet.Hoehe, gerechnet.X, gerechnet.Z), (datei.Breite, datei.Hoehe, datei.X, datei.Z));
        Assert.True(gerechnet.Rg.AsSpan().SequenceEqual(datei.Rg), "Licht der Datei weicht von der Rechnung des Spiels ab");
        // die Szene nimmt das Licht aus der Datei
        Assert.Same(datei, sz.GebackenesLicht);
        // Gegenprobe: Fassung 2 (ohne Licht) zeichnet ohne Licht
        Assert.Null(Szene(StadtbauFassung2Tests.Fassung2.Value).GebackenesLicht);
    }

    [Fact]
    public void Licht_LesenUndSchreiben_Bitgleich_UndKaputtIstRot()
    {
        var licht = Fassung3.Value.Licht!;
        var daten = licht.AlsDaten();
        var (wieder, fund) = Lichtkarte.Lesen(daten);
        Assert.Null(fund);
        Assert.Equal(licht.Rg, wieder!.Rg);
        // Gegenproben: falsche Groesse, kein Base64, unbekanntes Verfahren, fehlendes Feld
        var falsch = (PyObjekt)Py.Kopie(daten)!;
        Py.Setzen(falsch, "breite", licht.Breite + 1L);
        Assert.NotNull(Lichtkarte.Lesen(falsch).Fund);
        falsch = (PyObjekt)Py.Kopie(daten)!;
        Py.Setzen(falsch, "daten", "%%%");
        Assert.NotNull(Lichtkarte.Lesen(falsch).Fund);
        falsch = (PyObjekt)Py.Kopie(daten)!;
        Py.Setzen(falsch, "verfahren", 2L);
        Assert.NotNull(Lichtkarte.Lesen(falsch).Fund);
        var ohneZelle = new PyObjekt();
        foreach (var (k, v) in daten.Where(p => p.Key != "zelle"))
        {
            ohneZelle.Add(k, v);
        }
        Assert.NotNull(Lichtkarte.Lesen(ohneZelle).Fund);
        // Formatnummer: mit Licht 6, eine Datei mit Licht und Nummer 1 ist rot
        var text = Encoding.UTF8.GetString(Bytes(Datei3)).Replace(" \"formatversion\": 6,", " \"formatversion\": 1,", StringComparison.Ordinal);
        Assert.Contains(StadtbauPruefung.Format(Py.Lesen(Encoding.UTF8.GetBytes(text))), t => t.Contains("passt aber nicht zum Inhalt", StringComparison.Ordinal));
    }

    /// <summary>Schreiben ueber <see cref="StadtFassung.Schreiben"/> ergibt dieselben Bytes wie die Datei (Werkzeug schreibt gleich).</summary>
    [Fact]
    public void Schreiben_GleichDerDatei()
    {
        Assert.Equal(Bytes(Datei3), Fassung3.Value.Schreiben());
    }
}
