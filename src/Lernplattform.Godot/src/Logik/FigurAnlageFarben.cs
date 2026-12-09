using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2 (Weisung GP-59 Punkt 1b, Teil P2-C; Frage 2a aus Meldung GP-49): eine Figur-Quelle fuer alle Figuren im Godot-Spiel.
/// Bis Beta ist jede Figur eine Kapsel (Uebergabe P2-C); ihre Farben kommen aus demselben Figurbild wie das Bild der Tafel
/// (<see cref="SpielBilder.Avatar"/>): Koerper = Oberteil, Kopf = Haut, Haar = Haarfarbe. So sehen eigene Figur und Personen
/// gleich gebaut aus, und eine Aenderung am Aussehen (Kleiderschrank) wirkt ueberall gleich.
/// </summary>
public static class FigurAnlageFarben
{
    /// <summary>Farben (Hexwerte) der Kapsel zu einem Aussehen (null = Vorgabe-Aussehen wie in der App).</summary>
    public static (string Koerper, string Kopf, string Haar) Kapsel(PyObjekt? aussehen)
    {
        string? koerper = null, kopf = null, haar = null;
        foreach (var (art, ecken, farbe) in SpielBilder.Avatar(aussehen))
        {
            // Lage der Teile wie SpielBilder.Avatar: Oberteil (18,70,82,104), Kopf (30,20,70,64), Haar oben auf dem Kopf
            if (art == "rect" && ecken == (18, 70, 82, 104))
            {
                koerper = farbe;
            }
            else if (art == "oval" && ecken == (30, 20, 70, 64))
            {
                kopf = farbe;
            }
            else if (art == "oval" && haar is null && ecken.Y1 <= 16 && kopf is not null)
            {
                haar = farbe;
            }
        }
        return (koerper ?? throw new InvalidOperationException("Figurbild ohne Oberteil"), kopf ?? throw new InvalidOperationException("Figurbild ohne Kopf"),
            haar ?? kopf);
    }
}
