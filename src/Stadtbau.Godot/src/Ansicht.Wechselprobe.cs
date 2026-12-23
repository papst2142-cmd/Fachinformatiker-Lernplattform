using System.Globalization;
using Godot;
using Stadtbau.Core;

namespace Stadtbau.GodotWerkzeug;

/// <summary>
/// S 0.84.0: Probe „im selben Fenster wechseln = frisch geoeffnet“. <c>--wechselprobe &lt;ordner&gt;</c> speichert die Bildflaeche der
/// offenen Stadt (<c>w0.png</c>) und geht dann die Schritte aus <c>--wechselfolge a,b,…</c> durch, ueber dieselben Auswahlfelder wie
/// ein Mensch: <c>winter/weihnachten</c> (Jahreszeit/Fest) oder <c>fassung:0</c> (andere Stadt), je Schritt ein Bild (<c>w1.png</c> …).
/// Ein Lauf ohne Folge mit derselben Wahl auf der Befehlszeile gibt das Vergleichsbild (soll: 0 Bildpunkte anders).
/// </summary>
public partial class Ansicht
{
    private static string? WechselprobeOrdner => Wert("--wechselprobe");

    private int _wpSchritt, _wpWarte;

    private static double WechselprobeTakt(double delta) => WechselprobeOrdner is null ? delta : 1.0 / 60;

    private void WechselprobeSchritt()
    {
        if (WechselprobeOrdner is not { } ordner)
        {
            return;
        }
        _zeit = 0;
        _oberflaeche.Visible = _zeichen.Visible = false;
        if (_d is null || _k is null || _neubau is not null || _neubauNoetig || _bildUhr is not null || ++_wpWarte < 90)
        {
            return;
        }
        _wpWarte = 0;
        Directory.CreateDirectory(ordner);
        Speichern(ordner, string.Create(CultureInfo.InvariantCulture, $"w{_wpSchritt}.png"));
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"WECHSELPROBE Bild {_wpSchritt} {Jahreszeit()} {Fest() ?? "kein"} {_titel}, Neubau {_neubauMs:0} ms"));
        var folge = (Wert("--wechselfolge") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (_wpSchritt >= folge.Length)
        {
            GD.Print("WECHSELPROBE OK");
            Ende("wechselprobe");
            return;
        }
        var s = folge[_wpSchritt++];
        if (s.StartsWith("fassung:", StringComparison.Ordinal))
        {
            var n = long.Parse(s["fassung:".Length..], CultureInfo.InvariantCulture);
            _liste.Select(_eintraege.FindIndex(e => e.Fassung == n));
            AuswahlOeffnen();
            return;
        }
        var teile = s.Split('/');
        _jahrWahl.Select(GodotAnsicht.Jahreszeiten.Select(j => j.Wert).ToList().IndexOf(GodotAnsicht.JahreszeitAus(teile[0])));
        _festWahl.Select(GodotAnsicht.Feste.Select(f => f.Wert).ToList().IndexOf(GodotAnsicht.FestAus(teile[1])));
        VorschauNeu();
    }
}
