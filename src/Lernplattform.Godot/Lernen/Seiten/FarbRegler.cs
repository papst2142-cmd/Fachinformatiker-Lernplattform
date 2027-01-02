using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// U4 (EE-W33): Regler der eigenen Farben wie Views/FarbRegler der App: farbige Spur (eine Stuetzfarbe je ganzzahligem Wert,
/// <see cref="Reglerspur.Stuetzfarben"/>), 10 hoch, ganz abgerundet, 1 Rand field_border, 9 vom linken und rechten Rand; Knopf Radius 9
/// mit Ring 2,5 (hell oder dunkel nach <see cref="Reglerspur.Knopf"/>). Ziehen und Klicken setzen den Wert; Pfeile +-1,
/// Umschalt+Pfeil links/rechts und Bild auf/ab +-10, der Farbton laeuft im Kreis (<see cref="Reglerspur.Schritt"/>).
/// Godot zeichnet die Spur als Bild (ImageTexture), neu nur bei Aenderung der Werte oder der Breite.
/// </summary>
internal sealed partial class FarbRegler : Control
{
    public const float SpurHoehe = 10, KnopfRadius = 9;

    private readonly ReglerKanal _kanal;
    private readonly Palette _p;
    private double?[] _werte = [null, null, null];
    private ImageTexture? _spur;
    private int _spurBreite;
    private bool _ziehen;
    private int _wert;

    public FarbRegler(Palette p, ReglerKanal kanal)
    {
        (_p, _kanal) = (p, kanal);
        CustomMinimumSize = new Vector2(160, 48);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        FocusMode = FocusModeEnum.All;
        FingerWischen.Halten(this);   // EE-W52: Regler, der Finger zieht den Wert (nicht die Seite)
        MouseDefaultCursorShape = CursorShape.PointingHand;
        Resized += () => QueueRedraw();
    }

    /// <summary>Nur nach Benutzer-Eingabe (Ziehen, Klicken, Tasten).</summary>
    public event Action<int>? Geaendert;

    public int Wert
    {
        get => _wert;
        set
        {
            _wert = Math.Clamp(value, _kanal.Min, _kanal.Max);
            QueueRedraw();
        }
    }

    /// <summary>Spur und Knopf auf die Reglerwerte der Gruppe bringen (nur bei Aenderung).</summary>
    public void Zeichne(double?[] werte)
    {
        if (_werte.SequenceEqual(werte) && _spur is not null)
        {
            return;
        }
        _werte = [.. werte];
        _spur = null;
        QueueRedraw();
    }

    private float Links => KnopfRadius;

    private float Breite => Math.Max(1, Size.X - 2 * KnopfRadius);

    public override void _Draw()
    {
        var breite = (int)Math.Round(Breite);
        if (_spur is null || _spurBreite != breite)
        {
            _spur = SpurBild(breite);
            _spurBreite = breite;
        }
        var oben = (Size.Y - SpurHoehe) / 2;
        DrawTextureRect(_spur, new Rect2(Links, oben, breite, SpurHoehe), false);
        var rand = LernThema.Kasten(Colors.Transparent, AppStil.F(_p, "field_border"), 1, (int)(SpurHoehe / 2), 0);
        rand.AntiAliasing = true;
        DrawStyleBox(rand, new Rect2(Links, oben, breite, SpurHoehe));
        var (fuellung, ring) = Reglerspur.Knopf(_werte, _kanal.Id);
        var stelle = (_wert - _kanal.Min) / (double)(_kanal.Max - _kanal.Min);
        var mitte = new Vector2(Links + (float)(stelle * Breite), Size.Y / 2);
        DrawCircle(mitte, KnopfRadius, Color.FromHtml(ring), true, -1, true);
        DrawCircle(mitte, KnopfRadius - 2.5f, Color.FromHtml(fuellung), true, -1, true);
        if (HasFocus())
        {
            DrawArc(mitte, KnopfRadius + 2, 0, Mathf.Tau, 32, AppStil.F(_p, "text"), 1, true);
        }
    }

    /// <summary>Verlauf ueber alle Stuetzfarben (linear zwischen ihnen) mit runden Enden (Deckkraft am Rand).</summary>
    private ImageTexture SpurBild(int breite)
    {
        var skala = Math.Max(1f, LernSymbol.Skala);
        var w = Math.Max(2, (int)Math.Round(breite * skala));
        var h = Math.Max(2, (int)Math.Round(SpurHoehe * skala));
        var farben = Reglerspur.Stuetzfarben(_werte, _kanal.Id).Select(f => Color.FromHtml(f)).ToArray();
        var bild = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var r = h / 2f;
        for (var x = 0; x < w; x++)
        {
            var t = (x + 0.5f) / w * (farben.Length - 1);
            var i = Math.Min((int)t, farben.Length - 2);
            var farbe = farben[i].Lerp(farben[i + 1], t - i);
            for (var y = 0; y < h; y++)
            {
                // runde Enden: Abstand zum Mittelpunkt des naechsten Endkreises
                var cx = Math.Clamp(x + 0.5f, r, w - r);
                var d = new Vector2(x + 0.5f - cx, y + 0.5f - r).Length();
                var deck = Math.Clamp(r - d + 0.5f, 0, 1);
                bild.SetPixel(x, y, new Color(farbe, deck));
            }
        }
        return ImageTexture.CreateFromImage(bild);
    }

    public override void _GuiInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } m:
                _ziehen = m.Pressed;
                if (m.Pressed)
                {
                    GrabFocus();
                    Setzen(m.Position.X);
                }
                AcceptEvent();
                break;
            case InputEventMouseMotion bewegung when _ziehen:
                Setzen(bewegung.Position.X);
                AcceptEvent();
                break;
            case InputEventKey { Pressed: true } taste:
                var umschalt = taste.ShiftPressed;
                int? schritt = taste.Keycode switch
                {
                    Key.Left or Key.Down => umschalt && taste.Keycode == Key.Left ? -10 : -1,
                    Key.Right or Key.Up => umschalt && taste.Keycode == Key.Right ? 10 : 1,
                    Key.Pageup => 10,
                    Key.Pagedown => -10,
                    _ => null,
                };
                if (schritt is { } s)
                {
                    Melden(Reglerspur.Schritt(_kanal, _wert, s));
                    AcceptEvent();
                }
                break;
            // A 1.69.1 (EE-W62k): Steuerkreuz/Stick links/rechts +-1 wie die Pfeiltasten (Fund Funktionsprobe Controller: der Regler war
            // erreichbar, aber mit dem Controller nicht zu verstellen); hoch/runter fuehrt den Fokus weiter
            case InputEventJoypadButton or InputEventJoypadMotion when e.IsActionPressed("ui_left", true) || e.IsActionPressed("ui_right", true):
                Melden(Reglerspur.Schritt(_kanal, _wert, e.IsActionPressed("ui_right", true) ? 1 : -1));
                AcceptEvent();
                break;
        }
    }

    private void Setzen(float x)
    {
        var stelle = Math.Clamp((x - Links) / Breite, 0, 1);
        Melden((int)Math.Round(_kanal.Min + stelle * (_kanal.Max - _kanal.Min)));
    }

    private void Melden(int wert)
    {
        if (wert == _wert)
        {
            return;
        }
        Wert = wert;
        Geaendert?.Invoke(_wert);
    }
}
