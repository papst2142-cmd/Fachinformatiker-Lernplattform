using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.58.4 (Weisung P12-863 Punkt 2, Nico am Lenovo): aus der App gestartet erst alles laden (Stadt, Vorwaermen, Spielstand,
/// erstes Bild des Menues zur Spielstand-Wahl bzw. der Figur-Anlage), dann erst das Startbild wegnehmen und Eingaben ins Spiel
/// lassen. Regel: <see cref="LadeFolge"/>. Jeder Wechsel steht als Zeile <c>LADEFOLGE zustand=... ms=... eingabe=ja|nein</c> im
/// Protokoll (Beleg der Emulator-Probe), gesperrte Eingaben werden gezaehlt.
/// </summary>
public partial class Haupt
{
    private bool _ladeFertig;
    private string _ladeName = "";
    private int _ladeGesperrt;

    /// <summary>Gegenprobe der Emulator-Probe: <c>--ladefolge-alt</c> nimmt den Weg bis A 1.58.3 (fertig, sobald die Stadt da ist).</summary>
    private bool LadefolgeAlt => Arg("--ladefolge-alt");

    /// <summary>Je Bild: true, sobald alles geladen ist (danach immer true).</summary>
    private bool LadenFertig()
    {
        MenueMelden();
        if (_ladeFertig)
        {
            return true;
        }
        if (_d is not null)
        {
            // den fertig geoeffneten Spielstand uebernehmen (baut die Tafel; vorher tat das erst Bewegen)
            SpielKernBereit();
        }
        var tafelGezeichnet = _spielTafel is not { } t || !t.Offen || _tafelGezeichnet == t.Fassung;
        var z = new LadeFolge.Zustand(_d is not null, _vorwaermen < 0, MessungLaeuft, _kernErwartet, _kern is not null || _kernFehler, tafelGezeichnet);
        var fertig = LadefolgeAlt ? LadeFolge.AlterWeg(z) : LadeFolge.Fertig(z);
        var name = fertig ? "fertig" : LadeFolge.Name(z);
        if (name != _ladeName)
        {
            _ladeName = name;
            GD.Print($"LADEFOLGE zustand={name} ms={Time.GetTicksMsec()} uhr={DateTime.UtcNow:HH:mm:ss.fff} eingabe={(fertig ? "ja" : "nein")} gesperrt={_ladeGesperrt}"
                + (LadefolgeAlt ? " gegenprobe=ja" : ""));
        }
        if (fertig)
        {
            _ladeFertig = true;
            StartAbschnitt("fertig geladen");
            // die erwartete Ladezeit des naechsten Starts misst bis hierher (der Ring des Startbilds laeuft bis hierher)
            LadezeitMerken();
        }
        return fertig;
    }

    private bool _menueGemeldet;

    /// <summary>Einmal: das Menue des Spielstands (Spielstand-Wahl, Figur-Anlage) ist zum ersten Mal gezeichnet. Grenze der
    /// Bildfolge (<c>werkzeuge/godot/ladefolge.py</c>): davor darf nur das Startbild zu sehen sein (auch in der Gegenprobe gemeldet).</summary>
    private void MenueMelden()
    {
        if (_menueGemeldet || !_kernErwartet || _kern is null || _spielTafel is not { Offen: true } t || _tafelGezeichnet != t.Fassung)
        {
            return;
        }
        _menueGemeldet = true;
        GD.Print($"LADEFOLGE menue_gezeichnet ms={Time.GetTicksMsec()} uhr={DateTime.UtcNow:HH:mm:ss.fff} startbild={(StartbildVorn ? "ja" : "nein")}");
    }

    /// <summary>Vor <see cref="Node._UnhandledInput"/>: gesperrte Eingabe zaehlen (nur Tasten, Finger, Maustasten).</summary>
    private void LadeEingabeGesperrt(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true } or InputEventScreenTouch { Pressed: true } or InputEventScreenDrag or InputEventMouseButton { Pressed: true })
        {
            _ladeGesperrt++;
        }
    }
}
