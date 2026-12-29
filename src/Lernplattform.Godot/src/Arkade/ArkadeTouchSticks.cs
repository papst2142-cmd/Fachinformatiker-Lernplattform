using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Sticks auf dem Bildschirm fuer alle Arkade-Spiele (Weisung ARK-86a, Nico 27.12.2026: jedes Spiel muss am Tablet spielbar sein): links bewegen,
/// rechts frei in alle Richtungen zielen, beide zugleich. Es sind Godots eigene <see cref="VirtualJoystick"/>; sie loesen dieselben Aktionen aus wie der
/// Controller, darum lesen Spiele beides mit <see cref="ArkadeEingabe.Richtung"/>, <see cref="ArkadeEingabe.Ziel"/> und <see cref="ArkadeEingabe.ZielRichtung"/>.
/// Das Spiel haengt sie unter seine Knoepfe und Tafeln (vor diesen hinzufuegen), setzt bei jeder Bildgroesse <see cref="Legen"/> und je Bild
/// <see cref="An"/>. Zu sehen sind sie nur, solange mit dem Finger gespielt wird. Knoepfe des Spiels, die ueber einem Stick liegen, nehmen den Finger in
/// <c>_Input</c> und erklaeren ihn mit <c>SetInputAsHandled</c> fuer erledigt, dann bewegt er keinen Stick.
/// </summary>
public sealed partial class ArkadeTouchSticks : Control
{
    private readonly ArkadeGeraet _geraet = null!;
    private readonly VirtualJoystick _links = null!;
    private readonly VirtualJoystick? _rechts;
    private readonly HashSet<VirtualJoystick> _gefasst = [];
    private bool _an;

    public ArkadeTouchSticks()
    {
    }

    /// <param name="zielt">Mit rechtem Stick; ohne ihn fuer Spiele, in denen man nicht zielt.</param>
    public ArkadeTouchSticks(ArkadeGeraet geraet, bool zielt = true)
    {
        _geraet = geraet;
        Name = "Sticks";
        MouseFilter = MouseFilterEnum.Ignore;
        ProcessMode = ProcessModeEnum.Always;
        SetAnchorsPreset(LayoutPreset.FullRect);
        Visible = false;
        AddChild(_links = Stick(ArkadeBelegung.StickLinks, ArkadeBelegung.StickRechts, ArkadeBelegung.StickHoch, ArkadeBelegung.StickRunter));
        if (zielt)
        {
            AddChild(_rechts = Stick(ArkadeBelegung.ZielLinks, ArkadeBelegung.ZielRechts, ArkadeBelegung.ZielHoch, ArkadeBelegung.ZielRunter));
        }
        ArkadeEingabe.TouchSticks = true;
    }

    /// <summary>Darf gerade gesteuert werden (keine Tafel offen)? Beim Ausschalten sind beide Sticks sofort los.</summary>
    public bool An
    {
        get => _an;
        set
        {
            _an = value;
            Zeigen();
        }
    }

    /// <summary>
    /// Solange der rechte Stick deutlich gezogen ist, gilt zusaetzlich diese Aufgabe als gedrueckt (z. B. <c>ArkadeBelegung.Schiessen</c>): auf dem
    /// Bildschirm fehlt der Finger fuer den Abzug. Leer = nur zielen.
    /// </summary>
    public string ZiehenLoestAus { get; init; } = "";

    private bool _gezogen;

    /// <summary>Gibt es gerade etwas zu zielen (z. B. eine Waffe)? Sonst ist der rechte Stick weg.</summary>
    public bool Zielt
    {
        get => _rechts?.Visible ?? false;
        set
        {
            if (_rechts is not null && _rechts.Visible != value)
            {
                _rechts.Visible = value;
                Los(_rechts);
            }
        }
    }

    /// <summary>Wo der Stick in Ruhe steht, in Bildpunkten (fuer Proben).</summary>
    public Vector2 Mitte(bool rechts) => (rechts ? _rechts ?? _links : _links) is var s ? s.Position + (s.Size * s.InitialOffsetRatio) : default;

    /// <summary>
    /// Flaechen, in denen ein Daumen den Stick fasst (er springt unter ihn), und wo er in Ruhe steht, in Bildpunkten; <paramref name="gross"/> = Durchmesser.
    /// </summary>
    public void Legen(Rect2 links, Vector2 linksMitte, Rect2 rechts, Vector2 rechtsMitte, float gross)
    {
        Setzen(_links, links, linksMitte, gross);
        if (_rechts is not null)
        {
            Setzen(_rechts, rechts, rechtsMitte, gross);
        }
    }

    public override void _Process(double delta)
    {
        Zeigen();
        Ziehen(Visible && Zielt && ArkadeEingabe.Ziel().Length() > ArkadeBelegung.GezogenAb);
    }

    public override void _ExitTree() => Ziehen(false);

    private void Ziehen(bool an)
    {
        if (ZiehenLoestAus.Length == 0 || an == _gezogen)
        {
            return;
        }
        _gezogen = an;
        if (an)
        {
            ArkadeEingabe.FingerDrueckt(ZiehenLoestAus);
        }
        else if (InputMap.HasAction(ZiehenLoestAus))
        {
            ArkadeEingabe.FingerLaesst(ZiehenLoestAus);
        }
    }

    private void Zeigen()
    {
        var an = _an && _geraet.Jetzt == ArkadeGeraet.Art.Finger;
        if (an == Visible)
        {
            return;
        }
        Visible = an;
        if (!an)
        {
            Los(_links);
            if (_rechts is not null)
            {
                Los(_rechts);
            }
            Ziehen(false);
        }
    }

    /// <summary>
    /// Ein versteckter Stick bekommt das Loslassen des Fingers nicht mehr mit und hielte seine Richtung fest. Godot setzt ihn nur zurueck, wenn sich
    /// seine Groesse aendert. Nur ein wirklich gefasster Stick wird losgelassen: seine Aktionen sind dieselben wie die des Controllers, sonst liesse der
    /// Wechsel vom Finger zum Controller dessen gerade ausgelenkten Stick los, und er wirkte erst bei der naechsten Bewegung wieder.
    /// </summary>
    private void Los(VirtualJoystick s)
    {
        if (!_gefasst.Remove(s))
        {
            return;
        }
        var gross = s.JoystickSize;
        s.JoystickSize = gross + 1;
        s.JoystickSize = gross;
    }

    private void Setzen(VirtualJoystick s, Rect2 flaeche, Vector2 mitte, float gross)
    {
        var ruhe = (mitte - flaeche.Position) / flaeche.Size;
        // jede Aenderung setzt den Stick zurueck: nur, wenn sich wirklich etwas geaendert hat
        if (s.GetRect() == flaeche && s.InitialOffsetRatio == ruhe && s.JoystickSize == gross)
        {
            return;
        }
        s.InitialOffsetRatio = ruhe;
        (s.Position, s.Size) = (flaeche.Position, flaeche.Size);
        (s.JoystickSize, s.TipSize) = (gross, gross * 0.45f);
        Los(s);
        foreach (var (name, stil) in Bilder(gross))
        {
            s.AddThemeStyleboxOverride(name, stil);
        }
    }

    private float _bilderGross;
    private readonly Dictionary<string, StyleBoxTexture> _bilder = [];

    /// <summary>
    /// Kreis und Griff beider Sticks, in Ruhe und gefasst, liegen als Punktbilder in EINER Textur, genau in der Groesse, in der sie zu sehen sind. Godot malt
    /// beide Sticks dann mit einem Zeichenaufruf; vier <c>StyleBoxFlat</c> waren vier (Weisung ARK-110).
    /// </summary>
    private Dictionary<string, StyleBoxTexture> Bilder(float gross)
    {
        if (_bilderGross == gross)
        {
            return _bilder;
        }
        _bilderGross = gross;
        _bilder.Clear();
        (string Name, Color Farbe, Color Rand, float Breit)[] teile =
        [
            ("normal_joystick", new(0.08f, 0.1f, 0.16f, 0.4f), new(1, 1, 1, 0.6f), gross),
            ("pressed_joystick", new(0.08f, 0.1f, 0.16f, 0.55f), new("2fd6c8"), gross),
            ("normal_tip", new(1, 1, 1, 0.45f), new(1, 1, 1, 0.8f), gross * 0.45f),
            ("pressed_tip", new Color("2fd6c8") with { A = 0.75f }, new(1, 1, 1, 0.9f), gross * 0.45f),
        ];
        var strich = Math.Max(1, (int)(gross * 0.016f));
        // rundum Luft, damit die weiche Kante ganz im Bild liegt und kein Nachbar hineinragt
        const int Luft = 3;
        var kachel = (int)MathF.Ceiling(gross) + (2 * Luft);
        var (weit, hoch) = (kachel * 2, kachel * 2);
        var daten = new byte[weit * hoch * 4];
        for (var nr = 0; nr < teile.Length; nr++)
        {
            var (name, farbe, rand, breit) = teile[nr];
            var (x0, y0) = (nr % 2 * kachel, nr / 2 * kachel);
            var (mitte, r) = (kachel / 2f, breit / 2);
            for (var y = 0; y < kachel; y++)
            {
                for (var x = 0; x < kachel; x++)
                {
                    var d = new Vector2(x + 0.5f - mitte, y + 0.5f - mitte).Length();
                    var c = farbe.Lerp(rand, Math.Clamp(d - (r - strich) + 0.5f, 0, 1));
                    c.A *= Math.Clamp(r - d + 0.5f, 0, 1);
                    var i = (((y0 + y) * weit) + x0 + x) * 4;
                    (daten[i], daten[i + 1], daten[i + 2], daten[i + 3]) = ((byte)c.R8, (byte)c.G8, (byte)c.B8, (byte)c.A8);
                }
            }
        }
        var bild = ArkadeFesthalten.Halten(ImageTexture.CreateFromImage(ArkadeFesthalten.Halten(Image.CreateFromData(weit, hoch, false, Image.Format.Rgba8, daten))));
        for (var nr = 0; nr < teile.Length; nr++)
        {
            var halb = (teile[nr].Breit / 2) + 1;
            var stil = ArkadeFesthalten.Halten(new StyleBoxTexture { Texture = bild, RegionRect = new((nr % 2 * kachel) + (kachel / 2f) - halb, (nr / 2 * kachel) + (kachel / 2f) - halb, 2 * halb, 2 * halb) });
            stil.SetExpandMarginAll(1);
            _bilder[teile[nr].Name] = stil;
        }
        return _bilder;
    }

    private VirtualJoystick Stick(string links, string rechts, string hoch, string runter)
    {
        var s = new VirtualJoystick
        {
            JoystickMode = VirtualJoystick.JoystickModeEnum.Dynamic,
            // die Totzone rechnet ArkadeEingabe, fuer Controller und Bildschirm gleich
            DeadzoneRatio = 0,
            ActionLeft = links,
            ActionRight = rechts,
            ActionUp = hoch,
            ActionDown = runter,
        };
        s.Pressed += () => _gefasst.Add(s);
        s.Released += _ => _gefasst.Remove(s);
        return s;
    }
}
