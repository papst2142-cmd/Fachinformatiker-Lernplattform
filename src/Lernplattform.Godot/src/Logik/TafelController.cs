using Lernplattform.Core.Spiel.Probe;
using static Lernplattform.GodotTeil.TafelModell.Bau;

namespace Lernplattform.GodotTeil.TafelModell;

/// <summary>
/// Patch 2a (Weisung GU-45ax, Nico zu GU-84 = a): Seite „Controller“ der Tafel. Je Aufgabe eine Zeile mit dem Knopf, der sie
/// ausloest; „Belegen“ (mit Controller, Maus oder Finger gedrueckt) wartet auf den naechsten Knopf am Controller, bei „Gehen und
/// Kamera“ auf eine Bewegung eines Sticks (der bewegte Stick geht, der andere bewegt die Kamera). „Ohne“ nimmt den Knopf weg,
/// „Zurücksetzen“ stellt die uebliche Belegung her (Meldung GU-81). Doppelte Knoepfe lehnt die Seite ab wie die Tastenbelegung der
/// Optionen (<see cref="Controllerbelegung.DoppeltText"/>). Jede Aenderung gilt sofort und geht an <see cref="ControllerSpeichern"/>.
/// </summary>
public sealed partial class Tafel
{
    /// <summary>Krumen der Seite.</summary>
    public const string ControllerKrumen = "PRAXIS · SPIEL · CONTROLLER";

    /// <summary>Kennung der Zeile „Gehen und Kamera“ beim Warten (keine Aufgabe).</summary>
    public const string ControllerSticks = "sticks";

    /// <summary>So lange wartet „Belegen“ auf einen Knopf (s), dann bleibt alles, wie es war.</summary>
    public const double ControllerWartenSekunden = 8;

    public const string ControllerHinweisText =
        "Tippe bei einer Aufgabe auf „Belegen“ und drücke dann den Knopf am Controller. Bei „Gehen und Kamera“ bewegst du den Stick, mit dem du gehen willst. „Zurücksetzen“ stellt die übliche Belegung her.";

    public const string ControllerWartetText = "Drücke einen Knopf …";

    public const string ControllerWartetStickText = "Bewege einen Stick …";

    /// <summary>Speichert und uebernimmt eine geaenderte Belegung (Godot-Teil: Wunsch schreiben, Aktionen neu); null = nur im Speicher.</summary>
    public Action<Controllerbelegung>? ControllerSpeichern { get; set; }

    /// <summary>Wartet die Seite gerade auf einen Knopf (Aufgabe) bzw. einen Stick (<see cref="ControllerSticks"/>)? null = nein.</summary>
    public string? ControllerWartet { get; private set; }

    private double _controllerWartetSeit;

    /// <summary>Ist die Seite „Controller“ oben?</summary>
    public bool ControllerOffen => _stapel.Count > 0 && _stapel[^1].Krumen == ControllerKrumen;

    /// <summary>Seite „Controller“ oeffnen (aus der Uebersicht, auch im Spiel-Handy).</summary>
    public void ControllerOeffnen()
    {
        ControllerWartet = null;
        Oeffnen(ControllerKrumen, ControllerSeite);
    }

    private IEnumerable<Control?> ControllerSeite()
    {
        var b = Controllerbelegung.Aktuell;
        yield return T(ControllerHinweisText, 12, "muted");
        var sticks = ControllerWartet == ControllerSticks ? ControllerWartetStickText
            : b.StickGehen == Controllerbelegung.StickLinks ? "Gehen: linker Stick · Kamera: rechter Stick"
            : "Gehen: rechter Stick · Kamera: linker Stick";
        var zeilen = new List<Control?>
        {
            Zeile(Stapel(2, [T("Gehen und Kamera", 14, "text", true), T(sticks, 12, ControllerWartet == ControllerSticks ? "accent" : "text_dim")]),
                ControllerKnoepfe(Knopf("Belegen", () => ControllerWarten(ControllerSticks), "ghost", 38))),
        };
        foreach (var (id, text, _) in Controllerbelegung.Aufgaben)
        {
            var wartet = ControllerWartet == id;
            var knopf = b.Knopf(id);
            zeilen.Add(Zeile(
                Stapel(2, [T(text, 14, "text", true), T(wartet ? ControllerWartetText : Controllerbelegung.Anzeige(knopf), 12, wartet ? "accent" : "text_dim")]),
                ControllerKnoepfe(Knopf("Belegen", () => ControllerWarten(id), "ghost", 38),
                    Knopf("Ohne", () => ControllerSetzen(id, Controllerbelegung.OhneKnopf), "ghost", 38, knopf.Length > 0))));
        }
        yield return Karte("Controller", zeilen, "accent2");
        yield return Reihe(Knopf("Zurücksetzen", ControllerZuruecksetzen, "ghost", 38, !b.IstStandard));
    }

    private void ControllerWarten(string was)
    {
        ControllerWartet = ControllerWartet == was ? null : was;
        _controllerWartetSeit = _controllerUhr;
        Neu();
    }

    private double _controllerUhr;

    /// <summary>Je Bild (Sekunden seit Start): „Belegen“ endet nach <see cref="ControllerWartenSekunden"/> ohne Aenderung.</summary>
    public void ControllerTakt(double uhr)
    {
        _controllerUhr = uhr;
        if (ControllerWartet is not null && (!ControllerOffen || uhr - _controllerWartetSeit > ControllerWartenSekunden))
        {
            ControllerWartet = null;
            if (ControllerOffen)
            {
                Neu();
            }
        }
    }

    /// <summary>
    /// Ein Knopf am Controller wurde gedrueckt, waehrend die Seite wartet: true = genommen (belegt oder abgelehnt; der Druck wirkt dann
    /// nirgends sonst). Wartet sie auf einen Stick oder gar nicht: false.
    /// </summary>
    public bool ControllerKnopfGedrueckt(string knopf)
    {
        if (!ControllerOffen || ControllerWartet is not { } aufgabe || aufgabe == ControllerSticks)
        {
            return false;
        }
        ControllerWartet = null;
        ControllerSetzen(aufgabe, knopf);
        return true;
    }

    /// <summary>Ein Stick wurde deutlich bewegt (<see cref="Controllerbelegung.StickLinks"/>/<see cref="Controllerbelegung.StickRechts"/>): true = genommen.</summary>
    public bool ControllerStickBewegt(string stick)
    {
        if (!ControllerOffen || ControllerWartet != ControllerSticks)
        {
            return false;
        }
        ControllerWartet = null;
        var neu = Controllerbelegung.Aktuell.Kopie();
        neu.SticksSetzen(stick);
        ControllerUebernehmen(neu);
        return true;
    }

    private void ControllerSetzen(string aufgabe, string knopf)
    {
        var neu = Controllerbelegung.Aktuell.Kopie();
        if (neu.Setzen(aufgabe, knopf, out var andere) == Tastenbelegung.Ergebnis.Doppelt && andere is not null)
        {
            Hinweisen(Controllerbelegung.DoppeltText(knopf, andere));
            Neu();
            return;
        }
        ControllerUebernehmen(neu);
    }

    private void ControllerZuruecksetzen()
    {
        ControllerWartet = null;
        ControllerUebernehmen(new Controllerbelegung());
    }

    private void ControllerUebernehmen(Controllerbelegung neu)
    {
        Controllerbelegung.Aktuell = neu;
        ControllerSpeichern?.Invoke(neu);
        Neu();
    }

    /// <summary>Knöpfe einer Zeile nebeneinander (bricht nie um, damit jede Zeile gleich flach bleibt).</summary>
    private static StackPanel ControllerKnoepfe(params Control[] knoepfe)
    {
        var reihe = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 0 };
        reihe.Children.AddRange(knoepfe);
        return reihe;
    }
}
