using System.Globalization;
using System.Text;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.64.0 (Weisung P12-916 Punkt 1 und 3): Handy-Probe im echten Godot-Prozess, Teil des Spieltests:
/// <c>--spieltest &lt;ordner&gt; --handyprobe [--handyprobe-ohne-loesung]</c>. Nach Teil 1 des Spieltests (neuer Spielstand mit
/// Figur) oeffnet sie das Spiel-Handy in JEDEM Reiter und wischt in einem Raster (alle 16 Punkte) ueber die ganze Flaeche der Rolle,
/// oben, in der Mitte und unten gerollt: an jeder Stelle (Knopf, Text, Bild, Eintrag, Kasten, Leerflaeche) muss der Druck bis zur
/// Rolle kommen (sonst kann Godot dort nicht rollen), und hat der Reiter mehr Inhalt als Platz, muss sich die Rolle bewegen. Dazu
/// je Reiter: jeder Knopf (Kasten mit Klick) loest beim kurzen Tippen genau einmal aus und beim Wischen nie. Bestandsaufnahme: je
/// Reiter und Art der Flaeche unter dem Finger die Zahl der Stellen und wie viele davon den Finger festhalten.
/// Ergebnis <c>HANDYPROBE OK ...</c> oder <c>HANDYPROBE FEHLER ...</c>. Gegenprobe <c>--handyprobe-ohne-loesung</c> (Stand bis
/// A 1.63.0, ohne <see cref="HandyWischenEinrichten"/>) muss FEHLER sein.
/// </summary>
public partial class Haupt
{
    private bool _testHandy;
    private int _hpBild, _hpReiter = -1, _hpWarte;
    private readonly StringBuilder _hpBericht = new();
    private int _hpStellen, _hpGehalten, _hpNichtGerollt, _hpTippFehler, _hpWischKlick, _hpKnoepfe;
    private bool _hpErreicht;

    private static bool HandyprobeAn => AlleArgs().Contains("--handyprobe");

    private void HandyprobeSchritt()
    {
        _hpBild++;
        if (_hpReiter < 0)
        {
            // Stadt und Bedienung stehen lassen
            if (_hpBild < 120 || _kern?.Spiel is not { } s0 || _hudWurzel is null) { if (_hpBild > 3000) { SpieltestEnde("FEHLER Handy-Probe: kein Handy nach 3000 Bildern"); } return; }
            if (_dialogEbene is { } d && GodotObject.IsInstanceValid(d))
            {
                // offener Dialog (deckt das Handy ab): Text melden und schliessen
                GD.Print("HANDYPROBE Dialog offen: " + string.Join(" | ", Nachfahren(d).OfType<Label>().Select(l => l.Text)));
                d.QueueFree();
                _dialogEbene = null;
                return;
            }
            Input.EmulateTouchFromMouse = true;
            _hpReiter = 0;
            HudHandyZeigen(ReiterListe()[0]);
            _hpWarte = 10;
            return;
        }
        if (--_hpWarte > 0) { return; }
        var liste = ReiterListe();
        if (_hpReiter >= liste.Count)
        {
            HudHandyZu();
            var ok = _hpStellen > 0 && _hpGehalten == 0 && _hpNichtGerollt == 0 && _hpTippFehler == 0 && _hpWischKlick == 0;
            var text = string.Create(CultureInfo.InvariantCulture,
                $"Handy: {liste.Count} Reiter, {_hpStellen} Stellen gewischt, {_hpGehalten} halten den Finger, {_hpNichtGerollt} rollen nicht, {_hpKnoepfe} Knoepfe getippt, {_hpTippFehler} Tipp-Fehler, {_hpWischKlick} Wischen loesten aus");
            GD.Print("HANDYPROBE " + (ok ? "OK " : "FEHLER ") + text + "\n" + _hpBericht);
            SpieltestEnde((ok ? "OK " : "FEHLER ") + _testErster + " | " + text);
            return;
        }
        Reiterpruefen(liste[_hpReiter]);
        _hpReiter++;
        if (_hpReiter < liste.Count)
        {
            HudHandyZeigen(liste[_hpReiter]);
        }
        _hpWarte = 10;
    }

    private List<SpielHud.Reiter> ReiterListe() =>
        _kern?.Spiel is { } s ? [.. SpielHud.Reiterliste(s, HudUebersichtMoeglich()).Select(x => x.Reiter)] : [];

    private void Reiterpruefen(SpielHud.Reiter reiter)
    {
        if (HandyRolle is not { } rolle || !GodotObject.IsInstanceValid(rolle))
        {
            _hpGehalten++;
            _hpBericht.Append("  ").Append(reiter).Append(": keine Rolle\n");
            return;
        }
        var vp = GetViewport();
        var arten = new SortedDictionary<string, (int Stellen, int Gehalten)>(StringComparer.Ordinal);
        void Merker(InputEvent e)
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) { _hpErreicht = true; }
        }
        rolle.GuiInput += Merker;
        var leiste = rolle.GetVScrollBar();
        var max = Math.Max(0, (int)(leiste.MaxValue - leiste.Page));
        var rand = rolle.GetGlobalRect();
        var nichtGerollt = 0;
        Maus(vp, rand.GetCenter(), false, Vector2.Zero);
        foreach (var lage in new[] { 0, max / 2, max }.Distinct())
        {
            rolle.ScrollVertical = lage;
            for (var y = rand.Position.Y + 8; y < rand.End.Y - 8; y += 16)
            {
                for (var x = rand.Position.X + 8; x < rand.End.X - 20; x += 16)
                {
                    var p = new Vector2(x, y);
                    Maus(vp, p, false, Vector2.Zero);
                    if (vp.GuiGetHoveredControl() is not { } unter || unter is ScrollBar || (unter != rolle && !rolle.IsAncestorOf(unter))) { continue; }
                    var art = unter.GetType().Name;
                    rolle.ScrollVertical = lage;
                    var vorher = rolle.ScrollVertical;
                    _hpErreicht = false;
                    Knopf(vp, p, true);
                    // nach oben wischen (Inhalt rollt nach unten), ganz oben nach unten wischen bringt nichts
                    var schritt = new Vector2(0, lage >= max && max > 0 ? 20 : -20);
                    var q = p;
                    for (var i = 0; i < 5; i++) { q += schritt; Maus(vp, q, true, schritt); }
                    Knopf(vp, q, false);
                    var gerollt = rolle.ScrollVertical != vorher;
                    rolle.ScrollVertical = lage;
                    var alt = arten.GetValueOrDefault(art);
                    arten[art] = (alt.Stellen + 1, alt.Gehalten + (_hpErreicht ? 0 : 1));
                    _hpStellen++;
                    if (!_hpErreicht) { _hpGehalten++; }
                    else if (max > 0 && !gerollt) { nichtGerollt++; }
                }
            }
        }
        _hpNichtGerollt += nichtGerollt;
        rolle.GuiInput -= Merker;
        rolle.ScrollVertical = 0;
        // Knoepfe: kurz tippen = genau einmal, wischen = nie (Klick nur gezaehlt, nicht ausgefuehrt)
        var knoepfe = 0;
        foreach (var k in Nachfahren(rolle).OfType<Kasten>().Where(k => k.Klick is not null && k.IsVisibleInTree()).ToList())
        {
            var r = k.GetGlobalRect();
            if (!rand.Encloses(r)) { continue; }
            var echt = k.Klick;
            var zaehler = 0;
            k.Klick = () => zaehler++;
            var mitte = r.GetCenter();
            Maus(vp, mitte, false, Vector2.Zero);
            Knopf(vp, mitte, true);
            Knopf(vp, mitte, false);
            var getippt = zaehler;
            zaehler = 0;
            Knopf(vp, mitte, true);
            var q = mitte;
            for (var i = 0; i < 5; i++) { q += new Vector2(0, -20); Maus(vp, q, true, new Vector2(0, -20)); }
            Knopf(vp, q, false);
            rolle.ScrollVertical = 0;
            k.Klick = echt;
            knoepfe++;
            if (getippt != 1) { _hpTippFehler++; }
            if (zaehler != 0) { _hpWischKlick++; }
        }
        _hpKnoepfe += knoepfe;
        _hpBericht.Append(CultureInfo.InvariantCulture, $"  {reiter}: rollbar {max} px, {knoepfe} Knoepfe, nicht gerollt {nichtGerollt}; ");
        _hpBericht.Append(string.Join(", ", arten.Select(a => $"{a.Key} {a.Value.Stellen}/{a.Value.Gehalten} gehalten"))).Append('\n');
    }

    private static IEnumerable<Node> Nachfahren(Node n)
    {
        foreach (var k in n.GetChildren())
        {
            yield return k;
            foreach (var x in Nachfahren(k)) { yield return x; }
        }
    }

    // A 1.66.2 (Godot 4.8): die Rolle (ScrollContainer) rollt beim Ziehen nur noch ueber Finger-Ereignisse (ScreenTouch/ScreenDrag);
    // bis 4.6.3 rollte sie auch ueber die Maus, wenn Finger nachgeahmt wurden. Ein echter Finger am Handy liefert beides: erst die
    // daraus nachgeahmte Maus (Geraet "Nachahmung", wie Godots Input), dann das Finger-Ereignis. Die Probe schickt darum genau das;
    // die Gegenprobe ohne Loesung bleibt rot, weil eine Flaeche mit Stop auch den Finger festhaelt.
    private static void Maus(Viewport vp, Vector2 p, bool gedrueckt, Vector2 relativ)
    {
        vp.PushInput(new InputEventMouseMotion { Position = p, GlobalPosition = p, Relative = relativ, ButtonMask = gedrueckt ? MouseButtonMask.Left : 0, Device = gedrueckt ? FingerMaus : 0 }, true);
        if (gedrueckt)
        {
            vp.PushInput(new InputEventScreenDrag { Index = 0, Position = p, Relative = relativ, ScreenRelative = relativ }, true);
        }
    }

    private static void Knopf(Viewport vp, Vector2 p, bool gedrueckt)
    {
        vp.PushInput(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = MouseButton.Left, Pressed = gedrueckt, ButtonMask = gedrueckt ? MouseButtonMask.Left : 0, Device = FingerMaus }, true);
        vp.PushInput(new InputEventScreenTouch { Index = 0, Position = p, Pressed = gedrueckt }, true);
    }

    /// <summary>Geraet der aus einem Finger nachgeahmten Maus (Godot InputEvent.DEVICE_ID_EMULATION).</summary>
    private const int FingerMaus = -1;
}
