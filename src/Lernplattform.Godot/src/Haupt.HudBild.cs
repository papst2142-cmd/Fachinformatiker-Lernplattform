using System.Globalization;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.10 (Weisung GU-45bv Punkt 2, Meldungen GU-104/GU-105): ein 2D-Teil der Leiste, das sich selten aendert, zeigt sein Bild mit
/// EINEM Aufruf an die Grafikkarte.
/// </summary>
/// <remarks>
/// Befund GU-104: Godots Darstellung fuer OpenGL (Compatibility) zeichnet jede Linie, jeden Kreis und jede Flaeche eines
/// <c>_Draw</c> als eigenen Aufruf (<c>rasterizer_canvas_gles3.cpp</c>, Befehl Polygon); nur Rechtecke und Bilder fasst sie zusammen.
/// Loesung mit Godots Mitteln: das Teil zeichnet dieselben Linien wie bisher (<c>malen</c>) nur bei einer Aenderung einmal in ein
/// eigenes kleines Bild (<see cref="SubViewport"/>, durchsichtiger Grund, wird nur auf Anforderung gezeichnet) und zeigt sonst nur dieses
/// Bild. Das Bild haelt die Farben vormultipliziert und wird mit der Mischung „premult alpha“ aufgelegt: das ergibt rechnerisch dasselbe
/// wie das direkte Zeichnen; es liegt Bildpunkt auf Bildpunkt (Bruchteil der Lage im Bild mitgezeichnet), darum ohne Glaettung beim
/// Auflegen. Genutzt von den runden Knoepfen (<see cref="HudRund"/>) und den Sticks in Ruhe (<see cref="HudStickRing"/>,
/// <see cref="HudStickKnopf"/>). Gegenprobe <c>--hud-knoepfe-direkt</c> (<see cref="HudRund.Direkt"/>: alles direkt wie A 1.67.9).
/// </remarks>
public sealed class HudBild(Action<CanvasItem> malen)
{
    private static readonly CanvasItemMaterial Vormultipliziert = new() { BlendMode = CanvasItemMaterial.BlendModeEnum.PremultAlpha };

    private SubViewport? _brett;
    private HudBildFlaeche? _flaeche;
    private string _stand = "";

    /// <summary>Wie oft das Bild neu gezeichnet wurde (Beleg in der Messung: nur bei Aenderung).</summary>
    public int BildNeu { get; private set; }

    /// <summary>
    /// Legt das Bild von <paramref name="bereich"/> (Koordinaten des Besitzers, muss alles fassen, was <c>malen</c> zeichnet) auf den
    /// Besitzer. <paramref name="stand"/> beschreibt alles, wovon das Aussehen abhaengt; nur wenn er sich aendert, entsteht das Bild neu.
    /// Liefert false, wenn das Bild nicht Bildpunkt auf Bildpunkt liegen kann (gedreht, vergroessert): dann zeichnet der Besitzer direkt.
    /// </summary>
    public bool Zeichnen(Control besitzer, Rect2 bereich, string stand)
    {
        if (!Bildgenau(besitzer, out var bruch))
        {
            Direkt(besitzer);
            return false;
        }
        if (besitzer.Material != Vormultipliziert)
        {
            besitzer.Material = Vormultipliziert;
            besitzer.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        }
        // links oben auf dem ersten ganzen Bildpunkt, an dem Godot wirklich zeichnet; 1 Bildpunkt mehr fasst den Bruchteil
        var start = new Vector2(Mathf.Floor(bereich.Position.X + bruch.X), Mathf.Floor(bereich.Position.Y + bruch.Y)) - bruch;
        var (bb, bh) = KnopfBild.Groesse(bereich.Size.X, bereich.Size.Y, 0);
        var groesse = new Vector2I(bb, bh);
        var voll = string.Create(CultureInfo.InvariantCulture, $"{groesse} {start.X:0.####} {start.Y:0.####} {stand}");
        if (_brett is null || _flaeche is null)
        {
            _flaeche = new HudBildFlaeche { Malen = malen, MouseFilter = Control.MouseFilterEnum.Ignore };
            _brett = new SubViewport
            {
                TransparentBg = true,
                Disable3D = true,
                GuiDisableInput = true,
                RenderTargetClearMode = SubViewport.ClearMode.Always,
                RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
            };
            _brett.AddChild(_flaeche);
            besitzer.AddChild(_brett, false, Node.InternalMode.Back);
        }
        if (voll != _stand)
        {
            _stand = voll;
            _brett.Size = groesse;
            _flaeche.Size = groesse;
            _flaeche.Versatz = -start;
            _flaeche.QueueRedraw();
            _brett.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            BildNeu++;
        }
        besitzer.DrawTextureRect(_brett.GetTexture(), new Rect2(start, groesse), false);
        return true;
    }

    /// <summary>Der Besitzer zeichnet direkt: Mischung und Glaettung wieder wie ohne Bild.</summary>
    public static void Direkt(Control besitzer)
    {
        if (besitzer.Material == Vormultipliziert)
        {
            besitzer.Material = null;
            besitzer.TextureFilter = CanvasItem.TextureFilterEnum.ParentNode;
        }
    }

    /// <summary>
    /// Nur ohne Drehung und Vergroesserung liegt das Bild Bildpunkt auf Bildpunkt; <paramref name="bruch"/> ist der Bruchteil der Stelle,
    /// an der Godot den Besitzer wirklich zeichnet (das Bild zeichnet ihn mit, damit die Glaettung der Linien genau wie direkt ausfaellt).
    /// Godot legt jede Oberflaeche auf ganze Bildpunkte (Einstellung „snap controls to pixels“, <c>Control::_update_canvas_item_transform</c>
    /// rundet ihre Lage zum Eltern-Teil), die Lage aus <c>GetGlobalTransformWithCanvas</c> ist dagegen ungerundet. Darum hier dieselbe
    /// Rundung je Stufe bis zur Ebene; liegt dazwischen etwas anderes als eine Oberflaeche, zeichnet der Besitzer direkt.
    /// </summary>
    private static bool Bildgenau(Control besitzer, out Vector2 bruch)
    {
        bruch = Vector2.Zero;
        var runden = besitzer.GetViewport()?.GuiSnapControlsToPixels ?? false;
        var stufen = new List<Vector2>();
        Node? k = besitzer;
        while (k is Control c)
        {
            if (c.Rotation != 0 || c.Scale != Vector2.One)
            {
                return false;
            }
            stufen.Add(c.Position);
            k = c.GetParent();
        }
        if (k is not (CanvasLayer or Viewport))
        {
            return false;
        }
        var t = besitzer.GetCanvasTransform();
        if (!t.X.IsEqualApprox(Vector2.Right) || !t.Y.IsEqualApprox(Vector2.Down))
        {
            return false;
        }
        bruch = new Vector2((float)KnopfBild.Bruch(stufen.Select(p => (double)p.X), t.Origin.X, runden),
            (float)KnopfBild.Bruch(stufen.Select(p => (double)p.Y), t.Origin.Y, runden));
        return true;
    }
}

/// <summary>Flaeche im Bild eines <see cref="HudBild"/>: zeichnet mit denselben Linien wie der Besitzer, um den Versatz verschoben.</summary>
public partial class HudBildFlaeche : Control
{
    public Action<CanvasItem>? Malen { get; set; }

    public Vector2 Versatz { get; set; }

    public override void _Draw()
    {
        DrawSetTransform(Versatz);
        Malen?.Invoke(this);
    }
}
