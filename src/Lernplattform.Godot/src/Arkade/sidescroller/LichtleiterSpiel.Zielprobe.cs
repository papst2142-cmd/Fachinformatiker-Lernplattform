using System.Globalization;
using Godot;
using Lernplattform.GodotEngine;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Nur mit <c>--zielprobe</c> (Weisungen ARK-86 und ARK-86a): spielt mit Maus, Controller und Finger dasselbe durch, jeweils mit echten
/// Eingabe-Ereignissen: in acht Richtungen steuern und zugleich in die Gegenrichtung zielen (beide Sticks auf einmal), dabei den Schallring senden, die
/// Richtung des Rings messen, dazu einen Wurf planen, den Greifarm druecken und die Pause oeffnen und schliessen. Mit 60 Bildern je Sekunde starten (<c>--fixed-fps 60</c>). Ohne <c>--touch</c> laufen Maus und
/// Controller, mit <c>--touch</c> Finger und Controller am Tablet. Gruen nur, wenn jeder Punkt der Liste geht und kein Ring um mehr als 3 Grad abweicht.
/// </summary>
public partial class LichtleiterSpiel
{
    private const int ZielBilder = 34;
    private bool _zielprobe;
    private int _zielBild;
    private readonly List<string> _zielFehler = [];
    private readonly Dictionary<string, int> _zielGut = [];
    private float _zielAbweichung;
    /// <summary>Wohin der Mauszeiger im letzten Bild vom Boot aus zeigte, die Ringe dieses Bilds und die groesste Abweichung davon.</summary>
    private Vector2 _mausRichtung;
    private Ring? _letzterRing;
    private float _mausAbweichung;

    private void ZielprobeBeginnen(string[] angaben)
    {
        if (_zielprobe = angaben.Contains("--zielprobe"))
        {
            ArkadeEingabe.EchtesGamepadFuerProbe = _ => true;
            Neu(true);
        }
    }

    /// <summary>Je Geraet acht Richtungen, dann Greifarm und Pause; vor jedem Rechenschritt eine Stufe weiter.</summary>
    private void ZielprobeBild()
    {
        if (_regeln is not { } r)
        {
            return;
        }
        string[] geraete = Kontext.Touch ? ["Finger", "Controller"] : ["Maus", "Controller"];
        var (nr, bild) = (_zielBild / ZielBilder, _zielBild % ZielBilder);
        _zielBild++;
        if (nr >= geraete.Length * 10)
        {
            ZielprobeEnde(geraete);
            return;
        }
        var (geraet, stufe) = (geraete[nr / 10], nr % 10);
        if (stufe == 0 && bild == 0 && geraet == "Controller")
        {
            // wie ein echter Controller: alle Achsen melden sich zuerst in Ruhe
            for (var a = JoyAxis.LeftX; a <= JoyAxis.TriggerRight; a++)
            {
                ArkadeFesthalten.Senden(new InputEventJoypadMotion { Axis = a, AxisValue = 0 });
            }
        }
        if (stufe < 8)
        {
            Richtungsprobe(r, geraet, stufe, bild);
        }
        else if (stufe == 8)
        {
            if (bild is 2 or 12)
            {
                Druecken(geraet, Tasten.Greifarm, bild == 2);
            }
            if (bild == 8)
            {
                Merken(geraet, "greifarm", Input.IsActionPressed(Tasten.Greifarm));
            }
        }
        else
        {
            // zweimal druecken: Pause auf, Pause zu
            if (bild is 2 or 4 or 14 or 16)
            {
                Druecken(geraet, Tasten.Pause, bild is 2 or 14);
            }
            if (bild == 10)
            {
                Merken(geraet, "pause", !_laeuft);
            }
            if (bild == 24)
            {
                Merken(geraet, "weiter", _laeuft);
            }
        }
    }

    private void Richtungsprobe(Regeln r, string geraet, int stufe, int bild)
    {
        var w = stufe * Mathf.Pi / 4;
        var ziel = new Vector2(Mathf.Cos(w), Mathf.Sin(w));
        if (bild == 0)
        {
            // jede Richtung in einem frischen Abschnitt: Platz nach allen Seiten, keine alten Ringe
            Neu(true);
        }
        if (bild == 1)
        {
            Steuern(geraet, -ziel, 0);
            (_letzterRing, _mausAbweichung) = (null, 0);
        }
        if (geraet == "Maus" && r.Ringe.LastOrDefault() is { } ring && ring != _letzterRing)
        {
            // die Maus zeigt auf einen Punkt, nicht in eine Richtung: jeder Ring muss genau dorthin gehen, wo der Zeiger beim Senden stand
            _letzterRing = ring;
            _mausAbweichung = Mathf.Max(_mausAbweichung, Mathf.RadToDeg(Mathf.Abs(new Vector2(ring.RX, ring.RY).AngleTo(_mausRichtung))));
        }
        _mausRichtung = geraet == "Maus" && MausZiel() is { } punkt ? new Vector2(punkt.X - r.BootX, punkt.Y - r.BootY) : ziel;
        if (bild is >= 6 and <= 24)
        {
            Zielen(geraet, r, ziel, bild == 6);
        }
        if (bild == 12)
        {
            Senden(geraet, true);
        }
        if (bild == 24)
        {
            var vor = r.Ringe.LastOrDefault();
            var grad = vor is null ? 180f : Mathf.RadToDeg(Mathf.Abs(new Vector2(vor.RX, vor.RY).AngleTo(ziel)));
            if (geraet == "Maus" && grad < 15)
            {
                // so weit wandert das Boot, bis der bewegte Zeiger ankommt; gemessen wird gegen den Zeiger selbst
                grad = _mausAbweichung;
            }
            _zielAbweichung = Mathf.Max(_zielAbweichung, grad);
            var geht = Tasten.Lesen(Zielpunkt(r));
            Merken(geraet, "echolot", vor is not null);
            Merken(geraet, "zielen", grad <= 3f, $"Richtung {stufe * 45} Grad: Ring weicht {grad:0.0} Grad ab");
            if (Kontext.Touch && geraet == "Controller" && stufe == 0)
            {
                // der Stick wurde einmal ausgelenkt, waehrend noch der Finger galt, und seitdem nicht bewegt: er muss weiter wirken
                GD.Print($"ZIELPROBE vom Finger zum Controller: {(new Vector2(geht.X, geht.Y).Normalized().Dot(-ziel) > 0.98f ? "gruen" : "ROT")}");
            }
            Merken(geraet, "steuern", new Vector2(geht.X, geht.Y).Normalized().Dot(-ziel) > 0.98f, $"Richtung {stufe * 45} Grad: Boot faehrt {geht.X:0.00} {geht.Y:0.00}");
            // derselbe Zielpunkt lenkt den Wurf: nach oben genau in die Richtung, nach unten hoechstens bis aufs Kabel
            var wurf = geht.Ziel is { } z ? r.WurfPlanen(new Mine(r.BootX, r.BootY), z).Wurf.Ziel : (X: r.BootX, Y: r.BootY);
            var weg = new Vector2(wurf.X - r.BootX, wurf.Y - r.BootY);
            Merken(geraet, "werfen", weg.Length() > 0.3f && (ziel.Y < -0.1f ? weg.X * ziel.X > -0.01f && weg.Y < 0.01f : weg.Normalized().Dot(ziel) > 0.99f), $"Richtung {stufe * 45} Grad: Wurf {weg.X:0.00} {weg.Y:0.00}");
            Merken(geraet, "schilder", Geraet.Jetzt == (geraet switch { "Finger" => ArkadeGeraet.Art.Finger, "Controller" => ArkadeGeraet.Art.Controller, _ => ArkadeGeraet.Art.Tastatur }));
            Senden(geraet, false);
            Zielen(geraet, r, Vector2.Zero, false);
            Steuern(geraet, Vector2.Zero, 0);
        }
    }

    private void Merken(string geraet, string was, bool gut, string warum = "")
    {
        var k = geraet + " " + was;
        _zielGut[k] = _zielGut.GetValueOrDefault(k) + (gut ? 1 : 0);
        if (!gut)
        {
            _zielFehler.Add($"{k} {warum}".Trim());
        }
    }

    /// <param name="nr">Nummer des Fingers.</param>
    private void Steuern(string geraet, Vector2 v, int nr)
    {
        switch (geraet)
        {
            case "Controller": Stick(JoyAxis.LeftX, JoyAxis.LeftY, v); break;
            case "Finger": Daumen("links", v, nr); break;
            default:
                foreach (var (a, an) in new[] { (ArkadeBelegung.Rechts, v.X > 0.3f), (ArkadeBelegung.Links, v.X < -0.3f), (ArkadeBelegung.Hoch, v.Y > 0.3f), (ArkadeBelegung.Runter, v.Y < -0.3f) })
                {
                    if (an != Input.IsActionPressed(a))
                    {
                        GeistTaste(a, an);
                    }
                }
                break;
        }
    }

    private void Zielen(string geraet, Regeln r, Vector2 v, bool erstmals)
    {
        switch (geraet)
        {
            case "Controller": Stick(JoyAxis.RightX, JoyAxis.RightY, v); break;
            case "Finger":
                if (erstmals || v == Vector2.Zero)
                {
                    Daumen("rechts", v, 1);
                }
                break;
            default:
                if (v != Vector2.Zero)
                {
                    // das Boot faehrt weiter, bis der Zeiger ein Bild spaeter wirkt
                    var voraus = new Vector2(r.BootVX, r.BootVY) * (float)GetProcessDeltaTime();
                    // der Zeiger wird wirklich bewegt, darum braucht die Probe ein Fenster
                    var ort = _welt.Kamera.UnprojectPosition(new Vector3(r.BootX + voraus.X + (v.X * 3), r.BootY + voraus.Y + (v.Y * 3), 0));
                    GetViewport().WarpMouse(ort);
                    ArkadeFesthalten.Senden(new InputEventMouseMotion { Position = ort, GlobalPosition = ort, Relative = v * 9 });
                }
                break;
        }
    }

    private void Senden(string geraet, bool an)
    {
        // am Bildschirm sendet das Ziehen selbst
        if (geraet != "Finger")
        {
            Druecken(geraet, Tasten.Echolot, an);
        }
    }

    private void Druecken(string geraet, string aufgabe, bool an)
    {
        InputEvent e = (geraet, aufgabe) switch
        {
            ("Finger", Tasten.Pause) => new InputEventScreenTouch { Index = 2, Pressed = an, Position = _anzeige.FingerOrt("pause") },
            ("Finger", _) => new InputEventScreenTouch { Index = 2, Pressed = an, Position = _anzeige.FingerOrt(aufgabe) },
            ("Controller", Tasten.Pause) => new InputEventJoypadButton { ButtonIndex = JoyButton.Start, Pressed = an },
            ("Controller", Tasten.Echolot) => new InputEventJoypadMotion { Axis = JoyAxis.TriggerRight, AxisValue = an ? 1 : 0 },
            ("Controller", _) => new InputEventJoypadMotion { Axis = JoyAxis.TriggerLeft, AxisValue = an ? 1 : 0 },
            (_, Tasten.Pause) => new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = an },
            _ => new InputEventMouseButton { ButtonIndex = aufgabe == Tasten.Echolot ? MouseButton.Left : MouseButton.Right, Pressed = an, Position = GetViewport().GetMousePosition(), GlobalPosition = GetViewport().GetMousePosition() },
        };
        if (geraet == "Finger" && aufgabe == Tasten.Pause && !_laeuft && _anzeige.Knoepfe().FirstOrDefault() is { Text: { Length: > 0 } } weiter)
        {
            // in der Pause tippt der Finger auf den ersten Knopf der Tafel (Weiter)
            ((InputEventScreenTouch)e).Position = weiter.Mitte;
        }
        ArkadeFesthalten.Senden(e);
    }

    private static void Stick(JoyAxis x, JoyAxis y, Vector2 v)
    {
        ArkadeFesthalten.Senden(new InputEventJoypadMotion { Axis = x, AxisValue = v.X });
        ArkadeFesthalten.Senden(new InputEventJoypadMotion { Axis = y, AxisValue = -v.Y });
    }

    private void Daumen(string wo, Vector2 v, int nr)
    {
        var mitte = _anzeige.FingerOrt(wo);
        if (v == Vector2.Zero)
        {
            ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = nr, Pressed = false, Position = mitte });
            return;
        }
        var ort = mitte + (new Vector2(v.X, -v.Y) * _anzeige.StickRadius * 0.95f);
        ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = nr, Pressed = true, Position = mitte });
        ArkadeFesthalten.Senden(new InputEventScreenDrag { Index = nr, Position = ort, Relative = ort - mitte });
    }

    private void ZielprobeEnde(string[] geraete)
    {
        if (_zielBild < 0)
        {
            return;
        }
        _zielBild = int.MinValue;
        foreach (var g in geraete)
        {
            GD.Print($"ZIELPROBE {g}: " + string.Join(", ", new[] { "steuern", "zielen", "echolot", "werfen", "greifarm", "pause", "weiter", "schilder" }.Select(w => $"{w} {_zielGut.GetValueOrDefault(g + " " + w)}/{(w is "greifarm" or "pause" or "weiter" ? 1 : 8)}")));
        }
        foreach (var f in _zielFehler)
        {
            GD.Print("ZIELPROBE FEHLER " + f);
        }
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"ZIELPROBE {(_zielFehler.Count == 0 ? "gruen" : "ROT")}: hoechste Abweichung {_zielAbweichung:0.00} Grad, {_zielFehler.Count} Fehler"));
        GodotEnde.Beenden(GetTree(), _zielFehler.Count == 0 ? 0 : 1);
    }
}
