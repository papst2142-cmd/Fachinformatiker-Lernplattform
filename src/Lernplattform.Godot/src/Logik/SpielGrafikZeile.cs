using System.Globalization;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.67.10 (Weisung GU-45bv Punkt 10, Nachtrag 2): Zeile "Einstellungen im Spiel" fuer den Bericht (godot_bilder.log). Sie zeigt die
/// Werte, die im Godot-Spiel wirklich gelten (Aufloesung des 3D-Bilds, Bildbremse <c>Engine.MaxFps</c>, ob die Lastanpassung laeuft
/// und warum nicht), nicht die Einstellung der App. Bis A 1.67.9 stand im Bericht nur die Zeile der App
/// (<c>HardwareDienst.Leistung</c>), die das Spiel nie gesehen hat.
/// Punkt 7 (Zahlen stimmen): ein Wert ausserhalb seines Bereichs steht als <see cref="NichtMessbar"/>, nie als Zahl.
/// Gebaut nur alle 10 s beim Schreiben des Berichts, nie je Bild.
/// </summary>
public static class SpielGrafikZeile
{
    /// <summary>Text fuer einen Wert, der nicht gemessen werden konnte oder unsinnig ist.</summary>
    public const string NichtMessbar = "nicht messbar";

    /// <summary>Anfang der Zeile (Tests und Leser finden sie daran).</summary>
    public const string Anfang = "Einstellungen im Spiel (so wie sie gelten): ";

    /// <summary>Kleinste und groesste sinnvolle Aufloesung des 3D-Bilds in Prozent (Godot erlaubt 0,25 bis 2,0).</summary>
    public const int AufloesungMin = 25, AufloesungMax = 200;

    /// <summary>Groesste sinnvolle Bildbremse (Bilder je Sekunde); 0 = keine Bremse.</summary>
    public const int BilderMax = 240;

    /// <summary>Warum die Anpassung nicht laeuft, obwohl die Option an ist.</summary>
    public enum AusGrund
    {
        /// <summary>Anpassung laeuft (oder ist per Option aus).</summary>
        Keiner,

        /// <summary>Spiel ohne App gestartet (Spieltest, Export-Probe).</summary>
        OhneApp,

        /// <summary>Messlauf, Bilderprobe oder Grafikweg-Messung (feste Zahlen).</summary>
        Messung,
    }

    /// <summary>
    /// Die Zeile: Stufe (null = Vorgabe), Aufloesung als Faktor des 3D-Bilds (<c>Scaling3DScale</c>, 1 = 100 %), Bildbremse
    /// (<c>Engine.MaxFps</c>, 0 = so oft wie der Bildschirm), Option in einstellungen.json, ob die Anpassung laeuft und sonst warum nicht.
    /// </summary>
    public static string Zeile(string? stufe, double skala3d, int bilderHoechstens, bool optionAn, bool laeuft, AusGrund grund)
    {
        var anpassung = laeuft ? "an"
            : !optionAn ? "aus (Option aus)"
            : grund switch
            {
                AusGrund.OhneApp => "aus (Spiel ohne App gestartet)",
                AusGrund.Messung => "aus (Messung)",
                _ => "aus",
            };
        return Anfang + "Stufe " + (string.IsNullOrEmpty(stufe) ? "Vorgabe" : stufe)
            + " · Auflösung " + AufloesungText(skala3d)
            + " · Bilder je Sekunde " + BilderText(bilderHoechstens)
            + " · Anpassung an Wärme und Last: " + anpassung;
    }

    /// <summary>Aufloesung in Prozent oder <see cref="NichtMessbar"/>.</summary>
    public static string AufloesungText(double skala3d)
    {
        if (!double.IsFinite(skala3d))
        {
            return NichtMessbar;
        }
        var p = (int)Math.Round(skala3d * 100);
        return p is >= AufloesungMin and <= AufloesungMax ? p.ToString(CultureInfo.InvariantCulture) + " %" : NichtMessbar;
    }

    /// <summary>Bildbremse als Text oder <see cref="NichtMessbar"/>.</summary>
    public static string BilderText(int bilderHoechstens) => bilderHoechstens switch
    {
        0 => "so oft wie der Bildschirm",
        > 0 and <= BilderMax => "höchstens " + bilderHoechstens.ToString(CultureInfo.InvariantCulture),
        _ => NichtMessbar,
    };
}
