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

    private HudBild? _bild;

    /// <summary>Wie oft dieser Knopf sein Bild neu gezeichnet hat (Beleg in der Messung: nur bei Aenderung).</summary>
    public int BildNeu => _bild?.BildNeu ?? 0;

    public override void _Ready() => SetNotifyTransform(true);

    public override void _Draw()
    {
        if (!AlsBild || Direkt)
        {
            HudBild.Direkt(this);
            Malen(this);
            return;
        }
        _bild ??= new HudBild(Malen);
        var rand = KnopfBild.Rand(Leuchtet, Massstab);
        var stand = string.Create(CultureInfo.InvariantCulture,
            $"{Size} {Symbol} {Ecke} {Fuellung} {Rand} {SymbolFarbe} {SymbolAnteil} {Leuchtet} {Scheibe} {Massstab}");
        if (!_bild.Zeichnen(this, new Rect2(-rand, -rand, Size.X + (2 * rand), Size.Y + (2 * rand)), stand))
        {
            Malen(this);
        }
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
}
