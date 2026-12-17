namespace Lernplattform.Tests;

/// <summary>Gegenprobe zu <see cref="SpeicherZaehler"/> (L-80 G6): das Bereinigen vor dem Start versteckt nichts, was die
/// gemessene Schleife wirklich anlegt.</summary>
public sealed class SpeicherZaehlerTests
{
    [Fact]
    public void Start_ZaehltJedesAngelegteObjekt()
    {
        var halten = new object[100];
        var vor = SpeicherZaehler.Start();
        for (var i = 0; i < halten.Length; i++)
        {
            halten[i] = new byte[40];
        }
        var neu = GC.GetAllocatedBytesForCurrentThread() - vor;
        // 100 Felder zu 40 Byte (+ Kopf) = mindestens 4 000 Byte: ein Objekt je Bild faellt in jeder Messung auf
        Assert.True(neu >= 4000, $"{neu} Byte");
        GC.KeepAlive(halten);
    }

    [Fact]
    public void Start_OhneAnlegen_NullByte()
    {
        var x = 0L;
        var vor = SpeicherZaehler.Start();
        for (var i = 0; i < 100_000; i++)
        {
            x += i;
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - vor);
        Assert.True(x > 0);
    }
}
