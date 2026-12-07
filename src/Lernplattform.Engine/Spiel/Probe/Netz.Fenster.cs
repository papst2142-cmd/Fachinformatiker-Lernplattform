using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.51.0, Fenster b (Nico 03.12.2026 19:24 MEZ, Karte b; Weisung P12-609 Punkt 2, Entwurf Meldung P12-369 Bild
/// <c>00_Vergleich_Fenster_b</c>): an Bank und Amt werden die gelben Lichtflaechen der eigenen Fenster zu normalen Fenstern
/// (Rahmen, Sprossen, Fensterbank, Glas), und nachts leuchten je Haus genau <see cref="LeuchtJeHaus"/> Fenster an beliebiger
/// Seite: nur aussen sichtbare Scheiben (je Richtung die aeusserste Ebene), Unterkante ab <see cref="UnterkanteAb"/> (keine
/// Tuerscheiben), fest gewaehlt nach einem Wert aus ihrer Lage (bei jedem Start gleich, kein Flackern). Keine Dreiecke dazu.
/// Seit Weisung P12-625 an jedem Haus mit eigenen Fenster-Kaesten (<see cref="StadtSzene.HatEigeneFenster"/>), nur auf den eigenen
/// Teilen (Ecken vor <c>eckenBis</c>), nie auf Grafik-Modellen.
/// </summary>
public sealed partial class Netz
{
    /// <summary>Nachts leuchtende Fenster je Haus.</summary>
    public const int LeuchtJeHaus = 2;

    /// <summary>Zusatz im Blau (v) einer Scheibe aus einem tuerkisen Kasten: der Shader zeichnet Glas und Licht tuerkis (Rechenzentrum).</summary>
    public const float TuerkisZusatz = 2f;

    /// <summary>Unterkante eines Fensters (darunter: Tuerscheibe).</summary>
    public const float UnterkanteAb = 0.28f;

    /// <summary>Mitten der nachts leuchtenden Scheiben nach <see cref="FensterBild"/> (Tests, Problembericht).</summary>
    public IReadOnlyList<Vector3> LeuchtFenster { get; private set; } = [];

    /// <summary>Zahl der Scheiben mit Fensterbild nach <see cref="FensterBild"/>.</summary>
    public int FensterScheiben { get; private set; }

    /// <summary>
    /// A 1.54.0 (Weisung H-05, Weg a3): die Scheiben, die nachts leuchten koennen, nach <see cref="FensterBild"/> mit
    /// <c>lichtSpaeter</c> (Reihe in der Liste aller Scheiben, Ort fuer den Wert der Wahl, Mitte, Ecken von bis); das Licht setzt
    /// danach <see cref="FensterLichtSetzen"/> je Haus.
    /// </summary>
    internal IReadOnlyList<FensterKandidat> FensterKandidaten { get; private set; } = [];

    /// <summary>A 1.54.0 (H-05): eine Scheibe, die nachts leuchten kann (<see cref="FensterKandidaten"/>).</summary>
    internal readonly record struct FensterKandidat(int Reihe, Vector3 WertOrt, Vector3 Mitte, int Von, int Bis);

    /// <summary>Wert einer Scheibe fuer die Wahl der leuchtenden (aus dem Ort ihrer ersten Ecke).</summary>
    private static int FensterWert(Vector3 p) =>
        (((int)MathF.Round(p.X * 97) * 73856093) ^ ((int)MathF.Round(p.Y * 97) * 19349663) ^ ((int)MathF.Round(p.Z * 97) * 83492791)) & 0x7fffffff;

    /// <summary>
    /// A 1.54.0 (Weisung H-05, Weg a3): Licht der Fenster nach dem Bau setzen: dieselbe Wahl wie <see cref="FensterBild"/> (je Haus
    /// <see cref="LeuchtJeHaus"/> Scheiben nach dem Wert ihrer Lage in der Welt, <paramref name="versatz"/> = Verschiebung des Netzes
    /// gegen die Welt), die Marke kommt auf das Rot ihrer Ecken. Danach sind keine Kandidaten mehr gemerkt.
    /// </summary>
    internal void FensterLichtSetzen(Vector3 versatz)
    {
        var an = FensterKandidaten.OrderBy(k => FensterWert(k.WertOrt + versatz)).Take(LeuchtJeHaus).OrderBy(k => k.Reihe).ToList();
        var mitten = new List<Vector3>();
        foreach (var k in an)
        {
            for (var e = k.Von; e < k.Bis; e++)
            {
                _ecken[(e * Zahlen) + 6] += Nachtlicht.Marke;
            }
            mitten.Add(k.Mitte + versatz);
        }
        LeuchtFenster = mitten;
        FensterKandidaten = [];
    }

    /// <summary>
    /// Fensterbild auf allen Glas- und Lichtflaechen dieses Netzes (senkrecht): je Scheibe (zusammenhaengende Dreiecke gleicher
    /// Richtung) eigene Ecken mit u (0,02 bis 0,98, +4 wenn sie nachts leuchtet) im Rot und v im Blau, Marke
    /// <see cref="Texturen.Fenster"/>. Die Dreiecke bleiben, nur die Ecken der Scheiben werden eigene; die schmalen Kanten der Lichtkaesten bekommen die Rahmenfarbe.
    /// </summary>
    public void FensterBild(int eckenBis = int.MaxValue) => FensterBild(eckenBis, lichtSpaeter: false, Vector3.Zero);

    /// <summary>
    /// A 1.54.0 (H-05): wie oben; mit <paramref name="lichtSpaeter"/> leuchtet keine Scheibe, die Kandidaten bleiben gemerkt
    /// (<see cref="FensterLichtSetzen"/>). <paramref name="versatz"/>: das Netz liegt um -versatz verschoben (Hauskoordinaten); die Wahl
    /// nimmt die Lage in der Welt.
    /// </summary>
    internal void FensterBild(int eckenBis, bool lichtSpaeter, Vector3 versatz)
    {
        var n = _indizes.Count / 3;
        Vector3 P(uint e) => new(_ecken[(int)e * Zahlen], _ecken[((int)e * Zahlen) + 1], _ecken[((int)e * Zahlen) + 2]);
        Vector3 Nn(uint e) => new(_ecken[((int)e * Zahlen) + 3], _ecken[((int)e * Zahlen) + 4], _ecken[((int)e * Zahlen) + 5]);
        Vector3 F(uint e) => new(_ecken[((int)e * Zahlen) + 6], _ecken[((int)e * Zahlen) + 7], _ecken[((int)e * Zahlen) + 8]);
        var licht = Farbe("#FCE7A6");
        var tuerkis = Farbe("#22D3EE");
        bool Glas(int t)
        {
            var e = _indizes[t * 3];
            if (e >= eckenBis)
            {
                return false;
            }
            if (MathF.Abs(Nn(e).Y) > 0.3f)
            {
                return false;
            }
            var l = Texturen.Lesen(F(e));
            if (l.Schicht == Texturen.Glas)
            {
                return true;
            }
            var g = l.Farbe;
            if (g.X >= 3.5f)
            {
                g -= new Vector3(Nachtlicht.Marke);
            }
            return g.X < 1.5f && (StadtTueren.IstGlas(g) || Vector3.Distance(g, Farbe("#5B6B8C")) < 0.03f
                || Vector3.Distance(g, licht) < 0.03f || Vector3.Distance(g, tuerkis) < 0.03f);
        }
        var glas = Enumerable.Range(0, n).Where(Glas).ToList();
        // Scheiben: zusammenhaengende Glasdreiecke gleicher Richtung (gemeinsame Ecke an derselben Stelle)
        var eltern = glas.ToDictionary(t => t, t => t);
        int Wurzel(int a)
        {
            while (eltern[a] != a)
            {
                eltern[a] = eltern[eltern[a]];
                a = eltern[a];
            }
            return a;
        }
        var ort = new Dictionary<(int, int, int, int), int>();
        foreach (var t in glas)
        {
            var nn = Nn(_indizes[t * 3]);
            var richtung = (int)MathF.Round(MathF.Atan2(nn.X, nn.Z) * 4);
            for (var j = 0; j < 3; j++)
            {
                var p = P(_indizes[(t * 3) + j]);
                var schluessel = ((int)MathF.Round(p.X * 500), (int)MathF.Round(p.Y * 500), (int)MathF.Round(p.Z * 500), richtung);
                if (ort.TryGetValue(schluessel, out var o))
                {
                    eltern[Wurzel(t)] = Wurzel(o);
                }
                else
                {
                    ort[schluessel] = t;
                }
            }
        }
        Vector3 Richtung(IEnumerable<int> s)
        {
            var v = Vector3.Zero;
            foreach (var t in s)
            {
                v += Nn(_indizes[t * 3]);
            }
            return Vector3.Normalize(v with { Y = 0 });
        }
        var scheiben = glas.GroupBy(Wurzel).Where(g =>
        {
            var nr = Richtung(g);
            var hr = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, nr));
            float a0 = float.MaxValue, a1 = float.MinValue, b0 = float.MaxValue, b1 = float.MinValue;
            foreach (var t in g)
            {
                for (var j = 0; j < 3; j++)
                {
                    var p = P(_indizes[(t * 3) + j]);
                    a0 = MathF.Min(a0, Vector3.Dot(p, hr));
                    a1 = MathF.Max(a1, Vector3.Dot(p, hr));
                    b0 = MathF.Min(b0, p.Y);
                    b1 = MathF.Max(b1, p.Y);
                }
            }
            return a1 - a0 >= 0.03f && b1 - b0 >= 0.03f && b0 > 0.06f;
        }).ToList();
        float Unten(IGrouping<int, int> s) => s.Min(t => MathF.Min(P(_indizes[t * 3]).Y, MathF.Min(P(_indizes[(t * 3) + 1]).Y, P(_indizes[(t * 3) + 2]).Y)));
        float Aussen(IGrouping<int, int> s) => Vector3.Dot(P(_indizes[s.First() * 3]), Richtung(s));
        int Seite(IGrouping<int, int> s)
        {
            var r = Richtung(s);
            return (int)MathF.Round(MathF.Atan2(r.X, r.Z) * 2);
        }
        var sichtbar = scheiben.Where(s => Unten(s) >= UnterkanteAb).ToList();
        var aeusserste = sichtbar.GroupBy(Seite).ToDictionary(g => g.Key, g => g.Max(Aussen));
        var kandidaten = sichtbar.Where(s => Aussen(s) > aeusserste[Seite(s)] - 0.05f).ToList();
        int Wert(IGrouping<int, int> s) => FensterWert(P(_indizes[s.First() * 3]) + versatz);
        var leuchten = lichtSpaeter ? [] : kandidaten.OrderBy(Wert).Take(LeuchtJeHaus).Select(s => s.Key).ToHashSet();
        var istKandidat = kandidaten.Select(s => s.Key).ToHashSet();
        var gemerkt = new List<FensterKandidat>();
        var mitten = new List<Vector3>();
        for (var reihe = 0; reihe < scheiben.Count; reihe++)
        {
            var sch = scheiben[reihe];
            var erste = AnzahlEcken;
            var nr = Richtung(sch);
            var h = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, nr));
            float u0 = float.MaxValue, u1 = float.MinValue, v0 = float.MaxValue, v1 = float.MinValue;
            var summe = Vector3.Zero;
            var k = 0;
            foreach (var t in sch)
            {
                for (var j = 0; j < 3; j++)
                {
                    var p = P(_indizes[(t * 3) + j]);
                    u0 = MathF.Min(u0, Vector3.Dot(p, h));
                    u1 = MathF.Max(u1, Vector3.Dot(p, h));
                    v0 = MathF.Min(v0, p.Y);
                    v1 = MathF.Max(v1, p.Y);
                    summe += p;
                    k++;
                }
            }
            float bw = u1 - u0, bh = v1 - v0;
            var an = leuchten.Contains(sch.Key);
            // A 1.51.0 (Fund P12-376): tuerkise Kaesten (Rechenzentrum im Lokschuppen) behalten ihr tuerkises Glas und Licht: v + 2
            var tk = sch.Any(t =>
            {
                var g = Texturen.Lesen(F(_indizes[t * 3])).Farbe;
                return Vector3.Distance(g.X >= 3.5f ? g - new Vector3(Nachtlicht.Marke) : g, tuerkis) < 0.03f;
            }) ? TuerkisZusatz : 0f;
            if (an)
            {
                mitten.Add((summe / k) + versatz);
            }
            foreach (var t in sch)
            {
                for (var j = 0; j < 3; j++)
                {
                    var e = _indizes[(t * 3) + j];
                    var p = P(e);
                    var nn = Nn(e);
                    var u = (Vector3.Dot(p, h) - u0) / bw;
                    var v = (p.Y - v0) / bh;
                    _indizes[(t * 3) + j] = (uint)AnzahlEcken;
                    // A 1.54.0 (H-05): die Marke kommt zuletzt dazu (gleiche Zahl wie nach FensterLichtSetzen)
                    var rot = 0.02f + (0.96f * u);
                    _ecken.AddRange([p.X, p.Y, p.Z, nn.X, nn.Y, nn.Z, an ? rot + Nachtlicht.Marke : rot, 0.5f + Texturen.Marke(Texturen.Fenster), v + tk]);
                }
            }
            if (lichtSpaeter && istKandidat.Contains(sch.Key))
            {
                gemerkt.Add(new FensterKandidat(reihe, P(_indizes[sch.First() * 3]), summe / k, erste, AnzahlEcken));
            }
        }
        // Kanten der Lichtkaesten (oben, unten, schmale Seiten): Rahmenfarbe ohne Leuchten, keine gelbe Flaeche bleibt; seit P12-625
        // auch die Kanten der dunklen und tuerkisen Fensterkaesten (kein einfarbiges Viereck bleibt)
        var dunkel = Farbe("#5B6B8C");
        var rahmen = new Vector3(0.94f, 0.94f, 0.92f);
        // A 1.52.0 (P12-684, Fehlerart w, Lokschuppen der Teststadt): traegt eine Kante des Kastens schon die getoente Wandfarbe der
        // Fassade (Wahl im Werkzeug), zeigt ihre Farbe die Modellfarbe nicht mehr; dann entscheidet die Modellfarbe vor dem Markieren
        // (Baupruefung.Ur, wie die Pruefung w). Nur Farben, keine neuen Ecken. Gegenprobe "P684W"
        var urFarben = !Gegenprobe.Ohne("P684W") && Baupruefung.Ur.TryGetValue(this, out var uf) ? uf : null;
        for (var t = 0; t < n; t++)
        {
            Vector3? urRahmen = null;
            if (urFarben is not null && t < urFarben.Length)
            {
                var u = urFarben[t];
                var mf = Texturen.Lesen(u with { X = Baupruefung.OhneMarken(u.X) }).Farbe;
                urRahmen = Vector3.Distance(mf, licht) < 0.03f || Vector3.Distance(mf, dunkel) < 0.03f || Vector3.Distance(mf, tuerkis) < 0.03f ? mf : null;
            }
            // A 1.52.0 (P12-682 N2): Teile eines an T-Stoessen geteilten eigenen Dreiecks haben neue Ecken hinter eckenBis; das Dreieck
            // gehoert zum eigenen Haus, wenn eine seiner Ecken dazu gehoert (sonst blieb eine Kante des Fensterkastens mit Wandmarke, Fehlerart w)
            var eigen = Gegenprobe.Ohne("P683W") ? -1 : Enumerable.Range(0, 3).Count(j => _indizes[(t * 3) + j] < eckenBis);
            for (var j = 0; j < 3; j++)
            {
                var e = (int)_indizes[(t * 3) + j];
                if (e >= eckenBis && eigen <= 0)
                {
                    continue;
                }
                var g = F((uint)e);
                if (g.X >= 3.5f)
                {
                    g -= new Vector3(Nachtlicht.Marke);
                }
                // A 1.52.0, P12-676 B10: mit v6 tragen die Kanten der Fensterkaesten eine Wandmarke; ohne Marke vergleichen
                // (Rahmenfarbe ohne Textur wie A 1.51.0, Lokschuppen-Tor)
                // seit P12-684: mit getoenter Wandfarbe zaehlt die Modellfarbe vor dem Markieren (urRahmen)
                if (!Gegenprobe.Ohne("w") && g.X < 1.5f && g.Y >= 15.5f)
                {
                    g = urRahmen ?? Texturen.Lesen(g).Farbe;
                }
                if (g.X < 1.5f && (Vector3.Distance(g, licht) < 0.03f || Vector3.Distance(g, dunkel) < 0.03f || Vector3.Distance(g, tuerkis) < 0.03f))
                {
                    _ecken[(e * Zahlen) + 6] = rahmen.X;
                    _ecken[(e * Zahlen) + 7] = rahmen.Y;
                    _ecken[(e * Zahlen) + 8] = rahmen.Z;
                }
            }
        }
        FensterScheiben = scheiben.Count;
        LeuchtFenster = mitten;
        FensterKandidaten = gemerkt;
    }
}
