using System.Globalization;
using System.Numerics;
using System.Text;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Weisung GP-72 (Nico 09.12.2026: "alle Wege ueberpruefen, die aneinander gesetzt sind ... am Bahnhof zwei Wege in der Mitte
/// mit einem weissen Strich getrennt, wie so eine Rinne ... vom Steg der Weg, der an die Strasse angrenzt"): Fehlerart
/// "Wege-Stoss". Nach der Schere liegen Gehweg und Pflaster-Wege auf einer Hoehe (eine Bordsteinhoehe ueber dem Boden). Ein
/// Stoss ist jede Stelle, an der eine solche Flaeche an eine andere Weg-Flaeche grenzt: Weg an Weg oder Gehweg (auch ueber
/// die Grenze zweier Stadtteile), Weg an Strasse, Steg an Weg. Fehler an einem Stoss:
/// <list type="bullet">
/// <item>Strich: eine Bordsteinkante steht mitten in der Flaeche (auf beiden Seiten dieselbe Hoehe); sie schien als heller
/// Strich durch die Naht (bis A 1.55.4 an jedem Stoss eines Fusswegs oder Tuerwegs mit dem Gehweg und an jeder
/// Stadtteil-Grenze quer durch einen Gehweg).</item>
/// <item>Spalt: zwischen zwei Weg-Flaechen ein Streifen ohne Weg (Schnee oder Gras dazwischen).</item>
/// <item>Stufe: zwei Weg-Flaechen stossen mit verschiedener Hoehe aneinander (ausser dem Bordstein zur Strasse).</item>
/// <item>Luecke: am Rand eines Wegs zu Schnee, Gras oder Strasse fehlt ein Stueck Bordsteinkante (Loch unter den Weg).</item>
/// <item>Stufe am Laternenfuss (GP-76): der Fuss einer Laterne auf dem Gehweg liegt tiefer als der Gehweg.</item>
/// <item>Loch in der Kante: die Fuge unter einer Naht ragt aus der Bordsteinkante (heller Keil, Fund W1 GP-76).</item>
/// </list>
/// Gegenprobe: mit <see cref="Schere.StossAltFuerProbe"/> (Kanten wie bis A 1.55.4) muss die Zeile Striche zeigen.
/// </summary>
public static class WegeStoss
{
    private const int Z = Netz.Zahlen;

    /// <summary>Abstand der Proben entlang eines Rands.</summary>
    private const float Schritt = 0.05f;

    /// <summary>So weit neben dem Rand wird die Flaeche daneben gesucht (wie die Schere).</summary>
    private const float Blick = Schere.KantenBlick;

    /// <summary>So weit neben dem Rand einer Weg-Flaeche wird nachgesehen, was daneben liegt (Stoss, Strasse, Spalt).</summary>
    private const float Nah = 0.002f;

    /// <summary>So breit darf ein Spalt hoechstens sein, um als Spalt zwischen zwei Wegen zu gelten (sonst zwei getrennte Wege).</summary>
    private const float SpaltBis = 0.12f;

    /// <summary>Abstand der Proben fuer "Luecke" entlang eines Rands (eine Kante muss hoechstens <see cref="Blick"/> daneben stehen).</summary>
    private const float LueckeSchritt = 0.005f;

    /// <summary>So nah am Rand muss die Bordsteinkante stehen (Ecke: die Kante der Nachbarseite zaehlt nicht mit).</summary>
    private const float WandBlick = 0.003f;

    /// <summary>So weit von der Mitte einer Laterne wird ihr Fuss geprueft (Fuss rund 0,07 breit, Mast schmaler).</summary>
    private const float FussProbe = 0.05f;

    /// <summary>Proben, die naeher als das zusammenliegen, sind eine Stelle.</summary>
    private const float StelleRadius = 0.6f;

    private static readonly float Oben = StadtSzene.Hoehe.Boden + Schere.Bordstein;

    /// <summary>Zentimeter je Einheit (Bordstein 0,024 = 12 cm, Schere.Bordstein).</summary>
    private const float ZentimeterJeEinheit = 500f;

    /// <summary>Eine Stelle: Art des Stosses (Weg-Weg, Weg-Strasse, Steg-Weg), Mitte, Fehler (leer = in Ordnung), Ort.</summary>
    public sealed record Stelle(string Art, Vector2 Ort, string Fehler, string Name);

    /// <summary>Pruefzeile (fuer Protokoll und Start-Test) und alle Stellen (fuer die Liste der Meldung).</summary>
    public static (string Zeile, List<Stelle> Stellen) Pruefen(StadtSzene szene, Stadtdaten d)
    {
        var stellen = new List<Stelle>();
        foreach (var art in (int[])[12, 13])
        {
            Fassung(szene, d, art, stellen);
        }
        // beide Fassungen (mit/ohne Kleingruen) zeigen dieselben Wege: jede Stelle nur einmal
        var einmal = new List<Stelle>();
        foreach (var s in stellen.OrderBy(s => s.Fehler.Length == 0))
        {
            if (!einmal.Any(e => e.Art == s.Art && Vector2.Distance(e.Ort, s.Ort) < StelleRadius))
            {
                einmal.Add(s);
            }
        }
        int Zahl(string art) => einmal.Count(s => s.Art == art);
        int Fehler(string f) => einmal.Count(s => s.Fehler.Contains(f, StringComparison.Ordinal));
        var zeile = string.Create(CultureInfo.InvariantCulture,
            $"Stossstellen {einmal.Count} (Weg-Weg {Zahl("Weg-Weg")}, Weg-Strasse {Zahl("Weg-Strasse")}, Steg-Weg {Zahl("Steg-Weg")}, Laternenfuss {Zahl("Laternenfuss")}), mit Strich {Fehler("Strich")}, Spalt {Fehler("Spalt")}, Stufe {Fehler("Stufe")}, Luecke {Fehler("Luecke")}, Loch {Fehler("Loch")}");
        var falsch = einmal.Where(s => s.Fehler.Length > 0).Take(8).ToList();
        return (falsch.Count == 0 ? zeile : zeile + "; Fehler: " + string.Join("; ", falsch.Select(Text)), einmal);
    }

    /// <summary>Eine Stelle als Text (Art, Fehler, Koordinate, naechster Ort).</summary>
    public static string Text(Stelle s) => string.Create(CultureInfo.InvariantCulture,
        $"{s.Art}{(s.Fehler.Length > 0 ? " " + s.Fehler : "")} bei {s.Ort.X:0.00},{s.Ort.Y:0.00} ({s.Name})");

    /// <summary>Alle Stellen als Liste (eine je Zeile).</summary>
    public static string Liste(List<Stelle> stellen)
    {
        var s = new StringBuilder();
        foreach (var x in stellen.OrderBy(x => x.Art, StringComparer.Ordinal).ThenBy(x => x.Ort.X).ThenBy(x => x.Ort.Y))
        {
            s.Append(Text(x)).Append('\n');
        }
        return s.ToString();
    }

    private static void Fassung(StadtSzene szene, Stadtdaten d, int art, List<Stelle> stellen)
    {
        var flaechen = new Flaechen();
        var waende = new List<(Vector2 A, Vector2 B, Vector2 N)>();
        var raender = new List<(Vector2 A, Vector2 B, Vector2 Innen)>();
        var alleWaende = new List<(Vector2 A, Vector2 B)>();
        var fugen = new List<(Vector2 A, Vector2 B, Vector2 C)>();
        foreach (var n in d.Netze.Where(n => n.Art == art))
        {
            var e = n.Ecken;
            var ix = n.Indizes;
            // Kanten der Pflaster-Oberseiten auf Weghoehe: eine Kante, die nur ein Dreieck dieses Netzes hat, ist ein Rand
            var kanten = new Dictionary<(long, long, long, long), (int Zahl, Vector2 A, Vector2 B, Vector2 Innen)>();
            for (var t = 0; t + 2 < ix.Length; t += 3)
            {
                int a = ix[t], b = ix[t + 1], c = ix[t + 2];
                var pa = new Vector3(e[a * Z], e[(a * Z) + 1], e[(a * Z) + 2]);
                var pb = new Vector3(e[b * Z], e[(b * Z) + 1], e[(b * Z) + 2]);
                var pc = new Vector3(e[c * Z], e[(c * Z) + 1], e[(c * Z) + 2]);
                var ny = e[(a * Z) + 4];
                var pflaster = Schere.Pflaster(new Vector3(e[(a * Z) + 6], e[(a * Z) + 7], e[(a * Z) + 8]));
                var ymax = MathF.Max(pa.Y, MathF.Max(pb.Y, pc.Y));
                var ymin = MathF.Min(pa.Y, MathF.Min(pb.Y, pc.Y));
                if (ny > 0.9f)
                {
                    // nur flache Lagen bis zum Uebergang (keine Dinge wie Baenke, Stege, Dachflaechen)
                    if (ymax <= StadtSzene.Hoehe.Uebergang + 0.0005f)
                    {
                        flaechen.Dazu(pa, pb, pc, pflaster, Schere.Wiese(new Vector3(e[(a * Z) + 6], e[(a * Z) + 7], e[(a * Z) + 8])));
                    }
                    if (pflaster && Math.Abs(ymax - (Oben - StadtSzene.Hoehe.Schicht)) < 0.0005f && ymax - ymin < 0.0005f)
                    {
                        fugen.Add((new Vector2(pa.X, pa.Z), new Vector2(pb.X, pb.Z), new Vector2(pc.X, pc.Z)));
                    }
                    if (pflaster && Math.Abs(ymax - Oben) < 0.0005f && ymax - ymin < 0.0005f)
                    {
                        var mitte = new Vector2((pa.X + pb.X + pc.X) / 3f, (pa.Z + pb.Z + pc.Z) / 3f);
                        foreach (var (p, q) in (ReadOnlySpan<(Vector3, Vector3)>)[(pa, pb), (pb, pc), (pc, pa)])
                        {
                            var k = Schluessel(p, q);
                            kanten[k] = kanten.TryGetValue(k, out var v) ? v with { Zahl = v.Zahl + 1 } : (1, new Vector2(p.X, p.Z), new Vector2(q.X, q.Z), mitte);
                        }
                    }
                }
                else if (pflaster && Math.Abs(ny) < 0.05f && ymin < StadtSzene.Hoehe.Boden + 0.0005f && ymax > StadtSzene.Hoehe.Boden + 0.0005f)
                {
                    // jede Bordsteinkante (auch die an der Rampe abgesenkte) deckt fuer 4. den Rand, an dem sie oben steht
                    var hoch = new[] { pa, pb, pc }.Where(p => p.Y > StadtSzene.Hoehe.Boden + 0.0005f).ToArray();
                    if (hoch.Length == 2)
                    {
                        alleWaende.Add((new Vector2(hoch[0].X, hoch[0].Z), new Vector2(hoch[1].X, hoch[1].Z)));
                    }
                }
                if (ny <= 0.9f && pflaster && Math.Abs(ny) < 0.05f && Math.Abs(ymax - Oben) < 0.0005f && ymin < StadtSzene.Hoehe.Boden + 0.0005f)
                {
                    // Bordsteinkante: Oberkante (die beiden oberen Ecken) mit der Normalen nach aussen
                    var oben = new[] { pa, pb, pc }.Where(p => Math.Abs(p.Y - Oben) < 0.0005f).ToArray();
                    if (oben.Length == 2)
                    {
                        waende.Add((new Vector2(oben[0].X, oben[0].Z), new Vector2(oben[1].X, oben[1].Z), Vector2.Normalize(new Vector2(e[(a * Z) + 3], e[(a * Z) + 5]))));
                    }
                }
            }
            raender.AddRange(kanten.Values.Where(v => v.Zahl == 1).Select(v => (v.A, v.B, v.Innen)));
        }
        flaechen.Fertig();
        var proben = new List<(string Art, Vector2 P, string Fehler)>();
        // 1. Strich: Bordsteinkante mit derselben Hoehe auf beiden Seiten
        foreach (var (a, b, n) in waende)
        {
            var laenge = Vector2.Distance(a, b);
            for (var s = 0.5f; s < laenge / Schritt; s += 1f)
            {
                var m = Vector2.Lerp(a, b, s * Schritt / laenge);
                // auf beiden Seiten in zwei Abstaenden Weg auf derselben Hoehe (ein Splitter der Strasse an einer Ecke zaehlt nicht)
                if (flaechen.Eben(m + (n * Blick), Oben) && flaechen.Eben(m + (n * Blick * 2f), Oben)
                    && flaechen.Eben(m - (n * Blick), Oben) && flaechen.Eben(m - (n * Blick * 2f), Oben))
                {
                    proben.Add(("Weg-Weg", m, "Strich"));
                }
            }
        }
        // 2. Raender der Weg-Flaechen: was liegt daneben?
        foreach (var (a, b, innen) in raender)
        {
            var laenge = Vector2.Distance(a, b);
            if (laenge < 1e-4f)
            {
                continue;
            }
            var r = (b - a) / laenge;
            var n = new Vector2(r.Y, -r.X);
            if (Vector2.Dot(n, innen - a) > 0)
            {
                n = -n;
            }
            for (var s = 0.5f; s < laenge / Schritt; s += 1f)
            {
                var m = a + (r * (s * Schritt));
                var neben = m + (n * Nah);
                if (flaechen.Weg(neben) is { } h)
                {
                    proben.Add(Math.Abs(h - Oben) < 0.0015f ? ("Weg-Weg", m, "") : ("Weg-Weg", m, string.Create(CultureInfo.InvariantCulture, $"Stufe {(h - Oben) * ZentimeterJeEinheit:0.0} cm")));
                }
                else if (flaechen.Strasse(neben))
                {
                    proben.Add(("Weg-Strasse", m, ""));
                }
                else if (Spalt(flaechen, m, n) is { } w && Spalt(flaechen, m - (r * Schritt), n) is { } w1 && Spalt(flaechen, m + (r * Schritt), n) is { } w2
                    && Math.Abs(w1 - w) <= (w / 2f) + Nah && Math.Abs(w2 - w) <= (w / 2f) + Nah)
                {
                    // Schnee oder Gras daneben, gleich dahinter wieder ein Weg, und das ein Stueck entlang des Rands gleich breit
                    // (ein Streifen oder ein sehr spitzer Keil wie am Weg vom Steg; eine gewoehnliche Ecke zwischen zwei Wegen
                    // wird schnell breiter und ist kein Spalt)
                    proben.Add(("Weg-Weg", m, string.Create(CultureInfo.InvariantCulture, $"Spalt {w * ZentimeterJeEinheit:0} cm")));
                }
            }
        }
        // 4. Luecke: ein Rand, neben dem tiefer Schnee, Gras oder Strasse liegt, braucht auf ganzer Laenge eine Bordsteinkante
        // (sonst sieht man durch ein Loch unter den Weg; Fund der Bildpruefung GP-72 an einer spitzen Schnee-Ecke)
        var wandZellen = new Dictionary<(int, int), List<int>>();
        for (var i = 0; i < alleWaende.Count; i++)
        {
            var (a, b) = alleWaende[i];
            var min = Vector2.Min(a, b);
            var max = Vector2.Max(a, b);
            for (var x = (int)MathF.Floor(min.X); x <= (int)MathF.Floor(max.X); x++)
            {
                for (var z = (int)MathF.Floor(min.Y); z <= (int)MathF.Floor(max.Y); z++)
                {
                    if (!wandZellen.TryGetValue((x, z), out var l))
                    {
                        wandZellen[(x, z)] = l = [];
                    }
                    l.Add(i);
                }
            }
        }
        foreach (var (a, b, innen) in raender)
        {
            var laenge = Vector2.Distance(a, b);
            if (laenge < 1e-4f)
            {
                continue;
            }
            var r = (b - a) / laenge;
            var n = new Vector2(r.Y, -r.X);
            if (Vector2.Dot(n, innen - a) > 0)
            {
                n = -n;
            }
            // je Probe: liegt daneben nichts auf Weghoehe, muss eine Bordsteinkante hoechstens WandBlick vom Rand stehen; nicht in den
            // Ecken des Rands (dort liegt neben dem Rand schon das, was hinter der Ecke kommt)
            var luecke = 0f;
            Vector2? erste = null;
            for (var t = Nah * 2f; t < laenge - (Nah * 2f); t += LueckeSchritt)
            {
                var m = a + (r * t);
                var offen = flaechen.Weg(m + (n * Nah)) is null && flaechen.Weg(m + (n * Blick)) is null && !flaechen.Eben(m + (n * Nah))
                    && !WandNah(m);
                if (offen)
                {
                    luecke += LueckeSchritt;
                    erste ??= m;
                }
            }
            if (erste is { } e1)
            {
                proben.Add((flaechen.Strasse(e1 + (n * Nah)) ? "Weg-Strasse" : "Weg-Weg", e1, string.Create(CultureInfo.InvariantCulture, $"Luecke {luecke * ZentimeterJeEinheit:0} cm")));
            }
        }
        bool WandNah(Vector2 m)
        {
            if (!wandZellen.TryGetValue(((int)MathF.Floor(m.X), (int)MathF.Floor(m.Y)), out var l))
            {
                return false;
            }
            foreach (var i in l)
            {
                var (wa, wb) = alleWaende[i];
                var w = wb - wa;
                var t = w.LengthSquared() < 1e-12f ? 0f : Math.Clamp(Vector2.Dot(m - wa, w) / w.LengthSquared(), 0f, 1f);
                if (Vector2.Distance(wa + (w * t), m) <= WandBlick)
                {
                    return true;
                }
            }
            return false;
        }
        // 5. Loch in der Kante: eine Fuge (Streifen unter einer Naht) muss ganz unter einer Weg-Flaeche liegen; ragt sie heraus,
        // sieht man sie als hellen Keil in der Bordsteinkante (Fund W1, Weisung GP-76, Kachelgrenze 48.00, 5.00)
        foreach (var (a, b, c) in fugen)
        {
            var mitte = (a + b + c) / 3f;
            foreach (var ecke in (Vector2[])[a, b, c])
            {
                // knapp innerhalb der Ecke (auf der Kante zweier Flaechen ist die Antwort zufaellig)
                var p = Vector2.Lerp(ecke, mitte, 0.02f);
                if (flaechen.Weg(p) is null && !flaechen.Eben(p))
                {
                    proben.Add((flaechen.Strasse(p) ? "Weg-Strasse" : "Weg-Weg", p, "Loch in der Kante"));
                    break;
                }
            }
        }
        // 6. Laternenfuss (GP-76): steht eine Laterne auf dem Gehweg, liegt ihr Fuss buendig auf Weghoehe (bis A 1.56.0 lag jeder
        // Fuss 12 cm tief in einem Loch im Gehweg)
        foreach (var l in szene.Laternen)
        {
            var rund = (Vector2[])[new(FussProbe, 0), new(-FussProbe, 0), new(0, FussProbe), new(0, -FussProbe)];
            if (!((Vector2[])[new(0.15f, 0), new(-0.15f, 0), new(0, 0.15f), new(0, -0.15f)]).Any(v => flaechen.Weg(l.Ort + v) is not null))
            {
                continue;
            }
            var tief = rund.Select(v => flaechen.Hoechste(l.Ort + v)).Where(y => y is not null).Select(y => y!.Value).DefaultIfEmpty(Oben).Min();
            proben.Add(("Laternenfuss", l.Ort, tief < Oben - 0.0015f ? string.Create(CultureInfo.InvariantCulture, $"Stufe {(Oben - tief) * ZentimeterJeEinheit:0.0} cm") : ""));
        }
        // 3. Stege: reicht der Weg bis unter die Bretter?
        foreach (var steg in szene.Stege)
        {
            foreach (var ende in (Vector2[])[steg.Enden.A, steg.Enden.B])
            {
                var raus = Vector2.Normalize(ende - new Vector2(steg.X, steg.Z));
                if (flaechen.Weg(ende + (raus * 0.1f)) is null)
                {
                    continue;
                }
                var unter = flaechen.Weg(ende - (raus * 0.05f));
                proben.Add(("Steg-Weg", ende, unter is null ? "Spalt" : ""));
            }
        }
        // Proben zu Stellen zusammenfassen (je Art; eine Stelle mit Fehler, sobald eine Probe einen hat)
        foreach (var (artText, p, fehler) in proben.OrderBy(p => p.Fehler.Length == 0))
        {
            var i = stellen.FindIndex(s => s.Art == artText && Vector2.Distance(s.Ort, p) < StelleRadius);
            if (i < 0)
            {
                stellen.Add(new Stelle(artText, p, fehler, OrtName(szene, p)));
            }
            else if (fehler.Length > 0 && !stellen[i].Fehler.Contains(fehler.Split(' ')[0], StringComparison.Ordinal))
            {
                stellen[i] = stellen[i] with { Fehler = stellen[i].Fehler.Length == 0 ? fehler : stellen[i].Fehler + ", " + fehler };
            }
        }
    }

    /// <summary>Breite des Streifens ohne Weg neben <paramref name="m"/> (Richtung <paramref name="n"/>) bis zur naechsten Weg- oder
    /// Strassen-Flaeche, hoechstens <see cref="SpaltBis"/>; null: keine (oder gleich daneben schon Weg).</summary>
    private static float? Spalt(Flaechen f, Vector2 m, Vector2 n)
    {
        if (f.Weg(m + (n * Nah)) is not null || f.Strasse(m + (n * Nah)))
        {
            return null;
        }
        for (var w = Nah * 2f; w <= SpaltBis; w += Nah)
        {
            if (f.Weg(m + (n * w)) is not null || f.Strasse(m + (n * w)))
            {
                return w;
            }
        }
        return null;
    }

    private static (long, long, long, long) Schluessel(Vector3 p, Vector3 q)
    {
        long R(float v) => (long)MathF.Round(v * 10000f);
        var (a, b) = ((R(p.X), R(p.Z)), (R(q.X), R(q.Z)));
        return a.CompareTo(b) <= 0 ? (a.Item1, a.Item2, b.Item1, b.Item2) : (b.Item1, b.Item2, a.Item1, a.Item2);
    }

    /// <summary>Name des naechsten Orts (Tuer) mit Abstand.</summary>
    private static string OrtName(StadtSzene szene, Vector2 p)
    {
        var o = szene.Orte.MinBy(o => Vector2.DistanceSquared(new Vector2(o.TuerX, o.TuerZ), p));
        return o is null ? "-" : string.Create(CultureInfo.InvariantCulture, $"{o.Name} {Vector2.Distance(new Vector2(o.TuerX, o.TuerZ), p):0.0} entfernt");
    }

    /// <summary>Oberseiten eines Stadtteil-Netzes zum Nachschlagen: hoechste Pflaster-Flaeche bzw. Strassen-Flaeche am Punkt.</summary>
    private sealed class Flaechen
    {
        private const float Zelle = 1f;
        private readonly List<(Vector2 A, Vector2 B, Vector2 C, Vector2 Min, Vector2 Max, Vector3 Y, bool Pflaster, bool Wiese)> _alle = [];
        private readonly Dictionary<(int, int), List<int>> _zellen = [];

        public void Dazu(Vector3 a, Vector3 b, Vector3 c, bool pflaster, bool wiese = false)
        {
            Vector2 A = new(a.X, a.Z), B = new(b.X, b.Z), C = new(c.X, c.Z);
            if (MathF.Abs(Flaeche(A, B, C)) < 1e-9f)
            {
                return;
            }
            _alle.Add((A, B, C, Vector2.Min(A, Vector2.Min(B, C)), Vector2.Max(A, Vector2.Max(B, C)), new Vector3(a.Y, b.Y, c.Y), pflaster, wiese));
        }

        public void Fertig()
        {
            for (var i = 0; i < _alle.Count; i++)
            {
                var (_, _, _, min, max, _, _, _) = _alle[i];
                for (var x = Zahl(min.X); x <= Zahl(max.X); x++)
                {
                    for (var z = Zahl(min.Y); z <= Zahl(max.Y); z++)
                    {
                        if (!_zellen.TryGetValue((x, z), out var l))
                        {
                            _zellen[(x, z)] = l = [];
                        }
                        l.Add(i);
                    }
                }
            }
        }

        private static int Zahl(float v) => (int)MathF.Floor(v / Zelle);

        private static float Flaeche(Vector2 a, Vector2 b, Vector2 c) => ((b.X - a.X) * (c.Y - a.Y)) - ((c.X - a.X) * (b.Y - a.Y));

        private IEnumerable<(float Y, bool Pflaster, bool Wiese)> An(Vector2 p)
        {
            if (!_zellen.TryGetValue((Zahl(p.X), Zahl(p.Y)), out var l))
            {
                yield break;
            }
            foreach (var i in l)
            {
                var (a, b, c, min, max, y, pflaster, wiese) = _alle[i];
                if (p.X < min.X || p.X > max.X || p.Y < min.Y || p.Y > max.Y)
                {
                    continue;
                }
                float d1 = Flaeche(a, b, p), d2 = Flaeche(b, c, p), d3 = Flaeche(c, a, p);
                if ((d1 >= 0 && d2 >= 0 && d3 >= 0) || (d1 <= 0 && d2 <= 0 && d3 <= 0))
                {
                    // Hoehe am Punkt (schraege Flaechen, z. B. der Weg zum Steg, steigen an)
                    var summe = d1 + d2 + d3;
                    yield return (summe == 0 ? MathF.Max(y.X, MathF.Max(y.Y, y.Z)) : ((y.X * d2) + (y.Y * d3) + (y.Z * d1)) / summe, pflaster, wiese);
                }
            }
        }

        /// <summary>Hoechste Pflaster-Flaeche (Gehweg, Weg) am Punkt, ohne die Fugen darunter; null: keine.</summary>
        public float? Weg(Vector2 p)
        {
            float? beste = null;
            foreach (var (y, pflaster, _) in An(p))
            {
                if (pflaster && y > Oben - StadtSzene.Hoehe.Schicht + 0.0005f && (beste is null || y > beste))
                {
                    beste = y;
                }
            }
            return beste;
        }

        /// <summary>GP-76: hoechste Flaeche am Punkt (auch ohne Pflaster); null: keine.</summary>
        public float? Hoechste(Vector2 p) => An(p).Select(f => (float?)f.Y).DefaultIfEmpty(null).Max();

        /// <summary>GP-76: liegt am Punkt irgendeine Flaeche (auch ohne Pflaster, z. B. ein Laternenfuss) auf Weghoehe?</summary>
        public bool Eben(Vector2 p) => An(p).Any(f => Math.Abs(f.Y - Oben) < 0.0015f);

        /// <summary>Liegt am Punkt Weg auf Hoehe <paramref name="y"/> (und keine Strasse)?</summary>
        public bool Eben(Vector2 p, float y) => Weg(p) is { } h && Math.Abs(h - y) < 0.0015f && !Strasse(p);

        /// <summary>Liegt am Punkt eine Strassen-Flaeche (kein Pflaster, nach der Schere auf dem Boden oder an der Rampe)? A 1.58.3:
        /// Wiese (der Park liegt seit Sammelliste 580 auch auf dem Boden) ist keine Strasse.</summary>
        public bool Strasse(Vector2 p) => An(p).Any(f => !f.Pflaster && !f.Wiese && f.Y > StadtSzene.Hoehe.Boden - 0.0005f && f.Y < StadtSzene.Hoehe.Boden + 0.0005f);
    }
}
