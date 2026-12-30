using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// <c>--spielprobe verlassen --teil uebersicht|niederlage|sieg|klein [--weg maus|controller|finger]</c>: drueckt den echten Knopf zum Verlassen, ohne ihn umzubiegen (das
/// tut die Knopf-Probe). Der Wirt muss das Programm danach selbst beenden (JR-37), Rueckgabewert 0. Laeuft es nach 20 s noch, ist die Probe rot (Rueckgabewert 1);
/// Gegenprobe: dazu <c>--beenden-alt</c> des Wirts.
/// </summary>
public sealed partial class AeSpielprobe
{
    private async Task Verlassen()
    {
        if (Eingabeweg == "controller")
        {
            ArkadeEingabe.EchtesGamepadFuerProbe = _ => true;
            for (var achse = JoyAxis.LeftX; achse <= JoyAxis.TriggerRight; achse++)
            {
                ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = achse, AxisValue = 0 });
            }
        }
        _spiel.BestenlisteFuerProbe = $"{(_aus.Length > 0 ? _aus : OS.GetUserDataDir())}/bestenliste_verlassen.json";
        var wo = Teile is [var t] ? t : "uebersicht";
        switch (wo)
        {
            case "klein":
                // das Fenster so klein ziehen, wie es geht: der Knopf muss trotzdem zu erreichen sein. Die Mindestgroesse setzt der Wirt (ARK-117/118)
                // beim Betriebssystem; Gegenprobe: der Wirt mit --fenster-alt (ohne Mindestgroesse)
                Zeile($"SPIELPROBE Mindestgroesse beim Betriebssystem {DisplayServer.WindowGetMinSize()}, Fenster {DisplayServer.WindowGetSize()}");
                DisplayServer.WindowSetSize(new(640, 360));
                await Bilder(5);
                Zeile($"SPIELPROBE Fenster {GetWindow().Size}, beim Betriebssystem {DisplayServer.WindowGetSize()}, Mindestgroesse {DisplayServer.WindowGetMinSize()}");
                Ob.Menue!();
                break;
            case "uebersicht":
                Ob.Menue!();
                break;
            case "niederlage":
                Sim.S.Niederlage = true;
                break;
            case "sieg":
                Sim.S.Sieg = true;
                break;
            default:
                Zeile($"FEHLER: unbekannter Teil {wo}");
                _fehler++;
                return;
        }
        await Bilder(5);
        if (Knoepfe().FirstOrDefault(k => k.Text is "Spiel verlassen" or "Zurück zur Arkadehalle") is not { } knopf)
        {
            Pruefen($"Knopf zum Verlassen ist da ({wo})", false, "nicht gefunden", immer: true);
            return;
        }
        if (!GetViewport().GetVisibleRect().Encloses(knopf.GetGlobalRect()))
        {
            Pruefen($"Knopf zum Verlassen liegt im Fenster ({wo})", false, $"{knopf.GetGlobalRect()} in {GetViewport().GetVisibleRect()}");
            return;
        }
        Zeile($"SPIELPROBE drueckt „{knopf.Text}“ ({wo}, {Eingabeweg})");
        var baum = GetTree();
        GetViewport().Disable3D = true; // geprueft wird der Knopf, nicht das 3D-Bild: ohne Grafikchip liefe der Zeiger des Controllers sonst minutenlang
        var druck = Anfassen(knopf.GetGlobalRect().GetCenter());
        // ab hier endet das Programm; nur wenn nicht, geht es weiter
        await baum.ToSignal(baum.CreateTimer(20), SceneTreeTimer.SignalName.Timeout);
        Zeile($"SPIELPROBE Zeiger {_spiel.Steuerung.Zeiger}, Knopf {knopf.GetGlobalRect()}");
        await druck;
        Pruefen($"Programm endet nach dem Verlassen ({wo})", false, "laeuft nach 20 s noch", immer: true);
    }
}
