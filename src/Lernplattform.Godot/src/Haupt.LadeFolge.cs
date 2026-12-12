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

    private int _ladeBildNr;
    private ulong _ladeBildAb;

    /// <summary>
    /// A 1.59.1 (Weisung P12-875): Diagnose der Emulator-Bildfolge. Je Bild bis kurz nach dem Laden eine Zeile <c>LADEBILD</c>:
    /// Bild-Nummer, gezeichnete Bilder der Engine, Abstand zum letzten Bild, Startbild da/sichtbar/Deckkraft, Groesse von Fenster,
    /// Sicht und Grund-Flaeche des Startbilds. Nur Protokoll, aendert nichts.
    /// </summary>
    private void LadeBildMelden()
    {
        if (_ladeFertig && _ladeBildNr > 0 && _ladeFertigBild > 0 && _ladeBildNr > _ladeFertigBild + 30)
        {
            return;
        }
        if (_ladeFertig && _ladeFertigBild == 0)
        {
            _ladeFertigBild = _ladeBildNr;
        }
        _ladeBildNr++;
        var jetzt = Time.GetTicksMsec();
        var abstand = _ladeBildAb == 0 ? 0 : jetzt - _ladeBildAb;
        _ladeBildAb = jetzt;
        var grund = _startbild?.GetChildCount() > 0 && _startbild.GetChild(0) is Control g ? g : null;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        GD.Print(string.Create(inv, $"LADEBILD nr={_ladeBildNr} gezeichnet={Engine.GetFramesDrawn()} abstand_ms={abstand} uhr={DateTime.UtcNow:HH:mm:ss.fff} ")
            + string.Create(inv, $"zustand={(_ladeName.Length > 0 ? _ladeName : "-")} startbild={(_startbild is null ? "nein" : _startbild.Visible ? "ja" : "unsichtbar")} ")
            + string.Create(inv, $"deckkraft={(grund is null ? -1 : grund.Modulate.A):0.00} grund={(grund is null ? "-" : $"{grund.Size.X:0}x{grund.Size.Y:0}")} ")
            + string.Create(inv, $"fenster={DisplayServer.WindowGetSize().X}x{DisplayServer.WindowGetSize().Y} sicht={GetViewport().GetVisibleRect().Size.X:0}x{GetViewport().GetVisibleRect().Size.Y:0}")
            + LadeBildPunkte());
    }

    /// <summary>A 1.59.1 (P12-875): bei einzelnen Bildern die Farbe des zuletzt gezeichneten Bilds der Engine (Ecke, Mitte):
    /// zeigt, ob das Startbild im Bild der Engine steht, auch wenn die Aufnahme des Geraets es nicht zeigt.</summary>
    private string LadeBildPunkte()
    {
        if (_ladeBildNr is not (10 or 30) && !(_ladeFertigBild > 0 && _ladeBildNr == _ladeFertigBild + 25))
        {
            return "";
        }
        try
        {
            var bild = GetViewport().GetTexture().GetImage();
            if (bild is null || bild.GetWidth() < 4)
            {
                return " punkte=leer";
            }
            string P(int x, int y)
            {
                var c = bild.GetPixel(x, y);
                return $"{(int)(c.R * 255)},{(int)(c.G * 255)},{(int)(c.B * 255)}";
            }
            int w = bild.GetWidth(), h = bild.GetHeight();
            return $" punkte={w}x{h} ecke={P(2, 2)} rand={P(w / 2, 2)} mitte={P(w / 2, h / 2)} unten={P(w / 2, h - 3)}";
        }
        catch (Exception f)
        {
            return " punkte=fehler " + f.GetType().Name;
        }
    }

    private int _ladeFertigBild;

    /// <summary>Vor <see cref="Node._UnhandledInput"/>: gesperrte Eingabe zaehlen (nur Tasten, Finger, Maustasten).</summary>
    private void LadeEingabeGesperrt(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true } or InputEventScreenTouch { Pressed: true } or InputEventScreenDrag or InputEventMouseButton { Pressed: true })
        {
            _ladeGesperrt++;
        }
    }
}
