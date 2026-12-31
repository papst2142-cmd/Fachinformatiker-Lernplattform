using System.Globalization;
using Godot;
using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Nur mit <c>--knopfprobe Maus|Tasten|Controller|Finger</c> (Weisung ARK-95, Finger mit <c>--touch</c>): stellt jede Tafel in jedem Auswahlzustand her und
/// drueckt dort jeden Knopf mit echten Eingabe-Ereignissen. Mit Tasten und Controller wandert der Rahmen vom ersten Knopf aus Schritt fuer Schritt zum
/// Ziel; ist ein Knopf so nicht zu erreichen, ist das ein Fehler. Nach jedem Druck muss genau das eingetreten sein, was <see cref="Soll"/> verlangt.
/// Abschnitte werden dafuer auf zwei Meter gekuerzt und laufen dann durch den echten Ablauf bis zur Tafel. Zum Schluss geht es wirklich zurueck zur Halle.
/// <c>--knopfprobe-kaputt "Zustand|Knopf"</c> = Gegenprobe: dieser Knopf ist nur in diesem Zustand tot, die Probe muss rot werden.
/// Die Probe schreibt Spielstaende und laeuft darum nur mit leerem Speicherordner.
/// </summary>
public partial class LichtleiterSpiel
{
    private bool _knopfprobe, _knopfHalle;
    private string _knopfGeraet = "", _knopfKaputt = "", _tafelTitel = "";
    private int _verlassen, _knopfGut, _knopfSchritte;
    private readonly List<string> _knopfFehler = [];

    private void KnopfprobeBeginnen(string[] angaben)
    {
        if (Array.IndexOf(angaben, "--knopfprobe") is not (>= 0 and var i) || i + 1 >= angaben.Length)
        {
            return;
        }
        (_knopfprobe, _knopfGeraet) = (true, angaben[i + 1]);
        if (_knopfGeraet is not ("Maus" or "Tasten" or "Controller" or "Finger") || Kontext.Touch != (_knopfGeraet == "Finger" || (Kontext.Touch && _knopfGeraet == "Controller")))
        {
            throw new ArgumentException("--knopfprobe: Maus, Tasten, Controller oder Finger (Finger nur mit --touch)");
        }
        if (Array.IndexOf(angaben, "--knopfprobe-kaputt") is >= 0 and var k && k + 1 < angaben.Length)
        {
            _knopfKaputt = angaben[k + 1];
        }
        if (Godot.FileAccess.FileExists(Kontext.Speicherort + Bestwerte) || Godot.FileAccess.FileExists(Kontext.Speicherort + Reisestand))
        {
            throw new InvalidOperationException("--knopfprobe: im Speicherordner liegt schon ein Spielstand");
        }
        _anzeige.TafelOffen += t => _tafelTitel = t;
        ArkadeEingabe.EchtesGamepadFuerProbe = _ => true;
        Knopfprobe();
    }

    private async Task Bilder(int n)
    {
        for (var i = 0; i < n; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task<bool> Warten(Func<bool> bis, int bilder)
    {
        for (var i = 0; i < bilder && !bis(); i++)
        {
            await Bilder(1);
        }
        return bis();
    }

    private async void Knopfprobe()
    {
        await Warten(() => _bereit, 3000);
        // Knoepfe, Rahmen und Eingaben brauchen kein gemaltes Bild; ohne Malen dauert die Probe nur einen Bruchteil. Zum Schluss wird wieder gemalt.
        RenderingServer.RenderLoopEnabled = false;
        for (var a = JoyAxis.LeftX; a <= JoyAxis.TriggerRight; a++)
        {
            // wie ein echter Controller: alle Achsen melden sich zuerst in Ruhe
            ArkadeFesthalten.Senden(new InputEventJoypadMotion { Axis = a, AxisValue = 0 });
        }
        var zustaende = Zustaende();
        foreach (var (name, aufbau) in zustaende)
        {
            var anzahl = 1;
            for (var nr = 0; nr < anzahl; nr++)
            {
                Leeren();
                await aufbau();
                if (!await Warten(() => _anzeige.Visible && _anzeige.TafelSichtbar && !_laeuft, 200))
                {
                    _knopfFehler.Add($"{name}: die Tafel geht nicht auf");
                    break;
                }
                await Bilder(4);
                var knoepfe = _anzeige.KnopfKnoten().ToList();
                (anzahl, var text) = (knoepfe.Count, knoepfe[nr].GetChild<Label>(0).Text);
                if (nr == 0)
                {
                    GD.Print($"KNOPFPROBE Zustand {name}: Tafel „{_tafelTitel}“, Knoepfe {string.Join(" | ", knoepfe.Select(k => k.GetChild<Label>(0).Text))}");
                    if (!_anzeige.TafelImBild().Passt)
                    {
                        _knopfFehler.Add($"{name}: die Tafel ragt aus dem Bild");
                    }
                }
                await Druckprobe(name, text, knoepfe[nr]);
            }
        }
        await SchliessenProbe();
        await WissenImBild();
        var gut = _knopfFehler.Count == 0;
        foreach (var f in _knopfFehler)
        {
            GD.Print("KNOPFPROBE FEHLER " + f);
        }
        GD.Print($"KNOPFPROBE {(gut ? "gruen" : "ROT")} {_knopfGeraet}: {zustaende.Count} Zustaende, {_knopfGut} Knopfdruecke richtig, {_knopfFehler.Count} Fehler, {_knopfSchritte} Schritte des Rahmens");
        // jetzt wirklich zurueck zur Halle: der Wirt meldet dann „Beendet“ und beendet das Programm mit 0, das prueft knopfprobe.sh. Laeuft es nach 20 s noch, endet es mit 1
        RenderingServer.RenderLoopEnabled = true;
        Leeren();
        StartTafel();
        await Bilder(4);
        _knopfHalle = true;
        var baum = GetTree();
        baum.CreateTimer(20).Timeout += () => GodotEnde.Beenden(baum, 1);
        await Betaetigen(_anzeige.KnopfKnoten().Last());
    }

    private async Task Druckprobe(string zustand, string text, Button knopf)
    {
        var fehler = $"{zustand}, „{text}“: ";
        if (_tafelTitel == _texte["wissen_kopf"])
        {
            // die Wissen-Karte nimmt erst nach einer Sekunde (echte Uhr) einen Druck an: davor darf nichts geschehen
            if (_knopfKaputt.Length == 0 && await Betaetigen(knopf) is null && (_tafelTitel != _texte["wissen_kopf"] || _laeuft))
            {
                _knopfFehler.Add(fehler + "wirkt schon vor der Lesezeit");
                return;
            }
            var ab = Time.GetTicksMsec() + 1100;
            await Warten(() => Time.GetTicksMsec() > ab, 100000);
        }
        if (_knopfKaputt == zustand + "|" + text)
        {
            (knopf.MouseFilter, knopf.FocusMode) = (Control.MouseFilterEnum.Ignore, Control.FocusModeEnum.None);
        }
        var (was, ist) = Soll(text);
        if (await Betaetigen(knopf) is { } warum)
        {
            _knopfFehler.Add(fehler + warum);
            return;
        }
        if (await Warten(ist, 12))
        {
            _knopfGut++;
            return;
        }
        _knopfFehler.Add($"{fehler}erwartet {was}, ist aber Tafel „{_tafelTitel}“ {(_anzeige.TafelSichtbar ? "offen" : "zu")}, {(_laeuft ? "faehrt" : "steht")}, Abschnitt {_regeln!.Abschnitt.Nummer}, Etappe {_etappe}");
    }

    // ---------- Was jeder Knopf tun muss ----------

    private (string Was, Func<bool> Ist) Soll(string text)
    {
        var (titel, mission, etappe, hell, verlassen, sicht, lauf, werft, r) = (_tafelTitel, _mission, _etappe, _helligkeit, _verlassen, _bestenSicht, _lauf, _werftZiel, _regeln!);
        var (nummer, zeit) = (_missionen[mission].Abschnitt.Nummer, r.Zeit);
        var gespeichert = _allesOffen ? null : ReiseLesen();
        bool Tafel(string t) => !_laeuft && _anzeige.TafelSichtbar && _tafelTitel == t;
        bool Karte() => Tafel(_texte["titel"]) && _mission == mission && _etappe == 0;
        bool Faehrt(int n, bool ruhig) => _laeuft && !_anzeige.TafelSichtbar && _etappe == 0 && _regeln != r && _regeln!.Zeit < 1 && _regeln.Abschnitt.Nummer == n && _regeln.Ruhig == ruhig;
        bool Endlosfahrt(int n) => _laeuft && !_anzeige.TafelSichtbar && _etappe == n && _regeln != r && _regeln!.Ruhig;
        bool NeuesTeil() => _lauf.Teile.Count == lauf.Teile.Count + 1 && _ausbau.Teile.First(t => t.Kennung == _lauf.Teile[^1]).Name == text.Split(" · ")[0];

        if (text == _texte["zurueck"])
        {
            return ("zurueck zur Halle", () => _verlassen == verlassen + 1);
        }
        if (text == _texte["seekarte"])
        {
            return ("Seekarte mit demselben Abschnitt", Karte);
        }
        if (text == _texte["endlos"] || text == _texte["endlos_neu"] || (text == _texte["nochmal"] && titel == _texte["endlos_ende"]))
        {
            return ("neue Endlosfahrt, Etappe 1", () => Endlosfahrt(1));
        }
        if (Array.FindIndex(Helligkeiten, h => _texte[h] == text) >= 0)
        {
            var dann = (hell + 1) % Helligkeiten.Length;
            return ("naechste Helligkeit in Welt, Knopf und Spielstand", () => Tafel(titel) && _helligkeit == dann && _welt.Helligkeit == dann && _anzeige.Knoepfe().Any(k => k.Text == _texte[Helligkeiten[dann]])
                && Holen(Vorlieben, t => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, int>>(t)!)?["helligkeit"] == dann);
        }
        if (text == _texte["nochmal"] || text == _texte["neu"])
        {
            return ("derselbe Abschnitt von vorn", () => Faehrt(r.Abschnitt.Nummer, r.Ruhig));
        }
        if (titel == _texte["titel"])
        {
            if (text is "‹" or "›")
            {
                var meer = Reise.Meer(nummer) + (text == "›" ? 1 : -1);
                return ($"Seekarte, Meer {meer + 1}", () => Tafel(titel) && Reise.Meer(_missionen[_mission].Abschnitt.Nummer) == meer && _anzeige.Knoepfe().Any(k => k.Text == ((meer * Reise.JeMeer) + 1).ToString(CultureInfo.InvariantCulture)));
            }
            if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var station))
            {
                return ($"Abschnitt {station} gewaehlt", () => Tafel(titel) && _missionen[_mission].Abschnitt.Nummer == station && _welt is not null && _regeln!.Abschnitt.Nummer == station);
            }
            if (_missionen.Any(m => m.Abschnitt.Name == text))
            {
                return ($"„{text}“ gewaehlt", () => Tafel(titel) && _missionen[_mission].Abschnitt.Name == text && _regeln!.Abschnitt.Name == text);
            }
            if (text == _texte["ruhig"] || text == _texte["normal"])
            {
                var ruhig = text == _texte["ruhig"];
                return nummer <= Reise.JeMeer ? ($"Abschnitt {nummer} faehrt, {text}", () => Faehrt(nummer, ruhig) && _regeln!.Abschnitt.Name == _missionen[mission].Abschnitt.Name)
                    : ($"Werft fuer {nummer}, {text}", () => Tafel(_texte["werft"]) && _werftZiel == nummer && _lauf.Ruhig == ruhig && _lauf.Teile.Count == 0);
            }
            if (text == _texte["bestenliste"])
            {
                return ("Bestenliste des Abschnitts", () => Tafel(_texte["bestenliste"]) && _bestenSicht == (0, false, false));
            }
            if (gespeichert is not null && text == string.Format(_texte["fortsetzen"], gespeichert.Nummer, Station(gespeichert.Nummer).Name))
            {
                return gespeichert.Waehlen ? ("Teile-Wahl der gespeicherten Reise", () => Tafel(_texte["teil_titel"]) && _lauf.Nummer == gespeichert.Nummer && _lauf.Teile.SequenceEqual(gespeichert.Teile))
                    : ("gespeicherte Reise faehrt weiter", () => Faehrt(gespeichert.Nummer, gespeichert.Ruhig) && _lauf.Teile.SequenceEqual(gespeichert.Teile));
            }
        }
        if (titel == _texte["bestenliste"])
        {
            var (w, ru, z) = sicht;
            (int, bool, bool)? neu = text == _texte["besten_hier"] ? (0, ru, z) : text == _texte["besten_reise_knopf"] ? (1, ru, z) : text == _texte["besten_reise30_knopf"] ? (2, ru, z)
                : text == _texte["besten_endlos_knopf"] ? (3, ru, z) : text == string.Format(_texte["besten_stufe"], _texte[Stufe(!ru)]) ? (w, !ru, z)
                : text == _texte[z ? "besten_punkte_knopf" : "besten_zeit_knopf"] ? (w, ru, !z) : null;
            if (neu is { } n)
            {
                var (kopf, platz1) = ListeSoll(n);
                // Platz 1 steht als Text in der Tabelle: es ist wirklich die Liste, die der Knopf nennt; der Rahmen bleibt auf dem gedrueckten Knopf
                return ($"Liste „{kopf}“ mit {platz1}", () => Tafel(titel) && _bestenSicht == n && _anzeige.TafelTexte().Contains(kopf) && _anzeige.TafelTexte().Any(t => t.Contains(platz1, StringComparison.Ordinal))
                    && GetViewport().GuiGetFocusOwner() is Button { } b && _anzeige.KnopfKnoten().Contains(b));
            }
        }
        if (titel == _texte["pause"] && text == _texte["weiter"])
        {
            return ("derselbe Abschnitt laeuft weiter", () => _laeuft && !_anzeige.TafelSichtbar && _regeln == r && _etappe == etappe && r.Zeit > zeit);
        }
        if (titel == _texte["teil_titel"])
        {
            return ($"Teil eingebaut, Abschnitt {lauf.Nummer} faehrt", () => NeuesTeil() && Faehrt(lauf.Nummer, lauf.Ruhig));
        }
        if (titel == _texte["werft"])
        {
            return lauf.Nummer < werft ? ("Teil eingebaut, naechste Wahl", () => NeuesTeil() && Tafel(titel) && _lauf.Nummer == lauf.Nummer + 1) : ($"Teil eingebaut, Abschnitt {werft} faehrt", () => NeuesTeil() && Faehrt(werft, lauf.Ruhig));
        }
        if (etappe > 0 && titel == string.Format(_texte["etappe_geschafft"], etappe))
        {
            return ($"Teil eingebaut, Etappe {etappe + 1}", () => NeuesTeil() && Endlosfahrt(etappe + 1));
        }
        if (titel == _texte["wissen_kopf"] && nummer < Reise.Stationen && text == string.Format(_texte["weiter_nach"], nummer + 1, Station(nummer + 1).Name))
        {
            return ($"Teile-Wahl vor {nummer + 1}", () => Tafel(_texte["teil_titel"]) && _lauf.Nummer == nummer + 1);
        }
        if (text == _texte["weiter"] && titel != _texte["wissen_kopf"])
        {
            return ("Wissen-Karte", () => Tafel(_texte["wissen_kopf"]));
        }
        return ("nichts Bekanntes: dieser Knopf fehlt in der Probe", () => false);
    }

    /// <summary>Kopfzeile und Platz 1 einer leeren Liste, aus den Bestwerten des Pakets gerechnet, nicht aus der Tafel.</summary>
    private (string Kopf, string Platz1) ListeSoll((int Was, bool Ruhig, bool Zeit) s)
    {
        var a = _missionen[_mission].Abschnitt;
        var stufe = Stufe(s.Ruhig);
        var kopf = s.Was switch
        {
            0 => string.Format(_texte["besten_abschnitt"], a.Nummer, a.Name, _texte[stufe]),
            1 => string.Format(_texte["besten_reise"], _texte[stufe]),
            2 => string.Format(_texte["besten_reise30"], _texte[stufe]),
            _ => _texte["endlos"],
        };
        var zeit = s is { Was: < 3, Zeit: true };
        var b = s.Was switch
        {
            0 => _b.GetProperty("abschnitte").GetProperty(_missionen[_mission].Datei + "_" + stufe).GetProperty(zeit ? "zeit" : "punkte").GetDouble(),
            3 => _b.GetProperty("endlos").GetDouble(),
            _ => _b.GetProperty((s.Was == 1 ? "reise40_" : "reise_") + (zeit ? "" : "punkte_") + stufe).GetDouble(),
        };
        return (s.Was == 3 ? kopf : kopf + " · " + _texte[zeit ? "besten_nach_zeit" : "besten_nach_punkten"], zeit ? ArkadeBestenliste.Text(b * 1.25, ArkadeWertung.Zeit) : ArkadeBestenliste.Text(b * 0.8, ArkadeWertung.Punkte));
    }

    // ---------- Druecken ----------

    /// <summary>Drueckt den Knopf mit dem Geraet der Probe; null = gedrueckt, sonst warum es nicht ging.</summary>
    private async Task<string?> Betaetigen(Button knopf)
    {
        if (_knopfGeraet is "Maus" or "Finger")
        {
            await Tippen(knopf.GetGlobalRect().GetCenter());
            return null;
        }
        if (GetViewport().GuiGetFocusOwner() is not Button { } start || !_anzeige.KnopfKnoten().Contains(start))
        {
            return "kein Knopf der Tafel hat den Rahmen";
        }
        if (Weg(start, knopf) is not { } weg)
        {
            return "mit dem Rahmen nicht zu erreichen";
        }
        foreach (var (seite, ziel) in weg)
        {
            await Schieben(seite, _knopfSchritte++ % 2 == 0);
            if (GetViewport().GuiGetFocusOwner() != ziel)
            {
                return "der Rahmen springt anders als erwartet";
            }
        }
        await Taste(Key.Enter, JoyButton.A);
        return null;
    }

    /// <summary>Kuerzester Weg des Rahmens, so wie Godot ihn von Knopf zu Knopf setzt.</summary>
    private static List<(Side, Control)>? Weg(Control von, Control nach)
    {
        var her = new Dictionary<Control, (Control Von, Side Seite)?> { [von] = null };
        var offen = new Queue<Control>([von]);
        while (offen.TryDequeue(out var hier))
        {
            if (hier == nach)
            {
                List<(Side, Control)> weg = [];
                for (var c = nach; her[c] is { } s; c = s.Von)
                {
                    weg.Insert(0, (s.Seite, c));
                }
                return weg;
            }
            foreach (var seite in new[] { Side.Top, Side.Bottom, Side.Left, Side.Right })
            {
                if (hier.FindValidFocusNeighbor(seite) is { } n && her.TryAdd(n, (hier, seite)))
                {
                    offen.Enqueue(n);
                }
            }
        }
        return null;
    }

    /// <param name="stick">Controller: linker Stick statt Steuerkreuz (die Probe wechselt ab).</param>
    private async Task Schieben(Side seite, bool stick)
    {
        if (_knopfGeraet == "Controller" && stick)
        {
            var (achse, wert) = seite switch { Side.Left => (JoyAxis.LeftX, -1f), Side.Right => (JoyAxis.LeftX, 1f), Side.Top => (JoyAxis.LeftY, -1f), _ => (JoyAxis.LeftY, 1f) };
            ArkadeFesthalten.Senden(new InputEventJoypadMotion { Axis = achse, AxisValue = wert });
            await Bilder(2);
            ArkadeFesthalten.Senden(new InputEventJoypadMotion { Axis = achse, AxisValue = 0 });
            await Bilder(2);
            return;
        }
        var (taste, kreuz) = seite switch { Side.Left => (Key.Left, JoyButton.DpadLeft), Side.Right => (Key.Right, JoyButton.DpadRight), Side.Top => (Key.Up, JoyButton.DpadUp), _ => (Key.Down, JoyButton.DpadDown) };
        await Taste(taste, kreuz);
    }

    private async Task Taste(Key taste, JoyButton knopf)
    {
        foreach (var an in new[] { true, false })
        {
            ArkadeFesthalten.Senden(_knopfGeraet == "Controller" ? new InputEventJoypadButton { ButtonIndex = knopf, Pressed = an } : new InputEventKey { Keycode = taste, PhysicalKeycode = taste, Pressed = an });
            await Bilder(2);
        }
    }

    private async Task Tippen(Vector2 ort)
    {
        if (_knopfGeraet == "Maus")
        {
            ArkadeFesthalten.Senden(new InputEventMouseMotion { Position = ort, GlobalPosition = ort, Relative = new Vector2(9, 0) });
            await Bilder(2);
        }
        foreach (var an in new[] { true, false })
        {
            ArkadeFesthalten.Senden(_knopfGeraet == "Finger" ? new InputEventScreenTouch { Index = 0, Pressed = an, Position = ort }
                : new InputEventMouseButton { ButtonIndex = MouseButton.Left, ButtonMask = an ? MouseButtonMask.Left : 0, Pressed = an, Position = ort, GlobalPosition = ort });
            await Bilder(2);
        }
    }

    // ---------- Zustaende ----------

    private void Leeren()
    {
        (_laeuft, _endeIn, _etappe, _mit, _werftZiel, _gezaehlt, _helligkeit) = (false, -1, 0, null, 0, true, 0);
        (_allesOffen, _lauf, _besten, _bestenSicht) = (true, new Lauf(), new(), default);
        Ablegen<Lauf>(Reisestand, null);
        Ablegen<Dictionary<string, int>>(Bestwerte, null);
        Ablegen<Dictionary<string, int>>(Vorlieben, null);
        // ohne Fahrt: sonst zaehlte die vorige Probe noch mit
        MissionWaehlen(0);
    }

    private int Mission(int nummer) => _missionen.FindIndex(m => m.Abschnitt.Nummer == nummer);

    private List<(string Name, Func<Task> Aufbau)> Zustaende()
    {
        List<(string, Func<Task>)> z = [];
        void Dazu(string name, Action tun) => z.Add((name, () =>
        {
            tun();
            return Task.CompletedTask;
        }));
        void Start(int nummer)
        {
            MissionWaehlen(Mission(nummer));
            StartTafel();
        }

        Dazu("Start, erster Start", () =>
        {
            _allesOffen = false;
            StartTafel();
        });
        foreach (var waehlen in new[] { false, true })
        {
            Dazu("Start, Reise bei 5 gespeichert" + (waehlen ? ", Teil offen" : ""), () =>
            {
                _allesOffen = false;
                Ablegen(Reisestand, new Lauf { Nummer = 5, Start = 1, Zufall = 7, Ruhig = waehlen, Waehlen = waehlen, Teile = waehlen ? [.. _ausbau.Teile.Take(3).Select(t => t.Kennung)] : [.. _ausbau.Teile.Take(4).Select(t => t.Kennung)] });
                Start(5);
            });
        }
        for (var meer = 0; meer < Reise.Stationen / Reise.JeMeer; meer++)
        {
            foreach (var nummer in new[] { (meer * Reise.JeMeer) + 1, (meer * Reise.JeMeer) + 6, (meer + 1) * Reise.JeMeer })
            {
                Dazu($"Start, alles offen, {nummer} gewaehlt", () => Start(nummer));
            }
        }
        Dazu("Start, Riff bei Nacht gewaehlt", () =>
        {
            MissionWaehlen(_missionen.FindLastIndex(m => m.Abschnitt.Nummer == 1));
            StartTafel();
        });
        foreach (var hell in new[] { 1, 2 })
        {
            Dazu($"Start, Helligkeit {hell + 1} von 3", () =>
            {
                _helligkeit = hell;
                Start(1);
            });
        }
        foreach (var nummer in new[] { 1, 40 })
        {
            foreach (var (was, ruhig, zeit) in from w in Enumerable.Range(0, 4) from r in new[] { false, true } from t in new[] { false, true } where nummer == 1 || w == 0 select (w, r, t))
            {
                Dazu($"Bestenliste ab {nummer}: Liste {was}, {Stufe(ruhig)}, {(zeit ? "Zeit" : "Punkte")}", () =>
                {
                    MissionWaehlen(Mission(nummer));
                    _bestenSicht = (was, ruhig, zeit);
                    BestenTafel();
                });
            }
        }
        foreach (var (nummer, ruhig) in new[] { (1, true), (12, false), (40, false) })
        {
            z.Add(($"Pause in {nummer}, {Stufe(ruhig)}", async () =>
            {
                _lauf = new Lauf { Nummer = nummer, Ruhig = ruhig, Start = nummer };
                MissionWaehlen(Mission(nummer));
                Neu(ruhig);
                await PauseDruecken();
            }));
        }
        foreach (var hell in new[] { 1, 2 })
        {
            z.Add(($"Pause, Helligkeit {hell + 1} von 3", async () =>
            {
                _helligkeit = hell;
                MissionWaehlen(0);
                Neu(true);
                await PauseDruecken();
            }));
        }
        z.Add(("Pause in der Endlosfahrt", async () =>
        {
            EndlosBeginnen();
            await PauseDruecken();
        }));
        z.Add(("Pause, Controller getrennt", async () =>
        {
            Neu(true);
            await Bilder(5);
            ControllerWechsel(0, false);
        }));
        foreach (var (nummer, ruhig) in new[] { (1, true), (12, false), (40, true) })
        {
            z.Add(($"Verloren in {nummer}, {Stufe(ruhig)}", () => ZuEnde(nummer, ruhig, false)));
        }
        foreach (var (nummer, ruhig) in new[] { (1, true), (2, false), (10, false), (20, true), (30, false), (40, true) })
        {
            z.Add(($"Ergebnis nach {nummer}, {Stufe(ruhig)}", () => ZuEnde(nummer, ruhig, true)));
            z.Add(($"Wissen nach {nummer}, {Stufe(ruhig)}", async () =>
            {
                await ZuEnde(nummer, ruhig, true);
                // „Weiter“ selbst prueft der Zustand Ergebnis
                _anzeige.KnopfKnoten().First().EmitSignal(BaseButton.SignalName.Pressed);
            }));
        }
        // Teile-Wahl: erstes Teil, zweite Stufe, Gold, je mit den Teilen, die man bis dahin hat
        foreach (var nummer in new[] { 2, 17, 35, 40 })
        {
            Dazu($"Teile-Wahl vor {nummer}", () =>
            {
                var alle = _ausbau.Teile.Select(t => t.Kennung).ToList();
                Fortsetzen(new Lauf { Nummer = nummer, Start = 1, Zufall = nummer, Waehlen = true, Teile = [.. Enumerable.Range(0, nummer - 2).Select(i => alle[i % alle.Count])] });
            });
        }
        Dazu("Werft, erstes Teil", () =>
        {
            MissionWaehlen(Mission(12));
            Losfahren(false);
        });
        Dazu("Werft, letztes Teil", () =>
        {
            MissionWaehlen(Mission(12));
            Losfahren(true);
            _lauf = _lauf with { Nummer = 12, Teile = [.. _ausbau.Teile.Take(10).Select(t => t.Kennung)] };
            TeilWaehlen();
        });
        foreach (var etappe in new[] { 1, 7 })
        {
            z.Add(($"Etappe {etappe} geschafft", () => EtappeEnde(etappe, true)));
            z.Add(($"Ende der Endlosfahrt in Etappe {etappe}", () => EtappeEnde(etappe, false)));
        }
        return z;
    }

    /// <summary>Kurze Fahrt, dann Pause mit dem Geraet der Probe: Maus und Finger tippen oben auf das Feld mit dem Namen, sonst Esc oder Start.</summary>
    private async Task PauseDruecken()
    {
        await Bilder(20);
        if (_knopfGeraet is "Maus" or "Finger")
        {
            await Tippen(_anzeige.FingerOrt("pause"));
        }
        else
        {
            await Taste(Key.Escape, JoyButton.Start);
        }
    }

    /// <summary>Der auf zwei Meter gekuerzte Abschnitt: geschafft ohne alles, verloren mit einem Bruch und nur noch einem Balken.</summary>
    private void Verkuerzen(bool ruhig, bool geschafft)
    {
        var a = _regeln!.Abschnitt with { Laenge = 2, Vorkommen = geschafft ? [] : [new Vorkommen { Art = "bruch", Meter = 1 }] };
        _regeln = new Regeln(a, _werte, ruhig, geschafft ? null : (1, 50));
        (_laeuft, _rest, _schritt, _endeIn, _gezaehlt) = (true, 0, 0, -1, false);
        _anzeige.TafelWeg();
    }

    private async Task ZuEnde(int nummer, bool ruhig, bool geschafft)
    {
        // wie in einer echten Reise: die Karte ist nur bis hierher offen
        _allesOffen = false;
        MissionWaehlen(Mission(nummer));
        _lauf = new Lauf { Nummer = nummer, Ruhig = ruhig, Start = 1, Zufall = 3, Zeit = 100, Punkte = 1000 };
        Verkuerzen(ruhig, geschafft);
        if (geschafft && _regeln!.Abschnitt.Kueste)
        {
            await Warten(() => _kueste is { Zeit: > 1.2f }, 600);
            if (_knopfGeraet is "Maus" or "Finger")
            {
                await Tippen(GetViewport().GetVisibleRect().Size / 2);
            }
            else
            {
                await Taste(Key.Enter, JoyButton.A);
            }
            if (_kueste is null || !_anzeige.Visible)
            {
                _knopfFehler.Add($"Schlussbild nach {nummer}: laesst sich nicht ueberspringen");
            }
        }
        await Warten(() => _anzeige.Visible && _anzeige.TafelSichtbar && !_laeuft, 900);
    }

    private async Task EtappeEnde(int etappe, bool geschafft)
    {
        EndlosBeginnen();
        _etappe = etappe;
        Verkuerzen(true, geschafft);
        await Warten(() => _anzeige.TafelSichtbar && !_laeuft, 600);
    }

    /// <summary>Alle Wissen-Karten, nicht nur die der Druckprobe: jeder Satz ist anders lang, jede Karte muss mit allen Knoepfen ins Bild passen.</summary>
    private async Task WissenImBild()
    {
        for (var nummer = 1; nummer <= Reise.Stationen; nummer++)
        {
            Leeren();
            await ZuEnde(nummer, nummer % 2 == 0, true);
            _anzeige.KnopfKnoten().First().EmitSignal(BaseButton.SignalName.Pressed);
            await Bilder(4);
            var passt = _tafelTitel == _texte["wissen_kopf"] && _anzeige.TafelImBild().Passt;
            _knopfGut += passt ? 1 : 0;
            if (!passt)
            {
                _knopfFehler.Add($"Wissen-Karte {nummer} ragt aus dem Bild");
            }
        }
    }

    /// <summary>Pause wieder schliessen ohne Knopf (Esc, Start oder B) und ein gesperrter Abschnitt, der nichts tun darf.</summary>
    private async Task SchliessenProbe()
    {
        void Merke(string was, bool gut)
        {
            _knopfGut += gut ? 1 : 0;
            if (!gut)
            {
                _knopfFehler.Add(was);
            }
        }
        if (_knopfGeraet is "Tasten" or "Controller")
        {
            foreach (var (name, taste, knopf) in new[] { ("Esc oder Start", Key.Escape, JoyButton.Start), ("Esc oder B", Key.Escape, JoyButton.B) })
            {
                Leeren();
                Neu(true);
                await PauseDruecken();
                var war = !_laeuft && _anzeige.TafelSichtbar;
                await Taste(taste, knopf);
                Merke("Pause schliessen mit " + name, war && _laeuft && !_anzeige.TafelSichtbar);
            }
        }
        else
        {
            Leeren();
            _allesOffen = false;
            StartTafel();
            await Bilder(4);
            var gesperrt = _anzeige.GesperrteKnoepfe().Where(b => b.GetChild<Label>(0).Text is "2" or "10").ToList();
            foreach (var b in gesperrt)
            {
                await Tippen(b.GetGlobalRect().GetCenter());
            }
            Merke("gesperrte Abschnitte 2 und 10 bleiben gesperrt", gesperrt.Count == 2 && _mission == 0 && !_laeuft && _tafelTitel == _texte["titel"]);
        }
    }
}
