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

    public AussenAblauf? Aussen { get; set; }

    public Func<string, InnenAblauf>? Innen { get; set; }

    public void Zeigen(Projekt? projekt, string? ziel) => HoleAnsicht().Zeigen(projekt, ziel);

    private Ansicht HoleAnsicht()
    {
        if (_ansicht is null)
        {
            _ansicht = GD.Load<PackedScene>("res://Ansicht.tscn").Instantiate<Ansicht>();
            _ansicht.AlsTeil(new Ansicht.Teil(StadtbauApp.Ordner, _buehne.Skala, t => Meldung?.Invoke(t),
                Aussen ?? new AussenAblauf(), o => Innen?.Invoke(o) ?? new InnenAblauf()));
            _ansicht.VorschauGeaendert += () => VorschauGeaendert?.Invoke();
            Groesse();
            _bereich.AddChild(_ansicht);
        }
        return _ansicht;
    }

    public void Kamera(DreiKamera schritt) => _ansicht?.KameraSchritt(schritt);

    public void Hinfahren(double x, double y) => _ansicht?.Hinfahren(x, y);

    public (double X, double Y)? Mitte => _ansicht?.Mitte;

    public bool Taste(string taste, bool strg, bool umschalt) => _ansicht?.Taste(taste, strg, umschalt) == true;

    public DreiVorschau Vorschau
    {
        get => _ansicht?.Vorschau ?? new DreiVorschau();
        set
        {
            if (_ansicht is { } a)
            {
                a.Vorschau = value;
                VorschauGeaendert?.Invoke();
            }
        }
    }

    public event Action? VorschauGeaendert;

    public IDreiEntwurf Entwurf => HoleAnsicht();

    public void GrenzenMessen() => _ = _ansicht?.GrenzenMessenAsync();

    /// <summary>„Zurück“ am Tablet: aus dem Editor zur Stadt.</summary>
    public bool Zurueck() => _ansicht is { Ruht: false, EntwurfOffen: true } a && a.InnenOderEntwurfVerlassen();

    /// <summary>Bis die erste Stadt steht, gibt es nichts zu zeigen.</summary>
    public override void _Process(double delta) => Platz.Bildlos = _ansicht is { Steht: false } ? Stadtbau.Core.Texte.Ansicht3DBaut : null;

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
