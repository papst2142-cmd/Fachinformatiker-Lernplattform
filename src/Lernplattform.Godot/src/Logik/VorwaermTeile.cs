namespace Lernplattform.GodotTeil;

/// <summary>
/// Umstieg Godot (GU-12 Punkt 5, L11/L12): das Vorwaermen zeigte bis hier die ganze Stadt (Lauf 1656: 64 Netze, 357 003
/// Dreiecke) von oben in EINEM Bild. Auf einem Rechner ohne Grafikchip (Intel-Mac mit Software-Renderer) dauerte dieses eine
/// Bild ueber 20 s, der Waechter sah das Bild haengen und beendete den Grafikweg. Jetzt in Teilen: die Netze in Reihenfolge
/// zu Gruppen von hoechstens <see cref="Grenze"/> Dreiecken (ein groesseres Netz allein), dann ein Teil fuer die Instanz-Saetze
/// und Fernkaesten. Jeder Teil wird <see cref="BilderJeTeil"/> Bilder gezeigt (das erste uebersetzt, das zweite faengt
/// verzoegertes Hochladen ab). Jedes Netz und jeder Satz kommt genau einmal ins Bild, also wird jedes Programm wie bisher
/// uebersetzt. Waechter und seine Grenze (20 s) bleiben unveraendert.
/// </summary>
public static class VorwaermTeile
{
    /// <summary>Hoechstens so viele Dreiecke je Vorwaerm-Bild (ein Viertel der Grenze Niedrig 125 000 je Spielbild).</summary>
    public const int Grenze = 40_000;

    /// <summary>Bilder je Teil.</summary>
    public const int BilderJeTeil = 2;

    /// <summary>Teilt die Netze (Dreiecke je Netz, Index = Netz; negativ = Netz fehlt) in Gruppen. Reihenfolge bleibt.</summary>
    public static List<List<int>> Einteilen(IReadOnlyList<long> dreiecke, long grenze = Grenze)
    {
        ArgumentNullException.ThrowIfNull(dreiecke);
        ArgumentOutOfRangeException.ThrowIfLessThan(grenze, 1);
        var teile = new List<List<int>>();
        List<int>? teil = null;
        long summe = 0;
        for (var i = 0; i < dreiecke.Count; i++)
        {
            var d = dreiecke[i];
            if (d < 0)
            {
                continue;
            }
            if (teil is null || checked(summe + d) > grenze)
            {
                teil = [];
                teile.Add(teil);
                summe = 0;
            }
            teil.Add(i);
            summe = checked(summe + d);
        }
        return teile;
    }

    /// <summary>Bilder des ganzen Vorwaermens: (Netz-Teile + 1 Teil Saetze/Fern) * Bilder je Teil.</summary>
    public static int Bilder(int netzTeile) => checked((netzTeile + 1) * BilderJeTeil);

    /// <summary>Welcher Teil im Bild mit dem Rest-Zaehler <paramref name="rest"/> (zaehlt von <see cref="Bilder"/> herunter
    /// bis 1) gezeigt wird; der letzte Teil (Index = netzTeile) ist Saetze und Fern.</summary>
    public static int TeilFuer(int rest, int netzTeile)
    {
        var gesamt = Bilder(netzTeile);
        ArgumentOutOfRangeException.ThrowIfLessThan(rest, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(rest, gesamt);
        return (gesamt - rest) / BilderJeTeil;
    }
}
