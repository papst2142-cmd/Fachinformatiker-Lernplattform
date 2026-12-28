using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Arkade-Spiel „Die Drachen“ (Aeterna Teil B, Weisung AE-63): Obelisk-Verteidigung. Bisher stehen die Karte mit leeren Sockeln, die
/// Uebersichtskamera und der Regelkern (<see cref="DrSim"/>); Spielfeld, Bedienung und Tafeln folgen nach dem Plan AEB-21. <c>--karte wilds</c> waehlt die Karte, <c>--bild datei.png</c>
/// legt ein Bild ab und nennt Dreiecke und Zeichenaufrufe, <c>--regelprobe</c> prueft die Regeln ohne Bild.
/// </summary>
public partial class Drachen : ArkadeSpiel
{
    protected override void Beginnen()
    {
        if (OS.GetCmdlineUserArgs().Contains("--regelprobe"))
        {
            GetTree().Quit(Regelprobe() ? 0 : 1);
            return;
        }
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

    /// <summary>Auch eine beschaedigte Wertetabelle ist rot; ohne das Abfangen liefe das Programm ohne Ergebnis weiter.</summary>
    private static bool Regelprobe()
    {
        try
        {
            var karten = new Dictionary<string, DrKarte>();
            return new DrRegelprobe(DrWerte.Lesen(DrBild.Text("werte.json")), name => karten.TryGetValue(name, out var k) ? k : karten[name] = DrBild.KarteLesen(name)).Alle() == 0;
        }
        catch (Exception e)
        {
            GD.Print($"FEHLER: Regelprobe abgebrochen: {e.Message}");
            return false;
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
