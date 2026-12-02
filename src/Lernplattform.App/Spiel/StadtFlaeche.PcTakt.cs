using System.Diagnostics;
using System.Globalization;
using Avalonia.Controls;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle Grafik G2b (A 1.45.0, offener Punkt aus Meldung P12-347/P12-348): Takt-Zaehlung der Bildbremse am PC. Am Handy zaehlt die
/// Bremse seit A 1.20.2 ganze Takte des Bildschirms (Choreographer). Am PC kommt kein Takt vom System; die Bremse wartete nach Zeit,
/// darum kam ein Bild bei 30 Bildern je Sekunde mal nach einem, mal nach zwei Takten. Jetzt zaehlt sie, solange die Bremse wirkt,
/// die Takte, in denen Avalonia das Bild zusammensetzt (<see cref="TopLevel.RequestAnimationFrame"/>): nur wenn diese gleichmaessig
/// kommen (<see cref="Taktschaetzer"/>), sonst wie bisher nach Zeit. Ohne Bremse aendert sich am PC nichts.
/// </summary>
public sealed partial class StadtFlaeche
{
    private readonly Taktschaetzer _pcTakt = new();
    private bool _pcTaktLaeuft;
    private bool _pcTaktWeiter;
    private Action<TimeSpan>? _pcTaktRueckruf;

    private static readonly AsyncLocal<bool> PcTaktAus = new();

    /// <summary>Nur Gegenprobe: Bildbremse am PC ohne Takt (nach Zeit wie bis A 1.44.0).</summary>
    public static bool PcTaktAusFuerTests { get => PcTaktAus.Value; set => PcTaktAus.Value = value; }

    /// <summary>Takt vom System (Handy): dann zaehlt dieser, der PC-Takt laeuft nie.</summary>
    private static bool SystemTakt => Systemwerte.TaktDa && Systemwerte.Bildwiederholrate > 0;

    /// <summary>Taktrate, nach der die Bremse zaehlt (Handy: Bildschirm, PC: gemessen), 0 = keine.</summary>
    private double TaktHertz => SystemTakt ? Systemwerte.Bildwiederholrate : PcTaktGilt ? _pcTakt.Hertz : 0;

    /// <summary>Am PC mit Bremse und gleichmaessigem Takt.</summary>
    private bool PcTaktGilt => !SystemTakt && !PcTaktAus.Value && _pcTakt.Hertz > 0 && _gw.BilderHoechstens > 0;

    /// <summary>Gemessene Taktrate am PC in Hz (0 = keine oder nicht gleichmaessig; Start-Test und Bericht).</summary>
    public double PcTaktHertz => _pcTakt.Hertz;

    /// <summary>Zeile fuer den Bericht: wonach die Bremse zaehlt.</summary>
    public string PcTaktText =>
        SystemTakt ? "Takt des Bildschirms (System)"
        : _gw.BilderHoechstens <= 0 ? "ohne Bildbremse"
        : PcTaktAus.Value ? "nach Zeit (Gegenprobe)"
        : _pcTakt.Hertz > 0 ? string.Create(CultureInfo.InvariantCulture, $"PC-Takt {_pcTakt.Hertz:0.0} Hz gemessen")
        : "nach Zeit (PC-Takt nicht gleichmaessig)";

    /// <summary>
    /// Zu Beginn jedes Bilds (Oberflaeche): den Takt am PC zaehlen, solange die Bremse wirkt und das Bild nicht ruht, sonst nicht
    /// (kein Rueckruf je Takt, wenn er nichts bremst). Meldet das System einen Takt (Handy), zaehlt nur dieser (keine Abfrage des
    /// Systems hier, Regel Geraetetexte).
    /// </summary>
    private void PcTaktPruefen(bool ruht)
    {
        var an = !ruht && _taktAn && _gw.BilderHoechstens > 0 && !SystemTakt && !PcTaktAus.Value;
        _pcTaktWeiter = an;
        if (!an)
        {
            if (!_pcTaktLaeuft)
            {
                _pcTakt.Neu();
            }
            return;
        }
        if (_pcTaktLaeuft || TopLevel.GetTopLevel(this) is not { } top)
        {
            return;
        }
        _pcTaktLaeuft = true;
        _pcTaktRueckruf ??= PcTaktKam;
        top.RequestAnimationFrame(_pcTaktRueckruf);
    }

    /// <summary>Takt am PC (Oberflaechen-Faden): messen und, wenn er gleichmaessig ist, wie der Takt am Handy an die Bremse geben.</summary>
    private void PcTaktKam(TimeSpan _)
    {
        if (!_pcTaktWeiter || TopLevel.GetTopLevel(this) is not { } top)
        {
            _pcTaktLaeuft = false;
            _pcTakt.Neu();
            return;
        }
        var stempel = Stopwatch.GetTimestamp();
        _pcTakt.Takt(Sekunden(stempel));
        if (PcTaktGilt)
        {
            AmTakt(stempel);
        }
        top.RequestAnimationFrame(_pcTaktRueckruf!);
    }
}
