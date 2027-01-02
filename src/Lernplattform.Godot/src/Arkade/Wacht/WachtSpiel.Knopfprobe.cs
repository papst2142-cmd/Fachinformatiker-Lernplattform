using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Knopfprobe (Weisung ARK-94, Dauerregel AE-64): <c>--wacht-knopfprobe datei --wacht-knopfgeraet maus|tastatur|controller|finger</c> drueckt jeden Knopf
/// jeder Tafel, jedes Kaestchen der Tasche in zwanzig Fuellungen und jede Handlung im Spiel, nur mit echten Eingaben an Godot. Geprueft wird, dass genau
/// das geschieht, was dasteht: ein Knopf ohne Eintrag in der Erwartung, eine angebotene Handlung ohne Wirkung und eine Wirkung ohne Angebot sind
/// Fehler. Vor jedem Tafelknopf wechselt das Geraet, damit auch der erste Druck nach dem Wechsel zaehlt. <c>--wacht-knopfprobe-alt</c> ist die
/// Gegenprobe mit den Tafeln bis Meldung AR-23, <c>--wacht-knopfbild ordner</c> hebt ein Bild der vollen Tasche auf.
/// </summary>
public sealed partial class WachtSpiel
{
    /// <summary>Nur die Knopfprobe: statt das Spiel zu beenden, zaehlt sie, dass „Verlassen“ bis zum Ende gekommen ist.</summary>
    private Action? _stattEnde;

    private string _mit = "";
    private int _gedrueckt, _verlassen;

    private sealed record Menue(string Name, Action Auf, Func<int, string, Func<bool>?> Soll, bool Zurueck);

    private List<Button> Tafelknoepfe() => [.. _tafel.FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.IsVisibleInTree() && !b.Disabled)];

    private bool Steht(string text) => _tafel.Visible && _tafel.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text == text);

    private void Gilt(string was, bool gut)
    {
        _gedrueckt++;
        if (!gut) { Belegt($"{_mit}: {was}", false); }
    }

    private async Task Eingeben(InputEvent an, InputEvent los)
    {
        ArkadeFesthalten.Senden(an);
        await Bilderlang(2);
        ArkadeFesthalten.Senden(los);
        await Bilderlang(3);
    }

    private static InputEventMouseButton Mausknopf(MouseButton k, Vector2 ort, bool an) => new() { ButtonIndex = k, Position = ort, GlobalPosition = ort, Pressed = an };

    private static InputEventKey Tastenereignis(Key k, bool an) => new() { Keycode = k, PhysicalKeycode = k, Pressed = an };

    private static InputEventJoypadButton Knopfereignis(JoyButton k, bool an) => new() { Device = 0, ButtonIndex = k, Pressed = an };

    private Task Taste(Key k) => Eingeben(Tastenereignis(k, true), Tastenereignis(k, false));

    private Task Padknopf(JoyButton k) => Eingeben(Knopfereignis(k, true), Knopfereignis(k, false));

    /// <summary>Auf den Knopf zeigen (Maus), ihn waehlen (Tasten, Controller) oder antippen (Finger waehlt damit nur aus).</summary>
    private async Task Hin(Button k)
    {
        var ort = k.GetGlobalRect().GetCenter();
        switch (_mit)
        {
            case "maus":
                ArkadeFesthalten.Senden(new InputEventMouseMotion { Position = ort, GlobalPosition = ort, Relative = new Vector2(12, 0) });
                await Bilderlang(2);
                break;
            case "finger":
                await Eingeben(new InputEventScreenTouch { Index = 0, Position = ort, Pressed = true }, new InputEventScreenTouch { Index = 0, Position = ort, Pressed = false });
                break;
            default:
                k.GrabFocus();
                await Bilderlang(1);
                break;
        }
    }

    /// <summary>Den gewaehlten Knopf druecken: erste Handlung (Maus links, Enter, A) oder zweite (Maus rechts, Entf, Y).</summary>
    private Task Druecken(Vector2 ort, bool zweite = false) => _mit switch
    {
        "maus" => Eingeben(Mausknopf(zweite ? MouseButton.Right : MouseButton.Left, ort, true), Mausknopf(zweite ? MouseButton.Right : MouseButton.Left, ort, false)),
        "tastatur" => Taste(zweite ? Key.Delete : Key.Enter),
        _ => Padknopf(zweite ? JoyButton.Y : JoyButton.A),
    };

    /// <summary>Der Spieler hatte eben noch ein anderes Geraet in der Hand.</summary>
    private Task Vorher() => _mit is "controller" ? Taste(Key.F12) : Padknopf(JoyButton.LeftStick);

    /// <summary>Das gepruefte Geraet in die Hand nehmen, ohne etwas auszuloesen.</summary>
    private async Task Geraetwahl()
    {
        if (_mit == "finger") { await Antippen(new Vector2(GetViewport().GetVisibleRect().Size.X / 2, 4)); }
        else if (_mit == "controller")
        {
            foreach (var a in new[] { JoyAxis.LeftX, JoyAxis.LeftY, JoyAxis.RightX, JoyAxis.RightY, JoyAxis.TriggerLeft, JoyAxis.TriggerRight }) { Achse(a, 0); }
            await Padknopf(JoyButton.LeftStick);
        }
        else { await Taste(Key.F12); }
    }

    private async Task Tafelknopf(Button k)
    {
        // die Tafel darf sich beim Geraetewechsel neu zeichnen, der Knopf muss dabei an seinem Platz bleiben
        var ort = k.GetGlobalRect().GetCenter();
        await Hin(k);
        if (_mit != "finger") { await Druecken(ort); }
    }

    private void Frisch(bool gespielt = true)
    {
        foreach (var v in _vorschau) { v.Bild.QueueFree(); }
        _vorschau.Clear();
        GetViewport().GuiDisableInput = false;
        _tafel.Schliessen();
        _besitz = new WachtBesitz();
        _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl, true, null, _dungeon.Schwierigkeit, _besitz);
        (_ende, _vorbei, _nachEnde, _geschafft, _laeuft, _inTasche, _anzeige.Karte) = (false, false, 0, null, gespielt, false, false);
        if (gespielt) { _welt.Schritt(default); }
    }

    /// <summary>Wege aus einer Tafel: was zurueck ins Spiel fuehren darf und was nichts tun darf.</summary>
    private (string Name, Func<Task> Tun, bool Raus)[] Auswege() => _mit switch
    {
        "controller" => [("B", () => Padknopf(JoyButton.B), true), ("Start", () => Padknopf(JoyButton.Start), true), ("Y", () => Padknopf(JoyButton.Y), false), ("X", () => Padknopf(JoyButton.X), false),
            ("Back", () => Padknopf(JoyButton.Back), false), ("LB", () => Padknopf(JoyButton.LeftShoulder), false), ("RB", () => Padknopf(JoyButton.RightShoulder), false)],
        "finger" => [("Zurueck von Android", async () => { GetTree().Root.PropagateNotification((int)NotificationWMGoBackRequest); await Bilderlang(2); }, true)],
        "maus" => [("rechte Maustaste daneben", () => Eingeben(Mausknopf(MouseButton.Right, Vector2.One * 3, true), Mausknopf(MouseButton.Right, Vector2.One * 3, false)), false),
            ("linke Maustaste daneben", () => Eingeben(Mausknopf(MouseButton.Left, Vector2.One * 3, true), Mausknopf(MouseButton.Left, Vector2.One * 3, false)), false)],
        _ => [("Escape", () => Taste(Key.Escape), true), ("I", () => Taste(Key.I), false), ("Q", () => Taste(Key.Q), false), ("E", () => Taste(Key.E), false)],
    };

    private async Task Menuepruefen(Menue m)
    {
        var fehler = _probeFehler;
        var zahl = 0;
        await Geraetwahl();
        m.Auf();
        await Bilderlang(3);
        if (_mit == "controller") { Erreichbar(m.Name); }
        // was dieses Geraet zu sehen bekommt; nach dem Wechsel wird derselbe Knopf gesucht (gleiche Aufschrift, gleiche Stelle darunter)
        var texte = Tafelknoepfe().ConvertAll(b => b.Text);
        for (var i = 0; i < texte.Count; i++)
        {
            m.Auf();
            await Bilderlang(2);
            await Vorher();
            var text = texte[i];
            var k = Tafelknoepfe().Where(b => b.Text == text).ElementAt(texte.Take(i).Count(t => t == text));
            if (m.Soll(i, text) is not { } soll) { Gilt($"{m.Name}: Knopf {i} „{text}“ steht nicht in der Erwartung", false); continue; }
            await Tafelknopf(k);
            for (var warte = 0; warte < 60 && !soll(); warte++) { await Bilderlang(1); }
            Gilt($"{m.Name}: „{text}“ (Knopf {i}) tut nicht, was dasteht", soll());
            zahl++;
        }
        // die Auswahl wandert schon mit dem ersten Druck nach einem Geraetewechsel und bleibt dort
        foreach (var (seite, k, d) in _mit is "tastatur" or "controller" ? new[] { (Side.Left, Key.Left, JoyButton.DpadLeft), (Side.Right, Key.Right, JoyButton.DpadRight), (Side.Top, Key.Up, JoyButton.DpadUp), (Side.Bottom, Key.Down, JoyButton.DpadDown) } : [])
        {
            m.Auf();
            await Bilderlang(2);
            await Vorher();
            await Bilderlang(2);
            var hin = GetViewport().GuiGetFocusOwner()?.FindValidFocusNeighbor(seite) is Button b ? Tafelknoepfe().IndexOf(b) : -1;
            if (hin < 0) { continue; }
            await (_mit == "tastatur" ? Taste(k) : Padknopf(d));
            Gilt($"{m.Name}: der erste Druck nach {seite} kommt nicht beim Nachbarn an", GetViewport().GuiGetFocusOwner() is Button jetzt && Tafelknoepfe().IndexOf(jetzt) == hin);
            zahl++;
        }
        foreach (var (name, tun, raus) in Auswege())
        {
            m.Auf();
            await Bilderlang(2);
            var kopf = _tafel.FindChildren("*", "Label", true, false).OfType<Label>().First().Text;
            await tun();
            await Bilderlang(3);
            var soll = raus && m.Zurueck;
            Gilt($"{m.Name}: {name} {(soll ? "fuehrt nicht ins Spiel zurueck" : "darf hier nichts tun")}", soll ? _laeuft && !_tafel.Visible : !_laeuft && Steht(kopf));
            zahl++;
        }
        Belegt($"{_mit}: {m.Name}, {texte.Count} Knoepfe und {Auswege().Length} Auswege, {zahl}-mal gedrueckt", _probeFehler == fehler);
    }

    private IEnumerable<Menue> Menues()
    {
        Func<bool> Titel(string schluessel) => () => Steht(T(schluessel)) && !_laeuft;
        bool Spiel() => _laeuft && !_tafel.Visible;
        Func<bool> Ende()
        {
            var vorher = _verlassen;
            return () => _verlassen == vorher + 1;
        }
        Func<bool> Neulauf()
        {
            var zahl = _startzahl;
            return () => _startzahl == zahl + 1 && Spiel() && !_ende;
        }
        foreach (var frau in new[] { false, true })
        {
            yield return new($"Figurwahl ({(frau ? "Waechterin" : "Waechter")} vorgewaehlt)", () => { Frisch(false); _frau = frau; Figurwahl(); foreach (var v in _vorschau) { v.Bild.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; } },
                (i, text) => i < 2 ? () => Tafelknoepfe() is { Count: 4 } k && k[i].ButtonPressed && !k[1 - i].ButtonPressed : text == T("weiter") ? () => Titel("tafel")() && _frau == frau : text == T("verlassen") ? Ende() : null, false);
        }
        yield return new("Starttafel", () => { Frisch(false); Starttafel(); }, (_, text) => text == T("los") ? Spiel : text == T("verlassen") ? Ende() : null, false);
        yield return new("Pause", () => { Frisch(); Pause(); }, (_, text) => text == T("weiter") ? Spiel : text == T("bestenliste") ? Titel("bestenliste") : text == T("waehlen") ? Titel("waehlen")
            : text == T("befreien") ? () => Spiel() && _raum.Plan!.Tueren.Any(t => WachtRaum.HinterDerTuer(t)is var p && (p - _welt.Ort).Length() < 0.4f)
            : text == T("tasten") && _mit != "finger" ? () => Titel("tasten")() && Steht(T("tasten_fuss")) : text == T("neu") ? Neulauf() : text == T("verlassen") ? Ende() : null, true);
        string[] listen = [ArkadeBestenstand.DurchlaufSchluessel, .. Enumerable.Range(0, 30).Select(i => WachtZeiten.Schluessel(i / 10, (i % 10) + 1))];
        yield return new("Bestenliste", () => { Frisch(); Pause(); Bestentafel(); }, (i, text) => text == T("zurueck") ? Titel("pause") : i < listen.Length ? () => Steht(Dungeonname(listen[i])) : null, true);
        if (_mit != "finger")
        {
            var zeilen = WachtSteuerung.Liste.Where(WachtSteuerung.Umbelegbar).ToArray();
            yield return new("Tasten aendern", () => { Frisch(); _belegung.Zuruecksetzen(); _belegung.Belegen(ArkadeBelegung.Karte, "P"); Belegen(); Pause(); Tastentafel(); },
                (i, text) => i < zeilen.Length ? text == T(zeilen[i].Text) ? () => Steht(T("taste_druecken")) : null : text == T("zurueck") ? Titel("pause") : text == T("vorgabe") ? () => _belegung.Womit(ArkadeBelegung.Karte) == "Tab" : null, true);
        }
        var anfang = new WachtLaufstand(_startzahl, 0, 1, -1, 0, [], [], [], [], 0, 100, 4, 0, new WachtBesitz().Merken(), []);
        void Drei() => _stand = WachtSpielstand.Leer.Mit(anfang, true).Mit(anfang with { Nummer = 2 }, true).Mit(anfang with { Abschnitt = 1, Besucht = [0, 1], Raum = 1 }, true);
        yield return new("Weiterspielen", () => { Frisch(false); Drei(); Weitertafel(); }, (_, text) => text == T("weiterspielen") ? () => Titel("tafel")() && (_dungeon.Abschnitt, _raumNr) == (1, 1)
            : text == T("waehlen") ? Titel("waehlen") : text == T("neu") ? () => Tafelknoepfe() is [{ } los, { } raus] && los.Text == T("los") && raus.Text == T("verlassen") : text == T("verlassen") ? Ende() : null, false);
        yield return new("Dungeon waehlen", () => { Frisch(); Drei(); Pause(); Dungeonwahl(Pausetafel); }, (i, text) => text == T("zurueck") ? Titel("pause")
            : i < 3 ? () => Spiel() && (_dungeon.Abschnitt, _dungeon.Nummer) == new[] { (0, 1), (0, 2), (1, 1) }[i] : null, true);
        yield return new("Gefallen", () => { Frisch(); (_ende, _nachEnde) = (true, 3); }, (_, text) => text == T("neu") ? Neulauf() : text == T("verlassen") ? Ende() : null, false);
        void Zeit() => _geschafft = (T("sieg"), "", Liste(ArkadeBestenstand.DurchlaufSchluessel), 0);
        yield return new("Dungeon geschafft", () => { Frisch(); Zeit(); GeschafftTafel(); }, (_, text) => text == T("weiter") ? Spiel : null, true);
        yield return new("Sieg", () => { Frisch(); Zeit(); Sieg(); }, (_, text) => text == T("noch_einmal") ? Neulauf() : text == T("verlassen") ? Ende() : null, false);
        yield return new("Schnipsel", () => { Frisch(); _geschichte.Neu(); Schnipsel(); }, (_, text) => text == T("schnipsel_weiter") && !_verwittert ? Spiel : null, true);
        yield return new("verwitterter Schnipsel", () => { Frisch(); _verwittert = false; while (!_verwittert) { Schnipsel(); } }, (_, text) => text == T("schnipsel_weiter") ? Spiel : null, true);
    }

    /// <summary>Jede Zeile der Tastentafel bekommt eine neue Taste und jede Maustaste; Escape und der Controller brechen ab.</summary>
    private async Task Umbelegen()
    {
        var (fehler, zeilen) = (_probeFehler, WachtSteuerung.Liste.Where(WachtSteuerung.Umbelegbar).ToArray());
        static bool Loest(InputEvent e, string aufgabe) => InputMap.EventIsAction(e, aufgabe);
        var mitte = GetViewport().GetVisibleRect().Size / 2;
        var druecke = _mit == "controller"
            ? new (string, Func<Task>, InputEvent?)[] { ("A", () => Padknopf(JoyButton.A), null), ("B", () => Padknopf(JoyButton.B), null), ("X", () => Padknopf(JoyButton.X), null) }
            : [("P", () => Taste(Key.P), Tastenereignis(Key.P, true)), ("Escape", () => Taste(Key.Escape), null),
               .. new[] { MouseButton.Left, MouseButton.Right, MouseButton.Middle }.Select(k => ($"Maus {k}", (Func<Task>)(() => Eingeben(Mausknopf(k, mitte, true), Mausknopf(k, mitte, false))), (InputEvent?)Mausknopf(k, mitte, true)))];
        for (var i = 0; i < zeilen.Length; i++)
        {
            foreach (var (name, tun, ereignis) in druecke)
            {
                Frisch();
                _belegung.Zuruecksetzen();
                Belegen();
                Pause();
                Tastentafel();
                await Bilderlang(2);
                await Tafelknopf(Tafelknoepfe()[i]);
                var vorher = _belegung.Schreiben();
                await tun();
                Gilt($"Tasten aendern, Zeile {zeilen[i].Text} mit {name}: die Tafel bleibt offen und wartet nicht mehr", Steht(T("tasten_fuss")) && !Steht(T("taste_druecken")) && !_laeuft);
                Gilt($"Tasten aendern, Zeile {zeilen[i].Text} mit {name}: die Belegung stimmt nicht", ereignis is null ? _belegung.Schreiben() == vorher
                    : Loest(ereignis, zeilen[i].Aufgabe) && zeilen.Count(z => Loest(ereignis, z.Aufgabe)) == 1 && zeilen.All(z => _belegung.Womit(z.Aufgabe).Length > 0));
            }
        }
        _belegung.Zuruecksetzen();
        Belegen();
        Speichern("tasten.json", _belegung.Schreiben());
        Belegt($"{_mit}: {zeilen.Length} Zeilen der Tastentafel mit je {druecke.Length} Tasten", _probeFehler == fehler);
    }

    /// <summary>Fuellungen der Tasche; jede baut den Besitz jedes Mal gleich, damit die Regeln an einem Zwilling zeigen, was herauskommen muss.</summary>
    private (string Name, Func<WachtBesitz> Bauen)[] Fuellungen()
    {
        WachtBesitz Mit(int funde, bool tragen, int steine, bool gefasst, int asche, WachtStaerkung? staerkung = null)
        {
            var (b, z) = (new WachtBesitz(staerkung), WachtZufall.Aus(_startzahl, 78));
            if (tragen)
            {
                foreach (var p in Enum.GetValues<WachtPlatz>())
                {
                    WachtFund f;
                    do { f = WachtBeute.Fund(z, 9); } while (f.Platz != p);
                    b.Aufnehmen(f);
                    b.Anlegen(0);
                }
            }
            for (var i = 0; i < funde; i++) { b.Aufnehmen(WachtBeute.Fund(z, 6 + i)); }
            foreach (var s in Enum.GetValues<WachtStein>()) { b.SteinDazu(s, steine); }
            if (gefasst)
            {
                b.SteinDazu(WachtStein.Mittel, b.SchwertFassung.Length + b.LaternenFassung.Length);
                while (b.Einsetzen(WachtStein.Mittel, true) || b.Einsetzen(WachtStein.Mittel, false)) { }
            }
            b.AscheDazu(asche);
            return b;
        }
        var H = WachtBesitz.Staerkungen[0];
        return
        [
            ("leer", () => Mit(0, false, 0, false, 0)), ("volle Faecher", () => Mit(8, false, 0, false, 0)), ("volle Faecher, alles getragen", () => Mit(8, true, 0, false, 0)),
            ("drei Funde, alles getragen, ein Stein je Art", () => Mit(3, true, 1, false, 39)), ("nichts in den Faechern, alles getragen", () => Mit(0, true, 0, true, 40)),
            ("je zwei Steine", () => Mit(0, false, 2, false, 41)), ("je drei Steine", () => Mit(1, false, 3, false, 5000)), ("Fassungen voll und neun Steine", () => Mit(8, true, 9, true, 5000)),
            ("Fassungen voll, kein Stein uebrig", () => Mit(2, false, 0, true, 0)), ("hoechste Staerkung", () => Mit(8, true, 9, true, 5000, new WachtStaerkung(H, H, H))),
        ];
    }

    private static string Abdruck(WachtBesitz b) => string.Join('|', b.Fach.Select(f => f?.ToString() ?? "-")) + "#" + string.Join('|', b.Getragen.OrderBy(g => g.Key).Select(g => g.Value.ToString())) + "#" + b.Asche + "#"
        + string.Join(',', Enum.GetValues<WachtStein>().Select(b.Steine)) + "#" + string.Join(',', b.SchwertFassung.Concat(b.LaternenFassung).Select(s => s?.ToString() ?? "-")) + "#" + b.Staerkung;

    /// <summary>Die Regel hinter einem Kaestchen, am Besitz selbst ausgefuehrt (nicht aus der Tafel gelesen); null = unbekanntes Kaestchen.</summary>
    private static bool? Regel(WachtBesitz b, string kasten, bool zweite, bool feuer)
    {
        var teile = kasten.Split('_');
        T Als<T>() where T : struct, Enum => Enum.Parse<T>(teile[1]);
        return (teile[0], zweite) switch
        {
            ("platz", false) => b.Ablegen(Als<WachtPlatz>()),
            ("fach", false) => b.Anlegen(int.Parse(teile[1], System.Globalization.CultureInfo.InvariantCulture)),
            ("fach", true) => b.ZuAsche(int.Parse(teile[1], System.Globalization.CultureInfo.InvariantCulture)) > 0,
            ("stein", _) => b.Einsetzen(Als<WachtStein>(), !zweite),
            ("fassung", false) => b.Herausnehmen(bool.Parse(teile[1]), int.Parse(teile[2], System.Globalization.CultureInfo.InvariantCulture), feuer),
            ("staerke", false) => b.Staerken(Als<WachtStaerkung.Art>(), feuer),
            ("verschmelzen", false) => b.Verschmelzen(Als<WachtStein>(), feuer),
            ("asche", _) or ("platz", true) or ("fassung", true) or ("staerke", true) or ("verschmelzen", true) => false,
            _ => null,
        };
    }

    private async Task Taschepruefen(string name, Func<WachtBesitz> bauen, bool feuer)
    {
        var (fehler, zahl) = (_probeFehler, 0);
        void Auf()
        {
            Frisch();
            _besitz = bauen();
            Tasche(feuer);
        }
        Auf();
        await Bilderlang(3);
        if (_mit == "controller") { Erreichbar("Tasche " + name); }
        await Vorher();
        // zuerst das Fach, das beim Oeffnen schon gewaehlt ist: auch nach dem Geraetewechsel muss es seine Handlungen zeigen
        foreach (var kasten in _tafel.Alle.Keys.OrderBy(k => k != "fach_0").ToArray())
        {
            foreach (var zweite in new[] { false, true })
            {
                var hier = $"Tasche {name}{(feuer ? " am Wachfeuer" : "")}: {kasten}, {(zweite ? "zweite" : "erste")} Handlung";
                if (!_inTasche || Abdruck(_besitz) != Abdruck(bauen())) { Auf(); await Bilderlang(2); }
                var zwilling = bauen();
                if (Regel(zwilling, kasten, zweite, feuer) is not { } geht) { Gilt(hier + ": unbekanntes Kaestchen", false); continue; }
                await Hin(_tafel.Alle[kasten]);
                if (Angabe("--wacht-knopfbild") is { } bild && kasten == "platz_Waffe" && !zweite && name == "volle Faecher, alles getragen" && !feuer)
                {
                    await Bilderlang(3);
                    GetViewport().GetTexture().GetImage().SavePng($"{bild}/tasche_voll_{_mit}.png");
                }
                Gilt($"{hier}: gewaehlt ist {_tafel.Fokus}, oder das Waehlen allein hat schon etwas getan", _tafel.Fokus == kasten && Abdruck(_besitz) == Abdruck(bauen()));
                Gilt($"{hier}: angeboten {(zweite ? _tafel.Angebot.Rechts : _tafel.Angebot.Links)}, moeglich {geht}", (zweite ? _tafel.Angebot.Rechts : _tafel.Angebot.Links) == geht);
                zahl++;
                if (_mit == "finger")
                {
                    var knopf = _tafel.FindChild("Handlung" + (zweite ? "Y" : "A"), true, false) as Button;
                    Gilt($"{hier}: Knopf fuer den Finger {(knopf is null ? "fehlt" : "ist da")}, moeglich {geht}", knopf is not null == geht);
                    if (knopf is null) { continue; }
                    await Hin(knopf);
                }
                else { await Druecken(_tafel.Alle[kasten].GetGlobalRect().GetCenter(), zweite); }
                Gilt($"{hier}: {(geht ? "tut nicht das Richtige" : "tut etwas, obwohl nichts angeboten ist")}", Abdruck(_besitz) == Abdruck(zwilling));
                // mit Y geht die Tasche auf und zu; wo Y etwas tut, bleibt sie offen
                var zu = _mit == "controller" && zweite && !geht;
                Gilt($"{hier}: die Tasche ist danach {(zu ? "nicht zu" : "nicht mehr offen oder ohne Auswahl")}", zu ? _laeuft && !_inTasche : _inTasche && !_laeuft && GetViewport().GuiGetFocusOwner() is Button);
            }
        }
        foreach (var (wie, tun, raus) in Auswege().Select(a => a.Name is "I" or "Y" ? a with { Raus = true } : a).Append((T("zurueck"), () => Tafelknopf(Tafelknoepfe().First(b => b.Text == T("zurueck"))), true)))
        {
            Auf();
            _tafel.Alle["asche"].GrabFocus();
            await Bilderlang(2);
            await tun();
            Gilt($"Tasche {name}: {wie} {(raus ? "schliesst nicht" : "darf hier nichts tun")}", raus ? _laeuft && !_inTasche && !_tafel.Visible : _inTasche && !_laeuft && Abdruck(_besitz) == Abdruck(bauen()));
            zahl++;
        }
        Belegt($"{_mit}: Tasche {name}{(feuer ? " am Wachfeuer" : "")}, {_tafel.Alle.Count} Kaestchen, {zahl}-mal gedrueckt", _probeFehler == fehler);
    }

    /// <summary>Eine Handlung im Spiel ausloesen; mit dem Finger ueber die Knoepfe am Rand.</summary>
    private Task Handlung(string aufgabe)
    {
        if (_mit == "finger")
        {
            var ort = _fingerKnoepfe.First(k => k.Aufgabe == aufgabe).Mitte;
            return Eingeben(new InputEventScreenTouch { Index = 0, Position = ort, Pressed = true }, new InputEventScreenTouch { Index = 0, Position = ort, Pressed = false });
        }
        if (_mit == "controller")
        {
            var knopf = WachtSteuerung.Knopf(aufgabe);
            InputEvent Abzug(float wert) => new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.TriggerLeft, AxisValue = wert };
            return knopf == "LT" ? Eingeben(Abzug(1), Abzug(0)) : Padknopf((JoyButton)ArkadeBelegung.Knopfnummer(knopf)!.Value);
        }
        var womit = WachtSteuerung.Zu(aufgabe).Vorgabe;
        var mitte = GetViewport().GetVisibleRect().Size / 2;
        return womit == WachtSteuerung.MausRechts ? Eingeben(Mausknopf(MouseButton.Right, mitte, true), Mausknopf(MouseButton.Right, mitte, false)) : Taste(OS.FindKeycodeFromString(womit));
    }

    /// <summary>Jede Handlung im Spiel aus jeder Lage des Helden: Pause, Tasche und Karte immer, die Kraefte aus dem Stand, im Gehen und mit offener Karte.</summary>
    private async Task Spielpruefen()
    {
        var fehler = _probeFehler;
        void Gehen(bool an)
        {
            var links = _sticks.Mitte(false);
            if (_mit == "finger") { Beruehren(3, links, an); if (an) { Ziehen(3, links + new Vector2(130 * _fingerMass, 0)); } }
            else if (_mit == "controller") { Achse(JoyAxis.LeftX, an ? 1 : 0); }
            else { Tastendruck(Key.D, an); }
        }
        var lagen = new (string Name, Func<Task> Hinein, Func<bool> Da)[]
        {
            ("steht", () => Task.CompletedTask, () => _welt.Tun == HeldTun.Steht), ("geht", () => { Gehen(true); return Bilderlang(4); }, () => _welt.Tun == HeldTun.Geht),
            ("rollt", () => Handlung(ArkadeBelegung.Ausweichen), () => _welt.Tun == HeldTun.Weicht), ("hiebt", () => Handlung(ArkadeBelegung.Kraft1), () => _welt.Tun == HeldTun.Hiebt),
            ("Karte offen", () => Handlung(ArkadeBelegung.Karte), () => _anzeige.Karte), ("stirbt", async () => { _welt.SchadenFuerProbe = 9999; for (var i = 0; i < 60 && !_ende; i++) { await Bilderlang(1); } }, () => _ende && !_welt.Lebt),
        };
        foreach (var (lage, hinein, da) in lagen)
        {
            foreach (var aufgabe in new[] { ArkadeBelegung.Pause, ArkadeBelegung.Ausruestung, ArkadeBelegung.Karte, ArkadeBelegung.Kraft1, ArkadeBelegung.Kraft2, ArkadeBelegung.Laterne, ArkadeBelegung.Ausweichen })
            {
                var kraft = aufgabe is not (ArkadeBelegung.Pause or ArkadeBelegung.Ausruestung or ArkadeBelegung.Karte);
                // mitten in Rolle und Hieb nimmt der Held keine zweite Kraft an, das ist die Regel des Kampfes; im Sterben sind die Knoepfe des Fingers weg
                if (kraft && lage is "rollt" or "hiebt" && kraft) { continue; }
                Frisch();
                await Gegnerbuehne(Vector2.Zero);
                await Geraetwahl();
                // die Laterne heilt nur, wem Leben fehlt (dass sie bei vollem Leben nichts nimmt, prueft der Test Laterne_HeiltNurWennLebenFehlt)
                if (aufgabe == ArkadeBelegung.Laterne && lage != "stirbt") { await Verwunden(); }
                await hinein();
                Gilt($"Spiel: die Lage „{lage}“ kam nicht zustande", da());
                var (karte, seelen) = (_anzeige.Karte, _welt.Seelenvorrat);
                bool Wirkt() => aufgabe switch
                {
                    ArkadeBelegung.Pause => !_laeuft && Steht(T("pause")), ArkadeBelegung.Ausruestung => _inTasche && !_laeuft, ArkadeBelegung.Karte => _anzeige.Karte != karte,
                    ArkadeBelegung.Kraft1 => _welt.Tun == HeldTun.Hiebt, ArkadeBelegung.Kraft2 => _welt.Eisen > 0, ArkadeBelegung.Laterne => _welt.Seelenvorrat < seelen, _ => _welt.Tun == HeldTun.Weicht,
                };
                await Handlung(aufgabe);
                var ging = Wirkt();
                for (var i = 0; i < 20 && !ging; i++) { await Bilderlang(1); ging = Wirkt(); }
                Gehen(false);
                var soll = lage != "stirbt" || (aufgabe == ArkadeBelegung.Karte && _mit != "finger");
                Gilt($"Spiel, Held {lage}: {aufgabe} {(soll ? "wirkt nicht" : "darf nichts tun")}", ging == soll);
                if (lage == "stirbt")
                {
                    for (var i = 0; i < 2000 && _laeuft; i++) { await Bilderlang(1); }
                    Gilt($"Spiel, Held stirbt: nach {aufgabe} fehlt die Tafel", Steht(T("gefallen")));
                }
                await Bilderlang(2);
            }
        }
        Belegt($"{_mit}: jede Handlung im Spiel aus {lagen.Length} Lagen des Helden", _probeFehler == fehler);
    }

    private async void Knopfprobe(string datei)
    {
        _probeAus = new StreamWriter(datei) { AutoFlush = true };
        (_mit, WachtTafel.WieMeldung23) = (Angabe("--wacht-knopfgeraet") ?? "maus", Hat("--wacht-knopfprobe-alt"));
        _stattEnde = () => _verlassen++;
        ArkadeEingabe.EchtesGamepadFuerProbe = d => d == 0;
        try
        {
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            RaumBetreten(0, 0);
            await Bilderlang(5);
            // die Tafeln liegen ueber dem Spiel: das Bild dahinter muss fuer sie nicht neu gezeichnet werden
            _ohneHalle = true;
            // die beiden Figuren der Wahl vom Start sind weg, sonst zeichnete Godot sie weiter mit
            Frisch();
            // --wacht-knopfteil tafeln|tasche|spiel: nur dieser Teil, damit die drei nebeneinander laufen koennen
            var teil = Angabe("--wacht-knopfteil") ?? "";
            if (teil is "" or "tafeln")
            {
                foreach (var m in Menues()) { await Menuepruefen(m); }
                if (_mit != "finger") { await Umbelegen(); }
            }
            if (teil is "" or "tasche")
            {
                foreach (var feuer in new[] { false, true })
                {
                    foreach (var (name, bauen) in Fuellungen()) { await Taschepruefen(name, bauen, feuer); }
                }
            }
            if (teil is "" or "spiel") { await Spielpruefen(); }
            Belegt($"{_mit}: {_gedrueckt} Pruefungen", true);
        }
        catch (Exception e) { Belegt("Abbruch: " + e, false); }
        _stattEnde = null;
        ProbeFertig();
    }
}
