using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Patch A 1.49.0 (Nico, Bild-OK Weisung P12-587 Frage 1a, mit P12-588 in A 1.49.0): am Zebrastreifen macht der Weg keinen Haken
/// mehr. Abnahmesatz: "Wo die Abkuerzung frei ist, hat der Weg am Bordstein eines Uebergangs keine spitze Ecke (ueber 90 Grad);
/// die Querung bleibt genau ueber die Mitte, quer zur Strasse (Regel 342), die Zahl der Querstuecke bleibt gleich."
/// Geprueft an Stadt 1 (Fassung 1 und 2) mit denselben Wegen wie der Bild-Entwurf (jeder Ort und 300 feste Zufallspunkte zu jedem
/// Ort). Die Bordstein-Punkte erkennt der Test selbst (Abstand halbe Strassenbreite + Rand quer zur Mitte eines Uebergangs),
/// "Abkuerzung frei" prueft er mit dem Laufraster der Szene. Gegenprobe: ohne Glaetten (<see cref="StadtSzene.HakenAusFuerTests"/>)
/// gibt es solche Ecken. Dass die Figur nie auf die Fahrbahn tritt, pruefen weiter <see cref="SpielQuerenTests"/>.
/// </summary>
[Collection("Haenger")]
public sealed class SpielZebraHakenTests
{
    private sealed record Zaehlung(int Wege, int Spitz, int SpitzFrei, int Querstuecke, double Laenge, List<string> Beispiele);

    private static Zaehlung Zaehlen(StadtSzene sz)
    {
        var rnd = new Random(5);
        var starts = sz.Orte.Select(o => ((double)o.StehX, (double)o.StehZ)).ToList();
        for (var i = 0; i < 300; i++)
        {
            starts.Add((rnd.NextDouble() * sz.Breite, rnd.NextDouble() * sz.Tiefe));
        }
        var halb = (StadtSzene.StrassenBreite / 2) + StadtSzene.QuerRand;
        bool Bordstein(Vector2 p) => sz.Querungen.Any(q => MathF.Abs(Vector2.Dot(p - q.Mitte, q.Richtung)) < 0.01f
            && MathF.Abs(MathF.Abs(Vector2.Dot(p - q.Mitte, q.Quer)) - halb) < 0.01f);
        int wege = 0, spitz = 0, frei = 0, quer = 0;
        double laenge = 0;
        var beispiele = new List<string>();
        foreach (var s0 in starts)
        {
            foreach (var o in sz.Orte)
            {
                var w = sz.LaufWeg(s0, (o.StehX, o.StehZ));
                if (w.Count == 0)
                {
                    continue;
                }
                wege++;
                var p = new List<Vector2> { new((float)s0.Item1, (float)s0.Item2) };
                p.AddRange(w.Select(x => new Vector2((float)x.X, (float)x.Y)));
                for (var k = 1; k < p.Count; k++)
                {
                    laenge += Vector2.Distance(p[k - 1], p[k]);
                }
                for (var k = 1; k + 1 < p.Count; k++)
                {
                    var d1 = p[k] - p[k - 1];
                    var d2 = p[k + 1] - p[k];
                    if (MathF.Abs(d2.Length() - (StadtSzene.StrassenBreite + (2 * StadtSzene.QuerRand))) < 0.01f)
                    {
                        quer++;
                    }
                    if (d1.Length() < 1e-4 || d2.Length() < 1e-4 || Vector2.Dot(d1, d2) >= 0 || !Bordstein(p[k]))
                    {
                        continue;
                    }
                    spitz++;
                    // frei abzukuerzen: der Nachbar auf der Gehweg-Seite (kein Bordstein-Punkt, nicht Start oder Ziel) faellt weg,
                    // die Strecke ab 0,15 neben dem Bordstein bis zum uebernaechsten Punkt ist frei und die Ecke danach nicht spitz
                    foreach (var n in new[] { k + 1, k - 1 })
                    {
                        var weiter = n > k ? n + 1 : n - 1;
                        if (n <= 0 || n >= p.Count - 1 || weiter < 0 || weiter >= p.Count || Bordstein(p[n]))
                        {
                            continue;
                        }
                        var d = p[weiter] - p[k];
                        if (d.Length() < 0.2f)
                        {
                            continue;
                        }
                        var von = p[k] + (Vector2.Normalize(d) * 0.15f);
                        var neu = n > k ? Vector2.Dot(p[k] - p[k - 1], p[weiter] - p[k]) : Vector2.Dot(p[k] - p[weiter], p[k + 1] - p[k]);
                        if (neu >= 0 && sz.Laufraster.StreckeFrei((von.X, von.Y), (p[weiter].X, p[weiter].Y)))
                        {
                            frei++;
                            if (beispiele.Count < 5)
                            {
                                beispiele.Add(string.Create(CultureInfo.InvariantCulture, $"{s0.Item1:F2}/{s0.Item2:F2} -> {o.Id}: Ecke bei {p[k].X:F2}/{p[k].Y:F2}"));
                            }
                            break;
                        }
                    }
                }
            }
        }
        return new Zaehlung(wege, spitz, frei, quer, laenge, beispiele);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Stadt1_KeinHakenAmZebrastreifen_WoAbkuerzungFrei_Gegenprobe(long fassung)
    {
        var sz = SpielMitfahrtTests.StadtNachFassung(fassung).Szene;
        Assert.True(sz.Zebras.Count > 0, "Stadt 1 hat Zebrastreifen");
        var nach = Zaehlen(sz);
        Zaehlung vor;
        StadtSzene.HakenAusFuerTests = true;
        try
        {
            vor = Zaehlen(sz);
        }
        finally
        {
            StadtSzene.HakenAusFuerTests = false;
        }
        var text = string.Create(CultureInfo.InvariantCulture,
            $"vorher {vor.Wege} Wege, {vor.Spitz} spitze Ecken am Bordstein ({vor.SpitzFrei} frei abzukuerzen), {vor.Querstuecke} Querstuecke, Laenge {vor.Laenge:F1}; "
            + $"nachher {nach.Wege} Wege, {nach.Spitz} ({nach.SpitzFrei}), {nach.Querstuecke}, Laenge {nach.Laenge:F1}");
        Assert.True(nach.SpitzFrei == 0, text + "\n" + string.Join("\n", nach.Beispiele));
        Assert.True(vor.SpitzFrei > 100, "Gegenprobe: ohne Glaetten gibt es Haken, die frei abzukuerzen sind; " + text);
        Assert.True(nach.Spitz * 2 < vor.Spitz, "mindestens die Haelfte der spitzen Ecken am Bordstein faellt weg; " + text);
        Assert.Equal(vor.Wege, nach.Wege);
        Assert.Equal(vor.Querstuecke, nach.Querstuecke);
        Assert.True(nach.Laenge <= vor.Laenge, "der Weg wird nur kuerzer; " + text);
    }
}
