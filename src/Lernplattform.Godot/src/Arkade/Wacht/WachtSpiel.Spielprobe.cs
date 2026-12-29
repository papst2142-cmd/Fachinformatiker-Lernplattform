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
/// Nur zum Pruefen (Weisung ARK-90): <c>--wacht-spielprobe datei</c> misst dasselbe wie die Laufprobe, aber im echten Spiel: echte Raeume, die Eingabe kommt als
/// Maus, Tastatur, Controller oder Finger (<c>--wacht-spielgeraet maus|controller|finger</c>, Finger mit <c>--touch</c>), gemessen wird jedes gezeichnete Bild.
/// Geradeaus in acht Richtungen mit Blick nach vorn und quer, Gehen mit halbem Stick, Zickzack mit kreisendem Blick, und ein echter Kampf mit Treffern und Rollen.
/// Mit <c>--fixed-fps 60</c> starten, dann ist jedes Bild 1/60 s. <c>--wacht-laufprobe-alt</c> ist die Gegenprobe, <c>--wacht-spielbilder ordner</c> macht Nahbilder.
/// </summary>
public sealed partial class WachtSpiel
{
    /// <summary>Eingabe eines Augenblicks im Bild (x nach rechts, y nach oben): wohin laufen, wohin schauen, zuschlagen, rollen.</summary>
    private readonly record struct Hand(Vector2 Lauf, Vector2 Blick, bool Schlag = false, bool Rolle = false);

    private async void Spielprobe(string datei)
    {
        var geraet = Angabe("--wacht-spielgeraet") ?? "maus";
        var ordner = Angabe("--wacht-spielbilder");
        WachtHeld.WieTestprogramm6 = Hat("--wacht-laufprobe-alt");
        WachtHeld.WieMeldung23 = Hat("--wacht-griff-alt");
        ArkadeEingabe.EchtesGamepadFuerProbe = d => d == 0;
        _probeAus = new StreamWriter(datei) { AutoFlush = true };
        _probeAus.WriteLine("figur;abschnitt;bild;tun;tempo;kopf;rumpf;beine;arm_l;wo;kopf_nah_cm;kopf_seit_cm;brust_seit_cm;soll_kopf_cm;soll_brust_cm");
        await Bilderlang(5);
        _tafel.Schliessen();
        foreach (var v in _vorschau) { v.Bild.QueueFree(); }
        _vorschau.Clear();
        // ohne Bilder bleibt die Halle ungezeichnet: Eingabe, Regeln, Kamera und Figur rechnen genauso, nur schneller
        _rahmen.Visible = ordner is not null;
        var summen = new List<string>();
        foreach (var frau in Angabe("--wacht-lauffigur") is { } nur ? new[] { nur == "frau" } : [false, true])
        {
            _frau = frau;
            var name = frau ? "frau" : "mann";
            // ein Abschnitt: Eingabe je Bild, Messung an der Figur, wie das Spiel sie gerade zeichnet
            async Task Abschnitt(string was, int bilder, Func<int, Hand> hand, Vector2? gerade = null, int ab = 0)
            {
                var messer = new Klingenmesser(_bild.Held);
                // der Sollwert beginnt im selben Bild wie der Held, sonst liefen beide nicht im Schritt
                var (vorSoll, soll) = _bild.Vorschau(WachtFigur.Bauen(frau), new Vector2I(8, 8));
                AddChild(vorSoll);
                soll.NurOriginal = true;
                var quer = gerade is { } g ? Halle(new Vector2(g.X, g.Y)) is var h ? new Vector3(h.Y, 0, -h.X) : default : Vector3.Right;
                var (teile, nah, schnitte, n) = (new int[4], float.MaxValue, 0, 0);
                var (kopf, brust, sollKopf, sollBrust) = (new List<float>(), new List<float>(), new List<float>(), new List<float>());
                var treffer = 0;
                var traegt = new Traegt();
                void Messen(NVec hin, Vector3 ort, float zeit)
                {
                    soll.Zeigen(_welt, hin, ort, zeit);
                    if (++n <= ab) { return; }
                    var m = messer.Messen();
                    traegt.Dazu(_welt.Tun, _bild.Held.Klingenlage(), zeit);
                    var (k, b) = _bild.Held.Seitlich(quer);
                    var (ok, ob) = soll.Seitlich(quer);
                    kopf.Add(k); brust.Add(b); sollKopf.Add(ok); sollBrust.Add(ob);
                    for (var t = 0; t < 4; t++) { teile[t] += m.Schnitt[t] ? 1 : 0; }
                    schnitte += m.Schnitt.Any(x => x) ? 1 : 0;
                    nah = MathF.Min(nah, m.KopfNah);
                    _probeAus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name};{was};{n};{_welt.Tun};{_welt.Lauf.Length():0.00};{(m.Schnitt[0] ? 1 : 0)};{(m.Schnitt[1] ? 1 : 0)};{(m.Schnitt[2] ? 1 : 0)};{(m.Schnitt[3] ? 1 : 0)};{messer.Wo};{m.KopfNah * 100:0.0};{k * 100:0.0};{b * 100:0.0};{ok * 100:0.0};{ob * 100:0.0}"));
                }
                _bild.Held.Gezeigt = Messen;
                var leben = _welt.Leben;
                for (var i = 0; i < bilder && !_ende; i++)
                {
                    Fuehren(geraet, hand(i));
                    await Bilderlang(1);
                    if (_welt.Leben < leben) { treffer++; }
                    leben = _welt.Leben;
                    if (ordner is not null && i > ab + 20 && (i - ab) % 23 == 0 && (i - ab) / 23 <= 3) { await Nahaufnahme($"{ordner}/{name}_{was}_{(i - ab) / 23}"); }
                }
                Fuehren(geraet, default);
                _bild.Held.Gezeigt = null;
                vorSoll.QueueFree();
                float Weite(List<float> l) => l.Count == 0 ? 0 : (l.Max() - l.Min()) * 100;
                summen.Add(string.Create(CultureInfo.InvariantCulture, $"SUMME;{geraet};{name};{was};bilder {kopf.Count};klinge_im_koerper {schnitte};kopf {teile[0]};rumpf {teile[1]};beine {teile[2]};arm_l {teile[3]};kopf_nah_cm {nah * 100:0.0};einstecker {treffer};{traegt}")
                    + (gerade is null ? "" : string.Create(CultureInfo.InvariantCulture, $";kopf_cm {Weite(kopf):0.0};original {Weite(sollKopf):0.0};brust_cm {Weite(brust):0.0};original {Weite(sollBrust):0.0};abweichung_cm {kopf.Zip(sollKopf, (a, b) => MathF.Abs(a - b)).DefaultIfEmpty().Max() * 100:0.0}")));
                _probeAus.WriteLine(summen[^1]);
            }

            // ein echter Stick ruht zuerst: vorher zaehlt seine Achse nicht (Schutz vor Geisterachsen)
            Fuehren(geraet, default);
            await Bilderlang(2);
            var wahl = Angabe("--wacht-spielabschnitte")?.Split(',');
            bool Soll(string was) => wahl is null || wahl.Any(w => was.StartsWith(w, StringComparison.Ordinal));
            foreach (var (art, blick, stick) in new[] { ("steht", 0f, 0f), ("voraus", 0f, 1f), ("quer", 45f, 1f), ("quer", -45f, 1f), ("seitlich", 90f, 1f), ("zurueck", 180f, 1f), ("gehen", 0f, 0.42f) })
            {
                // langsam gehen kann man nur mit einem Stick
                if ((art == "gehen" && geraet == "maus") || !Soll(art)) { continue; }
                foreach (var k in new[] { 0, 1, 3, 6 })
                {
                    var r = Vector2.Right.Rotated(k * MathF.PI / 4);
                    Freiebahn(r);
                    var hin = r.Rotated(Mathf.DegToRad(blick));
                    await Abschnitt(string.Create(CultureInfo.InvariantCulture, $"{art}{blick:0}_richtung{k * 45}"), art == "gehen" ? 200 : 105, _ => new Hand(r * stick, hin), r, 38);
                }
            }
            if (Soll("zickzack"))
            {
                Freiebahn(Vector2.Right);
                await Abschnitt("zickzack", 480, i => new Hand(Vector2.Right.Rotated(i / 28 * 2.4f) * (geraet == "maus" || i / 90 % 2 == 0 ? 1 : 0.5f), Vector2.Right.Rotated(i * 0.045f), Schlag: i % 120 > 100, Rolle: i % 150 == 70));
            }
            for (var raum = 1; raum <= 3 && Soll("kampf"); raum++)
            {
                RaumBetreten(raum, 0);
                _ende = false;
                _besitz = new WachtBesitz();
                _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl + raum, false, null, _dungeon.Schwierigkeit, _besitz);
                BildNeu();
                _anzeige.Runde(_welt);
                Spielen();
                await Bilderlang(2);
                await Abschnitt($"kampf_raum{raum}", 480, i =>
                {
                    if (_welt.Gegner.MinBy(g => NVec.Distance(g.Ort, _welt.Ort)) is not { } g) { return new Hand(Vector2.Right.Rotated(i * 0.03f), Vector2.Right); }
                    var hin = Bildrichtung(g.Ort - _welt.Ort);
                    var weit = NVec.Distance(g.Ort, _welt.Ort);
                    // erst stehen bleiben und einstecken
                    if (i is > 60 and < 230 && weit < 2) { return new Hand(Vector2.Zero, hin); }
                    // hinlaufen, zuschlagen, zwischendurch seitlich weg
                    return i % 170 is > 110 and < 150 ? new Hand(hin.Rotated(1.7f), hin) : new Hand(weit > 1.3f ? hin : Vector2.Zero, hin, Schlag: weit < 1.9f, Rolle: i % 170 == 150);
                });
            }
            _ende = false;
        }
        foreach (var z in summen) { _probeAus.WriteLine(z); }
        ProbeFertig();
    }

    /// <summary>Eine Bewegung am Boden, wie sie im Bild aussieht (x nach rechts, y nach oben).</summary>
    private Vector2 Bildrichtung(NVec boden)
    {
        var d = _bild.Bildpunkt(WachtBild.Welt(_welt.Ort + boden)) - _bild.Bildpunkt(WachtBild.Welt(_welt.Ort));
        return new Vector2(d.X, -d.Y).Normalized();
    }

    /// <summary>Ein echter Raum ohne Gegner, der Held am Anfang der laengsten freien Strecke in dieser Richtung des Bildes.</summary>
    private void Freiebahn(Vector2 r)
    {
        RaumBetreten(0, 0);
        _besitz = new WachtBesitz();
        _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl, true, null, _dungeon.Schwierigkeit, _besitz);
        var hin = NVec.Normalize(Halle(r));
        if (!_bahnen.TryGetValue(r, out var platz))
        {
            platz = _bahnen[r] = Enumerable.Range(0, 1000).Select(i => new NVec(i % 32 * 0.8f, i / 32 * 0.8f)).Where(p => _raum.Frei(p, 0.5f))
                .MaxBy(p => Enumerable.Range(1, 24).TakeWhile(m => _raum.Frei(p + (hin * m * 0.5f), 0.4f) && _raum.FreieLinie(p, p + (hin * m * 0.5f), 0.4f)).Count());
        }
        _welt.HinstellenFuerProbe(platz);
        BildNeu();
        _anzeige.Runde(_welt);
        Spielen();
    }

    private readonly Dictionary<Vector2, NVec> _bahnen = [];
    private Hand _hand;

    private void Fuehren(string geraet, Hand h)
    {
        var vorher = _hand;
        _hand = h;
        if (geraet == "controller")
        {
            Achse(JoyAxis.LeftX, h.Lauf.X); Achse(JoyAxis.LeftY, -h.Lauf.Y);
            Achse(JoyAxis.RightX, h.Blick.X); Achse(JoyAxis.RightY, -h.Blick.Y);
            Achse(JoyAxis.TriggerRight, h.Schlag ? 1 : 0);
            Achse(JoyAxis.TriggerLeft, h.Rolle ? 1 : 0);
            return;
        }
        if (geraet == "finger")
        {
            // linker Finger laeuft; der rechte Stick zielt und schlaegt zugleich, darum nur beim Schlagen
            foreach (var (rechts, r, davor) in new[] { (false, h.Lauf, vorher.Lauf), (true, h.Schlag ? h.Blick : Vector2.Zero, vorher.Schlag ? vorher.Blick : Vector2.Zero) })
            {
                var (nr, mitte) = (rechts ? 1 : 0, _sticks.Mitte(rechts));
                if (r != Vector2.Zero && davor == Vector2.Zero) { Beruehren(nr, mitte, true); }
                if (r != Vector2.Zero) { Ziehen(nr, mitte + (new Vector2(r.X, -r.Y) * 130 * _fingerMass)); }
                if (r == Vector2.Zero && davor != Vector2.Zero) { Beruehren(nr, mitte, false); }
            }
            var rolle = _fingerKnoepfe.First(k => k.Aufgabe == ArkadeBelegung.Ausweichen).Mitte;
            if (h.Rolle != vorher.Rolle) { Beruehren(2, rolle, h.Rolle); }
            return;
        }
        // Maus: der Zeiger wird wirklich bewegt. Schaut er dorthin, wohin er laeuft, fuehrt die gedrueckte Maustaste, sonst laufen die Tasten
        var bild = GetViewport().GetVisibleRect().Size;
        // drei Meter vor dem Helden in Blickrichtung, am Boden
        var ziel = _bild.Held.GlobalPosition + (WachtBild.Welt(NVec.Normalize(h.Blick == Vector2.Zero ? NVec.UnitY : Halle(h.Blick))) * 3);
        if (h.Blick != Vector2.Zero) { Input.WarpMouse(_bild.Bildpunkt(ziel).Clamp(Vector2.One * 4, bild - (Vector2.One * 4))); }
        var fuehrt = !h.Schlag && h.Lauf != Vector2.Zero && h.Lauf.Normalized().Dot(h.Blick.Normalized()) > 0.999f;
        var taste = h.Schlag || fuehrt;
        if (h.Schlag != vorher.Schlag) { Tastendruck(Key.Shift, h.Schlag); }
        if (taste != _mausUnten)
        {
            _mausUnten = taste;
            var ort = GetViewport().GetMousePosition();
            ArkadeFesthalten.Senden(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = taste, Position = ort, GlobalPosition = ort });
        }
        foreach (var (k, an) in new[] { (Key.D, h.Lauf.X > 0.35f), (Key.A, h.Lauf.X < -0.35f), (Key.W, h.Lauf.Y > 0.35f), (Key.S, h.Lauf.Y < -0.35f) })
        {
            var soll = an && !fuehrt && !h.Schlag;
            if (_unten.Contains(k) == soll) { continue; }
            if (soll) { _unten.Add(k); } else { _unten.Remove(k); }
            Tastendruck(k, soll);
        }
        if (h.Rolle != vorher.Rolle) { Tastendruck(Key.Space, h.Rolle); }
    }

    private bool _mausUnten;
    private readonly HashSet<Key> _unten = [];

    /// <summary>Das Spiel haelt an, die Kamera geht nah heran: vier Blickwinkel desselben Augenblicks, dazu das Bild, wie das Spiel es zeigt.</summary>
    private async Task Nahaufnahme(string pfad)
    {
        var (lage, nah, fov) = (_bild.Kamera.GlobalTransform, _bild.Kamera.Near, _bild.Kamera.Fov);
        _laeuft = false;
        async Task Bild(string wie)
        {
            for (var i = 0; i < 2; i++) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
            _fenster.GetTexture().GetImage().SavePng($"{pfad}_{wie}.png");
        }
        await Bild("spiel");
        _anzeige.Visible = false;
        (_bild.Kamera.Near, _bild.Kamera.Fov) = (0.05f, 30);
        var mitte = _bild.Held.GlobalPosition + new Vector3(0, 1.1f, 0);
        foreach (var (wie, grad) in new[] { ("vorn", 0), ("rechts", 270), ("hinten", 180), ("links", 90) })
        {
            var w = _bild.Held.GlobalRotation.Y + Mathf.DegToRad(grad);
            _bild.Kamera.GlobalTransform = Transform3D.Identity.Translated(mitte + new Vector3(MathF.Sin(w) * 5.2f, 0.7f, MathF.Cos(w) * 5.2f)).LookingAt(mitte, Vector3.Up);
            await Bild(wie);
        }
        (_bild.Kamera.GlobalTransform, _bild.Kamera.Near, _bild.Kamera.Fov) = (lage, nah, fov);
        _anzeige.Visible = true;
        _laeuft = true;
    }
}
