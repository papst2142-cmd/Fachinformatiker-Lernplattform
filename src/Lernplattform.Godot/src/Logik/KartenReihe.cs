namespace Lernplattform.GodotTeil;

/// <summary>Lage einer Karte und ihres Knopfs in Bildpunkten (oben, Hoehe der Karte, oben des Knopfs).</summary>
public readonly record struct KartenLage(float Oben, float Hoehe, float KnopfOben);

/// <summary>
/// Weisung EE-W12 Fund 1: Karten in einer Reihe (Startbildschirm Lernen | Spielen | Arkade, Arkade-Liste) sind gleich hoch und ihre Knoepfe
/// liegen auf einer Linie, auch wenn ein Text umbricht. Die Lern-Oberflaeche prueft das nach jedem Aufbau (Zeile
/// <c>LERNPROBE karten ...</c>); Karten gehoeren zu einer Reihe, wenn sie gleich hoch oben beginnen. Reines C#, damit die Tests es pruefen.
/// </summary>
public static class KartenReihe
{
    /// <summary>Hoechste erlaubte Abweichung in Bildpunkten (Rundung der Lage auf ganze Bildpunkte).</summary>
    public const float Spiel = 0.5f;

    /// <summary>null = alles in Ordnung, sonst der erste Fund als Satz.</summary>
    public static string? Fehler(IReadOnlyList<KartenLage> karten)
    {
        foreach (var reihe in karten.GroupBy(k => MathF.Round(k.Oben)))
        {
            var erste = reihe.First();
            foreach (var k in reihe.Skip(1))
            {
                if (MathF.Abs(k.Hoehe - erste.Hoehe) > Spiel)
                {
                    return $"Reihe bei {reihe.Key}: Karten ungleich hoch ({erste.Hoehe} gegen {k.Hoehe})";
                }
                if (MathF.Abs(k.KnopfOben - erste.KnopfOben) > Spiel)
                {
                    return $"Reihe bei {reihe.Key}: Knoepfe nicht auf einer Linie ({erste.KnopfOben} gegen {k.KnopfOben})";
                }
            }
        }
        return null;
    }
}
