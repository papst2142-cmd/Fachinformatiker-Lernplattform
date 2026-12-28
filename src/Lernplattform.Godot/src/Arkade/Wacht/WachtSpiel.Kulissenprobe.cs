using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur fuer Bilder und Video der Kulisse (Weisung ARK-104/107): <c>--wacht-kulissenprobe ordner --wacht-kulissenraeume 1:0:1:0,1:1:3:4</c>
/// (Startzahl:Abschnitt:Dungeon:Raum). Der Held geht ohne Gegner an den hohen Mauern und an allen Dingen des Raums entlang, gesehen durch die Spielkamera.
/// Mit <c>--wacht-kulissenfilm bilder</c> laeuft er wirklich (so viele Filmbilder je Raum, 30 je Sekunde, mit <c>--fixed-fps 60</c>), sonst gibt es je Halt ein
/// Bild. Der Weg haengt nur vom Raum ab, nicht von der Kulisse: zwei Staende des Spiels zeigen genau dieselben Blicke.
/// </summary>
public sealed partial class WachtSpiel
{
    private async void Kulissenprobe(string ordner)
    {
        await Bilderlang(5);
        _tafel.Schliessen();
        foreach (var v in _vorschau) { v.Bild.QueueFree(); }
        _vorschau.Clear();
        var film = int.Parse(Angabe("--wacht-kulissenfilm") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var probe in Angabe("--wacht-kulissenraeume")!.Split(','))
        {
            var z = probe.Split(':').Select(q => int.Parse(q, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            _startzahl = z[0];
            DungeonBeginnen(z[1], z[2]);
            RaumBetreten(z[3], 0);
            _besitz = new WachtBesitz();
            _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl, true, null, _dungeon.Schwierigkeit, _besitz);
            var halte = Halte(_dungeon.Raeume[z[3]]);
            _welt.HinstellenFuerProbe(halte[0]);
            BildNeu();
            _anzeige.Runde(_welt);
            var name = $"{ordner}/{z[1]}_{z[2]:00}_{z[3]:00}";
            if (film == 0)
            {
                for (var k = 0; k < halte.Count; k++)
                {
                    _welt.HinstellenFuerProbe(halte[k]);
                    BildNeu();
                    for (var b = 0; b < 4; b++) { _bild.Zeigen(1, WachtWelt.Takt); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
                    Filmbild(GetViewport(), $"{name}_{k:00}.jpg");
                }
                continue;
            }
            // die Wegekarte des neuen Raums gilt erst nach einigen Bildern; vorher waere jeder Weg leer und der Held bliebe stehen
            await Bilderlang(10);
            Spielen();
            _anzeige.Visible = false;
            var (ziel, weg) = (1, new Queue<NVec>());
            _spieler = () =>
            {
                while (weg.Count == 0 && ziel < halte.Count) { weg = new Queue<NVec>(_wege.Weg(_welt.Ort, halte[ziel++])); }
                while (weg.Count > 0 && NVec.Distance(weg.Peek(), _welt.Ort) < 0.15f) { weg.Dequeue(); }
                return weg.Count == 0 ? default : new WachtEingabe(Gehen: NVec.Normalize(weg.Peek() - _welt.Ort));
            };
            for (var i = 0; i < film * 2; i++)
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                if (i % 2 == 0) { Filmbild(GetViewport(), $"{name}_{i / 2:000}.jpg"); }
            }
            _spieler = null;
            GD.Print($"Kulissenfilm {probe}: {ziel} von {halte.Count} Halten erreicht oder angelaufen");
        }
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>Halte vor jeder zweiten Zelle der hohen Mauern und vor jedem Ding, vom Eingang aus immer der naechste.</summary>
    private List<NVec> Halte(WachtPlan p)
    {
        var alle = new List<NVec>();
        for (var i = 0; i < p.Breite; i++)
        {
            for (var j = 0; j < p.Tiefe; j++)
            {
                if (!p.Innen(i, j) || p.Hoch.Contains((i, j)) || p.Grube.Contains((i, j)) || (i + j) % 2 == 1) { continue; }
                if (!p.Innen(i, j - 1)) { alle.Add(WachtRaum.Mitte(i, j) + new NVec(0, 1.2f)); }
                if (!p.Innen(i - 1, j)) { alle.Add(WachtRaum.Mitte(i, j) + new NVec(1.2f, 0)); }
            }
        }
        alle.AddRange(p.Dinge.Where(d => d.Art is "sarg" or "regal" or "altar" or "truhe" or "grab" or "schutt").Select(d => WachtRaum.Mitte(d.I, d.J) + new NVec(1.1f, 1.1f)));
        var aus = new List<NVec>();
        var ort = _welt.Ort;
        var frei = alle.Select(q => _raum.FreierPlatz(q, 0.45f)).ToList();
        while (frei.Count > 0)
        {
            var n = frei.MinBy(q => NVec.Distance(q, ort));
            frei.Remove(n);
            aus.Add(ort = n);
        }
        return aus;
    }
}
