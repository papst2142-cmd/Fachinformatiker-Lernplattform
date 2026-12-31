using System.Text.Json;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.Tests;

/// <summary>
/// Laternenwacht, Weisung ARK-26: Leiste, Starttafel und Pause zeigen die Tasten aus EINER Liste, Laterne liegt ab Werk auf E, jede Taste ist
/// umbelegbar und nie loest eine Taste zwei Dinge aus.
/// </summary>
public sealed class ArkadeWachtSteuerungTests
{
    private static string Paket(params string[] teile) => File.ReadAllText(Path.Combine([Pfade.Wurzel, "arkade", "arkade_laternenwacht", .. teile]));

    private static string Quelle(string name) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", "Arkade", "Wacht", name));

    [Fact]
    public void Vorgabe_WieNicoEsWill()
    {
        var b = new WachtBelegung();
        Assert.Equal(WachtSteuerung.MausLinks, b.Womit("arkade_schiessen"));
        Assert.Equal(WachtSteuerung.MausRechts, b.Womit("arkade_kraft1"));
        Assert.Equal("Q", b.Womit("arkade_kraft2"));
        Assert.Equal("E", b.Womit("arkade_laterne"));
        Assert.Equal(["schwert", "wirbel", "eisen", "laterne"], WachtSteuerung.Leiste.Select(e => e.Feld));
    }

    [Fact]
    public void Liste_OhneDoppelte_UndAlleTexteUndZeichenDa()
    {
        var texte = JsonSerializer.Deserialize<Dictionary<string, string>>(Paket("daten", "wacht_texte.json"))!;
        var zeichen = JsonSerializer.Deserialize<Dictionary<string, string>>(Paket("daten", "wacht_zeichen.json"))!;
        Assert.Equal(WachtSteuerung.Liste.Count, WachtSteuerung.Liste.Select(e => e.Aufgabe).Distinct().Count());
        Assert.Equal(WachtSteuerung.Liste.Count, WachtSteuerung.Liste.Select(e => e.Vorgabe).Distinct().Count());
        foreach (var e in WachtSteuerung.Liste)
        {
            Assert.True(texte.ContainsKey(e.Text), "Text fehlt: " + e.Text);
            Assert.True(e.Feld.Length == 0 || zeichen.ContainsKey(e.Feld), "Zeichen fehlt: " + e.Feld);
        }
        foreach (var n in new[] { "maus_links", "maus_rechts" }) { Assert.True(zeichen.ContainsKey(n)); }
    }

    /// <summary>
    /// ARK-37 Nr. 3: jede Aufgabe der Liste geht auch mit dem Controller, ausser Gehen (Stick) und Stehen (mit Grund in
    /// <see cref="WachtSteuerung.OhneKnopf"/>), und kein Knopf tut im Spiel zwei Dinge. Vorher hatte die Tasche keinen Knopf.
    /// </summary>
    [Fact]
    public void Controller_JedeAufgabeHatEinenKnopf_KeinerDoppelt_TascheAufY()
    {
        var mit = WachtSteuerung.Liste.Where(e => !WachtSteuerung.OhneKnopf(e)).ToList();
        foreach (var e in mit) { Assert.True(WachtSteuerung.Knopf(e.Aufgabe).Length > 0, "kein Controller-Knopf: " + e.Aufgabe); }
        Assert.Equal(mit.Count, mit.Select(e => WachtSteuerung.Knopf(e.Aufgabe)).Distinct().Count());
        Assert.Equal("Y", WachtSteuerung.Knopf("arkade_ausruestung"));
        Assert.Equal(["arkade_stehen", "geh_links", "geh_rechts", "geh_vor", "geh_zurueck"], WachtSteuerung.Liste.Where(WachtSteuerung.OhneKnopf).Select(e => e.Aufgabe).Order());
        // gilt nur, wenn das Spiel die Knoepfe auch wirklich bei Godot anmeldet
        Assert.Contains("ArkadeEingabe.Knopf(aufgabe, knopf); }", Quelle("WachtSpiel.cs"), StringComparison.Ordinal);
        // die Tasche zeigt fuer die zweite Handlung dasselbe Y, das sie auch annimmt
        Assert.Contains("JoyButton.Y", Quelle("WachtTafel.Tasche.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void Umbelegen_TauschtStattDoppelt()
    {
        var b = new WachtBelegung();
        Assert.True(b.Belegen("arkade_laterne", "Q"));
        Assert.Equal(("Q", "E"), (b.Womit("arkade_laterne"), b.Womit("arkade_kraft2")));
        Assert.True(b.Belegen("arkade_schiessen", WachtSteuerung.MausRechts));
        Assert.Equal((WachtSteuerung.MausRechts, WachtSteuerung.MausLinks), (b.Womit("arkade_schiessen"), b.Womit("arkade_kraft1")));
        Assert.True(b.Belegen("arkade_laterne", "F"));
        Assert.Equal(("F", "E"), (b.Womit("arkade_laterne"), b.Womit("arkade_kraft2")));
    }

    [Fact]
    public void Umbelegen_TausendMal_NieDoppelt_NieLeer_PauseBleibt()
    {
        var b = new WachtBelegung();
        var z = new Random(7);
        string[] tasten = ["Q", "E", "F", "R", "Space", "Shift", "W", "A", "S", "D", "Escape", "", WachtSteuerung.MausLinks, WachtSteuerung.MausRechts, WachtSteuerung.MausMitte, "1"];
        for (var i = 0; i < 1000; i++)
        {
            var e = WachtSteuerung.Liste[z.Next(WachtSteuerung.Liste.Count)];
            b.Belegen(e.Aufgabe, tasten[z.Next(tasten.Length)]);
            var alle = WachtSteuerung.Liste.Select(x => b.Womit(x.Aufgabe)).ToList();
            Assert.Equal(alle.Count, alle.Distinct().Count());
            Assert.DoesNotContain("", alle);
            Assert.Equal(WachtSteuerung.Fest, b.Womit("arkade_pause"));
        }
        Assert.False(b.Belegen("arkade_pause", "P"));
        Assert.False(b.Belegen("arkade_laterne", WachtSteuerung.Fest));
    }

    [Fact]
    public void Speichern_UndLesen_KaputteDateiGibtVorgabe()
    {
        var b = new WachtBelegung();
        b.Belegen("arkade_laterne", "F");
        b.Belegen("geh_vor", "Up");
        var wieder = WachtBelegung.Lesen(b.Schreiben());
        Assert.All(WachtSteuerung.Liste, e => Assert.Equal(b.Womit(e.Aufgabe), wieder.Womit(e.Aufgabe)));
        foreach (var kaputt in new[] { null, "", "{", "[1,2]", "{\"arkade_laterne\":\"\"}", "{\"unbekannt\":\"Q\"}" })
        {
            var v = WachtBelegung.Lesen(kaputt);
            Assert.All(WachtSteuerung.Liste, e => Assert.Equal(e.Vorgabe, v.Womit(e.Aufgabe)));
        }
        var b2 = new WachtBelegung();
        b2.Belegen("arkade_laterne", "F");
        b2.Zuruecksetzen();
        Assert.Equal("E", b2.Womit("arkade_laterne"));
    }

    /// <summary>
    /// Ursache des Funds AR-9: die Starttafel hatte eine eigene, kuerzere Liste. Jetzt bauen Starttafel, Pause und Leiste aus derselben Liste;
    /// eine zweite Liste im Spiel waere wieder die alte Ursache.
    /// </summary>
    [Fact]
    public void StarttafelPauseUndLeiste_AusDerEinenListe()
    {
        var spiel = Quelle("WachtSpiel.cs");
        Assert.Contains("_tafel.Start(T(\"tafel\"), () => Zeilen(),", spiel, StringComparison.Ordinal);
        Assert.Contains("_tafel.Pause(T(\"pause\"), T(\"steuerung\"), () => Zeilen(),", spiel, StringComparison.Ordinal);
        Assert.Contains("WachtSteuerung.Leiste[feld]", spiel, StringComparison.Ordinal);
        Assert.DoesNotContain("Kurz()", spiel, StringComparison.Ordinal);
        Assert.DoesNotContain("Lang()", spiel, StringComparison.Ordinal);
        // keine festen Buchstaben im Spiel: die Tafeln lesen die echte Belegung
        Assert.DoesNotContain("ArkadeEingabe.Taste(", spiel, StringComparison.Ordinal);
    }
}
