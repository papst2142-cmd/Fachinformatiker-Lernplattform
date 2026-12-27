using System.Numerics;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>Worauf der Held tritt: danach klingt sein Schritt.</summary>
public enum WachtBoden { Stein, Nass, Asche, Geroell, Gras }

/// <summary>Was wo klingt (Weisung ARK-81 L5 und L6), ohne Godot: welche Stimmung in welchem Raum liegt und welcher Boden unter dem Helden ist.</summary>
public static class WachtKlang
{
    /// <summary>Alle Stimmungen; je eine Schleife <c>ton/wacht/stimmung_NAME.wav</c>.</summary>
    public static readonly string[] Stimmungen = ["halle", "gruft", "schlund", "nebenraum", "boss", "wachfeuer"];

    /// <summary>So nah am Wachfeuer (Meter) wird es statt der Halle hoerbar.</summary>
    public const float FeuerHoerbar = 4.5f;

    /// <summary>
    /// Bosskampf vor Wachfeuer vor Nebenraum; sonst je Abschnitt Halle der Klosterruine, Gruft oder Glutschlund. Ist der Boss besiegt, wird aus seinem
    /// Raum wieder die Halle des Abschnitts.
    /// </summary>
    public static string Stimmung(WachtWelt w) => w.BossLebt ? "boss" : w.FeuerWeit < FeuerHoerbar ? "wachfeuer" : w.Raum.Plan?.Art == WachtRaumArt.Kammer ? "nebenraum"
        : (w.Raum.Plan?.Abschnitt ?? 0) switch { 0 => "halle", 1 => "gruft", _ => "schlund" };

    /// <summary>Schutt und Gras gehen vor; sonst trockener Stein, in der Gruft feuchter, im Glutschlund Asche. Podest und Treppe sind immer trockener Stein.</summary>
    public static WachtBoden Boden(WachtRaum r, Vector2 ort)
    {
        foreach (var d in r.Dinge)
        {
            if (d.Teil is "schutt" or "gras" && Vector2.Distance(WachtRaum.Punkt(d.Ort), ort) < 0.8f) { return d.Teil == "gras" ? WachtBoden.Gras : WachtBoden.Geroell; }
        }
        return r.Hoehe(ort) > 0 ? WachtBoden.Stein : (r.Plan?.Abschnitt ?? 0) switch { 0 => WachtBoden.Stein, 1 => WachtBoden.Nass, _ => WachtBoden.Asche };
    }
}
