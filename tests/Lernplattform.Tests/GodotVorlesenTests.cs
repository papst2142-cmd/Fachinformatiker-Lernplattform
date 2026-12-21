using Lernplattform.GodotTeil;
using Xunit;
using M = Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.Tests;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L5, Sammelliste 550): das Godot-Spiel sagt dem Bildschirmleser dasselbe wie die App
/// (<c>Views.Ansage.Sagen</c>). Nicos Ziel: wer mit Bildschirmleser spielt, verliert beim Wechsel auf Godot keine Ansage.
/// </summary>
public sealed class GodotVorlesenTests
{
    private static string Godot(string datei) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", datei));

    private static string App(string datei) => datei.StartsWith("Spiel/", StringComparison.Ordinal) ? AltesSpiel.Lesen(datei["Spiel/".Length..]) : File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", datei));

    [Fact]
    public void GleicherText_WirdWiederGelesen()
    {
        Assert.Equal("Hallo", Vorlesen.Zeile("", "Hallo"));
        var zweimal = Vorlesen.Zeile("Hallo", "Hallo");
        Assert.NotEqual("Hallo", zweimal);
        Assert.Equal("Hallo", zweimal.Replace(Vorlesen.Unsichtbar, "", StringComparison.Ordinal));
        // dreimal: wieder ohne Zeichen, also wieder neu
        Assert.Equal("Hallo", Vorlesen.Zeile(zweimal, "Hallo"));
        Assert.Equal("Tschuess", Vorlesen.Zeile("Hallo", "Tschuess"));
    }

    [Fact]
    public void Fenster_TitelUndText_OhneKnoepfe_WieDieApp()
    {
        var inhalt = M.Bau.Stapel(
            M.Bau.T("Erste Zeile"),
            M.Bau.T("   "),
            M.Bau.Knopf("Nicht lesen", () => { }),
            M.Bau.T("Zweite" + Vorlesen.Unsichtbar + " Zeile"));
        Assert.Equal("Titel. Erste Zeile. Zweite Zeile", Vorlesen.Dialogtext("Titel", inhalt));
        Assert.Equal("Frage. Wirklich?", Vorlesen.Dialogtext("Frage", "Wirklich?"));
        // Gegenprobe: ein Knopf allein liefert nur den Titel
        Assert.Equal("Nur Titel", Vorlesen.Dialogtext("Nur Titel", M.Bau.Knopf("Weg", () => { })));
    }

    [Fact]
    public void Ansagezeile_IstLiveUndUnsichtbar()
    {
        var q = Godot("Haupt.Vorlesen.cs");
        // A 1.66.2 (Godot 4.8): der Typ heisst seit 4.7 AccessibilityServer.AccessibilityLiveMode (GH-116839), Wert gleich
        Assert.Contains("AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Assertive", q);
        // unsichtbar ueber Durchsichtigkeit, nicht ueber Visible (Visible = false nimmt die Zeile aus dem Baum der Bedienhilfe)
        Assert.Contains("SelfModulate = new Color(1f, 1f, 1f, 0f)", q);
        Assert.DoesNotContain("Visible = false;", q);
        Assert.Contains("Vorlesen.Zeile(_vorlesen.Text, text)", q);
    }

    /// <summary>Jede Stelle, an der die App im Spiel ansagt, hat im Godot-Spiel ihr Gegenstueck (Quelltext beider Seiten).</summary>
    [Fact]
    public void JedeAnsageDerApp_HatEinGegenstueck()
    {
        (string App, string AppAnker, string Godot, string GodotAnker)[] paare =
        [
            ("Spiel/SpielSeite.HinweisOben.cs", "Ansage.Sagen(_hinweisLogik.Text)", "Haupt.SpielHud.cs", "HudVorlesen(hud.HinweisText)"),
            ("Spiel/SpielSeite.cs", "Views.Ansage.Sagen(text)", "Haupt.Kamera.cs", "IchAnsage += (_, text) => HudVorlesen(text)"),
            ("Spiel/SpielSeite.cs", "private void GehAnsage(string text) => Dispatcher.UIThread.Post(() => Views.Ansage.Sagen(text))", "Haupt.Vorlesen.cs", "spiel.GehAnsage += VorlesenMerken"),
            ("Spiel/SpielSeite.Haltungen.cs", "Views.Ansage.Sagen(hinweis)", "Haupt.SpielHud.cs", "HudVorlesen(SpielHud.HaltungAusfuehren(spiel, aufgabe)"),
            ("Spiel/SpielSeite.Stadtteil.cs", "Views.Ansage.Sagen(string.Format(CultureInfo.CurrentCulture, KarteTexte.SchildVorlesen, name))", "Haupt.Stadtteil.cs", "HudVorlesen(string.Format(System.Globalization.CultureInfo.CurrentCulture, KarteTexte.SchildVorlesen, name))"),
            ("Views/Kurzhinweis.cs", "Ansage.Sagen(text)", "Haupt.SpielTafel.cs", "HudVorlesen(text)"),
            ("Views/Dialog.cs", "Ansage.Sagen(Vorlesetext(titel, inhalt))", "Haupt.FigurAnlage.cs", "HudVorlesen(Vorlesen.Dialogtext(titel, inhalt))"),
        ];
        foreach (var (app, appAnker, godot, godotAnker) in paare)
        {
            Assert.Contains(appAnker, App(app));
            Assert.Contains(godotAnker, Godot(godot));
        }
        // Gegenprobe: im Spiel-Ordner der App gibt es keine weitere Ansage als die oben genannten
        // (A 1.67.0: das alte Spiel ist geloescht; geprueft wird seine Kopie vom Stand A 1.66.3, die App selbst sagt im Spiel-Ordner nichts mehr an)
        var spielOrdner = Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel");
        Assert.DoesNotContain(Directory.GetFiles(spielOrdner, "*.cs", SearchOption.AllDirectories),
            f => File.ReadAllLines(f).Any(z => z.Contains("Ansage.Sagen(", StringComparison.Ordinal) && !z.Trim().StartsWith("//", StringComparison.Ordinal)));
        var stellen = Directory.GetFiles(AltesSpiel.Ordner, "*.txt", SearchOption.AllDirectories)
            .SelectMany(f => File.ReadAllLines(f).Select(z => (Datei: Path.GetFileName(f)[..^4], Zeile: z.Trim())))
            .Where(z => z.Zeile.Contains("Ansage.Sagen(", StringComparison.Ordinal) && !z.Zeile.StartsWith("//", StringComparison.Ordinal))
            .Select(z => z.Datei).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(["SpielSeite.Haltungen.cs", "SpielSeite.HinweisOben.cs", "SpielSeite.Stadtteil.cs", "SpielSeite.cs", "SpielSeite.cs"], stellen);
    }
}
