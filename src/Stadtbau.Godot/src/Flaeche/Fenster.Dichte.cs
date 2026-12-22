using System.Globalization;
using Godot;

namespace Stadtbau.GodotWerkzeug.Flaeche;

/// <summary>
/// S 0.84.0 (Uebergabe GU Teil 29, Sammelliste 434/435 im Godot-Fenster): am Tablet aendert Android die Dichte (Anzeigegroesse) ohne
/// neue Activity (configChanges „density“ in AndroidManifest.Ansicht.xml), Godot meldet das aber nicht (<c>DpiChanged</c> gibt es nur am
/// PC). Bis hier setzte <see cref="FensterEinrichten"/> die Skalierung nur beim Start, nach einem Dichtewechsel blieb die alte (das
/// Gegenstueck zu Sammelliste 434 des bisherigen Fensters). Darum fragt das Fenster am Tablet zweimal je Sekunde die Dichte ab
/// (<c>DisplayServer.ScreenGetDpi</c> liest sie bei Android jedes Mal neu) und uebernimmt eine neue sofort; mit <c>--skalierung</c>
/// bleibt die feste wie am PC.
/// Nur Emulator-Probe (<c>werkzeuge/android/konfig_probe.sh</c>, Start-Zusatz <c>konfig_probe</c>): <c>--konfigprobe</c> schreibt 2 s
/// nach jeder Aenderung von Dichte oder Groesse die Zeile „KONFIGPROBE: ANSICHT breite b hoehe h skalierung s soll d/160 aufgebaut
/// ja|nein“ (Felder wie <c>KonfigProbe.cs</c> der Lernplattform, Groesse in Punkten); <c>--dichte-gegenprobe</c> verhaelt sich wie
/// vor der Behebung (Skalierung bleibt), damit die Probe zeigt, dass sie den Fehler sieht.
/// </summary>
internal sealed partial class Fenster
{
    private const double DichteTakt = 0.5, AnsichtNach = 2.0;

    private int _dichte;
    private Vector2I _groesse;
    private double _dichteUhr, _ansichtUhr = -1;

    private void DichteMerken()
    {
        _dichte = DisplayServer.ScreenGetDpi(GetWindow().CurrentScreen);
        _groesse = GetWindow().Size;
    }

    private void DichteFolgen(double delta)
    {
        if (_buehne is null || !OS.HasFeature("mobile"))
        {
            return;
        }
        if (_ansichtUhr >= 0)
        {
            _ansichtUhr += delta;
            if (_ansichtUhr >= AnsichtNach)
            {
                _ansichtUhr = -1;
                AnsichtMelden();
            }
        }
        _dichteUhr += delta;
        if (_dichteUhr < DichteTakt)
        {
            return;
        }
        _dichteUhr = 0;
        var dichte = DisplayServer.ScreenGetDpi(GetWindow().CurrentScreen);
        var groesse = GetWindow().Size;
        if (dichte == _dichte && groesse == _groesse)
        {
            return;
        }
        var neueDichte = dichte != _dichte;
        (_dichte, _groesse) = (dichte, groesse);
        if (neueDichte && Wert("--skalierung") is null && !Schalter("--dichte-gegenprobe"))
        {
            _buehne.Skala = SkalaDesBildschirms();
        }
        if (Schalter("--konfigprobe"))
        {
            // nach der letzten Aenderung messen (ein Wechsel bringt oft Dichte und Groesse nacheinander)
            _ansichtUhr = 0;
        }
    }

    private void AnsichtMelden()
    {
        var fenster = GetWindow().Size;
        var s = _buehne.Skala;
        var soll = DisplayServer.ScreenGetDpi(GetWindow().CurrentScreen) / 160.0;
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"KONFIGPROBE: ANSICHT breite {fenster.X / s:F0} hoehe {fenster.Y / s:F0} skalierung {s:F2} soll {soll:F2} aufgebaut {(Ansicht is not null && _buehne.IsInsideTree() ? "ja" : "nein")}"));
    }
}
