namespace Lernplattform.GodotTeil;

/// <summary>Rechteck im Bild (Bildpunkte, links/oben, Breite/Hoehe).</summary>
public readonly record struct BildRechteck(double Links, double Oben, double Breite, double Hoehe)
{
    public double Rechts => Links + Breite;

    public double Unten => Oben + Hoehe;

    /// <summary>Ueberdeckte Flaeche mit <paramref name="b"/> in Bildpunkten (0 = keine Ueberlappung).</summary>
    public double Schnitt(BildRechteck b) =>
        Math.Max(0, Math.Min(Rechts, b.Rechts) - Math.Max(Links, b.Links)) * Math.Max(0, Math.Min(Unten, b.Unten) - Math.Max(Oben, b.Oben));

    /// <summary>Kleinstes Rechteck um die Punkte (null ohne Punkte).</summary>
    public static BildRechteck? Um(IEnumerable<(double X, double Y)> punkte)
    {
        var liste = punkte.ToList();
        if (liste.Count == 0)
        {
            return null;
        }
        var (l, o) = (liste.Min(p => p.X), liste.Min(p => p.Y));
        return new BildRechteck(l, o, liste.Max(p => p.X) - l, liste.Max(p => p.Y) - o);
    }
}

/// <summary>
/// Umstieg Godot (Weisung GU-07, Nico 17.12.2026 21:43 MEZ): wo die Umbau-Karte steht. Sie darf den Kartonstapel (seinen Umriss im Bild)
/// nie verdecken. Reihenfolge: darueber; passt es nicht, darunter; dann links, dann rechts daneben; immer im freien Bereich (zwischen
/// Kopfzeile und Knoepfen, <see cref="Rand"/> vom Bildrand). Ist der Stapel nicht im Bild: oben in der Mitte wie bisher. Passt keine
/// Seite ganz (Stapel groesser als das Bild), nimmt sie die Lage mit der kleinsten Ueberdeckung. Vorher (App und Godot bis GU-07): die
/// Karte hing am Punkt 1,6 m ueber der Stapelmitte und wurde an den freien Bereich geklemmt, oben im Bild also genau auf den Stapel.
/// </summary>
public static class UmbauLage
{
    /// <summary>Abstand zum Stapel und unter der Kopfzeile (Punkte, wie die App).</summary>
    public const double Abstand = 8;

    /// <summary>Abstand zum Rand des freien Bereichs (Punkte, wie die App).</summary>
    public const double Rand = 4;

    /// <summary>Lage (links, oben) der Karte der Groesse <paramref name="karte"/> (Breite, Hoehe) in Bildpunkten.</summary>
    public static (double Links, double Oben) Lage(double bildBreite, double bildHoehe, double freiOben, double freiUnten,
        (double Breite, double Hoehe) karte, BildRechteck? stapel, double massstab = 1)
    {
        var (b, h) = karte;
        var (abstand, rand) = (Abstand * massstab, Rand * massstab);
        var minX = rand;
        var maxX = Math.Max(minX, bildBreite - b - rand);
        var minY = freiOben + rand;
        var maxY = Math.Max(minY, bildHoehe - freiUnten - h - rand);
        double X(double x) => Math.Clamp(x, minX, maxX);
        double Y(double y) => Math.Clamp(y, minY, maxY);
        var bild = new BildRechteck(0, 0, bildBreite, bildHoehe);
        if (stapel is not { } s || s.Schnitt(bild) <= 0)
        {
            return (X((bildBreite - b) / 2), Y(freiOben + abstand));
        }
        var (mx, my) = (s.Links + (s.Breite / 2), s.Oben + (s.Hoehe / 2));
        (double X, double Y)[] wahl =
        [
            (X(mx - (b / 2)), s.Oben - h - abstand),
            (X(mx - (b / 2)), s.Unten + abstand),
            (s.Links - b - abstand, Y(my - (h / 2))),
            (s.Rechts + abstand, Y(my - (h / 2))),
        ];
        foreach (var (x, y) in wahl)
        {
            if (x >= minX && x <= maxX && y >= minY && y <= maxY && new BildRechteck(x, y, b, h).Schnitt(s) <= 0)
            {
                return (x, y);
            }
        }
        // keine Seite passt ganz: die Lage mit der kleinsten Ueberdeckung (bei Gleichstand die erste der Reihenfolge)
        return wahl.Select(w => (X: X(w.X), Y: Y(w.Y))).MinBy(w => new BildRechteck(w.X, w.Y, b, h).Schnitt(s));
    }
}
