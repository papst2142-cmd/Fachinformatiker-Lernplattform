using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Programm;

namespace Lernplattform.Spiel;

/// <summary>
/// Patch 2a (Weisung GU-45ax): die App ist der einzige Schreiber von einstellungen.json. Das Spiel legt eine im Spiel belegte
/// Controller-Belegung als Wunsch ab (<see cref="Controllerwunsch"/>); die App uebernimmt ihn nach jeder Runde des Spiels und beim
/// Start ueber <see cref="Zustand.Aendere"/> (also <c>Einstellungen.Aendern</c>) und laesst die Belegung gelten. Scheitert das
/// Speichern, bleibt der Wunsch liegen (nichts geht verloren) und steht im Fehlerprotokoll.
/// </summary>
public static class ControllerUebernahme
{
    public static void Ausfuehren()
    {
        try
        {
            var ergebnis = Controllerwunsch.Uebernehmen(Core.Daten.Ablage.Datenordner(), Zustand.Aendere);
            if (ergebnis == false)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben("Controller-Belegung aus dem Spiel noch nicht gespeichert (Wunsch bleibt liegen)");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(e);
        }
        Controllerbelegung.Aktuell = Controllerbelegung.Lesen(Zustand.Werte);
    }
}
