using System.Collections.Generic;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Zeichnet alle Kaesten der offenen Tafel (Schleier, Rahmen, Knoepfe, Tastenkappen, Kaestchen) in einem Netz und legt die Schrift nach Schriftart in
/// Schichten (Weg der Mechs, MX-9c): Godot zeichnete sonst jeden Kasten und jeden Wechsel zwischen Kasten, Bild und Schrift einzeln, 26 bis 123
/// Aufrufe je Tafel. Knoepfe, Auswahl und Anordnung bleiben ganz bei Godots Bedienelementen, sie tragen nur leere Kaesten mit denselben Raendern.
/// </summary>
public sealed partial class WachtTafel
{
    private readonly Dictionary<ulong, WachtKasten> _kaesten = [];
    private readonly HashSet<ulong> _gehoert = [];
    private WachtFlaeche _flaeche = null!;

    /// <summary>Element, das ein Bild unter alle Kaesten nach ihm legt (die Umrissfigur der Tasche).</summary>
    private (ulong Element, string Name) _grundbild;

    /// <summary>Leerer Kasten mit den Innenraendern; wie er aussieht, merkt sich die Tafel und zeichnet ihn selbst.</summary>
    private StyleBoxEmpty Kasten(WachtKasten wie, float innenX, float innenY)
    {
        var s = new StyleBoxEmpty { ContentMarginLeft = G(innenX), ContentMarginRight = G(innenX), ContentMarginTop = G(innenY), ContentMarginBottom = G(innenY) };
        _kaesten[s.GetInstanceId()] = wie;
        return ArkadeFesthalten.Halten(s);
    }

    /// <summary>Einfarbige Flaeche, z. B. der Schleier ueber dem Spiel und der Trennstrich.</summary>
    private Panel Farbflaeche(Color farbe)
    {
        var p = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        p.AddThemeStyleboxOverride("panel", Kasten(new WachtKasten(farbe, default, 0, 0, 0, 0), 0, 0));
        return p;
    }

    public override void _Draw()
    {
        if (_flaeche is null || !Visible) { return; }
        _flaeche.Beginnen(this);
        foreach (var k in GetChildren()) { if (k is Control c) { Sammeln(c, Colors.White); } }
        _flaeche.Schicht();
    }

    private void Sammeln(Control c, Color ton)
    {
        // auch ein verstecktes Element meldet sich, sobald es erscheint
        Zuhoeren(c);
        if (!c.Visible) { return; }
        ton *= c.Modulate;
        (_flaeche.Ton, _flaeche.Lage) = (ton * c.SelfModulate, GetGlobalTransform().AffineInverse() * c.GetGlobalTransform());
        var r = new Rect2(Vector2.Zero, c.Size);
        if (_grundbild.Element == c.GetInstanceId()) { _flaeche.Bild(_zeichen.Stelle(_grundbild.Name, _f), r, Colors.White); }
        switch (c)
        {
            case Button k:
                Zeichnen(k, k.GetDrawMode() switch
                {
                    BaseButton.DrawMode.Pressed => "pressed", BaseButton.DrawMode.Hover => "hover", BaseButton.DrawMode.Disabled => "disabled",
                    BaseButton.DrawMode.HoverPressed => k.HasThemeStyleboxOverride("hover_pressed") ? "hover_pressed" : "pressed", _ => "normal",
                }, r);
                if (k.HasFocus(true)) { Zeichnen(k, "focus", r); }
                break;
            case Label: Zeichnen(c, "normal", r); break;
            case PanelContainer or Panel: Zeichnen(c, "panel", r); break;
        }
        foreach (var k in c.GetChildren()) { if (k is Control u) { Sammeln(u, ton); } }
    }

    private void Zeichnen(Control c, string zustand, Rect2 r)
    {
        if (c.HasThemeStyleboxOverride(zustand) && _kaesten.TryGetValue(c.GetThemeStylebox(zustand).GetInstanceId(), out var k)) { _flaeche.Kasten(k, r); }
    }

    /// <summary>
    /// Einmal je Element: aendert es Aussehen, Groesse oder Lage, zeichnet sich die Tafel neu. Dabei bekommt seine Schrift ihre Schicht: gleiche Schrift
    /// kommt hintereinander und kostet einen Aufruf. Auf die Maus wirkt die Schicht nicht.
    /// </summary>
    private void Zuhoeren(Control c)
    {
        if (!_gehoert.Add(c.GetInstanceId())) { return; }
        c.Draw += QueueRedraw;
        c.ItemRectChanged += QueueRedraw;
        c.VisibilityChanged += QueueRedraw;
        if (c is Container b) { b.SortChildren += QueueRedraw; }
        if (c is Label or Button { Text.Length: > 0 })
        {
            var schrift = c.GetThemeFont("font").GetInstanceId();
            (c.ZAsRelative, c.ZIndex) = (false, schrift == _schrift.Titel.GetInstanceId() ? 1 : schrift == _schrift.Text.GetInstanceId() ? 2 : 3);
        }
    }
}
