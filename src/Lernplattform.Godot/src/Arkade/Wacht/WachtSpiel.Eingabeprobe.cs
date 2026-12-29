using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur zum Pruefen (Weisungen ARK-80 und ARK-86). <c>--wacht-geisterprobe datei</c>: ein ausgeschalteter, aber angemeldeter Controller meldet stehende
/// Achsen; 60 s lang bewegt sich nichts, danach wirken alle Tasten. <c>--wacht-controllerprobe datei</c>: der Held zielt mit dem rechten Stick in acht
/// Richtungen des Bildes und trifft jedes Mal genau den Gegner dort, laeuft mit dem linken Stick, nutzt jeden Knopf und bedient die Tafeln.
/// <c>--wacht-fingerprobe ordner</c> (mit <c>--touch</c>, ARK-86a): dasselbe nur mit Fingern auf dem Bildschirm, dazu ein unbekannter Controller am Tablet.
/// <c>--wacht-eingabeprobe-alt</c> ist die Gegenprobe mit dem alten Stand (ohne Achsenwache, ohne rechten Stick bzw. mit Godots Maus aus dem Finger).
/// </summary>
public sealed partial class WachtSpiel
{
    /// <summary>Gegenprobe: der rechte Stick zaehlt nicht, gezielt wird nur mit der Laufrichtung.</summary>
    private static bool OhneZielstick => Angabe("--wacht-controllerprobe") is not null && Hat("--wacht-eingabeprobe-alt");

    private StreamWriter _probeAus = null!;
    private int _probeFehler;

    private void Belegt(string was, bool gut)
    {
        _probeFehler += gut ? 0 : 1;
        _probeAus.WriteLine((gut ? "ok: " : "FEHLER: ") + was);
    }

    private async Task Bilderlang(int zahl)
    {
        for (var i = 0; i < zahl; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    }

    private async Task Spielzeit(float sekunden)
    {
        for (var ab = _welt.Uhr; _welt.Uhr - ab < sekunden && _laeuft;) { await Bilderlang(1); }
    }

    private static void Achse(JoyAxis a, float wert) => ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = a, AxisValue = wert });

    private static void Knopfdruck(JoyButton k, bool an) => ArkadeFesthalten.Senden(new InputEventJoypadButton { Device = 0, ButtonIndex = k, Pressed = an });

    private static void Tastendruck(Key k, bool an) => ArkadeFesthalten.Senden(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = an });

    private async Task Tippen(JoyButton k)
    {
        Knopfdruck(k, true);
        await Bilderlang(3);
        Knopfdruck(k, false);
        await Bilderlang(3);
    }

    private string Fokus() => GetViewport().GuiGetFocusOwner() is Button b ? $"{b.Text}{b.GlobalPosition.Round()}" : "nichts";

    /// <summary>Kommt man mit dem Steuerkreuz von dem gewaehlten Knopf der offenen Tafel zu jedem anderen?</summary>
    private void Erreichbar(string tafel)
    {
        var alle = _tafel.FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.IsVisibleInTree() && b.FocusMode == Control.FocusModeEnum.All && !b.Disabled).ToHashSet();
        if (GetViewport().GuiGetFocusOwner() is not Button start) { Belegt($"{tafel}: ein Knopf ist gewaehlt", false); return; }
        var (da, offen) = (new HashSet<Control> { start }, new Queue<Control>([start]));
        while (offen.TryDequeue(out var hier))
        {
            foreach (var seite in new[] { Side.Left, Side.Top, Side.Right, Side.Bottom })
            {
                if (hier.FindValidFocusNeighbor(seite) is { } n && da.Add(n)) { offen.Enqueue(n); }
            }
        }
        var fehlt = alle.Where(b => !da.Contains(b)).Select(b => $"{b.Name} {b.Text}").ToList();
        Belegt($"{tafel}: alle {alle.Count} Knoepfe mit dem Controller erreichbar{(fehlt.Count > 0 ? ", es fehlen " + string.Join(", ", fehlt) : "")}", fehlt.Count == 0);
    }

    private void ProbeFertig()
    {
        _probeAus.WriteLine($"fertig: {_probeFehler} Fehler");
        _probeAus.Dispose();
        ArkadeEnde.Beenden(GetTree());
    }

    private async void Geisterprobe(string datei)
    {
        _probeAus = new StreamWriter(datei) { AutoFlush = true };
        ArkadeEingabe.OhneAchsenwache = Hat("--wacht-eingabeprobe-alt");
        ArkadeEingabe.EchtesGamepadFuerProbe = d => d == 0;
        RaumBetreten(0, 0);
        _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl, true, null, _dungeon.Schwierigkeit, _besitz);
        BildNeu();
        Spielen();
        await Bilderlang(10);
        var (ort, blick, maus) = (_welt.Ort, _welt.Blick, _zeiger.Maus);
        Achse(JoyAxis.LeftX, 0.4f);
        Achse(JoyAxis.RightX, 0.5f);
        Achse(JoyAxis.TriggerRight, 0.6f);
        Achse(JoyAxis.TriggerLeft, 0.6f);
        var (weg, dreh, taten) = (0f, 0f, 0);
        for (var ab = _welt.Uhr; _welt.Uhr - ab < 60 && _laeuft;)
        {
            // je gezeichnetem Bild ein paar Takte mehr, derselbe Weg der Eingabe: so dauert die Minute auch ohne Grafikkarte nicht lange
            for (var i = 0; i < 6; i++) { _Process(0.1); }
            await Bilderlang(1);
            weg = MathF.Max(weg, NVec.Distance(_welt.Ort, ort));
            dreh = MathF.Max(dreh, NVec.Distance(_welt.Blick, blick));
            if (_welt.Tun is not HeldTun.Steht) { taten++; }
        }
        Belegt(string.Create(CultureInfo.InvariantCulture, $"60 s stehende Achsen: Held bleibt stehen (groesster Weg {weg:0.00} m)"), weg < 0.01f);
        Belegt($"60 s stehende Achsen: kein Schlag, keine Rolle, kein Schritt ({taten} Bilder mit einer Bewegung)", taten == 0);
        Belegt($"der Mauszeiger bleibt an (Maus {_zeiger.Maus}, Geraet {Geraet.Jetzt})", maus && _zeiger.Maus && Geraet.Jetzt == ArkadeGeraet.Art.Tastatur);
        foreach (var (taste, r) in new[] { (Key.W, Vector2.Up), (Key.S, Vector2.Down), (Key.A, Vector2.Left), (Key.D, Vector2.Right) })
        {
            // Godots Oben ist minus y, die Richtung des Spiels plus y
            var hin = Halle(new Vector2(r.X, -r.Y));
            var ab = _welt.Ort;
            Tastendruck(taste, true);
            await Spielzeit(0.4f);
            Tastendruck(taste, false);
            await Spielzeit(0.1f);
            Belegt(string.Create(CultureInfo.InvariantCulture, $"Taste {taste} geht in ihre Richtung ({NVec.Dot(_welt.Ort - ab, hin):0.00} m)"), NVec.Dot(_welt.Ort - ab, hin) > 0.3f);
        }
        Tastendruck(Key.Space, true);
        await Bilderlang(3);
        var rollt = _welt.Tun == HeldTun.Weicht;
        Tastendruck(Key.Space, false);
        Belegt("Leertaste rollt", rollt);
        await Spielzeit(1);
        // Zuschlagen liegt auf Maus und Abzug (Grundlage 177fb96): meldet sich der stehende Abzug, waehrend die Maus haelt, schlaegt die Figur weiter
        void Maus(bool an) => ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = an, Position = GetViewport().GetVisibleRect().Size / 2, GlobalPosition = GetViewport().GetVisibleRect().Size / 2 });
        async Task<int> Schlaege(float zeit)
        {
            var n = 0;
            for (var ab = _welt.Uhr; _welt.Uhr - ab < zeit && _laeuft;)
            {
                await Bilderlang(1);
                if (_welt.Tun == HeldTun.Schlaegt) { n++; }
            }
            return n;
        }
        Tastendruck(Key.Shift, true);
        Maus(true);
        await Spielzeit(0.3f);
        Achse(JoyAxis.TriggerRight, 0.6f);
        await Spielzeit(0.6f);
        var weiter = await Schlaege(1.2f);
        Belegt($"gehaltene Maustaste schlaegt weiter, wenn sich der stehende Abzug meldet ({weiter} Bilder)", weiter > 0);
        Achse(JoyAxis.TriggerRight, 0.6f);
        await Bilderlang(2);
        Maus(false);
        Tastendruck(Key.Shift, false);
        await Spielzeit(1);
        var danach = await Schlaege(1.2f);
        Belegt($"danach losgelassen: kein Schlag mehr ({danach} Bilder)", danach == 0 && !Input.IsActionPressed(ArkadeBelegung.Schiessen));
        Pause();
        await Bilderlang(5);
        var fokus = GetViewport().GuiGetFocusOwner();
        Achse(JoyAxis.LeftY, 0.55f);
        await Bilderlang(20);
        Belegt($"Pause: die Auswahl bleibt auf {(fokus as Button)?.Text}", fokus is not null && GetViewport().GuiGetFocusOwner() == fokus);
        Spielen();
        // einmal wirklich bewegt, zaehlt der Stick wieder
        Achse(JoyAxis.LeftX, 0);
        await Bilderlang(3);
        var von = _welt.Ort;
        Achse(JoyAxis.LeftX, -0.9f);
        await Spielzeit(0.5f);
        Achse(JoyAxis.LeftX, 0);
        Belegt("ein wirklich bewegter Stick geht", NVec.Dot(_welt.Ort - von, Halle(Vector2.Left)) > 0.3f);
        ProbeFertig();
    }

    private async void Controllerprobe(string datei)
    {
        _probeAus = new StreamWriter(datei) { AutoFlush = true };
        ArkadeEingabe.EchtesGamepadFuerProbe = d => d == 0;
        foreach (var a in new[] { JoyAxis.LeftX, JoyAxis.LeftY, JoyAxis.RightX, JoyAxis.RightY, JoyAxis.TriggerLeft, JoyAxis.TriggerRight }) { Achse(a, 0); }
        var vorherFrau = _frau;
        // Tafel der Figurwahl: hinueber, waehlen, hinunter auf Weiter, bestaetigen
        await Bilderlang(5);
        Erreichbar("Figurwahl");
        var lauf = Fokus();
        foreach (var k in new[] { _frau ? JoyButton.DpadLeft : JoyButton.DpadRight, JoyButton.A, JoyButton.DpadDown, JoyButton.A })
        {
            await Tippen(k);
            lauf += $" | {k}: {Fokus()}";
        }
        Belegt($"Figurwahl nur mit dem Controller ({lauf})", _frau != vorherFrau);
        Erreichbar("Starttafel");
        await Tippen(JoyButton.A);
        Belegt("Starttafel mit A geschlossen, das Spiel laeuft", _laeuft);

        for (var k = 0; k < 8; k++)
        {
            // eine Halle, in der ringsum Platz ist; genau ein Gegner, vom Helden aus im Bild in Richtung k (0 = rechts, 2 = genau oben)
            var w = k * MathF.PI / 4;
            var stick = new Vector2(MathF.Cos(w), MathF.Sin(w));
            var ziel = await Gegnerbuehne(stick);
            var falsch = await Gegnerbuehne(-stick, false);
            Achse(JoyAxis.RightX, stick.X);
            Achse(JoyAxis.RightY, -stick.Y);
            await Bilderlang(3);
            var bild = _bild.Bildpunkt(WachtBild.Welt(ziel.Ort)) - _bild.Bildpunkt(WachtBild.Welt(_welt.Ort));
            var blick = _bild.Bildpunkt(WachtBild.Welt(_welt.Ort + _welt.Blick)) - _bild.Bildpunkt(WachtBild.Welt(_welt.Ort));
            var daneben = Mathf.RadToDeg(MathF.Abs(bild.AngleTo(blick)));
            var (vorher, anderer) = (ziel.Leben, falsch.Leben);
            Achse(JoyAxis.TriggerRight, 1);
            for (var ab = _welt.Uhr; _welt.Uhr - ab < 1.2f && ziel.Leben == vorher && falsch.Leben == anderer;) { ziel.Stoss = falsch.Stoss = default; await Bilderlang(1); }
            Achse(JoyAxis.TriggerRight, 0);
            Achse(JoyAxis.RightX, 0);
            Achse(JoyAxis.RightY, 0);
            Belegt(string.Create(CultureInfo.InvariantCulture, $"zielen {k * 45} Grad: Blick {daneben:0.0} Grad neben dem Gegner im Bild, Gegner {vorher} -> {ziel.Leben}, der hinter dem Helden {anderer} -> {falsch.Leben}"),
                daneben < 3 && ziel.Leben < vorher && falsch.Leben == anderer);
        }
        // laufen und dabei in die Gegenrichtung schauen
        await Gegnerbuehne(Vector2.Zero);
        var von = _welt.Ort;
        Achse(JoyAxis.LeftX, 1);
        Achse(JoyAxis.RightX, -1);
        await Spielzeit(0.4f);
        Belegt("linker Stick geht nach rechts, rechter Stick schaut dabei nach links", NVec.Dot(_welt.Ort - von, Halle(Vector2.Right)) > 0.3f && NVec.Dot(_welt.Blick, Halle(Vector2.Left)) > 0.9f);
        Achse(JoyAxis.LeftX, 0);
        Achse(JoyAxis.RightX, 0);
        // ohne rechten Stick schlaegt der Held den, der vor ihm steht, auch wenn der etwas seitlich steht
        await Gegnerbuehne(Vector2.Zero);
        foreach (var (knopf, name, tut) in new (JoyButton, string, Func<bool>)[]
        {
            (JoyButton.RightShoulder, "RB Seelenhieb", () => _welt.Tun == HeldTun.Hiebt), (JoyButton.LeftShoulder, "LB Eisenhaut", () => _welt.Eisen > 0),
            (JoyButton.X, "X Laterne", () => _welt.Seelenvorrat < _zahlen.Held.SeelenStart),
            (JoyButton.Back, "Back Karte", () => _anzeige.Karte), (JoyButton.Y, "Y Tasche auf", () => _inTasche), (JoyButton.B, "B Tasche zu", () => _laeuft && !_inTasche),
            (JoyButton.Start, "Start Pause", () => !_laeuft),
        })
        {
            if (knopf is JoyButton.RightShoulder or JoyButton.LeftShoulder or JoyButton.X) { await Gegnerbuehne(Vector2.Zero); }
            if (knopf is JoyButton.X) { await Verwunden(); }
            var geht = false;
            Knopfdruck(knopf, true);
            for (var i = 0; i < 12; i++) { await Bilderlang(1); geht |= tut(); }
            Knopfdruck(knopf, false);
            await Bilderlang(2);
            Belegt(name, geht);
        }
        Erreichbar("Pause");
        Tastentafel();
        await Bilderlang(3);
        Erreichbar("Tasten aendern");
        // Tasche am Wachfeuer mit vollen Faechern und allem, was man dort tun kann
        for (var (i, z) = (0, WachtZufall.Aus(_startzahl, 78)); i < WachtBesitz.Faecher; i++) { _besitz.Aufnehmen(WachtBeute.Fund(z, 6 + i)); }
        _besitz.AscheDazu(5000);
        _tafel.Tasche(_besitz, true, new WachtTafel.Grund(_zahlen.Schwert.Schaden, _zahlen.Laterne.Heilt, _zahlen.Held.Leben), () => { }, Spielen);
        await Bilderlang(3);
        Erreichbar("Tasche am Wachfeuer");
        GefallenTafel();
        await Bilderlang(3);
        Erreichbar("Gefallen");
        Pausetafel();
        await Bilderlang(3);
        // in der Pause zur Bestenliste, dort zu einem anderen Dungeon, zurueck, weiter
        for (var i = 0; i < 9 && (GetViewport().GuiGetFocusOwner() as Button)?.Text != T("bestenliste"); i++) { await Tippen(JoyButton.DpadDown); }
        await Tippen(JoyButton.A);
        var bei = (GetViewport().GuiGetFocusOwner() as Button)?.Text;
        Erreichbar("Bestenliste");
        await Tippen(JoyButton.DpadDown);
        var dungeon = (GetViewport().GuiGetFocusOwner() as Button)?.Text;
        Belegt($"Bestenliste mit dem Controller: von {bei} auf Dungeon {dungeon}", bei == T("durchlauf") && dungeon == "1");
        await Tippen(JoyButton.B);
        Belegt("B fuehrt aus der Tafel ins Spiel", _laeuft);
        Achse(JoyAxis.TriggerLeft, 1);
        await Bilderlang(3);
        Belegt("LT rollt", _welt.Tun == HeldTun.Weicht);
        Achse(JoyAxis.TriggerLeft, 0);
        ProbeFertig();
    }

    private static void Beruehren(int finger, Vector2 ort, bool an) => ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = finger, Position = ort, Pressed = an });

    private static void Ziehen(int finger, Vector2 ort) => ArkadeFesthalten.Senden(new InputEventScreenDrag { Index = finger, Position = ort });

    /// <summary>Kurz auf einen Punkt tippen.</summary>
    private async Task Antippen(Vector2 ort, int finger = 0)
    {
        Beruehren(finger, ort, true);
        await Bilderlang(3);
        Beruehren(finger, ort, false);
        await Bilderlang(3);
    }

    /// <summary>Auf den Knopf der offenen Tafel mit dieser Aufschrift tippen; false = es gibt ihn nicht.</summary>
    private async Task<bool> TafelAntippen(string text)
    {
        if (_tafel.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(b => b.IsVisibleInTree() && b.Text == text) is not { } k) { return false; }
        await Antippen(k.GetGlobalRect().GetCenter());
        return true;
    }

    private async void Fingerprobe(string ordner)
    {
        _probeAus = new StreamWriter(ordner + "/ergebnis.txt") { AutoFlush = true };
        async Task Foto(string name) { await Bilderlang(6); GetViewport().GetTexture().GetImage().SavePng($"{ordner}/{name}.png"); }
        await Bilderlang(5);
        await Foto("1_figurwahl");
        await TafelAntippen(T("weiter"));
        await Foto("2_start");
        await TafelAntippen(T("los"));
        Belegt("Figurwahl und Starttafel angetippt, das Spiel laeuft, Sticks und Knoepfe sind da", _laeuft && _sticks.Visible && _knoepfe.An);
        var bild = new Rect2(Vector2.Zero, GetViewport().GetVisibleRect().Size);
        Belegt("alle Knoepfe ganz im Bild und keiner ueber einem anderen oder ueber einem Stick", _fingerKnoepfe.All(k => bild.Encloses(new Rect2(k.Mitte - (Vector2.One * k.R), Vector2.One * k.R * 2))
            && _fingerKnoepfe.All(a => a == k || a.Mitte.DistanceTo(k.Mitte) > a.R + k.R) && new[] { false, true }.All(r => _sticks.Mitte(r).DistanceTo(k.Mitte) > k.R + (142 * _fingerMass))));

        var zug = 130 * _fingerMass;
        for (var k = 0; k < 8; k++)
        {
            var w = k * MathF.PI / 4;
            var stick = new Vector2(MathF.Cos(w), MathF.Sin(w));
            var ziel = await Gegnerbuehne(stick);
            var falsch = await Gegnerbuehne(-stick, false);
            var (vorher, anderer) = (ziel.Leben, falsch.Leben);
            var mitte = _sticks.Mitte(true);
            Beruehren(0, mitte, true);
            Ziehen(0, mitte + (new Vector2(stick.X, -stick.Y) * zug));
            await Bilderlang(3);
            var hin = _bild.Bildpunkt(WachtBild.Welt(ziel.Ort)) - _bild.Bildpunkt(WachtBild.Welt(_welt.Ort));
            var blick = _bild.Bildpunkt(WachtBild.Welt(_welt.Ort + _welt.Blick)) - _bild.Bildpunkt(WachtBild.Welt(_welt.Ort));
            var daneben = Mathf.RadToDeg(MathF.Abs(hin.AngleTo(blick)));
            for (var ab = _welt.Uhr; _welt.Uhr - ab < 1.2f && ziel.Leben == vorher && falsch.Leben == anderer;) { ziel.Stoss = falsch.Stoss = default; await Bilderlang(1); }
            if (k == 1) { await Foto("3_kampf"); }
            Beruehren(0, mitte, false);
            await Bilderlang(2);
            Belegt(string.Create(CultureInfo.InvariantCulture, $"rechter Stick {k * 45} Grad: Blick {daneben:0.0} Grad neben dem Gegner im Bild, Gegner {vorher} -> {ziel.Leben}, der hinter dem Helden {anderer} -> {falsch.Leben}"),
                daneben < 3 && ziel.Leben < vorher && falsch.Leben == anderer);
        }
        // nur der linke Daumen: gehen, nicht schlagen
        await Gegnerbuehne(Vector2.Zero);
        var (von, links, schlaege) = (_welt.Ort, _sticks.Mitte(false), 0);
        Beruehren(0, links, true);
        Ziehen(0, links + new Vector2(zug, 0));
        for (var ab = _welt.Uhr; _welt.Uhr - ab < 0.4f;) { await Bilderlang(1); schlaege += _welt.Tun == HeldTun.Schlaegt ? 1 : 0; }
        Belegt($"linker Stick geht nach rechts und schlaegt dabei nicht ({schlaege} Bilder mit einem Schlag)", NVec.Dot(_welt.Ort - von, Halle(Vector2.Right)) > 0.3f && schlaege == 0);
        // dazu mit dem zweiten Finger nach links zielen, mit dem dritten eine Kraft
        var rechts = _sticks.Mitte(true);
        Beruehren(1, rechts, true);
        Ziehen(1, rechts - new Vector2(zug, 0));
        await Spielzeit(0.3f);
        Belegt("beide Sticks zugleich: nach rechts gehen, nach links schauen und schlagen", NVec.Dot(_welt.Blick, Halle(Vector2.Left)) > 0.9f && Input.IsActionPressed(ArkadeBelegung.Schiessen));
        Beruehren(1, rechts, false);
        Beruehren(0, links, false);
        await Bilderlang(3);
        Belegt("losgelassen: nichts bleibt gedrueckt", ArkadeEingabe.Richtung() == Vector2.Zero && ArkadeEingabe.Ziel() == Vector2.Zero && !Input.IsActionPressed(ArkadeBelegung.Schiessen));

        foreach (var (aufgabe, name, tut) in new (string, string, Func<bool>)[]
        {
            (ArkadeBelegung.Kraft1, "Seelenhieb", () => _welt.Tun == HeldTun.Hiebt), (ArkadeBelegung.Kraft2, "Eisenhaut", () => _welt.Eisen > 0),
            (ArkadeBelegung.Laterne, "Laterne", () => _welt.Seelenvorrat < _zahlen.Held.SeelenStart), (ArkadeBelegung.Ausweichen, "Rolle", () => _welt.Tun == HeldTun.Weicht),
            (ArkadeBelegung.Karte, "Karte auf", () => _anzeige.Karte), (ArkadeBelegung.Karte, "Karte zu", () => !_anzeige.Karte),
            (ArkadeBelegung.Pause, "Pause", () => !_laeuft),
        })
        {
            if (name == "Karte zu") { await Foto("4_karte"); }
            else { await Gegnerbuehne(Vector2.Zero); }
            if (aufgabe == ArkadeBelegung.Laterne) { await Verwunden(); }
            var ort = _fingerKnoepfe.First(k => k.Aufgabe == aufgabe).Mitte;
            var geht = false;
            Beruehren(0, ort, true);
            for (var i = 0; i < 12; i++) { await Bilderlang(1); geht |= tut(); }
            Beruehren(0, ort, false);
            await Bilderlang(3);
            Belegt("Knopf " + name, geht);
        }
        Belegt("in der Pause sind Sticks und Knoepfe weg", !_sticks.Visible && !_knoepfe.An);
        await Foto("5_pause");
        Belegt("Pause: Bestenliste angetippt", await TafelAntippen(T("bestenliste")));
        Belegt("Bestenliste: Dungeon 1 angetippt", await TafelAntippen("1"));
        await Foto("6_bestenliste");
        await TafelAntippen(T("zurueck"));
        await TafelAntippen(T("weiter"));
        Belegt("Weiter: das Spiel laeuft", _laeuft);

        // Tasche: antippen waehlt nur aus, der Knopf rechts handelt; beides, was die Maus mit links und rechts tut
        await Gegnerbuehne(Vector2.Zero);
        for (var (i, z) = (0, WachtZufall.Aus(_startzahl, 78)); i < WachtBesitz.Faecher; i++) { _besitz.Aufnehmen(WachtBeute.Fund(z, 6 + i)); }
        await Antippen(_fingerKnoepfe.First(k => k.Aufgabe == ArkadeBelegung.Ausruestung).Mitte);
        Belegt("Knopf Tasche", _inTasche);
        await Antippen(_tafel.Mitte("fach_2")!.Value);
        Belegt($"Fach angetippt: gewaehlt ({_tafel.Fokus}), noch nichts geschehen", _tafel.Fokus == "fach_2" && _besitz.Fach.All(f => f is not null) && _besitz.Getragen.Count == 0);
        await Foto("7_tasche");
        async Task Handeln(string knopf)
        {
            if (_tafel.FindChild("Handlung" + knopf, true, false) is Button b) { await Antippen(b.GetGlobalRect().GetCenter()); }
        }
        await Handeln("A");
        Belegt("Anlegen", _besitz.Getragen.Count == 1);
        await Antippen(_tafel.Mitte("fach_3")!.Value);
        var asche = _besitz.Asche;
        await Handeln("Y");
        Belegt($"Zu Asche ({asche} -> {_besitz.Asche})", _besitz.Asche > asche);
        await TafelAntippen(T("zurueck"));
        Belegt("Tasche zu, das Spiel laeuft", _laeuft && !_inTasche);
        // am Wachfeuer: staerken und Steine einsetzen, in Schwert und Laterne
        _besitz.AscheDazu(5000);
        _besitz.SteinDazu(WachtStein.Klein, 9);
        _tafel.Tasche(_besitz, true, new WachtTafel.Grund(_zahlen.Schwert.Schaden, _zahlen.Laterne.Heilt, _zahlen.Held.Leben), () => { }, Spielen);
        _laeuft = false;
        await Bilderlang(3);
        foreach (var (kasten, knopf, was, tut) in new (string, string, string, Func<bool>)[]
        {
            ("staerke_Klinge", "A", "Staerken", () => _besitz.Staerkung.Stufe(WachtStaerkung.Art.Klinge) == 1), ("stein_Klein", "A", "Stein ins Schwert", () => _besitz.SchwertFassung.Any(s => s is not null)),
            ("stein_Klein", "Y", "Stein in die Laterne", () => _besitz.LaternenFassung.Any(s => s is not null)), ("fassung_True_0", "A", "Stein herausnehmen", () => _besitz.SchwertFassung[0] is null),
            ("verschmelzen_Klein", "A", "Verschmelzen", () => _besitz.Steine(WachtStein.Mittel) == 1),
        })
        {
            await Antippen(_tafel.Mitte(kasten)!.Value);
            await Handeln(knopf);
            Belegt("Wachfeuer: " + was, tut());
        }
        await Foto("8_wachfeuer");
        await TafelAntippen(T("zurueck"));

        // Controller am Tablet: ein Modell, das Godot nicht kennt (Android meldet viele so), muss trotzdem steuern
        ArkadeEingabe.EchtesGamepadFuerProbe = _ => false;
        ArkadeEingabe.AndroidFuerProbe = !Hat("--wacht-eingabeprobe-alt");
        await Gegnerbuehne(Vector2.Zero);
        foreach (var a in new[] { JoyAxis.LeftX, JoyAxis.LeftY, JoyAxis.RightX, JoyAxis.RightY }) { Achse(a, 0); }
        await Bilderlang(3);
        von = _welt.Ort;
        Achse(JoyAxis.LeftX, 1);
        Achse(JoyAxis.RightX, -1);
        await Spielzeit(0.4f);
        var (weit, schaut) = (NVec.Dot(_welt.Ort - von, Halle(Vector2.Right)), NVec.Dot(_welt.Blick, Halle(Vector2.Left)));
        Belegt(string.Create(CultureInfo.InvariantCulture, $"unbekannter Controller am Tablet: geht nach rechts ({weit:0.00} m), schaut nach links ({schaut:0.00}), die Bildschirm-Sticks sind weg ({Geraet.Jetzt})"), weit > 0.3f && schaut > 0.9f && !_sticks.Visible);
        Achse(JoyAxis.LeftX, 0);
        Achse(JoyAxis.RightX, 0);
        ProbeFertig();
    }

    /// <summary>Mit vollem Leben tut die Laterne nichts: vorher ein Treffer.</summary>
    private async Task Verwunden()
    {
        _welt.SchadenFuerProbe = 30;
        for (var i = 0; i < 60 && _welt.Leben == _welt.LebenVoll; i++) { await Bilderlang(1); }
    }

    /// <summary>
    /// Held mitten in einen freien Platz, dazu ein Gegner in der Richtung <paramref name="stick"/> des Bildes (null = keiner). Mit
    /// <paramref name="neu"/> false kommt er zum vorigen hinzu.
    /// </summary>
    private async Task<Aschling> Gegnerbuehne(Vector2 stick, bool neu = true)
    {
        if (neu)
        {
            RaumBetreten(0, 0);
            _besitz = new WachtBesitz();
            _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl, true, null, _dungeon.Schwierigkeit, _besitz);
            var platz = Enumerable.Range(0, 4000).Select(i => new NVec((i % 64) * 0.4f, (i / 64) * 0.4f)).Where(p => Enumerable.Range(0, 24).All(r => _raum.Frei(p + (new NVec(MathF.Cos(r * MathF.Tau / 24), MathF.Sin(r * MathF.Tau / 24)) * 2), 0.5f)) && _raum.Frei(p, 2)).First();
            _welt.HinstellenFuerProbe(platz);
            BildNeu();
            _anzeige.Runde(_welt);
            Spielen();
        }
        var g = stick == Vector2.Zero ? null : _welt.GegnerFuerProbe(_welt.Ort + (NVec.Normalize(Zielrichtung(stick)) * 1.5f));
        await Bilderlang(3);
        return g!;
    }
}
