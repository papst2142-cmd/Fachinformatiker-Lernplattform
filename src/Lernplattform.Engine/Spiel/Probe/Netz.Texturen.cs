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
    public void HausMarkieren(int wand, int dach, int ziegel = -1, IReadOnlyList<(int Von, int Bis)>? ohne = null,
        IReadOnlyList<(int Von, int Bis)>? satteldach = null, Vector3? fassadeVorgabe = null)
    {
        // P12-680: Modellfarbe je Dreieck vor dem Markieren fuer die Baupruefung (Art k: eine Flaeche des Modells, ein Aussehen)
        Baupruefung.UrMerken(this);
        SommerfarbenVergessen();
        var entscheid = new Dictionary<(int, int, int), int>();
        var urFarben = new Vector3[AnzahlEcken];
        for (var e = 0; e < urFarben.Length; e++)
        {
            urFarben[e] = new Vector3(_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8]);
        }
        Fassadenregeln.Haken = (a, b, c, s) => entscheid[(a, b, c)] = s;
        try
        {
            HausMarkierenKern(wand, dach, ziegel, ohne, satteldach, fassadeVorgabe);
        }
        finally
        {
            Fassadenregeln.Haken = null;
        }
        if (!Gegenprobe.Ohne("z")) { Entmischen(entscheid, Gesperrt(ohne), urFarben, dach); }
        // P12-680: erst jede Flaeche des Modells mit einem Aussehen, dann die Deckel je ganzer Flaeche (Fehlerarten k und p)
        var mitK = !Gegenprobe.Ohne("k") && !Gegenprobe.Ohne("P680K");
        if (mitK) { EineFlaecheEinAussehen(); }
        if (mitK && !Gegenprobe.Ohne("P680V")) { GetoenteFlaechenGlatt(); }
        if (!Gegenprobe.Ohne("p")) { if (mitK) { DeckelJeFlaeche(); } else { PlattenDeckel(urFarben); } }
        if (mitK && !Gegenprobe.Ohne("P682J")) { RaenderEigeneFarbe(); }
        if (mitK && !Gegenprobe.Ohne("P682Z")) { DeckungenAngleichen(); }
        // P12-682 N4: Deckel noch einmal, nachdem Raender und Deckungen ihr Aussehen bekommen haben (Leisten am Kaufhaus-Fenstersturz)
        if (mitK && !Gegenprobe.Ohne("p") && !Gegenprobe.Ohne("P682L")) { DeckelJeFlaeche(); }
        // P12-682 F-G1 b: Rahmen um Scheiben glatt in ihrer Modellfarbe (Fehlerart q)
        if (mitK && !Gegenprobe.Ohne("P682Q")) { RahmenGlatt(); }
        // P12-682 N4 (Loft rechts unten): schmale Sockelstufen im Aussehen der Wand wie ihre Vorderseite beleuchten (Fehlerart s)
        if (mitK && !Gegenprobe.Ohne("P682S")) { SockelStufenGlaetten(); }
    }

    private void HausMarkierenKern(int wand, int dach, int ziegel, IReadOnlyList<(int Von, int Bis)>? ohne,
        IReadOnlyList<(int Von, int Bis)>? satteldach, Vector3? fassadeVorgabe)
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
        Vector3 Ohne(int e)
        {
            var f = F(e);
            return markiert[e] ? Texturen.Lesen(f).Farbe : f;
        }
        void Setzen(int e0, int e1, int e2, int schicht)
        {
            // Entwurf P12-665 Fund 2: Pflanzen (gruen) werden nie Wand
            if (!Gegenprobe.Ohne("P665G") && schicht >= 0 && schicht < Texturen.Gepackt.Count && Texturen.Gepackt[schicht].Art == "wand"
                && (Fassadenregeln.Gruen((Ohne(e0) + Ohne(e1) + Ohne(e2)) / 3f)
                    // P12-673 Fund 6: Glas wird nie Wand, ausser es ist die Wandfarbe des Hauses selbst (hellblaue Huette Birkenhain)
                    || (Fassadenregeln.Glas((Ohne(e0) + Ohne(e1) + Ohne(e2)) / 3f) && (fassade is not { } fz || Vector3.Distance((Ohne(e0) + Ohne(e1) + Ohne(e2)) / 3f, fz) > 0.05f))))
            {
                return;
            }
            Fassadenregeln.Haken?.Invoke(e0, e1, e2, schicht);
            foreach (var e in (ReadOnlySpan<int>)[e0, e1, e2])
            {
                if (!markiert[e])
                {
                    _ecken[(e * Zahlen) + 7] += Texturen.Marke(schicht);
                    markiert[e] = true;
                }
            }
        }
        for (var d = 0; d + 2 < _indizes.Count; d += 3)
        {
            int e0 = (int)_indizes[d], e1 = (int)_indizes[d + 1], e2 = (int)_indizes[d + 2];
            if ((markiert[e0] && markiert[e1] && markiert[e2]) || gesperrt[e0] || gesperrt[e1] || gesperrt[e2])
            {
                continue;
            }
            var fm = (Ohne(e0) + Ohne(e1) + Ohne(e2)) / 3f;
            if (fm.X >= 3.5f && fm.X < 5.5f)
            {
                if (StadtTueren.IstGlas(fm - new Vector3(Nachtlicht.Marke)))
                {
                    Setzen(e0, e1, e2, Texturen.Glas);
                }
            }
            // Wandregel bis A 1.51.0 (nur Gegenprobe "v6" bzw. BisA151 fuer die festen Werte): Fassadenfarbe des Hauses wird Wand
            else if (Gegenprobe.Ohne("v6") && wand >= 0 && fassade is { } fa && fm.X < 1.5f && fm.Y < 1.5f && MathF.Abs(_ecken[(e0 * Zahlen) + 4]) < 0.3f
                && Hell(fm) >= 0.1f && Vector3.Distance(fm, fa) <= FassadenAbstand)
            {
                Setzen(e0, e1, e2, wand);
            }
        }
        if (wand >= 0 && !Gegenprobe.Ohne("v6"))
        {
            V6Waende(wand, gesperrt, markiert, Ohne, Setzen, fassade);
        }
        if (dach < 0 && ziegel < 0)
        {
            return;
        }
        if (satteldach is not null)
        {
            DachNachQuelle(dach, ziegel, satteldach, gesperrt, markiert, maxY, Ohne, Setzen);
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

    /// <summary>
    /// Fassade eines Hausnetzes wie in <see cref="HausMarkieren"/>: groesste Familie der Wandfarben nach Flaeche (auf 1/50 gerundet,
    /// mit allen Farben bis 0,13 daneben), ohne Ecken in <paramref name="ohne"/>; null ohne Wand.
    /// </summary>
    /// <summary>
    /// Entwurf P12-666/667 (schiefe Rahmen): jedes Dreieck bekommt GENAU eine Marke. Bis heute liegt die Marke an der Ecke; teilen
    /// sich ein Wand-Dreieck und ein Rahmen-Dreieck Ecken, faerbt der Shader das Rahmen-Dreieck halb (Keil). Jetzt: (1) zusammen-
    /// haengende Flaechen gleicher Richtung und Farbe entscheiden gemeinsam (schmale Leisten unter 0,06 mit gemischter Wahl: keine
    /// Marke = Rahmen bleibt Rahmen, sonst die Wahl der groesseren Flaeche); (2) Ecken mit zwei Wahlen werden verdoppelt (keine
    /// zusaetzlichen Dreiecke).
    /// </summary>
    private void Entmischen(Dictionary<(int, int, int), int> entscheid, bool[] gesperrt, Vector3[] urFarben, int dach)
    {
        var n = AnzahlEcken;
        var dn = _indizes.Count / 3;
        // A 1.52.0 (Hausbau schneller): Hilfsfelder aus dem gemeinsamen Vorrat (gleiche Rechnung, geleert wie neu)
        using var leihe = new Leihe();
        Vector3 P(int e) => new(_ecken[e * Zahlen], _ecken[(e * Zahlen) + 1], _ecken[(e * Zahlen) + 2]);
        Vector3 N(int e) => new(_ecken[(e * Zahlen) + 3], _ecken[(e * Zahlen) + 4], _ecken[(e * Zahlen) + 5]);
        var marke = leihe.Neu<int>(n);
        var basis = leihe.Neu<Vector3>(n);
        for (var e = 0; e < n; e++)
        {
            var (sch, f) = Texturen.Lesen(new Vector3(_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8]));
            marke[e] = sch;
            basis[e] = f;
        }
        var wahl = leihe.Neu<int>(dn);
        // Farbe je Dreiecksecke (P12-673 Fund 8): eine Aenderung faerbt nur das Dreieck, nie eine geteilte Ecke des Nachbarn
        var fe = leihe.Neu<Vector3>(dn * 3);
        for (var i = 0; i < dn * 3; i++) { fe[i] = basis[_indizes[i]]; }
        var offen = leihe.Neu<bool>(dn);
        for (var d = 0; d < dn; d++)
        {
            int e0 = (int)_indizes[d * 3], e1 = (int)_indizes[(d * 3) + 1], e2 = (int)_indizes[(d * 3) + 2];
            // P12-673 Fund 8: eine Entscheidung zaehlt nur, wenn mindestens eine Ecke ihre Marke traegt (sonst hat das Modell sie heute
            // nicht gezeigt: Seiten der Dachkaesten)
            if (entscheid.TryGetValue((e0, e1, e2), out var s) && (Gegenprobe.Ohne("g") || marke[e0] == s || marke[e1] == s || marke[e2] == s))
            {
                wahl[d] = s;
            }
            else if (marke[e0] == marke[e1] && marke[e1] == marke[e2])
            {
                wahl[d] = marke[e0];
            }
            else
            {
                wahl[d] = -1;
                offen[d] = true;
            }
        }
        // P12-673 Fund 8: Ecke mit einer anderen Marke als ihr Dreieck (Kante zwischen Dach und Aufbau) behaelt die Modellfarbe,
        // nicht die umgefaerbte Farbe der fremden Marke
        if (!Gegenprobe.Ohne("f"))
        {
            for (var i = 0; i < dn * 3; i++)
            {
                var e = (int)_indizes[i];
                if (marke[e] != wahl[i / 3]) { fe[i] = Texturen.Lesen(urFarben[e]).Farbe; }
            }
        }
        // Flaechen: Dreiecke mit gemeinsamer Ecke, gleicher Normale und fast gleicher Farbe
        var eltern = leihe.Neu<int>(dn);
        for (var i = 0; i < dn; i++)
        {
            eltern[i] = i;
        }
        int Wurzel(int x) { while (eltern[x] != x) { eltern[x] = eltern[eltern[x]]; x = eltern[x]; } return x; }
        // Ecken nach Lage (die Flaechen haben eigene Ecken je Dreieck): gleiche Stelle auf 1 mm = gemeinsame Ecke
        var jeEcke = new Dictionary<(int, int, int), List<int>>();
        for (var d = 0; d < dn; d++)
        {
            for (var k = 0; k < 3; k++)
            {
                var e = (int)_indizes[(d * 3) + k];
                if (gesperrt[e] || (e >= StossEcken.Von && e < StossEcken.Bis)) { continue; }
                var p = P(e);
                var schl = ((int)MathF.Round(p.X * 1000f), (int)MathF.Round(p.Y * 1000f), (int)MathF.Round(p.Z * 1000f));
                (jeEcke.TryGetValue(schl, out var l) ? l : jeEcke[schl] = []).Add(d);
            }
        }
        // zwei Dreiecke, die zusammen genau ein Rechteck fuellen (gemeinsame Kante = Diagonale): eine Flaeche des Modells (Scheibe,
        // Leiste), auch wenn die Eckfarben sie verschieden faerben (Fund Filiale: Scheibe halb Wand, halb dunkel)
        // A 1.52.0 (Hausbau schneller, Thread B): Rechteckpaar haengt nur an Lage und Normale (aendern sich hier nie): je Paar einmal
        // rechnen, ohne Listen (gleiche Rechnung in gleicher Reihenfolge); alter Weg mit Baupruefung.SucheAltFuerTests
        var paare = new Dictionary<long, bool>();
        bool Rechteckpaar(int a, int b)
        {
            if (Baupruefung.SucheAltFuerTests)
            {
                return RechteckpaarAlt(a, b);
            }
            var schl = ((long)a * dn) + b;
            if (!paare.TryGetValue(schl, out var ja))
            {
                paare[schl] = ja = RechteckpaarOhneListen(a, b);
            }
            return ja;
        }
        bool RechteckpaarOhneListen(int a, int b)
        {
            Span<Vector3> pa = [P((int)_indizes[a * 3]), P((int)_indizes[(a * 3) + 1]), P((int)_indizes[(a * 3) + 2])];
            Span<Vector3> pb = [P((int)_indizes[b * 3]), P((int)_indizes[(b * 3) + 1]), P((int)_indizes[(b * 3) + 2])];
            Span<Vector3> gemeinsam = stackalloc Vector3[3];
            var g = 0;
            foreach (var x in pa)
            {
                foreach (var y in pb)
                {
                    if (Vector3.DistanceSquared(x, y) < 1e-6f)
                    {
                        gemeinsam[g++] = x;
                        break;
                    }
                }
            }
            if (g != 2)
            {
                return false;
            }
            Span<Vector3> alle = stackalloc Vector3[6];
            var z = 0;
            foreach (var x in pa)
            {
                alle[z++] = x;
            }
            foreach (var y in pb)
            {
                if (!(Vector3.DistanceSquared(gemeinsam[0], y) < 1e-6f || Vector3.DistanceSquared(gemeinsam[1], y) < 1e-6f))
                {
                    alle[z++] = y;
                }
            }
            if (z != 4)
            {
                return false;
            }
            var nrm = Vector3.Normalize(N((int)_indizes[a * 3]));
            var ax = Vector3.Normalize(MathF.Abs(nrm.Y) < 0.9f ? Vector3.Cross(nrm, Vector3.UnitY) : Vector3.Cross(nrm, Vector3.UnitX));
            var ay = Vector3.Cross(nrm, ax);
            // wie Enumerable.Min/Max: der erste Wert, dann nur echt kleiner/groesser
            float x1 = Vector3.Dot(alle[0], ax), x2 = x1, y1 = Vector3.Dot(alle[0], ay), y2 = y1;
            for (var i = 1; i < 4; i++)
            {
                var (vx, vy) = (Vector3.Dot(alle[i], ax), Vector3.Dot(alle[i], ay));
                if (vx < x1) { x1 = vx; }
                if (vx > x2) { x2 = vx; }
                if (vy < y1) { y1 = vy; }
                if (vy > y2) { y2 = vy; }
            }
            var fa = Vector3.Cross(pa[1] - pa[0], pa[2] - pa[0]).Length() / 2;
            var fb = Vector3.Cross(pb[1] - pb[0], pb[2] - pb[0]).Length() / 2;
            var kasten = (x2 - x1) * (y2 - y1);
            return kasten > 1e-6f && MathF.Abs(kasten - fa - fb) < 0.02f * kasten
                && MathF.Abs(MathF.Abs(Vector3.Dot(gemeinsam[0], ax) - Vector3.Dot(gemeinsam[1], ax)) - (x2 - x1)) < 1e-3f
                && MathF.Abs(MathF.Abs(Vector3.Dot(gemeinsam[0], ay) - Vector3.Dot(gemeinsam[1], ay)) - (y2 - y1)) < 1e-3f;
        }
        bool RechteckpaarAlt(int a, int b)
        {
            var pa = new[] { P((int)_indizes[a * 3]), P((int)_indizes[(a * 3) + 1]), P((int)_indizes[(a * 3) + 2]) };
            var pb = new[] { P((int)_indizes[b * 3]), P((int)_indizes[(b * 3) + 1]), P((int)_indizes[(b * 3) + 2]) };
            var gemeinsam = pa.Where(x => pb.Any(y => Vector3.DistanceSquared(x, y) < 1e-6f)).ToList();
            if (gemeinsam.Count != 2)
            {
                return false;
            }
            var alle = pa.Concat(pb.Where(y => !gemeinsam.Any(x => Vector3.DistanceSquared(x, y) < 1e-6f))).ToList();
            if (alle.Count != 4)
            {
                return false;
            }
            var nrm = Vector3.Normalize(N((int)_indizes[a * 3]));
            var ax = Vector3.Normalize(MathF.Abs(nrm.Y) < 0.9f ? Vector3.Cross(nrm, Vector3.UnitY) : Vector3.Cross(nrm, Vector3.UnitX));
            var ay = Vector3.Cross(nrm, ax);
            float X(Vector3 v) => Vector3.Dot(v, ax);
            float Y(Vector3 v) => Vector3.Dot(v, ay);
            var (x1, x2, y1, y2) = (alle.Min(X), alle.Max(X), alle.Min(Y), alle.Max(Y));
            float F(Vector3[] p) => Vector3.Cross(p[1] - p[0], p[2] - p[0]).Length() / 2;
            var kasten = (x2 - x1) * (y2 - y1);
            return kasten > 1e-6f && MathF.Abs(kasten - F(pa) - F(pb)) < 0.02f * kasten
                && MathF.Abs(MathF.Abs(X(gemeinsam[0]) - X(gemeinsam[1])) - (x2 - x1)) < 1e-3f
                && MathF.Abs(MathF.Abs(Y(gemeinsam[0]) - Y(gemeinsam[1])) - (y2 - y1)) < 1e-3f;
        }
        Vector3 Mittel(int d) => (urFarben[_indizes[d * 3]] + urFarben[_indizes[(d * 3) + 1]] + urFarben[_indizes[(d * 3) + 2]]) / 3f;
        var schnell = !Baupruefung.SucheAltFuerTests;
        Vector3 Nach(int d) => (fe[d * 3] + fe[(d * 3) + 1] + fe[(d * 3) + 2]) / 3f;
        foreach (var l in jeEcke.Values)
        {
            for (var i = 1; i < l.Count; i++)
            for (var j = 0; j < i; j++)
            {
                var (a, b) = (l[j], l[i]);
                // A 1.52.0 (Hausbau schneller): schon in derselben Flaeche, dann aendert die Pruefung nichts (nur die Einteilung zaehlt,
                // nicht welche Wurzel sie traegt); alter Weg mit Baupruefung.SucheAltFuerTests
                if (schnell && Wurzel(a) == Wurzel(b))
                {
                    continue;
                }
                if (Vector3.Dot(N((int)_indizes[a * 3]), N((int)_indizes[b * 3])) > 0.99f
                    && (Vector3.Distance(Mittel(a), Mittel(b)) < 0.03f || (MathF.Abs(N((int)_indizes[a * 3]).Y) < 0.3f && Rechteckpaar(a, b))))
                {
                    eltern[Wurzel(a)] = Wurzel(b);
                }
            }
        }
        // gemischt: verschiedene Marke oder (Entwurf v6 toent um) verschiedene Farbe nach dem Markieren
        // Zustand = Marke und sichtbare Farbe nach dem Markieren (nicht die Verschiebung: gleiche Endfarbe aus verschiedenen Eckfarben ist nicht gemischt)
        (int, int, int, int) Zustand(int d) { var f = Nach(d); return (wahl[d], (int)MathF.Round(f.X * 20), (int)MathF.Round(f.Y * 20), (int)MathF.Round(f.Z * 20)); }
        var gruppen = Enumerable.Range(0, dn).GroupBy(Wurzel).Where(g => g.Select(Zustand).Distinct().Count() > 1).ToList();
        // Kanten nach Lage: Nachbarflaechen ueber eine gemeinsame Kante (P12-673 Fund 1: Kasten vor der Wand, seine Seiten ohne Marke)
        (int, int, int) Schl(Vector3 p) => ((int)MathF.Round(p.X * 1000f), (int)MathF.Round(p.Y * 1000f), (int)MathF.Round(p.Z * 1000f));
        // A 1.52.0 (Hausbau schneller, gleiches Ergebnis): Kanten erst, wenn eine gemischte Flaeche oder ein Keil sie braucht
        // (alter Weg mit Baupruefung.SucheAltFuerTests: immer)
        Dictionary<((int, int, int), (int, int, int)), List<int>>? jeKanteFertig = null;
        Dictionary<((int, int, int), (int, int, int)), List<int>> JeKante()
        {
            if (jeKanteFertig is null)
            {
                jeKanteFertig = [];
                for (var d = 0; d < dn; d++)
                {
                    for (var k = 0; k < 3; k++)
                    {
                        var (a, b) = (Schl(P((int)_indizes[(d * 3) + k])), Schl(P((int)_indizes[(d * 3) + ((k + 1) % 3)])));
                        var key = a.CompareTo(b) < 0 ? (a, b) : (b, a);
                        (jeKanteFertig.TryGetValue(key, out var kl) ? kl : jeKanteFertig[key] = []).Add(d);
                    }
                }
            }
            return jeKanteFertig;
        }
        if (!schnell)
        {
            _ = JeKante();
        }
        bool Wandartig(int sch) => sch >= 0 && sch < Texturen.Gepackt.Count && Texturen.Gepackt[sch].Art == "wand";
        float Flaeche(int d) { var (p0, p1, p2) = (P((int)_indizes[d * 3]), P((int)_indizes[(d * 3) + 1]), P((int)_indizes[(d * 3) + 2])); return Vector3.Cross(p1 - p0, p2 - p0).Length() / 2; }
        var geaendert = 0;
        foreach (var g in Gegenprobe.Ohne("G") ? [] : gruppen)
        {
            var nrm = N((int)_indizes[g.First() * 3]);
            var ax = Vector3.Normalize(MathF.Abs(nrm.Y) < 0.9f ? Vector3.Cross(nrm, Vector3.UnitY) : Vector3.Cross(nrm, Vector3.UnitX));
            var ay = Vector3.Cross(nrm, ax);
            float x1 = float.MaxValue, x2 = float.MinValue, y1 = float.MaxValue, y2 = float.MinValue;
            var flaeche = new Dictionary<(int, int, int, int), float>();
            foreach (var d in g)
            {
                var (p0, p1, p2) = (P((int)_indizes[d * 3]), P((int)_indizes[(d * 3) + 1]), P((int)_indizes[(d * 3) + 2]));
                foreach (var p in (ReadOnlySpan<Vector3>)[p0, p1, p2])
                {
                    x1 = MathF.Min(x1, Vector3.Dot(p, ax)); x2 = MathF.Max(x2, Vector3.Dot(p, ax));
                    y1 = MathF.Min(y1, Vector3.Dot(p, ay)); y2 = MathF.Max(y2, Vector3.Dot(p, ay));
                }
                flaeche[Zustand(d)] = flaeche.GetValueOrDefault(Zustand(d)) + (Vector3.Cross(p1 - p0, p2 - p0).Length() / 2);
            }
            var summe = flaeche.Values.Sum();
            // Leiste (schmaler als 0,06): keine Marke, Farbe des Modells (Rahmen bleibt Rahmen); sonst gewinnt der Zustand mit der
            // groessten Flaeche, eine Textur schon ab 25 % (Wand bleibt Wand)
            var leiste = false;
            // Textur gewinnt ab 25 % der Flaeche; unter den Texturzustaenden der, dessen Farbe der Modellfarbe der Flaeche am naechsten
            // liegt (Rahmen bleibt dunkel, Wand bleibt Wand), sonst der Zustand mit der groessten Flaeche
            var urMittel = g.Aggregate(Vector3.Zero, (a, d) => a + Mittel(d)) / g.Count();
            var markiert = flaeche.Where(f => f.Key.Item1 >= 0).ToList();
            var siegZustand = markiert.Sum(f => f.Value) >= 0.25f * summe && markiert.Count > 0
                ? markiert.MinBy(f => Vector3.Distance(Nach(g.First(d => Zustand(d) == f.Key)), urMittel)).Key
                : flaeche.MaxBy(f => f.Value).Key;
            // senkrechte Flaeche zwischen Wand und ohne Marke: die anschliessenden Seitenflaechen gleicher Farbe entscheiden mit
            // (Kasten, Rahmen, Band: Seiten ohne Marke -> ohne Marke; Wandecke: Nachbarwand -> Wand)
            if (!Gegenprobe.Ohne("n") && MathF.Abs(nrm.Y) < 0.3f && flaeche.Keys.All(z => z.Item1 < 0 || Wandartig(z.Item1)))
            {
                var inG = g.ToHashSet();
                var nachbar = new Dictionary<int, float>();
                foreach (var d in g)
                {
                    for (var k = 0; k < 3; k++)
                    {
                        var (a, b) = (Schl(P((int)_indizes[(d * 3) + k])), Schl(P((int)_indizes[(d * 3) + ((k + 1) % 3)])));
                        if (!JeKante().TryGetValue(a.CompareTo(b) < 0 ? (a, b) : (b, a), out var kl)) { continue; }
                        foreach (var t in kl)
                        {
                            if (inG.Contains(t) || MathF.Abs(Vector3.Dot(N((int)_indizes[t * 3]), nrm)) > 0.3f
                                || Vector3.Distance(Mittel(t), urMittel) > 0.1f || !(wahl[t] < 0 || Wandartig(wahl[t])))
                            {
                                continue;
                            }
                            nachbar[wahl[t]] = nachbar.GetValueOrDefault(wahl[t]) + Flaeche(t);
                        }
                    }
                }
                if (nachbar.Count > 0 && nachbar.MaxBy(x => x.Value).Key is var nm && flaeche.Keys.Where(z => z.Item1 == nm).ToList() is { Count: > 0 } passend)
                {
                    siegZustand = passend.MinBy(z => Vector3.Distance(Nach(g.First(d => Zustand(d) == z)), urMittel));
                }
            }
            // P12-673 Fund 8: Flaeche, deren Dachtextur die Modellfarbe stark aendert (helle Kaesten, Aufbauten auf dem
            // Dach): ohne Marke gewinnt, das Aufbauteil behaelt seine Farbe
            if (!Gegenprobe.Ohne("a") && siegZustand.Item1 >= 0 && !Wandartig(siegZustand.Item1)
                && Vector3.Distance(Nach(g.First(d => Zustand(d) == siegZustand)), urMittel) > 0.25f
                && flaeche.Keys.Where(z => z.Item1 < 0).ToList() is { Count: > 0 } ohneMarke)
            {
                siegZustand = ohneMarke.MaxBy(z => flaeche[z]);
            }
            // P12-673 Fund 8/9: kleine waagrechte Flaeche (unter 0,5) zwischen Dachtextur und ohne Marke (Dachkasten, Aufbau, Rand):
            // ohne Marke gewinnt, das Teil behaelt seine Farbe; grosse Dachflaechen bleiben Belag
            if (!Gegenprobe.Ohne("b") && nrm.Y > 0.7f && summe < Fassadenregeln.KastenGrenze && siegZustand.Item1 >= 0 && !Wandartig(siegZustand.Item1)
                && flaeche.Keys.Where(z => z.Item1 < 0).ToList() is { Count: > 0 } ohneM)
            {
                siegZustand = ohneM.MaxBy(z => flaeche[z]);
            }
            // P12-673 Fund 8: gleiche Marke, nur die Farbe verschieden (Seiten der Dachkaesten): die groesste Flaeche gewinnt
            if (!Gegenprobe.Ohne("m") && flaeche.Keys.Select(z => z.Item1).Distinct().Count() == 1)
            {
                siegZustand = flaeche.MaxBy(f => f.Value).Key;
            }
            var vorbild = g.First(d => Zustand(d) == siegZustand);
            var neu = leiste ? -1 : wahl[vorbild];
            // umgefaerbt (Entwurf v6): die Endfarbe des Vorbilds fuer alle; sonst behaelt jede Ecke ihre Modellfarbe
            var umgefaerbt = (Nach(vorbild) - Mittel(vorbild)).Length() > 0.02f;
            var endfarbe = Nach(vorbild);
            // P12-676 A4 (Variante b): auf waagrechten Dachflaechen behalten schmale Streifen ohne Marke (Raender, Attika-Kanten unter
            // 25 cm breit) ihre Farbe, auch wenn sie in der Ebene des Dachs liegen; Variante a (Gegenprobe "b") wie bisher
            var randBleibt = !Gegenprobe.Ohne("b") && nrm.Y > 0.7f && siegZustand.Item1 >= 0 && !Wandartig(siegZustand.Item1);
            foreach (var d in g)
            {
                if (Zustand(d) == siegZustand || (randBleibt && wahl[d] < 0 && Hoehe(d) < 0.25f))
                {
                    continue;
                }
                geaendert += wahl[d] != neu ? 1 : 0;
                wahl[d] = neu;
                for (var k = 0; k < 3; k++)
                {
                    var e = (int)_indizes[(d * 3) + k];
                    var ur = Texturen.Lesen(urFarben[e]).Farbe;
                    fe[(d * 3) + k] = umgefaerbt ? endfarbe : ur;
                }
            }
        }
        // P12-673 Fund 2/5: Splitter (lange, sehr schmale Dreiecke einer Vieleck-Zerlegung, unter 1 cm hoch) uebernehmen Marke und
        // Farbe der groessten anschliessenden Flaeche derselben Ebene (kein Keil, kein Strich)
        float Hoehe(int d)
        {
            var (p0, p1, p2) = (P((int)_indizes[d * 3]), P((int)_indizes[(d * 3) + 1]), P((int)_indizes[(d * 3) + 2]));
            var l = MathF.Max(Vector3.Distance(p0, p1), MathF.Max(Vector3.Distance(p1, p2), Vector3.Distance(p0, p2)));
            return l < 0.1f ? float.MaxValue : 2 * Flaeche(d) / l;
        }
        float Laenge(int d)
        {
            var (p0, p1, p2) = (P((int)_indizes[d * 3]), P((int)_indizes[(d * 3) + 1]), P((int)_indizes[(d * 3) + 2]));
            return MathF.Max(Vector3.Distance(p0, p1), MathF.Max(Vector3.Distance(p1, p2), Vector3.Distance(p0, p2)));
        }
        // Keil (Filiale-Baender): einzelnes Dreieck (kein Rechteck mit einem Nachbarn), Laenge mindestens 6 x Hoehe, unter 8 cm hoch
        bool Keil(int d)
        {
            var h = Hoehe(d);
            if (h < 0.01f) { return true; }
            // nur dunkle Keile (Band-Farbe, Helligkeit unter 0,35): helle Fensterrahmen mit schraegen Fasen bleiben, wie sie sind
            var mk = Mittel(d);
            if (h >= 0.08f || Laenge(d) < 6 * h || MathF.Abs(N((int)_indizes[d * 3]).Y) >= 0.3f || (0.299f * mk.X) + (0.587f * mk.Y) + (0.114f * mk.Z) >= 0.35f) { return false; }
            // nur schraeg liegende Keile; Streifen eines waagrechten Bandes (lange Kante waagrecht) bleiben
            var (q0, q1, q2) = (P((int)_indizes[d * 3]), P((int)_indizes[(d * 3) + 1]), P((int)_indizes[(d * 3) + 2]));
            var lk = new[] { q1 - q0, q2 - q1, q0 - q2 }.MaxBy(v => v.Length());
            var steil = MathF.Abs(lk.Y) / lk.Length();
            if (steil < 0.03f || steil > 0.97f)
            {
                // P12-676 A1: flach liegender Keil, der an einer Kante an ein Wand-Dreieck derselben Ebene und fast derselben Modellfarbe
                // grenzt, ist ein Stueck dieser Wand (Filiale: Keile an den Bandenden); echte Baender haben eine eigene Farbe
                return !Gegenprobe.Ohne("u") && WandGleich(d);
            }
            for (var k = 0; k < 3; k++)
            {
                var e = (int)_indizes[(d * 3) + k];
                if (gesperrt[e] || !jeEcke.TryGetValue(Schl(P(e)), out var l)) { continue; }
                if (l.Any(t => t != d && Rechteckpaar(d, t))) { return false; }
            }
            return true;
        }
        bool WandGleich(int d)
        {
            var nd = N((int)_indizes[d * 3]);
            var md = Mittel(d);
            for (var k = 0; k < 3; k++)
            {
                var (a, b) = (Schl(P((int)_indizes[(d * 3) + k])), Schl(P((int)_indizes[(d * 3) + ((k + 1) % 3)])));
                if (!JeKante().TryGetValue(a.CompareTo(b) < 0 ? (a, b) : (b, a), out var kl)) { continue; }
                if (kl.Any(t => t != d && Wandartig(wahl[t]) && Vector3.Dot(N((int)_indizes[t * 3]), nd) > 0.99f && Vector3.Distance(Mittel(t), md) < 0.08f)) { return true; }
            }
            return false;
        }
        for (var d = 0; d < dn; d++)
        {
            if (Gegenprobe.Ohne("k") || !Keil(d))
            {
                continue;
            }
            var nd = N((int)_indizes[d * 3]);
            var best = -1;
            var bestF = 0f;
            for (var k = 0; k < 3; k++)
            {
                var e = (int)_indizes[(d * 3) + k];
                if (gesperrt[e] || !jeEcke.TryGetValue(Schl(P(e)), out var l)) { continue; }
                foreach (var t in l)
                {
                    if (t == d || Keil(t) || Vector3.Dot(N((int)_indizes[t * 3]), nd) <= 0.99f) { continue; }
                    // P12-676 A2: Nachbarn fast gleicher Modellfarbe zuerst (Splitter im grauen Gesimsband nimmt das Band, nicht die Ziegelwand)
                    var ft = Flaeche(t) + (!Gegenprobe.Ohne("c") && Vector3.Distance(Mittel(t), Mittel(d)) < 0.08f ? 1000f : 0f);
                    if (ft > bestF) { bestF = ft; best = t; }
                }
            }
            if (best < 0 || Zustand(best) == Zustand(d))
            {
                continue;
            }
            wahl[d] = wahl[best];
            geaendert++;
            var ziel = Nach(best);
            for (var k = 0; k < 3; k++)
            {
                fe[(d * 3) + k] = ziel;
            }
        }
        // P12-673 Fund 12: kleine Teile fuer sich (Tuergriff, Knauf: alle Ecken in einem Kasten unter 0,1) tragen nie Wandtextur
        var teilEltern = leihe.Neu<int>(dn);
        for (var i = 0; i < dn; i++)
        {
            teilEltern[i] = i;
        }
        int TW(int x) { while (teilEltern[x] != x) { teilEltern[x] = teilEltern[teilEltern[x]]; x = teilEltern[x]; } return x; }
        foreach (var l in jeEcke.Values)
        {
            for (var i = 1; i < l.Count; i++)
            {
                teilEltern[TW(l[i])] = TW(l[0]);
            }
        }
        foreach (var teil in Gegenprobe.Ohne("T") ? [] : Enumerable.Range(0, dn).GroupBy(TW))
        {
            if (!teil.Any(d => Wandartig(wahl[d])))
            {
                continue;
            }
            var pts = teil.SelectMany(d => new[] { P((int)_indizes[d * 3]), P((int)_indizes[(d * 3) + 1]), P((int)_indizes[(d * 3) + 2]) }).ToList();
            var groesse = new Vector3(pts.Max(p => p.X) - pts.Min(p => p.X), pts.Max(p => p.Y) - pts.Min(p => p.Y), pts.Max(p => p.Z) - pts.Min(p => p.Z));
            if (MathF.Max(groesse.X, MathF.Max(groesse.Y, groesse.Z)) >= 0.1f)
            {
                continue;
            }
            foreach (var d in teil.Where(d => Wandartig(wahl[d])))
            {
                wahl[d] = -1;
                geaendert++;
                for (var k = 0; k < 3; k++)
                {
                    var e = (int)_indizes[(d * 3) + k];
                    fe[(d * 3) + k] = Texturen.Lesen(urFarben[e]).Farbe;
                }
            }
        }
        // A 1.52.0 (P12-682 N2): die Teile eines an T-Stoessen geteilten Dreiecks (StossGanz) sind EIN Dreieck des Modells: eine Wahl
        // (die des ersten Teils, das den Platz des ganzen Dreiecks behaelt) und gemeinsame Ecken ohne Kopie. Sonst entschieden die Regeln
        // je Teil verschieden, und die Zahl der Ecken hing an der Jahreszeit (Winter: Schnee ohne Marke, Kaufhaus-Vordach)
        var stossErster = leihe.Neu<int>(dn);
        for (var d = 0; d < dn; d++)
        {
            stossErster[d] = -1;
        }
        if (StossGanz is { } stossGanz && !Gegenprobe.Ohne("P682E"))
        {
            var erster = new Dictionary<(Vector3, Vector3, Vector3), int>();
            for (var d = 0; d < dn; d++)
            {
                if (!stossGanz.TryGetValue(d, out var ganz))
                {
                    continue;
                }
                if (!erster.TryGetValue(ganz, out var r))
                {
                    erster[ganz] = r = d;
                }
                stossErster[d] = r;
                if (r != d && wahl[d] != wahl[r])
                {
                    wahl[d] = wahl[r];
                    for (var k = 0; k < 3; k++)
                    {
                        var e = (int)_indizes[(d * 3) + k];
                        fe[(d * 3) + k] = marke[e] == wahl[d] ? basis[e] : Texturen.Lesen(urFarben[e]).Farbe;
                    }
                }
            }
        }
        // Ecken: erste Wahl (Marke und Farbe) behaelt die Ecke, jede andere bekommt eine Kopie (Teile desselben Dreiecks teilen sie)
        var besitzer = leihe.Neu<int>(n);
        var besitz = leihe.Neu<(int, int, int, int)?>(n);
        var kopien = new Dictionary<(int, (int, int, int, int)), int>();
        (int, int, int, int) Schluessel(int s, Vector3 f) => (s, (int)MathF.Round(f.X * 1000), (int)MathF.Round(f.Y * 1000), (int)MathF.Round(f.Z * 1000));
        // A 1.52.0: das Leuchten nachts bleibt, wie Nachtlicht.GlasMarkieren es je Scheibe entschieden hat (eine Farbe vom Nachbarn
        // bringt nie dessen Leuchten mit; Zuhause-Tuer: schmaler Glasstreifen)
        var leuchtete = leihe.Neu<bool>(n);
        for (var e = 0; e < n; e++)
        {
            leuchtete[e] = _ecken[(e * Zahlen) + 6] >= Nachtlicht.Marke - 0.5f;
        }
        void Farbe(int e, int s, Vector3 f, int quelle)
        {
            if (!Gegenprobe.Ohne("P682H") && (f.X >= Nachtlicht.Marke - 0.5f) != leuchtete[quelle])
            {
                f += new Vector3(leuchtete[quelle] ? Nachtlicht.Marke : -Nachtlicht.Marke);
            }
            _ecken[(e * Zahlen) + 6] = f.X;
            _ecken[(e * Zahlen) + 7] = f.Y + (s >= 0 ? Texturen.Marke(s) : 0f);
            _ecken[(e * Zahlen) + 8] = f.Z;
        }
        for (var d = 0; d < dn; d++)
        {
            for (var k = 0; k < 3; k++)
            {
                var e = (int)_indizes[(d * 3) + k];
                var s = wahl[d];
                var f = fe[(d * 3) + k];
                var sl = Schluessel(s, f);
                if (besitz[e] is null)
                {
                    besitz[e] = sl;
                    besitzer[e] = stossErster[d] >= 0 ? stossErster[d] : -1 - d;
                    Farbe(e, s, f, e);
                }
                else if (besitz[e] != sl && (stossErster[d] < 0 || besitzer[e] != stossErster[d]))
                {
                    if (!kopien.TryGetValue((e, sl), out var neu))
                    {
                        neu = _ecken.Count / Zahlen;
                        for (var z = 0; z < Zahlen; z++)
                        {
                            _ecken.Add(_ecken[(e * Zahlen) + z]);
                        }
                        Kopie(neu, e);
                        Farbe(neu, s, f, e);
                        kopien[(e, sl)] = neu;
                    }
                    _indizes[(d * 3) + k] = (uint)neu;
                }
            }
        }
    }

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
            // Entwurf P12-665 Fund 2: Dachgruen der Anbauten nur ab 30 % der Haushoehe (Busch im Pflanzkasten 0,35 ist kein Dach)
            var istSattel = teilSattel || Dachregeln.IstModellDach(fm, unten < maxY * 0.3f && !Gegenprobe.Ohne("P665B") ? 0f : unten);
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

    // A 1.52.0, P12-662/663 (v6): jede Wandfarbe je Modell (Familien je Stueck), in eigener Farbe (Shader tint)
    private void V6Waende(int wand, bool[] gesperrt, bool[] markiert, Func<int, Vector3> ohne, Action<int, int, int, int> setzen, Vector3? fassade)
    {
        // heute markierte Waende (Fassade bis 0,22) sehen heute aus wie das Mittel ihrer Textur: diese Farbe bleibt (P12-662 Fund 3)
        Vector3[] mittelHeute = [new(0.618f, 0.549f, 0.471f), new(0.691f, 0.659f, 0.615f), new(0.842f, 0.826f, 0.814f), new(0.558f, 0.403f, 0.316f),
            new(0.416f, 0.327f, 0.295f), new(0.865f, 0.842f, 0.827f), new(0.553f, 0.522f, 0.439f), new(0.723f, 0.723f, 0.723f), new(0.391f, 0.378f, 0.360f)];
        Vector3 P(uint e) => new(_ecken[(int)e * Zahlen], _ecken[((int)e * Zahlen) + 1], _ecken[((int)e * Zahlen) + 2]);
        static float Hell(Vector3 f) => (0.2126f * f.X) + (0.7152f * f.Y) + (0.0722f * f.Z);
        var stuecke = Fassadenregeln.Stuecke is { Count: > 0 } st ? st.ToList() : [(0, AnzahlEcken, "alles")];
        const float dicke = 0.06f, anteil = 0.06f, flaechig = 0.5f;
        var wandTex = Fassadenregeln.WandErsatz(wand);
        foreach (var (von, bis, name) in stuecke)
        {
            var dreiecke = new List<(int D, Vector3 F, float A, float Di, float Y0, float Y1, float Q)>();
            for (var d = 0; d + 2 < _indizes.Count; d += 3)
            {
                int e0 = (int)_indizes[d], e1 = (int)_indizes[d + 1], e2 = (int)_indizes[d + 2];
                if (e0 < von || e0 >= bis || markiert[e0] || markiert[e1] || markiert[e2] || gesperrt[e0] || gesperrt[e1] || gesperrt[e2])
                {
                    continue;
                }
                var fm = (ohne(e0) + ohne(e1) + ohne(e2)) / 3f;
                if (fm.X >= 1.5f || fm.Y >= 1.5f || MathF.Abs(_ecken[(e0 * Zahlen) + 4]) >= 0.3f || Hell(fm) < 0.1f)
                {
                    continue;
                }
                var (a, b, c) = (P(_indizes[d]), P(_indizes[d + 1]), P(_indizes[d + 2]));
                var fl = Vector3.Cross(b - a, c - a).Length() / 2;
                // P12-682 N2: ein Teildreieck (T-Stoss geschlossen) zaehlt mit der Form des ganzen Dreiecks, mit seiner eigenen Flaeche
                var flForm = fl;
                if (StossGanz is { } sg && sg.TryGetValue(d / 3, out var ganz))
                {
                    (a, b, c) = ganz;
                    flForm = Vector3.Cross(b - a, c - a).Length() / 2;
                }
                var lang = MathF.Max(Vector3.Distance(a, b), MathF.Max(Vector3.Distance(b, c), Vector3.Distance(c, a)));
                dreiecke.Add((d, fm, fl, lang > 0 ? 2 * flForm / lang : 0, MathF.Min(a.Y, MathF.Min(b.Y, c.Y)), MathF.Max(a.Y, MathF.Max(b.Y, c.Y)), MathF.Max(MathF.Max(a.X, MathF.Max(b.X, c.X)) - MathF.Min(a.X, MathF.Min(b.X, c.X)), MathF.Max(a.Z, MathF.Max(b.Z, c.Z)) - MathF.Min(a.Z, MathF.Min(b.Z, c.Z)))));
            }
            var summe = dreiecke.Sum(x => x.A);
            if (summe <= 0)
            {
                continue;
            }
            var h = new Dictionary<Vector3, float>();
            foreach (var x in dreiecke)
            {
                var q = new Vector3(MathF.Round(x.F.X * 50) / 50, MathF.Round(x.F.Y * 50) / 50, MathF.Round(x.F.Z * 50) / 50);
                h[q] = h.GetValueOrDefault(q) + x.A;
            }
            var familien = new List<Vector3>();
            var rest = new Dictionary<Vector3, float>(h);
            while (rest.Count > 0 && familien.Count < 8)
            {
                var best = rest.Keys.OrderByDescending(k => rest.Where(x => Vector3.Distance(x.Key, k) <= 0.13f).Sum(x => (double)x.Value)).ThenBy(k => k.X).ThenBy(k => k.Y).ThenBy(k => k.Z).First();
                familien.Add(best);
                foreach (var k in rest.Keys.Where(k => Vector3.Distance(k, best) <= 0.13f).ToList())
                {
                    rest.Remove(k);
                }
            }
            int Naechste(Vector3 f) => Enumerable.Range(0, familien.Count).OrderBy(i => Vector3.Distance(familien[i], f)).First();
            var yMin = dreiecke.Min(x => x.Y0);
            var yMax = dreiecke.Max(x => x.Y1);
            var oben = yMin + ((yMax - yMin) * 0.85f);
            var obenF = new float[familien.Count];
            var flF = new float[familien.Count];
            var flachF = new float[familien.Count];
            foreach (var x in dreiecke)
            {
                var i = Naechste(x.F);
                flF[i] += x.A;
                if (x.Y0 >= oben - 0.001f)
                {
                    obenF[i] += x.A;
                }
                if (x.Di >= dicke)
                {
                    flachF[i] += x.A;
                }
            }
            var schicht = new int[familien.Count];
            var nurBreit = new bool[familien.Count];
            for (var i = 0; i < familien.Count; i++)
            {
                var f = familien[i];
                var glas = f.Z - f.X >= 0.2f;
                var tor = Fassadenregeln.IstTor(name, f);
                var gesims = obenF[i] >= 0.7f * flF[i];
                var ok = !glas && !tor && !gesims && flF[i] >= anteil * summe && flachF[i] >= flaechig * flF[i];
                // Familie meist aus Rahmen: breite Flaechen (Giebel, Wandstuecke) und der Sockel unten bekommen trotzdem Struktur
                nurBreit[i] = !ok && !glas && !tor && !gesims;
                var klein = flF[i] < anteil * summe;
                ok = ok || nurBreit[i];
                var istZiegelHaus = Fassadenregeln.IstZiegel(wand);
                var haupt = ok && !schicht.Take(i).Any(x => x >= 0);
                schicht[i] = !ok ? -1 : haupt && istZiegelHaus ? wand : Fassadenregeln.Warm(f) && (istZiegelHaus || !haupt || f.X - f.Z > 0.25f) ? Fassadenregeln.Ziegel(wand) : wandTex;
            }
            foreach (var x in dreiecke)
            {
                var i = Naechste(x.F);
                var sockel = x.Y0 <= yMin + 0.03f && x.Y1 - x.Y0 <= 0.2f && x.Q >= 0.3f;
                if (schicht[i] >= 0 && Vector3.Distance(familien[i], x.F) <= FassadenAbstand && (!nurBreit[i] || x.Di >= (flF[i] < anteil * summe ? 0.25f : 0.15f) || sockel))
                {
                    var schichtHier = schicht[i];
                    if (fassade is { } fa && Vector3.Distance(x.F, fa) <= FassadenAbstand && wand <= 8)
                    {
                        // heute texturiert: gleiche Art wie heute (Ziegelhaus Ziegel, sonst Putz mit Struktur); Kaufhaus Ziegel (Nico "Ziegelmauern")
                        var kaufZiegel = wand == Texturen.Schicht("acg_Plaster003");
                        schichtHier = Fassadenregeln.IstZiegel(wand) ? wand : kaufZiegel ? Fassadenregeln.Ziegel(wand) : wandTex;
                        foreach (var k in (ReadOnlySpan<uint>)[_indizes[x.D], _indizes[x.D + 1], _indizes[x.D + 2]])
                        {
                            var g = _ecken[((int)k * Zahlen) + 7];
                            var marke = g >= 15.5f ? MathF.Floor(g / 16f) * 16f : 0f;
                            _ecken[((int)k * Zahlen) + 6] = mittelHeute[wand].X;
                            _ecken[((int)k * Zahlen) + 7] = mittelHeute[wand].Y + marke;
                            _ecken[((int)k * Zahlen) + 8] = mittelHeute[wand].Z;
                        }
                    }
                    setzen((int)_indizes[x.D], (int)_indizes[x.D + 1], (int)_indizes[x.D + 2], schichtHier);
                }
            }
        }
    }
}

/// <summary>
/// A 1.52.0 (Fassaden-Entwurf 4, Weisungen P12-661 bis P12-682): feste Regeln der Wandtexturen am Haus. Pflanzen und Glas werden
/// nie Wand; jede Wandfarbe je Modellstueck bekommt Struktur (fast glatte Putze und Betone den Rauputz Plaster003, warme
/// Farben am Ziegelhaus Ziegel); blaugraue Tore der Lokschuppen-Halle bleiben ohne Textur.
/// </summary>
internal static class Fassadenregeln
{
    /// <summary>Beim Markieren: jede Entscheidung (Ecken eines Dreiecks, Schicht) fuer das Entmischen danach.</summary>
    [ThreadStatic] public static Action<int, int, int, int>? Haken;

    /// <summary>Modellstuecke des Hauses (Ecken von, bis, Name), gesetzt beim Bau des Hausnetzes.</summary>
    [ThreadStatic] public static List<(int Von, int Bis, string Name)>? Stuecke;

    /// <summary>Kleine nach oben zeigende Gruppe unter dieser Flaeche (m2) in Dachfarbe: Kasten, behaelt seine Farbe (Variante b).</summary>
    public const float KastenGrenze = 0.5f;

    public static bool Gruen(Vector3 f) => f.X < 1.5f && f.Y > f.X + 0.15f && f.Y > f.Z + 0.05f;

    /// <summary>P12-673 Fund 6/10: helles Blau wie Tagglas und Vordach-Glas (0,74/0,89/1,00; 0,72/0,84/0,99) wird nie Wand.</summary>
    public static bool Glas(Vector3 f) => f.X < 1.5f && f.Z - f.X >= 0.15f && f.Z >= 0.85f;

    private static readonly string[] Ziegelarten = ["ph_red_brick_03", "ph_red_brick", "acg_Bricks060"];

    public static int Ziegel(int wand) => Ziegelarten.Contains(Texturen.Gepackt[wand].Kennung) ? wand : Texturen.Schicht("ph_red_brick_03");

    /// <summary>Waende mit wenig Struktur (Kontrast unter 3 %) bekommen den Putz mit Struktur (ambientCG Plaster003, P12-395).</summary>
    private static readonly string[] Flach = ["acg_Plaster003", "ph_plastered_wall", "acg_Plaster001", "ph_concrete_wall_008", "acg_Concrete034"];

    public static bool IstZiegel(int wand) => Ziegelarten.Contains(Texturen.Gepackt[wand].Kennung);

    public static int WandErsatz(int wand) => IstZiegel(wand) || Flach.Contains(Texturen.Gepackt[wand].Kennung) ? Texturen.Schicht("acg_Plaster003") : wand;

    /// <summary>P12-676 B10: blaugraue Tore der eigenen Teile (Lokschuppen-Halle aus Nicos Stadt-Datei) bleiben ohne Wandtextur wie in A 1.51.0.</summary>
    public static bool IstTor(string name, Vector3 f) => name.StartsWith("low-detail-building-wide-a", StringComparison.Ordinal)
        && (Vector3.Distance(f, new Vector3(0.46f, 0.48f, 0.57f)) < 0.04f || Vector3.Distance(f, new Vector3(0.41f, 0.43f, 0.52f)) < 0.04f);

    public static bool Warm(Vector3 c) => c.X > c.Y && c.Y > c.Z && c.X - c.Z > 0.15f;
}
