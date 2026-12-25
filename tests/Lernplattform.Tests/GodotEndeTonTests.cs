using Lernplattform.GodotEngine;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Meldung GU-93: <c>GodotEnde</c> nimmt beim Beenden allen Tonspielern ihren Ton weg, laesst das Spiel seine eigenen Verweise freigeben
/// (<c>VorDemEnde</c>, Haupt: TonEnde) und wartet, bis Godot die Toene losgelassen hat. Sonst meldet Godot "2 ObjectDB instances were
/// leaked at exit" (AudioStreamGenerator und Wiedergabe), und die Zeile kam im Start-Test mitten in die Kamera-Zeile (Lauf 1766).
/// </summary>
public class GodotEndeTonTests
{
    [Fact]
    public void Wartet_SolangeTonOffen_UndTonfadenMischt()
    {
        var w = new TonWarten(10.0);
        Assert.True(w.Weiter(1, 10.0, 0.001));
        Assert.True(w.Weiter(2, 10.01, 0.001));
        Assert.Equal(1, w.Mischungen);
    }

    [Fact]
    public void Endet_WennAlleToeneFrei()
    {
        var w = new TonWarten(10.0);
        Assert.False(w.Weiter(0, 10.01, 0.001));
    }

    [Fact]
    public void Endet_NachZweiMischungen()
    {
        var w = new TonWarten(0);
        var bilder = 0;
        while (w.Weiter(1, (bilder + 1) * 0.01, 0.001))
        {
            bilder++;
            Assert.True(bilder < 100);
        }
        Assert.Equal(TonWarten.AusblendMischungen, w.Mischungen);
    }

    [Fact]
    public void GleicheMischung_ZaehltNicht_OhneTonfadenNachEinerSekundeWeiter()
    {
        var w = new TonWarten(5.0);
        Assert.True(w.Weiter(1, 5.0, 0.5));
        Assert.True(w.Weiter(1, 5.001, 0.9));
        Assert.Equal(0, w.Mischungen);
        Assert.False(w.Weiter(1, 5.001, TonWarten.OhneMischungSekunden));
    }

    [Fact]
    public void GodotEnde_TonWegnehmen_VorDemWarten_SpielGibtTonFrei()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        var code = File.ReadAllText(Path.Combine(ordner!.FullName, "src/Lernplattform.GodotEngine/GodotEnde.cs"));
        var weg = code.IndexOf("var toene = TonWegnehmen(baum);", StringComparison.Ordinal);
        var vor = code.IndexOf("VorDemEnde?.Invoke();", StringComparison.Ordinal);
        var warten = code.IndexOf("ton.Weiter(", StringComparison.Ordinal);
        var leeren = code.IndexOf("Leeren();", warten, StringComparison.Ordinal);
        Assert.True(weg > 0 && vor > weg && warten > vor && leeren > warten, "Ton weg, Spiel gibt frei, warten, dann leeren");
        Assert.DoesNotContain("AudioServer.Lock()", code, StringComparison.Ordinal);
        var haupt = File.ReadAllText(Path.Combine(ordner.FullName, "src/Lernplattform.Godot/src/Haupt.cs"));
        Assert.Contains("GodotEnde.VorDemEnde += TonEnde;", haupt, StringComparison.Ordinal);
        var ton = File.ReadAllText(Path.Combine(ordner.FullName, "src/Lernplattform.Godot/src/Haupt.Ton.cs"));
        Assert.Contains("_wiedergabe.Dispose();", ton, StringComparison.Ordinal);
        Assert.Contains("_erzeuger.Dispose();", ton, StringComparison.Ordinal);
    }
}
