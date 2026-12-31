using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisung ARK-59 (Nico: kein Fenster aendert seine Groesse, nur der Text wechselt). <c>--fensterprobe ordner</c> oeffnet jedes Fenster des Spiels in allen
/// Fassungen (Titel, Levelauswahl mit leerem und vollem Stand, Pause, jedes Tablet, die Tafel im Ziel jedes Levels, Einsatzbuch, Nachwort), schaltet darin
/// alles um, was sich ohne Schliessen umschalten laesst (Ueberfahren mit der Maus, Fokus, Reiter, Einstellungen), und misst nach jedem Schritt Lage und
/// Groesse der Tafel. Jede Abweichung im selben Fenster ist eine Zeile FEHLER. Je Fenster ein Bild mit dem kuerzesten und eines mit dem laengsten Text.
/// Weisung ARK-64: in der Levelauswahl gehoert der Text oben nach jedem Schritt zum markierten Knopf (Zeile AUSWAHLPROBE).
/// Mit <c>--fensterprobe-alt</c> laeuft dieselbe Probe mit der alten Fassung (Gegenprobe: dort muessen Fenster als beweglich und die Auswahl als geteilt erkannt werden).
/// </summary>
public sealed partial class Neustart
{
    private async void Fensterprobe(string ordner, bool alt)
    {
        Anzeige.OhneVorrat = alt;
        // --nur Levelauswahl,Ziel: nur diese Fenster, damit sich die lange Probe in Teile zerlegen laesst
        string[] nur = [.. OS.GetCmdlineUserArgs().SkipWhile(a => a != "--nur").Skip(1).Take(1).SelectMany(a => a.Split(','))];
        var (fehlerhaft, schritte, auswahl, abgeschnitten) = (new List<string>(), 0, 0, 0);
        async Task Warten()
        {
            for (var i = 0; i < 4; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        async Task Fenster(string name, IEnumerable<(string Fassung, Action Oeffnen)> fassungen)
        {
            if (nur.Length > 0 && !nur.Contains(name))
            {
                return;
            }
            Rect2? erstes = null;
            var (kurz, lang, abweichung) = (int.MaxValue, -1, "");
            async Task Messen(string was)
            {
                await Warten();
                schritte++;
                var r = _anzeige.TafelRechteck;
                erstes ??= r;
                var laenge = _anzeige.TafelInhalt.Length;
                GD.Print(FormattableString.Invariant($"FENSTERMASS {name} | {was} | x {r.Position.X:0.0} y {r.Position.Y:0.0} b {r.Size.X:0.0} h {r.Size.Y:0.0} | Text {laenge} Zeichen"));
                if (!r.Position.IsEqualApprox(erstes.Value.Position) || !r.Size.IsEqualApprox(erstes.Value.Size))
                {
                    abweichung = abweichung.Length > 0 ? abweichung : $"{was}: {r} statt {erstes}";
                }
                if (_anzeige.AuswahlFehler is { Length: > 0 } falsch)
                {
                    // ARK-64: Text oben und gelber Rahmen gehoeren zu zwei verschiedenen Leveln
                    auswahl++;
                    GD.Print($"FEHLER Auswahl {name} | {was}: {falsch}");
                }
                if (_anzeige.Abgeschnitten.FirstOrDefault() is { } schmal)
                {
                    abgeschnitten++;
                    GD.Print($"FEHLER Auswahl {name} | {was}: „{schmal}“ ist breiter als sein Knopf oder kleiner geschrieben als die anderen");
                }
                if (ordner.Length > 0 && (laenge < kurz || laenge > lang))
                {
                    var bild = GetViewport().GetTexture().GetImage();
                    if (laenge < kurz)
                    {
                        kurz = laenge;
                        bild.SavePng($"{ordner}/{name}_kurz.png");
                    }
                    if (laenge > lang)
                    {
                        lang = laenge;
                        bild.SavePng($"{ordner}/{name}_lang.png");
                    }
                }
            }
            var (anzahl, zustaende, liste) = (0, 0, fassungen.ToList());
            foreach (var (fassung, oeffnen) in liste)
            {
                oeffnen();
                anzahl++;
                await Messen(fassung);
                if (ordner.Length > 0 && liste.Count == 2)
                {
                    // zwei Fassungen desselben Fensters (z. B. erster Start und schon gespielt): je ein Bild, der Rand muss gleich sein
                    GetViewport().GetTexture().GetImage().SavePng($"{ordner}/{name}_fassung{anzahl}.png");
                }
                foreach (var (zustand, schalten) in _anzeige.Zustaende().ToList())
                {
                    schalten();
                    zustaende++;
                    await Messen($"{fassung} / {zustand}");
                }
            }
            GD.Print($"FENSTER {name}: {(abweichung.Length == 0 ? "fest" : "FEHLER")}, {anzahl} Fassungen, {zustaende} Zustaende, Text {kurz} bis {lang} Zeichen"
                + (abweichung.Length > 0 ? $", zuerst anders bei {abweichung}" : ""));
            if (abweichung.Length > 0)
            {
                fehlerhaft.Add(name);
            }
        }

        await Warten();
        var voll = new Fortschritt { Level = _reihe.MitBonus.Select((k, i) => (k, i)).ToDictionary(e => e.k, e => new LevelStand(true, 30 + e.i, 20) { Karten = e.i % 3 == 0 ? [] : e.i % 3 == 1 ? [0] : [0, 1, 2], Wissen = e.i % 2 == 0 }) };
        var leer = new Fortschritt();
        await Fenster("Titel", [("erster Start", () => _anzeige.Titelbild(_alle[_reihe.Alle[0]].Name, false, _woerter.Titel)),
            ("schon gespielt", () => _anzeige.Titelbild(_alle[_reihe.Alle[^1]].Name, true, _woerter.Titel))]);
        // ARK-65: grauer Knopf beim ersten Start, waehlbar danach
        var titelFehler = 0;
        foreach (var erst in new[] { true, false })
        {
            _anzeige.Titelbild(_alle[_reihe.Alle[0]].Name, !erst, _woerter.Titel);
            await Warten();
            var f = _anzeige.TitelKnopfFehler(erst);
            titelFehler += f.Length > 0 ? 1 : 0;
            GD.Print($"TITELKNOPF {(f.Length == 0 ? "gut" : "FEHLER")}: {(erst ? "erster Start: grau, nicht waehlbar" : "nach dem ersten Level: waehlbar")}{(f.Length > 0 ? " – " + f : "")}");
        }
        if (titelFehler > 0)
        {
            fehlerhaft.Add("Titelknopf");
        }
        if (OS.GetCmdlineUserArgs().Contains("--nur-titel"))
        {
            GD.Print($"FENSTERPROBE nur Titel: {(fehlerhaft.Count == 0 ? "gut" : "FEHLER in " + string.Join(", ", fehlerhaft))}");
            ArkadeEnde.Beenden(GetTree());
            return;
        }
        await Fenster("Levelauswahl", [("Stand leer", () => _anzeige.Karte(_reihe, leer, _alle)), ("Stand voll", () => _anzeige.Karte(_reihe, voll, _alle))]);
        await Fenster("Pause", [("Pause", () => _anzeige.Tafel(Anzeige.Welche.Pause))]);
        await Fenster("Tablet", _alle.Values.SelectMany(l => l.Dinge.Where(d => d.Art is "karte" or "wissen").Select(d => ($"{l.Name}: {d.Art} bei {d.X}", (Action)(() =>
            _anzeige.Lesen(d.Art == "wissen" ? "Hast du schon gewusst?  " + d.Titel : "Tablet", d.Art == "wissen" ? d.Text : "„" + d.Text + "“", LesenVorrat()))))));
        await Fenster("Ziel", _reihe.MitBonus.SelectMany(k => new[] { true, false }.Select(alles => ($"{k} {(alles ? "alles gefunden" : "nichts gefunden")}", (Action)(() =>
        {
            var (l, w) = (new Lauf(_alle[k], _werte, false, true), _reihe.WeltVon(k));
            var weiter = _reihe.Alle.SkipWhile(x => x != k).Skip(1).FirstOrDefault();
            var stand = new LevelStand(true, 40, 20) { Karten = alles ? [0, 1, 2] : [], Wissen = alles };
            var titel = k == w.Level[^1] ? w.Licht + " leuchtet wieder!" : k == w.Bonus ? "Angekommen!" : "Der Strom ist wieder da!";
            _anzeige.Geschafft(l, stand, weiter is null ? null : (weiter, _alle[weiter].Name), (titel, alles && w.Bonus.Length > 0 && k != w.Bonus ? $"Das Bonuslevel {_alle[w.Bonus].Name} ist offen" : ""),
                k == w.Level[^1] ? _woerter.Von(k).Einsatzbuch : "", alles ? new(41.5, 38.2, 4, false) : new(95, 95, 0, true), k == _reihe.Alle[^1] ? new(612, 598, 3, false) : null, EndeVorrat());
        })))));
        _besten = BestenProbe();
        await Fenster("Einsatzbuch", [("gerettet", () => _anzeige.Buch(_reihe, voll, _alle, _woerter, 0, Listen())),
            ("vor dem Finale", () => _anzeige.Buch(_reihe, leer, _alle, _woerter, 0, Listen()))]);
        await Fenster("Nachwort", [("Nachwort", () => _anzeige.Nachwort(_woerter.Nachwort, () => { }))]);
        GD.Print($"AUSWAHLPROBE {(auswahl == 0 ? "gut" : "FEHLER")}: in {auswahl} Zustaenden gehoerte der Text oben nicht zum markierten Level");
        GD.Print($"KNOPFTEXT {(abgeschnitten == 0 ? "gut" : "FEHLER")}: in {abgeschnitten} Zustaenden der Levelauswahl war ein Name breiter als sein Knopf");
        GD.Print($"FENSTERPROBE {(alt ? "Gegenprobe alte Fassung" : "neue Fassung")}: {schritte} Messungen, " + (fehlerhaft.Count == 0 ? "alle Fenster fest" : $"FEHLER in {string.Join(", ", fehlerhaft)}"));
        ArkadeEnde.Beenden(GetTree());
    }
}
