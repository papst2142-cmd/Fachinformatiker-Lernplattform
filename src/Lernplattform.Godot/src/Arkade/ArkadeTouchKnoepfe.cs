using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>Ein runder Knopf auf dem Bildschirm, in Bildpunkten.</summary>
/// <param name="Aufgabe">Aktion aus <c>ArkadeBelegung</c>, die er gedrueckt haelt, solange ein Finger darauf liegt.</param>
/// <param name="Text">Beschriftung, auch mehrzeilig; „II“ zeichnet das Pause-Zeichen.</param>
/// <param name="Bild">Statt der Beschriftung ein Bild.</param>
/// <param name="An">Leuchtet (z. B. Dauerfeuer an).</param>
/// <param name="AlsEreignis">Fuer Aufgaben, die das Spiel in <c>_Input</c> oder <c>_UnhandledInput</c> auswertet (Pause, Tafeln): ein kurzer Druck als Ereignis.</param>
public readonly record struct ArkadeKnopf(string Aufgabe, string Text, Vector2 Mitte, float R, Texture2D? Bild = null, bool An = false, bool AlsEreignis = false);

/// <summary>
/// Runde Knoepfe auf dem Bildschirm fuer alle Arkade-Spiele (Weisung ARK-86a), neben <see cref="ArkadeTouchSticks"/>. Das Spiel nennt je Bild seine Liste;
/// jeder Finger haelt genau einen Knopf, mehrere zugleich gehen. Ein Finger auf einem Knopf bewegt keinen Stick darunter. Godots <c>TouchScreenButton</c>
/// passt hier nicht: er gaebe den Finger zugleich an den Stick darunter weiter und zeigt nur feste Bilder.
/// </summary>
public sealed partial class ArkadeTouchKnoepfe : Control
{
    private static readonly Color Tuerkis = new("2fd6c8");
    private readonly Func<IEnumerable<ArkadeKnopf>> _liste = () => [];
    private readonly Dictionary<int, string> _finger = [];

    public ArkadeTouchKnoepfe()
    {
    }

    public ArkadeTouchKnoepfe(Func<IEnumerable<ArkadeKnopf>> liste)
    {
        _liste = liste;
        Name = "Knoepfe";
        MouseFilter = MouseFilterEnum.Ignore;
        ProcessMode = ProcessModeEnum.Always;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    /// <summary>Zu sehen und zu druecken; aus, solange eine Tafel offen ist. Beim Ausschalten sind alle Knoepfe los.</summary>
    public bool An
    {
        get => Visible;
        set
        {
            if (!value)
            {
                AllesLos();
            }
            Visible = value;
        }
    }

    /// <summary>Was gerade darauf steht (fuer Proben).</summary>
    public IEnumerable<string> Texte => Visible ? _liste().Where(k => k.Bild is null).SelectMany(k => k.Text.Split('\n')) : [];

    /// <summary>Laesst alle Knoepfe los (Tafel offen, Spiel zu Ende).</summary>
    public void AllesLos()
    {
        foreach (var a in _finger.Values.Distinct())
        {
            ArkadeEingabe.FingerLaesst(a);
        }
        _finger.Clear();
    }

    public override void _ExitTree() => AllesLos();

    public override void _Process(double delta)
    {
        if (Visible)
        {
            QueueRedraw();
        }
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible)
        {
            return;
        }
        switch (e)
        {
            case InputEventScreenTouch { Pressed: true } t when Bei(t.Position) is { } k:
                Los(t.Index);
                if (k.AlsEreignis)
                {
                    foreach (var an in new[] { true, false })
                    {
                        ArkadeFesthalten.Senden(new InputEventAction { Action = k.Aufgabe, Pressed = an });
                    }
                }
                else
                {
                    _finger[t.Index] = k.Aufgabe;
                    ArkadeEingabe.FingerDrueckt(k.Aufgabe);
                }
                // dieser Finger gehoert dem Knopf, nicht dem Stick darunter
                GetViewport().SetInputAsHandled();
                break;
            case InputEventScreenTouch { Pressed: false } t:
                Los(t.Index);
                break;
            case InputEventScreenDrag d when _finger.ContainsKey(d.Index):
                GetViewport().SetInputAsHandled();
                break;
        }
    }

    private ArkadeKnopf? Bei(Vector2 ort) =>
        _liste().Where(k => k.Mitte.DistanceTo(ort) < k.R * 1.25f).OrderBy(k => k.Mitte.DistanceTo(ort) / k.R).Select(k => (ArkadeKnopf?)k).FirstOrDefault();

    private void Los(int finger)
    {
        if (_finger.Remove(finger, out var a) && !_finger.ContainsValue(a))
        {
            ArkadeEingabe.FingerLaesst(a);
        }
    }

    private readonly ArkadeFlaeche _flaeche = new();

    /// <summary>
    /// Alle Kreise, Ringe und Pause-Zeichen sind EIN Zeichenaufruf, alle Beschriftungen zusammen ein zweiter (Weisung ARK-110; vorher war jeder Kreis,
    /// jeder Ring und jede Schriftgroesse ein eigener). Nur ein Knopf mit eigenem Bild kostet je Bild einen mehr.
    /// </summary>
    public override void _Draw()
    {
        var schrift = GetThemeDefaultFont();
        var mass = Math.Min(Size.X / 1280, Size.Y / 720);
        _flaeche.Anfang();
        foreach (var k in _liste())
        {
            var gedrueckt = _finger.ContainsValue(k.Aufgabe);
            var (mitte, r) = (k.Mitte, k.R);
            _flaeche.Kreis(mitte, r, k.An ? Tuerkis with { A = 0.6f } : new(0.08f, 0.1f, 0.16f, gedrueckt ? 0.75f : 0.5f));
            _flaeche.Ring(mitte, r, 3 * mass, k.An || gedrueckt ? Tuerkis : new(1, 1, 1, 0.75f));
            if (k.Bild is not null)
            {
                continue;
            }
            if (k.Text == "II")
            {
                foreach (var s in new[] { -1, 1 })
                {
                    _flaeche.Rechteck(new(mitte + new Vector2((s * r * 0.28f) - (r * 0.12f), -r * 0.4f), new(r * 0.24f, r * 0.8f)), Colors.White);
                }
                continue;
            }
            var zeilen = k.Text.Split('\n');
            var g = (int)Math.Min(24 * mass, r * 0.4f);
            for (var i = 0; i < zeilen.Length; i++)
            {
                _flaeche.Text(schrift, mitte + new Vector2(-r, (g * 0.36f) + ((i - ((zeilen.Length - 1) / 2f)) * g * 1.15f)), zeilen[i], g, Colors.White, HorizontalAlignment.Center, r * 2);
            }
        }
        _flaeche.Fertig(this);
        foreach (var k in _liste())
        {
            if (k.Bild is { } bild)
            {
                DrawTextureRect(bild, new(k.Mitte - (Vector2.One * k.R * 0.62f), Vector2.One * k.R * 1.24f), false);
            }
        }
    }
}
