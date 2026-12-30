using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// ARK-123: Probe der Aufrufe beim ersten Start. Solange das Ladebild des Wirts steht, zeichnen Figuren und Halle darunter je ihr erstes Bild;
/// auch dann darf ein Bild mit allem (Ladebild, Figurwahl, Halle, Figuren) nie mehr als 32 Aufrufe brauchen. <c>--wacht-startaufrufe datei</c>
/// schreibt je Bild die Aufrufe des ganzen Fensters (alle Bildflaechen zusammen) und ob das Ladebild noch steht, am Ende Hoechstwerte und
/// <c>fertig</c>. Gegenprobe <c>--wacht-startaufrufe-alt</c>: Figuren zeichnen auch in Bildern der Halle mit (wie ohne die Trennung), dann muss die Probe Bilder ueber 32 finden.
/// </summary>
public sealed partial class WachtSpiel
{
    private List<(int Bild, bool Ladebild, long Aufrufe)>? _startaufrufe;
    private int _startBild;
    private int _nachLadebild;

    private void StartaufrufeMessen()
    {
        if (Angabe("--wacht-startaufrufe") is not { } datei || _nachLadebild > 60) { return; }
        _startaufrufe ??= [];
        // die Zahl gilt fuer das zuletzt fertig gezeichnete Bild; das erste Mal ist noch nichts gezeichnet
        if (_startBild++ > 0)
        {
            _startaufrufe.Add((_startBild, !ErstesBildDa, (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)));
        }
        if (ErstesBildDa) { _nachLadebild++; }
        if (_nachLadebild <= 60) { return; }
        var mitLade = _startaufrufe.Where(z => z.Ladebild).Select(z => z.Aufrufe).DefaultIfEmpty(0).Max();
        var danach = _startaufrufe.Where(z => !z.Ladebild).Select(z => z.Aufrufe).DefaultIfEmpty(0).Max();
        var ueber = _startaufrufe.Count(z => z.Aufrufe > 32);
        var zeilen = _startaufrufe.Select(z => string.Create(CultureInfo.InvariantCulture, $"{z.Bild};{(z.Ladebild ? 1 : 0)};{z.Aufrufe}")).ToList();
        zeilen.Insert(0, "bild;ladebild;aufrufe");
        zeilen.Add(string.Create(CultureInfo.InvariantCulture, $"hoechstens mit Ladebild {mitLade}, danach {danach}, Bilder ueber 32: {ueber}"));
        zeilen.Add(ueber == 0 ? "fertig: 0 Fehler" : $"FEHLER: {ueber} Bilder ueber 32 Aufrufe\nfertig: {ueber} Fehler");
        File.WriteAllLines(datei, zeilen);
        ArkadeEnde.Beenden(GetTree());
    }
}
