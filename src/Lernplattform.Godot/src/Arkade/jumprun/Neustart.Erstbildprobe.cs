using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// <c>--erstbildprobe [Ordner]</c>: jedes Fenster muss schon in seinem ersten Bild so dastehen, wie es bleibt. Die Probe oeffnet jedes Fenster frisch und nach
/// jedem anderen Fenster, haelt das erste gezeichnete Bild fest und vergleicht es mit dem Bild fuenf Bilder spaeter: Lage und Groesse jedes sichtbaren Teils,
/// Zeilenzahl jedes Textes und jeden Bildpunkt. Mit Ordner kommen bei einem Fund beide Bilder dorthin.
/// </summary>
public sealed partial class Neustart
{
    private bool _erstbildprobe;

    private async void Erstbildprobe(string ordner)
    {
        async Task Bild() => await ToSignal(RenderingServer.Singleton, RenderingServerInstance.SignalName.FramePostDraw);
        await Bild();
        // die Welt dahinter bewegt sich: sie bleibt weg, verglichen wird nur, was zur Anzeige gehoert
        GetViewport().Disable3D = true;
        _besten = BestenProbe();
        var voll = new Fortschritt { Level = _reihe.MitBonus.ToDictionary(k => k, _ => new LevelStand(true, 60, 20) { Karten = [0, 1, 2], Wissen = true }) };
        var karte = _alle.Values.SelectMany(l => l.Dinge).Where(d => d.Art == "karte").MaxBy(d => d.Text.Length)!;
        (string Name, Action Oeffnen)[] fenster =
        [
            ("Titel", () => _anzeige.Titelbild(_alle[_reihe.Alle[0]].Name, true, _woerter.Titel)),
            ("Anfangsbilder", () => _anzeige.Bilder(BilderVorlegen(true), () => { })),
            ("Pause", () => _anzeige.Tafel(Anzeige.Welche.Pause)),
            ("Levelauswahl", () => _anzeige.Karte(_reihe, voll, _alle)),
            ("Tablet", () => _anzeige.Lesen("Tablet", "„" + karte.Text + "“", LesenVorrat())),
            ("Ziel", () => _anzeige.Geschafft(_lauf, voll.Von(_kennung), (_reihe.Alle[1], _alle[_reihe.Alle[1]].Name), ("Angekommen!", ""), _woerter.Von(_kennung).Einsatzbuch, new(41.5, 38.2, 4, false), null, EndeVorrat())),
            ("Schlussbilder", () => _anzeige.Bilder(BilderVorlegen(false), () => { })),
            ("Nachwort", () => _anzeige.Nachwort(_woerter.Nachwort, () => { })),
            .. Enumerable.Range(0, 5).Select(r => ($"Einsatzbuch Reiter {r}", (Action)(() => _anzeige.Buch(_reihe, voll, _alle, _woerter, r, Listen())))),
        ];
        var (schritte, funde) = (0, 0);
        async Task Pruefen(string name, Action oeffnen, bool spaet)
        {
            // vor dem Rechenschritt des Spiels (so kommen Tasten, Maus und Finger an) oder danach, unmittelbar vor dem Zeichnen (so kommen Zeitgeber an)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (spaet)
            {
                await ToSignal(GetTree().CreateTimer(0.001), SceneTreeTimer.SignalName.Timeout);
            }
            oeffnen();
            await Bild();
            var (teile, bild) = (_anzeige.Teile(), GetViewport().GetTexture().GetImage());
            for (var i = 0; i < 5; i++)
            {
                await Bild();
            }
            var (spaeter, bildSpaeter) = (_anzeige.Teile(), GetViewport().GetTexture().GetImage());
            schritte++;
            var anders = spaeter.Where(t => !teile.TryGetValue(t.Key, out var alt) || alt != t.Value).Select(t => $"{t.Key}: {teile.GetValueOrDefault(t.Key, "fehlt")} statt {t.Value}")
                .Concat(teile.Keys.Except(spaeter.Keys).Select(k => k + ": nur im ersten Bild")).ToList();
            var (a, b) = (bild.GetData(), bildSpaeter.GetData());
            var punkte = a.Length != b.Length ? int.MaxValue : a.Zip(b).Count(p => Math.Abs(p.First - p.Second) > 8);
            if (anders.Count == 0 && punkte == 0)
            {
                return;
            }
            funde++;
            GD.Print($"ERSTBILD FEHLER {name}: {punkte} Farbwerte anders, {anders.Count} Teile anders{(anders.Count > 0 ? ", zuerst " + string.Join("; ", anders.Take(3)) : "")}");
            if (ordner.Length > 0)
            {
                bild.SavePng($"{ordner}/{funde:00}_erstes.png");
                bildSpaeter.SavePng($"{ordner}/{funde:00}_spaeter.png");
            }
        }
        // --nur Titel,Bild: nur Fenster, deren Name so anfaengt, damit sich die Probe in Teile zerlegen laesst („Bild“ = Seiten der Bildergeschichte)
        string[] nur = [.. OS.GetCmdlineUserArgs().SkipWhile(a => a != "--nur").Skip(1).Take(1).SelectMany(a => a.Split(','))];
        bool Dran(string name) => nur.Length == 0 || nur.Any(n => name.StartsWith(n, StringComparison.Ordinal));
        foreach (var (name, oeffnen) in fenster.Where(f => Dran(f.Name)))
        {
            foreach (var (vorher, davor) in fenster.Prepend(("dem Spiel", () => _anzeige.Tafel(Anzeige.Welche.Keine))))
            {
                foreach (var spaet in new[] { false, true })
                {
                    davor();
                    await Bild();
                    await Bild();
                    await Pruefen($"{name} nach {vorher}{(spaet ? ", spaet geoeffnet" : "")}", oeffnen, spaet);
                }
            }
        }
        // jede Seite der Bildergeschichte hat einen anderen Satz
        foreach (var anfang in new[] { true, false }.Where(_ => Dran("Bild")))
        {
            _anzeige.Bilder(BilderVorlegen(anfang), () => { });
            for (var i = 1; i < BilderVorlegen(anfang).Count; i++)
            {
                await Bild();
                await Pruefen($"{(anfang ? "Anfangsbild" : "Schlussbild")} {i + 1}", _anzeige.Umblaettern, i % 2 == 0);
            }
        }
        if (Dran("Schild"))
        {
            // eine Tafel der Spielwelt in einem eigenen kleinen Bild: schon das erste zeigt ihre Schrift
            var raum = new SubViewport { Size = new(640, 360), OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
            raum.AddChild(new Camera3D { Position = new(0, 3, 4), Current = true });
            AddChild(raum);
            await Bild();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            raum.AddChild(new ArkadeSchild(Geraet, [new("Springen", [ArkadeBelegung.Springen], "zweimal drücken")]));
            int Hell()
            {
                var b = raum.GetTexture().GetImage();
                return Enumerable.Range(0, b.GetWidth() * b.GetHeight()).Count(i => b.GetPixel(i % b.GetWidth(), i / b.GetWidth()) is { G: > 0.6f });
            }
            await Bild();
            var erst = Hell();
            for (var i = 0; i < 5; i++)
            {
                await Bild();
            }
            var danach = Hell();
            schritte++;
            // die ersten Bilder kommen noch ohne Verkleinerungsstufen, darum nicht punktgleich
            var gut = danach > 1000 && Math.Abs(erst - danach) < danach / 10;
            funde += gut ? 0 : 1;
            GD.Print($"ERSTBILD {(gut ? "gut" : "FEHLER")} Schild: {erst} helle Bildpunkte im ersten Bild, danach {danach}");
        }
        GD.Print($"ERSTBILDPROBE {(funde == 0 ? "gut" : "FEHLER")}: {schritte} Fenster geoeffnet, {funde} standen im ersten Bild anders da als danach");
        ArkadeEnde.Beenden(GetTree());
    }
}
