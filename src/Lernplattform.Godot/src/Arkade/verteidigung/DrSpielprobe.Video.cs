using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Spielablauf als Video (Weisung ARK-97): <c>--write-movie datei.avi --fixed-fps 60 -- --spielprobe video --ablauf bauen|flug|gift|rundum|karte</c>.
/// Bedient wird wie in den anderen Proben mit echten Maus-Ereignissen; der weisse Pfeil zeigt im Video, wo die Maus ist.
/// </summary>
public sealed partial class DrSpielprobe
{
    private sealed partial class Mauspfeil : Control
    {
        private static readonly Vector2[] Form = [new(0, 0), new(0, 22), new(5.5f, 17), new(9.5f, 26), new(13, 24.5f), new(9, 16), new(16, 16)];

        public Vector2 Ort { get; set; }

        public override void _Process(double delta) => QueueRedraw();

        public override void _Draw()
        {
            if (Input.MouseMode == Input.MouseModeEnum.Captured)
            {
                return;
            }
            var p = Form.Select(f => Ort + (f * 1.3f)).ToArray();
            DrawColoredPolygon(p, Colors.White);
            DrawPolyline([.. p, p[0]], Colors.Black, 2, true);
        }
    }

    private Mauspfeil _pfeil = null!;

    private async Task Video()
    {
        var hand = new DrMausHand(_s);
        await AusStart(hand);
        foreach (var m in new[] { "prolog", "wilds_1" })
        {
            _s.Stand.Geschafft(m, 2, 300);
        }
        var schicht = new CanvasLayer { Layer = 100 };
        AddChild(schicht);
        schicht.AddChild(_pfeil = new Mauspfeil { Ort = GetViewport().GetVisibleRect().Size / 2 });
        switch (Angabe("--ablauf", "bauen"))
        {
            case "bauen":
                await VideoBauen(hand);
                break;
            case "flug":
                await VideoFlug(hand);
                break;
            case "karte":
                await VideoKarte(hand);
                break;
            case "gift":
            case "giftnah":
                await VideoGift(Angabe("--ablauf", "") == "giftnah");
                break;
            default:
                await VideoRundum();
                break;
        }
        Zeile("SPIELPROBE Video fertig");
    }

    /// <summary>Die Maus faehrt sichtbar zu ihrem Ziel und klickt dort.</summary>
    private async Task Klick(DrMausHand hand, Vector2 ort, int bilder = 34)
    {
        var von = _pfeil.Ort;
        for (var i = 1; i <= bilder; i++)
        {
            _pfeil.Ort = von.Lerp(ort, Mathf.SmoothStep(0, 1, i / (float)bilder));
            await hand.Hin(_pfeil.Ort);
        }
        await hand.Druck(ort);
        await Bild(14);
    }

    private Vector2 KnopfOrt(string id) => _s.Anzeige.Knoepfe.First(k => k.Id == id).Ort.GetCenter() * _s.Anzeige.Mass;

    /// <summary>Missionswahl auf der Karte: ueber Punkte fahren, freie und noch gesperrte waehlen, Kommandant wechseln.</summary>
    private async Task VideoKarte(DrMausHand hand)
    {
        await Bild(30);
        foreach (var (gebiet, nr) in new[] { ("prolog", 1), ("wilds", 1), ("ignis", 2), ("ironcoast", 2), ("frostfall", 3), ("wilds", 2) })
        {
            await Klick(hand, KnopfOrt($"punkt:{_s.Insel!.Punkte.ToList().FindIndex(p => p.Gebiet == gebiet && p.Nr == nr)}"), 44);
            await Bild(26);
        }
        await Klick(hand, KnopfOrt("kommandant:aris"), 44);
        await Bild(40);
    }

    /// <summary>Von der Karte in die Mission: bauen, ausbauen, Drachen schicken, Drachenruf, naechste Welle.</summary>
    private async Task VideoBauen(DrMausHand hand)
    {
        await Bild(30);
        await Klick(hand, KnopfOrt($"punkt:{_s.Insel!.Punkte.ToList().FindIndex(p => p.Mission == "wilds_1")}"));
        await Klick(hand, KnopfOrt("kommandant:aris"));
        await Klick(hand, KnopfOrt("kommandant:veyra"));
        await Klick(hand, KnopfOrt("starten"));
        await Bild(20);
        var sim = _s.Sim!;
        Vector2 Sockel(int nr) => _s.Steuerung.Schirm(sim.Karte.Sockel[nr], 0.3f);
        await Klick(hand, KnopfOrt("welle"));
        foreach (var (nr, art, stufe) in DrRegelprobe.Bauplan("wilds_1").Take(int.Parse(Angabe("--tuerme", "6"))))
        {
            while (sim.Kristalle < (stufe == 1 ? sim.Werte.Tuerme[art].Stufen[0].Preis : sim.AusbauPreis(nr) ?? 0) && !sim.Vorbei)
            {
                await Bild();
            }
            await Klick(hand, Sockel(nr));
            await Klick(hand, KnopfOrt(stufe == 1 ? $"bau:{art}" : "ausbauen"));
            await Klick(hand, KnopfOrt("sockel_zu"), 20);
            if (nr == 11)
            {
                await Klick(hand, KnopfOrt("drache"));
                await Ziel(hand);
            }
        }
        for (var i = 0; i < 1200 && (sim.Wesen.Count(w => w.Sichtbar) < 4 || sim.FaehigkeitRest > 0 || sim.Phase != DrPhase.Laeuft); i++)
        {
            await Bild();
        }
        await Klick(hand, KnopfOrt("drache"));
        await Ziel(hand);
        await Bild(50);
        if (Vorn() is { } w)
        {
            await Klick(hand, KnopfOrt("ruf"), 24);
            await Klick(hand, _s.Steuerung.Schirm(w.Weg.Bei(w.Meter + 1.5f).Ort, 0), 24);
        }
        await Bild(240);
    }

    private DrWesen? Vorn() => _s.Sim!.Wesen.Where(w => w.Sichtbar).MinBy(w => w.Rest);

    private async Task Ziel(DrMausHand hand)
    {
        if (Vorn() is { } w)
        {
            await Klick(hand, _s.Steuerung.Schirm(w.Weg.Bei(w.Meter + 4).Ort, 0));
        }
    }

    /// <summary>Mitten im Kampf selbst der Drache sein, danach zurueck zur Uebersicht.</summary>
    private async Task VideoFlug(DrMausHand hand)
    {
        await Herstellen(Lagen().First(l => l.Name == "Mitten im Kampf"));
        await Bild(50);
        await Klick(hand, KnopfOrt("direkt"));
        var s = _s.Sim!;
        var (dreh, ende, gerufen) = (0f, s.Zeit + 16, false);
        while (s.Zeit < ende && !s.Vorbei)
        {
            var ziel = s.Wesen.Where(w => w.Sichtbar).MinBy(w => w.Ort.DistanceTo(s.DracheOrt));
            var hin = ziel is null ? s.DirektBlick : ziel.Ort - s.DracheOrt;
            var weg = s.DirektBlick.AngleTo(hin);
            // ruhige Hand: die Maus wird weich schneller und langsamer
            dreh = Mathf.Lerp(dreh, Mathf.Clamp(weg * 0.09f, -0.03f, 0.03f), 0.12f);
            var nah = hin.Length() < 8;
            await hand.Fliegen(new Vector2(0, ziel is null || nah ? 0 : 1), dreh, nah && Math.Abs(weg) < 0.3f);
            if (!gerufen && nah && s.FaehigkeitRest <= 0)
            {
                await hand.Kurz("ruf");
                gerufen = true;
            }
        }
        await hand.Los();
        await hand.Kurz("direkt");
        await Bild(150);
    }

    /// <summary>Die Kamera geht um den Drachen (sitzen, abheben, fliegen, landen, angreifen) und um je ein Wesen jeder Art.</summary>
    private async Task VideoRundum()
    {
        _pfeil.Visible = false;
        var arten = Angabe("--wer", "drache,schatten,laeufer,schleicher").Split(',');
        foreach (var was in arten)
        {
            var drache = was == "drache";
            if (drache)
            {
                await Herstellen(Lagen().First(l => l.Name == "Sockel frei"));
            }
            else
            {
                // der Wachposten macht den Schleicher sichtbar
                var mission = _s.Werte.Wesen[was].Unsichtbar ? "wilds_2" : "wilds_1";
                _s.Starten(mission, _s.Werte.Missionen[mission].Drachen[0]);
                if (_s.Werte.Wesen[was].Unsichtbar)
                {
                    _s.Sim!.Bauen(8, "wache");
                }
                _s.Sim!.WelleRufen();
                while (!_s.Sim.Wesen.Any(w => w.Art == was && w.Meter > 8))
                {
                    _s.Sim.Schritt();
                    _s.Sim.Ereignisse.Clear();
                    if (_s.Sim.Zeit > 60)
                    {
                        throw new InvalidOperationException($"{was} kommt in Welle 1 von {mission} nicht frei auf den Weg");
                    }
                }
            }
            _s.Anzeige.Visible = false;
            var s = _s.Sim!;
            if (!drache)
            {
                // allein im Bild: in der Horde stehen andere vor der Kamera
                var eines = s.Wesen.Where(w => w.Art == was).MaxBy(w => w.Meter);
                s.Wesen.RemoveAll(w => w != eines);
            }
            var weg = s.Karte.Wege[0];
            if (drache)
            {
                // auf ein freies Stueck Weg, der Obelisk stuende der Kamera im Bild
                s.Schicken(weg.Bei(weg.Laenge * 0.62f).Ort);
                await Bild(330);
            }
            var kamera = new Camera3D { Fov = 40 };
            _s.AddChild(kamera);
            kamera.MakeCurrent();
            DrWesen? wer = null;
            var ort = Vector3.Zero;
            var bilder = drache ? 1080 : 660;
            for (var i = 0; i < bilder; i++)
            {
                if (!drache && wer is not { Da: true })
                {
                    // das vorderste, es laeuft frei und ist aus dem Felsentor heraus
                    wer = s.Wesen.Where(w => w.Art == was).MaxBy(w => w.Meter);
                    ort = Vector3.Zero;
                }
                var da = drache ? _s.Feld!.DracheOrt + new Vector3(0, 1.2f, 0) : s.Karte.Stand(wer?.Ort ?? weg.Bei(12).Ort, 0.6f);
                ort = ort == Vector3.Zero ? da : ort.Lerp(da, 0.15f);
                // ein Wesen erst vier Sekunden genau von der Seite (stehen die Fuesse?), dann einmal ringsum
                var seite = wer is null ? 0 : Mathf.Atan2(-wer.Richtung.Y, wer.Richtung.X);
                var w = drache ? i / 480f * Mathf.Tau : seite + (Math.Max(i - 240, 0) / 420f * Mathf.Tau);
                // beim Rundgang hoeher, damit kein Busch im Weg steht
                var hoch = drache ? 0.4f : Mathf.Lerp(0.22f, 0.6f, Mathf.Clamp((i - 200) / 60f, 0, 1));
                var auge = ort + (new Vector3(Mathf.Sin(w), hoch, Mathf.Cos(w)) * (drache ? 9 : 5));
                auge.Y = Math.Max(auge.Y, s.Karte.Hoehe(new Vector2(auge.X, auge.Z)) + 0.7f);   // nie in einem Huegel
                kamera.LookAtFromPosition(auge, ort);
                if (drache && i is 150 or 420)
                {
                    s.Schicken(weg.Bei(i == 150 ? weg.Laenge * 0.4f : weg.Laenge * 0.3f).Ort);
                }
                if (drache && i == 330)
                {
                    s.WelleRufen();
                }
                await Bild();
            }
            kamera.QueueFree();
        }
        _s.Anzeige.Visible = true;
    }
}
