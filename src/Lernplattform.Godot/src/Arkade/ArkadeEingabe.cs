using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Gemeinsame Eingabe der Arkade-Spiele (Weisung ARK-2): Tastatur, Controller und Bildschirmknoepfe loesen dieselben Godot-Aktionen aus
/// (<see cref="ArkadeBelegung"/>). Gilt nur, solange ein Spiel laeuft: <see cref="Einrichten"/> merkt sich, was es hinzufuegt, und
/// <see cref="Aufraeumen"/> nimmt genau das wieder weg. Aktionen, die die Stadt schon hat (Patch 2a), behalten ihren Knopf.
/// </summary>
public static class ArkadeEingabe
{
    private static readonly List<string> NeueAktionen = [];
    private static readonly List<(string Aktion, InputEvent Ereignis)> NeueEreignisse = [], Beiseite = [];
    private static IReadOnlyDictionary<string, string> _fingerNamen = new Dictionary<string, string>();
    private const string RechterStick = "rechter Stick", LinkerStick = "linker Stick";
    private static string _controllerZielt = RechterStick;

    /// <summary>Das Spiel hat Sticks auf dem Bildschirm (<see cref="ArkadeTouchSticks"/>): Schilder nennen sie fuer den Finger.</summary>
    internal static bool TouchSticks { get; set; }

    /// <summary>Eine Aufgabe hat mitten im Spiel eine andere Taste, einen anderen Knopf oder Namen bekommen: Schilder zeigen es sofort (ARK-137).</summary>
    public static event Action? Umbelegt;

    public static void Einrichten(Func<string, IReadOnlyList<string>?>? tasten = null)
    {
        Aufraeumen();
        foreach (var (id, vorgabe, knopf) in ArkadeBelegung.Aufgaben)
        {
            var neu = Aktion(id);
            foreach (var taste in (ArkadeBelegung.NurArkade(id) ? null : tasten?.Invoke(id)) ?? vorgabe)
            {
                TasteDazu(id, taste);
            }
            if (!neu)
            {
                continue;
            }
            KnopfDazu(id, knopf);
        }
        foreach (var (id, achse, richtung) in ArkadeBelegung.Sticks)
        {
            // Geh-Aktionen der Stadt (Patch 2a) behalten ihren Stick; alles, was hier neu ist, bekommt ihn
            if (Aktion(id) || NeueAktionen.Contains(id))
            {
                InputMap.ActionSetDeadzone(id, 0.05f);
                Ereignis(id, new InputEventJoypadMotion { Axis = (JoyAxis)achse, AxisValue = richtung, Device = -1 });
            }
        }
        // Menues mit Godot-Knoepfen: Steuerkreuz und Stick hat Godot schon belegt, A (waehlen) und B (zurueck) nicht
        Ereignis("ui_accept", new InputEventJoypadButton { ButtonIndex = JoyButton.A, Device = -1 });
        Ereignis("ui_cancel", new InputEventJoypadButton { ButtonIndex = JoyButton.B, Device = -1 });
    }

    /// <summary>
    /// Anderer Controller-Knopf nur fuer dieses Spiel (Namen wie in <see cref="ArkadeBelegung.Aufgaben"/>), nach <see cref="Einrichten"/>.
    /// Der bisherige Knopf der Aktion, auch einer der Stadt, liegt so lange beiseite und kommt mit <see cref="Aufraeumen"/> zurueck.
    /// </summary>
    public static void Knopf(string aufgabe, string knopf)
    {
        BeiseiteLegen(aufgabe, e => e is InputEventJoypadButton || (e is InputEventJoypadMotion { Axis: JoyAxis.TriggerLeft or JoyAxis.TriggerRight }));
        KnopfDazu(aufgabe, knopf);
        Umbelegt?.Invoke();
    }

    /// <summary>
    /// Zweiter Controller-Knopf fuer dieselbe Aufgabe, nach <see cref="Einrichten"/> und <see cref="Knopf"/>. Wer mit dem rechten Stick zielt, hat
    /// keinen Daumen fuer A, B, X und Y frei: was er dabei tun koennen soll, liegt zusaetzlich auf LB oder LT (ARK-86).
    /// </summary>
    public static void KnopfZusaetzlich(string aufgabe, string knopf)
    {
        KnopfDazu(aufgabe, knopf);
        Umbelegt?.Invoke();
    }

    /// <summary>
    /// Andere Taste nur fuer dieses Spiel (Namen wie die Tastenbelegung), z. B. wenn zwei seiner Aufgaben ab Werk dieselbe haben; sonst wie
    /// <see cref="Knopf"/>. <see cref="ArkadeBelegung.Doppelt"/> mit <see cref="Womit"/> findet solche Zusammenstoeße.
    /// </summary>
    public static void Taste(string aufgabe, string taste)
    {
        BeiseiteLegen(aufgabe, e => e is InputEventKey);
        TasteDazu(aufgabe, taste);
        Umbelegt?.Invoke();
    }

    /// <summary>
    /// Laternenwacht (ARK-26): die Aufgabe loest nur noch <paramref name="womit"/> aus, eine Taste (Godots Name) oder eine Maustaste
    /// (<c>Maus links</c>, <c>Maus rechts</c>, <c>Maus Mitte</c>); Controller-Knoepfe bleiben. Nach <see cref="Einrichten"/>.
    /// </summary>
    public static void Belegen(string aufgabe, string womit)
    {
        BeiseiteLegen(aufgabe, e => e is InputEventKey or InputEventMouseButton);
        if (womit switch { "Maus links" => MouseButton.Left, "Maus rechts" => MouseButton.Right, "Maus Mitte" => MouseButton.Middle, _ => MouseButton.None } is var m and not MouseButton.None)
        {
            MausTaste(aufgabe, m);
        }
        else
        {
            TasteDazu(aufgabe, womit);
        }
        Umbelegt?.Invoke();
    }

    private static void BeiseiteLegen(string aufgabe, Func<InputEvent, bool> welche)
    {
        foreach (var e in InputMap.ActionGetEvents(aufgabe).Where(welche))
        {
            InputMap.ActionEraseEvent(aufgabe, e);
            if (!NeueEreignisse.Remove((aufgabe, e)))
            {
                Beiseite.Add((aufgabe, e));
            }
        }
    }

    private static void TasteDazu(string aufgabe, string taste)
    {
        var code = OS.FindKeycodeFromString(ArkadeBelegung.GodotTaste(taste));
        if (code != Key.None)
        {
            Ereignis(aufgabe, new InputEventKey { Keycode = code, Device = -1 });
        }
        else if (taste.Length > 0)
        {
            GD.PushWarning($"Arkade: Taste {taste} fuer {aufgabe} ist unbekannt");
        }
    }

    /// <summary>Die geltenden Namen (die Gegenprobe nimmt sie kurz weg und setzt sie wieder).</summary>
    public static IReadOnlyDictionary<string, string> FingerNamenJetzt => _fingerNamen;

    /// <summary>Wie die Bildschirmknoepfe in diesem Spiel heissen (Aufgabe zu Name), fuer Schilder und Hinweise; nach <see cref="Einrichten"/>.</summary>
    public static void FingerNamen(IReadOnlyDictionary<string, string> namen)
    {
        _fingerNamen = namen;
        Umbelegt?.Invoke();
    }

    /// <summary>Womit der Controller in diesem Spiel zielt (fuer Schilder), falls nicht mit dem rechten Stick; nach <see cref="Einrichten"/>.</summary>
    public static void ControllerZielt(string womit)
    {
        _controllerZielt = womit;
        Umbelegt?.Invoke();
    }

    /// <summary>Maustaste loest zusaetzlich eine Aufgabe aus; nach <see cref="Einrichten"/>, <see cref="Aufraeumen"/> nimmt sie wieder weg.</summary>
    public static void MausTaste(string aufgabe, MouseButton taste) => Ereignis(aufgabe, new InputEventMouseButton { ButtonIndex = taste, Device = -1 });

    /// <summary>Linke Maustaste schiesst zusaetzlich (nur fuer Spiele, die mit der Maus zielen).</summary>
    public static void MausSchiesst() => MausTaste(ArkadeBelegung.Schiessen, MouseButton.Left);

    /// <summary>Rechte Maustaste und Mausrad wechseln zusaetzlich die Waffe. Das Rad meldet Druck und Loslassen im selben Augenblick: als Ereignis auswerten.</summary>
    public static void MausWechselt()
    {
        foreach (var b in new[] { MouseButton.Right, MouseButton.WheelUp, MouseButton.WheelDown })
        {
            MausTaste(ArkadeBelegung.Waffe, b);
        }
    }

    /// <summary>Mausrad zoomt (nur fuer Spiele, in denen es nicht die Waffe wechselt). Wie bei <see cref="MausWechselt"/> als Ereignis auswerten.</summary>
    public static void MausZoomt()
    {
        MausTaste(ArkadeBelegung.ZoomRein, MouseButton.WheelUp);
        MausTaste(ArkadeBelegung.ZoomRaus, MouseButton.WheelDown);
    }

    /// <summary>Richtung (x nach rechts, y nach oben, Laenge 1) von einem Punkt der Spielebene zum Mauszeiger; null, wenn er genau darauf liegt.</summary>
    public static Vector2? MausRichtung(Camera3D kamera, Vector3 von)
    {
        var maus = kamera.GetViewport().GetMousePosition();
        var getroffen = new Plane(Vector3.Back, von.Z).IntersectsRay(kamera.ProjectRayOrigin(maus), kamera.ProjectRayNormal(maus));
        return getroffen is { } p && new Vector2(p.X - von.X, p.Y - von.Y) is { } r && r.Length() > 0.05f ? r.Normalized() : null;
    }

    /// <summary>Womit eine Aufgabe gerade ausgeloest wird, fuer Schilder und Hinweise: gelesen aus der echten Belegung.</summary>
    /// <param name="alle">Beim Controller auch der zweite Knopf (<see cref="KnopfZusaetzlich"/>), fuer Uebersichten.</param>
    public static IReadOnlyList<ArkadeZeichen> Zeichen(string aufgabe, ArkadeGeraet.Art geraet, bool alle = false)
    {
        if (aufgabe == ArkadeBelegung.MausZielen)
        {
            return geraet switch
            {
                ArkadeGeraet.Art.Tastatur => [new(ArkadeZeichenForm.MausZeigen, "Maus bewegen")],
                ArkadeGeraet.Art.Controller => [new(ArkadeZeichenForm.Wort, _controllerZielt)],
                _ => [new(ArkadeZeichenForm.Wort, _fingerNamen.TryGetValue(aufgabe, out var zielt) ? zielt : TouchSticks ? RechterStick : "von selbst")],
            };
        }
        if (geraet == ArkadeGeraet.Art.Finger)
        {
            return [new(ArkadeZeichenForm.Wort, _fingerNamen.TryGetValue(aufgabe, out var name) ? name : aufgabe switch
            {
                ArkadeBelegung.Links or ArkadeBelegung.Rechts => TouchSticks ? LinkerStick : "Pfeile", ArkadeBelegung.Springen => "Springen", ArkadeBelegung.Handeln => "Aktion",
                ArkadeBelegung.Schiessen => "Schießen", ArkadeBelegung.Waffe => "Waffe", ArkadeBelegung.Pause => "II",
                ArkadeBelegung.ZoomRein or ArkadeBelegung.ZoomRaus => "zwei Finger", ArkadeBelegung.Welle => "Welle rufen", ArkadeBelegung.Tempo => "Tempo", _ => aufgabe,
            })];
        }
        if (!InputMap.HasAction(aufgabe))
        {
            return [];
        }
        var belegt = InputMap.ActionGetEvents(aufgabe);
        if (geraet == ArkadeGeraet.Art.Controller)
        {
            if (aufgabe is ArkadeBelegung.Links or ArkadeBelegung.Rechts)
            {
                return [new(ArkadeZeichenForm.Wort, LinkerStick)];
            }
            return [.. belegt.Select(e => e switch
            {
                InputEventJoypadButton b => ArkadeBelegung.Knopfname((int)b.ButtonIndex),
                InputEventJoypadMotion { Axis: JoyAxis.TriggerLeft } => "LT",
                InputEventJoypadMotion { Axis: JoyAxis.TriggerRight } => "RT",
                _ => null,
            }).OfType<string>().Take(alle ? 2 : 1).Select(n => new ArkadeZeichen(ArkadeZeichenForm.Knopf, n))];
        }
        // die Maus zuerst: wo sie eine Aufgabe hat, ist sie der bequemere Weg
        var maus = belegt.OfType<InputEventMouseButton>().Select(e => e.ButtonIndex switch
        {
            MouseButton.Left => new ArkadeZeichen(ArkadeZeichenForm.MausLinks, "linke Maustaste"),
            MouseButton.Right => new ArkadeZeichen(ArkadeZeichenForm.MausRechts, "rechte Maustaste"),
            _ => new ArkadeZeichen(ArkadeZeichenForm.MausRad, "Mausrad"),
        }).Distinct().ToList();
        return maus.Count > 0 ? maus : [.. belegt.OfType<InputEventKey>().Take(1).Select(k => new ArkadeZeichen(ArkadeZeichenForm.Taste, Tastenname(k)))];
    }

    /// <summary>Tasten, Knoepfe und Abzuege, die eine Aufgabe jetzt wirklich ausloesen (fuer <see cref="ArkadeBelegung.Doppelt"/>).</summary>
    public static IEnumerable<string> Womit(string aufgabe) => !InputMap.HasAction(aufgabe) ? [] : InputMap.ActionGetEvents(aufgabe).Select(e => e switch
    {
        InputEventKey k => "Taste " + Tastenname(k),
        InputEventMouseButton m => "Maus " + m.ButtonIndex,
        InputEventJoypadButton b => "Knopf " + (ArkadeBelegung.Knopfname((int)b.ButtonIndex) ?? b.ButtonIndex.ToString()),
        InputEventJoypadMotion a => $"Achse {a.Axis} {(a.AxisValue < 0 ? "-" : "+")}",
        _ => "",
    });

    private static string Tastenname(InputEventKey k)
    {
        var code = k.Keycode != Key.None ? k.Keycode : k.PhysicalKeycode;
        return code switch
        {
            Key.Space => "Leertaste", Key.Escape => "Esc", Key.Shift => "Umschalt", Key.Ctrl => "Strg", Key.Enter => "Enter", Key.Backspace => "Rück",
            Key.Left => "←", Key.Right => "→", Key.Up => "↑", Key.Down => "↓", Key.Delete => "Entf", _ => OS.GetKeycodeString(code),
        };
    }

    public static void Aufraeumen()
    {
        foreach (var (aktion, ereignis) in NeueEreignisse)
        {
            if (InputMap.HasAction(aktion))
            {
                InputMap.ActionEraseEvent(aktion, ereignis);
            }
        }
        foreach (var aktion in NeueAktionen)
        {
            if (InputMap.HasAction(aktion))
            {
                InputMap.EraseAction(aktion);
            }
        }
        foreach (var (aktion, ereignis) in Beiseite)
        {
            if (InputMap.HasAction(aktion))
            {
                InputMap.ActionAddEvent(aktion, ereignis);
            }
        }
        _fingerNamen = new Dictionary<string, string>();
        _controllerZielt = RechterStick;
        TouchSticks = false;
        Beiseite.Clear();
        NeueEreignisse.Clear();
        NeueAktionen.Clear();
        Geist.Clear();
        Finger.Clear();
    }

    /// <summary>
    /// Weisung ARK-80 (Nico 26.12.: ausgeschalteter, aber angemeldeter Xbox Elite 2 dreht den Mech, schiebt alles nach rechts, Taste A wirkt nicht):
    /// Windows meldet so ein Geraet weiter, mit einer stehenden Achse. Godot haelt dann die Aktion dieser Achse gedrueckt, bis ein neuer Wert kommt.
    /// Darum zaehlt eine Achse erst, wenn sie wirklich benutzt wurde: einmal in der Totzone gesehen (Ruhe wie ein echter Stick) oder um mehr als
    /// <see cref="AchseLebt"/> bewegt. Bis dahin werden ihre Aktionen sofort wieder losgelassen; Tastatur und Maus ueberstimmt sie nie.
    /// Gelesen werden nur echte Gamepads (<see cref="ArkadeBelegung.EchtesGamepad"/>).
    /// </summary>
    public const float AchseLebt = 0.25f;

    private static readonly Dictionary<(int Geraet, JoyAxis Achse), (float Zuletzt, bool Frei)> Achsen = [];

    /// <summary>Probe: so tun, als waere ein echtes Gamepad angeschlossen (ohne Geraet kennt Godot keins).</summary>
    public static Func<int, bool>? EchtesGamepadFuerProbe;

    /// <summary>Probe: so tun, als liefe das Spiel auf Android (true) oder nicht (false).</summary>
    public static bool? AndroidFuerProbe;

    /// <summary>Gegenprobe der Geisterprobe: die alte Fassung, jede Achse zaehlt sofort.</summary>
    public static bool OhneAchsenwache;

    /// <summary>Ein Geraet kam oder ging: seine Achsen muessen sich neu als benutzt zeigen.</summary>
    public static void GeraetGewechselt(int geraet)
    {
        foreach (var k in Achsen.Keys.Where(k => k.Geraet == geraet).ToList())
        {
            Achsen.Remove(k);
        }
    }

    /// <summary>
    /// Stand vor dem Spiel: eine Achse, die schon beim Start ausserhalb der Ruhe steht (das Ereignis kam vor dem Spiel), wird genauso behandelt.
    /// </summary>
    public static void AchsenPruefen()
    {
        foreach (var d in Input.GetConnectedJoypads())
        {
            for (var a = JoyAxis.LeftX; a < JoyAxis.Max; a++)
            {
                var wert = Input.GetJoyAxis(d, a);
                if (!Achsen.ContainsKey((d, a)) && Math.Abs(wert) > ArkadeBelegung.Totzone)
                {
                    AchseGesehen(new InputEventJoypadMotion { Device = d, Axis = a, AxisValue = wert });
                }
            }
        }
    }

    /// <summary>
    /// Jede Achsen-Bewegung kommt hier durch (aus <see cref="ArkadeGeraet"/>). Gibt zurueck, ob sie zaehlt; wenn nicht, sind ihre Aktionen danach losgelassen.
    /// </summary>
    public static bool AchseGesehen(InputEventJoypadMotion j)
    {
        if (OhneAchsenwache)
        {
            return true;
        }
        var echt = ArkadeBelegung.EchtesGamepad(EchtesGamepadFuerProbe?.Invoke(j.Device) ?? Input.IsJoyKnown(j.Device), AndroidFuerProbe ?? OS.HasFeature("android"));
        var k = (j.Device, j.Axis);
        var frei = Achsen.TryGetValue(k, out var alt) && alt.Frei;
        // in der Ruhe gesehen oder deutlich bewegt: eine echte Hand (eine stehende Achse meldet immer denselben Wert ausserhalb der Ruhe)
        frei |= echt && (Math.Abs(j.AxisValue) <= ArkadeBelegung.Totzone || (Achsen.ContainsKey(k) && Math.Abs(j.AxisValue - alt.Zuletzt) > AchseLebt));
        Achsen[k] = (j.AxisValue, frei);
        if (!frei)
        {
            foreach (var aktion in InputMap.GetActions().Select(a => a.ToString()))
            {
                if (InputMap.ActionGetEvents(aktion).OfType<InputEventJoypadMotion>().Any(e => e.Axis == j.Axis && (e.Device == -1 || e.Device == j.Device)))
                {
                    Geist.Add(aktion);
                }
            }
            GeistLoslassen();
        }
        return frei;
    }

    /// <summary>Aktionen, die eine stehende Achse gedrueckt hat, waehrend etwas Echtes sie haelt (z. B. Schießen auf Maus und Abzug).</summary>
    private static readonly HashSet<string> Geist = [];

    /// <summary>Aktionen, die gerade ein Finger auf dem Bildschirm haelt; Godot kennt dazu keine Taste.</summary>
    private static readonly HashSet<string> Finger = [];

    public static void FingerDrueckt(string aktion)
    {
        Finger.Add(aktion);
        Input.ActionPress(aktion);
    }

    public static void FingerLaesst(string aktion)
    {
        Finger.Remove(aktion);
        Input.ActionRelease(aktion);
    }

    /// <summary>
    /// Laesst Aktionen los, die nur noch eine stehende Achse haelt. Solange Taste, Maus, Knopf, Finger oder ein benutzter Stick dieselbe Aktion haelt,
    /// bleibt sie gedrueckt; <see cref="ArkadeGeraet"/> ruft das bei jeder Eingabe auf, damit sie mit dem Loslassen auch wirklich endet
    /// (Godot hielte sie sonst wegen der stehenden Achse fest).
    /// </summary>
    public static void GeistLoslassen()
    {
        if (Geist.Count == 0)
        {
            return;
        }
        foreach (var aktion in Geist.Where(a => !Finger.Contains(a) && !(InputMap.HasAction(a) && InputMap.ActionGetEvents(a).Any(Gehalten))).ToList())
        {
            Geist.Remove(aktion);
            if (InputMap.HasAction(aktion))
            {
                Input.ActionRelease(aktion);
            }
        }
    }

    private static bool Gehalten(InputEvent e) => e switch
    {
        InputEventKey { PhysicalKeycode: not Key.None } k => Input.IsPhysicalKeyPressed(k.PhysicalKeycode),
        InputEventKey k => Input.IsKeyPressed(k.Keycode),
        InputEventMouseButton m => Input.IsMouseButtonPressed(m.ButtonIndex),
        InputEventJoypadButton b => Input.GetConnectedJoypads().Any(d => (b.Device == -1 || b.Device == d) && Input.IsJoyButtonPressed(d, b.ButtonIndex)),
        InputEventJoypadMotion m => Achsen.Any(a => a.Value.Frei && a.Key.Achse == m.Axis && (m.Device == -1 || m.Device == a.Key.Geraet) && a.Value.Zuletzt * Math.Sign(m.AxisValue) > ArkadeBelegung.Totzone),
        _ => false,
    };

    /// <summary>Laufrichtung: x nach rechts, y nach oben (je -1 bis 1), aus Tasten, Bildschirmknoepfen und Stick.</summary>
    public static Vector2 Richtung()
    {
        var x = Achse(ArkadeBelegung.Links, ArkadeBelegung.Rechts) + Achse(ArkadeBelegung.StickLinks, ArkadeBelegung.StickRechts);
        var y = Achse(ArkadeBelegung.Runter, ArkadeBelegung.Hoch) + Achse(ArkadeBelegung.StickRunter, ArkadeBelegung.StickHoch);
        return new(Mathf.Clamp(x, -1, 1), Mathf.Clamp(y, -1, 1));
    }

    /// <summary>Zielrichtung: x nach rechts, y nach oben, Laenge 0 bis 1, aus Pfeiltasten, rechtem Stick und rechtem Stick auf dem Bildschirm.</summary>
    public static Vector2 Ziel()
    {
        var (x, y) = ArkadeBelegung.StickOhneTotzone(Roh(ArkadeBelegung.ZielLinks, ArkadeBelegung.ZielRechts), Roh(ArkadeBelegung.ZielRunter, ArkadeBelegung.ZielHoch));
        return new(x, y);
    }

    /// <summary>
    /// Frei zielen wie mit der Maus (Weisung ARK-86): Richtung des rechten Sticks rundum, Laenge 1; null, solange er ruht. Gegenstueck zu
    /// <see cref="MausRichtung"/>, der Stick geht vor.
    /// </summary>
    public static Vector2? ZielRichtung() => Ziel() is var z && z.Length() >= ArkadeBelegung.ZieltAb ? z.Normalized() : null;

    private static float Achse(string minus, string plus) => ArkadeBelegung.OhneTotzone(Roh(minus, plus));

    private static float Roh(string minus, string plus) => Input.GetActionRawStrength(plus) - Input.GetActionRawStrength(minus);

    private static bool Aktion(string id, float totzone = 0.5f)
    {
        if (InputMap.HasAction(id))
        {
            return false;
        }
        InputMap.AddAction(id, totzone);
        NeueAktionen.Add(id);
        return true;
    }

    private static void KnopfDazu(string id, string knopf)
    {
        if (ArkadeBelegung.Knopfnummer(knopf) is { } nr)
        {
            Ereignis(id, new InputEventJoypadButton { ButtonIndex = (JoyButton)nr, Device = -1 });
        }
        else if (ArkadeBelegung.Abzug(knopf) is { } achse)
        {
            Ereignis(id, new InputEventJoypadMotion { Axis = (JoyAxis)achse, AxisValue = 1, Device = -1 });
        }
    }

    private static void Ereignis(string id, InputEvent e)
    {
        if (!InputMap.ActionHasEvent(id, e))
        {
            InputMap.ActionAddEvent(id, e);
            NeueEreignisse.Add((id, e));
        }
    }
}

/// <summary>Bild eines Bedienelements auf einem Schild.</summary>
public enum ArkadeZeichenForm { Taste, Knopf, Wort, MausLinks, MausRechts, MausRad, MausZeigen }

/// <summary>Ein Bedienelement: Form fuer das Bild, Text fuer Tafeln ohne Bild.</summary>
public readonly record struct ArkadeZeichen(ArkadeZeichenForm Form, string Text);
