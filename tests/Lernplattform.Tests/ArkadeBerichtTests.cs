using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.68.4 (Weisung EE-W56e, Nico 30.12.2026 21:45-21:49): eigener Arkade-Bericht. Prueft Nicos Ziel: Abstuerze werden beim naechsten
/// Start erkannt (Marke), ein sauberes Ende hinterlaesst keinen Hinweis, der Bericht enthaelt je Spiel Starts, Abstuerze und Protokoll,
/// keine Lerndaten und keinen Benutzernamen in Pfaden, und er hat einen eigenen, eindeutigen Dateinamen.
/// </summary>
public sealed class ArkadeBerichtTests : IDisposable
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("arkade_bericht").FullName;

    public void Dispose() => Directory.Delete(_ordner, true);

    private static readonly DateTime Zeit = new(2026, 12, 30, 21, 45, 0);

    [Fact]
    public void SauberesEnde_KeinHinweis_AbsturzBeimNaechstenStart()
    {
        var buch = new ArkadeLaufbuch(_ordner);
        Assert.Null(buch.AbsturzPruefen(Zeit));
        buch.Gestartet("arkade_neustart", Zeit);
        buch.SauberBeendet("arkade_neustart", Zeit.AddMinutes(5));
        Assert.Null(new ArkadeLaufbuch(_ordner).AbsturzPruefen(Zeit.AddMinutes(6)));
        // Absturz: die Marke bleibt liegen (kein sauberes Ende), der naechste Start der App erkennt ihn genau einmal
        buch.Gestartet("arkade_lichtleiter", Zeit.AddMinutes(10));
        var neu = new ArkadeLaufbuch(_ordner);
        Assert.Equal("arkade_lichtleiter", neu.AbsturzPruefen(Zeit.AddMinutes(20)));
        Assert.Null(neu.AbsturzPruefen(Zeit.AddMinutes(21)));
        var zaehler = neu.Lesen();
        Assert.Equal((1, 0), (zaehler["arkade_neustart"].Starts, zaehler["arkade_neustart"].Abstuerze));
        Assert.Equal((1, 1), (zaehler["arkade_lichtleiter"].Starts, zaehler["arkade_lichtleiter"].Abstuerze));
        Assert.Contains("Spiel: arkade_lichtleiter", neu.LetzterAbsturz(), StringComparison.Ordinal);
    }

    [Fact]
    public void SauberesEnde_EinesAnderenSpiels_LoeschtFremdeMarkeNicht()
    {
        var buch = new ArkadeLaufbuch(_ordner);
        buch.Gestartet("arkade_mechs", Zeit);
        buch.SauberBeendet("arkade_neustart", Zeit);
        Assert.Equal("arkade_mechs", buch.AbsturzPruefen(Zeit));
    }

    [Fact]
    public void Protokoll_HaeltHoechstensDieGrenze()
    {
        var buch = new ArkadeLaufbuch(_ordner);
        for (var i = 0; i < ArkadeLaufbuch.ProtokollHoechst + 50; i++)
        {
            buch.Protokoll("arkade_neustart", "Zeile " + i, Zeit);
        }
        var alle = File.ReadAllLines(Path.Combine(_ordner, "arkade_neustart", ArkadeLaufbuch.ProtokollDatei));
        Assert.InRange(alle.Length, ArkadeLaufbuch.ProtokollRest, ArkadeLaufbuch.ProtokollHoechst);
        Assert.EndsWith("Zeile " + (ArkadeLaufbuch.ProtokollHoechst + 49), alle[^1], StringComparison.Ordinal);
        Assert.Equal(3, buch.ProtokollLesen("arkade_neustart", 3).Count);
        Assert.Empty(buch.ProtokollLesen("arkade_gibtsnicht", 3));
    }

    [Fact]
    public void KaputtesLaufbuch_StoertNie()
    {
        File.WriteAllText(Path.Combine(_ordner, ArkadeLaufbuch.BuchDatei), "{kaputt");
        var buch = new ArkadeLaufbuch(_ordner);
        Assert.Empty(buch.Lesen());
        buch.Gestartet("arkade_neustart", Zeit);
        Assert.Equal(1, buch.Lesen()["arkade_neustart"].Starts);
    }

    [Fact]
    public void Bericht_NurArkade_OhneBenutzerpfad()
    {
        var buch = new ArkadeLaufbuch(_ordner);
        buch.Gestartet("arkade_neustart", Zeit);
        buch.Protokoll("arkade_neustart", "ARKADE arkade_neustart Welt 1 geladen", Zeit);
        _ = buch.AbsturzPruefen(Zeit.AddMinutes(1));
        var heim = Path.Combine(Path.GetTempPath(), "heim_nico");
        var text = ArkadeBericht.Bauen(Zeit, "A 1.68.4", "Handy", ["System: Android 14"],
            [new ArkadeBerichtSpiel("arkade_neustart", "Neustart", "Bereit, Stand 1"), new ArkadeBerichtSpiel("arkade_mechs", "Mechs", "Fehlt")],
            buch, "arkade_neustart: Paket Beschaedigt", [("godot.log", ["LERNPROBE arkade start=arkade_neustart", "LERNPROBE seite=lernen", "Datei " + Path.Combine(heim, "x")])],
            new Dictionary<string, string>(), heim);
        Assert.StartsWith("# Arkade-Bericht\n", text, StringComparison.Ordinal);
        Assert.Contains("### Neustart (arkade_neustart)", text, StringComparison.Ordinal);
        Assert.Contains("- Starts: 1, erkannte Abstürze: 1", text, StringComparison.Ordinal);
        Assert.Contains("### Mechs (arkade_mechs)", text, StringComparison.Ordinal);
        Assert.Contains("- Starts: 0, erkannte Abstürze: 0", text, StringComparison.Ordinal);
        Assert.Contains("Welt 1 geladen", text, StringComparison.Ordinal);
        Assert.Contains("LERNPROBE arkade start=arkade_neustart", text, StringComparison.Ordinal);
        Assert.Contains("arkade_neustart: Paket Beschaedigt", text, StringComparison.Ordinal);
        // nur Arkade-Zeilen aus Godots Protokoll, keine Lernseiten, kein Benutzerordner
        Assert.DoesNotContain("seite=lernen", text, StringComparison.Ordinal);
        Assert.DoesNotContain("heim_nico", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Lernstand", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Dateiname_EigenUndEindeutig()
    {
        Assert.Equal("berichte/2026-12-30_214500_Arkade_Handy_A1.68.4.md", ArkadeBericht.DateiName(Zeit, "Handy", "A 1.68.4"));
        Assert.Equal("berichte/2026-12-30_214500_Arkade_PC_A1.68.4_2.md", ArkadeBericht.DateiName(Zeit, "PC", "A 1.68.4", 2));
        Assert.NotEqual(Lernplattform.Core.Diagnose.BerichtVersand.DateiName(Zeit, "Handy", "A 1.68.4"), ArkadeBericht.DateiName(Zeit, "Handy", "A 1.68.4"));
    }

    [Fact]
    public void ZweiGetrennteKnoepfe()
    {
        Assert.NotEqual(ArkadeBericht.Knopf, ArkadeBericht.KnopfApp);
        Assert.Contains("Arkade", ArkadeBericht.Knopf, StringComparison.Ordinal);
        Assert.Contains("Lern-App", ArkadeBericht.KnopfApp, StringComparison.Ordinal);
        Assert.DoesNotContain("herunterladen", ArkadePaket.TextBeschaedigt, StringComparison.Ordinal);
        Assert.Contains(ArkadeBericht.Knopf, ArkadePaket.TextBeschaedigt, StringComparison.Ordinal);
    }
}
