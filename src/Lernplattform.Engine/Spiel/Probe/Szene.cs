using System.Globalization;
using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>Art eines Szenenteils der 3D-Stichprobe (Phase 7 W1).</summary>
public enum TeilArt
{
    /// <summary>Quader von (X1, Y1, Z1) bis (X2, Y2, Z2).</summary>
    Quader,

    /// <summary>Satteldach ueber der Grundflaeche X1..X2 / Z1..Z2 von Hoehe Y1 bis First Y2, First laengs der laengeren Seite.</summary>
    Satteldach,

    /// <summary>
    /// Flaches Band am Boden (Strasse, Fluss, Gleis) von (X1, Z1) nach (X2, Z2) auf Hoehe Y1 mit
    /// Breite Y2 (Phase 7 W4).
    /// </summary>
    Band,
}

/// <summary>
/// Faerbung eines CC0-Modells je Ecke (Phase 8 W9, je Ecke seit Weisung P12-50): Nummer des Dreiecks, Grundfarbe der Ecke,
/// Betrag der Normale nach oben, mittlere Hoehe des Dreiecks -&gt; Farbe der Ecke.
/// </summary>
public delegate Vector3 Modellfaerbung(int dreieck, Vector3 grund, float oben, float hoehe);

/// <summary>Ein Teil der Szene in Weltkoordinaten (X nach rechts, Y nach oben, Z zum Betrachter).</summary>
public readonly record struct Teil(TeilArt Art, float X1, float Y1, float Z1, float X2, float Y2, float Z2, Vector3 Farbe)
{
    /// <summary>
    /// Welle A 0.70.0 (Sammelliste 314): Drehung um die Hochachse, mit der das Netz den Teil zeichnet: X, Y = Mitte (Karten-x,
    /// Karten-y), Z = Winkel in Grad im Uhrzeigersinn von oben (wie <see cref="Hausdrehung"/>). Die Ecken X1 bis Z2 bleiben im
    /// ungedrehten Rahmen des Hauses. Ohne Wert (0) ist nichts gedreht, das Netz ist bitgleich wie vorher.
    /// </summary>
    public Vector3 Dreh { get; init; }

    /// <summary>
    /// Weisung P12-648: ein Kasten aus Nicos Stadt-Datei (Teil „tor“, Fenster und Tore), der auf der Wand eines Grafik-Modells sitzt
    /// (fuer die Pruefung in Tests; Netz und Zeichnen beachten es nicht). Als ganze Zahl gespeichert: ein bool liesse im Teil
    /// Fuellbytes mit zufaelligem Inhalt, und Vergleiche Byte fuer Byte (Teilbau gleich Vollbau) waeren nicht mehr gleich.
    /// </summary>
    public bool Kasten { get => kasten != 0; init => kasten = value ? 1 : 0; }

    private readonly int kasten;
}

/// <summary>
/// Dreiecksnetz fuer die Darstellung: je Ecke Ort (3), Normale (3), Farbe (3) = 9 Gleitkommazahlen.
/// Flache Schattierung (jede Flaeche eigene Ecken), wie bei Low-Poly-Grafik ueblich.
/// </summary>
public sealed partial class Netz
{
    public const int Zahlen = 9;

    private readonly List<float> _ecken = [];
    private readonly List<uint> _indizes = [];

    public IReadOnlyList<float> Ecken => _ecken;

    public IReadOnlyList<uint> Indizes => _indizes;

    /// <summary>Weisung P7-16: die Ecken ohne Kopie (zum Hochladen in die Grafikkarte).</summary>
    public ReadOnlySpan<float> EckenFeld => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_ecken);

    /// <summary>Weisung P7-16: die Indizes ohne Kopie.</summary>
    public ReadOnlySpan<uint> IndizesFeld => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_indizes);

    public int AnzahlEcken => _ecken.Count / Zahlen;

    /// <summary>
    /// Phase 8 W9: Faerbung der folgenden eigenen Teile und Streifen je Flaeche (Farbe, Betrag der Normale nach
    /// oben, mittlere Hoehe) -> neue Farbe; null = Farbe wie angegeben (Sommer, bitgleich wie vorher).
    /// </summary>
    public Func<Vector3, float, float, Vector3>? Faerbung { get; set; }

    /// <summary>
    /// A 1.52.0: Kleingruen (Steine, Kuebel, Bueschel) traegt Schnee wie in A 1.51.0, ohne die Schnee-Splitter der Haeuser
    /// (<see cref="Schneeflaechen"/>: kleine Schraegen und schmale Kanten ohne Schnee, gedacht fuer Fensterrahmen).
    /// </summary>
    public bool OhneSchneeSplitter { get; init; }

    /// <summary>
    /// Welle D1 (Weisung P12-143, Teil D): Unterseiten am Boden weglassen. Ist ein Wert gesetzt, kommt ein Dreieck eines
    /// CC0-Modells nicht ins Netz, wenn es nach unten zeigt (Normale nach unten steiler als <see cref="UnterseiteNeigung"/>)
    /// und alle drei Ecken hoechstens auf dieser Hoehe liegen. Die Kamera ist nie so tief (kleinster Abstand 2, flachste
    /// Neigung 25 Grad: Auge ueber 0,8), also sieht man diese Flaechen nie. null = alle Dreiecke (bitgleich wie vorher).
    /// </summary>
    public float? UnterseiteBis { get; set; }

    /// <summary>Welle D1: ab diesem Anteil der Normale nach unten zaehlt ein Dreieck als Unterseite.</summary>
    public const float UnterseiteNeigung = 0.9f;

    /// <summary>Welle D1: so viele Unterseiten am Boden wurden in dieses Netz nicht aufgenommen (Tests, Messung).</summary>
    public int UnterseitenWeg { get; private set; }

    public static Vector3 Farbe(string hex)
    {
        var h = hex.TrimStart('#');
        var wert = int.Parse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Vector3(((wert >> 16) & 255) / 255f, ((wert >> 8) & 255) / 255f, (wert & 255) / 255f);
    }

    public static Netz Aus(IEnumerable<Teil> teile)
    {
        var netz = new Netz();
        if (teile.TryGetNonEnumeratedCount(out var anzahl))
        {
            // Weisung P7-16: Platz fuer Quader (24 Ecken, 36 Indizes) vorab, statt die Listen oft zu vergroessern
            netz._ecken.Capacity = anzahl * 24 * Zahlen;
            netz._indizes.Capacity = anzahl * 36;
        }
        foreach (var teil in teile)
        {
            netz.Hinzu(teil);
        }
        return netz;
    }

    public void Hinzu(Teil t)
    {
        if (t.Dreh.Z != 0f)
        {
            // Welle A 0.70.0: ungedreht bauen, dann die neuen Ecken (Ort und Normale) um die Hochachse drehen
            var von = AnzahlEcken;
            Hinzu(t with { Dreh = default });
            DrehenAb(von, new Vector2(t.Dreh.X, t.Dreh.Y), t.Dreh.Z);
            return;
        }
        if (t.Art == TeilArt.Satteldach)
        {
            Satteldach(t);
            return;
        }
        if (t.Art == TeilArt.Band)
        {
            Band(t);
            return;
        }
        Vector3 a = new(t.X1, t.Y1, t.Z1), b = new(t.X2, t.Y2, t.Z2);
        // sechs Seiten, Ecken gegen den Uhrzeigersinn von aussen gesehen
        Viereck(new(a.X, b.Y, a.Z), new(a.X, b.Y, b.Z), new(b.X, b.Y, b.Z), new(b.X, b.Y, a.Z), t.Farbe);   // oben
        Viereck(new(a.X, a.Y, a.Z), new(b.X, a.Y, a.Z), new(b.X, a.Y, b.Z), new(a.X, a.Y, b.Z), t.Farbe);   // unten
        Viereck(new(a.X, a.Y, b.Z), new(b.X, a.Y, b.Z), new(b.X, b.Y, b.Z), new(a.X, b.Y, b.Z), t.Farbe);   // vorne (+Z)
        Viereck(new(b.X, a.Y, a.Z), new(a.X, a.Y, a.Z), new(a.X, b.Y, a.Z), new(b.X, b.Y, a.Z), t.Farbe);   // hinten
        Viereck(new(a.X, a.Y, a.Z), new(a.X, a.Y, b.Z), new(a.X, b.Y, b.Z), new(a.X, b.Y, a.Z), t.Farbe);   // links
        Viereck(new(b.X, a.Y, b.Z), new(b.X, a.Y, a.Z), new(b.X, b.Y, a.Z), new(b.X, b.Y, b.Z), t.Farbe);   // rechts
    }

    /// <summary>
    /// Welle A 0.93.0: ein Quader wie <see cref="Hinzu(Teil)"/> (gleiche Seiten und Ecken in gleicher Reihenfolge), jede Ecke ueber
    /// <paramref name="abbilden"/> versetzt (Teile am Koerper der Figur, die einer Haltung folgen).
    /// </summary>
    public void Kasten(Teil t, Func<Vector3, Vector3> abbilden)
    {
        Vector3 a = new(t.X1, t.Y1, t.Z1), b = new(t.X2, t.Y2, t.Z2);
        Vector3 P(float x, float y, float z) => abbilden(new Vector3(x, y, z));
        Viereck(P(a.X, b.Y, a.Z), P(a.X, b.Y, b.Z), P(b.X, b.Y, b.Z), P(b.X, b.Y, a.Z), t.Farbe);
        Viereck(P(a.X, a.Y, a.Z), P(b.X, a.Y, a.Z), P(b.X, a.Y, b.Z), P(a.X, a.Y, b.Z), t.Farbe);
        Viereck(P(a.X, a.Y, b.Z), P(b.X, a.Y, b.Z), P(b.X, b.Y, b.Z), P(a.X, b.Y, b.Z), t.Farbe);
        Viereck(P(b.X, a.Y, a.Z), P(a.X, a.Y, a.Z), P(a.X, b.Y, a.Z), P(b.X, b.Y, a.Z), t.Farbe);
        Viereck(P(a.X, a.Y, a.Z), P(a.X, a.Y, b.Z), P(a.X, b.Y, b.Z), P(a.X, b.Y, a.Z), t.Farbe);
        Viereck(P(b.X, a.Y, b.Z), P(b.X, a.Y, a.Z), P(b.X, b.Y, a.Z), P(b.X, b.Y, b.Z), t.Farbe);
    }

    /// <summary>Ein CC0-Modell an seiner Lage einfuegen (flache Normale je Dreieck, Farbe je Ecke, Weisung P12-50).</summary>
    public void Hinzu(GrafikModell modell, Matrix4x4 lage) => Hinzu(modell, lage, null);

    /// <summary>
    /// Phase 8 W9: wie <see cref="Hinzu(GrafikModell, Matrix4x4)"/>, jede Ecke in der Farbe aus <paramref name="faerbung"/>
    /// (Nummer des Dreiecks im Modell, Farbe der Ecke, Betrag der Normale nach oben, mittlere Hoehe des Dreiecks). Seit
    /// A 0.43.6 (Weisung P12-50) wird die Faerbung je Ecke mit der Eckfarbe gerufen; alles, was sie entscheidet (Schnee,
    /// Licht, Pflanze), haengt nur am Dreieck, damit bleibt jedes Dreieck in einer Art gefaerbt.
    /// <paramref name="dreiecksfarben"/> (wenn angegeben) bekommt je eingefuegtem Dreieck die Farbe des Dreiecks nach der
    /// Faerbung (zum Erkennen von Glas wie vor dem Farbverlauf, <see cref="Nachtlicht.GlasMarkieren"/>).
    /// </summary>
    public void Hinzu(GrafikModell modell, Matrix4x4 lage, Modellfaerbung? faerbung, List<Vector3>? dreiecksfarben = null) =>
        HinzuMit(modell, lage, faerbung, dreiecksfarben, lokal: false);

    /// <summary>
    /// Welle D2 (Weisung P12-157, Instancing): wie <see cref="Hinzu(GrafikModell, Matrix4x4, Modellfaerbung?, List{Vector3}?)"/>
    /// mit genau denselben Entscheidungen an der Lage (Dreieck zu klein, Unterseite am Boden, Faerbung je Ecke), aber das Netz
    /// bekommt die Ecken im Raum des Modells (ohne die Lage); die Grafikkarte setzt das Stueck an seine Lage.
    /// </summary>
    public void HinzuLokal(GrafikModell modell, Matrix4x4 lage, Modellfaerbung? faerbung) =>
        HinzuMit(modell, lage, faerbung, null, lokal: true);

    /// <summary>Gegenprobe Sammelliste 437: Entscheidungen je Dreieck wie bis A 1.4.0 aus den gedrehten Weltkoordinaten (nur Tests, je Ablauf).</summary>
    public static bool ObenAusWeltFuerTests { get => ObenAusWelt.Value; set => ObenAusWelt.Value = value; }

    private static readonly AsyncLocal<bool> ObenAusWelt = new();

    private void HinzuMit(GrafikModell modell, Matrix4x4 lage, Modellfaerbung? faerbung, List<Vector3>? dreiecksfarben, bool lokal)
    {
        var e = modell.Ecken;
        // Welle Nachladen A 0.82.0: Platz vorab (nur schneller, gleicher Inhalt)
        _ecken.EnsureCapacity(_ecken.Count + (modell.Dreiecke * 3 * Zahlen));
        _indizes.EnsureCapacity(_indizes.Count + (modell.Dreiecke * 3));
        // Sammelliste 437 (Weisung P12-354): ist die Lage nur eine Drehung um die Hochachse mit gleichmaessiger Groesse (dazu
        // Verschiebung), haengen die Entscheidungen je Dreieck (zu klein, Unterseite, Betrag der Normale nach oben fuer die
        // Faerbung) mathematisch nicht von der Drehung ab. Dann werden sie aus dem Dreieck im Raum des Modells gerechnet
        // (Normale = Groesse^2 mal die Normale im Modell, Hoehe ohne Drehung), nicht aus den gedrehten Ecken: die letzten Bits
        // der Drehung (Sinus/Kosinus der Rechenbibliothek) und die Rundung der grossen Weltkoordinaten entschieden sonst je
        // Rechner verschieden (Kleingruen der Paket-Stadt: Farbe eines Grasbueschels an der Grenze einer Farbstufe, Instancing
        // je Rechner anders). Alle anderen Lagen wie bisher.
        var hochachse = !ObenAusWelt.Value && lage.M12 == 0 && lage.M32 == 0 && lage.M21 == 0 && lage.M23 == 0 && lage.M22 != 0 && Instanzen.Geeignet(lage);
        var hochQuadrat = lage.M22 * lage.M22;
        for (var d = 0; d < modell.Dreiecke; d++)
        {
            var la = new Vector3(e[d * 9], e[(d * 9) + 1], e[(d * 9) + 2]);
            var lb = new Vector3(e[(d * 9) + 3], e[(d * 9) + 4], e[(d * 9) + 5]);
            var lc = new Vector3(e[(d * 9) + 6], e[(d * 9) + 7], e[(d * 9) + 8]);
            var a = Vector3.Transform(la, lage);
            var b = Vector3.Transform(lb, lage);
            var c = Vector3.Transform(lc, lage);
            Vector3 kreuz;
            float laengeQuadrat;
            if (hochachse)
            {
                // Welt: Normale.Y = Vorzeichen(M22) * M22^2 * Normale.Y im Modell, |Normale| = M22^2 * |Normale im Modell|
                var imModell = Vector3.Cross(lb - la, lc - la);
                kreuz = new Vector3(0, lage.M22 > 0 ? imModell.Y : -imModell.Y, 0);
                laengeQuadrat = imModell.LengthSquared();
                if (laengeQuadrat * hochQuadrat * hochQuadrat < 1e-14f)
                {
                    continue;
                }
            }
            else
            {
                kreuz = Vector3.Cross(b - a, c - a);
                laengeQuadrat = kreuz.LengthSquared();
                if (laengeQuadrat < 1e-14f)
                {
                    continue;
                }
                // A 1.52.0 (Weisung P12-688, Fund Werkzeug-Start-Test "Tuer schraeg"): ein im Modell ganz flaches Dreieck (Flaeche genau 0)
                // bleibt weg, auch wenn die Drehung der Lage (Haus um 30 Grad, ungleiche Groesse) ihm aus Rundung eine winzige Flaeche gibt;
                // sonst lag es als Splitter ohne Schnee mitten in einer weissen Fensterbank (Baupruefung c). Gegenprobe P688S
                if (Vector3.Cross(lb - la, lc - la).LengthSquared() == 0f && !Gegenprobe.Ohne("P688S"))
                {
                    continue;
                }
            }
            if (UnterseiteBis is { } bis && MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) <= bis
                && kreuz.Y < -UnterseiteNeigung * MathF.Sqrt(laengeQuadrat))
            {
                UnterseitenWeg++;
                continue;
            }
            if (Gegenprobe.Ohne("SPLITTER"))
            {
                var lg = MathF.Max(Vector3.Distance(a, b), MathF.Max(Vector3.Distance(b, c), Vector3.Distance(a, c)));
                if (lg > 0.1f && MathF.Sqrt(laengeQuadrat) / lg < 0.01f) { continue; }
            }
            var grund = modell.Farbe(d);
            float oben = 0, hoehe = 0;
            if (faerbung is not null)
            {
                // A 1.52.0 (P12-673 Fund 4): mit Vorzeichen (nach unten negativ); die Faerbung nimmt den Betrag, nur Pflanzen am Haus
                // im Winter das Vorzeichen (Unterseiten eines Busches tragen keinen Schnee)
                oben = kreuz.Y / MathF.Sqrt(laengeQuadrat);
                hoehe = (a.Y + b.Y + c.Y) / 3;
                // Entwurf P12-673 Fund 5: schmale Kanten (unter 4 cm breit, laenger als 10 cm) und kleine Schraegen (Fase am Fensterrahmen, alle
                // Kanten unter 12 cm) tragen keinen Schnee
                // Entwurf P12-676 A6/A7: je ganzer Flaeche (nie Teilstreifen), Pflanzen nie
                var lang = MathF.Max(Vector3.Distance(a, b), MathF.Max(Vector3.Distance(b, c), Vector3.Distance(a, c)));
                if (!OhneSchneeSplitter && !Gegenprobe.Ohne("P673S") && (Gegenprobe.Ohne("P676ALT")
                    ? (lang > 0.1f && MathF.Sqrt(laengeQuadrat) * (hochachse ? hochQuadrat : 1f) / lang < 0.04f) || (lang < 0.12f && oben < 0.99f)
                    : Schneeflaechen.Splitter(modell, d, new Vector3(lage.M11, lage.M12, lage.M13).Length(), oben)))
                {
                    oben = MathF.Min(oben, 0f);
                }
            }
            Vector3 Farbe(Vector3 f) => faerbung is null ? f : faerbung(d, f, oben, hoehe);
            dreiecksfarben?.Add(Farbe(grund));
            if (lokal)
            {
                a = new Vector3(e[d * 9], e[(d * 9) + 1], e[(d * 9) + 2]);
                b = new Vector3(e[(d * 9) + 3], e[(d * 9) + 4], e[(d * 9) + 5]);
                c = new Vector3(e[(d * 9) + 6], e[(d * 9) + 7], e[(d * 9) + 8]);
            }
            if (modell.EckFarben is null)
            {
                var g = Farbe(grund);
                Dreieck(a, b, c, g, g, g, grund, grund, grund);
            }
            else
            {
                var (g0, g1, g2) = (modell.EckFarbe(d, 0), modell.EckFarbe(d, 1), modell.EckFarbe(d, 2));
                Dreieck(a, b, c, Farbe(g0), Farbe(g1), Farbe(g2), g0, g1, g2);
            }
        }
    }

    /// <summary>Gegenprobe P12-640 Runde 4: umgeklappte Vierecke enger Wegkurven wie bis dahin (nur Tests, je Ablauf).</summary>
    public static bool WegKurveAltFuerTests { get => WegKurveAlt.Value; set => WegKurveAlt.Value = value; }
    private static readonly AsyncLocal<bool> WegKurveAlt = new();

    /// <summary>Ein Streifen: Oberseite (und bei Hoehe Seiten und Enden) entlang des Linienzugs, Ecken auf Gehrung.</summary>
    public void Hinzu(Streifen s)
    {
        if (s.Punkte.Count < 2)
        {
            return;
        }
        var n = Kurve.Normalen(s.Punkte);
        var halb = s.Breite / 2;
        var links = new List<Vector2>();
        var rechts = new List<Vector2>();
        for (var i = 0; i < s.Punkte.Count; i++)
        {
            var q = n[i].Quer * (halb * n[i].Faktor);
            links.Add(s.Punkte[i] + q);
            rechts.Add(s.Punkte[i] - q);
        }
        if (s.Hoehen is { } hh)
        {
            // Welle A 1.50.0: geneigte Oberseite (Weg an der Tuer); Normale aus der Neigung, nach oben gerichtet
            for (var i = 0; i + 1 < s.Punkte.Count; i++)
            {
                var a = new Vector3(rechts[i].X, hh[i], rechts[i].Y);
                var b = new Vector3(links[i].X, hh[i], links[i].Y);
                var c = new Vector3(links[i + 1].X, hh[i + 1], links[i + 1].Y);
                var d = new Vector3(rechts[i + 1].X, hh[i + 1], rechts[i + 1].Y);
                var nn = Vector3.Cross(c - b, a - b);
                nn = nn.LengthSquared() > 1e-12f ? Vector3.Normalize(nn) : Vector3.UnitY;
                // Bildpruefung P12-640 Runde 4 (Talheim, Betriebswerkstatt: heller Faecher statt Pflaster vor der Tuer): in einer engen
                // Kurve (Radius unter der halben Breite) kreuzen sich die inneren Ecken, das Viereck klappt um und seine Normale liegt
                // fast waagerecht; dann bekam es keine Pflaster-Marke und hellen Glanz. Der Weg steigt hoechstens wenige Grad: nach oben
                if (MathF.Abs(nn.Y) < 0.9f && !WegKurveAlt.Value)
                {
                    nn = Vector3.UnitY;
                }
                Flaeche(a, b, c, d, s.Farbe, nn.Y < 0 ? -nn : nn);
            }
            return;
        }
        var hoch = s.Oben - s.Unten > 1e-5f;
        Vector3 O(Vector2 p) => new(p.X, s.Oben, p.Y);
        Vector3 U(Vector2 p) => new(p.X, s.Unten, p.Y);
        for (var i = 0; i + 1 < s.Punkte.Count; i++)
        {
            Flaeche(O(rechts[i]), O(links[i]), O(links[i + 1]), O(rechts[i + 1]), s.Farbe, Vector3.UnitY);
            if (hoch)
            {
                var seite = s.Farbe * 0.85f;
                Flaeche(U(links[i]), U(links[i + 1]), O(links[i + 1]), O(links[i]), seite, null);
                Flaeche(U(rechts[i + 1]), U(rechts[i]), O(rechts[i]), O(rechts[i + 1]), seite, null);
            }
        }
        if (hoch)
        {
            Flaeche(U(rechts[0]), U(links[0]), O(links[0]), O(rechts[0]), s.Farbe * 0.85f, null);
            Flaeche(U(links[^1]), U(rechts[^1]), O(rechts[^1]), O(links[^1]), s.Farbe * 0.85f, null);
        }
    }

    /// <summary>
    /// S 0.8.0 (Weisung P12-47): eine flache Flaeche am Boden (Teich, Ufer) in Dreiecken (<see cref="Wasser.Dreiecke"/>),
    /// Normale nach oben, Faerbung wie bei den Streifen (Winter, Nacht wie der Boden).
    /// </summary>
    public void Hinzu(Bodenflaeche f)
    {
        var p = f.Punkte;
        if (p.Count < 3)
        {
            return;
        }
        var farbe = Faerbung is { } faerbung ? faerbung(f.Farbe, 1f, f.Hoehe) : f.Farbe;
        foreach (var (ia, ib, ic) in Wasser.Dreiecke(p))
        {
            // gegen den Uhrzeigersinn in (x, z) zeigt das Kreuzprodukt nach unten: b und c tauschen (Normale nach oben)
            var basis = (uint)AnzahlEcken;
            Ecke(new Vector3(p[ia].X, f.Hoehe, p[ia].Y), Vector3.UnitY, farbe, f.Farbe);
            Ecke(new Vector3(p[ic].X, f.Hoehe, p[ic].Y), Vector3.UnitY, farbe, f.Farbe);
            Ecke(new Vector3(p[ib].X, f.Hoehe, p[ib].Y), Vector3.UnitY, farbe, f.Farbe);
            _indizes.AddRange((ReadOnlySpan<uint>)[basis, basis + 1, basis + 2]);
        }
    }

    /// <summary>
    /// Welle A 0.66.0 (Gelaende): ein Gitter mit gemeinsamen Ecken (Punkte, Normalen, Dreiecke als Indizes in die Punkte),
    /// eine Farbe; die Faerbung des Netzes wirkt je Ecke (Betrag der Normale nach oben, Hoehe), wie bei den Flaechen.
    /// </summary>
    public void HinzuGitter(IReadOnlyList<Vector3> punkte, IReadOnlyList<Vector3> normalen, Vector3 farbe, IReadOnlyList<uint> indizes)
    {
        var basis = (uint)AnzahlEcken;
        for (var i = 0; i < punkte.Count; i++)
        {
            var n = normalen[i];
            Ecke(punkte[i], n, Faerbung is { } f ? f(farbe, n.Y, punkte[i].Y) : farbe, farbe);
        }
        foreach (var i in indizes)
        {
            _indizes.Add(basis + i);
        }
    }

    /// <summary>Viereck mit fester Normale (oben) oder aus den Ecken; ohne Flaeche (entartet) nichts.</summary>
    private void Flaeche(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 farbe, Vector3? normale)
    {
        var kreuz = Vector3.Cross(b - a, c - a);
        if (kreuz.LengthSquared() < 1e-14f)
        {
            kreuz = Vector3.Cross(c - a, d - a);
            if (kreuz.LengthSquared() < 1e-14f)
            {
                return;
            }
        }
        var n = normale ?? Vector3.Normalize(kreuz);
        var sommer = farbe;
        if (Faerbung is { } f)
        {
            farbe = f(farbe, n.Y, (a.Y + b.Y + c.Y + d.Y) / 4);
        }
        var basis = (uint)AnzahlEcken;
        foreach (var p in (Vector3[])[a, b, c, d])
        {
            Ecke(p, n, farbe, sommer);
        }
        _indizes.AddRange((ReadOnlySpan<uint>)[basis, basis + 1, basis + 2, basis, basis + 2, basis + 3]);
    }

    private void Satteldach(Teil t)
    {
        var laengsX = t.X2 - t.X1 >= t.Z2 - t.Z1;
        var f = t.Farbe;
        if (laengsX)
        {
            var mz = (t.Z1 + t.Z2) / 2;
            Vector3 l1 = new(t.X1, t.Y1, t.Z1), l2 = new(t.X1, t.Y1, t.Z2), r1 = new(t.X2, t.Y1, t.Z1), r2 = new(t.X2, t.Y1, t.Z2);
            Vector3 fl = new(t.X1, t.Y2, mz), fr = new(t.X2, t.Y2, mz);
            Viereck(l2, r2, fr, fl, f);       // vordere Dachflaeche
            Viereck(r1, l1, fl, fr, f);       // hintere Dachflaeche
            Dreieck(l1, l2, fl, f * 0.9f);    // Giebel links
            Dreieck(r2, r1, fr, f * 0.9f);    // Giebel rechts
        }
        else
        {
            var mx = (t.X1 + t.X2) / 2;
            Vector3 v1 = new(t.X1, t.Y1, t.Z2), v2 = new(t.X2, t.Y1, t.Z2), h1 = new(t.X1, t.Y1, t.Z1), h2 = new(t.X2, t.Y1, t.Z1);
            Vector3 fv = new(mx, t.Y2, t.Z2), fh = new(mx, t.Y2, t.Z1);
            Viereck(h1, v1, fv, fh, f);       // linke Dachflaeche
            Viereck(v2, h2, fh, fv, f);       // rechte Dachflaeche
            Dreieck(v1, v2, fv, f * 0.9f);    // Giebel vorne
            Dreieck(h2, h1, fh, f * 0.9f);    // Giebel hinten
        }
    }

    private void Band(Teil t)
    {
        var richtung = new Vector2(t.X2 - t.X1, t.Z2 - t.Z1);
        if (richtung.LengthSquared() < 1e-12f)
        {
            return;
        }
        var quer = Vector2.Normalize(new Vector2(-richtung.Y, richtung.X)) * (t.Y2 / 2);
        Vector3 Ecke(float x, float z, Vector2 q) => new(x + q.X, t.Y1, z + q.Y);
        var a = Ecke(t.X1, t.Z1, -quer);
        var b = Ecke(t.X1, t.Z1, quer);
        var c = Ecke(t.X2, t.Z2, quer);
        var d = Ecke(t.X2, t.Z2, -quer);
        // Normale nach oben: Reihenfolge so waehlen, dass das Kreuzprodukt +Y zeigt
        if (Vector3.Cross(b - a, c - a).Y < 0)
        {
            (b, d) = (d, b);
        }
        Viereck(a, b, c, d, t.Farbe);
    }

    private void Viereck(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 farbe)
    {
        var n = Vector3.Normalize(Vector3.Cross(b - a, c - a));
        var sommer = farbe;
        if (Faerbung is { } f)
        {
            farbe = f(farbe, n.Y, (a.Y + b.Y + c.Y + d.Y) / 4);
        }
        var basis = (uint)AnzahlEcken;
        foreach (var p in (Vector3[])[a, b, c, d])
        {
            Ecke(p, n, farbe, sommer);
        }
        _indizes.AddRange((ReadOnlySpan<uint>)[basis, basis + 1, basis + 2, basis, basis + 2, basis + 3]);
    }

    /// <summary>
    /// Welle A 0.92.0 (Ich-Sicht): neues Netz nur mit den Dreiecken, deren Ecken alle hoechstens auf Hoehe <paramref name="hoehe"/>
    /// liegen (die eigene Figur ohne Kopf, Haar und Kopfbedeckung). Dieses Netz bleibt unveraendert.
    /// </summary>
    public Netz Unterhalb(float hoehe)
    {
        var neu = new Netz();
        neu._ecken.AddRange(_ecken);
        for (var i = 0; i + 2 < _indizes.Count; i += 3)
        {
            uint a = _indizes[i], b = _indizes[i + 1], c = _indizes[i + 2];
            if (_ecken[((int)a * Zahlen) + 1] <= hoehe && _ecken[((int)b * Zahlen) + 1] <= hoehe && _ecken[((int)c * Zahlen) + 1] <= hoehe)
            {
                neu._indizes.AddRange((ReadOnlySpan<uint>)[a, b, c]);
            }
        }
        return neu;
    }

    /// <summary>
    /// Weisung P12-302: die Dreiecke dieses Netzes, deren Ecken in <paramref name="bezug"/> (gleiche Ecken und Dreiecke, z. B. die
    /// stehende Figur zu einem Bild der Bewegung) alle hoechstens <paramref name="hoehe"/> hoch liegen; gezeigt an ihrer Lage hier.
    /// </summary>
    public Netz UnterhalbIn(Netz bezug, float hoehe)
    {
        if (bezug.AnzahlEcken != AnzahlEcken || bezug._indizes.Count != _indizes.Count)
        {
            throw new ArgumentException("Bezug hat andere Ecken oder Dreiecke", nameof(bezug));
        }
        var neu = new Netz();
        neu._ecken.AddRange(_ecken);
        var b = bezug._ecken;
        for (var i = 0; i + 2 < _indizes.Count; i += 3)
        {
            uint x = bezug._indizes[i], y = bezug._indizes[i + 1], z = bezug._indizes[i + 2];
            if (b[((int)x * Zahlen) + 1] <= hoehe && b[((int)y * Zahlen) + 1] <= hoehe && b[((int)z * Zahlen) + 1] <= hoehe)
            {
                neu._indizes.AddRange((ReadOnlySpan<uint>)[_indizes[i], _indizes[i + 1], _indizes[i + 2]]);
            }
        }
        return neu;
    }

    /// <summary>Ein fertiges Netz an seiner Lage einfuegen (Schaufensterpuppe mit Kleidung).</summary>
    public void Hinzu(Netz andere, Matrix4x4 lage)
    {
        var basis = (uint)AnzahlEcken;
        var e = andere._ecken;
        for (var i = 0; i < e.Count; i += Zahlen)
        {
            var p = Vector3.Transform(new Vector3(e[i], e[i + 1], e[i + 2]), lage);
            var n = Vector3.Normalize(Vector3.TransformNormal(new Vector3(e[i + 3], e[i + 4], e[i + 5]), lage));
            var f = new Vector3(e[i + 6], e[i + 7], e[i + 8]);
            Ecke(p, n, f, andere._sommer is { } so && i / Zahlen < so.Count ? so[i / Zahlen] : f);
        }
        foreach (var j in andere._indizes)
        {
            _indizes.Add(basis + j);
        }
    }

    private void Dreieck(Vector3 a, Vector3 b, Vector3 c, Vector3 farbe) => Dreieck(a, b, c, farbe, farbe, farbe);

    /// <summary>Weisung P12-50: ein Dreieck mit einer Farbe je Ecke (die Grafikkarte verlaeuft dazwischen).</summary>
    private void Dreieck(Vector3 a, Vector3 b, Vector3 c, Vector3 fa, Vector3 fb, Vector3 fc) => Dreieck(a, b, c, fa, fb, fc, fa, fb, fc);

    /// <summary>Wie oben, mit der Sommerfarbe je Ecke (<see cref="Sommerfarben"/>).</summary>
    private void Dreieck(Vector3 a, Vector3 b, Vector3 c, Vector3 fa, Vector3 fb, Vector3 fc, Vector3 sa, Vector3 sb, Vector3 sc)
    {
        var n = Vector3.Normalize(Vector3.Cross(b - a, c - a));
        var basis = (uint)AnzahlEcken;
        Ecke(a, n, fa, sa);
        Ecke(b, n, fb, sb);
        Ecke(c, n, fc, sc);
        _indizes.AddRange((ReadOnlySpan<uint>)[basis, basis + 1, basis + 2]);
    }

    /// <summary>Welle A 0.70.0: Ecken ab <paramref name="von"/> um die Hochachse durch <paramref name="mitte"/> drehen (Grad, Uhrzeigersinn von oben).</summary>
    private void DrehenAb(int von, Vector2 mitte, float grad)
    {
        var (sin, cos) = Math.SinCos(grad * Math.PI / 180);
        for (var e = von * Zahlen; e < _ecken.Count; e += Zahlen)
        {
            double dx = _ecken[e] - mitte.X, dz = _ecken[e + 2] - mitte.Y;
            _ecken[e] = (float)(mitte.X + (dx * cos) - (dz * sin));
            _ecken[e + 2] = (float)(mitte.Y + (dx * sin) + (dz * cos));
            double nx = _ecken[e + 3], nz = _ecken[e + 5];
            _ecken[e + 3] = (float)((nx * cos) - (nz * sin));
            _ecken[e + 5] = (float)((nx * sin) + (nz * cos));
        }
    }

    /// <summary>Welle G5b (Uferrand b): Ecken der Uferraender (Bereiche) und welche davon aussen (Wiese) liegen.</summary>
    private readonly List<(int Von, int Bis)> _raender = [];
    private readonly HashSet<int> _randAussen = [];

    /// <summary>
    /// Welle G5b (Uferrand b, Weisung P12-597): ein flaches Band auf <paramref name="hoehe"/> von <paramref name="r"/>.Innen
    /// (Farbe <paramref name="innen"/>) nach aussen (Farbe <paramref name="aussen"/>), Farbe je Ecke (Faerbung wie bei den
    /// Flaechen). Die Marken setzt <see cref="BodenMarkieren"/> (zwei je Ecke, Mischung im Shader).
    /// </summary>
    public void HinzuRand(Uferrand r, float hoehe, Vector3 innen, Vector3 aussen)
    {
        var n = Math.Min(r.Innen.Count, r.Aussen.Count);
        if (n < 2)
        {
            return;
        }
        var fi = Faerbung is { } f1 ? f1(innen, 1f, hoehe) : innen;
        var fa = Faerbung is { } f2 ? f2(aussen, 1f, hoehe) : aussen;
        var von = AnzahlEcken;
        Vector3 I(int i) => new(r.Innen[i % n].X, hoehe, r.Innen[i % n].Y);
        Vector3 A(int i) => new(r.Aussen[i % n].X, hoehe, r.Aussen[i % n].Y);
        for (var i = 0; i < (r.Geschlossen ? n : n - 1); i++)
        {
            // je Viereck zwei Dreiecke, Normale nach oben (Reihenfolge je nach Umlaufsinn)
            foreach (var (p, aus) in (ReadOnlySpan<(Vector3, bool)>)[(I(i), false), (A(i), true), (A(i + 1), true), (I(i), false), (A(i + 1), true), (I(i + 1), false)])
            {
                if (aus)
                {
                    _randAussen.Add(AnzahlEcken);
                }
                Ecke(p, Vector3.UnitY, aus ? fa : fi, aus ? aussen : innen);
            }
            var b = (uint)AnzahlEcken - 6;
            _indizes.AddRange((ReadOnlySpan<uint>)[b, b + 1, b + 2, b + 3, b + 4, b + 5]);
            for (var k = 0; k < 2; k++)
            {
                var j = (int)b + (k * 3);
                var q0 = new Vector3(_ecken[j * Zahlen], 0, _ecken[(j * Zahlen) + 2]);
                var q1 = new Vector3(_ecken[(j + 1) * Zahlen], 0, _ecken[((j + 1) * Zahlen) + 2]);
                var q2 = new Vector3(_ecken[(j + 2) * Zahlen], 0, _ecken[((j + 2) * Zahlen) + 2]);
                if (Vector3.Cross(q1 - q0, q2 - q0).Y < 0)
                {
                    // Umlauf drehen: zweite und dritte Ecke tauschen (Index), damit die Flaeche nach oben zeigt
                    (_indizes[_indizes.Count - 6 + (k * 3) + 1], _indizes[_indizes.Count - 6 + (k * 3) + 2]) =
                        (_indizes[_indizes.Count - 6 + (k * 3) + 2], _indizes[_indizes.Count - 6 + (k * 3) + 1]);
                }
            }
        }
        _raender.Add((von, AnzahlEcken));
    }

    private void Ecke(Vector3 p, Vector3 n, Vector3 farbe) => Ecke(p, n, farbe, farbe);

    private void Ecke(Vector3 p, Vector3 n, Vector3 farbe, Vector3 sommer)
    {
        _ecken.AddRange((ReadOnlySpan<float>)[p.X, p.Y, p.Z, n.X, n.Y, n.Z, farbe.X, farbe.Y, farbe.Z]);
        _sommer?.Add(sommer);
    }

    /// <summary>
    /// A 1.52.0 (P12-682): Farbe jeder Ecke wie im Sommer (vor Schnee und Laub der Jahreszeit, mit der Nachtmarke), nur waehrend ein
    /// Hausnetz gebaut wird (<see cref="SommerfarbenMerken"/> bis <see cref="SommerfarbenVergessen"/>). Die Modellfarbe je Dreieck der
    /// Baupruefung (<see cref="Baupruefung.UrMerken"/>) kommt daraus: dieselben Flaechen, Kaesten und Deckungen in jeder Jahreszeit.
    /// </summary>
    private List<Vector3>? _sommer;

    /// <summary>Ab jetzt die Sommerfarbe jeder neuen Ecke mitfuehren (nur auf einem leeren Netz).</summary>
    public void SommerfarbenMerken()
    {
        if (AnzahlEcken != 0)
        {
            throw new InvalidOperationException("Sommerfarben nur auf einem leeren Netz");
        }
        _sommer = [];
    }

    /// <summary>Sommerfarben nicht mehr mitfuehren (nach <see cref="Baupruefung.UrMerken"/>).</summary>
    public void SommerfarbenVergessen() => _sommer = null;

    /// <summary>Die Sommerfarben je Ecke, null ohne <see cref="SommerfarbenMerken"/>.</summary>
    internal IReadOnlyList<Vector3>? Sommerfarben => _sommer;

    /// <summary>
    /// Phase 8 W10 (Nico 3b): Marke "leuchtet nachts" auf die Farbe der Ecken von <paramref name="von"/> bis vor
    /// <paramref name="bis"/> (alle drei Anteile + <see cref="Nachtlicht.Marke"/>). Der Shader zieht sie ab; am Tag
    /// sieht die Flaeche aus wie vorher, nachts mischt er sie zum Lampenlicht. Ecken mit Schnee bleiben ohne Marke.
    /// </summary>
    public void Leuchten(int von, int bis)
    {
        for (var e = von; e < bis; e++)
        {
            var i = (e * Zahlen) + 6;
            if (_sommer is { } so && e < so.Count)
            {
                // im Sommer leuchtet jede Scheibe (ohne Schnee)
                so[e] += new Vector3(Nachtlicht.Marke);
            }
            if (_ecken[i] >= Jahreszeitfarben.SchneeMarke - 0.5f)
            {
                continue;   // Schnee auf dem Fensterbrett leuchtet nicht
            }
            _ecken[i] += Nachtlicht.Marke;
            _ecken[i + 1] += Nachtlicht.Marke;
            _ecken[i + 2] += Nachtlicht.Marke;
        }
    }

    /// <summary>
    /// A 1.54.0 (Weisung H-05, Weg a3): die Leuchtmarke dieser Ecken wieder abziehen (Gegenstueck zu <see cref="Leuchten"/>, Ecken
    /// ohne Marke bleiben), auch in den Sommerfarben und in der Modellfarbe der Baupruefung je Dreieck (<see cref="Baupruefung.Ur"/>)
    /// der Dreiecke, deren drei Ecken dazu gehoeren.
    /// </summary>
    internal void Ausloeschen(IReadOnlyList<int> ecken)
    {
        if (ecken.Count == 0)
        {
            return;
        }
        var menge = new HashSet<int>(ecken);
        // Ecken, die die Schritte des Baus aus einer ausgeschalteten kopiert haben (Kopien von Kopien in der Reihenfolge des Baus)
        foreach (var (neu, quelle) in _kopien ?? [])
        {
            if (menge.Contains(quelle))
            {
                menge.Add(neu);
            }
        }
        foreach (var e in menge)
        {
            var i = (e * Zahlen) + 6;
            if (_sommer is { } so && e < so.Count && so[e].X >= Nachtlicht.Marke - 0.5f)
            {
                so[e] -= new Vector3(Nachtlicht.Marke);
            }
            if (_ecken[i] >= Nachtlicht.Marke - 0.5f)
            {
                _ecken[i] -= Nachtlicht.Marke;
                _ecken[i + 1] -= Nachtlicht.Marke;
                _ecken[i + 2] -= Nachtlicht.Marke;
            }
        }
        if (Baupruefung.Ur.TryGetValue(this, out var ur))
        {
            for (var d = 0; d < ur.Length && (d * 3) + 2 < _indizes.Count; d++)
            {
                if (ur[d].X >= Nachtlicht.Marke - 0.5f && menge.Contains((int)_indizes[d * 3]) && menge.Contains((int)_indizes[(d * 3) + 1])
                    && menge.Contains((int)_indizes[(d * 3) + 2]))
                {
                    ur[d] -= new Vector3(Nachtlicht.Marke);
                }
            }
        }
    }

    /// <summary>
    /// A 1.54.0 (Weisung H-05, Weg a3): Kopien von Ecken (neue Ecke, Quelle) waehrend der Schritte eines Hausnetzes, damit
    /// <see cref="Ausloeschen"/> auch die Kopien einer ausgeschalteten Scheibe findet; null = nicht gemerkt.
    /// </summary>
    private List<(int Neu, int Quelle)>? _kopien;

    /// <summary>Ab jetzt jede Kopie einer Ecke merken (<see cref="Ausloeschen"/>).</summary>
    internal void KopienMerken() => _kopien = [];

    /// <summary>Gemerkte Kopien nicht mehr fuehren (nach dem Licht).</summary>
    internal void KopienVergessen() => _kopien = null;

    /// <summary>Die gemerkten Kopien (neue Ecke, Quelle), null ohne <see cref="KopienMerken"/>.</summary>
    internal IReadOnlyList<(int Neu, int Quelle)>? Kopien => _kopien;

    private void Kopie(int neu, int quelle) => _kopien?.Add((neu, quelle));

    /// <summary>
    /// A 1.54.0 (H-05 Schritt 2): das ganze Netz um <paramref name="r"/> verschieben (Ecken, Orte der geteilten Dreiecke, Zellen);
    /// aus Hauskoordinaten an den Ort des Hauses. r = 0 aendert nichts.
    /// </summary>
    internal void Verschieben(Vector3 r)
    {
        if (r == Vector3.Zero)
        {
            return;
        }
        for (var i = 0; i < _ecken.Count; i += Zahlen)
        {
            // nur waagerecht (r.Y ist immer 0; y + 0 machte aus -0 eine +0)
            _ecken[i] += r.X;
            _ecken[i + 2] += r.Z;
        }
        if (StossGanz is { } ganz)
        {
            foreach (var k in ganz.Keys.ToList())
            {
                var (a, b, c) = ganz[k];
                ganz[k] = (Waagerecht(a, r), Waagerecht(b, r), Waagerecht(c, r));
            }
        }
        if (Zellen is { } zellen)
        {
            Zellen = [.. zellen.Select(z => z with { Mitte = Waagerecht(z.Mitte, r) })];
        }
    }

    private static Vector3 Waagerecht(Vector3 p, Vector3 r) => new(p.X + r.X, p.Y, p.Z + r.Z);

    /// <summary>Ort der Ecke Nummer <paramref name="e"/>.</summary>
    public Vector3 Ort(int e) => new(_ecken[e * Zahlen], _ecken[(e * Zahlen) + 1], _ecken[(e * Zahlen) + 2]);

    /// <summary>Normale der Ecke Nummer <paramref name="e"/>.</summary>
    /// <summary>
    /// Welle D1 (Teil A Sichtkegel): Kugel um alle Ecken (Mitte des umschliessenden Kastens, halbe Diagonale); leeres Netz =
    /// Halbmesser -1 (nie im Bild).
    /// </summary>
    public (Vector3 Mitte, float Halb) Kugel()
    {
        if (AnzahlEcken == 0)
        {
            return (Vector3.Zero, -1f);
        }
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        for (var e = 0; e < AnzahlEcken; e++)
        {
            var p = new Vector3(_ecken[e * Zahlen], _ecken[(e * Zahlen) + 1], _ecken[(e * Zahlen) + 2]);
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }
        return ((min + max) / 2, (max - min).Length() / 2);
    }

    public Vector3 Normale(int e) => new(_ecken[(e * Zahlen) + 3], _ecken[(e * Zahlen) + 4], _ecken[(e * Zahlen) + 5]);

    /// <summary>Farbe der Ecke Nummer <paramref name="e"/> (mit Marken).</summary>
    public Vector3 FarbeAn(int e) => new(_ecken[(e * Zahlen) + 6], _ecken[(e * Zahlen) + 7], _ecken[(e * Zahlen) + 8]);
}
