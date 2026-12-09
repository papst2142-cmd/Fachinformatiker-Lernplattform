using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil.TafelModell;

/// <summary>
/// Phase 2 Teil P2-C: was die Tafel von der Spielsitzung braucht (in der App <c>SpielSitzung</c>), hier ueber den Spielkern des
/// Godot-Teils (<see cref="SpielAnbindung"/>). Dieselben Kern-Objekte (Verwaltung, StadtSpiel, Geschaefte), keine eigene Regel.
/// <para>Unterschiede zur App (Meldung GP-P2-C): kein Wechsel der Fachrichtung waehrend der Runde (die App folgt ihr vor dem
/// Start); einstellungen.json schreibt der Godot-Teil nicht (die App haelt ihre Werte im Speicher, ein zweiter Schreiber koennte
/// sie ueberschreiben): die einmaligen Fenster „Neu: Kleiderschrank“ und „Spielstand je Fachrichtung“ zeigt weiter die App.</para>
/// </summary>
public sealed class TafelSitzung
{
    private readonly SpielAnbindung _kern;
    private readonly JsonObject _werte;

    public TafelSitzung(SpielAnbindung kern, SpielGrundlage.Daten daten, string? datenordner = null)
    {
        _kern = kern;
        Daten = daten;
        // wie SpielSitzung der App (Sammelliste 88): die Themen des Lernteils einmal fuer alle Spielstaende
        SpielThemen.Standard ??= new SpielThemen(daten.Lernen);
        Geschaefte = daten.Geschaefte is null ? null : new Geschaefte(daten.Stadt.Inhalt, daten.Geschaefte);
        _werte = datenordner is null ? [] : new Einstellungen(datenordner).Laden();
    }

    public SpielGrundlage.Daten Daten { get; }

    /// <summary>Farbwelt wie die App (Zustand.Palette: eigene Farben der Darstellung, sonst die Farbwelt).</summary>
    public static Core.Design.Palette Farbwelt(JsonObject werte)
    {
        var (d, g, h) = (Einstellungen.Darstellung(werte), Einstellungen.Grundfarbe(werte), Einstellungen.Hintergrund(werte));
        return Core.Design.EigeneFarben.Gespeichert(werte[Core.Design.EigeneFarben.Schluessel]).TryGetValue(d, out var eigene)
            ? Core.Design.EigeneFarben.WertePalette(eigene, d, g, h)
            : Core.Design.Farbwelt.Berechne(d, g, h);
    }

    /// <summary>Faktor der Schriftstufe wie die App (Zustand.SchriftFaktor; Test vergleicht beide).</summary>
    public static double SchriftFaktor(string id) => id switch
    {
        "gross" => 1.15,
        "sehr_gross" => 1.3,
        "extra_gross" => 1.6,
        "riesig" => 2.0,
        _ => 1.0,
    };

    /// <summary>Farbwelt und Schrift der Optionen fuer die Tafel setzen (beim Oeffnen des Kerns).</summary>
    public void OptionenAnwenden()
    {
        Bau.Farben = Farbwelt(_werte);
        Schrift.Faktor = SchriftFaktor(Einstellungen.Schriftgroesse(_werte));
    }

    public Spielverwaltung Verwaltung => _kern.Verwaltung;

    /// <summary>Der Spielinhalt des gewaehlten Spielstands (wie <c>SpielSitzung.Inhalt</c>).</summary>
    public PyObjekt Inhalt => Verwaltung.SpielInhalt;

    public Spielstand Stand => Verwaltung.Stand;

    public Stadt Stadt => Daten.Stadt;

    public Lerninhalte? Lernen => Daten.Lernen;

    public Geschaefte? Geschaefte { get; }

    /// <summary>Das Spiel des Kerns (nur mit Figur; die Seiten, die es brauchen, gibt es ohne Figur nicht).</summary>
    public StadtSpiel Spiel => _kern.Spiel ?? throw new InvalidOperationException("Spielkern ohne Spiel (nur ansehen)");

    /// <summary>app.slot_chosen: in diesem Lauf des Godot-Teils schon einen Platz gewaehlt.</summary>
    public bool PlatzGewaehlt { get; set; }

    /// <summary>Waehrend der Runde wechselt die Fachrichtung nie (die App folgt ihr vor dem Start).</summary>
    public int FachrichtungWechsel => 0;

    public bool FachrichtungFolgen() => false;

    /// <summary>Hinweis „Lade das Paket“: kommt mit den Fachrichtungs-Paketen im Godot-Teil (Teil P2-A).</summary>
    public bool PaketHinweis => false;

    /// <summary>Fachrichtungs-Paket laden (null = im Godot-Teil noch nicht; kommt mit Teil P2-A).</summary>
    public Func<string, Task<string?>>? PaketLaden { get; set; }

    /// <summary>Suche fuer „Passend dazu lernen“ (im Godot-Teil ohne Weg in den Lernteil: null).</summary>
    public Core.Suche.Suchtext? Suche => null;

    /// <summary>Werte aus einstellungen.json (nur gelesen).</summary>
    public JsonObject Werte => _werte;

    /// <summary>Schreiben in einstellungen.json: im Godot-Teil nie (siehe oben), false = nicht geschrieben.</summary>
    public bool Aendere(Action<JsonObject> aenderung) => false;

    /// <summary>Der Spielstand braucht einen neu geoeffneten Kern (Figur angelegt, anderer Platz): der Godot-Teil oeffnet neu.</summary>
    public event Action? NeuOeffnen;

    /// <summary>Nach jeder Aenderung wie <c>SpielSitzung.Abgleichen</c>: gehoert das Spiel noch zum aktiven Durchgang, nur
    /// auffrischen, sonst den Kern neu oeffnen lassen. true = neu zu oeffnen.</summary>
    public bool Abgleichen()
    {
        var soll = Verwaltung.Ablauf is { } ablauf && ablauf.Stand.Profil is not null ? ablauf : null;
        if (soll is not null && _kern.Spiel is { } spiel && ReferenceEquals(spiel.Ablauf, soll))
        {
            spiel.Auffrischen();
            return false;
        }
        if (soll is null && _kern.Spiel is null)
        {
            return false;
        }
        NeuOeffnen?.Invoke();
        return true;
    }

    public PyObjekt Fachwissen() => Verwaltung.Ablauf?.Wissen() ?? [];

    public PyObjekt Themenwissen() => Verwaltung.Ablauf?.ThemenWissen() ?? [];

    public List<BestenZeile> Bestenliste()
    {
        _kern.Schlange.Leeren();
        return Spielstaende.BestenFuer(SpielDatenbank.Bestenzeilen(_kern.Schreiber.Lernstand), Verwaltung.Fachrichtung);
    }
}
