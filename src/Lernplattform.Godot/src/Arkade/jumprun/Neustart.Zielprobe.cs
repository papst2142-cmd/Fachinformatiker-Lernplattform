using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisungen ARK-86 und ARK-86a: zielen Controller und Bildschirm-Sticks so gut wie die Maus? <c>--zielprobe controller</c> (am PC),
/// <c>--zielprobe tablet</c> (Controller am Android-Tablet, ein Modell, das Godot nicht kennt; mit <c>--touch</c>) oder <c>--zielprobe finger</c> (mit <c>--touch</c>).
/// Acht Gegner stehen rund um die Figur, auch genau ueber und unter ihr. Mit echten Ereignissen wird in jede der 8 Richtungen gezielt und geschossen: genau
/// der Gegner dort wird getroffen, kein anderer, und der Schuss beginnt an der Muendung. Dazu 24 Winkel rundum, und laufen, zielen, schießen und springen zugleich.
/// <c>--zielprobe-alt</c> ist die Gegenprobe: die Fassung vor ARK-86 (der linke Stick zielt, nach oben immer schraeg) und am Tablet die Achsenwache ohne Android.
/// </summary>
public sealed partial class Neustart
{
    private const float ZielX = 30, ZielY = 8, ZielWeit = 4;

    /// <summary>Womit gezielt wird; leer = keine Zielprobe.</summary>
    private string _zielprobe = "";

    /// <summary>Die Figur schwebt fest an ihrem Platz (nur so ist auch unter ihr Platz fuer einen Gegner).</summary>
    private bool _schwebt;

    private static readonly string[] Richtungsnamen = ["rechts", "rechts oben", "genau oben", "links oben", "links", "links unten", "genau unten", "rechts unten"];

    private static Level Zielstand(Level l)
    {
        var gegner = Enumerable.Range(0, 8).Select(i =>
        {
            var (s, c) = MathF.SinCos(i * MathF.PI / 4);
            var x = ZielX + (c * ZielWeit);
            var g = new Gegner(new GegnerAngabe("auge", x - 0.01f, x + 0.01f, 0, Schiesst: false));
            return g.Angabe with { Y = ZielY + Lauf.Anschlag + (s * ZielWeit) - ((g.Unten + g.Oben) / 2) };
        });
        return l with { StartX = ZielX, StartY = 0, Orte = [.. l.Orte.Select(o => o with { Decke = 0 })], Bahnen = [], Pressen = [], Winde = [], Daempfe = [], Boeden = [new(-20, 90, 0)], Platten = [], Kisten = [], Sperren = [], Luefter = [], Zellen = [], Sprueche = [], Schilder = [], Gegner = [.. gegner], Dinge = [.. l.Dinge.Where(d => d.Art == "schalter").Select(d => d with { X = 85, Y = 0 })] };
    }

    private void Schweben()
    {
        if (_schwebt)
        {
            (_lauf.X, _lauf.Y, _lauf.Vx, _lauf.Vy) = (ZielX, ZielY, 0, 0);
        }
    }

    private async void Zielprobe(bool alt)
    {
        _altesZielen = alt && _zielprobe != "tablet";
        ArkadeEingabe.EchtesGamepadFuerProbe = _ => _zielprobe == "controller";
        ArkadeEingabe.AndroidFuerProbe = _zielprobe == "tablet" && !alt;
        async Task Bilder(int n)
        {
            for (var i = 0; i < n; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        async Task Warten(double s)
        {
            await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
            await Bilder(3);
        }
        var fehler = 0;
        void Pruefen(string was, bool gut)
        {
            fehler += gut ? 0 : 1;
            GD.Print($"ZIEL {(gut ? "gut" : "FEHLER")}: {_zielprobe}, {was}");
        }
        static void Achse(JoyAxis a, float w) => ArkadeFesthalten.Senden(new InputEventJoypadMotion { Device = 0, Axis = a, AxisValue = w });
        var finger = _zielprobe == "finger";
        var unten = new HashSet<bool>();

        // Stick stellen: x nach rechts, y nach oben; (0, 0) = loslassen
        void Stick(bool rechts, Vector2 v)
        {
            if (!finger)
            {
                Achse(rechts ? JoyAxis.RightX : JoyAxis.LeftX, v.X);
                Achse(rechts ? JoyAxis.RightY : JoyAxis.LeftY, -v.Y);
                return;
            }
            var nr = rechts ? 1 : 0;
            var (mitte, r) = _anzeige.StickOrt(rechts);
            if (v == Vector2.Zero)
            {
                unten.Remove(rechts);
                ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = nr, Pressed = false, Position = mitte });
                return;
            }
            if (unten.Add(rechts))
            {
                ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = nr, Pressed = true, Position = mitte });
            }
            ArkadeFesthalten.Senden(new InputEventScreenDrag { Index = nr, Position = mitte + (new Vector2(v.X, -v.Y) * r), Relative = new(1, 1) });
        }
        void Schiessen(bool an)
        {
            // auf dem Bildschirm schießt der gezogene rechte Stick selbst
            if (!finger)
            {
                Achse(JoyAxis.TriggerRight, an ? 1 : 0);
            }
        }
        if (_bilderordner.Length == 0)
        {
            // ohne Bilder zaehlen nur die Regeln: weniger Bildpunkte rechnen
            GetViewport().Scaling3DScale = 0.25f;
        }
        // die Vorgabe des Geraets pruefen, nicht eine frueher gespeicherte Wahl
        _einstellung = new();
        await Warten(1);
        // ein echter Stick meldet sich zuerst aus der Ruhe, ein Finger tippt irgendwo hin
        if (finger)
        {
            ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = 5, Pressed = true, Position = new(300, 60) });
            ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = 5, Pressed = false, Position = new(300, 60) });
        }
        else
        {
            foreach (var a in new[] { JoyAxis.LeftX, JoyAxis.LeftY, JoyAxis.RightX, JoyAxis.RightY, JoyAxis.TriggerRight })
            {
                Achse(a, 0.05f);
            }
        }
        await Bilder(3);

        var zielt = !_altesZielen;
        for (var i = 0; i < 8; i++)
        {
            Neu();
            _schwebt = true;
            await Bilder(3);
            _schussOrte.Clear();
            var vorher = _lauf.Gegner.Select(g => g.Leben).ToArray();
            var w = i * MathF.PI / 4;
            Stick(zielt, Vector2.FromAngle(w) * 0.95f);
            await Bilder(4);
            Schiessen(true);
            var (schuesse, neben) = (0, 0f);
            void Zaehlen()
            {
                foreach (var e in _schussOrte)
                {
                    var (mx, my) = _lauf.Muendung();
                    neben = Math.Max(neben, new Vector2(e.X - mx, e.Y - my).Length());
                    schuesse++;
                }
                _schussOrte.Clear();
            }
            // der erste Schuss faellt schon, waehrend der Stick zur Seite geht (auf dem Bildschirm schießt der Stick selbst)
            Zaehlen();
            for (var t = 0; t < 400 && !_lauf.Gegner.Where((g, k) => g.Leben < vorher[k]).Any(); t++)
            {
                await Bilder(1);
                Zaehlen();
                if (_lauf.Zeit > 4)
                {
                    break;
                }
            }
            if (_bilderordner.Length > 0)
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                GetViewport().GetTexture().GetImage().SavePng($"{_bilderordner}/{i}_{Richtungsnamen[i].Replace(' ', '_')}.png");
            }
            Schiessen(false);
            Stick(zielt, Vector2.Zero);
            var getroffen = _lauf.Gegner.Select((g, k) => (k, weg: vorher[k] - g.Leben)).Where(p => p.weg > 0).Select(p => Richtungsnamen[p.k]).ToList();
            Pruefen($"{Richtungsnamen[i]}: getroffen {(getroffen.Count == 0 ? "niemand" : string.Join(", ", getroffen))}, {schuesse} Schuesse, hoechstens {neben * 100:0.0} cm neben der Muendung",
                getroffen.Count == 1 && getroffen[0] == Richtungsnamen[i] && schuesse > 0 && neben < 0.03f);
            await Bilder(3);
        }

        // rundum, auch zwischen den acht Richtungen und dicht neben den Achsen
        var schlecht = 0f;
        for (var grad = 0; grad < 360; grad += 5)
        {
            Stick(zielt, Vector2.FromAngle(grad * MathF.PI / 180) * 0.95f);
            await Bilder(3);
            schlecht = Math.Max(schlecht, Math.Abs(MathF.IEEERemainder((_lauf.Zielwinkel() * 180 / MathF.PI) - grad, 360)));
        }
        Pruefen($"72 Winkel rundum: groesste Abweichung {schlecht:0.0} Grad", schlecht < 1);
        Pruefen("Fadenkreuz zeigt, wohin der Stick zielt", _kreuz.Visible && _kreuz.Stick is not null && !_kreuz.An);
        Stick(zielt, Vector2.Zero);
        await Bilder(3);
        Pruefen("losgelassen: kein Fadenkreuz, die Figur zielt geradeaus", _kreuz.Stick is null && Math.Abs(MathF.Sin(_lauf.Zielwinkel())) < 0.05f);

        // alles zugleich wie mit Maus und Tastatur: nach links laufen, nach rechts oben zielen, schießen und dabei springen
        _schwebt = false;
        Neu();
        await Warten(0.3);
        _schussOrte.Clear();
        var x = _lauf.X;
        Stick(false, new(-0.95f, 0));
        if (zielt)
        {
            Stick(true, Vector2.FromAngle(MathF.PI / 3) * 0.95f);
        }
        Schiessen(true);
        await Warten(0.6);
        var (lief, blick, winkel) = (x - _lauf.X, _lauf.Blick, _lauf.Zielwinkel() * 180 / MathF.PI);
        // springen ohne den rechten Daumen: LB am Controller, linker Stick steil nach oben auf dem Bildschirm
        if (finger)
        {
            Stick(false, new(-0.6f, 0.78f));
        }
        else
        {
            ArkadeFesthalten.Senden(new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.LeftShoulder, Pressed = true });
        }
        var hoch = 0f;
        var vorSprung = _abgefeuert;
        for (var i = 0; i < 60 && (hoch < 1 || _abgefeuert == vorSprung); i++)
        {
            await Bilder(1);
            hoch = Math.Max(hoch, _lauf.Y);
        }
        ArkadeFesthalten.Senden(new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.LeftShoulder, Pressed = false });
        Pruefen($"zugleich: laeuft {lief:0.0} m nach links, schaut und zielt nach rechts oben ({winkel:0} Grad), springt {hoch:0.0} m und schießt dabei ({_abgefeuert - vorSprung})",
            lief > 1 && blick == 1 && Math.Abs(winkel - 60) < 1 && hoch > 0.8f && _abgefeuert > vorSprung);
        Schiessen(false);
        Stick(false, Vector2.Zero);
        Stick(true, Vector2.Zero);
        await Warten(1);
        var ruhe = _abgefeuert;
        await Warten(0.7);
        Pruefen("losgelassen: Figur steht, kein Schuss", Math.Abs(_lauf.Vx) < 0.01f && _abgefeuert == ruhe);
        if (finger)
        {
            // eine Tafel geht auf, waehrend beide Daumen aufliegen: danach ist nichts haengen geblieben, und die Sticks greifen wieder
            Stick(false, new(0.95f, 0));
            Stick(true, new(0, 0.95f));
            await Warten(0.3);
            Pause(true);
            await Warten(0.3);
            Pruefen("Pause bei gehaltenen Sticks: beide sind los", ArkadeEingabe.Richtung() == Vector2.Zero && ArkadeEingabe.Ziel() == Vector2.Zero);
            Stick(false, Vector2.Zero);
            Stick(true, Vector2.Zero);
            Pause(false);
            await Warten(0.8);
            x = _lauf.X;
            Stick(false, new(0.95f, 0));
            await Warten(0.5);
            Stick(false, Vector2.Zero);
            Pruefen($"nach der Pause greift der linke Stick wieder ({_lauf.X - x:0.0} m)", _lauf.X > x + 1);
        }
        else if (Kontext.Touch)
        {
            Pruefen("Controller am Tablet: Bildschirmknoepfe sind weg, Schießen wird gehalten", Geraet.Jetzt == ArkadeGeraet.Art.Controller && Halten && _anzeige.NurPause);
            ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = 5, Pressed = true, Position = new(300, 60) });
            ArkadeFesthalten.Senden(new InputEventScreenTouch { Index = 5, Pressed = false, Position = new(300, 60) });
            await Bilder(3);
            Pruefen("Controller am Tablet: ein Finger bringt Sticks und Knoepfe zurueck", !_anzeige.NurPause && !Halten);
            // der Stick meldet seinen Ausschlag nur einmal; das Umschalten vom Finger zum Controller darf ihn nicht loslassen
            Stick(false, new(0.95f, 0));
            await Warten(0.5);
            Pruefen($"vom Finger zum Controller: der gehaltene Stick wirkt weiter ({ArkadeEingabe.Richtung().X:0.00})", Geraet.Jetzt == ArkadeGeraet.Art.Controller && ArkadeEingabe.Richtung().X > 0.8f);
            Stick(false, Vector2.Zero);
        }
        GD.Print($"ZIELPROBE {_zielprobe} {(alt ? "Gegenprobe alte Fassung" : "neue Fassung")}: " + (fehler == 0 ? "alles gut" : $"FEHLER in {fehler} Pruefungen"));
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>Wo die Schuesse seit dem letzten Bild begannen (nur Zielprobe).</summary>
    private readonly List<Vector2> _schussOrte = [];

    private string _bilderordner = "";
}
