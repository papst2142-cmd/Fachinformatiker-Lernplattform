using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Zaehlt in JEDEM Bild einer Probe die Dreiecke (Grenze 125 000, ARK-78) und die Zeichenaufrufe mit Oberflaeche (Weisung ARK-107: Grenze 32 in der Stufe niedrig, 3D-Bild und Oberflaeche
/// zusammen) und merkt sich das schwerste Bild samt Lage. Vorher massen nur einzelne Bilder, und nur ohne Oberflaeche.
/// </summary>
public sealed partial class AeAufrufwacht : Node
{
    public const int Grenze = 32;
    public const int GrenzeDreiecke = 125000;

    /// <summary>Dreiecke der Szene, Aufrufe: Szene, Schatten, Oberflaeche; Gesamt = was Godot ueber alle Fenster zaehlt (auch Tipps am Zeiger).</summary>
    public readonly record struct Bild(int Dreiecke, int Szene, int Schatten, int Oberflaeche, int Gesamt);

    private readonly Func<string> _lage;
    private Bild _schwerstes, _oberflaeche, _dreiecke;
    private string _lageSchwer = "", _lageOberflaeche = "", _lageDreiecke = "";
    private int _bilder, _drueber, _dreieckeDrueber;
    private readonly List<string> _zuSchwer = [];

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
        _bilder++;
        _drueber += b.Gesamt > Grenze ? 1 : 0;
        if (b.Gesamt > Grenze && _zuSchwer.Count < 5)
        {
            _zuSchwer.Add($"Bild {_bilder}: {b.Gesamt} = {string.Join(" + ", Fenster(GetTree().Root))}");
        }
        if (b.Gesamt > _schwerstes.Gesamt)
        {
            (_schwerstes, _lageSchwer) = (b, _lage());
        }
        _dreieckeDrueber += b.Dreiecke > GrenzeDreiecke ? 1 : 0;
        if (b.Dreiecke > _dreiecke.Dreiecke)
        {
            (_dreiecke, _lageDreiecke) = (b, _lage());
        }
        if (b.Oberflaeche > _oberflaeche.Oberflaeche)
        {
            (_oberflaeche, _lageOberflaeche) = (b, _lage());
        }
    }

    /// <summary>Aufrufe je Bildfenster (Hauptfenster, Tipps, gemalte Tafeln): sagt bei einem zu schweren Bild, wer sie macht.</summary>
    private static IEnumerable<string> Fenster(Node n)
    {
        if (n is Viewport v)
        {
            var m = Messen(v);
            yield return $"{v.GetPath()} ({v.GetType().Name}) {m.Szene}/{m.Schatten}/{m.Oberflaeche}";
        }
        foreach (var f in n.GetChildren(true).SelectMany(Fenster))
        {
            yield return f;
        }
    }

    public (bool Gut, string Text) ErgebnisDreiecke() => (_dreiecke.Dreiecke > 0 && _dreieckeDrueber == 0,
        $"{_bilder} Bilder, {_dreieckeDrueber} ueber {GrenzeDreiecke}; meiste {_dreiecke.Dreiecke} bei {_dreiecke.Gesamt} Aufrufen [{_lageDreiecke}]");

    /// <summary>Ergebnis ueber alle Bilder; gilt nur, wenn wirklich gezaehlt wurde.</summary>
    public (bool Gut, string Text) Ergebnis() => (_bilder > 0 && _schwerstes.Gesamt > 0 && _drueber == 0,
        $"{_bilder} Bilder, {_drueber} ueber {Grenze}; schwerstes {_schwerstes.Gesamt} = Szene {_schwerstes.Szene} + Schatten {_schwerstes.Schatten} + Oberflaeche {_schwerstes.Oberflaeche}, {_schwerstes.Dreiecke} Dreiecke [{_lageSchwer}]; meiste Oberflaeche {_oberflaeche.Oberflaeche} [{_lageOberflaeche}]{string.Concat(_zuSchwer.Select(z => "\n    zu schwer: " + z))}");
}
