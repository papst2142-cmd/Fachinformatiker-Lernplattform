using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Zaehlt in JEDEM Bild einer Probe die Zeichenaufrufe mit Oberflaeche (Weisung ARK-107: Grenze 32 in der Stufe niedrig, 3D-Bild und Oberflaeche
/// zusammen) und merkt sich das schwerste Bild samt Lage. Vorher massen nur einzelne Bilder, und nur ohne Oberflaeche.
/// </summary>
public sealed partial class AeAufrufwacht : Node
{
    public const int Grenze = 32;

    /// <summary>Dreiecke der Szene, Aufrufe: Szene, Schatten, Oberflaeche; Gesamt = was Godot ueber alle Fenster zaehlt (auch Tipps am Zeiger).</summary>
    public readonly record struct Bild(int Dreiecke, int Szene, int Schatten, int Oberflaeche, int Gesamt);

    private readonly Func<string> _lage;
    private Bild _schwerstes, _oberflaeche;
    private string _lageSchwer = "", _lageOberflaeche = "";
    private int _bilder, _drueber, _laden;

    /// <summary>Die ersten Bilder nach dem Start gehoeren zum Laden: dort malt die Starttafel einmal ihr Bild (ArkadeSchild). Eigene Zahl im Ergebnis.</summary>
    private const int Ladebilder = 5;

    public AeAufrufwacht(Func<string> lage)
    {
        _lage = lage;
        Name = "Aufrufwacht";
        ProcessMode = ProcessModeEnum.Always;
    }

    public AeAufrufwacht() : this(() => "") { }

    public static Bild Messen(Viewport v)
    {
        var rid = v.GetViewportRid();
        int Zahl(RenderingServer.ViewportRenderInfoType art, RenderingServer.ViewportRenderInfo was) => (int)RenderingServer.ViewportGetRenderInfo(rid, art, was);
        const RenderingServer.ViewportRenderInfo Aufrufe = RenderingServer.ViewportRenderInfo.DrawCallsInFrame;
        return new(
            Zahl(RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.PrimitivesInFrame),
            Zahl(RenderingServer.ViewportRenderInfoType.Visible, Aufrufe),
            Zahl(RenderingServer.ViewportRenderInfoType.Shadow, Aufrufe),
            Zahl(RenderingServer.ViewportRenderInfoType.Canvas, Aufrufe),
            (int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame));
    }

    public override void _Ready() => RenderingServer.Singleton.FramePostDraw += Zaehlen;

    public override void _ExitTree() => RenderingServer.Singleton.FramePostDraw -= Zaehlen;

    private void Zaehlen()
    {
        var b = Messen(GetViewport());
        if (++_bilder <= Ladebilder)
        {
            _laden = Math.Max(_laden, b.Gesamt);
            return;
        }
        _drueber += b.Gesamt > Grenze ? 1 : 0;
        if (b.Gesamt > _schwerstes.Gesamt)
        {
            (_schwerstes, _lageSchwer) = (b, _lage());
        }
        if (b.Oberflaeche > _oberflaeche.Oberflaeche)
        {
            (_oberflaeche, _lageOberflaeche) = (b, _lage());
        }
    }

    /// <summary>Ergebnis ueber alle Bilder; gilt nur, wenn wirklich gezaehlt wurde.</summary>
    public (bool Gut, string Text) Ergebnis() => (_bilder > Ladebilder && _schwerstes.Gesamt > 0 && _drueber == 0,
        $"{_bilder} Bilder, {_drueber} ueber {Grenze}, beim Laden einmalig {_laden}; schwerstes {_schwerstes.Gesamt} = Szene {_schwerstes.Szene} + Schatten {_schwerstes.Schatten} + Oberflaeche {_schwerstes.Oberflaeche}, {_schwerstes.Dreiecke} Dreiecke [{_lageSchwer}]; meiste Oberflaeche {_oberflaeche.Oberflaeche} [{_lageOberflaeche}]");
}
