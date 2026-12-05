using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Xunit;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.78.0 (Nico 03.12.2026 19:56 MEZ, Weisung P12-612: „sie soll immer die aktuellste Fassung zum bearbeiten drinnen haben“;
/// Nico Antwort a auf Meldung P12-370 Frage 2): das Werkzeug baut neue Projekte „Stadt 1 überarbeiten“ auf der Fassung auf, die
/// das Spiel zeigt (aktiv.json); Projekte auf aelterer Basis oeffnen sich unveraendert mit ihrer Fassung, dazu ein Hinweis mit
/// dem Knopf „Neues Projekt aus Fassung Y“.
/// </summary>
public sealed class WerkzeugAktiveFassungTests
{
    private static readonly Lazy<Spieldaten> Aktiv = new(() => Spieldaten.Laden(Daten.Lesen));

    /// <summary>
    /// Die Stadt 1 des Werkzeugs ist die Fassung aus aktiv.json, bytegleich mit der Datei des Spiels (dieselbe eingebettete Datei).
    /// Gegenprobe: die fruehere Basis (Fassung 0) ist nicht die Fassung des Spiels.
    /// </summary>
    [Fact]
    public void Werkzeug_Stadt1_IstAktiveFassung_GegenprobeFruehereBasis()
    {
        var aktiv = AktiveFassung.AktiveNummer(Daten.Lesen);
        Assert.Equal(AktiveFassung.Laden(Daten.Lesen).Nummer, aktiv);
        Assert.Equal(aktiv, Aktiv.Value.Fassung.Nummer);
        var datei = Daten.Lesen(AktiveFassung.Ordner + StadtFassung.Dateiname(AktiveFassung.Stadt1, aktiv))!;
        Assert.Equal(StadtFassung.Lesen(datei).Nummer, Aktiv.Value.Fassung.Nummer);
        Assert.Equal(aktiv, new Spieldatenvorrat(Daten.Lesen).AktiveNummer);
        Assert.NotEqual(aktiv, Spieldaten.Laden(Daten.Lesen, Spieldaten.FruehereBasis).Fassung.Nummer);
    }

    /// <summary>Ein neues Projekt baut auf der Fassung des Spiels auf, hat keine roten Funde und laesst sich exportieren.</summary>
    [Fact]
    public void NeuesProjekt_AusAktiverFassung_OhneRot_Export()
    {
        var ablage = Daten.NeueAblage();
        var p = Projekt.Neu("Stadt aktuell", Aktiv.Value, ablage);
        Assert.Equal(Aktiv.Value.Fassung.Nummer, p.Basis.Nummer);
        Assert.Empty(p.RoteFunde());
        p.AussenAendern("Baum", a => AussenBearbeitung.Setzen(a, AussenArt.Baum, 2.2, 2.2));
        var f = StadtFassung.Lesen(p.Exportieren(new DateTimeOffset(2026, 12, 4, 4, 0, 0, TimeSpan.FromHours(1))));
        Assert.Equal(Aktiv.Value.Fassung.Nummer, f.Basis);
        Assert.Equal(Aktiv.Value.Fassung.Nummer + 1, f.Nummer);
        p.Speichern(vonHand: true);
        Assert.Equal(Aktiv.Value.Fassung.Nummer, Projekt.BasisVon(File.ReadAllBytes(p.Datei)));
    }

    /// <summary>
    /// Ein Projekt auf der frueheren Basis (Fassung 0) oeffnet sich ueber den Vorrat mit genau seiner Fassung und bleibt
    /// bytegleich (nie umgeschrieben). Gegenprobe: mit den Spieldaten der aktiven Fassung allein laesst es sich nicht oeffnen.
    /// </summary>
    [Fact]
    public void AltesProjekt_OeffnetMitSeinerFassung_Unveraendert_GegenprobeOhneVorrat()
    {
        var ablage = Daten.NeueAblage();
        var alt = Projekt.Neu("Stadt alt", Daten.Spiel, ablage);
        alt.Speichern(vonHand: true);
        var vorher = File.ReadAllBytes(alt.Datei);
        Assert.Equal(Spieldaten.FruehereBasis, Projekt.BasisVon(vorher));
        var vorrat = new Spieldatenvorrat(Daten.Lesen);
        var daten = vorrat.FuerProjekt(vorher);
        Assert.Equal(Spieldaten.FruehereBasis, daten.Fassung.Nummer);
        var p = Projekt.Oeffnen(alt.Datei, daten, ablage);
        Assert.Equal(Spieldaten.FruehereBasis, p.Basis.Nummer);
        Assert.Equal(vorher, File.ReadAllBytes(alt.Datei));
        Assert.True(p.Basis.Nummer < vorrat.AktiveNummer);
        Assert.Throws<StadtbauFehler>(() => Projekt.Oeffnen(alt.Datei, vorrat.Aktiv, ablage));
        // eine leere Stadt hat keine Basis und oeffnet sich mit der aktiven Fassung wie bisher
        var leer = Projekt.Neu("Leer", vorrat.Aktiv, ablage, leer: (20, 16));
        leer.Speichern(vonHand: true);
        Assert.Null(Projekt.BasisVon(File.ReadAllBytes(leer.Datei)));
        Assert.Same(vorrat.Aktiv, vorrat.FuerProjekt(File.ReadAllBytes(leer.Datei)));
    }

    /// <summary>Wortlaut des Hinweises (Nico Antwort a, Meldung P12-370 Frage 2).</summary>
    [Fact]
    public void Hinweis_AeltereBasis_Wortlaut()
    {
        Assert.StartsWith("Dieses Projekt baut auf Fassung 0 auf, das Spiel zeigt Fassung 3.", Texte.AeltereBasis(0, 3), StringComparison.Ordinal);
        Assert.Equal("Neues Projekt aus Fassung 3", Texte.NeuAusFassung(3));
    }
    /// <summary>
    /// Lauf 1448 (Start-Test Werkzeug, selbst gefunden): eine leere Stadt aus der Fassung des Spiels hat dieselben Teile wie eine
    /// aus Fassung 0 und keine Funde (vorher kamen Fusswege, Gelaende, Haltestellen, Teich, Steg und Zebrastreifen von Stadt 1 mit:
    /// 34 Funde „ausserhalb der Karte“). Gegenprobe: die Vorlage selbst hat diese Teile.
    /// </summary>
    [Fact]
    public void LeereStadt_AusAktiverFassung_OhneInhaltDerStadt1_GegenprobeVorlage()
    {
        var ablage = Daten.NeueAblage();
        var leer = Projekt.Neu("Leer aktuell", Aktiv.Value, ablage, leer: (16, 12));
        var leer0 = Projekt.Neu("Leer frueher", Daten.Spiel, ablage, leer: (16, 12));
        static List<string> Teile(Projekt p) => [.. Aussen.Stadtdaten(p.AussenStand).Select(x => x.Key).Order(StringComparer.Ordinal)];
        Assert.Equal(Teile(leer0), Teile(leer));
        Assert.Equal(leer0.PruefenAussen().Select(f => f.Text), leer.PruefenAussen().Select(f => f.Text));
        Assert.DoesNotContain(leer.PruefenAussen(), f => f.Rot);
        Assert.All(Aussen.NichtInLeererStadt, k => Assert.True(Py.Hat(Aktiv.Value.Fassung.Stadtdaten, k), k));
    }
}
