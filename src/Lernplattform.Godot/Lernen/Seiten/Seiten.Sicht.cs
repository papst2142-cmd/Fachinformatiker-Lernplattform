using Godot;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen.Seiten;

/// <summary>
/// A 1.68.3 (Weisung EE-W50 Punkt 1, Fund beim Bau der Hinweiskarte): Wechsel der Fachrichtung ohne Neustart wie
/// <c>MainView.SichtPruefen/SichtAnwenden/SeitenNeu</c> der App. Bis A 1.68.2 hoerte im Godot-Teil niemand auf
/// <see cref="Zustand.AusbildungGeaendert"/> und <see cref="Zustand.InhalteGeaendert"/>: nach der Wahl (erste Frage, Karte
/// "Fachrichtung wählen", Optionen) zeigten die Seiten bis zum naechsten Start weiter die alte Fachrichtung, und die Seitenleiste
/// stand fest auf FISI. Jetzt: Sicht umstellen, Seiten mit Lerninhalten verwerfen (sie bauen sich beim naechsten Zeigen neu),
/// Seiten mit Eingaben (Optionen, Abschlussprojekt) bleiben und frischen nur ihre Sicht auf, Rahmen mit der Seitenleiste der neuen
/// Fachrichtung neu (die gezeigte Seite an derselben Stelle). Der Lernstand bleibt.
/// </summary>
internal sealed partial class Seitenwahl
{
    /// <summary>Die Seitenwahl mit dem gezeigten Rahmen (die Ereignisse des Zustands sind statisch; es gibt je Programm einen Rahmen).</summary>
    private static Seitenwahl? _aktiv;

    private static bool _angemeldet;

    private static void Anmelden(Seitenwahl wahl)
    {
        _aktiv = wahl;
        if (_angemeldet)
        {
            return;
        }
        _angemeldet = true;
        // Phase 9 W2 der App: nach der Wahl in den Optionen die Inhalte der neuen Fachrichtung zeigen (nicht mitten im Toggled)
        Zustand.AusbildungGeaendert += () => Callable.From(() => { _aktiv?.SichtPruefen(); }).CallDeferred();
        // A 0.91.0 der App: nach Laden oder Entfernen eines Fachrichtungs-Pakets (kann aus einem Hintergrund-Faden kommen)
        Zustand.InhalteGeaendert += () => Callable.From(() => _aktiv?.SeitenNeu()).CallDeferred();
        // L10 der App (refresh_after_sync): nach einem Abgleich mit neuen oder entfernten Eintraegen die offene Seite neu rechnen;
        // W4: Fachrichtung von einem anderen Geraet; A 0.91.0: Hinweis aufs Fachrichtungs-Paket (kommt aus einem Hintergrund-Faden)
        AbgleichDienst.Fertig += (ergebnis, ausnahme) => Callable.From(() =>
        {
            if (_aktiv is not { } wahl || ergebnis is null)
            {
                return;
            }
            if (ergebnis.Erhalten > 0 || ergebnis.Entfernt > 0)
            {
                wahl.NachAbgleich();
            }
            _ = wahl.AusbildungAnderswoAsync();
            _ = FachrichtungsPaketDienst.NachAbgleichAsync();
        }).CallDeferred();
    }

    /// <summary>NachAbgleich der App: die offene Seite neu rechnen (Werte aus dem Lernstand).</summary>
    private void NachAbgleich()
    {
        switch (_seiten.GetValueOrDefault(Aktuell))
        {
            case DashboardSeite d:
                d.Neu();
                break;
            case FortschrittSeite f:
                f.Neu();
                break;
            case KarteikartenSeite k:
                k.Gezeigt();
                break;
            case TrainerSeite t:
                t.Gezeigt();
                break;
            case SzenarioSeite s:
                s.Gezeigt();
                break;
            case NotizblockSeite n:
                n.Gezeigt();
                break;
            case OptionenSeite o:
                o.Gezeigt();
                break;
            case AbschlussprojektSeite a:
                a.Gezeigt();
                break;
        }
    }

    /// <summary>AusbildungAnderswoAsync der App: Merker vergleichen (Warnhinweis, wenn noetig), dann neu zeigen.</summary>
    private async Task AusbildungAnderswoAsync()
    {
        if (_rahmen is not { } r || !GodotObject.IsInstanceValid(r))
        {
            return;
        }
        await AusbildungAblauf.VergleichenAsync(r, _p);
        Neu();
    }

    /// <summary>
    /// Die Sicht steht erst, wenn die Inhalte geladen sind (Zustand.InhalteLaden liest dabei die Fachrichtung): zeigt die Seitenleiste
    /// dann eine andere Fachrichtung als die Sicht (Rahmen frueher gebaut), den Rahmen neu.
    /// </summary>
    private void LeisteNachLaden() => _ = Zustand.Inhalte.ContinueWith(_ => Callable.From(() =>
    {
        if (_rahmen is { } r && GodotObject.IsInstanceValid(r) && r.LeisteSicht != Zustand.Sicht)
        {
            GD.Print("SEITEN leiste " + r.LeisteSicht + " -> " + Zustand.Sicht);
            RahmenNeu();
        }
    }).CallDeferred(), TaskScheduler.Default);

    /// <summary>MainView.Neu der App: Sicht pruefen; sonst Optionen und (wenn gezeigt) Startseite neu zeigen.</summary>
    public void Neu()
    {
        if (SichtPruefen())
        {
            return;
        }
        (_seiten.GetValueOrDefault("settings") as OptionenSeite)?.Gezeigt();
        if (Aktuell == "dashboard" && _seiten.GetValueOrDefault("dashboard") is DashboardSeite d)
        {
            d.Neu();
        }
    }

    /// <summary>
    /// MainView.SichtPruefen der App: gilt eine andere Fachrichtung als die der gezeigten Inhalte, die Sicht umstellen und die Seiten
    /// neu bauen. false = Sicht unveraendert (oder Lesefehler). Bestimmt "noch keine Fachrichtung gewählt" immer neu.
    /// </summary>
    public bool SichtPruefen()
    {
        Zustand.OffenNeu();
        string fachrichtung;
        try
        {
            fachrichtung = Core.Pruefung.Ausbildung.Aktuell(Zustand.Schreiber);
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            return false;
        }
        var neu = SichtAnwenden(fachrichtung);
        FachrichtungsPaketDienst.NachWahlVergessen();
        return neu;
    }

    /// <summary>MainView.SichtAnwenden der App: Sicht auf <paramref name="fachrichtung"/> (ohne zu speichern); false = schon so.</summary>
    public bool SichtAnwenden(string fachrichtung)
    {
        if (!Zustand.SichtSetzen(fachrichtung))
        {
            return false;
        }
        GD.Print("SEITEN sicht " + fachrichtung);
        SeitenNeu();
        // fehlen der Fachrichtung alle Inhalte, die Rueckfrage zum Laden; nicht vor der Wahl und nicht direkt nach der Rueckfrage zur Wahl
        if (Zustand.Aktuell.Fehlt(fachrichtung) && !Zustand.FachrichtungOffen && !FachrichtungsPaketDienst.NachWahlGefragt(fachrichtung))
        {
            _ = FachrichtungsPaketDienst.FehltAsync(fachrichtung);
        }
        return true;
    }

    /// <summary>
    /// MainView.SeitenNeu der App: Seiten mit Lerninhalten verwerfen; Seiten mit Eingaben frischen nur ihre Sicht auf. Danach der
    /// Rahmen neu (Seitenleiste mit den Teilen der Fachrichtung) mit der gezeigten Seite, die gleich mit der neuen Sicht gebaut wird.
    /// </summary>
    private void SeitenNeu()
    {
        if (_rahmen is null || !GodotObject.IsInstanceValid(_rahmen))
        {
            return;
        }
        foreach (var (id, seite) in _seiten.ToList())
        {
            if (seite is not (KarteikartenSeite or TrainerSeite or FortschrittSeite or SucheSeite or SzenarioSeite or NotizblockSeite
                or DashboardSeite or PruefungsteilSeite or LernenSeite))
            {
                (seite as OptionenSeite)?.SichtNeu();
                (seite as AbschlussprojektSeite)?.SichtNeu();
                continue;
            }
            switch (seite)
            {
                case TrainerSeite trainer:
                    trainer.Abmelden();
                    break;
                case SzenarioSeite szenarien:
                    szenarien.Abmelden();
                    break;
            }
            _seiten.Remove(id);
            if (!seite.IsInsideTree())
            {
                seite.QueueFree();
            }
        }
        // A 1.15.0 der App: Zahlen der Pruefungsteile neu
        Views.PruefungsteilDaten.Vergessen();
        RahmenNeu();
    }

    /// <summary>Rahmen neu wie <see cref="Neubauen"/>, aber ohne die behaltenen Seiten zu verwerfen (gleiche Farben und Schrift).</summary>
    private void RahmenNeu()
    {
        var alt = _rahmen!;
        var eltern = alt.GetParent();
        var platz = alt.GetIndex();
        _huelle = null;          // mit dem alten Rahmen freigegeben
        _huelleInhalt = null;
        RahmenKopf = null;
        _einbettung = null;
        var id = Aktuell;
        var seite = Holen(id, out var gebaut) ?? Holen("dashboard", out gebaut);
        if (seite is null)
        {
            return;
        }
        if (seite.GetParent() is { } bisher)
        {
            bisher.RemoveChild(seite);    // eine behaltene Seite (Optionen) zieht in den neuen Rahmen um
        }
        Aktuell = _seiten.First(e => e.Value == seite).Key;
        _rahmen = new LernRahmen(_p, KopfBreit(Aktuell), seite, Aktuell, null, _beenden, KopfSchmal(Aktuell)) { Theme = alt.Theme };
        _rahmen.Oeffnen += Zeige;
        _rahmen.AufbauGewechselt += MehrNeu;
        if (eltern is not null)
        {
            eltern.RemoveChild(alt);
            eltern.AddChild(_rahmen);
            eltern.MoveChild(_rahmen, platz);
        }
        alt.QueueFree();
        if (seite is not OptionenSeite)
        {
            // die behaltenen Optionen bleiben an ihrer Stelle (Gezeigt klappte die Gruppen zu; ihre Sicht frischte SeitenNeu auf)
            Gezeigt(seite, gebaut, null);
        }
        Neugebaut?.Invoke(_rahmen);
    }
}
