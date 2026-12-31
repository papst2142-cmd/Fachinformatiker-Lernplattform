using System;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Runder Knopf auf dem Bildschirm: loest dieselbe Arkade-Aktion aus wie Taste und Controller. Finger ordnet Godot dem Knopf zu, auf dem sie
/// aufsetzen; zieht man den Angriffsknopf, gibt <see cref="Gezogen"/> die Richtung an. Die Maus geht zum Ausprobieren am PC ebenso.
/// </summary>
public sealed partial class RpgKnopf : Control
{
    private readonly string _aktion;
    private readonly Font _schrift;
    private int _finger = -1;
    private Vector2 _start;

    public string Aktion => _aktion;
    public string Text { get; set; } = "";
    public string Zusatz { get; set; } = "";
    public Color Farbe { get; set; } = new(0.80f, 0.70f, 0.47f);

    /// <summary>Matt, wenn die Kraft gerade nicht geht (zu wenig Seelen, Grenze erreicht).</summary>
    public bool Matt { get; set; }
    public bool Zieht { get; init; }

    public event Action<string>? Ausgeloest;
    public event Action<Vector2?>? Gezogen;

    public RpgKnopf(string aktion, Font schrift)
    {
        (_aktion, _schrift) = (aktion, schrift);
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.None;
    }

    public override bool _HasPoint(Vector2 p) => (p - (Size / 2)).Length() <= Size.X * 0.56f;

    public override void _GuiInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventScreenTouch t when t.Pressed && _finger < 0: Runter(t.Index, t.Position); break;
            case InputEventScreenTouch t when !t.Pressed && t.Index == _finger: Hoch(); break;
            case InputEventScreenDrag d when d.Index == _finger: Ziehen(d.Position); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } m when m.Device != (int)InputEvent.DeviceIdEmulation:
                if (m.Pressed && _finger < 0) { Runter(1000, m.Position); } else if (!m.Pressed && _finger == 1000) { Hoch(); }
                break;
            case InputEventMouseMotion m when _finger == 1000 && m.Device != (int)InputEvent.DeviceIdEmulation: Ziehen(m.Position); break;
            default: return;
        }
        AcceptEvent();
    }

    private void Runter(int finger, Vector2 ort)
    {
        (_finger, _start) = (finger, ort);
        Input.ActionPress(_aktion);
        Ausgeloest?.Invoke(_aktion);
        QueueRedraw();
    }

    private void Ziehen(Vector2 ort)
    {
        if (!Zieht) { return; }
        var weg = ort - _start;
        Gezogen?.Invoke(weg.Length() > Size.X * 0.22f ? weg.Normalized() : null);
        QueueRedraw();
    }

    public void Hoch()
    {
        if (_finger < 0) { return; }
        _finger = -1;
        Input.ActionRelease(_aktion);
        if (Zieht) { Gezogen?.Invoke(null); }
        QueueRedraw();
    }

    public override void _Notification(int was)
    {
        // Fenster verloren, Pause oder versteckt: der Finger gilt als weg, sonst haengt die Aktion
        if (was == NotificationApplicationFocusOut || was == NotificationExitTree || (was == NotificationVisibilityChanged && !IsVisibleInTree())) { Hoch(); }
    }

    public override void _Draw()
    {
        var (m, r) = (Size / 2, Size.X / 2);
        var gedrueckt = _finger >= 0;
        var deck = Matt ? 0.45f : 1f;
        DrawCircle(m, r, gedrueckt ? Farbe with { A = 0.42f } : new Color(0.12f, 0.09f, 0.16f, 0.72f * deck), antialiased: true);
        DrawArc(m, r - 2, 0, MathF.Tau, 48, Farbe with { A = deck }, MathF.Max(2, Size.X * 0.025f), true);
        if (Text.Length == 0)
        {
            // Pausenzeichen
            foreach (var x in new[] { -0.13f, 0.04f }) { DrawRect(new Rect2(m + (new Vector2(x, -0.17f) * Size.X), new Vector2(0.09f, 0.34f) * Size.X), new Color(1f, 0.96f, 0.86f)); }
            return;
        }
        var zeilen = (Text + (Zusatz.Length > 0 ? "\n" + Zusatz : "")).Split('\n');
        var g = (int)MathF.Round(Size.X * (zeilen.Length > 1 ? 0.17f : 0.19f));
        var h = _schrift.GetHeight(g);
        var y = m.Y - (h * zeilen.Length / 2f) + _schrift.GetAscent(g);
        foreach (var z in zeilen)
        {
            DrawString(_schrift, new Vector2(0, y), z, HorizontalAlignment.Center, Size.X, g, new Color(1f, 0.96f, 0.86f, deck));
            y += h;
        }
    }
}
