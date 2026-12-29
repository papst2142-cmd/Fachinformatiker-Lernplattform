using System.Globalization;
using System.Text.RegularExpressions;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.10 (Weisung GU-45bv Punkte 1, 7 und 10): die Zeilen "Einstellungen im Spiel" und der Stand der Lastanpassung im Bericht des
/// Godot-Spiels. Jede Zahl hat eine Bereichspruefung (<see cref="Pruefen"/>); ein unsinniger Wert steht als "nicht messbar", und
/// die Pruefung selbst ist rot, wenn ihr eine Zeile mit Unsinn-Zahl vorgelegt wird (Gegenprobe).
/// </summary>
public sealed partial class GodotSpielGrafikZeileTests
{
    private const double Takt = 1000.0 / 60;

    [GeneratedRegex(@"Auflösung (\d+) %")]
    private static partial Regex AufloesungZahl();

    [GeneratedRegex(@"Bilder je Sekunde höchstens (-?\d+)")]
    private static partial Regex BilderZahl();

    [GeneratedRegex(@"Takt-Treue (-?\d+) von (-?\d+) Bildern im Takt")]
    private static partial Regex TaktTreue();

    [GeneratedRegex(@"Wechsel (-?\d+)")]
    private static partial Regex WechselZahl();

    /// <summary>
    /// Bereichspruefung der Bericht-Zeilen (Punkt 7): Aufloesung 25-200 %, Bilder 1-240, Takt-Treue 0 bis Bilder, Wechsel nicht kleiner
    /// als die genannten letzten Wechsel. Rueckgabe: Fehler (leer = plausibel).
    /// </summary>
    private static List<string> Pruefen(string einstellungen, string? anpassung = null)
    {
        var fehler = new List<string>();
        if (!einstellungen.StartsWith(SpielGrafikZeile.Anfang, StringComparison.Ordinal))
        {
            fehler.Add("Anfang fehlt");
        }
        if (AufloesungZahl().Match(einstellungen) is { Success: true } a)
        {
            var p = int.Parse(a.Groups[1].Value, CultureInfo.InvariantCulture);
            if (p is < SpielGrafikZeile.AufloesungMin or > SpielGrafikZeile.AufloesungMax)
            {
                fehler.Add("Auflösung " + p);
            }
        }
        else if (!einstellungen.Contains("Auflösung " + SpielGrafikZeile.NichtMessbar, StringComparison.Ordinal))
        {
            fehler.Add("Auflösung ohne Wert");
        }
        if (BilderZahl().Match(einstellungen) is { Success: true } b)
        {
            var n = int.Parse(b.Groups[1].Value, CultureInfo.InvariantCulture);
            if (n is < 1 or > SpielGrafikZeile.BilderMax)
            {
                fehler.Add("Bilder " + n);
            }
        }
        else if (!einstellungen.Contains("Bilder je Sekunde so oft wie der Bildschirm", StringComparison.Ordinal)
            && !einstellungen.Contains("Bilder je Sekunde " + SpielGrafikZeile.NichtMessbar, StringComparison.Ordinal))
        {
            fehler.Add("Bilder ohne Wert");
        }
        if (!Regex.IsMatch(einstellungen, "Anpassung an Wärme und Last: (an|aus)"))
        {
            fehler.Add("Anpassung ohne an/aus");
        }
        if (anpassung is not null && anpassung.Contains(": an;", StringComparison.Ordinal))
        {
            if (TaktTreue().Match(anpassung) is not { Success: true } t)
            {
                fehler.Add("Takt-Treue fehlt");
            }
            else
            {
                long imTakt = long.Parse(t.Groups[1].Value, CultureInfo.InvariantCulture), alle = long.Parse(t.Groups[2].Value, CultureInfo.InvariantCulture);
                if (alle < 0 || imTakt < 0 || imTakt > alle)
                {
                    fehler.Add($"Takt-Treue {imTakt} von {alle}");
                }
            }
            if (WechselZahl().Match(anpassung) is not { Success: true } w)
            {
                fehler.Add("Wechsel fehlt");
            }
            else
            {
                var zahl = long.Parse(w.Groups[1].Value, CultureInfo.InvariantCulture);
                var genannt = anpassung.Contains('(', StringComparison.Ordinal) ? Regex.Matches(anpassung, @"\d+\.\d s ").Count : 0;
                if (zahl < 0 || zahl < genannt)
                {
                    fehler.Add($"Wechsel {zahl} bei {genannt} genannten");
                }
            }
        }
        return fehler;
    }

    [Fact]
    public void Zeile_Lenovo_NiedrigMitHalbemTakt_IstPlausibel()
    {
        var z = SpielGrafikZeile.Zeile("Niedrig", 0.75, 30, true, true, SpielGrafikZeile.AusGrund.Keiner);
        Assert.Equal(SpielGrafikZeile.Anfang + "Stufe Niedrig · Auflösung 75 % · Bilder je Sekunde höchstens 30 · Anpassung an Wärme und Last: an", z);
        Assert.Empty(Pruefen(z));
    }

    /// <summary>Nachtrag 2: Option aus heisst im Bericht "aus (Option aus)", gleich welcher Grund sonst gaelte.</summary>
    [Fact]
    public void Zeile_OptionAus_SagtOptionAus()
    {
        var z = SpielGrafikZeile.Zeile("Niedrig", 0.75, 0, false, false, SpielGrafikZeile.AusGrund.Keiner);
        Assert.EndsWith("Bilder je Sekunde so oft wie der Bildschirm · Anpassung an Wärme und Last: aus (Option aus)", z, StringComparison.Ordinal);
        Assert.Empty(Pruefen(z));
        Assert.EndsWith("aus (Messung)", SpielGrafikZeile.Zeile(null, 1, 0, true, false, SpielGrafikZeile.AusGrund.Messung), StringComparison.Ordinal);
        Assert.EndsWith("aus (Spiel ohne App gestartet)", SpielGrafikZeile.Zeile(null, 1, 0, true, false, SpielGrafikZeile.AusGrund.OhneApp), StringComparison.Ordinal);
        Assert.Contains("Stufe Vorgabe · Auflösung 100 %", SpielGrafikZeile.Zeile(null, 1, 0, true, false, SpielGrafikZeile.AusGrund.OhneApp), StringComparison.Ordinal);
    }

    /// <summary>Punkt 7: Unsinn-Werte (NaN, 0, 5,0, -3, 999) stehen als "nicht messbar", nie als Zahl.</summary>
    [Theory]
    [InlineData(double.NaN, -3)]
    [InlineData(0.0, 999)]
    [InlineData(5.0, 241)]
    [InlineData(double.PositiveInfinity, int.MinValue)]
    public void Zeile_UnsinnWerte_NichtMessbar(double skala, int bilder)
    {
        var z = SpielGrafikZeile.Zeile("Mittel", skala, bilder, true, true, SpielGrafikZeile.AusGrund.Keiner);
        Assert.Contains("Auflösung nicht messbar", z, StringComparison.Ordinal);
        Assert.Contains("Bilder je Sekunde nicht messbar", z, StringComparison.Ordinal);
        Assert.Empty(Pruefen(z));
    }

    /// <summary>Gegenprobe zu Punkt 7: die Pruefung ist rot, wenn eine Zeile eine Unsinn-Zahl als Zahl zeigt.</summary>
    [Fact]
    public void Pruefung_UnsinnZahl_IstRot()
    {
        Assert.NotEmpty(Pruefen(SpielGrafikZeile.Anfang + "Stufe Niedrig · Auflösung 500 % · Bilder je Sekunde höchstens 30 · Anpassung an Wärme und Last: an"));
        Assert.NotEmpty(Pruefen(SpielGrafikZeile.Anfang + "Stufe Niedrig · Auflösung 75 % · Bilder je Sekunde höchstens 66594 · Anpassung an Wärme und Last: an"));
        Assert.NotEmpty(Pruefen(SpielGrafikZeile.Anfang + "Stufe Niedrig · Auflösung 75 % · Bilder je Sekunde höchstens 30 · Anpassung an Wärme und Last: an",
            "Anpassung an Wärme und Last: an; jetzt 75 %; Wärmestatus nicht verfügbar; Takt-Treue 12 von 10 Bildern im Takt; Wechsel 1"));
        Assert.NotEmpty(Pruefen(SpielGrafikZeile.Anfang + "Stufe Niedrig · Auflösung 75 % · Bilder je Sekunde höchstens 30 · Anpassung an Wärme und Last: an",
            "Anpassung an Wärme und Last: an; jetzt 75 %; Wärmestatus nicht verfügbar; Takt-Treue 5 von 10 Bildern im Takt; Wechsel 1 (1.0 s a; 2.0 s b)"));
    }

    /// <summary>
    /// Punkt 1: jede Umschaltung meldet sich genau einmal (nie je Bild), auch ueber die 50 gemerkten hinaus; der Bericht nennt die
    /// Zahl aller Wechsel, nicht die gekappte Liste. Gegenprobe: viele puenktliche Bilder ohne Wechsel melden nichts.
    /// </summary>
    [Fact]
    public void Wechsel_MeldetSichEinmalJeUmschaltung_UndZaehltUeber50()
    {
        var a = new Lastanpassung();
        var gemeldet = new List<string>();
        a.BeiWechsel = (_, g) => gemeldet.Add(g);
        var t = 0.0;
        for (var i = 0; i < 600; i++)
        {
            t += Takt / 1000;
            a.Bild(t, Takt, Takt);
        }
        Assert.Empty(gemeldet);
        for (var runde = 0; runde < 40; runde++)
        {
            // Last: 10 Bilder zu spaet, dann lange Ruhe (Ruhezeit hoechstens 60 s)
            for (var i = 0; i < Lastanpassung.LastBilder; i++)
            {
                t += 2 * Takt / 1000;
                a.Bild(t, 2 * Takt, Takt);
            }
            for (var i = 0; i < 62 * 60; i += 6)
            {
                t += 6 * Takt / 1000;
                a.Bild(t, Takt, Takt);
            }
        }
        Assert.Equal(80, a.WechselGesamt);
        Assert.Equal(80, gemeldet.Count);
        Assert.Equal(50, a.Wechsel.Count);
        Assert.Contains("Wechsel 80 (die letzten 5: ", a.Text(), StringComparison.Ordinal);
        Assert.Empty(Pruefen(SpielGrafikZeile.Zeile("Mittel", 1, 0, true, true, SpielGrafikZeile.AusGrund.Keiner), a.Text()));
    }

    /// <summary>Der Bericht des Spiels traegt beide Zeilen (nach den Speicherbereinigungen); ohne Werte keine leeren Zeilen.</summary>
    [Fact]
    public void BildLog_TraegtEinstellungenUndAnpassung()
    {
        var log = new GodotBildLog();
        Assert.DoesNotContain(SpielGrafikZeile.Anfang, log.Text(), StringComparison.Ordinal);
        log.Einstellungen = SpielGrafikZeile.Zeile("Niedrig", 0.75, 0, false, false, SpielGrafikZeile.AusGrund.Keiner);
        log.Anpassung = new Lastanpassung { An = false }.Text();
        var text = log.Text();
        Assert.Contains(log.Einstellungen, text, StringComparison.Ordinal);
        Assert.Contains("Anpassung an Wärme und Last: aus", text, StringComparison.Ordinal);
    }
}
