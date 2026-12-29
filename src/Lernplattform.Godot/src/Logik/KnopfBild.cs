namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.67.10 (Weisung GU-45bv Punkt 2, Meldung GU-104): Masse fuer das Bild eines runden Knopfs (<c>HudRund</c>, Haupt.HudRundBild.cs).
/// Der Knopf zeichnet seine Linien nur bei einer Aenderung einmal in ein eigenes Bild und zeigt dann nur dieses (ein Aufruf an die
/// Grafikkarte statt bis zu 94). Das Bild muss alles fassen, was der Knopf zeichnet, und Bildpunkt auf Bildpunkt liegen.
/// </summary>
public static class KnopfBild
{
    /// <summary>
    /// Bildpunkte, die der Knopf ueber seinen Rand hinaus zeichnet. Leuchtend: Schein von Halbmesser + 2 Punkte bis 3 Sigma (Sigma
    /// 7 Punkte) weiter, Ringe 1 Bildpunkt dick, also bis 23 Punkte und 1 Bildpunkt hinaus; dazu 2 Bildpunkte Glaettung. Sonst nur
    /// die Glaettung der Kanten (Godot legt bei geglaetteten Linien etwa 1 Bildpunkt Saum an).
    /// </summary>
    public static int Rand(bool leuchtet, double massstab) =>
        leuchtet ? (int)Math.Ceiling((23 * massstab) + 3) : 2;

    /// <summary>Groesse des Bilds in ganzen Bildpunkten: Knopf, Rand auf beiden Seiten und 1 Bildpunkt fuer den Bruchteil der Lage.</summary>
    public static (int Breite, int Hoehe) Groesse(double breite, double hoehe, int rand) =>
        ((int)Math.Ceiling(breite + (2 * rand) + 1), (int)Math.Ceiling(hoehe + (2 * rand) + 1));

    /// <summary>
    /// Wie Godot eine Oberflaeche zum Eltern-Teil legt: mit „snap controls to pixels“ (Vorgabe) auf den naechsten ganzen Bildpunkt,
    /// halbe nach oben (<c>Control::_update_canvas_item_transform</c>: floor(lage + 0,5)), sonst genau.
    /// </summary>
    public static double Gelegt(double lage, bool runden) => runden ? Math.Floor(lage + 0.5) : lage;

    /// <summary>Bruchteil eines Bildpunkts, an dem Godot den Knopf wirklich zeichnet (Summe der gelegten Stufen bis zur Ebene).</summary>
    public static double Bruch(IEnumerable<double> stufen, double ebene, bool runden)
    {
        var lage = ebene;
        foreach (var s in stufen)
        {
            lage += Gelegt(s, runden);
        }
        return lage - Math.Floor(lage);
    }
}
