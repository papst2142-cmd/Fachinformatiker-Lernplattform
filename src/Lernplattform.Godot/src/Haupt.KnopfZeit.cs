using Godot;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Umstieg Godot (Weisung GU-22 Punkt 3): im echten Spiel (ohne Start-Test) die Zeit vom Knopfdruck auf der Tafel bis das Ergebnis
/// gezeichnet ist, fuer den Bericht (godot_bilder.log, Zeile "Knopf bis Ergebnis"). Ergebnis da = wie im Start-Test
/// (<see cref="SmTafelGezeichnet"/>): kein neuer Kern offen, Tafel neu gezeichnet, und ein Innenraum-Wechsel ist umgebaut; gezaehlt
/// wird das Bild danach (dann ist das Ergebnis auf dem Schirm). Nach "Los geht's" zusaetzlich die Zeit bis alles Bewegte gebaut
/// ist (erst nach dessen Ergebnis geprueft, dann ist die neue Figur angelegt).
/// Nur Messen und Anzeigen, keine Grenze (Nico: erst Lenovo-Test).
/// </summary>
public partial class Haupt
{
    private (string Name, double Ab, bool Fertig)? _knopf;
    private double _knopfBewegtAb = -1;

    /// <summary>Ein Knopf der Tafel wurde gedrueckt (vor seiner Handlung).</summary>
    private void KnopfGedrueckt(string name)
    {
        if (StartmessungDatei() is not null)
        {
            return;   // der Start-Test misst selbst (Haupt.StartMessung.cs)
        }
        _knopf = (name, SmJetzt(), false);
        if (name == "Los geht's")
        {
            _knopfBewegtAb = SmJetzt();
        }
    }

    /// <summary>Je Bild aus <see cref="SpielBildTakt"/>.</summary>
    private void KnopfZeitTakt()
    {
        var jetzt = SmJetzt();
        if (_knopf is { } k)
        {
            var da = !_kernNeuOeffnen && !_tafelNeuZeichnen && (_spielTafel is null || _tafelGezeichnet == _spielTafel.Fassung)
                && (_kern?.Spiel is not { } sp || sp.ImInnenraum == _warDrinnen);
            if (k.Fertig)
            {
                _bildLog.Knoepfe.Aufnehmen(k.Name, jetzt - k.Ab);
                _knopf = null;
            }
            else if (da)
            {
                _knopf = k with { Fertig = true };
            }
            else if (jetzt - k.Ab > 60_000)
            {
                _knopf = null;   // nie fertig geworden (z. B. Tafel geschlossen): nichts zaehlen
            }
        }
        if (_knopfBewegtAb > 0 && _knopf is null && _bewegt is not null && _bewegtAufbau >= BewegtTeile)
        {
            _bildLog.Knoepfe.Aufnehmen("Los geht's bis alles Bewegte gebaut", jetzt - _knopfBewegtAb);
            _knopfBewegtAb = -1;
        }
    }
}
