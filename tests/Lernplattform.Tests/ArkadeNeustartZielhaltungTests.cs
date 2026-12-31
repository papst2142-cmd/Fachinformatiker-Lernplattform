using Lernplattform.GodotSpiel.Arkade.Jumprun;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-134: die Waffe liegt an der Schulter, der Oberkoerper lehnt sich beim steilen Zielen mit, der Drehpunkt wandert. Regeln und Bild rechnen mit
/// derselben <see cref="Zielhaltung"/>; der Schuss kommt aus der Muendung und trifft den Mauspunkt. Eine Regel fuer Mann und Frau.
/// </summary>
public sealed class ArkadeNeustartZielhaltungTests
{
    /// <summary>Rueckengelenke, gemessen an den beiden Figuren der Stadt (Meter), und Platz der Waffe aus der Tabelle (ARK-145).</summary>
    private static Zielhaltung Haltung(bool frau, bool anzug, int waffe, bool starr = false)
    {
        var w = Waffenhaltung.Fuer(frau, anzug, waffe);
        return frau
            ? new((-0.06f, 0.932f), (-0.06f, 1.034f), (-0.053f, 1.151f), starr, w.Anschlag, w.Vorn, W.Waffen[waffe].Kolben, w.SinktHoch, w.ZurueckTief, w.VorHoch, w.Spaet)
            : new((-0.067f, 1.02f), (-0.07f, 1.129f), (-0.071f, 1.264f), starr, w.Anschlag, w.Vorn, W.Waffen[waffe].Kolben, w.SinktHoch, w.ZurueckTief, w.VorHoch, w.Spaet);
    }

    /// <summary>Haltung dieser Figur fuer alle Waffen, wie das Spiel sie an die Regeln gibt.</summary>
    private static Zielhaltung[] Haltungen(bool frau, bool anzug) => [.. Enumerable.Range(0, W.Waffen.Count).Select(w => Haltung(frau, anzug, w))];

    /// <summary>Mann und Frau, mit und ohne Anzug, jede Waffe.</summary>
    public static TheoryData<bool, bool, int> Alle()
    {
        var d = new TheoryData<bool, bool, int>();
        for (var i = 0; i < 4 * W.Waffen.Count; i++)
        {
            d.Add((i & 1) > 0, (i & 2) > 0, i / 4);
        }
        return d;
    }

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
    /// Geradeaus liegt der Drehpunkt an dem Platz aus der Tabelle (ARK-145). Nach oben geht der Oberkoerper zurueck, stetig und ohne
    /// Sprung (hoechstens 1 cm je halbes Grad), und die Schulter bleibt am Koerper. Gegenprobe: starr bewegt sich nichts.
    /// </summary>
    [Theory]
    [MemberData(nameof(Alle))]
    public void Drehpunkt_WandertSanftMitDerSchulter(bool frau, bool anzug, int waffe)
    {
        var h = Haltung(frau, anzug, waffe);
        var w = Waffenhaltung.Fuer(frau, anzug, waffe);
        var platz = (w.Vorn, w.Anschlag);
        var (x, y) = h.Drehpunkt(0);
        Assert.Equal(platz, (x, y), Nah);
        var (davor, lehnte) = (h.Drehpunkt(-MathF.PI), h.Lehnen(-MathF.PI));
        for (var g = -180f; g <= 180; g += 0.5f)
        {
            var bogen = g * MathF.PI / 180;
            var (px, py) = h.Drehpunkt(bogen);
            Assert.True(MathF.Abs(px - davor.X) < 0.01f && MathF.Abs(py - davor.Y) < 0.01f, $"{g} Grad: Sprung von {davor} nach {(px, py)}");
            Assert.True(h.Lehnen(bogen) >= lehnte - 0.0001f, $"{g} Grad: lehnt sich wieder vor");
            Assert.Equal(platz, Haltung(frau, anzug, waffe, starr: true).Drehpunkt(bogen), Nah);
            (davor, lehnte) = ((px, py), h.Lehnen(bogen));
        }
        Assert.Equal(Zielhaltung.Hoch, Grad(h.Lehnen(MathF.PI / 2)), 0.01f);
        // so weit geht der Kolben an der Schulter mit zurueck; senkrecht liegt der Lauf dazu um den Kolben weiter hinten (ARK-148)
        // was die Figur ihn dort eigens nach vorn nimmt (VorHoch), gehoert nicht zum Zuruecklehnen
        // die Grenzen gelten fuer den Anschlag der Regeln (1,32 m): bei derselben Neigung geht ein hoeherer Anschlag (ARK-150: Augenhoehe) im selben Verhaeltnis weiter zurueck, ein tieferer weniger
        Assert.InRange((h.Drehpunkt(MathF.PI / 2).X + W.Waffen[waffe].Kolben - w.Vorn - w.VorHoch) * Lauf.Anschlag / w.Anschlag, -0.35f, -0.15f);
        // nach unten lehnt sich der Oberkoerper nicht weiter vor; die Waffe kommt entlang ihres Laufs zurueck, ab 50 Grad nach unten um 8 cm (ARK-143):
        // sonst reichte der linke Arm nicht an den Vorderschaft und ginge durch den Bauch. Quer zum Lauf verschiebt sie sich nur ab 50 Grad, bis sie ueber den Fuessen liegt (ARK-145)
        for (var g = -90; g <= 0; g += 5)
        {
            var (s, c) = MathF.SinCos(g * MathF.PI / 180);
            var (px, py) = h.Drehpunkt(g * MathF.PI / 180);
            var zurueck = w.ZurueckTief * Math.Min(1, -g / 50f);
            // der Lauf dreht sich um den Kolben, der unter ihm liegt (ARK-148): bei der Schrotflinte 10 cm, sonst auf seiner Linie
            var kolben = W.Waffen[waffe].Kolben;
            var (vor, tiefer) = (-kolben * s, kolben * (1 - c));
            // quer zum Lauf nur ab 50 Grad, und nur zurueck bis ueber die Fuesse
            var ueber = g < -50 ? Math.Max(0, w.Vorn - (kolben / s)) : 0;
            var fuesse = ueber * Math.Clamp((-g - 50) / 30f, 0, 1);
            fuesse = g is > -80 and < -50 ? w.Vorn + vor - (zurueck * c) - px : fuesse;
            Assert.InRange(fuesse, -0.0001f, ueber + 0.0001f);
            Assert.Equal((w.Vorn + vor - fuesse - (zurueck * c), w.Anschlag - tiefer - (zurueck * s)), (px, py), Nah);
        }
    }

    /// <summary>
    /// Jeder Schuss jeder Waffe in jeder Richtung, Mann und Frau, aufrecht und kopfueber: er beginnt genau an der Muendung, die Muendung liegt
    /// <see cref="Werte"/>-Laenge vor dem Drehpunkt, und der Drehpunkt liegt an der Schulter der <see cref="Zielhaltung"/>.
    /// Gegenprobe: mit dem alten festen Drehpunkt fallen beide Figuren beim steilen Zielen durch.
    /// </summary>
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    [InlineData(false, false, true)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void Schuss_AusDerMuendung_DrehpunktJeFigur(bool frau, bool kopfueber, bool anzug)
    {
        var (gezaehlt, altFalsch) = (0, 0);
        for (var waffe = 0; waffe < W.Waffen.Count; waffe++)
        {
            for (var grad = -180; grad < 180; grad += 5)
            {
                var l = new Lauf(kopfueber ? Kopf : Leer, W, alleWaffen: true) { WaffeNr = waffe, Haltung = Haltungen(frau, anzug), X = kopfueber ? 12 : 0 };
                Laufen(l, kopfueber ? 2 : 0.2f);
                Assert.Equal(kopfueber, l.Kopfueber);
                var ziel = grad * MathF.PI / 180;
                l.Schritt(new(0, false, false, true, false, false, ziel));
                var winkel = l.Zielwinkel();
                var (vorn, hoch) = Haltung(frau, anzug, waffe).Drehpunkt(KoerperGrad(l, winkel) * MathF.PI / 180);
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
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    [InlineData(false, false, true)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void RichtungZu_SchusslinieTrifftDenPunkt(bool frau, bool kopfueber, bool anzug)
    {
        var l = new Lauf(kopfueber ? Kopf : Leer, W, alleWaffen: true) { WaffeNr = 2, Haltung = Haltungen(frau, anzug), X = kopfueber ? 12 : 0 };
        Laufen(l, kopfueber ? 2 : 0.2f);
        var (weit, altDaneben) = (0f, 0);
        foreach (var (waffe, abstand) in from w in Enumerable.Range(0, W.Waffen.Count) from a in new[] { 1f, 2.5f, 4, 9 } select (w, a))
        {
            l.WaffeNr = waffe;
            // rund um die Senkrechte ganz fein: dort wechselt die Figur die Seite, und schmale Luecken fielen in groben Schritten nicht auf
            foreach (var grad in Enumerable.Range(-60, 120).Select(g => g * 3f).Concat(Enumerable.Range(-800, 1600).Select(g => 90 + (g / 50f))).Concat(Enumerable.Range(-800, 1600).Select(g => -90 + (g / 50f))))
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

    /// <summary>
    /// Weisung ARK-145: beide Ellenbogen werden nach unten gezogen (hoechstens 56 Grad zur Seite, nie nach oben), und die Waffe wandert neben dem Koerper ohne Sprung (hoechstens 1 cm
    /// je halbes Grad, auch der Oberkoerper wendet sich stetig). Die Maße an der gezeichneten Figur prueft die Probe des Spiels (ELLENBOGEN, SCHAFT).
    /// </summary>
    [Theory]
    [MemberData(nameof(Alle))]
    public void Waffenhaltung_EllenbogenUnten_OhneSprung(bool frau, bool anzug, int waffe)
    {
        var w = Waffenhaltung.Fuer(frau, anzug, waffe);
        Assert.True(MathF.Abs(w.Rechts.Aussen) < 1.5f && MathF.Abs(w.Links.Aussen) < 1.5f, "Ellenbogen zeigt zur Seite");
        var (neben, gedreht) = (w.Neben(-MathF.PI / 2), w.Gedreht(-MathF.PI / 2));
        for (var g = -90f; g <= 90; g += 0.5f)
        {
            var bogen = g * MathF.PI / 180;
            Assert.True(MathF.Abs(w.Neben(bogen) - neben) < 0.01f && MathF.Abs(w.Gedreht(bogen) - gedreht) < 0.02f, $"{g} Grad: Sprung");
            (neben, gedreht) = (w.Neben(bogen), w.Gedreht(bogen));
        }
        Assert.Equal(w.Seite, w.Neben(0), 0.0001f);
    }

    private static readonly IEqualityComparer<(float X, float Y)> Nah = EqualityComparer<(float X, float Y)>.Create((a, b) => Math.Abs(a.X - b.X) < 0.002f && Math.Abs(a.Y - b.Y) < 0.002f);
}
