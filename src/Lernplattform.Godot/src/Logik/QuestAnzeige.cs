using System.Globalization;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using T = Lernplattform.GodotTeil.TafelModell;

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

    /// <summary>
    /// GP-60 (Reiter Offen/Erledigt im Spiel-Handy von P2-C2): der Inhalt eines Reiters als Bausteine der Tafel, aufgebaut wie
    /// <c>SpielSeite.Questlog.Fuellen</c> (Karte Flaeche card, Rand border, Ecken 16, Innenabstand 12; Kopf Titel halbfett
    /// „Normal“ und Pille „neu heute“ mit gruenem Rand; Zeilen „Klein“, Ticket blass; „Hingehen“ betont). Gezeichnet von
    /// <c>TafelZeichnen</c> wie die Uebersicht. <paramref name="hingehen"/> bekommt das Ziel.
    /// </summary>
    public IReadOnlyList<T.Control> Reiterinhalt(bool erledigt, Action<string> hingehen)
    {
        ReiterWaehlen(erledigt);
        var karten = Karten();
        if (karten.Count == 0)
        {
            return [new T.TextBlock { Text = LeerText, Groesse = 14 }];
        }
        return [.. karten.Select(k => KarteBauen(k, hingehen))];
    }

    /// <summary>Eine Karte wie die App (siehe <see cref="Reiterinhalt"/>).</summary>
    public static T.Control KarteBauen(Karte k, Action<string> hingehen)
    {
        var teil = new T.StackPanel { Spacing = 4 };
        T.Control? titel = null;
        T.Control? neu = null;
        var zeilen = new List<T.Control>();
        foreach (var (text, art) in k.Zeilen)
        {
            switch (art)
            {
                case Art.Titel:
                    titel = new T.TextBlock { Text = text, Groesse = 14, Fett = true };
                    break;
                case Art.NeuHeute:
                    neu = new T.Border
                    {
                        Child = new T.TextBlock { Text = text, Groesse = 12, Fett = true, TextWrapping = T.TextWrapping.NoWrap },
                        BorderBrush = "green", BorderThickness = new T.Thickness(2), CornerRadius = 999, Padding = new T.Thickness(8, 0),
                        HorizontalAlignment = T.HorizontalAlignment.Left,
                    };
                    break;
                default:
                    zeilen.Add(new T.TextBlock { Text = text, Groesse = 12, Farbe = art == Art.Leise ? "muted" : "text" });
                    break;
            }
        }
        // Kopf wie das WrapPanel der App: „neu heute“ neben dem Titel, wenn er passt, sonst darunter
        if (titel is not null)
        {
            teil.Children.Add(neu is null ? titel : new T.NebenOderUnter(titel, neu));
        }
        teil.Children.AddRange(zeilen);
        if (k.Ziel is { } ziel)
        {
            // GP-68 Fund C11: Knopf wie Schrift.Knopf(betont) der App (Hoehe 46, Innen 20/6, Rand aussen 0/0/8/8), nicht kleiner
            teil.Children.Add(T.Bau.Knopf(QuestlogTexte.Hingehen, () => hingehen(ziel)));
        }
        return new T.Border
        {
            Child = teil, Background = "card", BorderBrush = "border", BorderThickness = new T.Thickness(1), CornerRadius = 16,
            Padding = new T.Thickness(12),
        };
    }
}
