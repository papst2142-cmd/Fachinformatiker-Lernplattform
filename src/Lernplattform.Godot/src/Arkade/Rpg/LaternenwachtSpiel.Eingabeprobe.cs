using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Lernplattform.GodotTeil.Arkade.Rpg;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Angabe <c>--rpg-eingabeprobe</c>: spielt jede Steuerung mit echten Eingabe-Ereignissen durch (Tastatur, Maus, nur Tastatur, Controller,
/// Touch) und prueft an den Regeln, was ankommt. Endet mit Rueckgabewert 0 oder 1.
/// </summary>
public sealed partial class LaternenwachtSpiel
{
    private int _probeFehler;

    private async void Eingabeprobe()
    {
        try
        {
            _anzeige.Gezeigt = [];
            ProbeTasten();
            await ProbeTastaturMaus();
            await ProbeController();
            await ProbeTouch();
            await ProbeFenster();
            await ProbeEinblendungen();
            // Verlassen: der Automat bekommt die Punkte und raeumt das Spiel weg, die Eingabe ist wieder wie vorher
            var baum = GetTree();
            Verlassen();
            for (var i = 0; i < 6; i++) { await baum.ToSignal(baum, SceneTree.SignalName.ProcessFrame); }
            Sagen(!IsInstanceValid(this) && !InputMap.HasAction(GodotTeil.ArkadeBelegung.Schiessen) && Input.MouseMode == Input.MouseModeEnum.Visible, "Verlassen: Spiel weg, Aktionen weg, Mauszeiger wieder da");
            GD.Print($"RPG Eingabeprobe {(_probeFehler == 0 ? "gruen" : "ROT " + _probeFehler)}");
            GodotEnde.Beenden(baum, _probeFehler == 0 ? 0 : 1);
            return;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Sagen(false, "Ausnahme " + e.Message);
        }
        GD.Print($"RPG Eingabeprobe {(_probeFehler == 0 ? "gruen" : "ROT " + _probeFehler)}");
        await _ton.Verstummen();
        GodotEnde.Beenden(GetTree(), _probeFehler == 0 ? 0 : 1);
    }

    private void Sagen(bool gut, string was)
    {
        _probeFehler += gut ? 0 : 1;
        GD.Print($"RPG {(gut ? "ok    " : "FEHLER")} {was}");
    }

    private async Task Bilder(int n)
    {
        for (var i = 0; i < n; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    }

    private static void Senden(InputEvent e)
    {
        ArkadeFesthalten.Senden(e);
        Input.FlushBufferedEvents();
    }

    private static void Taste(Key k, bool an) => Senden(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = an });
    private static void Knopf(JoyButton k, bool an) => Senden(new InputEventJoypadButton { ButtonIndex = k, Pressed = an });
    private static void Achse(JoyAxis a, float wert) => Senden(new InputEventJoypadMotion { Axis = a, AxisValue = wert });
    private static void Finger(int nr, Vector2 ort, bool an) => Senden(new InputEventScreenTouch { Index = nr, Position = ort, Pressed = an });
    private static void Zug(int nr, Vector2 von, Vector2 nach) => Senden(new InputEventScreenDrag { Index = nr, Position = nach, Relative = nach - von });

    /// <summary>Eingabe halten, Weg des Helden messen, loslassen und pruefen, dass er wieder steht.</summary>
    private async Task Gehen(string was, NVec soll, Action an, Action ab)
    {
        var von = _welt.Held.Ort;
        an();
        await Bilder(12);
        var weg = _welt.Held.Ort - von;
        ab();
        await Bilder(3);
        var danach = _welt.Held.Ort;
        await Bilder(6);
        var gut = weg.Length() > 0.8f && NVec.Dot(NVec.Normalize(weg), soll) > 0.97f && NVec.Distance(danach, _welt.Held.Ort) < 0.01f;
        Sagen(gut, $"{was}: Weg {weg.X:0.00} / {weg.Y:0.00} m, danach still {NVec.Distance(danach, _welt.Held.Ort) < 0.01f}");
    }

    /// <summary>Schuss ausloesen und die Flugrichtung des Funkens pruefen.</summary>
    private async Task Schuss(string was, NVec soll, Action an, Action ab, bool schiesst = true)
    {
        // erst die Pause des Funkens abwarten
        await Bilder(24);
        _welt.Funken.Clear();
        an();
        await Bilder(3);
        var f = _welt.Funken.FirstOrDefault();
        ab();
        await Bilder(2);
        var gut = schiesst ? f is not null && NVec.Dot(NVec.Normalize(f.Tempo), NVec.Normalize(soll)) > 0.98f : f is null && NVec.Dot(_welt.Held.Blick, NVec.Normalize(soll)) > 0.98f;
        Sagen(gut, $"{was}: Blick {_welt.Held.Blick.X:0.00} / {_welt.Held.Blick.Y:0.00}, Funke {(f is null ? "keiner" : $"{f.Tempo.X:0.0} / {f.Tempo.Y:0.0}")}");
    }

    /// <summary>Krieger rufen, heilen und ausweichen.</summary>
    private async Task Kraefte(string was, Action<bool> krieger, Action<bool> laterne, Action<bool> ausweichen)
    {
        var vorrat = _welt.Vorrat;
        krieger(true); await Bilder(3); krieger(false); await Bilder(2);
        Sagen(_welt.Krieger == 1 && _welt.Vorrat == vorrat - _zahlen.Krieger.Seelen, $"{was}: Krieger {_welt.Krieger}, Seelen {vorrat} auf {_welt.Vorrat}");
        _welt.Held.Leben = 50;
        _welt.Seelen.Add(new Seele { Nr = 90001, Ort = _welt.Held.Ort });
        await Bilder(20);
        vorrat = _welt.Vorrat;
        laterne(true); await Bilder(3); laterne(false); await Bilder(2);
        Sagen(MathF.Abs(_welt.Held.Leben - 50 - _zahlen.Laterne.Heilt) < 0.01f && _welt.Vorrat == vorrat - _zahlen.Laterne.Seelen, $"{was}: Laterne heilt auf {_welt.Held.Leben:0}, Seelen {vorrat} auf {_welt.Vorrat}");
        var von = _welt.Held.Ort;
        ausweichen(true); await Bilder(3); ausweichen(false); await Bilder(14);
        var weit = NVec.Distance(von, _welt.Held.Ort);
        Sagen(MathF.Abs(weit - _zahlen.Held.AusweichWeg) < 0.25f, $"{was}: Ausweichen {weit:0.00} m");
    }

    private async Task PauseWeiter(string was, Action<bool> pause, Action<bool> weiter)
    {
        pause(true); await Bilder(2); pause(false); await Bilder(2);
        var da = !_laeuft && _tafel.Visible;
        weiter(true); await Bilder(2); weiter(false); await Bilder(3);
        Sagen(da && _laeuft && !_tafel.Visible, $"{was}: Pause {da}, danach weiter {_laeuft}");
    }

    private async Task Frisch()
    {
        Neu();
        // freier Platz nach allen Seiten, keine Daemonen dazwischen
        _welt.OhneWellen = true;
        _welt.Held.Ort = new NVec(12.5f, 5.5f);
        await Bilder(3);
    }

    private Vector2 Bildpunkt(NVec ort) => (_buehne.Kamera.UnprojectPosition(RpgBuehne.Welt(ort, 1.05f)) * _rahmen.StretchShrink) + _rahmen.Position;

    private async Task ProbeTastaturMaus()
    {
        await Frisch();
        await Gehen("Tastatur W", new(0, -1), () => Taste(Key.W, true), () => Taste(Key.W, false));
        await Gehen("Tastatur S und D", NVec.Normalize(new(1, 1)), () => { Taste(Key.S, true); Taste(Key.D, true); }, () => { Taste(Key.S, false); Taste(Key.D, false); });
        foreach (var r in new NVec[] { new(3, 0), new(-2, -2), new(0.5f, 2.5f) })
        {
            // Die Zeigerlage selbst kommt vom Fenster, darum erst den Zeiger setzen, dann das Ereignis
            await Schuss($"Maus nach {r.X} / {r.Y}", r, () =>
            {
                var p = Bildpunkt(_welt.Held.Ort + r);
                Input.WarpMouse(p);
                Senden(new InputEventMouseMotion { Position = p, GlobalPosition = p, Relative = new Vector2(9, 9) });
                Senden(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = p, GlobalPosition = p, ButtonMask = MouseButtonMask.Left });
            }, () => Senden(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false }));
        }
        await Schuss("Nur Tastatur, Pfeil links", new(-1, 0), () => Taste(Key.Left, true), () => Taste(Key.Left, false));
        await Schuss("Nur Tastatur, Pfeile hoch und rechts", new(1, -1), () => { Taste(Key.Up, true); Taste(Key.Right, true); }, () => { Taste(Key.Up, false); Taste(Key.Right, false); });
        await Frisch();
        await Kraefte("Tastatur", an => Taste(Key.Q, an), an => Taste(Key.F, an), an => Taste(Key.Space, an));
        await PauseWeiter("Tastatur Esc", an => Taste(Key.Escape, an), an => Taste(Key.Escape, an));
    }

    private async Task ProbeController()
    {
        await Frisch();
        await Gehen("Controller linker Stick rechts", new(1, 0), () => Achse(JoyAxis.LeftX, 1), () => Achse(JoyAxis.LeftX, 0));
        Sagen(Geraet.Jetzt == ArkadeGeraet.Art.Controller && _tafeln.Count(t => t.Value.Visible) == 1 && _tafeln[Geraet.Jetzt].Visible, "Controller erkannt, Tafel fuer den Controller liegt da");
        await Schuss("Controller rechter Stick zielt nur", new(0, -1), () => Achse(JoyAxis.RightY, -1), () => Achse(JoyAxis.RightY, 0), schiesst: false);
        await Schuss("Controller rechter Stick und RT", new(-1, 0), () => { Achse(JoyAxis.RightX, -1); Achse(JoyAxis.TriggerRight, 1); }, () => { Achse(JoyAxis.RightX, 0); Achse(JoyAxis.TriggerRight, 0); });
        await Frisch();
        await Kraefte("Controller", an => Knopf(JoyButton.RightShoulder, an), an => Knopf(JoyButton.X, an), an => Achse(JoyAxis.TriggerLeft, an ? 1 : 0));
        await PauseWeiter("Controller Start, dann A auf Weiter", an => Knopf(JoyButton.Start, an), an => Knopf(JoyButton.A, an));
    }

    private async Task ProbeTouch()
    {
        await Frisch();
        var g = _anzeige.Size;
        var stick = new Vector2(g.X * 0.12f, g.Y * 0.8f);
        Finger(5, new Vector2(g.X / 2, g.Y * 0.2f), true);
        Finger(5, new Vector2(g.X / 2, g.Y * 0.2f), false);
        await Bilder(3);
        Sagen(Geraet.Jetzt == ArkadeGeraet.Art.Finger && _tafeln.Count(t => t.Value.Visible) == 1 && _tafeln[Geraet.Jetzt].Visible && _anzeige.KnopfMitte(GodotTeil.ArkadeBelegung.Schiessen) is not null, "Touch erkannt, Knoepfe da");
        await Gehen("Touch Stick nach oben", new(0, -1), () => { Finger(0, stick, true); Zug(0, stick, stick + new Vector2(0, -90)); }, () => Finger(0, stick + new Vector2(0, -90), false));
        Vector2 K(string a) => _anzeige.KnopfMitte(a)!.Value;
        var angriff = K(GodotTeil.ArkadeBelegung.Schiessen);
        // Auto-Aim: ein Daemon steht 25 Grad neben der Blickrichtung
        var h = _welt.Held;
        h.Ort = new NVec(12.5f, 8.5f);
        var nah = NVec.Transform(h.Blick, System.Numerics.Matrix3x2.CreateRotation(25 * MathF.PI / 180)) * 4.5f;
        await Schuss("Touch Angriff mit Auto-Aim", nah, () =>
        {
            _welt.Alle.Add(new Wesen { Nr = 90002, Art = WesenArt.Aschling, LebenVoll = 500, Leben = 500, Radius = 0.28f, Ort = h.Ort + nah });
            Finger(1, angriff, true);
        }, () => Finger(1, angriff, false));
        _welt.Alle.RemoveAll(w => w.Nr == 90002);
        await Schuss("Touch Angriff nach links gezogen", new(-1, 0), () => { Finger(1, angriff, true); Zug(1, angriff, angriff + new Vector2(-60, 0)); }, () => Finger(1, angriff + new Vector2(-60, 0), false));
        await Frisch();
        await Kraefte("Touch", an => Finger(2, K(GodotTeil.ArkadeBelegung.Kraft1), an), an => Finger(2, K(GodotTeil.ArkadeBelegung.Laterne), an), an => Finger(2, K(GodotTeil.ArkadeBelegung.Ausweichen), an));
        // zwei Finger zugleich: gehen und schiessen
        await Bilder(30);
        _welt.Funken.Clear();
        await Gehen("Touch gehen und dabei schiessen", new(0, 1), () => { Finger(0, stick, true); Zug(0, stick, stick + new Vector2(0, 90)); Finger(1, angriff, true); }, () => { Sagen(_welt.Funken.Count > 0, "Touch zweiter Finger schiesst"); Finger(0, stick, false); Finger(1, angriff, false); });
        await PauseWeiter("Touch Pausenknopf, dann Weiter", an => Finger(3, K(GodotTeil.ArkadeBelegung.Pause), an), an => Finger(3, _tafel.ErsterKnopf ?? Vector2.Zero, an));
    }

    /// <summary>Jede Taste, jeder Knopf tut je Lage nur eines, gemessen an der echten Belegung; jede Zeile der Tafel nennt etwas.</summary>
    private void ProbeTasten()
    {
        var doppelt = RpgAufgaben.Doppelt(ArkadeEingabe.Womit);
        Sagen(doppelt.Count == 0, "Keine Taste doppelt" + string.Concat(doppelt.Select(d => "; " + d)));
        // Gegenprobe: Q auch aufs Heilen
        var extra = new InputEventKey { Keycode = Key.Q };
        InputMap.ActionAddEvent(GodotTeil.ArkadeBelegung.Laterne, extra);
        doppelt = RpgAufgaben.Doppelt(ArkadeEingabe.Womit);
        InputMap.ActionEraseEvent(GodotTeil.ArkadeBelegung.Laterne, extra);
        Sagen(doppelt.Count == 1, "Gegenprobe doppelte Taste gefunden: " + string.Join("; ", doppelt));
        foreach (var art in Enum.GetValues<ArkadeGeraet.Art>())
        {
            var zeilen = Steuerzeilen(art).Select(z => (z.Text, Zeichen: string.Join(" ", z.Aufgaben.SelectMany(a => ArkadeEingabe.Zeichen(a, art)).Select(z => z.Text).Distinct()))).ToList();
            Sagen(zeilen.All(z => z.Zeichen.Length > 0 || GodotTeil.ArkadeBelegung.NenntTaste(z.Text, ["Start"])), $"Tafel {art}: " + string.Join(", ", zeilen.Select(z => $"{z.Text} = {z.Zeichen}")));
        }
    }

    /// <summary>Kein eingeblendeter Text der ganzen Probe nennt eine Taste oder einen Knopf (Nico 24.12.2026).</summary>
    private async Task ProbeEinblendungen()
    {
        var namen = RpgAufgaben.Lagen[0].Aufgaben.SelectMany(a => new[] { ArkadeGeraet.Art.Tastatur, ArkadeGeraet.Art.Controller }.SelectMany(g => ArkadeEingabe.Zeichen(a.Aufgabe, g))).Select(z => z.Text).Distinct().ToList();
        var gezeigt = _anzeige.Gezeigt!;
        var funde = gezeigt.Where(t => GodotTeil.ArkadeBelegung.NenntTaste(t, namen)).ToList();
        Sagen(gezeigt.Count > 8 && funde.Count == 0, $"Kein eingeblendeter Text nennt eine Taste: {gezeigt.Count} Texte gegen {string.Join(" ", namen)}" + string.Concat(funde.Select(f => "; FUND " + f)));
        _anzeige.Melden("Q: Krieger rufen");
        await Bilder(3);
        funde = [.. gezeigt.Where(t => GodotTeil.ArkadeBelegung.NenntTaste(t, namen))];
        Sagen(funde.Count == 1, "Gegenprobe eingeblendete Taste gefunden: " + string.Join("; ", funde));
    }

    private async Task ProbeFenster()
    {
        await Frisch();
        Taste(Key.D, true);
        Taste(Key.Left, true);
        await Bilder(4);
        GetTree().Root.PropagateNotification((int)NotificationApplicationFocusOut);
        await Bilder(3);
        var pause = !_laeuft;
        Input.ActionRelease(GodotTeil.ArkadeBelegung.Rechts);
        Spielen();
        _welt.Funken.Clear();
        var ort = _welt.Held.Ort;
        await Bilder(45);
        Sagen(pause && _welt.Funken.Count == 0 && NVec.Distance(ort, _welt.Held.Ort) < 0.05f, $"Fenster verloren: Pause {pause}, danach kein haengender Pfeil (Funken {_welt.Funken.Count}, Weg {NVec.Distance(ort, _welt.Held.Ort):0.00})");
        Taste(Key.D, false);
        Taste(Key.Left, false);
    }
}
