using System.Globalization;
using Godot;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotEngine;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.82.0 (Weisung P12-959, Abnahmesatz W1 "bildpunktgleich zum Godot-Spiel"): Bildvergleich. Mit
/// <c>--bilderprobe &lt;liste&gt; &lt;ordner&gt; [--fest ...] [--jahreszeit ...] [--stufe ...]</c> macht das Werkzeug je Zeile der Liste
/// (<c>werkzeuge/godot/werkzeug_vergleich.txt</c>) ein Bild ohne Bedienelemente, mit genau den Schritten der Bilderprobe des Spiels
/// (<c>Haupt.Bilderprobe.cs</c>): fester Takt 1/60 s, 300 Bilder Vorlauf, je Blick 60 Bilder, Kamera der Engine mit Bereich 2 bis 80
/// und Neigung 0 bis 90, Uhr nach der Zeile. Das Spiel macht dieselben Bilder mit <c>--nur-stadt</c>; <c>bilderprobe.py vergleich</c>
/// muss 0 verschiedene Bildpunkte finden. Gegenprobe <c>--bilderprobe-gegenprobe</c>: jede Kamera 1 cm versetzt (muss abweichen).
/// </summary>
public partial class Ansicht
{
    private const int BpVorlauf = 300, BpJeBild = 60;

    private string[][] _bpListe = [];
    private string _bpOrdner = "";
    private int _bpBild = -1, _bpNr, _bpWarte;
    private bool _bpErstesBild;

    private static bool BilderprobeAn => Array.IndexOf(AlleArgs(), "--bilderprobe") is var i && i >= 0 && i + 2 < AlleArgs().Length;

    private static double BilderprobeTakt(double delta) => BilderprobeAn ? 1.0 / 60 : delta;

    /// <summary>Nach dem Aufbau: Liste lesen. Das Spiel zaehlt das erste Bild nach dem Aufbau noch nicht (seine Kamera entsteht erst
    /// in diesem Bild); das Werkzeug ueberspringt es darum ebenfalls (gleiche Uhr der Wellen in jedem Bild).</summary>
    private void BilderprobeStarten()
    {
        if (!BilderprobeAn)
        {
            return;
        }
        var a = AlleArgs();
        var i = Array.IndexOf(a, "--bilderprobe");
        _bpOrdner = a[i + 2];
        Directory.CreateDirectory(_bpOrdner);
        _bpListe = [.. File.ReadAllLines(a[i + 1]).Select(z => z.Trim()).Where(z => z.Length > 0 && !z.StartsWith('#'))
            .Select(z => z.Split(' ', StringSplitOptions.RemoveEmptyEntries))];
        _bpBild = 0;
        _bpErstesBild = true;
        _oberflaeche.Visible = false;
        GD.Print($"BILDERPROBE start {_bpListe.Length} Bilder, Fest {Fest() ?? "kein"}, Jahreszeit {Jahreszeit()}, Stufe {Grafik.StufenNamen[Math.Clamp(_g.Stufe, 0, 3)]}");
    }

    private void BilderprobeSchritt()
    {
        if (_bpBild < 0 || _k is null || _szene is null)
        {
            return;
        }
        if (_bpErstesBild)
        {
            _bpErstesBild = false;
            return;
        }
        _bpBild++;
        if (_bpBild < BpVorlauf)
        {
            return;
        }
        if (_bpNr >= _bpListe.Length)
        {
            File.WriteAllLines(Path.Combine(_bpOrdner, "bilder.txt"), _bpListe.Select(e => e[0] + ".png"));
            GD.Print("BILDERPROBE OK " + _bpListe.Length + " Bilder");
            _bpBild = -1;
            GodotEnde.Beenden(GetTree(), 0);
            return;
        }
        var e = _bpListe[_bpNr];
        float F(int n) => float.Parse(e[n], CultureInfo.InvariantCulture);
        var (x, z) = BpOrt(_szene, e[1], F(2), F(3));
        var gegen = AlleArgs().Contains("--bilderprobe-gegenprobe") ? 0.01f : 0f;
        var k = _k;
        _minute = int.Parse(e[7], CultureInfo.InvariantCulture);
        LichtSetzen();
        k.Bereich = (2f, 80f);
        k.NeigungBereich = (0f, 90f);
        k.Setzen(x + gegen, z);
        k.ZielY = _szene.BodenHoehe(x + gegen, z);
        k.Drehung = F(4);
        k.Neigung = F(6);
        if (Math.Abs(k.Abstand - F(5)) > 0.01f)
        {
            k.Zoomen(k.Abstand / F(5));
        }
        if (++_bpWarte < BpJeBild)
        {
            return;
        }
        GetViewport().GetTexture().GetImage().SavePng(Path.Combine(_bpOrdner, e[0] + ".png"));
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"BILDERPROBE {e[0]} ziel {x:F2} {z:F2} abst {k.Abstand:F2} neig {k.Neigung:F1} dreh {k.Drehung:F0} uhr {_minute} kacheln {string.Join(",", _geladen.Order())} dreiecke {RenderingServer.ViewportGetRenderInfo(GetViewport().GetViewportRid(), RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.PrimitivesInFrame)} aufrufe {RenderingServer.ViewportGetRenderInfo(GetViewport().GetViewportRid(), RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.DrawCallsInFrame)} zeit {_zeit:R} kamera {_kamera.GlobalTransform} fov {_kamera.Fov:R} nah {_kamera.Near:R} proj {_kamera.Projection} frustum {_kamera.Size:R}/{_kamera.FrustumOffset} licht {string.Join(";", (_lichtSpiel ?? _d!.LichtUm(_minute)).Select(v => v.ToString("R", CultureInfo.InvariantCulture)))}"));
        _bpNr++;
        _bpWarte = 0;
    }

    /// <summary>Ort einer Listenzeile plus Versatz (gleiche Regeln wie <c>Haupt.BpOrt</c> des Spiels).</summary>
    private static (float X, float Z) BpOrt(StadtSzene s, string ort, float dx, float dz)
    {
        var (x, z) = ort switch
        {
            "xz" => (0f, 0f),
            "mitte" => (s.Breite / 2, s.Tiefe / 2),
            _ when ort.StartsWith("ort:", StringComparison.Ordinal) => s.Ort(ort[4..]) is { } o ? (o.TuerX, o.TuerZ)
                : throw new ArgumentException("Ort unbekannt: " + ort),
            _ when ort.StartsWith("park:", StringComparison.Ordinal) => s.Parks.ElementAtOrDefault(int.Parse(ort[5..], CultureInfo.InvariantCulture)) is var (x1, z1, x2, z2) && x2 > x1
                ? ((x1 + x2) / 2, (z1 + z2) / 2) : throw new ArgumentException("Park unbekannt: " + ort),
            _ => throw new ArgumentException("Ort unbekannt: " + ort),
        };
        return (x + dx, z + dz);
    }
}
