using Godot;
using Lernplattform.Core.Spiel.Ton;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen;

/// <summary>
/// U4 (EE-W33): Vollbild des Lernteils in Godot, Gegenstueck zu <c>Lernplattform.Spiel.Vollbild</c> der App (Schalter "Vollbild" der
/// Optionen, Wahl "Bildschirm fuer Vollbild"). Godot bietet das fertig ueber <see cref="DisplayServer"/>: Fenstermodus und Bildschirme
/// (Lage, Groesse, Hauptbildschirm). Am Handy blendet der Schalter in der Lernplattform die Systemleisten aus (A 1.68.2, <see cref="LernGeraet"/>).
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

    /// <summary>
    /// A 1.69.1 (EE-W62i Auflage 2, Rueckfall seit A 1.68.0): die Taste fuer „Vollbild ein und aus“ der Tastenbelegung (Standard F11),
    /// ohne Strg/Alt/Umschalt, wie die alte App (MainView, Phase 8 W8).
    /// </summary>
    public static bool IstTaste(InputEvent e) =>
        e is InputEventKey { Pressed: true, Echo: false, CtrlPressed: false, AltPressed: false, ShiftPressed: false, MetaPressed: false } k
        && GodotEngine.KameraTasten.Name(OS.GetKeycodeString(k.Keycode)) is { } name
        && Core.Spiel.Probe.Tastenbelegung.Aktuell.AufgabeFuer(name) == Core.Spiel.Probe.Tastenbelegung.Vollbild;

    /// <summary>
    /// A 1.69.1 (Weisung EE-W62j F4 a, alte App P8-56 <c>MainView.EscVollbild</c>): Escape ohne Strg/Alt/Umschalt verlaesst zuerst das
    /// Vollbild; erst ohne Vollbild geht Escape eine Seite zurueck (Lernteil, Arkade-Liste) bzw. aus der Stadt. Arkade-Spiele behalten
    /// Escape = Pause. Gegenprobe <c>--eingabeprobe-ohne-loesung</c>: aus (Escape blaettert auch im Vollbild zurueck, Stand bis 19c0503).
    /// </summary>
    public static bool EscImVollbild(InputEvent e) =>
        Dauerhaft && !GodotSpiel.Haupt.EingabeOhneLoesung
        && e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape, CtrlPressed: false, AltPressed: false, ShiftPressed: false, MetaPressed: false };

    /// <summary>Taste: umschalten und speichern wie der Schalter der Optionen (alte App <c>Vollbild.Umschalten</c>).</summary>
    public static void Umschalten()
    {
        var neu = !Dauerhaft;
        if (Zustand.Aendere(w => VollbildWahl.Wert(w, neu)))
        {
            DauerhaftSetzen(neu);
        }
        GD.Print("LERNPROBE vollbild_taste an=" + (Dauerhaft ? "ja" : "nein") + " fenster=" + DisplayServer.WindowGetMode());
    }

    private static void Anwenden()
    {
        if (OperatingSystem.IsAndroid())
        {
            // A 1.68.2 (EE-W49a): am Handy blendet der Schalter in der Lernplattform die Systemleisten aus (wie Vollbild.Geraet der App)
            if (LernGeraet.Aktuell == GodotTeil.Bereich.Lernen)
            {
                LernGeraet.Setzen(GodotTeil.Bereich.Lernen, null);
            }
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

/// <summary>
/// A 1.69.1 (EE-W62i Auflage 2, Rueckfall seit A 1.68.0): die Taste „Vollbild ein und aus“ (Standard F11) in JEDEM Bereich wie die alte
/// App (dort auf jeder Seite, MainView Phase 8 W8). Haengt direkt an der Wurzel (bleibt beim Szenenwechsel und laeuft, wenn der
/// Lern-Start fuer die Stadt ausgeschaltet ist) und nimmt nur, was keine Seite genommen hat (die Karte „Tastenbelegung“ nimmt eine
/// wartende Taste vorher). Gegenprobe <c>--eingabeprobe-ohne-loesung</c>: aus (wie A 1.68.0 bis A 1.69.0).
/// </summary>
internal sealed partial class VollbildTaste : Node
{
    private static VollbildTaste? _da;

    public static void Anmelden(Node wurzel)
    {
        if (_da is not null && IsInstanceValid(_da))
        {
            return;
        }
        _da = new VollbildTaste { Name = "VollbildTaste", ProcessMode = ProcessModeEnum.Always };
        wurzel.AddChild(_da);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!GodotSpiel.Haupt.EingabeOhneLoesung && LernVollbild.IstTaste(e))
        {
            LernVollbild.Umschalten();
            GetViewport().SetInputAsHandled();
        }
    }
}
