using Lernplattform.GodotTeil;

namespace Lernplattform.Spiel.Godot;

/// <summary>
/// Phase 2 (Kurzplan GP-44 A4, Teil P2-A): die Uebergabe an den Godot-Teil nennt je Fachrichtung (FIAE, FIDP, FIDV) den Stand
/// des Fachrichtungs-Pakets, dessen Spielaufgaben die App angenommen hat (<c>Zustand.SpielAbschnitt</c>), und die Zahl dieser
/// Aufgaben. Der Godot-Teil liest dieselbe Datei mit demselben Leser und spielt damit genau die Aufgaben der App.
/// </summary>
public static class GodotPakete
{
    public static Uebergabe MitSpielPaketen(this Uebergabe u)
    {
        var d = new Dictionary<string, SpielPaket>(StringComparer.Ordinal);
        foreach (var fr in SpielPaket.Fachrichtungen)
        {
            if (Programm.Zustand.Aktuell.Pakete.TryGetValue(fr, out var paket) && paket.Spiel is { Aufgaben.Count: > 0 } abschnitt)
            {
                d[fr] = new SpielPaket(paket.Stand, abschnitt.Aufgaben.Count);
            }
        }
        return u with { SpielPakete = d };
    }
}
