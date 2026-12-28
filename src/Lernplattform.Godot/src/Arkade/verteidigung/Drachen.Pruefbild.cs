using System.Globalization;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Pruefbilder des Spielfelds ohne Bedienung: <c>--mission wilds_1</c>, <c>--drache veyra</c> und <c>--zeit 60</c> stellen einen Spielstand des
/// Probespielers her, <c>--nah x,z,abstand</c> ein Nahbild, <c>--flug x,z,grad</c> den Blick zum Horizont, <c>--bild datei.png</c> legt ein Bild ab und nennt Dreiecke und Zeichenaufrufe,
/// <c>--mission insel</c> zeigt die Missionskarte ohne Tafel (<c>--nah</c> auch dort), <c>--regelprobe</c> prueft die Regeln ohne Bild.
/// </summary>
public partial class Drachen
{
    /// <summary>Blick der Uebersicht nach unten, in Bogenmass.</summary>
    private const float Neigung = 52 * Mathf.Pi / 180;

    private Camera3D? _kamera;
    private bool _angehalten;
    private Func<DrEreignis, bool>? _halt;
    private DrEreignis? _gehalten;

    private void Pruefbild(DrWerte werte, string mission)
    {
        if (mission == "insel")
        {
            AddChild(new DrInsel(werte, Kontext.Grafik));
            var o = (Angabe("--nah") ?? "0,3,78").Split(',').Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray();
            var oben = new Camera3D { Fov = 40 };
            AddChild(oben);
            oben.LookAtFromPosition(new Vector3(o[0], 0, o[1]) + (new Vector3(0, 0.82f, 0.572f) * o[2]), new Vector3(o[0], 0, o[1]));
            _ = Aufnehmen(Angabe("--bild")!);
            return;
        }
        var bild = new DrBild(werte.Missionen[mission].Karte, Kontext.Grafik);
        AddChild(bild);
        var drache = Angabe("--drache") ?? werte.Missionen[mission].Drachen[0];
        Sim = new DrRegelprobe(werte, _ => bild.Karte).Stand(mission, drache, float.Parse(Angabe("--zeit") ?? "0", CultureInfo.InvariantCulture));
        Feld = new DrFeld(bild, Sim, drache, Kontext.Grafik);
        AddChild(Feld);
        var kamera = new Camera3D { Fov = 40 };
        AddChild(kamera);
        _kamera = kamera;
        // --nah x,z,abstand: Nahbild einer Stelle
        var nah = (Angabe("--nah") ?? "-4,0,34").Split(',').Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray();
        var ziel = bild.Karte.Stand(new Vector2(nah[0], nah[1]));
        kamera.Position = ziel + (new Vector3(0, Mathf.Sin(Neigung), Mathf.Cos(Neigung)) * nah[2]);
        kamera.LookAt(ziel);
        // --flug x,z,grad: Blick wie beim selbst gesteuerten Drachen, 5 m ueber dem Boden zum Horizont (die Ferne der Kulisse)
        if (Angabe("--flug")?.Split(',').Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray() is [var x, var z, var grad])
        {
            kamera.Fov = 65;
            kamera.Position = bild.Karte.Stand(new Vector2(x, z), 5);
            kamera.Rotation = new Vector3(-0.14f, Mathf.DegToRad(grad), 0);
        }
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
            GD.Print($"RUF {Sim.Rufen(Sim.DracheOrt + (Sim.DracheBlick * float.Parse(ruf, CultureInfo.InvariantCulture)))} {Sim.DracheOrt}");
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

    private void Laufen(float dauer)
    {
        if (Sim is null || Feld is null || _kamera is null)
        {
            return;
        }
        for (_rest += dauer; _rest >= Sim.SchrittDauer; _rest -= Sim.SchrittDauer)
        {
            Sim.Schritt();
            Sim.Ereignisse.ForEach(Feld.Vorfall);
            if (_halt is not null && _gehalten is null && Sim.Ereignisse.FirstOrDefault(_halt) is { Ort: var ort } e && ort != default)
            {
                _gehalten = e;
            }
            Sim.Ereignisse.Clear();
        }
        Feld.Zeigen(_rest / Sim.SchrittDauer, dauer, -_kamera.GlobalBasis.Z);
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
