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

    private readonly record struct BildEintrag(int Abschnitt, string Name, double Seit, double Abstand, double Prozess, int Gc0, int Gc1, int Gc2, double PauseMs);

    private readonly List<BildEintrag> _bilder = [];

    private void AusreisserNeuerLauf()
    {
        _bilder.Clear();
        _letztesBildMs = -1;
        for (var g = 0; g < 3; g++)
        {
            _gcVorher[g] = GC.CollectionCount(g);
        }
        _gcLaufStart = [.. _gcVorher];
        _gcPauseVorher = GC.GetTotalPauseDuration();
        _gcPauseLaufStart = _gcPauseVorher;
    }

    /// <summary>Je Bild im Messlauf (nach dem Einschwingen): Bildabstand, Hauptschleife und GC festhalten.</summary>
    private void AusreisserBild(double jetzt, int abschnitt, string name, double seitMs)
    {
        var gc = new int[3];
        for (var g = 0; g < 3; g++)
        {
            gc[g] = GC.CollectionCount(g);
        }
        var pause = GC.GetTotalPauseDuration();
        if (_letztesBildMs >= 0)
        {
            _bilder.Add(new BildEintrag(abschnitt, name, seitMs, jetzt - _letztesBildMs, Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0,
                gc[0] - _gcVorher[0], gc[1] - _gcVorher[1], gc[2] - _gcVorher[2], (pause - _gcPauseVorher).TotalMilliseconds));
        }
        Array.Copy(gc, _gcVorher, 3);
        _gcPauseVorher = pause;
        _letztesBildMs = jetzt;
    }

    private static double Mitte(List<double> w)
    {
        if (w.Count == 0)
        {
            return 0;
        }
        w.Sort();
        return w.Count % 2 == 1 ? w[w.Count / 2] : (w[(w.Count / 2) - 1] + w[w.Count / 2]) / 2;
    }

    /// <summary>GP-24 "Ruckler je Minute": ein Ruckler ist ein Bild, das mindestens einen Bildtakt (bei 60 Hz 16,7 ms) laenger
    /// dauert als die Mitte seines Abschnitts (bei VSync: ein Takt mehr als sonst, das spuert man als Stocken).</summary>
    private string AusreisserText()
    {
        double hz = DisplayServer.ScreenGetRefreshRate();
        hz = hz is > 20 and < 500 ? hz : 60.0;
        var takt = 1000.0 / hz;
        var mitten = _bilder.GroupBy(b => b.Abschnitt).ToDictionary(g => g.Key, g => Mitte([.. g.Select(b => b.Abstand)]));
        var ruckler = _bilder.Where(b => b.Abstand >= mitten[b.Abschnitt] + takt).ToList();
        var messS = _bilder.Sum(b => b.Abstand) / 1000.0;
        var jeMin = messS > 0 ? ruckler.Count * 60.0 / messS : 0;
        var ab60 = _bilder.Count(b => b.Abstand >= AusreisserAbMs);
        var s = new StringBuilder();
        s.Append(string.Create(CultureInfo.InvariantCulture,
            $"Ruckler je Minute (GP-24): {jeMin:0.0} ({ruckler.Count} Ruckler in {messS:0} s; Ruckler = Bild mindestens einen Bildtakt ({takt:0.0} ms) laenger als die Mitte seines Abschnitts); Bilder ab {AusreisserAbMs:0} ms: {ab60}"));
        s.Append(string.Create(CultureInfo.InvariantCulture,
            $"; GC im ganzen Lauf {_gcVorher[0] - _gcLaufStart[0]}/{_gcVorher[1] - _gcLaufStart[1]}/{_gcVorher[2] - _gcLaufStart[2]}, Pause zusammen {(_gcPauseVorher - _gcPauseLaufStart).TotalMilliseconds:0.0} ms\n"));
        foreach (var b in ruckler.Take(AusreisserHoechstens))
        {
            s.Append(string.Create(CultureInfo.InvariantCulture,
                $"- {b.Name} bei {b.Seit / 1000.0:0.00} s: {b.Abstand:0.0} ms (Mitte {mitten[b.Abschnitt]:0.0}), Hauptschleife {b.Prozess:0.0} ms, GC {b.Gc0}/{b.Gc1}/{b.Gc2}, GC-Pause {b.PauseMs:0.0} ms\n"));
        }
        if (ruckler.Count > AusreisserHoechstens)
        {
            s.Append("- (weitere ").Append(ruckler.Count - AusreisserHoechstens).Append(" nicht einzeln)\n");
        }
        return s.ToString();
    }
}
