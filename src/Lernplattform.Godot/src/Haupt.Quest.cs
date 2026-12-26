using Godot;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Phase 2 Teil P2-D (Weisung GP-59, Kurzplan GP-44 C3; GP-60: Reiter ueber den Haken von P2-C2): das Questlog im Spiel-Handy
/// von P2-C2 (<c>Haupt.SpielHud.cs</c>). Dieser Teil fuellt die Reiter „Offen (n)“ und „Erledigt (n)“ mit denselben Eintraegen
/// wie die bisherige Spielseite (<c>SpielSeite.Questlog.cs</c>): je Auftrag Titel, „neu heute“, Von, Wo, Wartet, Ticket, Kette und
/// „Hingehen“ (Handy zu, die Figur geht den Weg des Kerns). Taste der Belegung „Auftraege“ (Vorgabe L) oeffnet das Handy beim
/// Reiter Offen wie die App. Logik, Texte und Bausteine: <see cref="QuestAnzeige"/>; gezeichnet mit <c>TafelZeichnen</c>.
/// </summary>
public partial class Haupt
{
    private QuestAnzeige? _quest;

    private QuestAnzeige? QuestJetzt() => _kern is { Spiel: not null } k ? _quest ??= new QuestAnzeige(k) : null;

    /// <summary>Haken fuer P2-B: Reiter Karte des Spiel-Handys fuellen (Umsetzung in Haupt.Karte.cs).</summary>
    partial void KarteReiterFuellen(HandySeite seite, Action schliessen, ref bool gefuellt);

    /// <summary>
    /// Haken aus P2-C2: Reiter Offen/Erledigt fuellen (Karte fuellt P2-B, Uebersicht P2-C2). A 1.67.10 (GU-45bv Punkt 9): nur Teile
    /// mit neuem Stand werden gebaut (<see cref="HandySeite.Abgleichen"/>).
    /// </summary>
    partial void HandyReiterFuellen(SpielHud.Reiter reiter, HandySeite seite, Action schliessen, ref bool gefuellt)
    {
        // Reiter Karte fuellt P2-B (Haupt.Karte.cs); ein partial darf nur einmal umgesetzt werden, darum hier weitergereicht
        if (reiter == SpielHud.Reiter.Karte)
        {
            KarteReiterFuellen(seite, schliessen, ref gefuellt);
            return;
        }
        if (reiter is not (SpielHud.Reiter.Offen or SpielHud.Reiter.Erledigt) || QuestJetzt() is not { } q)
        {
            return;
        }
        var teile = new List<HandyTeil>();
        foreach (var teil in q.Reiterinhalt(reiter == SpielHud.Reiter.Erledigt, ziel =>
                 {
                     schliessen();
                     q.Hingehen(ziel);
                 }))
        {
            teile.Add(new HandyTeil(HandyStand.Von(teil), () => TafelZeichnen(teil)));
        }
        seite.Abgleichen(teile);
        gefuellt = true;
    }

    /// <summary>Taste „Auftraege“ (Belegung der Optionen, Vorgabe L): Handy beim Reiter Offen oeffnen bzw. schliessen.</summary>
    partial void EingabeVorherWelt(InputEvent e, ref bool verbraucht)
    {
        if (_hud is not { } hud || QuestJetzt() is null || TafelOffen || e is not InputEventKey { Pressed: true, Echo: false } k
            || hud.Aufgabe(HudTaste(k)) != Tastenbelegung.Auftraege)
        {
            return;
        }
        if (HudHandyOffen)
        {
            HudHandyZu();
        }
        else
        {
            HudHandyZeigen(SpielHud.Reiter.Offen);
        }
        verbraucht = true;
    }
}
