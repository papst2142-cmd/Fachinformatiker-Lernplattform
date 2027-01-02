using Godot;
using Lernplattform.Core.Design;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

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
internal sealed partial class Seitenwahl
{
    private Palette _p;
    private readonly Dictionary<string, Control> _seiten = [];
    private LernRahmen? _rahmen;
    private Action? _beenden;

    public Seitenwahl(Palette p) => _p = p;

    /// <summary>
    /// U4 (EE-W33): nach gespeicherter Schrift, Darstellung oder eigenen Farben die Oberflaeche neu bauen. Die App wendet das ueber
    /// ihre Ressourcen sofort an; im Godot-Teil haengen Farben und Groessen fest an den Bausteinen, darum: Farbwelt wie
    /// <c>Zustand.Palette</c> (mit eigenen Farben), Schriftfaktor der Stufe, alle Seiten verwerfen, Rahmen mit derselben Seite neu
    /// (an derselben Stelle im Baum, mit eigenem Thema) und in den Optionen dieselbe Stelle zeigen.
    /// </summary>
    public event Action<LernRahmen>? Neugebaut;

    private void Neubauen()
    {
        if (_rahmen is null)
        {
            return;
        }
        var alt = _rahmen;
        var stelle = (_seiten.GetValueOrDefault("settings") as OptionenSeite)?.Stelle();
        var eltern = alt.GetParent();
        var platz = alt.GetIndex();
        _p = Zustand.Palette(Zustand.Werte);
        AppStil.Faktor = Zustand.SchriftFaktor(Core.Daten.Einstellungen.Schriftgroesse(Zustand.Werte));
        foreach (var seite in _seiten.Values.Where(s => !s.IsInsideTree()))
        {
            seite.QueueFree();
        }
        _seiten.Clear();
        _rahmen = null;
        _huelle = null;          // mit dem alten Rahmen freigegeben
        _huelleInhalt = null;
        RahmenKopf = null;
        _einbettung = null;
        var id = Aktuell;
        var seiteNeu = Holen(id, out _);
        if (seiteNeu is null)
        {
            return;
        }
        _rahmen = new LernRahmen(_p, KopfBreit(id), seiteNeu, id, null, _beenden, KopfSchmal(id)) { Theme = LernThema.Bauen(_p) };
        _rahmen.Oeffnen += Zeige;
        _rahmen.AufbauGewechselt += MehrNeu;
        if (eltern is not null)
        {
            eltern.RemoveChild(alt);
            eltern.AddChild(_rahmen);
            eltern.MoveChild(_rahmen, platz);
        }
        alt.QueueFree();
        Gezeigt(seiteNeu, false, null);
        if (stelle is not null && seiteNeu is OptionenSeite o)
        {
            o.StelleSetzen(stelle);
        }
        Neugebaut?.Invoke(_rahmen);
    }

    /// <summary>
    /// A 1.68.2 wie MainView.AufbauWaehlen der App (A 1.27.0, Wunsch 479 a): "Mehr" zeigt je Aufbau andere Karten, darum beim Wechsel
    /// verwerfen und, wenn sie gerade zu sehen ist, gleich neu zeigen.
    /// </summary>
    private void MehrNeu()
    {
        if (!_seiten.Remove(Pruefungsteile.Mehr, out var alt))
        {
            return;
        }
        if (Aktuell == Pruefungsteile.Mehr)
        {
            Callable.From(() =>
            {
                Zeige(Pruefungsteile.Mehr);
                alt.QueueFree();
            }).CallDeferred();
        }
        else if (!alt.IsInsideTree())
        {
            alt.QueueFree();
        }
    }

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
        _beenden = beenden;
        _rahmen = new LernRahmen(_p, KopfBreit(id), seite, id, null, beenden, KopfSchmal(id));
        _rahmen.Oeffnen += Zeige;
        _rahmen.AufbauGewechselt += MehrNeu;
        Anmelden(this);    // A 1.68.3: Wechsel der Fachrichtung ohne Neustart (Seiten.Sicht.cs)
        LeisteNachLaden();
        Core.Diagnose.Haenger.Seite(id);
        // wie MainView der App mit dem ersten Bild: Startzeile der Leistungsmessung, Bindung an das Hauptfenster
        _rahmen.Ready += () => Programm.Diagnosedienst.Verbinden(_rahmen);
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
        id = PruefungZiel(id);
        var fachbereich = Core.Inhalte.Fachbereiche.Alle.Contains(id) ? id : null;
        var ziel = fachbereich is null ? id : "cards";
        var vorher = Aktuell;
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        // wie MainView.Zeige der App (Phase 5 W2, BE8): Vorgang fuer die Haenger-Diagnose, solange die Seite gebaut wird
        var vorgang = Core.Diagnose.Haenger.Vorgang("seite:" + ziel);
        try
        {
            var seite = Holen(ziel, out var gebaut);
            if (seite is null)
            {
                GD.Print("SEITEN fehlt " + ziel);
                return;
            }
            Aktuell = ziel;
            LernStart.SeitenOrt = ziel;
            // U3 (GU 73): eingebettet die Huelle mit dem Rahmen-Kopf, Brotkrumen der Haelfte, Markierung mit Herkunft wie die App
            var (zeigen, kopf, markiert, eltern) = Einbetten(ziel, seite);
            _rahmen.SeiteSetzen(zeigen, KopfBreit(kopf), markiert, KopfSchmal(kopf), eltern);
            _zuletztGebaut = gebaut;
            Gezeigt(seite, gebaut, fachbereich);
            PruefungGezeigt(seite, gebaut);
        }
        finally
        {
            Core.Diagnose.Haenger.Vorgang(vorgang);
        }
        Core.Diagnose.Haenger.Seite(ziel);
        // Leistungsmessung: Seitenwechsel bis die Seite gezeichnet ist (messart 2); A 1.69.1 (EE-39a F4): immer fuer
        // seitenwechsel.log (wie die alte App), eine Wartestelle auf das naechste Bild, kein Zusatzbild
        _ = SeiteGezeichnetAsync(_rahmen, vorher, ziel, uhr, _zuletztGebaut, uhr.Elapsed.TotalMilliseconds);
    }

    private bool _zuletztGebaut;

    private static async Task SeiteGezeichnetAsync(Node rahmen, string vorher, string ziel, System.Diagnostics.Stopwatch uhr, bool gebaut, double zeigeMs)
    {
        await rahmen.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var bild = uhr.Elapsed.TotalMilliseconds;
        if (Programm.Diagnosedienst.Messung.Aktiv)
        {
            Programm.Diagnosedienst.Seite(vorher, ziel, bild);
        }
        LernMessung.Seite(vorher, ziel, gebaut, gebaut ? zeigeMs : 0, zeigeMs, bild,
            (int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame));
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
            case SzenarioSeite z when gebaut:
                // U3 (GU 70): on_show der Szenarien und Testprojekte
                z.Gezeigt();
                break;
            case AbschlussprojektSeite ap when gebaut:
                ap.Gezeigt();
                break;
            case TrainerSeite t when gebaut:
                // U3 (GU 72): on_show des Pruefungstrainers (laufende Pruefung geht vor, sonst Pool neu)
                t.Gezeigt();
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
    /// open_search_hit wie TrefferOeffnenAsync der App: Hilfe-Abschnitt aufklappen, Optionen-Karte aufklappen (seit A 1.68.3, vorher
    /// Zeile "SEITEN fehlt Treffer"), Karteikarte anspringen, Pruefungsfrage und Szenarien eingebettet.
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
            case Core.Texte.Optionen.SucheArt:
                // A 1.68.3 wie die App: Optionen zeigen und die Karte des Treffers aufklappen (GlobaleSuche.Ziel)
                var (bereich, vorlagen) = Core.Suche.GlobaleSuche.Ziel(treffer.Titel, anfrage);
                if (bereich is not null)
                {
                    Zeige("settings");
                    (_seiten.GetValueOrDefault("settings") as OptionenSeite)?.OeffneBereich(bereich, vorlagen);
                }
                break;
            case SucheTexte.ArtKarte:
                Zeige("cards");
                (_seiten.GetValueOrDefault("cards") as KarteikartenSeite)?.Springen(treffer.Titel);
                break;
            case SucheTexte.ArtQuiz:
                // U3 (GU 73): Pruefungsfrage im Pruefungstrainer, eingebettet in die letzte Haelfte, „Zurück“ fuehrt zur Suche
                TrainerEingebettet(ZurueckTitel(Pruefungsteile.HerkunftSuche, Pruefungsteile.Pruefungsfrage), () => Zeige("search"))
                    ?.Springen(treffer.Titel);
                break;
            case SucheTexte.ArtAp1:
                _ = SzenarioTrefferAsync(Core.Lernen.Quellen.Ap1, treffer.Titel, s => s.Titel == treffer.Titel);
                break;
            case SucheTexte.ArtAp2:
                _ = SzenarioTrefferAsync(Core.Lernen.Quellen.Ap2, treffer.Titel, null);
                break;
            default:
                GD.Print("SEITEN fehlt Treffer " + treffer.Art);
                break;
        }
    }

    /// <summary>Szenario-Treffer der Suche wie die App: Szenarien eingebettet, das erste Szenario mit diesem Titel anspringen.</summary>
    private async Task SzenarioTrefferAsync(string quelle, string titel, Func<Core.Inhalte.Lerninhalt, bool>? passt) =>
        (await SzenarienEingebettetAsync(quelle, ZurueckTitel(Pruefungsteile.HerkunftSuche, Pruefungsteile.Szenario), () => Zeige("search"), passt))
            ?.Springen(titel);

    /// <summary>
    /// "Jetzt üben" wie JetztUebenAsync der App: ohne Teile Hinweis; erster Teil Karteikarten -> Karteikarten ueben. Pruefungsfragen
    /// im Pruefungstrainer eingebettet in die letzte Haelfte (U3, GU 73), „Zurück“ fuehrt zum Fortschritt.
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
        // U3 (GU 72/73): sonst Pruefungsfragen im Pruefungstrainer, eingebettet in AP1/AP2; nach der Runde
        // Rueckfrage zum naechsten Teil wie JetztUebenAsync der App
        var rest = teile.Skip(1).ToList();
        var trainer = TrainerEingebettet(ZurueckTitel(Pruefungsteile.HerkunftFortschritt, Pruefungsteile.Pruefungsfragen), () => Zeige("progress"));
        Func<Task>? nachher = null;
        if (rest.Count > 0 && _rahmen is not null)
        {
            nachher = async () =>
            {
                var (naechste, fragen) = rest[0];
                if (await Dialoge.Zeigen(_rahmen, _p, FortschrittTexte.WeiterTitel, FortschrittTexte.WeiterText(naechste, fragen.Count),
                        [TrainerTexte.Ja, TrainerTexte.Nein]) == 0)
                {
                    await JetztUebenAsync(rest);
                }
            };
        }
        trainer?.Ueben(schluessel, reihenfolgeBehalten: true, nachher: nachher);
    }

    /// <summary>
    /// Notizblock "Üben"/"Jetzt üben" wie NotizblockUebenAsync der App: Karteikarten mit den Fragen der Liste; Pruefungsfragen
    /// und Szenarien eingebettet in AP1/AP2 (U3, GU 73), Testprojekte als eigene Seite.
    /// </summary>
    private void NotizblockUeben(string quelle, List<object> schluessel, object? erste)
    {
        if (quelle == Core.Lernen.Quellen.Karte)
        {
            Zeige("cards");
            (_seiten.GetValueOrDefault("cards") as KarteikartenSeite)?.Ueben(schluessel.Cast<string>());
            return;
        }
        if (quelle == Core.Lernen.Quellen.Quiz)
        {
            TrainerEingebettet(ZurueckTitel(Pruefungsteile.HerkunftNotizblock, Pruefungsteile.Pruefungsfragen), () => Zeige("notebook"))
                ?.Ueben(schluessel.Cast<string>(), reihenfolgeBehalten: erste is not null);
            return;
        }
        // U3 (GU 73): Szenarien eingebettet (Nummer des Eintrags), Testprojekte als eigene Seite; der erste Eintrag oeffnet sich
        var nummer = (int)Convert.ToInt64(schluessel[0], System.Globalization.CultureInfo.InvariantCulture);
        if (quelle is Core.Lernen.Quellen.Ap1 or Core.Lernen.Quellen.Ap2)
        {
            _ = NotizblockSzenarioAsync(quelle, nummer);
            return;
        }
        Zeige("testproject");
        (_seiten.GetValueOrDefault("testproject") as SzenarioSeite)?.Oeffnen(nummer);
    }

    private async Task NotizblockSzenarioAsync(string quelle, int nummer) =>
        (await SzenarienEingebettetAsync(quelle, ZurueckTitel(Pruefungsteile.HerkunftNotizblock, Pruefungsteile.Szenarien), () => Zeige("notebook"),
            s => s.Nummer == nummer + 1))?.Oeffnen(nummer);

    /// <summary>use_as_template (Seite Testprojekt) wie AlsVorlageAsync der App: erst das Abschlussprojekt zeigen, dann uebernehmen.</summary>
    private void AlsVorlage(Core.Inhalte.Lerninhalt vorlage)
    {
        Zeige("abschluss");
        (_seiten.GetValueOrDefault("abschluss") as AbschlussprojektSeite)?.Vorlage(vorlage);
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
            "dashboard" => new DashboardSeite(_p, () => Zeige("dashboard"), Zeige, Neu),
            "cards" => new KarteikartenSeite(_p),
            "help" => new HilfeSeite(_p, () => RundgangStarten?.Invoke()),
            "search" => new SucheSeite(_p, TrefferOeffnen),
            "progress" => new FortschrittSeite(_p, JetztUebenAsync),
            "notebook" => new NotizblockSeite(_p, NotizblockUeben),
            "settings" => OptionenBauen(),
            "calc" => new RechnerSeite(_p),
            // U3 (GU 70): AP1-/AP2-Szenarien und Testprojekt wie die App (Testprojekt "Als Vorlage" seit GU 71 mit dem Abschlussprojekt)
            "ap1scenarios" => new SzenarioSeite(_p, Core.Lernen.Quellen.Ap1),
            "scenarios" => new SzenarioSeite(_p, Core.Lernen.Quellen.Ap2),
            "testproject" => new SzenarioSeite(_p, Core.Lernen.Quellen.Projekt, vorlage => AlsVorlage(vorlage)),
            // U3 (GU 71): Abschlussprojekt wie die App (6 Reiter, PDF und Text aus dem Core)
            "abschluss" => new AbschlussprojektSeite(_p),
            // U3 (GU 72): Pruefungstrainer (Übung und Prüfung im echten Format)
            "quiz" => new TrainerSeite(_p),
            // U3 (GU 73): AP1 und AP2 (Pruefungsteile) wie die App
            Pruefungsteile.Teil1 or Pruefungsteile.Teil2 => TeilBauen(id),
            // A 1.68.2 (EE-W49): Sammelseiten "Lernen" und "Mehr" wie LernenSeite der App; "Mehr" zeigt je Aufbau andere Karten
            Navigation.LernenId => new LernenSeite(_p, Zeige),
            Pruefungsteile.Mehr => new LernenSeite(_p, Zeige, Pruefungsteile.MehrFuer(_rahmen?.Breit ?? true)),
            _ => null,
        };
        if (seite is not null)
        {
            _seiten[id] = seite;
        }
        return seite;
    }

    private OptionenSeite OptionenBauen()
    {
        var o = new OptionenSeite(_p);
        o.Neubau += () => Callable.From(Neubauen).CallDeferred();   // nicht mitten im Toggled der alten Seite verwerfen
        o.RundgangStarten += () => RundgangStarten?.Invoke();
        o.HilfeOeffnen += () => Zeige("help");
        o.Beenden += () => _beenden?.Invoke();
        return o;
    }

    /// <summary>Brotkrumen wie die App: Pruefungsteile (mit Fachrichtung) vor den Kopfzeilen der Seiten.</summary>
    private static Kopftitel KopfBreit(string id) => Pruefungsteile.Kopf(id, Fr, true) ?? Navigation.KopfPc.FirstOrDefault(k => k.Id == id)
        ?? Navigation.KopfHandy.First(k => k.Id == id);   // wie Brotkrumen der App: "LERNEN > ÜBERSICHT" steht nur in der Liste des Handys (B5)

    private static Kopftitel KopfSchmal(string id) =>
        Pruefungsteile.Kopf(id, Fr, false) ?? Navigation.KopfHandy.FirstOrDefault(k => k.Id == id) ?? KopfBreit(id);
}
