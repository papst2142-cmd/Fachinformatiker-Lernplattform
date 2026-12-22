using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle G5a (A 1.50.0): Materialmarken fuer die Texturen (<see cref="Texturen"/>). Nur die Eckfarben aendern sich (Marke auf
/// dem Gruenanteil); Lage, Normalen, Dreiecke und Indizes bleiben gleich.
/// </summary>
public sealed partial class Netz
{
    /// <summary>Hoechster Abstand der Dreiecksfarbe zur Fassadenfarbe, der noch als Fassade zaehlt (Entwurf P12-363).</summary>
    public const float FassadenAbstand = 0.22f;

    /// <summary>Mindestbreite eines Dachdreiecks in beide Richtungen (Simse und schmale Kanten bleiben ohne Bitumen).</summary>
    public const float DachMindestbreite = 0.15f;

    /// <summary>A 1.51.0: Schnee bekommt die Bodenmarke nur bis zu dieser Hoehe ueber dem Boden (Gelaende).</summary>
    public const float SchneeBodenBis = 0.12f;

    /// <summary>Zahl der Ecken mit Materialmarke (fuer Tests und den Problembericht).</summary>
    public int MitMarke
    {
        get
        {
            var n = 0;
            for (var e = 0; e < AnzahlEcken; e++)
            {
                if (_ecken[(e * Zahlen) + 7] >= 15.5f)
                {
                    n++;
                }
            }
            return n;
        }
    }

    /// <summary>
    /// Boden der Stadt: jede nach oben zeigende Ecke, deren Farbe (bis 0,004) in <paramref name="tabelle"/> steht, bekommt die
    /// Marke dieser Textur (Gehweg, Strasse, Gras). Ecken mit Schnee oder Leuchtmarke bleiben ohne Marke.
    /// </summary>
    public void BodenMarkieren(IReadOnlyList<(Vector3 Farbe, int Schicht)> tabelle) => BodenMarkieren(tabelle, []);

    /// <summary>
    /// Wie <see cref="BodenMarkieren(IReadOnlyList{ValueTuple{Vector3, int}})"/>; A 1.51.0 (Jahreszeiten): Ecken mit Schnee
    /// (Marke +2) bekommen die Marke aus <paramref name="schnee"/> (Farbe ohne Schneemarke). Die Uferraender nehmen keine
    /// Sondermarke (Wasser), sie bleiben wie bis A 1.50.0.
    /// </summary>
    public void BodenMarkieren(IReadOnlyList<(Vector3 Farbe, int Schicht)> tabelle, IReadOnlyList<(Vector3 Farbe, int Schicht)> schnee,
        Func<float, float, float>? boden = null)
    {
        var imRand = new bool[AnzahlEcken];
        foreach (var (von, bis) in _raender)
        {
            Array.Fill(imRand, true, von, Math.Min(bis, AnzahlEcken) - von);
        }
        int SchichtVon(int e) => SchichtMit(e, steil: false);
        int SchichtMit(int e, bool steil)
        {
            var i = e * Zahlen;
            float r = _ecken[i + 6], g = _ecken[i + 7];
            var mitSchnee = r >= 1.5f && r < 3.5f && g >= 1.5f && g < 3.5f;
            if ((!steil && _ecken[i + 4] < 0.7f) || ((r >= 1.5f || g >= 1.5f) && !mitSchnee))
            {
                return -1;
            }
            if (mitSchnee && boden is not null && _ecken[i + 1] - boden(_ecken[i], _ecken[i + 2]) > SchneeBodenBis)
            {
                // Schnee auf Stuecken und Teilen ueber dem Boden (Mauern, Haeuschen) bleibt ohne Marke
                return -1;
            }
            var f = new Vector3(r, g, _ecken[i + 8]) - (mitSchnee ? new Vector3(Jahreszeitfarben.SchneeMarke) : Vector3.Zero);
            foreach (var (farbe, schicht) in mitSchnee ? schnee : tabelle)
            {
                if (Vector3.Distance(farbe, f) < 0.004f)
                {
                    return schicht;
                }
            }
            return -1;
        }
        for (var e = 0; e < AnzahlEcken; e++)
        {
            if (!imRand[e] && SchichtVon(e) is >= 0 and var schicht)
            {
                _ecken[(e * Zahlen) + 7] += Texturen.Marke(schicht);
            }
        }
        SteileEckenNachziehen(SchichtMit, imRand);
        if (_raender.Count > 0)
        {
            RaenderMarkieren(e => SchichtVon(e) is var r && r < Texturen.Grenze ? r : -1, imRand);
        }
    }

    /// <summary>
    /// Welle G5b, selbst gefunden (Prototyp-Bilder G5c, Test <c>UferrandTests.JedesDreieck_EineMarke</c>): im Gitter des Gelaendes
    /// teilen sich Dreiecke ihre Ecken; an steilen Stellen (Normale unter 0,7) blieb eine Ecke ohne Marke, ihr Nachbar hatte eine.
    /// Die Marke verlaeuft dann ueber das Dreieck und der Shader zeigt Streifen aus beliebigen Texturen. Jede Ecke ohne Marke in
    /// einem Dreieck mit Marke bekommt darum dieselbe Marke, wenn ihre Farbe zur selben Textur gehoert (auch steil), bis sich
    /// nichts mehr aendert.
    /// </summary>
    private void SteileEckenNachziehen(Func<int, bool, int> schichtMit, bool[] imRand)
    {
        int MarkeVon(int e) => _ecken[(e * Zahlen) + 7] > 15.5f ? (int)MathF.Floor(_ecken[(e * Zahlen) + 7] / 16f) : 0;
        var neu = true;
        while (neu)
        {
            neu = false;
            for (var d = 0; d + 2 < _indizes.Count; d += 3)
            {
                int a = (int)_indizes[d], b = (int)_indizes[d + 1], c = (int)_indizes[d + 2];
                int ma = MarkeVon(a), mb = MarkeVon(b), mc = MarkeVon(c);
                if (ma == mb && mb == mc)
                {
                    continue;
                }
                var ziel = Math.Max(ma, Math.Max(mb, mc));
                foreach (var e in (ReadOnlySpan<int>)[a, b, c])
                {
                    if (MarkeVon(e) == 0 && !imRand[e] && schichtMit(e, true) is >= 0 and var s && s + 1 == ziel)
                    {
                        _ecken[(e * Zahlen) + 7] += Texturen.Marke(s);
                        neu = true;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Welle G5b (Uferrand b, Weisung P12-597): je Dreieck eines Uferrands zwei Marken auf allen drei Ecken: Gruen = Textur
    /// innen (Kies), Blau = Textur aussen (Wiese) + 0,5 + 7 * Anteil aussen (0 innen, 1 aussen; der halbe Abstand zur
    /// Grenze der Marke haelt die Rechnung des Shaders sicher bei der richtigen Textur; der Shader liest den verlaufenden
    /// Anteil und mischt weich). Nur wenn alle drei Ecken eine Textur haben (Schnee, Leuchten: Dreieck ohne Marke, die Farbe
    /// verlaeuft). Ohne Texturen nimmt der Shader Blau = 0,72 * Gruen (Kies und Wiese liegen beide nahe daran).
    /// </summary>
    private void RaenderMarkieren(Func<int, int> schichtVon, bool[] imRand)
    {
        var drin = new HashSet<uint>();
        {
            for (var d = 0; d + 2 < _indizes.Count; d += 3)
            {
                uint a = _indizes[d], b = _indizes[d + 1], c = _indizes[d + 2];
                if (!imRand[a] || drin.Contains(a))
                {
                    continue;
                }
                var ecken = (ReadOnlySpan<uint>)[a, b, c];
                int innen = -1, aussen = -1;
                var gut = true;
                foreach (var e in ecken)
                {
                    var s = schichtVon((int)e);
                    gut &= s >= 0 && (_randAussen.Contains((int)e) ? (aussen < 0 || aussen == s) : (innen < 0 || innen == s));
                    if (_randAussen.Contains((int)e)) { aussen = s; } else { innen = s; }
                }
                foreach (var e in ecken)
                {
                    drin.Add(e);
                }
                if (!gut)
                {
                    continue;
                }
                innen = innen < 0 ? aussen : innen;
                aussen = aussen < 0 ? innen : aussen;
                foreach (var e in ecken)
                {
                    var i = (int)e * Zahlen;
                    _ecken[i + 7] += Texturen.Marke(innen);
                    _ecken[i + 8] = Texturen.Marke(aussen) + (_randAussen.Contains((int)e) ? 7.5f : 0.5f);
                }
            }
        }
    }

    /// <summary>
    /// Ein Haus (Entwurf P12-363, Lehren der Probe): Fassade = groesste Familie der Wandfarben nach Flaeche (Toene bis 0,13
    /// zusammen); jedes Wanddreieck dieser Familie (mittlere Farbe bis <see cref="FassadenAbstand"/>) bekommt
    /// <paramref name="wand"/>. Dach = nach oben zeigende Dreiecke ab 30 % der Haushoehe, mindestens
    /// <see cref="DachMindestbreite"/> breit, bekommen <paramref name="dach"/>. Glas (Leuchtmarke mit Glasfarbe) bekommt
    /// <see cref="Texturen.Glas"/>. Je Dreieck entschieden, alle drei Ecken gleich (sonst mischt der Shader markierte und
    /// unmarkierte Ecken). Rahmen, Tueren, Deko, Pflanzen behalten ihre Farbe. <paramref name="ziegel"/> (Wahl im Werkzeug,
    /// Weisung P12-575): schraege Dachflaechen (Normale nach oben zwischen 0,3 und 0,95) ab 30 % der Haushoehe, gleiche Breite;
    /// -1 = ohne Textur wie bisher. <paramref name="wand"/> -1 = Waende ohne Textur (Wahl „Farbe“).
    /// Welle G5b (Weisung P12-597 Punkt 4): Ecken in <paramref name="ohne"/> (Baeume, Deko, Figuren, Fahrzeuge am Haus,
    /// <see cref="Texturen.OhneTextur"/>) bekommen nie eine Marke und zaehlen nicht zur Fassade (Fund: im Winter bekam ein
    /// Nadelbaum am Haus Dach- und Wandmarken).
    /// </summary>
    /// <remarks>
    /// A 1.51.0 (<see cref="Dachregeln"/>): mit <paramref name="satteldach"/> (Eckbereiche der eigenen Satteldaecher; auch leer)
    /// kommt die Dachart aus der Quelle: eigene Satteldaecher und das Dachmaterial der Modelle bekommen <paramref name="ziegel"/>
    /// (auch fast flache Teile; -1 = Farbe wie bisher), ihre Kanten dann die Ziegelkante; jede andere waagerechte Dachflaeche
    /// ab 30 % der Haushoehe <paramref name="dach"/> (Bitumen), ausser Vordaecher und Bahnsteigdaecher
    /// (<see cref="Dachregeln.IstVordach"/>). Ohne <paramref name="satteldach"/> die Regel nach der Neigung wie in A 1.50.0.
    /// </remarks>
    /// <remarks>
    /// Bildpruefung P12-645 (Gewerbehof Stufe 3): mit <paramref name="fassadeVorgabe"/> gilt diese Fassade statt der eigenen
    /// (<see cref="Fassade"/> des Netzes vor dem Wegfaerben weiterer Tueren), damit die Flaeche einer weggefaerbten Tuer die Wahl nicht kippt.
    /// </remarks>
    /// <remarks>
    /// A 1.56.1 (Weisung GP-74 T1): Ecken in <paramref name="obenWieWand"/> (Tuerplatten) bekommen die Wand-Textur auch auf
    /// waagerechten Flaechen (Oberkante, Stufe), wenn ihre Farbe zur Fassade gehoert; null = wie bisher.
    /// </remarks>
    /// <remarks>Weisung GU-45v: mit <paramref name="waende"/> (je Ecke) steht fest, was Wand ist, sonst entscheidet die Farbe.</remarks>
    public void HausMarkieren(int wand, int dach, int ziegel = -1, IReadOnlyList<(int Von, int Bis)>? ohne = null,
        IReadOnlyList<(int Von, int Bis)>? satteldach = null, Vector3? fassadeVorgabe = null, IReadOnlyList<(int Von, int Bis)>? obenWieWand = null, bool[]? waende = null)
    {
        var n = AnzahlEcken;
        if (n == 0)
        {
            return;
        }
        var gesperrt = Gesperrt(ohne);
        var maxY = float.MinValue;
        for (var e = 0; e < n; e++)
        {
            maxY = gesperrt[e] ? maxY : MathF.Max(maxY, _ecken[(e * Zahlen) + 1]);
        }
        Vector3 P(uint e) => new(_ecken[(int)e * Zahlen], _ecken[((int)e * Zahlen) + 1], _ecken[((int)e * Zahlen) + 2]);
        Vector3 F(int e) => new(_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8]);
        static float Hell(Vector3 f) => (0.2126f * f.X) + (0.7152f * f.Y) + (0.0722f * f.Z);
        var fassade = fassadeVorgabe ?? Fassade(gesperrt);
        var markiert = new bool[n];
        // A 1.56.1 (GP-74 T1): Ecken, deren Flaechen in jeder Richtung als Wand zaehlen (Tuerplatten: auch die Oberseiten)
        var wieWand = new bool[n];
        foreach (var (von, bis) in obenWieWand ?? [])
        {
            Array.Fill(wieWand, true, von, Math.Min(bis, n) - von);
        }
        Vector3 Ohne(int e)
        {
            var f = F(e);
            return markiert[e] ? Texturen.Lesen(f).Farbe : f;
        }
        void Setzen(int e0, int e1, int e2, int schicht)
        {
            foreach (var e in (ReadOnlySpan<int>)[e0, e1, e2])
            {
                if (!markiert[e])
                {
                    _ecken[(e * Zahlen) + 7] += Texturen.Marke(schicht);
                    markiert[e] = true;
                }
            }
        }
        // Weisung P12-1030 Punkt 3: die Wand-Textur gilt je Flaeche (gleiche Ebene, gleiche Farbe), nicht je Dreieck
        var flaeche = wand >= 0 && waende is null && fassade is not null && !WandJeDreieck.Value ? FlaechenFarben(gesperrt) : null;
        for (var d = 0; d + 2 < _indizes.Count; d += 3)
        {
            int e0 = (int)_indizes[d], e1 = (int)_indizes[d + 1], e2 = (int)_indizes[d + 2];
            if ((markiert[e0] && markiert[e1] && markiert[e2]) || gesperrt[e0] || gesperrt[e1] || gesperrt[e2])
            {
                continue;
            }
            var fm = (Ohne(e0) + Ohne(e1) + Ohne(e2)) / 3f;
            var ny = _ecken[(e0 * Zahlen) + 4];
            var fw = flaeche is { } fl && fl[d / 3] is { } ff ? ff : fm;
            if (fm.X >= 3.5f && fm.X < 5.5f)
            {
                if (StadtTueren.IstGlas(fm - new Vector3(Nachtlicht.Marke)))
                {
                    Setzen(e0, e1, e2, Texturen.Glas);
                }
            }
            else if (waende is not null)
            {
                if (waende[e0] && waende[e1] && waende[e2])
                {
                    Setzen(e0, e1, e2, wand);
                }
            }
            else if (wand >= 0 && fassade is { } fa && fm.X < 1.5f && fm.Y < 1.5f && (MathF.Abs(ny) < 0.3f || wieWand[e0]) && Hell(fw) >= 0.1f
                && Vector3.Distance(fw, fa) <= FassadenAbstand)
            {
                Setzen(e0, e1, e2, wand);
            }
        }
        if (dach < 0 && ziegel < 0)
        {
            return;
        }
        if (satteldach is not null)
        {
            DachNachQuelle(dach, ziegel, satteldach, gesperrt, markiert, maxY, Ohne, Setzen);
            // Sammelliste 618: ein heller Rand auf gleicher Hoehe liegt nie auf Bitumen (Fransen am Kaufhaus-Dach)
            DachraenderAusschneiden(dach, gesperrt);
            return;
        }
        for (var d = 0; d + 2 < _indizes.Count; d += 3)
        {
            int e0 = (int)_indizes[d], e1 = (int)_indizes[d + 1], e2 = (int)_indizes[d + 2];
            if ((markiert[e0] && markiert[e1] && markiert[e2]) || gesperrt[e0] || gesperrt[e1] || gesperrt[e2])
            {
                continue;
            }
            var (a, b, c) = (P(_indizes[d]), P(_indizes[d + 1]), P(_indizes[d + 2]));
            var ny = _ecken[(e0 * Zahlen) + 4];
            var schicht = ny > 0.95f ? dach : ny > 0.3f ? ziegel : -1;
            if (schicht < 0 || a.Y < maxY * 0.3f)
            {
                continue;
            }
            var bx = MathF.Max(a.X, MathF.Max(b.X, c.X)) - MathF.Min(a.X, MathF.Min(b.X, c.X));
            var bz = MathF.Max(a.Z, MathF.Max(b.Z, c.Z)) - MathF.Min(a.Z, MathF.Min(b.Z, c.Z));
            var fm = (Ohne(e0) + Ohne(e1) + Ohne(e2)) / 3f;
            if (bx >= DachMindestbreite && bz >= DachMindestbreite && fm.X < 1.5f && fm.Y < 1.5f && Hell(fm) >= 0.1f)
            {
                Setzen(e0, e1, e2, schicht);
            }
        }
    }

    /// <summary>Gegenprobe Weisung P12-1030 Punkt 3: Wand-Textur je Dreieck wie bis S 0.83.0 (nur Tests, je Ablauf).</summary>
    public static bool WandJeDreieckFuerTests { get => WandJeDreieck.Value; set => WandJeDreieck.Value = value; }
    private static readonly AsyncLocal<bool> WandJeDreieck = new();

    /// <summary>Weisung P12-1030 Punkt 3: hoechster Farbabstand zweier Dreiecke derselben Flaeche (Farbverlauf eines Modells: wenige Stufen).</summary>
    public const float FlaecheFarbAbstand = 0.02f;

    /// <summary>
    /// Weisung P12-1030 Punkt 3 (Nico: schraeger Sturz ueber der Tuer von Zuhause): Farbe je Flaeche fuer die Wand-Textur. Eine Flaeche
    /// = Dreiecke, die ueber gemeinsame Kanten verbunden sind, in derselben Ebene liegen (Normalen fast gleich) und fast dieselbe
    /// Farbe haben (bis <see cref="FlaecheFarbAbstand"/>); ihre Farbe = Mittel nach Flaeche. Vorher entschied jedes Dreieck allein:
    /// der dunkle Tuerrahmen von Zuhause lag mit 0,2198 und 0,2214 genau an der Grenze <see cref="FassadenAbstand"/>, ein Dreieck
    /// bekam die Wand-Textur, sein Nachbar nicht, und die gemeinsame Diagonale sah aus wie ein schraeger Sturz. Je Dreieck die
    /// Farbe seiner Flaeche; null = Dreieck allein oder ohne Flaeche (gesperrt, Glas, Marke).
    /// </summary>
    private Vector3?[] FlaechenFarben(bool[] gesperrt)
    {
        var zahl = _indizes.Count / 3;
        var farbe = new Vector3[zahl];
        var gewicht = new float[zahl];
        var mit = new bool[zahl];
        var eltern = new int[zahl];
        Vector3 P(int e) => new(_ecken[e * Zahlen], _ecken[(e * Zahlen) + 1], _ecken[(e * Zahlen) + 2]);
        Vector3 N(int e) => new(_ecken[(e * Zahlen) + 3], _ecken[(e * Zahlen) + 4], _ecken[(e * Zahlen) + 5]);
        Vector3 F(int e) => new(_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8]);
        (long, long, long) K(int e) => ((long)MathF.Round(_ecken[e * Zahlen] * 1e4f), (long)MathF.Round(_ecken[(e * Zahlen) + 1] * 1e4f),
            (long)MathF.Round(_ecken[(e * Zahlen) + 2] * 1e4f));
        int Wurzel(int t)
        {
            while (eltern[t] != t)
            {
                eltern[t] = eltern[eltern[t]];
                t = eltern[t];
            }
            return t;
        }
        // je Kante alle Dreiecke (an einer Ecke des Hauses teilen auch Flaechen anderer Ebenen und Rueckseiten die Kante)
        var kanten = new Dictionary<((long, long, long), (long, long, long)), List<int>>();
        for (var t = 0; t < zahl; t++)
        {
            eltern[t] = t;
            int e0 = (int)_indizes[t * 3], e1 = (int)_indizes[(t * 3) + 1], e2 = (int)_indizes[(t * 3) + 2];
            var f = (F(e0) + F(e1) + F(e2)) / 3f;
            if (gesperrt[e0] || gesperrt[e1] || gesperrt[e2] || f.X >= 1.5f || f.Y >= 1.5f)
            {
                continue;
            }
            (mit[t], farbe[t]) = (true, f);
            gewicht[t] = Vector3.Cross(P(e1) - P(e0), P(e2) - P(e0)).Length() / 2;
            var k = (K(e0), K(e1), K(e2));
            foreach (var (a, b) in (ReadOnlySpan<((long, long, long), (long, long, long))>)[(k.Item1, k.Item2), (k.Item2, k.Item3), (k.Item3, k.Item1)])
            {
                var kante = a.CompareTo(b) <= 0 ? (a, b) : (b, a);
                if (!kanten.TryGetValue(kante, out var liste))
                {
                    kanten[kante] = liste = [];
                }
                foreach (var u in liste)
                {
                    if (Vector3.Dot(N(e0), N((int)_indizes[u * 3])) > 0.999f && Vector3.Distance(f, farbe[u]) <= FlaecheFarbAbstand)
                    {
                        eltern[Wurzel(t)] = Wurzel(u);
                    }
                }
                liste.Add(t);
            }
        }
        var summe = new Dictionary<int, (Vector3 Farbe, float Gewicht, int Zahl)>();
        for (var t = 0; t < zahl; t++)
        {
            if (mit[t])
            {
                var w = Wurzel(t);
                var (sf, sg, sz) = summe.GetValueOrDefault(w);
                summe[w] = (sf + (farbe[t] * gewicht[t]), sg + gewicht[t], sz + 1);
            }
        }
        var ergebnis = new Vector3?[zahl];
        for (var t = 0; t < zahl; t++)
        {
            if (mit[t])
            {
                var (sf, sg, sz) = summe[Wurzel(t)];
                // ein Dreieck allein entscheidet wie bisher (null: Farbe aus HausMarkieren)
                ergebnis[t] = sz == 1 || sg <= 0 ? null : sf / sg;
            }
        }
        return ergebnis;
    }

    /// <summary>
    /// Fassade eines Hausnetzes wie in <see cref="HausMarkieren"/>: groesste Familie der Wandfarben nach Flaeche (auf 1/50 gerundet,
    /// mit allen Farben bis 0,13 daneben), ohne Ecken in <paramref name="ohne"/>; null ohne Wand.
    /// </summary>
    public Vector3? Fassade(IReadOnlyList<(int Von, int Bis)>? ohne) => AnzahlEcken == 0 ? null : Fassade(Gesperrt(ohne));

    private bool[] Gesperrt(IReadOnlyList<(int Von, int Bis)>? ohne)
    {
        var n = AnzahlEcken;
        var gesperrt = new bool[n];
        foreach (var (von, bis) in ohne ?? [])
        {
            for (var e = Math.Max(0, von); e < Math.Min(n, bis); e++)
            {
                gesperrt[e] = true;
            }
        }
        return gesperrt;
    }

    private Vector3? Fassade(bool[] gesperrt)
    {
        Vector3 P(uint e) => new(_ecken[(int)e * Zahlen], _ecken[((int)e * Zahlen) + 1], _ecken[((int)e * Zahlen) + 2]);
        Vector3 F(int e) => new(_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8]);
        static float Hell(Vector3 f) => (0.2126f * f.X) + (0.7152f * f.Y) + (0.0722f * f.Z);
        var histogramm = new Dictionary<Vector3, float>();
        for (var d = 0; d + 2 < _indizes.Count; d += 3)
        {
            var e = (int)_indizes[d];
            var f = F(e);
            if (gesperrt[e] || f.X >= 1.5f || f.Y >= 1.5f || Hell(f) < 0.1f || MathF.Abs(_ecken[(e * Zahlen) + 4]) >= 0.3f)
            {
                continue;
            }
            var flaeche = Vector3.Cross(P(_indizes[d + 1]) - P(_indizes[d]), P(_indizes[d + 2]) - P(_indizes[d])).Length() / 2;
            var q = new Vector3(MathF.Round(f.X * 50) / 50, MathF.Round(f.Y * 50) / 50, MathF.Round(f.Z * 50) / 50);
            histogramm[q] = histogramm.GetValueOrDefault(q) + flaeche;
        }
        return histogramm.Count == 0 ? null
            : histogramm.Keys.OrderByDescending(k => histogramm.Where(h => Vector3.Distance(h.Key, k) <= 0.13f).Sum(h => (double)h.Value))
                .ThenBy(k => k.X).ThenBy(k => k.Y).ThenBy(k => k.Z).First();
    }

    /// <summary>Je Ecke: traegt sie die Textur <paramref name="schicht"/>?</summary>
    public bool[] EckenMit(int schicht) =>
        [.. Enumerable.Range(0, AnzahlEcken).Select(e => _ecken[(e * Zahlen) + 7] is > 15.5f and var g && (int)MathF.Floor(g / 16f) - 1 == schicht)];

    /// <summary>
    /// Weisung GU-45q Punkt 1: Ecken mit der Textur <paramref name="wand"/> tragen dazu <see cref="Texturen.FassadeGewaehlt"/>, der
    /// Shader faerbt die Wandtextur dann mit der Eckfarbe ein. Weisung GU-45v (Nico: dieselbe Farbe ist eine ganze Flaeche ohne
    /// Kante): alle diese Ecken bekommen genau <paramref name="farbe"/>, denn die Modelle bringen je Etage einen eigenen Verlauf von
    /// hell nach dunkel mit. Nach <see cref="HausMarkieren"/>, je Netz nur einmal.
    /// </summary>
    public void FassadeEinfaerben(int wand, Vector3 farbe)
    {
        for (var e = 0; e < AnzahlEcken && wand >= 0; e++)
        {
            var gruen = (e * Zahlen) + 7;
            if (_ecken[gruen] > 15.5f && (int)MathF.Floor(_ecken[gruen] / 16f) - 1 == wand)
            {
                _ecken[gruen - 1] = farbe.X;
                _ecken[gruen] = Texturen.Marke(wand) + Texturen.FassadeGewaehlt + farbe.Y;
                _ecken[gruen + 1] = farbe.Z;
            }
        }
    }

    /// <summary>A 1.51.0: Dachflaechen nach der Quelle (<see cref="Dachregeln"/>), siehe <see cref="HausMarkieren"/>.</summary>
    private void DachNachQuelle(int dach, int ziegel, IReadOnlyList<(int Von, int Bis)> satteldach, bool[] gesperrt, bool[] markiert, float maxY,
        Func<int, Vector3> ohne, Action<int, int, int, int> setzen)
    {
        var n = AnzahlEcken;
        var sattel = new bool[n];
        foreach (var (von, bis) in satteldach)
        {
            for (var e = Math.Max(0, von); e < Math.Min(n, bis); e++)
            {
                sattel[e] = true;
            }
        }
        Vector3 P(uint e) => new(_ecken[(int)e * Zahlen], _ecken[((int)e * Zahlen) + 1], _ecken[((int)e * Zahlen) + 2]);
        static float Hell(Vector3 f) => (0.2126f * f.X) + (0.7152f * f.Y) + (0.0722f * f.Z);
        for (var d = 0; d + 2 < _indizes.Count; d += 3)
        {
            int e0 = (int)_indizes[d], e1 = (int)_indizes[d + 1], e2 = (int)_indizes[d + 2];
            if ((markiert[e0] && markiert[e1] && markiert[e2]) || gesperrt[e0] || gesperrt[e1] || gesperrt[e2])
            {
                continue;
            }
            var (a, b, c) = (P(_indizes[d]), P(_indizes[d + 1]), P(_indizes[d + 2]));
            var ny = _ecken[(e0 * Zahlen) + 4];
            var fm = (ohne(e0) + ohne(e1) + ohne(e2)) / 3f;
            var unten = MathF.Min(a.Y, MathF.Min(b.Y, c.Y));
            var teilSattel = sattel[e0] && sattel[e1] && sattel[e2];
            if (fm.X >= 1.5f && fm.X < 3.5f && fm.Y >= 1.5f && fm.Y < 3.5f && fm.Z >= 1.5f)
            {
                // A 1.51.0 (Weisung P12-610): verschneite Dachflaeche (Winter) = Dach, damit der Schnee die ganze Flaeche deckt;
                // flach und breit wie ein Flachdach: Bitumen, sonst die Dachmarke (Ziegel, wenn an)
                if (ny <= Dachregeln.KanteBis || (!teilSattel && a.Y < maxY * 0.3f))
                {
                    continue;
                }
                var sx = MathF.Max(a.X, MathF.Max(b.X, c.X)) - MathF.Min(a.X, MathF.Min(b.X, c.X));
                var sz = MathF.Max(a.Z, MathF.Max(b.Z, c.Z)) - MathF.Min(a.Z, MathF.Min(b.Z, c.Z));
                var flach = ny > 0.95f && !teilSattel && sx >= DachMindestbreite && sz >= DachMindestbreite;
                setzen(e0, e1, e2, flach && dach >= 0 ? dach : ziegel >= 0 ? ziegel : Texturen.Dach);
                continue;
            }
            if (fm.X >= 1.5f || fm.Y >= 1.5f || Hell(fm) < 0.1f)
            {
                // Leuchten, Glas: keine Dachtextur
                continue;
            }
            var istSattel = teilSattel || Dachregeln.IstModellDach(fm, unten);
            if (istSattel)
            {
                if (ziegel < 0)
                {
                    // A 1.51.0: Ziegel aus (bis Nicos Bild-OK): die Dachflaeche behaelt ihre Farbe und traegt die Dachmarke
                    // (Schnee im Winter auf der ganzen Flaeche); Kanten bleiben ohne Marke
                    if (ny > Dachregeln.KanteBis)
                    {
                        setzen(e0, e1, e2, Texturen.Dach);
                    }
                    continue;
                }
                if (ny <= Dachregeln.KanteBis)
                {
                    foreach (var e in (ReadOnlySpan<int>)[e0, e1, e2])
                    {
                        if (!markiert[e])
                        {
                            _ecken[(e * Zahlen) + 6] = Dachregeln.Kante.X;
                            _ecken[(e * Zahlen) + 7] = Dachregeln.Kante.Y;
                            _ecken[(e * Zahlen) + 8] = Dachregeln.Kante.Z;
                            markiert[e] = true;
                        }
                    }
                    continue;
                }
                setzen(e0, e1, e2, ziegel);
                continue;
            }
            if (dach < 0 || ny <= 0.95f || a.Y < maxY * 0.3f || Dachregeln.IstVordach(fm))
            {
                continue;
            }
            var bx = MathF.Max(a.X, MathF.Max(b.X, c.X)) - MathF.Min(a.X, MathF.Min(b.X, c.X));
            var bz = MathF.Max(a.Z, MathF.Max(b.Z, c.Z)) - MathF.Min(a.Z, MathF.Min(b.Z, c.Z));
            if (bx >= DachMindestbreite && bz >= DachMindestbreite)
            {
                setzen(e0, e1, e2, dach);
            }
        }
    }
}
