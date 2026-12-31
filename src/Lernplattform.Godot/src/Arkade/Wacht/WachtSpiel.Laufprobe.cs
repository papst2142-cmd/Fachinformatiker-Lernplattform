using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur zum Pruefen (Weisung ARK-81 L3): <c>--wacht-laufprobe datei</c> laesst den Helden mit den echten Regeln (<see cref="WachtWelt"/>) laufen, stehen,
/// drehen, schlagen und ausweichen und misst in jedem Bild (60 je Sekunde) an der Figur, wie Godot sie zeichnet: schneidet die Klinge Kopf, Rumpf, Beine
/// oder den linken Arm (jede Ecke ueber ihre Knochen und Gewichte), und wie weit Kopf, Brust und Huefte beim Geradeauslaufen seitlich neben der Bahn
/// schwanken. Der Sollwert dafuer ist keine Zahl, sondern dieselbe Figur mit der unveraenderten Bewegung von Quaternius, in jedem Bild daneben gemessen (ARK-90). <c>--wacht-laufprobe-alt</c> stellt die Bewegung von Testprogramm 6 als Gegenprobe her. Mit <c>--wacht-laufbilder ordner</c> dazu Bilder.
/// </summary>
public sealed partial class WachtSpiel
{
    private sealed record Lauffall(string Name, int Bilder, Func<int, WachtEingabe> Eingabe, int Ab = 45, bool Gerade = false, bool Getroffen = false, bool Faellt = false);

    private static WachtEingabe Geh(float grad, float blick, float stick = 1)
    {
        // wie Tasten und Maus zugleich: laufen in die eine, schauen in die andere Richtung
        NVec R(float g) => new(MathF.Sin(g * MathF.PI / 180), MathF.Cos(g * MathF.PI / 180));
        return new WachtEingabe(Gehen: R(grad) * stick, Richtung: R(blick));
    }

    private static List<Lauffall> Lauffaelle()
    {
        var f = new List<Lauffall>
        {
            new("steht", 240, _ => new WachtEingabe(Richtung: NVec.UnitY)),
            new("dreht_im_stand", 240, i => new WachtEingabe(Richtung: new(MathF.Sin(i * 0.05f), MathF.Cos(i * 0.05f)))),
            new("anlaufen_anhalten", 300, i => i % 60 < 30 ? Geh(0, 0) : new WachtEingabe(Richtung: NVec.UnitY), 0),
            new("schlag_im_stand", 240, _ => new WachtEingabe(Richtung: NVec.UnitY, Schlag: true)),
            new("schlag_aus_dem_lauf", 300, i => i % 60 < 35 ? Geh(0, 0) : Geh(0, 0) with { Schlag = true }),
            new("seelenhieb", 150, i => new WachtEingabe(Richtung: NVec.UnitY, Seelenhieb: i == 20), 0),
            new("rolle", 200, i => Geh(0, 0) with { Ausweichen = i % 70 == 40 }),
            new("getroffen", 120, _ => new WachtEingabe(Richtung: NVec.UnitY), 0, Getroffen: true),
            new("getroffen_im_lauf", 120, _ => Geh(0, 0), 20, Getroffen: true),
            new("lauf_blick_kreist", 420, i => Geh(0, i * 1.7f), 0),
            new("lauf_blick_springt", 360, i => Geh(0, i / 24 * 137), 0),
            new("lauf_kreist", 420, i => Geh(i * 1.7f, 0), 0),
            new("lauf_springt", 360, i => Geh(i / 24 * 137, 0), 0),
            new("tempo_wechselt", 480, i => Geh(0, 40 * MathF.Sin(i * 0.02f), i / 40 % 3 * 0.35f + 0.3f), 0),
            new("schlag_dreht_lauf", 420, i => Geh(i / 50 * 90, i * 2.3f) with { Schlag = i % 50 > 30 }, 0),
            new("schlag_nach_rolle", 776, i => Geh(0, i * 3.1f) with { Ausweichen = i % 97 == 10, Schlag = i % 97 is > 12 and < 60 }, 0),
            new("schlag_jede_phase", 795, i => Geh(i / 159 * 70, 0) with { Schlag = i % 53 < 10 }, 0),
            new("hieb_nach_rolle", 150, i => Geh(0, 0) with { Ausweichen = i == 30, Seelenhieb = i is > 40 and < 70 }, 0),
            new("rolle_seitlich", 300, i => Geh(i / 75 * 90, 0) with { Ausweichen = i % 75 == 40 }, 0),
        };
        foreach (var ab in new[] { 0, 30, -30, 55, -55, 90, -90, 135, -135, 180 }) { f.Add(new($"lauf_blick_{ab}", 260, _ => Geh(0, ab), Gerade: true)); }
        foreach (var ab in new[] { 0, 30, -30, 55, -55, 90, -90, 180 }) { f.Add(new($"gehen_blick_{ab}", 300, _ => Geh(0, ab, 0.3f), Gerade: true)); }
        return f;
    }

    private async void Laufprobe(string datei)
    {
        var alt = Hat("--wacht-laufprobe-alt");
        var bilder = Angabe("--wacht-laufbilder");
        WachtHeld.WieTestprogramm6 = alt;
        WachtHeld.WieMeldung23 = Hat("--wacht-griff-alt");
        _tafel.Schliessen();
        using var aus = new StreamWriter(datei) { AutoFlush = true };
        aus.WriteLine("figur;fall;bild;tun;klinge_kopf;klinge_rumpf;klinge_beine;klinge_arm_l;kopf_nah_cm;kopf_seit_cm;brust_seit_cm;huefte_seit_cm;kopf_dreh;brust_dreh;huefte_dreh;neigung;wo;soll_kopf_cm;soll_brust_cm;soll_huefte_cm;laterne_grad;klinge_ueber_schulter_cm;klinge_seitlich_cm;spitze_boden_cm;klinge_cm");
        var zusammen = new List<string>();
        foreach (var frau in Angabe("--wacht-lauffigur") is { } nur ? new[] { nur == "frau" } : [false, true])
        {
            var figur = frau ? "frau" : "mann";
            var (vor, held) = _bild.Vorschau(WachtFigur.Bauen(frau), new Vector2I(900, 900));
            AddChild(vor);
            // dieselbe Figur mit der unveraenderten Bewegung: der Sollwert fuer das Schwanken
            var (vorSoll, soll) = _bild.Vorschau(WachtFigur.Bauen(frau), new Vector2I(8, 8));
            AddChild(vorSoll);
            soll.NurOriginal = true;
            var kamera = vor.GetChildren().OfType<Camera3D>().First();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var messer = new Klingenmesser(held);
            foreach (var fall in Lauffaelle().Where(f => Angabe("--wacht-lauffaelle") is not { } wahl || wahl.Split(',').Contains(f.Name)))
            {
                var raum = _raum with { Breite = 200, Tiefe = 200, Start = [100, 40], Saeulen = [], Feuer = [], Kerzen = [], Dinge = [], Kaesten = null };
                raum = raum.Leer();
                var w = new WachtWelt(_zahlen, raum, _wege, 1, ohneGegner: true);
                w.Hinstellen(new NVec(100, 40));
                // jede Bewegung beginnt aus dem ruhigen Stand, nicht aus dem Ende der vorigen
                for (var i = 0; i < 90; i++) { w.Schritt(new WachtEingabe(Richtung: NVec.UnitY)); held.Zeigen(w, w.Blick, WachtBild.Welt(w.Ort), WachtWelt.Takt); soll.Zeigen(w, w.Blick, WachtBild.Welt(w.Ort), WachtWelt.Takt); }
                var (sollKopf, sollBrust, abweichung) = (new List<float>(), new List<float>(), 0f);
                var (kopf, brust, huefte, dreh) = (new List<float>(), new List<float>(), new List<float>(), new List<float>());
                var laterne = new List<float>();
                var traegt = new Traegt();
                var (schnitte, teile, nah, erstes) = (0, new int[4], float.MaxValue, -1);
                for (var i = 0; i < fall.Bilder; i++)
                {
                    var vorher = w.Ort;
                    var tunVorher = w.Tun;
                    w.Schritt(fall.Eingabe(i));
                    foreach (var e in w.Ereignisse)
                    {
                        if (e.Art == WachtArt.Schlag) { held.Schlag(e.Nr); }
                        if (e.Art == WachtArt.Ausgewichen) { held.Rolle(_zahlen.Held.AusweichDauer); }
                    }
                    // wie im Spiel (WachtBild): die Bewegung beginnt mit dem Hieb; das Ereignis kommt erst, wenn er trifft, und fuehrte sie hier 0,24 s zu spaet
                    if (w.Tun == HeldTun.Hiebt && w.Zeit <= WachtWelt.Takt) { held.Hieb(_zahlen.Seelenhieb.Dauer); }
                    if (fall.Getroffen && i % 40 == 20) { held.Getroffen(); }
                    held.Zeigen(w, w.Blick, WachtBild.Welt(w.Ort), WachtWelt.Takt);
                    var m = messer.Messen();
                    var s = held.Seitlich();
                    soll.Zeigen(w, w.Blick, WachtBild.Welt(w.Ort), WachtWelt.Takt);
                    var o = soll.Seitlich();
                    var lage = held.Klingenlage();
                    if (i >= fall.Ab)
                    {
                        // nur wenn er wirklich traegt: Schlag, Hieb und Rolle fuehren die Klinge selbst, danach blendet die Haltung noch aus
                        traegt.Dazu(w.Tun, lage, WachtWelt.Takt);
                        for (var t = 0; t < 4; t++) { teile[t] += m.Schnitt[t] ? 1 : 0; }
                        if (m.Schnitt.Any(x => x)) { schnitte++; if (erstes < 0) { erstes = i; } }
                        nah = MathF.Min(nah, m.KopfNah);
                        kopf.Add(s.Kopf); brust.Add(s.Brust); huefte.Add(s.Huefte); dreh.Add(s.BrustDreh);
                        laterne.Add(MathF.Abs(held.Laternenpendel));
                        sollKopf.Add(o.Kopf); sollBrust.Add(o.Brust);
                        abweichung = MathF.Max(abweichung, MathF.Max(MathF.Abs(s.Kopf - o.Kopf), MathF.Abs(s.Brust - o.Brust)));
                    }
                    aus.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{figur};{fall.Name};{i};{w.Tun};{(m.Schnitt[0] ? 1 : 0)};{(m.Schnitt[1] ? 1 : 0)};{(m.Schnitt[2] ? 1 : 0)};{(m.Schnitt[3] ? 1 : 0)};{m.KopfNah * 100:0.0};{s.Kopf * 100:0.0};{s.Brust * 100:0.0};{s.Huefte * 100:0.0};{s.KopfDreh:0.0};{s.BrustDreh:0.0};{s.HuefteDreh:0.0};{held.Neigung:0.0};{messer.Wo};{o.Kopf * 100:0.0};{o.Brust * 100:0.0};{o.Huefte * 100:0.0};{held.Laternenpendel:0};{lage.UeberSchulter * 100:0.0};{lage.Seitlich * 100:0.0};{lage.Boden * 100:0.0};{lage.Laenge * 100:0.0}"));
                    if (bilder is not null && i >= fall.Ab && (i - fall.Ab) % 9 == 0 && (i - fall.Ab) / 9 < 5)
                    {
                        foreach (var (seite, winkel) in new[] { ("vorn", 0f), ("schraeg", 0.8f) })
                        {
                            var mitte = held.GlobalPosition + new Vector3(0, 1.1f, 0);
                            kamera.Position = mitte + new Vector3(MathF.Sin(winkel) * 6.4f, 0.4f, MathF.Cos(winkel) * 6.4f);
                            kamera.LookAt(mitte);
                            for (var b = 0; b < 2; b++) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
                            vor.GetTexture().GetImage().SavePng($"{bilder}/{figur}_{fall.Name}_{seite}_{(i - fall.Ab) / 9}.png");
                        }
                    }
                }
                float Weite(List<float> l) => l.Count == 0 ? 0 : l.Max() - l.Min();
                zusammen.Add(string.Create(CultureInfo.InvariantCulture, $"SUMME;{figur};{fall.Name};bilder {fall.Bilder - fall.Ab};klinge_im_koerper {schnitte};kopf {teile[0]};rumpf {teile[1]};beine {teile[2]};arm_l {teile[3]};kopf_nah_cm {nah * 100:0.0};laterne_grad {laterne.Max():0} im Mittel {laterne.Average():0};{traegt}")
                    + (fall.Gerade ? string.Create(CultureInfo.InvariantCulture, $";schwankt_kopf_cm {Weite(kopf) * 100:0.0};brust_cm {Weite(brust) * 100:0.0};huefte_cm {Weite(huefte) * 100:0.0};brust_dreh_grad {Weite(dreh):0.0};original_kopf_cm {Weite(sollKopf) * 100:0.0};original_brust_cm {Weite(sollBrust) * 100:0.0};groesste_abweichung_cm {abweichung * 100:0.0}") : ""));
            }
            vor.QueueFree();
            vorSoll.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        foreach (var z in zusammen) { aus.WriteLine(z); }
        aus.Flush();
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>
    /// Trage-Regel (ARK-94): beim Gehen und Laufen liegt die Klinge nie hoeher als die Schulter und ragt nie weiter als ihre eigene Laenge seitlich darueber
    /// hinaus; nie beruehrt sie den Boden, und immer zeigt sie mindestens 30 Grad nach unten (nie wie eine Lanze nach vorn, ARK-95). Gezaehlt ab 0,25 s nach dem letzten Schlag, Hieb oder der letzten Rolle:
    /// so lange dauert es, bis der Rest des Schlags ausgeblendet und der Arm wieder unten ist.
    /// </summary>
    private sealed class Traegt
    {
        private int _bilder, _hoch, _weit, _boden, _flach;
        private float _nach;
        private float _ruhe = 1, _hoechste = float.MinValue, _weiteste = float.MinValue, _tiefste = float.MaxValue, _flachste = float.MaxValue, _steilste = float.MinValue;

        public void Dazu(HeldTun tun, (float UeberSchulter, float Seitlich, float Boden, float Laenge, float Hinab) k, float zeit)
        {
            _ruhe = tun is HeldTun.Geht or HeldTun.Steht ? _ruhe + zeit : 0;
            if (tun != HeldTun.Geht || _ruhe < 0.25f) { return; }
            _bilder++;
            if (k.UeberSchulter > 0) { _hoch++; _nach = MathF.Max(_nach, _ruhe); }
            _weit += k.Seitlich > k.Laenge ? 1 : 0;
            _boden += k.Boden < 0 ? 1 : 0;
            _flach += k.Hinab < 30 ? 1 : 0;
            (_flachste, _steilste) = (MathF.Min(_flachste, k.Hinab), MathF.Max(_steilste, k.Hinab));
            (_hoechste, _weiteste, _tiefste) = (MathF.Max(_hoechste, k.UeberSchulter), MathF.Max(_weiteste, k.Seitlich), MathF.Min(_tiefste, k.Boden));
        }

        public override string ToString() => _bilder == 0 ? "traegt 0" : string.Create(CultureInfo.InvariantCulture,
            $"traegt {_bilder};zu_hoch {_hoch};zu_weit {_weit};im_boden {_boden};zu_flach {_flach};hinab_grad {_flachste:0} bis {_steilste:0};ueber_schulter_cm {_hoechste * 100:0};seitlich_cm {_weiteste * 100:0};boden_cm {_tiefste * 100:0}{(_hoch > 0 ? string.Create(CultureInfo.InvariantCulture, $";zu_hoch_bis {_nach:0.00} s Ruhe (1,00 = Beginn des Abschnitts)") : "")}");
    }

    /// <summary>Schneidet die Klinge den gezeichneten Koerper? Alle Netze am Skelett, jede Ecke wie im Bild gerechnet, ohne den Schwertarm selbst.</summary>
    private sealed class Klingenmesser
    {
        private readonly WachtHeld _held;
        private readonly Skeleton3D _sk;

        /// <summary>Knochen, an dessen Haut die Klinge im letzten Bild zuletzt schnitt (leer = nirgends).</summary>
        public string Wo { get; private set; } = "";

        private readonly List<(WachtBossGestalt.Koerper Netz, int[] Dreiecke, int[] Teil, int[] Ecken)> _netze = [];

        public Klingenmesser(WachtHeld held)
        {
            _held = held;
            _sk = held.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
            bool Unter(int b, string wurzel) { for (var x = b; x >= 0; x = _sk.GetBoneParent(x)) { if (_sk.GetBoneName(x) == wurzel) { return true; } } return false; }
            var art = Enumerable.Range(0, _sk.GetBoneCount()).Select(b => Unter(b, "clavicle_r") ? -1 : Unter(b, "neck_01") ? 0 : Unter(b, "clavicle_l") ? 3 : Unter(b, "thigh_l") || Unter(b, "thigh_r") ? 2 : 1).ToArray();
            foreach (var n in _sk.GetChildren().OfType<MeshInstance3D>().Where(n => n.Skin is not null && n.Visible))
            {
                var k = WachtBossGestalt.Koerper.Lesen(n, _sk);
                var (dreiecke, teil) = (new List<int>(), new List<int>());
                for (var d = 0; d < k.Dreiecke.Length; d += 3)
                {
                    var a = new[] { art[k.Haupt(k.Dreiecke[d])], art[k.Haupt(k.Dreiecke[d + 1])], art[k.Haupt(k.Dreiecke[d + 2])] };
                    if (a.Any(x => x < 0)) { continue; }
                    dreiecke.AddRange([k.Dreiecke[d], k.Dreiecke[d + 1], k.Dreiecke[d + 2]]);
                    teil.Add(a.Min());
                }
                _netze.Add((k, [.. dreiecke], [.. teil], [.. dreiecke.Distinct()]));
            }
        }

        public (bool[] Schnitt, float KopfNah) Messen()
        {
            var lage = Enumerable.Range(0, _sk.GetBoneCount()).Select(_sk.GetBoneGlobalPose).ToArray();
            var mass = _held.Scale.X;
            var klinge = _held.Klinge();
            var schnitt = new bool[4];
            var nah = float.MaxValue;
            Wo = "";
            foreach (var (netz, dreiecke, teil, ecken) in _netze)
            {
                var v = new Vector3[netz.Netz.Length];
                foreach (var e in ecken) { v[e] = netz.Bei(e, lage); }
                for (var t = 0; t < teil.Length; t++)
                {
                    var (a, b, c) = (v[dreiecke[3 * t]], v[dreiecke[(3 * t) + 1]], v[dreiecke[(3 * t) + 2]]);
                    foreach (var (von, bis) in klinge)
                    {
                        if (teil[t] == 0) { nah = MathF.Min(nah, Geometry3D.GetClosestPointToSegment(a, von, bis).DistanceTo(a) * mass); }
                        if (!schnitt[teil[t]] && Geometry3D.SegmentIntersectsTriangle(von, bis, a, b, c).VariantType != Variant.Type.Nil) { (schnitt[teil[t]], Wo) = (true, _sk.GetBoneName(netz.Haupt(dreiecke[3 * t]))); }
                    }
                }
            }
            return (schnitt, nah);
        }
    }
}
