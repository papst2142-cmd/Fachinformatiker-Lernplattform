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
    [Fact]
    public void LadeBlocker_NurMitGenauemSchalter()
    {
        Assert.False(EndeBlocker.LadeVerlangt([]));
        Assert.False(EndeBlocker.LadeVerlangt(["--ende-blocker", "--ende-lade-blocker=1", "--ENDE-LADE-BLOCKER", "ende-lade-blocker"]));
        Assert.True(EndeBlocker.LadeVerlangt(["--austausch", "/tmp/x", "--ende-lade-blocker"]));
        Assert.False(EndeBlocker.Verlangt(["--ende-lade-blocker"]));
    }

    /// <summary>Weisung GU-45cp (AR-24): Leeren, dann Ruhe-Schranke ueber alle Hilfsarbeiter, dann noch einmal Leeren, erst danach Quit;
    /// ohne Zeitlimit (kein Wait mit Frist) und nur mit dem Gegenschalter ohne Schranke.</summary>
    [Fact]
    public void GodotEnde_LeerenRuheLeeren_VorQuit_OhneFrist()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        var code = File.ReadAllText(Path.Combine(ordner!.FullName, "src/Lernplattform.GodotEngine/GodotEnde.cs"));
        var bild = code.IndexOf("void Bild()", StringComparison.Ordinal);
        var erstes = code.IndexOf("Leeren();", bild, StringComparison.Ordinal);
        var signal = code.IndexOf("ErstesLeerenFertig.Set();", erstes, StringComparison.Ordinal);
        Assert.True(signal > erstes, "Lade-Blocker wartet auf das erste Leeren");
        var ohne = code.IndexOf("OhneRuheSchalter) >= 0", erstes, StringComparison.Ordinal);
        var ruhe = code.IndexOf("var arbeiter = Ruhe();", erstes, StringComparison.Ordinal);
        var zweites = code.IndexOf("Leeren();", ruhe, StringComparison.Ordinal);
        var quit = code.IndexOf("baum.Quit(code);", zweites, StringComparison.Ordinal);
        Assert.True(bild > 0 && erstes > bild && ohne > erstes && ruhe > ohne && zweites > ruhe && quit > zweites, "Reihenfolge Leeren, Ruhe, Leeren, Quit");
        var methode = code[code.IndexOf("private static int Ruhe()", StringComparison.Ordinal)..code.IndexOf("private static int ArbeiterZahl()", StringComparison.Ordinal)];
        Assert.Contains("highPriority: true", methode);
        Assert.Contains("alle.Wait();", methode);
        Assert.DoesNotContain("TimeSpan", methode);
        Assert.DoesNotMatch(@"Wait\(\s*\d", methode);
        Assert.Contains("OhneRuheSchalter = \"--ende-ohne-ruhe\"", code);
    }
}
