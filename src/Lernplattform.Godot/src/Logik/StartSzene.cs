namespace Lernplattform.GodotTeil;

/// <summary>
/// Weisung EE-W29 Punkt 2 (Nico 26.12.2026 19:43, mit EE abgestimmt): der Startbildschirm (<c>res://Lernen/LernStart.tscn</c>) ist die
/// Hauptszene des Godot-Programms. Vorher war es die Stadt (<c>res://Haupt.tscn</c>), die fuer den Lern-Start erst ganz geladen wurde und
/// dann zum Startbildschirm wechselte (warm rund 500-650 ms verschenkt, Messung EE-22). Jetzt entscheidet der Startbildschirm als
/// Erstes, noch bevor er etwas baut, ob er bleibt oder sofort an die Stadt weitergibt; die Stadt laedt dann nur einmal.
/// Er bleibt: beim Rueckweg aus der Stadt (nicht der erste Start des Prozesses), wenn die Szene ausdruecklich auf der Befehlszeile steht
/// (Proben), wenn ein Lern-Start gewuenscht ist (Uebergabe <c>lern_probe</c>, <c>--lernstart</c>, Bild-Probe: dieselbe Regel wie bisher
/// in der Stadt, <c>Haupt.LernProbeGewuenscht</c>) und ohne Benutzer-Argumente (das eine Programm startet mit dem Startbildschirm).
/// Sonst (App startet das Spiel mit <c>--austausch</c>, Spieltest, Figur-Werkzeuge, alle Proben der Stadt) geht es gleich zur Stadt,
/// wie bisher. Reines C#, damit die Tests es pruefen.
/// </summary>
public static class StartSzene
{
    public const string Lernen = "res://Lernen/LernStart.tscn";

    public const string Stadt = "res://Haupt.tscn";

    public static bool LernStartBleibt(bool ersterStart, IReadOnlyCollection<string> befehlszeile, IReadOnlyCollection<string> benutzerArgumente, bool lernGewuenscht) =>
        !ersterStart || befehlszeile.Contains(Lernen) || lernGewuenscht || benutzerArgumente.Count == 0;
}
