using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Eine Engine U6 (Teil GU): Layoutpruefung auf dem Godot-Baum (<see cref="LayoutRegeln"/>) gleich streng wie die App
/// (<c>App/Messung/Layoutpruefung.cs</c>). Abnahmesaetze je Regel: ein sauberer Aufbau ist frei, der passende Fehler wird gefunden
/// (Gegenprobe), und die Ausnahmen der App gelten genauso (seitlich verschiebbarer Bereich, erlaubte Nur-Lese-Felder, Trennung an
/// Bindestrich oder Leerzeichen).
/// </summary>
public sealed class GodotLayoutRegelnTests
{
    private static LayoutRechteck R(float x, float y, float b, float h) => new(x, y, b, h);

    private static readonly LayoutRechteck Karte = R(16, 100, 300, 200);

    private static List<string> Pruefe(params LayoutTeil[] teile) => LayoutRegeln.Pruefe(teile, 384);

    [Fact]
    public void SaubererAufbau_IstFrei()
    {
        Assert.Empty(Pruefe(
            new LayoutTeil(LayoutArt.Text, "Text", R(24, 110, 280, 40), "Ein Satz mit Woertern", true, [9], Kasten: Karte),
            new LayoutTeil(LayoutArt.Knopf, "Knopf", R(24, 160, 200, 46), "Weiter", Kasten: Karte, Bedienbar: true, Barrierename: "Weiter"),
            new LayoutTeil(LayoutArt.Feld, "Feld", R(24, 220, 280, 36), Kasten: Karte, Bedienbar: true, Barrierename: "Antwort"),
            new LayoutTeil(LayoutArt.LeisteSenkrecht, "Leiste", R(378, 0, 6, 832), Rollbereich: R(0, 0, 384, 832))));
    }

    [Fact]
    public void Regel1_WortGetrennt_NurZwischenBuchstaben()
    {
        // "Donaudampf|schiff" wird mitten im Wort gebrochen; an Leerzeichen und nach Bindestrich ist es keine Trennung
        var funde = Pruefe(new LayoutTeil(LayoutArt.Text, "Text", R(24, 110, 100, 40), "Donaudampfschiff", true, [10]));
        Assert.Contains(funde, f => f.StartsWith("(1) Wort getrennt: \"Donaudampfschiff\"", StringComparison.Ordinal));
        Assert.Empty(Pruefe(new LayoutTeil(LayoutArt.Text, "Text", R(24, 110, 100, 40), "IP-Adresse und Maske", true, [3, 11])));
    }

    [Fact]
    public void Regel2und10_KnopfUndFeldAusDerKarte()
    {
        Assert.Contains(Pruefe(new LayoutTeil(LayoutArt.Knopf, "Knopf", R(24, 160, 400, 46), "x", Kasten: Karte, Bedienbar: true, Barrierename: "x")),
            f => f.StartsWith("(2) Knopf ragt aus der Karte", StringComparison.Ordinal));
        Assert.Contains(Pruefe(new LayoutTeil(LayoutArt.Feld, "Feld", R(10, 220, 100, 36), Kasten: Karte, Bedienbar: true, Barrierename: "Antwort")),
            f => f.StartsWith("(10) Feld ragt aus der Karte", StringComparison.Ordinal));
    }

    [Fact]
    public void Regel3_Abgeschnitten_AusserImWischbereich()
    {
        var zuBreit = new LayoutTeil(LayoutArt.Text, "Text", R(24, 110, 100, 20), "Ein langer Titel", TextBreite: 160);
        Assert.Contains(Pruefe(zuBreit), f => f.StartsWith("(3) abgeschnitten", StringComparison.Ordinal));
        Assert.Empty(Pruefe(zuBreit with { WaagrechtRollbar = true }));
    }

    [Fact]
    public void Regel4_UeberDenRechtenRand()
    {
        var aussen = new LayoutTeil(LayoutArt.Knopf, "Knopf", R(300, 10, 136, 46), "Zurueck", Bedienbar: true, Barrierename: "Zurueck");
        Assert.Contains(Pruefe(aussen), f => f.StartsWith("(4) ragt ueber den Rand", StringComparison.Ordinal));
        Assert.Empty(Pruefe(aussen with { WaagrechtRollbar = true }));
        // halber Bildpunkt wie die App
        Assert.Empty(Pruefe(aussen with { Lage = R(248.4f, 10, 136, 46) }));
    }

    [Fact]
    public void Regel5_LeisteSchmalUndOhnePfeile()
    {
        var funde = Pruefe(new LayoutTeil(LayoutArt.LeisteSenkrecht, "Leiste", R(372, 0, 12, 832), Leistenknoepfe: true));
        Assert.Contains(funde, f => f.StartsWith("(5) Scrollleiste nicht schmal: 12 > 6", StringComparison.Ordinal));
        Assert.Contains("(5) Scrollleiste mit Pfeilknoepfen", funde);
    }

    [Fact]
    public void Regel6und9_NichtsUnterDerLeiste()
    {
        var senkrecht = new LayoutTeil(LayoutArt.LeisteSenkrecht, "Leiste", R(378, 0, 6, 832), Rollbereich: R(0, 0, 384, 832));
        var bild = new LayoutTeil(LayoutArt.Sonst, "TextureRect", R(300, 50, 82, 40));
        Assert.Contains(Pruefe(senkrecht, bild), f => f.StartsWith("(6) liegt unter der Scrollleiste: TextureRect", StringComparison.Ordinal));
        // was ausserhalb des sichtbaren Bereichs liegt (weggerollt), zaehlt nicht
        Assert.Empty(Pruefe(senkrecht, bild with { Lage = R(300, 900, 82, 40) }));
        var waagrecht = new LayoutTeil(LayoutArt.LeisteWaagrecht, "Leiste", R(16, 194, 300, 6), Rollbereich: R(16, 100, 300, 100));
        var zeile = new LayoutTeil(LayoutArt.Text, "Text", R(16, 180, 500, 20), "Tabelle Zeile", WaagrechtRollbar: true);
        Assert.Contains(Pruefe(waagrecht, zeile), f => f.StartsWith("(9) Scrollleiste ueber Text", StringComparison.Ordinal));
        Assert.Empty(Pruefe(waagrecht, zeile with { Lage = R(16, 170, 500, 20) }));
    }

    [Fact]
    public void Regel7_FensterBeginntOben()
    {
        Assert.Contains(Pruefe(new LayoutTeil(LayoutArt.Fenster, "Fenster", R(0, 0, 384, 600), Versatz: 120)),
            f => f.StartsWith("(7) Fenster beginnt nicht oben", StringComparison.Ordinal));
        Assert.Empty(Pruefe(new LayoutTeil(LayoutArt.Fenster, "Fenster", R(0, 0, 384, 600))));
    }

    [Fact]
    public void Regel11_NameFuerDenBildschirmleser()
    {
        var knopf = new LayoutTeil(LayoutArt.Knopf, "Button", R(24, 160, 46, 46), Bedienbar: true);
        Assert.Contains(Pruefe(knopf), f => f.StartsWith("(11) ohne Namen", StringComparison.Ordinal));
        // nur ein Symbol aus der Symbolschrift (privater Bereich) oder ein Typname taugt nicht
        Assert.Contains(Pruefe(knopf with { Barrierename = "\uE001" }), f => f.StartsWith("(11)", StringComparison.Ordinal));
        Assert.Contains(Pruefe(knopf with { Barrierename = "Godot.Button" }), f => f.StartsWith("(11)", StringComparison.Ordinal));
        Assert.Empty(Pruefe(knopf with { Barrierename = "Hilfe" }));
    }

    [Fact]
    public void Regel12_NurLeseFeld_NurAusDerListe()
    {
        var feld = new LayoutTeil(LayoutArt.Feld, "LineEdit", R(24, 220, 200, 36), "Text", Bedienbar: true, Barrierename: "Antwort", NurLesen: true);
        Assert.Contains(Pruefe(feld), f => f.StartsWith("(12) Nur-Lese-Feld statt Text", StringComparison.Ordinal));
        Assert.Empty(Pruefe(feld with { Barrierename = LayoutRegeln.NurLesenErlaubt[0] }));
    }

    [Fact]
    public void Regel14_TextAusDemKasten()
    {
        Assert.Contains(Pruefe(new LayoutTeil(LayoutArt.Text, "Text", R(-12, 10, 100, 20), "Titel", true)),
            f => f.StartsWith("(14) ragt aus dem Kasten: Text (links -12 < 0", StringComparison.Ordinal));
        Assert.Contains(Pruefe(new LayoutTeil(LayoutArt.Text, "Text", R(8, 110, 100, 20), "Titel", true, Kasten: Karte)),
            f => f.StartsWith("(14) ragt aus dem Kasten", StringComparison.Ordinal));
    }

    [Fact]
    public void Grenzen_WieDieApp()
    {
        // gleiche Werte wie App/Messung/Layoutpruefung.cs (nie lockern)
        Assert.Equal(0.5f, LayoutRegeln.Toleranz);
        Assert.Equal(6f, LayoutRegeln.LeisteDicke);
        var app = File.ReadAllText(Path.Combine(Repo(), "src", "Lernplattform.App", "Messung", "Layoutpruefung.cs"));
        Assert.Contains("private const double Toleranz = 0.5;", app, StringComparison.Ordinal);
        Assert.Contains("public const double LeisteDicke = 6;", app, StringComparison.Ordinal);
        var lern = File.ReadAllText(Path.Combine(Repo(), "src", "Lernplattform.Godot", "Lernen", "LernStart.Layout.cs"));
        Assert.Contains("public const double MesspunktGrenzeMs = 400;", lern, StringComparison.Ordinal);
        Assert.Contains("(\"schmal\", 384, 832)", lern, StringComparison.Ordinal);
        Assert.Contains("(\"pc\", 1360, 880)", lern, StringComparison.Ordinal);
    }

    private static string Repo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "Directory.Build.props")))
        {
            d = d.Parent;
        }
        return d!.FullName;
    }
}
