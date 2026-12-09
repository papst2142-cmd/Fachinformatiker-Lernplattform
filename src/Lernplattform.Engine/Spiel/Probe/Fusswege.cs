using System.Numerics;
using Lernplattform.Core.Daten;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>Ein Fussweg aus <c>stadtdaten.fusswege</c>: Eckpunkte wie gesetzt und der Wunschradius je Eckpunkt.</summary>
public sealed record Fussweg(IReadOnlyList<Vector2> Punkte, IReadOnlyList<float>? Radien)
{
    /// <summary>Der gezeichnete Linienzug (Ecken als Kreisboegen wie beim Fluss).</summary>
    public List<Vector2> Glatt { get; } = Kurve.Glatt(Punkte, Radien, Fusswege.Radius);
}

/// <summary>
/// Welle Z (A 0.48.0 / S 0.14.0, Weisung P12-71, Nico P12-67 Frage 4 = a): eigene Fusswege ohne Strasse, z. B. durch einen
/// Park oder zu einem Platz. Sie liegen in <c>stadtdaten.fusswege</c> (<c>[{punkte: [[x, y], …], radien: [r, …]}]</c>),
/// nicht in <c>karte.landschaft</c>: die Ladepruefung des Spiels (<c>SpielPruefung</c>, wie Python) kennt dort nur die
/// alten Arten, und Teiche, Stege und Katalog-Stuecke liegen aus demselben Grund in den Stadtdaten. Ein Fussweg ist nur
/// Darstellung und Laufraster: hell wie die Wege zu den Tueren, <see cref="Breite"/> breit, frei zum Gehen, Baeume und
/// Kleingruen halten Abstand; keine Autos, keine Mittellinie, keine Ereignisart, kein Feld im Spielstand. Ohne
/// <c>fusswege</c> (Fassung 0) aendert sich nichts.
/// </summary>
public static class Fusswege
{
    public const string Abschnitt = "fusswege";

    /// <summary>Breite eines Fusswegs (wie der Weg von der Tuer zur Strasse).</summary>
    public const float Breite = StadtSzene.WegBreite;

    /// <summary>Wunschradius einer Ecke ohne Feld <c>radien</c>.</summary>
    public const float Radius = 1f;

    /// <summary>Erlaubte Radien je Eckpunkt (wie die Kurven der Strassen).</summary>
    public static readonly IReadOnlyList<double> Radien = [1, 2, 3];

    /// <summary>So nah (Karteneinheiten) muss ein Ende eines Fusswegs am Ende eines Stegs liegen, damit es an ihn anschliesst.</summary>
    public const float StegNaehe = 0.3f;

    /// <summary>Gegenprobe A 1.51.0 (Weisung P12-627): Fusswege gezeichnet wie bis A 1.50.0 (nur Tests, je Ablauf).</summary>
    public static bool GezeichnetAltFuerTests { get => GezeichnetAlt.Value; set => GezeichnetAlt.Value = value; }
    private static readonly AsyncLocal<bool> GezeichnetAlt = new();

    /// <summary>Gegenprobe GP-72: Fusswege am Gehweg enden wie bis A 1.55.4 genau an seinem Rand (nur Tests, je Ablauf).</summary>
    public static bool AnGehwegAltFuerTests { get => AnGehwegAlt.Value; set => AnGehwegAlt.Value = value; }
    private static readonly AsyncLocal<bool> AnGehwegAlt = new();

    /// <summary>So nah (Karteneinheiten) muss ein Ende eines Fusswegs am Rand eines Gehwegs liegen, damit es an ihn anschliesst.</summary>
    public const float GehwegNaehe = 0.05f;

    /// <summary>
    /// Welle A 1.51.0 (Weisung P12-627, Nico Bild 1: Weg zum Steg nicht angeschlossen): die gezeichnete Linie eines Fusswegs.
    /// Endet er an einem Steg (Ende hoechstens <see cref="StegNaehe"/> vom Ende des Stegs), laeuft das letzte Stueck (eine
    /// Wegbreite lang) in der Achse des Stegs und reicht eine halbe Wegbreite unter die Bretter: vorher endete das Band schraeg
    /// zur Steg-Kante (eine Ecke vor dem Steg, Luecke bis 0,09). Ein kurzer Versatz wird wie bei den Wegen zu den Tueren zu einer
    /// Ecke (<see cref="StadtTuerweg.VersatzGlaetten"/>). Nur Darstellung: Laufraster, Baeume und Stadt-Daten nutzen weiter
    /// <see cref="Fussweg.Glatt"/>.
    /// </summary>
    /// <remarks>
    /// Weisung GP-72 (Nico 09.12.2026: "der Weg vom Steg, der an die Strasse angrenzt ... nicht vernuenftig aneinander
    /// gesnappt"): endet ein Fussweg am Gehweg einer Strasse (<paramref name="gehwege"/>: Mittellinie und halbe Breite bis zum
    /// Aussenrand des Gehwegs; Ende hoechstens <see cref="GehwegNaehe"/> ausserhalb), reicht er eine halbe Wegbreite in seiner
    /// Richtung unter den Gehweg. Vorher endete er genau an dessen Rand; traf er ihn nicht ganz rechtwinklig (Nicos Weg vom Steg:
    /// 3,6 Grad schief), blieb zwischen Wegende und Gehweg ein spitzer Keil Schnee (bis 3 cm breit, im Spiel ein heller Strich).
    /// Unter dem Gehweg ist das Stueck nicht zu sehen (Weg liegt tiefer), in Godot gehoert es zur selben Flaeche.
    /// </remarks>
    public static List<Vector2> Gezeichnet(Fussweg weg, IReadOnlyList<Steg> stege, IReadOnlyList<(List<Vector2> Linie, float Halb)>? gehwege = null)
    {
        if (GezeichnetAlt.Value)
        {
            return weg.Glatt;
        }
        var (p, r) = StadtTuerweg.VersatzGlaetten(weg.Punkte, weg.Radien ?? [.. weg.Punkte.Select(_ => Radius)], Breite);
        if (p.Count < 2)
        {
            return weg.Glatt;
        }
        foreach (var amEnde in (bool[])[false, true])
        {
            var ende = amEnde ? p[^1] : p[0];
            var treffer = stege.SelectMany(s => (Vector2[])[s.Enden.A, s.Enden.B], (s, e) => (Steg: s, E: e))
                .Where(t => Vector2.Distance(t.E, ende) <= StegNaehe)
                .OrderBy(t => Vector2.Distance(t.E, ende)).ToList();
            if (treffer.Count == 0)
            {
                // GP-72: am Gehweg eine halbe Wegbreite weiter (unter den Gehweg)
                if (!AnGehwegAlt.Value && gehwege is not null && gehwege.Any(g => Kurve.Abstand(ende, g.Linie) <= g.Halb + GehwegNaehe))
                {
                    var davor = amEnde ? p[^2] : p[1];
                    if (Vector2.Distance(davor, ende) > 1e-4f)
                    {
                        var weiter = ende + (Vector2.Normalize(ende - davor) * (Breite / 2));
                        if (amEnde)
                        {
                            p[^1] = weiter;
                        }
                        else
                        {
                            p[0] = weiter;
                        }
                    }
                }
                continue;
            }
            var (steg, stegEnde) = treffer[0];
            var raus = Vector2.Normalize(stegEnde - new Vector2(steg.X, steg.Z));
            var unter = stegEnde - (raus * (Breite / 2));
            var vor = stegEnde + (raus * Breite);
            if (amEnde)
            {
                p[^1] = unter;
                r[^1] = Radius;
                if (Vector2.Distance(p[^2], vor) > 0.05f && Vector2.Dot(Vector2.Normalize(unter - p[^2]), -raus) < 0.9999f)
                {
                    p.Insert(p.Count - 1, vor);
                    r.Insert(r.Count - 1, Radius);
                }
            }
            else
            {
                p[0] = unter;
                r[0] = Radius;
                if (Vector2.Distance(p[1], vor) > 0.05f && Vector2.Dot(Vector2.Normalize(unter - p[1]), -raus) < 0.9999f)
                {
                    p.Insert(1, vor);
                    r.Insert(1, Radius);
                }
            }
        }
        return Kurve.Glatt(p, r, Radius);
    }

    /// <summary>
    /// Alle Fusswege der Stadtdaten. Nur gueltige Eintraege (die Pruefung des Werkzeugs meldet jeden anderen als roten
    /// Fund und sperrt damit den Export; ins Spiel kommt nur eine Fassung ohne Rot).
    /// </summary>
    public static List<Fussweg> Alle(PyObjekt? stadtDaten)
    {
        var liste = new List<Fussweg>();
        if (stadtDaten is null || Get(stadtDaten, Abschnitt) is not List<object?> eintraege)
        {
            return liste;
        }
        foreach (var e in eintraege)
        {
            if (Lesen(e) is { } f)
            {
                liste.Add(f);
            }
        }
        return liste;
    }

    /// <summary>Einen Eintrag lesen (null = falsch gespeichert: kein Objekt, weniger als zwei Punkte, keine Zahlen,
    /// <c>radien</c> nicht je Punkt eine Zahl).</summary>
    public static Fussweg? Lesen(object? eintrag)
    {
        if (eintrag is not PyObjekt o || Get(o, "punkte") is not List<object?> punkte || punkte.Count < 2)
        {
            return null;
        }
        var p = new List<Vector2>();
        foreach (var q in punkte)
        {
            if (q is not List<object?> { Count: 2 } xy || xy[0] is not (long or double) || xy[1] is not (long or double))
            {
                return null;
            }
            p.Add(new Vector2((float)Py.F(xy[0]), (float)Py.F(xy[1])));
        }
        List<float>? radien = null;
        if (Py.Hat(o, "radien"))
        {
            if (o["radien"] is not List<object?> r || r.Count != p.Count || r.Any(w => w is not (long or double)))
            {
                return null;
            }
            radien = [.. r.Select(w => (float)Py.F(w))];
        }
        return new Fussweg(p, radien);
    }
}
