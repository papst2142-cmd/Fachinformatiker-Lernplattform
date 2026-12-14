using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.62.0 (Weisung P12-876, Nico 12.12.2026 "das ein Tag dadurch 24 min geht", Sollwert-Aenderung Nr. 43): die Spielfigur im
/// Godot-Spiel geht draussen hoechstens 3,0 m/s (B2P-31 F1 = a); ein Spieltag 07:00-20:00 dauert dabei 24 Minuten reines Gehen.
/// 24 min x 3,0 m/s = 4 320 m = 1 728 Zellen (je 2,5 m), 780 Spielminuten je 1 728 Zellen = 65 je 144. Die Uhr der Stadt 1
/// laeuft darum 65 Spielminuten je 144 Schritte (bis A 1.61.x 13 je 105: dieselbe Strecke kostete 15 min bei 17,5 m/s; B2P-31 hatte
/// das Tempo heute mit 4,77 m/s falsch angesetzt, der Fehler wird in der Uhr ausgeglichen, nicht im Tempo).
/// Stadt 1 Fassung 8 = Fassung 7 bytegleich bis auf "fassung", die Uhr in "stadtdaten" (<c>"minuten_je_schritt": 65</c>,
/// <c>"schritte_je_minuten": 144</c>) und die Pruefsumme. Neu schreiben nur mit <c>LERNPLATTFORM_FASSUNG8_SCHREIBEN=1</c>.
/// </summary>
public sealed class StadtbauFassung8Tests
{
    private const string Datei8 = AktiveFassung.Ordner + "stadt1_fassung8.fistadt";
    private const string Datei7 = AktiveFassung.Ordner + "stadt1_fassung7.fistadt";
    private const string Kopie = "tests/Stadtbau.Tests/Testdaten/stadt1_fassung8_S0.81.0.fistadt";

    /// <summary>Spielminuten je <see cref="Schritte"/> Schritte (P12-876).</summary>
    public const long Minuten = 65;

    /// <summary>Schritte (Zellen) je <see cref="Minuten"/> Spielminuten (P12-876).</summary>
    public const long Schritte = 144;

    private static byte[] Bytes(string pfad) => File.ReadAllBytes(Path.Combine(Pfade.Wurzel, pfad));

    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    internal static readonly Lazy<StadtFassung> Fassung8 = new(() => AktiveFassung.LadenNummer(Lesen, 8));

    /// <summary>Fassung 7 frisch geladen, Uhr 65 je 144, Nummer 8 (so entsteht die Datei).</summary>
    private static StadtFassung Neu()
    {
        var f7 = AktiveFassung.LadenNummer(Lesen, 7);
        var uhr = (PyObjekt)f7.Stadtdaten["uhr"]!;
        Py.Setzen(uhr, "minuten_je_schritt", Minuten);
        Py.Setzen(uhr, Gehuhr.NennerSchluessel, Schritte);
        return new StadtFassung
        {
            StadtId = f7.StadtId,
            Nummer = 8,
            Basis = f7.Basis,
            Werkzeug = f7.Werkzeug,
            Erstellt = f7.Erstellt,
            Nachricht = f7.Nachricht,
            Karte = f7.Karte,
            Stadtdaten = f7.Stadtdaten,
            Innenraeume = f7.Innenraeume,
            Laternen = f7.Laternen,
            Beete = f7.Beete,
            Licht = f7.Licht,
        };
    }

    [Fact]
    public void Schreiben_NurMitSchalter()
    {
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_FASSUNG8_SCHREIBEN") != "1")
        {
            return;
        }
        var neu = Neu().Schreiben();
        File.WriteAllBytes(Path.Combine(Pfade.Wurzel, Datei8), neu);
        File.WriteAllBytes(Path.Combine(Pfade.Wurzel, Kopie), neu);
    }

    /// <summary>Seit A 1.63.0 (Weisung P12-904, Nr. 45) gilt Fassung 9; Fassung 8 bleibt unveraendert liegen.</summary>
    [Fact]
    public void Fassung8_FormatOhneFund()
    {
        var f = Fassung8.Value;
        Assert.Equal(8, f.Nummer);
        Assert.Equal(AktiveFassung.Stadt1, f.StadtId);
        var d = Py.Lesen(Bytes(Datei8));
        Assert.Empty(StadtbauPruefung.Format(d));
        Assert.Equal(8L, Py.Int(((PyObjekt)d!)["formatversion"]));
        Assert.Empty(StadtbauPruefung.Inhalt(Fassung8.Value, SpielInhaltTests.Inhalt));
        Assert.Equal(Bytes(Datei8), Bytes(Kopie));
        Assert.NotNull(f.Licht);
    }

    /// <summary>Jede Zeile von Fassung 7 steht gleich in Fassung 8, ausser Nummer, Stadtdaten (nur die Uhr) und Pruefsumme.</summary>
    [Fact]
    public void Fassung8_GleichFassung7_BisAufNummerUhrUndPruefsumme()
    {
        var alt = Encoding.UTF8.GetString(Bytes(Datei7)).Split('\n');
        var neu = Encoding.UTF8.GetString(Bytes(Datei8)).Split('\n');
        Assert.Equal(alt.Length, neu.Length);
        var anders = Enumerable.Range(0, alt.Length).Where(i => alt[i] != neu[i]).ToList();
        Assert.Equal(3, anders.Count);
        Assert.Contains("\"fassung\": 8,", neu[anders[0]], StringComparison.Ordinal);
        Assert.StartsWith(" \"stadtdaten\": ", neu[anders[1]], StringComparison.Ordinal);
        Assert.Equal(alt[anders[1]].Replace("\"minuten_je_schritt\": 13, \"heim\": \"zuhause\", \"schritte_je_minuten\": 105}", "\"minuten_je_schritt\": 65, \"heim\": \"zuhause\", \"schritte_je_minuten\": 144}", StringComparison.Ordinal), neu[anders[1]]);
        Assert.StartsWith(" \"pruefsumme\": ", neu[anders[2]], StringComparison.Ordinal);
        var f7 = StadtbauFassung7Tests.Fassung7.Value;
        var f8 = Fassung8.Value;
        Assert.True(Py.Gleich(f7.Karte, f8.Karte));
        Assert.True(Py.Gleich(f7.Innenraeume, f8.Innenraeume));
        Assert.True(f7.Licht!.Rg.AsSpan().SequenceEqual(f8.Licht!.Rg));
    }

    /// <summary>
    /// Die Uhr der Fassung 8: 65 je 144; ein Tag 07:00-20:00 (780 Minuten) = 1 728 Schritte = 4 320 m = 24 min bei 3,0 m/s.
    /// Gegenprobe Fassung 7 = 13 je 105 (6 300 Schritte, bei 3,0 m/s 87,5 min).
    /// </summary>
    [Fact]
    public void Uhr_65Je144_TagGleich1728Schritte_GegenprobeFassung7()
    {
        var stadt8 = Fassung8.Value.StadtFuer(Fassung8.Value.MitKarte(SpielInhaltTests.Inhalt));
        Assert.Equal(new Gehuhr(Minuten, Schritte), stadt8.Gehuhr);
        Assert.Equal(780, (20 * 60) - stadt8.Beginn);
        Assert.Equal(780, stadt8.Gehminuten(0, 1728));
        Assert.Equal(779, stadt8.Gehminuten(0, 1727));
        var stadt7 = StadtbauFassung7Tests.Fassung7.Value.StadtFuer(StadtbauFassung7Tests.Fassung7.Value.MitKarte(SpielInhaltTests.Inhalt));
        Assert.Equal(new Gehuhr(13, 105), stadt7.Gehuhr);
        Assert.Equal(213, stadt7.Gehminuten(0, 1728));
    }

    /// <summary>Schreiben ueber <see cref="StadtFassung.Schreiben"/> ergibt dieselben Bytes wie die Datei (Werkzeug schreibt gleich).</summary>
    [Fact]
    public void Schreiben_GleichDerDatei()
    {
        Assert.Equal(Bytes(Datei8), Fassung8.Value.Schreiben());
        Assert.Equal(Bytes(Datei8), Neu().Schreiben());
    }
}
