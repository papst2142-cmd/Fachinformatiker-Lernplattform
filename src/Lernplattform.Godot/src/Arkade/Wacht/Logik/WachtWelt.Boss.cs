using System.Numerics;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>Die drei Bosse (Konzept AR-7): je Abschnitt einer.</summary>
public enum WachtBossArt { Keiner, Gloeckner, Donnerfuerst, Engel }

/// <summary>Geht = laeuft zum Helden, Holt = steht und holt aus (die Warnung liegt am Boden), Fliegt = in der Luft (trifft nichts), Erschoepft = nach dem Sturzflug.</summary>
public enum WachtBossTun { Geht, Holt, Fliegt, Erschoepft }

/// <summary>
/// Form einer Warnung am Boden: Kreis (trifft alles darin), Welle (ein Ring, der waechst: trifft, wo er gerade ist), Linie (Blitzkette, Feder),
/// Scheibe (Feuerkreis: alles im Kreis ausser der Luecke).
/// </summary>
public enum WachtGefahrForm { Kreis, Welle, Linie, Scheibe }

/// <summary>
/// Ein Angriff eines Bosses, bevor und waehrend er trifft. Er steht <see cref="Warnung"/> Sekunden sichtbar am Boden, erst dann trifft er: wer
/// hinausgeht oder genau dann ausweicht, bleibt heil. So erkundet man einen Boss selbst, ohne Erklaerung (Nico 25.12. 08:43).
/// </summary>
public sealed class WachtGefahr
{
    public required int Nr { get; init; }

    /// <summary>Name des Angriffs wie in <c>wacht_zahlen.json</c> (glocke, welle, ruf, blitz, kette, sprung, federn, sturz, feuerkreis).</summary>
    public required string Angriff { get; init; }
    public required WachtGefahrForm Form { get; init; }
    public Vector2 Ort { get; set; }

    /// <summary>Linie: das andere Ende. Scheibe: Richtung zur Mitte der Luecke.</summary>
    public Vector2 Bis { get; init; }
    public float Radius { get; init; }

    /// <summary>Welle und Linie: wie breit. Scheibe: halber Winkel der Luecke in Grad.</summary>
    public float Breite { get; init; }
    public float Warnung { get; init; }
    public float Tempo { get; init; }
    public int Schaden { get; init; }
    public float Alter { get; internal set; }

    /// <summary>Folgt die Warnung noch dem Helden (Sturzflug), so viele Sekunden lang.</summary>
    public float Folgt { get; init; }
    internal bool Erledigt { get; set; }

    /// <summary>Die Warnung ist abgelaufen, der Angriff trifft jetzt oder hat getroffen.</summary>
    public bool Scharf => Alter >= Warnung;

    /// <summary>Wie weit die Welle schon ist (Meter von der Mitte).</summary>
    public float Ring => Form == WachtGefahrForm.Welle ? MathF.Max(0, Alter - Warnung) * Tempo : 0;

    /// <summary>Nach dem Treffen bleibt das Bild so lange stehen (Blitz, Aufschlag).</summary>
    public const float Nachleuchten = 0.35f;

    /// <summary>Liegt ein Punkt (Held mit Radius) im Bereich, den der Angriff jetzt trifft?</summary>
    public bool Trifft(Vector2 p, float radius)
    {
        var ab = p - Ort;
        switch (Form)
        {
            case WachtGefahrForm.Kreis: return ab.Length() <= Radius + (radius * 0.5f);
            case WachtGefahrForm.Welle: return MathF.Abs(ab.Length() - Ring) <= (Breite / 2) + radius;
            case WachtGefahrForm.Linie:
                var d = Bis - Ort;
                var t = d.LengthSquared() < 1e-6f ? 0 : Math.Clamp(Vector2.Dot(ab, d) / d.LengthSquared(), 0, 1);
                return Vector2.Distance(Ort + (d * t), p) <= (Breite / 2) + (radius * 0.5f);
            default:
                if (ab.Length() > Radius + (radius * 0.5f)) { return false; }
                if (ab.Length() < 0.01f) { return true; }
                return Winkel(ab, Bis) > Breite;
        }
    }

    /// <summary>Winkel zwischen zwei Richtungen in Grad (0 bis 180).</summary>
    public static float Winkel(Vector2 a, Vector2 b) => MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(a), Vector2.Normalize(b)), -1, 1)) * 180 / MathF.PI;
}

/// <summary>Die Bosse: jeder hat drei Angriffe, die er vorher am Boden zeigt (Konzept AR-7, Tabelle der Bosse).</summary>
public sealed partial class WachtWelt
{
    private readonly List<WachtGefahr> _gefahren = [];
    private int _gefahrNr = 1;

    /// <summary>Warnungen und laufende Angriffe der Bosse, fuer das Bild.</summary>
    public IReadOnlyList<WachtGefahr> Gefahren => _gefahren;

    /// <summary>Welcher Boss in welchem Abschnitt wartet: Stufe 1 bis 10 der Gloeckner, 11 bis 20 der Donnerfuerst, 21 bis 30 der gefallene Engel.</summary>
    public static WachtBossArt BossFuer(int stufe) => ((Math.Clamp(stufe, 1, 30) - 1) / 10) switch { 0 => WachtBossArt.Gloeckner, 1 => WachtBossArt.Donnerfuerst, _ => WachtBossArt.Engel };

    /// <summary>Schluessel eines Bosses in <c>wacht_zahlen.json</c>.</summary>
    public static string Schluessel(WachtBossArt art) => art switch { WachtBossArt.Gloeckner => "gloeckner", WachtBossArt.Donnerfuerst => "donnerfuerst", _ => "engel" };

    private WachtZahlen.BossWerte BossWerte(WachtBossArt art) => Z.Bosse[Schluessel(art)];

    private WachtZahlen.AngriffWerte Angriff(Aschling g, string name) => BossWerte(g.Art).Angriffe[name];

    /// <summary>Nur zum Pruefen: der Boss beginnt gleich mit diesem Angriff.</summary>
    public void Erzwingen(Aschling g, string angriff)
    {
        (g.Tun, g.BossTun, g.Bereit) = (AschlingTun.Kommt, WachtBossTun.Geht, 0);
        _erzwungen = angriff;
    }

    private string? _erzwungen;

    /// <summary>Nur fuer die Gegenprobe der Tests: die alte Regel (Landeplatz frei, der Weg dorthin nicht geprueft). Gilt nur im eigenen Ablauf.</summary>
    internal static readonly AsyncLocal<bool> AlteSprungRegelFuerTests = new();

    /// <summary>Nur zum Pruefen: den Helden an eine Stelle setzen (die Tests stellen so eine Lage her).</summary>
    internal void HeldNach(Vector2 p) => Ort = Raum.Herausschieben(p, Z.Held.Radius);

    /// <summary>Nur zum Pruefen: den Boss an die naechste Stelle setzen, an der seine ganze Gestalt Platz hat (die Proben stellen so eine Lage her).</summary>
    internal void BossNach(Aschling boss, Vector2 p) => boss.Ort = Raum.FreierPlatz(p, boss.Platz);

    /// <summary>Nur zum Pruefen: Leben voll, damit eine Bilderprobe alle Angriffe nacheinander zeigen kann.</summary>
    internal void HeldAuffuellen() => Leben = LebenVoll;

    private void BossSchritt(Aschling g, Vector2 hin, float weit)
    {
        var b = BossWerte(g.Art);
        switch (g.BossTun)
        {
            case WachtBossTun.Geht:
                if (!Lebt) { break; }
                if (hin.LengthSquared() > 1e-4f) { g.Blick = Drehen(g.Blick, hin, 5); }
                if (weit > g.Radius + Z.Held.Radius + 0.9f) { GegnerFolgt(g, b.Tempo); }
                g.Bereit -= Takt;
                if (g.Bereit <= 0) { Ausholen(g, weit); }
                break;
            case WachtBossTun.Holt:
                if (hin.LengthSquared() > 1e-4f) { g.Blick = Drehen(g.Blick, hin, 1.5f); }
                // er steht, bis der Angriff getroffen hat
                if (_gefahren.All(f => f.Erledigt || f.Nr != g.FlugGefahr)) { Weiter(g); }
                break;
            case WachtBossTun.Fliegt:
                var f2 = _gefahren.Find(f => f.Nr == g.FlugGefahr);
                if (f2 is null) { Landen(g, g.Ort); break; }
                var anteil = Math.Clamp(f2.Alter / f2.Warnung, 0, 1);
                // hoch hinauf und ueber dem Ziel herab; das Ziel ist die Warnung am Boden
                g.Hoehe = (g.Art == WachtBossArt.Engel ? 5.5f : 3f) * MathF.Sin(MathF.PI * MathF.Min(1, anteil * 1.05f));
                g.Ort = Vector2.Lerp(g.Abflug, f2.Ort, MathF.Min(1, anteil * anteil * 1.1f));
                break;
            case WachtBossTun.Erschoepft:
                if (g.Zeit >= Angriff(g, "sturz").Dauer) { Weiter(g); }
                break;
        }
    }

    private void Weiter(Aschling g)
    {
        var b = BossWerte(g.Art);
        (g.BossTun, g.Zeit, g.Hoehe) = (WachtBossTun.Geht, 0, 0);
        g.Bereit = b.Pause * (g.Leben * 2 < g.Voll ? b.Eile : 1);
    }

    /// <summary>Welcher Angriff als naechster kommt: eine feste Folge je Boss, dazu was zur Lage passt (nah, fern, wenig Leben).</summary>
    private string Waehlen(Aschling g, float weit)
    {
        var zug = g.Zug++;
        switch (g.Art)
        {
            case WachtBossArt.Gloeckner:
                // bei 70 und 35 Prozent Leben ruft er je einmal Aschlinge
                if (g.Gerufen < 2 && g.Leben < g.Voll * (g.Gerufen == 0 ? 0.7f : 0.35f)) { g.Gerufen++; return "ruf"; }
                return zug % 3 == 2 || weit > 3.5f ? "welle" : "glocke";
            case WachtBossArt.Donnerfuerst:
                return weit > 6.5f || zug % 3 == 2 ? "sprung" : "blitz";
            default:
                return (zug % 3) switch { 0 => "federn", 1 => "sturz", _ => "feuerkreis" };
        }
    }

    private void Ausholen(Aschling g, float weit)
    {
        var name = _erzwungen ?? Waehlen(g, weit);
        _erzwungen = null;
        var a = Angriff(g, name);
        var schaden = (int)MathF.Round(g.Schaden * a.Schaden);
        var richtung = weit > 0.05f ? Vector2.Normalize(Ort - g.Ort) : g.Blick;
        WachtGefahr Warnen(WachtGefahrForm form, Vector2 ort, Vector2 bis = default, float? radius = null, float breite = 0, float tempo = 0, float folgt = 0)
        {
            var f = new WachtGefahr { Nr = _gefahrNr++, Angriff = name, Form = form, Ort = ort, Bis = bis, Radius = radius ?? a.Radius, Breite = breite, Warnung = a.Warnung, Tempo = tempo, Schaden = schaden, Folgt = folgt };
            _gefahren.Add(f);
            return f;
        }
        Vector2 Drinnen(Vector2 p) => Raum.Herausschieben(p, Z.Held.Radius);
        WachtGefahr erste;
        switch (name)
        {
            case "glocke": erste = Warnen(WachtGefahrForm.Kreis, Drinnen(g.Ort + (richtung * a.Weite))); break;
            case "welle": erste = Warnen(WachtGefahrForm.Welle, g.Ort, breite: a.Breite, tempo: a.Tempo); break;
            case "ruf": erste = Warnen(WachtGefahrForm.Kreis, g.Ort); break;
            case "blitz":
                // einer genau auf den Helden, die anderen daneben; unter halbem Leben mehr
                var zahl = g.Leben * 2 < g.Voll ? a.Zahl + 2 : a.Zahl;
                erste = Warnen(WachtGefahrForm.Kreis, Drinnen(Ort));
                for (var i = 1; i < zahl; i++)
                {
                    var w = (_wuerfel.NextSingle() * MathF.Tau) + (i * 2.4f);
                    Warnen(WachtGefahrForm.Kreis, Drinnen(Ort + (new Vector2(MathF.Cos(w), MathF.Sin(w)) * (1.6f + (_wuerfel.NextSingle() * (a.Weite - 1.6f))))));
                }
                break;
            case "federn":
                // ein Faecher aus Federn auf den Helden zu, dazwischen Luecken, in die man treten kann
                var basis = MathF.Atan2(richtung.Y, richtung.X);
                erste = null!;
                for (var i = 0; i < a.Zahl; i++)
                {
                    var w = basis + ((i - ((a.Zahl - 1) / 2f)) * a.Weite * MathF.PI / 180);
                    var f = Warnen(WachtGefahrForm.Linie, g.Ort, g.Ort + (new Vector2(MathF.Cos(w), MathF.Sin(w)) * a.Radius), breite: a.Breite);
                    erste ??= f;
                }
                break;
            case "feuerkreis":
                // die sichere Luecke liegt nie dort, wo der Held schon steht: er muss hinlaufen
                var seite = _wuerfel.Next(2) == 0 ? -1 : 1;
                var dreh = seite * (100 + (_wuerfel.NextSingle() * 50)) * MathF.PI / 180;
                var luecke = Vector2.Transform(richtung, Matrix3x2.CreateRotation(dreh));
                erste = Warnen(WachtGefahrForm.Scheibe, g.Ort, luecke, breite: a.Breite);
                break;
            default:
                // sprung, sturz: in die Luft, die Warnung liegt dort, wo er landet: an einer Stelle, an der seine ganze Gestalt Platz hat. Er fliegt auf
                // gerader Linie dorthin, also muss auch der ganze Weg frei sein (ARK-56 Fund 2: der Donnerfuerst sprang mitten durch eine Saeule)
                var landung = AlteSprungRegelFuerTests.Value ? Raum.FreierPlatz(Ort, g.Platz) : Raum.FreierPlatzNurWenn(Ort, g.Platz, p => Raum.FreieLinie(g.Ort, p, g.Platz));
                if (landung is not { } ziel)
                {
                    // kein freier Weg: statt zu springen geht er weiter und versucht es beim naechsten Mal
                    Weiter(g);
                    return;
                }
                erste = Warnen(WachtGefahrForm.Kreis, ziel, folgt: name == "sturz" ? a.Weite : 0);
                (g.BossTun, g.Abflug, g.FlugGefahr, g.Zeit) = (WachtBossTun.Fliegt, g.Ort, erste.Nr, 0);
                Melden(WachtArt.BossHolt, erste.Ort, erste.Nr, g.Nr);
                return;
        }
        (g.BossTun, g.FlugGefahr, g.Zeit) = (WachtBossTun.Holt, erste.Nr, 0);
        // er wartet auf die letzte seiner Warnungen
        g.FlugGefahr = _gefahren[^1].Nr;
        Melden(WachtArt.BossHolt, erste.Ort, erste.Nr, g.Nr);
    }

    private void Landen(Aschling g, Vector2 wo)
    {
        (g.Ort, g.Hoehe, g.Zeit) = (Raum.FreierPlatz(wo, g.Platz), 0, 0);
        Melden(WachtArt.BossLandet, g.Ort, g.Nr);
        if (g.Art == WachtBossArt.Engel) { g.BossTun = WachtBossTun.Erschoepft; return; }
        // der Donnerfuerst schlaegt beim Landen auf: eine kurze Welle laeuft aus
        var a = Angriff(g, "sprung");
        _gefahren.Add(new WachtGefahr { Nr = _gefahrNr++, Angriff = "donnerschlag", Form = WachtGefahrForm.Welle, Ort = g.Ort, Radius = a.Weite, Breite = a.Breite, Warnung = 0, Tempo = a.Tempo, Schaden = (int)MathF.Round(g.Schaden * a.Schaden * 0.5f) });
        Weiter(g);
    }

    /// <summary>Warnungen altern; ist eine abgelaufen, trifft sie (einmal je Angriff), danach verschwindet sie.</summary>
    private void GefahrenSchritt()
    {
        var neu = new List<WachtGefahr>();
        // ToList: eine Landung legt mitten im Takt den Donnerschlag dazu
        foreach (var f in _gefahren.ToList())
        {
            var vorher = f.Alter;
            f.Alter += Takt;
            // der Schatten des Sturzflugs folgt dem Helden noch eine Weile, dann bleibt er stehen
            if (f.Folgt > 0 && f.Alter < f.Folgt && Lebt && _gegner.Find(g => g.Boss && g.FlugGefahr == f.Nr) is { } stuerzt)
            {
                // auch zwischen zwei freien Stellen kann eine Saeule stehen: der Schatten bleibt immer dort, wo der Engel Platz hat
                // und nur dorthin, wohin er auf gerader Linie vom Abflug aus kommt, ohne eine Saeule zu beruehren (ARK-56 Fund 2)
                var wunsch = Vector2.Lerp(f.Ort, Ort, 1 - MathF.Exp(-6 * Takt));
                f.Ort = AlteSprungRegelFuerTests.Value ? Raum.FreierPlatz(wunsch, stuerzt.Platz)
                    : Raum.FreierPlatzNurWenn(wunsch, stuerzt.Platz, p => Raum.FreieLinie(stuerzt.Abflug, p, stuerzt.Platz)) ?? f.Ort;
            }
            if (f.Form == WachtGefahrForm.Welle)
            {
                if (f.Alter < f.Warnung) { continue; }
                if (vorher < f.Warnung) { Melden(WachtArt.BossSchlag, f.Ort, f.Nr); }
                if (!f.Erledigt && Lebt && f.Trifft(Ort, Z.Held.Radius)) { f.Erledigt = true; HeldVerletzen(f.Schaden, 0); }
                if (f.Ring > f.Radius) { f.Erledigt = true; }
                continue;
            }
            if (vorher >= f.Warnung) { continue; }
            if (f.Alter < f.Warnung) { continue; }
            f.Erledigt = true;
            Melden(WachtArt.BossSchlag, f.Ort, f.Nr);
            if (f.Schaden > 0 && Lebt && f.Trifft(Ort, Z.Held.Radius)) { HeldVerletzen(f.Schaden, 0); }
            if (f.Angriff == "ruf" && _gegner.Find(g => g.Boss) is { } boss) { Rufen(boss); }
            if (f.Angriff == "blitz") { neu.AddRange(Kette(f)); }
            if (_gegner.Find(g => g.Boss && g.BossTun == WachtBossTun.Fliegt && g.FlugGefahr == f.Nr) is { } flieger) { Landen(flieger, f.Ort); }
        }
        _gefahren.AddRange(neu);
        _gefahren.RemoveAll(f => f.Erledigt && (f.Form == WachtGefahrForm.Welle ? f.Ring > f.Radius : f.Alter > f.Warnung + WachtGefahr.Nachleuchten));
    }

    /// <summary>Blitzkette: hat ein Blitz eingeschlagen, springt er zu den anderen Einschlaegen in der Naehe; dazwischen steht man im Strom.</summary>
    private IEnumerable<WachtGefahr> Kette(WachtGefahr blitz)
    {
        if (_gegner.Find(g => g.Art == WachtBossArt.Donnerfuerst) is not { } boss) { yield break; }
        var a = Angriff(boss, "kette");
        // nur zu den Blitzen derselben Reihe, die nach ihm einschlagen, damit jede Verbindung einmal entsteht
        foreach (var anderer in _gefahren.Where(f => f.Angriff == "blitz" && f.Nr > blitz.Nr && f.Alter >= f.Warnung - Takt && !f.Erledigt && Vector2.Distance(f.Ort, blitz.Ort) <= a.Radius))
        {
            yield return new WachtGefahr { Nr = _gefahrNr++, Angriff = "kette", Form = WachtGefahrForm.Linie, Ort = blitz.Ort, Bis = anderer.Ort, Radius = Vector2.Distance(blitz.Ort, anderer.Ort), Breite = a.Breite, Warnung = a.Warnung, Schaden = (int)MathF.Round(boss.Schaden * a.Schaden) };
        }
    }

    /// <summary>
    /// Der Gloeckner ruft Aschlinge: sie erscheinen im Kreis um ihn, jeder an einer freien Stelle ausserhalb seiner Gestalt und nicht ineinander
    /// (ARK-46 Fund 3: sie standen sonst in seinem Koerper).
    /// </summary>
    private void Rufen(Aschling boss)
    {
        var a = Angriff(boss, "ruf");
        var r = Z.Aschling.Radius;
        var neu = new List<Vector2>();
        bool Weg(Vector2 p) => Vector2.Distance(p, boss.Ort) >= boss.Platz + r + 0.3f && neu.All(n => Vector2.Distance(n, p) >= (2 * r) + 0.25f)
            && _gegner.All(g => g.Nr == boss.Nr || Vector2.Distance(g.Ort, p) >= g.Platz + r + 0.25f);
        for (var i = 0; i < a.Zahl; i++)
        {
            var w = (i * MathF.Tau / a.Zahl) + 0.4f;
            var p = Raum.FreierPlatz(boss.Ort + (new Vector2(MathF.Cos(w), MathF.Sin(w)) * MathF.Max(a.Radius, boss.Platz + r + 0.4f)), r, Weg);
            neu.Add(p);
            Neu(p, 998, AschlingTun.Kommt);
        }
        Melden(WachtArt.BossRuf, boss.Ort, boss.Nr, a.Zahl);
    }
}
