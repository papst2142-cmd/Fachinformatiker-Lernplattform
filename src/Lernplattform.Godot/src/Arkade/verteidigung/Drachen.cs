using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Arkade-Spiel „Die Drachen“ (Aeterna Teil B, Weisung AE-63): Obelisk-Verteidigung. Bisher steht nur die Karte mit leeren Sockeln und der
/// Uebersichtskamera; Regeln, Bedienung und Tafeln folgen nach dem Plan AEB-21. <c>--karte wilds</c> waehlt die Karte, <c>--bild datei.png</c>
/// legt ein Bild ab und nennt Dreiecke und Zeichenaufrufe.
/// </summary>
public partial class Drachen : ArkadeSpiel
{
    protected override void Beginnen()
    {
        var bild = new DrBild(Angabe("--karte") ?? "prolog", Kontext.Grafik);
        AddChild(bild);
        for (var i = 0; i < bild.Karte.Sockel.Length; i++)
        {
            bild.Setzen("sockel", bild.SockelLage(i));
        }
        var kamera = new Camera3D { Fov = 50, Position = new Vector3(-6, 27, 27) };
        AddChild(kamera);
        kamera.LookAt(new Vector3(-6, 0, 0));
        if (Angabe("--bild") is { } datei)
        {
            _ = Aufnehmen(datei);
        }
    }

    private static string? Angabe(string name)
    {
        var alle = OS.GetCmdlineUserArgs();
        var i = Array.IndexOf(alle, name);
        return i >= 0 && i + 1 < alle.Length ? alle[i + 1] : null;
    }

    private async Task Aufnehmen(string datei)
    {
        for (var i = 0; i < 8; i++)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }
        var fehler = GetViewport().GetTexture().GetImage().SavePng(datei);
        GD.Print($"BILD {datei} {fehler} dreiecke={Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} aufrufe={Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}");
        GetTree().Quit(fehler == Error.Ok ? 0 : 1);
    }
}
