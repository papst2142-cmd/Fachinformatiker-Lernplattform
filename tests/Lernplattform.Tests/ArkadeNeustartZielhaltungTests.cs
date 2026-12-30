using Lernplattform.GodotSpiel.Arkade.Jumprun;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-134: die Waffe liegt an der Schulter, der Oberkoerper lehnt sich beim steilen Zielen mit, der Drehpunkt wandert. Regeln und Bild rechnen mit
/// derselben <see cref="Zielhaltung"/>; der Schuss kommt aus der Muendung und trifft den Mauspunkt. Eine Regel fuer Mann und Frau.
/// </summary>
public sealed class ArkadeNeustartZielhaltungTests
{
    /// <summary>Rueckengelenke, gemessen an den beiden Figuren der Stadt (Zielhaltung, Meter).</summary>
    private static Zielhaltung Haltung(bool frau, bool starr = false) => frau ? new((-0.06f, 0.932f), (-0.06f, 1.034f), (-0.053f, 1.151f), starr) : new((-0.067f, 1.02f), (-0.07f, 1.129f), (-0.071f, 1.264f), starr);

    private static readonly Werte W = Werte.Lesen(File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_neustart", "werte.json")));
    private static readonly Level Leer = new() { Name = "Test", StartX = 0, StartY = 0, Abgrund = -7, Boeden = [new(-50, 200, 0)] };
    private static readonly Level Kopf = Leer with { Sperren = [new("decke", 5, 60, 7, 9)], Umkehrungen = [new(8, 50)] };

    private static float Grad(float bogen) => bogen * 180 / MathF.PI;

    /// <summary>Hoehe der Zielrichtung vom Koerper aus (Grad, nach oben positiv; kopfueber ist „oben“ zu den Fuessen hin).</summary>
    private static float KoerperGrad(Lauf l, float winkel)
    {
        var h = MathF.IEEERemainder(l.Blick > 0 ? winkel : MathF.PI - winkel, MathF.Tau);
        return Grad(l.Kopfueber ? -h : h);
    }

    private static void Laufen(Lauf l, float sekunden)
    {
        for (var i = 0; i < (int)MathF.Round(sekunden * Lauf.Takt); i++)
        {
            l.Schritt(default);
        }
    }

    /// <summary>
    /// Geradeaus bleibt alles, wo die Level es erwarten (Koerpermitte, 1,32 m). Nach oben geht der Oberkoerper zurueck, stetig und ohne
    /// Sprung (hoechstens 1 cm je halbes Grad), und die Schulter bleibt am Koerper. Gegenprobe: starr bewegt sich nichts.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Drehpunkt_WandertSanftMitDerSchulter(bool frau)
    {
        var h = Haltung(frau);
        var (x, y) = h.Drehpunkt(0);
        Assert.Equal((0f, Lauf.Anschlag), (x, y), Nah);
        var (davor, lehnte) = (h.Drehpunkt(-MathF.PI), h.Lehnen(-MathF.PI));
        for (var g = -180f; g <= 180; g += 0.5f)
        {
            var bogen = g * MathF.PI / 180;
            var (px, py) = h.Drehpunkt(bogen);
            Assert.True(MathF.Abs(px - davor.X) < 0.01f && MathF.Abs(py - davor.Y) < 0.01f, $"{g} Grad: Sprung von {davor} nach {(px, py)}");
            Assert.True(h.Lehnen(bogen) >= lehnte - 0.0001f, $"{g} Grad: lehnt sich wieder vor");
            Assert.Equal((0f, Lauf.Anschlag), Haltung(frau, starr: true).Drehpunkt(bogen), Nah);
            (davor, lehnte) = ((px, py), h.Lehnen(bogen));
        }
        Assert.Equal(Zielhaltung.Hoch, Grad(h.Lehnen(MathF.PI / 2)), 0.01f);
        Assert.InRange(h.Drehpunkt(MathF.PI / 2).X, -0.35f, -0.15f);
        // nach unten bleibt der Oberkoerper stehen; ab 40 Grad kommt die Waffe entlang ihres Laufs zurueck, senkrecht nach unten um 10 cm (ARK-143):
        // sonst reichte der linke Arm nicht an den Vorderschaft. Quer zum Lauf verschiebt sie sich nie
        Assert.Equal((0f, Lauf.Anschlag), h.Drehpunkt(-40 * MathF.PI / 180), Nah);
        for (var g = -90; g <= -40; g += 5)
        {
            var (s, c) = MathF.SinCos(g * MathF.PI / 180);
            var (px, py) = h.Drehpunkt(g * MathF.PI / 180);
            Assert.Equal((-(-g - 40) / 500f * c, Lauf.Anschlag - ((-g - 40) / 500f * s)), (px, py), Nah);
        }
    }

    /// <summary>
    /// Jeder Schuss jeder Waffe in jeder Richtung, Mann und Frau, aufrecht und kopfueber: er beginnt genau an der Muendung, die Muendung liegt
    /// <see cref="Werte"/>-Laenge vor dem Drehpunkt, und der Drehpunkt liegt an der Schulter der <see cref="Zielhaltung"/>.
    /// Gegenprobe: mit dem alten festen Drehpunkt fallen beide Figuren beim steilen Zielen durch.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Schuss_AusDerMuendung_DrehpunktJeFigur(bool frau, bool kopfueber)
    {
        var (gezaehlt, altFalsch) = (0, 0);
        for (var waffe = 0; waffe < W.Waffen.Count; waffe++)
        {
            for (var grad = -180; grad < 180; grad += 5)
            {
                var l = new Lauf(kopfueber ? Kopf : Leer, W, alleWaffen: true) { WaffeNr = waffe, Haltung = Haltung(frau), X = kopfueber ? 12 : 0 };
                Laufen(l, kopfueber ? 2 : 0.2f);
                Assert.Equal(kopfueber, l.Kopfueber);
                var ziel = grad * MathF.PI / 180;
                l.Schritt(new(0, false, false, true, false, false, ziel));
                var winkel = l.Zielwinkel();
                var (vorn, hoch) = Haltung(frau).Drehpunkt(KoerperGrad(l, winkel) * MathF.PI / 180);
                var grund = kopfueber ? l.Y + l.Hoehe - Lauf.Anschlag : l.Y + Lauf.Anschlag;
                var (px, py) = l.Drehpunkt(winkel);
                Assert.Equal((l.X + (l.Blick * vorn), kopfueber ? l.Y + l.Hoehe - hoch : l.Y + hoch), (px, py), Nah);
                var (mx, my) = l.Muendung();
                var lang = W.Waffen[waffe].Muendung;
                Assert.Equal((px + (MathF.Cos(winkel) * lang), py + (MathF.Sin(winkel) * lang)), (mx, my), Nah);
                foreach (var s in l.Schuesse)
                {
                    var weg = W.Waffen[waffe].Weite - s.Rest;
                    var (c, n) = (s.Vx / W.Waffen[waffe].Tempo, s.Vy / W.Waffen[waffe].Tempo);
                    Assert.Equal((mx, my), (s.X - (c * weg), s.Y - (n * weg)), Nah);
                    gezaehlt++;
                    // Gegenprobe: so begann der Schuss vor ARK-120 (fester Drehpunkt)
                    altFalsch += Nah.Equals((s.X - (c * weg), s.Y - (n * weg)), (l.X + (MathF.Cos(winkel) * lang), grund + (MathF.Sin(winkel) * lang))) ? 0 : 1;
                }
            }
        }
        Assert.Equal(W.Waffen.Sum(w => w.Winkel.Count) * 72, gezaehlt);
        Assert.True(altFalsch > gezaehlt / 3, $"Gegenprobe: vom festen Drehpunkt aus muessten die Schuesse nach oben daneben beginnen, es sind {altFalsch} von {gezaehlt}");
    }

    /// <summary>
    /// Die Maus trifft genau: die Richtung zu einem Punkt wird vom Drehpunkt aus gerechnet, der zu genau dieser Richtung gehoert. Punkte rundum in
    /// 1 bis 9 m; die Schusslinie geht hoechstens 1 mm am Punkt vorbei. Gegenprobe: vom alten festen Drehpunkt aus verfehlen beide Figuren steile Punkte.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void RichtungZu_SchusslinieTrifftDenPunkt(bool frau, bool kopfueber)
    {
        var l = new Lauf(kopfueber ? Kopf : Leer, W, alleWaffen: true) { WaffeNr = 2, Haltung = Haltung(frau), X = kopfueber ? 12 : 0 };
        Laufen(l, kopfueber ? 2 : 0.2f);
        var (weit, altDaneben) = (0f, 0);
        foreach (var abstand in new[] { 1f, 2.5f, 4, 9 })
        {
            for (var grad = -180; grad < 180; grad += 3)
            {
                var (s, c) = MathF.SinCos(grad * MathF.PI / 180);
                var mitte = kopfueber ? l.Y + l.Hoehe - Lauf.Anschlag : l.Y + Lauf.Anschlag;
                var (x, y) = (l.X + (c * abstand), mitte + (s * abstand));
                var winkel = l.RichtungZu(x, y);
                var (px, py) = l.Drehpunkt(winkel);
                var (rx, ry) = MathF.SinCos(winkel) is var (sn, cs) ? (cs, sn) : default;
                // Abstand des Punkts von der Schusslinie (nur vor dem Drehpunkt)
                var (vx, vy) = (x - px, y - py);
                Assert.True((vx * rx) + (vy * ry) > 0);
                weit = Math.Max(weit, MathF.Abs((vx * ry) - (vy * rx)));
                var alt = MathF.Atan2(y - mitte, x - l.X);
                var (ax, ay) = l.Drehpunkt(alt);
                var (sa, ca) = MathF.SinCos(alt);
                altDaneben += MathF.Abs(((x - ax) * sa) - ((y - ay) * ca)) > 0.05f ? 1 : 0;
            }
        }
        Assert.True(weit < 0.001f, $"Schusslinie {weit * 1000:0.000} mm neben dem Punkt");
        Assert.True(altDaneben > 0, "Gegenprobe: der alte feste Drehpunkt muesste steile Punkte verfehlen");
    }

    private static readonly IEqualityComparer<(float X, float Y)> Nah = EqualityComparer<(float X, float Y)>.Create((a, b) => Math.Abs(a.X - b.X) < 0.002f && Math.Abs(a.Y - b.Y) < 0.002f);
}
