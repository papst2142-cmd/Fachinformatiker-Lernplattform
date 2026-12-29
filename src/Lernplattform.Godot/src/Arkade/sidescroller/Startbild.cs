using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Startbild (Weisung ARK-112): liegt vom ersten Bild des Spiels an ueber allem, solange die Schilder gemalt werden und die Welt zum ersten Mal
/// gezeichnet wird. Beim allerersten Start baut der Grafiktreiber in dieser Zeit seine Programme fuer jeden Stoff (auf Software-Grafik viele Sekunden);
/// die Welt wird dabei Stueck fuer Stueck hinter diesem Bild aufgedeckt, der Balken zeigt, wie weit. Feste Groessen (ARK-59): nur der Balken waechst.
/// </summary>
public sealed partial class Startbild : CanvasLayer
{
    private static readonly Color Hell = Color.FromHtml("#2fe0fa");
    private readonly ColorRect _voll;
    private readonly Control _balken;

    public Startbild(string titel, string untertitel, string vorbereiten)
    {
        // ueber der Anzeige (Ebene 1) und den Bildschirmknoepfen
        Layer = 100;
        var grund = new ColorRect { Color = Color.FromHtml("#021c27"), MouseFilter = Control.MouseFilterEnum.Stop };
        AddChild(grund);
        grund.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var mitte = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        grund.AddChild(mitte);
        mitte.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var spalte = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        spalte.AddThemeConstantOverride("separation", 18);
        mitte.AddChild(spalte);
        spalte.AddChild(Zeile(titel, 64, Hell));
        spalte.AddChild(Zeile(untertitel, 24, Colors.White));
        spalte.AddChild(new Control { CustomMinimumSize = new Vector2(0, 40) });
        spalte.AddChild(Zeile(vorbereiten, 22, Color.FromHtml("#bff6ff")));
        _balken = new Panel { CustomMinimumSize = new Vector2(420, 12), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        _balken.AddThemeStyleboxOverride("panel", ArkadeFesthalten.Halten(new StyleBoxFlat { BgColor = Color.FromHtml("#0b3a4a") }));
        spalte.AddChild(_balken);
        _voll = new ColorRect { Color = Hell, Size = new Vector2(0, 12) };
        _balken.AddChild(_voll);
    }

    /// <summary>Wie viel der Welt schon einmal gezeichnet wurde (0 bis 1).</summary>
    public void Fortschritt(float anteil) => _voll.Size = new Vector2(420 * Mathf.Clamp(anteil, 0, 1), 12);

    private static Label Zeile(string text, int gross, Color farbe)
    {
        var l = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
        l.AddThemeFontSizeOverride("font_size", gross);
        l.AddThemeColorOverride("font_color", farbe);
        return l;
    }
}
