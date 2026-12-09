using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2 Welle 1 (Weisungen GP-57/GP-58, Kurzplan GP-44 Punkte A1 bis A3): der Spielkern im Godot-Teil. Dieselben Objekte wie
/// die bisherige Spielseite (<c>SpielSitzung</c> der App): <see cref="LernstandSchreiber"/> auf lernplattform.db des Datenordners,
/// <see cref="Spielverwaltung"/> der Fachrichtung aus den Optionen (Lernstand), <see cref="Spielschlange"/> (ein Schreiber,
/// feste Reihenfolge) und <see cref="StadtSpiel"/> fuer den aktiven Spielstand. Keine Regel wird neu gebaut: Gehen, Wege, Uhr,
/// Geld, Tueren und Quests rechnet der Kern, Spielereignisse schreibt weiter nur <c>Lernstand.cs</c>. Der Godot-Teil zeigt nur an.
/// <para>Nie zwei Schreiber: die App leert vor dem Start ihre Spielschlange und haelt waehrend der Runde die Vorgangssperre;
/// <see cref="Beenden"/> schreibt vor dem Ende alle Schritte. Ohne Godot und ohne Avalonia (Tests in Lernplattform.Tests).</para>
/// <para>Welle 1 spielt nur FISI in Stadt 1 mit angelegter Figur. Sonst <see cref="NurAnsehen"/> mit Grund (die Stadt laeuft
/// wie in Phase 1, nichts wird geschrieben): Figur anlegen (Frage 1 in GP-44), andere Fachrichtungen und Paket-Staedte (folgen).</para>
/// </summary>
public sealed class SpielAnbindung
{
    /// <summary>Grund "noch keine Figur" (Text der Zeile; die Oberflaeche dazu kommt nach Nicos Antwort auf GP-44 Frage 1).</summary>
    public const string GrundOhneFigur = "ohne Figur";

    /// <summary>Grund "andere Fachrichtung als FISI" (deren Paket-Inhalte liest der Godot-Teil in Welle 1 noch nicht).</summary>
    public const string GrundFachrichtung = "Fachrichtung";

    /// <summary>Grund "Figur in einer Paket-Stadt" (Paket-Staedte folgen).</summary>
    public const string GrundPaketStadt = "Paket-Stadt";

    private SpielAnbindung(LernstandSchreiber schreiber, Spielschlange schlange, Spielverwaltung verwaltung, StadtSpiel? spiel, string? grund)
    {
        Schreiber = schreiber;
        Schlange = schlange;
        Verwaltung = verwaltung;
        Spiel = spiel;
        NurAnsehen = grund;
    }

    public LernstandSchreiber Schreiber { get; }

    public Spielschlange Schlange { get; }

    public Spielverwaltung Verwaltung { get; }

    /// <summary>Das Spiel des aktiven Spielstands; null = <see cref="NurAnsehen"/>.</summary>
    public StadtSpiel? Spiel { get; }

    /// <summary>null = es wird gespielt; sonst der Grund, warum der Godot-Teil nur ansieht (nichts schreibt).</summary>
    public string? NurAnsehen { get; }

    /// <summary>Zahl der Schreibfehler der Schlange (je Fehler haelt das Spiel an wie in der App).</summary>
    public int Schreibfehler { get; private set; }

    /// <summary>
    /// Oeffnet den Spielstand im Datenordner <paramref name="datenordner"/> (lernplattform.db, einstellungen.json). Geraet wie im
    /// Spielprotokoll der App ("PC" oder "Handy"). <paramref name="festzeit"/> und <paramref name="jahreszeit"/> wie die App
    /// (<see cref="Festzeit.Heute"/>, <see cref="Jahreszeiten.Heute"/>; das Datum kommt im Godot-Teil aus der Uebergabe).
    /// <paramref name="sperre"/>: wie die Verwaltung die Vorgangssperre holt (Vorgabe ohne Warten wie in der App; Tests warten,
    /// weil andere Tests desselben Prozesses die Sperre kurz halten).
    /// </summary>
    public static SpielAnbindung Oeffnen(string datenordner, string geraet, SpielGrundlage.Daten g, Func<string?>? festzeit = null,
        Func<Jahreszeit>? jahreszeit = null, string? fehlerLog = null, Func<IDisposable?>? sperre = null)
    {
        var schreiber = new LernstandSchreiber(new Lernstand(Path.Combine(datenordner, Lernstand.DateiName)));
        var schlange = new Spielschlange();
        var einstellungen = new Einstellungen(datenordner);
        var wissen = new SpielWissen(schreiber.Lernstand.Pfad, g.Lernen, SpielDaten.Objekt(g.Stadt.Inhalt["balancing"]));
        void Einrichten(Spielablauf ablauf)
        {
            // wie SpielSitzung.Einrichten der App: Miete aus den Optionen dieses Geraets, Wissen aus dem Lernstand
            ablauf.MieteSchalter = () => Wohnung.MieteGewaehlt(einstellungen.Laden());
            ablauf.Wissen = wissen.Fachbereiche;
            ablauf.ThemenWissen = wissen.Themen;
            ablauf.LernProjekte = wissen.Projekte;
        }
        var fachrichtung = Core.Pruefung.Ausbildung.Aktuell(schreiber);
        var verwaltung = new Spielverwaltung(schreiber, geraet, g.Stadt.Inhalt, einrichten: Einrichten, schlange: schlange, fachrichtung: fachrichtung,
            sperre: sperre);
        string? grund = null;
        StadtSpiel? spiel = null;
        if (verwaltung.Fachrichtung != Spielstaende.Fisi)
        {
            grund = GrundFachrichtung;
        }
        else if (verwaltung.Ablauf is not { } ablauf || ablauf.Stand.Profil is null)
        {
            grund = GrundOhneFigur;
        }
        else if (Stadt.StadtVon(g.Stadt.OrtGlobal(ablauf.Stand)) is not null)
        {
            grund = GrundPaketStadt;
        }
        else
        {
            spiel = new StadtSpiel(g.Stadt, ablauf, g.Grafik, g.Innenraeume, g.Geschaefte, g.Feste, festzeit, jahreszeit, fehlerLog: fehlerLog);
        }
        var anbindung = new SpielAnbindung(schreiber, schlange, verwaltung, spiel, grund);
        schlange.Fehler += _ => anbindung.Schreibfehler++;
        return anbindung;
    }

    /// <summary>
    /// Ein Bild: gehaltene Gehrichtung (<paramref name="vor"/>, <paramref name="seit"/> je -1..1, wie Tasten und linker Stick der
    /// App) relativ zur Kameradrehung <paramref name="drehung"/> (Grad, wie die Kamera der Engine) frei gehen, danach den
    /// angetippten Weg weitergehen (wie <c>StadtFlaeche.SpielLageRechnen</c>). true = die Figur geht.
    /// </summary>
    public bool Takt(double sekunden, double vor, double seit, float drehung)
    {
        if (Spiel is not { } spiel)
        {
            return false;
        }
        var (rx, rz) = vor == 0 && seit == 0 ? (0d, 0d) : Steuerung.Richtung(vor, seit, drehung);
        var frei = spiel.FreiGehen(rx, rz, sekunden) | spiel.FreiUnterwegs;
        return spiel.Fortschreiten(sekunden) | frei;
    }

    /// <summary>Antippen eines Bodenpunkts: die Figur geht den Weg des Kerns dorthin (false = kein Weg).</summary>
    public bool Tippen(double x, double z) => Spiel?.GeheZu(x, z) ?? false;

    /// <summary>Vor dem Ende: offenen Halt schreiben und alle Spielschritte in die Datenbank (danach liest die App neu).</summary>
    public void Beenden()
    {
        Spiel?.FreiHalt();
        Schlange.Leeren();
    }
}
