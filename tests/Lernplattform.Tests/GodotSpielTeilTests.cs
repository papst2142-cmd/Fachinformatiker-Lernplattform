using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Eine Engine U5 (EE-W31/GU-45cl, GU Teil 69): der Spiel-Teil der einen App haengt an denselben Stellen wie in der App
/// (<c>Programmende.VorDemAbgleich</c>, <c>leben.Deactivated</c>, <c>SpielStart.EntfernenSperre</c>). Der Godot-Teil laeuft ohne Godot
/// nicht, darum prueft dieser Test die Reihenfolge im Quelltext: erst Halt und Spielschritte, dann geht der Lernstand zu.
/// </summary>
public class GodotSpielTeilTests
{
    private static string Wurzel()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        return ordner!.FullName;
    }

    private static string Lesen(string rel) => File.ReadAllText(Path.Combine(Wurzel(), rel));

    /// <summary>Text des Rumpfs der Methode, die mit <paramref name="kopf"/> beginnt (bis zur naechsten Methode auf gleicher Ebene).</summary>
    private static string Rumpf(string code, string kopf)
    {
        var a = code.IndexOf(kopf, StringComparison.Ordinal);
        Assert.True(a >= 0, "fehlt: " + kopf);
        var e = code.IndexOf("\n    }\n", a, StringComparison.Ordinal);
        return code[a..(e < 0 ? code.Length : e)];
    }

    [Fact]
    public void Programmende_SpielZuerst_DannZustand()
    {
        var beenden = Rumpf(Lesen("src/Lernplattform.Godot/Lernen/LernProgramm.cs"), "private static void Beenden()");
        var spiel = beenden.IndexOf("SpielTeil.VorDemEnde();", StringComparison.Ordinal);
        var zustand = beenden.IndexOf("Zustand.Beenden();", StringComparison.Ordinal);
        Assert.True(spiel > 0 && zustand > spiel, "LernProgramm.Beenden: SpielTeil.VorDemEnde muss vor Zustand.Beenden stehen");

        var vor = Rumpf(Lesen("src/Lernplattform.Godot/Lernen/SpielTeil.cs"), "public static void VorDemEnde()");
        var halt = vor.IndexOf("StadtSpiel.AlleFreiHalten();", StringComparison.Ordinal);
        var schlange = vor.IndexOf("Spielschlange.AlleLeeren();", StringComparison.Ordinal);
        Assert.True(halt > 0 && schlange > halt, "SpielTeil.VorDemEnde: erst AlleFreiHalten, dann AlleLeeren (wie Programmende.VorDemAbgleich)");
    }

    [Fact]
    public void Hintergrund_WieDieApp()
    {
        var start = Lesen("src/Lernplattform.Godot/Lernen/LernStart.cs");
        var n = start.IndexOf("public override void _Notification(int what)", StringComparison.Ordinal);
        Assert.True(n > 0, "_Notification fehlt in LernStart.cs");
        var ohneApp = start[n..start.IndexOf("return;", n)];
        Assert.Contains("NotificationApplicationPaused", ohneApp, StringComparison.Ordinal);
        Assert.Contains("SpielTeil.Hintergrund();", ohneApp, StringComparison.Ordinal);

        var hinten = Rumpf(Lesen("src/Lernplattform.Godot/Lernen/SpielTeil.cs"), "public static void Hintergrund()");
        var spiel = hinten.IndexOf("VorDemEnde();", StringComparison.Ordinal);
        var eingaben = hinten.IndexOf("Zustand.EingabenSpeichern();", StringComparison.Ordinal);
        Assert.True(spiel > 0 && eingaben > spiel, "SpielTeil.Hintergrund: Spielschritte, dann Eingaben (wie leben.Deactivated der App)");
    }

    [Fact]
    public void Paketsperre_UndSpielSeite_Angemeldet()
    {
        var starten = Rumpf(Lesen("src/Lernplattform.Godot/Lernen/LernProgramm.cs"), "public static void Starten()");
        Assert.Contains("PaketDienst.SpielSperre = SpielTeil.Sperre;", starten, StringComparison.Ordinal);

        var sperre = Rumpf(Lesen("src/Lernplattform.Godot/Lernen/SpielTeil.cs"), "public static string? Sperre(string kennung)");
        var leeren = sperre.IndexOf("Spielschlange.AlleLeeren();", StringComparison.Ordinal);
        var lesen = sperre.IndexOf("new Spielverwaltung(Zustand.Schreiber", StringComparison.Ordinal);
        Assert.True(leeren > 0 && lesen > leeren, "SpielTeil.Sperre: erst alle Spielschritte schreiben, dann den Spielstand lesen (wie SpielStart.EntfernenSperre)");
        Assert.Contains("ZugTexte.EntfernenGesperrt", sperre, StringComparison.Ordinal);

        var zeige = Rumpf(Lesen("src/Lernplattform.Godot/Lernen/Seiten/Seiten.cs"), "public void Zeige(string id)");
        Assert.Contains("if (id == SpielTeil.Seite)", zeige, StringComparison.Ordinal);
        Assert.Contains("SpielTeil.Oeffnen?.Invoke();", zeige, StringComparison.Ordinal);
        Assert.Contains("SpielTeil.Oeffnen = StadtOeffnen;", Lesen("src/Lernplattform.Godot/Lernen/LernStart.cs"), StringComparison.Ordinal);
    }
}
