using Godot;
using Stadtbau.Core;
using B = Stadtbau.Bausteine;

namespace Stadtbau.GodotWerkzeug.Flaeche;

/// <summary>
/// Stellt die <see cref="Ansicht"/> in einen eigenen Bildbereich so gross wie ihr Platz im Fenster und gibt ihr Maus, Finger und
/// Tasten, die der Platz bekommt. Sie entsteht beim ersten Oeffnen; ist der Platz nicht im Fenster, zeichnet und rechnet sie nicht.
/// </summary>
internal sealed partial class DreiAnsicht : Node, IDreiAnsicht
{
    private readonly Buehne _buehne;
    private readonly SubViewport _bereich = new()
    {
        OwnWorld3D = true,
        GuiEmbedSubwindows = true,
        RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
        ProcessMode = ProcessModeEnum.Disabled,
    };

    private Ansicht? _ansicht;

    public DreiAnsicht(Buehne buehne)
    {
        _buehne = buehne;
        AddChild(_bereich);
        Platz.Eingabe = () => Weitergeben(_buehne.Ereignis);
        buehne.Nachgemacht = m => _finger && Weitergeben(m);
        Platz.SizeChanged += (_, _) => Groesse();
        Platz.Gezeigt += Sichtbar;
    }

    public B.FremdFlaeche Platz { get; } = new();

    public Action<string>? Meldung { get; set; }

    public void Zeigen(Projekt? projekt, string? ziel)
    {
        if (_ansicht is null)
        {
            _ansicht = GD.Load<PackedScene>("res://Ansicht.tscn").Instantiate<Ansicht>();
            _ansicht.AlsTeil(new Ansicht.Teil(StadtbauApp.Ordner, _buehne.Skala, t => Meldung?.Invoke(t)));
            Groesse();
            _bereich.AddChild(_ansicht);
        }
        _ansicht.Zeigen(projekt, ziel);
    }

    /// <summary>„Zurück“ am Tablet: erst aus Innenraum oder Editor zur Stadt.</summary>
    public bool Zurueck() => _ansicht is { Ruht: false } a && a.InnenOderEntwurfVerlassen();

    private void Groesse()
    {
        var s = _buehne.Skala;
        var g = new Vector2I(Mathf.RoundToInt(Platz.Bounds.Width * s), Mathf.RoundToInt(Platz.Bounds.Height * s));
        if (g.X > 1 && g.Y > 1 && g != _bereich.Size)
        {
            _bereich.Size = g;
        }
    }

    private void Sichtbar(bool da)
    {
        _bereich.RenderTargetUpdateMode = da ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        _bereich.ProcessMode = da ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
        if (da)
        {
            Platz.Bild = _bereich.GetTexture();
            _bereich.NotifyMouseEntered();
        }
        else
        {
            _bereich.NotifyMouseExited();
        }
        if (_ansicht is not null)
        {
            _ansicht.Ruht = !da;
        }
    }

    /// <summary>Der erste Finger liegt auf dem Platz: die Knoepfe der Ansicht brauchen die nachgemachte Maus.</summary>
    private bool _finger;

    private bool Weitergeben(InputEvent? e)
    {
        if (e is null)
        {
            return false;
        }
        _finger = e switch
        {
            InputEventScreenTouch { Index: 0, Pressed: true } => true,
            InputEventMouse { Device: not (int)InputEvent.DeviceIdEmulation } => false,
            _ => _finger,
        };
        var ecke = Platz.TranslatePoint(new B.Point(0, 0), _buehne.Wurzel) ?? default;
        _bereich.PushInput(e.XformedBy(new Transform2D(0, new Vector2((float)-ecke.X, (float)-ecke.Y) * (float)_buehne.Skala)), true);
        return _bereich.IsInputHandled();
    }
}
