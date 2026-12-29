using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Fadenkreuz statt Mauszeiger fuer Spiele, die mit der Maus zielen. Das Spiel haengt es in seine Anzeige und setzt je Bild
/// <see cref="An"/>. Solange es an ist, ist der Zeiger unsichtbar und bleibt im Fenster; danach gilt wieder, was vorher galt.
/// </summary>
public sealed partial class ArkadeFadenkreuz : Control
{
    private Input.MouseModeEnum _vorher;
    private bool _maus;
    private Vector2? _stick;

    public Color Farbe { get; set; } = new("2fe6d6");

    public ArkadeFadenkreuz()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ProcessMode = ProcessModeEnum.Always;
        SetAnchorsPreset(LayoutPreset.FullRect);
        Visible = false;
    }

    public bool An
    {
        get => _maus;
        set
        {
            if (value == _maus)
            {
                return;
            }
            _maus = value;
            Visible = _maus || _stick is not null;
            if (value)
            {
                _vorher = Input.MouseMode;
                Input.MouseMode = Input.MouseModeEnum.ConfinedHidden;
            }
            else
            {
                Input.MouseMode = _vorher;
            }
        }
    }

    /// <summary>Zielt der Controller oder der Stick auf dem Bildschirm: hier im Bild (Bildpunkte) steht das Fadenkreuz; null = es zielt kein Stick. Er geht vor.</summary>
    public Vector2? Stick
    {
        get => _stick;
        set
        {
            _stick = value;
            Visible = _maus || value is not null;
        }
    }

    public override void _ExitTree() => An = false;

    public override void _Process(double delta)
    {
        if (Visible)
        {
            QueueRedraw();
        }
    }

    private readonly ArkadeFlaeche _flaeche = new();

    /// <summary>Ein Zeichenaufruf (Weisung ARK-110; vorher bekam jeder Bogen, jede Linie und jeder Punkt eigene).</summary>
    public override void _Draw()
    {
        var m = Math.Max(0.8f, Math.Min(Size.X / 1280, Size.Y / 720));
        var o = _stick ?? GetLocalMousePosition();
        _flaeche.Anfang();
        // erst dunkel und breiter, dann hell: auf jedem Hintergrund zu sehen
        foreach (var (farbe, breit) in new[] { (new Color(0, 0, 0, 0.7f), 5 * m), (Farbe, 2.2f * m) })
        {
            _flaeche.Ring(o, 13 * m, breit, farbe, 32);
            foreach (var r in new[] { Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right })
            {
                _flaeche.Linie(o + (r * 9 * m), o + (r * 20 * m), breit, farbe);
            }
            _flaeche.Kreis(o, breit * 0.8f, farbe);
        }
        _flaeche.Fertig(this);
    }
}
