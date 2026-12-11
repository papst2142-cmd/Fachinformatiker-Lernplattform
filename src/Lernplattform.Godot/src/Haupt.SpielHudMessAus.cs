using System.Globalization;
using Godot;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// A 1.58.1 (Weisung P12-814 Punkt 1 (4), Sammelliste 577): Messschalter „Bedienelemente aus“, nur fuer die Messung am Geraet
/// (Gegenprobe mit und ohne Bedienelemente wie P3-10). Die Kopfzeile oben links 3 Sekunden gedrueckt halten (Finger oder Maus)
/// schaltet alle Bedienelemente des Spiels aus (Kopfzeile, Hinweis, runde Knoepfe, Sticks, Handy-Symbol, Ortsschilder); dieselbe
/// Stelle wieder 3 Sekunden halten schaltet sie ein. Gehen geht weiter (die Sticks liegen unsichtbar an ihrem Platz). Ein neuer Start
/// beginnt immer mit Bedienelementen. Im Godot-Bericht (godot_bilder.log) steht jede Zeit, in der der Schalter aus war.
/// Sonst keine Wirkung: ohne Halten sieht und bedient sich alles wie vorher.
/// </summary>
public partial class Haupt
{
    /// <summary>So lange (Sekunden) an der Stelle halten, bis der Schalter wechselt.</summary>
    public const double MessAusHaltenS = 3;

    /// <summary>Sind die Bedienelemente fuer die Messung aus?</summary>
    private bool HudMessAus { get; set; }

    private double _messAusGedruecktAb = -1;
    private bool _messAusGewechselt;
    private Rect2 _messAusStelle;

    /// <summary>
    /// Je Bild aus HudTakt: Halten pruefen, Ebene zeigen oder verstecken. true = aus (HudTakt legt dann nichts).
    /// </summary>
    private bool HudMessAusTakt()
    {
        if (_hudKopf is { } kopf && !HudMessAus)
        {
            // Stelle = die Kopfzeile, wie sie gerade liegt (bleibt nach dem Ausschalten dieselbe)
            _messAusStelle = new Rect2(kopf.Position, kopf.Size);
        }
        var jetzt = _uhr.Elapsed.TotalSeconds;
        var gedrueckt = Input.IsMouseButtonPressed(MouseButton.Left) && _messAusStelle.HasPoint(GetViewport().GetMousePosition());
        if (!gedrueckt)
        {
            (_messAusGedruecktAb, _messAusGewechselt) = (-1, false);
        }
        else if (_messAusGedruecktAb < 0)
        {
            _messAusGedruecktAb = jetzt;
        }
        else if (!_messAusGewechselt && jetzt - _messAusGedruecktAb >= MessAusHaltenS)
        {
            _messAusGewechselt = true;
            HudMessAus = !HudMessAus;
            _bildLog.MessSchalter(HudMessAus, _bildLogAb >= 0 ? (_uhr.Elapsed.TotalMilliseconds - _bildLogAb) / 1000.0 : 0);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"MESSSCHALTER Bedienelemente {(HudMessAus ? "aus" : "an")} bei {jetzt:0.0} s"));
            if (!HudMessAus)
            {
                _hudStand.Vergessen();
            }
        }
        if (_hudEbene is { } ebene && ebene.Visible == HudMessAus)
        {
            ebene.Visible = !HudMessAus;
        }
        return HudMessAus;
    }
}
