using Godot;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen;

/// <summary>
/// U4 (EE-W33): Vollbild des Lernteils in Godot, Gegenstueck zu <c>Lernplattform.Spiel.Vollbild</c> der App (Schalter "Vollbild" der
/// Optionen, Wahl "Bildschirm fuer Vollbild"). Godot bietet das fertig ueber <see cref="DisplayServer"/>: Fenstermodus und Bildschirme
/// (Lage, Groesse, Hauptbildschirm). Am Handy bleibt es beim Fenstermodus der Activity (Systemleisten wie die App, GP-56).
/// </summary>
internal static class LernVollbild
{
    /// <summary>Schalter "Vollbild" der Optionen (gespeichert in <see cref="VollbildWahl"/>).</summary>
    public static bool Dauerhaft { get; private set; }

    /// <summary>Schalter oder Bildschirmwahl haben gewechselt (Karte "Vollbild" frischt sich auf).</summary>
    public static event Action? Geaendert;

    /// <summary>Beim Start: gemerkten Schalter uebernehmen und anwenden.</summary>
    public static void Starten()
    {
        Dauerhaft = VollbildWahl.Lesen(Zustand.Werte);
        if (Dauerhaft)
        {
            Anwenden();
        }
    }

    public static void DauerhaftSetzen(bool an)
    {
        if (Dauerhaft == an)
        {
            return;
        }
        Dauerhaft = an;
        Anwenden();
        Geaendert?.Invoke();
    }

    public static void BildschirmNeu()
    {
        if (Dauerhaft)
        {
            Anwenden();
        }
        Geaendert?.Invoke();
    }

    /// <summary>Bildschirme des PCs in der Reihenfolge von Godot; am Handy leer.</summary>
    public static IReadOnlyList<Bildschirm> AlleBildschirme()
    {
        if (OperatingSystem.IsAndroid())
        {
            return [];
        }
        var haupt = DisplayServer.GetPrimaryScreen();
        var liste = new List<Bildschirm>();
        for (var i = 0; i < DisplayServer.GetScreenCount(); i++)
        {
            var lage = DisplayServer.ScreenGetPosition(i);
            var groesse = DisplayServer.ScreenGetSize(i);
            liste.Add(new Bildschirm(lage.X, lage.Y, groesse.X, groesse.Y, i == haupt));
        }
        return liste;
    }

    private static void Anwenden()
    {
        if (OperatingSystem.IsAndroid())
        {
            return;
        }
        if (Dauerhaft)
        {
            var alle = AlleBildschirme();
            if (VollbildBildschirm.Finden(alle, VollbildBildschirm.Lesen(Zustand.Werte)) is { } stelle)
            {
                DisplayServer.WindowSetCurrentScreen(stelle);
            }
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
        }
        else
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        }
    }
}
