using System.Globalization;
using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Phase 8 W10 (Sammelliste 150, Nico 3b): was nachts in der Stadt leuchtet. Nur Darstellung (kein Ereignis, kein
/// Spielwert, Fingerabdruecke bleiben): beim Bau der Netze bekommen leuchtende Flaechen die Marke
/// <see cref="Marke"/> auf die Farbe (<see cref="Netz.Leuchten"/>), der Shader mischt sie nachts zum Lampenlicht.
/// Keine echten Lichtquellen, keine Schatten, kein eigener Zeichenaufruf.
/// <list type="bullet">
/// <item>Eigene Bloecke: die Fenster, in denen schon am Tag Licht brennt (Wuerfel <see cref="StadtSzene.Licht"/>).</item>
/// <item>CC0-Modelle: je Glasscheibe (zusammenhaengende Glasflaeche einer Richtung) ein fester Wuerfel, etwa jede
/// zweite; schmale Glaskanten (Dicke einer Scheibe, Seitenkante der Bank) leuchten nie.</item>
/// <item>Phase 8 W11 (Nico P8-45): <see cref="Anzahl"/> Strassenlaternen aus dem Graveyard Kit nach Nicos Skizze
/// (<see cref="Skizze"/>), im eigenen Netz (<see cref="StadtSzene.PaketNetzBauen"/>); nur Glas und Leuchtkern leuchten.</item>
/// </list>
/// </summary>
public static class Nachtlicht
{
    /// <summary>Marke auf der Farbe (alle drei Anteile + 4); Schnee hat + 2 (<see cref="Jahreszeitfarben.SchneeMarke"/>).</summary>
    public const float Marke = 4f;

    /// <summary>
    /// Phase 8 W11 (Nico 28.10.2026 21:58: "Es sind damit nur noch 21 Laternen"): 16 einfache und 5 Doppel-Laternen.
    /// Weisung P8-56 (Nico 29.10.2026): eine einfache Laterne mehr gegenueber Amt und Bank, also 22 (17 einfach, 5 doppelt).
    /// </summary>
    public const int Anzahl = 22, Einfach = 17, Doppelt = 5;

    /// <summary>Anteil leuchtender Glasscheiben an den CC0-Modellen.</summary>
    public const double GlasAnteil = 0.5;

    /// <summary>Schmalere Glasflaechen (zweitgroesste Ausdehnung) leuchten nie: Kanten und Dicke einer Scheibe.</summary>
    public const float GlasMindestens = 0.08f;

    /// <summary>Hoehe einer Laterne (etwa 4 m; 0,72 = 3,6 m Strassenbreite).</summary>
    public const float LaterneHoehe = 0.8f;

    /// <summary>Farbe des Glases der Paket-Laterne (gelb, leuchtet nachts) und des Leuchtkerns.</summary>
    public static readonly Vector3 LampeGlas = new Vector3(255, 192, 68) / 255f;

    private static readonly Vector3 Pfosten = Netz.Farbe("#1F2937");

    /// <summary>Ist die Farbe mit der Marke versehen?</summary>
    public static bool Leuchtet(Vector3 farbe) => farbe.X >= Marke - 0.5f;

    /// <summary>
    /// Glasscheiben eines eben eingefuegten CC0-Modells (Dreiecke ab Index <paramref name="von"/> in
    /// <see cref="Netz.Indizes"/>) markieren:
    /// Dreiecke mit Glasfarbe (<see cref="StadtTueren.IstGlas"/>), die eine Ecke teilen und in dieselbe Richtung
    /// zeigen, bilden eine Scheibe; der Wuerfel aus <paramref name="seed"/> und der Mitte entscheidet je Scheibe.
    /// Rueckgabe: Zahl der leuchtenden Scheiben. <paramref name="dreiecksfarben"/> (aus <see cref="Netz.Hinzu(GrafikModell,
    /// Matrix4x4, Modellfaerbung?, List{Vector3}?)"/>): Glas wird an der Farbe des Dreiecks erkannt, nicht an einer Ecke
    /// (Weisung P12-50: mit Farbverlauf kann die erste Ecke anders aussehen als die Flaeche); ohne Liste die erste Ecke.
    /// </summary>
    public static int GlasMarkieren(Netz netz, int von, string seed, IReadOnlyList<Vector3>? dreiecksfarben = null)
    {
        var indizes = netz.IndizesFeld;
        var dreiecke = new List<int>();
        for (var i = von; i + 2 < indizes.Length; i += 3)
        {
            if (StadtTueren.IstGlas(dreiecksfarben is null ? netz.FarbeAn((int)indizes[i]) : dreiecksfarben[(i - von) / 3]))
            {
                dreiecke.Add(i);
            }
        }
        if (dreiecke.Count == 0)
        {
            return 0;
        }
        // Scheiben: Vereinigung ueber gemeinsame Ecken (auf 1/1000 gerundet) bei gleicher Richtung
        var eltern = Enumerable.Range(0, dreiecke.Count).ToArray();
        int Wurzel(int i)
        {
            while (eltern[i] != i)
            {
                eltern[i] = eltern[eltern[i]];
                i = eltern[i];
            }
            return i;
        }
        var erste = new Dictionary<(int, int, int, int, int, int), int>();
        for (var i = 0; i < dreiecke.Count; i++)
        {
            var n = netz.Normale((int)indizes[dreiecke[i]]);
            var richtung = ((int)MathF.Round(n.X * 20), (int)MathF.Round(n.Y * 20), (int)MathF.Round(n.Z * 20));
            for (var k = 0; k < 3; k++)
            {
                var p = netz.Ort((int)indizes[dreiecke[i] + k]);
                var schluessel = ((int)MathF.Round(p.X * 1000), (int)MathF.Round(p.Y * 1000), (int)MathF.Round(p.Z * 1000),
                    richtung.Item1, richtung.Item2, richtung.Item3);
                if (erste.TryGetValue(schluessel, out var j))
                {
                    eltern[Wurzel(i)] = Wurzel(j);
                }
                else
                {
                    erste[schluessel] = i;
                }
            }
        }
        var scheiben = new Dictionary<int, (Vector3 Min, Vector3 Max, List<int> Dreiecke)>();
        for (var i = 0; i < dreiecke.Count; i++)
        {
            var w = Wurzel(i);
            if (!scheiben.TryGetValue(w, out var s))
            {
                s = (new Vector3(float.MaxValue), new Vector3(float.MinValue), []);
            }
            for (var k = 0; k < 3; k++)
            {
                var p = netz.Ort((int)indizes[dreiecke[i] + k]);
                s.Min = Vector3.Min(s.Min, p);
                s.Max = Vector3.Max(s.Max, p);
            }
            s.Dreiecke.Add(dreiecke[i]);
            scheiben[w] = s;
        }
        var an = 0;
        var ecken = new HashSet<int>();
        foreach (var (min, max, liste) in scheiben.Values)
        {
            var mass = max - min;
            Span<float> seiten = [mass.X, mass.Y, mass.Z];
            seiten.Sort();
            if (seiten[1] < GlasMindestens)
            {
                continue;
            }
            var mitte = (min + max) / 2;
            var name = string.Create(CultureInfo.InvariantCulture, $"{seed}|{MathF.Round(mitte.X, 2)}|{MathF.Round(mitte.Y, 2)}|{MathF.Round(mitte.Z, 2)}");
            if (!StadtSzene.Licht(name, 0, GlasAnteil))
            {
                continue;
            }
            foreach (var d in liste)
            {
                for (var k = 0; k < 3; k++)
                {
                    ecken.Add((int)indizes[d + k]);
                }
            }
            an++;
        }
        foreach (var e in ecken)
        {
            netz.Leuchten(e, e + 1);
        }
        return an;
    }

    /// <summary>
    /// Abstand des Masts von der Strassenmitte an einer Strasse ohne Gehweg (halbe Strassenbreite und 0,14; Fassung 0), und
    /// Abstand der Wunschplaetze, die das Werkzeug in die Stadt-Datei schreibt (unveraendert).
    /// </summary>
    public const float Rand = (StadtSzene.StrassenBreite / 2) + 0.14f;

    /// <summary>
    /// A 1.57.1 (Sammelliste 530, Nico 10.12.2026 P12-734 Frage 1 = b, P12-751 "ganz an die Gehwegkante hinten", P12-755 Fund F1):
    /// an einer Strasse mit Gehweg steht der Mast so weit hinten, dass die SICHTBARE Kante des Fusses buendig an der hinteren
    /// Gehwegkante liegt. Sichtbar ist im Spiel die Oberseite des Fusses: der Ring des Paket-Modells in 0,0656 Hoehe (achteckig,
    /// halbe Breite 0,0679 laengs und quer); das Godot-Spiel legt ihn auf Gehweghoehe, der breitere Bodenring (0,0738) liegt
    /// darunter im Gehweg. Mit 0,074 blieb ein Streifen Pflaster von rund 0,006 hinter der Platte sichtbar.
    /// </summary>
    public const float FussHalb = 0.068f;

    /// <summary>
    /// A 1.57.1 (P12-751): findet die Laterne buendig hinten hoechstens 0,2 laengs keinen freien Platz (Regeln des Spiels,
    /// Lichtraum der Bahn), steht sie so weit vor der hinteren Gehwegkante (Mast 0,62 bei Gehweg 0,35, Stand LAT-03).
    /// </summary>
    public const float VorRandAusweich = 0.09f;

    /// <summary>Abstand des Masts von der Strassenmitte bei diesem Gehweg (je Seite, 0 = ohne Gehweg: <see cref="Rand"/>).</summary>
    public static float Abstand(float gehweg) => gehweg > 0 && !AlterAbstandFuerTests ? (StadtSzene.StrassenBreite / 2) + gehweg - FussHalb : Rand;

    /// <summary>Gegenprobe (nur Tests, AsyncLocal): jede Laterne wie bis A 1.57.0 bei <see cref="Rand"/> (auch mit Gehweg).</summary>
    public static bool AlterAbstandFuerTests { get => AlterAbstand.Value; set => AlterAbstand.Value = value; }

    private static readonly AsyncLocal<bool> AlterAbstand = new();

    /// <summary>Gehweg je Strassenlinie (gleiches Objekt wie in der Liste), fuer <see cref="Abstand"/>.</summary>
    private static Dictionary<IReadOnlyList<Vector2>, float> GehwegJeLinie(IReadOnlyList<IReadOnlyList<Vector2>> strassen, IReadOnlyList<float>? gehwege)
    {
        var d = new Dictionary<IReadOnlyList<Vector2>, float>(ReferenceEqualityComparer.Instance);
        for (var i = 0; gehwege is not null && i < strassen.Count && i < gehwege.Count; i++)
        {
            d[strassen[i]] = gehwege[i];
        }
        return d;
    }

    /// <summary>Kleinster Abstand des Masts zum Kartenrand.</summary>
    public const float KartenRand = 0.3f;

    /// <summary>Kleinster Abstand zwischen zwei Laternen.</summary>
    public const float Zwischen = 1.0f;

    /// <summary>Mindestabstaende des Masts (P8-41/P8-44): Tuer, Weg zur Tuer, Modell und Teil, Fluss.</summary>
    public const float AbstandTuer = 1.5f, AbstandWeg = 0.45f, AbstandModell = 0.2f, AbstandFluss = 0.75f;

    /// <summary>
    /// Nicos Skizze (Weisung P8-45, Anlagen <c>P8-45_Laternen_Nico/01_Laternen_Position_PC.png</c> und
    /// <c>02_Laternen_2_PC.png</c>): blaue Kreise einfach, rot-blaue doppelt. Weisung P8-47: je Skizze die Kamera aus
    /// den Strassenkanten nachgebaut und jeden Kreis auf den Boden zurueckgerechnet. Alle Laternen stehen am Strassenrand im
    /// gleichen Abstand <see cref="Rand"/> (Nico 29.10.2026); die Stelle laengs der Strasse ist so gewaehlt, dass die
    /// Laterne in beiden Skizzen in ihrem Kreis steht (bei 9 und 11 zeigt die zweite Skizze die andere Seite bzw. die
    /// Fahrbahn: dort gilt die erste Skizze). Nr. 4 steht auf der Westseite, weil dort die Schranke fuer die
    /// Fahrtrichtung nach Sueden steht (Nico P8-50). Reihenfolge wie bisher.
    /// Weisung P8-56 (Nico 29.10.2026, Bilder 1 bis 3): Nr. 1 bis 3 an der Strasse noerdlich des Bahnuebergangs je auf
    /// die andere Strassenseite (Nr. 1 tauscht dabei mit dem Beet, siehe <see cref="Beete"/>), Nr. 7 direkt an das
    /// Brueckenende wie Nr. 6 auf der anderen Seite, Nr. 22 neu gegenueber Amt und Bank: die Figur stand auf Bild 3 auf dem Fussweg nach Norden (12,30 bis 12,90), darum steht
    /// die Laterne an der naechsten freien Stelle oestlich davon.
    /// </summary>
    public static readonly (float X, float Z, bool Doppelt)[] Skizze =
    [
        (8.00f, 0.65f, false), (7.00f, 2.55f, false), (8.00f, 5.27f, false), (7.00f, 7.72f, false), (7.00f, 12.61f, true),
        (8.00f, 14.63f, false), (7.00f, 16.52f, false), (3.52f, 20.30f, true), (0.41f, 21.30f, false), (7.60f, 21.30f, true),
        (10.16f, 21.30f, false), (11.89f, 20.30f, false), (18.50f, 21.30f, true), (18.90f, 12.66f, true), (17.90f, 15.19f, false),
        (18.90f, 17.21f, false), (22.83f, 20.30f, false), (26.70f, 21.30f, false), (31.69f, 21.30f, false), (30.30f, 14.76f, false),
        (29.30f, 17.85f, false), (12.95f, 12.10f, false),
    ];

    /// <summary>
    /// Weisung P8-56 (Nico, Bild 1): Laterne 1 tauscht die Strassenseite mit dem Beet; das Beet steht seitdem an der
    /// bisherigen Laternenseite (gesetzt vor allem anderen Kleingruen, nur Darstellung).
    /// </summary>
    public static readonly Vector2[] Beete = [new(6.92f, 0.65f)];

    /// <summary>
    /// Eine Laterne: Nummer (1 bis 22 wie in der Skizze), Mast unten auf <paramref name="Ort"/>, Arm-Richtung (einfach zur
    /// Strasse, doppelt laengs der Strasse), Ziel aus der Skizze und wie weit der Platz davon liegt.
    /// </summary>
    public sealed record Laterne(int Nr, Vector2 Ort, bool Doppelt, Vector2 Richtung, Vector2 Ziel)
    {
        public float Verschoben => Vector2.Distance(Ort, Ziel);
    }

    /// <summary>
    /// Plaetze der Laternen (Weisung P8-47): jeder Kreis der Skizze bleibt an seiner Strasse und auf seiner
    /// Strassenseite, immer im Abstand <see cref="Rand"/> von der Strassenmitte. Ist die Stelle nach den <see cref="Regeln"/>
    /// nicht frei oder naeher als <see cref="Zwischen"/> an einer schon gesetzten Laterne, wandert der Platz in Schritten
    /// von 0,05 nur laengs der Strasse, bis er frei ist (nie auf die andere Seite oder an eine andere Strasse). Die
    /// Plaetze haengen nicht an der Festzeit (die Deko aller Festzeiten bleibt frei) und nicht an der Jahreszeit.
    /// </summary>
    public static List<Laterne> Plaetze(StadtSzene szene)
    {
        var auslassen = szene.LaternenOhnePlatzAuslassen;
        var regeln = new Regeln(szene);
        var liste = new List<Laterne>();
        var skizze = szene.LaternenSkizze;
        var suche = new Strassensuche(szene.Strassen);
        var gehweg = GehwegJeLinie(szene.Strassen, szene.StrassenGehweg);
        for (var nr = 0; nr < skizze.Count; nr++)
        {
            var (x, z, doppelt) = skizze[nr];
            var ziel = new Vector2(x, z);
            var (strasse, laenge0, seite) = suche.Von(ziel);
            if (strasse.Count < 2 && !OhneStrasseAltFuerTests)
            {
                // Sammelliste 271: ohne jede Strasse hat die Laterne keinen Platz; die Pruefung meldet das rot
                // ("Es gibt Laternen, aber keine Straße."), der Bau laesst sie aus statt abzubrechen
                continue;
            }
            var gesamt = Laenge(strasse);
            var rand = Abstand(gehweg.GetValueOrDefault(strasse));
            // A 1.57.1 (P12-751): buendig hinten, wenn dort hoechstens 0,2 laengs ein freier Platz ausserhalb des Lichtraums der
            // Bahn ist; sonst 0,09 vor der hinteren Kante (Stand LAT-03); sonst wie bisher buendig weiter laengs suchen.
            // Ohne Gehweg (Rand) unveraendert.
            var versuche = rand == Rand
                ? [(rand, float.MaxValue, false)]
                : ((float Abstand, float Laengs, bool Lichtraum)[])[(rand, 0.2f, true), (rand + FussHalb - VorRandAusweich, 0.2f, true), (rand, float.MaxValue, false)];
            Laterne? gefunden = null;
            foreach (var (r, laengs, lichtraum) in versuche)
            {
                for (var k = 0; gefunden is null && k * 0.05f <= MathF.Min(gesamt, laengs + 0.0001f); k++)
                {
                    foreach (var s in k == 0 ? (float[])[laenge0] : [laenge0 + (k * 0.05f), laenge0 - (k * 0.05f)])
                    {
                        if (s < 0 || s > gesamt)
                        {
                            continue;
                        }
                        var (p, d) = Punkt(strasse, s);
                        var quer = new Vector2(-d.Y, d.X) * seite;
                        var q = p + (quer * r);
                        if (liste.Any(l => Vector2.Distance(l.Ort, q) < Zwischen) || !regeln.Frei(q)
                            || (lichtraum && szene.Gleise.Any(g => Kurve.Abstand(q, g) < Bahnuebergang.LichtraumHalb + AbstandModell)))
                        {
                            continue;
                        }
                        // A 1.57.1: der Wunschplatz der Datei liegt bei Rand; das Ziel rueckt quer mit, damit "verschoben"
                        // (Pruefung des Werkzeugs, hoechstens 0,2) weiter nur das Stueck laengs der Strasse zaehlt
                        var (_, d0) = Punkt(strasse, laenge0);
                        gefunden = new Laterne(nr + 1, q, doppelt, doppelt ? d : -quer, ziel + (new Vector2(-d0.Y, d0.X) * seite * (r - Rand)));
                        break;
                    }
                }
                if (gefunden is not null)
                {
                    break;
                }
            }
            if (gefunden is null && auslassen)
            {
                // Fund 305 (P12-199): nur die 3D-Ansicht des Werkzeugs laesst die Laterne aus, statt den ganzen Bau abzubrechen;
                // seine Pruefung baut ohne diesen Schalter und meldet sie rot
                continue;
            }
            liste.Add(gefunden ?? throw new InvalidOperationException($"Laterne {nr + 1}: kein freier Platz an ihrer Strasse"));
        }
        return liste;
    }

    /// <summary>
    /// Strasse eines Kreises: die naechste Strasse, auf deren Strecke (nicht hinter ihrem Ende) der Lotfuss liegt
    /// (sonst die naechste ueberhaupt), mit der Laenge bis zum Lotfuss und der Seite (+1 links, -1 rechts der Richtung).
    /// </summary>
    /// <remarks>V3b: viele Abfragen auf denselben Strassen ueber <see cref="Strassensuche"/> (gleiches Ergebnis, schneller).</remarks>
    public static (IReadOnlyList<Vector2> Strasse, float Laenge, float Seite) StrasseVon(IEnumerable<IReadOnlyList<Vector2>> strassen, Vector2 ziel) =>
        new Strassensuche(strassen).Von(ziel);

    /// <summary>Die Rechnung bis A 1.27.0 (jedes Stueck jeder Strasse), Gegenprobe von <see cref="Strassensuche"/>.</summary>
    public static (IReadOnlyList<Vector2> Strasse, float Laenge, float Seite) StrasseVonAlt(IEnumerable<IReadOnlyList<Vector2>> strassen, Vector2 ziel)
    {
        (IReadOnlyList<Vector2> Strasse, float Laenge, float Seite, float Abstand, bool Innen) beste = ([], 0, 1, float.MaxValue, false);
        foreach (var strasse in strassen)
        {
            var bisher = 0f;
            for (var i = 0; i + 1 < strasse.Count; i++)
            {
                var a = strasse[i];
                var b = strasse[i + 1];
                var l = Vector2.Distance(a, b);
                if (l < 1e-4f)
                {
                    continue;
                }
                var d = (b - a) / l;
                var t = Vector2.Dot(ziel - a, d);
                var innen = t >= 0 && t <= l;
                var fuss = a + (d * Math.Clamp(t, 0, l));
                var abstand = Vector2.Distance(ziel, fuss);
                if ((innen && !beste.Innen) || (innen == beste.Innen && abstand < beste.Abstand))
                {
                    var quer = new Vector2(-d.Y, d.X);
                    beste = (strasse, bisher + Math.Clamp(t, 0, l), Vector2.Dot(ziel - fuss, quer) >= 0 ? 1 : -1, abstand, innen);
                }
                bisher += l;
            }
        }
        return (beste.Strasse, beste.Laenge, beste.Seite);
    }

    /// <summary>Gegenprobe Sammelliste 271: Laternen ohne Strasse wie bis A 0.55.0 (der Bau bricht ab).</summary>
    public static bool OhneStrasseAltFuerTests
    {
        get => OhneStrasseAlt.Value;
        set => OhneStrasseAlt.Value = value;
    }

    private static readonly AsyncLocal<bool> OhneStrasseAlt = new();

    /// <summary>Halbe Laenge des Streifens laengs der Strasse, den das Kleingruen um jeden Wunschplatz frei laesst.</summary>
    public const float WunschStreifen = 0.8f;

    /// <summary>
    /// Wunschplatz jedes Kreises am Strassenrand (vor jeder Regel) als Streifen laengs der Strasse (je
    /// <see cref="WunschStreifen"/> vor und hinter dem Kreis): dort setzt das Kleingruen nichts hin (<see cref="StadtSzene"/>),
    /// damit Grasbueschel, Buesche, Steine und Beete keine Laterne weiter von Nicos Platz schieben, auch wenn eine andere
    /// Regel (z. B. ein Brueckenpfosten) sie ein Stueck verschiebt.
    /// </summary>
    public static IEnumerable<(Vector2 A, Vector2 B)> Wunschplaetze(IReadOnlyList<IReadOnlyList<Vector2>> strassen, float breite, float tiefe,
        IReadOnlyList<(float X, float Z, bool Doppelt)> skizze, IReadOnlyList<float>? gehwege = null)
    {
        var gehweg = GehwegJeLinie(strassen, gehwege);
        var alt = AlterAbstandFuerTests;
        var min = new Vector2(KartenRand);
        var max = new Vector2(breite - KartenRand, tiefe - KartenRand);
        // Welle Nachladen A 0.82.0 (grosse Karten): jeder Platz fuer sich auf allen Kernen, Reihenfolge wie die Skizze
        var ohneStrasseAlt = OhneStrasseAltFuerTests;
        var plaetze = new (Vector2 A, Vector2 B)?[skizze.Count];
        // ein Fehler kommt wie bisher als er selbst heraus (nicht verpackt), z. B. in der Gegenprobe OhneStrasseAltFuerTests
        try
        {
            var suche = new Strassensuche(strassen);
            Parallel.For(0, skizze.Count, i => plaetze[i] = Wunschplatz(suche, skizze[i], min, max, ohneStrasseAlt, gehweg, alt));
        }
        catch (AggregateException fehler) when (fehler.InnerExceptions.Count > 0)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(fehler.InnerExceptions[0]).Throw();
        }
        return plaetze.OfType<(Vector2 A, Vector2 B)>().ToList();
    }

    private static (Vector2 A, Vector2 B)? Wunschplatz(Strassensuche suche, (float X, float Z, bool Doppelt) wunsch,
        Vector2 min, Vector2 max, bool ohneStrasseAlt, Dictionary<IReadOnlyList<Vector2>, float> gehweg, bool alt)
    {
        var (x, z, _) = wunsch;
        var (strasse, laenge, seite) = suche.Von(new Vector2(x, z));
        if (strasse.Count < 2 && !ohneStrasseAlt)
        {
            return null;   // Sammelliste 271: Laterne ohne Strasse (siehe Plaetze)
        }
        var (p, d) = Punkt(strasse, laenge);
        // Parallel.For: der AsyncLocal-Schalter der Gegenprobe kommt als Wert mit
        var q = p + (new Vector2(-d.Y, d.X) * seite * (alt ? Rand : Abstand(gehweg.GetValueOrDefault(strasse))));
        // am Kartenrand nur bis zum ersten erlaubten Platz (Regel Kartenrand 0,3)
        return (Vector2.Clamp(q - (d * WunschStreifen), min, max), Vector2.Clamp(q + (d * WunschStreifen), min, max));
    }

    private static float Laenge(IReadOnlyList<Vector2> linie)
    {
        var summe = 0f;
        for (var i = 0; i + 1 < linie.Count; i++)
        {
            summe += Vector2.Distance(linie[i], linie[i + 1]);
        }
        return summe;
    }

    /// <summary>Punkt und Richtung (Laenge 1) nach der Laenge <paramref name="s"/> auf der Linie.</summary>
    private static (Vector2 Punkt, Vector2 Richtung) Punkt(IReadOnlyList<Vector2> linie, float s)
    {
        for (var i = 0; i + 1 < linie.Count; i++)
        {
            var l = Vector2.Distance(linie[i], linie[i + 1]);
            if (l < 1e-4f)
            {
                continue;
            }
            var d = (linie[i + 1] - linie[i]) / l;
            if (s <= l || i + 2 == linie.Count)
            {
                return (linie[i] + (d * MathF.Min(s, l)), d);
            }
            s -= l;
        }
        return (linie[0], Vector2.UnitX);
    }

    /// <summary>
    /// Regeln eines Laternenplatzes (P8-41/P8-44, Sammelliste 158), als Tests: nicht vor einer Tuer oder auf dem Weg zur
    /// Tuer, nicht in oder an Bruecke, Fluss, Haus, Baum, Busch, Stein, Beet, Zaun, Bank, Schild, Haltestelle, Deko
    /// (auch der Deko jeder Festzeit), Gleis und Fahrbahn. Die Deko der heutigen Festzeit zaehlt ueber die Plaetze
    /// aller Festzeiten (so steht jede Laterne an jedem Tag gleich).
    /// </summary>
    public sealed class Regeln
    {
        private readonly StadtSzene _szene;
        private readonly List<(string Name, Vector2 Min, Vector2 Max)> _kaesten = [];

        public Regeln(StadtSzene szene)
        {
            _szene = szene;
            for (var i = 0; i < Math.Min(szene.Stuecke.Count, szene.FestStueckeVon); i++)
            {
                var s = szene.Stuecke[i];
                if (szene.Grafik?.Modell(s.Name) is not { } m)
                {
                    continue;
                }
                var min = new Vector2(float.MaxValue);
                var max = new Vector2(float.MinValue);
                foreach (var x in (float[])[m.Min.X, m.Max.X])
                {
                    foreach (var z in (float[])[m.Min.Z, m.Max.Z])
                    {
                        var w = Vector3.Transform(new Vector3(x, 0, z), s.Lage);
                        min = Vector2.Min(min, new Vector2(w.X, w.Z));
                        max = Vector2.Max(max, new Vector2(w.X, w.Z));
                    }
                }
                _kaesten.Add((s.Name, min, max));
            }
            for (var i = 0; i < Math.Min(szene.Teile.Count, szene.FestTeileVon); i++)
            {
                var t = szene.Teile[i];
                if (t.Art == TeilArt.Band || MathF.Max(t.Y1, t.Y2) < 0.12f)
                {
                    continue;
                }
                _kaesten.Add(("Teil " + t.Art, new Vector2(MathF.Min(t.X1, t.X2), MathF.Min(t.Z1, t.Z2)), new Vector2(MathF.Max(t.X1, t.X2), MathF.Max(t.Z1, t.Z2))));
            }
        }

        private NahRaster<Func<Vector2, bool>>? _raster;

        /// <summary>
        /// Welle Nachladen A 0.82.0 (grosse Karten): genau <c>Pruefen(q).Frei</c>, aber schnell. Jede Sperre steht mit ihrem
        /// Wirkkasten (Gegenstand plus Abstand der Regel) in einem <see cref="NahRaster{T}"/>; ausserhalb davon sperrt sie sicher
        /// nicht. Linien zaehlen je Strecke (der kleinste Abstand ist unter der Grenze genau dann, wenn eine Strecke es ist).
        /// Gleichheit mit <see cref="Pruefen"/> prueft ein Test an vielen Punkten jeder Stadt.
        /// </summary>
        public bool Frei(Vector2 q)
        {
            var sz = _szene;
            if (q.X < KartenRand || q.Y < KartenRand || q.X > sz.Breite - KartenRand || q.Y > sz.Tiefe - KartenRand)
            {
                return false;
            }
            // fein gedrehte Haeuser (wenige) ohne Raster: ihre genaue Grundflaeche muss nicht im Ort-Kasten liegen
            foreach (var fh in sz.Haeuser)
            {
                if (fh.Fein.Aktiv && fh.Abstand(q) < AbstandModell)
                {
                    return false;
                }
            }
            _raster ??= RasterBauen();
            return _raster.Alle(q.X, q.Y, sperrt => !sperrt(q));
        }

        private NahRaster<Func<Vector2, bool>> RasterBauen()
        {
            var sz = _szene;
            var r = new NahRaster<Func<Vector2, bool>>();
            void Kasten(Vector2 min, Vector2 max, float um, Func<Vector2, bool> sperrt) => r.Hinzu(sperrt, min.X - um, min.Y - um, max.X + um, max.Y + um);
            void Punkt(Vector2 p, float um, Func<Vector2, bool> sperrt) => Kasten(p, p, um, sperrt);
            void Linie(IReadOnlyList<Vector2> linie, float halb, float grenze)
            {
                if (linie.Count == 1)
                {
                    var p0 = linie[0];
                    Punkt(p0, halb + grenze, q => Vector2.Distance(q, p0) - halb < grenze);
                    return;
                }
                for (var i = 0; i + 1 < linie.Count; i++)
                {
                    var (a, b) = (linie[i], linie[i + 1]);
                    Kasten(Vector2.Min(a, b), Vector2.Max(a, b), halb + grenze, q => Kurve.AbstandStrecke(q, a, b) - halb < grenze);
                }
            }
            foreach (var (linie, halb) in sz.BaumSperren)
            {
                Linie(linie, halb, 0.08f);
            }
            foreach (var h in sz.Haeuser.Where(h => !h.Fein.Aktiv).Select(h => (h.Min, h.Max))
                .Concat(sz.Orte.Where(o => sz.Haeuser.All(h => !h.Fein.Aktiv || h.Id != o.Id)).Select(o => (Min: o.KastenMin, Max: o.KastenMax))))
            {
                var (hmin, hmax) = h;
                Kasten(new Vector2(hmin.X, hmin.Z), new Vector2(hmax.X, hmax.Z), AbstandModell, q =>
                {
                    var dx = MathF.Max(MathF.Max(hmin.X - q.X, 0), q.X - hmax.X);
                    var dz = MathF.Max(MathF.Max(hmin.Z - q.Y, 0), q.Y - hmax.Z);
                    return MathF.Sqrt((dx * dx) + (dz * dz)) < AbstandModell;
                });
            }
            foreach (var (m, rb) in sz.Baeume)
            {
                Punkt(m, rb + 0.1f, q => Vector2.Distance(q, m) - rb < 0.1f);
            }
            foreach (var t in sz.Tueren)
            {
                var (mitte, anfang) = (t.Mitte, t.WegAnfang);
                Kasten(Vector2.Min(mitte, anfang), Vector2.Max(mitte, anfang), AbstandTuer, q =>
                    MathF.Min(Vector2.Distance(q, mitte), Vector2.Distance(q, anfang)) < AbstandTuer
                    || Kurve.Abstand(q, (IReadOnlyList<Vector2>)[mitte, anfang]) < AbstandWeg);
            }
            foreach (var (_, kmin, kmax) in _kaesten)
            {
                Kasten(kmin, kmax, AbstandModell, q =>
                {
                    var dx = MathF.Max(MathF.Max(kmin.X - q.X, 0), q.X - kmax.X);
                    var dz = MathF.Max(MathF.Max(kmin.Y - q.Y, 0), q.Y - kmax.Y);
                    return MathF.Sqrt((dx * dx) + (dz * dz)) < AbstandModell;
                });
            }
            foreach (var (_, gx, gz, gr) in sz.GruenKlein?.Plaetze ?? [])
            {
                var g = new Vector2(gx, gz);
                Punkt(g, gr + AbstandModell, q => Vector2.Distance(q, g) - gr < AbstandModell);
            }
            foreach (var (p, rf) in sz.FestPlaetzeAlle)
            {
                Punkt(p, rf + 0.15f, q => Vector2.Distance(q, p) - rf < 0.15f);
            }
            foreach (var k in sz.Andreaskreuze)
            {
                var punkte = Bahnuebergang.Grundpunkte(k);
                var min = punkte.Aggregate(Vector2.Min);
                var max = punkte.Aggregate(Vector2.Max);
                Kasten(min, max, AbstandModell, q => punkte.Min(p => Vector2.Distance(q, p)) < AbstandModell);
            }
            foreach (var u in sz.Uebergaenge)
            {
                var um = u.Mitte;
                Punkt(um, 0.5f + AbstandModell, q => Vector2.Distance(q, um) - 0.5f < AbstandModell);
            }
            foreach (var (mitte, richtung, halbLaenge, halbBreite) in sz.BrueckenKaesten)
            {
                var weit = MathF.Sqrt((halbLaenge * halbLaenge) + (halbBreite * halbBreite)) + AbstandModell;
                Punkt(mitte, weit, q =>
                {
                    var rq = q - mitte;
                    var laengs = MathF.Max(0, MathF.Abs(Vector2.Dot(rq, richtung)) - halbLaenge);
                    var quer = MathF.Max(0, MathF.Abs(Vector2.Dot(rq, new Vector2(-richtung.Y, richtung.X))) - halbBreite);
                    return MathF.Sqrt((laengs * laengs) + (quer * quer)) < AbstandModell;
                });
            }
            foreach (var f in sz.Fluesse)
            {
                Linie(f, StadtSzene.FlussBreite / 2, AbstandFluss);
            }
            return r;
        }

        /// <summary>Ist der Platz frei? Sonst der erste verletzte Grund und sein Abstand.</summary>
        public (bool Frei, string Grund, float Abstand) Pruefen(Vector2 q)
        {
            var sz = _szene;
            if (q.X < KartenRand || q.Y < KartenRand || q.X > sz.Breite - KartenRand || q.Y > sz.Tiefe - KartenRand)
            {
                return (false, "Kartenrand", 0);
            }
            foreach (var (linie, halb) in sz.BaumSperren)
            {
                var d = Kurve.Abstand(q, linie) - halb;
                if (d < 0.08f)
                {
                    return (false, halb >= (StadtSzene.StrassenBreite / 2) - 0.01f ? "Fahrbahn oder Gleis" : "Fussweg", d);
                }
            }
            // Welle A 0.70.0: ein fein gedrehtes Haus mit seiner genauen Grundflaeche (sein Ort-Kasten ist nur der Kasten darum)
            foreach (var fh in sz.Haeuser.Where(h => h.Fein.Aktiv))
            {
                if (fh.Abstand(q) is var fd && fd < AbstandModell)
                {
                    return (false, "Haus", fd);
                }
            }
            foreach (var h in sz.Haeuser.Where(h => !h.Fein.Aktiv).Select(h => (h.Min, h.Max))
                .Concat(sz.Orte.Where(o => sz.Haeuser.All(h => !h.Fein.Aktiv || h.Id != o.Id)).Select(o => (Min: o.KastenMin, Max: o.KastenMax))))
            {
                var dx = MathF.Max(MathF.Max(h.Min.X - q.X, 0), q.X - h.Max.X);
                var dz = MathF.Max(MathF.Max(h.Min.Z - q.Y, 0), q.Y - h.Max.Z);
                var d = MathF.Sqrt((dx * dx) + (dz * dz));
                if (d < AbstandModell)
                {
                    return (false, "Haus", d);
                }
            }
            foreach (var (m, r) in sz.Baeume)
            {
                var d = Vector2.Distance(q, m) - r;
                if (d < 0.1f)
                {
                    return (false, "Baum", d);
                }
            }
            foreach (var t in sz.Tueren)
            {
                var d = MathF.Min(Vector2.Distance(q, t.Mitte), Vector2.Distance(q, t.WegAnfang));
                if (d < AbstandTuer)
                {
                    return (false, "Tuer " + t.Ort, d);
                }
                var w = Kurve.Abstand(q, (IReadOnlyList<Vector2>)[t.Mitte, t.WegAnfang]);
                if (w < AbstandWeg)
                {
                    return (false, "Weg zur Tuer " + t.Ort, w);
                }
            }
            foreach (var (name, min, max) in _kaesten)
            {
                var dx = MathF.Max(MathF.Max(min.X - q.X, 0), q.X - max.X);
                var dz = MathF.Max(MathF.Max(min.Y - q.Y, 0), q.Y - max.Y);
                var d = MathF.Sqrt((dx * dx) + (dz * dz));
                if (d < AbstandModell)
                {
                    return (false, name, d);
                }
            }
            foreach (var (art, gx, gz, gr) in sz.GruenKlein?.Plaetze ?? [])
            {
                var d = Vector2.Distance(q, new Vector2(gx, gz)) - gr;
                if (d < AbstandModell)
                {
                    return (false, "Gruen " + art, d);
                }
            }
            foreach (var (p, r) in sz.FestPlaetzeAlle)
            {
                var d = Vector2.Distance(q, p) - r;
                if (d < 0.15f)
                {
                    return (false, "Fest-Deko", d);
                }
            }
            foreach (var k in sz.Andreaskreuze)
            {
                var d = Bahnuebergang.Grundpunkte(k).Min(p => Vector2.Distance(q, p));
                if (d < AbstandModell)
                {
                    return (false, "Andreaskreuz", d);
                }
            }
            foreach (var u in sz.Uebergaenge)
            {
                var d = Vector2.Distance(q, u.Mitte) - 0.5f;
                if (d < AbstandModell)
                {
                    return (false, "Bahnuebergang", d);
                }
            }
            // Bruecke samt Bruestung und Endpfosten (P8-47: genau am Grundriss gemessen, vorher Kreis 1,2 um die Mitte)
            foreach (var (mitte, richtung, halbLaenge, halbBreite) in sz.BrueckenKaesten)
            {
                var r = q - mitte;
                var laengs = MathF.Max(0, MathF.Abs(Vector2.Dot(r, richtung)) - halbLaenge);
                var quer = MathF.Max(0, MathF.Abs(Vector2.Dot(r, new Vector2(-richtung.Y, richtung.X))) - halbBreite);
                var d = MathF.Sqrt((laengs * laengs) + (quer * quer));
                if (d < AbstandModell)
                {
                    return (false, "Bruecke", d);
                }
            }
            foreach (var f in sz.Fluesse)
            {
                var d = Kurve.Abstand(q, f) - (StadtSzene.FlussBreite / 2);
                if (d < AbstandFluss)
                {
                    return (false, "Fluss", d);
                }
            }
            return (true, "-", 0);
        }
    }

    /// <summary>Hoehe des Paket-Modells der Laterne (etwas hoeher als die W10-Laterne).</summary>
    public const float PaketHoehe = LaterneHoehe * 1.15f;

    /// <summary>Lage des Paket-Modells einer Laterne (Anker am Mast, Modell-Z = Arm).</summary>
    public static Matrix4x4 Lage(GrafikModell m, Laterne l)
    {
        var s = PaketHoehe / (m.Max.Y - m.Min.Y);
        return StadtSzene.Lage(m, new Vector3(0, m.Min.Y, 0), new Vector3(s), new Vector3(l.Ort.X, 0, l.Ort.Y), l.Richtung);
    }

    /// <summary>Name des Paket-Modells einer Laterne.</summary>
    public static string Modell(Laterne l) => l.Doppelt ? "gy-lightpost-double" : "gy-lightpost-single";

    /// <summary>
    /// Eine Laterne ins Netz: nah das Paket-Modell, nur das gelbe Glas leuchtet nachts, dazu je Lampe ein Leuchtkern
    /// (Kasten der Glasflaechen, quer etwas groesser), damit die Lampe nachts deutlich leuchtet (P8-42); fern ein Mast
    /// und je Lampe ein leuchtender Wuerfel.
    /// </summary>
    public static void Hinzu(Netz netz, GrafikBibliothek grafik, Laterne l, bool fern)
    {
        if (grafik.Modell(Modell(l)) is not { } m)
        {
            return;
        }
        var lage = Lage(m, l);
        var kaesten = GlasKaesten(m, LampeGlas);
        if (fern)
        {
            const float mast = 0.025f;
            netz.Hinzu(new Teil(TeilArt.Quader, l.Ort.X - mast, 0, l.Ort.Y - mast, l.Ort.X + mast, PaketHoehe * 0.9f, l.Ort.Y + mast, Pfosten));
            foreach (var (kmin, kmax) in kaesten)
            {
                var c = Vector3.Transform((kmin + kmax) / 2, lage);
                const float halb = 0.045f;
                var von = netz.AnzahlEcken;
                netz.Hinzu(new Teil(TeilArt.Quader, c.X - halb, c.Y - halb, c.Z - halb, c.X + halb, c.Y + halb, c.Z + halb, LampeGlas));
                netz.Leuchten(von, netz.AnzahlEcken);
            }
            return;
        }
        // Glas an der Farbe des Dreiecks erkannt, die Marke kommt auf die Farbe jeder Ecke (Weisung P12-50)
        netz.Hinzu(m, lage, (i, grund, _, _) => IstGlas(m.Farbe(i)) ? grund + new Vector3(Marke) : grund);
        foreach (var (kmin, kmax) in kaesten)
        {
            var mitte = (kmin + kmax) / 2;
            var halb = (kmax - kmin) / 2 * new Vector3(1.12f, 0.92f, 1.12f);
            var von = netz.AnzahlEcken;
            netz.Hinzu(Kasten(mitte - halb, mitte + halb, LampeGlas), lage);
            netz.Leuchten(von, netz.AnzahlEcken);
        }
    }

    /// <summary>Ist die Farbe das gelbe Glas der Paket-Laterne?</summary>
    public static bool IstGlas(Vector3 farbe) => Vector3.Distance(farbe, LampeGlas) < 0.05f;

    /// <summary>Kaesten der Glasflaechen (Farbe <paramref name="glas"/>), getrennt nach der Seite (Modell-Z).</summary>
    public static List<(Vector3 Min, Vector3 Max)> GlasKaesten(GrafikModell m, Vector3 glas)
    {
        var gruppen = new SortedDictionary<int, (Vector3 Min, Vector3 Max)>();
        for (var d = 0; d < m.Dreiecke; d++)
        {
            var f = new Vector3(m.Farben[d * 3], m.Farben[(d * 3) + 1], m.Farben[(d * 3) + 2]) / 255f;
            if (Vector3.Distance(f, glas) >= 0.05f)
            {
                continue;
            }
            for (var e = 0; e < 3; e++)
            {
                var o = new Vector3(m.Ecken[(d * 9) + (e * 3)], m.Ecken[(d * 9) + (e * 3) + 1], m.Ecken[(d * 9) + (e * 3) + 2]);
                var k = o.Z > 0.05f ? 1 : o.Z < -0.05f ? -1 : 0;
                gruppen[k] = gruppen.TryGetValue(k, out var g) ? (Vector3.Min(g.Min, o), Vector3.Max(g.Max, o)) : (o, o);
            }
        }
        return [.. gruppen.Values];
    }

    /// <summary>Kasten als Modell (12 Dreiecke) in einer Farbe.</summary>
    private static GrafikModell Kasten(Vector3 a, Vector3 b, Vector3 farbe)
    {
        var e = new List<float>();
        Vector3 P(int i) => new((i & 1) == 0 ? a.X : b.X, (i & 2) == 0 ? a.Y : b.Y, (i & 4) == 0 ? a.Z : b.Z);
        int[][] seiten = [[0, 2, 3, 1], [4, 5, 7, 6], [0, 1, 5, 4], [2, 6, 7, 3], [0, 4, 6, 2], [1, 3, 7, 5]];
        foreach (var s in seiten)
        {
            foreach (var i in (int[])[s[0], s[1], s[2], s[0], s[2], s[3]])
            {
                var p = P(i);
                e.AddRange([p.X, p.Y, p.Z]);
            }
        }
        var f = new byte[12 * 3];
        for (var i = 0; i < 12; i++)
        {
            f[i * 3] = (byte)MathF.Round(farbe.X * 255);
            f[(i * 3) + 1] = (byte)MathF.Round(farbe.Y * 255);
            f[(i * 3) + 2] = (byte)MathF.Round(farbe.Z * 255);
        }
        return new GrafikModell("kasten", [.. e], f);
    }
}
