using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Texte;
using static Lernplattform.GodotTeil.TafelModell.Bau;

namespace Lernplattform.GodotTeil.TafelModell;

/// <summary>
/// Phase 2 Teil P2-C (Weisung GP-59 Antwort 4b, 1b): die Tafel des alten Spiels (<c>SpielTafel</c> der App) ohne Oberflaeche.
/// Gleicher Ablauf wie dort (render() in Python): ohne gewaehlten Platz die Platzwahl, ohne Figur „Figur anlegen“, sonst ist die
/// Tafel zu und die Stadt zu sehen; darueber legen sich Seiten (Uebersicht, Ticket, Firma, Reise, Laden), „Zurück“ nimmt die
/// oberste weg. Jede Seite baut sich bei jeder Aenderung neu. Geschrieben wird nur ueber den Spielablauf des Kerns
/// (Spielverwaltung, Vorgangssperre). Die Seiten sind Zeile fuer Zeile die der App (Tafel*.cs), gezeichnet wird im Godot-Teil.
/// </summary>
public sealed partial class Tafel
{
    /// <summary>Hoechstbreite der Spalte (wie die App).</summary>
    public const double Breite = 720;

    /// <summary>Ueberschrift des Gelds in der Kopfzeile (Sammelliste 381).</summary>
    public const string GeldTitel = "KONTOSTAND";

    private readonly TafelSitzung _s;
    private readonly Action _verlassen;
    private readonly List<Seite> _stapel = [];
    private readonly PyObjekt _entwurf = [];
    private bool _waehlen;

    /// <summary>Wege in den Lernteil (Karteikarten, Suchtreffer): im Godot-Teil beendet der Weg die Runde, die App oeffnet ihn
    /// danach (Haupt.LernWege, GP-P2); null = ohne Weg (Tests).</summary>
    private readonly SpielWege? _wege;

    /// <summary>CATEGORY_COLOR (ListenTeil.Farben der App): Farbe je Fachbereich.</summary>
    internal static readonly IReadOnlyDictionary<string, string> FachbereichFarben = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [Core.Inhalte.Fachbereiche.Netzwerk] = "Pinsel.cyan",
        [Core.Inhalte.Fachbereiche.Sicherheit] = "Pinsel.pink",
        [Core.Inhalte.Fachbereiche.Systeme] = "Pinsel.purple",
        [Core.Inhalte.Fachbereiche.Wirtschaft] = "Pinsel.green",
        [Core.Inhalte.Fachbereiche.Datenbanken] = "Pinsel.orange",
    };

    /// <summary>Nach einer Aufgabe (App: AbgleichDienst.NachDemLernen). Der Godot-Teil schreibt beim Ende alles; die App liest
    /// danach neu (Abgleich vormerken: Wunsch an GP-P2).</summary>
    private void LernSchritt() => Gelernt = true;

    /// <summary>In dieser Runde wurde eine Aufgabe geloest (die App kann danach den Abgleich vormerken).</summary>
    public bool Gelernt { get; private set; }

    /// <summary>Spaeter auf dem Faden der Oberflaeche (Godot: await kehrt auf den Hauptfaden zurueck).</summary>
    private static async Task SpaeterAsync(Action aktion, int ms)
    {
        await Task.Delay(ms);
        aktion();
    }

    private sealed record Seite(string Krumen, Func<IEnumerable<Control?>> Bauen, bool MitGeld = false);

    public Tafel(TafelSitzung sitzung, Action verlassen, SpielWege? wege = null)
    {
        _s = sitzung;
        _verlassen = verlassen;
        _wege = wege;
    }

    private PyObjekt I => _s.Inhalt;

    private Spielstand Stand => _s.Stand;

    // -- was der Godot-Teil zeichnet ----------------------------------------------------------------------------------------

    /// <summary>Ist die Tafel zu sehen (Platzwahl, Figur oder eine Seite)?</summary>
    public bool Offen { get; private set; }

    /// <summary>Krumen oben links ("PRAXIS · SPIEL").</summary>
    public string KrumenText { get; private set; } = "";

    /// <summary>Geld fest in der Kopfzeile (Laeden): (Text, Farbe), sonst null.</summary>
    public (string Text, string Farbe)? Geld { get; private set; }

    /// <summary>Die Teile der obersten Seite (in dieser Reihenfolge untereinander, Abstand 14).</summary>
    public IReadOnlyList<Control> Teile { get; private set; } = [];

    /// <summary>Zahl der Seiten ueber der Grundansicht.</summary>
    public int Tiefe => _stapel.Count;

    /// <summary>Zaehlt jedes Neuzeichnen (der Godot-Teil baut bei jeder neuen Nummer neu).</summary>
    public int Fassung { get; private set; }

    /// <summary>true = beim naechsten Zeichnen nach oben rollen (neue Seite), sonst die Stelle behalten.</summary>
    public bool NachOben { get; set; }

    /// <summary>Im Godot-Teil keine einmaligen Fenster (siehe <see cref="TafelSitzung"/>).</summary>
    public bool OhneFenster { get; set; } = true;

    /// <summary>Geld als Zeile im Bildlauf statt in der Kopfzeile (Layoutpruefung der App; im Godot-Teil vom Zeichnen gesetzt).</summary>
    public bool GeldImBildlauf { get; set; }

    /// <summary>Wird gerufen, wenn sich der Spielstand geaendert hat (Stadt auffrischen).</summary>
    public event Action? Geaendert;

    /// <summary>Nach jedem Neuzeichnen.</summary>
    public event Action? Gezeichnet;

    // -- Aufbau ----------------------------------------------------------------------------------------------------------

    /// <summary>render(): Grundansicht bestimmen und die oberste Seite neu bauen.</summary>
    public void Zeichnen()
    {
        string krumen;
        IEnumerable<Control?> teile;
        _schalter = null;
        if (_stapel.Count > 0)
        {
            krumen = _stapel[^1].Krumen;
            teile = _stapel[^1].Bauen();
        }
        else if (_waehlen || !_s.PlatzGewaehlt)
        {
            krumen = Krumen("PRAXIS", "SPIEL");
            teile = Platzwahl();
        }
        else if (Stand.Profil is null || Py.Hat(_entwurf, "edit"))
        {
            krumen = Krumen("PRAXIS", "SPIEL");
            teile = FigurBearbeiten(Stand);
        }
        else
        {
            Offen = false;
            Teile = [];
            Fassung++;
            Gezeichnet?.Invoke();
            return;
        }
        KrumenText = krumen;
        var mitGeld = _stapel.Count > 0 && _stapel[^1].MitGeld;
        Geld = mitGeld && !GeldImBildlauf ? (Euro(Stand.Geld), Stand.Geld >= 0 ? "text" : "red") : null;
        var liste = new List<Control>();
        if (mitGeld && GeldImBildlauf)
        {
            liste.Add(T(PyFormat.Prozent("Kontostand: %s", Euro(Stand.Geld)), 14, "text", true));
        }
        liste.AddRange(teile.OfType<Control>());
        Teile = liste;
        Offen = true;
        Fassung++;
        Gezeichnet?.Invoke();
    }

    private static string Krumen(params string[] teile) => string.Join(" · ", teile);

    /// <summary>app.push: neue Seite oben auf den Stapel.</summary>
    private void Oeffnen(string krumen, Func<IEnumerable<Control?>> bauen, bool mitGeld = false)
    {
        _stapel.Add(new Seite(krumen, bauen, mitGeld));
        NachOben = true;
        Zeichnen();
    }

    /// <summary>Oberste Seite neu bauen (gleiche Seite, neuer Stand, gleiche Stelle im Bildlauf).</summary>
    private void Neu() => Zeichnen();

    /// <summary>Alle Seiten schliessen (zur Stadt bzw. zur Grundansicht).</summary>
    public void AllesSchliessen()
    {
        _stapel.Clear();
        Zeichnen();
    }

    /// <summary>Zurueck-Taste: oberste Seite weg; true, wenn die Tafel etwas geschlossen hat.</summary>
    public bool Zurueck()
    {
        if (_stapel.Count > 0)
        {
            _stapel.RemoveAt(_stapel.Count - 1);
            Auffrischen();
            return true;
        }
        if (Py.Hat(_entwurf, "edit") && Stand.Profil is not null)
        {
            FigurAbbrechen();
            return true;
        }
        if (_waehlen && _s.PlatzGewaehlt)
        {
            _waehlen = false;
            Zeichnen();
            return true;
        }
        if (Offen)
        {
            _verlassen();
            return true;
        }
        return false;
    }

    // -- Schreiben -------------------------------------------------------------------------------------------------------

    /// <summary>Eine Aktion des Spiels ausfuehren wie in Python (ValueError -> Hinweis); null = nicht ausgefuehrt.</summary>
    private PyObjekt? Tun(Func<Spielablauf, PyObjekt> aktion, string farbe = "yellow")
    {
        try
        {
            return aktion(_s.Verwaltung.ZumSchreiben());
        }
        catch (SpielBelegtAusnahme)
        {
            Hinweisen(AbgleichTexte.Belegt, "red");
        }
        catch (SpielFehler e)
        {
            Hinweisen(e.Message, farbe);
        }
        return null;
    }

    /// <summary>Wie <see cref="Tun"/> fuer die Platzverwaltung.</summary>
    private bool Verwalten(Action aktion, string farbe = "red")
    {
        try
        {
            aktion();
            return true;
        }
        catch (SpielBelegtAusnahme)
        {
            Hinweisen(AbgleichTexte.Belegt, "red");
        }
        catch (SpielFehler e)
        {
            Hinweisen(e.Message, farbe);
        }
        return false;
    }

    /// <summary>notify_progress: neue Abzeichen kurz danach zeigen (den Abgleich merkt sich die App nach der Runde vor).</summary>
    private void Fortschritt()
    {
        Auffrischen();
        Freischaltungen();
    }

    /// <summary>Stadt und Tafel nach einer Aenderung neu zeigen.</summary>
    private void Auffrischen()
    {
        if (_s.Abgleichen())
        {
            return;
        }
        Geaendert?.Invoke();
        Neu();
    }

    /// <summary>on_show: Spielstand neu lesen, Wissen-Abzeichen pruefen, neue Abzeichen zeigen.</summary>
    public void Gezeigt()
    {
        try
        {
            _s.Verwaltung.Neuladen();
            _s.Verwaltung.Ablauf?.WissenPruefen();
        }
        catch (SpielBelegtAusnahme)
        {
            // Lesen ohne Sperre geht weiter; das naechste Zeigen holt es nach
        }
        catch (SpielFehler e)
        {
            Hinweisen(e.Message, "red");
        }
        Zeichnen();
        Freischaltungen();
    }

    // -- Abzeichen (show_unlocks) ---------------------------------------------------------------------------------------

    private readonly List<PyObjekt> _momente = [];
    private bool _momentOffen;

    /// <summary>show_unlocks: grosse Stufen als Meilenstein, kleinere als kurzer Hinweis unten.</summary>
    public void Freischaltungen()
    {
        if (_s.Verwaltung.Ablauf is not { } ablauf || ablauf.Freigeschaltet.Count == 0)
        {
            return;
        }
        var alle = ablauf.FreischaltungenAbholen();
        var momente = alle.Where(i => Py.Wahr(i["moment"])).ToList();
        var andere = alle.Where(i => !Py.Wahr(i["moment"])).ToList();
        if (andere.Count > 0)
        {
            Hinweisen(string.Join("  ·  ", andere.Take(3).Select(i => Py.Str(i["hinweis"])))
                + (andere.Count > 3 ? PyFormat.Prozent("  ·  +%d", andere.Count - 3) : ""), "yellow");
        }
        if (momente.Count > 0)
        {
            _momente.AddRange(momente);
            if (!_momentOffen)
            {
                _ = MomentZeigenAsync();
            }
        }
    }

    /// <summary>_show_moment: Meilenstein-Momente nacheinander ("Nächster (2/3)", "Weiter", "Zu den Erfolgen").</summary>
    private async Task MomentZeigenAsync()
    {
        _momentOffen = true;
        try
        {
            for (var stelle = 0; stelle < _momente.Count; stelle++)
            {
                var info = _momente[stelle];
                var mehr = stelle + 1 < _momente.Count;
                var weiter = mehr ? PyFormat.Prozent("Nächster (%d/%d)", stelle + 2, _momente.Count) : "Weiter";
                var wahl = await Dialog.Zeigen("", MomentKarte(info), weiter, "Zu den Erfolgen");
                if (wahl == 1)
                {
                    ReiseOeffnen("erfolge");
                    break;
                }
                if (wahl != 0)
                {
                    break;
                }
            }
        }
        finally
        {
            _momente.Clear();
            _momentOffen = false;
        }
    }

    /// <summary>moment_card: Orden, Stufe, Name und Satz.</summary>
    internal static Control MomentKarte(PyObjekt info)
    {
        var stufe = info["tier"] as string;
        static Control Mitte(Control c)
        {
            c.HorizontalAlignment = HorizontalAlignment.Center;
            if (c is TextBlock t)
            {
                t.TextAlignment = TextAlignment.Center;
            }
            return c;
        }
        var zeilen = new List<Control?>
        {
            Mitte(Abzeichen(info["bild"] as string, info["farbe"] as string, stufe, 84)),
            Mitte(T("MEILENSTEIN · " + Beschriftungen.Gross(Py.Str(info["tier_name"])), 11,
                SpielBilder.StufenSchrift(Farben, stufe), true)),
            Mitte(T(Py.Str(info["name"]), 22, "text", true)),
            Mitte(T(Py.Str(info["text"]), 14, "text_dim")),
        };
        if (Py.Wahr(info["erstes_mal"]))
        {
            zeilen.Add(Mitte(T("Zum ersten Mal erreicht!", 14, "accent", true)));
        }
        if (Py.Wahr(info["bestwert"]))
        {
            zeilen.Add(Mitte(T(Py.Str(info["bestwert"]), 14, "green", true)));
        }
        var stapel = Stapel(6, zeilen);
        stapel.MaxWidth = 330;
        return stapel;
    }

    /// <summary>badge_image: rundes Abzeichen (gesperrt mit Schloss, wenn stufe null ist).</summary>
    internal static Formen Abzeichen(string? bild, string? farbe, string? stufe, double groesse = 56) =>
        new(SpielBilder.Abzeichen(Farben, bild, farbe, stufe), SpielBilder.AbzeichenGroesse, SpielBilder.AbzeichenGroesse, groesse, groesse);

    // -- Kopf der Spielseiten --------------------------------------------------------------------------------------------

    /// <summary>slot_bar: kleine Platzanzeige mit "Platz wechseln".</summary>
    private Control? PlatzLeiste(Action? wechseln = null, bool untereinander = false)
    {
        var text = _s.Verwaltung.AktivAnzeige();
        if (text.Length == 0)
        {
            return null;
        }
        var knopf = Knopf("Platz wechseln", wechseln ?? PlatzWechseln, "ghost", 30);
        if (untereinander)
        {
            knopf.HorizontalAlignment = HorizontalAlignment.Left;
            return Stapel(6, [T(text, 12, "muted"), knopf]);
        }
        return Zeile(T(text, 12, "muted"), knopf, 6);
    }

    /// <summary>open_picker</summary>
    private void PlatzWechseln()
    {
        _stapel.Clear();
        _waehlen = true;
        Zeichnen();
    }
}
