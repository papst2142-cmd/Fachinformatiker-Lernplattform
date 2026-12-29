using System.Globalization;
using Godot;
using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Nur mit <c>--geisterachse</c> (Weisung ARK-80, Probe des Lichtleiters): stellt einen ausgeschalteten, aber noch angemeldeten Controller nach
/// (Xbox Elite Series 2: alle sechs Achsen stehen fest zwischen 0,1 und 0,5 und zittern leicht) und spielt 60 Sekunden lang den ersten Abschnitt.
/// In der Mitte drueckt die Probe echte Tasten (Schweben in alle vier Richtungen, Echolot, Greifarm). Daneben rechnet ein zweites Spiel mit dem,
/// was allein die gedrueckten Tasten ergeben. Gruen nur, wenn beide in jedem Rechenschritt dieselbe Eingabe bekommen, das Boot also weder treibt
/// noch sich dreht, jede Taste wirkt und das Spiel nicht auf Controller-Schilder umschaltet.
/// <c>--geisterachse-ohne</c> laesst die Achsen weg (Grundwert: muss immer gruen sein).
/// </summary>
public partial class LichtleiterSpiel
{
    private const double GeistDauer = 60;

    /// <summary>Achse und Ruhewert wie beim ausgeschalteten Elite 2 (Werte aus ARK-80: 0,1 bis 0,5, je Achse anders).</summary>
    private static readonly (JoyAxis Achse, float Wert)[] Geister =
        [(JoyAxis.LeftX, 0.25f), (JoyAxis.LeftY, -0.4f), (JoyAxis.RightX, 0.12f), (JoyAxis.RightY, 0.5f), (JoyAxis.TriggerLeft, 0.3f), (JoyAxis.TriggerRight, 0.45f)];

    /// <summary>Welche Aufgabe die Probe von wann bis wann (Sekunden) mit ihrer Taste drueckt.</summary>
    private static readonly (string Aufgabe, double Von, double Bis)[] GeistTasten =
    [
        (ArkadeBelegung.Rechts, 20, 23), (ArkadeBelegung.Hoch, 25, 28), (ArkadeBelegung.Links, 30, 33), (ArkadeBelegung.Runter, 35, 38),
        (Tasten.Echolot, 40, 40.5), (Tasten.Greifarm, 44, 46),
    ];

    private bool _geist, _geistAchsen;
    private double _geistZeit, _geistZittern;
    private Regeln? _geistSoll;
    private int _geistSchritte, _geistFalsch;
    private float _geistWeg, _geistDreh;
    private readonly HashSet<string> _geistGewirkt = [];
    private bool _geistFertig;

    private void GeisterachseBeginnen(string[] angaben)
    {
        _geist = angaben.Contains("--geisterachse") || angaben.Contains("--geisterachse-ohne");
        _geistAchsen = angaben.Contains("--geisterachse");
        if (_geist)
        {
            // gleich wie das echte Spiel, nur mit den Eingaben, die allein die Tasten ergeben
            Neu(false);
            _geistSoll = new Regeln(_regeln!.Abschnitt, _ausbau.Werte(Eingebaut), false, null);
            GeistAchsen(0);
        }
    }

    /// <summary>Jedes Bild vor dem Rechnen: Achsen stehen lassen (mit leichtem Zittern wie ein Funkempfaenger), Tasten nach Plan druecken und loslassen.</summary>
    private void GeistBild(double dt)
    {
        if (!_geist || _geistFertig)
        {
            return;
        }
        if (_regeln is { Ausgang: not Ausgang.Laeuft })
        {
            // Abschnitt vor den 60 Sekunden zu Ende (ohne Reparatur geht das Signal verloren): beide Spiele fangen neu an
            Neu(false);
            _geistSoll = new Regeln(_regeln!.Abschnitt, _ausbau.Werte(Eingebaut), false, null);
        }
        var vorher = _geistZeit;
        _geistZeit += dt;
        if ((_geistZittern += dt) >= 0.5)
        {
            _geistZittern = 0;
            GeistAchsen(_geistZeit);
        }
        foreach (var (aufgabe, von, bis) in GeistTasten)
        {
            if (vorher < von && _geistZeit >= von)
            {
                GeistTaste(aufgabe, true);
            }
            if (vorher < bis && _geistZeit >= bis)
            {
                GeistTaste(aufgabe, false);
            }
        }
        if (_geistZeit >= GeistDauer)
        {
            _geistFertig = true;
            var fehlt = GeistTasten.Select(t => t.Aufgabe).Where(a => !_geistGewirkt.Contains(a)).ToList();
            var gruen = _geistFalsch == 0 && fehlt.Count == 0 && Geraet.Jetzt == ArkadeGeraet.Art.Tastatur && _geistSchritte > 0;
            GD.Print(string.Create(CultureInfo.InvariantCulture,
                $"GEISTERACHSE {(gruen ? "gruen" : "ROT")} {(_geistAchsen ? "mit stehenden Achsen" : "ohne Achsen")}: {_geistFalsch} von {_geistSchritte} Rechenschritten mit falscher Eingabe, Boot hoechstens {_geistWeg:0.00} m weg und {_geistDreh:0.0} Grad gedreht, Tasten ohne Wirkung: {(fehlt.Count == 0 ? "keine" : string.Join(", ", fehlt))}, Schilder fuer {Geraet.Jetzt}{(gruen ? "" : "  FEHLER")}"));
            GodotEnde.Beenden(GetTree(), gruen ? 0 : 1);
        }
    }

    private void GeistAchsen(double zeit)
    {
        if (!_geistAchsen)
        {
            return;
        }
        var i = 0;
        foreach (var (achse, wert) in Geister)
        {
            // Zittern um weniger als ein Hundertstel: so melden Empfaenger einen stehenden Wert immer wieder
            var zittern = 0.008f * Mathf.Sin((float)(zeit * 3.1) + (i++ * 1.7f));
            ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = achse, AxisValue = wert + zittern });
        }
    }

    private static void GeistTaste(string aufgabe, bool gedrueckt)
    {
        if (InputMap.ActionGetEvents(aufgabe).OfType<InputEventKey>().FirstOrDefault() is { } k)
        {
            ArkadeFesthalten.Senden(new InputEventKey { Keycode = k.Keycode, PhysicalKeycode = k.PhysicalKeycode, Pressed = gedrueckt });
        }
    }

    private static bool Gedrueckt(string aufgabe) =>
        InputMap.ActionGetEvents(aufgabe).OfType<InputEventKey>().Any(k => Input.IsKeyPressed(k.Keycode) || (k.PhysicalKeycode != Key.None && Input.IsPhysicalKeyPressed(k.PhysicalKeycode)));

    /// <summary>Im Rechenschritt: die echte Eingabe gegen die Eingabe allein aus den Tasten pruefen und das Vergleichsspiel mitrechnen.</summary>
    private void GeistSchritt(Regeln echt, Eingabe e)
    {
        if (!_geist || _geistFertig || _geistSoll is not { } soll)
        {
            return;
        }
        static float Zwei(bool minus, bool plus) => (plus ? 1 : 0) - (minus ? 1 : 0);
        var s = new Eingabe(Zwei(Gedrueckt(ArkadeBelegung.Links), Gedrueckt(ArkadeBelegung.Rechts)), Zwei(Gedrueckt(ArkadeBelegung.Runter), Gedrueckt(ArkadeBelegung.Hoch)),
            Gedrueckt(Tasten.Echolot), Gedrueckt(Tasten.Greifarm));
        _geistSchritte++;
        if (Math.Abs(e.X - s.X) > 1e-4f || Math.Abs(e.Y - s.Y) > 1e-4f || e.Echolot != s.Echolot || e.Greifarm != s.Greifarm)
        {
            _geistFalsch++;
        }
        if (s.X > 0 && e.X > 0) _geistGewirkt.Add(ArkadeBelegung.Rechts);
        if (s.X < 0 && e.X < 0) _geistGewirkt.Add(ArkadeBelegung.Links);
        if (s.Y > 0 && e.Y > 0) _geistGewirkt.Add(ArkadeBelegung.Hoch);
        if (s.Y < 0 && e.Y < 0) _geistGewirkt.Add(ArkadeBelegung.Runter);
        if (s.Echolot && e.Echolot) _geistGewirkt.Add(Tasten.Echolot);
        if (s.Greifarm && e.Greifarm) _geistGewirkt.Add(Tasten.Greifarm);
        soll.Schritt(s);
        _geistWeg = Math.Max(_geistWeg, new Vector2(echt.BootX - soll.BootX, echt.BootY - soll.BootY).Length());
        // gezeigte Neigung des Boots wie in Meereswelt.BootZeigen
        static float Neigung(Regeln r) => Mathf.Clamp(r.BootVY * 0.035f, -0.3f, 0.3f) - Mathf.Clamp(r.BootVX * 0.015f, -0.12f, 0.12f);
        _geistDreh = Math.Max(_geistDreh, Mathf.RadToDeg(Math.Abs(Neigung(echt) - Neigung(soll))));
    }
}
