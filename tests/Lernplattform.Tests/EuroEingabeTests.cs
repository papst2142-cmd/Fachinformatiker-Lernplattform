using Lernplattform.Core.Pruefung.Echt;

namespace Lernplattform.Tests;

/// <summary>
/// U525, Weisung UP-32 Punkt 1: Eine Zahl-Eingabe darf ein angehaengtes "€", "EUR" oder "Euro" (mit oder ohne Leerzeichen,
/// gross oder klein) tragen. Abnahmesaetze: (1) Rechenfeld: "12,50 €" = "12,50" = "12,50 EUR" = "12,50 Euro", auch mit
/// Tausenderpunkt; (2) Lueckenfeld und Zahlenzelle der Art "zahl" ebenso; (3) der Lader nimmt eine Loesungsform mit "€" an
/// (Normal ist nicht null); (4) Gegenproben: falscher Betrag mit "€" bleibt falsch, "€" allein ist keine Zahl, ein Zeichen
/// davor ("€ 12,50") oder ein anderes Wort danach bleibt wie bisher ungelesen; Textfelder bleiben unveraendert.
/// Gegenprobe ohne Fix: alle Faelle mit Waehrung sind rot (in der Meldung belegt).
/// </summary>
public class EuroEingabeTests
{
    private static EchtAntwort Rechnen(double ergebnis) =>
        new("rechnen") { Einheit = "€", Ergebnis = ergebnis, Toleranz = 0.005, PunkteErgebnis = 2 };

    [Theory]
    [InlineData("12,50", true)]
    [InlineData("12,50 €", true)]
    [InlineData("12,50€", true)]
    [InlineData("12,50 EUR", true)]
    [InlineData("12,50 eur", true)]
    [InlineData("12,50 Euro", true)]
    [InlineData("12.50 €", true)]
    [InlineData("12,50 €", true)]
    [InlineData("12,60 €", false)]
    [InlineData("€", false)]
    [InlineData("€ 12,50", false)]
    [InlineData("12,50 Dollar", false)]
    [InlineData("12,50 € €", false)]
    public void Rechenfeld_MitUndOhneWaehrung(string eingabe, bool richtig) =>
        Assert.Equal(richtig, EchtBewertung.ErgebnisRichtig(Rechnen(12.5), eingabe));

    [Theory]
    [InlineData("1.250,50 €", true)]
    [InlineData("1250,50 EUR", true)]
    [InlineData("1.250,50Euro", true)]
    [InlineData("1.250 €", false)]
    public void Rechenfeld_TausenderpunktMitWaehrung(string eingabe, bool richtig) =>
        Assert.Equal(richtig, EchtBewertung.ErgebnisRichtig(Rechnen(1250.5), eingabe));

    [Fact]
    public void Ganzzahl_Tausenderpunkt_MitWaehrung()
    {
        Assert.True(EchtBewertung.ErgebnisRichtig(Rechnen(16200), "16.200 €"));
        Assert.True(EchtBewertung.ErgebnisRichtig(Rechnen(16200), "16.200,00 EUR"));
        Assert.False(EchtBewertung.ErgebnisRichtig(Rechnen(16200), "16.300 €"));
    }

    [Fact]
    public void Lueckenfeld_Zahl_MitWaehrung_UndLaderNimmtEuroForm()
    {
        Assert.True(EchtBewertung.Passt("zahl", "12,50 €", ["12,50"]));
        Assert.True(EchtBewertung.Passt("zahl", "12,50", ["12,50 €"]));
        Assert.True(EchtBewertung.Passt("zahl", "1.250,50 EUR", ["1250,5"]));
        Assert.False(EchtBewertung.Passt("zahl", "12,60 €", ["12,50"]));
        Assert.Equal("12.5", EchtBewertung.Normal("zahl", "12,50 €"));
        Assert.Equal("12.5", EchtBewertung.Normal("zahl", "12,50 Euro"));
        Assert.Null(EchtBewertung.Normal("zahl", "€"));
    }

    [Fact]
    public void Textfeld_Unveraendert()
    {
        // Text vergleicht wie bisher woertlich (klein, Leerraum zusammengefasst): die Waehrung wird dort nicht entfernt
        Assert.False(EchtBewertung.Passt("text", "12,50 €", ["12,50"]));
        Assert.True(EchtBewertung.Passt("text", "12,50  €", ["12,50 €"]));
    }
}
