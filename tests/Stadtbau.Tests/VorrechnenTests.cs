using Lernplattform.Core.Spiel.Probe;
using Stadtbau.Core;
using Xunit;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.84.0 (Weisung GU-45j, Aenderung unter 0,4 s): die Fassade, die beim Waehlen eines Hauses fuer das Tuer-Setzen vorgerechnet wird,
/// wartet auf den laufenden Neubau der Stadt, hoert auf, sobald ihr Stand ueberholt ist, und rechnet sofort, wenn das Tuer-Setzen sie
/// braucht. Vorher lief sie genau waehrend des Neubaus und nahm ihm einen Kern (Haus drehen und verschieben).
/// </summary>
public class VorrechnenTests
{
    private static Spieldaten D => Daten.Spiel;

    private static (AussenAblauf A, Projekt P, AussenStelle Haus) MitHaus()
    {
        var p = Projekt.Neu("Vorrechnen", D, Daten.NeueAblage(), null, (40, 30));
        var a = new AussenAblauf();
        a.Zeigen(p);
        var haus = p.AussenAendern("Haus", st => AussenBearbeitung.Setzen(st, AussenArt.Gebaeude, 20, 15, raster: true, modell: "wohnung"))
            ?? throw new InvalidOperationException("kein Haus");
        a.Waehlen(haus);
        return (a, p, haus);
    }

    /// <summary>Die Proben einer Wand entstehen nebeneinander: an jedem Haus der Stadt dieselben Stellen wie der Reihe nach.</summary>
    [Fact]
    public void Proben_Nebeneinander_GleichWieNacheinander()
    {
        var p = Projekt.Neu("Proben", D, Daten.NeueAblage());
        var stand = p.AussenStand;
        var haeuser = 0;
        var plaetze = 0;
        foreach (var s in AussenBearbeitung.Alle(stand).Select(x => x.Stelle).Where(x => x.Art is AussenArt.Haus or AussenArt.Gebaeude))
        {
            var neu = TuerFassade.Rechnen(p, stand, s)?.ProbenText();
            string? alt;
            TuerFassade.Nacheinander.Value = true;
            try
            {
                alt = TuerFassade.Rechnen(p, stand, s)?.ProbenText();
            }
            finally
            {
                TuerFassade.Nacheinander.Value = false;
            }
            Assert.Equal(alt, neu);
            // „Tür dazu“ und „Eingang automatisch“ rechnen nur die Waende, die sie brauchen: derselbe Platz wie mit allen Waenden
            Assert.Equal(alt, TuerFassade.RechnenSpaet(p, stand, s)?.ProbenText());
            var platz = Platz(p, stand, s);
            GebaeudeTuer.GanzFuerTests.Value = true;
            try
            {
                Assert.Equal(Platz(p, stand, s), platz);
            }
            finally
            {
                GebaeudeTuer.GanzFuerTests.Value = false;
            }
            plaetze += platz is null ? 0 : 1;
            haeuser += neu is { Length: > 0 } ? 1 : 0;
        }
        Assert.True(haeuser > 5, "nur " + haeuser + " Haeuser mit Fassade");
        Assert.True(plaetze > 5, "nur " + plaetze + " Haeuser mit Platz");

        static TuerFassade.Platz? Platz(Projekt p, Lernplattform.Core.Daten.PyObjekt stand, AussenStelle s) =>
            s.Art == AussenArt.Haus ? GebaeudeTuer.EingangPlatz(p, stand, s) : GebaeudeTuer.DazuPlatz(p, stand, s, true);
    }

    [Fact]
    public async Task WartetAufDenNeubau_DannFertig()
    {
        var (a, _, haus) = MitHaus();
        a.Waehlen(null);
        var bau = new TaskCompletionSource();
        a.VorrechnenNach = () => bau.Task;
        a.Waehlen(haus);
        var r = a.VorrechnungFuerTests!;
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.False(r.IsCompleted);
        bau.SetResult();
        await r.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        a.TuerSetzenStarten(haus);
        Assert.NotNull(a.Fassade);
    }

    [Fact]
    public async Task TuerSetzen_RechnetSofort_AuchWaehrendDesNeubaus()
    {
        var (a, _, haus) = MitHaus();
        a.Waehlen(null);
        var bau = new TaskCompletionSource();
        a.VorrechnenNach = () => bau.Task;
        a.Waehlen(haus);
        a.TuerSetzenStarten(haus);
        await a.FassadeBereit.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        Assert.NotNull(a.Fassade);
        Assert.False(bau.Task.IsCompleted);
    }

    [Fact]
    public async Task UeberholterStand_HoertAuf_UndBeginntNeu()
    {
        var (a, p, haus) = MitHaus();
        a.Waehlen(null);
        var bau = new TaskCompletionSource();
        a.VorrechnenNach = () => bau.Task;
        a.Waehlen(haus);
        var alt = a.VorrechnungFuerTests!;
        a.VorrechnenErneuern();
        Assert.Same(alt, a.VorrechnungFuerTests);   // gleicher Stand: nichts neu
        a.Drehen();
        a.VorrechnenErneuern();
        var neu = a.VorrechnungFuerTests!;
        Assert.NotSame(alt, neu);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => alt.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken));
        Assert.True(alt.IsCanceled);
        Assert.False(neu.IsCompleted);
        bau.SetResult();
        await neu.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        a.TuerSetzenStarten(haus);
        Assert.NotNull(a.Fassade);
    }

    /// <summary>Waechter: jedes Zerlegen in der Schere nimmt den eigenen Vorrat ohne Sperre; die Godot-Ansicht nennt ihren Neubau.</summary>
    [Fact]
    public void Quellen_EigenerVorrat_UndNeubauGenannt()
    {
        string Lesen(params string[] teile) => File.ReadAllText(Path.Combine([Daten.Wurzel, "src", .. teile]));
        var schere = Lesen("Lernplattform.GodotEngine", "Schere.cs");
        var alle = System.Text.RegularExpressions.Regex.Matches(schere, @"new Tess\(").Count;
        Assert.True(alle > 0);
        Assert.Equal(alle, System.Text.RegularExpressions.Regex.Matches(schere, @"new Tess\(TessVorrat\.Einer\)").Count);
        var bauen = Lesen("Stadtbau.Godot", "src", "Ansicht.Bauen.cs");
        Assert.Contains("VorrechnenNach = () => _neubau", bauen, StringComparison.Ordinal);
        Assert.Contains("VorrechnenErneuern()", bauen, StringComparison.Ordinal);
        // schneller Code ohne Wartezeit (erste Aenderung jeder Art)
        var projekt = Lesen("Stadtbau.Godot", "Stadtbau.Godot.csproj");
        Assert.Contains("<RuntimeHostConfigurationOption Include=\"System.Runtime.TieredCompilation.CallCountingDelayMs\" Value=\"0\" />", projekt, StringComparison.Ordinal);
        Assert.Contains("<TieredPGO>false</TieredPGO>", projekt, StringComparison.Ordinal);
    }
}
