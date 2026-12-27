namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>Glutstein: nur als Zaehler, nie in einem Fach (Nico 25.12. 07:56, ARK-16).</summary>
public enum WachtStein { Klein, Mittel, Gross }

/// <summary>Wo ein Fund getragen wird: vier Plaetze der Ruestung, dazu Waffe, Laterne und Ring (Plan AR-9).</summary>
public enum WachtPlatz { Kopf, Brust, Haende, Beine, Waffe, Laterne, Ring }

/// <summary>Gewicht eines Ruestungsteils (Nico 25.12.: leicht schneller, mittel normal, schwer langsamer, dafuer mehr Schutz).</summary>
public enum WachtGewicht { Leicht = 1, Mittel = 2, Schwer = 3 }

/// <summary>
/// Ein Fundstueck aus Truhe oder Boss. <c>Staerke</c>: Waffe = mehr Schaden, Laterne = mehr Heilung, Ring = mehr Leben, Ruestung = Schutz.
/// <c>Asche</c>: was es beim Zerfallen gibt. <c>Gewicht</c> nur bei Ruestung. <c>Waffe</c>: Waffenart aus <c>wacht_zahlen.json</c> (leer = Schwert).
/// </summary>
public sealed record WachtFund(WachtPlatz Platz, int Staerke, int Asche, WachtGewicht? Gewicht = null, string? Waffe = null)
{
    public bool Ruestung => Platz <= WachtPlatz.Beine;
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
    public const int Faecher = 8, Fassungen = 2, HoechsteStaerkung = 10;

    /// <summary>Was ein Stein in der Fassung bringt: im Schwert Schaden, in der Laterne Heilung.</summary>
    public static int SchwertStein(WachtStein s) => s switch { WachtStein.Klein => 2, WachtStein.Mittel => 4, _ => 7 };

    public static int LaternenStein(WachtStein s) => s switch { WachtStein.Klein => 5, WachtStein.Mittel => 10, _ => 16 };

    /// <summary>Je Stufe am Wachfeuer: Klinge +2 Schaden, Leben +10, Laterne +5 Heilung.</summary>
    public const int KlingeJeStufe = 2, LebenJeStufe = 10, LaterneJeStufe = 5;

    /// <summary>Drei gleiche Steine werden am Wachfeuer ein groesserer.</summary>
    public const int ZumVerschmelzen = 3;

    private readonly WachtFund?[] _faecher = new WachtFund?[Faecher];
    private readonly int[] _steine = new int[3];
    private readonly Dictionary<WachtPlatz, WachtFund> _getragen = [];

    public WachtStein?[] SchwertFassung { get; } = new WachtStein?[Fassungen];
    public WachtStein?[] LaternenFassung { get; } = new WachtStein?[Fassungen];

    public IReadOnlyList<WachtFund?> Fach => _faecher;
    public IReadOnlyDictionary<WachtPlatz, WachtFund> Getragen => _getragen;

    public int Asche { get; private set; }

    public int Steine(WachtStein s) => _steine[(int)s];

    /// <summary>Staerkungen vom Wachfeuer (0 bis <see cref="HoechsteStaerkung"/>).</summary>
    public WachtStaerkung Staerkung { get; private set; } = new(0, 0, 0);

    public WachtBesitz(WachtStaerkung? staerkung = null)
    {
        if (staerkung is { } s) { Staerkung = s; }
    }

    // ---------- was die Werte im Kampf aendert ----------

    public int MehrSchaden => SchadenAnteile.Summe;

    public int MehrHeilung => HeilungAnteile.Summe;

    public int MehrLeben => LebenAnteile.Summe;

    /// <summary>Woraus sich der Mehrschaden zusammensetzt (eine Rechnung fuer Leiste und Wertefeld, Weisung ARK-36 Fund 1).</summary>
    public WachtAnteile SchadenAnteile => new(FundWert(WachtPlatz.Waffe), SchwertFassung.Sum(s => s is { } x ? SchwertStein(x) : 0), Staerkung.Klinge * KlingeJeStufe);

    public WachtAnteile HeilungAnteile => new(FundWert(WachtPlatz.Laterne), LaternenFassung.Sum(s => s is { } x ? LaternenStein(x) : 0), Staerkung.Laterne * LaterneJeStufe);

    public WachtAnteile LebenAnteile => new(FundWert(WachtPlatz.Ring), 0, Staerkung.Leben * LebenJeStufe);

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

    /// <summary>Schutz = Summe der Ruestungsteile; jeder Punkt nimmt 4 % vom Schaden, hoechstens 60 %.</summary>
    public int Schutz => Getragen.Values.Where(f => f.Ruestung).Sum(f => f.Staerke);

    public int Abwehren(int schaden) => schaden <= 0 ? 0 : Math.Max(1, (int)MathF.Ceiling(schaden * (1 - MathF.Min(0.6f, Schutz * 0.04f))));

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

    /// <summary>Was die naechste Stufe kostet: 40 Asche fuer Stufe 1, dann je Stufe 40 mehr.</summary>
    public static int Preis(int stufe) => 40 * (stufe + 1);

    public bool Staerken(WachtStaerkung.Art was, bool amFeuer)
    {
        var stufe = Staerkung.Stufe(was);
        if (!amFeuer || stufe >= HoechsteStaerkung || Asche < Preis(stufe)) { return false; }
        Asche -= Preis(stufe);
        Staerkung = Staerkung.Mehr(was);
        return true;
    }

    /// <summary>Drei gleiche Steine werden ein groesserer (nur am Wachfeuer; grosse bleiben gross).</summary>
    public bool Verschmelzen(WachtStein s, bool amFeuer)
    {
        if (!amFeuer || s == WachtStein.Gross || _steine[(int)s] < ZumVerschmelzen) { return false; }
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

    public string Schreiben() => System.Text.Json.JsonSerializer.Serialize(new[] { Klinge, Leben, Laterne });

    /// <summary>Kaputte oder fehlende Datei = keine Staerkung, nie mehr als die hoechste Stufe.</summary>
    public static WachtStaerkung Lesen(string? json)
    {
        try
        {
            if (json is { Length: > 0 } && System.Text.Json.JsonSerializer.Deserialize<int[]>(json) is [var k, var l, var t])
            {
                static int B(int x) => Math.Clamp(x, 0, WachtBesitz.HoechsteStaerkung);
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

    public static Teil Boss(WachtZufall z, int stufe) => new(60 + (stufe * 4), WachtStein.Gross, Fund(z, stufe + 5));

    public static WachtFund Fund(WachtZufall z, int stufe)
    {
        var platz = (WachtPlatz)z.Zahl(0, 6);
        var rang = 1 + (stufe / 6);
        var asche = 8 + (stufe * 2);
        if (platz <= WachtPlatz.Beine)
        {
            var g = (WachtGewicht)z.Zahl(1, 3);
            return new(platz, ((int)g) + (stufe / 10), asche, g);
        }
        return new(platz, platz switch { WachtPlatz.Waffe => 2 * rang, WachtPlatz.Laterne => 4 * rang, _ => 8 * rang }, asche);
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
