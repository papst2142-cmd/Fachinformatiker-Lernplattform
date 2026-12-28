using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Wo ein Gebaeudemodell in Koerperhoehe wirklich steht, aus dem Modell selbst gemessen (Fund 28.12.2026: der frueher gesperrte Kreis liess
/// ueberstehende Teile frei, Leute liefen durch Kisten, Holzstapel und Dachecken). Ergebnis sind konvexe Umrisse im Gebaeude-Massstab.
/// </summary>
public sealed class AeGrundriss
{
    /// <summary>Hoehenband eines Menschen (m ueber dem Boden) und Weite der Abtastung.</summary>
    public const float Von = 0.35f, Bis = 1.6f, Zelle = 0.2f;

    public Vector2[][] Umrisse { get; }

    /// <summary>Hoechster Punkt des Modells, fuer fliegende Wesen.</summary>
    public float Hoehe { get; }

    public AeGrundriss(params Vector3[][] netze)
    {
        var zellen = new HashSet<Vector2I>();
        foreach (var v in netze)
        {
            zellen.UnionWith(Zellen(v));
            Hoehe = Mathf.Max(Hoehe, v.Max(p => p.Y));
        }
        var l = new List<Vector2[]>();
        while (zellen.Count > 0)
        {
            Teilen(Insel(zellen), l);
        }
        Umrisse = [.. l];
    }

    /// <summary>Alle Bodenzellen, ueber denen das Modell in Koerperhoehe etwas hat (je drei Punkte ein Dreieck).</summary>
    public static HashSet<Vector2I> Zellen(Vector3[] v, float von = Von, float bis = Bis)
    {
        var zellen = new HashSet<Vector2I>();
        for (var d = 0; d + 2 < v.Length; d += 3)
        {
            var (a, b, c) = (v[d], v[d + 1], v[d + 2]);
            var n = Math.Max(1, (int)Mathf.Ceil(Mathf.Max(a.DistanceTo(b), Mathf.Max(b.DistanceTo(c), c.DistanceTo(a))) / (Zelle * 0.5f)));
            for (var i = 0; i <= n; i++)
            {
                for (var j = 0; j <= n - i; j++)
                {
                    var p = a + ((b - a) * i / n) + ((c - a) * j / n);
                    if (p.Y > von && p.Y < bis)
                    {
                        zellen.Add(new Vector2I(Mathf.RoundToInt(p.X / Zelle), Mathf.RoundToInt(p.Z / Zelle)));
                    }
                }
            }
        }
        return zellen;
    }

    /// <summary>Zusammenhaengende Zellen herausnehmen (Luecken bis 0,4 m zaehlen als zusammen, da passt niemand durch).</summary>
    private static List<Vector2I> Insel(HashSet<Vector2I> zellen)
    {
        var l = new List<Vector2I> { zellen.First() };
        zellen.Remove(l[0]);
        for (var i = 0; i < l.Count; i++)
        {
            for (var x = -2; x <= 2; x++)
            {
                for (var y = -2; y <= 2; y++)
                {
                    var q = l[i] + new Vector2I(x, y);
                    if (zellen.Remove(q))
                    {
                        l.Add(q);
                    }
                }
            }
        }
        return l;
    }

    /// <summary>Eine Huelle um die Zellen; umschliesst sie viel leeren Boden (L-Form), wird entlang der laengeren Seite geteilt.</summary>
    private static void Teilen(List<Vector2I> l, List<Vector2[]> ziel)
    {
        var huelle = Huelle(l);
        var (x0, x1, y0, y1) = (l.Min(c => c.X), l.Max(c => c.X), l.Min(c => c.Y), l.Max(c => c.Y));
        // Boden, auf den man von aussen treten kann (mehr als 0,4 m neben allen Zellen), aber die Huelle sperrte
        var nah = new HashSet<Vector2I>(l.SelectMany(c => Enumerable.Range(0, 25).Select(i => c + new Vector2I((i % 5) - 2, (i / 5) - 2))));
        var aussen = new List<Vector2I> { new(x0 - 3, y0 - 3) };
        var gesehen = new HashSet<Vector2I>(aussen);
        var leer = 0;
        for (var i = 0; i < aussen.Count; i++)
        {
            leer += Geometry2D.IsPointInPolygon(new Vector2(aussen[i].X, aussen[i].Y) * Zelle, huelle) ? 1 : 0;
            foreach (var d in new Vector2I[] { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) })
            {
                var q = aussen[i] + d;
                if (q.X >= x0 - 3 && q.X <= x1 + 3 && q.Y >= y0 - 3 && q.Y <= y1 + 3 && !nah.Contains(q) && gesehen.Add(q))
                {
                    aussen.Add(q);
                }
            }
        }
        // unter 0,4 m2 ist egal
        if (leer * Zelle * Zelle > 0.4f && Math.Max(x1 - x0, y1 - y0) > 8)
        {
            var quer = x1 - x0 >= y1 - y0;
            var m = quer ? (x0 + x1) / 2 : (y0 + y1) / 2;
            Teilen(l.FindAll(c => (quer ? c.X : c.Y) <= m), ziel);
            Teilen(l.FindAll(c => (quer ? c.X : c.Y) > m), ziel);
            return;
        }
        ziel.Add(huelle);
    }

    private static Vector2[] Huelle(List<Vector2I> l)
    {
        const float h = Zelle / 2;
        var p = l.SelectMany(c => new[] { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, h), new Vector2(-h, h) }.Select(e => (new Vector2(c.X, c.Y) * Zelle) + e)).ToArray();
        // Godot haengt den ersten Punkt am Ende noch einmal an
        return Geometry2D.ConvexHull(p)[..^1];
    }
}
