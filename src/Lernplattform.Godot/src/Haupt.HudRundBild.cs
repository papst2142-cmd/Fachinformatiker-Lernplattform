using System.Globalization;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.10 (Weisung GU-45bv Punkt 2, Meldung GU-104): ein runder Knopf zeigt sein Bild mit EINEM Aufruf.
/// </summary>
/// <remarks>
/// Befund GU-104: Godots Darstellung fuer OpenGL (Compatibility) zeichnet jede Linie, jeden Kreis und jede Flaeche eines
/// <c>_Draw</c> als eigenen Aufruf an die Grafikkarte (<c>rasterizer_canvas_gles3.cpp</c>, Befehl Polygon); nur Rechtecke fasst sie
/// zusammen. Die sechs runden Knoepfe des Spiels (Springen, Knien, Liegen, Auge, Telefon, X) kosteten so je Bild rund 320 der 345
/// 2D-Aufrufe (Telefon allein 94, weil jede Ecke einer Linie einen eigenen runden Punkt bekommt). Loesung mit Godots Mitteln: der
/// Knopf zeichnet dieselben Linien wie bisher (<see cref="Malen"/>) nur bei einer Aenderung einmal in ein eigenes kleines Bild
/// (<see cref="SubViewport"/>, durchsichtiger Grund, wird nur auf Anforderung gezeichnet) und zeigt im Spiel nur dieses Bild. Das Bild
/// haelt die Farben vormultipliziert und wird mit der Mischung „premult alpha“ aufgelegt: das ergibt rechnerisch dasselbe wie das
/// direkte Zeichnen; es liegt Bildpunkt auf Bildpunkt (Bruchteil der Lage im Bild mitgezeichnet), darum ohne Glaettung beim Auflegen.
/// Ist der Knopf gedreht oder vergroessert (kommt im Spiel nicht vor), zeichnet er wie bisher direkt. Gegenprobe
/// <c>--hud-knoepfe-direkt</c> (alle Knoepfe direkt wie A 1.67.9).
/// </remarks>
public partial class HudRund
{
    /// <summary>Gegenprobe <c>--hud-knoepfe-direkt</c>: alle runden Knoepfe zeichnen direkt wie bis A 1.67.9.</summary>
    public static bool Direkt { get; set; }

    /// <summary>
    /// Knopf als eigenes Bild (Vorgabe). Aus fuer Knoepfe, die sich laufend um Bruchteile eines Bildpunkts bewegen (Ziehen beim
    /// Anordnen), sonst entstuende das Bild in jedem Bild neu.
    /// </summary>
    public bool AlsBild { get; set; } = true;

    /// <summary>Wie oft dieser Knopf sein Bild neu gezeichnet hat (Beleg in der Messung: nur bei Aenderung).</summary>
    public int BildNeu { get; private set; }

    private static readonly CanvasItemMaterial Vormultipliziert = new() { BlendMode = CanvasItemMaterial.BlendModeEnum.PremultAlpha };

    private SubViewport? _brett;
    private HudRundBrett? _brettFlaeche;
    private string _brettStand = "";

    public override void _Ready() => SetNotifyTransform(true);

    public override void _Draw()
    {
        if (!AlsBild || Direkt || !Bildgenau(out var bruch))
        {
            if (Material is not null)
            {
                Material = null;
                TextureFilter = TextureFilterEnum.ParentNode;
            }
            Malen(this);
            return;
        }
        if (Material != Vormultipliziert)
        {
            Material = Vormultipliziert;
            TextureFilter = TextureFilterEnum.Nearest;
        }
        var rand = KnopfBild.Rand(Leuchtet, Massstab);
        var (bb, bh) = KnopfBild.Groesse(Size.X, Size.Y, rand);
        var groesse = new Vector2I(bb, bh);
        var stand = string.Create(CultureInfo.InvariantCulture,
            $"{groesse} {bruch.X:0.####} {bruch.Y:0.####} {Size} {Symbol} {Ecke} {Fuellung} {Rand} {SymbolFarbe} {SymbolAnteil} {Leuchtet} {Scheibe} {Massstab}");
        if (_brett is null || _brettFlaeche is null)
        {
            _brettFlaeche = new HudRundBrett { Knopf = this, MouseFilter = MouseFilterEnum.Ignore };
            _brett = new SubViewport
            {
                TransparentBg = true,
                Disable3D = true,
                GuiDisableInput = true,
                RenderTargetClearMode = SubViewport.ClearMode.Always,
                RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
            };
            _brett.AddChild(_brettFlaeche);
            AddChild(_brett, false, InternalMode.Back);
        }
        if (stand != _brettStand)
        {
            _brettStand = stand;
            _brett.Size = groesse;
            _brettFlaeche.Size = groesse;
            _brettFlaeche.Versatz = new Vector2(rand, rand) + bruch;
            _brettFlaeche.QueueRedraw();
            _brett.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            BildNeu++;
        }
        DrawTextureRect(_brett.GetTexture(), new Rect2(-new Vector2(rand, rand) - bruch, groesse), false);
    }

    public override void _Notification(int what)
    {
        NotificationKnopf(what);
        // die Lage im Bild aendert sich: Bruchteil pruefen (gleicher Bruchteil: Bild bleibt, nur neu aufgelegt)
        if (what == NotificationTransformChanged && AlsBild)
        {
            QueueRedraw();
        }
    }

    /// <summary>
    /// Nur ohne Drehung und Vergroesserung liegt das Bild Bildpunkt auf Bildpunkt; <paramref name="bruch"/> ist der Bruchteil der Stelle,
    /// an der Godot den Knopf wirklich zeichnet (das Bild zeichnet ihn mit, damit die Glaettung der Linien genau wie direkt ausfaellt).
    /// Godot legt jede Oberflaeche auf ganze Bildpunkte (Einstellung „snap controls to pixels“, <c>Control::_update_canvas_item_transform</c>
    /// rundet ihre Lage zum Eltern-Teil), die Lage aus <c>GetGlobalTransformWithCanvas</c> ist dagegen ungerundet. Darum hier dieselbe
    /// Rundung je Stufe bis zur Ebene; liegt dazwischen etwas anderes als eine Oberflaeche, zeichnet der Knopf direkt.
    /// </summary>
    private bool Bildgenau(out Vector2 bruch)
    {
        bruch = Vector2.Zero;
        var runden = GetViewport()?.GuiSnapControlsToPixels ?? false;
        var stufen = new List<Vector2>();
        Node? k = this;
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
        var t = GetCanvasTransform();
        if (!t.X.IsEqualApprox(Vector2.Right) || !t.Y.IsEqualApprox(Vector2.Down))
        {
            return false;
        }
        bruch = new Vector2((float)KnopfBild.Bruch(stufen.Select(p => (double)p.X), t.Origin.X, runden),
            (float)KnopfBild.Bruch(stufen.Select(p => (double)p.Y), t.Origin.Y, runden));
        return true;
    }
}

/// <summary>Flaeche im Bild eines <see cref="HudRund"/>: zeichnet den Knopf mit den Linien von <see cref="HudRund.Malen"/>.</summary>
public partial class HudRundBrett : Control
{
    public HudRund? Knopf { get; set; }

    public Vector2 Versatz { get; set; }

    public override void _Draw()
    {
        DrawSetTransform(Versatz);
        Knopf?.Malen(this);
    }
}
