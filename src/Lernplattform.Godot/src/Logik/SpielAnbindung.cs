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
/// <para>Gespielt wird jede Fachrichtung in Stadt 1 mit angelegter Figur (FIAE, FIDP, FIDV mit den Spielaufgaben ihres Pakets,
/// die die App angenommen hat, <see cref="Uebergabe.SpielPakete"/>). Sonst <see cref="NurAnsehen"/> mit Grund (die Stadt laeuft
/// wie in Phase 1, nichts wird geschrieben): ohne Figur, Paket der Fachrichtung nicht gleich lesbar, Figur in einer Paket-Stadt.</para>
/// </summary>
public sealed class SpielAnbindung
{
    /// <summary>Grund "noch keine Figur" (Text der Zeile; die Oberflaeche dazu kommt nach Nicos Antwort auf GP-44 Frage 1).</summary>
    public const string GrundOhneFigur = "ohne Figur";

    /// <summary>
    /// Grund "Spielaufgaben des Fachrichtungs-Pakets laden nicht" (FIAE, FIDP, FIDV): die App hat ein Paket mit Spielaufgaben
    /// angenommen, der Godot-Teil findet es aber nicht genauso vor (Datei fehlt, Aufbau falsch oder andere Zahl der Aufgaben).
    /// Ohne angenommenes Paket spielt die Fachrichtung wie in der App mit ihren gemeinsamen Aufgaben.
    /// </summary>
    public const string GrundFachrichtung = "Fachrichtungs-Paket";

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

    /// <summary>
    /// A 1.67.0 (Weisung GU-45b Punkt 1 = a): bei <see cref="GrundPaketStadt"/> die Stadt, in der die Figur ist (Kennung des Pakets;
    /// null = Stadt 1, die Figur kam aus einer Paket-Stadt zurueck). Das Godot-Spiel oeffnet dann mit deren Daten neu
    /// (<see cref="SpielGrundlage.PaketStadt"/>); fehlt das Paket hier, bleibt es beim Ansehen mit Grund.
    /// </summary>
    public string? StadtDerFigur { get; private init; }

    /// <summary>A 1.67.0 (GU-45b Punkt 1): die Daten der Stadt, in der gespielt wird (Stadt 1 oder die Paket-Stadt der Figur).</summary>
    public SpielGrundlage.Daten Daten { get; private init; } = null!;

    /// <summary>A 1.67.0: die Figur ist in einer Paket-Stadt, deren Paket hier fehlt (Kennung, Name); gespielt wird dann nicht.</summary>
    public (string Kennung, string Name)? Fehlt { get; private init; }

    /// <summary>Zahl der Schreibfehler der Schlange (je Fehler haelt das Spiel an wie in der App).</summary>
    public int Schreibfehler { get; private set; }

    /// <summary>
    /// Oeffnet den Spielstand im Datenordner <paramref name="datenordner"/> (lernplattform.db, einstellungen.json). Geraet wie im
    /// Spielprotokoll der App ("PC" oder "Handy"). <paramref name="festzeit"/> und <paramref name="jahreszeit"/> wie die App
    /// (<see cref="Festzeit.Heute"/>, <see cref="Jahreszeiten.Heute"/>; das Datum kommt im Godot-Teil aus der Uebergabe).
    /// <paramref name="sperre"/>: wie die Verwaltung die Vorgangssperre holt (Vorgabe ohne Warten wie in der App; Tests warten,
    /// weil andere Tests desselben Prozesses die Sperre kurz halten).
    /// <paramref name="vorbereitet"/> (Weisung GU-16): eine schon gebaute Szene (<see cref="SzeneFuerNeueFigur"/>); der Kern nimmt
    /// sie nur, wenn sie genau passt (Fest, Jahreszeit, Spieltag, Signatur, <c>StadtSpiel.Passend</c>), sonst baut er wie bisher.
    /// </summary>
    public static SpielAnbindung Oeffnen(string datenordner, string geraet, SpielGrundlage.Daten g, Func<string?>? festzeit = null,
        Func<Jahreszeit>? jahreszeit = null, string? fehlerLog = null, Func<IDisposable?>? sperre = null,
        IReadOnlyDictionary<string, SpielPaket>? pakete = null, StadtSzene? vorbereitet = null,
        Func<string?, SpielGrundlage.Daten?>? stadtVon = null)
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
        var abschnitte = new Abschnitte(datenordner, pakete, fehlerLog);
        var verwaltung = new Spielverwaltung(schreiber, geraet, g.Stadt.Inhalt, einrichten: Einrichten, schlange: schlange, fachrichtung: fachrichtung,
            sperre: sperre, abschnitt: abschnitte.Fuer);
        string? grund = null;
        string? paketKennung = null;
        StadtSpiel? spiel = null;
        var genutzt = g;
        (string Kennung, string Name)? fehlt = null;
        if (abschnitte.Fehlt(verwaltung.Fachrichtung))
        {
            grund = GrundFachrichtung;
        }
        else if (verwaltung.Ablauf is not { } ablauf || ablauf.Stand.Profil is null)
        {
            grund = GrundOhneFigur;
        }
        else if (Stadt.StadtVon(g.Stadt.OrtGlobal(ablauf.Stand)) is var stadtDerFigur && stadtDerFigur != g.Stadt.Kennung && stadtVon is null)
        {
            // A 1.67.0 (GU-45b Punkt 1): die Figur ist in einer anderen Stadt als g, ohne Weg zu deren Daten (Proben, Tests): ansehen
            grund = GrundPaketStadt;
            paketKennung = stadtDerFigur;
        }
        else
        {
            // A 1.67.0 (GU-45b Punkt 1 = a, wie SpielSitzung.Neu der App): die Stadt, in der die Figur ist; fehlt ihr Paket hier oder
            // laedt es nicht, Stadt 1 mit dem Hinweis "Paket fehlt" und ohne Spielschritt (Sperre), bis das Paket geladen ist
            var andere = Stadt.StadtVon(g.Stadt.OrtGlobal(ablauf.Stand));
            if (andere != g.Stadt.Kennung)
            {
                paketKennung = andere;
                if (stadtVon!(andere) is { } d)
                {
                    genutzt = d;
                }
                else if (andere is not null)
                {
                    fehlt = (andere, Stadt.StadtName(ablauf.Stand, andere));
                    var name = fehlt.Value.Name;
                    ablauf.Sperre = () => Core.Texte.ZugTexte.Format(Core.Texte.ZugTexte.KeinSchritt, name);
                }
            }
            spiel = new StadtSpiel(genutzt.Stadt, ablauf, genutzt.Grafik, genutzt.Innenraeume, genutzt.Geschaefte, genutzt.Feste, festzeit, jahreszeit,
                fehlerLog: fehlerLog, vorbereitet: ReferenceEquals(genutzt, g) ? vorbereitet : null);
            if (fehlt is { } f)
            {
                spiel.PaketFehlt(f.Kennung, f.Name);
            }
        }
        var anbindung = new SpielAnbindung(schreiber, schlange, verwaltung, spiel, grund) { StadtDerFigur = paketKennung, Daten = genutzt, Fehlt = fehlt };
        schlange.Fehler += _ => anbindung.Schreibfehler++;
        return anbindung;
    }

    /// <summary>
    /// Weisung GU-16 (Figur anlegen ohne Doppelarbeit): die Szene, die der Kern nach dem Anlegen einer neuen Figur baut
    /// (<c>StadtSzene.Bauen</c> mit einem neuen Spielstand, Fest und Jahreszeit von jetzt). Der Godot-Teil baut sie beim Start im
    /// Hintergrund, wenn noch keine Figur da ist (das Startbild wartet darauf, die Zeit steht in "Start bis erste Tafel"), und
    /// gibt sie nach dem Anlegen an <see cref="Oeffnen"/>; passt sie nicht genau, baut der Kern selbst wie bisher.
    /// </summary>
    public static StadtSzene SzeneFuerNeueFigur(SpielGrundlage.Daten g, Func<string?>? festzeit = null, Func<Jahreszeit>? jahreszeit = null) =>
        StadtSzene.Bauen(g.Stadt, StadtOrte.NeuerStand(g.Stadt), g.Grafik, festzeit?.Invoke(), g.Feste, jahreszeit?.Invoke() ?? Jahreszeit.Sommer);

    /// <summary>
    /// Ein Bild: gehaltene Gehrichtung (<paramref name="vor"/>, <paramref name="seit"/> je -1..1, wie Tasten und linker Stick der
    /// App) relativ zur Kameradrehung <paramref name="drehung"/> (Grad, wie die Kamera der Engine) frei gehen, danach den
    /// angetippten Weg weitergehen (wie <c>StadtFlaeche.SpielLageRechnen</c>). true = die Figur geht.
    /// </summary>
    /// <para><paramref name="blick"/>: Blickrichtung in der Ich-Sicht (Wunsch P2-B, wie <c>StadtFlaeche.FreiTakt</c>: der Koerper
    /// bleibt im Blick, auch beim Rueckwaerts- und Seitwaertsgehen), sonst null.</para>
    public bool Takt(double sekunden, double vor, double seit, float drehung, float? blick = null)
    {
        if (Spiel is not { } spiel)
        {
            return false;
        }
        var (rx, rz) = vor == 0 && seit == 0 ? (0d, 0d) : Steuerung.Richtung(vor, seit, drehung);
        var frei = spiel.FreiGehen(rx, rz, sekunden, blick) | spiel.FreiUnterwegs;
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

    /// <summary>
    /// Phase 2 (P2-A): die Spielaufgaben der Fachrichtungs-Pakete wie in der App (<c>Zustand.SpielAbschnitt</c>): je Fachrichtung
    /// die Datei spiel.json des von der App angenommenen Paket-Stands aus der Paket-Ablage, gelesen mit demselben Leser
    /// (<see cref="FachrichtungsSpiel.Lesen"/>), einmal je Fachrichtung. Stimmt etwas nicht (Datei fehlt, Aufbau, andere Zahl),
    /// ist die Fachrichtung "fehlt" (nur ansehen), nie still mit anderen Aufgaben.
    /// </summary>
    private sealed class Abschnitte(string datenordner, IReadOnlyDictionary<string, SpielPaket>? pakete, string? fehlerLog)
    {
        private readonly Dictionary<string, FachrichtungsSpiel.Abschnitt?> _gelesen = new(StringComparer.Ordinal);
        private readonly HashSet<string> _fehlt = new(StringComparer.Ordinal);

        /// <summary>Die Datei spiel.json des Pakets der Fachrichtung <paramref name="fr"/> im Stand <paramref name="stand"/>.</summary>
        public static string Datei(string datenordner, string fr, long stand) => Path.Combine(new Core.Pakete.PaketAblage(datenordner).Ordner,
            Core.Pakete.FachrichtungsPaket.Praefix + fr, stand.ToString(System.Globalization.CultureInfo.InvariantCulture), FachrichtungsSpiel.Datei);

        public FachrichtungsSpiel.Abschnitt? Fuer(string fr)
        {
            if (_gelesen.TryGetValue(fr, out var fertig))
            {
                return fertig;
            }
            FachrichtungsSpiel.Abschnitt? abschnitt = null;
            if (fr != Spielstaende.Fisi && pakete is not null && pakete.TryGetValue(fr, out var paket))
            {
                var datei = Datei(datenordner, fr, paket.Stand);
                string? fehler;
                try
                {
                    var (wert, gruende) = FachrichtungsSpiel.Lesen(File.ReadAllBytes(datei), fr);
                    fehler = wert is null ? string.Join("; ", gruende)
                        : wert.Aufgaben.Count != paket.Aufgaben ? $"{wert.Aufgaben.Count} statt {paket.Aufgaben} Aufgaben" : null;
                    abschnitt = fehler is null ? wert : null;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    fehler = e.GetType().Name;
                }
                if (fehler is not null)
                {
                    _fehlt.Add(fr);
                    if (fehlerLog is not null)
                    {
                        Core.Diagnose.Fehlerprotokoll.Schreiben("Godot-Spiel: Spielaufgaben " + fr + " Stand " + paket.Stand + " laden nicht: " + fehler, fehlerLog);
                    }
                }
            }
            _gelesen[fr] = abschnitt;
            return abschnitt;
        }

        /// <summary>true = die App hat Spielaufgaben dieser Fachrichtung angenommen, der Godot-Teil kann sie nicht genauso lesen.</summary>
        public bool Fehlt(string fr)
        {
            Fuer(fr);
            return _fehlt.Contains(fr);
        }
    }
}
