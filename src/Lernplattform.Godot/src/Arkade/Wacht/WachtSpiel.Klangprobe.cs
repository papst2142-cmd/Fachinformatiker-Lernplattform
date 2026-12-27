using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur zum Pruefen (Weisung ARK-81 L5 bis L7). <c>--wacht-klangprobe datei</c>: geht durch Dungeons aller Abschnitte und schreibt auf, welche Stimmung
/// Godot dort wirklich spielt; laesst den Helden laufen und vergleicht jeden Schrittklang mit dem Aufsetzen der gezeichneten Fuesse; schlaegt einen
/// Gegner und misst Stoss der Kamera, Trefferpause und Klang. Gegenprobe <c>--wacht-klangprobe-alt</c>: ohne Pause und Stoss, wie bis Testprogramm 6.
/// </summary>
public sealed partial class WachtSpiel
{
    private async void Klangprobe(string datei)
    {
        _probeAus = new StreamWriter(datei) { AutoFlush = true };
        _tafel.Schliessen();
        await Bilderlang(3);
        // ab hier rechnet die Probe jedes Bild selbst mit 60 je Sekunde, denselben Weg wie im Spiel
        SetProcess(false);
        void Bild() { _Process(WachtWelt.Takt); _ton._Process(WachtWelt.Takt); }

        // 1. Stimmungen: Art des Raums -> was Godot nach dem Ueberblenden spielt
        _anzeige.Visible = true;
        var gehoert = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        foreach (var (abschnitt, nummer) in new[] { (0, 1), (0, 10), (1, 2), (1, 10), (2, 3), (2, 10) })
        {
            DungeonBeginnen(abschnitt, nummer);
            for (var r = 0; r < _dungeon.Raeume.Count; r++)
            {
                RaumBetreten(r, 0);
                var art = _dungeon.Raeume[r].Art;
                foreach (var (lage, frei, amFeuer) in new[] { ("", false, false), (" (Boss besiegt)", true, false), (" (am Wachfeuer)", true, true) })
                {
                    if ((frei && !amFeuer && art != WachtRaumArt.Boss) || (amFeuer && art is not (WachtRaumArt.Boss or WachtRaumArt.Treppe))) { continue; }
                    _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl + r, frei, null, _dungeon.Schwierigkeit, _besitz);
                    if (amFeuer) { _welt.Hinstellen(WachtRaum.Punkt(_raum.Dinge.First(d => d.Teil == "wachfeuer").Ort)); }
                    for (var i = 0; i < 190; i++) { _ton.Stimmung(WachtKlang.Stimmung(_welt)); _ton._Process(WachtWelt.Takt); }
                    var ort = $"{WachtGenerator.Abschnitte[abschnitt]}, {art}{lage}";
                    if (!gehoert.TryGetValue(ort, out var menge)) { gehoert[ort] = menge = []; }
                    menge.Add(string.Join("+", _ton.Hoerbar));
                }
            }
        }
        foreach (var (ort, menge) in gehoert)
        {
            var soll = ort.Contains("am Wachfeuer", StringComparison.Ordinal) ? "wachfeuer" : ort.EndsWith("Boss", StringComparison.Ordinal) ? "boss" : ort.Contains("Kammer", StringComparison.Ordinal) ? "nebenraum"
                : ort.StartsWith("Kloster", StringComparison.Ordinal) ? "halle" : ort.StartsWith("Gruft", StringComparison.Ordinal) ? "gruft" : "schlund";
            Belegt($"Stimmung {ort}: {string.Join(" / ", menge)}", menge.Count == 1 && menge.First() == soll);
        }

        // 2. Schritte: je Richtung und Last, abgelesen an den Fuessen
        var (vor, held) = _bild.Vorschau(WachtFigur.Bauen(_frau), new Vector2I(64, 64));
        AddChild(vor);
        await Bilderlang(1);
        foreach (var (name, tempo) in new[] { ("leicht", 1.10f), ("mittel", 1f), ("schwer", 0.88f) })
        {
            foreach (var blick in new[] { 0, 90, -90, 180 })
            {
                var w = new WachtWelt(_zahlen, (_raum with { Breite = 200, Tiefe = 200, Start = [100, 40] }).Leer(), _wege, 1, ohneGegner: true);
                w.Hinstellen(new NVec(100, 40));
                var (auf, hoch) = (new List<int>(), 0f);
                for (var i = 0; i < 330; i++)
                {
                    w.Schritt(Geh(0, blick) with { Gehen = new NVec(0, tempo / 1.1f) });
                    held.Zeigen(w, w.Blick, WachtBild.Welt(w.Ort), WachtWelt.Takt);
                    if (i < 90) { continue; }
                    hoch = MathF.Max(hoch, held.Fusshoehe(0));
                    if (held.Auftritt) { auf.Add(i); }
                }
                // unabhaengig gerechnet: eine Runde der Laufbewegung hat zwei Schritte
                var gang = blick switch { 0 => "Jog_Fwd", 90 => "Jog_Right", -90 => "Jog_Left", _ => "Jog_Bwd" };
                var erwartet = 2 * 4 * Math.Clamp(_zahlen.Held.Tempo * tempo / (5 * 1.12f), 0.6f, 1.6f) / _bild.BewegungLaenge(gang);
                var abstand = auf.Zip(auf.Skip(1), (a, b) => b - a).ToList();
                var (kurz, lang) = abstand.Count == 0 ? (0, 0) : (abstand.Min(), abstand.Max());
                Belegt(string.Create(CultureInfo.InvariantCulture, $"Schritte {name}, Blick {blick} Grad zur Laufrichtung: {auf.Count} in 4 s (nach der Laenge der Bewegung {erwartet:0.0}), Abstand {kurz / 60f:0.00} bis {lang / 60f:0.00} s, Fuss hebt {hoch * 100:0} cm"),
                    MathF.Abs(auf.Count - erwartet) <= 1 && lang - kurz <= 3);
            }
        }
        var steht = new WachtWelt(_zahlen, _raum.Leer(), _wege, 1, ohneGegner: true);
        var still = 0;
        for (var i = 0; i < 240; i++)
        {
            steht.Schritt(new WachtEingabe(Richtung: NVec.UnitY));
            held.Zeigen(steht, steht.Blick, WachtBild.Welt(steht.Ort), WachtWelt.Takt);
            if (i > 60 && held.Auftritt) { still++; }
        }
        Belegt($"im Stehen kein Schritt ({still})", still == 0);
        vor.QueueFree();

        // 3. Treffer im echten Ablauf (Controller, Taste RT): Klang, Stoss und Pause
        ArkadeEingabe.EchtesGamepadFuerProbe = d => d == 0;
        foreach (var a in new[] { JoyAxis.LeftX, JoyAxis.LeftY, JoyAxis.RightX, JoyAxis.RightY, JoyAxis.TriggerRight }) { Achse(a, 0); }
        DungeonBeginnen(0, 1);
        Spielen();
        SetProcess(true);
        Achse(JoyAxis.TriggerRight, 1);
        await Bilderlang(3);
        Achse(JoyAxis.TriggerRight, 0);
        await Bilderlang(3);
        foreach (var (name, leben) in new[] { ("Treffer", 1000), ("letzter Schlag", 1) })
        {
            var ziel = await Gegnerbuehne(Vector2.Right);
            ziel.Leben = leben;
            Achse(JoyAxis.RightX, 1);
            await Bilderlang(3);
            SetProcess(false);
            var toene = new List<string>();
            _ton.Gespielt = (n, _) => toene.Add(n);
            // der Gegner bleibt still, sonst schluege er zu und die Kamera wackelte davon
            void Still() { if (ziel.Leben > 0) { (ziel.Tun, ziel.Zeit) = (AschlingTun.Wartet, 0); } }
            for (var i = 0; i < 90; i++) { Still(); Bild(); }
            toene.Clear();
            Achse(JoyAxis.TriggerRight, 1);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var (getroffen, pause, stoss, takte) = (-1, 0, 0f, 0f);
            var ruhe = _bild.Kamera.Position;
            for (var i = 0; i < 40; i++)
            {
                if (getroffen < 0) { Still(); }
                var uhr = _welt.Uhr;
                Bild();
                if (getroffen < 0 && toene.Contains("treffer schwert")) { getroffen = i; Achse(JoyAxis.TriggerRight, 0); }
                else if (getroffen >= 0 && i <= getroffen + 12)
                {
                    pause += _welt.Uhr == uhr ? 1 : 0;
                    stoss = MathF.Max(stoss, _bild.Kamera.Position.DistanceTo(ruhe));
                    takte += _welt.Uhr - uhr;
                }
            }
            _ton.Gespielt = null;
            SetProcess(true);
            Achse(JoyAxis.RightX, 0);
            var w = _welt.Waffe.Wucht;
            var soll = leben == 1 ? w.HaltTod : w.Halt;
            Belegt(string.Create(CultureInfo.InvariantCulture, $"{name}: Toene {string.Join(", ", toene)}; Bild steht {pause / 60f:0.00} s (Daten {soll:0.00}), Kamera stoesst {stoss * 100:0.0} cm (Daten {w.Ruck * 100:0.0})"),
                toene.Contains("schwung schwert") && toene.Contains("treffer schwert") && MathF.Abs((pause / 60f) - soll) < 0.021f && stoss > w.Ruck * 0.6f && stoss < w.Ruck * 1.5f);
            await Bilderlang(2);
        }
        ProbeFertig();
    }
}
