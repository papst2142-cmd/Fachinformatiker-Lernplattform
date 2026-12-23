using Lernplattform.Core.Design;
using Stadtbau.Core;
using Stadtbau.Oberflaeche;

namespace Stadtbau;

/// <summary>
/// Gemeinsamer Anfang des Werkzeugs am PC und Tablet: Ordner, Farben, Schrift, Fehlerziel. Das Programm in Godot
/// (src/Stadtbau.Godot) ruft <see cref="Einrichten"/> einmal, bevor die erste Ansicht entsteht.
/// </summary>
public static class StadtbauApp
{
    /// <summary>Ordner des Werkzeugs (Projekte, Sicherungen, Exporte); Vorgabe aus <see cref="Werkzeugordner.Standard"/>.</summary>
    public static Werkzeugordner Ordner { get; set; } = Werkzeugordner.Standard();

    /// <summary>Quelldateien der Stadt aus dem Programm (setzt es vor der ersten Ansicht); null = Datei fehlt.</summary>
    public static Func<string, byte[]?> Quelle { get; set; } = _ => null;

    /// <summary>Patch S 0.5.1 (Weisung P12-35): Ende der App unter Android (Aufgabe schliessen, dann Prozessende).</summary>
    public static Action? GeraetBeenden { get; set; }

    /// <summary>Die 3D-Ansicht im selben Fenster; null = auf diesem System nicht vorhanden.</summary>
    public static IDreiAnsicht? Drei { get; set; }

    /// <summary>Patch S 0.5.1: gemerktes Vollbild beim Start anwenden (der Start-Test ruft es fuer den Neustart).</summary>
    public static void VollbildBeimStart() => WerkzeugVollbild.Setzen(WerkzeugEinstellungen.Vollbild(Ordner));

    public static void Einrichten()
    {
        Dispatcher.UIThread.HierLaeuftEr();
        Dispatcher.UIThread.Fehler = e => Ordner.Fehler(e.ToString());
        // Welle Fehlerpruefung Teil 2 (Sammelliste 430): Fehler beim Bau einer Kachel nach fehler.log des Werkzeugs
        Lernplattform.Core.Spiel.Probe.Nachlader.Fehlerziel = text => Ordner.Fehler(text);
        FarbenAnwenden.Anwenden(Farbwelt.Berechne(Farbwelt.Hell, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund));
        Schrift.Anwenden(1.0);
    }
}
