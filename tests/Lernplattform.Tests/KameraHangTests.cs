using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotEngine;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// S 0.83.0 (Weisung P12-1043 Fund H3, Sammelliste 608): die naechste Ebene der Kamera liegt nie im Gelaende (seit der Boden unter
/// dem Hang weggeschnitten ist, saehe man dort den Hintergrund). Kamerafahrt um alle Zellen des Gelaendes von Stadt 1.
/// Gegenprobe: der alte Weg (Kamera kennt das Gelaende nicht) ist bei freier Kamera wie in der Bilderprobe rot.
/// </summary>
public sealed class KameraHangTests
{
    private static StadtSzene Szene() => ParkEbenTests.SzeneFuerTests();

    [Fact]
    public void Stadt1_SpielBereich_NieImGelaende_UndKeineSichtbareAenderung()
    {
        var s = Szene();
        var g = s.Gelaende!;
        var neu = KameraHang.Fahren(g, s.Breite, s.Tiefe, g, KameraHang.SpielAbstaende, KameraHang.SpielNeigungen);
        var alt = KameraHang.Fahren(g, s.Breite, s.Tiefe, null, KameraHang.SpielAbstaende, KameraHang.SpielNeigungen);
        Assert.True(neu.Zellen > 300, "Zellen " + neu.Zellen);
        Assert.Equal(0, neu.ImGelaende);
        // im Bereich des Spiels und des Werkzeugs rueckt die Kamera nie heran: keine sichtbare Aenderung im normalen Spiel
        Assert.Equal(0, neu.Gerueckt);
        Assert.Equal(0, alt.ImGelaende);
        Assert.Equal(SpielKamera.AbstandMin, KameraHang.SpielAbstaende.Min());
        Assert.Equal(SpielKamera.AbstandMax, KameraHang.SpielAbstaende.Max());
        Assert.Equal(SpielKamera.NeigungMin, KameraHang.SpielNeigungen.Min());
        Assert.Equal(SpielKamera.NeigungMax, KameraHang.SpielNeigungen.Max());
    }

    [Fact]
    public void Stadt1_FreieKamera_NieImGelaende_GegenprobeAlterWegRot()
    {
        var s = Szene();
        var g = s.Gelaende!;
        var neu = KameraHang.Fahren(g, s.Breite, s.Tiefe, g, KameraHang.FreiAbstaende, KameraHang.FreiNeigungen);
        var alt = KameraHang.Fahren(g, s.Breite, s.Tiefe, null, KameraHang.FreiAbstaende, KameraHang.FreiNeigungen);
        Assert.Equal(0, neu.ImGelaende);
        Assert.True(neu.Gerueckt > 0);
        Assert.True(alt.ImGelaende > 0, "Gegenprobe: der alte Weg muss rot sein");
    }

    [Fact]
    public void OhneGelaende_WieBisher()
    {
        var k = SpielKamera.Draussen(10, 10, 100, 100);
        var vorher = (k.Auge, k.Nah, k.Sicht);
        k.HangBoden = null;
        Assert.Equal(k.Abstand, k.AbstandSicht);
        Assert.Equal(vorher, (k.Auge, k.Nah, k.Sicht));
    }

    [Fact]
    public void Gerueckt_NurAufDemStrahl_ZielUndRichtungBleiben()
    {
        var s = Szene();
        var g = s.Gelaende!;
        // eine Zelle am Hang, flache Kamera wie die roten Blicke der Bilderprobe
        var (x, z) = Enumerable.Range(0, (int)(s.Breite / 0.5f)).SelectMany(i => Enumerable.Range(0, (int)(s.Tiefe / 0.5f)).Select(j => ((i + 0.5f) * 0.5f, (j + 0.5f) * 0.5f)))
            .First(p => g.NetzHoehe(p.Item1, p.Item2) is > 0.5f);
        var k = new Kamera(x, z, 3f) { Grenzen = (0, 0, s.Breite, s.Tiefe), NeigungBereich = (0f, 90f) };
        k.ZielY = g.Boden(x, z);
        var gefunden = false;
        for (var d = 0; d < 360 && !gefunden; d += 15)
        {
            k.Drehung = d;
            k.Neigung = 5f;
            k.HangBoden = null;
            var richtungAlt = System.Numerics.Vector3.Normalize(k.Ziel - k.Auge);
            if (k.NahFrei(g, k.Abstand, k.Neigung))
            {
                continue;
            }
            k.HangBoden = g;
            gefunden = true;
            Assert.True(k.AbstandSicht < k.Abstand || k.NeigungSicht > k.Neigung);
            Assert.True(k.NahFrei(g, k.AbstandSicht, k.NeigungSicht));
            Assert.Equal(5f, k.Neigung);
            Assert.Equal(3f, k.Abstand);
            if (k.NeigungSicht == k.Neigung)
            {
                // nur naeher heran: gleicher Strahl zum Ziel
                var richtungNeu = System.Numerics.Vector3.Normalize(k.Ziel - k.Auge);
                Assert.True(System.Numerics.Vector3.Distance(richtungAlt, richtungNeu) < 1e-4f);
            }
            Assert.Equal(Kamera.NahBei(k.AbstandSicht), k.Nah);
        }
        Assert.True(gefunden, "kein Blick im Huegel gefunden");
    }
}
