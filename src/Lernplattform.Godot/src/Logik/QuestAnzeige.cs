using System.Globalization;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2 Teil P2-D (Weisung GP-59, Kurzplan GP-44 C3): das Questlog des Spiel-Handys im Godot-Teil mit denselben Eintraegen und
/// Texten wie die bisherige Spielseite (<c>SpielSeite.Questlog.cs</c>): Reiter „Offen (n)“ und „Erledigt (n)“, je Auftrag Titel,
/// „neu heute“, Questgeber, Ort, Wartet-Satz, Ticket, Kette und „Hingehen“. Eintraege aus <see cref="Questlog"/> des Kerns,
/// Hingehen ueber <see cref="StadtSpiel.GeheZu(string)"/> wie die App. Ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public sealed class QuestAnzeige
{
    private readonly SpielAnbindung _kern;

    public QuestAnzeige(SpielAnbindung kern) => _kern = kern;

    /// <summary>Eine Zeile eines Eintrags: Text und Art (fuer Groesse und Farbe in der Darstellung).</summary>
    public enum Art { Titel, NeuHeute, Klein, Leise }

    /// <summary>Ein Eintrag fertig zum Zeichnen: Zeilen in der Reihenfolge der App, Ziel fuer „Hingehen“ (null = kein Knopf).</summary>
    public sealed record Karte(string Id, IReadOnlyList<(string Text, Art Art)> Zeilen, string? Ziel);

    /// <summary>Ist das Questlog offen, und welcher Reiter (true = Erledigt)?</summary>
    public bool Offen { get; private set; }

    public bool ErledigtGewaehlt { get; private set; }

    /// <summary>Zahl der offenen Auftraege am Handy-Symbol (0 = keine Zahl; nur ansehen = 0).</summary>
    public int ZahlOffen => _kern.Spiel is { } s ? Questlog.ZahlOffen(s) : 0;

    /// <summary>Reiter-Texte wie die App: „Offen (n)“, „Erledigt (n)“.</summary>
    public (string Offen, string Erledigt) Reiter()
    {
        if (_kern.Spiel is not { } s)
        {
            return ("", "");
        }
        return (string.Format(CultureInfo.InvariantCulture, QuestlogTexte.Offen, Questlog.Offen(s).Count),
            string.Format(CultureInfo.InvariantCulture, QuestlogTexte.Erledigt, Questlog.ZahlErledigte(s)));
    }

    /// <summary>Questlog oeffnen (Taste der Belegung, Vorgabe L, oder Handy-Symbol); nur, wenn gespielt wird.</summary>
    public bool Oeffnen(bool erledigt = false)
    {
        Offen = _kern.Spiel is not null;
        ErledigtGewaehlt = erledigt;
        return Offen;
    }

    public void Schliessen() => Offen = false;

    public void ReiterWaehlen(bool erledigt) => ErledigtGewaehlt = erledigt;

    /// <summary>Die Eintraege des gewaehlten Reiters als Karten; leer: <see cref="LeerText"/>.</summary>
    public IReadOnlyList<Karte> Karten()
    {
        if (_kern.Spiel is not { } s)
        {
            return [];
        }
        var liste = ErledigtGewaehlt ? Questlog.Erledigte(s) : Questlog.Offen(s);
        return [.. liste.Select(Bauen)];
    }

    /// <summary>Text ohne Eintraege wie die App.</summary>
    public string LeerText => _kern.Spiel is { } s ? Questlog.LeerText(s, ErledigtGewaehlt) : "";

    /// <summary>Ein Eintrag wie <c>SpielSeite.Questlog.Fuellen</c>.</summary>
    public static Karte Bauen(Questlog.Eintrag e)
    {
        var z = new List<(string, Art)> { ((e.Erledigt ? "✓ " : "") + e.Titel, Art.Titel) };
        if (e.NeuHeute)
        {
            z.Add((QuestlogTexte.NeuHeute, Art.NeuHeute));
        }
        z.Add((string.Format(CultureInfo.InvariantCulture, QuestlogTexte.Von, e.Questgeber), Art.Klein));
        z.Add((string.Format(CultureInfo.InvariantCulture, QuestlogTexte.Wo, e.OrtText), Art.Klein));
        if (e.Wartet.Length > 0)
        {
            z.Add((e.Wartet, Art.Klein));
        }
        if (e.Ticket.Length > 0)
        {
            z.Add((e.Ticket, Art.Leise));
        }
        if (Questlog.KetteText(e) is { Length: > 0 } kette)
        {
            z.Add((kette, Art.Klein));
        }
        return new Karte(e.Id, z, e.Erledigt ? null : e.Ziel);
    }

    /// <summary>„Hingehen“: Questlog zu, die Figur geht zum Ort des Auftrags (Weg des Kerns wie die App). Ergebnis des Kerns.</summary>
    public StadtGrund Hingehen(string ziel)
    {
        Offen = false;
        return _kern.Spiel is { } s ? s.GeheZu(ziel) : StadtGrund.Unbekannt;
    }
}
