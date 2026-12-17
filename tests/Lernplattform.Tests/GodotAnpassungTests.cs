using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Umstieg Godot (Weisung GU-02, Luecke L5): „Grafik an Waerme und Last anpassen“ gilt auch im Godot-Spiel (<see cref="AnpassungGodot"/>,
/// <c>Haupt.Anpassung.cs</c>). Nicos Ziel (Welle G1, P12-561 3a): bei Last zeichnet die Stadt mit 75 % statt zu ruckeln, ohne die Stufe
/// zu aendern; ohne Last bleibt das Bild wie gewaehlt.
/// </summary>
public sealed class GodotAnpassungTests
{
    private static string Godot(string datei) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", datei));

    [Fact]
    public void NurImEchtenSpiel_UndMitOption()
    {
        Assert.True(AnpassungGodot.Erlaubt(ausDerApp: true, messung: false, optionAn: true));
        Assert.False(AnpassungGodot.Erlaubt(ausDerApp: false, messung: false, optionAn: true));
        Assert.False(AnpassungGodot.Erlaubt(ausDerApp: true, messung: true, optionAn: true));
        Assert.False(AnpassungGodot.Erlaubt(ausDerApp: true, messung: false, optionAn: false));
        Assert.True(Lastanpassung.Lesen([]));
    }

    [Fact]
    public void OhneLast_WieBisher_MitLast_75Prozent()
    {
        var grund = AnpassungGodot.Grund(Grafikstufen.Mittel, 100);
        Assert.Equal(100, grund.Aufloesung);
        Assert.Equal(0, grund.BilderHoechstens);
        var a = new Lastanpassung { An = true };
        var t = 0.0;
        for (var i = 0; i < 60; i++)
        {
            t += 1 / 60.0;
            a.Bild(t, 16.7, AnpassungGodot.SollMs(0, 60), false);
        }
        Assert.Equal(grund, a.Anwenden(grund));
        for (var i = 0; i < Lastanpassung.LastBilder; i++)
        {
            t += 0.05;
            a.Bild(t, 50, AnpassungGodot.SollMs(0, 60), false);
        }
        Assert.Equal(Grafikstufen.AufloesungNiedrig, a.Anwenden(grund).Aufloesung);
        // Gegenprobe: dieselben langen Bilder beim Laden zaehlen nicht
        var b = new Lastanpassung { An = true };
        t = 0;
        for (var i = 0; i < 3 * Lastanpassung.LastBilder; i++)
        {
            t += 0.05;
            b.Bild(t, 50, AnpassungGodot.SollMs(0, 60), true);
        }
        Assert.Equal(grund, b.Anwenden(grund));
    }

    [Fact]
    public void SollAbstand_AusTaktUndBremse()
    {
        Assert.Equal(1000.0 / 60, AnpassungGodot.SollMs(0, 0), 6);
        Assert.Equal(1000.0 / 120, AnpassungGodot.SollMs(0, 120), 6);
        Assert.Equal(1000.0 / 30, AnpassungGodot.SollMs(30, 120), 6);
    }

    [Fact]
    public void Spiel_MeldetJedesBild_UndSetztAufloesungUndBremse()
    {
        Assert.Contains("AnpassungTakt(jetzt, abstand, gpu);", Godot("Haupt.cs"));
        var q = Godot("Haupt.Anpassung.cs");
        Assert.Contains("_anpassung.Bild(jetzt, abstandMs,", q);
        Assert.Contains("_anpassung.Gpu(jetzt, gpuMs, laden)", q);
        Assert.Contains("var laden = !LadenFertig() || _vorwaermen >= 0 || TauschLaeuft;", q);
        Assert.Contains("vp.Scaling3DScale = skala;", q);
        Assert.Contains("Engine.MaxFps = w.BilderHoechstens;", q);
        Assert.Contains("Lastanpassung.Lesen(EinstellungWerte())", q);
    }
}
