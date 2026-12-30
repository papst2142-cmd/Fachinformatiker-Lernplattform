using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Haende der Spielprobe: bedienen das echte Programm nur mit Eingabe-Ereignissen, wie sie Maus und Tastatur, Controller oder Finger schicken. Ein
/// <see cref="Bild"/> ist ein Bild des Spiels; jede Bewegung kostet Bilder wie bei einem Menschen Zeit.
/// </summary>
public abstract class DrHand(Drachen spiel)
{
    protected Drachen Spiel { get; } = spiel;

    public abstract ArkadeGeraet.Art Art { get; }

    public async Task Bild(int n = 1)
    {
        for (var i = 0; i < n; i++)
        {
            await Spiel.ToSignal(Spiel.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    protected static void Sende(InputEvent e) => ArkadeFesthalten.Senden(e);

    /// <summary>Hinzeigen, ohne zu druecken; falsch = kam nicht an.</summary>
    public abstract Task<bool> Hin(Vector2 ort);

    /// <summary>Klicken, A druecken oder tippen.</summary>
    public abstract Task<bool> Druck(Vector2 ort);

    /// <summary>Welle, Pause, Tempo, Ruf, Umschalten: auf dem kuerzesten Weg des Geraets.</summary>
    public abstract Task Kurz(string id);

    public abstract Task Abbrechen();

    /// <summary>Schiebt die Karte ein Stueck in diese Richtung (x nach rechts, y nach unten).</summary>
    public abstract Task Schieben(Vector2 wohin);

    public abstract Task Zoomen(bool rein);

    public abstract Task Blaettern();

    /// <summary>Selbst fliegen: Schub (x nach rechts, y nach vorn), Drehung in Bogenmass (rechts ist plus) und Angriff fuer ein Bild.</summary>
    public abstract Task Fliegen(Vector2 schub, float dreh, bool angriff);

    /// <summary>Alles loslassen.</summary>
    public abstract Task Los();

    public async Task<bool> Knopf(string id)
    {
        await Bild();   // was der letzte Druck geaendert hat, ist erst im naechsten Bild zu sehen
        return Spiel.Anzeige.Knoepfe.Where(k => k.Id == id).Select(k => (Vector2?)(k.Ort.GetCenter() * Spiel.Anzeige.Mass)).FirstOrDefault() is { } ort && await Druck(ort);
    }

    protected static void Achse(JoyAxis a, float wert) => Sende(new InputEventJoypadMotion { Device = 0, Axis = a, AxisValue = wert });
}

public sealed class DrMausHand(Drachen spiel) : DrHand(spiel)
{
    private readonly HashSet<Key> _unten = [];
    private bool _links;
    private Vector2 _ort;

    public override ArkadeGeraet.Art Art => ArkadeGeraet.Art.Tastatur;

    public override async Task<bool> Hin(Vector2 ort)
    {
        Sende(new InputEventMouseMotion { Position = ort, GlobalPosition = ort, Relative = ort - _ort });
        _ort = ort;
        await Bild();
        return true;
    }

    private void Taste(MouseButton b, Vector2 ort, bool unten) => Sende(new InputEventMouseButton { ButtonIndex = b, Position = ort, GlobalPosition = ort, Pressed = unten });

    public override async Task<bool> Druck(Vector2 ort)
    {
        await Hin(ort);
        Taste(MouseButton.Left, ort, true);
        await Bild();
        Taste(MouseButton.Left, ort, false);
        await Bild();
        return true;
    }

    private void Taste(Key k, bool unten)
    {
        if (unten ? _unten.Add(k) : _unten.Remove(k))
        {
            Sende(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = unten });
        }
    }

    public async Task Tippen(Key k)
    {
        Taste(k, true);
        await Bild();
        Taste(k, false);
        await Bild();
    }

    public override Task Kurz(string id) => Tippen(id switch { "welle" => Key.F, "pause" => Key.Space, "tempo" => Key.Tab, "ruf" => Key.Q, _ => Key.E });

    public override async Task Abbrechen()
    {
        Taste(MouseButton.Right, _ort, true);
        await Bild();
        Taste(MouseButton.Right, _ort, false);
        await Bild();
    }

    private void Schub(Vector2 v)
    {
        Taste(Key.D, v.X > 0.3f);
        Taste(Key.A, v.X < -0.3f);
        Taste(Key.S, v.Y > 0.3f);
        Taste(Key.W, v.Y < -0.3f);
    }

    public override async Task Schieben(Vector2 wohin)
    {
        Schub(wohin);
        await Bild(6);
        Schub(Vector2.Zero);
        await Bild();
    }

    public override async Task Zoomen(bool rein)
    {
        var b = rein ? MouseButton.WheelUp : MouseButton.WheelDown;
        Taste(b, _ort, true);
        Taste(b, _ort, false);
        await Bild(2);
    }

    public override async Task Blaettern() => await Zoomen(false);

    public override async Task Fliegen(Vector2 schub, float dreh, bool angriff)
    {
        Schub(new Vector2(schub.X, -schub.Y));
        if (dreh != 0)
        {
            Sende(new InputEventMouseMotion { Position = _ort, GlobalPosition = _ort, Relative = new Vector2(dreh / 0.0028f, 0) });
        }
        if (angriff != _links)
        {
            _links = angriff;
            Taste(MouseButton.Left, _ort, angriff);
        }
        await Bild();
    }

    public override async Task Los()
    {
        await Fliegen(Vector2.Zero, 0, false);
    }
}

/// <summary>Nur Controller: rechter Stick fuehrt den Zeiger, A waehlt. <paramref name="ohneStick"/> = Gegenprobe, der rechte Stick ist tot.</summary>
public sealed class DrControllerHand(Drachen spiel, bool ohneStick) : DrHand(spiel)
{
    private bool _abzug;

    public override ArkadeGeraet.Art Art => ArkadeGeraet.Art.Controller;

    private void Rechts(Vector2 v)
    {
        if (!ohneStick)
        {
            Achse(JoyAxis.RightX, v.X);
            Achse(JoyAxis.RightY, v.Y);
        }
    }

    public static Vector2 Voll(Vector2 richtung, float ausschlag) => richtung.Normalized() * Mathf.Lerp(ArkadeBelegung.Totzone + 0.02f, 1, Mathf.Clamp(ausschlag, 0, 1));

    public override async Task<bool> Hin(Vector2 ort)
    {
        var st = Spiel.Steuerung;
        var nah = 5 * Spiel.Anzeige.Mass;
        for (var i = 0; i < 90; i++)
        {
            var weg = ort - st.Zeiger;
            if (weg.Length() < nah * 2)
            {
                // loslassen und nachsehen: der Stick wirkt noch ein Bild nach
                Rechts(Vector2.Zero);
                await Bild(2);
                if (ort.DistanceTo(st.Zeiger) < nah)
                {
                    return true;
                }
                weg = ort - st.Zeiger;
            }
            Rechts(Voll(weg, Mathf.Sqrt(weg.Length() / Spiel.Anzeige.Mass / 45)));
            await Bild();
        }
        Rechts(Vector2.Zero);
        await Bild();
        return false;
    }

    public async Task Tippen(JoyButton k)
    {
        Sende(new InputEventJoypadButton { Device = 0, ButtonIndex = k, Pressed = true });
        await Bild();
        Sende(new InputEventJoypadButton { Device = 0, ButtonIndex = k, Pressed = false });
        await Bild();
    }

    public override async Task<bool> Druck(Vector2 ort)
    {
        if (!await Hin(ort))
        {
            return false;
        }
        await Tippen(JoyButton.A);
        return true;
    }

    public override Task Kurz(string id) => Tippen(id switch { "welle" => JoyButton.Y, "pause" => JoyButton.Start, "tempo" => JoyButton.Back, "ruf" => JoyButton.X, _ => JoyButton.RightStick });

    public override Task Abbrechen() => Tippen(JoyButton.B);

    private static void Links(Vector2 v)
    {
        Achse(JoyAxis.LeftX, v.X);
        Achse(JoyAxis.LeftY, v.Y);
    }

    public override async Task Schieben(Vector2 wohin)
    {
        Links(wohin.LimitLength(1));
        await Bild(6);
        Links(Vector2.Zero);
        await Bild();
    }

    public override async Task Zoomen(bool rein)
    {
        var k = rein ? JoyButton.DpadUp : JoyButton.DpadDown;
        Sende(new InputEventJoypadButton { Device = 0, ButtonIndex = k, Pressed = true });
        await Bild(5);
        Sende(new InputEventJoypadButton { Device = 0, ButtonIndex = k, Pressed = false });
        await Bild();
    }

    public override async Task Blaettern()
    {
        Links(Vector2.Right);
        await Bild(2);
        Links(Vector2.Zero);
        await Bild(2);
    }

    public override async Task Fliegen(Vector2 schub, float dreh, bool angriff)
    {
        Links(new Vector2(schub.X, -schub.Y));
        Rechts(Math.Abs(dreh) < 0.02f ? Vector2.Zero : Voll(new Vector2(dreh, 0), Mathf.Sqrt(Math.Abs(dreh) / 0.09f)));
        if (angriff != _abzug)
        {
            _abzug = angriff;
            Achse(JoyAxis.TriggerRight, angriff ? 1 : 0);
        }
        await Bild();
    }

    public override async Task Los()
    {
        await Fliegen(Vector2.Zero, 0, false);
    }
}

/// <summary>Nur Finger. <paramref name="alsMaus"/> = Gegenprobe: dieselben Wege als Mausklicks zaehlen nicht als Finger.</summary>
public sealed class DrFingerHand(Drachen spiel, bool alsMaus) : DrHand(spiel)
{
    private readonly Dictionary<int, Vector2> _unten = [];

    public override ArkadeGeraet.Art Art => ArkadeGeraet.Art.Finger;

    private void Finger(int nr, Vector2 ort, bool unten)
    {
        if (alsMaus)
        {
            Sende(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = ort, GlobalPosition = ort, Pressed = unten });
            return;
        }
        if (unten)
        {
            _unten[nr] = ort;
        }
        else
        {
            _unten.Remove(nr);
        }
        Sende(new InputEventScreenTouch { Index = nr, Position = ort, Pressed = unten });
    }

    private void Ziehen(int nr, Vector2 ort)
    {
        Sende(new InputEventScreenDrag { Index = nr, Position = ort, Relative = ort - _unten.GetValueOrDefault(nr, ort) });
        _unten[nr] = ort;
    }

    public override async Task<bool> Hin(Vector2 ort)
    {
        await Bild();
        return true;
    }

    public override async Task<bool> Druck(Vector2 ort)
    {
        Finger(0, ort, true);
        await Bild();
        Finger(0, ort, false);
        await Bild();
        return true;
    }

    public override async Task Kurz(string id) => await Knopf(id);

    /// <summary>Neben alles tippen: eine freie Stelle am Boden suchen.</summary>
    public override async Task Abbrechen()
    {
        var g = Spiel.GetViewport().GetVisibleRect().Size;
        for (var x = 0.3f; x < 0.7f; x += 0.05f)
        {
            var ort = g * new Vector2(x, 0.22f);
            if (Spiel.Anzeige.KnopfBei(ort) is null && Spiel.Steuerung.Unter(ort) is { Sockel: < 0, Drache: false })
            {
                await Druck(ort);
                return;
            }
        }
    }

    private async Task Zug((Vector2 Von, Vector2 Nach)[] wege)
    {
        for (var i = 0; i < wege.Length; i++)
        {
            Finger(i, wege[i].Von, true);
        }
        await Bild();
        for (var s = 1; s <= 5; s++)
        {
            for (var i = 0; i < wege.Length; i++)
            {
                Ziehen(i, wege[i].Von.Lerp(wege[i].Nach, s / 5f));
            }
            await Bild();
        }
        for (var i = 0; i < wege.Length; i++)
        {
            Finger(i, wege[i].Nach, false);
        }
        await Bild();
    }

    public override Task Schieben(Vector2 wohin)
    {
        var g = Spiel.GetViewport().GetVisibleRect().Size;
        return Zug([(g / 2, (g / 2) - (wohin.LimitLength(1) * g.Y * 0.2f))]);
    }

    public override Task Zoomen(bool rein)
    {
        var g = Spiel.GetViewport().GetVisibleRect().Size;
        var (eng, weit) = (new Vector2(g.X * 0.05f, 0), new Vector2(g.X * 0.12f, 0));
        var (von, nach) = rein ? (eng, weit) : (weit, eng);
        return Zug([((g / 2) - von, (g / 2) - nach), ((g / 2) + von, (g / 2) + nach)]);
    }

    public override Task Blaettern()
    {
        var g = Spiel.GetViewport().GetVisibleRect().Size;
        return Zug([(g * new Vector2(0.6f, 0.93f), g * new Vector2(0.45f, 0.93f))]);
    }

    public override async Task Fliegen(Vector2 schub, float dreh, bool angriff)
    {
        var sticks = Spiel.Steuerung.Sticks;
        var weit = 75 * Spiel.Anzeige.Mass;
        void Stick(int nr, bool rechts, Vector2 v)
        {
            var mitte = sticks.Mitte(rechts);
            if (v == Vector2.Zero)
            {
                if (_unten.ContainsKey(nr))
                {
                    Finger(nr, _unten[nr], false);
                }
                return;
            }
            if (!_unten.ContainsKey(nr))
            {
                Finger(nr, mitte, true);
            }
            Ziehen(nr, mitte + (v.LimitLength(1) * weit));
        }
        Stick(1, false, new Vector2(schub.X, -schub.Y));
        // der gezogene rechte Stick greift zugleich an; geradeaus ist hoch
        Stick(2, true, !angriff && Math.Abs(dreh) < 0.02f ? Vector2.Zero : DrControllerHand.Voll(new Vector2(dreh, -0.02f), Mathf.Sqrt(Math.Abs(dreh) / 0.09f)));
        await Bild();
    }

    public override async Task Los()
    {
        await Fliegen(Vector2.Zero, 0, false);
    }
}
