using Lernplattform.GodotEngine;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung GU-45cj (SL 647): die Ende-Probe haelt die Schlange ab dem ersten "voll" bis zum X belegt. Abnahmesaetze: ein Halte-Auftrag
/// kommt nur mit Messen, ohne Gegenprobe-Schalter, bei vollem Stand, wenn keiner offen ist und das Ende noch nicht laeuft; er schlaeft
/// laenger als die Grenze "voll", damit der Mess-Auftrag dahinter sicher "voll" misst; der Mess-Stand selbst bleibt unveraendert.
/// </summary>
public sealed class GodotSchlangeHaltenTests
{
    [Fact]
    public void Anstellen_NurWennAllesPasst()
    {
        Assert.True(SchlangeHalten.Anstellen(messen: true, ohne: false, voll: true, halteOffen: false, endeLaeuft: false));
        Assert.False(SchlangeHalten.Anstellen(messen: false, ohne: false, voll: true, halteOffen: false, endeLaeuft: false));
        Assert.False(SchlangeHalten.Anstellen(messen: true, ohne: true, voll: true, halteOffen: false, endeLaeuft: false));
        Assert.False(SchlangeHalten.Anstellen(messen: true, ohne: false, voll: false, halteOffen: false, endeLaeuft: false));
        Assert.False(SchlangeHalten.Anstellen(messen: true, ohne: false, voll: true, halteOffen: true, endeLaeuft: false));
        Assert.False(SchlangeHalten.Anstellen(messen: true, ohne: false, voll: true, halteOffen: false, endeLaeuft: true));
    }

    [Fact]
    public void HalteZeit_LaengerAlsVollGrenze_KuerzerAlsHaengerGrenze()
    {
        Assert.True(SchlangeHalten.HalteMs > SchlangenStand.VollAbMs);
        Assert.True(SchlangeHalten.HalteMs < 20_000);
        Assert.Equal("--schlange-ohne-halten", SchlangeHalten.OhneSchalter);
    }

    [Fact]
    public void MitHalten_BleibtStandVollBisZumEnde()
    {
        // Ablauf wie im Spiel: erstes "voll" (Mess-Auftrag wartete 120 ms), danach steht immer ein Halte-Auftrag von HalteMs davor,
        // jeder Mess-Auftrag wartet also mindestens bis zu dessen Ende; beim Beenden 1,5 s spaeter ist der Stand voll
        var s = new SchlangenStand();
        s.Angestellt(0);
        Assert.Equal("SCHLANGE voll wartet_ms=120", s.Bild(130, 120));
        var t = 130.0;
        while (t < 1630)
        {
            s.Angestellt(t);
            Assert.Null(s.Bild(t + SchlangeHalten.HalteMs + 5, t + SchlangeHalten.HalteMs));
            t += SchlangeHalten.HalteMs + 10;
        }
        Assert.StartsWith("schlange=voll", s.Ende(t), StringComparison.Ordinal);
        // ohne Halten (Gegenprobe): der naechste Mess-Auftrag laeuft sofort, nach der Nachwirkung ist der Stand leer
        var o = new SchlangenStand();
        o.Angestellt(0);
        o.Bild(130, 120);
        o.Angestellt(130);
        Assert.Equal("SCHLANGE leer wartet_ms=2", o.Bild(140, 132));
        Assert.StartsWith("schlange=leer", o.Ende(1630), StringComparison.Ordinal);
    }
}
