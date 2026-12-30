namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Eingabe eines Rechenschritts. <c>Springen</c>, <c>Aktion</c> und <c>Waffe</c> wirken beim Druecken, <c>Schiessen</c> solange gehalten.
/// <c>Ziel</c> = freie Zielrichtung der Maus oder des rechten Sticks im Bogenmaß (0 = rechts, nach oben positiv); null = geradeaus oder mit <c>Hoch</c> schraeg.
/// </summary>
public readonly record struct Eingabe(float X, bool Hoch, bool Springen, bool Schiessen, bool Aktion, bool Waffe, float? Ziel = null);

public enum Was
{
    Sprung, Doppelsprung, Landung, Schuss, GegnerLaedt, GegnerSchuss, GegnerTreffer, GegnerAus, Kopfsprung, PingFaengt, PingVoll, Getroffen,
    Sturz, Zurueckgesetzt, Zelle, Herz, Karte, Truhe, Waffe, Ping, Pult, Ziel, Spruch, Aufprall,
    Rutschen, Stampfen, Stampfer, Explosion, Bricht, TorAuf,
    Bemerkt, Presse, Abprall, RieseWach, RieseScharrt, RieseRennt, RiesePrallt, RieseTreffer, RieseAus,
    StrahlLaedt, Strahl, AugeSinkt, KlappeTreffer, KlappeAuf, PingGetroffen,
    Dampf, PingGestoert, PingFrei, KolossHebt, KolossStampft, BeinTreffer, KolossKniet, ArmZielt, ArmSchlaegt, SicherungAus, NullAus,
    Wissen,
    Sonnensturm, Meteor, BitWechsel, Knopf, Farbe, Umkehr, Schleife, Blume, PaketZerfaellt, WagenAb, GreiferTreffer,
}

/// <summary>Was im letzten Schritt geschah (fuer Bild und Ton).</summary>
public readonly record struct Ereignis(Was Was, float X, float Y, int Nr = 0);

public sealed class Schuss
{
    public float X, Y, Vx, Vy, Rest;
    public bool Eigen, Bricht, Bremst, AufPing;
    public int Schaden;

    public Schuss Kopie() => (Schuss)MemberwiseClone();
}

public sealed class Gegner(GegnerAngabe a)
{
    public GegnerAngabe Angabe { get; } = a;
    public float X = (a.Von + a.Bis) / 2, Y = a.Y;
    public int Richtung = -1;
    public int Leben;
    public bool Aus;

    /// <summary>Wie weit ein gehender Gegner (<see cref="Geht"/>) mit seiner Mitte kommt: seine Strecke ohne alles Feste (<see cref="Umriss.Strecke"/>).</summary>
    public float Links = a.Von, Rechts = a.Bis;

    /// <summary>Krabbler und Augen gehen auf ihrer Strecke hin und her; Bosse, Minen und Sicherungen haben eigene Regeln.</summary>
    public bool Geht => Angabe.Art is "krabbler" or "auge";

    /// <summary>Noch so lange, bis der angekuendigte Schuss kommt (0 = keiner).</summary>
    public float Laedt;

    /// <summary>So viele Schuesse der laufenden Salve fehlen noch, und so lange bis zum naechsten.</summary>
    public int SalveRest;
    public float SalveZeit;

    /// <summary>Steht und feuert: angekuendigt oder mitten in der Salve.</summary>
    public bool Feuert => Laedt > 0 || SalveRest > 0;
    public float Pause = 0.6f;
    public float ZielX, ZielY;

    /// <summary>Mine: noch so lange, bis sie nach einer Nachbarexplosion mitgeht (0 = ruhig).</summary>
    public float Zuendet;

    /// <summary>Hat die Figur bemerkt; so lange stutzt er noch, bevor er losgeht.</summary>
    public bool Bemerkt;
    public float Stutzt;

    /// <summary>Nur der Riesenkrabbler: was er gerade tut und wie lange noch.</summary>
    public Riese Tut;

    /// <summary>Nur der Riesenkrabbler: wo sein Anlauf begann.</summary>
    public float Anlauf;
    public float TutNoch;

    /// <summary>Nur das Riesenauge: was es gerade tut, wo sein Strahl den Boden trifft, wohin er wandert, wie oft er noch umkehrt, was die Klappe noch aushaelt.</summary>
    public Riesenauge Blickt;
    public float StrahlX;
    public int StrahlRichtung, StrahlRest, Klappe;

    /// <summary>Nur der Wachkoloss: was er gerade tut, was seine Beine noch aushalten, wie oft er noch stampft.</summary>
    public Koloss Macht;
    public int Beine, StampfRest;

    /// <summary>Nur die neuen Gegner (ARK-40/42): Laeufer am Boden und im Sprung, wohin die Schilddrohne sich gerade dreht, wen sie schuetzt und
    /// wie weit sie neben ihm schwebt, ob die Suchdrohne die Figur sieht, und wie lange ein gerufener Gegner noch auf die Figur zuläuft.</summary>
    public bool AmBoden = true, Sieht;
    public float Vy, SprungVon, Wende, Abstand, Alarm;
    public int Schuetzling = -1;

    public bool IstLaeufer => Angabe.Art == "laeufer";
    public bool IstSchilddrohne => Angabe.Art == "schilddrohne";
    public bool IstSpaeher => Angabe.Art == "spaeher";

    public bool IstHaftlaeufer => Angabe.Art == "haftlaeufer";
    public bool IstGreifer => Angabe.Art == "greifer";

    /// <summary>Haftlaeufer: haengt gerade kopfueber unter seiner Platte. Greifer: so oft schnappt er in dieser Runde noch zu, bevor er feststeckt.</summary>
    public bool Kopfunter;
    public int Schnappt;

    /// <summary>Schwebt und zielt wie ein Auge (Schuesse zur Figur, nicht waagerecht).</summary>
    public bool Fliegt => IstAuge || IstSpaeher || IstSchilddrohne;

    /// <summary>Laeufer: bis zur Antennenspitze; Breite mit Kanone und Rumpf in jeder Drehung.</summary>
    public const float LaeuferUmrissHoch = 2.5f;

    /// <summary>
    /// So hoch ist ein abgeschalteter Laeufer (Auflage fuer die Figur): er knickt nur in den Knien ein (Bild <c>Formen.LaeuferAusTief</c> = 2,5 - dies).
    /// ARK-55: frueher 1,3, das Bild war aber ueber 2 m hoch, die Figur haette im Koerper gestanden.
    /// </summary>
    public const float LaeuferAusHoch = 2.27f;

    /// <summary>
    /// Was die Pruefung „nie in Festem“ (und die Strecke) als Umriss nimmt: wie gezeichnet, auch was nicht trifft (Antenne, Schildplatte, Rotoren). Bei
    /// den alten Gegnern derselbe Kasten wie fuer Treffer. ARK-55 Fund 4: die Probe <c>--messen</c> misst das Gezeichnete in jeder Drehung, Neigung und
    /// beim Schweben (Zeile GEGNERUMRISS, FEHLER wenn etwas herausragt); Laeufer mit der Kanone 0,95, Suchdrohne mit Antenne und Lampe.
    /// </summary>
    public float UmrissHalb => IstHaftlaeufer ? 0.75f : IstLaeufer ? 0.95f : IstSchilddrohne ? 1.15f : IstSpaeher ? 2.2f : Halb;
    public float UmrissUnten => IstSchilddrohne ? Y - 0.95f : IstSpaeher ? Y - 0.55f : Unten;
    public float UmrissOben => IstLaeufer ? Y + LaeuferUmrissHoch : IstSchilddrohne ? Y + 0.7f : IstSpaeher ? Y + 1.3f : Oben;

    public bool IstKoloss => Angabe.Art == "koloss";
    public bool IstNull => Angabe.Art == "null";
    public bool IstRiese => Angabe.Art == "riese";
    public bool IstRiesenauge => Angabe.Art == "riesenauge";

    /// <summary>Einer der großen Gegner am Ende einer Welt.</summary>
    public bool IstGross => IstRiese || IstRiesenauge || IstKoloss || IstNull || IstGreifer;
    public bool IstAuge => Angabe.Art == "auge";
    public bool IstMine => Angabe.Art == "mine";
    public bool IstSicherung => Angabe.Art == "sicherung";
    public bool IstRoboter => !IstMine && !IstSicherung;
    public float Halb => IstHaftlaeufer ? 0.65f : IstGreifer ? Lauf.ArmHalb : IstLaeufer ? 0.5f : IstSchilddrohne ? 0.6f : IstSpaeher ? 0.85f : IstNull ? 0.9f : IstKoloss ? 1.6f : IstRiese ? 1.65f : IstRiesenauge ? 1.25f : IstAuge ? 0.5f : IstMine ? 0.55f : IstSicherung ? 0.3f : 0.85f;
    public float Unten => Kopfunter ? Y - 0.9f : IstSchilddrohne ? Y - 0.6f : IstSpaeher ? Y - 0.45f : IstNull ? Y - 0.9f : IstRiesenauge ? Y - 1.25f : IstAuge ? Y - 0.5f : IstSicherung ? Y - 0.45f : Y;
    // die Mine ist so hoch, dass auch der gerade Schuss ohne Maus sie trifft
    public float Oben => Kopfunter ? Y : IstHaftlaeufer ? Y + (Aus ? 0.6f : 0.9f) : IstGreifer ? Y + Lauf.ArmHoch : IstLaeufer ? Y + (Aus ? LaeuferAusHoch : 2.15f) : IstSchilddrohne ? Y + 0.6f : IstSpaeher ? Y + 0.35f : IstNull ? Y + 0.9f : IstKoloss ? Y + (Aus ? 1.9f : Macht == Koloss.Kniet ? KolossTief : KolossHoch) : IstRiese ? Y + (Aus ? 2 : 2.5f) : IstRiesenauge ? Y + 1.25f : IstAuge || IstSicherung ? Y + 0.45f : Y + (IstMine ? 1.2f : Aus ? 0.75f : 1.25f);

    /// <summary>Oberkante der Kanzel des Wachkolosses, stehend und kniend.</summary>
    public const float KolossHoch = 5.4f, KolossTief = 2.8f;

    /// <summary>Hoehe der Kanone ueber dem Boden.</summary>
    public float Kanone => IstLaeufer ? 1.42f : IstRiese ? 1 : Angabe.Hoch ? 1.3f : 0.9f;

    public Gegner Kopie() => (Gegner)MemberwiseClone();
}

/// <summary>Ablauf des Riesenkrabblers: schläft, wacht auf, geht und schießt, scharrt, rennt, steckt in der Wand fest, schüttelt sich nach einem Treffer.</summary>
public enum Riese
{
    Schlaeft, Erwacht, Geht, Scharrt, Rennt, Steckt, Schuettelt,
}

/// <summary>
/// Ablauf des Riesenauges: schläft, wacht auf, schwebt und schießt, zielt auf die Wand, führt den Strahl über den Boden, sinkt überhitzt herunter, liegt
/// mit geschlossener und dann mit offener Klappe da, schüttelt sich nach einem Treffer.
/// </summary>
public enum Riesenauge
{
    Schlaeft, Erwacht, Schwebt, Zielt, Strahlt, Sinkt, Heiss, Offen, Schuettelt,
}

/// <summary>
/// Die Spielregeln von „Neustart“ ohne Bild (Konzept Kapitel 2 bis 7): Laufen, Springen, Schuesse, Gegner, Ping, Herzen, Pulte. Fester
/// Takt von <see cref="Takt"/> Schritten je Sekunde, kein Zufall: gleiche Eingaben ergeben immer denselben Lauf. Darum spielen Tests
/// gespeicherte Eingaben ab.
/// </summary>
public sealed partial class Lauf
{
    public const int Takt = 120;
    public const float Dt = 1f / Takt;
    public const float Halb = 0.3f, Groesse = 1.75f;
    private const float Eps = 0.001f;

    public Level Level { get; }
    public Werte Werte { get; }
    public bool Ruhig { get; private set; }

    // Spieler (X = Mitte, Y = Fuesse)
    public float X, Y, Vx, Vy;
    public int Blick = 1;
    public bool AmBoden, ZielHoch;
    public int Herzen, HerzenMax, AnzahlZellen, Karten, Abgeschaltet;

    /// <summary>So viele Zellen liegen in einer Truhe.</summary>
    public const int TruheZellen = 10;

    /// <summary>Davon aus Truhen: sie zaehlen nicht zu den Zellen, die im Level liegen (<see cref="ZellenOrte"/>).</summary>
    public int AusTruhen;

    /// <summary>
    /// Weisung ARK-47 (Chat, Frage 2 a): die Zeile der Ende-Tafel. Die Zahl vor „von“ zaehlt nur die Zellen, die im Level liegen, nie mehr als dort
    /// liegen; was aus einer Truhe kam, steht dahinter (vorher stand „Stromzellen 33 von 32“).
    /// </summary>
    public string ZellenZeile => $"Stromzellen {AnzahlZellen - AusTruhen} von {ZellenOrte.Count}" + (AusTruhen > 0 ? $", dazu {AusTruhen} aus der Truhe" : "");

    /// <summary>Das Wissens-Tablet dieses Levels ist aufgehoben.</summary>
    public bool Wissen;
    public float Schutz;
    public int WaffeNr = -1;
    private bool[] _waffen;
    public bool HatWaffe(int nr) => _waffen[nr];
    public int WaffenAnzahl => _waffen.Count(w => w);
    private float? _ziel;
    private float _kante, _merk, _feuer, _sicherX, _sicherY;
    private bool _doppelt, _aufstieg, _sprungAlt, _aktionAlt, _waffeAlt;
    private float _rutsch, _rutschPause, _haften;
    private int _rutschRichtung;

    /// <summary>Hoehe der Figur: beim Rutschen passt sie unter niedrige Balken.</summary>
    public float Hoehe => Rutscht ? Werte.RutschHoehe : Groesse;
    public bool Rutscht { get; private set; }
    public bool Stampft { get; private set; }

    /// <summary>Haftet nach dem Stampfer noch kurz am Boden.</summary>
    public bool Haftet => _haften > 0;
    private float _anlauf;

    /// <summary>Je Sperre: offen (Tor), durchbrochen (Wand, Boden).</summary>
    public bool[] SperreOffen { get; private set; }
    private int[] _sperreLeben;

    /// <summary>Je Bahn: seit diesem Schritt unterwegs, -1 = wartet auf ihr Ereignis.</summary>
    private int[] _bahnAb;
    private int _traeger = -1;

    // Ping
    public bool PingDa;
    public float PingLadung;
    public int PingMax => Ruhig ? Werte.PingLadungenRuhig : Werte.PingLadungen;

    /// <summary>Ping im Spiel abschalten (Probe „ohne Ping“: jedem Schuss kann man selbst ausweichen).</summary>
    public bool OhnePing
    {
        get;
        init
        {
            field = value;
            PingDa &= !value;
        }
    }

    /// <summary>Nur auf Touch: leichte Zielhilfe auf Gegner vor der Figur.</summary>
    public bool Zielhilfe { get; set; }

    public List<Gegner> Gegner { get; private set; }
    public List<Schuss> Schuesse { get; private set; } = [];
    public List<Ereignis> Ereignisse { get; private set; } = [];

    /// <summary>Je Ding: eingesammelt, geoeffnet oder eingeschaltet.</summary>
    public bool[] DingFertig { get; private set; }

    public List<(float X, float Y)> ZellenOrte { get; }
    public bool[] ZelleWeg { get; private set; }
    private bool[] _spruchWar;

    /// <summary>Laufender Spruch und Restzeit.</summary>
    public int SpruchNr = -1;
    public float SpruchRest;

    /// <summary>
    /// Welche Blase zu sehen ist, -1 = keine. Sie bleibt nach dem Spruch so lange stehen, bis man sie in Ruhe lesen konnte (14 Zeichen je Sekunde), und geht
    /// sofort, wenn der naechste Spruch kommt. Das ist nur fuers Lesen: wie lange das Dauerfeuer ruht und wer wen unterbrechen darf, haengt weiter nur an
    /// <see cref="SpruchNr"/> und der Dauer aus der Level-Datei, gespielte Wege bleiben gleich.
    /// </summary>
    public int BlaseNr = -1;
    public float BlaseRest;

    /// <summary>Lesezeit einer Blase: wenigstens die Sprechzeit, sonst 14 Zeichen je Sekunde und eine halbe Sekunde zum Hinsehen.</summary>
    public static float Lesezeit(Spruch s) => Math.Max(s.Dauer, s.Text.Length / 14f + 0.5f);

    public int LetztesPult = -1;
    public int Schritte;
    public bool Geschafft;
    public int Treffer, Stuerze;
    public float Zeit => Schritte * Dt;

    /// <summary>
    /// Zeit des vorigen Schritts, genau so gerechnet wie damals. <c>Zeit - Dt</c> ist in der letzten Stelle manchmal anders: dann kippte eine Grenze
    /// zwischen zwei Schritten nie um, und die Warnung (Zischen, Presse, Sonnensturm) oder der Einschlag blieb aus.
    /// </summary>
    private float ZeitDavor => (Schritte - 1) * Dt;

    public Lauf(Level level, Werte werte, bool ruhig = false, bool alleWaffen = false, IReadOnlyList<int>? mitgebracht = null)
    {
        Level = level;
        Werte = werte;
        Ruhig = ruhig;
        (X, Y, _sicherX, _sicherY) = (level.StartX, level.StartY, level.StartX, level.StartY);
        Herzen = HerzenMax = ruhig ? werte.HerzenRuhig : werte.Herzen;
        PingLadung = PingMax;
        _waffen = new bool[werte.Waffen.Count];
        if (alleWaffen)
        {
            Array.Fill(_waffen, true);
            WaffeNr = 0;
        }
        foreach (var w in level.Waffen.Union(mitgebracht ?? []))
        {
            _waffen[w] = true;
            WaffeNr = Math.Max(WaffeNr, w);
        }
        Gegner = [.. level.Gegner.Select(Neu)];
        // eine Waffe, die man schon hat, liegt nicht noch einmal da
        DingFertig = [.. level.Dinge.Select(d => d.Art == "waffe" && _waffen[d.Nr])];
        ZellenOrte = [.. level.Zellen.SelectMany(z => Enumerable.Range(0, z.Anzahl).Select(i => (z.X + (i * z.Dx), z.Y + (i * z.Dy))))];
        ZelleWeg = new bool[ZellenOrte.Count];
        _spruchWar = new bool[level.Sprueche.Count];
        SperreOffen = new bool[level.Sperren.Count];
        _sperreLeben = [.. level.Sperren.Select(_ => werte.WandLeben)];
        _bahnAb = [.. level.Bahnen.Select(b => b.Nach.Length > 0 ? -1 : 0)];
        _stoerungAus = new bool[level.Stoerungen.Count];
        PingDa = level.Ping;
        _bahnRest = new float[level.Bahnen.Count];
        _spur = new Spur[(int)MathF.Round(level.Kopie * Takt)];
        SpurLeeren();
    }

    /// <summary>Wechselt mitten im Spiel zwischen „Normal“ und „Ruhig“; dazugekommene Herzen sind gleich voll.</summary>
    public void Schwierigkeit(bool ruhig)
    {
        Ruhig = ruhig;
        var max = ruhig ? Werte.HerzenRuhig : Werte.Herzen;
        Herzen = Math.Clamp(Herzen + Math.Max(0, max - HerzenMax), 1, max);
        HerzenMax = max;
        PingLadung = Math.Min(PingLadung, PingMax);
    }

    /// <summary>Hoehe des naechsten Bodens unter einer Stelle (fuer Schatten und Kamera).</summary>
    public float BodenUnter(float x, float y) => Level.Boeden.Where(b => x > b.Von && x < b.Bis).Select(b => b.Y)
        .Concat(Level.Kisten.Where(k => x > k.X && x < k.X + k.Breit).Select(k => k.Y + k.Hoch))
        .Concat(Level.Platten.Where(p => Math.Abs(x - p.X) < p.Breite / 2).Select(p => p.Y))
        .Concat(Level.Bits.Where((_, i) => BitTraegt(i)).Where(b => Math.Abs(x - b.X) < b.Breite / 2).Select(b => b.Y))
        .Concat(Level.Bahnen.Select((b, i) => (b, Ort: BahnOrt(i), Da: BahnDa(i))).Where(b => b.Da && Math.Abs(x - b.Ort.X) < b.b.Breite / 2).Select(b => b.Ort.Y))
        .Concat(ArmLiegt && Math.Abs(x - Arm.X) < ArmHalb ? [Arm.Y + ArmHoch] : [])
        .Concat(Level.Sperren.Where((s, i) => SperreZu(i) && x > s.Von && x < s.Bis).Select(s => s.Oben))
        .Where(o => o <= y + 0.1f).DefaultIfEmpty(-100).Max();

    /// <summary>Mitte und Oberkante einer Bahn jetzt oder vor <paramref name="vorher"/> Schritten.</summary>
    public (float X, float Y) BahnOrt(int i, int vorher = 0)
    {
        var b = Level.Bahnen[i];
        var weg = _bahnAb[i] < 0 ? 0 : b.Weg(Math.Max(0, Schritte - vorher - _bahnAb[i]) * Dt);
        return (b.X + (b.Dx * weg), b.Y + (b.Dy * weg));
    }

    /// <summary>Unabhaengige Kopie (fuer die Wegsuche der Tests).</summary>
    public Lauf Kopie()
    {
        var k = (Lauf)MemberwiseClone();
        k.Gegner = [.. Gegner.Select(g => g.Kopie())];
        k.Schuesse = [.. Schuesse.Select(s => s.Kopie())];
        k.DingFertig = [.. DingFertig];
        k.ZelleWeg = [.. ZelleWeg];
        k._spruchWar = [.. _spruchWar];
        k._waffen = [.. _waffen];
        k.SperreOffen = [.. SperreOffen];
        k._sperreLeben = [.. _sperreLeben];
        k._bahnAb = [.. _bahnAb];
        k._stoerungAus = [.. _stoerungAus];
        k._bahnRest = [.. _bahnRest];
        k._spur = [.. _spur];
        k.Wellen = [.. Wellen.Select(w => w.Kopie())];
        k.Ereignisse = [];
        return k;
    }

    private Gegner Neu(GegnerAngabe a)
    {
        var g = new Gegner(a)
        {
            Leben = a.Art switch { "auge" => Werte.AugeLeben, "laeufer" => Werte.LaeuferLeben, "schilddrohne" => Werte.SchildLeben, "spaeher" => Werte.SpaeherLeben, "mine" => 1, "sicherung" => a.Leben > 0 ? a.Leben : Werte.SicherungLeben, "null" => 1, "haftlaeufer" => Werte.HaftLeben, "riese" or "riesenauge" or "koloss" or "greifer" => Werte.RieseLeben, _ => Werte.KrabblerLeben },
            Klappe = a.Art == "greifer" ? Werte.GreiferAuge : Werte.KlappeLeben,
            Beine = Werte.KolossBeine,
            Y = a.Art == "riesenauge" ? a.Y + AugeHoch : a.Y,
            // ein Jaeger wartet am rechten Ende seiner Strecke
            X = a.Jagt || a.Art is "riese" or "koloss" ? a.Bis - (a.Art == "riese" ? 2.5f : a.Art == "koloss" ? 5 : 0) : (a.Von + a.Bis) / 2,
        };
        // Weisung ARK-35: Krabbler und Augen gehen nur so weit, wie nichts Festes im Weg ist (Nico: eine Spinne lief in eine Kiste und steckte fest)
        if (g.Geht || g.IstSpaeher || g.IstSchilddrohne)
        {
            (g.Links, g.Rechts) = Umriss.Strecke(Level, a, g.UmrissHalb, g.UmrissUnten, g.UmrissOben);
            g.X = Math.Clamp(g.X, g.Links, g.Rechts);
        }
        if (g.IstSchilddrohne && SchuetzlingVon(a) is >= 0 and var s)
        {
            g.Schuetzling = s;
            g.Abstand = g.X - ((Level.Gegner[s].Von + Level.Gegner[s].Bis) / 2);
        }
        return g;
    }

    public void Schritt(Eingabe e)
    {
        Ereignisse.Clear();
        if (Geschafft)
        {
            return;
        }
        Schritte++;
        Schutz = Math.Max(0, Schutz - Dt);
        Sprechen();
        Pressen();
        Dampfen();
        Stuermen();
        Bewegen(e);
        UmkehrPruefen();
        if (Level.Orte.Count > 0)
        {
            // an beiden Enden geht der Raum weiter, das Level aber nicht
            X = Math.Clamp(X, Level.Orte[0].Von + Halb, Level.Orte[^1].Bis - Halb);
        }
        SchleifenPruefen();
        KopieFolgen();
        FarbeNehmen();
        Handeln(e);
        Feuern(e);
        GegnerBewegen();
        WellenBewegen();
        SchuesseBewegen();
        Sammeln();
        PingStoeren();
        PingLaden();
        if (Y < Level.Abgrund || (Kopfueber && Y > Himmel))
        {
            Stuerze++;
            Melden(Was.Sturz, X, Y);
            if (!Ruhig)
            {
                Herzen--;
            }
            if (Herzen > 0)
            {
                Setzen(_sicherX, _sicherY);
                Schutz = Werte.Unverwundbar;
            }
        }
        if (Herzen <= 0)
        {
            AmPultWeiter();
        }
        (_sprungAlt, _aktionAlt, _waffeAlt) = (e.Springen, e.Aktion, e.Waffe);
    }

    // ---------- Laufen und Springen ----------

    /// <summary>In einer Umkehrung gilt alles gespiegelt: erst die Welt umdrehen, dann wie immer rechnen, dann zurueckdrehen.</summary>
    private void Bewegen(Eingabe e)
    {
        if (Kopfueber)
        {
            Gespiegelt(() => BewegenRichtig(e));
            return;
        }
        BewegenRichtig(e);
    }

    private void BewegenRichtig(Eingabe e)
    {
        _haften = Math.Max(0, _haften - Dt);
        var soll = _haften > 0 ? 0 : Math.Clamp(e.X, -1, 1) * Werte.LaufTempo;
        var a = (AmBoden ? Werte.Beschleunigung : Werte.BeschleunigungLuft) * Dt;
        Vx += Math.Clamp(soll - Vx, -a, a);
        RutschenWeiter(e.X);
        if (Stampft)
        {
            Vx = 0;
        }
        if (Math.Abs(e.X) > 0.1f)
        {
            Blick = Math.Sign(e.X);
        }
        ZielHoch = e.Hoch;
        // mit Maus und rechtem Stick schaut die Figur dorthin, wohin sie zielt, auch wenn sie rueckwaerts laeuft
        _ziel = WaffeNr >= 0 && !e.Hoch ? e.Ziel : null;
        if (_ziel is { } z)
        {
            Blick = BlickBei(z);
        }

        _kante = AmBoden ? Werte.KantenZeit : _kante - Dt;
        _merk = e.Springen && !_sprungAlt ? Werte.MerkZeit : _merk - Dt;
        if (AmBoden)
        {
            _doppelt = true;
        }
        if (Stampft || (Rutscht && !PlatzZumStehen()))
        {
            // beim Stampfen und unter einem Balken geht kein Sprung; der Druck bleibt kurz gemerkt
        }
        else if (_merk > 0 && _kante > 0)
        {
            Rutscht = false;
            Springen(Werte.Absprung, Was.Sprung);
        }
        else if (_merk > 0 && _doppelt)
        {
            _doppelt = false;
            Springen(Werte.Zweiter, Was.Doppelsprung);
        }
        if (_aufstieg && !e.Springen && Vy > 0)
        {
            Vy *= Werte.KurzAnteil;
            _aufstieg = false;
        }
        var vorher = Vy;
        Vy -= Werte.Schwerkraft * Level.Schwere * Dt;
        if (Stampft)
        {
            _anlauf -= Dt;
            vorher = Vy = _anlauf > 0 ? 0 : -Werte.StampfTempo;
        }
        foreach (var l in Level.Luefter)
        {
            if (!Stampft && !_gespiegelt && l.Laeuft(Zeit) && Math.Abs(X - l.X) < l.Halb && Y >= l.Y - 1 && Y < l.Y + l.Hoehe)
            {
                Vy = Math.Min(Math.Max(Vy, vorher) + (Werte.Schwerkraft * Level.Schwere * Dt), Math.Max(vorher, l.Tempo));
                _aufstieg = false;
                _doppelt = true;
            }
        }
        _aufstieg &= Vy > 0;

        var vorX = X;
        X += Vx * Dt;
        Mitfahren();
        Wehen();
        foreach (var (l, r, u, o) in Feste())
        {
            if (X + Halb > l && X - Halb < r && Y < o - Eps && Y + Hoehe > u + Eps)
            {
                // auf die Seite zurueck, von der sie kam: Wind und Baender schieben auch gegen die Laufrichtung
                X = vorX + Halb <= l + Eps || (vorX - Halb < r - Eps && (Vx > 0 || (Vx == 0 && X < (l + r) / 2))) ? l - Halb : r + Halb;
                Vx = 0;
            }
        }

        var alt = Y;
        Y += (vorher + Vy) / 2 * Dt;
        var warAmBoden = AmBoden;
        _traeger = -1;
        var fall = Vy;
        AmBoden = false;
        if (Stampft && _anlauf <= 0 && !_gespiegelt)
        {
            BodenBrechen(alt);
        }
        foreach (var (l, r, u, o) in Feste())
        {
            if (X + Halb <= l + Eps || X - Halb >= r - Eps || Y >= o || Y + Hoehe <= u)
            {
                continue;
            }
            if (alt >= o - Eps)
            {
                Aufsetzen(o);
                if (X - Halb > l + 0.5f && X + Halb < r - 0.5f && !AufMorschem() && !Gegner.Any(g => !g.Aus && Math.Abs(g.X - X) < 4))
                {
                    (_sicherX, _sicherY) = (X, _gespiegelt ? -o - Groesse : o);
                }
            }
            else if (alt + Hoehe <= u + Eps)
            {
                Y = u - Hoehe;
                Vy = Math.Min(Vy, 0);
            }
        }
        if (Vy <= 0 && !_gespiegelt)
        {
            foreach (var p in Level.Platten)
            {
                Auflage(p.X - (p.Breite / 2), p.X + (p.Breite / 2), p.Y);
            }
            for (var i = 0; i < Level.Bits.Count; i++)
            {
                var b = Level.Bits[i];
                if (BitTraegt(i))
                {
                    Auflage(b.X - (b.Breite / 2), b.X + (b.Breite / 2), b.Y);
                }
            }
            for (var i = 0; i < Level.Bahnen.Count; i++)
            {
                if (!BahnDa(i))
                {
                    continue;
                }
                var ((x, y), (_, davor), halb) = (BahnOrt(i), BahnOrt(i, 1), Level.Bahnen[i].Breite / 2);
                if (Auflage(x - halb, x + halb, y, BahnVorn(i) ? y : davor))
                {
                    _traeger = i;
                }
            }
            BahnBetreten();
            if (ArmLiegt)
            {
                Auflage(Arm.X - ArmHalb, Arm.X + ArmHalb, Arm.Y + ArmHoch);
            }
            foreach (var g in Gegner)
            {
                if (g.Aus && !g.Fliegt && !g.IstNull && !g.IstGreifer && !g.IstHaftlaeufer && g.Angabe.Gruppe != "null")
                {
                    Auflage(g.X - g.Halb, g.X + g.Halb, g.Oben);
                }
            }
        }
        if (AmBoden && Stampft)
        {
            Stampft = false;
            _haften = Werte.StampfHaften;
            Melden(Was.Stampfer, X, Y);
        }
        else if (AmBoden && !warAmBoden && fall < -4)
        {
            Melden(Was.Landung, X, Y);
        }
        if (Rutscht && !AmBoden && PlatzZumStehen())
        {
            // ueber eine Kante hinaus: aus dem Rutschen wird ein gewoehnlicher Fall
            Rutscht = false;
        }

        // davor = wo die Oberkante im Schritt davor war: eine steigende Bahn nimmt die Figur mit
        bool Auflage(float l, float r, float o, float? davor = null)
        {
            if (X + Halb > l && X - Halb < r && alt >= Math.Min(o, davor ?? o) - Eps && Y < o)
            {
                Aufsetzen(o);
                return true;
            }
            return false;
        }

        void Aufsetzen(float o)
        {
            Y = o;
            Vy = 0;
            AmBoden = true;
        }
    }

    /// <summary>Wer auf einer Bahn oder einem Foerderband steht, faehrt mit.</summary>
    private void Mitfahren()
    {
        if (_gespiegelt)
        {
            return;
        }
        if (_traeger >= 0 && AmBoden && !BahnVorn(_traeger))
        {
            var (jetzt, davor) = (BahnOrt(_traeger), BahnOrt(_traeger, 1));
            X += jetzt.X - davor.X;
            Y += jetzt.Y - davor.Y;
        }
        foreach (var b in Level.Baender)
        {
            if (AmBoden && X > b.Von && X < b.Bis && Math.Abs(Y - b.Y) < 0.05f)
            {
                X += b.Tempo * Dt;
            }
        }
    }

    private void Wehen()
    {
        if (_gespiegelt)
        {
            return;
        }
        foreach (var w in Level.Winde)
        {
            if (X > w.Von && X < w.Bis && Y >= w.Unten - Eps && Y < w.Oben)
            {
                X += w.Tempo * w.Staerke(Zeit) * (Rutscht ? 0.15f : AmBoden ? 0.5f : 1) * Dt;
            }
        }
    }

    /// <summary>Eine Presse, die herunterkommt, kostet ein Herz und schiebt die Figur zur naeheren Seite hinaus.</summary>
    private void Pressen()
    {
        foreach (var p in Level.Pressen)
        {
            var (u, davor) = (p.Unterkante(Zeit), p.Unterkante(ZeitDavor));
            if (u <= p.Y && davor > p.Y && Math.Abs(((p.Von + p.Bis) / 2) - X) < 14)
            {
                Melden(Was.Presse, (p.Von + p.Bis) / 2, p.Y);
            }
            if (u < davor && X + Halb > p.Von + Eps && X - Halb < p.Bis - Eps && Y + Hoehe > u && Y < p.Y + p.Hoch)
            {
                X = X < (p.Von + p.Bis) / 2 ? p.Von - Halb : p.Bis + Halb;
                Vx = 0;
                Treffen();
            }
        }
    }

    private void Springen(float tempo, Was was)
    {
        Vy = tempo;
        BitsWechseln();
        _merk = _kante = 0;
        _aufstieg = true;
        AmBoden = false;
        Melden(was, X, Y);
    }

    // ---------- Rutschen und Stampfen ----------

    private void RutschenWeiter(float richtung)
    {
        _rutschPause = Math.Max(0, _rutschPause - Dt);
        if (!Rutscht)
        {
            return;
        }
        _rutsch -= Dt;
        if (_rutsch <= 0 && PlatzZumStehen())
        {
            Rutscht = false;
            _rutschPause = Werte.RutschPause;
            return;
        }
        if (_rutsch <= 0 && Math.Abs(richtung) > 0.1f)
        {
            // unter einem Balken kann man weiterrutschen oder umkehren, aber nie stecken bleiben
            _rutschRichtung = Math.Sign(richtung);
        }
        Vx = _rutschRichtung * Werte.RutschTempo;
    }

    private bool PlatzZumStehen() => !Feste().Any(f => X + Halb > f.L + Eps && X - Halb < f.R - Eps && Y + Groesse > f.U + Eps && Y + Werte.RutschHoehe <= f.U + (2 * Eps));

    private void RutschenOderStampfen()
    {
        if (Kopfueber)
        {
            Gespiegelt(RutschenOderStampfenRichtig);
            return;
        }
        RutschenOderStampfenRichtig();
    }

    private void RutschenOderStampfenRichtig()
    {
        if (AmBoden && Level.Rutschen && !Rutscht && _rutschPause <= 0 && _haften <= 0 && Math.Abs(Vx) > 2)
        {
            Rutscht = true;
            _rutsch = Werte.RutschZeit;
            _rutschRichtung = Math.Sign(Vx);
            Melden(Was.Rutschen, X, Y);
        }
        else if (!AmBoden && Level.Stampfen && !Stampft && !Rutscht)
        {
            Stampft = true;
            _anlauf = Werte.StampfAnlauf;
            _aufstieg = false;
            Vx = Vy = 0;
            Melden(Was.Stampfen, X, Y);
        }
    }

    private void BodenBrechen(float alt)
    {
        for (var i = 0; i < Level.Sperren.Count; i++)
        {
            var s = Level.Sperren[i];
            if (s.Art == "boden" && !SperreOffen[i] && X + Halb > s.Von && X - Halb < s.Bis && alt >= s.Oben - Eps && Y < s.Oben)
            {
                SperreOffen[i] = true;
                Melden(Was.Bricht, X, s.Oben, i);
            }
        }
    }

    private bool AufMorschem() => Level.Sperren.Any(s => s.Art == "boden" && X + Halb > s.Von && X - Halb < s.Bis);

    /// <summary>Feste Quader: links, rechts, unten, oben.</summary>
    private IEnumerable<(float L, float R, float U, float O)> Feste() => _gespiegelt ? FesteRichtig().Select(f => (f.L, f.R, -f.O, -f.U)) : FesteRichtig();

    private IEnumerable<(float L, float R, float U, float O)> FesteRichtig()
    {
        foreach (var b in Level.Boeden)
        {
            if (Math.Abs(X - Math.Clamp(X, b.Von, b.Bis)) < 2)
            {
                yield return (b.Von, b.Bis, -100, b.Y);
            }
        }
        foreach (var k in Level.Kisten)
        {
            if (Math.Abs(X - Math.Clamp(X, k.X, k.X + k.Breit)) < 2)
            {
                yield return (k.X, k.X + k.Breit, k.Y, k.Y + k.Hoch);
            }
        }
        for (var i = 0; i < Level.Sperren.Count; i++)
        {
            var s = Level.Sperren[i];
            if (SperreZu(i) && Math.Abs(X - Math.Clamp(X, s.Von, s.Bis)) < 2)
            {
                yield return (s.Von, s.Bis, s.Unten, s.Oben);
            }
        }
        foreach (var p in Level.Pressen)
        {
            if (Math.Abs(X - Math.Clamp(X, p.Von, p.Bis)) < 2)
            {
                yield return (p.Von, p.Bis, p.Unterkante(Zeit), p.Y + p.Hoch + 3);
            }
        }
    }

    private bool ImFesten(float x, float y) =>
        Level.Boeden.Any(b => x > b.Von && x < b.Bis && y < b.Y) || Level.Kisten.Any(k => x > k.X && x < k.X + k.Breit && y > k.Y && y < k.Y + k.Hoch) || SperreBei(x, y) >= 0
        || Level.Pressen.Any(p => x > p.Von && x < p.Bis && y > p.Unterkante(Zeit) && y < p.Y + p.Hoch + 3);

    private int SperreBei(float x, float y)
    {
        for (var i = 0; i < Level.Sperren.Count; i++)
        {
            var s = Level.Sperren[i];
            if (SperreZu(i) && x > s.Von && x < s.Bis && y > s.Unten && y < s.Oben)
            {
                return i;
            }
        }
        return -1;
    }

    // ---------- Pulte, Kisten, Dinge ----------

    /// <summary>Das Ding vor der Figur, das auf die Aktion wartet, sonst -1.</summary>
    /// <summary>
    /// Ruhe zum Lesen eines Tablets (Plan JR-16): kein wacher Roboter in Sichtweite, kein grosser Gegner in der Naehe und niemand spricht.
    /// Minen und Sicherungen stoeren nicht, sie bewegen sich nicht.
    /// </summary>
    public bool Ruhe => !(BlaseNr >= 0 && Level.Sprueche[BlaseNr].Wer.Length > 0)
        && !Gegner.Any(g => !g.Aus && g.IstRoboter && Math.Abs(g.X - X) < (g.IstGross ? 24 : Werte.Sicht + 3) && Math.Abs(g.Y - Y) < (g.IstGross ? 14 : 7));

    public int DingHier()
    {
        for (var i = 0; i < Level.Dinge.Count; i++)
        {
            var d = Level.Dinge[i];
            if (!DingFertig[i] && d.Art is ("pult" or "schalter" or "ping" or "truhe" or "blume") && Math.Abs(d.X - X) < 1.3f && Math.Abs(d.Y - Y) < 1)
            {
                return i;
            }
        }
        return -1;
    }

    private void Handeln(Eingabe e)
    {
        if (e.Waffe && !_waffeAlt && WaffeNr >= 0)
        {
            do
            {
                WaffeNr = (WaffeNr + 1) % _waffen.Length;
            }
            while (!_waffen[WaffeNr]);
        }
        if (!e.Aktion || _aktionAlt)
        {
            return;
        }
        if (!AmBoden || Rutscht || DingHier() is not (>= 0 and var i))
        {
            RutschenOderStampfen();
            return;
        }
        var d = Level.Dinge[i];
        DingFertig[i] = true;
        switch (d.Art)
        {
            case "pult":
                LetztesPult = i;
                PingLadung = PingMax;
                Melden(Was.Pult, d.X, d.Y, i);
                Ausloesen("pult" + Level.Dinge.Take(i + 1).Count(p => p.Art == "pult"));
                break;
            case "blume":
                Melden(Was.Blume, d.X, d.Y, i);
                Ausloesen("blume" + Level.Dinge.Take(i + 1).Count(p => p.Art == "blume"));
                break;
            case "schalter":
                Geschafft = true;
                Melden(Was.Ziel, d.X, d.Y, i);
                break;
            case "ping":
                PingDa = !OhnePing;
                Melden(Was.Ping, d.X, d.Y, i);
                Ausloesen("ping");
                break;
            case "truhe":
                AnzahlZellen += TruheZellen;
                AusTruhen += TruheZellen;
                HerzPruefen(TruheZellen);
                Melden(Was.Truhe, d.X, d.Y, i);
                break;
        }
    }

    private void Sammeln()
    {
        for (var i = 0; i < Level.Dinge.Count; i++)
        {
            var d = Level.Dinge[i];
            if (DingFertig[i] || d.Art is not ("waffe" or "karte" or "wissen") || !Nah(d.X, d.Y + 0.5f, 0.5f))
            {
                continue;
            }
            DingFertig[i] = true;
            if (d.Art == "waffe")
            {
                // eine neue Waffe hat man gleich in der Hand
                WaffeNr = _waffen[d.Nr] ? WaffeNr : d.Nr;
                _waffen[d.Nr] = true;
                Melden(Was.Waffe, d.X, d.Y, i);
                Ausloesen("waffe");
            }
            else if (d.Art == "wissen")
            {
                Wissen = true;
                Melden(Was.Wissen, d.X, d.Y, i);
            }
            else
            {
                Karten++;
                Melden(Was.Karte, d.X, d.Y, i);
                Ausloesen("karte");
            }
        }
        for (var i = 0; i < ZelleWeg.Length; i++)
        {
            if (!ZelleWeg[i] && Math.Abs(ZellenOrte[i].X - X) < 1 && Nah(ZellenOrte[i].X, ZellenOrte[i].Y, 0.3f))
            {
                ZelleWeg[i] = true;
                AnzahlZellen++;
                Melden(Was.Zelle, ZellenOrte[i].X, ZellenOrte[i].Y, i);
                HerzPruefen(1);
            }
        }
    }

    private void HerzPruefen(int dazu)
    {
        if (AnzahlZellen / Werte.ZellenJeHerz > (AnzahlZellen - dazu) / Werte.ZellenJeHerz && Herzen < HerzenMax)
        {
            Herzen++;
            Melden(Was.Herz, X, Y);
        }
    }

    /// <summary>Beruehrt ein Kreis die Figur?</summary>
    private bool Nah(float x, float y, float r)
    {
        var dx = x - Math.Clamp(x, X - Halb, X + Halb);
        var dy = y - Math.Clamp(y, Y, Y + Hoehe);
        return (dx * dx) + (dy * dy) < r * r;
    }

    // ---------- Sprueche ----------

    private void Sprechen()
    {
        if (SpruchNr >= 0 && (SpruchRest -= Dt) <= 0)
        {
            SpruchNr = -1;
        }
        if (BlaseNr >= 0 && (BlaseRest -= Dt) <= 0)
        {
            BlaseNr = -1;
        }
        for (var i = 0; i < Level.Sprueche.Count; i++)
        {
            // Hinweise am Weg: nur nahe ihrer Stelle, und keiner unterbricht jemanden, der spricht
            if (!_spruchWar[i] && Level.Sprueche[i].X is { } x && X >= x && X < x + 10 && (SpruchNr < 0 || Level.Sprueche[SpruchNr].Wer.Length == 0))
            {
                Sagen(i);
            }
        }
    }

    private void Ausloesen(string nach)
    {
        for (var i = 0; i < Level.Sperren.Count; i++)
        {
            if (Level.Sperren[i] is { Art: "schott" } s && s.Gruppe == nach && !SperreOffen[i])
            {
                SperreOffen[i] = true;
                Melden(Was.TorAuf, s.Von, s.Unten, i);
            }
        }
        for (var i = 0; i < _stoerungAus.Length; i++)
        {
            _stoerungAus[i] |= Level.Stoerungen[i].Endet == nach;
        }
        for (var i = 0; i < Level.Schleifen.Count; i++)
        {
            SchleifenOffen |= Level.Schleifen[i].Endet == nach ? 1 << i : 0;
        }
        for (var i = 0; i < _bahnAb.Length; i++)
        {
            if (_bahnAb[i] < 0 && Level.Bahnen[i].Nach == nach)
            {
                _bahnAb[i] = Schritte;
            }
        }
        for (var i = 0; i < Level.Sprueche.Count; i++)
        {
            if (!_spruchWar[i] && Level.Sprueche[i].Nach == nach)
            {
                Sagen(i);
                return;
            }
        }
    }

    private void Sagen(int i)
    {
        _spruchWar[i] = true;
        SpruchNr = i;
        SpruchRest = Level.Sprueche[i].Dauer;
        (BlaseNr, BlaseRest) = (i, Lesezeit(Level.Sprueche[i]));
        Melden(Was.Spruch, X, Y, i);
    }

    // ---------- Schiessen ----------

    /// <summary>Hier ruht das Dauerfeuer: beim Rutschen und Stampfen, solange jemand spricht oder man am Pult steht.</summary>
    public bool FeuerRuht => HaendeVoll || (SpruchNr >= 0 && Level.Sprueche[SpruchNr].Wer.Length > 0) || DingHier() >= 0;

    /// <summary>Beim Rutschen und Stampfen gehoeren die Haende zur Bewegung: kein Schuss. Das Bild zeigt es an der Waffe und am Fadenkreuz.</summary>
    public bool HaendeVoll => Rutscht || Stampft;

    /// <summary>Hoehe der Zielrichtung im Bogenmaß von der Blickseite aus, 0 = geradeaus, nach oben positiv, wenig ueber 90 Grad moeglich (fuer die Haltung).</summary>
    public float Zielhoehe() => MathF.IEEERemainder(Blick > 0 ? Zielwinkel() : MathF.PI - Zielwinkel(), MathF.Tau);

    /// <summary>Zielrichtung im Bogenmaß (0 = rechts): Maus oder rechter Stick, sonst schraeg oder geradeaus, mit Zielhilfe auf Touch.</summary>
    public float Zielwinkel()
    {
        if (_ziel is { } z)
        {
            return z;
        }
        if (ZielHoch)
        {
            return Blick > 0 ? MathF.PI / 4 : MathF.PI * 3 / 4;
        }
        var gerade = Blick > 0 ? 0 : MathF.PI;
        if (!Zielhilfe)
        {
            return gerade;
        }
        var beste = Werte.Sicht;
        foreach (var g in Gegner)
        {
            var (dx, dy) = ((g.X - X) * Blick, ((g.Unten + g.Oben) / 2) - Drehpunkt(Blick > 0 ? 0 : MathF.PI).Y);
            if (!g.Aus && dx > 0.5f && dx < beste && Math.Abs(dy) < dx * 0.85f)
            {
                beste = dx;
                gerade = RichtungZu(g.X, (g.Unten + g.Oben) / 2);
            }
        }
        return gerade;
    }

    /// <summary>In dieser Hoehe liegt der Lauf geradeaus, wenn keine Haltung einer Figur angegeben ist.</summary>
    public const float Anschlag = 1.32f;

    /// <summary>
    /// Haltung der Figur beim Zielen, je Waffe eine (ARK-134, ARK-145): um die Schulter dreht sich der Lauf, und sie wandert, wenn sich der Oberkoerper zurueck- oder vorlehnt.
    /// Ohne Angabe (Pruefungen der Regeln ohne Figur) dreht sich der Lauf fest um die Koerpermitte in Hoehe <see cref="Anschlag"/>.
    /// </summary>
    public IReadOnlyList<Zielhaltung>? Haltung { get; set; }

    /// <summary>
    /// Blick der Figur, wenn sie in diese Richtung (Bogenmaß, 0 = rechts) zielt: fast senkrecht ueber oder unter der Figur bleibt die Seite, sonst zappelt
    /// sie hin und her; der Schuss geht trotzdem genau dorthin (Nico 27.12.2026, ARK-86: auch gerade nach oben; frueher war bei 75 Grad Schluss).
    /// </summary>
    private int BlickBei(float winkel) => Math.Abs(MathF.Cos(winkel)) < SeiteBleibt ? Blick : Math.Sign(MathF.Cos(winkel));

    private const float SeiteBleibt = 0.1f;

    /// <summary>
    /// Zwischen „Seite bleibt“ und „Seite wechselt“ darf keine Luecke sein: dort ging der Schuss senkrecht statt auf den Punkt. Rundung (Bogenmaß) haelt beide
    /// Seiten eindeutig; was dazwischen faellt, geht am Rand hoechstens so knapp (Meter) vorbei.
    /// </summary>
    private const float Rundung = 0.00001f, Knapp = 0.0005f;

    /// <summary>Drehpunkt der Waffe in der Welt, wenn die Figur in diese Richtung (Bogenmaß, 0 = rechts) zielt.</summary>
    public (float X, float Y) Drehpunkt(float winkel) => Drehpunkt(winkel, BlickBei(winkel));

    private (float X, float Y) Drehpunkt(float winkel, int blick)
    {
        var hoehe = MathF.IEEERemainder(blick > 0 ? winkel : MathF.PI - winkel, MathF.Tau);
        var (vorn, hoch) = Haltung?[Math.Max(0, WaffeNr)].Drehpunkt(Kopfueber ? -hoehe : hoehe) ?? (0, Anschlag);
        return (X + (blick * vorn), Kopfueber ? Y + Hoehe - hoch : Y + hoch);
    }

    /// <summary>
    /// Zielrichtung (Bogenmaß) zu einem Punkt der Welt: der Drehpunkt haengt selbst von der Richtung ab, gesucht ist die Richtung, bei der die Schusslinie
    /// durch den Punkt geht. Zuerst auf der Seite, zu der die Figur schaut, sonst auf der anderen. Dicht am Koerper, wohin keine der beiden Seiten zielen
    /// kann, bleibt sie auf ihrer Seite und zielt so steil wie moeglich.
    /// </summary>
    public float RichtungZu(float x, float y) => RichtungZu(x, y, Blick) ?? RichtungZu(x, y, -Blick) ?? (Blick > 0 ? 0 : MathF.PI) + (Blick * (y > Drehpunkt(Blick > 0 ? 0 : MathF.PI).Y ? 1 : -1) * MathF.PI / 2);

    private float? RichtungZu(float x, float y, int blick)
    {
        float Winkel(float hoehe) => blick > 0 ? hoehe : MathF.PI - hoehe;
        // liegt der Punkt ueber (positiv) oder unter der Schusslinie dieser Richtung?
        float Ueber(float hoehe)
        {
            var (px, py) = Drehpunkt(Winkel(hoehe), blick);
            var (s, c) = MathF.SinCos(hoehe);
            return (c * (y - py)) - (s * blick * (x - px));
        }
        // die Seite wechselt erst jenseits der Senkrechten (siehe BlickBei); zur anderen Seite hin zaehlt nur, was wirklich dort liegt
        var rand = (MathF.PI / 2) + (blick == Blick ? MathF.Asin(SeiteBleibt) - Rundung : -MathF.Asin(SeiteBleibt) - Rundung);
        var hinauf = Ueber(0) > 0;
        var (unten, oben) = hinauf ? (0f, rand) : (-rand, 0f);
        if (hinauf ? Ueber(oben) > Knapp : Ueber(unten) < -Knapp)
        {
            return null;
        }
        for (var i = 0; i < 26; i++)
        {
            var mitte = (unten + oben) / 2;
            (unten, oben) = Ueber(mitte) > 0 ? (mitte, oben) : (unten, mitte);
        }
        return Winkel((unten + oben) / 2);
    }

    /// <summary>Seit so vielen Sekunden ist der letzte Schuss heraus (fuer Rueckstoß und Muendungsblitz).</summary>
    public float SeitSchuss { get; private set; } = 100;

    /// <summary>Vorderes Ende des Laufs: hier beginnt jeder Schuss, und genau dorthin zeichnet das Bild die Waffe.</summary>
    public (float X, float Y) Muendung()
    {
        var (s, c) = MathF.SinCos(Zielwinkel());
        var lang = Werte.Waffen[WaffeNr].Muendung;
        var (px, py) = Drehpunkt(Zielwinkel());
        return (px + (c * lang), py + (s * lang));
    }

    private void Feuern(Eingabe e)
    {
        _feuer -= Dt;
        SeitSchuss += Dt;
        if (!e.Schiessen || WaffeNr < 0 || _feuer > 0 || FeuerRuht)
        {
            return;
        }
        var w = Werte.Waffen[WaffeNr];
        _feuer = 1 / w.JeSekunde;
        SeitSchuss = 0;
        var ziel = Zielwinkel();
        var (x, y) = Muendung();
        var (px, py) = Drehpunkt(ziel);
        for (var weg = Halb; weg < w.Muendung; weg += 0.1f)
        {
            // steckt der Lauf in einer Wand oder einem Gegner, trifft der Schuss schon dort und kommt nicht dahinter heraus
            var (dort, hoch) = (px + (MathF.Cos(ziel) * weg), py + (MathF.Sin(ziel) * weg));
            if (ImFesten(dort, hoch) || Gegner.Any(g => !g.Aus && Math.Abs(dort - g.X) < g.Halb && hoch > g.Unten && hoch < g.Oben))
            {
                (x, y) = (dort, hoch);
                break;
            }
        }
        foreach (var grad in w.Winkel)
        {
            var (s, c) = MathF.SinCos(ziel + (grad * MathF.PI / 180));
            Schuesse.Add(new Schuss { X = x, Y = y, Vx = c * w.Tempo, Vy = s * w.Tempo, Rest = w.Weite, Eigen = true, Schaden = w.Schaden, Bricht = w.Bricht, Bremst = w.Bremst });
        }
        Melden(Was.Schuss, x, y, WaffeNr);
    }

    private void SchuesseBewegen()
    {
        for (var i = Schuesse.Count - 1; i >= 0; i--)
        {
            var s = Schuesse[i];
            // eigene Schuesse fliegen 0,4 m je Schritt: auch am Anfang und auf halbem Weg nachsehen, sonst sind sie durch duenne Waende hindurch
            var teile = s.Eigen ? 2 : 1;
            var weg = s.Eigen && Trifft(s);
            for (var teil = 0; teil < teile && !weg; teil++)
            {
                s.X += s.Vx * Dt / teile;
                s.Y += s.Vy * Dt / teile;
                s.Rest -= MathF.Sqrt((s.Vx * s.Vx) + (s.Vy * s.Vy)) * Dt / teile;
                weg = Trifft(s);
            }
            if (weg)
            {
                Schuesse.RemoveAt(i);
            }
        }
    }

    /// <summary>Der Schuss ist am Ende: Wand, Gegner, Ping, Figur oder zu weit geflogen.</summary>
    private bool Trifft(Schuss s)
    {
        var weg = s.Rest <= 0 || ImFesten(s.X, s.Y);
        if (weg && s.Rest > 0)
        {
            Melden(Was.Aufprall, s.X, s.Y, s.Eigen ? 1 : 0);
            WandTreffen(s);
        }
        if (!weg)
        {
            foreach (var g in Gegner)
            {
                // fremde Schuesse treffen nur Minen
                if (g is { IstRiese: true, Aus: false })
                {
                    // sein Panzer haelt alles ab: nur der Schalter auf dem Ruecken hilft
                    if (s.Eigen && Math.Abs(s.X - g.X) < g.Halb && s.Y > g.Unten && s.Y < g.Oben)
                    {
                        weg = true;
                        Melden(Was.Abprall, s.X, s.Y, Gegner.IndexOf(g));
                        break;
                    }
                    continue;
                }
                if (g is { IstGreifer: true, Aus: false })
                {
                    if (s.Eigen && ArmLiegt && Math.Abs(s.X - g.X) < g.Halb && s.Y > g.Unten && s.Y < g.Oben)
                    {
                        weg = true;
                        GreiferTreffen(g, s);
                        break;
                    }
                    continue;
                }
                if (g is { IstRiesenauge: true, Aus: false })
                {
                    if (s.Eigen && AugeDa(g) && Math.Abs(s.X - g.X) < g.Halb && s.Y > g.Unten && s.Y < g.Oben)
                    {
                        weg = true;
                        KlappeTreffen(g, s);
                        break;
                    }
                    continue;
                }
                if (g.IstNull)
                {
                    // NULL haengt hinter der Spielebene
                    continue;
                }
                if (g is { IstKoloss: true, Aus: false })
                {
                    if (s.Eigen && Math.Abs(s.X - g.X) < g.Halb && s.Y > g.Unten && s.Y < g.Oben)
                    {
                        weg = true;
                        KolossTreffen(g, s);
                        break;
                    }
                    continue;
                }
                if (g is { IstSicherung: true, Aus: false, Angabe.Weg.Length: > 0 })
                {
                    // unter ihrer Haube: hier hilft kein Schuss
                    if (s.Eigen && Math.Abs(s.X - g.X) < g.Halb + 0.1f && s.Y > g.Unten - 0.1f && s.Y < g.Oben + 0.15f)
                    {
                        weg = true;
                        Melden(Was.Abprall, s.X, s.Y, Gegner.IndexOf(g));
                        break;
                    }
                    continue;
                }
                if (s.Eigen && !g.Aus && s.Y > g.Unten - 0.1f && s.Y < g.Oben + 0.15f && Prallt(g, s))
                {
                    // Kuppel einer Schilddrohne, oder ihre Schildplatte von vorn (Weisung ARK-42): der Schuss prallt ab
                    weg = true;
                    Melden(Was.Abprall, s.X, s.Y, Gegner.IndexOf(g));
                    break;
                }
                if (!g.Aus && (s.Eigen || g.IstMine) && Math.Abs(s.X - g.X) < g.Halb + 0.1f && s.Y > g.Unten - 0.1f && s.Y < g.Oben + 0.15f)
                {
                    g.Leben -= Math.Max(1, s.Schaden);
                    weg = true;
                    Melden(Was.GegnerTreffer, s.X, s.Y, Gegner.IndexOf(g));
                    if (g.Leben <= 0)
                    {
                        Abschalten(g);
                    }
                    break;
                }
            }
        }
        if (!weg && s.AufPing && PingDa && Math.Abs(s.X - PingX) < 0.45f && Math.Abs(s.Y - PingY) < 0.45f)
        {
            PingLadung = 0;
            weg = true;
            Melden(Was.PingGetroffen, s.X, s.Y);
        }
        if (!weg && !s.Eigen && Schutz <= 0)
        {
            if (PingDa && PingLadung >= 1 && TrifftGleich(s))
            {
                PingLadung -= 1;
                weg = true;
                Melden(Was.PingFaengt, s.X, s.Y);
            }
            else if (Nah(s.X, s.Y, Werte.SchussRadius))
            {
                weg = true;
                Treffen();
            }
        }
        return weg;
    }

    /// <summary>Hier fliegt Ping: hinter der Figur ueber ihrer Schulter.</summary>
    public float PingX => X - (Blick * 0.75f);
    public float PingY => Kopfueber ? Y + Hoehe - 2.15f : Y + 2.15f;

    private void WandTreffen(Schuss s)
    {
        if (s.Bricht && SperreBei(s.X, s.Y) is >= 0 and var i && Level.Sperren[i].Art == "wand" && --_sperreLeben[i] == 0)
        {
            SperreOffen[i] = true;
            Melden(Was.Bricht, s.X, s.Y, i);
        }
    }

    /// <summary>Ping faengt erst kurz vor der Figur ab, und nur, was sie bei ihrer jetzigen Bewegung wirklich treffen wuerde.</summary>
    private bool TrifftGleich(Schuss s)
    {
        for (var t = 0f; t <= 0.12f; t += 0.01f)
        {
            if (Nah(s.X + ((s.Vx - Vx) * t), s.Y + ((s.Vy - Vy) * t), Werte.SchussRadius))
            {
                return true;
            }
        }
        return false;
    }

    private void PingLaden()
    {
        if (PingDa && !PingGestoert && PingLadung < PingMax)
        {
            var alt = (int)PingLadung;
            PingLadung = Math.Min(PingMax, PingLadung + (Dt / Werte.PingLaden));
            if ((int)PingLadung > alt)
            {
                Melden(Was.PingVoll, X, Y);
            }
        }
    }

    private void Treffen()
    {
        if (Schutz > 0)
        {
            return;
        }
        Treffer++;
        Herzen--;
        Schutz = Werte.Unverwundbar;
        Melden(Was.Getroffen, X, Y);
    }

    // ---------- Gegner ----------

    private void GegnerBewegen()
    {
        foreach (var g in Gegner)
        {
            if (g is { IstSicherung: true, Aus: false, Angabe.Weg.Length: > 0 })
            {
                HaubeBeruehren(g);
            }
            if (g is { Aus: true, IstLaeufer: true, AmBoden: false })
            {
                // ARK-55: im Sprung abgeschaltet blieb er in der Luft haengen (und war dort eine Auflage); jetzt faellt er auf den Boden
                LaeuferFaellt(g);
            }
            if (g.Aus || g.IstSicherung)
            {
                continue;
            }
            if (g.IstKoloss)
            {
                KolossBewegen(g);
                continue;
            }
            if (g.IstGreifer)
            {
                GreiferBewegen(g);
                continue;
            }
            if (g.IstHaftlaeufer)
            {
                HaftlaeuferBewegen(g);
                continue;
            }
            if (g.IstNull)
            {
                NullBewegen(g);
                continue;
            }
            if (g.IstMine)
            {
                if ((g.Zuendet > 0 && (g.Zuendet -= Dt) <= 0) || Beruehrt(g) || Gegner.Any(k => !k.Aus && k.IstRoboter && !k.Fliegt && !k.IstNull && !k.IstGreifer && Math.Abs(k.X - g.X) < k.Halb && Math.Abs(k.Y - g.Y) < 1))
                {
                    Abschalten(g);
                }
                continue;
            }
            if (g.IstRiese)
            {
                RieseBewegen(g);
                continue;
            }
            if (g.IstRiesenauge)
            {
                RiesenaugeBewegen(g);
                continue;
            }
            if (g.IstLaeufer)
            {
                LaeuferBewegen(g);
                continue;
            }
            if (g.IstSchilddrohne)
            {
                SchilddrohneBewegen(g);
                continue;
            }
            if (g.IstSpaeher)
            {
                SpaeherBewegen(g);
                continue;
            }
            var (dx, dy) = (X - g.X, Y + 0.9f - ((g.Unten + g.Oben) / 2));
            var sieht = g.Angabe.Schiesst && Math.Abs(dx) < Werte.Sicht && Math.Abs(dy) < (g.IstAuge ? 7 : 3.5f);
            if (g.Laedt > 0)
            {
                if ((g.Laedt -= Dt) <= 0)
                {
                    g.Laedt = 0;
                    g.SalveRest = g.Angabe.Salve;
                    SalveWeiter(g);
                }
            }
            else if (g.SalveRest > 0)
            {
                if ((g.SalveZeit -= Dt) <= 0)
                {
                    SalveWeiter(g);
                }
            }
            else
            {
                g.Pause -= Dt;
                if (sieht && g.Pause <= 0)
                {
                    g.Laedt = Werte.Ankuendigung;
                    g.Richtung = dx < 0 ? -1 : 1;
                    (g.ZielX, g.ZielY) = g.Angabe.AufPing && PingDa ? (PingX, PingY) : (X, Y + 0.9f);
                    Melden(Was.GegnerLaedt, g.X, g.Y, Gegner.IndexOf(g));
                }
                else if (g.Angabe.Jagt || g.Alarm > 0)
                {
                    g.Alarm = Math.Max(0, g.Alarm - Dt);
                    if (Math.Abs(dx) < Werte.Sicht && Math.Abs(dx) > 0.2f)
                    {
                        g.Richtung = dx < 0 ? -1 : 1;
                        g.X = Math.Clamp(g.X + (g.Richtung * Werte.KrabblerTempo * Dt), g.Links, g.Rechts);
                    }
                }
                else if (!Aufmerken(g, dx, dy))
                {
                    g.X += g.Richtung * (g.IstAuge ? Werte.AugeTempo : Werte.KrabblerTempo) * Dt;
                    if (g.X <= g.Links || g.X >= g.Rechts)
                    {
                        g.X = Math.Clamp(g.X, g.Links, g.Rechts);
                        g.Richtung = g.X <= g.Links ? 1 : -1;
                    }
                }
            }
            Beruehren(g);
        }
    }

    /// <summary>Ein Krabbler, der die Figur nah vor sich hat, stutzt und kommt dann auf sie zu, aber nie ueber seine Strecke hinaus.</summary>
    private bool Aufmerken(Gegner g, float dx, float dy)
    {
        if (g.IstAuge || Math.Abs(dx) > Werte.AufmerkWeite * (g.Bemerkt ? 1.5f : 1) || Math.Abs(dy) > 2.2f)
        {
            g.Bemerkt = false;
            return false;
        }
        if (!g.Bemerkt)
        {
            (g.Bemerkt, g.Stutzt) = (true, Werte.AufmerkZeit);
            g.Richtung = dx < 0 ? -1 : 1;
            Melden(Was.Bemerkt, g.X, g.Oben, Gegner.IndexOf(g));
        }
        if (g.Stutzt > 0)
        {
            g.Stutzt -= Dt;
        }
        else if (Math.Abs(dx) > 0.2f)
        {
            g.Richtung = dx < 0 ? -1 : 1;
            g.X = Math.Clamp(g.X + (g.Richtung * Werte.AufmerkTempo * Dt), g.Links, g.Rechts);
        }
        return true;
    }

    // ---------- Riesenkrabbler ----------

    private const float RieseSchwung = 6;

    private int RieseGetroffen(Gegner g) => Werte.RieseLeben - g.Leben;

    private void RieseBewegen(Gegner g)
    {
        var (dx, nr) = (X - g.X, Gegner.IndexOf(g));
        var (links, rechts) = (g.Angabe.Von + g.Halb, g.Angabe.Bis - g.Halb);
        g.TutNoch -= Dt;
        switch (g.Tut)
        {
            case Riese.Schlaeft when X > g.Angabe.Von + 1 && X < g.Angabe.Bis && Math.Abs(Y - g.Y) < 1.5f:
                Tun(Riese.Erwacht, 1.3f, Was.RieseWach);
                break;
            case Riese.Erwacht or Riese.Schuettelt when g.TutNoch <= 0:
                Tun(Riese.Geht, 2.4f - (0.3f * RieseGetroffen(g)));
                g.Pause = 0.2f;
                break;
            case Riese.Geht:
                Schießen();
                if (!g.Feuert)
                {
                    g.Richtung = dx < 0 ? -1 : 1;
                    g.X = Math.Clamp(g.X + (Math.Abs(dx) > 3 ? g.Richtung * Werte.KrabblerTempo * Dt : 0), links, rechts);
                    if (g.TutNoch <= 0)
                    {
                        Tun(Riese.Scharrt, Werte.RieseScharrt, Was.RieseScharrt);
                    }
                }
                break;
            case Riese.Scharrt when g.TutNoch <= 0:
                g.Anlauf = g.X;
                Tun(Riese.Rennt, 9, Was.RieseRennt);
                break;
            case Riese.Rennt:
                // immer bis zur Wand: wer ueber ihn hinwegspringt, hat danach seinen Ruecken vor sich
                g.X += g.Richtung * (Werte.RieseAnlauf + (Werte.RieseSchneller * RieseGetroffen(g))) * Dt;
                if (g.X <= links || g.X >= rechts)
                {
                    g.X = Math.Clamp(g.X, links, rechts);
                    if (Math.Abs(g.X - g.Anlauf) < RieseSchwung)
                    {
                        // zu wenig Schwung, um steckenzubleiben: er dreht um. Sonst wartete man einfach neben der Wand auf ihn.
                        (g.Richtung, g.Anlauf) = (-g.Richtung, g.X);
                        break;
                    }
                    Tun(Riese.Steckt, Werte.RieseSteckt, Was.RiesePrallt);
                }
                break;
            case Riese.Steckt when g.TutNoch <= 0:
                Tun(Riese.Geht, 1.6f);
                g.Pause = 0.4f;
                break;
        }
        RieseBeruehren(g);

        void Tun(Riese was, float sekunden, Was? melden = null)
        {
            (g.Tut, g.TutNoch) = (was, sekunden);
            if (melden is { } m)
            {
                Melden(m, g.X, g.Y, nr);
            }
        }

        // eine Salve je Runde, tief genug zum Ueberspringen
        void Schießen()
        {
            if (g.Laedt > 0)
            {
                if ((g.Laedt -= Dt) <= 0)
                {
                    g.Laedt = 0;
                    g.SalveRest = g.Angabe.Salve;
                    SalveWeiter(g);
                    g.Pause = 99;
                }
            }
            else if (g.SalveRest > 0)
            {
                if ((g.SalveZeit -= Dt) <= 0)
                {
                    SalveWeiter(g);
                    g.Pause = 99;
                }
            }
            else if ((g.Pause -= Dt) <= 0 && Math.Abs(dx) > 3 && Math.Abs(dx) < Werte.Sicht)
            {
                g.Laedt = Werte.Ankuendigung;
                g.Richtung = dx < 0 ? -1 : 1;
                Melden(Was.GegnerLaedt, g.X, g.Y, nr);
            }
        }
    }

    /// <summary>
    /// Von oben federt man immer ab; nur solange er feststeckt, trifft man dabei den Schalter. Von der Seite tut er weh, außer er schlaeft, aber nur wo
    /// sein sichtbarer Koerper die Figur erreicht (<see cref="RieseKoerper"/>); fuers Draufspringen bleibt der ganze Kasten wie bisher.
    /// </summary>
    private void RieseBeruehren(Gegner g)
    {
        if (!Beruehrt(g))
        {
            return;
        }
        if (Vy < -0.5f && Y > g.Oben - 0.6f)
        {
            DraufSpringen(g, g.Tut == Riese.Steckt, () => (g.Tut, g.TutNoch) = (Riese.Schuettelt, 1));
        }
        else if (g.Tut is not (Riese.Schlaeft or Riese.Erwacht or Riese.Schuettelt) && RieseKoerperBeruehrt(g))
        {
            Treffen();
        }
    }

    /// <summary>
    /// Weisung ARK-30 (Nico: „wenn man in der Naehe von seinem Bein schon ist, kriegt man schon ein Leben abgezogen“): wie weit der sichtbare Koerper
    /// des wachen Riesenkrabblers von seiner Mitte reicht, je Hoehe ueber seinem Boden, nach vorn (in Blickrichtung) und nach hinten. Gemessen mit der
    /// Probe <c>--rieseform</c> am gezeichneten Modell in allen Bewegungen eines ganzen Kampfes (Median); unten bleibt die bisherige Breite, die die
    /// Beine sogar noch uebertreffen, so trifft er nie frueher als vorher. Der Kasten der Regeln (1,65 m) reichte oben viel weiter als der Ruecken.
    /// </summary>
    public static readonly (float Ab, float Vorn, float Hinten)[] RieseKoerper = [(0, 1.65f, 1.65f), (1.5f, 1.52f, 1.12f), (2, 0.46f, 0.76f)];

    /// <summary>Erreicht der sichtbare Koerper des Riesen die Figur?</summary>
    private bool RieseKoerperBeruehrt(Gegner g)
    {
        var (dx, unten, oben) = ((X - g.X) * g.Richtung, Y - g.Y, Y + Hoehe - g.Y);
        for (var i = 0; i < RieseKoerper.Length; i++)
        {
            var (ab, bis) = (RieseKoerper[i].Ab, i + 1 < RieseKoerper.Length ? RieseKoerper[i + 1].Ab : g.Oben - g.Y);
            var reicht = dx >= 0 ? RieseKoerper[i].Vorn : RieseKoerper[i].Hinten;
            if (unten < bis && oben > ab && Math.Abs(dx) <= Halb + reicht)
            {
                return true;
            }
        }
        return false;
    }

    // ---------- Riesenauge ----------

    /// <summary>Mitte des Riesenauges ueber dem Boden: schwebend und liegend.</summary>
    private const float AugeHoch = 6, AugeTief = 1.25f;

    /// <summary>Steht es in der Ebene der Figur? Fuer den Strahl weicht es nach hinten aus und ist dort nicht zu beruehren.</summary>
    private static bool AugeDa(Gegner g) => g.Blickt is Riesenauge.Schwebt or Riesenauge.Heiss or Riesenauge.Offen or Riesenauge.Schuettelt;

    private void RiesenaugeBewegen(Gegner g)
    {
        var (nr, dran) = (Gegner.IndexOf(g), RieseGetroffen(g));
        var (links, rechts, grund) = (g.Angabe.Von, g.Angabe.Bis, g.Angabe.Y);
        g.TutNoch -= Dt;
        switch (g.Blickt)
        {
            case Riesenauge.Schlaeft when X > links + 5 && X < rechts && Math.Abs(Y - grund) < 1.5f:
                Tun(Riesenauge.Erwacht, 1.4f, Was.RieseWach);
                break;
            case Riesenauge.Erwacht when g.TutNoch <= 0:
                Schweben(2.6f);
                break;
            case Riesenauge.Schuettelt when g.TutNoch <= 0:
                Schweben(2.6f - (0.3f * dran));
                break;
            case Riesenauge.Schwebt:
                g.Y = Math.Min(grund + AugeHoch, g.Y + (6 * Dt));
                Schießen();
                if (!g.Feuert)
                {
                    g.Richtung = X < g.X ? -1 : 1;
                    if (Math.Abs(X - g.X) > 2.5f)
                    {
                        g.X = Math.Clamp(g.X + (g.Richtung * 2 * Werte.AugeTempo * Dt), links + g.Halb, rechts - g.Halb);
                    }
                    if (g.TutNoch <= 0)
                    {
                        // der Strahl beginnt an der Wand, von der die Figur weiter weg ist
                        g.StrahlRichtung = X < (links + rechts) / 2 ? -1 : 1;
                        g.StrahlX = g.StrahlRichtung > 0 ? links : rechts;
                        g.StrahlRest = dran > 0 ? 1 : 0;
                        Tun(Riesenauge.Zielt, 1.1f, Was.StrahlLaedt);
                    }
                }
                break;
            case Riesenauge.Zielt when g.TutNoch <= 0:
                Tun(Riesenauge.Strahlt, 99, Was.Strahl);
                break;
            case Riesenauge.Strahlt:
                g.StrahlX += g.StrahlRichtung * (Werte.StrahlTempo + (Werte.StrahlSchneller * dran)) * Dt;
                if (Schutz <= 0 && Math.Abs(g.StrahlX - X) < Werte.StrahlHalb + Halb && Y < grund + Werte.StrahlHoehe)
                {
                    Treffen();
                }
                if (g.StrahlX > links && g.StrahlX < rechts)
                {
                    break;
                }
                g.StrahlX = Math.Clamp(g.StrahlX, links, rechts);
                if (g.StrahlRest-- > 0)
                {
                    g.StrahlRichtung = -g.StrahlRichtung;
                    break;
                }
                // sinkt auf der Seite herunter, auf der die Figur nicht steht
                g.X = ((links + rechts) / 2) + (X < (links + rechts) / 2 ? 4 : -4);
                g.Klappe = Werte.KlappeLeben;
                Tun(Riesenauge.Sinkt, 0.8f, Was.AugeSinkt);
                break;
            case Riesenauge.Sinkt:
                g.Y = grund + AugeTief + ((AugeHoch - AugeTief) * Math.Clamp(g.TutNoch / 0.8f, 0, 1));
                if (g.TutNoch <= 0)
                {
                    if (Beruehrt(g))
                    {
                        // wer doch darunter steht, wird beiseite geschoben statt zerdrueckt
                        X = X < g.X ? g.X - g.Halb - Halb - 0.05f : g.X + g.Halb + Halb + 0.05f;
                    }
                    Tun(Riesenauge.Heiss, Werte.AugeHeiss, Was.RiesePrallt);
                }
                break;
            case Riesenauge.Heiss or Riesenauge.Offen when g.TutNoch <= 0:
                Schweben(2);
                break;
        }
        if (AugeDa(g))
        {
            RiesenaugeBeruehren(g);
        }

        void Schweben(float sekunden)
        {
            Tun(Riesenauge.Schwebt, sekunden);
            g.Pause = 0.9f;
        }

        void Tun(Riesenauge was, float sekunden, Was? melden = null)
        {
            (g.Blickt, g.TutNoch) = (was, sekunden);
            if (melden is { } m)
            {
                Melden(m, g.X, g.Unten, nr);
            }
        }

        // eine Salve je Runde auf die Stelle, an der die Figur beim Aufleuchten stand
        void Schießen()
        {
            if (g.Laedt > 0)
            {
                if ((g.Laedt -= Dt) > 0)
                {
                    return;
                }
                (g.Laedt, g.SalveRest) = (0, g.Angabe.Salve);
            }
            else if (g.SalveRest == 0)
            {
                if ((g.Pause -= Dt) <= 0)
                {
                    g.Laedt = Werte.Ankuendigung;
                    (g.ZielX, g.ZielY) = (X, Y + 0.9f);
                    Melden(Was.GegnerLaedt, g.X, g.Y, nr);
                }
                return;
            }
            else if ((g.SalveZeit -= Dt) > 0)
            {
                return;
            }
            SalveWeiter(g);
            g.Pause = 99;
        }
    }

    /// <summary>Nur die Schrotflinte bringt die Klappe auf, und nur solange es ueberhitzt am Boden liegt; alles andere prallt ab.</summary>
    private void KlappeTreffen(Gegner g, Schuss s)
    {
        var nr = Gegner.IndexOf(g);
        if (g.Blickt != Riesenauge.Heiss || !s.Bricht)
        {
            Melden(Was.Abprall, s.X, s.Y, nr);
            return;
        }
        Melden(Was.KlappeTreffer, s.X, s.Y, nr);
        if (--g.Klappe <= 0)
        {
            (g.Blickt, g.TutNoch) = (Riesenauge.Offen, Werte.AugeOffen);
            Melden(Was.KlappeAuf, g.X, g.Oben, nr);
        }
    }

    private void RiesenaugeBeruehren(Gegner g)
    {
        if (!Beruehrt(g))
        {
            return;
        }
        if (Vy < -0.5f && Y > g.Oben - 0.6f)
        {
            DraufSpringen(g, g.Blickt == Riesenauge.Offen, () => (g.Blickt, g.TutNoch) = (Riesenauge.Schuettelt, 1));
        }
        else if (g.Blickt != Riesenauge.Schuettelt)
        {
            Treffen();
        }
    }

    /// <summary>Auf einem großen Gegner federt man immer ab; <paramref name="offen"/> = dabei trifft man seinen Schalter.</summary>
    private void DraufSpringen(Gegner g, bool offen, Action schuetteln)
    {
        var nr = Gegner.IndexOf(g);
        Y = g.Oben;
        Vy = Werte.Absprung;
        _doppelt = true;
        _aufstieg = Stampft = false;
        if (!offen)
        {
            Melden(Was.Abprall, X, g.Oben, nr);
            return;
        }
        PingLadung = Math.Min(PingMax, PingLadung + 1);
        g.Leben--;
        Melden(Was.RieseTreffer, X, g.Oben, nr);
        schuetteln();
        if (g.Leben > 0)
        {
            return;
        }
        g.Aus = true;
        Abgeschaltet++;
        Schuesse.RemoveAll(s => !s.Eigen);
        Wellen.Clear();
        Melden(Was.RieseAus, g.X, g.Unten, nr);
        Ausloesen("riese");
    }

    /// <summary>Naechster Schuss der Salve; die Pause beginnt erst nach dem letzten.</summary>
    private void SalveWeiter(Gegner g)
    {
        g.SalveRest--;
        g.SalveZeit = Werte.SalvenAbstand;
        g.Pause = Ruhig ? Werte.PauseRuhig : Werte.Pause;
        Abfeuern(g);
    }

    private void Abfeuern(Gegner g)
    {
        float vx = g.Richtung * Werte.SchussTempo, vy = 0, y = g.Y + g.Kanone;
        if (g.IstKoloss)
        {
            y = g.Y + KolossKanone;
        }
        if (g.IstHaftlaeufer)
        {
            // kopfueber schiesst er unter sich, dorthin, wo die Figur beim Aufleuchten stand
            var (hx, hy) = (g.ZielX - g.X, g.ZielY - g.Unten);
            var hl = MathF.Max(0.1f, MathF.Sqrt((hx * hx) + (hy * hy)));
            Schuesse.Add(new Schuss { X = g.X, Y = g.Unten, Vx = hx / hl * Werte.SchussTempo, Vy = hy / hl * Werte.SchussTempo, Rest = 20 });
            Melden(Was.GegnerSchuss, g.X, g.Unten, Gegner.IndexOf(g));
            return;
        }
        if (g.Fliegt || g.IstRiesenauge || g.IstKoloss || g.IstNull)
        {
            var (zx, zy) = (g.ZielX - g.X, g.ZielY - (g.IstKoloss ? y : g.IstSpaeher ? g.Y - SpaeherLampeTief : g.Y));
            var l = MathF.Max(0.1f, MathF.Sqrt((zx * zx) + (zy * zy)));
            (vx, vy, y) = (zx / l * Werte.SchussTempo, zy / l * Werte.SchussTempo, g.IstKoloss ? y : g.Y);
        }
        if (g.IstSpaeher)
        {
            // ARK-55 Fund 3: die Suchdrohne schiesst aus ihrer Lampe (wo auch der Kegel beginnt), am Rand der Lampe in Zielrichtung
            var (lx, ly) = (g.X, g.Y - SpaeherLampeTief);
            Schuesse.Add(new Schuss { X = lx + (vx / Werte.SchussTempo * SpaeherLampeRand), Y = ly + (vy / Werte.SchussTempo * SpaeherLampeRand), Vx = vx, Vy = vy, Rest = 20, AufPing = g.Angabe.AufPing });
            Melden(Was.GegnerSchuss, g.X, ly, Gegner.IndexOf(g));
            return;
        }
        Schuesse.Add(new Schuss { X = g.X + (vx / Werte.SchussTempo * Math.Max(0.9f, g.Halb + 0.05f)), Y = y + (vy / Werte.SchussTempo * Math.Max(0.9f, g.IstRiesenauge || g.IstNull ? g.Halb : 0)), Vx = vx, Vy = vy, Rest = 20, AufPing = g.Angabe.AufPing });
        Melden(Was.GegnerSchuss, g.X, y, Gegner.IndexOf(g));
    }

    /// <summary>Nur fuer die Probe <c>--rieseform</c>: sehen die Regeln eine Beruehrung?</summary>
    public bool BeruehrtFuerProbe(Gegner g) => Beruehrt(g) && (!g.IstRiese || RieseKoerperBeruehrt(g));

    /// <summary>Nur fuer die Probe: wuerde die Figur, um <paramref name="dx"/> neben ihm und <paramref name="fuesse"/> ueber seinem Boden, ihn beruehren?</summary>
    public bool BeruehrtFuerProbe(Gegner g, float dx, float fuesse)
    {
        var (x, y) = (X, Y);
        (X, Y) = (g.X + dx, g.Y + fuesse);
        var ja = BeruehrtFuerProbe(g);
        (X, Y) = (x, y);
        return ja;
    }

    private bool Beruehrt(Gegner g) => Math.Abs(X - g.X) <= Halb + g.Halb && Y <= g.Oben && Y + Hoehe >= g.Unten;

    private void Beruehren(Gegner g)
    {
        if (!Beruehrt(g))
        {
            return;
        }
        if (Kopfueber)
        {
            // gespiegelt: auf einen, der an der Decke laeuft, faellt man von unten
            if (Vy > 0.5f && Y + Hoehe < g.Unten + 0.45f)
            {
                Y = g.Unten - Hoehe;
                Vy = -Werte.Absprung * 0.75f;
                _doppelt = true;
                _aufstieg = Stampft = false;
                Melden(Was.Kopfsprung, g.X, g.Unten);
                Abschalten(g);
            }
            else
            {
                Treffen();
            }
            return;
        }
        if (Vy < -0.5f && Y > g.Oben - 0.45f && Geschuetzt(g))
        {
            // unter der Kuppel: man federt ab, ohne ihn abzuschalten
            Y = g.Oben;
            Vy = Werte.Absprung * 0.75f;
            _doppelt = true;
            _aufstieg = Stampft = false;
            Melden(Was.Abprall, X, g.Oben, Gegner.IndexOf(g));
            return;
        }
        if (Vy < -0.5f && Y > g.Oben - 0.45f)
        {
            Y = g.Oben;
            Vy = Werte.Absprung * (g.Fliegt ? 1 : 0.75f);
            _doppelt = true;
            _aufstieg = Stampft = false;
            PingLadung = Math.Min(PingMax, PingLadung + 1);
            Melden(Was.Kopfsprung, g.X, g.Oben);
            Abschalten(g);
        }
        else if (!g.IstSchilddrohne)
        {
            // die Schilddrohne greift selbst nicht an
            Treffen();
        }
    }

    private void Abschalten(Gegner g)
    {
        g.Aus = true;
        g.Laedt = g.SalveRest = 0;
        if (g.IstMine)
        {
            Explodieren(g);
            return;
        }
        Melden(Was.GegnerAus, g.X, g.Y, Gegner.IndexOf(g));
        if (g.IstRoboter)
        {
            Abgeschaltet++;
            return;
        }
        if (Gegner.Find(k => k.IstNull && !k.Aus) is { } herr)
        {
            NullVerliertSicherung(herr);
        }
        for (var i = 0; i < Level.Sperren.Count; i++)
        {
            var s = Level.Sperren[i];
            if (s.Art == "tor" && !SperreOffen[i] && s.Gruppe == g.Angabe.Gruppe && Gegner.All(k => k.Aus || !k.IstSicherung || k.Angabe.Gruppe != s.Gruppe))
            {
                SperreOffen[i] = true;
                Melden(Was.TorAuf, s.Von, s.Unten, i);
            }
        }
    }

    /// <summary>Trifft alles im Umkreis: Krabbler und Augen gehen aus, Nachbarminen gleich mit, und auch die Figur verliert ein Herz. Ping hilft hier nicht.</summary>
    private void Explodieren(Gegner mine)
    {
        var (x, y) = (mine.X, mine.Y + 0.6f);
        Melden(Was.Explosion, x, y, Gegner.IndexOf(mine));
        foreach (var g in Gegner)
        {
            var (dx, dy) = (Math.Max(0, Math.Abs(g.X - x) - g.Halb), y - Math.Clamp(y, g.Unten, g.Oben));
            if (g.Aus || g.IstSicherung || g.IstGross || Geschuetzt(g) || (dx * dx) + (dy * dy) > Werte.MinenRadius * Werte.MinenRadius)
            {
                continue;
            }
            if (g.IstMine)
            {
                g.Zuendet = g.Zuendet > 0 ? g.Zuendet : Werte.MinenKette;
            }
            else
            {
                Abschalten(g);
            }
        }
        if (Nah(x, y, Werte.MinenRadius))
        {
            Treffen();
        }
    }

    // ---------- Zuruecksetzen ----------

    private void AmPultWeiter()
    {
        var (x, y) = LetztesPult < 0 ? (Level.StartX, Level.StartY) : (Level.Dinge[LetztesPult].X, Level.Dinge[LetztesPult].Y);
        Setzen(x, y);
        Herzen = HerzenMax;
        PingLadung = PingMax;
        Schutz = Werte.Unverwundbar;
        for (var i = 0; i < Gegner.Count; i++)
        {
            // eine ausgeschaltete Sicherung bleibt aus: ihr Tor ist schon offen
            if (Gegner[i].Angabe.Bis > x && !(Gegner[i].IstSicherung && Gegner[i].Aus))
            {
                Gegner[i] = Neu(Gegner[i].Angabe);
            }
        }
        Melden(Was.Zurueckgesetzt, x, y);
    }

    private void Setzen(float x, float y)
    {
        (X, Y, Vx, Vy, _sicherX, _sicherY) = (x, y, 0, 0, x, y);
        AmBoden = true;
        Rutscht = Stampft = false;
        _haften = 0;
        Schuesse.Clear();
        Wellen.Clear();
        Arm = default;
        Zuruecksetzen4();
    }

    private void Melden(Was was, float x, float y, int nr = 0) => Ereignisse.Add(new(was, x, _gespiegelt ? -y : y, nr));
}
