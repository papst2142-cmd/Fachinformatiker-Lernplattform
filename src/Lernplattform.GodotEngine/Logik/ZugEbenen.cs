using System.Numerics;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotEngine;

/// <summary>
/// A 1.58.3 (Sammelliste 572, Weisung P12-826 Frage 2 a): Streifen am Zug. Im Zugmodell liegen Flaechen verschiedener Farbe in
/// derselben Ebene uebereinander (P3-09: rund 2 200 Paare je Wagen). Die App zeichnet mit "kleiner oder gleich", dort gewinnt das
/// spaetere Dreieck und das Bild ist ruhig; der Godot-Teil zeigte an Kanten und Diagonalen Streifen (Tiefenkampf). Beim Laden des
/// Zugs nimmt der Godot-Teil darum jedem Dreieck, was ein SPAETERES Dreieck derselben Ebene bedeckt, gleich von welcher Seite (wie die Schere am
/// Boden): danach liegt an jeder Stelle einer Ebene genau ein Dreieck, und zwar das, das die App dort zeigt. Ecken, Normalen und
/// Farben der Reste werden im Ursprungsdreieck eingerechnet (baryzentrisch). Das Netz der App bleibt unveraendert.
/// </summary>
public static class ZugEbenen
{
    private const int Z = Netz.Zahlen;

    /// <summary>Unter dieser Flaeche (Modellraum) zaehlt ein Stueck nicht (Schnittkanten, gemeinsame Kanten).</summary>
    private const float Klein = 1e-9f;

    /// <summary>Faecher-Dreiecke mit doppelter Flaeche bis hierhin (unter einem Tausendstel Millimeter breit) entfallen.</summary>
    private const float Splitter = 1e-6f;

    /// <summary>Netz ohne verdeckte Teile gleicher Ebene (siehe Klasse) und die Zahl der Paare vorher.</summary>
    public static Netz OhneVerdeckte(Netz n, out int paareVorher)
    {
        var e = n.Ecken;
        var ix = n.Indizes;
        var zahl = ix.Count / 3;
        var dreiecke = new Drei[zahl];
        for (var t = 0; t < zahl; t++)
        {
            dreiecke[t] = Drei.Aus(e, ix, t);
        }
        var deckerJe = Decker(dreiecke);
        paareVorher = deckerJe.Sum(d => d.Count);
        var ecken = new List<float>(e.Count);
        var neu = new List<uint>(ix.Count);
        for (var t = 0; t < zahl; t++)
        {
            var d = dreiecke[t];
            if (deckerJe[t].Count == 0)
            {
                Dazu(ecken, neu, e, ix, t, d, [d.P0, d.P1, d.P2]);
                continue;
            }
            // Reste: Dreieck minus jedes spaetere deckende Dreieck (je ein konvexes Vieleck nach dem anderen)
            List<List<Vector2>> reste = [[d.Q0, d.Q1, d.Q2]];
            foreach (var j in deckerJe[t])
            {
                var o = dreiecke[j];
                reste = [.. reste.SelectMany(r => Minus(r, d.Ebene(o.P0), d.Ebene(o.P1), d.Ebene(o.P2)))];
                if (reste.Count == 0)
                {
                    break;
                }
            }
            foreach (var r in reste)
            {
                Dazu(ecken, neu, e, ix, t, d, [.. r.Select(d.Raum)]);
            }
        }
        return Netz.AusFeldern(ecken, neu);
    }

    /// <summary>Zahl der Paare (Dreieck, spaeteres Dreieck derselben Ebene (beide Seiten), das es mit Flaeche ueberdeckt).</summary>
    public static int Paare(Netz n)
    {
        var zahl = n.Indizes.Count / 3;
        var d = new Drei[zahl];
        for (var t = 0; t < zahl; t++)
        {
            d[t] = Drei.Aus(n.Ecken, n.Indizes, t);
        }
        return Decker(d).Sum(l => l.Count);
    }

    /// <summary>Je Dreieck die spaeteren Dreiecke derselben Ebene, die es mit Flaeche ueberdecken.</summary>
    private static List<int>[] Decker(Drei[] d)
    {
        var je = new List<int>[d.Length];
        for (var t = 0; t < d.Length; t++)
        {
            je[t] = [];
        }
        var gruppen = new Dictionary<(int, int, int, int), List<int>>();
        for (var t = 0; t < d.Length; t++)
        {
            if (!d[t].Gueltig)
            {
                continue;
            }
            var k = d[t].Schluessel;
            if (!gruppen.TryGetValue(k, out var l))
            {
                gruppen[k] = l = [];
            }
            l.Add(t);
        }
        foreach (var (k, l) in gruppen)
        {
            // Nachbarn der Rundung (Ebenen an einer Rundungsgrenze) mit pruefen
            var alle = new List<int>(l);
            foreach (var (k2, l2) in gruppen)
            {
                if (k2 != k && Math.Abs(k2.Item1 - k.Item1) <= 1 && Math.Abs(k2.Item2 - k.Item2) <= 1 && Math.Abs(k2.Item3 - k.Item3) <= 1
                    && Math.Abs(k2.Item4 - k.Item4) <= 1)
                {
                    alle.AddRange(l2);
                }
            }
            foreach (var a in l)
            {
                foreach (var b in alle)
                {
                    if (b > a && d[a].GleicheEbene(d[b]) && d[a].KastenUeber(d[b]) && Ueberdeckt(d[a], d[b]))
                    {
                        je[a].Add(b);
                    }
                }
            }
        }
        foreach (var l in je)
        {
            l.Sort();
        }
        return je;
    }

    /// <summary>Ueberdeckt <paramref name="b"/> das Dreieck <paramref name="a"/> mit Flaeche (in der Ebene von a)?</summary>
    private static bool Ueberdeckt(Drei a, Drei b)
    {
        var schnitt = Schnitt([a.Q0, a.Q1, a.Q2], a.Ebene(b.P0), a.Ebene(b.P1), a.Ebene(b.P2));
        return schnitt.Count >= 3 && MathF.Abs(Flaeche(schnitt)) > Klein * 100;
    }

    /// <summary>Teil des konvexen Vielecks innerhalb des Dreiecks (b0, b1, b2).</summary>
    private static List<Vector2> Schnitt(List<Vector2> p, Vector2 b0, Vector2 b1, Vector2 b2)
    {
        var (c0, c1, c2) = Gegen(b0, b1, b2);
        var cur = p;
        foreach (var (s, t) in ((Vector2, Vector2)[])[(c0, c1), (c1, c2), (c2, c0)])
        {
            cur = Teilen(cur, s, t).Innen;
            if (cur.Count < 3)
            {
                return [];
            }
        }
        return cur;
    }

    /// <summary>Konvexes Vieleck minus Dreieck: die konvexen Stuecke ausserhalb (Kante fuer Kante abgeschnitten).</summary>
    private static List<List<Vector2>> Minus(List<Vector2> p, Vector2 b0, Vector2 b1, Vector2 b2)
    {
        var (c0, c1, c2) = Gegen(b0, b1, b2);
        var aus = new List<List<Vector2>>();
        var cur = p;
        foreach (var (s, t) in ((Vector2, Vector2)[])[(c0, c1), (c1, c2), (c2, c0)])
        {
            var (innen, aussen) = Teilen(cur, s, t);
            if (aussen.Count >= 3 && MathF.Abs(Flaeche(aussen)) > Klein)
            {
                aus.Add(aussen);
            }
            cur = innen;
            if (cur.Count < 3 || MathF.Abs(Flaeche(cur)) <= Klein)
            {
                // nichts mehr im Dreieck: der Rest liegt ganz ausserhalb (schon in aus) bzw. war ganz aussen
                return cur.Count < 3 && aus.Count == 0 ? [p] : aus;
            }
        }
        return aus;
    }

    /// <summary>Dreieck gegen den Uhrzeigersinn (Innen links jeder Kante).</summary>
    private static (Vector2, Vector2, Vector2) Gegen(Vector2 a, Vector2 b, Vector2 c) => Kreuz(b - a, c - a) >= 0 ? (a, b, c) : (a, c, b);

    private static float Kreuz(Vector2 a, Vector2 b) => (a.X * b.Y) - (a.Y * b.X);

    /// <summary>Vieleck an der Geraden s->t teilen: links (innen) und rechts (aussen).</summary>
    private static (List<Vector2> Innen, List<Vector2> Aussen) Teilen(List<Vector2> p, Vector2 s, Vector2 t)
    {
        var innen = new List<Vector2>();
        var aussen = new List<Vector2>();
        var r = t - s;
        var laenge = r.Length();
        for (var i = 0; i < p.Count; i++)
        {
            var a = p[i];
            var b = p[(i + 1) % p.Count];
            var da = Kreuz(r, a - s) / laenge;
            var db = Kreuz(r, b - s) / laenge;
            if (da >= -1e-7f)
            {
                innen.Add(a);
            }
            if (da <= 1e-7f)
            {
                aussen.Add(a);
            }
            if ((da > 1e-7f && db < -1e-7f) || (da < -1e-7f && db > 1e-7f))
            {
                var x = a + ((b - a) * (da / (da - db)));
                innen.Add(x);
                aussen.Add(x);
            }
        }
        return (innen, aussen);
    }

    private static float Flaeche(List<Vector2> p)
    {
        var f = 0f;
        for (var i = 0; i < p.Count; i++)
        {
            f += Kreuz(p[i], p[(i + 1) % p.Count]);
        }
        return f / 2f;
    }

    /// <summary>Ein Stueck (Ecken im Raum, konvex, Reihenfolge wie das Vieleck) als Faecher, Werte aus dem Ursprungsdreieck.</summary>
    private static void Dazu(List<float> ecken, List<uint> neu, IReadOnlyList<float> e, IReadOnlyList<uint> ix, int t, Drei d, Vector3[] p)
    {
        if (p.Length < 3)
        {
            return;
        }
        var basis = (uint)(ecken.Count / Z);
        int i0 = (int)ix[t * 3], i1 = (int)ix[(t * 3) + 1], i2 = (int)ix[(t * 3) + 2];
        foreach (var q in p)
        {
            var (w0, w1, w2) = d.Gewichte(q);
            ecken.Add(q.X);
            ecken.Add(q.Y);
            ecken.Add(q.Z);
            for (var k = 3; k < Z; k++)
            {
                ecken.Add((e[(i0 * Z) + k] * w0) + (e[(i1 * Z) + k] * w1) + (e[(i2 * Z) + k] * w2));
            }
        }
        // Umlauf wie das Ursprungsdreieck (Blickseite bleibt), nach der Flaeche des ganzen Vielecks (drei Ecken koennen auf einer
        // Linie liegen); Faecher-Dreiecke ohne Flaeche (Ecken auf einer Linie) entfallen
        var summe = Vector3.Zero;
        for (var k = 1; k + 1 < p.Length; k++)
        {
            summe += Vector3.Cross(p[k] - p[0], p[k + 1] - p[0]);
        }
        var gleich = Vector3.Dot(summe, d.N) >= 0;
        for (var k = 1; k + 1 < p.Length; k++)
        {
            if (Vector3.Cross(p[k] - p[0], p[k + 1] - p[0]).Length() <= Splitter)
            {
                continue;
            }
            if (gleich)
            {
                neu.AddRange([basis, basis + (uint)k, basis + (uint)k + 1]);
            }
            else
            {
                neu.AddRange([basis, basis + (uint)k + 1, basis + (uint)k]);
            }
        }
    }

    /// <summary>Ein Dreieck mit Ebene (Normale, Abstand), Achsen der Ebene und Kasten.</summary>
    private readonly record struct Drei(Vector3 P0, Vector3 P1, Vector3 P2, Vector3 N, float D, Vector3 U, Vector3 V, Vector3 Min, Vector3 Max, bool Gueltig)
    {
        public static Drei Aus(IReadOnlyList<float> e, IReadOnlyList<uint> ix, int t)
        {
            Vector3 P(int i) => new(e[(int)ix[(t * 3) + i] * Z], e[((int)ix[(t * 3) + i] * Z) + 1], e[((int)ix[(t * 3) + i] * Z) + 2]);
            Vector3 p0 = P(0), p1 = P(1), p2 = P(2);
            var kreuz = Vector3.Cross(p1 - p0, p2 - p0);
            var laenge = kreuz.Length();
            if (laenge < 1e-12f)
            {
                return new Drei(p0, p1, p2, Vector3.UnitY, 0, Vector3.UnitX, Vector3.UnitZ, Vector3.Min(p0, Vector3.Min(p1, p2)), Vector3.Max(p0, Vector3.Max(p1, p2)), false);
            }
            var n = kreuz / laenge;
            var u = Vector3.Normalize(p1 - p0);
            var v = Vector3.Cross(n, u);
            return new Drei(p0, p1, p2, n, Vector3.Dot(n, p0), u, v, Vector3.Min(p0, Vector3.Min(p1, p2)), Vector3.Max(p0, Vector3.Max(p1, p2)), true);
        }

        /// <summary>Gerundete Ebene ohne Blickseite: Normale so gedreht, dass ihr erster deutlicher Anteil positiv ist.</summary>
        public (int, int, int, int) Schluessel
        {
            get
            {
                var s = N.X > 1e-3f || (N.X >= -1e-3f && (N.Y > 1e-3f || (N.Y >= -1e-3f && N.Z > 0))) ? 1f : -1f;
                return ((int)MathF.Round(N.X * s * 200), (int)MathF.Round(N.Y * s * 200), (int)MathF.Round(N.Z * s * 200), (int)MathF.Round(D * s * 2000));
            }
        }

        /// <summary>Gleiche Ebene, gleich von welcher Seite (das Spiel zeichnet beide Seiten: cull_disabled wie die App).</summary>
        public bool GleicheEbene(Drei o) => MathF.Abs(Vector3.Dot(N, o.N)) > 0.99995f && MathF.Abs(Vector3.Dot(N, o.P0) - D) < 2e-5f
            && MathF.Abs(Vector3.Dot(N, o.P1) - D) < 2e-5f && MathF.Abs(Vector3.Dot(N, o.P2) - D) < 2e-5f;

        public bool KastenUeber(Drei o) => Min.X <= o.Max.X + 1e-6f && o.Min.X <= Max.X + 1e-6f && Min.Y <= o.Max.Y + 1e-6f && o.Min.Y <= Max.Y + 1e-6f
            && Min.Z <= o.Max.Z + 1e-6f && o.Min.Z <= Max.Z + 1e-6f;

        public Vector2 Ebene(Vector3 p) => new(Vector3.Dot(p - P0, U), Vector3.Dot(p - P0, V));

        public Vector3 Raum(Vector2 q) => P0 + (U * q.X) + (V * q.Y);

        public Vector2 Q0 => Ebene(P0);

        public Vector2 Q1 => Ebene(P1);

        public Vector2 Q2 => Ebene(P2);

        public (float, float, float) Gewichte(Vector3 p)
        {
            Vector2 a = Q0, b = Q1, c = Q2, q = Ebene(p);
            var f = Kreuz(b - a, c - a);
            var w1 = Kreuz(q - a, c - a) / f;
            var w2 = Kreuz(b - a, q - a) / f;
            return (1 - w1 - w2, w1, w2);
        }
    }
}
