namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>Glutstein: nur als Zaehler, nie in einem Fach (Nico 25.12. 07:56, ARK-16).</summary>
public enum WachtStein { Klein, Mittel, Gross,
    /// <summary>Erst ab der Gruft: aus drei grossen am Wachfeuer oder vom Boss.</summary>
    Strahlend }

/// <summary>Wo ein Fund getragen wird: vier Plaetze der Ruestung, dazu Waffe, Laterne und Ring (Plan AR-9).</summary>
public enum WachtPlatz { Kopf, Brust, Haende, Beine, Waffe, Laterne, Ring }

/// <summary>Gewicht eines Ruestungsteils (Nico 25.12.: leicht schneller, mittel normal, schwer langsamer, dafuer mehr Schutz).</summary>
public enum WachtGewicht { Leicht = 1, Mittel = 2, Schwer = 3 }

/// <summary>
/// Gaben der Fundstuecke aus Gruft und Glutschlund (Nico 28.12.2026: nach dem ersten Abschnitt muss es neue Dinge geben). Jede Art Fund hat ihre eigene.
/// </summary>
public enum WachtGabe
{
    Keine,
    /// <summary>Klinge: jeder Schlag trifft auch einen zweiten Gegner davor, mit so viel Prozent des Schadens.</summary>
    Rundschlag,
    /// <summary>Laterne: jeder so vielte Besiegte laesst zwei Seelen zurueck.</summary>
    Seelenruf,
    /// <summary>Ring: jeder Besiegte heilt so viel Prozent des vollen Lebens.</summary>
    Lebensglut,
    /// <summary>Leichte Ruestung: so viel Prozent kuerzere Pause zwischen zwei Rollen.</summary>
    Flink,
    /// <summary>Mittlere Ruestung: Eisenhaut haelt so viele Sekunden laenger.</summary>
    Standhaft,
    /// <summary>Schwere Ruestung: wer trifft, bekommt so viel Prozent des eigenen Schlags zurueck.</summary>
    Dornen,
}

/// <summary>
/// Ein Fundstueck aus Truhe oder Boss. <c>Staerke</c>: Waffe = mehr Schaden, Laterne = mehr Heilung, Ring = mehr Leben, Ruestung = Schutz.
/// <c>Asche</c>: was es beim Zerfallen gibt. <c>Gewicht</c> nur bei Ruestung. <c>Waffe</c>: Waffenart aus <c>wacht_zahlen.json</c> (leer = Schwert).
/// <c>Abschnitt</c>: wo es herkommt (0 Kloster, 1 Gruft, 2 Glutschlund); ab der Gruft traegt es eine <see cref="WachtGabe"/>.
/// </summary>
public sealed record WachtFund(WachtPlatz Platz, int Staerke, int Asche, WachtGewicht? Gewicht = null, string? Waffe = null, int Abschnitt = 0)
{
    public bool Ruestung => Platz <= WachtPlatz.Beine;

    public WachtGabe Gabe => Abschnitt == 0 ? WachtGabe.Keine : Platz switch
    {
        WachtPlatz.Waffe => WachtGabe.Rundschlag, WachtPlatz.Laterne => WachtGabe.Seelenruf, WachtPlatz.Ring => WachtGabe.Lebensglut,
        _ => Gewicht switch { WachtGewicht.Leicht => WachtGabe.Flink, WachtGewicht.Mittel => WachtGabe.Standhaft, _ => WachtGabe.Dornen },
    };

    /// <summary>Wie stark die Gabe ist (Prozent, Sekunden oder jeder so vielte), im Glutschlund staerker als in der Gruft.</summary>
    public int GabeWert => (Gabe, Abschnitt) switch
    {
        (WachtGabe.Rundschlag, 1) => 50, (WachtGabe.Rundschlag, _) => 80, (WachtGabe.Seelenruf, 1) => 4, (WachtGabe.Seelenruf, _) => 3, (WachtGabe.Lebensglut, 1) => 2, (WachtGabe.Lebensglut, _) => 3,
        (WachtGabe.Flink, 1) => 8, (WachtGabe.Flink, _) => 12, (WachtGabe.Standhaft, 1) => 1, (WachtGabe.Standhaft, _) => 2, (WachtGabe.Dornen, 1) => 15, (WachtGabe.Dornen, _) => 25, _ => 0,
    };
}

/// <summary>
/// Was der Held bei sich hat (Schritt 5 und 6, Plan AR-9): 8 Faecher fuer Fundstuecke, Zaehler fuer Asche und Glutsteine, je zwei Fassungen in
/// Schwert und Laterne, die getragenen Teile und die Staerkungen vom Wachfeuer. Regeln:
/// <list type="bullet">
/// <item>Asche und Steine sind nur Zaehler und belegen nie ein Fach.</item>
/// <item>Einsetzen geht ueberall, herausnehmen nur am Wachfeuer.</item>
/// <item>Mit Asche staerkt man sich am Wachfeuer dauerhaft (Klinge, Leben, Laterne); die Staerkung bleibt ueber den Tod hinaus.</item>
/// <item>Ein Fundstueck kann man anlegen (tauscht mit dem getragenen) oder zu Asche zerfallen lassen.</item>
/// </list>
/// Die Zahlen sind Vorschlaege (AR-10), alle hier an einer Stelle.
/// </summary>
public sealed class WachtBesitz
{
    public const int Faecher = 8, Fassungen = 2;

    /// <summary>Bis zu welcher Stufe man sich in Kloster, Gruft und Glutschlund staerken kann; jeder Abschnitt oeffnet fuenf neue, staerkere.</summary>
    public static readonly int[] Staerkungen = [10, 15, 20];

    /// <summary>Tiefster Abschnitt dieses Laufs (0 bis 2): er bestimmt, wie weit man sich staerken und verschmelzen kann.</summary>
    public int Abschnitt { get; private set; }

    public void Betreten(int abschnitt) => Abschnitt = Math.Max(Abschnitt, Math.Clamp(abschnitt, 0, 2));

    public int HoechsteStaerkung => Staerkungen[Abschnitt];

    /// <summary>Was ein Stein in der Fassung bringt: im Schwert Schaden, in der Laterne Heilung.</summary>
    public static int SchwertStein(WachtStein s) => s switch { WachtStein.Klein => 2, WachtStein.Mittel => 4, WachtStein.Gross => 7, _ => 15 };

    public static int LaternenStein(WachtStein s) => s switch { WachtStein.Klein => 5, WachtStein.Mittel => 10, WachtStein.Gross => 16, _ => 34 };

    /// <summary>Was die Stufe <paramref name="stufe"/> (ab 1) am Wachfeuer bringt: Schaden, Leben oder Heilung; die Stufen aus Gruft und Glutschlund bringen mehr.</summary>
    public static int JeStufe(WachtStaerkung.Art was, int stufe)
    {
        var a = stufe <= Staerkungen[0] ? 0 : stufe <= Staerkungen[1] ? 1 : 2;
        return was switch { WachtStaerkung.Art.Klinge => new[] { 2, 4, 7 }[a], WachtStaerkung.Art.Leben => new[] { 10, 20, 35 }[a], _ => new[] { 5, 10, 16 }[a] };
    }

    private int Feuer(WachtStaerkung.Art was) => Enumerable.Range(1, Staerkung.Stufe(was)).Sum(s => JeStufe(was, s));

    /// <summary>Drei gleiche Steine werden am Wachfeuer ein groesserer.</summary>
    public const int ZumVerschmelzen = 3;

    private readonly WachtFund?[] _faecher = new WachtFund?[Faecher];
    private readonly int[] _steine = new int[Enum.GetValues<WachtStein>().Length];
    private readonly Dictionary<WachtPlatz, WachtFund> _getragen = [];

    public WachtStein?[] SchwertFassung { get; } = new WachtStein?[Fassungen];
    public WachtStein?[] LaternenFassung { get; } = new WachtStein?[Fassungen];

    public IReadOnlyList<WachtFund?> Fach => _faecher;
    public IReadOnlyDictionary<WachtPlatz, WachtFund> Getragen => _getragen;

    public int Asche { get; private set; }

    public int Steine(WachtStein s) => _steine[(int)s];

    /// <summary>Staerkungen vom Wachfeuer (0 bis 20).</summary>
    public WachtStaerkung Staerkung { get; private set; } = new(0, 0, 0);

    public WachtBesitz(WachtStaerkung? staerkung = null)
    {
        if (staerkung is { } s) { Staerkung = s; }
    }

    public WachtBesitzstand Merken() => new([.. _faecher], [.. _getragen.Values], [.. _steine], [.. SchwertFassung], [.. LaternenFassung], Asche, Staerkung, Abschnitt);

    /// <summary>
    /// Aus einem Spielstand. <paramref name="dauerhaft"/> sind die Staerkungen, die ueber jeden Lauf hinaus bleiben: hat man seit dem Stand weitere
    /// gekauft, gelten sie auch hier, und ihre Asche ist bezahlt (sonst bekaeme man sie zweimal).
    /// </summary>
    public static WachtBesitz Aus(WachtBesitzstand s, WachtStaerkung dauerhaft)
    {
        var b = new WachtBesitz(s.Staerkung.Hoechste(dauerhaft)) { Abschnitt = Math.Clamp(s.Abschnitt, 0, 2) };
        s.Fach.CopyTo(b._faecher, 0);
        foreach (var f in s.Getragen) { b._getragen[f.Platz] = f; }
        s.Steine.AsSpan(0, Math.Min(s.Steine.Length, b._steine.Length)).CopyTo(b._steine);
        s.Schwert.CopyTo(b.SchwertFassung, 0);
        s.Laterne.CopyTo(b.LaternenFassung, 0);
        var bezahlt = Enum.GetValues<WachtStaerkung.Art>().Sum(a => Enumerable.Range(s.Staerkung.Stufe(a), b.Staerkung.Stufe(a) - s.Staerkung.Stufe(a)).Sum(Preis));
        b.Asche = Math.Max(0, s.Asche - bezahlt);
        return b;
    }

    // ---------- was die Werte im Kampf aendert ----------

    public int MehrSchaden => SchadenAnteile.Summe;

    public int MehrHeilung => HeilungAnteile.Summe;

    public int MehrLeben => LebenAnteile.Summe;

    /// <summary>Woraus sich der Mehrschaden zusammensetzt (eine Rechnung fuer Leiste und Wertefeld, Weisung ARK-36 Fund 1).</summary>
    public WachtAnteile SchadenAnteile => new(FundWert(WachtPlatz.Waffe), SchwertFassung.Sum(s => s is { } x ? SchwertStein(x) : 0), Feuer(WachtStaerkung.Art.Klinge));

    public WachtAnteile HeilungAnteile => new(FundWert(WachtPlatz.Laterne), LaternenFassung.Sum(s => s is { } x ? LaternenStein(x) : 0), Feuer(WachtStaerkung.Art.Laterne));

    public WachtAnteile LebenAnteile => new(FundWert(WachtPlatz.Ring), 0, Feuer(WachtStaerkung.Art.Leben));

    /// <summary>Art der getragenen Waffe (Schluessel unter <c>waffen</c> in <c>wacht_zahlen.json</c>).</summary>
    public string Waffenart => Getragen.TryGetValue(WachtPlatz.Waffe, out var f) && f.Waffe is { } art ? art : WachtZahlen.Grundwaffe;

    private int FundWert(WachtPlatz p) => Getragen.TryGetValue(p, out var f) ? f.Staerke : 0;

    /// <summary>
    /// Schluessel der Handlungen, die die Tasche neben dem Maus-Zeichen zeigt (eine Stelle; alle beginnen gross, Weisung ARK-36 Fund 2).
    /// </summary>
    public static readonly string[] Handlungen = ["anlegen", "ablegen", "zu_asche", "heraus", "staerken_tun", "verschmelzen_tun"];

    /// <summary>Summe der Gewichte der vier Ruestungsplaetze (leer = 0, leicht 1, mittel 2, schwer 3; hoechstens 12).</summary>
    public int Gewicht => Getragen.Values.Where(f => f.Ruestung).Sum(f => (int)(f.Gewicht ?? WachtGewicht.Leicht));

    /// <summary>Stufe aus dem Gewicht: bis 4 leicht, bis 8 mittel, darueber schwer.</summary>
    public WachtGewicht Last => Gewicht <= 4 ? WachtGewicht.Leicht : Gewicht <= 8 ? WachtGewicht.Mittel : WachtGewicht.Schwer;

    /// <summary>Wie schnell der Held geht und ausweicht: leicht 10 % schneller, mittel normal, schwer 12 % langsamer.</summary>
    public float Tempo => Last switch { WachtGewicht.Leicht => 1.10f, WachtGewicht.Mittel => 1.0f, _ => 0.88f };

    /// <summary>Summe der getragenen Gaben dieser Art (bei Klinge, Laterne und Ring gibt es nur eine).</summary>
    public int Gabe(WachtGabe g) => Getragen.Values.Where(f => f.Gabe == g).Sum(f => f.GabeWert);

    /// <summary>Schutz = Summe der Ruestungsteile.</summary>
    public int Schutz => Getragen.Values.Where(f => f.Ruestung).Sum(f => f.Staerke);

    /// <summary>
    /// Anteil des Schadens, den die Ruestung abhaelt: 9 Schutz ein Drittel, 20 die Haelfte. Bis Testprogramm 8 waren es 4 % je Punkt und hoechstens 60; die
    /// waren mit 15 Punkten erreicht, danach half keine bessere Ruestung mehr.
    /// </summary>
    public float Abgehalten => Schutz / (Schutz + 20f);

    public int Abwehren(int schaden) => schaden <= 0 ? 0 : Math.Max(1, (int)MathF.Ceiling(schaden * (1 - Abgehalten)));

    // ---------- Fundstuecke ----------

    /// <summary>In das erste freie Fach; false, wenn alle 8 belegt sind (dann bleibt der Fund liegen).</summary>
    public bool Aufnehmen(WachtFund f)
    {
        var i = Array.IndexOf(_faecher, null);
        if (i < 0) { return false; }
        _faecher[i] = f;
        return true;
    }

    /// <summary>Fundstueck aus dem Fach anlegen; was vorher getragen wurde, kommt in dasselbe Fach.</summary>
    public bool Anlegen(int fach)
    {
        if (_faecher[fach] is not { } f) { return false; }
        _faecher[fach] = _getragen.TryGetValue(f.Platz, out var alt) ? alt : null;
        _getragen[f.Platz] = f;
        return true;
    }

    /// <summary>Getragenes ablegen in ein freies Fach (false, wenn keins frei ist).</summary>
    public bool Ablegen(WachtPlatz platz)
    {
        if (!_getragen.TryGetValue(platz, out var f) || !Aufnehmen(f)) { return false; }
        _getragen.Remove(platz);
        return true;
    }

    /// <summary>Fundstueck zerfallen lassen: es wird zu Asche.</summary>
    public int ZuAsche(int fach)
    {
        if (_faecher[fach] is not { } f) { return 0; }
        _faecher[fach] = null;
        Asche += f.Asche;
        return f.Asche;
    }

    public void AscheDazu(int n) => Asche = checked(Asche + Math.Max(0, n));

    public void SteinDazu(WachtStein s, int n = 1) => _steine[(int)s] = checked(_steine[(int)s] + Math.Max(0, n));

    // ---------- Fassungen ----------

    /// <summary>Stein aus dem Zaehler in die erste freie Fassung (ueberall erlaubt).</summary>
    public bool Einsetzen(WachtStein s, bool schwert)
    {
        var fassung = schwert ? SchwertFassung : LaternenFassung;
        var i = Array.IndexOf(fassung, null);
        if (i < 0 || _steine[(int)s] == 0) { return false; }
        _steine[(int)s]--;
        fassung[i] = s;
        return true;
    }

    /// <summary>Stein zurueck in den Zaehler: nur am Wachfeuer.</summary>
    public bool Herausnehmen(bool schwert, int platz, bool amFeuer)
    {
        var fassung = schwert ? SchwertFassung : LaternenFassung;
        if (!amFeuer || fassung[platz] is not { } s) { return false; }
        fassung[platz] = null;
        _steine[(int)s]++;
        return true;
    }

    // ---------- Wachfeuer ----------

    /// <summary>Was die naechste Stufe kostet: 40 Asche fuer Stufe 1, dann je Stufe 40 mehr, in der Gruft je 60 und im Glutschlund je 90.</summary>
    public static int Preis(int stufe) => (40 * Math.Min(stufe + 1, 10)) + (60 * Math.Clamp(stufe - 9, 0, 5)) + (90 * Math.Max(stufe - 14, 0));

    public bool Staerken(WachtStaerkung.Art was, bool amFeuer)
    {
        var stufe = Staerkung.Stufe(was);
        if (!amFeuer || stufe >= HoechsteStaerkung || Asche < Preis(stufe)) { return false; }
        Asche -= Preis(stufe);
        Staerkung = Staerkung.Mehr(was);
        return true;
    }

    /// <summary>Der groesste Stein, der im Abschnitt entsteht: im Kloster ein grosser, ab der Gruft ein strahlender.</summary>
    public WachtStein GroessterStein => Abschnitt == 0 ? WachtStein.Gross : WachtStein.Strahlend;

    /// <summary>Drei gleiche Steine werden ein groesserer (nur am Wachfeuer, bis <see cref="GroessterStein"/>).</summary>
    public bool Verschmelzen(WachtStein s, bool amFeuer)
    {
        if (!amFeuer || s >= GroessterStein || _steine[(int)s] < ZumVerschmelzen) { return false; }
        _steine[(int)s] -= ZumVerschmelzen;
        _steine[(int)s + 1]++;
        return true;
    }
}

/// <summary>Stufen vom Wachfeuer; bleiben ueber den Tod hinaus (gespeichert in <c>staerke.json</c>).</summary>
public sealed record WachtStaerkung(int Klinge, int Leben, int Laterne)
{
    public enum Art { Klinge, Leben, Laterne }

    public int Stufe(Art a) => a switch { Art.Klinge => Klinge, Art.Leben => Leben, _ => Laterne };

    public WachtStaerkung Mehr(Art a) => a switch { Art.Klinge => this with { Klinge = Klinge + 1 }, Art.Leben => this with { Leben = Leben + 1 }, _ => this with { Laterne = Laterne + 1 } };

    public WachtStaerkung Hoechste(WachtStaerkung b) => new(Math.Max(Klinge, b.Klinge), Math.Max(Leben, b.Leben), Math.Max(Laterne, b.Laterne));

    public string Schreiben() => System.Text.Json.JsonSerializer.Serialize(new[] { Klinge, Leben, Laterne });

    /// <summary>Kaputte oder fehlende Datei = keine Staerkung, nie mehr als die hoechste Stufe.</summary>
    public static WachtStaerkung Lesen(string? json)
    {
        try
        {
            if (json is { Length: > 0 } && System.Text.Json.JsonSerializer.Deserialize<int[]>(json) is [var k, var l, var t])
            {
                static int B(int x) => Math.Clamp(x, 0, WachtBesitz.Staerkungen[^1]);
                return new(B(k), B(l), B(t));
            }
        }
        catch (System.Text.Json.JsonException) { }
        return new(0, 0, 0);
    }
}

/// <summary>
/// Beute mit eigenem Zufall (gleiche Startzahl = gleiche Beute): Aschlinge geben Asche und selten einen kleinen Stein, Truhen Asche, einen Stein und
/// meist ein Fundstueck, der Boss viel Asche, einen grossen Stein und ein starkes Stueck. Tiefer im Dungeon (Stufe 1 bis 30) wird alles besser.
/// </summary>
public static class WachtBeute
{
    public readonly record struct Teil(int Asche, WachtStein? Stein, WachtFund? Fund);

    public static Teil Aschling(WachtZufall z, int stufe, bool fresser) =>
        new((fresser ? 6 : 3) + (stufe / 3), z.Chance(fresser ? 0.25 : 0.08) ? WachtStein.Klein : null, null);

    public static Teil Truhe(WachtZufall z, int stufe)
    {
        var w = z.Bruch() + (stufe * 0.012);
        var stein = w > 0.95 ? WachtStein.Gross : w > 0.65 ? WachtStein.Mittel : WachtStein.Klein;
        return new(z.Zahl(10, 25) + stufe, stein, z.Chance(0.75) ? Fund(z, stufe) : null);
    }

    public static Teil Boss(WachtZufall z, int stufe) => new(60 + (stufe * 4), WachtPlan.AbschnittAus(stufe) == 0 ? WachtStein.Gross : WachtStein.Strahlend, Fund(z, stufe + 1));

    public static WachtFund Fund(WachtZufall z, int stufe)
    {
        var platz = (WachtPlatz)z.Zahl(0, 6);
        // je Abschnitt ein neuer Rang, darin langsam ansteigend: ein Stueck aus der Gruft ist immer besser als das beste aus dem Kloster. Der Boss gibt schon eins von weiter unten
        var abschnitt = WachtPlan.AbschnittAus(stufe);
        var tief = Math.Clamp(stufe - (abschnitt * 10) - 1, 0, 9);
        var asche = 8 + (stufe * 2);
        if (platz <= WachtPlatz.Beine)
        {
            var g = (WachtGewicht)z.Zahl(1, 3);
            return new(platz, ((int)g) + (abschnitt * 3) + (tief / 5), asche, g, null, abschnitt);
        }
        return new(platz, platz switch { WachtPlatz.Waffe => new[] { 2, 8, 20 }[abschnitt] + (tief / 3 * (abschnitt + 1)), WachtPlatz.Laterne => new[] { 4, 16, 36 }[abschnitt] + (tief / 3 * 3 * (abschnitt + 1)),
            _ => new[] { 8, 40, 100 }[abschnitt] + (tief / 3 * 8 * (abschnitt + 1)) }, asche, null, null, abschnitt);
    }
}

/// <summary>Anteile eines Werts ueber dem Grundwert: getragener Fund, Steine in den Fassungen, Staerkung am Wachfeuer.</summary>
public readonly record struct WachtAnteile(int Fund, int Steine, int Feuer)
{
    public int Summe => Fund + Steine + Feuer;

    /// <summary>Die Teile fuer die Klammer im Wertefeld: Grund immer, sonst nur Teile mit Wert (Textschluessel, Wert).</summary>
    public IReadOnlyList<(string Schluessel, int Wert)> Teile(int grund)
    {
        var teile = new List<(string, int)> { ("teil_grund", grund) };
        if (Fund != 0) { teile.Add(("teil_fund", Fund)); }
        if (Steine != 0) { teile.Add(("teil_steine", Steine)); }
        if (Feuer != 0) { teile.Add(("teil_feuer", Feuer)); }
        return teile;
    }
}
