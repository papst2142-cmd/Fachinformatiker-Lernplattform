using System;
using System.Globalization;
using System.IO;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur zum Pruefen. <c>--wacht-protokoll datei</c> schreibt je gezeichnetes Bild eine Zeile: Lage der Figur und wohin Kopf, Brust und Huefte im Bild zeigen, gelesen
/// aus den Knochen, mit denen gezeichnet wurde, dazu Zeichenlast und Spielstand; bewegt und geklickt wird von aussen mit der echten Maus.
/// <c>--wacht-ohne-drehung</c> ist die Gegenprobe dazu, <c>--wacht-ohne-gegner</c>, <c>--wacht-startzahl n</c> und <c>--wacht-ohne-pause</c> (Fensterwechsel) halten den Ablauf gleich.
/// </summary>
public sealed partial class WachtSpiel
{
    private static readonly string[] Angaben = OS.GetCmdlineUserArgs();

    private StreamWriter? _protokoll;

    private static bool Hat(string name) => Array.IndexOf(Angaben, name) >= 0;

    private static string? Angabe(string name) => Array.IndexOf(Angaben, name) is >= 0 and var i && i + 1 < Angaben.Length ? Angaben[i + 1] : null;

    private static bool OhneGegner => Hat("--wacht-ohne-gegner");

    private static bool OhnePause => Hat("--wacht-ohne-pause");

    private static int Startzahl() => int.TryParse(Angabe("--wacht-startzahl"), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : (int)(Time.GetUnixTimeFromSystem() % 100000);

    private void ProbeBeginnen()
    {
        WachtHeld.OhneDrehung = Hat("--wacht-ohne-drehung");
        if (Angabe("--wacht-protokoll") is not { } datei) { return; }
        _protokoll = new StreamWriter(datei) { AutoFlush = true };
        _protokoll.WriteLine("zeit;breite;hoehe;los_x;los_y;maus;fuss_x;fuss_y;kopf_x;kopf_y;brust_x;brust_y;huefte_x;huefte_y;tun;leben;seelen;gegner;besiegt;aufrufe;dreiecke;figuren;bild_ms;ziele;neigung;schatten_aufrufe;schatten_dreiecke");
        RenderingServer.FramePostDraw += ProbeZeile;
    }

    private void ProbeEnde()
    {
        if (_protokoll is null) { return; }
        RenderingServer.FramePostDraw -= ProbeZeile;
        _protokoll.Dispose();
    }

    private void ProbeZeile()
    {
        if (_protokoll is null || _bild?.Held is null) { return; }
        var fuss = _bild.Held.GlobalPosition;
        var (kopf, brust, huefte) = _bild.Held.Gezeichnet;
        var f = _bild.Bildpunkt(fuss);
        // eine Gerade am Boden bleibt im Bild eine Gerade: die Richtung im Bild haengt nicht von der Laenge ab
        string Hin(float w) => _bild.Bildpunkt(fuss + new Vector3(MathF.Sin(w), 0, MathF.Cos(w))) is var p ? string.Create(CultureInfo.InvariantCulture, $"{p.X - f.X:0.00};{p.Y - f.Y:0.00}") : "";
        int Schatten(Viewport.RenderInfo was) => _fenster.GetRenderInfo(Viewport.RenderInfoType.Shadow, was);
        int Last(Viewport.RenderInfo was) => _fenster.GetRenderInfo(Viewport.RenderInfoType.Visible, was) + Schatten(was);
        var g = _rahmen.Size;
        var los = _tafel.Erster is { } k ? k.GlobalPosition + (k.Size / 2) : -Vector2.One;
        var ziele = string.Join(' ', System.Linq.Enumerable.Select(_welt.Gegner, a => _bild.Figurenort(a.Nr) is { } o && _bild.Bildpunkt(o + new Vector3(0, 0.8f, 0)) is var p ? string.Create(CultureInfo.InvariantCulture, $"{a.Nr},{p.X:0},{p.Y:0},{a.Tun},{System.Numerics.Vector2.Distance(a.Ort, _welt.Ort):0.0}") : ""));
        ziele += "|" + string.Join(' ', System.Linq.Enumerable.Select(_welt.Seelen, s => _bild.Bildpunkt(WachtBild.Welt(s.Ort)) is var p ? string.Create(CultureInfo.InvariantCulture, $"{p.X:0},{p.Y:0}") : ""));
        _protokoll.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{Time.GetTicksMsec()};{g.X:0};{g.Y:0};{los.X:0};{los.Y:0};{(_zeiger.Maus ? 1 : 0)};{f.X:0.0};{f.Y:0.0};{Hin(kopf)};{Hin(brust)};{Hin(huefte)};{_welt.Tun};{_welt.Leben};{_welt.Seelenvorrat};{_welt.Gegner.Count};{_welt.Besiegt};{Last(Viewport.RenderInfo.DrawCallsInFrame)};{Last(Viewport.RenderInfo.PrimitivesInFrame)};{_bild.Figurenzahl};{Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.0};{ziele};{_bild.Held.Neigung:0.0};{Schatten(Viewport.RenderInfo.DrawCallsInFrame)};{Schatten(Viewport.RenderInfo.PrimitivesInFrame)}"));
    }
}
