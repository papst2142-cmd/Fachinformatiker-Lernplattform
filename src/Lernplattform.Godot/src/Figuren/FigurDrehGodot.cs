using System;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotSpiel.Figuren;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.62.0 (Weisung P12-861 Schritt E2): Vorschau der Spielfigur in Figur-Anlage und Kleiderschrank als 3D-Modell, das sich langsam
/// dreht (eigene kleine Welt in einem SubViewport, Ruhehaltung, Licht wie die Stadt am Tag). Hoehe <c>hoehe</c> Bildpunkte, Breite
/// drei Viertel davon.
/// </summary>
public partial class FigurDrehGodot : SubViewportContainer
{
    private readonly Spielfigur? _figur;
    private readonly bool _pendeln;
    private double _zeit;

    public FigurDrehGodot() { }

    /// <param name="pendeln">A 1.65.0 (P12-937 F2): um die Vorderseite pendeln statt rundum drehen (Kaufhaus).</param>
    public FigurDrehGodot(PyObjekt? aussehen, float hoehe, bool pendeln = false)
    {
        _pendeln = pendeln;
        var breite = MathF.Round(hoehe * 0.75f);
        CustomMinimumSize = new Vector2(breite, hoehe);
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        Stretch = true;
        MouseFilter = MouseFilterEnum.Ignore;
        var vp = new SubViewport
        {
            OwnWorld3D = true,
            TransparentBg = true,
            Size = new Vector2I((int)breite, (int)hoehe),
            RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible,
            Msaa3D = Viewport.Msaa.Msaa4X,
        };
        AddChild(vp);
        _figur = new Spielfigur(aussehen);
        vp.AddChild(_figur.Knoten);
        // Licht wie der Innenraum (Tageslicht, ohne Dunst)
        var tag = Tageslicht.Tag;
        _figur.LichtSetzen("uHell", 0.72f * tag.Hell);
        _figur.LichtSetzen("uTonR", tag.Ton.X);
        _figur.LichtSetzen("uTonG", tag.Ton.Y);
        _figur.LichtSetzen("uTonB", tag.Ton.Z);
        _figur.LichtSetzen("uDunst", 0f);
        var g = _figur.GroesseM;
        var kamera = new Camera3D { Fov = 30f, Near = 0.05f, Far = 20f };
        vp.AddChild(kamera);
        // ganze Figur mit etwas Rand: Abstand so, dass die Hoehe plus 12 % in das Bild passt
        var abstand = g * 1.12f / 2f / MathF.Tan(Mathf.DegToRad(15f));
        kamera.Transform = new Transform3D(Basis.Identity, new Vector3(0f, g * 0.5f, abstand)).LookingAt(new Vector3(0f, g * 0.5f, 0f), Vector3.Up);
        _figur.Takt(0f, Vector3.Zero, Lernplattform.GodotTeil.TafelModell.FigurDreh.Richtung(_pendeln, 0), 1f, 0f, FigurTun.Stehen);
    }

    public override void _Process(double delta)
    {
        if (_figur is null) { return; }
        _zeit += delta;
        _figur.Takt((float)delta, Vector3.Zero, Lernplattform.GodotTeil.TafelModell.FigurDreh.Richtung(_pendeln, _zeit), 1f, 0f, FigurTun.Stehen);
    }
}
