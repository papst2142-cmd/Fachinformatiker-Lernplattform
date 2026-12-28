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
    private Camera3D? _kamera;
    private float _rest;
    private bool _angehalten;
    private Func<DrEreignis, bool>? _halt;
    private DrEreignis? _gehalten;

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
        _feld = new DrFeld(bild, _sim, drache, Kontext.Grafik);
        AddChild(_feld);
        var kamera = new Camera3D { Fov = 40 };
        AddChild(kamera);
        _kamera = kamera;
        // --nah x,z,abstand: Nahbild einer Stelle
        var nah = (Angabe("--nah") ?? "-4,0,34").Split(',').Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray();
        var ziel = bild.Karte.Stand(new Vector2(nah[0], nah[1]));
        kamera.Position = ziel + (new Vector3(0, Mathf.Sin(Neigung), Mathf.Cos(Neigung)) * nah[2]);
        kamera.LookAt(ziel);
        if (Angabe("--ringe") is not null)
        {
            bild.Ringe([(new Vector2(nah[0], nah[1]), 5, true, new Color(0.4f, 1, 0.5f, 0.9f)), (new Vector2(nah[0] + 7, nah[1]), 2.6f, false, new Color(1, 0.8f, 0.3f))]);
        }
        // --bis Einschlag,kugel,12: laeuft bis zu diesem Vorfall und stellt die Kamera 12 m davor
        if (Angabe("--bis") is { } bis)
        {
            var (was, art, abstand) = bis.Split(',') is [var a, var b, var c] ? (Enum.Parse<DrVorfall>(a), b, float.Parse(c, CultureInfo.InvariantCulture)) : throw new ArgumentException(bis);
            _halt = e => e.Was == was && (e.Art == art || e.Element == art);
            for (var i = 0; i < 6000 && _gehalten is null; i++)
            {
                Laufen(1 / 60f);
            }
            var stelle = _gehalten is { } g ? bild.Karte.Stand(g.Ort, 1) : throw new InvalidOperationException($"{bis} kam nicht vor");
            kamera.Position = stelle + (new Vector3(0, Mathf.Sin(Neigung), Mathf.Cos(Neigung)) * abstand);
        }
        // Vorlauf: das Feld laeuft weiter, damit Geschosse, Rauch und Wolken wie mitten im Spiel stehen
        if (Angabe("--ruf") is { } ruf)
        {
            GD.Print($"RUF {_sim.Rufen(_sim.DracheOrt + (_sim.DracheBlick * float.Parse(ruf, CultureInfo.InvariantCulture)))} {_sim.DracheOrt}");
        }
        for (var t = float.Parse(Angabe("--vorlauf") ?? "0", CultureInfo.InvariantCulture); t > 0; t -= 1 / 60f)
        {
            Laufen(1 / 60f);
        }
        if (Angabe("--bild") is { } datei)
        {
            _angehalten = true;   // sonst liefen beim langsamen Zeichnen Sekunden weg, bis das Bild fertig ist
            _ = Aufnehmen(datei);
        }
    }

    public override void _Process(double delta)
    {
        if (_kamera is not null)
        {
            Laufen(_angehalten ? 0 : (float)delta);
        }
    }

    private void Laufen(float dauer)
    {
        if (_sim is null || _feld is null || _kamera is null)
        {
            return;
        }
        for (_rest += dauer; _rest >= _sim.SchrittDauer; _rest -= _sim.SchrittDauer)
        {
            _sim.Schritt();
            _sim.Ereignisse.ForEach(_feld.Vorfall);
            if (_halt is not null && _gehalten is null && _sim.Ereignisse.FirstOrDefault(_halt) is { Ort: var ort } e && ort != default)
            {
                _gehalten = e;
            }
            _sim.Ereignisse.Clear();
        }
        _feld.Zeigen(_rest / _sim.SchrittDauer, dauer, -_kamera.GlobalBasis.Z);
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
