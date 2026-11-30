using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Texte;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.27.0 (Wunsch 479 „Mehr ohne Doppelte, Pfad oben“, Entwurf P12-302, Nico 1a/2a, Weisung P12-480).
/// Abnahmesaetze: (a) mit Seitenleiste zeigt „Mehr“ genau Testprojekte und Mein Projekt, im Handy-Aufbau (Handy, Tablet mit
/// grosser Schrift) alle fuenf Karten wie bisher; was breit fehlt, steht als Hauptpunkt in der Leiste; (b) keine Zeile
/// „ABSCHLUSSPRÜFUNG &lt;Kürzel&gt;“ in der Seitenleiste; (c) der Pfad am PC heisst „PRÜFUNG / ABSCHLUSSPRÜFUNG &lt;Kürzel&gt; / AP1“
/// bzw. „… / AP2“; (d) am Handy bleibt er „ABSCHLUSSPRÜFUNG &lt;Kürzel&gt; / AP1“. Feste Tabellen aus den Entwurfsbildern.
/// </summary>
public class Wunsch479Tests
{
    [Fact]
    public void A_Mehr_breit_nur_Testprojekte_und_MeinProjekt()
    {
        Assert.Equal(["Testprojekte", "Mein Projekt"], Pruefungsteile.MehrFuer(true).Select(e => e.Titel));
        Assert.Equal(["testproject", "abschluss"], Pruefungsteile.MehrFuer(true).Select(e => e.Id));
    }

    [Fact]
    public void A_Mehr_schmal_alle_fuenf_wie_bisher()
    {
        Assert.Equal(["Fortschritt", "Optionen", "Hilfe", "Testprojekte", "Mein Projekt"], Pruefungsteile.MehrFuer(false).Select(e => e.Titel));
        Assert.Same(Pruefungsteile.MehrEintraege, Pruefungsteile.MehrFuer(false));
    }

    [Fact]
    public void A_was_breit_fehlt_steht_als_Hauptpunkt_in_der_Seitenleiste()
    {
        foreach (var fr in Fachrichtung.Alle)
        {
            var leiste = Pruefungsteile.Seitenleiste(fr).Concat(Pruefungsteile.SeitenleisteUnten).Where(z => z.Art == LeistenArt.Eintrag).Select(z => z.Id).ToHashSet();
            foreach (var e in Pruefungsteile.MehrEintraege.Except(Pruefungsteile.MehrFuer(true)))
            {
                Assert.Contains(e.Id, leiste);
            }
        }
    }

    public static TheoryData<string, string> Kuerzel => new() { { "si", "FISI" }, { "ae", "FIAE" }, { "dpa", "FIDP" }, { "dv", "FIDV" } };

    [Theory]
    [MemberData(nameof(Kuerzel))]
    public void B_keine_Zeile_Abschlusspruefung_in_der_Seitenleiste(string fr, string kuerzel)
    {
        var leiste = Pruefungsteile.Seitenleiste(Fachrichtung.Nach(fr));
        Assert.DoesNotContain(leiste, z => z.Art == LeistenArt.Gruppe);
        Assert.DoesNotContain(leiste, z => z.Titel.Contains("ABSCHLUSSPRÜFUNG " + kuerzel, StringComparison.Ordinal));
        Assert.Equal(["dashboard", "pruefung"], leiste.Take(2).Select(z => z.Id));
    }

    [Theory]
    [MemberData(nameof(Kuerzel))]
    public void C_Pfad_am_PC_mit_Fachrichtung(string fr, string kuerzel)
    {
        var f = Fachrichtung.Nach(fr);
        foreach (var (id, teil) in new[] { ("teil1", "AP1"), ("teil2", "AP2") })
        {
            var k = Pruefungsteile.Kopf(id, f, pc: true)!;
            Assert.Equal(["PRÜFUNG", "ABSCHLUSSPRÜFUNG " + kuerzel, teil], new[] { k.Bereich, k.Mitte, k.Seite });
        }
        // die Bereiche oeffnen AP2 und behalten ihren Pfad „AP2 / <Bereich>“ (ohne Mitte)
        Assert.Null(Pruefungsteile.Kopf("b1", f, pc: true)!.Mitte);
    }

    [Theory]
    [MemberData(nameof(Kuerzel))]
    public void D_Pfad_am_Handy_wie_bisher(string fr, string kuerzel)
    {
        var f = Fachrichtung.Nach(fr);
        foreach (var (id, teil) in new[] { ("teil1", "AP1"), ("teil2", "AP2") })
        {
            var k = Pruefungsteile.Kopf(id, f, pc: false)!;
            Assert.Equal(("ABSCHLUSSPRÜFUNG " + kuerzel, teil), (k.Bereich, k.Seite));
            Assert.Null(k.Mitte);
        }
    }
}
