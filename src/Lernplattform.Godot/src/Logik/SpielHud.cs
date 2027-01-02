using System.Globalization;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2 Teil P2-C2 (Weisung GP-59, Uebergabe GP_P2-C2): was im alten Spiel ueber der Stadt liegt, ausser der Tafel, ohne
/// Oberflaeche. Vorbild ist die Spielseite der App (<c>SpielSeite.cs</c>, <c>SpielSeite.Handlung.cs</c>,
/// <c>SpielSeite.HinweisOben.cs</c>, <c>SpielSeite.Questlog.cs</c>): Kopfzeile oben (Tag und Uhr des Kerns, mit der Option
/// „Leistungsanzeige“ eine zweite Zeile), Hinweiszeile oben (<see cref="HinweisOben"/>: 6 s ganz, dann blass der Titel, Taste H oder
/// Tippen zeigt den ganzen Text), Ort-Handlungen (Taste F mit Anzeige „F: …“ am PC, runder Knopf ueber dem linken Stick am Handy;
/// gehalten die Auswahl aller Handlungen) und das Spiel-Handy (Symbol mit der Zahl der offenen Auftraege, Reiter wie die App).
/// Alles nur Anzeige: Handlungen fuehrt der Kern aus (<see cref="StadtSpiel.Handeln"/>), die Zahlen rechnet der Kern
/// (<see cref="Questlog"/>), alle Texte stammen aus den Texten der App. Lagen in Punkten (der Godot-Teil rechnet in Bildpunkte um).
/// Ohne Godot und ohne Avalonia (Tests <c>GodotP2Hud*Tests</c>).
/// </summary>
public sealed class SpielHud
{
    /// <summary>Breite der Zeile neben der Uhr, ab der der Hinweis daneben steht (sonst darunter), wie die App.</summary>
    public const double ObenDanebenAb = 240;

    /// <summary>Groesse des X „Spiel verlassen“ oben rechts (Punkte) und sein Abstand links, wie die App.</summary>
    public const double XGroesse = 40;

    /// <summary>Schrift des Tastenschilds unter den Haltungs-Knoepfen am PC: fest 12 Punkte wie die App (waechst nicht mit der Schriftstufe).</summary>
    public const double TastenSchildSchrift = 12;

    public const double XAbstand = 8;

    /// <summary>Rand der Seite (Punkte) fuer Kopfzeile und X, wie <c>SpielSeite.Rand</c>.</summary>
    public const double Rand = 12;

    /// <summary>Was die Optionen der App fuer diese Anzeige sagen (gelesen aus einstellungen.json des Datenordners).</summary>
    public sealed record Optionen(Tastenbelegung Tasten, bool AntippenAn, bool Leistung)
    {
        /// <summary>Vorgaben wie die App ohne gespeicherte Werte.</summary>
        public static Optionen Vorgabe { get; } = new(new Tastenbelegung(), true, false);

        /// <summary>Wie die App beim Start (App.axaml.cs): Tastenbelegung, „Antippen zum Gehen“, Leistungsanzeige.</summary>
        public static Optionen Lesen(JsonObject werte) =>
            new(Tastenbelegung.Lesen(werte), Gehbedienung.Lesen(werte), Leistungsanzeige.Lesen(werte));

        /// <summary>Aus dem Datenordner (einstellungen.json); ohne Ordner die Vorgaben.</summary>
        public static Optionen AusOrdner(string? datenordner) =>
            datenordner is null ? Vorgabe : Lesen(new Einstellungen(datenordner).Laden());
    }

    private readonly Optionen _o;
    private readonly HinweisOben _hinweis = new();

    /// <param name="optionen">Optionen der App.</param>
    /// <param name="daumen">Handy und Tablet (runde Knoepfe am Daumen) statt PC (Anzeige „F: …“), wie <c>DaumenKnoepfeAn</c>.</param>
    public SpielHud(Optionen optionen, bool daumen)
    {
        _o = optionen;
        Daumen = daumen;
    }

    /// <summary>Handy und Tablet: runde Knoepfe am Daumen; sonst PC.</summary>
    public bool Daumen { get; }

    /// <summary>
    /// EE-W62h 10 (Hinweise nur fuer die echte Eingabe): zuletzt wurde am PC mit dem Controller gespielt. Dann zeigen Tastenschilder und
    /// die Anzeige „F: …“ den Controller-Knopf der <see cref="Controllerbelegung"/> statt der Taste; Tastatur oder Maus schalten zurueck.
    /// Setzt nur <c>Haupt</c> (<c>HudEingabeArt</c>) aus dem echten Ereignis; die Belegung selbst bleibt unveraendert.
    /// </summary>
    public bool Controller { get; set; }

    /// <summary>Schild einer Aufgabe am PC: Controller-Knopf (bei <see cref="Controller"/>) oder Taste; null = nichts belegt.</summary>
    public string? Schild(string aufgabe)
    {
        if (Controller && Controllerbelegung.Aufgaben.Any(a => a.Id == aufgabe))
        {
            var knopf = Controllerbelegung.Aktuell.Knopf(aufgabe);
            return knopf.Length > 0 ? knopf : null;
        }
        return _o.Tasten.Tasten(aufgabe).Count > 0 ? _o.Tasten.AnzeigeFuer(aufgabe) : null;
    }

    // ---------- eigene Anordnung der Knoepfe (Luecke L4 Teil 1, Umstieg Godot) ----------

    /// <summary>
    /// Luecke L4 (Umstieg Godot): die in den Optionen „Knöpfe anordnen“ gespeicherte Anordnung (Lage und Groesse je Knopf, ausgeblendete
    /// Knoepfe, Sammelliste 450/481) gilt auch im Godot-Spiel, genau wie <c>SpielSeite.EigeneLagen</c> der App: nur Handy und Tablet,
    /// <see cref="KnopfAnordnung.Wirksam"/> fuer den freien Bereich und den sicheren Rand des Geraets; null = Standard. Passt die
    /// gemerkte Anordnung hier nicht, gilt der Standard und <see cref="PasstNicht"/> ist einmal true.
    /// </summary>
    public Dictionary<KnopfAnordnung.Knopf, KnopfAnordnung.Platz>? Eigene(Sticks.Bereich grund, (double L, double O, double R, double U) sicher = default)
    {
        if (!Daumen || KnopfAnordnung.Gespeichert is not { Count: > 0 } g || grund.Breite <= 1 || grund.Hoehe <= 1)
        {
            return null;
        }
        if (_eigeneCache is { } c && c.B == grund && c.S == sicher && ReferenceEquals(c.G, g))
        {
            return c.A;
        }
        var a = KnopfAnordnung.Wirksam(grund, sicher, out var passtNicht);
        _eigeneCache = (grund, sicher, g, a);
        PasstNicht |= passtNicht;
        return a;
    }

    private (Sticks.Bereich B, (double L, double O, double R, double U) S, object G, Dictionary<KnopfAnordnung.Knopf, KnopfAnordnung.Platz>? A)? _eigeneCache;

    /// <summary>Die gemerkte Anordnung passte in dieser Sitzung einmal nicht (dann gilt der Standard, wie die App).</summary>
    public bool PasstNicht { get; private set; }

    /// <summary>Ist der Knopf am Handy ausgeblendet (Optionen „Knöpfe anordnen“, Sammelliste 481)? Am PC nie.</summary>
    public bool Aus(KnopfAnordnung.Knopf k) => Daumen && KnopfAnordnung.Ausgeblendet.Contains(k);

    public Optionen Werte => _o;

    // ---------- Kopfzeile ----------

    /// <summary>
    /// Zeilen der Kopfzeile oben links wie die App: zuerst Tag und Uhr des Kerns (fett), mit der Option „Leistungsanzeige“ darunter
    /// Bilder/s, Dreiecke und Aufrufe (klein, blass). <paramref name="leistung"/> = gemessene Werte (null = noch keine Sekunde).
    /// </summary>
    public IReadOnlyList<string> Kopf(StadtSpiel spiel, (int BilderJeSekunde, long Dreiecke, int Aufrufe)? leistung = null,
        string? grafik = null)
    {
        var zeilen = new List<string> { spiel.Kopfzeile };
        // Weisung GP-60 Fund C2 (Vergleich mit der App): die App zeigt mit 3D immer die Probezeile „37 Bilder/s · OpenGL 4.0 ·
        // llvmpipe“ (SpielSeite.Beschriften) unter Tag und Uhr; hier dieselbe Zeile mit der Grafik des Godot-Teils
        if (leistung is { } b && !string.IsNullOrEmpty(grafik))
        {
            zeilen.Add(Probezeile(b.BilderJeSekunde, grafik));
        }
        if (_o.Leistung && leistung is { } l)
        {
            zeilen.Add(Leistungsanzeige.Zeile(l.BilderJeSekunde, l.Dreiecke, l.Aufrufe));
        }
        return zeilen;
    }

    /// <summary>Probezeile wie die App: „&lt;n&gt; Bilder/s · &lt;Grafik&gt;“.</summary>
    public static string Probezeile(int bilderJeSekunde, string grafik) =>
        string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.Bilder, bilderJeSekunde) + " · " + grafik;

    /// <summary>
    /// Kurzname der Grafik wie <c>StadtFlaeche.GlKurz</c> der App („OpenGL 4.0 · llvmpipe“): Schnittstelle mit Version, dann der
    /// Grafikchip ohne den Teil in Klammern. <paramref name="treiber"/> = Godots Treibername (vulkan, opengl3, opengl3_es, d3d12,
    /// metal), <paramref name="version"/> = Version der Schnittstelle („1.3.255“), <paramref name="chip"/> = Name des Grafikchips.
    /// </summary>
    public static string GrafikKurz(string treiber, string version, string chip)
    {
        var name = treiber switch
        {
            "vulkan" => "Vulkan",
            "opengl3" => "OpenGL",
            "opengl3_es" or "opengl3_angle" => "OpenGL ES",
            "d3d12" => "Direct3D 12",
            "metal" => "Metal",
            _ => treiber,
        };
        // nur Haupt- und Nebennummer vorn („4.5 (Core Profile) Mesa 25.0“ -> 4.5), wie GlKurz der App
        var nummer = System.Text.RegularExpressions.Regex.Match(version, @"^\s*(\d+)\.(\d+)");
        var kurz = nummer.Success && treiber != "d3d12" ? name + " " + nummer.Groups[1].Value + "." + nummer.Groups[2].Value : name;
        var klammer = chip.IndexOf(" (", StringComparison.Ordinal);
        var c = (klammer > 0 ? chip[..klammer] : chip).Trim();
        return c.Length > 0 ? kurz + " · " + c : kurz;
    }

    // ---------- Hinweiszeile oben ----------

    /// <summary>Was die Hinweiszeile zeigt (Stufe Aus = nichts).</summary>
    public sealed record HinweisBild(HinweisOben.Stufe Stufe, string Fett, string Rest, string TitelGanz, string TextGanz, double Deckkraft,
        string Symbol, string Vorlesen);

    /// <summary>Der Tafeltext, wie er oben steht (mit „Antippen zum Gehen“ aus verspricht er kein Antippen, wie die App).</summary>
    public string Tafelzeile(StadtSpiel spiel) => SpielProbeTexte.Tafelzeile(spiel.Zeile, _o.AntippenAn);

    /// <summary>Je Bild: neuen Text uebernehmen, Zeit (6 s) und Weitergehen pruefen. true = ein neuer Text kam (vorlesen).</summary>
    public bool HinweisTakt(StadtSpiel spiel, TimeSpan jetzt) => _hinweis.Takt(Tafelzeile(spiel), jetzt, spiel.FigurX, spiel.FigurZ);

    /// <summary>Tippen, Klick, Taste H: ganzen Text zeigen oder schliessen. false = kein Text.</summary>
    public bool HinweisTippen(StadtSpiel spiel) => _hinweis.Tippen(spiel.FigurX, spiel.FigurZ);

    /// <summary>Der ganze Text des Hinweises (leer = keiner).</summary>
    public string HinweisText => _hinweis.Text;

    /// <summary>Stufe des Hinweises jetzt (A 1.58.1: fuer <see cref="HudStand"/>, ohne neue Objekte).</summary>
    public HinweisOben.Stufe HinweisStufe => _hinweis.Jetzt;

    private HinweisBild? _hinweisBild;

    /// <summary>
    /// Wie die Zeile jetzt aussieht (wie <c>HinweisObenZeigen</c> der App). A 1.58.1 (P12-814 Punkt 1 (3)): dasselbe Objekt, solange
    /// Stufe und Text gleich sind (vorher je Bild neue Texte).
    /// </summary>
    public HinweisBild Hinweis
    {
        get
        {
            if (_hinweisBild is { } b && b.Stufe == _hinweis.Jetzt && ReferenceEquals(_hinweisBildText, _hinweis.Text))
            {
                return b;
            }
            _hinweisBildText = _hinweis.Text;
            return _hinweisBild = HinweisNeu();
        }
    }

    private string? _hinweisBildText;

    private HinweisBild HinweisNeu()
    {
        {
            var stufe = _hinweis.Jetzt;
            var text = _hinweis.Text;
            var (titel, inhalt) = HinweisOben.Teile(text);
            var offen = stufe == HinweisOben.Stufe.Offen;
            var (fett, rest) = stufe switch
            {
                HinweisOben.Stufe.Voll when titel.Length > 0 => (titel, " " + HinweisOben.RestInEinerZeile(text)),
                HinweisOben.Stufe.Voll => ("", HinweisOben.RestInEinerZeile(text)),
                HinweisOben.Stufe.Titel => (HinweisOben.Kurz(text), ""),
                _ => ("", ""),
            };
            var vorlesen = stufe == HinweisOben.Stufe.Aus ? ""
                : string.Format(CultureInfo.CurrentCulture, offen ? SpielProbeTexte.HinweisGanz : SpielProbeTexte.HinweisZeile, text.Replace('\n', ' '));
            return new HinweisBild(stufe, fett, rest, offen ? titel : "", offen ? inhalt : "",
                stufe == HinweisOben.Stufe.Titel ? HinweisOben.TitelDeckkraft : 1, offen ? "close_rounded" : "chevron_right", vorlesen);
        }
    }

    /// <summary>
    /// Steht die Hinweiszeile neben der Kopfzeile (true) oder darunter ueber die ganze Breite? Wie <c>HinweisObenLegen</c>:
    /// daneben, wenn zwischen Kopfzeile und X mindestens <see cref="ObenDanebenAb"/> Punkte frei sind.
    /// </summary>
    public static bool HinweisDaneben(double breite, double kopfBreite, bool xDa = true) =>
        breite - kopfBreite - 8 - (xDa ? XGroesse + XAbstand : 0) - 8 >= ObenDanebenAb;

    // ---------- Ort-Handlungen ----------

    /// <summary>
    /// Zustandswahl wie <c>SpielSeite.HandlungModus</c> der App (Weisung GP-70 Fund C12): mit 3D gilt die Handlung (unten nur „F: …“
    /// am PC, Hinweis oben als Zeile, Ich-Sicht als rundes Auge, Handy-Symbol) in jedem Zustand ausser beim Einrichten; beim
    /// Einrichten zeigt die App unten die volle Tafel (Hinweis, Knoepfe des Orts mit „Fertig“, Einrichten-Tafel), ohne Ich-Sicht und
    /// ohne Handy. Die volle Tafel mit Textknopf „Ich-Sicht“ und Handy-Knopf unten gibt es in der App nur ohne 3D oder in der
    /// Gegenprobe des Start-Tests (<c>MenueAltFuerTests</c>); beides kennt das Godot-Spiel nicht (es zeichnet immer 3D).
    /// </summary>
    public static bool HandlungModus(StadtSpiel spiel) => !spiel.Einrichten;

    /// <summary>Die Haupthandlung (erste der Liste des Kerns) oder null.</summary>
    public static Handlung? Haupt(StadtSpiel spiel) => HandlungModus(spiel) ? spiel.Haupthandlung : null;

    /// <summary>Symbol des runden Knopfs je Art der Handlung (wie die App: Tuer, Bus, Hand).</summary>
    public static string Symbol(Handlung h) => h.Art switch
    {
        HandlungArt.Tuer => "tuer",
        HandlungArt.Bus => "bus",
        _ => "hand",
    };

    /// <summary>
    /// Text der Anzeige am PC („F: Betreten“; ohne belegte Taste nur der Name), null am Handy oder ohne Handlung. Wie
    /// <c>HandlungSetzen</c> der App (Taste aus der Tastenbelegung der Optionen).
    /// </summary>
    public string? FAnzeige(StadtSpiel spiel)
    {
        if (Daumen || Haupt(spiel) is not { } h)
        {
            return null;
        }
        var taste = Schild(Tastenbelegung.Handeln);
        return taste is null ? h.Name : string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.HandlungTaste, taste, h.Name);
    }

    /// <summary>Welche Aufgabe der Tastenbelegung die Taste (Avalonia-Name, z. B. „F“) hat, null = keine.</summary>
    public string? Aufgabe(string? taste) => taste is null ? null : _o.Tasten.AufgabeFuer(taste);

    /// <summary>Ist die Taste die Taste „Handeln“ (Standard F)?</summary>
    public bool IstHandeln(string? taste) => Aufgabe(taste) == Tastenbelegung.Handeln;

    /// <summary>Ist die Taste die Taste „Hinweis“ (Standard H)?</summary>
    public bool IstHinweis(string? taste) => Aufgabe(taste) == Tastenbelegung.Hinweis;

    /// <summary>Was nach dem Loslassen von Taste oder Knopf zu tun ist.</summary>
    public enum Schritt
    {
        Nichts,
        Haupthandlung,
        AuswahlZu,
    }

    private TimeSpan? _gedrueckt;
    private bool _langAusgeloest;

    /// <summary>Ist die kleine Auswahl aller Handlungen offen?</summary>
    public bool AuswahlOffen { get; private set; }

    /// <summary>Taste F oder Knopf gedrueckt (Wiederholung zaehlt nicht): nach <see cref="HandlungKnopf.LangAb"/> die Auswahl.</summary>
    public void Druecken(TimeSpan jetzt)
    {
        if (_gedrueckt is null)
        {
            _gedrueckt = jetzt;
            _langAusgeloest = false;
        }
    }

    /// <summary>Je Bild: lange genug gehalten -> Auswahl oeffnen (nur mit mindestens einer Handlung). true = eben geoeffnet.</summary>
    public bool HaltenTakt(StadtSpiel spiel, TimeSpan jetzt)
    {
        if (_gedrueckt is not { } ab || _langAusgeloest || jetzt - ab < TimeSpan.FromSeconds(HandlungKnopf.LangAb))
        {
            return false;
        }
        _langAusgeloest = true;
        return AuswahlZeigen(spiel);
    }

    /// <summary>Taste oder Knopf losgelassen: kurz = Haupthandlung, bei offener Auswahl schliessen; lang hat schon die Auswahl gezeigt.</summary>
    public Schritt Loslassen()
    {
        if (_gedrueckt is null)
        {
            return Schritt.Nichts;
        }
        _gedrueckt = null;
        if (_langAusgeloest)
        {
            _langAusgeloest = false;
            return Schritt.Nichts;
        }
        if (AuswahlOffen)
        {
            AuswahlOffen = false;
            return Schritt.AuswahlZu;
        }
        return Schritt.Haupthandlung;
    }

    /// <summary>Die Auswahl zeigen (nur mit mindestens einer Handlung). true = offen.</summary>
    public bool AuswahlZeigen(StadtSpiel spiel)
    {
        AuswahlOffen = Haupt(spiel) is not null && spiel.Handlungen.Count > 0;
        return AuswahlOffen;
    }

    public void AuswahlZu() => AuswahlOffen = false;

    /// <summary>Knoepfe der Auswahl (Aktion, Name) in der Reihenfolge des Kerns; Titel und Schliessen wie die App.</summary>
    public static IReadOnlyList<(string Aktion, string Name)> AuswahlListe(StadtSpiel spiel) => [.. spiel.Handlungen.Select(h => (h.Aktion, h.Name))];

    public const string AuswahlTitel = SpielProbeTexte.HandlungAuswahl;

    public const string AuswahlSchliessen = SpielProbeTexte.HandlungAuswahlSchliessen;

    /// <summary>Eine Handlung ueber den Kern ausfuehren (schliesst die Auswahl). true = ausgefuehrt.</summary>
    public bool Ausfuehren(StadtSpiel spiel, string aktion)
    {
        AuswahlOffen = false;
        return spiel.Handeln(aktion);
    }

    /// <summary>Die Haupthandlung ausfuehren (Taste, Knopf, Klick auf die Anzeige). true = ausgefuehrt.</summary>
    public bool HaupthandlungAusfuehren(StadtSpiel spiel) => Haupt(spiel) is { } h && Ausfuehren(spiel, h.Aktion);

    // ---------- Spiel-Handy ----------

    /// <summary>Reiter des Spiel-Handys wie die App (Welle A 0.80.0 / A 0.81.0).</summary>
    public enum Reiter
    {
        Offen,
        Erledigt,
        Karte,
        Uebersicht,
    }

    private (Spielstand Stand, List<SpielEreignis> Verlauf, int Anzahl, SpielEreignis? Letzte, long Tag, Stadt Stadt, int Zahl, SpielEreignis? Erste)? _offenMerker;

    /// <summary>Wie oft die Zahl wirklich gerechnet wurde (Tests: nicht je Bild).</summary>
    public int OffenGerechnet { get; private set; }

    /// <summary>
    /// Zahl der offenen Auftraege am Handy-Symbol, wie <c>SpielSeite.OffenZahl</c>: nur neu gerechnet, wenn sich der Verlauf
    /// geaendert hat; kam seitdem nur ein Weg dazu (Halt beim freien Gehen), bleibt sie gleich (Patch A 1.20.1).
    /// </summary>
    public int OffenZahl(StadtSpiel spiel)
    {
        var stand = spiel.Ablauf.Stand;
        var verlauf = stand.Verlauf;
        var letzte = verlauf.Count > 0 ? verlauf[^1] : null;
        if (_offenMerker is { } m && ReferenceEquals(m.Stand, stand) && ReferenceEquals(m.Verlauf, verlauf)
            && m.Anzahl == verlauf.Count && ReferenceEquals(m.Letzte, letzte) && m.Tag == stand.Tag && ReferenceEquals(m.Stadt, spiel.Stadt))
        {
            return m.Zahl;
        }
        var erste = verlauf.Count > 0 ? verlauf[0] : null;
        if (_offenMerker is { } w && w.Tag == stand.Tag && ReferenceEquals(w.Stadt, spiel.Stadt) && Questlog.NurWegeSeit(verlauf, w.Anzahl, w.Erste, w.Letzte))
        {
            _offenMerker = (stand, verlauf, verlauf.Count, letzte, stand.Tag, spiel.Stadt, w.Zahl, erste);
            return w.Zahl;
        }
        var zahl = Questlog.ZahlOffen(spiel);
        OffenGerechnet++;
        _offenMerker = (stand, verlauf, verlauf.Count, letzte, stand.Tag, spiel.Stadt, zahl, erste);
        return zahl;
    }

    /// <summary>Name des Handy-Symbols fuer den Bildschirmleser („Handy, Aufträge, 3 offen“).</summary>
    public static string HandyName(int zahl) =>
        SpielProbeTexte.KnopfTelefon + ", " + string.Format(CultureInfo.InvariantCulture, VorleseTexte.Auftraege, zahl);

    /// <summary>Text der Zahl am Symbol (leer = keine Zahl zu sehen, wie die App bei 0).</summary>
    public static string HandyZahlText(int zahl) => zahl > 0 ? zahl.ToString(CultureInfo.InvariantCulture) : "";

    /// <summary>Titel und Schliessen des Handys (Fenster mit X oben rechts wie die App).</summary>
    public const string HandyTitel = KarteTexte.HandyTitel;

    public const string HandySchliessen = KarteTexte.HandySchliessen;

    /// <summary>
    /// Reiter des Handys mit Beschriftung wie die App: „Offen (n)“, „Erledigt (n)“, „Karte“, „Übersicht“ (nur mit Figur,
    /// <paramref name="uebersichtMoeglich"/> = <c>Tafel.HatFigur</c>).
    /// </summary>
    public static IReadOnlyList<(Reiter Reiter, string Text)> Reiterliste(StadtSpiel spiel, bool uebersichtMoeglich)
    {
        var liste = new List<(Reiter, string)>
        {
            (Reiter.Offen, string.Format(CultureInfo.InvariantCulture, QuestlogTexte.Offen, Questlog.Offen(spiel).Count)),
            (Reiter.Erledigt, string.Format(CultureInfo.InvariantCulture, QuestlogTexte.Erledigt, Questlog.ZahlErledigte(spiel))),
            (Reiter.Karte, KarteTexte.Karte),
        };
        if (uebersichtMoeglich)
        {
            liste.Add((Reiter.Uebersicht, StadtTexte.Uebersicht));
        }
        return liste;
    }

    /// <summary>Erster Reiter beim Oeffnen: „Übersicht“ nur, wenn es ihn gibt (sonst „Offen“), wie die App.</summary>
    public static Reiter Start(Reiter gewuenscht, bool uebersichtMoeglich) =>
        gewuenscht == Reiter.Uebersicht && !uebersichtMoeglich ? Reiter.Offen : gewuenscht;

    // ---------- X oben rechts ----------

    /// <summary>Name des X fuer den Bildschirmleser.</summary>
    public const string XName = StadtTexte.Verlassen;

    /// <summary>Farbe des Symbols auf der Farbe des Programms (schwarz oder weiss, mehr Kontrast), wie die App.</summary>
    public static string XSymbolFarbe(string akzentHex) => Core.Design.Symbolfarbe.Auf(akzentHex);

    // ---------- Lagen ----------

    /// <summary>Ein runder Knopf: Mitte und Durchmesser in Punkten der Spielflaeche.</summary>
    public readonly record struct Rund(double X, double Y, double D);

    /// <summary>Lagen der runden Knoepfe (null = nicht zu sehen) und des Namensschilds der Handlung (linke obere Ecke).</summary>
    public sealed record Lagen(Rund? Handlung, Rund? Ich, Rund? Telefon, (double X, double Y)? Name);

    /// <summary>
    /// Wie <c>HandlungKnoepfeLegen</c> der App (Standard-Anordnung): Handy und Tablet den Handlungsknopf ueber dem linken Stick, die
    /// Ich-Sicht rechts daneben, das Handy-Symbol rechts neben dem Stick, den Namen ueber dem Knopf (am Handy quer neben dem Auge);
    /// PC die Ich-Sicht unten links und das Handy-Symbol rechts daneben. <paramref name="oben"/> = Unterkante der Kopfzeile,
    /// <paramref name="name"/> = Groesse des Namensschilds (Breite, Hoehe). Alles in Punkten.
    /// </summary>
    public Lagen Lage(double breite, double hoehe, double oben, (double Breite, double Hoehe) name,
        IReadOnlyDictionary<KnopfAnordnung.Knopf, KnopfAnordnung.Platz>? eigene = null)
    {
        var bereich = new Sticks.Bereich(breite, hoehe, oben, 0);
        var (g, k) = HandlungKnopf.Groesse(breite, hoehe);
        if (Daumen && eigene is not null)
        {
            // Luecke L4: Lage und Groesse je Knopf aus der eigenen Anordnung, der Name frei neben den Knoepfen (wie die App)
            Rund R(KnopfAnordnung.Knopf kn) => new(eigene[kn].X, eigene[kn].Y, KnopfAnordnung.Durchmesser(kn, bereich, eigene[kn].Prozent));
            var hd = R(KnopfAnordnung.Knopf.Handlung);
            var ich = R(KnopfAnordnung.Knopf.Ich);
            var nameLage = HandlungKnopf.NameFrei(bereich, name.Breite, name.Hoehe, ((hd.X, hd.Y), hd.D), ((ich.X, ich.Y), ich.D),
                KnopfAnordnung.Alle.Select(kn => ((eigene[kn].X, eigene[kn].Y), KnopfAnordnung.Durchmesser(kn, bereich, eigene[kn].Prozent))).ToList());
            return Ohne(new Lagen(hd, ich, R(KnopfAnordnung.Knopf.Telefon), nameLage is { } nl ? nl.Ecke : null));
        }
        if (Daumen)
        {
            if (HandlungKnopf.Lage(bereich) is not { } l)
            {
                return Ohne(new Lagen(null, null, HandlungKnopf.Telefon(bereich) is { } t0 ? new Rund(t0.X, t0.Y, k) : null, null));
            }
            var telefon = HandlungKnopf.Telefon(bereich) is { } t ? new Rund(t.X, t.Y, k) : (Rund?)null;
            var ecke = HandlungKnopf.Name(bereich, name.Breite, name.Hoehe) is { } n ? n.Ecke : ((double, double)?)null;
            return Ohne(new Lagen(new Rund(l.Handlung.X, l.Handlung.Y, g), new Rund(l.Ich.X, l.Ich.Y, k), telefon, ecke));
        }
        var x = 16 + (k / 2);
        var y = hoehe - 16 - (k / 2);
        return new Lagen(null, new Rund(x, y, k), new Rund(x + k + 8, y, k), null);
    }

    /// <summary>Luecke L4: ausgeblendete Knoepfe fehlen (wie die App, Sammelliste 481); ohne Handlungsknopf auch kein Name.</summary>
    private Lagen Ohne(Lagen l)
    {
        var handlung = Aus(KnopfAnordnung.Knopf.Handlung) ? null : l.Handlung;
        return new Lagen(handlung, Aus(KnopfAnordnung.Knopf.Ich) ? null : l.Ich, Aus(KnopfAnordnung.Knopf.Telefon) ? null : l.Telefon,
            handlung is null ? null : l.Name);
    }

    /// <summary>
    /// Wo die Auswahl aller Handlungen steht (linke obere Ecke), wie <c>AuswahlLegen</c> der App: am Handy links ueber den Knoepfen,
    /// am PC mittig ueber der Anzeige „F: …“ (<paramref name="untenPc"/> = deren Oberkante); nie ueber die Seite hinaus.
    /// </summary>
    public (double X, double Y) AuswahlEcke(double breite, double hoehe, (double Breite, double Hoehe) groesse, Lagen lage, double untenPc)
    {
        double x;
        double unten;
        bool mittig;
        if (Daumen && lage.Handlung is { } h && lage.Ich is { } i)
        {
            var obenKante = Math.Min(h.Y - (h.D / 2), i.Y - (i.D / 2));
            // wie die App (SpielSeite.HandlungKnoepfeLegen): auch ueber dem Namen der Handlung (Weisung GP-60, Vergleich mit der App)
            if (lage.Name is { } n)
            {
                obenKante = Math.Min(obenKante, n.Y);
            }
            x = 8;
            unten = obenKante - 8;
            mittig = false;
        }
        else
        {
            x = breite / 2;
            unten = untenPc - 8;
            mittig = true;
        }
        var links = Math.Clamp(mittig ? x - (groesse.Breite / 2) : x, 8, Math.Max(8, breite - groesse.Breite - 8));
        var oben = Math.Clamp(unten - groesse.Hoehe, 8, Math.Max(8, hoehe - groesse.Hoehe - 8));
        return (links, oben);
    }

    // ---------- Haltungs-Knoepfe und feste Sticks (Weisung GP-64, wie SpielSeite.Daumen/Haltungen/Sticks der App) ----------

    /// <summary>Ein runder Haltungs-Knopf: Lage, Symbol (Figur), leuchtet (aktuelle Haltung), Name, Taste darunter (nur PC).</summary>
    public sealed record HaltungBild(HaltungKnopf.Knopf Art, Rund Kreis, string Symbol, bool Leuchtet, string Name, string? Taste);

    /// <summary>
    /// Die drei runden Knoepfe Springen, Hinknien, Hinlegen wie <c>SpielSeite.DaumenSetzen</c> der App: Handy und Tablet im Bogen am
    /// rechten Daumen (<see cref="HaltungKnopf.Lage"/>, Groessen <see cref="HaltungKnopf.Groessen"/>), am PC klein unten rechts mit
    /// der Taste darunter (<see cref="HaltungKnopf.LageTasten"/>, <see cref="HaltungKnopf.GroessenTasten"/>). Alle als dunkle Scheibe
    /// mit weisser Figur; das Symbol zeigt die naechste Haltung, die aktuelle leuchtet. Leer, wenn der Koerper gerade nicht kann
    /// (<see cref="StadtSpiel.KoerperMoeglich"/>) oder kein Platz ist.
    /// </summary>
    public IReadOnlyList<HaltungBild> Haltungen(StadtSpiel spiel, double breite, double hoehe, double oben,
        IReadOnlyDictionary<KnopfAnordnung.Knopf, KnopfAnordnung.Platz>? eigene = null)
    {
        if (!spiel.KoerperMoeglich)
        {
            return [];
        }
        var b = new Sticks.Bereich(breite, hoehe, oben, 0);
        // Luecke L4: eigene Anordnung (Lage je Knopf) wie SpielSeite.DaumenSetzen der App
        var mitEigener = Daumen && eigene is not null;
        (double X, double Y) M(KnopfAnordnung.Knopf kn) => (eigene![kn].X, eigene[kn].Y);
        var lage = mitEigener
            ? new HaltungKnopf.Lagen(M(KnopfAnordnung.Knopf.Springen), M(KnopfAnordnung.Knopf.Knien), M(KnopfAnordnung.Knopf.Liegen))
            : Daumen ? HaltungKnopf.Lage(b) : HaltungKnopf.LageTasten(b);
        if (lage is not { } l)
        {
            return [];
        }
        var (g, k) = Daumen ? HaltungKnopf.Groessen(breite, hoehe) : HaltungKnopf.GroessenTasten;
        double D(KnopfAnordnung.Knopf kn, double standard) => mitEigener ? KnopfAnordnung.Durchmesser(kn, b, eigene![kn].Prozent) : standard;
        var koerper = spiel.Koerper;
        string? Taste(string aufgabe) => Daumen ? null : Schild(aufgabe) ?? "–";
        var liste = new List<HaltungBild>
        {
            new(HaltungKnopf.Knopf.Springen, new Rund(l.Springen.X, l.Springen.Y, D(KnopfAnordnung.Knopf.Springen, g)), "springen", false,
                SpielProbeTexte.KnopfSpringen, Taste(Tastenbelegung.Springen)),
        };
        var (knienAuf, knienLeuchtet) = HaltungKnopf.Zustand(HaltungKnopf.Knopf.Knien, koerper);
        liste.Add(new(HaltungKnopf.Knopf.Knien, new Rund(l.Knien.X, l.Knien.Y, D(KnopfAnordnung.Knopf.Knien, k)), knienAuf ? "aufstehen" : "knien",
            knienLeuchtet, knienAuf ? SpielProbeTexte.KnopfAufstehen : SpielProbeTexte.KnopfHinknien, Taste(Tastenbelegung.Ducken)));
        if (l.Liegen is { } li)
        {
            var (liegenAuf, liegenLeuchtet) = HaltungKnopf.Zustand(HaltungKnopf.Knopf.Liegen, koerper);
            liste.Add(new(HaltungKnopf.Knopf.Liegen, new Rund(li.X, li.Y, D(KnopfAnordnung.Knopf.Liegen, k)), liegenAuf ? "aufstehen" : "liegen",
                liegenLeuchtet, liegenAuf ? SpielProbeTexte.KnopfAufstehen : SpielProbeTexte.KnopfHinlegen, Taste(Tastenbelegung.Kriechen)));
        }
        // Luecke L4: ausgeblendete Knoepfe fehlen im Spiel (Sammelliste 481)
        return liste.Where(h => !Aus(h.Art switch
        {
            HaltungKnopf.Knopf.Springen => KnopfAnordnung.Knopf.Springen,
            HaltungKnopf.Knopf.Knien => KnopfAnordnung.Knopf.Knien,
            _ => KnopfAnordnung.Knopf.Liegen,
        })).ToList();
    }

    /// <summary>Aufgabe eines Haltungs-Knopfs (kurz getippt oder lang/nach unten gewischt) wie <c>HaltungRundAusfuehren</c> der App.</summary>
    public static string? HaltungAufgabe(HaltungKnopf.Knopf knopf, Koerperhaltung jetzt, bool lang) => HaltungKnopf.Aufgabe(knopf, jetzt, lang);

    /// <summary>Ist die Taste eine Haltung (Leertaste, C, X nach Tastenbelegung)? Liefert die Aufgabe, sonst null.</summary>
    public string? HaltungTaste(string? taste) => Aufgabe(taste) is Tastenbelegung.Springen or Tastenbelegung.Ducken or Tastenbelegung.Kriechen
        ? Aufgabe(taste) : null;

    /// <summary>
    /// Springen, Ducken (hinknien) oder Kriechen (hinlegen) ueber den Kern wie <c>SpielSeite.HaltungAusfuehren</c>; liefert den Hinweis
    /// fuer die Ansage (gelungen oder warum nicht) oder null. <paramref name="blick"/> = Blickrichtung in der Ich-Sicht (sonst null).
    /// </summary>
    public static string? HaltungAusfuehren(StadtSpiel spiel, string aufgabe, float? blick = null)
    {
        _ = aufgabe switch
        {
            Tastenbelegung.Springen => spiel.Springen(),
            Tastenbelegung.Ducken => spiel.Ducken(blick),
            Tastenbelegung.Kriechen => spiel.Kriechen(blick),
            _ => throw new ArgumentException("keine Haltung: " + aufgabe, nameof(aufgabe)),
        };
        return spiel.HaltungHinweis;
    }

    /// <summary>
    /// Bereich der Sticks wie <c>StadtFlaeche.StickBereich</c> der App (Standard-Anordnung): unten rechts halten die Haltungs-Knoepfe
    /// ihren Platz frei (<see cref="HaltungKnopf.Sperre"/>), links Handlung und Ich-Sicht (<see cref="HandlungKnopf.Sperre"/>), dazu das
    /// Handy (<see cref="HandlungKnopf.TelefonSperre"/>); am Handy und Tablet stehen beide Sticks fest sichtbar an ihrem Platz
    /// (<see cref="KnopfAnordnung.Standard"/>). <paramref name="grund"/> = freier Bereich (Breite, Hoehe, Kopfzeile oben, unten).
    /// </summary>
    public Sticks.Bereich StickBereich(Sticks.Bereich grund, bool haltungSichtbar, bool linksSichtbar, bool telefonSichtbar,
        IReadOnlyDictionary<KnopfAnordnung.Knopf, KnopfAnordnung.Platz>? eigene = null)
    {
        if (!Daumen)
        {
            return grund;
        }
        var b = grund;
        // Luecke L4 (wie SpielSeite.SticksAnlegen der App): mit eigener Anordnung oder einem ausgeblendeten Knopf haelt jeder sichtbare
        // Knopf seine eigene Flaeche frei; sonst die drei festen Sperren wie bisher
        var flaechen = eigene ?? (KnopfAnordnung.KnopfAusgeblendet() ? KnopfAnordnung.Standard(grund) : null);
        if (flaechen is not null)
        {
            b = b with { Flaechen = KnopfAnordnung.Sperren(KnopfAnordnung.Sichtbare(flaechen), b) };
        }
        else
        {
            b = haltungSichtbar ? b with { Sperre = HaltungKnopf.Sperre(b) } : b;
            b = linksSichtbar ? b with { SperreLinks = HandlungKnopf.Sperre(b) } : b;
            b = telefonSichtbar ? b with { SperreTelefon = HandlungKnopf.TelefonSperre(b) } : b;
        }
        var lagen = eigene ?? KnopfAnordnung.Standard(grund);
        // Luecke L4: ein ausgeblendeter Stick erscheint erst unter dem Daumen (Sammelliste 481 N4)
        (double X, double Y, double R)? Fest(KnopfAnordnung.Knopf k) =>
            KnopfAnordnung.StickSichtbar(k) && lagen.TryGetValue(k, out var p) ? (p.X, p.Y, KnopfAnordnung.Durchmesser(k, grund, p.Prozent) / 2) : null;
        return b with { FestLinks = Fest(KnopfAnordnung.Knopf.StickLinks), FestRechts = Fest(KnopfAnordnung.Knopf.StickRechts) };
    }

    /// <summary>Ein Stick zum Zeichnen: Ring (Mitte, Halbmesser) und Knopf (Mitte, Halbmesser 0,45 des Rings) wie SticksZeichnen der App.</summary>
    public readonly record struct StickBild(double X, double Y, double R, double KnopfX, double KnopfY)
    {
        public double KnopfR => R * 0.45;
    }

    /// <summary>
    /// Was von einem Stick zu zeichnen ist (wie <c>SpielSeite.SticksZeichnen</c>): mit Daumen der laufende Stick (Mitte, Knopf unter
    /// dem Daumen); ohne Daumen der feste Stick in Ruhe an seinem Platz (Knopf in der Mitte); sonst nichts.
    /// </summary>
    public static StickBild? Stick(Sticks.Stick? laufend, (double X, double Y, double R)? fest) =>
        laufend is { } s ? new StickBild(s.MitteX, s.MitteY, s.Groesse, s.Knopf.X, s.Knopf.Y)
        : fest is { } f ? new StickBild(f.X, f.Y, f.R, f.X, f.Y) : null;
}

