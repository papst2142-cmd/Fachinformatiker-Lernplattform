using System.Globalization;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2 Teil P2-D (Weisung GP-59, Uebergabe GP-P2-D, Kurzplan GP-44 C1/C3): die Handlung an der Stelle der Figur im Godot-Teil
/// wie die bisherige Spielseite (<c>SpielSeite.Handlung.cs</c>): Hineingehen, Zur Stadt, Raumtueren, Warten, Knoepfe der Orte und
/// Personen, Auftraege der Questgeber annehmen und abgeben. Die Liste, die Gruende und alle Texte kommen aus dem Kern
/// (<see cref="StadtSpiel.Handlungen"/>, <see cref="StadtSpiel.Zeile"/>, <see cref="StadtSpiel.Handeln"/>); hier wird keine Regel
/// gebaut. Taste der Tastenbelegung (Vorgabe F) kurz = Haupthandlung, gehalten ab <see cref="HandlungKnopf.LangAb"/> = Auswahl
/// aller Handlungen (wie die App). Ohne Godot und ohne Avalonia (Tests in Lernplattform.Tests).
/// </summary>
public sealed class HandlungSteuerung
{
    private readonly SpielAnbindung _kern;
    private double? _runterSeit;
    private bool _langAusgeloest;

    public HandlungSteuerung(SpielAnbindung kern) => _kern = kern;

    /// <summary>Alle Handlungen an der Stelle der Figur, die Haupthandlung zuerst (leer = keine oder nur ansehen).</summary>
    public IReadOnlyList<Handlung> Liste => _kern.Spiel?.Handlungen ?? [];

    /// <summary>Die Haupthandlung (Taste kurz, runder Knopf) oder null.</summary>
    public Handlung? Haupt => _kern.Spiel?.Haupthandlung;

    /// <summary>Der Hinweis des Kerns an der Stelle der Figur (Ort, Oeffnungszeit, Grund, Text der Person oder des Questgebers).</summary>
    public string Zeile => _kern.Spiel?.Zeile ?? "";

    /// <summary>Ist die Auswahl aller Handlungen offen (Taste gehalten oder Knopf lang)?</summary>
    public bool AuswahlOffen { get; private set; }

    /// <summary>Anzeige am PC wie die App: „F: Hineingehen“ (Taste aus der Belegung; ohne Taste nur der Name, ohne Handlung leer).</summary>
    public string Anzeige(Tastenbelegung belegung)
    {
        if (Haupt is not { } h)
        {
            return "";
        }
        var taste = belegung.Tasten(Tastenbelegung.Handeln).Count > 0 ? belegung.AnzeigeFuer(Tastenbelegung.Handeln) : null;
        return taste is null ? h.Name : string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.HandlungTaste, taste, h.Name);
    }

    /// <summary>Eine Handlung ausfuehren (nur, wenn sie gerade in der Liste steht); schliesst die Auswahl. true = ausgefuehrt.</summary>
    public bool Ausfuehren(string aktion)
    {
        AuswahlOffen = false;
        return _kern.Spiel is { } spiel && spiel.Handeln(aktion);
    }

    /// <summary>Die Haupthandlung ausfuehren (Taste kurz, Klick auf die Anzeige); false = keine da.</summary>
    public bool HauptAusfuehren() => Haupt is { } h && Ausfuehren(h.Aktion);

    /// <summary>Taste gedrueckt (Wiederholung der Taste zaehlt nicht). <paramref name="sekunden"/> = laufende Uhr.</summary>
    public void TasteRunter(double sekunden)
    {
        if (_runterSeit is null)
        {
            _runterSeit = sekunden;
            _langAusgeloest = false;
        }
    }

    /// <summary>Je Bild: gehalten bis <see cref="HandlungKnopf.LangAb"/> = Auswahl aller Handlungen (nur mit mindestens einer).</summary>
    public void Takt(double sekunden)
    {
        if (_runterSeit is { } ab && !_langAusgeloest && sekunden - ab >= HandlungKnopf.LangAb)
        {
            _langAusgeloest = true;
            AuswahlOffen = Liste.Count > 0;
        }
        if (AuswahlOffen && Liste.Count == 0)
        {
            AuswahlOffen = false;
        }
    }

    /// <summary>Taste losgelassen: kurz = Haupthandlung bzw. offene Auswahl schliessen (lang hat schon die Auswahl gezeigt).
    /// true = etwas wurde ausgefuehrt.</summary>
    public bool TasteHoch(double sekunden)
    {
        if (_runterSeit is null)
        {
            return false;
        }
        Takt(sekunden);
        _runterSeit = null;
        if (_langAusgeloest)
        {
            _langAusgeloest = false;
            return false;
        }
        if (AuswahlOffen)
        {
            AuswahlOffen = false;
            return false;
        }
        return HauptAusfuehren();
    }

    /// <summary>Auswahl schliessen (Tippen daneben, Szenenwechsel).</summary>
    public void AuswahlZu() => AuswahlOffen = false;
}
