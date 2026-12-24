using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Tests;

/// <summary>
/// Patch 2a (Sammelliste 631, Weisung GU-45aw Antwort 3 = b). Abnahmesaetze: der Controller ist gleich frei umbelegbar wie die
/// Tastatur; ab Werk die uebliche Belegung aus GU-81 (linker Stick gehen, rechter Stick Kamera, A handeln, B zurueck, X springen,
/// Y Hinweis, Schultern drehen, Start Auftraege); "Zuruecksetzen" fuehrt genau dorthin; die Sticks sind tauschbar; gespeichert wie
/// die Tastenbelegung (nur Abweichungen, Standard = kein Eintrag); doppelte oder kaputte Eintraege verlieren nie still eine Wahl.
/// </summary>
public sealed class ControllerbelegungTests
{
    [Fact]
    public void Standard_IstDieUeblicheBelegungAusGu81()
    {
        var b = new Controllerbelegung();
        Assert.True(b.IstStandard);
        Assert.Equal(Controllerbelegung.StickLinks, b.StickGehen);
        Assert.Equal(Controllerbelegung.StickRechts, b.StickKamera);
        Assert.Equal("A", b.Knopf(Tastenbelegung.Handeln));
        Assert.Equal("B", b.Knopf(Controllerbelegung.Zurueck));
        Assert.Equal("X", b.Knopf(Tastenbelegung.Springen));
        Assert.Equal("Y", b.Knopf(Tastenbelegung.Hinweis));
        Assert.Equal("LB", b.Knopf(Tastenbelegung.DrehLinks));
        Assert.Equal("RB", b.Knopf(Tastenbelegung.DrehRechts));
        Assert.Equal("Start", b.Knopf(Tastenbelegung.Auftraege));
        // GU-45az Punkt 4: die frueher freien Knoepfe ab Werk vorbelegt
        Assert.Equal("LT", b.Knopf(Tastenbelegung.Naeher));
        Assert.Equal("RT", b.Knopf(Tastenbelegung.Weiter));
        Assert.Equal("LS", b.Knopf(Tastenbelegung.Ducken));
        Assert.Equal("RS", b.Knopf(Tastenbelegung.IchSicht));
        // genau diese elf Knoepfe ab Werk, jeder hoechstens einmal; Gehen macht der Stick
        var belegt = Controllerbelegung.Aufgaben.Where(a => a.Standard.Length > 0).ToList();
        Assert.Equal(11, belegt.Count);
        Assert.Equal(belegt.Count, belegt.Select(a => a.Standard).Distinct().Count());
        Assert.All(belegt, a => Assert.True(Controllerbelegung.IstKnopf(a.Standard)));
        Assert.DoesNotContain(Controllerbelegung.Aufgaben, a => Tastenbelegung.Gehen.Contains(a.Id));
        // jede andere Aufgabe der Tastatur ist auch am Controller belegbar
        Assert.All(Tastenbelegung.Aufgaben.Where(a => !Tastenbelegung.Gehen.Contains(a.Id)),
            a => Assert.Contains(Controllerbelegung.Aufgaben, c => c.Id == a.Id));
    }

    [Fact]
    public void Setzen_Doppelt_AendertNichts_UndNenntDieAndere()
    {
        var b = new Controllerbelegung();
        Assert.Equal(Tastenbelegung.Ergebnis.Doppelt, b.Setzen(Tastenbelegung.Springen, "A", out var andere));
        Assert.Equal(Tastenbelegung.Handeln, andere);
        Assert.Equal("X", b.Knopf(Tastenbelegung.Springen));
        Assert.Equal("„A (unten)“ ist schon für „" + Tastenbelegung.Text(Tastenbelegung.Handeln) + "“ belegt. Bitte einen anderen Knopf wählen.",
            Controllerbelegung.DoppeltText("A", andere!));
        Assert.Equal(Tastenbelegung.Ergebnis.Gesperrt, b.Setzen(Tastenbelegung.Springen, "Z9", out _));
        Assert.True(b.IstStandard);
    }

    [Fact]
    public void Umbelegen_Speichern_Lesen_Zuruecksetzen()
    {
        var b = new Controllerbelegung();
        Assert.Equal(Tastenbelegung.Ergebnis.Ok, b.Setzen(Tastenbelegung.Naeher, "Back", out _));
        Assert.Equal(Tastenbelegung.Ergebnis.Ok, b.Setzen(Tastenbelegung.Springen, Controllerbelegung.OhneKnopf, out _));
        b.SticksSetzen(Controllerbelegung.StickRechts);
        Assert.False(b.IstStandard);
        Assert.Equal(Controllerbelegung.StickLinks, b.StickKamera);
        Assert.Equal("{\"stick_gehen\":\"rechts\",\"knoepfe\":{\"naeher\":\"Back\",\"springen\":\"\"}}", b.AlsJson().ToJsonString());
        var ordner = Directory.CreateTempSubdirectory("controller_").FullName;
        try
        {
            var einstellungen = new Einstellungen(ordner);
            Assert.True(b.Speichern(einstellungen));
            var gelesen = Controllerbelegung.Lesen(einstellungen.Laden());
            Assert.Equal("Back", gelesen.Knopf(Tastenbelegung.Naeher));
            Assert.Equal("", gelesen.Knopf(Tastenbelegung.Springen));
            Assert.Null(gelesen.AufgabeFuer("X"));
            Assert.Equal(Controllerbelegung.StickRechts, gelesen.StickGehen);
            // Zuruecksetzen = neue Belegung: Schluessel weg, wieder die Vorgabe
            Assert.True(new Controllerbelegung().Speichern(einstellungen));
            Assert.Null(JsonNode.Parse(File.ReadAllText(einstellungen.Pfad))!.AsObject()[Controllerbelegung.Schluessel]);
            Assert.True(Controllerbelegung.Lesen(einstellungen.Laden()).IstStandard);
        }
        finally
        {
            Directory.Delete(ordner, true);
        }
    }

    [Fact]
    public void Lesen_KaputtOderDoppelt_GiltAlsStandard_EigeneWahlGewinntGegenStandard()
    {
        Assert.True(Controllerbelegung.Lesen(new JsonObject { [Controllerbelegung.Schluessel] = "A" }).IstStandard);
        Assert.True(Controllerbelegung.Lesen(new JsonObject
        {
            [Controllerbelegung.Schluessel] = new JsonObject { ["stick_gehen"] = "oben", ["knoepfe"] = new JsonObject { ["gibtsnicht"] = "A", ["naeher"] = "Q" } },
        }).IstStandard);
        // eigene Wahl "A" fuer Springen: Handeln hatte A nur als Standard, verliert ihn (keiner), nichts still verloren
        var b = Controllerbelegung.Lesen(new JsonObject
        {
            [Controllerbelegung.Schluessel] = new JsonObject { ["knoepfe"] = new JsonObject { ["springen"] = "A" } },
        });
        Assert.Equal("A", b.Knopf(Tastenbelegung.Springen));
        Assert.Equal("", b.Knopf(Tastenbelegung.Handeln));
        // zwei eigene Wahlen mit demselben Knopf: die zweite gilt nicht
        var d = Controllerbelegung.Lesen(new JsonObject
        {
            [Controllerbelegung.Schluessel] = new JsonObject { ["knoepfe"] = new JsonObject { ["naeher"] = "RT", ["weiter"] = "RT" } },
        });
        Assert.Equal("RT", d.Knopf(Tastenbelegung.Naeher));
        Assert.Equal("", d.Knopf(Tastenbelegung.Weiter));
    }
}
