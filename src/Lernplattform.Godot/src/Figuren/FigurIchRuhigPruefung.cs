// A 1.64.0 (Weisung P12-913 Punkt 1, Wunsch Nico: Schalter „Kamera wackelt in der Ich-Sicht beim Laufen“): Pruefung mit der echten
// Spielfigur (Spielfigur.Takt mit ichSicht = true, 60 Bilder je Sekunde, 4 s = mehrere ganze Schrittzyklen) beim Gehen, Joggen und
// Rennen. Schalter aus (ruhig): das Auge steht gegen den Boden der Figur still (Hoehe, seitlich, vor/zurueck je hoechstens 1 mm).
// Gegenprobe: Schalter an (wie A 1.63.0) muss wackeln (Hoehe mindestens 1 cm), sonst ist die Pruefung blind.
using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurIchRuhigPruefung
{
    /// <summary>Groesste Bewegung des Auges (m) gegen den Boden der Figur mit Schalter aus.</summary>
    public const float RuhigHoechstens = 0.001f;

    /// <summary>Kleinste Hoehen-Schwankung (m) mit Schalter an, sonst ist die Gegenprobe blind.</summary>
    public const float WackelnMindestens = 0.01f;

    /// <summary>Bewegungen der Pruefung (Name, Tempo m/s).</summary>
    public static readonly (string Name, float Ms)[] Bewegungen = [("gehen", 0.98f), ("joggen", FigurGang.RuhigMs), ("rennen", FigurGang.HoechstMs)];

    /// <summary>Schwankung des Auges (Hoehe, seitlich, vor/zurueck in m) ueber 4 s Bewegung mit dem Schalter <paramref name="ruhig"/>.</summary>
    public static (float Hoehe, float Seite, float Vor) Messen(Node wurzel, PyObjekt aussehen, float ms, bool ruhig)
    {
        var vorher = Ichwackeln.Ruhig;
        Ichwackeln.Ruhig = ruhig;
        var sf = new Spielfigur(aussehen);
        wurzel.AddChild(sf.Knoten);
        try
        {
            float minY = float.MaxValue, maxY = float.MinValue, minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            const float dt = 1f / 60f;
            for (var i = 0; i < 240; i++)
            {
                // geradeaus nach +Z (Blick 0 Grad), der Ort wandert mit dem Tempo
                var ort = new Vector3(0f, 0f, ms * dt * i);
                sf.Takt(dt, ort, 0f, 1f, ms, FigurTun.Gehen, ichSicht: true);
                var d = (sf.Auge ?? throw new InvalidOperationException("Ich-Sicht: kein Auge")) - ort;
                // die ersten 0,5 s (Anlauf aus dem Stehen in den Gang) zaehlen nicht
                if (i < 30) { continue; }
                (minX, maxX) = (Math.Min(minX, d.X), Math.Max(maxX, d.X));
                (minY, maxY) = (Math.Min(minY, d.Y), Math.Max(maxY, d.Y));
                (minZ, maxZ) = (Math.Min(minZ, d.Z), Math.Max(maxZ, d.Z));
            }
            return (maxY - minY, maxX - minX, maxZ - minZ);
        }
        finally
        {
            wurzel.RemoveChild(sf.Knoten);
            sf.Knoten.Free();
            Ichwackeln.Ruhig = vorher;
        }
    }

    /// <summary>Teil des Berichts (pruefung.json) und rote Funde: je Koerper und Bewegung ruhig und Gegenprobe.</summary>
    public static string Bericht(Node wurzel, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            var aus = new PyObjekt { { "koerper", k }, { "kleidung", "alltag" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "haut", "hell" }, { "bart", "keiner" }, { "oberteil", "cyan" } };
            foreach (var (art, ms) in Bewegungen)
            {
                var r = Messen(wurzel, aus, ms, true);
                var w = Messen(wurzel, aus, ms, false);
                if (Math.Max(r.Hoehe, Math.Max(r.Seite, r.Vor)) > RuhigHoechstens)
                {
                    rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Ich-Sicht ruhig {k} {art}: Auge bewegt sich (Hoehe {r.Hoehe * 1000f:0.0} mm, seitlich {r.Seite * 1000f:0.0} mm, vor {r.Vor * 1000f:0.0} mm, Grenze {RuhigHoechstens * 1000f:0.0} mm)"));
                }
                if (w.Hoehe < WackelnMindestens)
                {
                    rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Gegenprobe Ich-Sicht wackelt {k} {art}: Hoehe nur {w.Hoehe * 1000f:0.0} mm (Pruefung blind)"));
                }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"bewegung\":\"{art}\",\"ruhig_mm\":[{r.Hoehe * 1000f:0.00},{r.Seite * 1000f:0.00},{r.Vor * 1000f:0.00}],\"wackelt_mm\":[{w.Hoehe * 1000f:0.0},{w.Seite * 1000f:0.0},{w.Vor * 1000f:0.0}]}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG ich-ruhig {k} {art}: ruhig hoehe {r.Hoehe * 1000f:0.00} seite {r.Seite * 1000f:0.00} vor {r.Vor * 1000f:0.00} mm; wackelt hoehe {w.Hoehe * 1000f:0.0} seite {w.Seite * 1000f:0.0} vor {w.Vor * 1000f:0.0} mm"));
            }
        }
        return string.Join(",\n", zeilen);
    }
}
