using Lernplattform.GodotSpiel.Arkade.Jumprun;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-119/120: die Frau senkt die Waffe beim steilen Zielen (sanft von 45 bis 85 Grad um bis zu 0,34 m), damit ihr linker Unterarm nicht vor dem
/// Gesicht liegt. Regeln und Bild rechnen mit derselben Formel; der Schuss kommt weiter aus der Muendung und trifft den Mauspunkt. ARK-133 F2: der Mann
/// senkt nach derselben Regel um bis zu 0,26 m.
/// </summary>
public sealed class ArkadeNeustartSenkenTests
{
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

    [Fact]
    public void Gesenkt_SanftZwischen45Und85Grad_BeideFiguren()
    {
        Assert.Equal(0.34f, Lauf.SenkungFrau);
        Assert.Equal(0.26f, Lauf.SenkungMann);
        Gesenkt_Sanft(Lauf.SenkungFrau);
        Gesenkt_Sanft(Lauf.SenkungMann);
    }

    private static void Gesenkt_Sanft(float senkung)
    {
        var vorher = 0f;
        for (var g = -180f; g <= 180; g += 0.5f)
        {
            var t = Lauf.Gesenkt(senkung, g * MathF.PI / 180);
            Assert.Equal(0, Lauf.Gesenkt(0, g * MathF.PI / 180));
            if (g <= 45)
            {
                Assert.Equal(0, t);
            }
            else if (g >= 85)
            {
                Assert.Equal(senkung, t, 0.0001f);
            }
            else
            {
                // steigt stetig und ohne Sprung (hoechstens 1 cm je halbes Grad)
                Assert.True(t >= vorher && t - vorher < 0.01f, $"{g} Grad: {t} nach {vorher}");
            }
            vorher = g > 0 ? t : 0;
        }
    }

    /// <summary>
    /// Jeder Schuss jeder Waffe in jeder Richtung, Mann und Frau, aufrecht und kopfueber: er beginnt genau an der Muendung, die Muendung liegt
    /// <see cref="Werte"/>-Laenge vor dem Drehpunkt, und der Drehpunkt liegt bei der Frau um <see cref="Lauf.Gesenkt"/> tiefer (zu den Fuessen hin).
    /// Gegenprobe: mit dem alten festen Drehpunkt fallen beide Figuren beim steilen Zielen durch.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Schuss_AusDerMuendung_DrehpunktJeFigur(bool frau, bool kopfueber)
    {
        var (gezaehlt, gesenkt, altFalsch) = (0, 0, 0);
        for (var waffe = 0; waffe < W.Waffen.Count; waffe++)
        {
            for (var grad = -180; grad < 180; grad += 5)
            {
                var l = new Lauf(kopfueber ? Kopf : Leer, W, alleWaffen: true) { WaffeNr = waffe, Senkung = frau ? Lauf.SenkungFrau : Lauf.SenkungMann, X = kopfueber ? 12 : 0 };
                Laufen(l, kopfueber ? 2 : 0.2f);
                Assert.Equal(kopfueber, l.Kopfueber);
                var ziel = grad * MathF.PI / 180;
                l.Schritt(new(0, false, false, true, false, false, ziel));
                var winkel = l.Zielwinkel();
                var tiefer = Lauf.Gesenkt(frau ? Lauf.SenkungFrau : Lauf.SenkungMann, KoerperGrad(l, winkel) * MathF.PI / 180);
                var grund = kopfueber ? l.Y + l.Hoehe - Lauf.Anschlag : l.Y + Lauf.Anschlag;
                var (px, py) = l.Drehpunkt(winkel);
                Assert.Equal((l.X, grund + (kopfueber ? tiefer : -tiefer)), (px, py), Nah);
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
                gesenkt += tiefer > 0.001f ? 1 : 0;
            }
        }
        Assert.Equal(W.Waffen.Sum(w => w.Winkel.Count) * 72, gezaehlt);
        // je Waffe die Richtungen ueber 45 Grad vom Koerper aus, nach vorn und hinten: 50 bis 130 Grad = 17 Richtungen im 5-Grad-Raster
        Assert.Equal(W.Waffen.Count * 17, gesenkt);
        Assert.Equal(W.Waffen.Sum(w => w.Winkel.Count) * 17, altFalsch);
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
        var l = new Lauf(kopfueber ? Kopf : Leer, W, alleWaffen: true) { WaffeNr = 2, Senkung = frau ? Lauf.SenkungFrau : Lauf.SenkungMann, X = kopfueber ? 12 : 0 };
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
