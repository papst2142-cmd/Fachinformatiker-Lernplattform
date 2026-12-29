using System.Numerics;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung ARK-111 F1/F2: der Held laeuft nicht in Sarg, Regal oder Altar hinein (frueher sperrte ein Kreis, der an den Enden zu klein war), und kein
/// Sarg ragt in eine Mauer oder in ein anderes Ding. Gegenprobe: mit den alten Kreisen schlaegt dieselbe Pruefung an.
/// </summary>
public sealed class ArkadeWachtDingeTests
{
    private static string Datei(string name) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "daten", name));

    private static readonly WachtBausteine Bausteine = WachtBausteine.Lesen(Datei("wacht_bausteine.json"));
    private static readonly float Held = WachtZahlen.Lesen(Datei("wacht_zahlen.json")).Held.Radius;

    /// <summary>Halbe Masse der gezeichneten Koerper (<c>WachtHalle.Ding</c>), Deckel eingerechnet.</summary>
    private static Vector2 Gezeichnet(string teil) => teil switch { "sarg" => new(0.5f, 1), "regal" => new(0.8f, 0.25f), _ => new(0.85f, 0.6f) };

    private static IEnumerable<(string Name, WachtRaum Raum)> Raeume() =>
        from s in Enumerable.Range(1, 4)
        from a in Enumerable.Range(0, 3)
        from n in Enumerable.Range(1, 10)
        from p in WachtGenerator.Dungeon(s, a, n, Bausteine).Raeume
        where p.Dinge.Any(d => d.Art is "sarg" or "regal" or "altar")
        select ($"{s}:{a}:{n} {p.Signatur}", WachtRaum.AusPlan(p, 0));

    private static WachtRaum.Klotz Koerper(WachtRaum.Ding d) => WachtRaum.Klotz.Aus(d with { Halb = [Gezeichnet(d.Teil).X, Gezeichnet(d.Teil).Y] });

    private static IEnumerable<WachtRaum.Ding> Eckige(WachtRaum r) => r.Dinge.Where(d => d.Teil is "sarg" or "regal" or "altar");

    /// <summary>Wie tief der Held (Kreis) an freien Stellen rings um das Ding im gezeichneten Koerper steht.</summary>
    private static float Tiefste(WachtRaum r, WachtRaum.Ding d)
    {
        var (k, tief) = (Koerper(d), 0f);
        for (var x = -2f; x <= 2; x += 0.05f)
        {
            for (var y = -2f; y <= 2; y += 0.05f)
            {
                var p = WachtRaum.Punkt(d.Ort) + new Vector2(x, y);
                if (r.Frei(p, Held)) { tief = MathF.Max(tief, Held - k.Abstand(p)); }
            }
        }
        return tief;
    }

    [Fact]
    public void Held_LaeuftInKeinSargRegalAltar()
    {
        var (dinge, alt) = (0, 0f);
        foreach (var (name, r) in Raeume())
        {
            foreach (var d in Eckige(r))
            {
                dinge++;
                Assert.True(Tiefste(r, d) < 0.001f, $"{name}: Held steckt {Tiefste(r, d):0.00} m in {d.Teil}");
            }
        }
        Assert.True(dinge > 200, dinge.ToString());
        // Gegenprobe: der alte Kreis des Sargs (Radius 0,75) liess den Held weit hinein
        var (probe, sarg) = Raeume().SelectMany(x => Eckige(x.Raum).Where(d => d.Teil == "sarg").Select(d => (x.Raum, d))).First();
        foreach (var w in Enumerable.Range(0, 360))
        {
            var p = WachtRaum.Punkt(sarg.Ort) + (new Vector2(MathF.Cos(w * MathF.PI / 180), MathF.Sin(w * MathF.PI / 180)) * (sarg.Radius + Held));
            alt = MathF.Max(alt, Held - Koerper(sarg).Abstand(p));
        }
        Assert.True(alt > 0.2f, alt.ToString());
        Assert.NotEmpty(probe.Kloetze);
    }

    [Fact]
    public void Sarg_RagtNichtInMauerOderNachbar()
    {
        var saerge = 0;
        foreach (var (name, r) in Raeume())
        {
            var alle = Eckige(r).ToList();
            foreach (var d in alle.Where(d => d.Teil == "sarg"))
            {
                saerge++;
                var k = Koerper(d);
                for (var i = -10; i <= 10; i++)
                {
                    foreach (var p in new[] { k.Ecke(-1, i / 10f), k.Ecke(1, i / 10f), k.Ecke(i / 10f, -1), k.Ecke(i / 10f, 1) })
                    {
                        var innen = Vector2.Lerp(p, k.Mitte, 0.01f);
                        Assert.True(r.Plan!.Innen((int)MathF.Floor(innen.X / WachtPlan.Zelle), (int)MathF.Floor(innen.Y / WachtPlan.Zelle)), $"{name}: Sarg in der Mauer");
                        Assert.True(alle.Where(e => e != d).All(e => Koerper(e).Abstand(innen) > 0), $"{name}: Sarg in einem anderen Ding");
                    }
                }
            }
        }
        Assert.True(saerge > 100, saerge.ToString());
    }

    [Fact]
    public void Klotz_SchiebtUeberallHeraus()
    {
        var r = Raeume().First(x => x.Raum.Kloetze.Count > 0).Raum;
        foreach (var k in r.Kloetze)
        {
            for (var i = 0; i < 400; i++)
            {
                var p = k.Ecke(((i % 20) - 9.7f) / 8, ((i / 20) - 9.7f) / 8);
                Assert.True(k.Abstand(k.Heraus(p, Held)) >= Held - 1e-3f, $"{p}");
            }
        }
    }
}
