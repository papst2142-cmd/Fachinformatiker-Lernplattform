using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Nur fuer die Videos (Weisung ARK-94), Einzelbilder als jpg in einen Ordner. <c>--wacht-filmoriginal ordner</c>: geradeaus laufen, links die unveraenderte
/// Bewegung von Quaternius, daneben die Figur wie im Spiel, beide im selben Takt, von vorn und von hinten; die Kamera faehrt genau auf der Bahn mit.
/// <c>--wacht-film ordner</c>: Gehen oder Laufen (<c>--wacht-filmart gehen|laufen</c>) im echten Spiel, mit dem Stick gefuehrt, aus vier Blickwinkeln und durch
/// die Spielkamera, jeder Augenblick aus allen zugleich. Beide mit <c>--fixed-fps 60</c> und <c>--wacht-lauffigur mann|frau</c>.
/// </summary>
public sealed partial class WachtSpiel
{
    private static void Filmbild(Viewport v, string pfad) => v.GetTexture().GetImage().SaveJpg(pfad, 0.93f);

    private async void Filmoriginal(string ordner)
    {
        var frau = Angabe("--wacht-lauffigur") == "frau";
        _tafel.Schliessen();
        var raum = (_raum with { Breite = 200, Tiefe = 200, Start = [100, 20], Saeulen = [], Feuer = [], Kerzen = [], Dinge = [], Kaesten = null }).Leer();
        var w = new WachtWelt(_zahlen, raum, _wege, 1, ohneGegner: true);
        w.Hinstellen(new NVec(100, 20));
        var stellen = new List<(string Name, SubViewport Bild, WachtHeld Held, Camera3D Kamera)>();
        foreach (var original in new[] { true, false })
        {
            var (bild, held) = _bild.Vorschau(WachtFigur.Bauen(frau), new Vector2I(640, 720));
            AddChild(bild);
            held.NurOriginal = original;
            // das Original ist nur die Bewegung: ohne Schwert und Laterne, die nicht dazugehoeren
            if (original) { held.OhneGepaeck(); }
            var stoff = new StandardMaterial3D { AlbedoTexture = GD.Load<Texture2D>(_ordner + "grafik/wacht/boden.png"), Uv1Scale = new Vector3(20, 60, 1), AlbedoColor = new Color("9a9aa2") };
            bild.AddChild(new MeshInstance3D { Mesh = ArkadeFesthalten.Halten(new PlaneMesh { Size = new Vector2(40, 120) }), MaterialOverride = stoff, Position = new Vector3(100, 0, 40) });
            // die Bahn, damit das Schwanken neben der Mitte zu sehen ist
            bild.AddChild(new MeshInstance3D { Mesh = ArkadeFesthalten.Halten(new PlaneMesh { Size = new Vector2(0.05f, 120) }), MaterialOverride = ArkadeFesthalten.Halten(new StandardMaterial3D { AlbedoColor = new Color("f0b04c"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }), Position = new Vector3(100, 0.01f, 40) });
            stellen.Add((original ? "original" : "spiel", bild, held, bild.GetChildren().OfType<Camera3D>().First()));
        }
        for (var i = 0; i < 90 + 224; i++)
        {
            w.Schritt(i < 40 ? new WachtEingabe(Richtung: NVec.UnitY) : Geh(0, 0));
            foreach (var s in stellen) { s.Held.Zeigen(w, w.Blick, WachtBild.Welt(w.Ort), WachtWelt.Takt); }
            if (i < 90) { continue; }
            foreach (var (seite, hin) in new[] { ("vorn", 1f), ("hinten", -1f) })
            {
                var mitte = WachtBild.Welt(w.Ort) + new Vector3(0, 1.05f, 0);
                foreach (var s in stellen) { s.Kamera.LookAtFromPosition(mitte + new Vector3(0, 0.35f, hin * 6.2f), mitte); }
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                foreach (var s in stellen) { Filmbild(s.Bild, $"{ordner}/{s.Name}_{seite}_{i - 90:000}.jpg"); }
            }
        }
        ArkadeEnde.Beenden(GetTree());
    }

    private async void Film(string ordner)
    {
        var laufen = Angabe("--wacht-filmart") != "gehen";
        ArkadeEingabe.EchtesGamepadFuerProbe = d => d == 0;
        await Bilderlang(5);
        _tafel.Schliessen();
        foreach (var v in _vorschau) { v.Bild.QueueFree(); }
        _vorschau.Clear();
        _frau = Angabe("--wacht-lauffigur") == "frau";
        Fuehren("controller", default);
        await Bilderlang(2);
        var r = Vector2.Right;
        Freiebahn(r);
        var held = _bild.Held;
        var kameras = new List<(string Name, float Grad, SubViewport Bild, Camera3D Kamera)>();
        foreach (var (name, grad) in new[] { ("vorn", 0f), ("rechts", 270f), ("hinten", 180f), ("links", 90f) })
        {
            var v = new SubViewport { World3D = _fenster.FindWorld3D(), Size = new Vector2I(480, 540), Msaa3D = Viewport.Msaa.Msaa2X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
            AddChild(v);
            var k = new Camera3D { Near = 0.05f, Fov = 30, Current = true };
            v.AddChild(k);
            kameras.Add((name, grad, v, k));
        }
        var richtung = Winkelgrad(NVec.Normalize(Halle(r)));
        // im selben Bild, in dem die Figur sich stellt, ruecken die Kameras nach
        held.Gezeigt = (_, ort, _) =>
        {
            var mitte = ort + new Vector3(0, 1.05f, 0);
            foreach (var k in kameras)
            {
                var w = Mathf.DegToRad(richtung + k.Grad);
                k.Kamera.LookAtFromPosition(mitte + new Vector3(MathF.Sin(w) * 5f, 0.6f, MathF.Cos(w) * 5f), mitte);
            }
        };
        var hand = new Hand(r * (laufen ? 1 : 0.42f), r);
        var bilder = laufen ? 130 : 240;
        // Gehen ist langsam, dort genuegt jedes zweite Bild (30 je Sekunde)
        var jedes = laufen ? 1 : 2;
        for (var i = 0; i < bilder + 20; i++)
        {
            foreach (var k in kameras) { k.Bild.RenderTargetUpdateMode = i >= 20 && i % jedes == 0 ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled; }
            Fuehren("controller", hand);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (i < 20 || i % jedes != 0) { continue; }
            foreach (var k in kameras) { Filmbild(k.Bild, $"{ordner}/{k.Name}_{(i - 20) / jedes:000}.jpg"); }
            Filmbild(_fenster, $"{ordner}/spiel_{(i - 20) / jedes:000}.jpg");
        }
        ArkadeEnde.Beenden(GetTree());
    }

    private static float Winkelgrad(NVec r) => Mathf.RadToDeg(MathF.Atan2(r.X, r.Y));
}
