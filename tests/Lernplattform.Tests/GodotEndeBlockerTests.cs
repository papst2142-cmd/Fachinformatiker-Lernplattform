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
        // GU-45cq: im Weg mit Abbau raeumt .NET nach dem Abbau und vor dem Warten auf das stille Bild auf (sein Freigeben laesst Godot
        // noch zeichnen), im Weg ohne Abbau (Gegenprobe, Stand vorher) wie bisher nach dem Leeren; immer vor Quit
        var abbau = code.IndexOf("var knoten = Abbauen(baum);", StringComparison.Ordinal);
        var aufraeumen = code.IndexOf("NetAufraeumen();", abbau, StringComparison.Ordinal);
        var still = code.IndexOf("var bilderVorher", StringComparison.Ordinal);
        Assert.True(abbau > 0 && aufraeumen > abbau && still > aufraeumen, ".NET-Aufraeumen nach dem Abbau, vor dem stillen Bild");
        var beenden = code.IndexOf("void LeerenUndBeenden()", StringComparison.Ordinal);
        var leeren = code.IndexOf("Leeren();", beenden, StringComparison.Ordinal);
        var ohneAbbau = code.IndexOf("NetAufraeumen();", beenden, StringComparison.Ordinal);
        var quit = code.IndexOf("QuitRufen(baum, code);", beenden, StringComparison.Ordinal);
        Assert.True(leeren > beenden && ohneAbbau > leeren && quit > ohneAbbau, ".NET-Aufraeumen ohne Abbau nach dem Leeren, vor dem Beenden");
        Assert.Contains("OhneAbbauSchalter) >= 0)\n            {\n                NetAufraeumen();", code.Replace("\r\n", "\n"), StringComparison.Ordinal);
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
        var quit = code.IndexOf("QuitRufen(baum, code);", zweites, StringComparison.Ordinal);
        Assert.True(bild > 0 && erstes > bild && ohne > erstes && ruhe > ohne && zweites > ruhe && quit > zweites, "Reihenfolge Leeren, Ruhe, Leeren, Quit");
        var methode = code[code.IndexOf("private static int Ruhe()", StringComparison.Ordinal)..code.IndexOf("private static int ArbeiterZahl()", StringComparison.Ordinal)];
        Assert.Contains("highPriority: true", methode);
        Assert.Contains("alle.Wait();", methode);
        Assert.DoesNotContain("TimeSpan", methode);
        Assert.DoesNotMatch(@"Wait\(\s*\d", methode);
        Assert.Contains("OhneRuheSchalter = \"--ende-ohne-ruhe\"", code);
    }

    [Fact]
    public void ZeichenBlocker_NurMitGenauemSchalter()
    {
        Assert.False(EndeBlocker.ZeichenVerlangt([]));
        Assert.False(EndeBlocker.ZeichenVerlangt(["--ende-blocker", "--ende-lade-blocker", "--ende-zeichen-blocker=1", "--ENDE-ZEICHEN-BLOCKER", "ende-zeichen-blocker"]));
        Assert.True(EndeBlocker.ZeichenVerlangt(["--austausch", "/tmp/x", "--ende-zeichen-blocker"]));
        Assert.False(EndeBlocker.Verlangt(["--ende-zeichen-blocker"]));
        Assert.False(EndeBlocker.LadeVerlangt(["--ende-zeichen-blocker"]));
    }

    /// <summary>Weisung GU-45cq (AR-24 Ursache 2): nach dem Ton die Szene selbst abbauen, .NET aufraeumen, dann Bild fuer Bild warten, bis
    /// Godot ein Bild lang nichts gezeichnet hat (ohne Frist und ohne Zaehler), erst dann leeren und beenden; nur der Gegenschalter
    /// beendet im selben Bild. Jedes Bild nach Quit wird gemeldet. Der Zeichen-Blocker gibt Speicher an derselben Stelle in beiden Wegen frei.</summary>
    [Fact]
    public void GodotEnde_AbbauStillesBild_VorLeerenUndQuit()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        var code = File.ReadAllText(Path.Combine(ordner!.FullName, "src/Lernplattform.GodotEngine/GodotEnde.cs")).Replace("\r\n", "\n");
        var bild = code.IndexOf("void Bild()", StringComparison.Ordinal);
        var ton = code.IndexOf("GODOTENDE ton toene=", bild, StringComparison.Ordinal);
        var frei = code.IndexOf("RenderingServer.FreeRid(", ton, StringComparison.Ordinal);
        var ohne = code.IndexOf("OhneAbbauSchalter) >= 0", ton, StringComparison.Ordinal);
        var abbau = code.IndexOf("var knoten = Abbauen(baum);", ton, StringComparison.Ordinal);
        var still = code.IndexOf("void Still()", abbau, StringComparison.Ordinal);
        var vergleich = code.IndexOf("if (jetzt != bilderVorher)", still, StringComparison.Ordinal);
        var weiter = code.IndexOf("Callable.From(Still)", vergleich, StringComparison.Ordinal);
        var ende = code.IndexOf("LeerenUndBeenden();", weiter, StringComparison.Ordinal);
        Assert.True(bild > 0 && ton > bild && frei > ton && ohne > frei && abbau > ohne && still > abbau && vergleich > still && weiter > vergleich && ende > weiter,
            "Reihenfolge Ton, Blocker-Freigabe, Gegenschalter, Abbau, stilles Bild, Leeren und Beenden");
        var ohneZweig = code[ohne..abbau];
        Assert.Contains("LeerenUndBeenden();", ohneZweig);
        Assert.Contains("return;", ohneZweig);
        var stillTeil = code[still..ende];
        Assert.DoesNotContain("TimeSpan", stillTeil);
        Assert.DoesNotMatch(@"Wait\(\s*\d", stillTeil);
        Assert.DoesNotMatch(@"[<>]=?\s*\d", stillTeil);
        Assert.Contains("RenderingServer.FramePreDraw += Gezeichnet;", code);
        var gezeichnet = code[code.IndexOf("private static void Gezeichnet()", StringComparison.Ordinal)..code.IndexOf("private static int Abbauen(", StringComparison.Ordinal)];
        Assert.Contains("GODOTENDE bild_nach_quit", gezeichnet);
        Assert.Contains("if (_zeichenBlocker", gezeichnet);
        Assert.Contains("OhneAbbauSchalter = \"--ende-ohne-abbau\"", code);
        var quitRufen = code[code.IndexOf("private static void QuitRufen(", StringComparison.Ordinal)..code.IndexOf("private static void Gezeichnet()", StringComparison.Ordinal)];
        Assert.True(quitRufen.IndexOf("_quitGerufen = true;", StringComparison.Ordinal) < quitRufen.IndexOf("baum.Quit(code);", StringComparison.Ordinal));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(code, @"baum\.Quit\("));
    }
}
