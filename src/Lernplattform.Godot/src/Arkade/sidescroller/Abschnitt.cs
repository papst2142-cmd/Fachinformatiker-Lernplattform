using System.Text.Json;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Automatenspiel „Lichtleiter“ (Weisungen ARK-1/ARK-2, Konzept Fassung 3): alle Zahlenwerte der Spielregeln. Sie stehen im Paket
/// (<c>werte.json</c>), damit ein neuer Paketstand das Spiel ohne App-Update nachstellen kann. Laengen in Metern, Zeiten in Sekunden.
/// </summary>
public sealed record Werte
{
    public float FeldBreite { get; init; }
    public float FeldHoehe { get; init; }
    /// <summary>So weit bleibt das Boot unter dem oberen Bildrand (dort stehen Signal und Hinweise).</summary>
    public float PlatzOben { get; init; }
    /// <summary>Platz links vom Signal im Bild.</summary>
    public float SignalAbstand { get; init; }
    public float BootTempo { get; init; }
    public float BootTraegheit { get; init; }
    public float BootRadius { get; init; }
    public float MindestHoehe { get; init; }
    public int Balken { get; init; }
    public float FlickDauer { get; init; }
    public float FlickReichweite { get; init; }
    public float FlickHoehe { get; init; }
    public float LahmDauer { get; init; }
    public float SchutzDauer { get; init; }
    public float RingAbstand { get; init; }
    public float RingTempo { get; init; }
    public float RingWeite { get; init; }
    public float RingRadius { get; init; }
    public float RingWachstum { get; init; }
    public float ZielhilfeWinkel { get; init; }
    public float KrabbeTempo { get; init; }
    public int KrabbeTreffer { get; init; }
    public float KrabbeSchub { get; init; }
    public float KrabbePause { get; init; }
    public float KrabbeSchneidet { get; init; }
    public int KrabbeSchnitte { get; init; }
    public float KrabbeReichweite { get; init; }
    public float QualleAn { get; init; }
    public float QualleAus { get; init; }
    public float QualleWarnung { get; init; }
    public float QualleFeld { get; init; }
    public float QualleSchub { get; init; }
    public float MineRadius { get; init; }
    public float GreifWeite { get; init; }
    public float WurfTempo { get; init; }
    public float WurfWeite { get; init; }
    /// <summary>Ohne Maus und ohne Stoerer in der Zielhilfe landet eine Mine so weit vor dem Boot auf dem Kabel, aber nie ausserhalb des Bildes.</summary>
    public float WurfVoraus { get; init; }
    /// <summary>So weit reicht der Knall einer geworfenen Mine, und nach dieser Pause gehen die Minen daneben hoch.</summary>
    public float KnallWeite { get; init; }
    public float KnallPause { get; init; }
    /// <summary>Halbe Breite und Hoehe eines Treibnetzes, wie viel Fahrt dem Boot darin bleibt (0 bis 1) und wie lange der Greifarm schneidet.</summary>
    public float NetzBreite { get; init; }
    public float NetzHoehe { get; init; }
    public float NetzFahrt { get; init; }
    public float NetzDauer { get; init; }
    /// <summary>Schleppanker: so weit vor dem linken Bildrand haengt er, und so hoch ueber dem Kabel, solange das Schiff ihn oben haelt.</summary>
    public float AnkerVorn { get; init; }
    public float AnkerHoch { get; init; }
    /// <summary>Wie lange er oben bleibt, vorher rasselt, faellt und dann schleift; alle so viele Meter reisst er dabei einen Bruch.</summary>
    public float AnkerPause { get; init; }
    public float AnkerWarnung { get; init; }
    public float AnkerSenkt { get; init; }
    public float AnkerSchleift { get; init; }
    public float AnkerReisst { get; init; }
    /// <summary>So oft setzt er oefter auf, als er gelbe Glieder hat; dann faehrt das Schiff weiter.</summary>
    public int AnkerGeduld { get; init; }
    /// <summary>So viele Schallringe haelt ein gelbes Kettenglied aus.</summary>
    public int GliedTreffer { get; init; }
    /// <summary>Dampfventil: so lange zu, Warnung (kleine Stoesse am Ende davon), offen; halbe Breite der Saeule.</summary>
    public float DampfAus { get; init; }
    public float DampfWarnung { get; init; }
    public float DampfAn { get; init; }
    public float DampfBreite { get; init; }
    /// <summary>Bohrer: so lange blinkt es am Bildrand, dann saust er quer durchs Bild; halbe Laenge und Dicke.</summary>
    public float BohrerWarnung { get; init; }
    public float BohrerTempo { get; init; }
    public float BohrerLang { get; init; }
    public float BohrerDick { get; init; }
    /// <summary>Tiefsee: so weit links und rechts seiner Mitte zeigt der Scheinwerfer Brueche, bis zu dieser Hoehe ueber dem Kabel und so lange danach.</summary>
    public float LampeBreite { get; init; }
    public float LampeHoehe { get; init; }
    public float LampeZeigt { get; init; }
    /// <summary>Knaeuel: so weit vor dem linken Bildrand rollt es, Mitte ueber dem Kabel und Radius.</summary>
    public float KnaeuelVorn { get; init; }
    public float KnaeuelMitte { get; init; }
    public float KnaeuelRadius { get; init; }
    /// <summary>Ein Greifarm zielt so lange auf das Boot, steht dann so lange auf dem Punkt fest, stoesst zu und kommt zurueck; dazwischen liegt die Pause.</summary>
    public float GreiferZielt { get; init; }
    public float GreiferFest { get; init; }
    public float GreiferStoesst { get; init; }
    public float GreiferZurueck { get; init; }
    public float GreiferPause { get; init; }
    public float GreiferRadius { get; init; }
    /// <summary>Sind alle Greifarme verheddert, liegt so lange ein loses Ende frei; so weit reicht der Greifarm dahin, und so lange zieht er.</summary>
    public float KnaeuelOffen { get; init; }
    public float EndeReichweite { get; init; }
    public float KabelZieht { get; init; }
    public float KistenRadius { get; init; }
    public float BruchAbstand { get; init; }
    /// <summary>So lange leuchtet ein verdeckter Bruch nach einem Schallring.</summary>
    public float EcholotZeigt { get; init; }
    public float EcholotSicht { get; init; }
    public int PunkteBruch { get; init; }
    public int PunkteGegner { get; init; }
    public int PunkteNetz { get; init; }
    public int PunkteAnker { get; init; }
    public int PunkteKabel { get; init; }
    public int PunkteKnaeuel { get; init; }
    public int PunkteKiste { get; init; }
    public int PunkteBalken { get; init; }

    /// <summary>So viele offene Brueche schliessen sich von allein, wenn das Signal kommt (Ausbauteil).</summary>
    public int Notflicken { get; init; }

    // ---------- ab Abschnitt 11 (Plan SS-12) ----------

    /// <summary>Was faellt (Eiszapfen, Container, Brocken): so lange zittert es vorher, so schnell faellt es, halbe Breite.</summary>
    public float FallWarnung { get; init; }
    public float FallTempo { get; init; }
    public float FallBreite { get; init; }
    public float ContainerBreite { get; init; }
    /// <summary>Eisfinger: so schnell waechst er herab, so lange (Sekunden) wartet er nach einem Schallring, bis er von der Decke neu waechst.</summary>
    public float FingerTempo { get; init; }
    public float FingerPause { get; init; }
    /// <summary>Treibender Kiel: Tempo nach links in der Welt, alle so viele Meter reisst er in seiner Furche einen Bruch, so lange vorher sieht man die Stelle.</summary>
    public float KielTempo { get; init; }
    public float KielReisst { get; init; }
    public float KielWarnung { get; init; }
    /// <summary>Bimsbrocken: Steigtempo, Radius, Treffer bis er zerbroeselt.</summary>
    public float BimsTempo { get; init; }
    public float BimsRadius { get; init; }
    public int BimsTreffer { get; init; }
    /// <summary>Kleiner Lichtfaenger: so nah am Greifarm beisst er zu.</summary>
    public float KoederBiss { get; init; }
    /// <summary>Sog (Sturmwelle, Schiffsschraube, Saugbagger): Umlauf der Welle, davon Warnung und Zug; Reichweite und Beruehrung von Schraube und Bagger.</summary>
    public float SogUmlauf { get; init; }
    public float SogWarnung { get; init; }
    public float SogAn { get; init; }
    public float SogWeite { get; init; }
    public float SogBeruehrt { get; init; }
    public float SchraubeTempo { get; init; }
    public float BaggerTempo { get; init; }
    /// <summary>Ein offener Bruch, waehrend ein grosser Gegner das Signal aufhaelt: nach so vielen Sekunden brennt er durch und kostet einen Balken.</summary>
    public float BossFrist { get; init; }
    public int PunkteBoss { get; init; }
    /// <summary>Eisberg: alle so viele Sekunden reisst sein Kiel einen Bruch; so lange leuchtet ein Riss, so lange ist er dunkel.</summary>
    public float EisbergReisst { get; init; }
    public float RissLeuchtet { get; init; }
    public float RissDunkel { get; init; }
    /// <summary>Feuerberg: warm, gluehend, Ausbruch, Flugzeit der Lavabombe, Schlagweite.</summary>
    public float SchlotWarm { get; init; }
    public float SchlotHeiss { get; init; }
    public float SchlotPause { get; init; }
    public float BombeFlug { get; init; }
    public float BombeWeite { get; init; }
    /// <summary>Lichtfaenger: so lange lauert er, so lange naht er, so lange ist er geblendet; alle so viele Sekunden schlaegt sein Schwanz einen Bruch.</summary>
    public float FaengerLauert { get; init; }
    public float FaengerNaht { get; init; }
    public float FaengerGeblendet { get; init; }
    public float FaengerReisst { get; init; }
    /// <summary>Krake: Treffer je Haltearm, Pause zwischen den Schlaegen, Warnung vor einem Schlag.</summary>
    public int ArmTreffer { get; init; }
    public float SchlagPause { get; init; }
    public float SchlagWarnung { get; init; }
    /// <summary>Tiere ab ARK-62: Warnung, Pause zwischen zwei Angriffen, so lange bleibt ein vertriebenes Tier zurueck.</summary>
    public float TierWarnung { get; init; }
    public float TierPause { get; init; }
    public float TierZurueck { get; init; }
    /// <summary>Muraene und Viperfisch: so weit schnellen sie vor.</summary>
    public float MuraeneWeite { get; init; }
    public float ViperWeite { get; init; }
    /// <summary>Kugelfisch: so nah blaeht er sich auf, so lange dauert das.</summary>
    public float KugelNah { get; init; }
    public float KugelBlaeht { get; init; }
    public float BarrakudaWarnung { get; init; }
    public float BarrakudaTempo { get; init; }
    public float RobbeTempo { get; init; }
    public float RobbeStoss { get; init; }
    public float RobbeDauer { get; init; }
    public float HaiTempo { get; init; }
    public float HaiDauer { get; init; }
    /// <summary>Loewenmaehne: so lange bleiben die Faeden nach einem Schallring oben, so lange wachsen sie wieder herab.</summary>
    public float MaehneZu { get; init; }
    public float MaehneWaechst { get; init; }
    public float GlutHoch { get; init; }
    public float SchneckeTempo { get; init; }
    /// <summary>Spuckfisch: alle so viele Sekunden eine Glutblase, so lange fliegt sie bis zum Ziel.</summary>
    public float SpuckTakt { get; init; }
    public float SpuckFlug { get; init; }
    /// <summary>Staatsqualle: halbe Hoehe der Luecke, so lange bleibt ein Riss offen.</summary>
    public float StaatsLuecke { get; init; }
    public float StaatsRiss { get; init; }
    /// <summary>So viel Fahrt bleibt mit Muell in der Schraube (0 bis 1).</summary>
    public float MuellFahrt { get; init; }
    public float KormoranWarnung { get; init; }
    public float KormoranTempo { get; init; }
    /// <summary>Wollhandkrabben: Tempo, alle so viele Sekunden graben sie einen Bruch frei.</summary>
    public float WollTempo { get; init; }
    public float WollReisst { get; init; }

    // ---------- Versunkene Stadt ab Abschnitt 31 (Plan SS-22) ----------

    /// <summary>Saeule: so lange grollt sie vorher, so lange faellt sie, so hoch ist sie; in einer Reihe laengere Warnung und Abstand von Saeule zu Saeule.</summary>
    public float SaeuleWarnung { get; init; }
    public float SaeuleFaellt { get; init; }
    public float SaeuleHoch { get; init; }
    public float ReiheWarnung { get; init; }
    public float ReiheAbstand { get; init; }
    /// <summary>Steintor: ganzer Takt, so lange faehrt die Platte, so lange rieselt vorher Staub, Hoehe der Platte.</summary>
    public float TorUmlauf { get; init; }
    public float TorFaehrt { get; init; }
    public float TorWarnung { get; init; }
    public float TorPlatte { get; init; }
    /// <summary>Steinkugel: so lange poltert sie die Stufen herab, Tempo ueber das Kabel, Radius, Hoehe ihrer Spruenge.</summary>
    public float KugelPoltert { get; init; }
    public float KugelTempo { get; init; }
    public float KugelRadius { get; init; }
    public float KugelSprung { get; init; }
    /// <summary>Spiegel: von hier bis hier (Meter rechts von ihm) liegt sein Licht auf dem Kabel.</summary>
    public float SpiegelVon { get; init; }
    public float SpiegelBis { get; init; }
    /// <summary>Steingesicht: ganzer Takt, davon Warnung und Stoss, Reichweite und Schub des Wassers.</summary>
    public float GesichtUmlauf { get; init; }
    public float GesichtWarnung { get; init; }
    public float GesichtAn { get; init; }
    public float GesichtWeite { get; init; }
    public float GesichtKraft { get; init; }
    /// <summary>Schallringe, bis ein gelbes Siegel zerspringt (kleiner Steinwaechter und der grosse).</summary>
    public int SiegelTreffer { get; init; }
    /// <summary>Krebs im Tongefaess: Tempo, nach so vielen Sekunden am Kabel schneidet er es auf. Rochen: Steigtempo.</summary>
    public float KrebsTempo { get; init; }
    public float KrebsSchneidet { get; init; }
    public float RochenTempo { get; init; }
    /// <summary>Waechter: alle so viele Sekunden faellt ein Stein aus dem Tempel; so lange ist er benommen, so weit muss der Stein aus der Brust, so viel Fahrt bleibt dabei.</summary>
    public float TruemmerPause { get; init; }
    public float KernFrist { get; init; }
    public float KernWeg { get; init; }
    public float KernFahrt { get; init; }

    public static Werte Lesen(string json) => Daten.Lesen<Werte>(json);
}

/// <summary>Etwas, das an einer Stelle des Kabels vorkommt: „bei Meter 120 ein Bruch, bei 135 eine Krabbe“.</summary>
public sealed record Vorkommen
{
    public float Meter { get; init; }
    /// <summary><c>bruch</c>, <c>krabbe</c>, <c>qualle</c>, <c>mine</c>, <c>kiste</c>, <c>netz</c>, <c>anker</c> (kommt, sobald der Meter ins Bild rueckt), <c>tang</c> (dichter Bueschel ohne Bruch),
    /// <c>ventil</c> (Dampf im Takt), <c>bohrer</c> (saust quer durchs Bild), <c>stroemung</c>, <c>knaeuel</c> oder <c>hinweis</c>.</summary>
    public string Art { get; init; } = "";
    /// <summary>Hoehe ueber dem Kabel (Qualle, Mine, Kiste, Bohrer, Mitte eines Netzes) oder Hoehe der Dampfsaeule (Ventil).</summary>
    public float Hoehe { get; init; }
    /// <summary>Nur Bruch: liegt unter dichtem Tang, erst das Echolot laesst ihn leuchten. In der Tiefsee: erloschen, Scheinwerfer oder Echolot zeigen ihn.</summary>
    public bool Verdeckt { get; init; }
    /// <summary>Nur Krabbe: gepanzert, erst eine Magnetmine vertreibt sie.</summary>
    public bool Panzer { get; init; }
    /// <summary>Nur Anker: welche Kettenglieder gelb und schwach sind, vom Anker aus gezaehlt (0 bis <see cref="Anker.OberstesGlied"/>).</summary>
    public int[] Glieder { get; init; } = [];
    /// <summary>Nur Qualle und Ventil: an dieser Stelle ihres Takts beginnen sie; ohne Angabe ergibt er sich aus dem Meter.</summary>
    public float? Takt { get; init; }
    /// <summary>Nur Qualle: Farbe der leuchtenden Sorte; ohne Angabe die violette.</summary>
    public string Farbe { get; init; } = "";
    /// <summary>Nur Stroemung: Laenge und Richtung mit Staerke (Meter je Sekunde nach rechts und nach oben).</summary>
    public float Laenge { get; init; }
    public float[] Kraft { get; init; } = [];
    /// <summary>Nur Knaeuel: so viele Kabel stecken darin.</summary>
    public int Kabel { get; init; }
    /// <summary>Schluessel des Textes (Hinweis).</summary>
    public string Text { get; init; } = "";
    /// <summary>Nur Bruch: unter einer Eiskruste, erst ein Schallring legt ihn frei (ab Abschnitt 12).</summary>
    public bool Vereist { get; init; }
    /// <summary>Nur Bruch: haengt frei ueber einer Senke und schwingt; man muss ihn genau treffen (Abschnitt 22).</summary>
    public bool Schwingt { get; init; }
    /// <summary>Nur Stroemung: lenkt auch Schallringe ab (Gasblasen-Saeule).</summary>
    public bool Lenkt { get; init; }
    /// <summary>Welche Sorte: beim Fallen <c>zapfen</c> oder <c>container</c>, beim Sog <c>welle</c>, <c>schraube</c> oder <c>bagger</c>, beim Boss <c>eisberg</c>, <c>feuerberg</c>, <c>lichtfaenger</c>, <c>krake</c> oder <c>waechter</c>,
    /// bei der Saeule <c>einzeln</c> oder <c>reihe</c>, beim Steingesicht <c>links</c> oder <c>rechts</c> (dorthin stoesst es).</summary>
    public string Sorte { get; init; } = "";
    /// <summary>Nur Saeule, Tor, Kugel und Gesicht: steht weit hinter dem Kabel und schadet nicht; so zeigt sich jede neue Gefahr zuerst.</summary>
    public bool Fern { get; init; }
}

/// <summary>Eine Mission (ein Abschnitt der Reise, am Tag oder bei Nacht) als Liste aus dem Paket (<c>abschnitte/01_riff.json</c>). Jede Datei dort steht auf der Seekarte.</summary>
public sealed record Abschnitt
{
    public int Nummer { get; init; }
    public string Name { get; init; } = "";
    /// <summary><c>tag</c>, <c>nacht</c> (dunkel, mit Scheinwerfer) oder <c>tiefsee</c> (fast schwarz).</summary>
    public string Licht { get; init; } = "tag";
    /// <summary>Schluessel des Textes „Schon gewusst?“ nach dem Schaffen.</summary>
    public string Wissen { get; init; } = "wissen";
    /// <summary>Kennung des Erfolgs fuer das Schaffen (muss in <c>arkade.json</c> stehen) oder leer.</summary>
    public string Erfolg { get; init; } = "";
    /// <summary>Der Knall einer Mine trifft alles in der Naehe und zuendet Nachbarminen (ab „Wrackfeld“); sonst nur einen am Ziel.</summary>
    public bool Kettenknall { get; init; }
    /// <summary>Laenge des Kabels: dort ist das Signal am Ziel.</summary>
    public float Laenge { get; init; }
    public float TempoRuhig { get; init; }
    public float TempoNormal { get; init; }
    /// <summary>Wellen des Kabels: Hoehe und Laenge der grossen und der kleinen Welle.</summary>
    public float[] Wellen { get; init; } = [];
    /// <summary>So steil faellt (negativ) oder steigt das Kabel, Meter je Meter; das Bild wandert mit und liegt um <see cref="Tiefer"/> Meter tiefer.</summary>
    public float Gefaelle { get; init; }
    public float Tiefer { get; init; }
    /// <summary>Nach dem Schaffen kommt das Schlussbild an der Kueste.</summary>
    public bool Kueste { get; init; }
    public IReadOnlyList<Vorkommen> Vorkommen { get; init; } = [];
    public Kulissenplan Kulisse { get; init; } = new();

    public static readonly IReadOnlySet<string> Arten = new HashSet<string>(StringComparer.Ordinal) { "bruch", "krabbe", "qualle", "mine", "kiste", "netz", "anker", "tang", "ventil", "bohrer", "stroemung", "knaeuel", "hinweis",
        "faellt", "eisfinger", "kiel", "bims", "koeder", "sog", "boss", "tier", "saeule", "tor", "kugel", "spiegel", "gesicht", "steinwaechter" };

    /// <summary>Erlaubte Sorten je Art.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Sorten = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["faellt"] = ["zapfen", "container"],
        ["sog"] = ["welle", "schraube", "bagger"],
        ["boss"] = ["eisberg", "feuerberg", "lichtfaenger", "krake", "waechter"],
        ["tier"] = ["muraene", "kugelfisch", "barrakuda", "robbe", "hai", "maehne", "glutaal", "eisenschnecke", "spuckfisch", "viperfisch", "schleimaal", "staatsqualle", "muell", "kormoran", "wollkrabbe",
            "krebs", "feuerfisch", "rochen"],
        ["saeule"] = ["einzeln", "reihe"],
        ["gesicht"] = ["links", "rechts"],
    };

    public bool Nacht => Licht != "tag";
    public bool Tiefsee => Licht == "tiefsee";

    /// <summary>Mittlere Hoehe des Kabels ohne seine Wellen.</summary>
    public float Grund(float meter) => Gefaelle * meter;

    /// <summary>Hoehe des Kabels an einem Meter.</summary>
    public float KabelHoehe(float meter) =>
        Grund(meter) + (Wellen[0] * MathF.Sin(meter * MathF.Tau / Wellen[1])) + (Wellen[2] * MathF.Sin((meter * MathF.Tau / Wellen[3]) + 1.3f));

    /// <summary>Liest und prueft: ein fehlerhaftes Paket ist ein klarer Fehler, nie ein halber Abschnitt.</summary>
    public static Abschnitt Lesen(string json)
    {
        var a = Daten.Lesen<Abschnitt>(json);
        if (a.Laenge <= 0 || a.TempoRuhig <= 0 || a.TempoNormal <= 0 || a.Wellen.Length != 4 || a.Wellen[1] <= 0 || a.Wellen[3] <= 0)
        {
            throw new InvalidDataException("Abschnitt: Laenge, Tempo oder Wellen fehlen");
        }
        if (a.Licht is not ("tag" or "nacht" or "tiefsee"))
        {
            throw new InvalidDataException($"Abschnitt: unbekanntes Licht „{a.Licht}“");
        }
        foreach (var v in a.Vorkommen)
        {
            if (!Arten.Contains(v.Art) || v.Meter < 0 || v.Meter > a.Laenge)
            {
                throw new InvalidDataException($"Abschnitt: unbekannte Art „{v.Art}“ oder Meter {v.Meter} ausserhalb");
            }
            if (v.Art == "anker" ? v.Glieder.Length == 0 || v.Glieder.Distinct().Count() != v.Glieder.Length || v.Glieder.Any(g => g is < 0 or > Anker.OberstesGlied) : v.Glieder.Length > 0)
            {
                throw new InvalidDataException($"Abschnitt: gelbe Glieder bei Meter {v.Meter} passen nicht (nur beim Anker, jedes einmal, 0 bis {Anker.OberstesGlied})");
            }
            if (v.Art is "stroemung" or "sog" ? v.Laenge <= 0 || v.Kraft.Length != 2 : v.Laenge != 0 || (v.Art == "qualle" ? v.Kraft.Length is not (0 or 2) : v.Kraft.Length > 0))
            {
                throw new InvalidDataException($"Abschnitt: Laenge und Kraft bei Meter {v.Meter} passen nicht (beide nur bei Stroemung und Sog, Kraft auch als Drift einer Qualle)");
            }
            if (Sorten.TryGetValue(v.Art, out var sorten) ? !sorten.Contains(v.Sorte) : v.Sorte.Length > 0)
            {
                throw new InvalidDataException($"Abschnitt: Sorte „{v.Sorte}“ bei Meter {v.Meter} passt nicht zur Art „{v.Art}“");
            }
            if ((v.Vereist || v.Schwingt) && v.Art != "bruch" || v.Lenkt && v.Art != "stroemung")
            {
                throw new InvalidDataException($"Abschnitt: vereist/schwingt nur beim Bruch, lenkt nur bei der Stroemung (Meter {v.Meter})");
            }
            if (v.Fern && v.Art is not ("saeule" or "tor" or "kugel" or "gesicht"))
            {
                throw new InvalidDataException($"Abschnitt: fern gibt es nur bei Saeule, Tor, Kugel und Gesicht (Meter {v.Meter})");
            }
            if (v.Art == "knaeuel" ? v.Kabel <= 0 : v.Kabel != 0)
            {
                throw new InvalidDataException($"Abschnitt: Kabel bei Meter {v.Meter} passen nicht (nur beim Knaeuel, mindestens eins)");
            }
        }
        if (a.Vorkommen.Count(v => v.Art == "boss") > 1)
        {
            throw new InvalidDataException("Abschnitt: hoechstens ein grosser Gegner");
        }
        return a;
    }
}

/// <summary>Was nur Kulisse ist: Dichte je 100 Meter und feste Stuecke.</summary>
public sealed record Kulissenplan
{
    public int Zufall { get; init; } = 1;
    /// <summary>Farben von Wasser und Sand; ohne Angabe die des Riffs.</summary>
    public string Wasser { get; init; } = "";
    public string Sand { get; init; } = "#e0d6a4";
    /// <summary>Modell der Dampfventile: <c>ventil</c> oder <c>schlot</c>.</summary>
    public string Ventil { get; init; } = "ventil";
    /// <summary>Modell der Bohrer: <c>bohrer</c> oder <c>geroell</c>; Bild verdeckter Brueche: <c>tang</c> oder <c>rauch</c> oder <c>platte</c>; Bild der Stroemung: leer oder <c>blasen</c>.</summary>
    public string Bohrer { get; init; } = "bohrer";
    public string Versteck { get; init; } = "tang";
    public string Stroemung { get; init; } = "";
    /// <summary>Modell des Ziels am Ende des Abschnitts; ohne Angabe der Verstaerker.</summary>
    public string Ziel { get; init; } = "verstaerker";
    /// <summary>Landschaft (Bild und Ton): <c>kueste</c> (1 bis 10), <c>nordmeer</c>, <c>feuergrund</c>, <c>abgrund</c>, <c>hafen</c>, <c>stadt</c>.</summary>
    public string Landschaft { get; init; } = "kueste";
    /// <summary>Bild der Fernsicht: <c>bilder/ferne_&lt;name&gt;.png</c> (Weisung ARK-104).</summary>
    public string Ferne { get; init; } = "riff";
    public IReadOnlyDictionary<string, float> Dichte { get; init; } = new Dictionary<string, float>();
    public IReadOnlyList<Stueck> Stuecke { get; init; } = [];
}

/// <summary>Festes Kulissenstueck (Container, Fass, Wrack) mit Ort, Drehung in Grad und Farbe.</summary>
public sealed record Stueck
{
    public string Modell { get; init; } = "";
    public float Meter { get; init; }
    public float Tiefe { get; init; }
    public float Drehung { get; init; }
    /// <summary>Steht auf dem vorigen Stueck der Liste statt auf dem Boden.</summary>
    public bool Darauf { get; init; }
    /// <summary>Hoeher oder tiefer als sein Untergrund und zur Seite gekippt, in Metern und Grad.</summary>
    public float Hoehe { get; init; }
    public float Kippen { get; init; }
    public string Farbe { get; init; } = "#ffffff";
}

internal static class Daten
{
    internal static readonly JsonSerializerOptions Wie = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
    };

    public static T Lesen<T>(string json) => JsonSerializer.Deserialize<T>(json, Wie) ?? throw new InvalidDataException(typeof(T).Name + " ist leer");
}
