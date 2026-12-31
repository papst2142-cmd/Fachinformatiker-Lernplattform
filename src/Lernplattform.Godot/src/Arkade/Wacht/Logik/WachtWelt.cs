using System.Numerics;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>Weg um Hindernisse herum; im Spiel rechnet ihn Godots NavigationServer3D.</summary>
public interface IWachtWege
{
    /// <summary>Punkte bis zum Ziel (ohne den Start); leer = kein Weg.</summary>
    IReadOnlyList<Vector2> Weg(Vector2 von, Vector2 nach);
}

/// <summary>
/// Was der Spieler in einem Takt will. <c>Zeiger</c> ist der Punkt am Boden unter der Maus, <c>Gegner</c> die Nummer des Gegners darunter (0 = keiner).
/// <c>Klick</c>/<c>Halten</c> ist die linke Maustaste, <c>Schlag</c> schlaegt im Stehen (Umschalt, Controller), <c>Richtung</c> zielt ohne Maus (Stick).
/// </summary>
public readonly record struct WachtEingabe(Vector2? Zeiger = null, int Gegner = 0, bool Klick = false, bool Halten = false, bool Schlag = false,
    Vector2 Gehen = default, Vector2? Richtung = null, bool Seelenhieb = false, bool Eisenhaut = false, bool Laterne = false, bool Ausweichen = false);

public enum HeldTun { Steht, Geht, Schlaegt, Hiebt, Weicht, Faellt }

public enum AschlingTun { Wartet, Kommt, HoltAus, Erholt, Taumelt }

public enum WachtArt { Schlag, Treffer, Zerfallen, HeldGetroffen, HeldGefallen, Seele, Seelenhieb, Eisenhaut, Geheilt, Ausgewichen, ZuWenigSeelen, LebenIstVoll, HalleStill, Nachschub, Bemerkt, Tuer,
    /// <summary>Asche/Stein von einem Gegner (Wert = Asche, Nr = Stein + 1, 0 = keiner).</summary>
    Beute,
    /// <summary>Truhe geoeffnet (Nr = Ding im Raum, Wert = Asche).</summary>
    Truhe,
    /// <summary>Tasche voll: die Truhe bleibt zu (Nr = Ding).</summary>
    TascheVoll,
    /// <summary>Story-Schnipsel aufgehoben (Nr = Ding).</summary>
    Schnipsel,
    /// <summary>Am Wachfeuer angekommen: Leben voll (Wert = geheilt).</summary>
    Wachfeuer,
    /// <summary>Ein Boss holt zu einem Angriff aus; am Boden steht jetzt seine Warnung (Nr = Gefahr, Wert = Boss).</summary>
    BossHolt,
    /// <summary>Die Warnung ist abgelaufen, der Angriff trifft dort (Nr = Gefahr).</summary>
    BossSchlag,
    /// <summary>Der Gloeckner ruft Aschlinge herbei (Wert = wie viele).</summary>
    BossRuf,
    /// <summary>Ein Boss landet nach Sprung oder Sturzflug (Nr = Boss); der Engel ist danach erschoepft.</summary>
    BossLandet }

/// <summary>Was in einem Takt geschah, fuer Bild, Ton und Anzeige.</summary>
public readonly record struct WachtEreignis(WachtArt Art, Vector2 Ort, int Nr = 0, int Wert = 0);

/// <summary>Fresser (ab der Gruft): gross, langsam, haelt viel aus und taumelt nicht. Hetzer (Glutschlund): klein, schnell, schlaegt sofort zu.</summary>
public enum WachtSorte { Aschling, Fresser, Hetzer }

public sealed class Aschling
{
    public required int Nr { get; init; }
    public Vector2 Ort { get; set; }
    public Vector2 Blick { get; set; } = Vector2.UnitY;
    public Vector2 Lauf { get; set; }
    public Vector2 Stoss { get; set; }
    public int Leben { get; set; }
    public AschlingTun Tun { get; set; }
    public float Zeit { get; set; }
    public int Gruppe { get; init; }

    /// <summary>Volles Leben (waechst mit der Schwierigkeit), Schaden je Treffer, und ob es der Boss des Abschnitts ist.</summary>
    public int Voll { get; init; }
    public int Schaden { get; init; }
    public WachtSorte Sorte { get; init; }

    /// <summary>Tempo, Ausholen und Groesse gegen den Aschling; standfest = taumelt nicht.</summary>
    public WachtZahlen.ArtWerte Werte { get; init; } = Gewoehnlich;

    internal static readonly WachtZahlen.ArtWerte Gewoehnlich = new(1, 1, 1, 1, 1, false);
    public bool Boss => Art != WachtBossArt.Keiner;

    /// <summary>Welcher Boss (Keiner = ein Aschling).</summary>
    public WachtBossArt Art { get; init; }

    /// <summary>Wie breit sein Koerper ist (Meter, fuer Treffer und den Helden); ein Boss ist groesser als ein Aschling.</summary>
    public float Radius { get; init; }

    /// <summary>Wie weit seine ganze Gestalt reicht (Meter): so weit bleibt er von Festem und anderen Gegnern weg. Beim Aschling = <see cref="Radius"/>.</summary>
    public float Platz { get; init; }

    /// <summary>Was der Boss gerade tut (nur bei Bossen).</summary>
    public WachtBossTun BossTun { get; internal set; }

    /// <summary>Wie hoch er ueber dem Boden ist (Sprung, Sturzflug), fuer das Bild.</summary>
    public float Hoehe { get; internal set; }

    /// <summary>In der Luft trifft ihn nichts.</summary>
    public bool Unverwundbar => BossTun == WachtBossTun.Fliegt;
    internal float Bereit { get; set; }
    internal int Zug { get; set; }
    internal int Gerufen { get; set; }
    internal Vector2 Abflug { get; set; }
    internal int FlugGefahr { get; set; }
    internal IReadOnlyList<Vector2> Weg { get; set; } = [];
    internal int WegBei { get; set; }
    internal float WegAlter { get; set; } = 99;
}

public sealed class Seele
{
    public required int Nr { get; init; }
    public Vector2 Ort { get; set; }
    public float Alter { get; set; }
}

/// <summary>
/// Regeln der Laternenwacht ohne Grafik: die Maus fuehrt (Klick auf Boden = hingehen, auf einen Gegner = hinlaufen und schlagen, Halten wiederholt), der
/// Blick des Helden folgt immer dem Zeiger. Fester Takt, gleiche Eingaben = gleiches Ergebnis.
/// </summary>
public sealed partial class WachtWelt
{
    public const float Takt = 1 / 60f;

    /// <summary>So lange bleibt der Held nach dem Treffer noch im Schlag stehen, bevor er wieder laufen darf.</summary>
    private const float NachTreffer = 0.10f;

    private readonly IWachtWege _wege;
    private readonly List<Aschling> _gegner = [];
    private readonly List<Seele> _seelen = [];
    private readonly List<WachtEreignis> _ereignisse = [];
    private readonly Random _wuerfel;
    private IReadOnlyList<Vector2> _weg = [];
    private int _wegBei, _naechsteNr = 1, _ziel, _hiebe, _nachschub;
    private Vector2? _gehZiel, _wegZiel;
    private bool _einmal, _haltenAufGegner, _haltenAufBoden, _getroffenHat;
    private float _wegAlter, _schlagPause, _ausweichPause, _schutz, _stille, _hiebWunsch;
    private Vector2 _schlagRichtung, _ausweichRichtung;
    private readonly bool[] _scharf;
    private readonly WachtZufall _beute;
    private readonly long _startzahlBeute;
    private readonly List<int> _offen = [];
    private readonly HashSet<int> _gemeldet = [];
    private readonly Vector2? _feuer;
    private bool _amFeuerGewesen;

    /// <summary>Abstand, ab dem eine Tuer den Helden hinauslaesst; scharf wird sie erst, wenn er einmal weiter weg war (sonst ginge er beim Hereinkommen gleich wieder hinaus).</summary>
    public const float TuerNah = 0.8f, TuerScharf = 1.3f;

    public WachtZahlen Z { get; }

    /// <summary>Tasche, Zaehler, Fassungen, getragene Teile und Staerkungen (bleibt von Raum zu Raum dasselbe Ding).</summary>
    public WachtBesitz Besitz { get; }

    /// <summary>Volles Leben mit Ring und Staerkung vom Wachfeuer.</summary>
    public int LebenVoll => Z.Held.Leben + Besitz.MehrLeben;

    /// <summary>Fehlt Leben, das die Laterne heilen koennte?</summary>
    public bool KannHeilen => Leben < LebenVoll;

    /// <summary>Steht der Held nah genug am Wachfeuer, um dort Steine herauszunehmen und sich zu staerken?</summary>
    public bool AmFeuer => _feuer is { } f && Vector2.Distance(Ort, f) < FeuerNah;

    /// <summary>Wie weit das Wachfeuer weg ist (unendlich = hier gibt es keins).</summary>
    public float FeuerWeit => _feuer is { } f ? Vector2.Distance(Ort, f) : float.PositiveInfinity;

    public const float FeuerNah = 2.2f, DingNah = 1.25f;
    public WachtRaum Raum { get; }

    public Vector2 Ort { get; private set; }

    /// <summary>Wohin der Held schaut: zum Zeiger, waehrend eines Schlags zu dem, den er trifft.</summary>
    public Vector2 Blick { get; private set; } = Vector2.UnitY;

    /// <summary>Der Blick folgt gerade dem Zeiger (nicht mitten im Schlag, Hieb oder Ausweichen).</summary>
    public bool BlickFrei => Tun is HeldTun.Steht or HeldTun.Geht;
    public Vector2 Lauf { get; private set; }
    public HeldTun Tun { get; private set; }

    /// <summary>Sekunden seit Beginn von <see cref="Tun"/>.</summary>
    public float Zeit { get; private set; }
    public int Leben { get; private set; }
    public int Seelenvorrat { get; private set; }
    public float Eisen { get; private set; }
    public float Uhr { get; private set; }
    public int Besiegt { get; private set; }

    /// <summary>Fortlaufende Nummer des Schlags, damit das Bild die Schlaege abwechselt.</summary>
    public int Schlagnummer => _hiebe;
    public bool Lebt => Leben > 0;
    public IReadOnlyList<Aschling> Gegner => _gegner;
    public IReadOnlyList<Seele> Seelen => _seelen;
    public IReadOnlyList<WachtEreignis> Ereignisse => _ereignisse;

    /// <summary>Gegner, zu dem der Held gerade laeuft oder den er schlaegt (0 = keiner).</summary>
    public int Ziel => _ziel;
    public Vector2? Gehziel => _gehZiel;

    /// <summary>Was der Held von Raum zu Raum mitnimmt.</summary>
    public readonly record struct Mitnahme(int Leben, int Seelen, int Besiegt, int BossLeben = 0);

    public Mitnahme Stand => new(Leben, Seelenvorrat, Besiegt, _gegner.Find(g => g.Boss)?.Leben ?? _bossLeben);

    /// <summary>
    /// Leben des Bosses, wenn der Held mitten im Kampf hinausging (0 = noch nicht angefangen oder besiegt): er wartet so verwundet, wie er war, statt mit
    /// vollem Leben von vorn (Fund des Durchspielers).
    /// </summary>
    private int _bossLeben;

    /// <param name="mit">Leben, Seelen und Besiegte aus dem vorigen Raum (null = neuer Lauf).</param>
    /// <param name="stufe">Schwierigkeit 1 bis 30 (Abschnitt * 10 + Dungeon): Gegner halten mehr aus und treffen haerter.</param>
    /// <param name="besitz">Tasche des Helden (null = neue, leere).</param>
    /// <param name="erledigt">Dinge des Raums (Nummer in <see cref="WachtRaum.Dinge"/>), die schon geoeffnet oder aufgehoben sind.</param>
    public WachtWelt(WachtZahlen zahlen, WachtRaum raum, IWachtWege wege, int startzahl, bool ohneGegner = false, Mitnahme? mit = null, int stufe = 1, WachtBesitz? besitz = null, IReadOnlySet<int>? erledigt = null)
    {
        Besitz = besitz ?? new WachtBesitz();
        Besitz.Betreten(WachtPlan.AbschnittAus(stufe));
        _beute = WachtZufall.Aus(startzahl, stufe, 4441);
        for (var k = 0; k < raum.Dinge.Length; k++)
        {
            if (raum.Dinge[k].Teil is "truhe" or "schnipsel" && erledigt?.Contains(k) != true) { _offen.Add(k); }
            if (raum.Dinge[k].Teil == "wachfeuer") { _feuer = WachtRaum.Punkt(raum.Dinge[k].Ort); }
        }
        Stufe = Math.Clamp(stufe, 1, 30);
        (Z, Raum, _wege, _wuerfel, _startzahlBeute) = (zahlen, raum, wege, new Random(startzahl), startzahl);
        Ort = WachtRaum.Punkt(raum.Start);
        (Leben, Seelenvorrat) = (LebenVoll, zahlen.Held.SeelenStart);
        if (mit is { } m) { (Leben, Seelenvorrat, Besiegt) = (m.Leben, m.Seelen, m.Besiegt); _bossLeben = m.BossLeben; }
        _scharf = new bool[(raum.Plan?.Tueren.Count ?? 0) + (raum.Abgang is null ? 0 : 1)];
        Friedlich = ohneGegner;
        for (var g = 0; g < raum.Gruppen.Length && !ohneGegner; g++)
        {
            foreach (var p in raum.Gruppen[g]) { Neu(WachtRaum.Punkt(p), g, AschlingTun.Wartet, sorte: SorteAn(WachtRaum.Punkt(p))); }
        }
        // der Boss steht dort, wo seine ganze Gestalt Platz hat
        if (raum.Boss is { } boss && !ohneGegner)
        {
            var art = BossFuer(Stufe);
            var b = Neu(raum.FreierPlatz(WachtRaum.Punkt(boss), BossWerte(art).Platz), 999, AschlingTun.Wartet, art);
            if (_bossLeben > 0) { (b.Leben, _bossLeben) = (Math.Min(b.Voll, _bossLeben), 0); }
        }
    }

    public int Stufe { get; }

    /// <summary>Lebt der Boss des Raums noch? Dann bleibt die Treppe hinab zu.</summary>
    public bool BossLebt => _gegner.Any(g => g.Boss);

    /// <summary>Nur zum Pruefen: keine Gegner, auch kein Nachschub.</summary>
    public bool Friedlich { get; }

    /// <summary>Wer hier steht: der Bauplan nennt Fresser schon ab Dungeon 4, ab der Gruft sehen sie anders aus und kaempfen anders; im Glutschlund ist jeder vierte andere ein Hetzer.</summary>
    private WachtSorte SorteAn(Vector2 p)
    {
        var (i, j) = ((int)(p.X / WachtPlan.Zelle), (int)(p.Y / WachtPlan.Zelle));
        var abschnitt = WachtPlan.AbschnittAus(Stufe);
        if (abschnitt == 0) { return WachtSorte.Aschling; }
        if (Raum.Plan?.Dinge.Any(d => d.Art == "fresser" && d.I == i && d.J == j) == true) { return WachtSorte.Fresser; }
        return abschnitt == 2 && ((i * 5) + (j * 3)) % 4 == 0 ? WachtSorte.Hetzer : WachtSorte.Aschling;
    }

    private Aschling Neu(Vector2 ort, int gruppe, AschlingTun tun, WachtBossArt art = WachtBossArt.Keiner, WachtSorte sorte = WachtSorte.Aschling)
    {
        var w = _wuerfel.NextSingle() * MathF.Tau;
        var b = art == WachtBossArt.Keiner ? null : BossWerte(art);
        // der Boss: so viel mehr Leben wie in wacht_zahlen.json; sein Schaden ist der eines Aschlings derselben Stufe, jeder Angriff nimmt ihn mal so viel
        var s = sorte == WachtSorte.Aschling ? Aschling.Gewoehnlich : Z.Arten[sorte.ToString().ToLowerInvariant()];
        var (anstieg, dungeon) = (Z.Fuer(Stufe), ((Stufe - 1) % 10) + 1);
        var leben = (int)MathF.Round(Z.Aschling.Leben * anstieg.LebenBei(dungeon) * s.Leben * (b?.Leben ?? 1));
        var schaden = (int)MathF.Round(Z.Aschling.Schaden * anstieg.SchadenBei(dungeon) * s.Schaden);
        var a = new Aschling
        {
            Nr = _naechsteNr++, Ort = ort, Gruppe = gruppe, Leben = leben, Voll = leben, Schaden = schaden, Art = art, Sorte = sorte, Werte = s, Radius = b?.Radius ?? (Z.Aschling.Radius * s.Groesse), Platz = b?.Platz ?? Z.Aschling.Radius, Tun = tun,
            Blick = new(MathF.Sin(w), MathF.Cos(w)), Zeit = _wuerfel.NextSingle(), Bereit = b?.Pause ?? 0,
        };
        _gegner.Add(a);
        return a;
    }

    /// <summary>Nur zum Pruefen: den Helden an diese Stelle setzen.</summary>
    internal void HinstellenFuerProbe(Vector2 ort) => Ort = ort;

    /// <summary>Nur zum Pruefen: ein Gegner, der an dieser Stelle wartet.</summary>
    internal Aschling GegnerFuerProbe(Vector2 ort) => Neu(ort, 0, AschlingTun.Wartet);

    /// <summary>Nur zum Pruefen: so viel Schaden bekommt der Held im naechsten Schritt.</summary>
    internal int SchadenFuerProbe { get; set; }

    public Aschling? Finden(int nr) => nr == 0 ? null : _gegner.Find(g => g.Nr == nr);

    private void Melden(WachtArt art, Vector2 ort, int nr = 0, int wert = 0) => _ereignisse.Add(new(art, ort, nr, wert));

    /// <summary>Stellt den Held an eine Stelle (nur Proben und Tests, z. B. oben an die Podestkante fuer ARK-81 L2).</summary>
    public void Hinstellen(Vector2 ort) => Ort = Raum.Herausschieben(ort, Z.Held.Radius);

    /// <summary>
    /// „Befreien“ aus der Pause (Nico 28.12.): der Held steht wieder gleich hinter einer Tuer dieses Raums. Genommen wird die, von der die Gegner am
    /// weitesten weg sind; danach ist er einen Augenblick geschuetzt.
    /// </summary>
    public void Befreien()
    {
        Vector2[] plaetze = Raum.Plan is { } p ? [.. p.Tueren.Select(t => WachtRaum.HinterDerTuer(t))] : [WachtRaum.Punkt(Raum.Start)];
        var frei = plaetze.Where(x => Raum.Frei(x, Z.Held.Radius)).DefaultIfEmpty(Raum.FreierPlatz(WachtRaum.Punkt(Raum.Start), Z.Held.Radius));
        Ort = frei.MaxBy(x => _gegner.Count == 0 ? -Vector2.DistanceSquared(x, Ort) : _gegner.Min(g => Vector2.DistanceSquared(x, g.Ort)));
        (_gehZiel, _ziel, _landung, _schutz, _hiebWunsch) = (null, 0, null, MathF.Max(_schutz, 1), 0);
        Werden(HeldTun.Steht);
    }

    public void Schritt(in WachtEingabe e)
    {
        _ereignisse.Clear();
        Uhr += Takt;
        Zeit += Takt;
        _schlagPause -= Takt;
        _ausweichPause -= Takt;
        _schutz -= Takt;
        Eisen = MathF.Max(0, Eisen - Takt);
        if (SchadenFuerProbe > 0) { HeldVerletzen(SchadenFuerProbe, 0); SchadenFuerProbe = 0; }
        if (Lebt) { HeldSchritt(e); }
        GeschosseSchritt();
        foreach (var g in _gegner.ToList()) { GegnerSchritt(g); }
        GefahrenSchritt();
        Abstand();
        SeelenSchritt();
        if (!Friedlich && Raum.Plan is null) { NachschubSchritt(); }
        if (Lebt) { Dinge(); Tueren(); }
    }

    /// <summary>
    /// Truhe und Schnipsel: steht der Held davor, oeffnet sich die Truhe (Beute in den Besitz) bzw. hebt er den Schnipsel auf. Ist die Tasche voll
    /// und liegt ein Fundstueck in der Truhe, bleibt sie zu und meldet das einmal, bis er weggeht. Am Wachfeuer wird das Leben voll.
    /// </summary>
    private void Dinge()
    {
        foreach (var k in _offen.ToList())
        {
            var d = Raum.Dinge[k];
            var weit = Vector2.Distance(Ort, WachtRaum.Punkt(d.Ort));
            // eine Truhe auf dem Podest oeffnet nur, wer oben steht (sonst griffe man von unten ueber die Kante, und das Podest haette keinen Zweck)
            if (weit > DingNah + d.Radius || !Raum.GleicheHoehe(Ort, WachtRaum.Punkt(d.Ort))) { _gemeldet.Remove(k); continue; }
            if (d.Teil == "schnipsel") { _offen.Remove(k); Melden(WachtArt.Schnipsel, Ort, k); continue; }
            var b = WachtBeute.Truhe(WachtZufall.Aus(_startzahlBeute, k, 31), Stufe);
            if (b.Fund is { } f && !Besitz.Aufnehmen(f))
            {
                if (_gemeldet.Add(k)) { Melden(WachtArt.TascheVoll, Ort, k); }
                continue;
            }
            _offen.Remove(k);
            Besitz.AscheDazu(b.Asche);
            if (b.Stein is { } s) { Besitz.SteinDazu(s); }
            Zuletzt = b;
            Melden(WachtArt.Truhe, WachtRaum.Punkt(d.Ort), k, b.Asche);
        }
        if (AmFeuer && !_amFeuerGewesen)
        {
            _amFeuerGewesen = true;
            var heilt = LebenVoll - Leben;
            Leben = LebenVoll;
            Melden(WachtArt.Wachfeuer, Ort, 0, heilt);
        }
        if (!AmFeuer && _feuer is { } f2 && Vector2.Distance(Ort, f2) > FeuerNah + 2) { _amFeuerGewesen = false; }
    }

    /// <summary>Was die zuletzt geoeffnete Truhe enthielt (fuer die Anzeige).</summary>
    public WachtBeute.Teil? Zuletzt { get; private set; }

    /// <summary>Noch geschlossene Truhen und liegende Schnipsel (Nummern in <see cref="WachtRaum.Dinge"/>).</summary>
    public IReadOnlyList<int> Offen => _offen;

    /// <summary>
    /// Steht der Held an einer scharfen Tuer, meldet die Welt <see cref="WachtArt.Tuer"/> mit ihrer Nummer; das Spiel wechselt dann den Raum.
    /// Nummer = Zahl der Tueren: die Treppe hinab (beim Boss erst, wenn er gefallen ist).
    /// </summary>
    private void Tueren()
    {
        for (var t = 0; t < _scharf.Length; t++)
        {
            if (t == _scharf.Length - 1 && Raum.Abgang is not null && BossLebt) { continue; }
            var weit = Vector2.Distance(Ort, Raum.TuerOrt(t));
            if (weit > TuerScharf) { _scharf[t] = true; }
            else if (_scharf[t] && weit < TuerNah && WillHinaus(t)) { _scharf[t] = false; Melden(WachtArt.Tuer, Ort, t); }
        }
    }

    /// <summary>
    /// Durch eine Tuer geht nur, wer selbst zu ihr hin laeuft oder rollt. Wer dort kaempft und dabei an die Schwelle gedraengt wird, bleibt im Raum: vorher
    /// stand er ploetzlich nebenan, und der Kampf begann von vorn (Fund des Durchspielers).
    /// </summary>
    private bool WillHinaus(int t)
    {
        if (_ziel != 0 || Tun is not (HeldTun.Geht or HeldTun.Weicht)) { return false; }
        // wer dem Boss ausweicht, will nicht fliehen: rollte er dabei durch die Tuer, stuende der Boss danach mit vollem Leben da (Fund des Durchspielers)
        if (Tun == HeldTun.Weicht && _gegner.Any(g => g.Boss && g.Tun != AschlingTun.Wartet)) { return false; }
        if (t == Raum.Plan!.Tueren.Count) { return true; }
        // mit einem Ziel im Raum laeuft er an der Tuer vorbei, nur ein Klick auf die Tuer fuehrt hinaus
        if (_gehZiel is { } z) { return Vector2.Distance(z, Raum.TuerOrt(t)) < TuerScharf; }
        var (di, dj) = WachtGenerator.Schritt(Raum.Plan.Tueren[t].Seite);
        var hin = Tun == HeldTun.Weicht ? _ausweichRichtung : _gehRichtung;
        return Vector2.Dot(hin, new Vector2(di, dj)) > 0.3f;
    }

    private Vector2 _gehRichtung;

    /// <summary>
    /// Ein Schritt oder Schubs: nie dorthin, wohin man von hier nicht auf gerader Linie kommt. Beim Schieben gegen eine Saeule sucht
    /// <see cref="WachtRaum.Herausschieben"/> die naechste freie Stelle, und die lag auch einmal in einer geschlossenen Tasche hinter der Saeule: nach dem
    /// Bosskampf kam der Held dort nicht mehr heraus (Fund des Durchspielers).
    /// </summary>
    private static Vector2 Schieben(WachtRaum raum, Vector2 von, Vector2 nach, float radius)
    {
        // die ungenaue 0,015 laesst das Entlanggleiten an runden Saeulen zu
        bool Geht(Vector2 p) => raum.Frei(p, radius - 1.5e-3f) && raum.FreieLinie(von, p, radius - 0.015f);
        var frei = raum.Herausschieben(nach, radius);
        if (Geht(frei) || !raum.Frei(von, radius * 0.5f)) { return frei; }
        // im Winkel zwischen Saeule und Kante: seitlich daran entlang, sonst bliebe er dort stecken
        var hin = nach - von;
        foreach (var grad in (ReadOnlySpan<float>)[20, -20, 40, -40, 60, -60, 80, -80])
        {
            var (sin, cos) = MathF.SinCos(grad * MathF.PI / 180);
            var p = von + (new Vector2((hin.X * cos) - (hin.Y * sin), (hin.X * sin) + (hin.Y * cos)) * cos);
            if (Geht(p)) { return p; }
        }
        return von;
    }

    // ---------- Held ----------

    private void HeldSchritt(in WachtEingabe e)
    {
        Auftrag(e);
        var frueher = Ort;
        Blicken(e);
        if (e.Ausweichen && Tun != HeldTun.Weicht && _ausweichPause <= 0) { Ausweichen(e); }
        if (Tun != HeldTun.Weicht) { Sofort(e); }
        _hiebWunsch = e.Seelenhieb ? 0.35f : _hiebWunsch - Takt;
        switch (Tun)
        {
            case HeldTun.Weicht:
                // vom Podest aus rollt er ueber die Kante hinab (ARK-81 L2); unten halten die Kanten wie bisher
                var schritt = Z.Held.AusweichWeg / Z.Held.AusweichDauer * Takt;
                if (_landung is null)
                {
                    Ort = Schieben(_vonOben && Raum.OhneKanten is { } frei ? frei : Raum, Ort, Ort + (_ausweichRichtung * schritt), Z.Held.Radius);
                    if (Zeit < Z.Held.AusweichDauer) { break; }
                    _landung = Landung();
                }
                // endet die Rolle auf der Kante, rollt er noch ganz hinueber: halb darauf hielte ihn die Kante von beiden Seiten fest (Nico 28.12.)
                Ort = Vector2.Distance(Ort, _landung.Value) <= schritt ? _landung.Value : Ort + (Vector2.Normalize(_landung.Value - Ort) * schritt);
                if (Ort == _landung) { Werden(HeldTun.Steht); }
                break;
            case HeldTun.Schlaegt:
                if (!_getroffenHat && Zeit >= Waffe.TrifftNach) { _getroffenHat = true; Treffen(); }
                if (Zeit >= Waffe.TrifftNach + NachTreffer) { Werden(HeldTun.Steht); }
                break;
            case HeldTun.Hiebt:
                if (!_getroffenHat && Zeit >= Z.Seelenhieb.TrifftNach) { _getroffenHat = true; Rundumhieb(); }
                if (Zeit >= Z.Seelenhieb.Dauer) { Werden(HeldTun.Steht); }
                break;
            default:
                if (_hiebWunsch > 0) { _hiebWunsch = 0; if (Hieben()) { break; } }
                if (e.Schlag) { _gehZiel = null; _ziel = 0; if (_schlagPause <= 0) { Schlagen(e.Zeiger is { } z && Vector2.Distance(z, Ort) > 0.1f ? z - Ort : Blick); } Gehen(Vector2.Zero); break; }
                Laufen(e);
                break;
        }
        Lauf = (Ort - frueher) / Takt;
    }

    /// <summary>Gegenprobe zur Tuerprobe: ein Ziel hinter der Tuer ist wie bis Testprogramm 8 nur ein Punkt hinter der Mauer.</summary>
    internal bool WieTestprogramm8 { get; init; }

    /// <summary>Klick und Halten in ein Ziel uebersetzen: Gegner oder Punkt am Boden.</summary>
    private void Auftrag(in WachtEingabe e)
    {
        if (e.Schlag) { return; }
        if (e.Klick)
        {
            (_ziel, _gehZiel) = (e.Gegner, e.Gegner == 0 ? e.Zeiger : null);
            (_haltenAufGegner, _haltenAufBoden, _einmal) = (e.Gegner != 0, e.Gegner == 0, true);
        }
        if (!e.Halten) { (_haltenAufGegner, _haltenAufBoden) = (false, false); }
        if (_haltenAufBoden && e.Zeiger is { } z) { _gehZiel = z; }
        if (_gehZiel is { } auf) { _gehZiel = !WieTestprogramm8 && Raum.TuerDahinter(Ort, auf) is { } tuer ? Raum.TuerOrt(tuer) : Davor(auf, e.Klick); }
        if (_haltenAufGegner)
        {
            _einmal = true;
            // der Gegner ist besiegt, die Taste noch gedrueckt: weiter mit dem naechsten unter oder dicht neben dem Zeiger
            if (_ziel == 0)
            {
                _ziel = e.Gegner != 0 ? e.Gegner : e.Zeiger is { } p && _gegner.Where(g => Vector2.Distance(g.Ort, p) < 1.6f).MinBy(g => Vector2.DistanceSquared(g.Ort, p)) is { } nah ? nah.Nr : 0;
            }
        }
        if (e.Gehen.LengthSquared() > 0.01f) { (_ziel, _gehZiel) = (0, null); }
    }

    /// <summary>
    /// Klick auf eine Truhe oder ein anderes festes Ding: hingehen heisst davor treten, und zwar auf derselben Hoehe. Ohne das lag das Ziel fuer eine Truhe
    /// auf dem Podest manchmal unten jenseits der Kante, und der Held blieb stehen (Fund des Durchspielers).
    /// </summary>
    private Vector2 Davor(Vector2 z, bool neu)
    {
        var nr = Array.FindIndex(Raum.Dinge, d => d.Radius > 0 && Vector2.Distance(WachtRaum.Punkt(d.Ort), z) < d.Radius + Z.Held.Radius);
        if (nr < 0) { _davorDing = -1; return z; }
        if (nr == _davorDing && !neu) { return _davor; }
        var ding = Raum.Dinge[nr];
        var (mitte, weit) = (WachtRaum.Punkt(ding.Ort), ding.Radius + Z.Held.Radius + 0.05f);
        _davorDing = nr;
        _davor = z;
        foreach (var p in Enumerable.Range(0, 48).Select(k => mitte + (new Vector2(MathF.Cos(k * MathF.Tau / 24), MathF.Sin(k * MathF.Tau / 24)) * (weit + (k / 24 * 0.5f))))
            .Where(p => Raum.Frei(p, Z.Held.Radius) && Raum.GleicheHoehe(p, mitte)).OrderBy(p => Vector2.DistanceSquared(p, z) + (0.25f * Vector2.DistanceSquared(p, Ort))))
        {
            // nur wo man auch hinkommt: die Truhe kann das Podest in zwei Teile trennen
            if (!Raum.FreieLinie(Ort, p, Z.Held.Radius) && (_wege.Weg(Ort, p) is not { Count: > 0 } weg || Vector2.Distance(weg[^1], p) > 0.3f)) { continue; }
            _davor = p;
            break;
        }
        return _davor;
    }

    private int _davorDing = -1;
    private Vector2 _davor;

    private void Blicken(in WachtEingabe e)
    {
        if (Tun is HeldTun.Schlaegt) { Blick = _schlagRichtung; return; }
        if (Tun is HeldTun.Weicht) { return; }
        Vector2? hin = Finden(e.Gegner) is { } g ? g.Ort - Ort : e.Zeiger is { } z ? z - Ort : e.Richtung ?? (e.Gehen.LengthSquared() > 0.01f ? e.Gehen : null);
        // genau auf der eigenen Stelle hat der Zeiger keine Richtung
        if (hin is { } h && h.Length() > (e.Zeiger is null ? 0.01f : 0.12f)) { Blick = Vector2.Normalize(h); }
    }

    /// <summary>Heilen und Eisenhaut wirken sofort, auch mitten im Laufen oder Schlagen.</summary>
    private void Sofort(in WachtEingabe e)
    {
        // mit vollem Leben gibt es nichts zu heilen, dann bleiben auch die Seelen (Nico 28.12.2026)
        if (e.Laterne && !KannHeilen) { Melden(WachtArt.LebenIstVoll, Ort); }
        else if (e.Laterne && Bezahlen(Z.Laterne.Seelen))
        {
            var heilt = Math.Min(Z.Laterne.Heilt + Besitz.MehrHeilung, LebenVoll - Leben);
            Leben += heilt;
            Melden(WachtArt.Geheilt, Ort, 0, heilt);
        }
        if (e.Eisenhaut && Bezahlen(Z.Eisenhaut.Seelen)) { Eisen = Z.Eisenhaut.Dauer + Besitz.Gabe(WachtGabe.Standhaft); Melden(WachtArt.Eisenhaut, Ort); }
    }

    private bool Hieben()
    {
        if (!Bezahlen(Z.Seelenhieb.Seelen)) { return false; }
        (_gehZiel, _ziel, _getroffenHat) = (null, 0, false);
        Werden(HeldTun.Hiebt);
        return true;
    }

    private bool Bezahlen(int seelen)
    {
        if (Seelenvorrat < seelen) { Melden(WachtArt.ZuWenigSeelen, Ort, 0, seelen); return false; }
        Seelenvorrat -= seelen;
        return true;
    }

    private void Laufen(in WachtEingabe e)
    {
        if (Finden(_ziel) is { } g)
        {
            var ab = g.Ort - Ort;
            if (InReichweite(g))
            {
                Gehen(Vector2.Zero);
                if (_einmal && _schlagPause <= 0) { Schlagen(ab); _einmal = false; if (!_haltenAufGegner) { _ziel = 0; } }
                return;
            }
            Folgen(g.Ort);
            return;
        }
        _ziel = 0;
        if (_gehZiel is { } z)
        {
            z = Raum.Herausschieben(z, Z.Held.Radius);
            if (Vector2.Distance(z, Ort) < 0.12f) { if (!_haltenAufBoden) { _gehZiel = null; } Gehen(Vector2.Zero); return; }
            Folgen(z);
            return;
        }
        Gehen(e.Gehen.Length() > 1 ? Vector2.Normalize(e.Gehen) : e.Gehen);
    }

    private void Folgen(Vector2 ziel)
    {
        _wegAlter += Takt;
        if (Raum.FreieLinie(Ort, ziel, Z.Held.Radius)) { (_weg, _wegBei, _wegZiel) = ([ziel], 0, ziel); }
        else if (_wegZiel is not { } alt || _weg.Count == 0 || (_wegAlter > 0.12f && Vector2.Distance(alt, ziel) > 0.2f) || _wegBei >= _weg.Count) { (_weg, _wegBei, _wegZiel, _wegAlter) = (_wege.Weg(Ort, ziel), 0, ziel, 0); }
        while (_wegBei < _weg.Count - 1 && Vector2.Distance(_weg[_wegBei], Ort) < 0.15f) { _wegBei++; }
        if (_wegBei >= _weg.Count) { Gehen(Vector2.Zero); _gehZiel = null; return; }
        var hin = _weg[_wegBei] - Ort;
        var weit = hin.Length();
        // im letzten Schritt genau ankommen statt um das Ziel zu zittern
        Gehen(weit < 1e-3f ? Vector2.Zero : hin / weit * MathF.Min(1, weit / (Z.Held.Tempo * Besitz.Tempo * Takt)));
        if (_wegBei == _weg.Count - 1 && weit < 0.1f && Vector2.Distance(Ort, ziel) > 0.3f && !_haltenAufBoden) { _gehZiel = null; }
    }

    private void Gehen(Vector2 richtung)
    {
        _gehRichtung = richtung;
        Ort = Schieben(Raum, Ort, Ort + (richtung * (Z.Held.Tempo * Besitz.Tempo * Takt)), Z.Held.Radius);
        var tun = richtung.LengthSquared() > 1e-4f ? HeldTun.Geht : HeldTun.Steht;
        if (Tun is HeldTun.Steht or HeldTun.Geht && Tun != tun) { Werden(tun); }
    }

    private void Werden(HeldTun tun) => (Tun, Zeit) = (tun, 0);

    /// <summary>Begann das Ausweichen oben auf dem Podest (dann darf die Rolle ueber die Kante hinab)?</summary>
    private bool _vonOben;

    private void Ausweichen(in WachtEingabe e)
    {
        var hin = e.Gehen.LengthSquared() > 0.01f ? e.Gehen : e.Zeiger is { } z && Vector2.Distance(z, Ort) > 0.12f ? z - Ort : Blick;
        _ausweichRichtung = Blick = Vector2.Normalize(hin);
        _ausweichPause = Z.Held.AusweichPause * (1 - (Besitz.Gabe(WachtGabe.Flink) / 100f));
        (_gehZiel, _ziel) = (null, 0);
        (_vonOben, _landung) = (Raum.Hoehe(Ort) >= WachtRaum.Podest, null);
        Werden(HeldTun.Weicht);
        Melden(WachtArt.Ausgewichen, Ort);
    }

    /// <summary>Wo die Rolle endet: hier, oder die naechste Stelle vor oder hinter ihm, an der er mit seiner ganzen Breite frei steht.</summary>
    private Vector2? _landung;

    private Vector2 Landung()
    {
        var r = Z.Held.Radius;
        if (Raum.Frei(Ort, r - 1.5e-3f) || Raum.OhneKanten is not { } frei) { return Ort; }
        bool Geht(Vector2 p) => Raum.Frei(p, r) && frei.FreieLinie(Ort, p, r - 0.015f);
        for (var weit = 0.03f; weit < 1; weit += 0.03f)
        {
            if (Ort + (_ausweichRichtung * weit) is var vor && Geht(vor)) { return vor; }
            if (Ort - (_ausweichRichtung * weit) is var zurueck && Geht(zurueck)) { return zurueck; }
        }
        return Raum.FreierPlatz(Ort, r, Geht);
    }

    private void Schlagen(Vector2 richtung)
    {
        _schlagRichtung = Blick = Vector2.Normalize(richtung);
        _schlagPause = Waffe.Alle;
        _getroffenHat = false;
        _hiebe++;
        Werden(HeldTun.Schlaegt);
        Melden(WachtArt.Schlag, Ort, _hiebe);
    }

    /// <summary>Die Waffe trifft einen: den naechsten, der vor der Klinge steht. Eine Schusswaffe schickt jetzt ihr Geschoss los.</summary>
    private void Treffen()
    {
        if (Waffe.Geschoss is { } s) { Schiessen(s); return; }
        var halb = MathF.Cos(Waffe.Winkel * MathF.PI / 180);
        bool Davor(Aschling g) => !g.Unverwundbar && (g.Ort - Ort) is var ab && ab.Length() <= Waffe.Reichweite + g.Radius + 0.35f && (ab.Length() < 0.2f || Vector2.Dot(Vector2.Normalize(ab), _schlagRichtung) >= halb);
        if (_gegner.Where(Davor).MinBy(g => Vector2.DistanceSquared(g.Ort, Ort + (_schlagRichtung * 0.8f))) is { } g)
        {
            var schaden = Waffe.Schaden + Besitz.MehrSchaden;
            // Rundschlag: die Klinge geht weiter und trifft den naechsten daneben
            var zweiter = Besitz.Gabe(WachtGabe.Rundschlag) > 0 ? _gegner.Where(n => n != g && Davor(n)).MinBy(n => Vector2.DistanceSquared(n.Ort, Ort + (_schlagRichtung * 0.8f))) : null;
            Verletzen(g, schaden, Z.Aschling.Stoss);
            if (zweiter is not null) { Verletzen(zweiter, Anteil(schaden, WachtGabe.Rundschlag), Z.Aschling.Stoss * 0.6f); }
        }
    }

    private int Anteil(int schaden, WachtGabe gabe) => (int)MathF.Ceiling(schaden * Besitz.Gabe(gabe) / 100f);

    private void Rundumhieb()
    {
        Melden(WachtArt.Seelenhieb, Ort);
        foreach (var g in _gegner.Where(g => !g.Unverwundbar && Vector2.Distance(g.Ort, Ort) <= Z.Seelenhieb.Radius + g.Radius).ToList()) { Verletzen(g, Z.Seelenhieb.Schaden + Besitz.MehrSchaden, Z.Seelenhieb.Stoss); }
    }

    private void Verletzen(Aschling g, int schaden, float stoss)
    {
        // erschoepft nach dem Sturzflug nimmt der Engel doppelten Schaden: das ist das Fenster, das der Kampf zeigt
        if (g.BossTun == WachtBossTun.Erschoepft) { schaden *= 2; }
        g.Leben -= schaden;
        var weg = g.Ort - Ort;
        g.Stoss = (weg.Length() < 0.01f ? Blick : Vector2.Normalize(weg)) * (g.Boss ? stoss * 0.1f : stoss);
        // ein Boss taumelt nicht, sonst liesse er sich durch Schlagen festhalten
        if (!g.Boss && !g.Werte.Standfest) { (g.Tun, g.Zeit) = (AschlingTun.Taumelt, 0); }
        Melden(WachtArt.Treffer, g.Ort, g.Nr, schaden);
        Wecken(g.Gruppe);
        if (g.Leben > 0) { return; }
        _gegner.Remove(g);
        if (g.Boss) { _gefahren.Clear(); }
        if (_ziel == g.Nr) { _ziel = 0; }
        Besiegt++;
        _seelen.Add(new Seele { Nr = _naechsteNr++, Ort = Raum.Herausschieben(g.Ort + (Vector2.Normalize(g.Stoss) * 0.5f), 0.3f) });
        if (Besitz.Gabe(WachtGabe.Seelenruf) is > 0 and var jeder && Besiegt % jeder == 0) { _seelen.Add(new Seele { Nr = _naechsteNr++, Ort = Raum.Herausschieben(g.Ort - (Vector2.Normalize(g.Stoss) * 0.3f), 0.3f) }); }
        if (Lebt) { Leben = Math.Min(LebenVoll, Leben + (LebenVoll * Besitz.Gabe(WachtGabe.Lebensglut) / 100)); }
        Melden(WachtArt.Zerfallen, g.Ort, g.Nr);
        var beute = g.Boss ? WachtBeute.Boss(_beute, Stufe) : WachtBeute.Aschling(_beute, Stufe, g.Sorte == WachtSorte.Fresser);
        Besitz.AscheDazu(beute.Asche);
        if (beute.Stein is { } stein) { Besitz.SteinDazu(stein); }
        // das Fundstueck des Bosses: in die Tasche, sonst zu Asche (es darf nie still verloren gehen)
        if (beute.Fund is { } fund && !Besitz.Aufnehmen(fund)) { Besitz.AscheDazu(fund.Asche); }
        Melden(WachtArt.Beute, g.Ort, beute.Stein is { } st ? (int)st + 1 : 0, beute.Asche);
        if (_gegner.Count == 0) { _stille = 0; Melden(WachtArt.HalleStill, g.Ort); }
    }

    // ---------- Aschlinge ----------

    private void Wecken(int gruppe)
    {
        foreach (var g in _gegner.Where(g => g.Gruppe == gruppe && g.Tun == AschlingTun.Wartet)) { (g.Tun, g.Zeit) = (AschlingTun.Kommt, 0); }
    }

    private void GegnerSchritt(Aschling g)
    {
        var a = Z.Aschling;
        g.Zeit += Takt;
        var frueher = g.Ort;
        if (g.Stoss.LengthSquared() > 0.01f)
        {
            g.Ort = Schieben(Raum, g.Ort, g.Ort + (g.Stoss * Takt), g.Platz);
            g.Stoss *= MathF.Exp(-9 * Takt);
        }
        var hin = Ort - g.Ort;
        var weit = hin.Length();
        var nah = (a.Reichweite * g.Werte.Groesse) + Z.Held.Radius + g.Radius;
        if (g.Boss && g.Tun != AschlingTun.Wartet) { BossSchritt(g, hin, weit); g.Lauf = (g.Ort - frueher) / Takt; return; }
        switch (g.Tun)
        {
            case AschlingTun.Wartet:
                if (Lebt && weit < a.Sieht && Raum.FreieLinie(g.Ort, Ort, 0)) { Melden(WachtArt.Bemerkt, g.Ort, g.Nr); Wecken(g.Gruppe); }
                break;
            case AschlingTun.Kommt:
                if (!Lebt) { break; }
                if (weit <= nah) { g.Blick = Drehen(g.Blick, hin, 12); if (g.Zeit > 0.15f) { (g.Tun, g.Zeit) = (AschlingTun.HoltAus, 0); } break; }
                GegnerFolgt(g);
                break;
            case AschlingTun.HoltAus:
                g.Blick = Drehen(g.Blick, hin, 3);
                if (g.Zeit < a.HoltAus * g.Werte.HoltAus) { break; }
                if (Lebt && weit <= nah + 0.25f && Vector2.Dot(g.Blick, Vector2.Normalize(hin)) > 0.5f) { HeldVerletzen(g.Schaden, g.Nr); }
                (g.Tun, g.Zeit) = (AschlingTun.Erholt, 0);
                break;
            case AschlingTun.Erholt: if (g.Zeit >= a.Erholt) { (g.Tun, g.Zeit) = (AschlingTun.Kommt, 0); } break;
            case AschlingTun.Taumelt: if (g.Zeit >= a.Taumelt) { (g.Tun, g.Zeit) = (AschlingTun.Kommt, 0); } break;
        }
        g.Lauf = g.Tun == AschlingTun.Kommt ? (g.Ort - frueher) / Takt : Vector2.Zero;
    }

    /// <summary>Ab hier (Meter) verteilen sich Aschlinge um den Helden, jeder braucht so viel Bogen (rund 50 Grad).</summary>
    private const float Umringen = 3.6f, Platz = 0.88f;

    private float Seite(Aschling g) => MathF.Atan2(g.Ort.Y - Ort.Y, g.Ort.X - Ort.X);

    private void GegnerFolgt(Aschling g, float tempo = 0)
    {
        var r = g.Platz;
        g.WegAlter += Takt;
        if (Raum.FreieLinie(g.Ort, Ort, r)) { (g.Weg, g.WegBei) = ([Ort], 0); }
        else if (g.WegAlter > 0.4f || g.WegBei >= g.Weg.Count) { (g.Weg, g.WegBei, g.WegAlter) = (_wege.Weg(g.Ort, Ort), 0, 0); }
        while (g.WegBei < g.Weg.Count - 1 && Vector2.Distance(g.Weg[g.WegBei], g.Ort) < 0.2f) { g.WegBei++; }
        if (g.WegBei >= g.Weg.Count) { return; }
        var hin = g.Weg[g.WegBei] - g.Ort;
        if (hin.Length() < 0.01f) { return; }
        hin = Vector2.Normalize(hin);
        // nah am Helden sucht sich jeder einen freien Platz rund um ihn, statt sich mit den anderen auf einer Seite uebereinander zu draengen
        if (Vector2.Distance(g.Ort, Ort) < Umringen)
        {
            var w = Seite(g);
            var weg = 0f;
            foreach (var n in _gegner)
            {
                if (n.Nr == g.Nr || Vector2.Distance(n.Ort, Ort) > Umringen) { continue; }
                var ab = MathF.IEEERemainder(w - Seite(n), MathF.Tau);
                if (MathF.Abs(ab) < Platz) { weg += (ab == 0 ? g.Nr > n.Nr : ab > 0) ? Platz - MathF.Abs(ab) : MathF.Abs(ab) - Platz; }
            }
            if (MathF.Abs(weg) > 0.05f)
            {
                // im Bogen um den Helden herum, dabei naeher heran
                w += Math.Clamp(weg, -0.9f, 0.9f);
                var ziel = Ort + (new Vector2(MathF.Cos(w), MathF.Sin(w)) * MathF.Max(1.5f, Vector2.Distance(g.Ort, Ort) * 0.85f));
                if (Raum.FreieLinie(g.Ort, ziel, r) && Vector2.Distance(ziel, g.Ort) > 0.05f) { hin = Vector2.Normalize(ziel - g.Ort); }
            }
        }
        g.Blick = Drehen(g.Blick, hin, 9);
        g.Ort = Schieben(Raum, g.Ort, g.Ort + (hin * ((tempo > 0 ? tempo : Z.Aschling.Tempo * g.Werte.Tempo) * Takt)), r);
    }

    private static Vector2 Drehen(Vector2 blick, Vector2 hin, float tempo)
    {
        if (hin.LengthSquared() < 1e-6f) { return blick; }
        var (von, nach) = (MathF.Atan2(blick.X, blick.Y), MathF.Atan2(hin.X, hin.Y));
        var w = von + Math.Clamp(MathF.IEEERemainder(nach - von, MathF.Tau), -tempo * Takt, tempo * Takt);
        return new(MathF.Sin(w), MathF.Cos(w));
    }

    private void HeldVerletzen(int schaden, int von)
    {
        if (Tun == HeldTun.Weicht || _schutz > 0) { return; }
        schaden = Besitz.Abwehren(schaden);
        if (Eisen > 0) { schaden = (int)MathF.Ceiling(schaden * Z.Eisenhaut.Anteil); }
        Leben = Math.Max(0, Leben - schaden);
        _schutz = Z.Held.SchutzNachTreffer;
        Melden(WachtArt.HeldGetroffen, Ort, von, schaden);
        if (Finden(von) is { Unverwundbar: false } wer && Besitz.Gabe(WachtGabe.Dornen) > 0) { Verletzen(wer, Anteil(Waffe.Schaden + Besitz.MehrSchaden, WachtGabe.Dornen), 0.5f); }
        if (Leben > 0) { return; }
        (_gehZiel, _ziel, Lauf) = (null, 0, Vector2.Zero);
        Werden(HeldTun.Faellt);
        Melden(WachtArt.HeldGefallen, Ort);
    }

    /// <summary>Niemand steht im anderen: Aschlinge weichen einander und dem Helden aus, der Held ist der schwerere.</summary>
    private void Abstand()
    {
        for (var i = 0; i < _gegner.Count; i++)
        {
            // wer in der Luft ist, schiebt niemanden
            if (_gegner[i].Unverwundbar) { continue; }
            for (var k = i + 1; k < _gegner.Count; k++)
            {
                if (_gegner[k].Unverwundbar) { continue; }
                var ab = _gegner[k].Ort - _gegner[i].Ort;
                var fehlt = _gegner[i].Platz + _gegner[k].Platz + 0.25f - ab.Length();
                if (fehlt <= 0) { continue; }
                var hin = ab.Length() < 1e-3f ? new Vector2(1, 0) : Vector2.Normalize(ab);
                // der schwerere Boss wird kaum geschoben
                var (wi, wk) = (_gegner[i].Boss ? 0.05f : 0.25f, _gegner[k].Boss ? 0.05f : 0.25f);
                _gegner[i].Ort = Schieben(Raum, _gegner[i].Ort, _gegner[i].Ort - (hin * (fehlt * wi)), _gegner[i].Platz);
                _gegner[k].Ort = Schieben(Raum, _gegner[k].Ort, _gegner[k].Ort + (hin * (fehlt * wk)), _gegner[k].Platz);
            }
            if (Tun == HeldTun.Weicht || !Lebt) { continue; }
            var g = _gegner[i];
            var r = g.Radius;
            var zum = g.Ort - Ort;
            var eng = Z.Held.Radius + r + 0.22f - zum.Length();
            if (eng <= 0) { continue; }
            var raus = zum.Length() < 1e-3f ? Blick : Vector2.Normalize(zum);
            // gegen einen Aschling ist der Held der schwerere, gegen einen Boss der leichtere
            var (gw, hw) = g.Boss ? (0.1f, 0.6f) : (0.6f, 0.2f);
            g.Ort = Schieben(Raum, g.Ort, g.Ort + (raus * (eng * gw)), g.Platz);
            Ort = Schieben(Raum, Ort, Ort - (raus * (eng * hw)), Z.Held.Radius);
        }
    }

    // ---------- Seelen und Nachschub ----------

    private void SeelenSchritt()
    {
        for (var i = _seelen.Count - 1; i >= 0; i--)
        {
            var s = _seelen[i];
            s.Alter += Takt;
            var ab = Ort - s.Ort;
            if (!Lebt || Seelenvorrat >= Z.Held.SeelenGrenze || s.Alter < 0.35f) { continue; }
            if (ab.Length() < Z.SeeleNehmen) { _seelen.RemoveAt(i); Seelenvorrat++; Melden(WachtArt.Seele, s.Ort, s.Nr); }
            else if (ab.Length() < Z.SeeleAnziehen) { s.Ort += Vector2.Normalize(ab) * (7 * Takt); }
        }
    }

    private void NachschubSchritt()
    {
        if (_gegner.Count > 0 || !Lebt) { return; }
        _stille += Takt;
        if (_stille < Raum.NachschubPause) { return; }
        var n = Raum.Nachschub[Math.Min(_nachschub++, Raum.Nachschub.Length - 1)];
        var tor = WachtRaum.Punkt(Raum.Tor);
        for (var i = 0; i < n; i++) { Neu(Raum.Herausschieben(tor + new Vector2(0.4f + (0.9f * (i / 3)), ((i % 3) - 1) * 0.95f), Z.Aschling.Radius), 100 + _nachschub, AschlingTun.Kommt); }
        Melden(WachtArt.Nachschub, tor, 0, n);
    }
}
