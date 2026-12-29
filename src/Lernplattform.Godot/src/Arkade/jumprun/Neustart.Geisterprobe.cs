using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisung ARK-80: Nicos ausgeschalteter, aber angemeldeter Xbox Elite Series 2 meldet stehende Achsen. <c>--geisterprobe</c> stellt das nach
/// (Geraet 0 als echtes Gamepad, linker Stick 0,4 nach rechts, rechter Stick 0,5, rechter Abzug 0,6, jeder Wert nur einmal gemeldet wie von Windows)
/// und laesst 60 s ohne Eingabe laufen: die Figur bleibt stehen, schiesst nicht, und danach wirken alle Tasten (D, A, Leertaste, linke Maustaste).
/// Zuletzt wird der Stick wirklich benutzt (0,4 → 0 → 0,9): dann laeuft die Figur, der Controller bleibt gleichwertig.
/// Mit <c>--geisterprobe-alt</c> dieselbe Probe ohne Achsenwache (Gegenprobe: dort muss die Figur weglaufen).
/// </summary>
public sealed partial class Neustart
{
    private async void Geisterprobe(bool alt)
    {
        ArkadeEingabe.OhneAchsenwache = alt;
        ArkadeEingabe.EchtesGamepadFuerProbe = d => d == 0;
        async Task Warten(double s)
        {
            await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
            for (var i = 0; i < 3; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        var fehler = 0;
        void Pruefen(string was, bool gut)
        {
            fehler += gut ? 0 : 1;
            GD.Print($"GEISTER {(gut ? "gut" : "FEHLER")}: {was} (x {_lauf.X:0.00}, y {_lauf.Y:0.00})");
        }
        static void Achse(JoyAxis a, float wert) => ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = a, AxisValue = wert });
        static void Taste(Key k, bool an) => ArkadeFesthalten.Senden(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = an });
        static void Maus(bool an) => ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = an, Device = 0 });

        await Warten(1);
        _einstellung = _einstellung with { Halten = true };
        _lauf.X = 1;
        var (x0, schuss0) = (_lauf.X, _abgefeuert);
        Achse(JoyAxis.LeftX, 0.4f);
        Achse(JoyAxis.RightX, 0.5f);
        Achse(JoyAxis.TriggerRight, 0.6f);
        var weitester = 0f;
        for (var t = 0; t < 60; t++)
        {
            await Warten(1);
            weitester = Math.Max(weitester, Math.Abs(_lauf.X - x0));
        }
        Pruefen($"60 s stehende Achsen ohne Eingabe: Figur bleibt stehen (groesster Weg {weitester:0.00} m)", weitester < 0.05f);
        Pruefen($"60 s stehende Achsen ohne Eingabe: kein Schuss ({_abgefeuert - schuss0} abgefeuert)", _abgefeuert == schuss0);
        Pruefen("Geraet bleibt Tastatur und Maus (Fadenkreuz der Maus bleibt)", Geraet.Jetzt == ArkadeGeraet.Art.Tastatur);

        var x = _lauf.X;
        Taste(Key.D, true);
        await Warten(0.6);
        Taste(Key.D, false);
        Pruefen("Taste D laeuft nach rechts", _lauf.X > x + 1);
        await Warten(0.6);
        x = _lauf.X;
        Taste(Key.A, true);
        await Warten(0.6);
        Taste(Key.A, false);
        Pruefen("Taste A laeuft nach links", _lauf.X < x - 1);
        await Warten(0.6);
        Taste(Key.Space, true);
        await Warten(0.25);
        Pruefen("Leertaste springt", _lauf.Y > 0.5f);
        Taste(Key.Space, false);
        await Warten(1);
        var vorher = _abgefeuert;
        Maus(true);
        await Warten(0.5);
        Maus(false);
        Pruefen($"linke Maustaste schiesst ({_abgefeuert - vorher} Schuesse)", _abgefeuert > vorher);
        await Warten(0.5);
        vorher = _abgefeuert;
        await Warten(1);
        Pruefen("losgelassen schiesst nichts mehr", _abgefeuert == vorher);

        // Fund von Lichtleiter (27.12.): Schießen liegt auf Maus und Abzug; meldet sich der stehende Abzug, waehrend die Maus haelt, schoss die Figur nicht weiter
        Maus(true);
        await Warten(0.3);
        Achse(JoyAxis.TriggerRight, 0.6f);
        await Warten(0.1);
        vorher = _abgefeuert;
        await Warten(1);
        Pruefen($"gehaltene Maustaste schiesst weiter, wenn sich der stehende Abzug meldet ({_abgefeuert - vorher} Schuesse)", _abgefeuert > vorher);
        Achse(JoyAxis.TriggerRight, 0.6f);
        await Warten(0.1);
        Maus(false);
        await Warten(0.5);
        vorher = _abgefeuert;
        await Warten(1);
        Pruefen($"danach losgelassen schiesst nichts mehr ({_abgefeuert - vorher} Schuesse)", _abgefeuert == vorher);

        // Tafeln: die stehende Achse schiebt weder die Auswahl noch einen Regler, die Pfeiltasten tun es weiter
        Pause(true);
        await Warten(0.5);
        var fokus = GetViewport().GuiGetFocusOwner();
        Achse(JoyAxis.LeftY, 0.55f);
        await Warten(0.5);
        Pruefen($"Pause: Auswahl bleibt auf „{(fokus as Button)?.Text}“", fokus is not null && GetViewport().GuiGetFocusOwner() == fokus);
        // Neustart hat keinen Regler; andere Spiele der Grundlage schon (Lautstaerke der Mechs): einer nur fuer die Probe
        var ebene = new CanvasLayer { ProcessMode = ProcessModeEnum.Always };
        var regler = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = 0.5, CustomMinimumSize = new(300, 30) };
        ebene.AddChild(regler);
        AddChild(ebene);
        regler.GrabFocus();
        Achse(JoyAxis.LeftX, 0.55f);
        await Warten(0.5);
        Pruefen($"Regler bleibt bei stehender Achse (0,50, jetzt {regler.Value:0.00})", Math.Abs(regler.Value - 0.5) < 0.001);
        var mitte = regler.Value;
        Taste(Key.Right, true);
        await Warten(0.1);
        Taste(Key.Right, false);
        await Warten(0.2);
        Pruefen($"Pfeiltaste stellt den Regler ({mitte:0.00}, jetzt {regler.Value:0.00})", regler.Value > mitte);
        ebene.QueueFree();
        Pause(false);
        await Warten(0.5);

        // der Controller bleibt gleichwertig: einmal wirklich bewegt, zaehlt der Stick
        Achse(JoyAxis.LeftX, 0);
        await Warten(0.3);
        x = _lauf.X;
        Achse(JoyAxis.LeftX, 0.9f);
        await Warten(0.6);
        Achse(JoyAxis.LeftX, 0);
        Pruefen("echter Stick nach der Ruhe laeuft nach rechts", _lauf.X > x + 1);
        GD.Print($"GEISTERPROBE {(alt ? "Gegenprobe alte Fassung" : "neue Fassung")}: " + (fehler == 0 ? "alles gut" : $"FEHLER in {fehler} Pruefungen"));
        ArkadeEnde.Beenden(GetTree());
    }
}
