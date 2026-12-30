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
/// Nur zum Pruefen (Nico 28.12.2026: Schrittklang mal da, mal nicht; leichtes Gehen nach links und rechts aus dem Stand sieht falsch aus):
/// <c>--wacht-gangprobe datei</c> laesst den Helden in alle acht Richtungen zu seinem Blick gehen, tippen (kurz antippen aus dem Stand), langsam gehen
/// und sich auf der Stelle drehen. Gemessen wird an der gezeichneten Figur: setzt eine Sohle auf, muss in diesem Bild ein Schritt klingen, sonst nie; und
/// wie weit ein stehender Fuss ueber den Boden rutscht. Erwartet wird beides nach der Bewegung selbst, nicht nach der Erkennung des Spiels.
/// </summary>
public sealed partial class WachtSpiel
{
    private async void Gangprobe(string datei)
    {
        _probeAus = new StreamWriter(datei) { AutoFlush = true };
        _tafel.Schliessen();
        await Bilderlang(3);
        SetProcess(false);
        var (vor, held) = _bild.Vorschau(WachtFigur.Bauen(_frau), new Vector2I(64, 64));
        AddChild(vor);
        await Bilderlang(1);
        if (Hat("--wacht-gangprobe-bilder"))
        {
            _einzeln = true;
            Gehen(held, _ => new WachtEingabe(Gehen: Dreh(new NVec(0, 1), 45), Richtung: NVec.UnitY), 6, 40);
            Gehen(held, _ => new WachtEingabe(Gehen: Dreh(new NVec(0, 1), -90), Richtung: NVec.UnitY), 12, 40);
            Gehen(held, _ => new WachtEingabe(Richtung: -NVec.UnitY), 50, 0);
            _einzeln = false;
        }
        foreach (var last in new[] { 1.10f, 1f, 0.88f })
        {
            foreach (var (name, tempo, dauer) in new[] { ("laufen", 1f, 240), ("gehen", 0.35f, 240), ("schlendern", 0.18f, 240), ("tippen 0,10 s", 1f, 6), ("tippen 0,20 s", 1f, 12), ("tippen 0,35 s", 1f, 21) })
            {
                foreach (var grad in new[] { 0, 45, 90, 135, 180, -135, -90, -45 })
                {
                    var (r, gefuehrt) = Gehen(held, w => new WachtEingabe(Gehen: Dreh(new NVec(0, 1), grad) * tempo * last / 1.1f, Richtung: NVec.UnitY), dauer, dauer < 60 ? 45 : 0);
                    var soll = WachtGang.SchritteJeSekunde(Mathf.DegToRad(grad), _zahlen.Held.Tempo * tempo * last, 1.12f) * dauer / 60;
                    var fall = string.Create(CultureInfo.InvariantCulture, $"{name}, Tempo {last:0.00}, {grad} Grad zum Blick");
                    Belegt(string.Create(CultureInfo.InvariantCulture, $"Klang {fall}: {r.Klaenge} Schritte, davon ohne aufgesetzten Fuss {r.Falsch}, tiefster Fuss {r.Tief * 100:0.0} cm{(dauer < 60 ? "" : $", nach der Bewegung {soll:0.0}")}"), r.Falsch == 0 && dauer < 60 ? r.Klaenge is 1 or 2 or 3 && r.Tief > -0.01f : r.Falsch == 0 && MathF.Abs(r.Klaenge - soll) < 1.3f && r.Tief > -0.01f);
                    Belegt(string.Create(CultureInfo.InvariantCulture, $"Rutschen {fall}: stehender Fuss {r.Rutscht * 100:0} Prozent des Weges ({gefuehrt:0.0} m)"), dauer < 60 || r.Rutscht < Original(grad) + RutschMehr);
                }
            }
        }
        foreach (var grad in new[] { 30, -30, 90, -90, 135, -135, 180 })
        {
            var (r, _) = Gehen(held, _ => new WachtEingabe(Richtung: Dreh(NVec.UnitY, grad)), 90, 0);
            var braucht = Math.Abs(grad) > 45;
            Belegt(string.Create(CultureInfo.InvariantCulture, $"Drehen auf der Stelle um {grad} Grad: {r.Klaenge} Schritte gehoert, Huefte am Ende {r.Huefte:0} Grad, Kopf {r.Kopf:0} Grad, Fuesse rutschen {r.Weg * 100:0} cm"),
                (braucht ? r.Klaenge is >= 2 and <= 4 : r.Klaenge == 0) && MathF.Abs(Kurz(r.Kopf - grad)) < 3);
        }
        vor.QueueFree();
        ProbeFertig();

        static float Kurz(float g) => MathF.IEEERemainder(g, 360);
        static NVec Dreh(NVec v, float grad) { var (s, c) = MathF.SinCos(grad * MathF.PI / 180); return new NVec((v.X * c) + (v.Y * s), (v.Y * c) - (v.X * s)); }
    }

    private static bool _einzeln;

    /// <summary>So viel darf ein stehender Fuss hoechstens mehr rutschen als in der unveraenderten Bewegung (beim Mischen zweier Richtungen).</summary>
    private const float RutschMehr = 0.15f;

    /// <summary>Anteil des Weges, den der tiefere Fuss in den Originalen rutscht, mit demselben Mass gemessen (Abrollen und Flug zaehlen mit): der groessere Wert aus Gehen und Joggen.</summary>
    private static float Original(int grad) => Math.Abs(grad) switch { 0 => 0.13f, 45 => 0.19f, 90 => 0.55f, 135 => 0.41f, _ => 0.60f };

    private ((int Falsch, float Rutscht, float Weg, float Huefte, float Kopf, int Klaenge, float Tief), float Strecke) Gehen(WachtHeld held, Func<WachtWelt, WachtEingabe> eingabe, int takte, int danach)
    {
        var w = new WachtWelt(_zahlen, (_raum with { Breite = 200, Tiefe = 200, Start = [100, 100] }).Leer(), _wege, 1, ohneGegner: true);
        w.Hinstellen(new NVec(100, 100));
        void Bild(in WachtEingabe e) { w.Schritt(e); held.Zeigen(w, w.Blick, WachtBild.Welt(w.Ort), WachtWelt.Takt); }
        for (var i = 0; i < 90; i++) { Bild(new WachtEingabe(Richtung: NVec.UnitY)); }
        var zuletzt = new[] { held.Fussort(0), held.Fussort(1) };
        var (hoehen, gehoert, rutscht, boden, start) = (new[] { new List<float>(), new List<float>() }, new List<int>(), 0f, 0f, w.Ort);
        for (var i = 0; i < takte + danach; i++)
        {
            var vorher = w.Ort;
            Bild(i < takte ? eingabe(w) : new WachtEingabe(Richtung: NVec.UnitY));
            var steht = float.MaxValue;
            for (var f = 0; f < 2; f++)
            {
                var ort = held.Fussort(f);
                hoehen[f].Add(held.Sohle(f));
                if (held.Sohle(f) < 0.05f) { steht = MathF.Min(steht, new Vector2(ort.X - zuletzt[f].X, ort.Z - zuletzt[f].Z).Length()); }
                zuletzt[f] = ort;
            }
            if (steht < float.MaxValue) { rutscht += steht; boden += NVec.Distance(w.Ort, vorher); }
            if (held.Auftritt) { gehoert.Add(i); }
            if (_einzeln) { _probeAus!.WriteLine(string.Create(CultureInfo.InvariantCulture, $"bild {i} {w.Ort.X - 100:0.000} {w.Ort.Y - 100:0.000} l {held.Fussort(0).X - 100:0.000} {held.Fussort(0).Z - 100:0.000} {held.Sohle(0) * 100:0.0} r {held.Fussort(1).X - 100:0.000} {held.Fussort(1).Z - 100:0.000} {held.Sohle(1) * 100:0.0}{(held.Auftritt ? " KLANG" : "")}")); }
        }
        // jeder Klang muss zu einem Fuss gehoeren, der gerade eben herunterkam: jetzt hoechstens 1,5 cm ueber seinem Tiefpunkt, kurz davor mindestens 2 cm hoeher
        bool Kommt(List<float> h, int k)
        {
            float[] Von(int a, int b) => [.. h.Skip(Math.Max(0, a)).Take(Math.Min(h.Count, b) - Math.Max(0, a))];
            var (jetzt, vorher) = (Von(k - 1, k + 4), Von(k - 14, k));
            var tief = Von(k - 14, k + 10).Min();
            return vorher.Length > 0 && jetzt.Min() < tief + 0.015f && vorher.Max() > tief + 0.02f;
        }
        var falsch = gehoert.Count(k => !hoehen.Any(h => Kommt(h, k)));
        var (kopf, _, huefte) = held.Gezeichnet;
        return ((falsch, boden > 0 ? rutscht / boden : 0, rutscht, Mathf.RadToDeg(huefte), Mathf.RadToDeg(kopf), gehoert.Count, hoehen.Min(h => h.Min())), NVec.Distance(start, w.Ort));
    }
}
