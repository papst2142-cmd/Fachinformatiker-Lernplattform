using Lernplattform.GodotEngine;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.7 (Weisung GU-45bk 1a): der feste Blocker der Ende-Probe wirkt nur mit dem genauen Schalter <c>--ende-blocker</c>; ohne ihn stellt
/// <c>GodotEnde</c> nichts an (normales Spiel und Werkzeug unveraendert). Dazu die Reihenfolge in <c>GodotEnde.Beenden</c>: Blocker nur im
/// Zweig des Schalters, .NET-Aufraeumen (GU-45bk 2a) nach dem Leeren und vor dem Beenden.
/// </summary>
public class GodotEndeBlockerTests
{
    [Fact]
    public void OhneSchalter_KeinBlocker()
    {
        Assert.False(EndeBlocker.Verlangt([]));
        Assert.False(EndeBlocker.Verlangt(["--austausch", "/tmp/x", "--schlange-messen", "--ende-ohne-leeren"]));
        Assert.False(EndeBlocker.Verlangt(["--ende-blocker=1", "--ENDE-BLOCKER", " --ende-blocker", "ende-blocker"]));
    }

    [Fact]
    public void MitSchalter_Blocker()
    {
        Assert.True(EndeBlocker.Verlangt(["--ende-blocker"]));
        Assert.True(EndeBlocker.Verlangt(["--austausch", "/tmp/x", "--ende-ohne-leeren", "--ende-blocker"]));
        Assert.InRange(EndeBlocker.SchlafMs, 1000, 10000);
    }

    [Fact]
    public void GodotEnde_BlockerNurMitSchalter_AufraeumenVorQuit()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        var code = File.ReadAllText(Path.Combine(ordner!.FullName, "src/Lernplattform.GodotEngine/GodotEnde.cs"));
        var schalter = code.IndexOf("if (EndeBlocker.Verlangt(argumente))", StringComparison.Ordinal);
        var blocker = code.IndexOf("description: \"GodotEnde Blocker\"", StringComparison.Ordinal);
        var zweigEnde = code.IndexOf("var ohneLeeren", StringComparison.Ordinal);
        Assert.True(schalter > 0 && blocker > schalter && zweigEnde > blocker, "Blocker nur im Zweig des Schalters");
        Assert.Equal(blocker, code.LastIndexOf("GodotEnde Blocker\"", StringComparison.Ordinal) - "description: \"".Length);
        var leeren = code.IndexOf("Leeren();", StringComparison.Ordinal);
        var aufraeumen = code.IndexOf("NetAufraeumen();", StringComparison.Ordinal);
        var quit = code.LastIndexOf("baum.Quit(code);", StringComparison.Ordinal);
        Assert.True(leeren > 0 && aufraeumen > leeren && quit > aufraeumen, ".NET-Aufraeumen nach dem Leeren, vor dem Beenden");
        Assert.Contains("GC.Collect();", code, StringComparison.Ordinal);
        Assert.Contains("GC.WaitForPendingFinalizers();", code, StringComparison.Ordinal);
    }
}
