using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.TafelModell;

using KastenFeld = Lernplattform.GodotSpiel.Kasten;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Patch 2a (Sammelliste 631, Weisungen GU-45aw/45ax): Controller-Faelle der Eingabe-Probe (<c>--spieltest --eingabeprobe</c>). Jeder
/// Knopf und jeder Stick geht als echtes Godot-Ereignis (<see cref="Input.ParseInputEvent"/>) ueber Godots Weg (Aktionen, Oberflaeche,
/// Spiel), wie von einem angesteckten Controller:
/// <list type="bullet">
/// <item>C1: linker Stick vor und zurueck: die Figur geht.</item>
/// <item>C2: rechter Stick: die Kamera dreht, losgelassen steht sie.</item>
/// <item>C3: Schulter links kurz = ein Schritt drehen (Weg der Taste Q); gehalten = wiederholt wie eine gehaltene Taste.</item>
/// <item>C4: Tafel offen: der Stick bewegt die Figur nicht, der erste Knopf waehlt ein Feld der Tafel, B schliesst sie.</item>
/// <item>C5: Fokusverlust mit gehaltenem Stick: die Figur bleibt stehen.</item>
/// <item>C6: Controller abgezogen mit gehaltener Schulter: nichts bleibt gehalten, die Kamera dreht nicht weiter.</item>
/// <item>C7: in der Tafel „Controller“ „Näher“ auf den Knopf Back legen: gilt sofort (Back zoomt), der Wunsch an die App liegt.</item>
/// <item>C8: „Zurücksetzen“: wieder die uebliche Belegung, auch im Wunsch.</item>
/// <item>C9 (GU-45az): ab Werk zoomt der rechte Abzug weiter weg, der linke naeher heran.</item>
/// <item>C10 (GU-45az): ab Werk duckt der linke Stick gedrueckt die Figur, nochmal gedrueckt steht sie wieder.</item>
/// <item>C11 (GU-45az): ab Werk schaltet der rechte Stick gedrueckt die Ich-Sicht ein, nochmal gedrueckt wieder aus.</item>
/// </list>
/// Gegenprobe <c>--eingabeprobe-ohne-loesung</c> (Stand A 1.67.3, Controller wirkt nicht): diese Faelle muessen FEHLER sein.
/// </summary>
public partial class Haupt
{
    private static void EpPad(int achse, float wert) =>
        EpEreignis(new InputEventJoypadMotion { Device = 0, Axis = (JoyAxis)achse, AxisValue = wert });

    private static void EpPadKnopf(int knopf, bool an) =>
        EpEreignis(new InputEventJoypadButton { Device = 0, ButtonIndex = (JoyButton)knopf, Pressed = an });

    private (float X, float Z) EpFigur() => (_kern!.Spiel!.FigurX, _kern.Spiel.FigurZ);

    private static double EpAbstand((float X, float Z) a, (float X, float Z) b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Z - b.Z, 2));

    private float _epDreh, _epAbst;

    /// <summary>Unterschied zweier Drehungen in Grad (-180..180, ueber 0/360 hinweg).</summary>
    private static float EpGrad(float von, float bis) => (((bis - von) % 360f) + 540f) % 360f - 180f;
    private (float X, float Z) _epOrt;
    private int _epGehalten;
    private double _epHaltDauer;

    /// <summary>Godot-Knopf der Tafel mit dieser Beschriftung (der <paramref name="stelle"/>-te), null = keiner.</summary>
    private KastenFeld? EpTafelKnopf(string text, int stelle = 0) =>
        _tafelWurzel is null ? null : Nachfahren(_tafelWurzel).OfType<KastenFeld>()
            .Where(k => k.Klick is not null && k.IsVisibleInTree() && Nachfahren(k).OfType<Godot.Label>().Any(l => l.Text == text)).ElementAtOrDefault(stelle);

    private string EpWunschOrdner() => Path.GetDirectoryName(_kern!.Schreiber.Lernstand.Pfad)!;

    /// <summary>Plant die Controller-Faelle ab <paramref name="t"/>; Rueckgabe: Zeit nach dem letzten Fall.</summary>
    private double EpControllerPlanen(double t)
    {
        const int y = ControllerEingabe.AchseLinksY, rx = ControllerEingabe.AchseRechtsX;
        // C1: linker Stick 1 s zurueck, 1 s vor (vor dem Haus geht es nach vorn nur bis zur Wand); groesster Abstand zaehlt
        _epPlan.Add((t, () => { _epOrt = EpFigur(); _epWeg = 0; EpLog("C: Controller-Faelle, " + EpZustand()); EpPad(y, 1f); }));
        for (var i = 1; i <= 20; i++)
        {
            var k = i;
            _epPlan.Add((t + (k * 0.1), () =>
            {
                if (k == 10)
                {
                    EpPad(y, -1f);
                }
                _epWeg = Math.Max(_epWeg, EpAbstand(EpFigur(), _epOrt));
            }));
        }
        _epPlan.Add((t + 2.1, () =>
        {
            EpPad(y, 0f);
            EpPruefen(_epWeg >= 0.3, string.Create(CultureInfo.InvariantCulture, $"C1: linker Stick, Figur ging {_epWeg:0.00} m (mindestens 0,30) | {EpZustand()}"));
        }));
        // C2: rechter Stick 0,6 s nach rechts: Kamera dreht; losgelassen steht sie
        t += 2.6;
        _epPlan.Add((t, () => { _epDreh = _kameraFuehrung!.Aktuell.Drehung; EpPad(rx, 1f); }));
        _epPlan.Add((t + 0.6, () =>
        {
            EpPad(rx, 0f);
            var d = _kameraFuehrung!.Aktuell.Drehung;
            EpPruefen(Math.Abs(EpGrad(_epDreh, d)) >= 5, string.Create(CultureInfo.InvariantCulture, $"C2: rechter Stick, Kamera drehte {EpGrad(_epDreh, d):0.0} Grad (mindestens 5)"));
        }));
        // die Kamera laeuft weich aus (wie nach dem Bildschirm-Stick); danach steht sie
        _epPlan.Add((t + 1.6, () => _epDreh = _kameraFuehrung!.Aktuell.Drehung));
        _epPlan.Add((t + 2.2, () => EpPruefen(Math.Abs(EpGrad(_epDreh, _kameraFuehrung!.Aktuell.Drehung)) < 0.01,
            string.Create(CultureInfo.InvariantCulture, $"C2: Stick los, Kamera steht ({EpGrad(_epDreh, _kameraFuehrung.Aktuell.Drehung):0.00} Grad)"))));
        // C3: Schulter links kurz = ein Schritt (wie Q), gehalten = wiederholt
        t += 2.6;
        _epPlan.Add((t, () => { _epDreh = _kameraFuehrung!.Aktuell.Drehung; EpPadKnopf(9, true); }));
        _epPlan.Add((t + 0.1, () =>
        {
            EpPadKnopf(9, false);
            var d = Math.Abs(EpGrad(_epDreh, _kameraFuehrung!.Aktuell.Drehung));
            EpPruefen(Math.Abs(d - (15 * Math.Abs(Umsehbedienung.FaktorLinksRechts))) < 0.5,
                string.Create(CultureInfo.InvariantCulture, $"C3: Schulter links kurz, ein Schritt {d:0.0} Grad (wie die Taste)"));
        }));
        _epPlan.Add((t + 0.5, () => { _epDreh = _kameraFuehrung!.Aktuell.Drehung; _padAusgeloest = 0; _padWiederholt = 0; EpPadKnopf(9, true); }));
        // gehalten wird ab der Ankunft des Drucks bei Godot (ein Bild spaeter), nicht ab dem Plan: der Plan wartet, bis der Knopf
        // wirklich 1 s gehalten ist (sonst zaehlte ein langes Bild nach dem Druck als nicht gehalten, Lauf 1749)
        _epPlan.Add((t + 0.6, () => _epWarten = () => _padKanten.GehaltenSeit(Tastenbelegung.DrehLinks) is { } seit
            && (Time.GetTicksMsec() / 1000.0) - seit >= 1.0));
        _epPlan.Add((t + 0.61, () =>
        {
            _epHaltDauer = (Time.GetTicksMsec() / 1000.0) - (_padKanten.GehaltenSeit(Tastenbelegung.DrehLinks) ?? double.NaN);
            EpPadKnopf(9, false);
        }));
        _epPlan.Add((t + 0.7, () =>
        {
            // 1 s gehalten: der Druck und ab 0,4 s etwa 25 Wiederholungen je Sekunde (je 15 Grad, ueber 360 hinweg)
            EpPruefen(_padAusgeloest == 1 && _padWiederholt >= 10,
                string.Create(CultureInfo.InvariantCulture, $"C3: Schulter {_epHaltDauer:0.00} s gehalten, {_padAusgeloest} Druck, {_padWiederholt} Wiederholungen (mindestens 10)"));
        }));
        // C4: Tafel offen: Stick wirkt nicht, erster Knopf waehlt ein Feld, B schliesst
        t += 2;
        _epPlan.Add((t, () => { TafelUebersichtOeffnen(); _epOrt = EpFigur(); }));
        _epPlan.Add((t + 0.5, () => EpPad(y, -1f)));
        _epPlan.Add((t + 1.5, () =>
        {
            EpPad(y, 0f);
            EpPruefen(TafelOffen && EpAbstand(EpFigur(), _epOrt) < 0.01,
                string.Create(CultureInfo.InvariantCulture, $"C4: Tafel offen {TafelOffen}, Stick bewegt die Figur nicht ({EpAbstand(EpFigur(), _epOrt):0.00} m)"));
            EpPadKnopf(0, true);
        }));
        _epPlan.Add((t + 1.6, () =>
        {
            EpPadKnopf(0, false);
            var fokus = GetViewport().GuiGetFocusOwner();
            EpPruefen(fokus is not null && _tafelWurzel!.IsAncestorOf(fokus), "C4: erster Knopf waehlt ein Feld der Tafel: " + (fokus?.Name ?? "keins"));
        }));
        _epPlan.Add((t + 1.8, () => EpPadKnopf(1, true)));
        _epPlan.Add((t + 1.9, () => EpPadKnopf(1, false)));
        _epPlan.Add((t + 2.3, () => EpPruefen(!TafelOffen, "C4: B schliesst die Tafel | " + EpZustand())));
        // C5: Fokusverlust mit gehaltenem Stick: die Figur bleibt stehen
        t += 2.6;
        _epPlan.Add((t, () => EpPad(y, 1f)));
        _epPlan.Add((t + 0.5, () => Notification((int)NotificationApplicationFocusOut)));
        _epPlan.Add((t + 0.8, () => _epOrt = EpFigur()));
        _epPlan.Add((t + 1.6, () =>
        {
            var weg = EpAbstand(EpFigur(), _epOrt);
            EpPruefen(weg < 0.05, string.Create(CultureInfo.InvariantCulture, $"C5: ohne Fokus steht die Figur ({weg:0.00} m)"));
            EpPad(y, 0f);
            Notification((int)NotificationApplicationFocusIn);
        }));
        // C6: Controller abgezogen mit gehaltener Schulter
        t += 2;
        _epPlan.Add((t, () => EpPadKnopf(10, true)));
        _epPlan.Add((t + 0.6, () => { _epGehalten = _padKanten.Gehalten.Count; ControllerVerbindung(0, false); _padWiederholt = 0; }));
        _epPlan.Add((t + 1.4, () =>
        {
            EpPruefen(_epGehalten == 1 && _padKanten.Gehalten.Count == 0 && _padWiederholt == 0,
                string.Create(CultureInfo.InvariantCulture, $"C6: vorher gehalten {_epGehalten}, abgezogen: nichts gehalten ({_padKanten.Gehalten.Count}), keine Wiederholung danach ({_padWiederholt})"));
            EpPadKnopf(10, false);
        }));
        // C7: Tafel „Controller“: „Näher“ auf Back legen
        t += 1.8;
        var naeher = Controllerbelegung.Aufgaben.ToList().FindIndex(a => a.Id == Tastenbelegung.Naeher) + 1;
        _epPlan.Add((t, () => _spielTafel!.ControllerOeffnen()));
        _epPlan.Add((t + 0.6, () =>
        {
            var knopf = EpTafelKnopf("Belegen", naeher);
            EpLog("C7: Tafel Controller " + TafelOffen + ", Knopf Belegen " + (knopf is not null));
            knopf?.Klick!();
        }));
        _epPlan.Add((t + 0.9, () => EpPadKnopf(4, true)));
        _epPlan.Add((t + 1.0, () =>
        {
            EpPadKnopf(4, false);
            EpPruefen(Controllerbelegung.Aktuell.Knopf(Tastenbelegung.Naeher) == "Back" && Controllerwunsch.Offen(EpWunschOrdner())
                && Controllerwunsch.Lesen(EpWunschOrdner(), []).Knopf(Tastenbelegung.Naeher) == "Back",
                $"C7: Näher = {Controllerbelegung.Anzeige(Controllerbelegung.Aktuell.Knopf(Tastenbelegung.Naeher))}, Wunsch an die App {Controllerwunsch.Offen(EpWunschOrdner())}");
        }));
        _epPlan.Add((t + 1.2, () => _spielTafel!.AllesSchliessen()));
        _epPlan.Add((t + 1.6, () => { _epAbst = _kameraFuehrung!.Aktuell.Abstand; EpPadKnopf(4, true); }));
        _epPlan.Add((t + 1.7, () =>
        {
            EpPadKnopf(4, false);
            EpPruefen(_kameraFuehrung!.Aktuell.Abstand < _epAbst - 1e-4,
                string.Create(CultureInfo.InvariantCulture, $"C7: Back zoomt sofort naeher ({_epAbst:0.00} -> {_kameraFuehrung.Aktuell.Abstand:0.00})"));
        }));
        // C8: Zuruecksetzen
        t += 2;
        _epPlan.Add((t, () => _spielTafel!.ControllerOeffnen()));
        _epPlan.Add((t + 0.6, () =>
        {
            var knopf = EpTafelKnopf("Zurücksetzen");
            EpLog("C8: Knopf Zurücksetzen " + (knopf is not null));
            knopf?.Klick!();
        }));
        _epPlan.Add((t + 0.9, () =>
        {
            EpPruefen(ControllerAn && Controllerbelegung.Aktuell.IstStandard && Controllerwunsch.Lesen(EpWunschOrdner(), []).IstStandard,
                $"C8: Zurücksetzen, Standard {Controllerbelegung.Aktuell.IstStandard}");
            _spielTafel!.AllesSchliessen();
        }));
        // C9 (GU-45az): ab Werk RT = Weiter weg, LT = Naeher heran (Abzug ueber die Achse, wie ein echter Controller); erst weiter weg,
        // weil die Kamera draussen nach C7 schon am naechsten Abstand steht (SpielKamera.AbstandMin)
        t += 1.5;
        _epPlan.Add((t, () => { _epAbst = _kameraFuehrung!.Aktuell.Abstand; EpPad(ControllerEingabe.AchseAbzugRechts, 1f); }));
        _epPlan.Add((t + 0.1, () =>
        {
            EpPad(ControllerEingabe.AchseAbzugRechts, 0f);
            EpPruefen(_kameraFuehrung!.Aktuell.Abstand > _epAbst + 1e-4,
                string.Create(CultureInfo.InvariantCulture, $"C9: Abzug rechts ab Werk weiter weg ({_epAbst:0.00} -> {_kameraFuehrung.Aktuell.Abstand:0.00}) | {EpZustand()}"));
        }));
        _epPlan.Add((t + 0.4, () => { _epAbst = _kameraFuehrung!.Aktuell.Abstand; EpPad(ControllerEingabe.AchseAbzugLinks, 1f); }));
        _epPlan.Add((t + 0.5, () =>
        {
            EpPad(ControllerEingabe.AchseAbzugLinks, 0f);
            EpPruefen(_kameraFuehrung!.Aktuell.Abstand < _epAbst - 1e-4,
                string.Create(CultureInfo.InvariantCulture, $"C9: Abzug links ab Werk naeher ({_epAbst:0.00} -> {_kameraFuehrung.Aktuell.Abstand:0.00})"));
        }));
        // C10 (GU-45az): ab Werk L3 = Ducken und wieder aufstehen
        t += 1;
        Koerperhaltung? vorher = null;
        _epPlan.Add((t, () => { vorher = _kern!.Spiel!.Koerper; EpPadKnopf(7, true); }));
        _epPlan.Add((t + 0.1, () => EpPadKnopf(7, false)));
        _epPlan.Add((t + 1.5, () =>
        {
            var jetzt = _kern!.Spiel!.Koerper;
            EpPruefen(jetzt != vorher, $"C10: linker Stick gedrueckt ab Werk duckt ({vorher} -> {jetzt}, Hinweis {_kern.Spiel.HaltungHinweis ?? "-"}) | {EpZustand()}");
            EpPadKnopf(7, true);
        }));
        _epPlan.Add((t + 1.6, () => EpPadKnopf(7, false)));
        _epPlan.Add((t + 3.0, () =>
        {
            var jetzt = _kern!.Spiel!.Koerper;
            EpPruefen(jetzt == vorher, $"C10: nochmal gedrueckt steht die Figur wieder ({jetzt})");
        }));
        // C11 (GU-45az): ab Werk R3 = Ich-Sicht ein und aus
        t += 3.3;
        _epPlan.Add((t, () => { EpPadKnopf(8, true); }));
        _epPlan.Add((t + 0.1, () =>
        {
            EpPadKnopf(8, false);
            EpPruefen(_kameraFuehrung!.Aktuell.IchZiel >= 1f, string.Create(CultureInfo.InvariantCulture, $"C11: rechter Stick gedrueckt ab Werk, Ich-Sicht Ziel {_kameraFuehrung.Aktuell.IchZiel:0.0}"));
        }));
        _epPlan.Add((t + 1.0, () => EpPadKnopf(8, true)));
        _epPlan.Add((t + 1.1, () =>
        {
            EpPadKnopf(8, false);
            EpPruefen(_kameraFuehrung!.Aktuell.IchZiel <= 0f, string.Create(CultureInfo.InvariantCulture, $"C11: nochmal gedrueckt, Ich-Sicht aus (Ziel {_kameraFuehrung.Aktuell.IchZiel:0.0})"));
        }));
        return t + 2.5;
    }
}
