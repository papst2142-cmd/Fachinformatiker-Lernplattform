using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2, Teil P2-B2 (Weisung GP-59, Kurzplan GP-44 B2): welche Haeuser (draussen) und Waende (drinnen) halb durchsichtig werden,
/// genau wie im bisherigen Spiel (<c>StadtFlaeche.DarstellungRechnen</c>, Sammelliste 102): draussen jedes Haus, das die Strecken vom
/// Auge zu Fuss, Mitte und Kopf der Figur schneidet (<see cref="StadtSzene.Verdeckt(System.Numerics.Vector3, float, float, float, ICollection{StadtHaus})"/>),
/// drinnen die Waende nach <see cref="Innenraum.Durchsichtig"/>; in der Ich-Sicht (nah) nichts. Nur diese bekommen im Godot-Teil die
/// Schachbrett-Variante mit discard (Nico 08.12. 11:07), alles andere zeichnet ohne. Ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public static class KameraDurchsicht
{
    /// <summary>Durchsichtige Haeuser dieses Bilds in <paramref name="ergebnis"/> (leer drinnen und in der Ich-Sicht).</summary>
    public static void Haeuser(StadtSpiel spiel, Kamera k, ICollection<StadtHaus> ergebnis)
    {
        // A 1.58.1: nach dem Bild (IchAnteilBild), nicht nach dem Zustand: sperrt der Kamera-Schutz die Ich-Sicht, zeigt er die normale Sicht
        if (spiel.ImInnenraum || k.IchAnteilBild >= IchSicht.NahAb)
        {
            ergebnis.Clear();
            return;
        }
        spiel.Szene.Verdeckt(k.Auge, spiel.FigurX, spiel.FigurZ, Figur.StadtHoehe, ergebnis);
    }

    /// <summary>Durchsichtige Waende dieses Bilds drinnen in <paramref name="ergebnis"/> (leer draussen und in der Ich-Sicht).</summary>
    public static void Waende(StadtSpiel spiel, Kamera k, HashSet<InnenWand> ergebnis)
    {
        if (spiel.Innen is not { } innen || k.IchAnteilBild >= IchSicht.NahAb)
        {
            ergebnis.Clear();
            return;
        }
        innen.Durchsichtig(k.Auge, spiel.FigurX, spiel.FigurZ, Innenraum.FigurHoehe, ergebnis);
    }

    /// <summary>
    /// Netze je Haus aus den Netznamen der Godot-Stadt (<c>&lt;Stadtteil&gt;:haus:&lt;Id&gt;</c> und <c>:haus_ohne:</c>, auch mit Endung
    /// eines Ersatz-Netzes wie <c>:ohne_auflagen</c>): Haus-Kennung -&gt; Nummern der Netze.
    /// </summary>
    public static Dictionary<string, List<int>> NetzeJeHaus(IReadOnlyList<string> namen)
    {
        var ergebnis = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var i = 0; i < namen.Count; i++)
        {
            if (HausVon(namen[i]) is { } id)
            {
                if (!ergebnis.TryGetValue(id, out var liste))
                {
                    ergebnis[id] = liste = [];
                }
                liste.Add(i);
            }
        }
        return ergebnis;
    }

    /// <summary>Haus-Kennung eines Netznamens oder null (kein Hausnetz).</summary>
    public static string? HausVon(string name)
    {
        foreach (var marke in (ReadOnlySpan<string>)[":haus:", ":haus_ohne:"])
        {
            var a = name.IndexOf(marke, StringComparison.Ordinal);
            if (a < 0)
            {
                continue;
            }
            var rest = name[(a + marke.Length)..];
            foreach (var endung in (ReadOnlySpan<string>)[":ohne_auflagen", ":schere"])
            {
                if (rest.EndsWith(endung, StringComparison.Ordinal))
                {
                    rest = rest[..^endung.Length];
                }
            }
            return rest.Length > 0 ? rest : null;
        }
        return null;
    }
}
