using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

using KastenFeld = Lernplattform.GodotSpiel.Kasten;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Patch 2a (Sammelliste 631, Weisungen GU-45ao/45aw/45ax): Controller, Finger und Tastatur gleichwertig. Der Controller geht ueber
/// Godots eigenes System der Aktionen (<see cref="InputMap"/>): je Aufgabe eine Aktion mit dem Namen der Aufgabe (wie die
/// <see cref="Tastenbelegung"/>: <c>handeln</c>, <c>springen</c>, <c>dreh_links</c> ...) und dem Knopf aus der
/// <see cref="Controllerbelegung"/>; dazu acht Stick-Aktionen (<see cref="ControllerEingabe.AlleAktionen"/>) und Godots
/// Oberflaechen-Aktionen <c>ui_accept</c>/<c>ui_cancel</c>/<c>ui_focus_next</c>/<c>ui_focus_prev</c> (<see cref="ControllerEingabe.UiAktionen"/>;
/// Steuerkreuz und linker Stick fuer <c>ui_up/down/left/right</c> hat Godot ab Werk). Eine Aufgabe vom Controller nimmt denselben Weg
/// wie dieselbe Aufgabe von der Taste (HUD, Kamera, Handy, Tafel); die Sticks gehen durch dieselbe Rechnung wie die Bildschirm-Sticks
/// (<see cref="KameraFuehrung.PadGehen"/>). Die Tastatur bleibt auf ihrem bisherigen Weg (unveraendert).
/// Belegt wird in der Tafel „Controller“ (Logik/TafelController.cs); gespeichert ueber den Wunsch an die App (<see cref="Controllerwunsch"/>).
/// </summary>
public partial class Haupt
{
    /// <summary>Gegenprobe <c>--eingabeprobe-ohne-loesung</c>: Stand A 1.67.3, der Controller wirkt nicht.</summary>
    private static bool ControllerAn => !EingabeOhneLoesung;

    private readonly ControllerKanten _padKanten = new();

    /// <summary>Eigene Ereignisse in Godots ui_*-Aktionen (beim Neu-Einrichten wieder entfernt, Godots eigene bleiben).</summary>
    private static readonly List<(string Aktion, InputEvent Ereignis)> _padUiEigen = [];

    /// <summary>Fenster ohne Fokus: Sticks zaehlen nicht (die Figur bleibt stehen, wie bei der Tastatur).</summary>
    private bool _padFokusWeg;

    private bool _padVerbunden;

    /// <summary>Wie viele Controller-Aufgaben dieses Prozesses ausgeloest wurden (Eingabe-Probe, Bericht).</summary>
    private int _padAusgeloest;

    /// <summary>Wie viele Wiederholungen gehaltener Kamera-Knoepfe gewirkt haben (Eingabe-Probe).</summary>
    private int _padWiederholt;

    /// <summary>Die Godot-Aktionen nach der aktuellen Belegung (neu bei jeder Aenderung).</summary>
    internal static void ControllerAktionenEinrichten()
    {
        if (!ControllerAn)
        {
            return;
        }
        var b = Controllerbelegung.Aktuell;
        foreach (var name in ControllerEingabe.AlleAktionen)
        {
            if (InputMap.HasAction(name))
            {
                InputMap.ActionEraseEvents(name);
            }
            else
            {
                // kleine eigene Totzone nur gegen Zittern; die Totzone der Sticks rechnet Steuerung.AusStick wie beim Bildschirm-Stick
                InputMap.AddAction(name, 0.05f);
            }
        }
        foreach (var (id, _, _) in Controllerbelegung.Aufgaben)
        {
            if (PadEreignis(b.Knopf(id)) is { } ereignis)
            {
                InputMap.ActionAddEvent(id, ereignis);
            }
        }
        var gehen = b.StickGehen == Controllerbelegung.StickLinks;
        var (gx, gy, kx, ky) = gehen
            ? (ControllerEingabe.AchseLinksX, ControllerEingabe.AchseLinksY, ControllerEingabe.AchseRechtsX, ControllerEingabe.AchseRechtsY)
            : (ControllerEingabe.AchseRechtsX, ControllerEingabe.AchseRechtsY, ControllerEingabe.AchseLinksX, ControllerEingabe.AchseLinksY);
        Achse(ControllerEingabe.StickGehLinks, gx, -1);
        Achse(ControllerEingabe.StickGehRechts, gx, 1);
        Achse(ControllerEingabe.StickGehVor, gy, -1);
        Achse(ControllerEingabe.StickGehZurueck, gy, 1);
        Achse(ControllerEingabe.StickKameraLinks, kx, -1);
        Achse(ControllerEingabe.StickKameraRechts, kx, 1);
        Achse(ControllerEingabe.StickKameraHoch, ky, -1);
        Achse(ControllerEingabe.StickKameraRunter, ky, 1);
        foreach (var (aktion, ereignis) in _padUiEigen)
        {
            if (InputMap.HasAction(aktion))
            {
                InputMap.ActionEraseEvent(aktion, ereignis);
            }
        }
        _padUiEigen.Clear();
        foreach (var (ui, aufgabe) in ControllerEingabe.UiAktionen)
        {
            if (InputMap.HasAction(ui) && PadEreignis(b.Knopf(aufgabe)) is { } ereignis && !InputMap.ActionHasEvent(ui, ereignis))
            {
                InputMap.ActionAddEvent(ui, ereignis);
                _padUiEigen.Add((ui, ereignis));
            }
        }
        // geht der rechte Stick, fuehrt er auch durch Tafel und Handy (Godot hat dafuer ab Werk nur den linken)
        if (!gehen)
        {
            foreach (var (ui, wert, achse) in new[] { ("ui_left", -1f, gx), ("ui_right", 1f, gx), ("ui_up", -1f, gy), ("ui_down", 1f, gy) })
            {
                var e = new InputEventJoypadMotion { Axis = (JoyAxis)achse, AxisValue = wert, Device = -1 };
                InputMap.ActionAddEvent(ui, e);
                _padUiEigen.Add((ui, e));
            }
        }
        GD.Print($"CONTROLLER Aktionen eingerichtet: Gehen {b.StickGehen}, " + string.Join(", ", Controllerbelegung.Aufgaben.Where(a => b.Knopf(a.Id).Length > 0).Select(a => a.Id + "=" + b.Knopf(a.Id))));

        static void Achse(string aktion, int achse, float wert) =>
            InputMap.ActionAddEvent(aktion, new InputEventJoypadMotion { Axis = (JoyAxis)achse, AxisValue = wert, Device = -1 });
    }

    /// <summary>Godot-Ereignis zu einem Knopf (alle Controller: Geraet -1), null = ohne Knopf.</summary>
    internal static InputEvent? PadEreignis(string knopf) =>
        ControllerEingabe.GodotNummer(knopf) is { } nr ? new InputEventJoypadButton { ButtonIndex = (JoyButton)nr, Device = -1 }
        : ControllerEingabe.AbzugAchse(knopf) is { } achse ? new InputEventJoypadMotion { Axis = (JoyAxis)achse, AxisValue = 1f, Device = -1 }
        : null;

    /// <summary>Belegung lesen (Einstellungen, darueber ein noch nicht uebernommener Wunsch) und die Aktionen einrichten.</summary>
    internal static void ControllerLesen(string ordner, System.Text.Json.Nodes.JsonObject werte)
    {
        Controllerbelegung.Aktuell = Controllerwunsch.Lesen(ordner, werte);
        ControllerAktionenEinrichten();
    }

    /// <summary>Aus der Tafel „Controller“: sofort gelten lassen und den Wunsch fuer die App schreiben.</summary>
    private void ControllerSpeichern(Controllerbelegung neu)
    {
        Controllerbelegung.Aktuell = neu;
        ControllerAktionenEinrichten();
        _padKanten.AlleLos();
        // derselbe Ordner, aus dem EinstellungenDerKameraLesen liest (der des Lernstands)
        var ordner = _kern is { } k ? Path.GetDirectoryName(k.Schreiber.Lernstand.Pfad) : Datenordner();
        if (ordner is null || !Controllerwunsch.Schreiben(ordner, neu))
        {
            GD.PrintErr("CONTROLLER_WUNSCH_FEHLER");
            Fehler.Melden("Controller-Belegung: Wunsch an die App nicht geschrieben");
        }
    }

    /// <summary>
    /// Vor der Oberflaeche (<c>_Input</c>): wartet die Tafel „Controller“ auf einen Knopf oder Stick, nimmt sie ihn hier (sonst bestaetigte
    /// der Knopf A nur den Knopf „Belegen“ der Oberflaeche). true = verbraucht.
    /// </summary>
    private bool ControllerBelegenEingabe(InputEvent e)
    {
        if (!ControllerAn || _spielTafel is not { ControllerWartet: not null } t || !TafelOffen)
        {
            return false;
        }
        switch (e)
        {
            case InputEventJoypadButton { Pressed: true } k when ControllerEingabe.GodotKnopf.TryGetValue((int)k.ButtonIndex, out var knopf):
                return t.ControllerKnopfGedrueckt(knopf);
            case InputEventJoypadMotion m when ControllerEingabe.AbzugVonAchse((int)m.Axis) is { } abzug && m.AxisValue >= ControllerEingabe.AbzugAb:
                return t.ControllerKnopfGedrueckt(abzug);
            case InputEventJoypadMotion m when (int)m.Axis <= ControllerEingabe.AchseRechtsY && Mathf.Abs(m.AxisValue) >= ControllerEingabe.AbzugAb:
                return t.ControllerStickBewegt((int)m.Axis <= ControllerEingabe.AchseLinksY ? Controllerbelegung.StickLinks : Controllerbelegung.StickRechts);
            default:
                return false;
        }
    }

    /// <summary>
    /// Nach der Oberflaeche (Haken vor Tafel/Karte/Welt): Knopf oder Abzug des Controllers als Aufgabe. true = es war ein Ereignis des
    /// Controllers (es geht nicht weiter an Karte oder Welt).
    /// </summary>
    private bool ControllerEreignis(InputEvent e)
    {
        if (e is not (InputEventJoypadButton or InputEventJoypadMotion))
        {
            return false;
        }
        if (!ControllerAn || _padFokusWeg)
        {
            return true;
        }
        var t = Time.GetTicksMsec() / 1000.0;
        var stetig = e is InputEventJoypadMotion;
        foreach (var (id, _, _) in Controllerbelegung.Aufgaben)
        {
            if (!InputMap.HasAction(id) || !e.IsAction(id, true))
            {
                continue;
            }
            var an = stetig ? e.GetActionStrength(id, true) >= ControllerEingabe.AbzugAb : e.IsPressed();
            if (_padKanten.Setzen(id, an, t, stetig) is { } kante)
            {
                ControllerAufgabe(id, kante);
            }
        }
        // Tafel oder Handy offen und noch nichts gewaehlt: der erste Knopf waehlt das erste Feld (dann fuehren Godots ui_*-Aktionen)
        if (e is InputEventJoypadButton { Pressed: true })
        {
            ControllerFokusSetzen();
        }
        return true;
    }

    /// <summary>Eine Aufgabe vom Controller: derselbe Weg wie dieselbe Aufgabe von der Tastatur (Haupt.SpielHud, Haupt.Quest, Kamera).</summary>
    private void ControllerAufgabe(string aufgabe, bool gedrueckt)
    {
        if (gedrueckt)
        {
            _padAusgeloest++;
        }
        if (TafelOffen)
        {
            if (gedrueckt && aufgabe == Controllerbelegung.Zurueck)
            {
                _spielTafel!.Zurueck();
            }
            return;
        }
        if (HudHandyOffen)
        {
            if (gedrueckt && aufgabe is Controllerbelegung.Zurueck or Tastenbelegung.Auftraege)
            {
                HudHandyZu();
            }
            return;
        }
        if (_hud is not { } hud || _kern?.Spiel is not { } spiel || _anordnen is not null)
        {
            return;
        }
        switch (aufgabe)
        {
            case Tastenbelegung.Handeln:
                if (gedrueckt)
                {
                    hud.Druecken(HudJetzt);
                }
                else
                {
                    HudLoslassen();
                }
                break;
            case Tastenbelegung.Springen or Tastenbelegung.Ducken or Tastenbelegung.Kriechen when gedrueckt:
                HudHaltung(spiel, aufgabe);
                break;
            case Tastenbelegung.Auftraege when gedrueckt && !spiel.Einrichten:
                HudHandyZeigen(SpielHud.Reiter.Offen);
                break;
            case Tastenbelegung.Hinweis when gedrueckt:
                hud.HinweisTippen(spiel);
                break;
            case Tastenbelegung.Vollbild when gedrueckt:
                // A 1.69.1 (EE-W62i Auflage 1, Matrix): ein belegter Knopf fuer „Vollbild ein und aus“ wirkt wie die Taste (ging bis A 1.69.0 ins Leere)
                GodotLernen.LernVollbild.Umschalten();
                break;
            case Controllerbelegung.Zurueck when gedrueckt:
                // EE-W62h 11: im Spiel (nichts offen) wie die Zurueck-Geste: speichern und zum Home-Bildschirm
                GD.Print("STADT zurueck_eingabe art=controller");
                Zurueck();
                break;
            case Controllerbelegung.Zurueck:
                break;
            default:
                if (gedrueckt)
                {
                    KameraJetzt()?.Aufgabe(aufgabe);
                }
                break;
        }
    }

    /// <summary>Je Bild vor dem Takt der Kamera: Sticks des Controllers an die Kamera (gehen, umsehen), gehaltene Kamera-Knoepfe wiederholen.</summary>
    private void ControllerTakt(KameraFuehrung f)
    {
        if (!ControllerAn)
        {
            return;
        }
        var verbunden = Input.GetConnectedJoypads().Count > 0;
        if (verbunden != _padVerbunden)
        {
            _padVerbunden = verbunden;
            GD.Print("CONTROLLER " + (verbunden ? "verbunden: " + Input.GetJoyName(Input.GetConnectedJoypads()[0]) : "keiner"));
        }
        var frei = !_padFokusWeg && !TafelOffen && !HudHandyOffen && _anordnen is null;
        var geh = frei ? Input.GetVector(ControllerEingabe.StickGehLinks, ControllerEingabe.StickGehRechts, ControllerEingabe.StickGehVor, ControllerEingabe.StickGehZurueck) : Vector2.Zero;
        var kam = frei ? Input.GetVector(ControllerEingabe.StickKameraLinks, ControllerEingabe.StickKameraRechts, ControllerEingabe.StickKameraHoch, ControllerEingabe.StickKameraRunter) : Vector2.Zero;
        f.PadGehen = (geh.X, geh.Y);
        f.PadUmsehen = (kam.X, kam.Y);
        foreach (var aufgabe in _padKanten.Takt(Time.GetTicksMsec() / 1000.0))
        {
            if (frei && f.Aufgabe(aufgabe))
            {
                _padWiederholt++;
            }
        }
    }

    /// <summary>Fokus weg, Controller abgezogen, Pause: alles los (Handeln losgelassen, Sticks still); gehaltene Knoepfe erst nach neuem Druck.</summary>
    private void ControllerAllesLos()
    {
        foreach (var aufgabe in _padKanten.AlleLos())
        {
            if (aufgabe == Tastenbelegung.Handeln && _hud is not null)
            {
                HudLoslassen();
            }
        }
        if (_kameraFuehrung is { } f)
        {
            f.PadGehen = (0, 0);
            f.PadUmsehen = (0, 0);
        }
    }

    /// <summary>Controller ab- oder angesteckt (Godot-Signal): beim Abziehen alles los.</summary>
    private void ControllerVerbindung(long geraet, bool verbunden)
    {
        GD.Print($"CONTROLLER Geraet {geraet} {(verbunden ? "angesteckt" : "abgezogen")}");
        if (!verbunden)
        {
            ControllerAllesLos();
        }
    }

    /// <summary>Tafel oder Handy offen, aber kein Feld gewaehlt: das erste Knopf-Feld waehlen (Controller ohne Maus).</summary>
    private void ControllerFokusSetzen()
    {
        Godot.Control? wurzel = TafelOffen ? _tafelWurzel : HudHandyOffen ? _hudHandyFenster : null;
        if (wurzel is null)
        {
            return;
        }
        if (GetViewport().GuiGetFocusOwner() is { } jetzt && wurzel.IsAncestorOf(jetzt))
        {
            // nach Maus oder Finger ist die Wahl verborgen: der Controller zeigt sie
            if (!jetzt.HasFocus(true))
            {
                jetzt.GrabFocus();
            }
            return;
        }
        // die Felder der Tafel sind Kasten (Logik/TafelModell gezeichnet), im Handy auch Godot-Knoepfe
        if (Nachfahren(wurzel).OfType<Godot.Control>().FirstOrDefault(k => k.IsVisibleInTree() && k.FocusMode != Godot.Control.FocusModeEnum.None
                && k is KastenFeld { Klick: not null } or BaseButton { Disabled: false }) is { } erster)
        {
            erster.GrabFocus();
        }
    }
}
