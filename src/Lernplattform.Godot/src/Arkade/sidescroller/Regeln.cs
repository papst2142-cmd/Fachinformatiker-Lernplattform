namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>Was der Spieler gerade tut (aus den Godot-Aktionen, fuer alle Geraete gleich).</summary>
/// <param name="Ziel">Punkt der Spielebene, auf den Maus oder Zielstick zeigen; ohne ihn hilft das Spiel beim Zielen (nur Tasten, Zielstick in Ruhe).</param>
public readonly record struct Eingabe(float X, float Y, bool Echolot, bool Greifarm, (float X, float Y)? Ziel = null);

public enum Ausgang
{
    Laeuft,
    Geschafft,
    Verloren,
}

/// <summary>Was in einem Schritt geschehen ist (fuer Ton und Anzeige).</summary>
public enum Ereignis
{
    Ring,
    FlickBeginn,
    Geflickt,
    BalkenWeg,
    SignalDurch,
    Lahm,
    KrabbeGetroffen,
    KrabbeSchneidet,
    Entdeckt,
    NeuerBruch,
    GegnerWeg,
    MineGegriffen,
    MineGeworfen,
    MineKnall,
    Kiste,
    NetzBeginn,
    NetzWeg,
    AnkerKommt,
    AnkerWarnt,
    AnkerSchlag,
    AnkerAbprall,
    GliedGetroffen,
    GliedAuf,
    AnkerFaellt,
    Dampf,
    BohrerWarnt,
    BohrerSaust,
    StroemungBeginn,
    KnaeuelKommt,
    GreiferZielt,
    GreiferStoesst,
    GreiferVerheddert,
    EndeFrei,
    KabelGezogen,
    KnaeuelWeg,
    Notgeflickt,
    Hinweis,
    // ab Abschnitt 11
    FallWarnt,
    Faellt,
    Aufschlag,
    Vereist,
    EisBricht,
    FingerZurueck,
    KielKommt,
    BimsGetroffen,
    Biss,
    SogWarnt,
    MineFrei,
    BossKommt,
    BossTreffer,
    BossBesiegt,
    RissLeuchtet,
    SchlotGlueht,
    Ausbruch,
    DeckelGegriffen,
    DeckelFaellt,
    SchlotZu,
    FaengerNaht,
    Maul,
    Geblendet,
    SchlagWarnt,
    Schlag,
    ArmLos,
    Tinte,
    AugenAuf,
    // Tiere ab ARK-62
    TierKommt,
    TierWarnt,
    TierZurueck,
    TierStupst,
    TierGegriffen,
    BlasePlatzt,
    RingGeschluckt,
    // versunkene Stadt ab Abschnitt 31
    SaeuleWarnt,
    SaeuleFaellt,
    SaeuleSchlag,
    TorWarnt,
    TorFaehrt,
    KugelPoltert,
    SpiegelGedreht,
    GesichtWarnt,
    GesichtStoesst,
    SiegelGetroffen,
    SiegelAuf,
    Benommen,
    KernGegriffen,
    KernFaellt,
    Geschafft,
    Verloren,
}

public readonly record struct Meldung(Ereignis Art, float X, float Y, string Text = "");

public sealed class Bruch(float meter, bool gerissen, bool verdeckt = false)
{
    public float Meter { get; } = meter;
    /// <summary>Erst im Spiel entstanden, durch eine Krabbe oder den Schleppanker.</summary>
    public bool Gerissen { get; } = gerissen;
    /// <summary>Liegt unter dichtem Tang oder ist in der Tiefsee erloschen.</summary>
    public bool Verdeckt { get; } = verdeckt;
    /// <summary>So viele Sekunden leuchtet er nach dem letzten Schallring noch.</summary>
    public float Gezeigt { get; internal set; }
    /// <summary>Ohne Tang immer zu sehen; ein angefangener bleibt zu sehen.</summary>
    public bool Zusehen => !Verdeckt || Gezeigt > 0 || Fortschritt > 0 || Vorbei;
    public bool Geflickt { get; internal set; }
    /// <summary>Das Signal ist hier schon vorbei (geflickt oder nicht).</summary>
    public bool Vorbei { get; internal set; }
    /// <summary>0 bis 1.</summary>
    public float Fortschritt { get; internal set; }
    /// <summary>Unter einer Eiskruste: erst ein Schallring legt ihn frei.</summary>
    public bool Vereist { get; internal set; }
    /// <summary>Haengt frei und schwingt (<see cref="Regeln.BruchX"/>).</summary>
    public bool Schwingt { get; init; }
    /// <summary>So lange ist er offen, waehrend ein grosser Gegner das Signal aufhaelt.</summary>
    public float Alter { get; internal set; }
}

public sealed class Krabbe(float meter, bool panzer = false)
{
    /// <summary>Gepanzert: Schallringe schieben sie nur zurueck, vertreiben kann sie erst eine Magnetmine.</summary>
    public bool Panzer { get; } = panzer;
    public float Meter { get; internal set; } = meter;
    public int Treffer { get; internal set; }
    public int Schnitte { get; internal set; }
    /// <summary>Zeit bis zum naechsten Schnitt.</summary>
    public float Pause { get; internal set; }
    /// <summary>0 = laeuft, sonst laeuft der Schnitt seit so vielen Sekunden (die Scheren klappern als Warnung).</summary>
    public float Schneidet { get; internal set; }
    public float Schub { get; internal set; }
    public bool Wach { get; internal set; }
    /// <summary>Nach dem Vertreiben: seit so vielen Sekunden auf der Flucht vom Kabel weg (nur noch Anzeige).</summary>
    public float Flucht { get; internal set; }
    public bool Weg => Flucht > 0;
}

public sealed class Qualle(float x, float hoehe, float takt, string farbe = "")
{
    public string Farbe { get; } = farbe;
    public float X { get; internal set; } = x;
    public float Y { get; internal set; }
    public float Hoehe { get; internal set; } = hoehe;
    /// <summary>Lauf durch aus - Warnung - an.</summary>
    public float Takt { get; internal set; } = takt;
    public float SchubX { get; internal set; }
    public bool FeldAn { get; internal set; }
    public bool Warnt { get; internal set; }
    public bool Weg { get; internal set; }
    /// <summary>Treibt so schnell quer durchs Bild (Quallenketten), Meter je Sekunde nach rechts.</summary>
    public float Drift { get; internal set; }
}

public enum MinenZustand
{
    Treibt,
    AmArm,
    Fliegt,
    Weg,
    /// <summary>Steckt im Eis des Eisbergs; ein Schallring loest sie.</summary>
    Eis,
}

public sealed class Mine(float x, float y)
{
    public float X { get; internal set; } = x;
    public float Y { get; internal set; } = y;
    public float RuheY { get; } = y;
    public float VX { get; internal set; }
    public float VY { get; internal set; }
    /// <summary>Der laufende Wurf; er endet genau an seinem Ziel.</summary>
    public Wurf Wurf { get; internal set; }
    /// <summary>0 bis 1 auf dem Weg zum Ziel.</summary>
    public float Geflogen { get; internal set; }
    /// <summary>Ein Knall in der Naehe hat sie gezuendet: Zeit bis zu ihrem eigenen Knall (0 = nicht gezuendet).</summary>
    public float Zuender { get; internal set; }
    /// <summary>Beim Wurf stand ein Stoerer in der Zielhilfe.</summary>
    public bool Gezielt { get; internal set; }
    public MinenZustand Zustand { get; internal set; }
}

/// <summary>
/// Flug einer geworfenen Mine: ein flacher Bogen, der genau an <see cref="Ziel"/> endet. Dieselbe Rechnung zeichnet vor dem Wurf die Wurflinie,
/// darum zeigt sie immer die Wahrheit. Beide Punkte stehen fest in der Welt, nicht am Bildschirm.
/// </summary>
public readonly record struct Wurf((float X, float Y) Von, (float X, float Y) Ziel)
{
    public float Weite => MathF.Sqrt(((Ziel.X - Von.X) * (Ziel.X - Von.X)) + ((Ziel.Y - Von.Y) * (Ziel.Y - Von.Y)));

    /// <param name="t">0 = Greifarm, 1 = Ziel.</param>
    public (float X, float Y) Ort(float t) => (Von.X + ((Ziel.X - Von.X) * t), Von.Y + ((Ziel.Y - Von.Y) * t) + (Weite * 0.36f * t * (1 - t)));
}

public sealed class Kiste(float x, float y)
{
    public float X { get; } = x;
    public float Y { get; } = y;
    public bool Weg { get; internal set; }
}

/// <summary>Treibnetz: bremst das Boot, bis der Greifarm es aufschneidet.</summary>
public sealed class Treibnetz(float x, float y)
{
    public float X { get; } = x;
    public float Y { get; } = y;
    /// <summary>0 bis 1; ein angeschnittenes behaelt seinen Fortschritt.</summary>
    public float Fortschritt { get; internal set; }
    /// <summary>Nach dem Aufschneiden: sinkt seit so vielen Sekunden zu Boden (nur noch Anzeige).</summary>
    public float Sinkt { get; internal set; }
    public bool Weg => Sinkt > 0;
}

public enum AnkerZustand
{
    Wartet,
    Kommt,
    Oben,
    Warnt,
    Senkt,
    Schleift,
    Hebt,
    /// <summary>Das Schiff faehrt mit ihm davon.</summary>
    Faehrt,
    /// <summary>Kette gerissen: er faellt und bleibt neben dem Kabel liegen.</summary>
    Gefallen,
    Weg,
}

/// <summary>Gelbes, schwaches Glied in der Ankerkette.</summary>
public sealed class Kettenglied(int platz)
{
    public int Platz { get; } = platz;
    public int Treffer { get; internal set; }
    /// <summary>Aufgesprengt; die Kette reisst, wenn alle gelben offen sind.</summary>
    public bool Auf { get; internal set; }
}

/// <summary>
/// Schleppanker, der grosse Gegner am Ankerplatz: ein Schiff ueber dem Bild zieht ihn mit dem Signal mit. Er setzt immer wieder auf, schleift
/// ueber das Kabel und reisst es auf. Der Anker selbst ist unzerstoerbar, nur die gelben Glieder seiner Kette nicht.
/// </summary>
public sealed class Anker(float meter, IEnumerable<int> glieder)
{
    /// <summary>Hoeher liegt kein gelbes Glied: dort waere es auch bei gesenktem Anker nicht zu treffen.</summary>
    public const int OberstesGlied = 5;
    /// <summary>Vom Fuss bis zur Mitte des Rings, von dort bis zum ersten Glied und von Glied zu Glied, dazu die Neigung der Kette zum Schiff hin.</summary>
    public const float RingHoch = 4.5f, ErstesGlied = 0.95f, GliedAbstand = 0.95f, Neigung = 0.4f;

    public float Meter { get; } = meter;
    public IReadOnlyList<Kettenglied> Glieder { get; } = [.. glieder.Select(g => new Kettenglied(g))];
    public float X { get; internal set; }
    /// <summary>So hoch schwebt der Fuss ueber dem Kabel.</summary>
    public float Hoch { get; internal set; }
    public AnkerZustand Zustand { get; internal set; }
    /// <summary>Sekunden in diesem Zustand.</summary>
    public float Uhr { get; internal set; }
    /// <summary>So oft hat er schon aufgesetzt.</summary>
    public int Aufgesetzt { get; internal set; }
    /// <summary>Wo er zuletzt einen Bruch gerissen hat.</summary>
    internal float RissBei { get; set; }
    /// <summary>Haengt am Schiff und stoert.</summary>
    public bool Haengt => Zustand is > AnkerZustand.Wartet and < AnkerZustand.Gefallen;
    /// <summary>Das Glied, an dem die Kette gerissen ist.</summary>
    public int RissPlatz { get; internal set; }
}

public sealed class Ring
{
    public float X { get; internal set; }
    public float Y { get; internal set; }
    public float RX { get; internal init; }
    public float RY { get; internal init; }
    public float Weg { get; internal set; }
    internal readonly HashSet<object> Getroffen = [];
}

/// <summary>
/// Die Spielregeln von „Lichtleiter“ ohne Godot, in festem Takt (<see cref="Takt"/>): gleiche Eingaben ergeben immer dasselbe Spiel, darum
/// spielt der automatische Spieler der Pruefung (<c>werkzeuge/arkade_lichtleiter/pruefung</c>) genau dieses Spiel. Alle Zahlen kommen
/// aus dem Paket (<see cref="Werte"/>, <see cref="Abschnitt"/>); die Anzeige (<see cref="LichtleiterSpiel"/>) liest nur.
/// </summary>
public sealed partial class Regeln
{
    /// <summary>Ein Rechenschritt in Sekunden.</summary>
    public const float Takt = 1f / 60f;

    private readonly Werte _w;
    private readonly Abschnitt _a;
    private readonly List<Bruch> _brueche = [];
    private readonly List<Krabbe> _krabben = [];
    private readonly List<Qualle> _quallen = [];
    private readonly List<Mine> _minen = [];
    private readonly List<Kiste> _kisten = [];
    private readonly List<Treibnetz> _netze = [];
    private readonly List<Anker> _anker = [];
    private readonly List<Ring> _ringe = [];
    private readonly List<Meldung> _meldungen = [];
    private readonly Queue<Vorkommen> _hinweise;
    private float _ringPause;
    private bool _greifarmVorher;
    private float _dockVersatz;

    /// <param name="mit">Balken und Punkte aus der vorigen Etappe der Endlosfahrt.</param>
    public Regeln(Abschnitt abschnitt, Werte werte, bool ruhig, (int Balken, int Punkte)? mit = null)
    {
        _a = abschnitt;
        _w = werte;
        Ruhig = ruhig;
        Tempo = ruhig ? abschnitt.TempoRuhig : abschnitt.TempoNormal;
        (Balken, Punkte) = mit ?? (werte.Balken, 0);
        Notflicken = werte.Notflicken;
        foreach (var v in abschnitt.Vorkommen)
        {
            var y = abschnitt.KabelHoehe(v.Meter) + v.Hoehe;
            switch (v.Art)
            {
                case "bruch": _brueche.Add(new Bruch(v.Meter, false, v.Verdeckt) { Vereist = v.Vereist, Schwingt = v.Schwingt }); break;
                case "krabbe": _krabben.Add(new Krabbe(v.Meter, v.Panzer) { Pause = werte.KrabbePause }); break;
                case "qualle": _quallen.Add(new Qualle(v.Meter, v.Hoehe, (v.Takt ?? v.Meter) % (werte.QualleAn + werte.QualleAus), v.Farbe) { Y = y, Drift = v.Kraft.Length == 2 ? v.Kraft[0] : 0 }); break;
                case "mine": _minen.Add(new Mine(v.Meter, y)); break;
                case "kiste": _kisten.Add(new Kiste(v.Meter, y)); break;
                case "netz": _netze.Add(new Treibnetz(v.Meter, y)); break;
                case "anker": _anker.Add(new Anker(v.Meter, v.Glieder)); break;
                case "ventil": _ventile.Add(new Ventil(v.Meter, v.Hoehe) { Takt = (v.Takt ?? v.Meter) % (werte.DampfAus + werte.DampfAn) }); break;
                case "bohrer": _bohrer.Add(new Bohrer(v.Meter, y)); break;
                case "stroemung": _stroemungen.Add(new Stroemung(v.Meter, v.Laenge, v.Kraft[0], v.Kraft[1], v.Lenkt)); break;
                case "knaeuel": Knaeuel = new Knaeuel(v.Meter, v.Kabel); break;
                default: NeuesVorkommen(v); break;
            }
        }
        _hinweise = new Queue<Vorkommen>(abschnitt.Vorkommen.Where(v => v.Art == "hinweis").OrderBy(v => v.Meter));
        BootX = Links + (werte.FeldBreite * 0.4f);
        BootY = abschnitt.KabelHoehe(BootX) + 4f;
    }

    public bool Ruhig { get; }
    public float Tempo { get; }
    public float Zeit { get; private set; }
    public float Signal { get; private set; }
    public int Balken { get; private set; }
    public int Punkte { get; private set; }
    public Ausgang Ausgang { get; private set; }
    public float BootX { get; private set; }
    public float BootY { get; private set; }
    /// <summary>Eigene Fahrt gegenueber dem wandernden Bild.</summary>
    public float BootVX { get; private set; }
    public float BootVY { get; private set; }
    public float Lahm { get; private set; }
    public float Schutz { get; private set; }
    /// <summary>Der Bruch, an dem der Greifarm gerade arbeitet.</summary>
    public Bruch? AmBruch { get; private set; }
    public Mine? AmArm { get; private set; }
    /// <summary>Das Netz, das der Greifarm gerade schneidet.</summary>
    public Treibnetz? AmNetz { get; private set; }
    /// <summary>Das Netz, in dem das Boot haengt.</summary>
    public Treibnetz? ImNetz { get; private set; }

    /// <summary>Linker Bildrand in Metern: das Bild wandert mit dem Signal.</summary>
    public float Links => Signal - _w.SignalAbstand;
    public float Rechts => Links + _w.FeldBreite;
    public Werte Werte => _w;
    public Abschnitt Abschnitt => _a;
    public IReadOnlyList<Bruch> Brueche => _brueche;
    public IReadOnlyList<Krabbe> Krabben => _krabben;
    public IReadOnlyList<Qualle> Quallen => _quallen;
    public IReadOnlyList<Mine> Minen => _minen;
    public IReadOnlyList<Kiste> Kisten => _kisten;
    public IReadOnlyList<Treibnetz> Netze => _netze;
    public IReadOnlyList<Anker> AlleAnker => _anker;
    public IReadOnlyList<Ring> Ringe => _ringe;
    /// <summary>So hoch darf das Boot steigen: das Bild wandert mit dem Gefaelle.</summary>
    public float Decke => _a.Grund((Links + Rechts) / 2) + _w.FeldHoehe - _w.PlatzOben - _a.Tiefer;
    /// <summary>So viele Brueche schliessen sich noch von allein.</summary>
    public int Notflicken { get; private set; }

    /// <summary>Ein Schritt. Die Liste gilt bis zum naechsten Aufruf.</summary>
    public IReadOnlyList<Meldung> Schritt(Eingabe e)
    {
        _meldungen.Clear();
        if (Ausgang != Ausgang.Laeuft)
        {
            return _meldungen;
        }
        Zeit += Takt;
        Signal += Haelt ? 0 : Tempo * Takt;
        while (_hinweise.TryPeek(out var h) && h.Meter <= Rechts)
        {
            _hinweise.Dequeue();
            Melden(Ereignis.Hinweis, h.Meter, 0, h.Text);
        }
        Lahm = MathF.Max(0, Lahm - Takt);
        Schutz = MathF.Max(0, Schutz - Takt);
        if (Lahm > 0)
        {
            e = default;
        }
        NetzeBewegen();
        ArmBewegen(e);
        BootBewegen(e);
        RingeBewegen(e);
        KrabbenBewegen();
        QuallenBewegen();
        MinenBewegen();
        AnkerBewegen();
        VentileBewegen();
        BohrerBewegen();
        KnaeuelBewegen();
        NeueBewegen();
        LampeZeigen();
        KistenSammeln();
        SignalPruefen();
        return _meldungen;
    }

    private void Melden(Ereignis art, float x, float y, string text = "") => _meldungen.Add(new Meldung(art, x, y, text));

    private float KabelY(float x) => _a.KabelHoehe(x);

    // ---------- Boot und Greifarm ----------

    private void ArmBewegen(Eingabe e)
    {
        var neu = e.Greifarm && !_greifarmVorher;
        _greifarmVorher = e.Greifarm;
        if (neu && AmArm is { } last)
        {
            Werfen(last, e.Ziel);
            return;
        }
        if (neu && AmBruch is null && NaechsterBruch() is null && (DeckelGreifen() || KernGreifen() || KoederGreifen() || SpiegelGreifen() || TierGreifen()))
        {
            return;
        }
        if (_amDeckel is not null || AmKern)
        {
            return;
        }
        if (!e.Greifarm || AmArm is not null)
        {
            AmNetz = null;
            AmEnde = false;
            BruchLoslassen();
            return;
        }
        if (AmBruch is null && (EndeZiehen() || NetzSchneiden()))
        {
            return;
        }
        if (AmBruch is null)
        {
            if (NaechsterBruch() is { } b)
            {
                AmBruch = b;
                _dockVersatz = BootX - b.Meter;
                Melden(Ereignis.FlickBeginn, b.Meter, _a.KabelHoehe(b.Meter));
            }
            else if (neu && NaechsteMine() is { } m)
            {
                m.Zustand = MinenZustand.AmArm;
                AmArm = m;
                Melden(Ereignis.MineGegriffen, m.X, m.Y);
            }
        }
        if (AmBruch is { } am)
        {
            am.Fortschritt += Takt / _w.FlickDauer;
            if (am.Fortschritt >= 1f)
            {
                am.Fortschritt = 1f;
                am.Geflickt = true;
                AmBruch = null;
                // neue Brueche von Krabbe oder Anker geben nichts: sonst lohnte es sich, sie machen zu lassen
                Punkte += am.Gerissen ? 0 : _w.PunkteBruch;
                Melden(Ereignis.Geflickt, am.Meter, _a.KabelHoehe(am.Meter));
            }
        }
    }

    /// <summary>Haelt der Spieler den Greifarm an einem Netz, schneidet er es auf. Ein Netz ueber einem Bruch geht vor: erst danach kommt der Arm hinunter.</summary>
    private bool NetzSchneiden()
    {
        var n = _netze.Where(n => !n.Weg && ZumNetz(n, BootX, BootY) <= 0.6f).MinBy(n => MathF.Abs(n.X - BootX));
        if (n is null)
        {
            AmNetz = null;
            return false;
        }
        if (AmNetz != n)
        {
            AmNetz = n;
            Melden(Ereignis.NetzBeginn, n.X, n.Y);
        }
        n.Fortschritt += Takt / _w.NetzDauer;
        if (n.Fortschritt >= 1f)
        {
            (n.Fortschritt, n.Sinkt, AmNetz) = (1f, Takt, null);
            Punkte += _w.PunkteNetz;
            Melden(Ereignis.NetzWeg, n.X, n.Y);
        }
        return true;
    }

    /// <summary>Abstand eines Punktes vom Rand des Netzes, 0 = darin.</summary>
    private float ZumNetz(Treibnetz n, float x, float y) =>
        Abstand(MathF.Max(0, MathF.Abs(x - n.X) - _w.NetzBreite), MathF.Max(0, MathF.Abs(y - n.Y) - _w.NetzHoehe), 0, 0);

    private void NetzeBewegen()
    {
        foreach (var n in _netze.Where(n => n.Weg))
        {
            n.Sinkt += Takt;
        }
        ImNetz = _netze.FirstOrDefault(n => !n.Weg && ZumNetz(n, BootX, BootY) < _w.BootRadius * 0.5f);
        if (AmNetz is not null && Lahm > 0)
        {
            AmNetz = null;
        }
    }

    /// <summary>Der angefangene Bruch behaelt seinen Fortschritt: wer kurz weg muss, faengt nicht von vorn an.</summary>
    private void BruchLoslassen() => AmBruch = null;

    /// <summary>Der naechste offene Bruch in Reichweite des Arms oder null.</summary>
    public Bruch? NaechsterBruch() => _brueche
        .Where(b => !b.Geflickt && !b.Vorbei && !b.Vereist && !UnterAal(b) && !Festgehalten(b) && MathF.Abs(BruchX(b) - BootX) <= (b.Schwingt ? 0.7f : _w.FlickReichweite) && BootY - _a.KabelHoehe(b.Meter) <= _w.FlickHoehe)
        .MinBy(b => MathF.Abs(BruchX(b) - BootX));

    /// <summary>Die naechste treibende Mine in Reichweite des Arms oder null.</summary>
    public Mine? NaechsteMine() => _minen
        .Where(m => m is { Zustand: MinenZustand.Treibt, Zuender: 0 } && Abstand(m.X, m.Y, BootX, BootY) <= _w.GreifWeite)
        .MinBy(m => Abstand(m.X, m.Y, BootX, BootY));

    private void Werfen(Mine m, (float X, float Y)? ziel)
    {
        (m.Wurf, m.Gezielt) = WurfPlanen(m, ziel);
        m.Zustand = MinenZustand.Fliegt;
        m.Geflogen = 0;
        AmArm = null;
        Melden(Ereignis.MineGeworfen, m.X, m.Y);
    }

    /// <summary>
    /// Wohin die Mine am Arm jetzt fliegen wuerde. Mit der Maus genau zum Zeiger, hoechstens <see cref="Werte.WurfWeite"/> weit und nie tiefer als
    /// das Kabel; sonst auf den Stoerer in der Zielhilfe, ohne einen auf das Kabel vor dem Boot.
    /// </summary>
    public (Wurf Wurf, bool Gezielt) WurfPlanen(Mine m, (float X, float Y)? ziel)
    {
        var von = (m.X, m.Y);
        if (ziel is not { } z)
        {
            // immer im Bild, damit die Zielmarke zu sehen ist
            var voraus = MathF.Max(m.X + 1f, MathF.Min(m.X + _w.WurfVoraus, Rechts - 1.5f));
            return (BossWurfziel ?? StadtWurfziele().Where(z => Abstand(z.X, z.Y, m.X, m.Y) <= _w.WurfWeite).Select(z => ((float X, float Y)?)z).FirstOrDefault() ?? NaechsterStoerer(m.X, m.Y, _w.WurfWeite, mitMinen: false)) is { } s ? (new Wurf(von, Begrenzt(m, s)), true) : (new Wurf(von, (voraus, _a.KabelHoehe(voraus))), false);
        }
        z.Y = MathF.Max(z.Y, _a.KabelHoehe(z.X));
        var weit = Abstand(z.X, z.Y, m.X, m.Y);
        if (weit > _w.WurfWeite)
        {
            z = (m.X + ((z.X - m.X) * _w.WurfWeite / weit), m.Y + ((z.Y - m.Y) * _w.WurfWeite / weit));
            z.Y = MathF.Max(z.Y, _a.KabelHoehe(z.X));
        }
        return (new Wurf(von, z), true);
    }

    /// <summary>Hoechstens so weit wie ein Wurf reicht und nie unter dem Kabel.</summary>
    private (float X, float Y) Begrenzt(Mine m, (float X, float Y) z)
    {
        z.Y = MathF.Max(z.Y, _a.KabelHoehe(z.X));
        var weit = Abstand(z.X, z.Y, m.X, m.Y);
        if (weit > _w.WurfWeite)
        {
            z = (m.X + ((z.X - m.X) * _w.WurfWeite / weit), m.Y + ((z.Y - m.Y) * _w.WurfWeite / weit));
            z.Y = MathF.Max(z.Y, _a.KabelHoehe(z.X));
        }
        return z;
    }

    /// <summary>So weit reicht der Knall einer geworfenen Mine: mit <see cref="Abschnitt.Kettenknall"/> trifft er alles darin, sonst nur einen.</summary>
    public float KnallWeite => _a.Kettenknall ? _w.KnallWeite : Stoss;

    /// <summary>Wuerde ein Knall an dieser Stelle jetzt einen Stoerer vertreiben?</summary>
    public bool Trifft(float x, float y) => _krabben.Any(k => k is { Weg: false, Wach: true } && Abstand(k.Meter, _a.KabelHoehe(k.Meter) + 0.5f, x, y) < KnallWeite)
        || _quallen.Any(q => !q.Weg && Abstand(q.X, q.Y, x, y) < (_a.Kettenknall ? _w.KnallWeite : StossQualle))
        || StadtWurfziele().Any(z => Abstand(z.X, z.Y, x, y) < _w.KnallWeite);

    private void BootBewegen(Eingabe e)
    {
        var laenge = MathF.Sqrt((e.X * e.X) + (e.Y * e.Y));
        var teiler = MathF.Max(1f, laenge);
        var anteil = MathF.Min(1f, Takt / _w.BootTraegheit);
        BootVX += ((e.X / teiler * _w.BootTempo) - BootVX) * anteil;
        BootVY += ((e.Y / teiler * _w.BootTempo) - BootVY) * anteil;
        if (AmBruch is not null && _gesichter.Any(g => ImStoss(g, BootX, BootY)))
        {
            // der Wasserstoss eines Steingesichts reisst den Greifarm los
            BruchLoslassen();
        }
        if (AmBruch is { } b)
        {
            // angedockt: das Boot haelt ueber dem Bruch, waehrend das Bild weiterwandert
            var zug = MathF.Min(1f, Takt * 6f);
            _dockVersatz -= _dockVersatz * zug;
            BootX = BruchX(b) + _dockVersatz;
            BootY += (_a.KabelHoehe(b.Meter) + _w.MindestHoehe + 0.35f - BootY) * zug;
            BootVX = BootVY = 0;
        }
        else
        {
            // im Netz haengt das Boot fast fest, waehrend das Bild weiterwandert
            var frei = (ImNetz is null ? 1f : _w.NetzFahrt) * (_amDeckel is null ? 1f : 0.6f) * (AmKern ? _w.KernFahrt : 1f) * (MuellHaengt ? _w.MuellFahrt : 1f);
            StroemungSpueren();
            SogSpueren();
            BootX += ((Haelt ? 0 : Tempo) + BootVX + StromX + SogX) * frei * Takt;
            BootY += (BootVY + StromY + SogY) * frei * Takt;
        }
        BootX = Math.Clamp(BootX, Links + 1.6f, MathF.Min(Rechts - 1.6f, EisbergKante));
        BootY = Math.Clamp(BootY, _a.KabelHoehe(BootX) + _w.MindestHoehe, Decke);
        if (AmArm is { } m)
        {
            (m.X, m.Y) = (BootX + 0.35f, BootY - 1.45f);
        }
        if (_amDeckel is { } d)
        {
            (d.X, d.Y) = (BootX + 0.35f, BootY - 1.75f);
        }
    }

    private void BootTreffen(float x, float y)
    {
        if (Schutz > 0 || Lahm > 0)
        {
            return;
        }
        Lahm = _w.LahmDauer;
        Schutz = _w.LahmDauer + _w.SchutzDauer;
        BruchLoslassen();
        if (AmArm is { } m)
        {
            // die Last faellt nicht auf das Boot zurueck: sie treibt nach oben weg
            m.Zustand = MinenZustand.Weg;
            AmArm = null;
        }
        if (_amDeckel is { } d)
        {
            _amDeckel = null;
            Melden(Ereignis.DeckelFaellt, d.X, d.Y);
        }
        KernLoslassen();
        Melden(Ereignis.Lahm, x, y);
    }

    // ---------- Echolot ----------

    /// <summary>
    /// Gezielt wird nach vorn; steht in dem Winkel davor ein Stoerer, neigt sich der Ring zu ihm (Konzept Abschnitt 4: „hilft leicht beim
    /// Treffen“), solange niemand selbst zielt; mit Maus oder Zielstick geht es genau dorthin, auch nach hinten.
    /// </summary>
    private (float X, float Y) Zielrichtung(float vonX, float vonY, float weite, bool mitMinen, (float X, float Y)? ziel)
    {
        if ((ziel ?? NaechsterStoerer(vonX, vonY, weite, mitMinen)) is not { } z)
        {
            return (1f, 0f);
        }
        var (zx, zy) = (z.X - vonX, z.Y - vonY);
        var lang = MathF.Sqrt((zx * zx) + (zy * zy));
        return lang > 0.05f ? (zx / lang, zy / lang) : (1f, 0f);
    }

    /// <summary>So nah (Grad) muss ein Stoerer an der Richtung des Zielsticks liegen, damit ein Wurf genau auf ihm endet.</summary>
    private const float StickWinkel = 9;

    /// <summary>
    /// Zielstick rundum (ARK-86): ein Stick nennt nur Richtung und Ausschlag (<paramref name="zx"/>, <paramref name="zy"/>, zusammen hoechstens 1), keinen
    /// Punkt wie die Maus. Das Echolot braucht nur die Richtung. Der Wurf reicht so weit, wie der Stick ausgeschlagen ist, und endet genau auf einem
    /// Stoerer, der in dieser Richtung liegt.
    /// </summary>
    public (float X, float Y) StickZiel(float zx, float zy)
    {
        var lang = MathF.Sqrt((zx * zx) + (zy * zy));
        var (rx, ry) = lang > 0 ? (zx / lang, zy / lang) : (1f, 0f);
        if (AmArm is not { } m)
        {
            return (BootX + (rx * StickWeite), BootY + (ry * StickWeite));
        }
        var grenze = MathF.Cos(StickWinkel * MathF.PI / 180f);
        var ziele = Stoerer(mitMinen: false).Concat(BossWurfziel is { } b ? [b] : []).Concat(StadtWurfziele()).Select(z => (z.X, z.Y, Weit: Abstand(z.X, z.Y, m.X, m.Y)))
            .Where(z => z.Weit > 0.05f && z.Weit <= _w.WurfWeite && (((z.X - m.X) * rx) + ((z.Y - m.Y) * ry)) / z.Weit >= grenze).OrderBy(z => z.Weit).ToList();
        return ziele.Count > 0 ? (ziele[0].X, ziele[0].Y) : (m.X + (rx * _w.WurfWeite * MathF.Min(1f, lang)), m.Y + (ry * _w.WurfWeite * MathF.Min(1f, lang)));
    }

    /// <summary>So weit vor dem Boot steht das Fadenkreuz, wenn der Stick mit dem Echolot zielt.</summary>
    private const float StickWeite = 4.5f;

    private IEnumerable<(float X, float Y)> Stoerer(bool mitMinen) => _krabben.Where(k => k is { Weg: false, Wach: true }).Select(k => (X: k.Meter, Y: _a.KabelHoehe(k.Meter) + 0.5f))
            .Concat(_quallen.Where(q => !q.Weg).Select(q => (q.X, q.Y)))
            .Concat(mitMinen ? _minen.Where(m => m.Zustand == MinenZustand.Treibt).Select(m => (m.X, m.Y)) : [])
            .Concat(mitMinen ? _anker.SelectMany(a => a.Glieder.Where(g => Erreichbar(a, g)).Select(g => GliedOrt(a, g.Platz))) : [])
            .Concat(mitMinen ? NeueRingziele() : []);

    /// <summary>Der naechste Stoerer in dem Winkel vor dem Punkt oder null.</summary>
    public (float X, float Y)? NaechsterStoerer(float vonX, float vonY, float weite, bool mitMinen)
    {
        var bester = float.MaxValue;
        (float X, float Y)? ziel = null;
        foreach (var (x, y) in Stoerer(mitMinen))
        {
            var dy = y - vonY;
            var dx = x - vonX;
            var weit = MathF.Sqrt((dx * dx) + (dy * dy));
            if (dx <= 0 || weit > weite || weit >= bester || MathF.Abs(MathF.Atan2(dy, dx)) > _w.ZielhilfeWinkel * MathF.PI / 180f)
            {
                continue;
            }
            bester = weit;
            ziel = (x, y);
        }
        return ziel;
    }

    private void RingeBewegen(Eingabe e)
    {
        _ringPause = MathF.Max(0, _ringPause - Takt);
        foreach (var b in _brueche)
        {
            b.Gezeigt = MathF.Max(0, b.Gezeigt - Takt);
        }
        if (e.Echolot && _ringPause <= 0 && AmBruch is null)
        {
            _ringPause = _w.RingAbstand;
            var (x, y) = Zielrichtung(BootX, BootY, _w.RingWeite, mitMinen: true, e.Ziel);
            _ringe.Add(new Ring { X = BootX + (x * 1.4f), Y = BootY + (y * 1.0f), RX = x, RY = y });
            Melden(Ereignis.Ring, BootX, BootY);
        }
        foreach (var r in _ringe)
        {
            var weg = _w.RingTempo * Takt;
            r.X += ((r.RX * _w.RingTempo) + (Haelt ? 0 : Tempo)) * Takt;
            r.Y += r.RY * weg;
            RingLenken(r);
            r.Weg += weg;
            var radius = _w.RingRadius + (r.Weg * _w.RingWachstum);
            foreach (var b in _brueche)
            {
                // der Schall geht auch nach unten: es zaehlt nur, dass der Ring darueber hinweglaeuft
                if (b is { Verdeckt: true, Geflickt: false, Vorbei: false } && MathF.Abs(b.Meter - r.X) < radius + _w.EcholotSicht)
                {
                    if (!b.Zusehen)
                    {
                        Melden(Ereignis.Entdeckt, b.Meter, _a.KabelHoehe(b.Meter));
                    }
                    b.Gezeigt = _w.EcholotZeigt;
                }
            }
            foreach (var k in _krabben)
            {
                if (k is { Weg: false, Wach: true } && Abstand(k.Meter, _a.KabelHoehe(k.Meter) + 0.5f, r.X, r.Y) < radius + 0.6f && r.Getroffen.Add(k))
                {
                    KrabbeTreffen(k);
                }
            }
            foreach (var q in _quallen)
            {
                if (!q.Weg && Abstand(q.X, q.Y, r.X, r.Y) < radius + 0.9f && r.Getroffen.Add(q))
                {
                    q.SchubX = _w.QualleSchub;
                }
            }
            foreach (var m in _minen)
            {
                if (m.Zustand == MinenZustand.Treibt && Abstand(m.X, m.Y, r.X, r.Y) < radius + 0.5f && r.Getroffen.Add(m))
                {
                    m.VX += r.RX * 3f;
                    m.VY += r.RY * 3f;
                }
            }
            foreach (var a in _anker.Where(a => a.Haengt))
            {
                AnkerRing(a, r, radius);
            }
            KnaeuelRing(r, radius);
            EisRing(r, radius);
            BimsRing(r, radius);
            KoederRing(r, radius);
            BossRing(r, radius);
            TiereRing(r, radius);
            StadtRing(r, radius);
        }
        _ringe.RemoveAll(r => r.Weg >= _w.RingWeite);
    }

    // ---------- Stoerer ----------

    private void KrabbeTreffen(Krabbe k)
    {
        k.Treffer += k.Panzer ? 0 : 1;
        k.Schub = _w.KrabbeSchub;
        k.Schneidet = 0;
        k.Pause = _w.KrabbePause;
        Melden(Ereignis.KrabbeGetroffen, k.Meter, _a.KabelHoehe(k.Meter));
        if (k.Treffer >= _w.KrabbeTreffer)
        {
            KrabbeVertreiben(k, true);
        }
    }

    private void KrabbeVertreiben(Krabbe k, bool vomSpieler)
    {
        k.Flucht = Takt;
        if (vomSpieler)
        {
            Punkte += _w.PunkteGegner;
            Melden(Ereignis.GegnerWeg, k.Meter, _a.KabelHoehe(k.Meter));
        }
    }

    private void KrabbenBewegen()
    {
        foreach (var k in _krabben)
        {
            if (k.Weg)
            {
                k.Flucht += Takt;
                continue;
            }
            k.Wach = k.Wach || k.Meter < Rechts - 0.5f;
            if (!k.Wach)
            {
                continue;
            }
            if (k.Schub > 0)
            {
                var weg = MathF.Min(k.Schub, 9f * Takt);
                k.Schub -= weg;
                k.Meter = MathF.Min(k.Meter + weg, _a.Laenge);
            }
            else if (k.Schneidet > 0)
            {
                k.Schneidet += Takt;
                if (k.Schneidet >= _w.KrabbeSchneidet)
                {
                    k.Schneidet = 0;
                    k.Schnitte++;
                    k.Pause = _w.KrabbePause;
                    var b = new Bruch(k.Meter, true);
                    _brueche.Add(b);
                    Melden(Ereignis.NeuerBruch, b.Meter, _a.KabelHoehe(b.Meter));
                }
            }
            else
            {
                k.Meter -= _w.KrabbeTempo * Takt;
                k.Pause -= Takt;
                if (k.Pause <= 0 && k.Schnitte < _w.KrabbeSchnitte && k.Meter - Signal > _w.BruchAbstand && k.Meter < Rechts - 2f
                    && _brueche.All(b => MathF.Abs(b.Meter - k.Meter) >= _w.BruchAbstand))
                {
                    k.Schneidet = Takt;
                    Melden(Ereignis.KrabbeSchneidet, k.Meter, _a.KabelHoehe(k.Meter));
                }
            }
            if (k.Meter <= Signal + 0.6f)
            {
                // das Licht des Signals verjagt sie
                KrabbeVertreiben(k, false);
            }
            else if (Abstand(k.Meter, _a.KabelHoehe(k.Meter) + 0.5f, BootX, BootY) < _w.KrabbeReichweite)
            {
                BootTreffen(k.Meter, _a.KabelHoehe(k.Meter) + 0.5f);
            }
        }
    }

    private void QuallenBewegen()
    {
        var umlauf = _w.QualleAus + _w.QualleAn;
        foreach (var q in _quallen)
        {
            if (q.Weg || q.X > Rechts + 4f)
            {
                continue;
            }
            q.Takt = (q.Takt + Takt) % umlauf;
            q.FeldAn = q.Takt >= _w.QualleAus;
            q.Warnt = !q.FeldAn && q.Takt >= _w.QualleAus - _w.QualleWarnung;
            var schub = q.SchubX * MathF.Min(1f, Takt * 3f);
            q.SchubX -= schub;
            q.X += schub + (q.Drift * Takt);
            q.Y = _a.KabelHoehe(q.X) + q.Hoehe + (0.6f * MathF.Sin(Zeit * 0.9f + q.Hoehe));
            if (q.X < Links - 4f)
            {
                q.Weg = true;
            }
            else if (q.FeldAn && Abstand(q.X, q.Y, BootX, BootY) < _w.QualleFeld + _w.BootRadius)
            {
                BootTreffen(q.X, q.Y);
            }
        }
    }

    private void MinenBewegen()
    {
        foreach (var m in _minen)
        {
            if (m.Zuender > 0 && (m.Zuender -= Takt) <= 0)
            {
                Knall(m);
            }
            else if (m.Zustand == MinenZustand.Treibt && m.X < Rechts + 4f)
            {
                m.VX -= m.VX * MathF.Min(1f, Takt * 1.5f);
                m.VY += ((m.RuheY + (0.3f * MathF.Sin(Zeit + m.RuheY)) - m.Y) * Takt) - (m.VY * MathF.Min(1f, Takt * 1.5f));
                m.X += m.VX * Takt;
                // durch das Eis kommt sie nicht: der Eisberg schiebt sie vor sich her wie das Boot (sonst stiess der Schall sie dahinter, wo kein Boot hinkommt, und der Kampf endete nie)
                if (m.X > EisbergKante)
                {
                    m.X = MathF.Max(EisbergKante, m.X - (6f * Takt));
                    m.VX = MathF.Min(m.VX, 0f);
                }
                m.Y = MathF.Max(m.Y + (m.VY * Takt), _a.KabelHoehe(m.X) + _w.MineRadius);
                if (Abstand(m.X, m.Y, BootX, BootY) < _w.MineRadius + _w.BootRadius && Schutz <= 0)
                {
                    m.Zustand = MinenZustand.Weg;
                    Melden(Ereignis.MineKnall, m.X, m.Y);
                    BootTreffen(m.X, m.Y);
                }
            }
            else if (m.Zustand == MinenZustand.Fliegt)
            {
                // sie knallt am Ziel und nirgends sonst: was unterwegs steht, haelt sie nicht auf
                m.Geflogen = MathF.Min(1f, m.Geflogen + (_w.WurfTempo * Takt / MathF.Max(1f, m.Wurf.Weite)));
                (m.X, m.Y) = m.Wurf.Ort(m.Geflogen);
                if (m.Geflogen >= 1f)
                {
                    Knall(m);
                }
            }
            if (m.X < Links - 3f && m.Zustand != MinenZustand.AmArm)
            {
                m.Zustand = MinenZustand.Weg;
            }
        }
    }

    /// <summary>So nah muss sie ohne Kettenknall an einer Krabbe oder Qualle landen.</summary>
    private const float Stoss = 1.3f, StossQualle = 1.5f;

    /// <summary>Der Knall einer geworfenen Mine vertreibt, was sie trifft; mit <see cref="Abschnitt.Kettenknall"/> alle Stoerer in der Naehe, und er zuendet die Minen daneben. Dem Boot tut er nichts.</summary>
    private void Knall(Mine m)
    {
        m.Zustand = MinenZustand.Weg;
        var vorher = _meldungen.Count;
        // ohne Kettenknall trifft die Mine nur einen am Ziel (so spielt sich das Riff)
        var krabben = _krabben.Where(k => k is { Weg: false, Wach: true } && Abstand(k.Meter, _a.KabelHoehe(k.Meter) + 0.5f, m.X, m.Y) < (_a.Kettenknall ? _w.KnallWeite : Stoss)).ToList();
        var quallen = _quallen.Where(q => !q.Weg && Abstand(q.X, q.Y, m.X, m.Y) < (_a.Kettenknall ? _w.KnallWeite : StossQualle)).ToList();
        foreach (var k in _a.Kettenknall ? krabben : krabben.Take(1))
        {
            KrabbeVertreiben(k, true);
        }
        foreach (var q in _a.Kettenknall ? quallen : quallen.Take(1 - Math.Min(1, krabben.Count)))
        {
            q.Weg = true;
            Punkte += _w.PunkteGegner;
            Melden(Ereignis.GegnerWeg, q.X, q.Y);
        }
        BohrerKnall(m);
        BossKnall(m);
        StadtKnall(m);
        var daneben = _meldungen.Count == vorher;
        foreach (var n in _minen.Where(n => _a.Kettenknall && n is { Zustand: MinenZustand.Treibt, Zuender: 0 } && Abstand(n.X, n.Y, m.X, m.Y) < _w.KnallWeite))
        {
            n.Zuender = _w.KnallPause;
        }
        Melden(Ereignis.MineKnall, m.X, m.Y, daneben && m.Gezielt ? "daneben" : "");
    }

    // ---------- Schleppanker ----------

    /// <summary>Mitte eines Kettenglieds, vom Anker aus gezaehlt. Die Kette lehnt sich zum Schiff hin, das vorausfaehrt.</summary>
    public (float X, float Y) GliedOrt(Anker a, int platz)
    {
        var weit = Anker.ErstesGlied + (platz * Anker.GliedAbstand);
        return (a.X + (MathF.Sin(Anker.Neigung) * weit), _a.KabelHoehe(a.X) + a.Hoch + Anker.RingHoch + (MathF.Cos(Anker.Neigung) * weit));
    }

    /// <summary>Ein heiles gelbes Glied, das nicht hinter der Anzeige am oberen Bildrand steckt.</summary>
    public bool Erreichbar(Anker a, Kettenglied g) => a.Haengt && !g.Auf && GliedOrt(a, g.Platz).Y < Decke + 1.5f;

    /// <summary>Abstand eines Punktes vom Anker (Schaft und Arme), 0 = mittendrin.</summary>
    public float ZumAnker(Anker a, float x, float y)
    {
        var fuss = _a.KabelHoehe(a.X) + a.Hoch;
        var schaft = Abstand(x, y, a.X, Math.Clamp(y, fuss + 0.4f, fuss + Anker.RingHoch));
        return MathF.Min(schaft, Abstand(x, y, Math.Clamp(x, a.X - 1.7f, a.X + 1.7f), fuss + 0.9f));
    }

    private void AnkerRing(Anker a, Ring r, float radius)
    {
        foreach (var g in a.Glieder.Where(g => Erreichbar(a, g)))
        {
            var (x, y) = GliedOrt(a, g.Platz);
            if (Abstand(x, y, r.X, r.Y) >= radius + 0.5f)
            {
                continue;
            }
            // ein Ring trifft nur ein Glied
            r.Weg = _w.RingWeite;
            g.Treffer++;
            Melden(Ereignis.GliedGetroffen, x, y);
            if (g.Treffer >= _w.GliedTreffer)
            {
                GliedSprengen(a, g, x, y);
            }
            return;
        }
        if (ZumAnker(a, r.X, r.Y) < radius)
        {
            r.Weg = _w.RingWeite;
            Melden(Ereignis.AnkerAbprall, r.X, r.Y);
        }
    }

    private void GliedSprengen(Anker a, Kettenglied g, float x, float y)
    {
        g.Auf = true;
        Punkte += _w.PunkteGegner;
        Melden(Ereignis.GliedAuf, x, y);
        if (a.Glieder.All(g => g.Auf))
        {
            a.RissPlatz = g.Platz;
            Punkte += _w.PunkteAnker;
            AnkerWird(a, AnkerZustand.Gefallen);
            Melden(Ereignis.AnkerFaellt, a.X, _a.KabelHoehe(a.X));
        }
        else if (a.Zustand is AnkerZustand.Warnt or AnkerZustand.Senkt or AnkerZustand.Schleift)
        {
            // das Schiff holt ihn hoch, bevor die Kette ganz reisst
            AnkerWird(a, AnkerZustand.Hebt);
        }
    }

    private static void AnkerWird(Anker a, AnkerZustand neu) => (a.Zustand, a.Uhr) = (neu, 0);

    private void AnkerBewegen()
    {
        foreach (var weg in _anker.Where(a => a.Zustand == AnkerZustand.Gefallen))
        {
            weg.Uhr += Takt;
        }
        // immer nur ein Schiff zugleich
        if (_anker.FirstOrDefault(a => a.Zustand < AnkerZustand.Gefallen) is not { } a || (a.Zustand == AnkerZustand.Wartet && Rechts < a.Meter))
        {
            return;
        }
        if (a.Zustand == AnkerZustand.Wartet)
        {
            (a.X, a.Hoch) = (Rechts + 5f, _w.AnkerHoch);
            AnkerWird(a, AnkerZustand.Kommt);
            Melden(Ereignis.AnkerKommt, a.X, 0);
        }
        a.Uhr += Takt;
        if (a.Zustand == AnkerZustand.Faehrt)
        {
            a.X += (Tempo + 6f) * Takt;
            if (a.X > Rechts + 10f)
            {
                AnkerWird(a, AnkerZustand.Weg);
            }
            return;
        }
        var fehlt = Links + _w.AnkerVorn + (1.2f * MathF.Sin(Zeit * 0.6f)) - a.X;
        a.X += (Tempo + Math.Clamp(fehlt * 1.5f, -5f, 5f)) * Takt;
        switch (a.Zustand)
        {
            case AnkerZustand.Kommt when MathF.Abs(fehlt) < 1.5f:
                AnkerWird(a, AnkerZustand.Warnt);
                Melden(Ereignis.AnkerWarnt, a.X, _a.KabelHoehe(a.X));
                break;
            case AnkerZustand.Oben when a.Aufgesetzt >= a.Glieder.Count + _w.AnkerGeduld || a.X > _a.Laenge - 12f:
                AnkerWird(a, AnkerZustand.Faehrt);
                break;
            case AnkerZustand.Oben when a.Uhr >= _w.AnkerPause:
                AnkerWird(a, AnkerZustand.Warnt);
                Melden(Ereignis.AnkerWarnt, a.X, _a.KabelHoehe(a.X));
                break;
            case AnkerZustand.Warnt when a.Uhr >= _w.AnkerWarnung:
                AnkerWird(a, AnkerZustand.Senkt);
                break;
            case AnkerZustand.Senkt:
                a.Hoch = MathF.Max(0, a.Hoch - (_w.AnkerHoch / _w.AnkerSenkt * Takt));
                if (a.Hoch <= 0)
                {
                    AnkerWird(a, AnkerZustand.Schleift);
                    a.Aufgesetzt++;
                    a.RissBei = float.MinValue;
                    Melden(Ereignis.AnkerSchlag, a.X, _a.KabelHoehe(a.X));
                }
                break;
            case AnkerZustand.Schleift when a.Uhr >= _w.AnkerSchleift:
                AnkerWird(a, AnkerZustand.Hebt);
                break;
            case AnkerZustand.Schleift when a.X - a.RissBei >= _w.AnkerReisst && _brueche.All(b => MathF.Abs(b.Meter - a.X) >= _w.BruchAbstand):
                a.RissBei = a.X;
                _brueche.Add(new Bruch(a.X, true));
                Melden(Ereignis.NeuerBruch, a.X, _a.KabelHoehe(a.X));
                break;
            case AnkerZustand.Hebt:
                a.Hoch = MathF.Min(_w.AnkerHoch, a.Hoch + (_w.AnkerHoch * Takt));
                if (a.Hoch >= _w.AnkerHoch)
                {
                    AnkerWird(a, AnkerZustand.Oben);
                }
                break;
        }
        if (ZumAnker(a, BootX, BootY) < _w.BootRadius + 0.2f)
        {
            BootTreffen(BootX, BootY);
        }
    }

    private void KistenSammeln()
    {
        foreach (var k in _kisten)
        {
            if (!k.Weg && Abstand(k.X, k.Y, BootX, BootY) < _w.KistenRadius + _w.BootRadius)
            {
                k.Weg = true;
                Punkte += _w.PunkteKiste;
                Balken = Math.Min(_w.Balken, Balken + 1);
                Melden(Ereignis.Kiste, k.X, k.Y);
            }
        }
    }

    // ---------- Signal ----------

    private void SignalPruefen()
    {
        foreach (var b in _brueche)
        {
            if (b.Vorbei || b.Meter > Signal)
            {
                continue;
            }
            b.Vorbei = true;
            if (!b.Geflickt && Notflicken > 0)
            {
                Notflicken--;
                b.Geflickt = true;
                AmBruch = AmBruch == b ? null : AmBruch;
                Melden(Ereignis.Notgeflickt, b.Meter, _a.KabelHoehe(b.Meter));
            }
            if (b.Geflickt)
            {
                Melden(Ereignis.SignalDurch, b.Meter, _a.KabelHoehe(b.Meter));
                continue;
            }
            if (AmBruch == b)
            {
                BruchLoslassen();
            }
            Balken--;
            Melden(Ereignis.BalkenWeg, b.Meter, _a.KabelHoehe(b.Meter));
            if (Balken <= 0)
            {
                Ausgang = Ausgang.Verloren;
                Melden(Ereignis.Verloren, b.Meter, 0);
                return;
            }
        }
        SignalAmKnaeuel();
        if (Ausgang == Ausgang.Laeuft && Signal >= _a.Laenge && _boss is null or { Zustand: BossZustand.Besiegt })
        {
            Ausgang = Ausgang.Geschafft;
            Punkte += Balken * _w.PunkteBalken;
            Melden(Ereignis.Geschafft, Signal, 0);
        }
    }

    private static float Abstand(float ax, float ay, float bx, float by) => MathF.Sqrt(((ax - bx) * (ax - bx)) + ((ay - by) * (ay - by)));
}
