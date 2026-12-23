using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.51.0 (Weisungen P12-638 bis P12-644, Nico 04.12.2026: "A1 + A2 und B1 + B2 nehmen wir", "Alles auch abwechselnd",
/// Verteilung P12-382 "a) Ja, so wie im Bild"): eigene Tannen nach Nicos Vorbild (Korea-Tanne: dichter, breiter, geschlossener
/// Kegel aus vielen kleinen Lagen mit gezacktem Rand, kurze gerade Spitze, sattes Mittelgruen) statt der Nadelbaum-Modelle.
/// <list type="bullet">
/// <item>Arten: A1 "fein" (viele flache Lagen, 12 Zacken) und A2 "Bueschel" (weniger Lagen, 16 tiefe Zacken), Zweige bis zum
/// Boden; B1 und B2 gleich mit einem kurzen Stueck Stamm. Dazu je Baum Schnee leicht oder mehr und Form wie das Vorbild
/// (breiter, niedriger) oder Hoehe wie heute (schlanker). Saeulenbaeume (tree_large, tree_small) bleiben schmale Saeulen.</item>
/// <item>"Nie mehr!": jedes Ersatzmodell hat hoechstens so viele Dreiecke wie das Original (die Zahl der Lagen folgt daraus,
/// mehr wirft einen Fehler); die Summe und jede Stufe pruefen Tests.</item>
/// <item>Zuteilung fest nach dem Platz des Baums (<see cref="Verteilen"/>), Spiel und Werkzeug gleich, nie zufaellig.</item>
/// </list>
/// Farbe: Marke <see cref="Nadel"/> (+2 mehr Schnee), im Gruen nach der Marke u (0 tief innen, 1 Spitze des Bueschels), Rot/Blau
/// die Richtung nach aussen (glatte Normale im Shader); Ton, Nadel-Textur und Jahreszeit macht der Shader. Ohne Texturen (ohne
/// Grafikchip) zeichnet er dieselben Farben ohne Nadelbild. Gleiche Farbe fuer jede Tanne eines Ersatzmodells (Instancing).
/// </summary>
public static class Tannenersatz
{
    /// <summary>Marke Nadelflaeche (gleich <see cref="Texturen.Tanne"/>).</summary>
    public const int Nadel = Texturen.Tanne;

    /// <summary>Die vier Arten (Nico 04.12.2026 11:55 MEZ): 11 = A1, 12 = A2, 21 = B1, 22 = B2.</summary>
    public static readonly int[] Arten = [11, 12, 21, 22];

    /// <summary>Gegenprobe: Tannen wie bis A 1.50.0 (nur Tests und Vergleichsbilder, je Ablauf).</summary>
    public static bool AusFuerTests { get => Aus.Value; set => Aus.Value = value; }

    private static readonly AsyncLocal<bool> Aus = new();

    /// <summary>
    /// Gegenprobe P12-1046 Punkt 1: Saeulen mit der alten runden Schnee-Kappe (4 Seiten, breiter als die oberste Lage, schwebt);
    /// nur Tests und Vergleichsbilder, je Ablauf.
    /// </summary>
    public static bool KappeAltFuerTests { get => KappeAlt.Value; set => KappeAlt.Value = value; }

    private static readonly AsyncLocal<bool> KappeAlt = new();

    /// <summary>Kennung der Schnee-Kappe einer Saeule: Gruen 255 in der Eckfarbe, im Netz Marke + <see cref="KappeZusatz"/>.</summary>
    public const int KappeZusatz = 14;

    /// <summary>Werden Tannen ersetzt (immer, ausser in der Gegenprobe)?</summary>
    public static bool An => !Aus.Value;

    /// <summary>Name der Art fuer Bilder und Pruefungen ("A1", "B2").</summary>
    public static string Name(int art) => (art / 10 == 1 ? "A" : "B") + (art % 10).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Nadelbaum-Modelle der Stadt 1 (Weisung P12-626 und P12-614).</summary>
    public static bool IstTanne(string name) => IstTanneOhneZusatz(Grundname(name));

    /// <summary>Name ohne Zusatz ("wd-tree_4_a#W", das gemeinsame Netz einer Art, -> "wd-tree_4_a").</summary>
    public static string Grundname(string name) => name.IndexOf('#', StringComparison.Ordinal) is >= 0 and var i ? name[..i] : name;

    /// <summary>
    /// Wahl je Baum nach der Lage, gleich im Shader (<c>StadtFlaeche.Instanzen</c>, uTanne*): ganze Achtel der Lage, Bit 12 =
    /// mehr Schnee, Bit 13 = Hoehe wie heute. Ganzzahlig, damit Rechner und Grafikkarte gleich rechnen.
    /// </summary>
    public static uint LageHash(float x, float z, uint saat)
    {
        var qx = (int)MathF.Floor((x * 8f) + 0.5f);
        var qz = (int)MathF.Floor((z * 8f) + 0.5f);
        var h = unchecked(((uint)qx * 73856093u) ^ ((uint)qz * 19349663u));
        return unchecked((h + saat) * 2654435761u);
    }

    /// <summary>
    /// Feste Saat von <see cref="LageHash"/>: unter 0..255 die, bei der in Stadt 1 die meisten naechsten Nachbarn der grossen
    /// Gruppen in Schnee und Form verschieden sind (gesucht fuer Meldung P12-382, von Nico so freigegeben, P12-644).
    /// </summary>
    public const uint Saat = 45;

    /// <summary>Mehr Schnee (Bit 12) und Hoehe wie heute (Bit 13) nach der Lage.</summary>
    public static (bool Mehr, bool Schlank) NachLage(float x, float z)
    {
        var h = LageHash(x, z, Saat);
        return (((h >> 12) & 1) == 1, ((h >> 13) & 1) == 1);
    }

    /// <summary>
    /// Streckung (Breite, Hoehe, Fuss) des gemeinsamen Netzes einer Art fuer "Hoehe wie heute" (<see cref="FuerSatz"/>); null
    /// fuer alle anderen Modelle (die Grafikkarte waehlt dann nichts).
    /// </summary>
    public static Vector3? Streckung(string modell)
    {
        lock (Vorrat)
        {
            return StreckungVon.TryGetValue(modell, out var s) ? s : null;
        }
    }

    private static bool IstTanneOhneZusatz(string name) =>
        name.StartsWith("gy-pine", StringComparison.Ordinal) || name.StartsWith("wd-tree_4_a", StringComparison.Ordinal)
        || name == "tree_large" || name == "tree_small";

    private static readonly Dictionary<(string, int), GrafikModell> Vorrat = [];
    private static readonly HashSet<GrafikModell> Eigen = [];
    private static readonly Dictionary<GrafikModell, GrafikModell> Original = [];
    private static readonly Dictionary<GrafikModell, int> ArtVon = [];
    private static readonly HashSet<GrafikModell> MehrVon = [];
    private static readonly HashSet<GrafikModell> SchlankVon = [];
    private static readonly Dictionary<string, Vector3> StreckungVon = [];

    /// <summary>
    /// Feste Wahl jeder Tanne der Stadt (P12-642 Punkt 2 mit Nachtrag, freigegeben P12-644), nach ihrem Platz: der Reihe nach
    /// (nach x, dann z) bekommt jeder Baum Art, Schnee und Form, die mit seinen schon zugeteilten Nachbarn (Abstand bis 4, naeher
    /// zaehlt mehr) am wenigsten uebereinstimmen; bei Gleichstand entscheidet ein fester Wert aus der Lage. Grosse Gruppen gleicher
    /// Modelle (ab <see cref="Instanzen.MindestLagen"/>) behalten eine Art (sonst zerfiele ihr gemeinsames Zeichnen, Messung P12-642:
    /// +3 750 Dreiecke), fest je Baumart (<see cref="GrosseArt"/>), Schnee und Form dort nach <see cref="NachLage"/>. Gleiche Stadt = gleiche Wahl, Spiel und Werkzeug gleich.
    /// Die Namen der Stuecke bleiben (Pruefungen, Laternen, Licht und Tueren sehen die heutigen Modelle); nur das Zeichnen nimmt
    /// den Ersatz (<see cref="StadtSzene.Zeichenmodell"/>).
    /// </summary>
    public static Dictionary<Vector2, Wahl> Verteilen(IReadOnlyList<ModellStueck> stuecke, IReadOnlyList<ModellStueck>? baeume)
    {
        var ergebnis = new Dictionary<Vector2, Wahl>();
        var alle = new List<(IReadOnlyList<ModellStueck> Liste, int Nr, Vector2 Ort)>();
        foreach (var liste in new IReadOnlyList<ModellStueck>?[] { stuecke, baeume })
        {
            for (var i = 0; liste is not null && i < liste.Count; i++)
            {
                if (IstTanne(liste[i].Name))
                {
                    alle.Add((liste, i, new Vector2(liste[i].Lage.M41, liste[i].Lage.M43)));
                }
            }
        }
        alle.Sort((a, b) => a.Ort.X != b.Ort.X ? a.Ort.X.CompareTo(b.Ort.X) : a.Ort.Y.CompareTo(b.Ort.Y));
        // Gruppen, die heute gemeinsam gezeichnet werden (ab Instanzen.MindestLagen gleiche Modelle), bleiben EINE Art: sonst
        // zerfallen sie in kleine Gruppen ohne Instancing (Messung P12-642: +3 750 Dreiecke im Nahbild). Die Art ist fest je
        // Baumart (GrosseArt); alle anderen Tannen je Baum verschieden von ihren Nachbarn
        var gross = alle.GroupBy(x => Grundname(x.Liste[x.Nr].Name)).Where(g => g.Count() >= Instanzen.MindestLagen)
            .Select(g => g.Key).OrderBy(n => n, StringComparer.Ordinal).ToList();
        var gesetzt = new List<(Vector2 Ort, int Art, bool Mehr, bool Schlank)>();
        var frei = new List<(IReadOnlyList<ModellStueck> Liste, int Nr, Vector2 Ort)>();
        foreach (var (liste, nr, ort) in alle)
        {
            var name = Grundname(liste[nr].Name);
            var g = gross.IndexOf(name);
            if (g < 0)
            {
                frei.Add((liste, nr, ort));
                continue;
            }
            // grosse Gruppe: eine Art, Schnee und Form nach der Lage (wie die Grafikkarte im gemeinsamen Netz)
            var fest = ArtNachReihe.Value ? ArtenNachReihe[g % ArtenNachReihe.Length] : GrosseArt(name);
            var (mehr, schlank) = NachLage(ort.X, ort.Y);
            gesetzt.Add((ort, fest, mehr, schlank));
            ergebnis[ort] = new Wahl(fest, mehr, schlank);
        }
        foreach (var (liste, nr, ort) in frei)
        {
            // Art, Schnee und Form je Baum: am wenigsten gleich mit den schon zugeteilten Nachbarn (Abstand bis 4, naeher
            // zaehlt mehr; gleiche Art 1, gleicher Schnee und gleiche Form je 0,5)
            (int Art, bool Mehr, bool Schlank) beste = (Arten[0], false, false);
            var besteWert = float.MaxValue;
            for (var k = 0; k < Arten.Length * 4; k++)
            {
                var wahl = (Art: Arten[k / 4], Mehr: (k & 1) == 1, Schlank: (k & 2) == 2);
                var wert = 0f;
                foreach (var (o2, a2, m2, s2) in gesetzt)
                {
                    var d = Vector2.Distance(ort, o2);
                    if (d < 4f)
                    {
                        wert += (4f - d) * ((a2 == wahl.Art ? 1f : 0f) + (m2 == wahl.Mehr ? 0.5f : 0f) + (s2 == wahl.Schlank ? 0.5f : 0f));
                    }
                }
                wert += 0.01f * Hash((int)MathF.Round(ort.X * 100), ((int)MathF.Round(ort.Y * 100) * 16) + k);
                if (wert < besteWert)
                {
                    besteWert = wert;
                    beste = wahl;
                }
            }
            gesetzt.Add((ort, beste.Art, beste.Mehr, beste.Schlank));
            ergebnis[ort] = new Wahl(beste.Art, beste.Mehr, beste.Schlank);
        }
        return ergebnis;
    }

    /// <summary>Gegenprobe (Tests): Art der grossen Gruppen wie bis S 0.84.0 nach dem Platz in der Liste aller grossen Gruppen.</summary>
    public static bool ArtNachReiheFuerTests
    {
        get => ArtNachReihe.Value;
        set => ArtNachReihe.Value = value;
    }

    private static readonly AsyncLocal<bool> ArtNachReihe = new();
    private static readonly int[] ArtenNachReihe = [11, 22, 12, 21];

    /// <summary>
    /// SL 622 (Weisung GU-45as): feste Art einer grossen Gruppe je Baumart. Bis S 0.84.0 bekam die Gruppe die Art nach ihrem Platz in
    /// der sortierten Liste ALLER grossen Gruppen der Stadt (A1, B2, A2, B1 der Reihe nach): wuchs irgendwo eine andere Baumart ueber
    /// <see cref="Instanzen.MindestLagen"/> (z. B. weil ein gedrehtes Haus eine Tanne an seiner Stelle tauscht), rutschten alle
    /// folgenden Gruppen weiter und wechselten in der ganzen Stadt ihre Art; „Haus drehen“ baute dadurch fast alle Stadtteile neu.
    /// Jetzt haengt die Art nur am eigenen Namen. Die Tabelle gibt der geltenden Stadt 1 (Fassungen 2 bis 9) und der Paket-Stadt
    /// (grosse Gruppen gy-pine, wd-tree_4_a) dieselbe Art wie bisher. In Fassung 1 (nur wd-tree_4_a gross) und der Testkarte
    /// (fuenf grosse Gruppen) wechselt wd-tree_4_a von A1 nach B2, mit ihr wenige freie Nachbar-Tannen.
    /// Unbekannte Namen (heute keine) nach einem festen Wert aus dem Namen.
    /// </summary>
    public static int GrosseArt(string grundname) => grundname switch
    {
        "gy-pine" or "gy-pine-fall" => 11,
        "gy-pine-crooked" or "gy-pine-fall-crooked" => 22,
        "tree_large" => 12,
        "tree_small" => 21,
        "wd-tree_4_a" => 22,
        _ => Arten[(int)(NameHash(grundname) % (uint)Arten.Length)],
    };

    /// <summary>Fester Wert eines Namens (FNV-1a, gleich auf jedem Rechner; string.GetHashCode wechselt je Prozess).</summary>
    private static uint NameHash(string name)
    {
        var h = 2166136261u;
        foreach (var c in name)
        {
            h = (h ^ c) * 16777619u;
        }
        return h;
    }

    /// <summary>Feste Wahl einer Tanne: Art (11, 12, 21, 22), mehr Schnee, Hoehe wie heute.</summary>
    public readonly record struct Wahl(int Art, bool Mehr, bool Schlank)
    {
        /// <summary>Kurzform fuer Bilder und Pruefungen ("A1 L V").</summary>
        public override string ToString() => Name(Art) + (Mehr ? " M" : " L") + (Schlank ? " H" : " V");
    }

    /// <summary>Schluessel einer Tanne in der Wahl: ihr Platz (x, z).</summary>
    public static Vector2 Platz(System.Numerics.Matrix4x4 lage) => new(lage.M41, lage.M43);

    /// <summary>Ersatz fuer <paramref name="original"/> ohne Zuteilung (Baum ausserhalb einer Stadt): A1, leichter Schnee, Form wie Vorbild.</summary>
    public static GrafikModell Ersatz(GrafikModell original) => Ersatz(original, Arten[0]);

    /// <summary>Ersatz in einer bestimmten Art (Mischung: je Baum fest zugeteilt, <see cref="Verteilen"/>).</summary>
    public static GrafikModell Ersatz(GrafikModell original, int art) => Ersatz(original, art, false, false, false);

    /// <summary>Ersatz mit Schnee (leicht/mehr) und Form (Vorbild/Hoehe wie heute); <paramref name="wahl"/> = W-Modell.</summary>
    public static GrafikModell Ersatz(GrafikModell original, int art, bool mehr, bool schlank, bool wahl)
    {
        var code = (art * 8) + (mehr ? 1 : 0) + (schlank ? 2 : 0) + (wahl ? 4 : 0) + (KappeAlt.Value ? 1000 : 0);
        lock (Vorrat)
        {
            if (!Vorrat.TryGetValue((original.Name, code), out var m))
            {
                m = Bauen(original, art, schlank && !wahl, (wahl ? "#W" : "") + (KappeAlt.Value ? "#KA" : ""));
                if (m.Dreiecke > original.Dreiecke)
                {
                    throw new InvalidOperationException($"Tannenersatz {Name(art)} {original.Name}: {m.Dreiecke} > {original.Dreiecke} Dreiecke");
                }
                Vorrat[(original.Name, code)] = m;
                if (mehr && !wahl)
                {
                    MehrVon.Add(m);
                }
                if (schlank && !wahl)
                {
                    SchlankVon.Add(m);
                }
                if (wahl)
                {
                    var schlankM = Bauen(original, art, true, "");
                    var w = (m.Max.X - m.Min.X) > 1e-6f ? (schlankM.Max.X - schlankM.Min.X) / (m.Max.X - m.Min.X) : 1f;
                    StreckungVon[m.Name] = new Vector3(w, (schlankM.Max.Y - schlankM.Min.Y) / (m.Max.Y - m.Min.Y), m.Min.Y);
                }
                Eigen.Add(m);
                ArtVon[m] = art;
                Original[m] = original;
            }
            return m;
        }
    }

    /// <summary>
    /// Netz fuer das gemeinsame Zeichnen (Instancing) eines Baums an <paramref name="lage"/>: entspricht Schnee und Form seines
    /// Modells der Wahl nach der Lage (<see cref="NachLage"/>, so bei den grossen Gruppen), das gemeinsame Netz seiner Art
    /// (Form wie Vorbild, leichter Schnee; Schnee und Form waehlt die Grafikkarte); sonst das Modell selbst.
    /// </summary>
    public static GrafikModell FuerSatz(GrafikModell m, System.Numerics.Matrix4x4 lage)
    {
        GrafikModell? original;
        int art;
        bool mehr, schlank;
        lock (Vorrat)
        {
            if (!Original.TryGetValue(m, out original) || !ArtVon.TryGetValue(m, out art) || StreckungVon.ContainsKey(m.Name))
            {
                return m;
            }
            mehr = MehrVon.Contains(m);
            schlank = SchlankVon.Contains(m);
        }
        return NachLage(lage.M41, lage.M43) == (mehr, schlank) ? Ersatz(original, art, false, false, true) : m;
    }

    /// <summary>Fernform-Quelle: fuer ein Ersatzmodell das Original (gleiche Grenzen, Fernform wie heute), sonst das Modell selbst.</summary>
    public static GrafikModell FuerFernform(GrafikModell m)
    {
        lock (Vorrat)
        {
            return Original.GetValueOrDefault(m, m);
        }
    }

    /// <summary>
    /// Faerbung einer Tanne (alle Jahreszeiten). Nadeln: Marke <see cref="Nadel"/> (+2 mehr Schnee), im Gruen nach
    /// der Marke 0,5 + 12 u (u = 0 tief innen .. 1 Spitze des Bueschels), Rot/Blau = Richtung vom Stamm nach aussen (cos/sin,
    /// fuer eine glatte Normale im Shader). Stamm: seine Farbe. Nie je Baum verschieden (Instancing).
    /// </summary>
    public static Modellfaerbung Faerbung(GrafikModell m, Modellfaerbung? heute)
    {
        bool eigen;
        lock (Vorrat)
        {
            eigen = Eigen.Contains(m);
        }
        var art = new byte[m.Dreiecke];
        for (var d = 0; d < m.Dreiecke; d++)
        {
            var f = m.Farben.AsSpan(d * 3, 3);
            var stamm = eigen ? f[1] < 100 : m.Name.StartsWith("gy-pine", StringComparison.Ordinal) ? f[0] == 234 && f[1] == 145 : f[1] <= f[0];
            art[d] = (byte)(stamm ? 0 : 1);
        }
        bool mehrM;
        lock (Vorrat)
        {
            mehrM = MehrVon.Contains(m);
        }
        var marke = Texturen.Marke(Nadel + (mehrM ? 2 : 0)) + 0.5f;
        return (d, grund, oben, hoehe) => art[d] switch
        {
            1 => eigen ? new Vector3(grund.X, grund.Y * 255f > 250f ? marke + KappeZusatz : marke + (12f * Math.Clamp(((grund.Y * 255f) - 100f) / 100f, 0f, 1f)), grund.Z) : new Vector3(0.5f, marke + 7f, 0.5f), // Gruen 255 = Saeulen-Kappe (P12-1046)
            _ => eigen || heute is null ? grund : heute(d, grund, oben, hoehe),
        };
    }

    // ---------------- Netz ----------------

    private sealed class Bau
    {
        public readonly List<float> Ecken = [];
        public readonly List<byte> Farben = [];
        public readonly List<byte> EckFarben = [];

        public void Dreieck(Vector3 a, Vector3 b, Vector3 c, (byte R, byte G, byte B) fa, (byte R, byte G, byte B) fb, (byte R, byte G, byte B) fc)
        {
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                Ecken.Add(p.X);
                Ecken.Add(p.Y);
                Ecken.Add(p.Z);
            }
            Farben.AddRange([fa.R, fa.G, fa.B]);
            EckFarben.AddRange([fa.R, fa.G, fa.B, fb.R, fb.G, fb.B, fc.R, fc.G, fc.B]);
        }

        public GrafikModell Fertig(string name) => new(name, [.. Ecken], [.. Farben], [.. EckFarben]);
    }

    private static readonly (byte, byte, byte) Stammfarbe = (122, 82, 52);

    /// <summary>Eckfarbe einer Nadel-Ecke: Gruen 100 + 100 u, Rot/Blau Richtung nach aussen (0,5 = keine).</summary>
    private static (byte, byte, byte) N(float u, Vector2 aussen) =>
        ((byte)Math.Clamp(MathF.Round((aussen.X * 0.5f + 0.5f) * 255), 0, 255), (byte)(100 + Math.Clamp(MathF.Round(u * 100), 0, 100)),
         (byte)Math.Clamp(MathF.Round((aussen.Y * 0.5f + 0.5f) * 255), 0, 255));

    private static GrafikModell Bauen(GrafikModell o, int variante, bool schlank, string namenszusatz)
    {
        var art = variante % 10;
        var stamm = variante / 10 == 2;
        var mitte = new Vector3((o.Min.X + o.Max.X) / 2, o.Min.Y, (o.Min.Z + o.Max.Z) / 2);
        var budget = o.Dreiecke;
        // schlanke Saeulenbaeume (tree_large, tree_small): schmale, buschige Saeule in Groesse des Originals (P12-641 Punkt 4)
        var saeule = o.Name is "tree_large" or "tree_small";
        float radius, hoehe;
        if (saeule)
        {
            radius = MathF.Max(o.Max.X - o.Min.X, o.Max.Z - o.Min.Z) / 2;
            hoehe = o.Max.Y - o.Min.Y;
        }
        else
        {
            // Vorbild: Breite unten etwa 0,62 der Hoehe. Breite bis 15 % ueber das heutige Modell, sonst die Hoehe kuerzen
            radius = MathF.Max(o.Max.X - o.Min.X, o.Max.Z - o.Min.Z) / 2 * (schlank ? 1f : 1.15f);
            hoehe = schlank ? o.Max.Y - o.Min.Y : MathF.Min(o.Max.Y - o.Min.Y, 2 * radius / 0.62f);
        }
        var krumm = o.Name.Contains("crooked", StringComparison.Ordinal);
        var klein = budget < 100;
        // Zacken am Rand jeder Lage (innen halb so viele Ecken): je Lage 1,5 x Zacken Dreiecke
        var zacken = klein ? 8 : art == 2 ? 16 : 12;
        var tief = art == 2 ? 0.70f : 0.86f;
        var jeLage = zacken + (zacken / 2);
        var stammSeiten = klein ? 3 : 5;
        var stammDreiecke = stamm ? stammSeiten * 2 : 0;
        var spitzeDreiecke = zacken / 2;
        var lagen = Math.Max(2, (budget - stammDreiecke - spitzeDreiecke) / jeLage);
        if (stamm)
        {
            // Gesamtansicht mit Stamm sonst etwas ueber heute (P12-638 Messungen 1 und 2): eine Lage weniger
            lagen--;
        }
        if (saeule)
        {
            // Saeule in Originalgroesse: hoechstens 2 Lagen, sonst Gesamtansicht ueber heute (P12-641 Messung 1: A1 +102)
            lagen = Math.Min(lagen, 2);
        }
        if (art == 2 && !klein)
        {
            lagen = Math.Min(lagen, 11);
        }
        var b = new Bau();
        var kappeNeu = saeule && !KappeAlt.Value;
        Vector3[] kappeRand = [], kappeOben = []; // Zacken und oberer Ring der obersten Lage (Saeulen-Kappe, P12-1046)
        // B: freier Stamm unten etwa 14 % der Hoehe (P12-641 Punkt 2), die unterste Lage haengt nicht darueber
        var kroneUnten = stamm ? hoehe * (saeule ? 0.12f : 0.15f) : hoehe * 0.015f;
        var kroneOben = hoehe * (saeule ? 0.86f : 0.90f);
        Vector3 Achse(float y) => mitte + new Vector3(krumm ? radius * 0.16f * MathF.Pow(y / hoehe, 2) : 0, y, 0);
        // Umriss: Tanne breit unten mit geraden Kegelseiten; Saeule fast gleich breit, oben rund
        float R(float y)
        {
            var t = Math.Clamp((y - kroneUnten) / (hoehe - kroneUnten), 0, 1);
            if (saeule)
            {
                return radius * (t < 0.6f ? 1f - (0.12f * t) : 0.93f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((t - 0.6f) / 0.4f, 2))));
            }
            return radius * MathF.Pow(1 - t, 0.78f);
        }
        Vector2 Aussen(Vector3 p, float y)
        {
            var d = new Vector2(p.X - Achse(y).X, p.Z - Achse(y).Z);
            return d.LengthSquared() < 1e-10f ? Vector2.Zero : Vector2.Normalize(d);
        }
        if (stamm)
        {
            var sr = radius * (saeule ? 0.16f : 0.11f);
            var top = kroneUnten + (hoehe * 0.10f);
            for (var s = 0; s < stammSeiten; s++)
            {
                var a0 = s * MathF.Tau / stammSeiten;
                var a1 = (s + 1) * MathF.Tau / stammSeiten;
                Vector3 P(float a, float r, float y) => mitte + new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r);
                var u0 = P(a0, sr, -0.05f);
                var u1 = P(a1, sr, -0.05f);
                var o0 = P(a0, sr * 0.75f, top);
                var o1 = P(a1, sr * 0.75f, top);
                b.Dreieck(u0, u1, o1, Stammfarbe, Stammfarbe, Stammfarbe);
                b.Dreieck(u0, o1, o0, Stammfarbe, Stammfarbe, Stammfarbe);
            }
        }
        var abstand = (kroneOben - kroneUnten) / lagen;
        var gold = 2.39996f;
        for (var i = 0; i < lagen; i++)
        {
            var yRand = kroneUnten + (abstand * (i + (stamm ? 0.35f : 0f)));
            // Lage reicht weit nach oben in die naechste hinein (geschlossen, keine Luecken)
            var yOben = MathF.Min(kroneOben + (abstand * 0.6f), yRand + (abstand * (art == 2 ? 2.4f : 2.8f)));
            var rRand = R(yRand) * 1.04f;
            var rOben = R(yOben) * (saeule ? 0.7f : 0.45f);
            var drehen = i * gold;
            var rand = new Vector3[zacken];
            var u = new float[zacken];
            for (var k = 0; k < zacken; k++)
            {
                var spitz = k % 2 == 0;
                var h1 = Hash(i, k);
                var h2 = Hash(k + 17, i + 5);
                var a = drehen + ((k + ((h1 - 0.5f) * 0.35f)) * MathF.Tau / zacken);
                var r = rRand * (spitz ? 1.0f : tief) * (0.92f + (0.14f * h2));
                // Bueschel haengen etwas: Spitzen tiefer, Kerben hoeher; ohne Stamm unterste Lage bis zum Boden
                var y = yRand + (abstand * (spitz ? -0.35f - (0.25f * h1) : 0.15f));
                y = MathF.Max(y, i == 0 && !stamm ? -0.02f : kroneUnten);
                rand[k] = Achse(y) + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r);
                u[k] = spitz ? 1.0f : 0.7f;
            }
            var innen = zacken / 2;
            var oben = new Vector3[innen];
            for (var j = 0; j < innen; j++)
            {
                var a = drehen + (((2 * j) + 0.5f) * MathF.Tau / zacken);
                oben[j] = Achse(yOben) + new Vector3(MathF.Cos(a) * rOben, 0, MathF.Sin(a) * rOben);
            }
            kappeRand = rand;
            kappeOben = oben;
            (byte, byte, byte) Rf(int k) => N(u[k], Aussen(rand[k], rand[k].Y));
            (byte, byte, byte) Of(int j) => N(0, Aussen(oben[j], yOben));
            for (var j = 0; j < innen; j++)
            {
                var k0 = 2 * j;
                var k1 = k0 + 1;
                var k2 = (k0 + 2) % zacken;
                var j1 = (j + 1) % innen;
                b.Dreieck(rand[k0], rand[k1], oben[j], Rf(k0), Rf(k1), Of(j));
                b.Dreieck(rand[k1], rand[k2], oben[j1], Rf(k1), Rf(k2), Of(j1));
                // P12-1046: in der obersten Lage einer Saeule ist dieses Dreieck leer (oberer Ring = Spitze, rOben 0); weglassen
                if (!(kappeNeu && i == lagen - 1 && rOben < 0.01f * radius))
                {
                    b.Dreieck(rand[k1], oben[j1], oben[j], Rf(k1), Of(j1), Of(j));
                }
            }
        }
        // Spitze: schlank, gerade, kurz (Saeule: flache runde Kappe)
        {
            var seiten = zacken / 2;
            var y0 = kroneOben - (abstand * 0.4f);
            var r0 = R(y0) * (saeule ? 0.9f : 0.75f);
            var spitze = Achse(hoehe);
            if (kappeNeu)
            {
                // P12-1046 Punkt 1 (Probebau P12-1043 Abschnitt 2 angenommen): Schnee liegt AN der obersten Lage. Die Kappe ist genau der obere Teil dieser Lage
                // (alle Zacken: Spitzen und Kerben, je Kante zur Spitze der Lage), ab der Hoehe y0 wie heute, 1,5 % nach aussen
                // (kein Flackern), gleiche Spitze. Kennung Gruen 255 -> Marke + 14 (Schnee im Shader ohne Neigungsgrenze, nur Winter).
                // Dreiecke: Zacken (8) statt Seiten (4); dafuer fallen die 4 leeren Dreiecke der obersten Lage weg = gleich viele.
                var apex = kappeOben[0];
                Vector3 Punkt(int q)
                {
                    var r0p = kappeRand[q];
                    var t = Math.Clamp((y0 - r0p.Y) / MathF.Max(1e-4f, apex.Y - r0p.Y), 0, 1);
                    var pp = r0p + ((apex - r0p) * t);
                    var ax = Achse(pp.Y);
                    return ax + ((pp - ax) * 1.015f) + new Vector3(0, 0.002f * hoehe, 0);
                }
                static (byte, byte, byte) K((byte R, byte G, byte B) f) => (f.R, 255, f.B);
                var top = apex + new Vector3(0, 0.002f * hoehe, 0);
                var n = kappeRand.Length;
                for (var q = 0; q < n; q++)
                {
                    var q0 = Punkt(q);
                    var q1 = Punkt((q + 1) % n);
                    b.Dreieck(q0, q1, top, K(N(0, Aussen(q0, q0.Y))), K(N(0, Aussen(q1, q1.Y))), K(N(0, Vector2.Zero)));
                }
                return b.Fertig(o.Name + namenszusatz);
            }
            for (var s = 0; s < seiten; s++)
            {
                var a0 = s * MathF.Tau / seiten;
                var a1 = (s + 1) * MathF.Tau / seiten;
                var p0 = Achse(y0) + new Vector3(MathF.Cos(a0) * r0, 0, MathF.Sin(a0) * r0);
                var p1 = Achse(y0) + new Vector3(MathF.Cos(a1) * r0, 0, MathF.Sin(a1) * r0);
                b.Dreieck(p0, p1, spitze, N(0.6f, Aussen(p0, y0)), N(0.6f, Aussen(p1, y0)), N(1, Vector2.Zero));
            }
        }
        return b.Fertig(o.Name + namenszusatz);
    }

    private static float Hash(int a, int b)
    {
        var h = (uint)((a * 73856093) ^ (b * 19349663)) * 2654435761u;
        return ((h >> 8) & 0xFFFF) / 65535f;
    }
}
