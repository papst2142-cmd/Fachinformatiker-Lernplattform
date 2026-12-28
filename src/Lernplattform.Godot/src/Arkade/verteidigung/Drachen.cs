using System.Globalization;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Arkade-Spiel „Die Drachen“ (Aeterna Teil B, Weisung AE-63): Obelisk-Verteidigung. Bisher stehen die Karte, der Regelkern (<see cref="DrSim"/>)
/// und das Spielfeld mit Tuermen, Wesen und Drache (<see cref="DrFeld"/>); Geschosse, Bedienung und Tafeln folgen nach dem Plan AEB-21. <c>--mission wilds_1</c>,
/// <c>--drache veyra</c> und <c>--zeit 60</c> stellen einen Spielstand des Probespielers her, <c>--nah x,z,abstand</c> ein Nahbild, <c>--bild datei.png</c> legt ein Bild ab und nennt Dreiecke und Zeichenaufrufe, <c>--regelprobe</c> prueft die Regeln ohne Bild.
/// </summary>
public partial class Drachen : ArkadeSpiel
{
    /// <summary>Blick der Uebersicht nach unten, in Bogenmass.</summary>
    private const float Neigung = 52 * Mathf.Pi / 180;

    private DrSim? _sim;
    private DrFeld? _feld;
    private float _rest;

    protected override void Beginnen()
    {
        if (OS.GetCmdlineUserArgs().Contains("--regelprobe"))
        {
            GetTree().Quit(Regelprobe() ? 0 : 1);
            return;
        }
        var werte = DrWerte.Lesen(DrBild.Text("werte.json"));
        var mission = Angabe("--mission") ?? "prolog";
        var bild = new DrBild(werte.Missionen[mission].Karte, Kontext.Grafik);
        AddChild(bild);
        var drache = Angabe("--drache") ?? werte.Missionen[mission].Drachen[0];
        _sim = new DrRegelprobe(werte, _ => bild.Karte).Stand(mission, drache, float.Parse(Angabe("--zeit") ?? "0", CultureInfo.InvariantCulture));
        _feld = new DrFeld(bild, _sim, drache);
        AddChild(_feld);
        var kamera = new Camera3D { Fov = 40 };
        AddChild(kamera);
        // --nah x,z,abstand: Nahbild einer Stelle
        var nah = (Angabe("--nah") ?? "-4,0,34").Split(',').Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray();
        var ziel = bild.Karte.Stand(new Vector2(nah[0], nah[1]));
        kamera.Position = ziel + (new Vector3(0, Mathf.Sin(Neigung), Mathf.Cos(Neigung)) * nah[2]);
        kamera.LookAt(ziel);
        if (Angabe("--bild") is { } datei)
        {
            _ = Aufnehmen(datei);
        }
    }

    public override void _Process(double delta)
    {
        if (_sim is null || _feld is null)
        {
            return;
        }
        for (_rest += (float)delta; _rest >= _sim.SchrittDauer; _rest -= _sim.SchrittDauer)
        {
            _sim.Schritt();
            _sim.Ereignisse.Clear();
        }
        _feld.Zeigen(_rest / _sim.SchrittDauer, (float)delta);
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
