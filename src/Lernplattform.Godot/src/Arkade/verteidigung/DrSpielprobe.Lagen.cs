using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>Alle Lagen, in denen ein Knopf zu sehen sein kann, und die Proben darauf (AE-64: kein Knopf ohne Wirkung, in keinem Auswahlzustand).</summary>
public sealed partial class DrSpielprobe
{
    /// <summary><paramref name="Gilt"/> stellt sicher, dass die Lage auch wirklich da ist: sonst wuerde sie ohne ihre Knoepfe gruen.</summary>
    private sealed record Lage(string Name, Action Herstellen, Func<bool> Gilt);

    /// <summary>Stellt jede Lage direkt her; geprueft wird erst, was danach von Hand gedrueckt wird.</summary>
    private Lage[] Lagen()
    {
        DrSim S() => _s.Sim!;
        void Neu(string mission = "wilds_2") => _s.Starten(mission, mission == "prolog" ? "aris" : "veyra");
        void Sockel(int nr)
        {
            _s.Steuerung.Schauen(S().Karte.Sockel[nr]);
            _s.Steuerung.Laufen(1);
            _s.Druck(_s.Steuerung.Schirm(S().Karte.Sockel[nr], 0.3f));
        }
        bool Gewaehlt(string? art, int stufe = 0) => _s.Sockel == 6 && S().Tuerme[6]?.Art == art && (art is null || S().Tuerme[6]!.Stufe == stufe);
        void Schritte(int n)
        {
            for (var i = 0; i < n && !S().Vorbei; i++)
            {
                S().Schritt();
                S().Ereignisse.Clear();
            }
        }
        void Turm(string art, int stufe)
        {
            S().SchenkenFuerProbe(2000);
            S().Bauen(6, art);
            for (var i = 1; i < stufe; i++)
            {
                S().Ausbauen(6);
            }
        }
        void Laeuft()
        {
            Neu();
            S().WelleRufen();
            Schritte(30 * 13);
        }
        void Kampf()
        {
            Neu();
            S().SchenkenFuerProbe(3000);
            foreach (var (sockel, art, stufe) in DrRegelprobe.Bauplan("wilds_2"))
            {
                _ = stufe == 1 ? S().Bauen(sockel, art) : S().Ausbauen(sockel);
            }
            while (S().Welle < 6)
            {
                S().WelleRufen();
                Schritte(1);
            }
            Schritte(30 * 7);
        }
        void Sieg(string mission)
        {
            Neu(mission);
            S().SchenkenFuerProbe(20_000);
            for (var i = 0; i < S().Tuerme.Length; i++)
            {
                S().Bauen(i, i % 3 == 2 && S().Mission.Tuerme.Contains("wache") ? "wache" : "kristall");
                S().Ausbauen(i);
                S().Ausbauen(i);
            }
            while (!S().Vorbei)
            {
                S().WelleRufen();
                Schritte(30);
            }
        }
        void Punkt(string mission, int sonst = 0) => _s.Ausloesen($"punkt:{(mission.Length > 0 ? _s.Insel!.Punkte.ToList().FindIndex(p => p.Mission == mission) : sonst)}");
        void Karte()
        {
            _s.Ausloesen("karte");
        }
        return
        [
            new("Bauzeit", () => Neu(), () => S().Phase == DrPhase.Bauzeit && _s.Sockel < 0),
            new("Sockel frei", () => { Neu(); Sockel(6); }, () => Gewaehlt(null)),
            new("Sockel frei, wenig Geld", () => { Neu(); S().Bauen(0, "gift"); S().Bauen(1, "kanone"); S().Bauen(2, "wache"); Sockel(6); }, () => Gewaehlt(null) && S().Kristalle < 80),
            new("Turm Stufe I", () => { Neu(); Turm("gift", 1); Sockel(6); }, () => Gewaehlt("gift", 0)),
            new("Turm Stufe III", () => { Neu(); Turm("wache", 3); Sockel(6); }, () => Gewaehlt("wache", 2)),
            new("Drache gewählt", () => { Neu(); _s.Ausloesen("drache"); }, () => _s.DracheGewaehlt && _s.Sockel < 0),
            new("Drache und Sockel", () => { Neu(); _s.Ausloesen("drache"); Sockel(6); }, () => _s.DracheGewaehlt && Gewaehlt(null)),
            new("Pause", () => { Neu(); _s.Ausloesen("pause"); }, () => _s.Pause && _s.Sockel < 0),
            new("Pause mit Sockel", () => { Neu(); _s.Ausloesen("pause"); Sockel(6); }, () => _s.Pause && Gewaehlt(null)),
            new("Welle kommt an", () => { Neu(); S().WelleRufen(); Schritte(20); }, () => S().Welle == 1 && !S().WelleRufbar),
            new("Welle läuft", Laeuft, () => S().Welle == 1 && S().Wesen.Count > 0),
            new("Welle läuft, Turm gewählt", () => { Laeuft(); Turm("kristall", 2); Sockel(6); }, () => S().Wesen.Count > 0 && Gewaehlt("kristall", 1)),
            new("Drachenruf zielt", () => { Laeuft(); _s.Ausloesen("ruf"); }, () => _s.Zielen),
            new("Drachenruf lädt", () => { Laeuft(); S().Rufen(S().DracheOrt); }, () => S().FaehigkeitRest > 0),
            new("Letzte Welle", () => { Neu("prolog"); for (var i = 0; i < 6; i++) { S().WelleRufen(); while (!S().WelleRufbar && S().Welle < 6 && !S().Vorbei) { Schritte(1); } } }, () => S().Welle == 6 && !S().Vorbei),
            new("Selbst fliegen", () => { Laeuft(); _s.Ausloesen("direkt"); }, () => _s.Fliegt && !_s.Pause),
            new("Selbst fliegen, Pause", () => { Laeuft(); _s.Ausloesen("direkt"); _s.Ausloesen("pause"); }, () => _s.Steuerung.Direkt && _s.Pause),
            new("Mitten im Kampf", Kampf, () => S().Wesen.Count > 8 && !S().Vorbei),
            new("Selbst fliegen im Kampf", () => { Kampf(); _s.Ausloesen("direkt"); }, () => _s.Fliegt && S().Wesen.Count > 8),
            new("Menü", () => { Laeuft(); _s.Ausloesen("menue"); }, () => _s.Seite == DrSeite.Menue),
            new("Bedienung aus dem Menü", () => { Laeuft(); _s.Ausloesen("menue"); _s.Ausloesen("bedienung"); }, () => _s.Seite == DrSeite.Bedienung && _s.Sim is not null),
            new("Chronik aus dem Menü", () => { Laeuft(); _s.Ausloesen("menue"); _s.Ausloesen("chronik"); }, () => _s.Seite == DrSeite.Chronik && _s.Sim is not null),
            new("Karte, Mission frei", () => { Karte(); Punkt("wilds_1"); }, () => _s.Seite == DrSeite.Karte && _s.Punkt.Mission == "wilds_1" && _s.Meldung.Noch <= 0),
            new("Karte, Prolog", () => { Karte(); Punkt("prolog"); }, () => _s.Seite == DrSeite.Karte && _s.Punkt.Mission == "prolog"),
            new("Karte, kommt später", () => { Karte(); Punkt("", 20); }, () => _s.Seite == DrSeite.Karte && _s.Punkt.Mission.Length == 0),
            new("Bedienung", () => { Karte(); _s.Ausloesen("bedienung"); }, () => _s.Seite == DrSeite.Bedienung && _s.Sim is null),
            new("Chronik", () => { Karte(); _s.Ausloesen("chronik"); }, () => _s.Seite == DrSeite.Chronik && _s.Sim is null),
            new("Bestenlisten", () => { Karte(); _s.Ausloesen("listen"); }, () => _s.Seite == DrSeite.Listen),
            new("Sieg Mission 1", () => Sieg("wilds_1"), () => _s.Seite == DrSeite.Ende && S().Phase == DrPhase.Sieg),
            new("Sieg Mission 2", () => Sieg("wilds_2"), () => _s.Seite == DrSeite.Ende && S().Phase == DrPhase.Sieg),
            new("Niederlage", () => { Neu("wilds_1"); while (!S().Vorbei) { S().WelleRufen(); Schritte(30); } }, () => _s.Seite == DrSeite.Ende && S().Phase == DrPhase.Niederlage),
        ];
    }

    private async Task Herstellen(Lage l)
    {
        l.Herstellen();
        // nach dem Ende der Mission kommt die Endetafel erst nach einem Augenblick
        for (var i = 0; i < 90 && l.Name is "Sieg Mission 1" or "Sieg Mission 2" or "Niederlage" && _s.Seite != DrSeite.Ende; i++)
        {
            await Bild();
        }
        await Bild(2);
        if (!l.Gilt())
        {
            throw new InvalidOperationException($"Lage {l.Name} ist nicht hergestellt: {Zustand()}");
        }
    }

    /// <summary>Alles, was ein Knopf aendern kann.</summary>
    private string Zustand() => string.Join(" ", _s.Seite, _s.Pause, _s.Tempo, _s.Sockel, _s.Bauart, _s.DracheGewaehlt, _s.Zielen, _s.Steuerung.Direkt, _s.Blatt, _s.Punkt, _s.Kommandant,
        _s.Sim?.GetHashCode(), _s.Sim?.Welle, string.Join(",", _s.Sim?.Tuerme.Select(t => t is null ? "-" : t.Art + t.Stufe) ?? []));

    /// <summary>Was dieser Knopf bewirken muss, geprueft am Zustand davor und danach.</summary>
    private Func<bool> Wirkung(string id, ArkadeGeraet.Art hand)
    {
        var (was, wert) = id.Split(':', 2) is [var a, var b] ? (a, b) : (id, "");
        var s = _s;
        var (sim, sockel, pause, tempo, drache, zielen, direkt, welle, seite) = (s.Sim, s.Sockel, s.Pause, s.Tempo, s.DracheGewaehlt, s.Zielen, s.Steuerung.Direkt, s.Sim?.Welle ?? 0, s.Seite);
        var stufe = sockel >= 0 ? sim!.Tuerme[sockel]?.Stufe ?? -1 : -1;
        var bauart = s.Bauart;
        var ausKarte = sim is null;
        return was switch
        {
            "pause" => () => s.Pause != pause,
            "tempo" => () => s.Tempo != tempo,
            "welle" => () => sim!.Welle == welle + 1,
            "drache" => () => s.DracheGewaehlt != drache,
            "ruf" => () => direkt ? sim!.FaehigkeitRest > 0 : s.Zielen != zielen,
            "direkt" => () => s.Steuerung.Direkt != direkt,
            "angriff" => () => sim!.Geschosse.Any(g => g.Direkt),
            "sockel_zu" => () => s.Sockel < 0,
            "bau" => () => hand == ArkadeGeraet.Art.Finger ? s.Bauart == wert && sim!.Tuerme[sockel] is null : sim!.Tuerme[sockel]?.Art == wert,
            "bauen" => () => sim!.Tuerme[sockel]?.Art == bauart,
            "ausbauen" => () => sim!.Tuerme[sockel]?.Stufe == stufe + 1,
            "verkaufen" => () => sim!.Tuerme[sockel] is null,
            "menue" => () => s.Seite == DrSeite.Menue,
            "weiter" => () => s.FeldFrei && !s.Pause,
            "schliessen" => () => s.Seite == (ausKarte ? DrSeite.Karte : DrSeite.Menue),
            "bedienung" => () => s.Seite == DrSeite.Bedienung,
            "chronik" => () => s.Seite == DrSeite.Chronik,
            "listen" => () => s.Seite == DrSeite.Listen,
            "blatt" => () => $"{s.Blatt}" == wert,
            "punkt" => () => $"{s.Insel!.Punkte.ToList().IndexOf(s.Punkt)}" == wert,
            "kommandant" => () => s.Kommandant == wert,
            "starten" => () => s.FeldFrei && s.Mission == s.Punkt.Mission,
            "neu" => () => s.FeldFrei && s.Sim != sim && s.Sim!.Zeit < 1,
            "karte" => () => s.Seite == DrSeite.Karte && s.Sim is null,
            "naechste" => () => s.Seite == DrSeite.Karte && s.Punkt.Mission == s.Stand.Reihe[s.Stand.Reihe.ToList().IndexOf(s.Mission) + 1],
            _ => () => false,
        };
    }

    /// <summary>
    /// Drueckt „Beenden“ auf der Karte und tut danach nichts mehr: das Programm muss von selbst enden. Ob es das tut, misst der Aufrufer von
    /// aussen (Gegenprobe: <c>--endbildschirm</c>, dann bleibt es offen). <c>--hand maus|controller|finger</c>, <c>--lage</c> = Name der Lage davor.
    /// </summary>
    private async Task NurBeenden()
    {
        var art = Angabe("--hand", "maus");
        DrHand hand = art switch { "controller" => new DrControllerHand(_s, false), "finger" => new DrFingerHand(_s, false), _ => new DrMausHand(_s) };
        await AusStart(new DrMausHand(_s));
        ControllerRuht();
        var davor = Angabe("--lage", "");
        foreach (var l in Lagen().Where(l => l.Name == davor).Append(Lagen().First(l => l.Name == "Karte, Prolog")))
        {
            await Herstellen(l);
            await Umschalten(hand);
            await Bild(30);
        }
        _zuEnde = true;
        RenderingServer.RenderLoopEnabled = true;
        GD.Print($"SPIELPROBE druecke Beenden mit {art}, {_fehler} Fehler");
        if (!await hand.Knopf("beenden"))
        {
            GD.Print("FEHLER: Beenden ist nicht zu erreichen");
        }
    }

    private async Task Knoepfe()
    {
        var art = Angabe("--hand", "maus");
        DrHand hand = art switch { "controller" => new DrControllerHand(_s, false), "finger" => new DrFingerHand(_s, false), _ => new DrMausHand(_s) };
        await AusStart(new DrMausHand(_s));
        ControllerRuht();
        foreach (var m in new[] { "prolog", "wilds_1" })
        {
            _s.Stand.Geschafft(m, 2, 300);
        }
        if (_gegen)
        {
            // so sah der Fehler in TP2 von Teil A aus: ein Knopf tat bei gewaehltem Turm nichts
            _s.TaubFuerProbe = id => id == "welle" && _s.Sockel >= 0;
        }
        var (gedrueckt, lagen) = (0, 0);
        // --teil 0/3: nur jede dritte Lage ab der ersten, damit mehrere Laeufe sich die Arbeit teilen
        var teil = Angabe("--teil", "0/1").Split('/').Select(int.Parse).ToArray();
        // --nur A,B: nur Lagen, deren Name so anfaengt (ohne Leerzeichen); --liste: nur aufschreiben, welche Knoepfe es je Lage gibt
        var nur = Angabe("--nur", "").Split(',');
        var liste = OS.GetCmdlineUserArgs().Contains("--liste");
        foreach (var l in Lagen().Where((l, i) => i % teil[1] == teil[0] && nur.Any(n => l.Name.Replace(" ", "").StartsWith(n, StringComparison.Ordinal))))
        {
            await Herstellen(l);
            await Umschalten(hand);
            lagen++;
            GD.Print($"SPIELPROBE Lage {l.Name}");
            // die 41 Punkte der Karte werden einmal alle gedrueckt, sonst nur die der Missionen
            var ids = _s.Anzeige.Knoepfe.Where(k => k.Id.Length > 0 && k.Id != "beenden" && (!k.Id.StartsWith("punkt:", StringComparison.Ordinal) || l.Name == "Karte, Prolog")).Select(k => k.Id).Distinct().ToList();
            var maus = hand.Art != ArkadeGeraet.Art.Finger;
            if (maus && _s.Fliegt)
            {
                ids = [];   // die Maus dreht die Kamera, der Zeiger ist weg: es gelten die Tasten darunter
            }
            if (liste)
            {
                var tasten = _s.FeldFrei && maus ? string.Join(" ", DrSteuerung.Tasten.Select(t => t.Knopf)) : "";
                GD.Print($"SPIELPROBE LISTE {art} | {l.Name} | {string.Join(" ", ids.Select(i => _s.Anzeige.Knoepfe.First(k => k.Id == i).Aktiv ? i : $"({i})"))} | {tasten}");
                continue;
            }
            foreach (var (id, kurz) in ids.Select(i => (i, false)).Concat(_s.FeldFrei && maus ? DrSteuerung.Tasten.Select(t => (t.Knopf, true)) : []))
            {
                if (!id.StartsWith("punkt:", StringComparison.Ordinal))
                {
                    await Herstellen(l);
                    await Umschalten(hand);
                }
                var knopf = _s.Anzeige.Knoepfe.FirstOrDefault(k => k.Id == id);
                var wirkt = Wirkung(id, hand.Art);
                var vorher = Zustand();
                if (kurz)
                {
                    await hand.Kurz(id);
                }
                else if (!await hand.Knopf(id))
                {
                    Zeile($"FEHLER: {l.Name}: {id} ist nicht zu erreichen");
                    continue;
                }
                await Bild();
                gedrueckt++;
                var gut = knopf.Aktiv ? wirkt() : Zustand() == vorher && _s.Meldung.Noch > 1;
                if (!gut)
                {
                    Zeile($"FEHLER: {l.Name}: {id}{(kurz ? " (Taste)" : "")} {(knopf.Aktiv ? "wirkt nicht" : "ist grau, sagt aber nicht warum oder wirkt doch")} [{vorher}] auf [{Zustand()}]");
                }
            }
            await Feld(l, hand);
        }
        // zuletzt „Beenden“: danach raeumt der Wirt das Spiel samt dieser Probe weg, das Ergebnis kommt deshalb schon mit dem Signal
        await Herstellen(Lagen().First(l => l.Name == "Karte, Prolog"));
        await Umschalten(hand);
        _s.Beendet += _ =>
        {
            GD.Print("SPIELPROBE Beenden gibt an den Wirt zurueck: gruen");
            Urteil();
            Schluss();
        };
        await hand.Knopf("beenden");
        await Bild(5);
        if (IsInsideTree() && !_zuEnde)
        {
            Zeile("FEHLER: Beenden wirkt nicht");
            Urteil();
        }
        void Urteil() => Pruefen($"Jeder Knopf in jeder Lage mit {art}", _fehler == 0, $"{lagen} Lagen, {gedrueckt} Drucke");
    }

    /// <summary>In jeder Lage des freien Felds: anderer freier Sockel, belegter Sockel und freier Boden tun, was sie sollen.</summary>
    private async Task Feld(Lage l, DrHand hand)
    {
        await Herstellen(l);
        await Umschalten(hand);
        if (!_s.FeldFrei || _s.Steuerung.Direkt || _s.Sim!.Vorbei)
        {
            return;
        }
        foreach (var belegt in new[] { false, true })
        {
            await Herstellen(l);
            await Umschalten(hand);
            var sim = _s.Sim!;
            if (belegt)
            {
                sim.SchenkenFuerProbe(500);
                sim.Bauen(3, "bogen");
            }
            var frei = !_s.Zielen;
            var nr = Enumerable.Range(0, sim.Tuerme.Length).Where(i => sim.Tuerme[i] is not null == belegt && i != _s.Sockel && Sichtbar(_s.Steuerung.Schirm(sim.Karte.Sockel[i], 0.3f))
                && _s.Steuerung.Unter(_s.Steuerung.Schirm(sim.Karte.Sockel[i], 0.3f)).Sockel == i).Append(-1).First();
            if (nr < 0)
            {
                continue;
            }
            await hand.Druck(_s.Steuerung.Schirm(sim.Karte.Sockel[nr], 0.3f));
            await Bild();
            if (frei ? _s.Sockel != nr : _s.Zielen)
            {
                Zeile($"FEHLER: {l.Name}: Sockel {nr} ({(belegt ? "belegt" : "frei")}) angeklickt, gewaehlt ist {_s.Sockel}, Zielen {_s.Zielen}");
            }
        }
        await Herstellen(l);
        await Umschalten(hand);
        var (drache, ziel) = (_s.DracheGewaehlt, _s.Sim!.DracheZiel);
        await hand.Abbrechen();
        if (_s.Sockel >= 0 && !drache)
        {
            Zeile($"FEHLER: {l.Name}: Zurueck schliesst die Turm-Tafel nicht");
        }
    }

    /// <summary>Das Geraet meldet sich, ohne etwas zu druecken.</summary>
    private async Task Umschalten(DrHand hand)
    {
        switch (hand.Art)
        {
            case ArkadeGeraet.Art.Finger:
                ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = 5, Position = new Vector2(2, 2), Pressed = true });
                await Bild();
                ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = 5, Position = new Vector2(2, 2), Pressed = false, Canceled = true });
                break;
            case ArkadeGeraet.Art.Controller:
                ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.LeftX, AxisValue = 0 });
                ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.LeftX, AxisValue = 0.6f });
                await Bild();
                ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.LeftX, AxisValue = 0 });
                break;
            default:
                ArkadeFesthalten.Senden(new InputEventMouseMotion { Position = new Vector2(2, 2), GlobalPosition = new Vector2(2, 2), Relative = new Vector2(9, 0) });
                break;
        }
        await Bild(2);
        if (_s.Hand != hand.Art)
        {
            throw new InvalidOperationException($"Geraet ist {_s.Hand} statt {hand.Art}");
        }
    }

    // ---------------- Tafeln
    /// <summary>Jeder Text passt in seinen Platz, jeder Knopf liegt ganz im Bild, frei zugaenglich und auf keinem anderen.</summary>
    private async Task Tafeln()
    {
        var w = _s.Werte;
        if (_gegen)
        {
            w.Elemente["kristall"] = "Kristall aus dem allertiefsten Berg";
        }
        var anzahl = 0;
        void Lies(string name)
        {
            anzahl++;
            var bild = new Rect2(Vector2.Zero, _s.Anzeige.Flaeche).Grow(0.5f);
            var alle = _s.Anzeige.Knoepfe.Where(k => k.Id.Length > 0).ToList();
            foreach (var k in alle)
            {
                if (!bild.Encloses(k.Ort))
                {
                    Zeile($"FEHLER: {name}: {k.Id} liegt nicht ganz im Bild ({k.Ort})");
                }
                if (_s.Anzeige.KnopfBei(k.Ort.GetCenter() * _s.Anzeige.Mass)?.Id != k.Id)
                {
                    Zeile($"FEHLER: {name}: {k.Id} ist verdeckt");
                }
            }
            for (var i = 0; i < alle.Count; i++)
            {
                for (var j = i + 1; j < alle.Count; j++)
                {
                    var rund = alle[i].Rund && alle[j].Rund;
                    if (rund ? alle[i].Ort.GetCenter().DistanceTo(alle[j].Ort.GetCenter()) < (alle[i].Ort.Size.X + alle[j].Ort.Size.X) * 0.46f : alle[i].Ort.Grow(-2).Intersects(alle[j].Ort))
                    {
                        Zeile($"FEHLER: {name}: {alle[i].Id} und {alle[j].Id} liegen aufeinander");
                    }
                }
            }
        }
        Lies("Starttafel");
        _s.Ausloesen("los");
        for (var voll = 0; voll < 2; voll++)
        {
            foreach (var hand in new DrHand[] { new DrMausHand(_s), new DrControllerHand(_s, false), new DrFingerHand(_s, false) })
            {
                foreach (var l in Lagen())
                {
                    await Herstellen(l);
                    await Umschalten(hand);
                    if (_s.Sim is { } sim)
                    {
                        sim.SchenkenFuerProbe(voll * 3000);
                        await Bild();
                    }
                    Lies($"{l.Name} ({hand.Art})");
                    // jede Seite der Tafel und jeder Turm der Auswahl
                    foreach (var id in _s.Anzeige.Knoepfe.Select(k => k.Id).Where(i => i.StartsWith("blatt:", StringComparison.Ordinal) || i.StartsWith("punkt:", StringComparison.Ordinal) || (i.StartsWith("bau:", StringComparison.Ordinal) && hand.Art == ArkadeGeraet.Art.Finger)).Distinct().ToList())
                    {
                        _s.Ausloesen(id);
                        await Bild(2);
                        Lies($"{l.Name} {id} ({hand.Art})");
                    }
                }
            }
            // zweiter Durchgang: lange Zahlen, alle Sterne, alle Zeilen der Chronik offen
            foreach (var a in _s.Wesenarten)
            {
                for (var i = _s.Stand.Begegnungen(a); i < 1234; i++)
                {
                    _s.Stand.Begegnen(a);
                }
            }
            foreach (var m in _s.Stand.Reihe)
            {
                _s.Stand.Anfangen(m);
                _s.Stand.Geschafft(m, 3, _s.Stand.Bestwert(m) * 1.1);
            }
        }
        // jedes Wesen unter dem Zeiger, jeder Turm in jeder Stufe
        Pruefen("Alle Texte passen in ihre Tafeln", _s.Anzeige.ZuLang.Count == 0, _s.Anzeige.ZuLang.Count == 0 ? $"{anzahl} Ansichten, {_s.Anzeige.Flaeche}" : string.Join(" | ", _s.Anzeige.ZuLang.Take(8)));
    }

    // ---------------- Bilder
    private async Task Bilder()
    {
        var ziel = Angabe("--ziel", "/tmp/w/bilder");
        var nur = Angabe("--nur", "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        var art = Angabe("--hand", "maus");
        DrHand hand = art switch { "controller" => new DrControllerHand(_s, false), "finger" => new DrFingerHand(_s, false), _ => new DrMausHand(_s) };
        DirAccess.MakeDirRecursiveAbsolute(ziel);
        if (nur.Length == 0 || nur.Contains("Start"))
        {
            await Ablegen($"{ziel}/{art}_Start.png");
        }
        _s.Ausloesen("los");
        foreach (var m in new[] { "prolog", "wilds_1" })
        {
            _s.Stand.Geschafft(m, 2, 150);
        }
        foreach (var a in _s.Wesenarten.Take(2))
        {
            for (var i = 0; i < 16; i++)
            {
                _s.Stand.Begegnen(a);
            }
        }
        foreach (var l in Lagen().Where(l => nur.Length == 0 || nur.Any(n => l.Name.Replace(" ", "").Replace(",", "").StartsWith(n, StringComparison.OrdinalIgnoreCase))))
        {
            await Herstellen(l);
            await Umschalten(hand);
            await Bild(8);
            await Ablegen($"{ziel}/{art}_{l.Name.Replace(" ", "").Replace(",", "_")}.png");
        }
    }

    private async Task Ablegen(string datei)
    {
        for (var i = 0; i < 3; i++)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }
        GetViewport().GetTexture().GetImage().SavePng(datei);
        var (d, a) = (Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame), Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
        Zeile($"{(d > GrenzeDreiecke || a > GrenzeAufrufe ? "FEHLER: " : "SPIELPROBE ")}BILD {datei.GetFile()} {d} Dreiecke, {a} Aufrufe, davon Anzeige {RenderingServer.ViewportGetRenderInfo(GetViewport().GetViewportRid(), RenderingServer.ViewportRenderInfoType.Canvas, RenderingServer.ViewportRenderInfo.DrawCallsInFrame)}");
    }
}
