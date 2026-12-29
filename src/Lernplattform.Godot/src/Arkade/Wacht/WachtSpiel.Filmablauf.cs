using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur fuer die Videos (Dauerregel ARK-97): <c>--wacht-filmablauf ordner --wacht-filmart richtungen|treppe|sarg</c> mit <c>--fixed-fps 60</c>, Einzelbilder als
/// jpg durch die Spielkamera und aus vier Blickwinkeln. <c>richtungen</c>: aus dem Stand nach links, rechts, zurueck und schraeg, kurz angetippt und auf der
/// Stelle gedreht; dazu die unveraenderte Bewegung von Quaternius im selben Takt. <c>treppe</c>: hinauf, seitlich hinein, mit der Rolle ueber die Kante.
/// <c>sarg</c>: von allen Seiten, die frei sind, gegen einen Sarg laufen und an ihm entlang (ARK-111 F1).
/// </summary>
public sealed partial class WachtSpiel
{
    private static readonly (int Bilder, float Grad, float Blick, float Stick)[] Richtungsablauf =
    [
        (30, 0, 0, 0), (70, 90, 0, 1), (35, 0, 0, 0), (70, -90, 0, 1), (35, 0, 0, 0), (60, 180, 0, 1), (30, 0, 0, 0), (60, 45, 0, 1), (30, 0, 0, 0),
        (9, 90, 0, 0.6f), (45, 0, 0, 0), (9, -90, 0, 0.6f), (45, 0, 0, 0), (50, 0, 90, 0), (50, 0, -20, 0), (60, 0, -110, 0),
    ];

    private async void Filmablauf(string ordner)
    {
        var art = Angabe("--wacht-filmart");
        var (treppe, sarg) = (art == "treppe", art == "sarg");
        await Bilderlang(5);
        _tafel.Schliessen();
        foreach (var v in _vorschau) { v.Bild.QueueFree(); }
        _vorschau.Clear();
        Func<WachtEingabe> spieler;
        var laenge = Richtungsablauf.Sum(r => r.Bilder);
        var grund = 0f;
        if (treppe) { (spieler, laenge) = Treppenweg(); }
        else if (sarg) { (spieler, laenge) = Sargweg(); }
        else
        {
            Freiebahn(Vector2.Right);
            // in die Kamera schauen, damit links und rechts im Bild auch links und rechts sind
            grund = Winkelgrad(NVec.Normalize(Halle(Vector2.Down)));
            var nr = 0;
            spieler = () =>
            {
                var i = nr++;
                foreach (var r in Richtungsablauf) { if (i < r.Bilder) { return Geh(grund + r.Grad, grund + r.Blick, r.Stick); } i -= r.Bilder; }
                return Geh(grund, grund - 110, 0);
            };
        }
        SubViewport? original = null;
        WachtHeld? vorbild = null;
        if (!treppe && !sarg)
        {
            (original, vorbild) = _bild.Vorschau(WachtFigur.Bauen(_frau), new Vector2I(480, 540));
            AddChild(original);
            vorbild.NurOriginal = true;
            vorbild.OhneGepaeck();
        }
        var kameras = new List<(string Name, float Grad, SubViewport Bild, Camera3D Kamera)>();
        foreach (var (name, grad) in new[] { ("vorn", 0f), ("rechts", 270f), ("hinten", 180f), ("links", 90f) })
        {
            var v = new SubViewport { World3D = _fenster.FindWorld3D(), Size = new Vector2I(480, 540), Msaa3D = Viewport.Msaa.Msaa2X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
            AddChild(v);
            var k = new Camera3D { Near = 0.05f, Fov = 30, Current = true };
            v.AddChild(k);
            kameras.Add((name, grad, v, k));
        }
        _bild.Held.Gezeigt = (blick, ort, zeit) =>
        {
            var mitte = sarg ? _sargMitte : ort + new Vector3(0, 1.05f, 0);
            foreach (var k in kameras)
            {
                var w = Mathf.DegToRad(grund + k.Grad);
                k.Kamera.LookAtFromPosition(mitte + (sarg ? new Vector3(MathF.Sin(w) * 5, 4.2f, MathF.Cos(w) * 5) : new Vector3(MathF.Sin(w) * 5.4f, treppe ? 1.6f : 0.6f, MathF.Cos(w) * 5.4f)), mitte);
            }
            if (vorbild is null) { return; }
            vorbild.Zeigen(_welt, blick, Vector3.Zero, zeit);
            var g = Mathf.DegToRad(grund);
            original!.GetChildren().OfType<Camera3D>().First().LookAtFromPosition(new Vector3(MathF.Sin(g) * 5.4f, 1.65f, MathF.Cos(g) * 5.4f), new Vector3(0, 1.05f, 0));
        };
        _spieler = spieler;
        for (var i = 0; i < laenge; i++)
        {
            // zwei Takte sind ein Filmbild (30 je Sekunde)
            var filmt = i % 2 == 0;
            foreach (var v in kameras.Select(k => k.Bild).Append(original).OfType<SubViewport>()) { v.RenderTargetUpdateMode = filmt ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled; }
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (!filmt) { continue; }
            foreach (var k in kameras) { Filmbild(k.Bild, $"{ordner}/{k.Name}_{i / 2:000}.jpg"); }
            if (original is not null) { Filmbild(original, $"{ordner}/original_{i / 2:000}.jpg"); }
            Filmbild(_fenster, $"{ordner}/spiel_{i / 2:000}.jpg");
        }
        ArkadeEnde.Beenden(GetTree());
    }

    /// <summary>Raum mit einer Treppe, neben der das Podest weitergeht und auf der anderen Seite frei abfaellt; der Held laeuft die Punkte der Reihe nach ab.</summary>
    private (Func<WachtEingabe> Spieler, int Bilder) Treppenweg()
    {
        const float Z = WachtPlan.Zelle;
        for (_startzahl = 1; ; _startzahl++)
        {
            for (var nummer = 1; nummer <= 10; nummer++)
            {
                DungeonBeginnen(1, nummer);
                for (var r = 0; r < _dungeon.Raeume.Count; r++)
                {
                    var p = _dungeon.Raeume[r];
                    if (p.Treppe.Count == 0) { continue; }
                    var (i, j) = p.Treppe[0];
                    if (!p.Hoch.Contains((i - 1, j)) || !p.Hoch.Contains((i, j - 1)) || !p.Hoch.Contains((i - 1, j - 1)) || !p.Innen(i, j + 2)) { continue; }
                    RaumBetreten(r, 0);
                    NVec P(float x, float y) => new((i + x) * Z, (j + y) * Z);
                    (NVec Ort, bool Rolle)[] weg = [(P(0.5f, 1.7f), false), (P(0.5f, -0.4f), false), (P(-0.5f, -0.4f), false), (P(-0.5f, 0.25f), false), (P(0.5f, 0.25f), false), (P(0.5f, 1.5f), false), (P(0.5f, -0.4f), false), (P(-0.5f, 0.5f), false), (P(-0.5f, 1.9f), true)];
                    if (!weg.All(w => _raum.Frei(w.Ort, 0.36f)) || !Enumerable.Range(1, weg.Length - 2).All(k => _raum.FreieLinie(weg[k - 1].Ort, weg[k].Ort, 0.3f))) { continue; }
                    if (_raum.OhneKanten?.FreieLinie(weg[^2].Ort, weg[^1].Ort, 0.36f) != true) { continue; }
                    _besitz = new WachtBesitz();
                    _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl, true, null, _dungeon.Schwierigkeit, _besitz);
                    _welt.HinstellenFuerProbe(weg[0].Ort);
                    BildNeu();
                    _anzeige.Runde(_welt);
                    Spielen();
                    var (ziel, warte) = (1, 25);
                    return (() =>
                    {
                        if (ziel >= weg.Length || warte-- > 0) { return default; }
                        var hin = weg[ziel].Ort - _welt.Ort;
                        if (weg[ziel].Rolle)
                        {
                            ziel++;
                            return new WachtEingabe(Gehen: NVec.Normalize(hin), Ausweichen: true);
                        }
                        if (hin.Length() < 0.12f) { ziel++; warte = weg[Math.Min(ziel, weg.Length - 1)].Rolle ? 20 : 0; return default; }
                        return new WachtEingabe(Gehen: NVec.Normalize(hin));
                    }, 420);
                }
            }
        }
    }

    private Vector3 _sargMitte;

    /// <summary>Raum der Gruft mit einem Sarg, an dessen beide Enden und eine Laengsseite man herankommt; der Held laeuft dort je eine Weile dagegen.</summary>
    private (Func<WachtEingabe> Spieler, int Bilder) Sargweg()
    {
        for (_startzahl = 1; ; _startzahl++)
        {
            for (var nummer = 1; nummer <= 10; nummer++)
            {
                DungeonBeginnen(1, nummer);
                for (var r = 0; r < _dungeon.Raeume.Count; r++)
                {
                    if (!_dungeon.Raeume[r].Dinge.Any(d => d.Art == "sarg")) { continue; }
                    RaumBetreten(r, 0);
                    foreach (var d in _raum.Dinge.Where(d => d.Teil == "sarg"))
                    {
                        var k = WachtRaum.Klotz.Aus(d with { Halb = [1, 1] });
                        // eine Seite ist die Wand: die andere nehmen
                        var seite = _raum.Frei(k.Ecke(1.6f, 0), 0.4f) ? 1 : -1;
                        NVec[] stellen = [k.Ecke(0, -1.8f), k.Ecke(seite * 0.45f, -1.8f), k.Ecke(seite * 1.7f, -1.7f), k.Ecke(seite * 1.7f, 0), k.Ecke(seite * 1.7f, 1.7f), k.Ecke(seite * 0.45f, 1.8f), k.Ecke(0, 1.8f)];
                        if (!stellen.All(p => _raum.Frei(p, 0.4f)) || !Enumerable.Range(1, stellen.Length - 1).All(n => _raum.FreieLinie(stellen[n - 1], stellen[n], 0.37f))) { continue; }
                        _besitz = new WachtBesitz();
                        _welt = new WachtWelt(_zahlen, _raum, _wege, _startzahl, true, null, _dungeon.Schwierigkeit, _besitz);
                        _welt.HinstellenFuerProbe(stellen[0]);
                        BildNeu();
                        _anzeige.Runde(_welt);
                        Spielen();
                        _sargMitte = new Vector3(k.Mitte.X, 0.4f, k.Mitte.Y);
                        // je Stelle: hingehen, dann 40 Takte zur naechsten Stelle des Sargs druecken, zurueck
                        var (ziel, druck) = (0, 0);
                        var ziele = stellen.Select((p, n) => n is 0 or 6 ? k.Mitte : n is 1 or 5 ? p + ((n == 1 ? 1 : -1) * k.Laengs) : k.Ecke(seite * 0.5f, n == 2 ? -1 : n == 4 ? 1 : 0)).ToArray();
                        var tiefste = 0f;
                        return (() =>
                        {
                            var echt = WachtRaum.Klotz.Aus(d with { Halb = [0.5f, 1] });
                            if (_zahlen.Held.Radius - echt.Abstand(_welt.Ort) is var tief && tief > tiefste + 0.01f) { GD.Print($"Sargprobe Held {tiefste = tief:0.00} m im Sarg"); }
                            if (ziel >= stellen.Length) { return default; }
                            if (druck == 0)
                            {
                                var hin = stellen[ziel] - _welt.Ort;
                                if (hin.Length() > 0.12f) { return new WachtEingabe(Gehen: NVec.Normalize(hin)); }
                            }
                            if (++druck > 45) { (ziel, druck) = (ziel + 1, 0); return default; }
                            return new WachtEingabe(Gehen: NVec.Normalize(ziele[ziel] - _welt.Ort));
                        }, 720);
                    }
                }
            }
        }
    }
}
