using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Eine Engine U5 A4 (Plan GU-109, Nico GU-45ch): Controller, Tastatur und Finger bedienen auch die Lernseiten, mit derselben
/// Belegung wie in der Stadt (Sammelliste 631). Godot bietet dafuer seine Oberflaechen-Aktionen (<c>ui_accept</c>, <c>ui_cancel</c>,
/// <c>ui_up</c>/<c>ui_down</c>/<c>ui_left</c>/<c>ui_right</c>, <c>ui_focus_next</c>/<c>ui_focus_prev</c>) und die Fokus-Fuehrung der
/// Controls; die Stadt fuellt sie schon aus der Belegung (<see cref="GodotSpiel.Haupt.ControllerAktionenEinrichten"/>). Hier nur:
/// die Belegung schon beim Lern-Start einlesen (vorher galt sie erst, wenn einmal die Stadt offen war), „Zurueck“ blaettert eine Seite
/// zurueck wie die Zurueck-Taste des Handys, und Pfeil/Steuerkreuz/Stick ohne Fokus setzen ihn auf das erste Feld der Seite.
/// Gegenprobe <c>--eingabeprobe-ohne-loesung</c>: alles das aus (wie bisher).
/// </summary>
public partial class LernStart
{
    private static readonly string[] Richtungen = ["ui_up", "ui_down", "ui_left", "ui_right", "ui_focus_next", "ui_focus_prev"];

    public override void _EnterTree()
    {
        // nach dem Anfang von _Ready (dort steht der Datenordner aus der App fest)
        Callable.From(ControllerBelegungLesen).CallDeferred();
        // A 1.69.1 (EE-W62i Auflage 2): die Vollbild-Taste gilt in jedem Bereich (Lernen, Stadt, Arkade-Spiel)
        Callable.From(() => VollbildTaste.Anmelden(GetTree().Root)).CallDeferred();
        // A 1.69.1 (EE-W62k): Fokus-Fuehrung fuer Controller und Tastatur an einer Stelle (LernStart.Fokus.cs)
        Callable.From(FokusFuehrungAnmelden).CallDeferred();
    }

    private static void ControllerBelegungLesen()
    {
        // EE-W29 Punkt 2: geht der Startbildschirm gleich weiter zur Stadt, liest die Stadt die Belegung selbst
        if (GodotSpiel.Haupt.EingabeOhneLoesung || _weiterZurStadt)
        {
            return;
        }
        var daten = Lernplattform.Core.Daten.Ablage.Datenordner();
        var werte = LernEinstellungen.Lesen(daten) ?? [];
        // A 1.69.1 (EE-W62i Auflage 2, Rueckfall): auch die Tastenbelegung schon beim Lern-Start (eigene Taste fuer Vollbild gilt
        // auf jeder Seite wie in der alten App, nicht erst nach dem ersten Besuch der Stadt)
        Tastenbelegung.Aktuell = Tastenbelegung.Lesen(werte);
        GodotSpiel.Haupt.ControllerLesen(daten, werte);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (GodotSpiel.Haupt.EingabeOhneLoesung || !e.IsPressed() || e.IsEcho() || !IsVisibleInTree())
        {
            return;
        }
        if (LernRahmen.IstSuchTaste(e) && _lernSeite is LernRahmen rahmen && rahmen.IsVisibleInTree() && Seiten.Dialoge.Offen == 0 && RundgangEbene.Offen is null)
        {
            // A 1.69.1 (Rueckfall seit A 1.68.0): Strg+F oeffnet die Suche auf jeder Lernseite wie die alte App (MainView)
            GD.Print("LERNPROBE eingabe suche=strg_f");
            rahmen.SucheOeffnen();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (LernVollbild.EscImVollbild(e) && _arkadeLaeuft is null && Seiten.Dialoge.Offen == 0 && RundgangEbene.Offen is null)
        {
            // A 1.69.1 (EE-W62j F4 a): im Vollbild verlaesst Escape erst das Vollbild wie die alte App (P8-56)
            GD.Print("LERNPROBE eingabe esc=vollbild_aus");
            LernVollbild.Umschalten();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e.IsAction("ui_cancel"))
        {
            // nur wenn es eine Seite zurueck gibt (Escape beendet nie das Programm); dann wie die Zurueck-Taste
            // A 1.69.1 (EE-W62k, Fund Controller-Probe): auch aus der Arkade-Liste (vorher blieb B/Escape dort ohne Wirkung)
            if (_lernZurueck is not null || (_start is not null && (LernenSichtbar || (ArkadeSichtbar && _arkadeLaeuft is null))))
            {
                GD.Print("LERNPROBE eingabe zurueck seite=" + (LernenSichtbar ? "lernen" : ArkadeSichtbar ? "arkade" : "start"));
                EineSeiteZurueck();
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (WeiterRollen(e))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (GetViewport().GuiGetFocusOwner() is null && Richtungen.Any(r => e.IsAction(r)) && ErstesFeld() is { } feld)
        {
            feld.GrabFocus();
            GD.Print("LERNPROBE eingabe fokus=" + FeldName(feld));
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>Erstes sichtbares Feld mit Fokus auf der offenen Seite (Lernseite oder Startbildschirm).</summary>
    private Control? ErstesFeld()
    {
        Control? Suchen(Node n)
        {
            foreach (var k in n.GetChildren())
            {
                if (k is Control { Visible: true } c)
                {
                    if (c.FocusMode == Control.FocusModeEnum.All && c is BaseButton or LineEdit or TextEdit)
                    {
                        return c;
                    }
                    if (Suchen(c) is { } tief)
                    {
                        return tief;
                    }
                }
            }
            return null;
        }
        // A 1.69.1 (EE-W62k, Fund Controller-Probe): zuerst ein offenes Fenster, dann die sichtbare Seite (Arkade-Liste, Lernbereich,
        // Startbildschirm); vorher bekam in der Arkade-Liste der verdeckte Knopf "Lernen" des Startbildschirms den Fokus
        if ((Seiten.Dialoge.Offen > 0 || RundgangEbene.Offen is not null) && ErstesFeldOben() is { } oben)
        {
            return oben;
        }
        return ArkadeSichtbar && _arkadeSeite is not null ? Suchen(_arkadeSeite)
            : LernenSichtbar && _lernSeite is not null ? Suchen(_lernSeite) : _start is { Visible: true } ? Suchen(_start) : Suchen(this);
    }

    private static string FeldName(Control c) => c.GetType().Name + (c is Button { Text.Length: > 0 } b ? ":" + b.Text : "");

    // ---------- Probe --lern-eingabeprobe (A4 Beleg): Belegung umstellen, nur Controller-Knoepfe druecken ----------

    /// <summary>
    /// Probe: „Handeln“ auf X und „Zurueck“ auf Y (nicht die Godot-Vorgabe A/B), dann nur Controller-Ereignisse: Steuerkreuz ohne Fokus,
    /// X auf „Lernen“ oeffnet die Lernseite, Steuerkreuz setzt dort den Fokus, Y blaettert zurueck. Zeile
    /// <c>LERNPROBE eingabeprobe gruen|rot</c>; mit <c>--eingabeprobe-ohne-loesung</c> muss sie rot sein.
    /// </summary>
    private async void LernEingabeProbe()
    {
        var b = Controllerbelegung.Aktuell.Kopie();
        // tauschen: Handeln A <-> Springen X, Zurueck B <-> Hinweis Y (Setzen verweigert doppelte Knoepfe, darum erst frei machen)
        b.Setzen(Lernplattform.Core.Spiel.Probe.Tastenbelegung.Springen, "", out _);
        b.Setzen(Lernplattform.Core.Spiel.Probe.Tastenbelegung.Hinweis, "", out _);
        b.Setzen(Lernplattform.Core.Spiel.Probe.Tastenbelegung.Handeln, "X", out _);
        b.Setzen(Controllerbelegung.Zurueck, "Y", out _);
        b.Setzen(Lernplattform.Core.Spiel.Probe.Tastenbelegung.Springen, "A", out _);
        b.Setzen(Lernplattform.Core.Spiel.Probe.Tastenbelegung.Hinweis, "B", out _);
        Controllerbelegung.Aktuell = b;
        if (!GodotSpiel.Haupt.EingabeOhneLoesung)
        {
            GodotSpiel.Haupt.ControllerAktionenEinrichten();
        }
        async Task Bilder(int n)
        {
            for (var i = 0; i < n; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        void Knopf(JoyButton k)
        {
            Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = k, Pressed = true, Device = 0 });
            Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = k, Pressed = false, Device = 0 });
        }
        await Bilder(10);
        GetViewport().GuiReleaseFocus();
        Knopf(JoyButton.DpadDown);
        await Bilder(3);
        var fokusStart = GetViewport().GuiGetFocusOwner() is { } f1 ? FeldName(f1) : "-";
        // auf „Lernen“ stellen (der erste Knopf ist es nicht immer) und mit X druecken
        var gedrueckt = false;
        if (_lernenKnopf is { } lk)
        {
            lk.Pressed += () => gedrueckt = true;
            lk.GrabFocus();
        }
        Knopf(JoyButton.X);
        for (var i = 0; i < 600 && !LernenSichtbar; i++)
        {
            await Bilder(1);
        }
        await Bilder(5);
        var lernenAuf = LernenSichtbar;
        GetViewport().GuiReleaseFocus();
        Knopf(JoyButton.DpadDown);
        await Bilder(3);
        var fokusLernen = GetViewport().GuiGetFocusOwner() is { } f2 ? FeldName(f2) : "-";
        Knopf(JoyButton.Y);
        await Bilder(10);
        var zurueck = !LernenSichtbar && _start is { Visible: true };
        var gruen = fokusStart != "-" && lernenAuf && fokusLernen != "-" && zurueck;
        GD.Print("LERNPROBE eingabeprobe " + (gruen ? "gruen" : "rot") + " belegung handeln=" + b.Knopf(Lernplattform.Core.Spiel.Probe.Tastenbelegung.Handeln)
            + " zurueck=" + b.Knopf(Controllerbelegung.Zurueck) + " fokus_start=" + fokusStart + " lernen_gedrueckt=" + gedrueckt + " lernen_auf=" + lernenAuf
            + " fokus_lernen=" + fokusLernen + " zurueck_auf_start=" + zurueck + (GodotSpiel.Haupt.EingabeOhneLoesung ? " (gegenprobe)" : ""));
        GodotEnde.Beenden(GetTree(), gruen ? 0 : 1);
    }
}
