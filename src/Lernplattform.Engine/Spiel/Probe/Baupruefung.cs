using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Ein Fund der <see cref="Baupruefung"/>: Fehlerart (a bis h, Weisung P12-677), Ort (Kennung des Hauses), Text fuer die
/// Fundliste, Tipp, Stelle in der Welt und ob es ein Modellfehler ist, den nur Nico im Werkzeug loesen kann (dann Hinweis, nicht rot).
/// </summary>
public sealed record BauFund(char Art, string Haus, string Text, string Tipp, Vector3 Ort, bool Modell);

/// <summary>
/// A 1.52.0, P12-677 (Nico 05.12.2026 20:13 MEZ): automatische Bauprüfung EINES Gebaeudes auf seinem fertigen Netz
/// (nach Fassaden-, Schnee- und Farblogik, je Jahreszeit). Spiel (Pruefung beim Einbau einer Stadt) und Werkzeug (Fundliste
/// beim Setzen, Aendern, Speichern) rufen dieselbe Funktion. Fehlerarten:
/// a Keil (schmales Dreieck anderer Farbe in einer Flaeche), b Risslinie (langer Keil quer durch eine Flaeche),
/// c Schnee je Flaeche nur ganz oder gar nicht, d Pflanzen im Winter mit Schnee, e Reste einer Modell-Tuer (Nische, Schwelle),
/// f schwebende Teile, g Glas als Wand bzw. Wand als Glas, h Raender mit Dachtextur (Variante b), x Dachfenster unter Schnee (P12-683 M4),
/// y Leiste in der Wand heller als ihre Vorderseite (P12-683 M1).
/// </summary>
public static partial class Baupruefung
{
    /// <summary>Gegenprobe je Fehlerart (nur Tests): diese Arten werden nicht geprueft.</summary>
    public static string AusFuerTests { get => Aus.Value ?? ""; set => Aus.Value = value; }
    private static readonly AsyncLocal<string?> Aus = new();

    /// <summary>a/b: schmaler als das (Hoehe zur laengsten Kante) ist ein Keil.</summary>
    public const float KeilBreite = 0.02f;

    /// <summary>b: ab dieser Laenge ist ein Keil eine Risslinie.</summary>
    public const float RissLaenge = 0.3f;

    /// <summary>d: ab diesem Wert der Normale nach oben liegt auf einer Pflanze am Haus im Winter Schnee.</summary>
    /// Entwurf P12-676 B3: Pflanzen am Haus ab 0,25 (Baeume im Hausnetz nicht: sie tragen wie jeder Baum der Stadt erst ab 0,35 Schnee).
    public const float PflanzeSchnee = Jahreszeitfarben.SchneePflanzeHaus;

    /// <summary>f: so weit darf ein Teil hoechstens vom Rest des Hauses oder vom Boden weg sein.</summary>
    public const float Beruehrung = 0.01f;

    /// <summary>e: Tiefe einer Nische hinter der Fassade neben der Tuer (von, bis).</summary>
    public const float NischeVon = 0.01f, NischeBis = 0.06f;

    private readonly record struct D(Vector3 A, Vector3 B, Vector3 C, Vector3 N, int Schicht, Vector3 Farbe, bool Schnee, bool Nacht, int SchneeEcken = 0, bool Baum = false, string? Uneinig = null)
    {
        public Vector3 Mitte => (A + B + C) / 3f;
        public float Flaeche => Vector3.Cross(B - A, C - A).Length() / 2f;
        public float Lang => MathF.Max(Vector3.Distance(A, B), MathF.Max(Vector3.Distance(B, C), Vector3.Distance(C, A)));
        public float Breite => Lang > 0 ? 2f * Flaeche / Lang : 0f;
    }

    /// <summary>Alle Funde eines Hauses (Netz einer Jahreszeit); <paramref name="tueren"/> = gezeichnete Tueren des Hauses.</summary>
    public static List<BauFund> Pruefen(string haus, Netz netz, Jahreszeit jahreszeit, IReadOnlyList<StadtTuer>? tueren = null, Vector3? fassade = null, Netz? sommer = null)
    {
        var funde = new List<BauFund>();
        var ds = Lesen(netz);
        if (ds.Count == 0)
        {
            return funde;
        }
        var nachbarn = Nachbarn(ds);
        bool Eben(int a, int b) => Vector3.Dot(ds[a].N, ds[b].N) > 0.99f && MathF.Abs(Vector3.Dot(ds[b].A - ds[a].A, ds[a].N)) < 0.002f;
        var aus = AusFuerTests;
        if (!aus.Contains('a') || !aus.Contains('b'))
        {
            Keile(haus, ds, nachbarn, Eben, aus, funde);
        }
        if (jahreszeit == Jahreszeit.Winter && !aus.Contains('c'))
        {
            Schnee(haus, ds, nachbarn, Eben, funde);
            // P12-676 B3 (Regel P12-678): auch innerhalb eines Dreiecks nie Schnee nur an einem Teil der Ecken (Verlauf weiss-gruen)
            if (ds.FindIndex(x => x.SchneeEcken is > 0 and < 3) is >= 0 and var v)
            {
                funde.Add(new BauFund('c', haus, $"Schnee nur an {ds[v].SchneeEcken} von 3 Ecken eines Dreiecks (Verlauf).",
                    "Fehler der Schneeregel: eine Fläche ist ganz weiß oder ganz ohne Schnee.", ds[v].Mitte, false));
            }
        }
        if (jahreszeit == Jahreszeit.Winter && !aus.Contains('d') && sommer is not null)
        {
            // Pflanze = im Sommer gruen (gleiches Netz, gleiche Reihenfolge der Dreiecke); unten am Haus (bis PflanzeAmHausBis)
            var so = Lesen(sommer);
            for (var i = 0; i < ds.Count && so.Count == ds.Count; i++)
            {
                if (ds[i].SchneeEcken < 3 && !ds[i].Baum && !so[i].Baum && Jahreszeitfarben.IstPflanze(so[i].Farbe) && ds[i].N.Y > PflanzeSchnee
                    && MathF.Max(ds[i].A.Y, MathF.Max(ds[i].B.Y, ds[i].C.Y)) < Jahreszeitfarben.PflanzeAmHausBis)
                {
                    funde.Add(new BauFund('d', haus, $"Pflanze am Haus ohne Schnee im Winter (nach oben zeigende Seite, Normale {ds[i].N.Y:0.00}, Breite {ds[i].Breite * 100:0.0} cm).",
                        "Fehler der Schneeregel: Pflanzen bekommen im Winter oben Schnee wie in A 1.51.0.", ds[i].Mitte, false));
                    break;
                }
            }
        }
        if (jahreszeit == Jahreszeit.Winter && !aus.Contains('i') && sommer is not null)
        {
            // i (Regel P12-678, Rueckfall Entwurf 3): ein Hausteil, das im Sommer keine Pflanzenfarbe hat, aendert im Winter seine Farbe
            // nur durch Schnee (nie Winterlaub); Baeume im Hausnetz ausgenommen
            var so = Lesen(sommer);
            for (var i = 0; i < ds.Count && so.Count == ds.Count; i++)
            {
                if (!ds[i].Schnee && !ds[i].Baum && !so[i].Baum && !Jahreszeitfarben.IstPflanze(so[i].Farbe)
                    && Vector3.Distance(ds[i].Farbe, so[i].Farbe) > 0.03f)
                {
                    funde.Add(new BauFund('i', haus, $"Hausteil im Winter umgefärbt (ohne Schnee): Sommer {so[i].Farbe}, Winter {ds[i].Farbe}, Schicht {so[i].Schicht}/{ds[i].Schicht}.",
                        "Fehler der Winterfarben: Hausteile ändern ihre Farbe im Winter nur durch Schnee.", ds[i].Mitte, false));
                    break;
                }
            }
        }
        if (!aus.Contains('k'))
        {
            foreach (var d in ds.Where(x => x.Uneinig is not null && !x.Baum))
            {
                funde.Add(new BauFund('k', haus, $"Keil durch uneinige Ecken eines Dreiecks ({d.Uneinig}, Breite {d.Breite * 100:0.0} cm, Länge {d.Lang * 100:0} cm).",
                    "Fehler der Fassadenregel: alle Ecken einer Fläche bekommen dieselbe Textur und Farbe.", d.Mitte, false));
            }
            Teilflaechen(haus, netz, funde);
        }
        if (!aus.Contains('p'))
        {
            Deckel(haus, netz, funde);
        }
        if (!aus.Contains('l'))
        {
            foreach (var (flaeche, wand) in Leisten(netz, Teile(netz)))
            {
                var t = flaeche[0];
                funde.Add(new BauFund('l', haus, $"Ober-/Unterseite einer Leiste ({flaeche.Sum(x => x.Flaeche):0.000} m²) in roher Modellfarbe {Fa(t.Farbe)}, Vorderseite mit Textur ({Name(wand.Schicht)} {Fa(wand.Farbe)}): Linie.",
                    "Fehler der Fassadenregel: Ober- und Unterseiten schmaler Leisten zeigen die Farbe ihrer Vorderseite.", t.Mitte, false));
            }
        }
        if (!aus.Contains('q'))
        {
            foreach (var rahmen in RahmenUmScheiben(netz, Teile(netz)))
            {
                var t = rahmen[0];
                funde.Add(new BauFund('q', haus, $"Leiste neben einer Türscheibe ({rahmen.Sum(x => x.Flaeche):0.000} m²) trägt Wandtextur {Name(t.Schicht)} in anderer Farbe als die Wand daneben.",
                    "Fehler der Rahmenregel (Entscheid F-G1 b): Leisten neben Türscheiben bleiben glatt in ihrer Modellfarbe.", t.Mitte, false));
            }
        }
        if (!aus.Contains('o'))
        {
            foreach (var kasten in KaestenVorScheiben(netz))
            {
                var e0 = netz.Ecken;
                var o0 = (int)netz.Indizes[kasten[0] * 3] * Netz.Zahlen;
                funde.Add(new BauFund('o', haus, $"Dunkler Kasten ({kasten.Count} Dreiecke) vor einer Glasscheibe: halb schwarzes Fenster.",
                    "Fehler der Fensterregel (Entscheid F01): Kaesten vor einer Scheibe verschwinden, man sieht die Scheibe.", new Vector3(e0[o0], e0[o0 + 1], e0[o0 + 2]), false));
            }
        }
        if (!aus.Contains('s'))
        {
            foreach (var (flaeche, vorn) in SockelStufen(netz, Teile(netz)))
            {
                var t = flaeche[0];
                funde.Add(new BauFund('s', haus, $"Oberseite einer schmalen Sockelstufe ({flaeche.Sum(x => x.Flaeche):0.000} m²) im Aussehen ihrer Vorderseite ({Name(vorn.Schicht)} {Fa(vorn.Farbe)}), aber von oben beleuchtet: helle schwebende Linie.",
                    "Fehler der Fassadenregel: schmale Sockelstufen im Aussehen der Wand sind ganz in einer Farbe zu sehen.", t.Mitte, false));
            }
        }
        if (!aus.Contains('y'))
        {
            foreach (var (flaeche, vorn) in LeistenOben(netz, Teile(netz), pruefung: true))
            {
                var t = flaeche[0];
                funde.Add(new BauFund('y', haus, $"Leiste oder Schwelle in der Wand ({flaeche.Sum(x => x.Flaeche):0.000} m², {t.Mitte.Y:0.00} m hoch) im Aussehen ihrer Vorderseite ({Name(vorn.Schicht)} {Fa(vorn.Farbe)}), aber von oben beleuchtet: heller als ihre Vorderseite, helle Linie.",
                    "Fehler der Fassadenregel: schmale Leisten im Aussehen der Wand werden wie ihre Vorderseite beleuchtet.", t.Mitte, false));
            }
        }
        if (!aus.Contains('r'))
        {
            RandZweifarbig(haus, netz, funde);
        }
        if (!aus.Contains('j'))
        {
            RandMitBelag(haus, netz, funde);
        }
        if (!aus.Contains('t') && jahreszeit == Jahreszeit.Sommer)
        {
            Durchblick(haus, netz, funde);
        }
        if (!aus.Contains('z'))
        {
            Deckungsgleich(haus, netz, funde);
        }
        if (!aus.Contains('w'))
        {
            RahmenMitTextur(haus, netz, funde);
        }
        if (!aus.Contains('v'))
        {
            VerlaufUnterTextur(haus, netz, funde);
        }
        if (!aus.Contains('e') && tueren is { Count: > 0 })
        {
            Tuerreste(haus, ds, nachbarn, Eben, tueren, funde);
        }
        if (!aus.Contains('n') && tueren is { Count: > 0 })
        {
            KanteUeberPlatte(haus, ds, tueren, funde);
            // Weisung P12-683 M2: die Oberseite der Tuerplatte wird wie ihre Vorderseite beleuchtet (sonst helle Linie von oben)
            foreach (var (oben, _, _) in PlattenDeckel(netz, tueren))
            {
                var o0 = (int)netz.Indizes[oben[0] * 3] * Netz.Zahlen;
                if (oben.Any(d => Enumerable.Range(0, 3).Any(j => netz.Ecken[((int)netz.Indizes[(d * 3) + j] * Netz.Zahlen) + 4] > 0.5f)))
                {
                    funde.Add(new BauFund('n', haus, "Oberseite der Türplatte von oben beleuchtet (helle Linie über der Tür, im Winter weiß).",
                        "Fehler der Türplatte: ihre Oberseite sieht aus wie ihre Vorderseite.", new Vector3(netz.Ecken[o0], netz.Ecken[o0 + 1], netz.Ecken[o0 + 2]), false));
                }
            }
        }
        if (!aus.Contains('x') && jahreszeit == Jahreszeit.Winter)
        {
            // Weisung P12-683 M4: Dachfenster ganz sichtbar oder ganz unter Schnee, nie nur ein Teil des Rahmens (Glas mit Schnee, Innenseiten frei)
            foreach (var t in Teile(netz).Where(t => t.Schnee && t.N.Y > Jahreszeitfarben.SchneeDach && t.Mitte.Y > Jahreszeitfarben.DachAb
                && StadtTueren.IstGlas(Texturen.Lesen(t.Ur).Farbe)).Take(1))
            {
                funde.Add(new BauFund('x', haus, "Dachfenster unter Schnee, nur Innenseiten des Rahmens frei (dunkles L im Schnee).",
                    "Fehler der Schneeregel: Glas trägt keinen Schnee, das Dachfenster bleibt ganz sichtbar.", t.Mitte, false));
            }
        }
        if (!aus.Contains('f') && jahreszeit == Jahreszeit.Sommer)
        {
            Schwebend(haus, ds, funde);
        }
        if (!aus.Contains('g'))
        {
            GlasWand(haus, ds, fassade, funde);
        }
        if (!aus.Contains('h') && !Gegenprobe.Ohne("b"))
        {
            for (var i = 0; i < ds.Count; i++)
            {
                if (ds[i].Schicht >= 0 && ds[i].Schicht < Texturen.Gepackt.Count && Texturen.Gepackt[ds[i].Schicht].Art == "dach" && MathF.Abs(ds[i].N.Y) < 0.3f)
                {
                    funde.Add(new BauFund('h', haus, "Senkrechter Rand oder Kasten mit Dachtextur (Variante b: Raender behalten ihre Farbe).",
                        "Fehler der Dachregel: senkrechte Seiten bekommen keine Dachtextur.", ds[i].Mitte, false));
                    break;
                }
            }
        }
        return funde;
    }

    /// <summary>
    /// Bereiche der Indizes (von, bis) der Baeume in einem Hausnetz (Faerbung wie jeder Baum der Stadt, A 1.51.0 P12-644); d prueft
    /// sie nicht als Pflanze am Haus. Gesetzt von StadtSzene.HausNetz.
    /// </summary>
    public static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Netz, List<(int Von, int Bis)>> Baeume = [];

    /// <summary>A 1.52.0 (P12-682 N2): Indexbereiche der Modelle ohne Textur (Baeume, Deko) in einem Hausnetz, fuer T-Stoesse (Art t).</summary>
    public static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Netz, List<(int Von, int Bis)>> OhneStoss = [];

    /// <summary>
    /// A 1.54.0 (Weisung H-05, Weg a3): Ecken der Glasscheiben der Modelle, die nachts leuchten koennen (an oder aus,
    /// <see cref="Nachtlicht.GlasMarkieren(Netz, int, string, IReadOnlyList{Vector3}?, HashSet{int}?, List{int}?)"/>); ein Dreieck mit
    /// drei solchen Ecken wird an T-Stoessen nie geteilt (wie eine leuchtende Scheibe), so haengt die Form nicht am Lichtwuerfel.
    /// </summary>
    public static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Netz, HashSet<int>> Unteilbar = [];

    /// <summary>P12-680: Modellfarbe (roh, Mittel der drei Ecken) je Dreieck vor dem Markieren, gesetzt von Netz.HausMarkieren.</summary>
    public static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Netz, Vector3[]> Ur = [];

    /// <summary>Weisung P12-683 M2: Oberseiten der Tuerplatten (Dreiecke, <see cref="Netz.PlattenDeckelGlaetten"/>); sie sind keine
    /// Dachraender (Fehlerart j), ihre Pruefung macht n.</summary>
    public static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Netz, HashSet<int>> PlattenOben = [];

    /// <summary>w: Zahl der Ecken der eigenen Teile des Hauses (vor den Grafik-Modellen), wie <see cref="Netz.FensterBild"/> sie bekommt.</summary>
    public static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Netz, System.Runtime.CompilerServices.StrongBox<int>> EigeneEcken = [];

    /// <summary>Merkt die Modellfarbe je Dreieck (vor Fassaden-, Dach- und Glasmarken).</summary>
    public static void UrMerken(Netz netz)
    {
        var e = netz.Ecken;
        var ix = netz.Indizes;
        var ur = new Vector3[ix.Count / 3];
        // A 1.52.0 (P12-682): in jeder Jahreszeit die Farbe wie im Sommer (Schnee und Laub aendern keine Flaeche, keinen Kasten)
        var sommer = netz.Sommerfarben is { } so && so.Count == netz.AnzahlEcken && !Gegenprobe.Ohne("P682Y") ? so : null;
        for (var d = 0; d < ur.Length; d++)
        {
            var summe = Vector3.Zero;
            for (var j = 0; j < 3; j++)
            {
                var o = (int)ix[(d * 3) + j] * Netz.Zahlen;
                summe += sommer is not null ? sommer[(int)ix[(d * 3) + j]] : new Vector3(e[o + 6], e[o + 7], e[o + 8]);
            }
            ur[d] = summe / 3f;
        }
        // A 1.52.0 (P12-682 N2): die Teile eines an T-Stoessen geteilten Dreiecks (Netz.StossGanz) haben die Modellfarbe des ganzen
        // Dreiecks (Mittel der Teile nach Flaeche), nicht je Teil den Ausschnitt seines Farbverlaufs: sonst entschieden die Regeln je
        // Teil verschieden, und die Zahl der Ecken hinge am Farbverlauf (Gewerbehof-Hintertuer)
        if (netz.StossGanz is { } ganz && !Gegenprobe.Ohne("P682U"))
        {
            Vector3 P(int i) => new(e[(int)ix[i] * Netz.Zahlen], e[((int)ix[i] * Netz.Zahlen) + 1], e[((int)ix[i] * Netz.Zahlen) + 2]);
            foreach (var gruppe in ganz.Where(x => x.Key < ur.Length).GroupBy(x => x.Value, x => x.Key))
            {
                var summe = Vector3.Zero;
                var flaeche = 0f;
                foreach (var d in gruppe)
                {
                    var a = Vector3.Cross(P((d * 3) + 1) - P(d * 3), P((d * 3) + 2) - P(d * 3)).Length();
                    summe += ur[d] * a;
                    flaeche += a;
                }
                if (flaeche > 0f)
                {
                    foreach (var d in gruppe)
                    {
                        ur[d] = summe / flaeche;
                    }
                }
            }
        }
        Ur.AddOrUpdate(netz, ur);
    }

    /// <summary>k: Flaechen gleicher Modellfarbe (Abstand bis hier) gehoeren zusammen.</summary>
    public const float UrGleich = 0.02f;

    /// <summary>k: ab diesem Farbabstand nach dem Markieren sehen zwei Teile einer Flaeche verschieden aus.</summary>
    public const float AussehenAnders = 0.08f;

    /// <summary>Entwurf 4 (Fehlerart r): eine Seite gilt nur als Wand fuer die Deckel-Regel, wenn ihre ebene Flaeche mindestens so gross ist
    /// (Rueckseite der runden Tafel 0,06 m2 und Seiten der Dachluefter sind keine Wand, Hauswand und Tuerplatte schon).</summary>
    public const float WandMindestens = 0.25f;

    /// <summary>
    /// k (P12-680, Funde 1 bis 8): eine Flaeche des Modells (zusammenhaengende Dreiecke einer Ebene mit gleicher Modellfarbe) hat nach
    /// dem Markieren genau ein Aussehen (Textur und Farbe). Teilt die Fassaden-, Dach- oder Glasregel sie (Keil im Pfeiler,
    /// Fensterbank diagonal zweifarbig, zerrissene Dachraender, helle Dreiecke im Kasten), ist das ein Fund.
    /// </summary>
    /// <summary>Aussehen eines Dreiecks nach dem Markieren (Textur der ersten Ecke, Farbe ohne Marken) und seine Flaeche des Modells.</summary>
    public sealed record Teil(int D, int Gruppe, int Schicht, Vector3 Farbe, float Flaeche, Vector3 Mitte, Vector3 N, Vector3 Ur, bool Schnee);

    /// <summary>Schnee an einer Ecke (Rotanteil ohne Nachtmarke; Weisung P12-683 M4: leuchtendes Glas ist kein Schnee).</summary>
    private static bool Schnee(float x) => Jahreszeitfarben.IstSchnee(new Vector3(x >= 3.5f ? x - Nachtlicht.Marke : x, 0f, 0f));

    internal static float OhneMarken(float x)
    {
        x = x >= 3.5f ? x - Nachtlicht.Marke : x;
        return x >= 1.5f ? x - Jahreszeitfarben.SchneeMarke : x;
    }

    /// <summary>
    /// Flaechen des Modells: zusammenhaengende Dreiecke (gemeinsame Kante nach Lage) einer Ebene mit gleicher Modellfarbe
    /// (<see cref="Ur"/>, ohne Schnee- und Nachtmarke, bis <see cref="UrGleich"/>); Baeume im Hausnetz ausgenommen. Leer ohne Ur.
    /// </summary>
    public static List<Teil> Teile(Netz netz)
    {
        if (!Ur.TryGetValue(netz, out var ur))
        {
            return [];
        }
        var dn = Math.Min(ur.Length, netz.Indizes.Count / 3);
        var baeume = Baeume.TryGetValue(netz, out var bl) ? bl : null;
        // A 1.54.0 (Hausbau schneller, Weisung H-03): ist das Netz seit dem letzten Aufruf bitgleich (Ecken, Indizes, Modellfarben,
        // Baeume, T-Stoesse, Gegenprobe), kommt dieselbe Liste zurueck. Eine Liste ist ein fester Stand (wird nie geaendert), darum
        // gelten auch alle aus ihr gerechneten Vorraete (Kanten, Raender, Gruppen, Stufen) weiter; gleiches Ergebnis wie neu gerechnet
        var letzte = SucheAltFuerTests ? null : LetzteTeile.GetOrCreateValue(netz);
        if (letzte is not null && letzte.Gleich(netz, ur, baeume))
        {
            return letzte.Liste!;
        }
        var liste = TeileOhneLetzte(netz, ur, dn, baeume);
        letzte?.Merken(netz, ur, baeume, liste);
        return liste;
    }

    /// <summary>A 1.54.0 (Hausbau schneller, Weisung H-03): die letzte Teile-Liste je Netz mit allen Eingaben (bitgleich verglichen).</summary>
    private sealed class TeileStand
    {
        private float[] _ecken = [];
        private uint[] _indizes = [];
        private Vector3[] _ur = [];
        private (int, int)[] _baeume = [];
        private bool _mitBaeumen;
        private KeyValuePair<int, (Vector3 A, Vector3 B, Vector3 C)>[]? _ganz;
        private string? _gegenprobe;
        private int _eckenAnzahl = -1;
        private int _indizesAnzahl = -1;
        public List<Teil>? Liste;

        public bool Gleich(Netz netz, Vector3[] ur, List<(int Von, int Bis)>? baeume)
        {
            if (Liste is null || netz.EckenFeld.Length != _eckenAnzahl || netz.IndizesFeld.Length != _indizesAnzahl || ur.Length != _ur.Length
                || Gegenprobe.OhneFuerTests != _gegenprobe || (baeume is not null) != _mitBaeumen
                || (baeume?.Count ?? 0) != _baeume.Length || (netz.StossGanz?.Count ?? -1) != (_ganz?.Length ?? -1))
            {
                return false;
            }
            if (!System.Runtime.InteropServices.MemoryMarshal.Cast<float, int>(netz.EckenFeld).SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.Cast<float, int>(_ecken.AsSpan(0, _eckenAnzahl)))
                || !netz.IndizesFeld.SequenceEqual(_indizes.AsSpan(0, _indizesAnzahl))
                || !System.Runtime.InteropServices.MemoryMarshal.Cast<Vector3, int>(ur.AsSpan()).SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.Cast<Vector3, int>(_ur.AsSpan())))
            {
                return false;
            }
            for (var i = 0; i < _baeume.Length; i++)
            {
                if (baeume![i] != _baeume[i])
                {
                    return false;
                }
            }
            if (_ganz is not null)
            {
                var i = 0;
                foreach (var kv in netz.StossGanz!)
                {
                    var (k, v) = (_ganz[i].Key, _ganz[i].Value);
                    if (kv.Key != k || !Bitgleich(kv.Value.A, v.A) || !Bitgleich(kv.Value.B, v.B) || !Bitgleich(kv.Value.C, v.C))
                    {
                        return false;
                    }
                    i++;
                }
            }
            return true;
        }

        private static bool Bitgleich(Vector3 a, Vector3 b) =>
            BitConverter.SingleToInt32Bits(a.X) == BitConverter.SingleToInt32Bits(b.X) && BitConverter.SingleToInt32Bits(a.Y) == BitConverter.SingleToInt32Bits(b.Y)
            && BitConverter.SingleToInt32Bits(a.Z) == BitConverter.SingleToInt32Bits(b.Z);

        public void Merken(Netz netz, Vector3[] ur, List<(int Von, int Bis)>? baeume, List<Teil> liste)
        {
            var e = netz.EckenFeld;
            if (_ecken.Length < e.Length)
            {
                _ecken = new float[e.Length];
            }
            e.CopyTo(_ecken);
            _eckenAnzahl = e.Length;
            var ix = netz.IndizesFeld;
            if (_indizes.Length < ix.Length)
            {
                _indizes = new uint[ix.Length];
            }
            ix.CopyTo(_indizes);
            _indizesAnzahl = ix.Length;
            _ur = [.. ur];
            _mitBaeumen = baeume is not null;
            _baeume = baeume is null ? [] : [.. baeume.Select(b => (b.Von, b.Bis))];
            _ganz = netz.StossGanz is { } g ? [.. g] : null;
            _gegenprobe = Gegenprobe.OhneFuerTests;
            Liste = liste;
        }
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Netz, TeileStand> LetzteTeile = [];

    private static List<Teil> TeileOhneLetzte(Netz netz, Vector3[] ur, int dn, List<(int Von, int Bis)>? baeume)
    {
        // A 1.52.0 (Hausbau schneller): die Hilfsfelder kommen aus dem gemeinsamen Vorrat (ArrayPool) statt jedes Mal neu (grosse Felder
        // liegen sonst im Large Object Heap und loesen mitten im Bau volle Speicherbereinigungen aus); gleiche Rechnung
        var pool = System.Buffers.ArrayPool<Vector3>.Shared;
        var baum = System.Buffers.ArrayPool<bool>.Shared.Rent(dn);
        var ok = System.Buffers.ArrayPool<bool>.Shared.Rent(dn);
        var schicht = System.Buffers.ArrayPool<int>.Shared.Rent(dn);
        var n = pool.Rent(dn);
        var farbe = pool.Rent(dn);
        var urF = pool.Rent(dn);
        try
        {
            Array.Clear(baum, 0, dn);
            Array.Clear(ok, 0, dn);
            return TeileRechnen(netz, ur, dn, baeume, baum, ok, schicht, n, farbe, urF);
        }
        finally
        {
            System.Buffers.ArrayPool<bool>.Shared.Return(baum);
            System.Buffers.ArrayPool<bool>.Shared.Return(ok);
            System.Buffers.ArrayPool<int>.Shared.Return(schicht);
            pool.Return(n);
            pool.Return(farbe);
            pool.Return(urF);
        }
    }

    private static List<Teil> TeileRechnen(Netz netz, Vector3[] ur, int dn, List<(int Von, int Bis)>? baeume, bool[] baum, bool[] ok, int[] schicht,
        Vector3[] n, Vector3[] farbe, Vector3[] urF)
    {
        var e = netz.Ecken;
        var ix = netz.Indizes;
        Vector3 P(int d, int j) { var o = (int)ix[(d * 3) + j] * Netz.Zahlen; return new(e[o], e[o + 1], e[o + 2]); }
        // A 1.52.0 (Hausbau schneller): Baum je Dreieck einmal aus den Bereichen (statt je Dreieck alle Bereiche durchsuchen)
        foreach (var (von, bis) in baeume ?? [])
        {
            for (var d = Math.Max(0, (von + 2) / 3); d < dn && d * 3 < bis; d++)
            {
                baum[d] = true;
            }
        }
        for (var d = 0; d < dn; d++)
        {
            var k = Vector3.Cross(P(d, 1) - P(d, 0), P(d, 2) - P(d, 0));
            if (k.LengthSquared() < 1e-14f || (SucheAltFuerTests ? baeume?.Any(x => d * 3 >= x.Von && d * 3 < x.Bis) == true : baum[d]))
            {
                continue;
            }
            ok[d] = true;
            n[d] = Vector3.Normalize(k);
            urF[d] = ur[d] with { X = OhneMarken(ur[d].X) };
            var o = (int)ix[d * 3] * Netz.Zahlen;
            var summe = Vector3.Zero;
            for (var j = 0; j < 3; j++)
            {
                var oj = (int)ix[(d * 3) + j] * Netz.Zahlen;
                summe += Texturen.Lesen(new Vector3(OhneMarken(e[oj + 6]), e[oj + 7], e[oj + 8])).Farbe;
            }
            schicht[d] = Texturen.Lesen(new Vector3(OhneMarken(e[o + 6]), e[o + 7], e[o + 8])).Schicht;
            farbe[d] = summe / 3f;
        }
        // A 1.52.0 (P12-682 N2, wie UrMerken P682U): die Teile eines an T-Stoessen geteilten Dreiecks zeigen zusammen den Farbverlauf
        // des ganzen Dreiecks; als Aussehen zaehlt darum das Mittel der Teile gleicher Textur nach Flaeche (sonst saehe ein Verlauf wie
        // mehrere Aussehen aus)
        if (netz.StossGanz is { } ganz && !Gegenprobe.Ohne("P682U"))
        {
            foreach (var gruppe in ganz.Where(x => x.Key < dn && ok[x.Key]).GroupBy(x => (x.Value, schicht[x.Key]), x => x.Key))
            {
                var summe = Vector3.Zero;
                var flaeche = 0f;
                foreach (var d in gruppe)
                {
                    var a = Vector3.Cross(P(d, 1) - P(d, 0), P(d, 2) - P(d, 0)).Length();
                    summe += farbe[d] * a;
                    flaeche += a;
                }
                if (flaeche > 0f)
                {
                    foreach (var d in gruppe)
                    {
                        farbe[d] = summe / flaeche;
                    }
                }
            }
        }
        // A 1.52.0 (Hausbau schneller, gleiches Ergebnis): die Einteilung in Flaechen haengt nur von Lage, Modellfarbe (ur) und Baeumen
        // ab; die Regeln aendern zwischen zwei Aufrufen meist nur Farben. Gleiche Eingaben (bitgleich verglichen) = gleiche Gruppen
        var vorrat = SucheAltFuerTests ? null : GruppenVorraete.GetOrCreateValue(netz);
        float[]? lage = null;
        if (vorrat is not null)
        {
            lage = vorrat.Puffer.Length == dn * 9 ? vorrat.Puffer : new float[dn * 9];
            for (var d = 0; d < dn; d++)
            {
                for (var j = 0; j < 3; j++)
                {
                    var o = (int)ix[(d * 3) + j] * Netz.Zahlen;
                    (lage[(d * 9) + (j * 3)], lage[(d * 9) + (j * 3) + 1], lage[(d * 9) + (j * 3) + 2]) = (e[o], e[o + 1], e[o + 2]);
                }
            }
            // bitgleich (auch -0 und NaN unterschieden)
            if (vorrat.Gruppe is { } g && System.Runtime.InteropServices.MemoryMarshal.Cast<float, int>(vorrat.Lage.AsSpan()).SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.Cast<float, int>(lage.AsSpan()))
                && System.Runtime.InteropServices.MemoryMarshal.Cast<Vector3, int>(vorrat.Ur.AsSpan()).SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.Cast<Vector3, int>(ur.AsSpan(0, dn)))
                && vorrat.Ok.AsSpan().SequenceEqual(ok.AsSpan(0, dn)))
            {
                return TeileListe(g);
            }
        }
        var eltern = System.Buffers.ArrayPool<int>.Shared.Rent(dn);
        for (var d = 0; d < dn; d++)
        {
            eltern[d] = d;
        }
        int W(int a) { while (eltern[a] != a) { eltern[a] = eltern[eltern[a]]; a = eltern[a]; } return a; }
        var kanten = new Dictionary<((long, long, long), (long, long, long)), int>();
        for (var d = 0; d < dn; d++)
        {
            if (!ok[d])
            {
                continue;
            }
            for (var j = 0; j < 3; j++)
            {
                var (u, v) = (R(P(d, j)), R(P(d, (j + 1) % 3)));
                var key = u.CompareTo(v) < 0 ? (u, v) : (v, u);
                if (!kanten.TryGetValue(key, out var a))
                {
                    kanten[key] = d;
                    continue;
                }
                if (Vector3.Dot(n[a], n[d]) > 0.999f && MathF.Abs(Vector3.Dot(P(d, 0) - P(a, 0), n[a])) < 0.002f
                    && Vector3.Distance(urF[a], urF[d]) <= UrGleich)
                {
                    eltern[W(a)] = W(d);
                }
            }
        }
        var wurzel = new int[dn];
        for (var d = 0; d < dn; d++)
        {
            wurzel[d] = ok[d] ? W(d) : -1;
        }
        System.Buffers.ArrayPool<int>.Shared.Return(eltern);
        if (vorrat is not null)
        {
            // der alte Stand wird der naechste Vergleichspuffer (kein neues grosses Feld je Aufruf)
            (vorrat.Puffer, vorrat.Lage) = (vorrat.Lage, lage!);
            vorrat.Ur = ur[..dn];
            vorrat.Ok = ok[..dn];
            vorrat.Gruppe = wurzel;
        }
        return TeileListe(wurzel);
        List<Teil> TeileListe(int[] wurzeln)
        {
            // A 1.52.0 (Hausbau schneller): Liste gleich in voller Groesse (sonst waechst sie in Stufen, jede Stufe ein neues Feld)
            var anzahl = 0;
            for (var d = 0; d < dn; d++)
            {
                anzahl += ok[d] ? 1 : 0;
            }
            var teile = new List<Teil>(anzahl);
            for (var d = 0; d < dn; d++)
            {
                if (ok[d])
                {
                    teile.Add(new Teil(d, wurzeln[d], schicht[d], farbe[d], Vector3.Cross(P(d, 1) - P(d, 0), P(d, 2) - P(d, 0)).Length() / 2f, (P(d, 0) + P(d, 1) + P(d, 2)) / 3f, n[d],
                        urF[d], Schnee(e[((int)ix[d * 3] * Netz.Zahlen) + 6])));
                }
            }
            return teile;
        }
    }

    /// <summary>A 1.52.0 (Hausbau schneller): die letzte Einteilung in Flaechen je Netz mit ihren Eingaben (<see cref="Teile"/>).</summary>
    private sealed class GruppenVorrat
    {
        public float[] Lage = [];
        public float[] Puffer = [];
        public Vector3[] Ur = [];
        public bool[] Ok = [];
        public int[]? Gruppe;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Netz, GruppenVorrat> GruppenVorraete = [];

    /// <summary>Gleich aussehend (Fensterbild: die Farbe traegt die Lage im Fensterraster, dort zaehlt nur die Textur).</summary>
    public static bool GleichesAussehen(Teil a, Teil b) =>
        a.Schicht == b.Schicht && (a.Schicht == Texturen.Fenster || Vector3.Distance(a.Farbe, b.Farbe) <= AussehenAnders);

    /// <summary>
    /// k (P12-680, Funde 1 bis 8): eine Flaeche des Modells (zusammenhaengende Dreiecke einer Ebene mit gleicher Modellfarbe) hat nach
    /// dem Markieren genau ein Aussehen (Textur und Farbe). Teilt die Fassaden-, Dach- oder Glasregel sie (Keil im Pfeiler,
    /// Fensterbank diagonal zweifarbig, zerrissene Dachraender, helle Dreiecke im Kasten), ist das ein Fund.
    /// </summary>
    private static void Teilflaechen(string haus, Netz netz, List<BauFund> funde)
    {
        foreach (var g in Teile(netz).GroupBy(t => t.Gruppe).Where(g => g.Count() > 1))
        {
            var erste = g.First();
            if (g.All(t => GleichesAussehen(t, erste)))
            {
                continue;
            }
            var mehr = g.GroupBy(t => (t.Schicht, (int)MathF.Round(t.Farbe.X * 20), (int)MathF.Round(t.Farbe.Y * 20), (int)MathF.Round(t.Farbe.Z * 20)))
                .OrderByDescending(x => x.Sum(t => t.Flaeche)).ToList();
            var klein = mehr[^1].First();
            funde.Add(new BauFund('k', haus,
                $"Fläche des Modells geteilt: {g.Count()} Dreiecke ({g.Sum(t => t.Flaeche):0.00} m², Normale {erste.N.X:0.0}/{erste.N.Y:0.0}/{erste.N.Z:0.0}) mit {mehr.Count} Aussehen ({string.Join(", ", mehr.Select(x => Name(x.Key.Schicht) + " " + Fa(x.First().Farbe) + " " + x.Sum(t => t.Flaeche).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)))}).",
                "Fehler der Fassaden-, Dach- oder Glasregel: eine Fläche des Modells bekommt genau eine Textur und Farbe.", klein.Mitte, false));
        }
    }

    /// <summary>
    /// p (P12-680, Fix A5 Loft): eine kleine waagrechte Seite (Ober-/Unterseite einer Platte, Stufe; unter 0,2 m2) ohne Marke, die an
    /// eine senkrechte Wandseite gleicher Modellfarbe mit Wandtextur grenzt, zeigt nicht die rohe Modellfarbe (orange Linie ueber
    /// der Tuer), sondern die Endfarbe der Wand.
    /// </summary>
    private static void Deckel(string haus, Netz netz, List<BauFund> funde)
    {
        foreach (var (flaeche, wand) in Deckel(netz, Teile(netz)))
        {
            var t = flaeche[0];
            funde.Add(new BauFund('p', haus, $"Kleine waagrechte Fläche ({flaeche.Sum(x => x.Flaeche):0.000} m²) in roher Modellfarbe {Fa(t.Farbe)} an einer Wand mit Textur ({Name(wand.Schicht)} {Fa(wand.Farbe)}).",
                "Fehler der Fassadenregel: Ober- und Unterseiten von Platten und Stufen in Wandfarbe zeigen die Farbe der Wand.", t.Mitte, false));
        }
    }

    /// <summary>Kleine waagrechte Flaechen des Modells (zusammen unter 0,2 m2, ohne Marke, ohne Schnee), deren Farbe von der
    /// anschliessenden Wand gleicher Modellfarbe mit Wandtextur abweicht, mit dieser Wand (Fehlerart p, Fix DeckelJeFlaeche).</summary>
    public static List<(List<Teil> Flaeche, Teil Wand)> Deckel(Netz netz, List<Teil> teile) => Deckel(netz, teile, false);

    /// <summary>l (P12-682 N4): hoechste Tiefe einer Leiste (Oberseite eines Sturzes, Gesimses), deren Vorderseite kleiner als
    /// <see cref="WandMindestens"/> ist.</summary>
    public const float LeisteBis = 0.06f;

    /// <summary>
    /// l (P12-682 N4, dunkle Linie ueber der Loft-Tuer): Ober- oder Unterseite einer schmalen Leiste (Tiefe bis <see cref="LeisteBis"/>,
    /// z. B. Sturz ueber der Tuer) ohne Marke, deren Vorderseite (gleiche Modellfarbe, gemeinsame Kante) Wandtextur traegt, aber kleiner
    /// als <see cref="WandMindestens"/> ist (darum greift p nicht). Von schraeg oben ist sie eine Linie in roher Modellfarbe. Sie
    /// bekommt das ganze Aussehen der Vorderseite (Marke und Farbe).
    /// </summary>
    public static List<(List<Teil> Flaeche, Teil Wand)> Leisten(Netz netz, List<Teil> teile) => Deckel(netz, teile, true);

    private static List<(List<Teil> Flaeche, Teil Wand)> Deckel(Netz netz, List<Teil> teile, bool leisten)
    {
        var liste = new List<(List<Teil>, Teil)>();
        if (teile.Count == 0)
        {
            return liste;
        }
        var e = netz.Ecken;
        var ix = netz.Indizes;
        Vector3 P(int d, int j) { var o = (int)ix[(d * 3) + j] * Netz.Zahlen; return new(e[o], e[o + 1], e[o + 2]); }
        ((long, long, long), (long, long, long)) K(int d, int j) { var (u, v) = (R(P(d, j)), R(P(d, (j + 1) % 3))); return u.CompareTo(v) < 0 ? (u, v) : (v, u); }
        // A 1.52.0 (Hausbau schneller, gleiches Ergebnis): Kanten, Gruppenflaechen und Dachraender erst, wenn eine Flaeche die
        // einfachen Bedingungen erfuellt (die meisten Haeuser haben keine); der alte Weg (SucheAltFuerTests) rechnet sie immer vorab
        Dictionary<((long, long, long), (long, long, long)), List<Teil>>? jeKanteFertig = null;
        Dictionary<((long, long, long), (long, long, long)), List<Teil>> JeKante() => jeKanteFertig ??= KantenTeile(netz, teile);
        Dictionary<int, float>? gruppenFlaecheFertig = null;
        Dictionary<int, float> GruppenFlaeche() => gruppenFlaecheFertig ??= GruppenFlaecheJe(teile);
        // l: Dachraender und ihre Innenseiten behalten in Variante b ihre eigene Farbe (Fehlerart j)
        HashSet<int>? raenderFertig = null;
        HashSet<int> RaenderGruppen() => raenderFertig ??= leisten ? Raender(netz, teile).SelectMany(r => r.Rand.Concat(r.Seiten)).Select(t => t.Gruppe).ToHashSet() : [];
        if (SucheAltFuerTests)
        {
            _ = JeKante();
            _ = GruppenFlaeche();
            _ = RaenderGruppen();
        }
        foreach (var g in Gruppen(teile))
        {
            if (SucheAltFuerTests && RaenderGruppen().Contains(g.Key))
            {
                continue;
            }
            var flaeche = new List<Teil>(g.Teile);
            if (!flaeche.All(t => MathF.Abs(t.N.Y) >= 0.5f && t.Schicht < 0 && !t.Schnee) || flaeche.Sum(t => t.Flaeche) > 0.2f)
            {
                continue;
            }
            if (!SucheAltFuerTests && RaenderGruppen().Contains(g.Key))
            {
                continue;
            }
            var jeKante = JeKante();
            var gruppenFlaeche = GruppenFlaeche();
            var ur = Texturen.Lesen(flaeche[0].Ur).Farbe;
            // l: nur ganz waagrechte Leisten ohne schraege Fortsetzung gleicher Farbe (Saum der runden Tafel, Fensterbank: Fehlerart r)
            if (leisten && (!Schmal(flaeche) || flaeche.Any(t => MathF.Abs(t.N.Y) < 0.95f)
                || flaeche.SelectMany(t => Enumerable.Range(0, 3).SelectMany(j => jeKante[K(t.D, j)])).Any(w => w.Gruppe != flaeche[0].Gruppe
                    && w.Schicht < 0 && Vector3.Dot(w.N, flaeche[0].N) is > 0.5f and < 0.999f && Vector3.Distance(Texturen.Lesen(w.Ur).Farbe, ur) < UrGleich * 2f)))
            {
                continue;
            }
            var wand = flaeche.SelectMany(t => Enumerable.Range(0, 3).SelectMany(j => jeKante[K(t.D, j)]))
                .FirstOrDefault(w => MathF.Abs(w.N.Y) < 0.3f && IstWand(w.Schicht)
                    && (leisten ? gruppenFlaeche[w.Gruppe] < WandMindestens && Vector3.Distance(Texturen.Lesen(w.Ur).Farbe, ur) < UrGleich * 2f
                        : Gegenprobe.Ohne("P680R") || gruppenFlaeche[w.Gruppe] >= WandMindestens)
                    && Vector3.Distance(Texturen.Lesen(w.Ur).Farbe, ur) < 0.06f);
            // l: die Leiste zeigt das ganze Aussehen ihrer Vorderseite (Textur und Farbe); p: die Endfarbe der Wand ohne Marke
            if (wand is not null && flaeche.Any(t => (leisten && t.Schicht != wand.Schicht) || Vector3.Distance(t.Farbe, wand.Farbe) > AussehenAnders))
            {
                liste.Add((flaeche, wand));
            }
        }
        return liste;
    }

    /// <summary>q (P12-682 F-G1): so gross ist eine Leiste neben einer Tuerscheibe hoechstens (m2).</summary>
    public const float RahmenBis = 0.1f;

    /// <summary>q: eine Tuerscheibe beginnt hoechstens so hoch ueber dem Boden (Hoehe 0 der Stadt).</summary>
    public const float TuerScheibeUnten = 0.1f;

    /// <summary>q: so breit ist eine Leiste neben einer Tuerscheibe hoechstens.</summary>
    public const float TuerLeisteBreit = 0.12f;

    /// <summary>
    /// w (P12-680, Fix B10 Lokschuppen-Tor): bekommt ein Haus das Fensterbild, sind die Kanten der Fensterkaesten (Modellfarbe hell,
    /// tuerkis oder dunkel) Rahmen ohne Textur; eine Wandmarke auf einer solchen Kante ist ein Fund.
    /// </summary>
    private static void RahmenMitTextur(string haus, Netz netz, List<BauFund> funde)
    {
        var teile = Teile(netz);
        if (!teile.Any(t => t.Schicht == Texturen.Fenster) && !Enumerable.Range(0, netz.Indizes.Count / 3).Any(d => Texturen.Lesen(Farbe0(netz, d)).Schicht == Texturen.Fenster))
        {
            return;
        }
        // nur die eigenen Teile (das Fensterbild gilt nie auf Grafik-Modellen); Teile eines geteilten Dreiecks mit einer Ecke darin
        var eigen = EigeneEcken.TryGetValue(netz, out var eb) ? eb.Value : int.MaxValue;
        bool Eigen(Teil t) => Enumerable.Range(0, 3).Any(j => netz.Indizes[(t.D * 3) + j] < eigen);
        foreach (var t in teile.Where(t => IstWand(t.Schicht) && RahmenVorher.Any(r => Vector3.Distance(Texturen.Lesen(t.Ur).Farbe, r) < 0.03f) && Eigen(t)))
        {
            funde.Add(new BauFund('w', haus, $"Kante eines Fensterkastens (Modellfarbe {Fa(Texturen.Lesen(t.Ur).Farbe)}) mit Wandtextur {Name(t.Schicht)} statt Rahmenfarbe.",
                "Fehler des Fensterbilds: Kanten der Fensterkästen sind Rahmen ohne Textur.", t.Mitte, false));
            break;
        }
    }

    /// <summary>
    /// v (P12-680, Fund 1/2): ein Dreieck mit getoenter Wandtextur (Schicht 0 bis 8) hat an allen Ecken dieselbe Farbe; ein Verlauf
    /// (gebackenes Licht des Modells) wird je Dreieck gerechnet und zeigt unter der Textur schraege Naehte (Keil).
    /// </summary>
    private static void VerlaufUnterTextur(string haus, Netz netz, List<BauFund> funde)
    {
        var e = netz.Ecken;
        var ix = netz.Indizes;
        (int, Vector3) L(int k) { var o = (int)ix[k] * Netz.Zahlen; return Texturen.Lesen(new Vector3(OhneMarken(e[o + 6]), e[o + 7], e[o + 8])); }
        var anzahl = 0;
        var ort = Vector3.Zero;
        var groesste = 0f;
        for (var d = 0; d < ix.Count / 3; d++)
        {
            var (s0, f0) = L(d * 3);
            var (s1, f1) = L((d * 3) + 1);
            var (s2, f2) = L((d * 3) + 2);
            if (s0 is < 0 or > 8 || s1 != s0 || s2 != s0)
            {
                continue;
            }
            var weite = MathF.Max(Vector3.Distance(f0, f1), MathF.Max(Vector3.Distance(f1, f2), Vector3.Distance(f2, f0)));
            if (weite > 0.004f)
            {
                anzahl++;
                if (weite > groesste)
                {
                    groesste = weite;
                    var o = (int)ix[d * 3] * Netz.Zahlen;
                    ort = new Vector3(e[o], e[o + 1], e[o + 2]);
                }
            }
        }
        if (anzahl > 0)
        {
            funde.Add(new BauFund('v', haus, $"Farbverlauf unter getönter Textur an {anzahl} Dreiecken (größter Unterschied {groesste:0.000}).",
                "Fehler der Fassadenregel: getönte Flächen haben eine Farbe, sonst zeigt die Textur schräge Nähte (Keil).", ort, false));
        }
    }

    private static Vector3 Farbe0(Netz netz, int d)
    {
        var o = (int)netz.Indizes[d * 3] * Netz.Zahlen;
        return new Vector3(OhneMarken(netz.Ecken[o + 6]), netz.Ecken[o + 7], netz.Ecken[o + 8]);
    }

    private static List<D> Lesen(Netz netz)
    {
        var baeume = Baeume.TryGetValue(netz, out var bl) ? bl : null;
        var e = netz.Ecken;
        var ix = netz.Indizes;
        var ds = new List<D>(ix.Count / 3);
        Vector3 P(uint k) => new(e[(int)k * Netz.Zahlen], e[((int)k * Netz.Zahlen) + 1], e[((int)k * Netz.Zahlen) + 2]);
        for (var d = 0; d + 2 < ix.Count; d += 3)
        {
            var k = (int)ix[d] * Netz.Zahlen;
            var n = new Vector3(e[k + 3], e[k + 4], e[k + 5]);
            // s (P12-682): eine Sockelstufe wird wie ihre Vorderseite beleuchtet (Normale quer zur Flaeche); fuer die Pruefung zaehlt die
            // Lage der Flaeche selbst
            var g = Vector3.Cross(P(ix[d + 1]) - P(ix[d]), P(ix[d + 2]) - P(ix[d]));
            if (g.LengthSquared() > 1e-14f && n.LengthSquared() > 0f && Vector3.Dot(Vector3.Normalize(g), Vector3.Normalize(n)) < 0.5f)
            {
                n = g;
            }
            var summe = Vector3.Zero;
            int schicht = -1;
            bool schnee = false, nacht = false;
            var schneeEcken = 0;
            var nachtEcken = 0;
            var schichten = new int[3];
            for (var j = 0; j < 3; j++)
            {
                var o = (int)ix[d + j] * Netz.Zahlen;
                var roh = new Vector3(e[o + 6], e[o + 7], e[o + 8]);
                var x = roh.X;
                if (x >= 3.5f)
                {
                    x -= Nachtlicht.Marke;
                    nacht = true;
                    nachtEcken++;
                }
                if (x >= 1.5f)
                {
                    x -= Jahreszeitfarben.SchneeMarke;
                    schnee = true;
                    schneeEcken++;
                }
                var (s, f) = Texturen.Lesen(roh with { X = x });
                schicht = j == 0 ? s : schicht;
                schichten[j] = s;
                summe += f;
            }
            var (a, b, c) = (P(ix[d]), P(ix[d + 1]), P(ix[d + 2]));
            if (Vector3.Cross(b - a, c - a).LengthSquared() < 1e-14f)
            {
                continue;
            }
            // k (P12-680): die drei Ecken eines Dreiecks muessen in Textur, Nachtlicht und Farbe uebereinstimmen; sonst entsteht beim
            // Zeichnen ein Verlauf quer durch das Dreieck (Keil, Funde 1/2/7/8)
            string? uneinig = schichten[0] != schichten[1] || schichten[0] != schichten[2]
                ? $"Textur je Ecke {Name(schichten[0])}/{Name(schichten[1])}/{Name(schichten[2])}"
                : nachtEcken is > 0 and < 3 ? $"Nachtlicht nur an {nachtEcken} von 3 Ecken" : null;
            ds.Add(new D(a, b, c, n.LengthSquared() > 0 ? Vector3.Normalize(n) : n, schicht, summe / 3f, schnee, nacht, schneeEcken, baeume?.Any(x => d >= x.Von && d < x.Bis) == true, uneinig));
        }
        return ds;
    }

    private static string Name(int schicht) => schicht >= 0 && schicht < Texturen.Gepackt.Count ? Texturen.Gepackt[schicht].Kennung : schicht < 0 ? "ohne" : schicht.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string Fa(Vector3 f) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"({f.X:0.00},{f.Y:0.00},{f.Z:0.00})");

    private static (long, long, long) R(Vector3 p) => ((long)MathF.Round(p.X * 2000), (long)MathF.Round(p.Y * 2000), (long)MathF.Round(p.Z * 2000));

    /// <summary>Nachbarn ueber eine gemeinsame Kante (beide Ecken an derselben Stelle, 0,5 mm).</summary>
    private static List<int>[] Nachbarn(List<D> ds)
    {
        var kanten = new Dictionary<((long, long, long), (long, long, long)), List<int>>();
        for (var i = 0; i < ds.Count; i++)
        {
            var p = new[] { R(ds[i].A), R(ds[i].B), R(ds[i].C) };
            for (var j = 0; j < 3; j++)
            {
                var (u, v) = (p[j], p[(j + 1) % 3]);
                var key = u.CompareTo(v) < 0 ? (u, v) : (v, u);
                (kanten.TryGetValue(key, out var l) ? l : kanten[key] = []).Add(i);
            }
        }
        var n = new List<int>[ds.Count];
        for (var i = 0; i < ds.Count; i++)
        {
            n[i] = [];
        }
        foreach (var l in kanten.Values)
        {
            if (l.Count > 8)
            {
                continue;
            }
            foreach (var a in l)
            {
                foreach (var b in l)
                {
                    if (a != b)
                    {
                        n[a].Add(b);
                    }
                }
            }
        }
        return n;
    }

    private static (int, bool, int, int, int) Aussehen(D d) =>
        (d.Schicht, d.Schnee, (int)MathF.Round(d.Farbe.X * 20), (int)MathF.Round(d.Farbe.Y * 20), (int)MathF.Round(d.Farbe.Z * 20));

    private static void Keile(string haus, List<D> ds, List<int>[] nachbarn, Func<int, int, bool> eben, string aus, List<BauFund> funde)
    {
        for (var i = 0; i < ds.Count; i++)
        {
            var d = ds[i];
            if (d.Breite >= KeilBreite || d.Lang < 0.03f || d.Schicht == Texturen.Fenster)
            {
                continue;
            }
            var gleich = nachbarn[i].Where(j => eben(i, j)).ToList();
            if (gleich.Count < 2)
            {
                continue;
            }
            var k = Aussehen(ds[gleich[0]]);
            if (gleich.All(j => Aussehen(ds[j]) == k) && Aussehen(d) != k)
            {
                var riss = d.Lang >= RissLaenge;
                if (aus.Contains(riss ? 'b' : 'a'))
                {
                    continue;
                }
                funde.Add(riss
                    ? new BauFund('b', haus, "Risslinie: schmaler Streifen anderer Farbe quer durch eine Fläche.", "Fehler der Fassadenregel (Flächen gleicher Farbe).", d.Mitte, false)
                    : new BauFund('a', haus, "Keil: schmales Dreieck anderer Farbe in einer Fläche.", "Fehler der Fassadenregel (Flächen gleicher Farbe).", d.Mitte, false));
            }
        }
    }

    private static bool IstWand(int schicht) => schicht >= 0 && schicht < Texturen.Gepackt.Count && Texturen.Gepackt[schicht].Art == "wand";

    private static void Schnee(string haus, List<D> ds, List<int>[] nachbarn, Func<int, int, bool> eben, List<BauFund> funde)
    {
        // Glas traegt nie Schnee (Weisung P12-683 M4), auch ohne Glasmarke (Scheibe ohne Licht): eigene Flaeche
        bool Glas(D x) => x.Schicht == Texturen.Glas || x.Schicht == Texturen.Fenster || (!x.Schnee && StadtTueren.IstGlas(x.Farbe));
        var gesehen = new bool[ds.Count];
        for (var i = 0; i < ds.Count; i++)
        {
            if (gesehen[i] || ds[i].N.Y <= 0.2f || Glas(ds[i]))
            {
                continue;
            }
            var flaeche = new List<int>();
            var offen = new Stack<int>([i]);
            gesehen[i] = true;
            while (offen.Count > 0)
            {
                var a = offen.Pop();
                flaeche.Add(a);
                foreach (var b in nachbarn[a])
                {
                    if (!gesehen[b] && eben(a, b) && !Glas(ds[b]))
                    {
                        gesehen[b] = true;
                        offen.Push(b);
                    }
                }
            }
            var mit = flaeche.Count(x => ds[x].Schnee);
            if (mit > 0 && mit < flaeche.Count)
            {
                var ohne = flaeche.First(x => !ds[x].Schnee);
                funde.Add(new BauFund('c', haus, $"Schnee nur auf einem Teil einer Fläche ({mit} von {flaeche.Count} Dreiecken weiß).",
                    "Fehler der Schneeregel: eine Fläche ist ganz weiß oder ganz ohne Schnee.", ds[ohne].Mitte, false));
            }
        }
    }

    /// <summary>
    /// n (P12-682 N4, Loft): ueber der Tuerplatte ragt ein schmales Band des Modells (Sturz der alten Modelltuer) knapp hinter ihrer
    /// Vorderseite heraus (Oberkante hoechstens <see cref="Tuerfeld.BandBis"/> ueber der Platte): seine Vorderkante und Oberseite
    /// sind eine dunkle Linie ueber der Tuer. Fix: die Platte reicht bis knapp ueber das Band (Tuerfeld.BandOben).
    /// </summary>
    private static void KanteUeberPlatte(string haus, List<D> ds, IReadOnlyList<StadtTuer> tueren, List<BauFund> funde)
    {
        foreach (var t in tueren.Where(t => !t.Modell && t.Hoehe > 0f))
        {
            var aussen = new Vector3(t.Aussen.X, 0, t.Aussen.Y);
            if (aussen.LengthSquared() < 1e-6f)
            {
                continue;
            }
            aussen = Vector3.Normalize(aussen);
            var quer = new Vector3(-aussen.Z, 0, aussen.X);
            var mitte = new Vector3(t.Mitte.X, 0, t.Mitte.Y);
            float Q(Vector3 p) => Vector3.Dot(p - mitte, quer);
            float V(Vector3 p) => Vector3.Dot(p - mitte, aussen);
            var halb = (StadtSzene.TuerBreite / 2f) + 0.05f;
            // Vorderseite der Platte: Flaeche nach aussen in der Ebene der Tuer (die Tuer sitzt vorn auf der Platte), ueber der Tuer
            var platte = ds.Where(d => Vector3.Dot(d.N, aussen) > 0.95f && MathF.Abs(V(d.A)) < 0.002f && MathF.Abs(V(d.B)) < 0.002f
                && MathF.Min(Q(d.A), MathF.Min(Q(d.B), Q(d.C))) < halb && MathF.Max(Q(d.A), MathF.Max(Q(d.B), Q(d.C))) > -halb && MathF.Max(d.A.Y, MathF.Max(d.B.Y, d.C.Y)) > t.Hoehe).ToList();
            if (platte.Count == 0)
            {
                continue;
            }
            var oben = platte.Max(d => MathF.Max(d.A.Y, MathF.Max(d.B.Y, d.C.Y)));
            foreach (var d in ds)
            {
                var pts = new[] { d.A, d.B, d.C };
                var hoch = pts.Max(p => p.Y);
                var tief = pts.Max(p => V(p));
                if (hoch <= oben + 0.0005f || hoch > oben + Tuerfeld.BandBis || tief > -0.0005f || tief < -0.02f
                    || pts.Min(p => Q(p)) > halb || pts.Max(p => Q(p)) < -halb || d.Schicht == Texturen.Glas)
                {
                    continue;
                }
                // die Oberseite des Bandes (unter einem Vordach endet die Wand ohne Oberseite: keine Linie)
                if (d.N.Y > 0.95f && pts.Min(p => p.Y) > oben)
                {
                    funde.Add(new BauFund('n', haus, $"Kante eines Bandes ragt {hoch - oben:0.000} m über die Türplatte (dunkle Linie über der Tür).",
                        "Fehler der Türplatte: sie reicht über schmale Bänder (Sturz) knapp über ihr.", (d.A + d.B + d.C) / 3f, false));
                    break;
                }
            }
        }
    }

    private static void Tuerreste(string haus, List<D> ds, List<int>[] nachbarn, Func<int, int, bool> eben, IReadOnlyList<StadtTuer> tueren, List<BauFund> funde)
    {
        foreach (var t in tueren)
        {
            var aussen = new Vector3(t.Aussen.X, 0, t.Aussen.Y);
            if (aussen.LengthSquared() < 1e-6f)
            {
                continue;
            }
            aussen = Vector3.Normalize(aussen);
            var quer = new Vector3(-aussen.Z, 0, aussen.X);
            var mitte = new Vector3(t.Mitte.X, 0, t.Mitte.Y);
            float Q(Vector3 p) => Vector3.Dot(p - mitte, quer);
            float V(Vector3 p) => Vector3.Dot(p - mitte, aussen);
            var halb = (StadtSzene.TuerBreite / 2f) + 0.05f;
            var oben = MathF.Max(t.Hoehe, 0.3f) + 0.1f;
            // Fassade neben der Tuer: Flaeche nach aussen mit der groessten Summe (Tiefe auf 5 mm)
            var tiefen = new Dictionary<int, float>();
            var vorn = new List<int>();
            for (var i = 0; i < ds.Count; i++)
            {
                var m = ds[i].Mitte;
                if (Vector3.Dot(ds[i].N, aussen) > 0.95f && MathF.Abs(Q(m)) < StadtTueren.NebenTuerWeite && m.Y < oben + 0.3f)
                {
                    vorn.Add(i);
                    var k = (int)MathF.Round(V(m) * 200);
                    tiefen[k] = tiefen.GetValueOrDefault(k) + ds[i].Flaeche;
                }
            }
            if (tiefen.Count == 0)
            {
                continue;
            }
            var fassadeV = tiefen.MaxBy(x => x.Value).Key / 200f;
            // Nische: zusammenhaengende Flaeche nach aussen, 1 bis 6 cm hinter der Fassade, neben (nicht an) der Tuer, ohne Glas
            var gesehen = new HashSet<int>();
            foreach (var i in vorn)
            {
                var tief = fassadeV - V(ds[i].Mitte);
                if (gesehen.Contains(i) || tief < NischeVon || tief > NischeBis || MathF.Abs(Q(ds[i].Mitte)) < halb || ds[i].Schicht == Texturen.Glas
                    || StadtTueren.IstGlas(ds[i].Farbe))
                {
                    continue;
                }
                var gruppe = new List<int>();
                var offen = new Stack<int>([i]);
                gesehen.Add(i);
                while (offen.Count > 0)
                {
                    var a = offen.Pop();
                    gruppe.Add(a);
                    foreach (var b in nachbarn[a].Where(b => !gesehen.Contains(b) && eben(a, b)))
                    {
                        gesehen.Add(b);
                        offen.Push(b);
                    }
                }
                var pts = gruppe.SelectMany(g => new[] { ds[g].A, ds[g].B, ds[g].C }).ToList();
                var breite = pts.Max(Q) - pts.Min(Q);
                var hoch = pts.Max(p => p.Y) - pts.Min(p => p.Y);
                if (breite >= 0.15f && breite <= 0.8f && hoch >= 0.3f && pts.Min(p => p.Y) < 0.2f && gruppe.All(g => !StadtTueren.IstGlas(ds[g].Farbe)))
                {
                    funde.Add(new BauFund('e', haus, "Umriss einer alten Modell-Tür (Nische) neben der Tür.",
                        "Modellform: im Werkzeug ein Modell ohne zweite Tür wählen oder die Tür auf die Nische setzen.", ds[i].Mitte, true));
                }
            }
        }
    }

    private static void Schwebend(string haus, List<D> ds, List<BauFund> funde)
    {
        // Teile = zusammenhaengende Dreiecke (gemeinsame Ecke an derselben Stelle)
        var eltern = Enumerable.Range(0, ds.Count).ToArray();
        int W(int a)
        {
            while (eltern[a] != a)
            {
                eltern[a] = eltern[eltern[a]];
                a = eltern[a];
            }
            return a;
        }
        var ecke = new Dictionary<(long, long, long), int>();
        for (var i = 0; i < ds.Count; i++)
        {
            foreach (var p in (Vector3[])[ds[i].A, ds[i].B, ds[i].C])
            {
                if (ecke.TryGetValue(R(p), out var j))
                {
                    eltern[W(i)] = W(j);
                }
                else
                {
                    ecke[R(p)] = i;
                }
            }
        }
        var teile = Enumerable.Range(0, ds.Count).GroupBy(W).Select(g => g.ToList()).ToList();
        // Raster der Dreiecke fuer die Abstandsfrage (Zellen 0,1)
        const float Z = 0.1f;
        var raster = new Dictionary<(int, int, int), List<int>>();
        (int, int, int) Zelle(Vector3 p) => ((int)MathF.Floor(p.X / Z), (int)MathF.Floor(p.Y / Z), (int)MathF.Floor(p.Z / Z));
        for (var i = 0; i < ds.Count; i++)
        {
            var mn = Vector3.Min(ds[i].A, Vector3.Min(ds[i].B, ds[i].C)) - new Vector3(Beruehrung);
            var mx = Vector3.Max(ds[i].A, Vector3.Max(ds[i].B, ds[i].C)) + new Vector3(Beruehrung);
            var (a, b) = (Zelle(mn), Zelle(mx));
            for (var x = a.Item1; x <= b.Item1; x++)
            {
                for (var y = a.Item2; y <= b.Item2; y++)
                {
                    for (var z = a.Item3; z <= b.Item3; z++)
                    {
                        (raster.TryGetValue((x, y, z), out var l) ? l : raster[(x, y, z)] = []).Add(i);
                    }
                }
            }
        }
        foreach (var teil in teile)
        {
            if (teil.Count == ds.Count)
            {
                continue;
            }
            var meins = teil.ToHashSet();
            // Baumkronen und Bueschel (Pflanzen) haengen gewollt ueber dem Stamm
            if (teil.Count(i => Jahreszeitfarben.IstPflanze(ds[i].Farbe)) * 2 >= teil.Count)
            {
                continue;
            }
            // Ecken, Mitten und Punkte entlang der Kanten (alle 1 cm): ein Teil, das in ein anderes hineinragt (Kamin im Dach), trifft
            // dessen Flaeche an einer Kante
            var punkte = new List<Vector3>();
            foreach (var i in teil)
            {
                punkte.Add(ds[i].Mitte);
                foreach (var (u, v) in (ReadOnlySpan<(Vector3, Vector3)>)[(ds[i].A, ds[i].B), (ds[i].B, ds[i].C), (ds[i].C, ds[i].A)])
                {
                    var n = Math.Clamp((int)MathF.Ceiling(Vector3.Distance(u, v) / Beruehrung), 1, 400);
                    for (var k = 0; k <= n; k++)
                    {
                        punkte.Add(Vector3.Lerp(u, v, k / (float)n));
                    }
                }
            }
            if (punkte.Min(p => p.Y) <= Beruehrung)
            {
                continue;
            }
            // liegt das Teil mit seiner Unterkante auf einer Oberseite (Dach auf dem Haus, Ueberstand erlaubt)?
            var unten = punkte.Min(p => p.Y);
            var (mn, mx) = (punkte.Aggregate(Vector3.Min), punkte.Aggregate(Vector3.Max));
            var kandidaten = new HashSet<int>();
            var (za, zb) = (Zelle(mn with { Y = unten - Beruehrung }), Zelle(mx with { Y = unten + Beruehrung }));
            for (var x = za.Item1; x <= zb.Item1; x++)
            {
                for (var y = za.Item2; y <= zb.Item2; y++)
                {
                    for (var z = za.Item3; z <= zb.Item3; z++)
                    {
                        if (raster.TryGetValue((x, y, z), out var l))
                        {
                            kandidaten.UnionWith(l);
                        }
                    }
                }
            }
            if (kandidaten.Any(j => !meins.Contains(j) && ds[j].N.Y > 0.5f && MathF.Abs(MathF.Max(ds[j].A.Y, MathF.Max(ds[j].B.Y, ds[j].C.Y)) - unten) <= Beruehrung
                && ((Vector3[])[ds[j].A, ds[j].B, ds[j].C, ds[j].Mitte]).Any(q => q.X >= mn.X && q.X <= mx.X && q.Z >= mn.Z && q.Z <= mx.Z)))
            {
                continue;
            }
            var beruehrt = false;
            foreach (var p in punkte)
            {
                if (raster.TryGetValue(Zelle(p), out var l) && l.Any(j => !meins.Contains(j) && Abstand(p, ds[j]) <= Beruehrung))
                {
                    beruehrt = true;
                    break;
                }
            }
            if (!beruehrt)
            {
                var m = punkte.Aggregate(Vector3.Zero, (s, p) => s + p) / punkte.Count;
                funde.Add(new BauFund('f', haus, $"Schwebendes Teil ({teil.Count} Dreiecke) ohne Berührung zum Haus oder Boden (mehr als 1 cm Abstand).",
                    "Modellform: im Werkzeug das Modell verschieben oder ein anderes Modell wählen.", m, true));
            }
        }
    }

    /// <summary>Abstand eines Punkts zu einem Dreieck (naechster Punkt, Ericson).</summary>
    private static float Abstand(Vector3 p, D d)
    {
        Vector3 a = d.A, b = d.B, c = d.C;
        Vector3 ab = b - a, ac = c - a, ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
        if (d1 <= 0 && d2 <= 0) return Vector3.Distance(p, a);
        var bp = p - b;
        float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
        if (d3 >= 0 && d4 <= d3) return Vector3.Distance(p, b);
        var vc = (d1 * d4) - (d3 * d2);
        if (vc <= 0 && d1 >= 0 && d3 <= 0) return Vector3.Distance(p, a + (ab * (d1 / (d1 - d3))));
        var cp = p - c;
        float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        if (d6 >= 0 && d5 <= d6) return Vector3.Distance(p, c);
        var vb = (d5 * d2) - (d1 * d6);
        if (vb <= 0 && d2 >= 0 && d6 <= 0) return Vector3.Distance(p, a + (ac * (d2 / (d2 - d6))));
        var va = (d3 * d6) - (d5 * d4);
        if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return Vector3.Distance(p, b + ((c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)))));
        var den = 1f / (va + vb + vc);
        return Vector3.Distance(p, a + (ab * (vb * den)) + (ac * (vc * den)));
    }

    private static void GlasWand(string haus, List<D> ds, Vector3? fassade, List<BauFund> funde)
    {
        for (var i = 0; i < ds.Count; i++)
        {
            var d = ds[i];
            if (d.Schicht < 0 || d.Schicht >= Texturen.Gepackt.Count)
            {
                continue;
            }
            var wand = Texturen.Gepackt[d.Schicht].Art == "wand";
            if (wand && StadtTueren.IstGlas(d.Farbe) && (fassade is not { } f || Vector3.Distance(d.Farbe, f) > 0.05f))
            {
                funde.Add(new BauFund('g', haus, "Glas mit Wandtextur.", "Fehler der Fassadenregel: Glas wird nie Wand (außer es ist die Wandfarbe des Hauses).", d.Mitte, false));
                return;
            }
            if (d.Schicht == Texturen.Glas && !d.Nacht && !StadtTueren.IstGlas(d.Farbe) && d.Farbe.Z < 0.5f)
            {
                funde.Add(new BauFund('g', haus, "Wand als Glas markiert.", "Fehler der Fassadenregel: nur Glas bekommt das Glas-Material.", d.Mitte, false));
                return;
            }
        }
    }
}
