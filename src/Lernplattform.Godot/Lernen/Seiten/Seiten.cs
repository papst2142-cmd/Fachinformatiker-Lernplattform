using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>Seite, die ihre Werte im Hintergrund laedt (Proben und Layoutpruefung warten darauf).</summary>
internal interface ISeiteGeladen
{
    Task Geladen { get; }
}

/// <summary>
/// U2 (EE-W31): Seitenwechsel des Lernteils wie <c>MainView.Zeige</c> der App: jede Seite wird beim ersten Oeffnen gebaut und danach
/// behalten (beim Wiederzeigen nur aufgefrischt: Dashboard <c>Neu</c>, Karteikarten <c>Gezeigt</c>). Ein Fachbereich aus dem Dashboard
/// oeffnet die Karteikarten mit diesem Fachbereich (open_cards(category)). Der Rahmen meldet das Antippen ueber <c>Oeffnen</c>.
/// Seiten, die noch nicht im Godot-Teil stehen, oeffnen nichts (Zeile "SEITEN fehlt").
/// </summary>
internal sealed class Seitenwahl
{
    private readonly Palette _p;
    private readonly Dictionary<string, Control> _seiten = [];
    private LernRahmen? _rahmen;

    public Seitenwahl(Palette p) => _p = p;

    /// <summary>Gezeigte Seite (Kennung wie Navigation.KopfPc).</summary>
    public string Aktuell { get; private set; } = "";

    /// <summary>Rahmen mit der ersten Seite bauen und das Antippen anbinden.</summary>
    public LernRahmen? Rahmen(string id, Action beenden)
    {
        var seite = Holen(id, out _);
        if (seite is null)
        {
            return null;
        }
        Aktuell = id;
        _rahmen = new LernRahmen(_p, KopfBreit(id), seite, id, null, beenden, KopfSchmal(id));
        _rahmen.Oeffnen += Zeige;
        Gezeigt(seite, false, null);
        return _rahmen;
    }

    /// <summary>Seite zeigen (aus Seitenleiste, unterer Leiste, Kopf oder einer Seite).</summary>
    public void Zeige(string id)
    {
        if (_rahmen is null)
        {
            return;
        }
        if (id == SpielTeil.Seite)
        {
            // U5 (GU 69): wie MainView.Zeige der App hat das Spiel keine Seite, es oeffnet die Stadt im selben Prozess
            SpielTeil.Oeffnen?.Invoke();
            return;
        }
        var fachbereich = Core.Inhalte.Fachbereiche.Alle.Contains(id) ? id : null;
        var ziel = fachbereich is null ? id : "cards";
        var seite = Holen(ziel, out var gebaut);
        if (seite is null)
        {
            GD.Print("SEITEN fehlt " + ziel);
            return;
        }
        Aktuell = ziel;
        _rahmen.SeiteSetzen(seite, KopfBreit(ziel), ziel, KopfSchmal(ziel));
        Gezeigt(seite, gebaut, fachbereich);
    }

    /// <summary>Nach dem Zeigen wie MainView.Zeige der App (Auffrischen, Fokus).</summary>
    private static void Gezeigt(Control seite, bool gebaut, string? fachbereich)
    {
        switch (seite)
        {
            case DashboardSeite d when gebaut:
                d.Neu();
                break;
            case KarteikartenSeite k when fachbereich is not null:
                k.SetzeFachbereich(fachbereich);
                break;
            case KarteikartenSeite k when gebaut:
                k.Gezeigt();
                break;
            case HilfeSeite h when gebaut:
                h.Gezeigt();
                break;
            case FortschrittSeite f when gebaut:
                f.Gezeigt();
                break;
            case NotizblockSeite n when gebaut:
                n.Gezeigt();
                break;
            case OptionenSeite o:
                o.Gezeigt();
                break;
            case SucheSeite s:
                s.Fokus();
                break;
        }
    }

    /// <summary>
    /// open_search_hit wie TrefferOeffnenAsync der App: Hilfe-Abschnitt aufklappen, Karteikarte anspringen. Pruefungsfragen, Szenarien
    /// und Optionen folgen mit ihren Seiten (bis dahin Zeile "SEITEN fehlt").
    /// </summary>
    private void TrefferOeffnen(Core.Suche.SuchTreffer treffer, string anfrage)
    {
        switch (treffer.Art)
        {
            case Core.Hilfe.RundgangTexte.SucheArt:
                Zeige("help");
                if (Core.Hilfe.HilfeTexte.Abschnitte.FirstOrDefault(a => a.Titel == treffer.Titel) is { } abschnitt && _seiten.GetValueOrDefault("help") is HilfeSeite h)
                {
                    h.Oeffnen(abschnitt.Id);
                }
                break;
            case SucheTexte.ArtKarte:
                Zeige("cards");
                (_seiten.GetValueOrDefault("cards") as KarteikartenSeite)?.Springen(treffer.Titel);
                break;
            default:
                GD.Print("SEITEN fehlt Treffer " + treffer.Art);
                break;
        }
    }

    /// <summary>
    /// "Jetzt üben" wie JetztUebenAsync der App: ohne Teile Hinweis; erster Teil Karteikarten -> Karteikarten ueben. Pruefungsfragen
    /// (Pruefungstrainer eingebettet) folgen mit U3 (bis dahin Zeile "SEITEN fehlt").
    /// </summary>
    private async Task JetztUebenAsync(List<(string Quelle, List<string> Schluessel)> teile)
    {
        if (teile.Count == 0)
        {
            if (_rahmen is not null)
            {
                await Dialoge.Zeigen(_rahmen, _p, FortschrittTexte.Ueben, FortschrittTexte.UebenKeine, [Dialoge.Ok]);
            }
            return;
        }
        var (quelle, schluessel) = teile[0];
        if (quelle == Core.Lernen.Quellen.Karte)
        {
            Zeige("cards");
            (_seiten.GetValueOrDefault("cards") as KarteikartenSeite)?.Ueben(schluessel);
            return;
        }
        GD.Print("SEITEN fehlt Ueben " + quelle);
    }

    /// <summary>
    /// Notizblock "Üben"/"Jetzt üben" wie NotizblockUebenAsync der App: Karteikarten mit den Fragen der Liste; Pruefungsfragen,
    /// Szenarien und Testprojekte folgen mit U3 (bis dahin Zeile "SEITEN fehlt").
    /// </summary>
    private void NotizblockUeben(string quelle, List<object> schluessel, object? erste)
    {
        if (quelle == Core.Lernen.Quellen.Karte)
        {
            Zeige("cards");
            (_seiten.GetValueOrDefault("cards") as KarteikartenSeite)?.Ueben(schluessel.Cast<string>());
            return;
        }
        GD.Print("SEITEN fehlt Notizblock " + quelle);
    }

    /// <summary>"Rundgang starten" (Hilfe); der Rundgang haengt sich hier an.</summary>
    public event Action? RundgangStarten;

    /// <summary>Alle schon gebauten Seiten (fuer die Proben).</summary>
    public IEnumerable<Control> Gebaut => _seiten.Values;

    private Control? Holen(string id, out bool gebaut)
    {
        gebaut = _seiten.TryGetValue(id, out var seite);
        if (gebaut)
        {
            return seite;
        }
        seite = id switch
        {
            "dashboard" => new DashboardSeite(_p, () => Zeige("dashboard"), Zeige),
            "cards" => new KarteikartenSeite(_p),
            "help" => new HilfeSeite(_p, () => RundgangStarten?.Invoke()),
            "search" => new SucheSeite(_p, TrefferOeffnen),
            "progress" => new FortschrittSeite(_p, JetztUebenAsync),
            "notebook" => new NotizblockSeite(_p, NotizblockUeben),
            "settings" => new OptionenSeite(_p),
            _ => null,
        };
        if (seite is not null)
        {
            _seiten[id] = seite;
        }
        return seite;
    }

    private static Kopftitel KopfBreit(string id) => Navigation.KopfPc.First(k => k.Id == id);

    private static Kopftitel KopfSchmal(string id) => Navigation.KopfHandy.FirstOrDefault(k => k.Id == id) ?? KopfBreit(id);
}
