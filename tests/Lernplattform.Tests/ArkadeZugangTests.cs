using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung EE-W14 (frueher Arkade-Zugang, Plan EE-7 Abschnitt 2 Punkt 4): Optionen &gt; „Arkade“ oeffnet den Godot-Teil gleich auf der
/// Arkade-Liste. Abnahmesaetze: (1) ohne den Wunsch steht nichts Neues in der Uebergabe (Spiel und Probe wie bisher); (2) mit dem
/// Wunsch kommt <c>arkade</c> zusammen mit der Farbwelt an; (3) eine aeltere Uebergabe ohne das Feld liest sich als "keine Arkade";
/// (4) der Eintrag haengt an genau einer Stelle (<see cref="ArkadeListe.ImStartbildschirm"/>) und nennt nur Spiele der Liste.
/// </summary>
public sealed class ArkadeZugangTests
{
    [Fact]
    public void Uebergabe_OhneArkade_NichtsNeues()
    {
        var u = new Uebergabe("mittel", "2026-12-25", "PC", "1.67.7") { LernProbe = "hell|blau|weiss" };
        Assert.DoesNotContain("\"arkade\"", u.Json());
        Assert.False(Uebergabe.Lesen(u.Json())!.Arkade);
    }

    [Fact]
    public void Uebergabe_MitArkade_HinUndZurueck()
    {
        var u = new Uebergabe("mittel", "2026-12-25", "Handy", "1.67.7") { LernProbe = "hell|blau|weiss", Arkade = true };
        var gelesen = Uebergabe.Lesen(u.Json())!;
        Assert.True(gelesen.Arkade);
        Assert.Equal("hell|blau|weiss", gelesen.LernProbe);
        Assert.False(gelesen.Anordnen);
    }

    [Fact]
    public void Uebergabe_Alt_OhneFeld_KeineArkade()
    {
        var alt = new Uebergabe("mittel", "2026-12-25", "PC", "1.67.7") { LernProbe = "hell|blau|weiss" }.Json();
        Assert.False(Uebergabe.Lesen(alt.Replace(",\"arkade\":true", "", StringComparison.Ordinal))!.Arkade);
    }

    [Fact]
    public void Eintrag_EineStelle_NurSpieleDerListe()
    {
        var wurzel = new DirectoryInfo(AppContext.BaseDirectory);
        while (wurzel is not null && !File.Exists(Path.Combine(wurzel.FullName, "Directory.Build.props")))
        {
            wurzel = wurzel.Parent;
        }
        // Weisung EE-W21 (Nico 25.12. 23:57): kein Arkade-Eingang in den Optionen der App, die Arkade nur im Godot-Startbildschirm
        var views = Path.Combine(wurzel!.FullName, "src/Lernplattform.App");
        foreach (var datei in Directory.EnumerateFiles(views, "*.cs", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(datei);
            Assert.DoesNotContain("ArkadeAsync", text, StringComparison.Ordinal);
            Assert.DoesNotContain("ArkadeKnopf", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Arkade = ", text, StringComparison.Ordinal);
        }
        // A 1.68.4 (EE-W54a): alle sechs Arkade-Spiele als Testfassung
        Assert.Equal(["arkade_neustart", "arkade_lichtleiter", "arkade_laternenwacht", "arkade_mechs", "arkade_aeterna_a", "arkade_aeterna_b"],
            ArkadeListe.Spiele.Select(s => s.Kennung));
    }

    [Fact]
    public void MessProbe_OhneArkadeKarte()
    {
        // Weisung EE-W22 Antwort 3 (Nico 25.12. 23:57 "Ich moechte das nicht in den Optionen suchen"): die Mess-Probe aus der App
        // zeigt keine Arkade-Karte; ohne App (Startbildschirm selbst) bleibt sie, solange ImStartbildschirm gilt
        Assert.False(ArkadeListe.KarteZeigen(ausMessProbe: true, probeSchalter: false));
        Assert.Equal(ArkadeListe.ImStartbildschirm, ArkadeListe.KarteZeigen(ausMessProbe: false, probeSchalter: false));
        // Gegenprobe: nur der CI-Schalter bringt sie in der Mess-Probe zurueck; dann waere die Pruefung oben rot
        Assert.True(ArkadeListe.KarteZeigen(ausMessProbe: true, probeSchalter: true));
        Assert.Equal("--arkade-in-mess-probe", ArkadeListe.ProbeSchalter);
    }

    [Fact]
    public void MessProbe_KarteUndBannerNurUeberKarteZeigen()
    {
        // Karte, Banner-Zeile und der alte Weg "arkade" aus der Uebergabe haengen an einer Stelle (KarteZeigen), sonst kaeme die
        // Arkade ueber die Mess-Probe zurueck in die Optionen
        var wurzel = new DirectoryInfo(AppContext.BaseDirectory);
        while (wurzel is not null && !File.Exists(Path.Combine(wurzel.FullName, "Directory.Build.props")))
        {
            wurzel = wurzel.Parent;
        }
        var text = File.ReadAllText(Path.Combine(wurzel!.FullName, "src/Lernplattform.Godot/Lernen/LernStart.cs"));
        Assert.Contains("_arkadeKarte = ArkadeListe.KarteZeigen(_appOrdner is not null, _args.Contains(ArkadeListe.ProbeSchalter));", text, StringComparison.Ordinal);
        Assert.DoesNotContain("if (ArkadeListe.ImStartbildschirm)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("ArkadeListe.ImStartbildschirm ?", text, StringComparison.Ordinal);
        Assert.Contains("_arkadeAusApp = _appOrdner is not null && _arkadeKarte && ", text, StringComparison.Ordinal);
        // die App gibt dem Godot-Teil nie den CI-Schalter mit
        foreach (var datei in Directory.EnumerateFiles(Path.Combine(wurzel.FullName, "src"), "*.cs", SearchOption.AllDirectories)
                     .Where(d => !d.EndsWith("ArkadeListe.cs", StringComparison.Ordinal)))
        {
            Assert.DoesNotContain("arkade-in-mess-probe", File.ReadAllText(datei), StringComparison.Ordinal);
        }
    }
}
