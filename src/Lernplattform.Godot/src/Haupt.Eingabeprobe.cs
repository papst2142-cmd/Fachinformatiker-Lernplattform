using System.Globalization;
using System.Text;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.67.2 (Weisung GU-45al/45am/45an Punkt 4, Meldung GU-76): Eingabe-Probe im echten Godot-Prozess, Teil des Spieltests:
/// <c>--spieltest &lt;ordner&gt; --eingabeprobe [--eingabeprobe-ohne-loesung]</c>. Nach Teil 1 des Spieltests (neuer Spielstand mit
/// Figur) geht die Figur vor das naechste Haus mit Innenraum; dann spielt die Probe Finger wie am Handy ueber den ganzen Godot-Weg
/// (<c>Input.ParseInputEvent</c>: Godot verteilt jeden Finger selbst an Oberflaeche und Spiel, wie am Geraet) und prueft nach jedem
/// Ablauf mit einem Daumen auf dem linken Stick, ob die Figur wieder geht:
/// <list type="bullet">
/// <item>A: ein Finger haelt das Bild, ein zweiter tippt das Auge (Ich-Sicht muss angehen: runde Knoepfe nehmen jeden Finger).</item>
/// <item>D: ein Finger haelt das Bild, ein zweiter oeffnet das Handy, der erste laesst los, waehrend das Handy offen ist.</item>
/// <item>F: das Loslassen eines Fingers kommt nie an, das System vergibt seine Nummer neu.</item>
/// <item>L: langer Druck auf dem Stick (Godot meldet den liegenden Finger noch einmal), der Stick muss bleiben.</item>
/// <item>G: Fokusverlust, waehrend der Stick gehalten wird (Stick muss los sein, danach wieder gehen).</item>
/// <item>E: beide Sticks zugleich.</item>
/// <item>K: die Kameraregeln gehoeren zum Spiel des geoeffneten Kerns (nach neuem Kern nie zum alten).</item>
/// <item>C1..C8 (Patch 2a, SL 631): Controller gehen, Kamera-Stick, Knopf und gehaltener Knopf, Tafel offen (Stick wirkt nicht, B
/// schliesst, erster Knopf waehlt ein Feld), Fokusverlust, Controller abgezogen, in der Tafel „Controller“ umbelegen und zuruecksetzen
/// (Haupt.EingabeprobeController.cs).</item>
/// </list>
/// Ergebnis <c>EINGABEPROBE OK ...</c> oder <c>EINGABEPROBE FEHLER ...</c>. Gegenprobe <c>--eingabeprobe-ohne-loesung</c> (Stand
/// A 1.67.1, <see cref="EingabeOhneLoesung"/>) muss FEHLER sein.
/// </summary>
public partial class Haupt
{
    private bool _testEingabe;
    private int _epSchritt = -1;
    private double _epAb;
    private readonly List<(double Bei, Action Tun)> _epPlan = [];
    private readonly StringBuilder _epBericht = new();
    private readonly List<string> _epFehler = [];
    private float _epX, _epZ;
    private bool _epStick;
    private int _epBild;

    private static bool EingabeprobeAn => AlleArgs().Contains("--eingabeprobe");

    /// <summary>Finger wie am Handy: auf Android und in der Eingabe-Probe (Daumen-Bedienung, Finger statt nachgebildeter Maus).</summary>
    private static bool FingerWieHandy => _fingerWieHandy ??= OS.GetName() == "Android" || EingabeprobeAn;

    private static bool? _fingerWieHandy;

    private void EpLog(string z)
    {
        GD.Print("EINGABEPROBE   " + z);
        _epBericht.Append("  ").Append(z).Append('\n');
    }

    private void EpPruefen(bool gut, string was)
    {
        EpLog((gut ? "ok     " : "FEHLER ") + was);
        if (!gut)
        {
            _epFehler.Add(was);
        }
    }

    /// <summary>
    /// Ein Ereignis an Godot (<c>Input.ParseInputEvent</c>). Godot puffert es und liefert es erst zu Beginn des naechsten Bildes aus
    /// (Beleg GU-86: Druck im Plan in Bild N, Ankunft in Bild N+1). Deshalb fuehrt die Probe nach jedem Ereignis in diesem Bild keinen
    /// weiteren Schritt aus (<see cref="_epEreignisImBild"/>): eine Pruefung laeuft nie, bevor Godot das Ereignis davor ausgeliefert hat,
    /// auch nicht, wenn ein langes Bild mehrere Plan-Schritte faellig macht.
    /// </summary>
    private static void EpEreignis(InputEvent e)
    {
        Input.ParseInputEvent(e);
        _epEreignisImBild = true;
    }

    private static bool _epEreignisImBild;

    /// <summary>Wartebedingung: solange sie nicht erfuellt ist, steht der Plan (seine Zeit laeuft nicht weiter, die Abstaende bleiben).</summary>
    private Func<bool>? _epWarten;

    private double _epWartenSeit;

    private const double EpWartenHoechstens = 5;

    private static void EpTouch(int idx, Vector2 p, bool an, bool lang = false) =>
        EpEreignis(new InputEventScreenTouch { Index = idx, Position = p, Pressed = an, LongPress = lang });

    private static void EpDrag(int idx, Vector2 p) =>
        EpEreignis(new InputEventScreenDrag { Index = idx, Position = p, Relative = new Vector2(1, 0) });

    private string EpZustand()
    {
        var f = _kameraFuehrung!;
        var sp = _kern!.Spiel!;
        return string.Create(CultureInfo.InvariantCulture,
            $"Finger {f.FingerGemerkt}, Stick links {(f.StickZustand.Links is null ? "nein" : "ja")}, rechts {(f.StickZustand.Rechts is null ? "nein" : "ja")}, Ich {f.Aktuell.IchZiel:0.00}, Tafel {TafelOffen}, Handy {HudHandyOffen}, Figur {sp.FigurX:0.0}/{sp.FigurZ:0.0} Blick {sp.FigurRichtung:0}, Fokus {(GetViewport().GuiGetFocusOwner() is { } fo ? fo.GetType().Name + ":" + fo.Name : "-")}");
    }

    private double _epWeg;

    /// <summary>
    /// Daumen <paramref name="finger"/> auf den linken Stick, 1 s zurueck und 1 s vor gezogen (vor dem Haus geht es nach vorn nur bis
    /// zur Wand, darum beide Richtungen; es zaehlt der groesste Abstand vom Start): geht die Figur?
    /// </summary>
    private void EpSticktest(double t, int finger, Vector2 links, float r, string name)
    {
        _epPlan.Add((t, () =>
        {
            (_epX, _epZ, _epStick, _epWeg) = (_kern!.Spiel!.FigurX, _kern.Spiel.FigurZ, false, 0);
            EpTouch(finger, links, true);
        }));
        for (var i = 1; i <= 20; i++)
        {
            var k = i;
            _epPlan.Add((t + (k * 0.1), () =>
            {
                EpDrag(finger, links + new Vector2(k % 2, (k <= 10 ? 1 : -1) * r * 0.9f));
                _epStick |= _kameraFuehrung!.StickZustand.Links is not null;
                var s = _kern!.Spiel!;
                _epWeg = Math.Max(_epWeg, Math.Sqrt(Math.Pow(s.FigurX - _epX, 2) + Math.Pow(s.FigurZ - _epZ, 2)));
            }));
        }
        _epPlan.Add((t + 2.2, () =>
        {
            EpTouch(finger, links + new Vector2(0, -r * 0.9f), false);
            var weg = _epWeg;
            EpPruefen(_epStick && weg >= 0.3, string.Create(CultureInfo.InvariantCulture,
                $"{name}: danach Stick {(_epStick ? "ja" : "NEIN")}, Figur ging {weg:0.00} m (mindestens 0,30) | {EpZustand()}"));
        }));
    }

    private void EingabeprobeSchritt()
    {
        _epBild++;
        if (_kern?.Spiel is not { } sp || KameraJetzt() is not { } f || _hudStickBereich is not { } sb || sb.Bereich.FestLinks is not { } fl
            || sb.Bereich.FestRechts is not { } fr || !LadenFertig() || _hudIch is null || _hudHandy is null)
        {
            if (_epBild > 3000)
            {
                SpieltestEnde("FEHLER Eingabe-Probe: kein Spiel mit Daumen-Bedienung nach 3000 Bildern");
            }
            return;
        }
        var jetzt = Time.GetTicksMsec() / 1000.0;
        if (_epSchritt < 0)
        {
            if (_epBild < 120)
            {
                return;
            }
            if (_dialogEbene is { } d && GodotObject.IsInstanceValid(d))
            {
                // offener Dialog (deckt die Knoepfe ab, wie in der Handy-Probe): Text melden und schliessen
                EpLog("Dialog offen: " + string.Join(" | ", Nachfahren(d).OfType<Label>().Select(l => l.Text)));
                d.QueueFree();
                _dialogEbene = null;
                return;
            }
            _epSchritt = 0;
            _epAb = jetzt;
            EpPlanen(sp, f, fl, fr);
            return;
        }
        _epEreignisImBild = false;
        if (_epWarten is { } warten)
        {
            // hoechstens 5 s (kommt das Ereignis nie an, etwa in der Gegenprobe, geht der Plan weiter und die Pruefung danach meldet FEHLER)
            if (!warten() && jetzt - _epWartenSeit < EpWartenHoechstens)
            {
                return;
            }
            // die Wartezeit haengt der Plan hinten an: alle spaeteren Schritte behalten ihre Abstaende
            _epAb += jetzt - _epWartenSeit;
            _epWarten = null;
        }
        var t = jetzt - _epAb;
        while (_epSchritt < _epPlan.Count && _epPlan[_epSchritt].Bei <= t)
        {
            _epPlan[_epSchritt++].Tun();
            if (!_testEingabe || _epEreignisImBild)
            {
                return;
            }
            if (_epWarten is not null)
            {
                _epWartenSeit = jetzt;
                return;
            }
        }
    }

    private void EpPlanen(Core.Spiel.Probe.StadtSpiel sp, KameraFuehrung f, (double X, double Y, double R) fl, (double X, double Y, double R) fr)
    {
        var links = new Vector2((float)fl.X, (float)fl.Y) * _punktFaktor;
        var rechts = new Vector2((float)fr.X, (float)fr.Y) * _punktFaktor;
        var r = (float)fl.R * _punktFaktor;
        var bild = GetViewport().GetVisibleRect().Size;
        var mitte = new Vector2(bild.X / 2, bild.Y * 0.4f);
        Vector2 Auge() => _hudIch!.GetGlobalRect().GetCenter();
        Vector2 Handy() => _hudHandy!.GetGlobalRect().GetCenter();
        EpLog($"bereit: Bild {bild}, Stick links {links} r {r:0}, rechts {rechts}, Punktfaktor {_punktFaktor:0.00}");
        // K: Kameraregeln gehoeren zum Spiel dieses Kerns (der Spieltest hat den Kern nach Teil 1 neu geoeffnet)
        EpPruefen(ReferenceEquals(f.Spiel, sp), "K: Kameraregeln gehoeren zum Spiel des geoeffneten Kerns");
        var o = sp.Szene.Orte.Where(o => sp.HatInnenraum(o.Id)).OrderBy(o => Math.Pow(o.TuerX - sp.FigurX, 2) + Math.Pow(o.TuerZ - sp.FigurZ, 2)).First();
        _epPlan.Add((0.5, () => { sp.GeheZu(o.Id); EpLog("gehe vor das Haus " + o.Id); }));
        _epPlan.Add((8, () => EpLog($"angekommen: {EpZustand()}; Auge {_hudIch!.Visible} {_hudIch.GetGlobalRect()}, Handy {_hudHandy!.Visible} {_hudHandy.GetGlobalRect()}")));
        EpSticktest(8.5, 0, links, r, "Ankunft");
        // A: Finger 0 haelt das Bild, Finger 1 tippt das Auge
        _epPlan.Add((12, () => EpTouch(0, mitte, true)));
        _epPlan.Add((12.3, () => EpTouch(1, Auge(), true)));
        _epPlan.Add((12.4, () => EpTouch(1, Auge(), false)));
        _epPlan.Add((12.8, () => EpTouch(0, mitte, false)));
        _epPlan.Add((13.5, () => EpPruefen(_kameraFuehrung!.Aktuell.IchZiel > 0, "A: Auge mit zweitem Finger getippt, Ich-Sicht an | " + EpZustand())));
        _epPlan.Add((14, () => { if (_kameraFuehrung!.Aktuell.IchZiel > 0) { _kameraFuehrung.IchUmschalten(); } }));
        EpSticktest(16, 0, links, r, "A");
        // D: Finger 0 haelt das Bild, Finger 1 oeffnet das Handy, Finger 0 laesst bei offenem Handy los, Handy zu
        _epPlan.Add((20, () => EpTouch(0, mitte, true)));
        _epPlan.Add((20.3, () => EpTouch(1, Handy(), true)));
        _epPlan.Add((20.4, () => EpTouch(1, Handy(), false)));
        _epPlan.Add((21.5, () => EpLog("D: Handy offen " + HudHandyOffen)));
        _epPlan.Add((22, () => EpTouch(0, mitte, false)));
        _epPlan.Add((22.5, () => HudHandyZu()));
        _epPlan.Add((23.5, () => EpPruefen(_kameraFuehrung!.FingerGemerkt == 0, "D: nach dem Handy kein Finger mehr gemerkt | " + EpZustand())));
        EpSticktest(24, 0, links, r, "D");
        // F: Loslassen von Finger 3 kommt nie an; das System vergibt die Nummer 3 neu (Daumen auf dem Stick)
        _epPlan.Add((28, () => EpTouch(3, mitte, true)));
        EpSticktest(28.5, 3, links, r, "F (Nummer neu vergeben)");
        // L: langer Druck auf dem Stick: Godot meldet den liegenden Finger noch einmal (dieselbe Nummer, ohne Loslassen)
        _epPlan.Add((32, () => { (_epX, _epZ) = (_kern!.Spiel!.FigurX, _kern.Spiel.FigurZ); EpTouch(0, links, true); }));
        _epPlan.Add((32.6, () => EpTouch(0, links, true, lang: true)));
        for (var i = 1; i <= 10; i++)
        {
            var k = i;
            _epPlan.Add((32.6 + (k * 0.1), () => EpDrag(0, links + new Vector2(k % 2, r * 0.9f))));
        }
        _epPlan.Add((33.8, () =>
        {
            var sp2 = _kern!.Spiel!;
            var weg = Math.Sqrt(Math.Pow(sp2.FigurX - _epX, 2) + Math.Pow(sp2.FigurZ - _epZ, 2));
            EpPruefen(_kameraFuehrung!.StickZustand.Links is not null && weg >= 0.3 && _kameraFuehrung.VerloreneLoslassen == 1,
                string.Create(CultureInfo.InvariantCulture, $"L: langer Druck, Stick bleibt, Figur ging {weg:0.00} m, verlorene Loslassen {_kameraFuehrung.VerloreneLoslassen} (nur F) | {EpZustand()}"));
            EpTouch(0, links + new Vector2(0, r * 0.9f), false);
        }));
        // G: Fokusverlust waehrend der Stick gehalten wird
        _epPlan.Add((36, () => EpTouch(0, links, true)));
        for (var i = 1; i <= 5; i++)
        {
            var k = i;
            _epPlan.Add((36 + (k * 0.1), () => EpDrag(0, links + new Vector2(k % 2, -r * 0.9f))));
        }
        _epPlan.Add((36.8, () => Notification((int)NotificationApplicationFocusOut)));
        _epPlan.Add((37.2, () => EpPruefen(_kameraFuehrung!.StickZustand.Links is null && _kameraFuehrung.FingerGemerkt == 0,
            "G: nach Fokusverlust kein Stick und kein Finger mehr | " + EpZustand())));
        _epPlan.Add((37.4, () => Notification((int)NotificationApplicationFocusIn)));
        EpSticktest(38, 0, links, r, "G");
        // E: beide Sticks zugleich
        _epPlan.Add((42, () => EpTouch(1, rechts, true)));
        _epPlan.Add((42.2, () => EpTouch(0, links, true)));
        for (var i = 1; i <= 10; i++)
        {
            var k = i;
            _epPlan.Add((42.2 + (k * 0.1), () => { EpDrag(0, links + new Vector2(k % 2, -r * 0.8f)); EpDrag(1, rechts + new Vector2(r * 0.8f, k % 2)); }));
        }
        _epPlan.Add((43.4, () => EpPruefen(_kameraFuehrung!.StickZustand.Links is not null && _kameraFuehrung.StickZustand.Rechts is not null,
            "E: beide Sticks zugleich | " + EpZustand())));
        _epPlan.Add((43.5, () => EpTouch(1, rechts + new Vector2(r * 0.8f, 0), false)));
        _epPlan.Add((43.7, () => EpTouch(0, links + new Vector2(0, -r * 0.8f), false)));
        EpSticktest(44.5, 0, links, r, "E");
        // Patch 2a (SL 631, GU-45ax): Controller-Faelle C1..C11 ueber Godots echten Weg (Input.ParseInputEvent)
        var ende = EpControllerPlanen(48);
        // A 1.69.1 (EE-W62i Auflage 1): Teil M, jede Aufgabe der Tastenbelegung als Taste und als Controller-Knopf mit Wirkung im Kern
        ende = EpMatrixPlanen(ende, o.Id);
        _epPlan.Add((ende, () =>
        {
            var zeilen = _eingabe.Zeilen(VerloreneLoslassenGesamt);
            foreach (var z in zeilen)
            {
                EpLog("Bericht: " + z);
            }
            var ok = _epFehler.Count == 0;
            var text = $"{_epPlan.Count} Schritte, {_epFehler.Count} Fehler" + (ok ? "" : ": " + string.Join("; ", _epFehler.Select(x => x.Split(':')[0])));
            GD.Print("EINGABEPROBE " + (ok ? "OK " : "FEHLER ") + text + "\n" + _epBericht);
            SpieltestEnde((ok ? "OK " : "FEHLER ") + _testErster + " | Eingabe: " + text);
        }));
    }
}
