using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotEngine;

/// <summary>
/// S 0.83.0 (Weisung P12-1043 Fund H3, Sammelliste 608): Spiel und Werkzeug geben der Kamera draussen das Gelaende
/// (<see cref="Kamera.HangBoden"/>), damit ihre naechste Ebene nie im Huegel liegt. Gegenprobe <c>GP_KAMERA_HANG_ALT=1</c>:
/// der alte Weg ohne Gelaende (die Pruefung "Kamera" im Godot-Start-Test wird dann rot).
/// </summary>
public static class KameraHang
{
    /// <summary>Gegenprobe: alter Weg (Kamera kennt das Gelaende nicht).</summary>
    public static bool AltFuerProbe { get; set; } = Environment.GetEnvironmentVariable("GP_KAMERA_HANG_ALT") == "1";

    /// <summary>Gelaende fuer die Kamera draussen (null drinnen, ohne Gelaende oder in der Gegenprobe).</summary>
    public static Gelaende? Fuer(Gelaende? gelaende, bool drinnen) => drinnen || AltFuerProbe ? null : gelaende;

    /// <summary>Ergebnis einer Kamerafahrt: Zellen des Gelaendes, Blicke, Blicke mit der naechsten Ebene im Gelaende, Blicke, bei
    /// denen die Kamera naeher heranrueckte oder hoeher stieg (<see cref="Kamera.AbstandSicht"/>, <see cref="Kamera.NeigungSicht"/>), kleinster Abstand.</summary>
    public sealed record Fahrt(int Zellen, long Blicke, long ImGelaende, long Gerueckt, float KleinsterAbstand);

    /// <summary>Abstaende und Neigungen wie im Spiel und im Werkzeug (SpielKamera: Abstand 7 bis 9, Neigung 35 bis 70).</summary>
    public static readonly float[] SpielAbstaende = [7f, 8f, 9f], SpielNeigungen = [35f, 52f, 70f];

    /// <summary>Freie Kamera wie die Bilderprobe (Bereich 2 bis 80, Neigung 0 bis 90), so tief wie die roten Blicke aus WG-29.</summary>
    public static readonly float[] FreiAbstaende = [2f, 3f, 5f], FreiNeigungen = [0f, 5f, 12f, 20f];

    /// <summary>
    /// S 0.83.0 (P12-1043 H3): Kamerafahrt um alle Zellen des Gelaendes (Mitte jeder Zelle mit Hoehe als Ziel, 8 Drehungen,
    /// Abstaende und Neigungen wie angegeben, Bildversatz 0 und 0,25). Gezaehlt wird, wie oft die naechste Ebene der Kamera, wie
    /// sie gezeichnet wird, im Gelaende liegt. <paramref name="kameraGelaende"/> ist, was die Kamera kennt (null = alter Weg).
    /// </summary>
    public static Fahrt Fahren(Gelaende g, float breite, float tiefe, Gelaende? kameraGelaende, float[] abstaende, float[] neigungen)
    {
        const float r = Gelaende.Raster;
        int zellen = 0;
        long blicke = 0, im = 0, gerueckt = 0;
        var kleinster = float.MaxValue;
        var k = new Kamera(0, 0, abstaende[0]) { Grenzen = (0, 0, breite, tiefe), Bereich = (Kamera.AbstandMin, Kamera.AbstandMax), NeigungBereich = (0f, 90f) };
        for (var i = 0; i * r < breite; i++)
        {
            for (var j = 0; j * r < tiefe; j++)
            {
                if (g.NetzHoehe((i + 0.5f) * r, (j + 0.5f) * r) is null)
                {
                    continue;
                }
                zellen++;
                var (x, z) = ((i + 0.5f) * r, (j + 0.5f) * r);
                foreach (var a in abstaende)
                {
                    foreach (var n in neigungen)
                    {
                        for (var d = 0; d < 360; d += 45)
                        {
                            foreach (var v in (float[])[0f, 0.25f])
                            {
                                k.Setzen(x, z);
                                k.ZielY = g.Boden(x, z);
                                k.Zoomen(k.Abstand / a);
                                k.Neigung = n;
                                k.Drehung = d;
                                k.Versatz = v;
                                k.HangBoden = kameraGelaende;
                                var sicht = k.AbstandSicht;
                                blicke++;
                                if (!k.NahFrei(g, sicht, k.NeigungSicht))
                                {
                                    im++;
                                }
                                if (sicht < k.Abstand - 1e-5f || k.NeigungSicht != k.Neigung)
                                {
                                    gerueckt++;
                                }
                                kleinster = MathF.Min(kleinster, sicht);
                            }
                        }
                    }
                }
            }
        }
        return new Fahrt(zellen, blicke, im, gerueckt, kleinster);
    }
}
