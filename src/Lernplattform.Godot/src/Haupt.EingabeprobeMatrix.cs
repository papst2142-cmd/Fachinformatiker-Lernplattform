using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.69.1 (Weisung EE-W62i Auflage 1, EE-W62f „jede Funktion“): Teil M der Eingabe-Probe (<c>--spieltest --eingabeprobe</c>). Jede
/// Aufgabe der Tastenbelegung geht einmal als echte Taste und, wo ein Controller sie ausloesen kann, als echter Controller-Knopf
/// (<see cref="Input.ParseInputEvent"/>) ueber Godots ganzen Weg; geprueft wird die Wirkung im Kern (Figur, Kamera, Haltung,
/// Innenraum, Spiel-Handy, Hinweis, Fenster), nicht nur, dass ein Ereignis ankam. Aufgaben ohne Knopf ab Werk bekommen fuer die Probe
/// einen freien Knopf (wie in der Tafel „Controller“ belegt), am Ende gilt wieder die uebliche Belegung. „Zurück“ (Esc, B) steht in
/// der Home-Probe (verlaesst die Stadt). Jede Zeile beginnt mit „M: &lt;Aufgabe&gt; &lt;Taste|Controller&gt;“ und geht in die Matrix der Meldung.
/// </summary>
public partial class Haupt
{
    private float _emDreh, _emAbst, _emNeig, _emX, _emZ;
    private (float X, float Z) _emOrt;
    private Core.Spiel.Probe.Koerperhaltung _emKoerper;
    private Core.Spiel.HinweisOben.Stufe _emHinweis;
    private DisplayServer.WindowMode _emFenster;
    private bool _emSprang;
    private double _emWeg;
    private (float X, float Z, float Blick) _emStart;

    /// <summary>Godot-Taste zum Namen der Tastenbelegung (Umkehrung von <see cref="KameraTasten.Name"/>).</summary>
    private static Key EmGodotTaste(string name)
    {
        foreach (var kandidat in new[] { name, "Equal", "Minus", "Kp Add", "Kp Subtract", "Kp Enter" })
        {
            if (KameraTasten.Name(kandidat) == name && OS.FindKeycodeFromString(kandidat) is var k && k != Key.None)
            {
                return k;
            }
        }
        return Key.None;
    }

    private static void EmTaste(string aufgabe, bool an)
    {
        var k = EmGodotTaste(Tastenbelegung.Aktuell.Tasten(aufgabe).FirstOrDefault() ?? "");
        EpEreignis(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = an });
    }

    private static void EmKnopf(string aufgabe, bool an)
    {
        switch (PadEreignis(Controllerbelegung.Aktuell.Knopf(aufgabe)))
        {
            case InputEventJoypadButton b:
                EpEreignis(new InputEventJoypadButton { Device = 0, ButtonIndex = b.ButtonIndex, Pressed = an });
                break;
            case InputEventJoypadMotion m:
                EpEreignis(new InputEventJoypadMotion { Device = 0, Axis = m.Axis, AxisValue = an ? 1f : 0f });
                break;
        }
    }

    private void EmMerken()
    {
        var k = _kameraFuehrung!.Aktuell;
        (_emDreh, _emAbst, _emNeig, _emX, _emZ) = (k.Drehung, k.Abstand, k.Neigung, k.ZielX, k.ZielZ);
        _emOrt = EpFigur();
        _emKoerper = _kern!.Spiel!.Koerper;
        _emHinweis = _hud!.HinweisStufe;
        _emFenster = DisplayServer.WindowGetMode();
        _emSprang = false;
        _emWeg = 0;
    }

    private static string EmName(string aufgabe, bool controller) =>
        "M: " + aufgabe + " " + (controller ? "Controller " + Controllerbelegung.Aktuell.Knopf(aufgabe) : "Taste " + string.Join("/", Tastenbelegung.Aktuell.Tasten(aufgabe)));

    /// <summary>Druck (kurz oder gehalten) und Pruefung der Wirkung danach.</summary>
    private void EmFall(ref double t, string aufgabe, bool controller, Func<bool> wirkung, Func<string> wert, double halten = 0.15, double pruefen = 0.8)
    {
        _epPlan.Add((t, () => { EmMerken(); if (controller) { EmKnopf(aufgabe, true); } else { EmTaste(aufgabe, true); } }));
        if (aufgabe == Tastenbelegung.Springen)
        {
            for (var s = 0.1; s < pruefen; s += 0.1)
            {
                _epPlan.Add((t + s, () => _emSprang |= _kern!.Spiel!.Springt));
            }
        }
        if (aufgabe is Tastenbelegung.GehVor or Tastenbelegung.GehZurueck or Tastenbelegung.GehLinks or Tastenbelegung.GehRechts)
        {
            // groesster Abstand waehrend des Haltens zaehlt (vor dem Haus steht die Wand nah, wie C1)
            for (var s = 0.1; s < pruefen; s += 0.1)
            {
                _epPlan.Add((t + s, () => _emWeg = Math.Max(_emWeg, EpAbstand(EpFigur(), _emOrt))));
            }
        }
        _epPlan.Add((t + halten, () => { if (controller) { EmKnopf(aufgabe, false); } else { EmTaste(aufgabe, false); } }));
        // Name erst beim Pruefen: die Probe-Knoepfe (Hinein, Steiler, Flacher, Kriechen, Vollbild) sind beim Planen noch nicht belegt
        _epPlan.Add((t + pruefen, () => EpPruefen(wirkung(), EmName(aufgabe, controller) + ", " + wert() + " | " + EpZustand())));
        t += pruefen + 0.4;
    }

    private string EmKamera()
    {
        var k = _kameraFuehrung!.Aktuell;
        return string.Create(CultureInfo.InvariantCulture,
            $"Drehung {_emDreh:0.0}->{k.Drehung:0.0}, Abstand {_emAbst:0.00}->{k.Abstand:0.00}, Neigung {_emNeig:0.0}->{k.Neigung:0.0}, Ziel {_emX:0.00}/{_emZ:0.00}->{k.ZielX:0.00}/{k.ZielZ:0.00}");
    }

    private bool EmDrehtLinks() => EpGrad(_emDreh, _kameraFuehrung!.Aktuell.Drehung) is var d && Math.Abs(d) >= 5;

    /// <summary>Plant Teil M ab <paramref name="t"/> vor dem Haus <paramref name="ort"/>; Rueckgabe: Zeit nach dem letzten Fall.</summary>
    private double EpMatrixPlanen(double t, string ort)
    {
        var sp = _kern!.Spiel!;
        _epPlan.Add((t, () =>
        {
            EpLog("M: Matrix jeder Aufgabe (Taste und Controller), " + EpZustand());
            // Aufgaben ohne Knopf ab Werk: fuer die Probe freie Knoepfe (wie in der Tafel belegt)
            var b = Controllerbelegung.Aktuell;
            foreach (var (aufgabe, knopf) in new[] { (Tastenbelegung.Hinein, "Links"), (Tastenbelegung.Steiler, "Hoch"), (Tastenbelegung.Flacher, "Runter"), (Tastenbelegung.Kriechen, "Rechts"), (Tastenbelegung.Vollbild, "Back") })
            {
                EpLog($"M: Controller {aufgabe} = {knopf}: {b.Setzen(aufgabe, knopf, out var andere)} {andere}");
            }
            ControllerAktionenEinrichten();
            sp.GeheZu(ort);
        }));
        t += 8;
        _epPlan.Add((t - 0.5, () => { _emStart = (sp.FigurX, sp.FigurZ, sp.FigurRichtung); EpLog("M: vor dem Haus " + ort + ", " + EpZustand()); }));
        foreach (var controller in new[] { false, true })
        {
            var c = controller;
            if (c)
            {
                // Laeufe 53265278592/53271621819: nach den Gehtasten stand die Figur fuer den Controller-Durchgang woanders (CI 22.0/18.8,
                // lokal 21.8/18.7, je nach Bildtakt); dort ist fuer Kriechen mit Blick 150-255 Grad kein Platz ("Hier ist zum Kriechen kein
                // Platz.", Kern richtig). GeheZu(ort) half nicht (Lauf 53279698887: "schon hier", 22.1/18.8 Blick 141). Beide Durchgaenge
                // beginnen darum an genau derselben Stelle mit demselben Blick wie der Tasten-Durchgang.
                _epPlan.Add((t, () =>
                {
                    var (x, z, blick) = _emStart;
                    EpLog(string.Create(CultureInfo.InvariantCulture, $"M: zurueck an die Stelle des Tasten-Durchgangs {x:0.00}/{z:0.00} Blick {blick:0}"));
                    sp.HinstellenFuerTests(x, z, blick);
                }));
                t += 2;
                _epPlan.Add((t - 0.5, () => EpLog("M: vor dem Haus " + ort + " (Controller), " + EpZustand())));
            }
            EmFall(ref t, Tastenbelegung.DrehLinks, c, EmDrehtLinks, EmKamera);
            EmFall(ref t, Tastenbelegung.DrehRechts, c, EmDrehtLinks, EmKamera);
            // erst weiter weg, dann naeher: am naechsten Abstand (7 m) fuehrt "naeher" in die Ich-Sicht statt den Abstand zu verkleinern
            EmFall(ref t, Tastenbelegung.Weiter, c, () => _kameraFuehrung!.Aktuell.Abstand > _emAbst + 0.01f, EmKamera);
            EmFall(ref t, Tastenbelegung.Naeher, c, () => _kameraFuehrung!.Aktuell.Abstand < _emAbst - 0.01f, EmKamera);
            EmFall(ref t, Tastenbelegung.Steiler, c, () => Math.Abs(_kameraFuehrung!.Aktuell.Neigung - _emNeig) >= 0.5f, EmKamera);
            EmFall(ref t, Tastenbelegung.Flacher, c, () => Math.Abs(_kameraFuehrung!.Aktuell.Neigung - _emNeig) >= 0.5f, EmKamera);
            EmFall(ref t, Tastenbelegung.IchSicht, c, () => _kameraFuehrung!.Aktuell.IchZiel >= 1f, () => "Ich-Sicht Ziel " + _kameraFuehrung!.Aktuell.IchZiel);
            EmFall(ref t, Tastenbelegung.IchSicht, c, () => _kameraFuehrung!.Aktuell.IchZiel <= 0f, () => "nochmal: Ich-Sicht Ziel " + _kameraFuehrung!.Aktuell.IchZiel);
            EmFall(ref t, Tastenbelegung.Springen, c, () => _emSprang, () => "Sprung gesehen " + _emSprang);
            t += 1;
            EmFall(ref t, Tastenbelegung.Ducken, c, () => sp.Koerper != _emKoerper, () => $"Haltung {_emKoerper} -> {sp.Koerper} ({sp.HaltungHinweis})", pruefen: 1.5);
            EmFall(ref t, Tastenbelegung.Ducken, c, () => sp.Koerper == Core.Spiel.Probe.Koerperhaltung.Stehen, () => $"nochmal: Haltung {_emKoerper} -> {sp.Koerper} ({sp.HaltungHinweis})", pruefen: 1.5);
            EmFall(ref t, Tastenbelegung.Kriechen, c, () => sp.Koerper != _emKoerper, () => $"Haltung {_emKoerper} -> {sp.Koerper} ({sp.HaltungHinweis})", pruefen: 2);
            EmFall(ref t, Tastenbelegung.Kriechen, c, () => sp.Koerper == Core.Spiel.Probe.Koerperhaltung.Stehen, () => $"nochmal: Haltung {_emKoerper} -> {sp.Koerper} ({sp.HaltungHinweis})", pruefen: 2.5);
            EmFall(ref t, Tastenbelegung.Hinweis, c, () => _hud!.HinweisStufe != _emHinweis, () => $"Hinweis {_emHinweis} -> {_hud!.HinweisStufe} ({_hud.HinweisText.Length} Zeichen)");
            EmFall(ref t, Tastenbelegung.Auftraege, c, () => HudHandyOffen, () => "Spiel-Handy offen " + HudHandyOffen, pruefen: 1.2);
            if (c)
            {
                // derselbe Knopf schliesst das Spiel-Handy wieder (ControllerAufgabe)
                EmFall(ref t, Tastenbelegung.Auftraege, c, () => !HudHandyOffen, () => "nochmal: Spiel-Handy offen " + HudHandyOffen, pruefen: 1.2);
            }
            else
            {
                _epPlan.Add((t, HudHandyZu));
                t += 1;
            }
            // Hineingehen (Enter bzw. Knopf) und Handlung (F bzw. A) vor der Tuer; drinnen die Ansicht schieben (nur Tasten)
            EmFall(ref t, Tastenbelegung.Hinein, c, () => sp.ImInnenraum, () => "im Innenraum " + sp.ImInnenraum, pruefen: 2.5);
            if (!c)
            {
                foreach (var a in new[] { Tastenbelegung.Links, Tastenbelegung.Rechts, Tastenbelegung.Hoch, Tastenbelegung.Runter })
                {
                    EmFall(ref t, a, c, () => sp.ImInnenraum && (Math.Abs(_kameraFuehrung!.Aktuell.ZielX - _emX) > 0.01f || Math.Abs(_kameraFuehrung.Aktuell.ZielZ - _emZ) > 0.01f), EmKamera);
                }
            }
            _epPlan.Add((t, () => { EpLog("M: hinaus (" + sp.ImInnenraum + ")"); sp.Verlassen(); sp.GeheZu(ort); }));
            t += 8;
            EmFall(ref t, Tastenbelegung.Handeln, c, () => sp.ImInnenraum, () => "Handlung vor der Tuer, im Innenraum " + sp.ImInnenraum, halten: 0.15, pruefen: 2.5);
            _epPlan.Add((t, () => { EpLog("M: hinaus (" + sp.ImInnenraum + ")"); sp.Verlassen(); }));
            t += 4;
            if (!c)
            {
                foreach (var a in new[] { Tastenbelegung.GehVor, Tastenbelegung.GehZurueck, Tastenbelegung.GehLinks, Tastenbelegung.GehRechts })
                {
                    // Lauf 53198656082: auf dem CI-Rechner (Software-Grafik) kam die Figur in 1,5 s in jede Richtung 0,26-0,29 m weit
                    // (sie ging, die Strecke reichte knapp nicht); jetzt 4 s gehalten, die Mindeststrecke 0,30 m bleibt
                    EmFall(ref t, a, c, () => _emWeg >= 0.3, () => string.Create(CultureInfo.InvariantCulture, $"Figur ging hoechstens {_emWeg:0.00} m (mindestens 0,30)"), halten: 4, pruefen: 4.2);
                }
            }
            // Vollbild zuletzt (aendert das Fenster), zweimal: an und wieder aus
            EmFall(ref t, Tastenbelegung.Vollbild, c, () => DisplayServer.WindowGetMode() != _emFenster, () => $"Fenster {_emFenster} -> {DisplayServer.WindowGetMode()}", pruefen: 1.5);
            EmFall(ref t, Tastenbelegung.Vollbild, c, () => DisplayServer.WindowGetMode() != _emFenster, () => $"nochmal: Fenster {_emFenster} -> {DisplayServer.WindowGetMode()}", pruefen: 1.5);
            t += 1.5;
        }
        _epPlan.Add((t, () =>
        {
            Controllerbelegung.Aktuell = new();
            ControllerAktionenEinrichten();
            EpLog("M: Controller wieder ab Werk " + Controllerbelegung.Aktuell.IstStandard);
        }));
        return t + 0.5;
    }
}
