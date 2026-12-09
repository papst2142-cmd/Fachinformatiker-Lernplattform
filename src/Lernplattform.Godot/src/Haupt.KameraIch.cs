using Lernplattform.Core.Texte;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2, Teil P2-B (GP-64 Punkt 2): Zustand und Tippen des Ich-Sicht-Knopfs (Auge) im HUD von P2-C2, wie die App
/// (<c>SpielSeite.IchKnopfSetzen</c>, <c>_ichRund.Getippt</c>): zu sehen, wenn die Kamera gefuehrt wird und die Figur nicht
/// einrichtet; aktiv in der Ich-Sicht; Name „Ich-Sicht beenden“ bzw. „Ich-Sicht“. Haken aus Haupt.SpielHud.cs.
/// </summary>
public partial class Haupt
{
    partial void KameraIchZustand(ref bool moeglich, ref bool an, ref string name)
    {
        if (_kameraFuehrung is not { } f || _kern?.Spiel is not { Einrichten: false })
        {
            moeglich = false;
            return;
        }
        moeglich = true;
        an = f.IchAn;
        name = an ? SpielProbeTexte.IchSichtBeenden : SpielProbeTexte.IchSichtKnopf;
    }

    partial void KameraIchUmschalten() => _kameraFuehrung?.IchUmschalten();
}
