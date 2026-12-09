using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2, Teil P2-B: Haken aus dem HUD von P2-C2 (GP-64 Wunsch 1): der Bereich der Sticks kommt je Bild vom HUD (Sperren der
/// Haltungs-Knoepfe, Handlung/Ich, Telefon, feste Sticks am Handy; wie <c>StadtFlaeche.StickBereich</c>) in denselben Punkten wie
/// die Finger (<see cref="TafelMassstab"/>); das HUD zeichnet die laufenden Sticks unter dem Daumen.
/// </summary>
public partial class Haupt
{
    partial void KameraStickBereichSetzen(Sticks.Bereich bereich)
    {
        if (_kameraFuehrung is { } f)
        {
            f.StickBereichVorgabe = bereich;
        }
    }

    partial void KameraSticksZustand(ref Sticks.Stick? links, ref Sticks.Stick? rechts)
    {
        if (_kameraFuehrung is { } f)
        {
            links = f.StickZustand.Links;
            rechts = f.StickZustand.Rechts;
        }
    }
}
