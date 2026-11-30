using System.Text.Json.Nodes;
using Lernplattform.Core.Hilfe;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.30.0 (Weisung P12-489, Nico 30.11.2026 19:30 MEZ): Abnahmesatz in eigenen Worten: solange noch keine Fachrichtung
/// gewaehlt ist und solange die Frage mit ihren Rueckfragen (Entwurf 484 Bild 1 bis 4) offen ist, zeigt die Startseite keine Karte
/// „Für … fehlt“; erst nach der Wahl (z. B. FISI und „Später“) erscheint sie (Bild 5). Gegenproben je Fall.
/// </summary>
public sealed class FehltKarteVorWahlTests
{
    private static JsonObject Gefragt() => new() { [AusbildungFrage.GefragtSchluessel] = "2026-06-15" };

    [Fact]
    public void ErsterStart_OhneWahl_KeineKarte()
    {
        // erster Start: nichts gewaehlt, Frage nie beantwortet -> keine Karte, weder vor noch waehrend der Frage
        Assert.False(AusbildungFrage.FehltKarteErlaubt(false, [], false));
        Assert.False(AusbildungFrage.FehltKarteErlaubt(false, [], true));
        // Gegenprobe: dieselbe Lage nach der beantworteten Frage zeigt die Karte
        Assert.True(AusbildungFrage.FehltKarteErlaubt(false, Gefragt(), false));
    }

    [Fact]
    public void NachWahlUndSpaeter_KarteDa_WaehrendDerFrageNicht()
    {
        // Wahl FISI gespeichert, Merker gesetzt (Beantwortet), Rueckfrage „Später“: Frage vorbei -> Karte (Bild 5)
        var werte = new JsonObject();
        AusbildungFrage.Beantwortet(werte, "si", new DateOnly(2026, 6, 15));
        Assert.True(AusbildungFrage.FehltKarteErlaubt(true, werte, false));
        // Gegenprobe: solange die Rueckfrage nach der Wahl offen ist (Bild 2 bis 4), keine Karte
        Assert.False(AusbildungFrage.FehltKarteErlaubt(true, werte, true));
    }

    [Fact]
    public void BestehendeNutzer_KarteWieBisher()
    {
        // gewaehlt (auch ohne Merker auf diesem Geraet, z. B. vom Abgleich) -> Karte wie bisher
        Assert.True(AusbildungFrage.FehltKarteErlaubt(true, [], false));
        // in einer aelteren Version uebersprungen: Merker gefragt ohne offen -> FISI wie bisher, Karte (Bild 6/5)
        Assert.True(AusbildungFrage.FehltKarteErlaubt(false, Gefragt(), false));
        // Gegenprobe: ein falscher Merker (leer = in Python falsch) zaehlt nicht als beantwortet
        Assert.False(AusbildungFrage.FehltKarteErlaubt(false, new JsonObject { [AusbildungFrage.GefragtSchluessel] = "" }, false));
    }
}
