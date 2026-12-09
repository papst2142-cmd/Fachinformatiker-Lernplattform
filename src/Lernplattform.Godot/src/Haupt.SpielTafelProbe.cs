using Godot;
using M = Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Teil P2-C: Schritte fuer Fotos und den Spieltest der Tafel (nur mit <c>--tafel-schritte "a;b;c"</c>, nie aus der App ohne
/// den Schalter). Je Schritt nach <see cref="SchrittAbstand"/> Sekunden: <c>klick:Text</c> (erster sichtbarer Knopf mit dem Text),
/// <c>name:Text</c> (Text ins erste Eingabefeld), <c>seite:uebersicht</c>, <c>seite:laden:&lt;id&gt;</c>, <c>zurueck</c>,
/// <c>warten</c>. Jeder Schritt schreibt eine Zeile <c>TAFELSCHRITT</c> mit Krumen und Tiefe.
/// </summary>
public partial class Haupt
{
    private const double SchrittAbstand = 2.5;
    private Queue<string>? _tafelSchritte;
    private double _tafelSchrittUhr;

    private Queue<string> TafelSchritte()
    {
        if (_tafelSchritte is null)
        {
            var a = OS.GetCmdlineUserArgs();
            var i = Array.IndexOf(a, "--tafel-schritte");
            _tafelSchritte = new Queue<string>(i >= 0 && i + 1 < a.Length ? a[i + 1].Split(';', StringSplitOptions.RemoveEmptyEntries) : []);
        }
        return _tafelSchritte;
    }

    /// <summary>Je Bild aus <see cref="SpielBildTakt"/>: naechster Schritt, sobald die Tafel da ist.</summary>
    private void TafelSchrittTakt(double dt)
    {
        if (_spielTafel is not { } t || TafelSchritte().Count == 0 || _kernNeuOeffnen)
        {
            return;
        }
        _tafelSchrittUhr += dt;
        if (_tafelSchrittUhr < SchrittAbstand)
        {
            return;
        }
        _tafelSchrittUhr = 0;
        var schritt = _tafelSchritte!.Dequeue();
        var ok = true;
        if (schritt.StartsWith("klick:", StringComparison.Ordinal))
        {
            ok = M.Baum.Knopf(t.Teile, schritt[6..]) is { Klick: { } k, IsEnabled: true } && Tun(k);
        }
        else if (schritt.StartsWith("name:", StringComparison.Ordinal))
        {
            ok = t.Teile.SelectMany(M.Baum.Alle).OfType<M.TextBox>().FirstOrDefault() is { } feld && Tun(() => feld.Eintippen(schritt[5..]));
        }
        else if (schritt == "seite:uebersicht")
        {
            t.UebersichtOeffnen();
        }
        else if (schritt.StartsWith("seite:laden:", StringComparison.Ordinal))
        {
            t.GeschaeftOeffnen(schritt[12..]);
        }
        else if (schritt == "zurueck")
        {
            t.Zurueck();
        }
        TafelBedient();
        GD.Print($"TAFELSCHRITT {schritt} -> {(ok ? "ok" : "FEHLT")} | offen={t.Offen} krumen={t.KrumenText} tiefe={t.Tiefe}");
    }

    private static bool Tun(Action a)
    {
        a();
        return true;
    }
}
