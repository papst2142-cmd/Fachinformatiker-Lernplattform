using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Beleg fuer die Bestenlisten (Weisung ARK-93): <c>--wacht-durchlauf datei</c> laesst den <see cref="WachtDurchspieler"/> das echte Programm spielen, vom
/// ersten Raum bis zum letzten Boss, alles eingesammelt. Er ersetzt nur Maus und Tasten; Bilder, Trefferpausen, Tueren, Wege (Godots Navigation), Uhr und
/// Bestenliste sind die des Spiels. <c>--wacht-durchlauf-laeufe n</c> haengt weitere, neu gewuerfelte Laeufe an. Gespeichert wird keine Liste.
/// </summary>
public sealed partial class WachtSpiel
{
    private Func<WachtEingabe>? _spieler;

    private async void Durchlaufprobe(string datei)
    {
        _probeAus = new StreamWriter(datei) { AutoFlush = true };
        _probeAus.WriteLine("startzahl;liste;gespielt;platz_1;platz;echte_zeit");
        foreach (var v in _vorschau) { v.Bild.QueueFree(); }
        _vorschau.Clear();
        _rahmen.Visible = Hat("--wacht-durchlauf-bild");
        var laeufe = int.Parse(Angabe("--wacht-durchlauf-laeufe") ?? "1", CultureInfo.InvariantCulture);
        for (var lauf = 0; lauf < laeufe; lauf++)
        {
            var spieler = new WachtDurchspieler(_zahlen, _bausteine, _startzahl);
            _spieler = () => spieler.Eingabe(_welt, _besitz, _dungeon, _raumNr, _besucht);
            _besten = new ArkadeBestenstand();
            LaufBeginnt();
            Los();
            var (echt, seit) = (0.0, 0.0);
            var fertig = new HashSet<string>();
            while (true)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                echt += GetProcessDeltaTime();
                foreach (var k in _besten.Listen.Keys.Where(k => _besten.Listen[k].EigenerBestwert > 0 && fertig.Add(k)).Order().ToArray())
                {
                    var l = _besten.Listen[k];
                    var platz1 = ArkadeBestenliste.Staffel(l.B, l.Wertung)[0];
                    var platz = l.Eintraege.ToList().FindIndex(e => e.Herkunft != ArkadeBestenliste.Ausgedacht) + 1;
                    if (platz != 1) { _probeFehler++; }
                    _probeAus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{_startzahl};{k};{l.EigenerBestwert:0.0};{platz1:0.0};{platz};{echt - (k == ArkadeBestenstand.DurchlaufSchluessel ? 0 : seit):0.0}"));
                    if (k != ArkadeBestenstand.DurchlaufSchluessel) { seit = echt; }
                }
                if (_ende || fertig.Contains(ArkadeBestenstand.DurchlaufSchluessel)) { break; }
                // Tafeln (Schriftstueck, Zeit des Dungeons) wegklicken; dabei steht die Uhr des Spiels
                if (!_laeuft) { Spielen(); }
            }
            if (_ende) { _probeFehler++; _probeAus.WriteLine($"{_startzahl}: gefallen in {WachtZeiten.Schluessel(_dungeon.Abschnitt, _dungeon.Nummer)}, Raum {_raumNr}"); }
            if (lauf + 1 < laeufe) { Neu(); }
        }
        _laeuft = false;
        ProbeFertig();
    }
}
