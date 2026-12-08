using System.Globalization;
using System.Text;
using Godot;

namespace GodotProbe;

/// <summary>
/// GP-22 Punkt 1 und 3: (1) Texturformat auf dem Geraet belegen (Format, Groesse, Schichten, Mipmaps, Grafikspeicher der
/// Texturen; ausgepackt zu RGBA8 waeren es ein Vielfaches). (3) Rest-Ausreisser im Messlauf einzeln mit Ursache-Hinweisen
/// festhalten: Zeit im Abschnitt, Bildabstand, Hauptschleifen-Zeit (CPU), Speicherbereinigungen (.NET-GC) seit dem letzten Bild
/// und deren Pausenzeit.
/// </summary>
public partial class Haupt
{
    private const double AusreisserAbMs = 60;
    private const int AusreisserHoechstens = 24;

    private string _texturZeile = "Texturen: nicht geladen";
    private TextureLayered? _texFarbe, _texNormal;
    private readonly List<string> _ausreisser = [];
    private int _ausreisserGesamt;
    private double _letztesBildMs = -1;
    private readonly int[] _gcVorher = new int[3];
    private TimeSpan _gcPauseVorher, _gcPauseLaufStart;
    private int[] _gcLaufStart = new int[3];

    private void TexturenMerken(TextureLayered? farbe, TextureLayered? normal)
    {
        _texFarbe = farbe;
        _texNormal = normal;
        static string Eine(string name, TextureLayered? t) => t is null
            ? name + " fehlt"
            : string.Create(CultureInfo.InvariantCulture, $"{name} {t.GetFormat()} {t.GetWidth()}x{t.GetHeight()} x {t.GetLayers()} Schichten, Mipmaps {(t.HasMipmaps() ? "ja" : "nein")}");
        _texturZeile = "Texturen (Format der geladenen Datei): " + Eine("Farbe", farbe) + "; " + Eine("Normal", normal)
            + string.Create(CultureInfo.InvariantCulture, $"; Geraet kann: etc2 {Ja(OS.HasFeature("etc2"))}, astc {Ja(OS.HasFeature("astc"))}, s3tc {Ja(OS.HasFeature("s3tc"))}");
    }

    private static string Ja(bool b) => b ? "ja" : "nein";

    /// <summary>Zum Bericht: Format plus Grafikspeicher. ETC2 (4 Bit je Bildpunkt) beider Felder zusammen ~67 MB; ausgepackt zu
    /// RGBA8 (32 Bit) waeren es ~537 MB.</summary>
    private string TexturZeile()
    {
        var mb = Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / (1024.0 * 1024.0);
        long soll = 0;
        foreach (var t in new[] { _texFarbe, _texNormal })
        {
            if (t is not null)
            {
                soll += (long)t.GetWidth() * t.GetHeight() * t.GetLayers() * 4 * 4 / 3;
            }
        }
        var rgba8 = soll / (1024.0 * 1024.0);
        return _texturZeile + string.Create(CultureInfo.InvariantCulture,
            $"\nGrafikspeicher Texturen (Godot, alle): {mb:0} MB; beide Texturfelder ausgepackt zu RGBA8 waeren ~{rgba8:0} MB, als ETC2 ~{rgba8 / 8:0} MB");
    }

    private void AusreisserNeuerLauf()
    {
        _ausreisser.Clear();
        _ausreisserGesamt = 0;
        _letztesBildMs = -1;
        for (var g = 0; g < 3; g++)
        {
            _gcVorher[g] = GC.CollectionCount(g);
        }
        _gcLaufStart = [.. _gcVorher];
        _gcPauseVorher = GC.GetTotalPauseDuration();
        _gcPauseLaufStart = _gcPauseVorher;
    }

    /// <summary>Je Bild im Messlauf (nach dem Einschwingen): grosse Bildabstaende mit GC-Zahlen festhalten.</summary>
    private void AusreisserBild(double jetzt, string abschnitt, double seitMs)
    {
        var gc = new int[3];
        for (var g = 0; g < 3; g++)
        {
            gc[g] = GC.CollectionCount(g);
        }
        var pause = GC.GetTotalPauseDuration();
        var abstand = _letztesBildMs < 0 ? 0 : jetzt - _letztesBildMs;
        if (abstand >= AusreisserAbMs)
        {
            _ausreisserGesamt++;
            if (_ausreisser.Count < AusreisserHoechstens)
            {
                var prozess = Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0;
                _ausreisser.Add(string.Create(CultureInfo.InvariantCulture,
                    $"{abschnitt} bei {seitMs / 1000.0:0.0} s: {abstand:0.0} ms, Hauptschleife {prozess:0.0} ms, GC {gc[0] - _gcVorher[0]}/{gc[1] - _gcVorher[1]}/{gc[2] - _gcVorher[2]}, GC-Pause {(pause - _gcPauseVorher).TotalMilliseconds:0.0} ms"));
            }
        }
        Array.Copy(gc, _gcVorher, 3);
        _gcPauseVorher = pause;
        _letztesBildMs = jetzt;
    }

    private string AusreisserText()
    {
        var s = new StringBuilder();
        s.Append(string.Create(CultureInfo.InvariantCulture,
            $"Ausreisser ab {AusreisserAbMs:0} ms Bildabstand (GP-22; GC = .NET-Speicherbereinigungen Stufe 0/1/2 seit dem Bild davor): {_ausreisserGesamt}"));
        s.Append(string.Create(CultureInfo.InvariantCulture,
            $"; GC im ganzen Lauf {_gcVorher[0] - _gcLaufStart[0]}/{_gcVorher[1] - _gcLaufStart[1]}/{_gcVorher[2] - _gcLaufStart[2]}, Pause zusammen {(_gcPauseVorher - _gcPauseLaufStart).TotalMilliseconds:0.0} ms\n"));
        foreach (var a in _ausreisser)
        {
            s.Append("- ").Append(a).Append('\n');
        }
        if (_ausreisserGesamt > _ausreisser.Count)
        {
            s.Append("- (weitere ").Append(_ausreisserGesamt - _ausreisser.Count).Append(" nicht einzeln)\n");
        }
        return s.ToString();
    }
}
