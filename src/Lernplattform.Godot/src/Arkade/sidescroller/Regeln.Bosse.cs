namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

public enum BossZustand
{
    Wartet,
    /// <summary>Kommt ins Bild; ab jetzt haelt er das Signal auf.</summary>
    Kommt,
    Kampf,
    /// <summary>Geschlagen: zieht ab, das Signal laeuft weiter.</summary>
    Besiegt,
}

public enum SchlotZustand
{
    Kalt,
    Warm,
    Heiss,
    Ausbruch,
}

public sealed class Schlot(float x)
{
    public float X { get; } = x;
    public SchlotZustand Zustand { get; internal set; }
    public float Uhr { get; internal set; }
    /// <summary>Ein Deckelstein liegt darauf.</summary>
    public bool Zu { get; internal set; }
}

public sealed class Deckel(float x, float y)
{
    public float RuheX { get; } = x;
    public float RuheY { get; } = y;
    public float X { get; internal set; } = x;
    public float Y { get; internal set; } = y;
    /// <summary>Liegt auf diesem Schlot.</summary>
    public Schlot? Auf { get; internal set; }
}

/// <summary>Lavabombe: fliegt im Bogen von einem Schlot zu ihrem Ziel am Kabel, das vorher als gluehender Kreis zu sehen ist.</summary>
public sealed class Lavabombe(Wurf wurf)
{
    public Wurf Wurf { get; } = wurf;
    public float Geflogen { get; internal set; }
    public bool Weg { get; internal set; }
}

public sealed class Haltearm(float x, int noetig = 0)
{
    public float X { get; } = x;
    /// <summary>So viele Schallringe braucht er, bis er loslaesst (0 = <see cref="Werte.ArmTreffer"/>).</summary>
    public int Noetig { get; } = noetig;
    public int Treffer { get; internal set; }
    public bool Los { get; internal set; }
    /// <summary>Seit so vielen Sekunden im Wasser (taucht auf, nur Anzeige).</summary>
    public float Da { get; internal set; }
}

public enum FaengerPhase
{
    Lauert,
    Naht,
    Geblendet,
    Schnappt,
}

/// <summary>
/// Grosser Gegner am Ende eines Meeres (Plan SS-12 Abschnitt 4). Solange er kaempft, steht das Signal still; ein offener Bruch brennt dann nach
/// <see cref="Werte.BossFrist"/> durch. Niemand erklaert ihn: man erkennt alles an Form, Licht und Bewegung.
/// </summary>
public sealed class Boss(float meter, string sorte)
{
    public float Meter { get; } = meter;
    public string Sorte { get; } = sorte;
    public BossZustand Zustand { get; internal set; }
    /// <summary>Sekunden im Zustand.</summary>
    public float Uhr { get; internal set; }
    /// <summary>Linker Bildrand, als er kam (das Bild steht dann still).</summary>
    public float Rand { get; internal set; }
    public int Treffer { get; internal set; }
    /// <summary>Uhr bis zum naechsten Bruch, den er reisst.</summary>
    internal float Reisst { get; set; }
    internal int Wurf { get; set; }

    // Eisberg
    public float X { get; internal set; }
    public float Y { get; internal set; }
    /// <summary>So weit hat er sich schon gehoben.</summary>
    public float Hub { get; internal set; }
    public bool RissLeuchtet { get; internal set; }
    internal float RissUhr { get; set; }
    internal float MinenUhr { get; set; }

    // Feuerberg
    public List<Schlot> Schlote { get; } = [];
    public List<Deckel> Deckel { get; } = [];
    public List<Lavabombe> Bomben { get; } = [];
    internal int Aktiv { get; set; }

    // Lichtfaenger
    public FaengerPhase Phase { get; internal set; }
    public float PhaseUhr { get; internal set; }

    // Krake
    public List<Haltearm> Arme { get; } = [];
    public float SchlagX { get; internal set; }
    /// <summary>0 = Pause, sonst laeuft der Schlag seit so vielen Sekunden (Warnung, dann schlaegt er).</summary>
    public float Schlag { get; internal set; }
    public bool Tinte { get; internal set; }
    /// <summary>Die Augen sind offen und ein Minenziel (in der dritten Stufe, solange kein Arm das Kabel haelt).</summary>
    public bool AugenAuf { get; internal set; }
    /// <summary>Stufe des Kampfes: 1 zwei Arme halten, 2 Tinte und zwei neue Arme, 3 die Augen.</summary>
    public int Stufe { get; internal set; }
    /// <summary>Minen in die offenen Augen; nach <see cref="Regeln.AugenNoetig"/> ist sie geschlagen.</summary>
    public int AugenTreffer { get; internal set; }
    /// <summary>Seit so vielen Sekunden zuckt sie nach einem Treffer ins Auge (nur Anzeige; gross = ruhig).</summary>
    public float Zuckt { get; internal set; } = 99f;

    // Waechter (Schlag, Stufe, Arme, Zuckt und AugenTreffer wie die Krake; AugenTreffer zaehlt hier die Minen in den Rissen)
    /// <summary>Ein Riss im Panzer leuchtet und ist ein Minenziel.</summary>
    public bool RissImPanzer { get; internal set; }
    /// <summary>Uhr bis zum naechsten Stein aus dem Tempel.</summary>
    internal float Truemmer { get; set; }
    /// <summary>So lange bleibt er noch benommen (dritte Runde).</summary>
    public float Benommen { get; internal set; }
    /// <summary>So weit (Meter) ist der dunkle Stein schon aus der Brust gezogen, und wo er gerade ist.</summary>
    public float KernWeg { get; internal set; }
    public float KernX { get; internal set; }
    public float KernY { get; internal set; }

    public bool Haelt => Zustand is BossZustand.Kommt or BossZustand.Kampf;
}

public sealed partial class Regeln
{
    /// <summary>Lage der drei Risse am Eisberg, von seiner Mitte und dem Kabel aus.</summary>
    public static readonly (float X, float Y)[] Risse = [(-3.1f, 3.4f), (-2.7f, 6.2f), (-3.4f, 4.8f)];
    /// <summary>Wo die Treibminen im Eis stecken.</summary>
    private static readonly (float X, float Y)[] Eisminen = [(-3.6f, 2.2f), (-3.3f, 7.3f)];

    private Boss? _boss;
    private Deckel? _amDeckel;
    private readonly List<Bruch> _brennt = [];

    public Boss? Boss => _boss;
    /// <summary>Der Deckelstein am Greifarm.</summary>
    public Deckel? AmDeckel => _amDeckel;
    /// <summary>Ein grosser Gegner haelt das Signal auf.</summary>
    public bool Haelt => _boss is { Haelt: true };
    private float Buehne => _boss!.Rand;

    /// <summary>Wo der Eisberg dem Boot im Weg steht (links von ihm ist frei).</summary>
    public float EisbergKante => _boss is { Sorte: "eisberg", Haelt: true } b ? b.X - 3.9f : float.MaxValue;
    public (float X, float Y) RissOrt(Boss b, int i) => (b.X + Risse[i].X, KabelY(b.X) + Risse[i].Y + b.Hub);
    public (float X, float Y) AugeOrt(Boss b) => b.Sorte == "krake" ? (b.X, b.Y + 0.3f) : (b.X - 1.6f, b.Y + 0.55f);
    /// <summary>So viele Minen in die offenen Augen braucht die Krake; nach jeder greift ein Arm neu zu (Schlusskampf, ARK-53).</summary>
    public const int AugenNoetig = 3;
    /// <summary>Schallringe fuer einen Arm, der in der dritten Stufe neu zugreift.</summary>
    public const int NachgreifTreffer = 2;
    /// <summary>Koeder des Lichtfaengers: an seiner Angel vor dem Maul; ab dem fuenften Treffer ein zweiter.</summary>
    public IEnumerable<(float X, float Y)> FaengerKoeder(Boss b)
    {
        if (b.Treffer == 3)
        {
            yield break;
        }
        var naht = b.Phase == FaengerPhase.Naht ? MathF.Min(1f, b.PhaseUhr * 0.8f) : 0f;
        yield return (b.X - 5.2f + (0.7f * MathF.Sin(Zeit * 1.1f)) - (naht * 1.2f), b.Y - 2.2f + (0.5f * MathF.Cos(Zeit * 0.9f)));
        if (b.Treffer >= 4)
        {
            yield return (b.X - 3.6f + (0.6f * MathF.Sin((Zeit * 1.3f) + 2f)), b.Y - 4.3f + (0.5f * MathF.Cos(Zeit * 0.7f)));
        }
    }

    private void BossBewegen()
    {
        if (_boss is not { } b)
        {
            return;
        }
        b.Uhr += Takt;
        switch (b.Zustand)
        {
            case BossZustand.Wartet when Rechts >= b.Meter:
                (b.Zustand, b.Uhr, b.Rand) = (BossZustand.Kommt, 0, Links);
                BossAufstellen(b);
                Melden(Ereignis.BossKommt, b.X, b.Y, b.Sorte);
                return;
            case BossZustand.Wartet:
                return;
            case BossZustand.Kommt when b.Uhr >= 2.2f:
                (b.Zustand, b.Uhr) = (BossZustand.Kampf, 0);
                break;
            case BossZustand.Besiegt:
                BossZieht(b);
                return;
        }
        Durchbrennen();
        switch (b.Sorte)
        {
            case "eisberg": Eisberg(b); break;
            case "feuerberg": Feuerberg(b); break;
            case "lichtfaenger": Lichtfaenger(b); break;
            case "krake": Krake(b); break;
            case "waechter": Waechter(b); break;
        }
    }

    private void BossAufstellen(Boss b)
    {
        var l = Buehne;
        b.Reisst = 3f;
        switch (b.Sorte)
        {
            case "eisberg":
                (b.X, b.Y) = (Rechts + 6f, KabelY(l + 19f));
                b.MinenUhr = 0.5f;
                break;
            case "feuerberg":
                foreach (var x in new[] { l + 9.5f, l + 14.5f, l + 19.5f })
                {
                    b.Schlote.Add(new Schlot(x));
                    b.Deckel.Add(new Deckel(x - 2.1f, KabelY(x - 2.1f) + 0.55f));
                }
                b.Schlote[0].Zustand = SchlotZustand.Warm;
                (b.X, b.Y) = (l + 14.5f, KabelY(l + 14.5f));
                break;
            case "lichtfaenger":
                (b.X, b.Y) = (Rechts + 8f, KabelY(l + 18f) + 6.4f);
                (b.Phase, b.PhaseUhr) = (FaengerPhase.Lauert, 0);
                break;
            case "krake":
                // so hoch, dass ihr Koerper (unten 2,0 unter b.Y) ueber dem Stationsrohr am Ende (oben 2,9 ueber dem Kabel) schwebt und nie hineinragt
                (b.X, b.Y) = (l + 21.5f, KabelY(l + 21.5f) + 5.1f);
                b.Arme.Add(new Haltearm(l + 11f));
                b.Arme.Add(new Haltearm(l + 16f));
                (b.Stufe, b.AugenTreffer, b.Zuckt) = (1, 0, 99f);
                b.Schlag = 0;
                b.Reisst = 2.5f;
                break;
            case "waechter":
                (b.X, b.Y) = (l + 17.6f, KabelY(l + 17.6f));
                b.Arme.Add(new Haltearm(b.X + WaechterHaende[0], _w.SiegelTreffer + 1));
                (b.Stufe, b.AugenTreffer, b.Zuckt) = (1, 0, 99f);
                b.Schlag = 0;
                b.Reisst = 2.5f;
                break;
        }
    }

    /// <summary>Ein offener Bruch haelt nicht ewig, solange das Signal steht: er brennt durch und kostet einen Balken.</summary>
    private void Durchbrennen()
    {
        _brennt.Clear();
        foreach (var b in _brueche.Where(b => b is { Geflickt: false, Vorbei: false } && b.Meter < Rechts && b != AmBruch))
        {
            b.Alter += Takt;
            if (b.Alter >= _w.BossFrist)
            {
                _brennt.Add(b);
            }
        }
        foreach (var b in _brennt)
        {
            b.Vorbei = true;
            Balken--;
            Melden(Ereignis.BalkenWeg, b.Meter, KabelY(b.Meter), "durchgebrannt");
            if (Balken <= 0)
            {
                Ausgang = Ausgang.Verloren;
                Melden(Ereignis.Verloren, b.Meter, 0);
                return;
            }
        }
    }

    private void BossGeschlagen(Boss b)
    {
        (b.Zustand, b.Uhr) = (BossZustand.Besiegt, 0);
        Punkte += _w.PunkteBoss;
        Melden(Ereignis.BossBesiegt, b.X, b.Y, b.Sorte);
        foreach (var m in _minen.Where(m => m.Zustand == MinenZustand.Eis))
        {
            m.Zustand = MinenZustand.Weg;
        }
        _amDeckel = null;
        AmKern = false;
    }

    private void BossZieht(Boss b)
    {
        switch (b.Sorte)
        {
            case "eisberg": b.Hub += 2.2f * Takt; break;
            case "lichtfaenger": b.X += 9f * Takt; break;
            // geschlagen laesst sie los und stoesst sich nach oben rechts davon (nie durch Grund oder Station)
            case "krake" when b.Uhr > 1.2f: b.X += 2.4f * Takt; b.Y += 1.8f * Takt; break;
        }
    }

    /// <summary>Freie Stelle fuer einen Bruch im Bild, nach einer festen Folge (gleiche Eingaben = gleiches Spiel).</summary>
    private float Stelle(Boss b, float von, float bis)
    {
        for (var i = 0; i < 8; i++)
        {
            var t = MathF.Abs(MathF.Sin((++b.Wurf * 12.9898f) + (b.Meter * 0.01f)) * 43758.547f) % 1f;
            var x = von + ((bis - von) * t);
            if (_brueche.All(k => k.Vorbei || MathF.Abs(k.Meter - x) >= _w.BruchAbstand))
            {
                return x;
            }
        }
        return float.NaN;
    }

    // ---------- Eisberg ----------

    private void Eisberg(Boss b)
    {
        var l = Buehne;
        var schneller = 1f + (0.25f * b.Treffer);
        // treibt vor dem Signal her und pendelt dabei; nach jedem Riss treibt er schneller
        var soll = l + 19f + (2.2f * MathF.Sin(Zeit * 0.32f * schneller));
        b.X += Math.Clamp(soll - b.X, -4f, 4f) * Takt * 1.2f;
        b.Y = KabelY(b.X);
        if (b.Zustand == BossZustand.Kommt)
        {
            return;
        }
        // knarrt: dann leuchtet der naechste Riss
        b.RissUhr += Takt;
        var umlauf = _w.RissLeuchtet + _w.RissDunkel;
        var leuchtet = b.RissUhr % umlauf >= _w.RissDunkel;
        if (leuchtet && !b.RissLeuchtet)
        {
            var (rx, ry) = RissOrt(b, b.Treffer);
            Melden(Ereignis.RissLeuchtet, rx, ry);
        }
        b.RissLeuchtet = leuchtet;
        // sein Kiel schleift ueber das Kabel und reisst Brueche
        b.Reisst -= Takt * schneller;
        if (b.Reisst <= 0 && b.Hub < 2.5f)
        {
            b.Reisst = _w.EisbergReisst;
            if (Stelle(b, l + 7f, b.X - 4.6f) is var x && !float.IsNaN(x))
            {
                Reissen(x);
            }
        }
        // Treibminen stecken im Eis; ein Schallring loest sie
        b.MinenUhr -= Takt;
        var dabei = _minen.Count(m => m.Zustand is MinenZustand.Eis or MinenZustand.Treibt or MinenZustand.AmArm or MinenZustand.Fliegt);
        if (b.MinenUhr <= 0 && dabei < 2)
        {
            b.MinenUhr = 2.5f;
            var platz = Eisminen[b.Wurf++ % Eisminen.Length];
            _minen.Add(new Mine(b.X + platz.X, KabelY(b.X) + platz.Y + b.Hub) { Zustand = MinenZustand.Eis });
        }
        foreach (var m in _minen.Where(m => m.Zustand == MinenZustand.Eis))
        {
            m.X += Math.Clamp(soll - b.X, -4f, 4f) * Takt * 1.2f;
        }
    }

    // ---------- Feuerberg ----------

    private void Feuerberg(Boss b)
    {
        var schneller = 1f + (0.3f * b.Schlote.Count(s => s.Zu));
        foreach (var s in b.Schlote)
        {
            s.Uhr += Takt * schneller;
        }
        if (b.Zustand == BossZustand.Kampf && b.Aktiv >= 0)
        {
            var s = b.Schlote[b.Aktiv];
            switch (s.Zustand)
            {
                case SchlotZustand.Kalt when !s.Zu:
                    (s.Zustand, s.Uhr) = (SchlotZustand.Warm, 0);
                    break;
                case SchlotZustand.Warm when s.Uhr >= _w.SchlotWarm:
                    (s.Zustand, s.Uhr) = (SchlotZustand.Heiss, 0);
                    Melden(Ereignis.SchlotGlueht, s.X, KabelY(s.X) + 1.6f);
                    break;
                case SchlotZustand.Heiss when s.Uhr >= _w.SchlotHeiss:
                    (s.Zustand, s.Uhr) = (SchlotZustand.Ausbruch, 0);
                    Ausbrechen(b, s);
                    break;
                case SchlotZustand.Ausbruch when s.Uhr >= 0.9f:
                    (s.Zustand, s.Uhr) = (SchlotZustand.Kalt, 0);
                    b.Aktiv = -1;
                    // ist nur noch einer offen, bleibt er laenger dunkel: Zeit fuer den letzten Stein
                    b.Reisst = _w.SchlotPause * (b.Schlote.Count(x => !x.Zu) == 1 ? 2.5f : 1f);
                    break;
            }
        }
        else if (b.Zustand == BossZustand.Kampf)
        {
            // Pause, dann der naechste offene Schlot (der Reihe nach)
            b.Reisst -= Takt * schneller;
            if (b.Reisst <= 0)
            {
                var offen = Enumerable.Range(0, 3).Where(i => !b.Schlote[i].Zu).ToList();
                b.Aktiv = offen[(b.Wurf++) % offen.Count];
            }
        }
        foreach (var bombe in b.Bomben.Where(x => !x.Weg))
        {
            bombe.Geflogen = MathF.Min(1f, bombe.Geflogen + (Takt / _w.BombeFlug));
            var (x, y) = bombe.Wurf.Ort(bombe.Geflogen);
            if (Abstand(x, y, BootX, BootY) < 0.6f + (_w.BootRadius * 0.7f))
            {
                BootTreffen(x, y);
            }
            if (bombe.Geflogen >= 1f)
            {
                bombe.Weg = true;
                Melden(Ereignis.Aufschlag, x, y, "lava");
                if (Abstand(x, y, BootX, BootY) < _w.BombeWeite + (_w.BootRadius * 0.5f))
                {
                    BootTreffen(x, y);
                }
                Reissen(x);
            }
        }
        b.Bomben.RemoveAll(x => x.Weg);
        foreach (var d in b.Deckel.Where(d => d.Auf is null && d != _amDeckel))
        {
            // losgelassen rutscht er an seinen Platz zurueck
            d.X += (d.RuheX - d.X) * MathF.Min(1f, Takt * 3f);
            d.Y += (d.RuheY - d.Y) * MathF.Min(1f, Takt * 3f);
        }
        if (b.Schlote.All(s => s.Zu))
        {
            BossGeschlagen(b);
        }
    }

    private void Ausbrechen(Boss b, Schlot s)
    {
        var oben = (s.X, KabelY(s.X) + 1.7f);
        var l = Buehne;
        // eine Bombe dorthin, wo das Boot ist, eine an eine freie Stelle
        var aufs = Math.Clamp(BootX, l + 7f, l + 21.5f);
        var frei = Stelle(b, l + 7f, l + 21.5f);
        foreach (var x in float.IsNaN(frei) ? [aufs] : new[] { aufs, frei })
        {
            b.Bomben.Add(new Lavabombe(new Wurf(oben, (x, KabelY(x)))));
        }
        Melden(Ereignis.Ausbruch, s.X, oben.Item2);
    }

    /// <summary>So hoch ueber dem Kabel sitzt ein Deckelstein auf der Muendung eines Schlots (Rand oben bei 2,77; der Stein sinkt etwas ein, Weisung ARK-49).</summary>
    public const float DeckelAufSchlot = 2.9f;

    /// <summary>Greifarm am Feuerberg: einen Deckelstein packen oder auf einen dunklen Schlot setzen. true = der Druck ist verbraucht.</summary>
    private bool DeckelGreifen()
    {
        if (_boss is not { Sorte: "feuerberg", Zustand: BossZustand.Kampf } b)
        {
            return false;
        }
        var (ax, ay) = (BootX + 0.35f, BootY - 1.45f);
        if (_amDeckel is { } d)
        {
            var s = b.Schlote.Where(s => !s.Zu && s.Zustand == SchlotZustand.Kalt && MathF.Abs(s.X - BootX) < 1.9f && BootY - KabelY(s.X) < 5.5f).MinBy(s => MathF.Abs(s.X - BootX));
            _amDeckel = null;
            if (s is null)
            {
                Melden(Ereignis.DeckelFaellt, d.X, d.Y);
                return true;
            }
            (s.Zu, d.Auf, d.X, d.Y) = (true, s, s.X, KabelY(s.X) + DeckelAufSchlot);
            Punkte += _w.PunkteGegner;
            Melden(Ereignis.SchlotZu, s.X, d.Y);
            return true;
        }
        var nah = b.Deckel.Where(d => d.Auf is null && Abstand(d.X, d.Y, ax, ay) < _w.GreifWeite).MinBy(d => Abstand(d.X, d.Y, ax, ay));
        if (nah is null)
        {
            return false;
        }
        _amDeckel = nah;
        Melden(Ereignis.DeckelGegriffen, nah.X, nah.Y);
        return true;
    }

    // ---------- Lichtfaenger ----------

    private void Lichtfaenger(Boss b)
    {
        var l = Buehne;
        b.PhaseUhr += Takt;
        var (zielX, zielY) = b.Phase switch
        {
            FaengerPhase.Naht or FaengerPhase.Schnappt => (Math.Clamp(BootX + 7.2f, l + 9f, l + 22f), Math.Clamp(BootY + 2.6f, KabelY(l + 12f) + 4.2f, Decke - 0.6f)),
            FaengerPhase.Geblendet => (l + 23f, KabelY(l + 20f) + 7.5f),
            _ => (l + 18f + (2.5f * MathF.Sin(Zeit * 0.4f)), KabelY(l + 18f) + 6.2f + MathF.Sin(Zeit * 0.55f)),
        };
        var zug = b.Phase == FaengerPhase.Geblendet ? 3f : 1.4f;
        b.X += Math.Clamp(zielX - b.X, -5f, 5f) * Takt * zug;
        b.Y += Math.Clamp(zielY - b.Y, -4f, 4f) * Takt * zug;
        if (b.Zustand == BossZustand.Kommt)
        {
            return;
        }
        switch (b.Phase)
        {
            case FaengerPhase.Lauert when b.PhaseUhr >= _w.FaengerLauert:
                (b.Phase, b.PhaseUhr) = (FaengerPhase.Naht, 0);
                Melden(Ereignis.FaengerNaht, b.X, b.Y);
                break;
            case FaengerPhase.Naht when b.PhaseUhr >= _w.FaengerNaht:
            case FaengerPhase.Lauert or FaengerPhase.Naht when FaengerKoeder(b).Any(k => Abstand(k.X, k.Y, BootX, BootY) < 1.7f):
                // wer zum Koeder faehrt oder zu lange zoegert: das Maul geht auf
                (b.Phase, b.PhaseUhr) = (FaengerPhase.Schnappt, 0);
                Melden(Ereignis.Maul, b.X - 2f, b.Y - 0.4f);
                break;
            case FaengerPhase.Schnappt when b.PhaseUhr >= 0.55f:
                if (Abstand(b.X - 2.2f, b.Y - 0.6f, BootX, BootY) < 4.4f || FaengerKoeder(b).Any(k => Abstand(k.X, k.Y, BootX, BootY) < 2.4f))
                {
                    BootTreffen(BootX, BootY);
                }
                (b.Phase, b.PhaseUhr) = (FaengerPhase.Lauert, 0);
                break;
            case FaengerPhase.Geblendet when b.PhaseUhr >= _w.FaengerGeblendet:
                (b.Phase, b.PhaseUhr) = (FaengerPhase.Lauert, 0);
                break;
        }
        // sein Schwanz peitscht im Dunkeln das Kabel auf
        b.Reisst -= Takt;
        if (b.Reisst <= 0)
        {
            b.Reisst = _w.FaengerReisst;
            if (Stelle(b, l + 7f, l + 17f) is var x && !float.IsNaN(x))
            {
                Reissen(x);
            }
        }
        if (Abstand(b.X - 1f, b.Y, BootX, BootY) < 2.2f)
        {
            BootTreffen(BootX, BootY);
        }
    }

    // ---------- Krake ----------

    private void Krake(Boss b)
    {
        var l = Buehne;
        foreach (var a in b.Arme)
        {
            a.Da += Takt;
        }
        if (b.Zustand == BossZustand.Kommt)
        {
            return;
        }
        b.Zuckt += Takt;
        // Schlagarm: hebt sich ueber der Stelle (Schatten am Grund), dann schlaegt er zu; jede Stufe schneller
        var pause = _w.SchlagPause * (b.Stufe switch { 1 => 1f, 2 => 0.85f, _ => 0.75f - (0.08f * b.AugenTreffer) });
        if (b.Schlag <= 0)
        {
            b.Reisst -= Takt;
            if (b.Reisst <= 0)
            {
                b.SchlagX = Math.Clamp(BootX + (b.Wurf++ % 2 == 0 ? 0.4f : -1.2f), l + 7f, b.X - 5f);
                b.Schlag = Takt;
                Melden(Ereignis.SchlagWarnt, b.SchlagX, KabelY(b.SchlagX) + 6f);
            }
        }
        else
        {
            var vorher = b.Schlag;
            b.Schlag += Takt;
            if (vorher < _w.SchlagWarnung && b.Schlag >= _w.SchlagWarnung)
            {
                Melden(Ereignis.Schlag, b.SchlagX, KabelY(b.SchlagX));
                if (MathF.Abs(BootX - b.SchlagX) < 1.3f + (_w.BootRadius * 0.6f))
                {
                    BootTreffen(BootX, BootY);
                }
                Reissen(b.SchlagX);
            }
            if (b.Schlag >= _w.SchlagWarnung + 0.6f)
            {
                (b.Schlag, b.Reisst) = (0, pause);
            }
        }
        var alleLos = b.Arme.All(a => a.Los);
        if (alleLos && b.Stufe == 1)
        {
            // zweite Stufe: Tinte, zwei Arme greifen im Dunkeln neu zu
            (b.Stufe, b.Tinte) = (2, true);
            b.Arme.Add(new Haltearm(l + 8.5f));
            b.Arme.Add(new Haltearm(l + 13.5f));
            Melden(Ereignis.Tinte, b.X - 2f, b.Y);
        }
        else if (alleLos && !b.AugenAuf && b.Zuckt > 1.5f)
        {
            // dritte Stufe: die Augen oeffnen sich (wieder), Minen treiben heran
            (b.Stufe, b.AugenAuf, b.MinenUhr) = (3, true, 0);
            Melden(Ereignis.AugenAuf, AugeOrt(b).X, AugeOrt(b).Y);
        }
        if (b.AugenAuf)
        {
            b.MinenUhr -= Takt;
            if (b.MinenUhr <= 0 && _minen.Count(m => m.Zustand is MinenZustand.Treibt or MinenZustand.AmArm or MinenZustand.Fliegt) < 2)
            {
                b.MinenUhr = 2f;
                var x = l + 4f + (b.Wurf++ % 2 * 3.5f);
                _minen.Add(new Mine(x, KabelY(x) + 6.2f));
            }
        }
    }

    /// <summary>Eine Mine in die offenen Augen: sie zuckt, schliesst die Augen, und ein Arm greift neu zu (immer naeher am Boot), bis die dritte sie schlaegt.</summary>
    private void KrakeAuge(Boss k, float x, float y)
    {
        k.AugenTreffer++;
        k.Treffer++;
        Melden(Ereignis.BossTreffer, x, y);
        if (k.AugenTreffer >= AugenNoetig)
        {
            BossGeschlagen(k);
            return;
        }
        (k.AugenAuf, k.Zuckt) = (false, 0);
        var stelle = Buehne + (k.AugenTreffer == 1 ? 15f : 10f);
        k.Arme.Add(new Haltearm(stelle, NachgreifTreffer));
    }

    // ---------- Waechter ----------

    /// <summary>Wo seine beiden Haende das Kabel halten (von seiner Mitte aus), erst die rechte, dann die linke.</summary>
    private static readonly float[] WaechterHaende = [2.4f, -3.8f];

    /// <summary>Risse im Panzer, von seiner Mitte und dem Kabel aus; danach der dunkle Stein in seiner Brust.</summary>
    public static readonly (float X, float Y)[] PanzerRisse = [(-1.6f, 4.6f), (0.5f, 4.7f), (-0.7f, 2.3f)];
    private static readonly (float X, float Y) Brust = (-0.6f, 3.2f);

    /// <summary>So viele Minen brauchen die Risse.</summary>
    public const int RisseNoetig = 3;

    /// <summary>Der Greifarm haelt den dunklen Stein.</summary>
    public bool AmKern { get; private set; }

    /// <summary>Hoehe eines Siegels ueber dem Kabel: am Haltearm der Krake und am Arm des Waechters.</summary>
    public static float ArmZielHoehe(Boss b) => b.Sorte == "waechter" ? 2.4f : 1.6f;

    public (float X, float Y) PanzerRiss(Boss b) => (b.X + PanzerRisse[Math.Min(b.AugenTreffer, PanzerRisse.Length - 1)].X, b.Y + PanzerRisse[Math.Min(b.AugenTreffer, PanzerRisse.Length - 1)].Y);

    /// <summary>Fassung in der Brust, in der der dunkle Stein sitzt.</summary>
    public (float X, float Y) KernFassung(Boss b) => (b.X + Brust.X, b.Y + Brust.Y);

    private void Waechter(Boss b)
    {
        foreach (var a in b.Arme)
        {
            a.Da += Takt;
        }
        if (b.Zustand == BossZustand.Kommt)
        {
            return;
        }
        b.Zuckt += Takt;
        if (b.Stufe < 3)
        {
            Faustschlag(b);
        }
        switch (b.Stufe)
        {
            case 1 when b.Arme.All(a => a.Los) && b.Arme.Count < WaechterHaende.Length:
                // die eine Hand hat losgelassen: jetzt haelt die andere
                b.Arme.Add(new Haltearm(b.X + WaechterHaende[b.Arme.Count], _w.SiegelTreffer + 1));
                break;
            case 1 when b.Arme.All(a => a.Los):
                (b.Stufe, b.Zuckt, b.Truemmer) = (2, 0, _w.TruemmerPause);
                break;
            case 2:
                if (!b.RissImPanzer && b.Zuckt > 1.4f)
                {
                    (b.RissImPanzer, b.MinenUhr) = (true, 0);
                    Melden(Ereignis.RissLeuchtet, PanzerRiss(b).X, PanzerRiss(b).Y);
                }
                b.MinenUhr -= Takt;
                if (b.RissImPanzer && b.MinenUhr <= 0 && _minen.Count(m => m.Zustand is MinenZustand.Treibt or MinenZustand.AmArm or MinenZustand.Fliegt) < 2)
                {
                    b.MinenUhr = 2f;
                    // sie treibt dort herab, wo das Boot gerade nicht ist
                    var x = Buehne + (BootX > Buehne + 6.5f ? 3.5f : 10f);
                    _minen.Add(new Mine(x, KabelY(x) + 6f));
                }
                if (b.AugenTreffer > 0)
                {
                    TruemmerFallen(b, _w.TruemmerPause);
                }
                break;
            case 3:
                KernZiehen(b);
                break;
        }
    }

    /// <summary>Eine Faust geht hoch und glueht, ihr Schatten zeigt die Stelle; der Schlag reisst einen Bruch. Nach jedem Treffer schneller.</summary>
    private void Faustschlag(Boss b)
    {
        if (b.Schlag <= 0)
        {
            b.Reisst -= Takt;
            if (b.Reisst <= 0)
            {
                b.SchlagX = Math.Clamp(BootX + (b.Wurf++ % 2 == 0 ? 0.4f : -1.2f), Buehne + 6.5f, b.X - 3f);
                b.Schlag = Takt;
                Melden(Ereignis.SchlagWarnt, b.SchlagX, KabelY(b.SchlagX) + 6f, b.Sorte);
            }
            return;
        }
        var vorher = b.Schlag;
        b.Schlag += Takt;
        if (vorher < _w.SchlagWarnung && b.Schlag >= _w.SchlagWarnung)
        {
            Melden(Ereignis.Schlag, b.SchlagX, KabelY(b.SchlagX), b.Sorte);
            if (MathF.Abs(BootX - b.SchlagX) < 1.3f + (_w.BootRadius * 0.6f))
            {
                BootTreffen(BootX, BootY);
            }
            Reissen(b.SchlagX);
        }
        if (b.Schlag >= _w.SchlagWarnung + 0.7f)
        {
            (b.Schlag, b.Reisst) = (0, _w.SchlagPause * (b.Stufe == 1 ? 1f - (0.08f * b.Arme.Count(a => a.Los)) : 0.88f - (0.09f * b.AugenTreffer)));
        }
    }

    /// <summary>Aus dem Tempel faellt ein Stein, dorthin, wo das Boot ist; er zittert vorher und wirft einen Schatten.</summary>
    private void TruemmerFallen(Boss b, float pause)
    {
        b.Truemmer -= Takt;
        if (b.Truemmer > 0)
        {
            return;
        }
        b.Truemmer = pause;
        _faller.Add(new Faller(Math.Clamp(BootX + (b.Wurf++ % 2 == 0 ? -0.6f : 0.8f), Buehne + 3f, Buehne + 20f), "stein"));
    }

    private void KernZiehen(Boss b)
    {
        b.Benommen -= Takt;
        TruemmerFallen(b, _w.TruemmerPause * 0.75f);
        var (fx, fy) = KernFassung(b);
        if (AmKern)
        {
            // der Stein haengt am Greifarm; ist er weit genug aus der Brust, ist es geschafft
            (b.KernX, b.KernY) = (BootX + 0.35f, BootY - 1.3f);
        }
        else
        {
            b.KernX += (fx - b.KernX) * MathF.Min(1f, Takt * 3f);
            b.KernY += (fy - b.KernY) * MathF.Min(1f, Takt * 3f);
        }
        b.KernWeg = Abstand(b.KernX, b.KernY, fx, fy);
        if (AmKern && b.KernWeg >= _w.KernWeg)
        {
            BossGeschlagen(b);
            return;
        }
        if (b.Benommen <= 0)
        {
            // zu langsam: er richtet sich wieder auf, und noch einmal leuchtet ein Riss
            KernLoslassen();
            (b.Stufe, b.AugenTreffer, b.Zuckt, b.Reisst, b.Schlag, b.KernWeg) = (2, RisseNoetig - 1, 0, 2.5f, 0, 0);
        }
    }

    private void WaechterRiss(Boss b, float x, float y)
    {
        b.AugenTreffer++;
        b.Treffer++;
        (b.RissImPanzer, b.Zuckt) = (false, 0);
        Melden(Ereignis.BossTreffer, x, y, b.Sorte);
        if (b.AugenTreffer < RisseNoetig)
        {
            return;
        }
        (b.Stufe, b.Benommen, b.Schlag, b.Truemmer) = (3, _w.KernFrist, 0, 1.5f);
        (b.KernX, b.KernY) = KernFassung(b);
        Melden(Ereignis.Benommen, b.KernX, b.KernY, b.Sorte);
    }

    /// <summary>Greifarm am gelben Ring des dunklen Steins. Wahr, wenn der Druck verbraucht ist.</summary>
    private bool KernGreifen()
    {
        if (_boss is not { Sorte: "waechter", Zustand: BossZustand.Kampf, Stufe: 3 } b || AmKern || Abstand(b.KernX, b.KernY, BootX + 0.35f, BootY - 1.45f) > _w.GreifWeite)
        {
            return false;
        }
        AmKern = true;
        Melden(Ereignis.KernGegriffen, b.KernX, b.KernY);
        return true;
    }

    private void KernLoslassen()
    {
        if (AmKern)
        {
            AmKern = false;
            Melden(Ereignis.KernFaellt, _boss!.KernX, _boss.KernY);
        }
    }

    // ---------- Treffer am grossen Gegner ----------

    private void BossRing(Ring r, float radius)
    {
        switch (_boss)
        {
            case { Sorte: "eisberg", Zustand: BossZustand.Kampf }:
                foreach (var m in _minen.Where(m => m.Zustand == MinenZustand.Eis && Abstand(m.X, m.Y, r.X, r.Y) < radius + 0.8f))
                {
                    (m.Zustand, m.VX, m.VY) = (MinenZustand.Treibt, -2.5f, -0.5f);
                    r.Getroffen.Add(m);
                    Melden(Ereignis.MineFrei, m.X, m.Y);
                }
                break;
            case { Sorte: "lichtfaenger", Zustand: BossZustand.Kampf, Phase: FaengerPhase.Naht or FaengerPhase.Schnappt } f:
                var (ax, ay) = AugeOrt(f);
                if (Abstand(ax, ay, r.X, r.Y) < radius + 0.7f && r.Getroffen.Add(f))
                {
                    r.Weg = _w.RingWeite;
                    f.Treffer++;
                    (f.Phase, f.PhaseUhr) = (FaengerPhase.Geblendet, 0);
                    Melden(Ereignis.Geblendet, ax, ay);
                    if (f.Treffer >= 5)
                    {
                        BossGeschlagen(f);
                    }
                }
                break;
            case { Sorte: "krake" or "waechter", Zustand: BossZustand.Kampf } k:
                foreach (var a in k.Arme.Where(a => !a.Los && a.Da > 1f))
                {
                    var hoch = KabelY(a.X) + ArmZielHoehe(k);
                    if (Abstand(a.X, hoch, r.X, r.Y) < radius + 1.1f && r.Getroffen.Add(a))
                    {
                        r.Weg = _w.RingWeite;
                        a.Treffer++;
                        Melden(k.Sorte == "waechter" ? Ereignis.SiegelGetroffen : Ereignis.BossTreffer, a.X, hoch);
                        if (a.Treffer >= (a.Noetig > 0 ? a.Noetig : _w.ArmTreffer))
                        {
                            a.Los = true;
                            Punkte += _w.PunkteGegner;
                            Melden(k.Sorte == "waechter" ? Ereignis.SiegelAuf : Ereignis.ArmLos, a.X, k.Sorte == "waechter" ? hoch : KabelY(a.X));
                        }
                        return;
                    }
                }
                break;
        }
    }

    /// <summary>Knall einer geworfenen Mine am grossen Gegner.</summary>
    private void BossKnall(Mine m)
    {
        switch (_boss)
        {
            case { Sorte: "eisberg", Zustand: BossZustand.Kampf, RissLeuchtet: true } e when Abstand(RissOrt(e, e.Treffer).X, RissOrt(e, e.Treffer).Y, m.X, m.Y) < 1.6f:
                var (rx, ry) = RissOrt(e, e.Treffer);
                e.Treffer++;
                e.Hub += 1.3f;
                e.RissUhr = 0;
                e.RissLeuchtet = false;
                Melden(Ereignis.BossTreffer, rx, ry);
                // ein Brocken bricht ab und faellt
                var brocken = new Faller(rx - 0.4f, "zapfen") { Zustand = FallZustand.Faellt, Y = ry - 0.5f };
                _faller.Add(brocken);
                Melden(Ereignis.Faellt, brocken.X, brocken.Y, "brocken");
                if (e.Treffer >= Risse.Length)
                {
                    BossGeschlagen(e);
                }
                break;
            case { Sorte: "krake", Zustand: BossZustand.Kampf, AugenAuf: true } k when Abstand(AugeOrt(k).X, AugeOrt(k).Y, m.X, m.Y) < 2.4f:
                KrakeAuge(k, m.X, m.Y);
                break;
            case { Sorte: "waechter", Zustand: BossZustand.Kampf, RissImPanzer: true } w when Abstand(PanzerRiss(w).X, PanzerRiss(w).Y, m.X, m.Y) < 1.8f:
                WaechterRiss(w, PanzerRiss(w).X, PanzerRiss(w).Y);
                break;
        }
    }

    /// <summary>Ziele der Zielhilfe fuer Schallringe am grossen Gegner.</summary>
    private IEnumerable<(float X, float Y)> BossRingziele() => _boss switch
    {
        { Sorte: "eisberg", Zustand: BossZustand.Kampf } => _minen.Where(m => m.Zustand == MinenZustand.Eis).Select(m => (m.X, m.Y)),
        { Sorte: "lichtfaenger", Zustand: BossZustand.Kampf, Phase: FaengerPhase.Naht or FaengerPhase.Schnappt } f => [AugeOrt(f)],
        { Sorte: "krake" or "waechter", Zustand: BossZustand.Kampf } k => k.Arme.Where(a => !a.Los && a.Da > 1f).Select(a => (a.X, KabelY(a.X) + ArmZielHoehe(k))),
        _ => [],
    };

    /// <summary>Ziele der Zielhilfe fuer eine geworfene Mine am grossen Gegner (leuchtender Riss, offene Augen).</summary>
    private IEnumerable<(float X, float Y)> BossWurfziele() => _boss switch
    {
        { Sorte: "eisberg", Zustand: BossZustand.Kampf, RissLeuchtet: true } e => [RissOrt(e, e.Treffer)],
        { Sorte: "krake", Zustand: BossZustand.Kampf, AugenAuf: true } k => [AugeOrt(k)],
        { Sorte: "waechter", Zustand: BossZustand.Kampf, RissImPanzer: true } w => [PanzerRiss(w)],
        _ => [],
    };

    /// <summary>Wohin die Zielhilfe eine Mine jetzt wirft, wenn ein Ziel am grossen Gegner zu sehen ist (fuer Tastatur, Controller und Finger).</summary>
    public (float X, float Y)? BossWurfziel => BossWurfziele().Select(z => ((float X, float Y)?)z).FirstOrDefault();
}
