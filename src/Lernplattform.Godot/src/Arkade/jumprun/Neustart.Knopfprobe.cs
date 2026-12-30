using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisung ARK-95: <c>--knopfprobe [--nur Teil,Teil]</c> bedient jeden Knopf jedes Fensters in jedem Zustand mit Maus, Tastatur (Enter und Leertaste),
/// Controller (Steuerkreuz und Stick) und Finger. Alles sind echte Ereignisse durch Godots Eingabe: der Zeiger faehrt hin und klickt, der Rahmen wandert mit
/// den Pfeilen vom Startknopf bis zum Ziel, der Finger tippt. Danach muss der ganze Stand stimmen (Fenster, Level, neuer oder alter Lauf, Einstellungen, Reiter,
/// Seite), und der Druck darf im Spiel nicht nachwirken (kein Sprung, kein Schuss). Graue Knoepfe duerfen nichts tun und nicht erreichbar sein.
/// Dazu Esc, B und Start in jedem Fenster, das Rollen langer Texte und die Aktion an jeder Art von Ding. Das Spiel laeuft dabei wie bei Nico
/// (<see cref="Probe"/> ist aus), darum mit eigenem Speicherordner starten. Teile: Titel, Bilder, Spiel, Pause, Auswahl, Ende, Lesen, Buch, Nachwort, Rollen, Aktion.
/// </summary>
public sealed partial class Neustart
{
    private bool _knopfprobe;
    private int _verlassen;

    private enum Womit { Maus, Enter, Leertaste, Steuerkreuz, Stick, Finger }

    /// <summary>Alles, was ein Druck aendern kann.</summary>
    /// <param name="Neu">Laeuft ein neuer Lauf?</param>
    /// <param name="Geschafft">Steht hinter dem Fenster ein geschafftes Level?</param>
    private sealed record KnopfStand(Anzeige.Welche Fenster, string Level, bool Neu, bool Begonnen, bool Geschafft, bool Ruhig, bool Halten, int Reiter, int Seite, int Verlassen);

    /// <param name="sichtbar"><c>--sichtbar</c>: fuer Videos mit Bild und so langsam, wie ein Mensch drueckt.</param>
    private async void Knopfprobe(string nur, bool sichtbar)
    {
        string[] teile = nur.Split(',', StringSplitOptions.RemoveEmptyEntries);
        ArkadeEingabe.EchtesGamepadFuerProbe = _ => true;
        // geprueft wird die Bedienung: ohne die Welt dahinter laufen die Bilder schnell genug fuer tausende Schritte
        GetViewport().Disable3D = !sichtbar;
        RenderingServer.RenderLoopEnabled = sichtbar;
        Engine.MaxFps = sichtbar ? 60 : 200;
        var (gut, fehler, liste) = (0, 0, new SortedDictionary<string, (int Gut, int Fehler)>(StringComparer.Ordinal));
        var leer = new Fortschritt();
        Fortschritt Geschafft(IEnumerable<string> level) => new() { Level = level.ToDictionary(k => k, _ => new LevelStand(true, 60, 20) { Karten = [0, 1, 2], Wissen = true }) };
        var teil = Geschafft(_reihe.Alle.Take(12));
        var fast = Geschafft(_reihe.MitBonus.Where(k => k != _reihe.Alle[^1]));
        var voll = Geschafft(_reihe.MitBonus);
        var finale = _reihe.Alle[^1];
        Lauf alterLauf = _lauf;

        async Task Bilder(int n)
        {
            for (var i = 0; i < (sichtbar && n > 1 ? n * 5 : n); i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        async Task Warten(double s)
        {
            await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
            await Bilder(2);
        }
        void Merke(string was, Womit? w, string schlecht)
        {
            var e = liste.GetValueOrDefault(was);
            liste[was] = schlecht.Length == 0 ? (e.Gut + 1, e.Fehler) : (e.Gut, e.Fehler + 1);
            (gut, fehler) = schlecht.Length == 0 ? (gut + 1, fehler) : (gut, fehler + 1);
            if (schlecht.Length > 0)
            {
                GD.Print($"KNOPF FEHLER: {was}{(w is { } x ? ", " + x : "")}: {schlecht}");
            }
        }
        KnopfStand Jetzt() => new(_anzeige.Offen, _kennung, !ReferenceEquals(_lauf, alterLauf), _begonnen, _lauf.Geschafft, _einstellung.Ruhig, Halten, _anzeige.ReiterOffen, _anzeige.SeiteOffen, _verlassen);

        // ---------- Eingaben ----------
        static void Taste(Key k, bool an) => ArkadeFesthalten.Senden(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = an });
        static void Knopf(JoyButton b, bool an) => ArkadeFesthalten.Senden(new InputEventJoypadButton { ButtonIndex = b, Pressed = an });
        static void Achse(JoyAxis a, float w)
        {
            // eine echte Hand schiebt den Stick durch die Mitte: erst damit gilt die Achse als lebendig (ArkadeEingabe.AchseGesehen)
            foreach (var wert in w == 0 ? new[] { 0f } : [0.1f * w, w])
            {
                ArkadeFesthalten.Senden(new InputEventJoypadMotion { Axis = a, AxisValue = wert });
            }
        }
        void Zeiger(Vector2 ort)
        {
            GetViewport().WarpMouse(ort);
            // zwei Schritte: erst der zweite ist fuer das Spiel eine Bewegung der Hand (ArkadeGeraet.MausWeg)
            foreach (var weg in new[] { new Vector2(-4, 0), Vector2.Zero })
            {
                ArkadeFesthalten.Senden(new InputEventMouseMotion { Position = ort + weg, GlobalPosition = ort + weg, Relative = new(4, 0) });
            }
        }
        static void Klick(Vector2 ort, bool an) => ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = an, Position = ort, GlobalPosition = ort, ButtonMask = an ? MouseButtonMask.Left : 0 });
        static void Finger(Vector2 ort, bool an) => ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = 0, Pressed = an, Position = ort });
        async Task Druck(Action<bool> was)
        {
            was(true);
            await Bilder(2);
            was(false);
            await Bilder(2);
        }
        static void Richtung(Womit w, Side s, bool an)
        {
            switch (w)
            {
                case Womit.Steuerkreuz:
                    Knopf(s switch { Side.Left => JoyButton.DpadLeft, Side.Right => JoyButton.DpadRight, Side.Top => JoyButton.DpadUp, _ => JoyButton.DpadDown }, an);
                    break;
                case Womit.Stick:
                    Achse(s is Side.Left or Side.Right ? JoyAxis.LeftX : JoyAxis.LeftY, !an ? 0 : s is Side.Left or Side.Top ? -1 : 1);
                    break;
                default:
                    Taste(s switch { Side.Left => Key.Left, Side.Right => Key.Right, Side.Top => Key.Up, _ => Key.Down }, an);
                    break;
            }
        }
        // der Rahmen wandert mit echten Richtungen zum Knopf; was Godot als Nachbarn nennt, die Taste aber nicht erreicht, gilt als gesperrt
        async Task<bool> Hin(Button ziel, Womit w)
        {
            var gesperrt = new HashSet<(Control, Side)>();
            for (var schritt = 0; schritt < 300; schritt++)
            {
                if (GetViewport().GuiGetFocusOwner() is not { } von)
                {
                    return false;
                }
                if (von == ziel)
                {
                    return true;
                }
                var (woher, offen) = (new Dictionary<Control, (Control Von, Side Wohin)>(), new Queue<Control>([von]));
                while (offen.Count > 0 && !woher.ContainsKey(ziel))
                {
                    var c = offen.Dequeue();
                    foreach (var s in new[] { Side.Bottom, Side.Top, Side.Right, Side.Left })
                    {
                        if (!gesperrt.Contains((c, s)) && c.FindValidFocusNeighbor(s) is { } n && n != von && woher.TryAdd(n, (c, s)))
                        {
                            offen.Enqueue(n);
                        }
                    }
                }
                if (!woher.ContainsKey(ziel))
                {
                    return false;
                }
                Control erster = ziel;
                while (woher[erster].Von != von)
                {
                    erster = woher[erster].Von;
                }
                var seite = woher[erster].Wohin;
                await Druck(an => Richtung(w, seite, an));
                if (GetViewport().GuiGetFocusOwner() != erster)
                {
                    gesperrt.Add((von, seite));
                }
            }
            return false;
        }

        // ---------- Was ein Knopf tun soll ----------
        KnopfStand Soll(KnopfStand s, string was, bool buchAusAuswahl)
        {
            var spielen = s with { Fenster = Anzeige.Welche.Keine, Begonnen = true, Reiter = -1, Seite = -1 };
            KnopfStand NachBildern() => s.Geschafft ? s with { Fenster = Anzeige.Welche.Nachwort, Seite = -1 } : spielen;
            KnopfStand Zurueck() => s.Fenster == Anzeige.Welche.Buch
                ? s with { Fenster = buchAusAuswahl ? Anzeige.Welche.Auswahl : Anzeige.Welche.Pause, Reiter = -1 }
                : s with { Fenster = s.Geschafft ? Anzeige.Welche.Ende : s.Begonnen ? Anzeige.Welche.Pause : Anzeige.Welche.Titel };
            if (was.StartsWith("Level ", StringComparison.Ordinal))
            {
                return spielen with { Level = was[6..], Neu = true, Geschafft = false };
            }
            if (was.StartsWith("Reiter ", StringComparison.Ordinal))
            {
                return s with { Reiter = was[^1] - '0' };
            }
            return was switch
            {
                "Weiter" => s.Fenster switch
                {
                    Anzeige.Welche.Titel when _fortschritt.Level.Count == 0 => s with { Fenster = Anzeige.Welche.Bilder, Seite = 0 },
                    Anzeige.Welche.Nachwort => s with { Fenster = Anzeige.Welche.Ende },
                    _ => spielen,
                },
                "Umblaettern" => s.Seite < 3 ? s with { Seite = s.Seite + 1 } : NachBildern(),
                "Ueberspringen" => NachBildern(),
                "Nochmal" => spielen with { Neu = true, Geschafft = false },
                "Naechstes" => spielen with { Level = _reihe.Alle.SkipWhile(k => k != s.Level).Skip(1).First(), Neu = true, Geschafft = false },
                "Auswahl" => s with { Fenster = Anzeige.Welche.Auswahl },
                "Buch" => s with { Fenster = Anzeige.Welche.Buch, Reiter = 0 },
                "Ruhig" => s with { Ruhig = !s.Ruhig },
                "Halten" => s with { Halten = !s.Halten },
                "Verlassen" => s with { Verlassen = s.Verlassen + 1 },
                "Zurueck" => Zurueck(),
                // Esc, B und Start: schliessen, was offen ist; am Titel und auf der Tafel im Ziel gibt es nichts, wohin man zurueck koennte
                "Schliessen" => s.Fenster switch
                {
                    Anzeige.Welche.Keine => s with { Fenster = Anzeige.Welche.Pause },
                    Anzeige.Welche.Pause or Anzeige.Welche.Lesen => spielen,
                    Anzeige.Welche.Auswahl or Anzeige.Welche.Buch => Zurueck(),
                    Anzeige.Welche.Bilder => NachBildern(),
                    Anzeige.Welche.Nachwort => s with { Fenster = Anzeige.Welche.Ende },
                    _ => s,
                },
                _ => s,
            };
        }
        HashSet<string> Knoepfe(KnopfStand s) => s.Fenster switch
        {
            Anzeige.Welche.Titel => [.. _reihe.Alle.Any(k => _fortschritt.Von(k).Geschafft) ? new[] { "Auswahl" } : [], "Weiter", "Ruhig", "Verlassen"],
            Anzeige.Welche.Auswahl => [.. _reihe.MitBonus.Where(k => _fortschritt.Frei(_reihe, k)).Select(k => "Level " + k), "Buch", "Zurueck"],
            Anzeige.Welche.Pause => ["Weiter", "Nochmal", "Auswahl", "Buch", "Ruhig", "Halten", "Verlassen"],
            Anzeige.Welche.Ende => [.. _reihe.Alle.SkipWhile(k => k != s.Level).Skip(1).Any() ? new[] { "Naechstes" } : [], "Nochmal", "Auswahl", "Verlassen"],
            Anzeige.Welche.Bilder => ["Umblaettern", "Ueberspringen"],
            Anzeige.Welche.Lesen or Anzeige.Welche.Nachwort => ["Weiter"],
            Anzeige.Welche.Buch => [.. Enumerable.Range(0, 5).Where(i => i != 3 || _fortschritt.Von(finale).Geschafft).Select(i => "Reiter " + i), "Zurueck"],
            _ => [],
        };

        // ---------- Zustaende herstellen ----------
        async Task Grund(Fortschritt f, string kennung, bool begonnen, bool ruhig = false, bool halten = true)
        {
            (_fortschritt, _einstellung) = (f, new() { Ruhig = ruhig, Halten = halten });
            if (_kennung != kennung)
            {
                _kennung = kennung;
                Aufbauen();
            }
            Neu();
            _begonnen = begonnen;
            _anzeige.Einstellen(ruhig, halten);
            alterLauf = _lauf;
            await Bilder(1);
        }
        void InsZiel() => (_lauf.Geschafft, _ende) = (true, EndeTafel);

        // jeder Knopf des Fensters mit jedem Geraet, dazu Esc, B und Start
        async Task Fenster(string name, Func<Task> herstellen, bool buchAusAuswahl = false, Func<string, bool>? nurKnopf = null, IReadOnlyList<Womit>? womit = null)
        {
            await herstellen();
            await Bilder(3);
            var da = _anzeige.Knopfliste().Where(e => e.Da).Select(e => e.Name).ToHashSet();
            var soll = Knoepfe(Jetzt());
            Merke(name + ": Knoepfe", null, da.SetEquals(soll) ? "" : $"da sind {string.Join(", ", da.Except(soll).Select(k => "zu viel " + k).Concat(soll.Except(da).Select(k => "es fehlt " + k)))}");
            var alle = _anzeige.Knopfliste().Select(e => (e.Name, e.Da)).Where(e => nurKnopf?.Invoke(e.Name) ?? true).ToList();
            async Task Einmal(string knopf, bool erreichbar, Womit w, Func<Task<string>> druecken)
            {
                await herstellen();
                await Bilder(3);
                var vor = Jetzt();
                var ziel = erreichbar ? Soll(vor, knopf, buchAusAuswahl) : vor;
                var schlecht = await druecken();
                await Bilder(3);
                var nach = Jetzt();
                if (schlecht.Length == 0 && nach != ziel)
                {
                    schlecht = $"soll {ziel}, ist {nach}";
                }
                var (h, r, wahl) = (_anzeige.Einstellungstext.Contains("gedrückt halten"), _anzeige.Einstellungstext.Contains("Ruhig"), Laden());
                if (schlecht.Length == 0 && (h != Halten || r != _einstellung.Ruhig || (knopf is "Ruhig" or "Halten" && erreichbar && wahl != _einstellung)))
                {
                    schlecht = $"Einstellung steht falsch da oder wurde nicht gespeichert: {_anzeige.Einstellungstext}, gilt {_einstellung}, gespeichert {wahl}";
                }
                if (schlecht.Length == 0 && nach.Fenster == Anzeige.Welche.Keine)
                {
                    // der Druck wirkt im Spiel nicht nach
                    var (schuesse, waffe, sprang) = (_abgefeuert, _lauf.WaffeNr, false);
                    var bis = _zeit + 0.35f;
                    while (_zeit < bis)
                    {
                        await Bilder(1);
                        sprang |= _springen || _aktion;
                    }
                    schlecht = sprang ? "danach springt oder handelt die Figur" : _abgefeuert > schuesse || _dauerfeuer ? "danach schießt die Figur" : _lauf.WaffeNr != waffe ? "danach wechselt die Waffe" : "";
                }
                Merke($"{name}: {knopf}{(erreichbar ? "" : " (grau)")}", w, schlecht);
            }
            foreach (var (knopf, erreichbar) in alle)
            {
                foreach (var w in womit ?? Enum.GetValues<Womit>())
                {
                    await Einmal(knopf, erreichbar, w, async () =>
                    {
                        var b = _anzeige.Knopfliste().First(e => e.Name == knopf).Knopf;
                        var mitte = b.GetGlobalRect().GetCenter();
                        switch (w)
                        {
                            case Womit.Maus:
                                Zeiger(mitte);
                                await Bilder(2);
                                await Druck(an => Klick(mitte, an));
                                return "";
                            case Womit.Finger:
                                await Druck(an => Finger(mitte, an));
                                return "";
                        }
                        if (await Hin(b, w) != erreichbar)
                        {
                            return erreichbar ? $"mit den Richtungen nicht zu erreichen, der Rahmen steht auf {(GetViewport().GuiGetFocusOwner() as Button)?.Text.Split('\n')[0] ?? "nichts"}" : "ist grau, bekommt aber den Rahmen";
                        }
                        if (erreichbar)
                        {
                            await Druck(an =>
                            {
                                if (w is Womit.Enter or Womit.Leertaste)
                                {
                                    Taste(w == Womit.Enter ? Key.Enter : Key.Space, an);
                                }
                                else
                                {
                                    Knopf(JoyButton.A, an);
                                }
                            });
                        }
                        return "";
                    });
                }
            }
            if (nurKnopf is null)
            {
                foreach (var (taste, w, druecken) in new (string, Womit, Action<bool>)[] { ("Esc", Womit.Enter, an => Taste(Key.Escape, an)), ("B", Womit.Steuerkreuz, an => Knopf(JoyButton.B, an)), ("Start", Womit.Steuerkreuz, an => Knopf(JoyButton.Start, an)) })
                {
                    // im Spiel hat B keine Aufgabe und darf nichts tun
                    await Einmal(taste == "B" && name == "Spiel" ? "B ohne Aufgabe" : "Schliessen", true, w, async () => { await Druck(druecken); return ""; });
                }
            }
        }
        bool Mit(string t) => teile.Length == 0 || teile.Contains(t);

        await Warten(0.5);
        if (Mit("Titel"))
        {
            await Fenster("Titel, erster Start", async () => { await Grund(leer, _reihe.Alle[0], false); Titelbild(); });
            await Fenster("Titel, zwoelf Level geschafft", async () => { await Grund(teil, _reihe.Alle[12], false, ruhig: true); Titelbild(); });
            await Fenster("Titel, alles geschafft", async () => { await Grund(voll, finale, false); Titelbild(); });
        }
        if (Mit("Bilder"))
        {
            for (var seite = 0; seite < 4; seite++)
            {
                foreach (var anfang in new[] { true, false })
                {
                    var nr = seite;
                    await Fenster($"{(anfang ? "Anfangsbild" : "Schlussbild")} {nr + 1}", async () =>
                    {
                        await Grund(anfang ? leer : voll, anfang ? _reihe.Alle[0] : finale, !anfang);
                        if (!anfang)
                        {
                            InsZiel();
                        }
                        BilderZeigen(anfang, anfang ? Los : () => _anzeige.Nachwort(_woerter.Nachwort, EndeZeigen));
                        for (var i = 0; i < nr; i++)
                        {
                            _anzeige.Umblaettern();
                        }
                    });
                }
            }
        }
        if (Mit("Spiel"))
        {
            await Fenster("Spiel", async () => { await Grund(teil, "1-2", true); await Warten(0.2); });
            // der Knopf II: mit dem Finger immer, mit der Maus, solange sie nicht zielt
            foreach (var w in new[] { Womit.Finger, Womit.Maus })
            {
                await Grund(teil, "1-2", true);
                await Druck(an => Taste(Key.Down, an));
                Geraet.MausAus();
                if (w == Womit.Finger)
                {
                    // die erste Beruehrung holt die Bildschirmknoepfe
                    await Druck(an => Finger(new(300, 200), an));
                }
                await Bilder(3);
                var vor = Jetzt();
                var ort = _anzeige.Ort(ArkadeBelegung.Pause);
                await Druck(an => { if (w == Womit.Finger) { Finger(ort, an); } else { Klick(ort, an); } });
                await Bilder(3);
                var nach = Jetzt();
                Merke("Spiel: Knopf II", w, nach == vor with { Fenster = Anzeige.Welche.Pause } ? "" : "ist " + nach);
            }
        }
        if (Mit("Pause"))
        {
            foreach (var (ruhig, halten) in new[] { (false, false), (false, true), (true, false), (true, true) })
            {
                await Fenster($"Pause ({(ruhig ? "Ruhig" : "Normal")}, {(halten ? "halten" : "antippen")})", async () => { await Grund(teil, "1-2", true, ruhig, halten); Pause(true); });
            }
        }
        if (teile.Length == 0 || teile.Any(t => t.StartsWith("Auswahl", StringComparison.Ordinal)))
        {
            foreach (var (woher, begonnen, ziel) in new[] { ("Titel", false, false), ("Pause", true, false), ("Ziel", true, true) })
            {
                foreach (var (nr, stand, f, kennung) in new[] { (1, "ein Level", Geschafft(_reihe.Alle.Take(1)), "1-1"), (2, "zwoelf Level", teil, "1-2"), (3, "alles", voll, "1-2") })
                {
                    // „AuswahlTitel3b“ = nur jedes vierte Level, ab dem zweiten; die Knoepfe ohne Level gehoeren zu a
                    var viertel = "abcd".IndexOf(teile.FirstOrDefault(t => t.Length == woher.Length + 9 && t.StartsWith($"Auswahl{woher}{nr}", StringComparison.Ordinal))?[^1] ?? 'x');
                    if (Mit("Auswahl") || Mit("Auswahl" + woher) || Mit($"Auswahl{woher}{nr}") || viertel >= 0)
                    {
                        string[] reihe = [.. _reihe.MitBonus];
                        await Fenster($"Auswahl aus {woher}, {stand}", async () =>
                        {
                            await Grund(f, kennung, begonnen);
                            if (ziel)
                            {
                                InsZiel();
                            }
                            _anzeige.Karte(_reihe, _fortschritt, _alle, Bestzeit);
                        }, nurKnopf: viertel < 0 ? null : n => Math.Max(0, Array.FindIndex(reihe, k => n == "Level " + k)) % 4 == viertel);
                    }
                }
            }
        }
        if (Mit("Ende"))
        {
            foreach (var k in new[] { "1-1", _reihe.Welten[0].Level[^1], _reihe.Welten[1].Bonus, finale })
            {
                await Fenster("Ziel " + k, async () => { await Grund(voll, k, true); InsZiel(); EndeZeigen(); });
            }
            var geraete = Enum.GetValues<Womit>();
            foreach (var (k, i) in _reihe.Alle.SkipLast(1).Select((k, i) => (k, i)))
            {
                await Fenster("Ziel " + k, async () => { await Grund(voll, k, true); InsZiel(); EndeZeigen(); }, nurKnopf: n => n == "Naechstes", womit: [geraete[i % geraete.Length]]);
            }
            // der echte Weg: am Ende des Finales kommen Dunkel, Neustart, Schlussbilder, Nachwort und Tafel von selbst
            await Grund(voll, finale, true);
            (_lauf.Geschafft, _ende) = (true, 0);
            for (var i = 0; i < 40 && _anzeige.Offen == Anzeige.Welche.Keine; i++)
            {
                await Warten(0.5);
            }
            var folge = new List<string> { Jetzt().Fenster.ToString() };
            for (var i = 0; i < 6; i++)
            {
                await Druck(an => Knopf(JoyButton.A, an));
                await Bilder(3);
                folge.Add(Jetzt().Fenster + (Jetzt().Seite >= 0 ? " " + Jetzt().Seite : ""));
            }
            Merke("Finale: Bilder, Nachwort, Tafel", Womit.Steuerkreuz, string.Join(",", folge) is "Bilder,Bilder 1,Bilder 2,Bilder 3,Nachwort,Ende,Auswahl" ? "" : string.Join(",", folge));
        }
        if (Mit("Lesen"))
        {
            foreach (var art in new[] { "karte", "wissen" })
            {
                // echt: die Figur hebt das Tablet auf, nach einer Sekunde Ruhe geht es von selbst auf
                var k = _reihe.Alle.First(k => _alle[k].Dinge.Any(d => d.Art == art));
                await Fenster($"Tablet ({art})", async () =>
                {
                    await Grund(leer, k, true);
                    _lesen.Enqueue(_level.Dinge.ToList().FindIndex(d => d.Art == art));
                    for (var i = 0; i < 100 && _anzeige.Offen == Anzeige.Welche.Keine; i++)
                    {
                        await Warten(0.05);
                    }
                });
            }
        }
        if (Mit("Buch"))
        {
            foreach (var (stand, f) in new[] { ("vor der Rettung", fast), ("gerettet", voll) })
            {
                foreach (var ausAuswahl in new[] { true, false })
                {
                    for (var reiter = 0; reiter < 5; reiter++)
                    {
                        var nr = reiter;
                        if (nr == 3 && f == fast)
                        {
                            continue;
                        }
                        await Fenster($"Buch aus {(ausAuswahl ? "Auswahl" : "Pause")}, {stand}, Reiter {nr}", async () =>
                        {
                            await Grund(f, "1-2", !ausAuswahl);
                            _buchAusAuswahl = ausAuswahl;
                            _anzeige.Buch(_reihe, _fortschritt, _alle, _woerter, nr, Listen());
                        }, ausAuswahl);
                    }
                }
            }
        }
        if (Mit("Nachwort"))
        {
            await Fenster("Nachwort", async () => { await Grund(voll, finale, true); InsZiel(); _anzeige.Nachwort(_woerter.Nachwort, EndeZeigen); });
        }
        if (Mit("Rollen"))
        {
            for (var reiter = 0; reiter < 6; reiter++)
            {
                await Grund(voll, reiter == 5 ? finale : "1-2", true);
                // im Video zuerst das Halten, das behoben wurde
                foreach (var w in sichtbar ? new[] { Womit.Enter, Womit.Stick, Womit.Finger } : [Womit.Maus, Womit.Enter, Womit.Steuerkreuz, Womit.Stick, Womit.Finger])
                {
                    if (reiter == 5)
                    {
                        InsZiel();
                        _anzeige.Nachwort(_woerter.Nachwort, EndeZeigen);
                    }
                    else
                    {
                        _anzeige.Buch(_reihe, _fortschritt, _alle, _woerter, reiter, Listen());
                    }
                    await Bilder(5);
                    var ende = _anzeige.Rollstand.Ende;
                    var mitte = _anzeige.Rollfenster.GetCenter();
                    // ans Ende und zurueck in hoechstens zwoelf Sekunden: laenger will niemand eine Taste halten; Rad und Finger drehen und wischen hier nur langsam nach
                    async Task<bool> Rollen(bool runter)
                    {
                        bool Da() => runter ? _anzeige.Rollstand.Jetzt >= ende - 1 : _anzeige.Rollstand.Jetzt <= 0;
                        var bis = _zeit + (w is Womit.Maus or Womit.Finger ? 30 : 12);
                        if (w is Womit.Enter or Womit.Steuerkreuz or Womit.Stick)
                        {
                            Richtung(w, runter ? Side.Bottom : Side.Top, true);
                            while (!Da() && _zeit < bis)
                            {
                                await Bilder(1);
                            }
                            Richtung(w, runter ? Side.Bottom : Side.Top, false);
                            await Bilder(2);
                            return Da();
                        }
                        while (!Da() && _zeit < bis)
                        {
                            if (w == Womit.Maus)
                            {
                                Zeiger(mitte);
                                foreach (var an in new[] { true, false })
                                {
                                    ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = runter ? MouseButton.WheelDown : MouseButton.WheelUp, Pressed = an, Position = mitte, GlobalPosition = mitte, Factor = 1 });
                                }
                                await Bilder(2);
                                continue;
                            }
                            var (von, weit) = (mitte + new Vector2(0, runter ? 120 : -120), runter ? -20 : 20);
                            Finger(von, true);
                            for (var i = 1; i <= 12; i++)
                            {
                                await Bilder(1);
                                ArkadeFesthalten.Senden(new InputEventScreenDrag { Index = 0, Position = von + new Vector2(0, weit * i), Relative = new(0, weit), Velocity = new(0, weit * 60) });
                            }
                            await Bilder(1);
                            Finger(von + new Vector2(0, weit * 12), false);
                            await Bilder(2);
                        }
                        return Da();
                    }
                    var name = reiter == 5 ? "Nachwort" : "Buch Reiter " + reiter;
                    var runterGut = await Rollen(true);
                    var stand = _anzeige.Rollstand;
                    var hochGut = runterGut && await Rollen(false);
                    Merke($"{name}: rollen", w, ende <= 0 ? "" : !runterGut ? $"kommt nicht ans Ende: {stand.Jetzt} von {ende}" : !hochGut ? $"kommt nicht zurueck an den Anfang: {_anzeige.Rollstand.Jetzt}" : "");
                    if (_anzeige.Offen != (reiter == 5 ? Anzeige.Welche.Nachwort : Anzeige.Welche.Buch))
                    {
                        Merke($"{name}: rollen", w, "das Fenster ging dabei zu");
                    }
                }
            }
        }
        if (Mit("Aktion"))
        {
            foreach (var art in new[] { "pult", "blume", "truhe", "ping", "schalter" })
            {
                if (_reihe.MitBonus.FirstOrDefault(k => _alle[k].Dinge.Any(d => d.Art == art)) is not { } k)
                {
                    continue;
                }
                var nr = _alle[k].Dinge.ToList().FindIndex(d => d.Art == art);
                var wege = new List<(string, Womit, Action<bool>)>
                {
                    ("F", Womit.Enter, an => Taste(Key.F, an)), ("X", Womit.Steuerkreuz, an => Knopf(JoyButton.X, an)), ("LT", Womit.Stick, an => Achse(JoyAxis.TriggerLeft, an ? 1 : 0)),
                };
                if (Kontext.Touch)
                {
                    // nach der Aktion ist der Knopf weg: losgelassen wird dort, wo gedrueckt wurde
                    var gedrueckt = Vector2.Zero;
                    wege.Add(("Knopf Aktion", Womit.Finger, an => Finger(gedrueckt = an ? _anzeige.Ort(ArkadeBelegung.Handeln) : gedrueckt, an)));
                    wege.Add(("linker Stick nach unten", Womit.Finger, an =>
                    {
                        var (mitte, r) = _anzeige.StickOrt(false);
                        Finger(mitte, an);
                        if (an)
                        {
                            ArkadeFesthalten.Senden(new InputEventScreenDrag { Index = 0, Position = mitte + new Vector2(0, r), Relative = new(0, r) });
                        }
                    }));
                }
                foreach (var (name, w, druecken) in wege)
                {
                    await Grund(leer, k, true);
                    var d = _level.Dinge[nr];
                    (_lauf.X, _lauf.Y, _lauf.Vx, _lauf.Vy) = (d.X, d.Y, 0, 0);
                    if (w == Womit.Finger)
                    {
                        // die erste Beruehrung holt die Bildschirmknoepfe
                        await Druck(an => Finger(new(_anzeige.Rollfenster.Position.X, 20), an));
                    }
                    await Warten(0.4);
                    var hier = _lauf.DingHier();
                    var schon = _lauf.DingFertig[nr];
                    var vorgang = _lauf;
                    if (hier == nr)
                    {
                        druecken(true);
                        await Warten(0.15);
                        druecken(false);
                        await Bilder(3);
                    }
                    Merke($"Aktion an {art} ({k})", w, schon ? "" : hier != nr ? $"die Figur steht nicht davor (Ding {hier}, x {_lauf.X:0.0}, y {_lauf.Y:0.0})" : vorgang.DingFertig[nr] ? "" : name + " tut nichts");
                }
            }
        }
        foreach (var (was, e) in liste)
        {
            GD.Print($"KNOPFLISTE {was}: {e.Gut} gut, {e.Fehler} FEHLER");
        }
        GD.Print($"KNOPFPROBE {(fehler == 0 ? "gut" : "FEHLER")}: {(Kontext.Touch ? "Tablet" : "PC")}, {(nur.Length > 0 ? nur : "alles")}, {liste.Count} Knoepfe und Zustaende, {gut} Bedienungen gut, {fehler} falsch");
        ArkadeEingabe.EchtesGamepadFuerProbe = null;
        ArkadeEnde.Beenden(GetTree());
    }
}
