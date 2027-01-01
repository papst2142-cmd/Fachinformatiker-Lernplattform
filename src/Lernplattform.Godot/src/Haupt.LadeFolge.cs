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
    // GU-45cp Frage 2 a: am Handy kommt der Schalter im Start-Zusatz ee_args (ProbeArg), nicht auf der Befehlszeile
    private bool LadefolgeAlt => ProbeArg("--ladefolge-alt");

    /// <summary>Je Bild: true, sobald alles geladen ist (danach immer true).</summary>
    private bool LadenFertig()
    {
        MenueMelden();
        // A 1.67.10 (GU-45bv Punkt 9): Vorbau des Spiel-Handys weiterfuehren (hinter dem Startbild und danach)
        HudVorbauSchrittTakt();
        if (_ladeFertig)
        {
            return true;
        }
        if (_d is not null)
        {
            // den fertig geoeffneten Spielstand uebernehmen (baut die Tafel; vorher tat das erst Bewegen)
            SpielKernBereit();
            // A 1.64.0 (P12-913 Punkt 2b): Netze der Wartenden noch hinter dem Startbild backen
            LeuteVorwaermen();
        }
        var tafelGezeichnet = _spielTafel is not { } t || !t.Offen || _tafelGezeichnet == t.Fassung;
        var z = new LadeFolge.Zustand(_d is not null, _vorwaermen < 0, MessungLaeuft, _kernErwartet, _kern is not null || _kernFehler, tafelGezeichnet, HudHandyBereit);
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
            LeistenPruefen("stadt");   // GU-45cp Frage 1 a
            // A 1.69.1 (EE-39a Plan 1): Waechter Kamera-Aussparung auch fuer die Bedienelemente der Stadt (nach dem Setzen der Leisten)
            if (_hudWurzel is { } hw)
            {
                GetTree().CreateTimer(1.5, processAlways: true).Timeout += () => GodotLernen.LernGeraet.Pruefen(hw, "stadt", spiel: true);
            }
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
            + string.Create(inv, $"fenster={DisplayServer.WindowGetSize().X}x{DisplayServer.WindowGetSize().Y} sicht={GetViewport().GetVisibleRect().Size.X:0}x{GetViewport().GetVisibleRect().Size.Y:0}"));
    }

    private int _ladeFertigBild;

    private int _zeichnungNr;
    private int _zeichnungNachFertig;
    private bool _zeichnungAn;

    /// <summary>
    /// A 1.69.0 (Weisung EE-W59/EE-W60 Punkt B, Wackler Lauf 1836 <c>ladefolge_002</c> 0,3 s nach dem Spielstart): je wirklich
    /// gezeichnetem Bild ab dem Spielstart eine Zeile <c>LADEZEICHNUNG nr=.. uhr=.. startbild=.. deckkraft=.. fenster=bxh sicht=bxh
    /// vorn=..</c>. Godot meldet das fertige Bild mit dem Signal <see cref="RenderingServer.FramePostDraw"/> (kein eigener Zeitgeber);
    /// <c>werkzeuge/godot/ladefolge.py</c> legt jede Aufnahme neben diese Zeilen und sagt, ob die App im Aufnahmefenster selbst etwas
    /// anderes als das Startbild gezeichnet hat oder die Aufnahme mitten im Wechsel liegt. Nur Protokoll, nur aus der App, endet 30
    /// Bilder nach "fertig" und dem ersten Menuebild.
    /// </summary>
    private void LadeZeichnungAn()
    {
        if (_zeichnungAn || !AusApp)
        {
            return;
        }
        _zeichnungAn = true;
        _zeichnungNr = 0;
        _zeichnungNachFertig = 0;
        RenderingServer.FramePostDraw += LadeZeichnungMelden;
    }

    private void LadeZeichnungMelden()
    {
        if (!IsInstanceValid(this) || !IsInsideTree())
        {
            RenderingServer.FramePostDraw -= LadeZeichnungMelden;
            _zeichnungAn = false;
            return;
        }
        // bis 30 Bilder nach "fertig" UND nach dem ersten Menuebild (Grenze der Bildfolge); im alten Weg der Gegenprobe kommt
        // "fertig" vor dem Menue, die Zeilen muessen die Bilder bis zur Grenze decken
        if (_ladeFertig && _menueGemeldet && ++_zeichnungNachFertig > 30)
        {
            RenderingServer.FramePostDraw -= LadeZeichnungMelden;
            _zeichnungAn = false;
            return;
        }
        _zeichnungNr++;
        var grund = _startbild?.GetChildCount() > 0 && _startbild.GetChild(0) is Control g ? g : null;
        var vorn = string.Join(",", GetTree().Root.GetChildren().Where(c => c is CanvasItem { Visible: true } or CanvasLayer { Visible: true }).Select(c => c.Name.ToString()));
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        GD.Print(string.Create(inv, $"LADEZEICHNUNG nr={_zeichnungNr} uhr={DateTime.UtcNow:HH:mm:ss.fff} gezeichnet={Engine.GetFramesDrawn()} ")
            + string.Create(inv, $"startbild={(_startbild is null ? "nein" : _startbild.Visible ? "ja" : "unsichtbar")} deckkraft={(grund is null ? -1 : grund.Modulate.A):0.00} ")
            + string.Create(inv, $"fenster={DisplayServer.WindowGetSize().X}x{DisplayServer.WindowGetSize().Y} sicht={GetViewport().GetVisibleRect().Size.X:0}x{GetViewport().GetVisibleRect().Size.Y:0} ")
            + $"zustand={(_ladeName.Length > 0 ? _ladeName : "-")} vorn={(vorn.Length > 0 ? vorn : "-")}");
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
