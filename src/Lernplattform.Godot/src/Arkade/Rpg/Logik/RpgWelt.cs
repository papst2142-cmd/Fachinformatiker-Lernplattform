using System.Numerics;

namespace Lernplattform.GodotTeil.Arkade.Rpg;

public enum WesenArt { Held, Krieger, Aschling, Seelenfresser }

public enum WesenTun { Steht, Geht, HoltAus, Erholt, Frisst, Weicht, Erscheint, Tot }

public enum RundenStand { Laeuft, Gewonnen, Verloren }

/// <summary>Alles, was der Spieler in einem Takt will. Die Anzeige fuellt es aus Touch, Maus oder Controller; die Regeln kennen den Unterschied nicht.</summary>
/// <param name="Gehen">Richtung und Staerke, hoechstens Laenge 1.</param>
/// <param name="Zielen">Freie Zielrichtung oder null = in Blickrichtung.</param>
/// <param name="AutoZiel">Kleines Auto-Aim (nur Touch, Konzept Abschnitt 5).</param>
public readonly record struct RpgEingabe(Vector2 Gehen, Vector2? Zielen, bool Angriff, bool Ausweichen, bool Kraft1, bool Laterne, bool AutoZiel);

public sealed class Wesen
{
    public required int Nr { get; init; }
    public required WesenArt Art { get; init; }
    public required float LebenVoll { get; init; }
    public required float Radius { get; init; }
    public Vector2 Ort;
    public Vector2 Blick = new(0, 1);
    public Vector2 Lauf;
    public float Leben;
    public WesenTun Tun;

    /// <summary>Sekunden im jetzigen Tun und bis zum naechsten Schlag.</summary>
    public float Zeit, Pause;

    /// <summary>Wen dieses Wesen gerade angreift (Nr) bzw. welche Seele es frisst.</summary>
    public int Ziel = -1;

    /// <summary>Seelenfresser auf dem Weg zu einer Seele: wo er zuletzt vorankam, wie lange er schon feststeckt und bis wann er Seelen liegen laesst.</summary>
    public Vector2 Wegmarke;
    public float Steckt, OhneSeeleBis;

    public bool Lebt => Tun != WesenTun.Tot;
    public bool IstGegner => Art is WesenArt.Aschling or WesenArt.Seelenfresser;
}

public sealed class Seele
{
    public required int Nr { get; init; }
    public Vector2 Ort;
    public float Alter;
}

public sealed class Funke
{
    public required int Nr { get; init; }
    public Vector2 Ort;
    public required Vector2 Tempo { get; init; }
    public float Weg;
}

public enum EreignisArt { Funke, Treffer, HeldGetroffen, Zerfallen, SeeleLiegt, SeeleGenommen, SeeleGefressen, KriegerGerufen, Geheilt, ZuWenigSeelen, GrenzeErreicht, KeinPlatz, Ausgewichen, Welle, Gewonnen, Verloren, FunkeWeg }

public readonly record struct Ereignis(EreignisArt Art, Vector2 Ort, int Nr = -1, float Wert = 0f, WesenArt Wer = WesenArt.Held);

/// <summary>Wege um Hindernisse. Im Spiel rechnet sie Godot (AStarGrid2D, Konzept Abschnitt 8), in den Tests ohne Godot eine kleine eigene Fassung.</summary>
public interface IRpgWege
{
    /// <summary>Naechster Zwischenpunkt auf dem Weg von <paramref name="von"/> nach <paramref name="nach"/>.</summary>
    Vector2 Naechster(Vector2 von, Vector2 nach);
}

/// <summary>
/// Die Regeln der „Laternenwacht“ ohne Grafik: fester Takt, eigener Zufall mit Startzahl. Gleiche Eingaben ergeben immer dasselbe, egal ob
/// 3D oder Pixel-Optik gezeichnet wird. Erster Abschnitt (Konzept Schritt 3): Totenbeschwoerer mit Funken, Skelettkriegern und Laterne.
/// </summary>
public sealed class RpgWelt
{
    public const float Takt = 1f / 60f;

    /// <summary>So viele Daemonen duerfen hoechstens zugleich im Raum sein (Messziel des Konzepts: 14).</summary>
    public const int HoechstensGegner = 14;

    private readonly IRpgWege _wege;
    private readonly Random _zufall;
    private readonly List<WesenArt> _kommen = [];
    private readonly List<Ereignis> _ereignisse = [];
    private int _nr;
    private float _pause;
    private float _bisNaechster;
    private float _schutz, _ausweichPause, _funkenPause;
    private Vector2 _ausweichRichtung;

    public RpgZahlen Z { get; }
    public RpgRaum Raum { get; }
    public Wesen Held { get; }
    public List<Wesen> Alle { get; } = [];
    public List<Seele> Seelen { get; } = [];
    public List<Funke> Funken { get; } = [];
    public int Vorrat { get; private set; }
    public int Punkte { get; private set; }

    /// <summary>Laufende Welle ab 1 (0 = noch keine).</summary>
    public int WelleNr { get; private set; }
    public RundenStand Stand { get; private set; }
    public float Zeit { get; private set; }
    public int Gefressen { get; private set; }
    public int Krieger => Alle.Count(w => w.Art == WesenArt.Krieger && w.Lebt);
    public int Gegner => Alle.Count(w => w.IstGegner && w.Lebt);
    public bool HeldGeschuetzt => _schutz > 0 || Held.Tun == WesenTun.Weicht;

    /// <summary>Was im letzten Takt geschah (fuer Bild, Ton und Hinweise).</summary>
    public IReadOnlyList<Ereignis> Ereignisse => _ereignisse;

    public RpgWelt(RpgZahlen zahlen, RpgRaum raum, IRpgWege wege, int startzahl)
    {
        (Z, Raum, _wege, _zufall) = (zahlen, raum, wege, new Random(startzahl));
        Held = Neu(WesenArt.Held, raum.HeldStart, zahlen.Held.Leben, zahlen.Held.Radius);
        Vorrat = zahlen.Held.SeelenStart;
        _pause = raum.WellenPause;
    }

    private Wesen Neu(WesenArt art, Vector2 ort, float leben, float radius)
    {
        var w = new Wesen { Nr = _nr++, Art = art, Ort = ort, LebenVoll = leben, Leben = leben, Radius = radius };
        Alle.Add(w);
        return w;
    }

    private void Melden(EreignisArt art, Vector2 ort, int nr = -1, float wert = 0f, WesenArt wer = WesenArt.Held) => _ereignisse.Add(new(art, ort, nr, wert, wer));

    public void Schritt(in RpgEingabe e)
    {
        _ereignisse.Clear();
        if (Stand == RundenStand.Verloren) { Nachlauf(); }
        if (Stand != RundenStand.Laeuft) { return; }
        Zeit += Takt;
        Alle.RemoveAll(w => !w.Lebt);
        HeldSchritt(e);
        foreach (var w in Alle.ToArray())
        {
            if (!w.Lebt) { continue; }
            if (w.Art == WesenArt.Krieger) { KriegerSchritt(w); }
            else if (w.IstGegner) { GegnerSchritt(w); }
        }
        FunkenSchritt();
        Abstand();
        SeelenSchritt();
        Wellen();
        if (!Held.Lebt)
        {
            Stand = RundenStand.Verloren;
            Melden(EreignisArt.Verloren, Held.Ort);
        }
    }

    // ---------- Held ----------

    private void HeldSchritt(in RpgEingabe e)
    {
        var h = Held;
        h.Zeit += Takt;
        _schutz = MathF.Max(0, _schutz - Takt);
        _ausweichPause = MathF.Max(0, _ausweichPause - Takt);
        _funkenPause = MathF.Max(0, _funkenPause - Takt);
        var gehen = e.Gehen.LengthSquared() > 1 ? Vector2.Normalize(e.Gehen) : e.Gehen;

        if (h.Tun == WesenTun.Weicht)
        {
            Bewegen(h, _ausweichRichtung * (Z.Held.AusweichWeg / Z.Held.AusweichDauer));
            if (h.Zeit >= Z.Held.AusweichDauer) { Tun(h, WesenTun.Steht); }
            return;
        }
        if (e.Ausweichen && _ausweichPause <= 0)
        {
            _ausweichRichtung = gehen.LengthSquared() > 0.01f ? Vector2.Normalize(gehen) : h.Blick;
            _ausweichPause = Z.Held.AusweichPause;
            h.Blick = _ausweichRichtung;
            Tun(h, WesenTun.Weicht);
            Melden(EreignisArt.Ausgewichen, h.Ort);
            return;
        }

        Bewegen(h, gehen * Z.Held.Tempo);
        Tun(h, gehen.LengthSquared() > 0.01f ? WesenTun.Geht : WesenTun.Steht);
        if (e.Zielen is { } z && z.LengthSquared() > 0.01f) { h.Blick = Vector2.Normalize(z); }
        else if (gehen.LengthSquared() > 0.01f) { h.Blick = Vector2.Normalize(gehen); }

        if (e.Angriff && _funkenPause <= 0)
        {
            if (e.AutoZiel && AutoZiel() is { } gegner) { h.Blick = Vector2.Normalize(gegner.Ort - h.Ort); }
            _funkenPause = Z.Funken.Alle;
            var f = new Funke { Nr = _nr++, Ort = h.Ort + (h.Blick * 0.5f), Tempo = h.Blick * Z.Funken.Tempo };
            Funken.Add(f);
            Melden(EreignisArt.Funke, f.Ort, f.Nr);
        }
        if (e.Kraft1) { KriegerRufen(); }
        if (e.Laterne) { Heilen(); }
    }

    /// <summary>Naechster sichtbarer Gegner, der ungefaehr in Blickrichtung steht.</summary>
    public Wesen? AutoZiel()
    {
        var cos = MathF.Cos(Z.Funken.AutoWinkel * MathF.PI / 180f);
        return Alle.Where(w => w.IstGegner && w.Lebt && w.Tun != WesenTun.Erscheint)
            .Select(w => (W: w, Weg: w.Ort - Held.Ort))
            .Where(p => p.Weg.Length() <= Z.Funken.Reichweite && p.Weg.LengthSquared() > 1e-4f && Vector2.Dot(Vector2.Normalize(p.Weg), Held.Blick) >= cos && Raum.Sicht(Held.Ort, p.W.Ort))
            .OrderBy(p => p.Weg.LengthSquared()).ThenBy(p => p.W.Nr).Select(p => p.W).FirstOrDefault();
    }

    private void KriegerRufen()
    {
        if (Krieger >= Z.Krieger.Hoechstens) { Melden(EreignisArt.GrenzeErreicht, Held.Ort); return; }
        if (Vorrat < Z.Krieger.Seelen) { Melden(EreignisArt.ZuWenigSeelen, Held.Ort, -1, Z.Krieger.Seelen); return; }
        // vor dem Helden, sonst der naechste freie Platz rundherum, im Gedraenge auch etwas weiter weg
        Vector2 Platz(int i, float weit) => Held.Ort + (Vector2.Transform(Held.Blick, Matrix3x2.CreateRotation((i + 1) / 2 * (i % 2 == 0 ? 1 : -1) * MathF.PI / 6f)) * weit);
        // Sicht nur auf die Mitte, dann von der Wand weg: sonst faende ein Held, der an einer Wand steht, nirgends Platz
        var plaetze = (from weit in new[] { 1.4f, 1.1f, 1.7f, 2f, 2.7f, 3.5f, 4.5f } from i in Enumerable.Range(0, 12) select Platz(i, weit))
            .Where(p => Raum.Sicht(Held.Ort, p)).Select(p => Raum.Schieben(p, Z.Krieger.Radius));
        if (plaetze.Cast<Vector2?>().FirstOrDefault(p => PlatzFrei(p!.Value, Z.Krieger.Platz)) is not { } platz) { Melden(EreignisArt.KeinPlatz, Held.Ort); return; }
        Vorrat -= Z.Krieger.Seelen;
        var k = Neu(WesenArt.Krieger, platz, Z.Krieger.Leben, Z.Krieger.Radius);
        k.Blick = Held.Blick;
        Tun(k, WesenTun.Erscheint);
        Melden(EreignisArt.KriegerGerufen, k.Ort, k.Nr);
    }

    private void Heilen()
    {
        // Bei vollem Leben kostet die Laterne nichts und tut nichts
        if (Held.Leben >= Held.LebenVoll) { return; }
        if (!Bezahlen(Z.Laterne.Seelen)) { return; }
        var vorher = Held.Leben;
        Held.Leben = MathF.Min(Held.LebenVoll, Held.Leben + Z.Laterne.Heilt);
        Melden(EreignisArt.Geheilt, Held.Ort, Held.Nr, Held.Leben - vorher);
    }

    private bool Bezahlen(int seelen)
    {
        if (Vorrat < seelen) { Melden(EreignisArt.ZuWenigSeelen, Held.Ort, -1, seelen); return false; }
        Vorrat -= seelen;
        return true;
    }

    // ---------- Krieger und Daemonen ----------

    private void KriegerSchritt(Wesen k)
    {
        k.Zeit += Takt;
        k.Pause = MathF.Max(0, k.Pause - Takt);
        if (k.Tun == WesenTun.Erscheint)
        {
            if (k.Zeit >= Z.Krieger.Aufstehen) { Tun(k, WesenTun.Steht); }
            return;
        }
        var ziel = Naechster(k, w => w.IstGegner && w.Tun != WesenTun.Erscheint);
        if (Schlagen(k, ziel, Z.Krieger.Schaden, Z.Krieger.SchlagAlle, Z.Krieger.SchlagVorlauf, Z.Krieger.SchlagWeite)) { return; }
        if (ziel is not null) { Zu(k, ziel.Ort, Z.Krieger.Tempo); }
        else if (Vector2.Distance(k.Ort, Held.Ort) > 2.2f) { Zu(k, Held.Ort, Z.Krieger.Tempo); }
        else { Stehen(k); }
    }

    private void GegnerSchritt(Wesen g)
    {
        var z = g.Art == WesenArt.Aschling ? Z.Aschling : Z.Seelenfresser;
        g.Zeit += Takt;
        g.Pause = MathF.Max(0, g.Pause - Takt);
        if (g.Tun == WesenTun.Erscheint)
        {
            if (g.Zeit >= ErscheinenDauer) { Tun(g, WesenTun.Steht); }
            return;
        }
        if (z.Fressen > 0 && Zeit >= g.OhneSeeleBis && g.Tun is not (WesenTun.HoltAus or WesenTun.Erholt) && Fressen(g, z)) { return; }
        var ziel = Naechster(g, w => !w.IstGegner && w.Tun != WesenTun.Erscheint);
        if (Schlagen(g, ziel, z.Schaden, z.SchlagAlle, z.SchlagVorlauf, z.SchlagWeite)) { return; }
        if (ziel is not null) { Zu(g, ziel.Ort, z.Tempo); } else { Stehen(g); }
    }

    /// <summary>So lange kriecht ein Daemon aus dem Riss, bevor er handelt und getroffen werden kann.</summary>
    public const float ErscheinenDauer = 0.8f;

    private bool Fressen(Wesen g, GegnerZahlen z)
    {
        var s = g.Tun == WesenTun.Frisst ? Seelen.Find(x => x.Nr == g.Ziel) : null;
        // eine Seele, an der schon ein anderer frisst, ist vergeben
        s ??= Seelen.Where(x => !Alle.Any(a => a != g && a.Lebt && a.Tun == WesenTun.Frisst && a.Ziel == x.Nr)).OrderBy(x => Vector2.DistanceSquared(x.Ort, g.Ort)).ThenBy(x => x.Nr).FirstOrDefault();
        if (s is null)
        {
            if (g.Tun == WesenTun.Frisst) { Tun(g, WesenTun.Steht); }
            return false;
        }
        // steht jemand auf der Seele, greift er an ihm vorbei: sonst warteten beide aufeinander
        var steht = Alle.Find(a => a != g && a.Lebt && Vector2.Distance(a.Ort, s.Ort) < Platz(a));
        // wer schon frisst, bleibt dabei
        if ((g.Tun != WesenTun.Frisst || g.Ziel != s.Nr) && Vector2.Distance(s.Ort, g.Ort) > (steht is null ? g.Radius + 0.35f : Platz(g) + Platz(steht) + 0.1f))
        {
            // im Gedraenge kein Durchkommen: dann erst einmal auf den Helden los
            if (Vector2.Distance(g.Ort, g.Wegmarke) > 0.4f) { (g.Wegmarke, g.Steckt) = (g.Ort, 0); }
            else if ((g.Steckt += Takt) > 1.2f) { (g.Steckt, g.OhneSeeleBis) = (0, Zeit + 3f); }
            Zu(g, s.Ort, z.Tempo);
            return true;
        }
        if (g.Tun != WesenTun.Frisst || g.Ziel != s.Nr) { Tun(g, WesenTun.Frisst); g.Zeit = 0; g.Ziel = s.Nr; }
        g.Lauf = Vector2.Zero;
        Blicken(g, s.Ort);
        if (g.Zeit >= z.Fressen)
        {
            Seelen.Remove(s);
            Gefressen++;
            Tun(g, WesenTun.Steht);
            Melden(EreignisArt.SeeleGefressen, s.Ort, s.Nr);
        }
        return true;
    }

    /// <summary>Ausholen, treffen, erholen. Wer beim Treffer nicht mehr in Reichweite steht, ist dem Schlag ausgewichen.</summary>
    private bool Schlagen(Wesen w, Wesen? ziel, float schaden, float alle, float vorlauf, float weite)
    {
        if (w.Tun == WesenTun.HoltAus)
        {
            w.Lauf = Vector2.Zero;
            var z = Alle.Find(x => x.Nr == w.Ziel);
            if (w.Zeit < vorlauf) { if (z is not null && w.Zeit < vorlauf * 0.5f) { Blicken(w, z.Ort); } return true; }
            if (z is { Lebt: true } && InReichweite(w, z, weite + 0.25f) && Vector2.Dot(w.Blick, Richtung(w.Ort, z.Ort, w.Blick)) > 0.3f) { Schaden(z, schaden, w); }
            w.Pause = MathF.Max(0, alle - vorlauf);
            Tun(w, WesenTun.Erholt);
            return true;
        }
        if (w.Tun == WesenTun.Erholt)
        {
            w.Lauf = Vector2.Zero;
            if (w.Zeit < 0.3f) { return true; }
            Tun(w, WesenTun.Steht);
        }
        if (ziel is null || !InReichweite(w, ziel, weite) || !Raum.Sicht(w.Ort, ziel.Ort)) { return false; }
        Blicken(w, ziel.Ort);
        w.Lauf = Vector2.Zero;
        if (w.Pause > 0) { Stehen(w); return true; }
        Tun(w, WesenTun.HoltAus);
        w.Ziel = ziel.Nr;
        return true;
    }

    private static bool InReichweite(Wesen a, Wesen b, float weite) => Vector2.Distance(a.Ort, b.Ort) <= a.Radius + b.Radius + weite;

    private Wesen? Naechster(Wesen von, Func<Wesen, bool> nimm) =>
        Alle.Where(w => w.Lebt && w != von && nimm(w)).OrderBy(w => Vector2.DistanceSquared(w.Ort, von.Ort)).ThenBy(w => w.Nr).FirstOrDefault();

    private void Schaden(Wesen w, float schaden, Wesen? von)
    {
        if (!w.Lebt || w.Tun == WesenTun.Erscheint) { return; }
        if (w == Held)
        {
            if (HeldGeschuetzt) { return; }
            _schutz = Z.Held.SchutzNachTreffer;
        }
        w.Leben = MathF.Max(0, w.Leben - schaden);
        Melden(w == Held ? EreignisArt.HeldGetroffen : EreignisArt.Treffer, w.Ort, w.Nr, schaden, w.Art);
        if (w.Leben > 0) { return; }
        Tun(w, WesenTun.Tot);
        w.Lauf = Vector2.Zero;
        Melden(EreignisArt.Zerfallen, w.Ort, w.Nr, 0, w.Art);
        if (w != Held) { _asche.Add((w, ZerfallDauer)); }
        if (!w.IstGegner) { return; }
        Punkte += w.Art == WesenArt.Aschling ? Z.Aschling.Punkte : Z.Seelenfresser.Punkte;
        var s = new Seele { Nr = _nr++, Ort = w.Ort };
        Seelen.Add(s);
        Melden(EreignisArt.SeeleLiegt, s.Ort, s.Nr);
    }

    // ---------- Bewegung ----------

    private static void Tun(Wesen w, WesenTun t)
    {
        if (w.Tun == t) { return; }
        w.Tun = t;
        w.Zeit = 0;
    }

    private static void Stehen(Wesen w) { w.Lauf = Vector2.Zero; Tun(w, WesenTun.Steht); }

    private static Vector2 Richtung(Vector2 von, Vector2 nach, Vector2 sonst) => Vector2.DistanceSquared(von, nach) < 1e-6f ? sonst : Vector2.Normalize(nach - von);

    /// <summary>Weich drehen (hoechstens 12 rad/s), damit niemand im Kampf springt.</summary>
    private static void Blicken(Wesen w, Vector2 nach)
    {
        var soll = Richtung(w.Ort, nach, w.Blick);
        var winkel = MathF.Atan2((w.Blick.X * soll.Y) - (w.Blick.Y * soll.X), Vector2.Dot(w.Blick, soll));
        w.Blick = Vector2.Normalize(Vector2.Transform(w.Blick, Matrix3x2.CreateRotation(Math.Clamp(winkel, -12f * Takt, 12f * Takt))));
    }

    private void Zu(Wesen w, Vector2 ziel, float tempo)
    {
        var punkt = Raum.Sicht(w.Ort, ziel, w.Radius) ? ziel : _wege.Naechster(w.Ort, ziel);
        Blicken(w, punkt);
        Bewegen(w, Richtung(w.Ort, punkt, w.Blick) * tempo);
        Tun(w, WesenTun.Geht);
    }

    private void Bewegen(Wesen w, Vector2 tempo)
    {
        var vorher = w.Ort;
        w.Ort = Raum.Schieben(w.Ort + (tempo * Takt), w.Radius);
        w.Lauf = (w.Ort - vorher) / Takt;
    }

    /// <summary>So lange zerfaellt jemand an Ort und Stelle; so lange tritt niemand hinein.</summary>
    public const float ZerfallDauer = 0.8f;

    private readonly List<(Wesen Wer, float Noch)> _asche = [];

    private float Platz(Wesen w) => w.Art switch { WesenArt.Held => Z.Held.Platz, WesenArt.Krieger => Z.Krieger.Platz, WesenArt.Aschling => Z.Aschling.Platz, _ => Z.Seelenfresser.Platz };

    /// <summary>Wer steht, waehrend andere ausweichen: zerfallende, auftauchende, fressende und der Held, wenn er rollt; eigene Krieger machen ihm immer Platz.
    /// Kommen sich zwei in einem engen Gang entgegen, hat der aeltere Vortritt: sonst stuenden beide dort fuer immer.</summary>
    private bool Fest(Wesen w, Wesen gegen) => !w.Lebt || w.Tun is WesenTun.Erscheint or WesenTun.Frisst || (w == Held && (w.Tun == WesenTun.Weicht || gegen.Art == WesenArt.Krieger))
        || (w != Held && gegen != Held && w.Tun == WesenTun.Geht && gegen.Tun == WesenTun.Geht && w.Nr < gegen.Nr);

    /// <summary>Niemand steht im anderen: beide weichen halb aus, danach wieder aus den Waenden. Mehrere Durchgaenge, weil im Gedraenge einer den naechsten schiebt.</summary>
    private void Abstand()
    {
        for (var i = _asche.Count - 1; i >= 0; i--)
        {
            _asche[i] = (_asche[i].Wer, _asche[i].Noch - Takt);
            if (_asche[i].Noch <= 0) { _asche.RemoveAt(i); }
        }
        Wesen[] alle = [.. Alle.Where(w => w.Lebt), .. _asche.Select(a => a.Wer)];
        const int Runden = 8;
        for (var runde = 0; runde < Runden; runde++)
        {
            var ruhig = true;
            for (var i = 0; i < alle.Length; i++)
            {
                for (var j = i + 1; j < alle.Length; j++)
                {
                    var (a, b) = (alle[i], alle[j]);
                    if (!a.Lebt && !b.Lebt) { continue; }
                    var weg = b.Ort - a.Ort;
                    var d = weg.Length();
                    var soll = Platz(a) + Platz(b);
                    if (d >= soll - 1e-4f) { continue; }
                    ruhig = false;
                    var r = d < 1e-4f ? new Vector2(1, 0) : weg / d;
                    // reicht das Ausweichen des einen an einer Wand nicht, weichen am Ende beide; Asche nie
                    var (fa, fb) = (Fest(a, b), Fest(b, a));
                    var anteil = !a.Lebt ? 0f : !b.Lebt ? 1f : fa == fb || runde >= Runden / 2 ? 0.5f : fa ? 0f : 1f;
                    a.Ort = Raum.Schieben(a.Ort - (r * ((soll - d) * anteil)), a.Radius);
                    b.Ort = Raum.Schieben(b.Ort + (r * ((soll - d) * (1f - anteil))), b.Radius);
                }
            }
            if (ruhig) { break; }
        }
    }

    /// <summary>Ist an dieser Stelle Platz fuer eine neue Figur?</summary>
    private bool PlatzFrei(Vector2 ort, float platz) => Alle.All(w => !w.Lebt || Vector2.Distance(w.Ort, ort) >= platz + Platz(w)) && _asche.All(a => Vector2.Distance(a.Wer.Ort, ort) >= platz + Platz(a.Wer));

    /// <summary>Der Held faellt nach hinten: wer dort steht, weicht zurueck. Sonst ruht die Welt.</summary>
    private void Nachlauf()
    {
        _nachlauf += Takt;
        var mitte = Held.Ort - (Held.Blick * 0.85f);
        var weit = 1.05f * MathF.Min(1f, _nachlauf / 0.55f);
        foreach (var w in Alle.Where(w => w.Lebt))
        {
            var weg = w.Ort - mitte;
            if (weg.Length() is var d && d < weit + Platz(w)) { w.Ort = Raum.Schieben(w.Ort + (Richtung(mitte, w.Ort, Held.Blick) * MathF.Min(weit + Platz(w) - d, 4f * Takt)), w.Radius); }
        }
    }

    private float _nachlauf;

    // ---------- Funken, Seelen, Wellen ----------

    private void FunkenSchritt()
    {
        foreach (var f in Funken.ToArray())
        {
            f.Ort += f.Tempo * Takt;
            f.Weg += f.Tempo.Length() * Takt;
            var ziel = Alle.Where(w => w.IstGegner && w.Lebt && w.Tun != WesenTun.Erscheint && Vector2.Distance(w.Ort, f.Ort) <= w.Radius + Z.Funken.Radius)
                .OrderBy(w => Vector2.DistanceSquared(w.Ort, f.Ort)).ThenBy(w => w.Nr).FirstOrDefault();
            if (ziel is not null) { Schaden(ziel, Z.Funken.Schaden, Held); }
            else if (f.Weg < Z.Funken.Reichweite && Raum.FreiBei(f.Ort)) { continue; }
            Funken.Remove(f);
            Melden(EreignisArt.FunkeWeg, f.Ort, f.Nr);
        }
    }

    private void SeelenSchritt()
    {
        foreach (var s in Seelen.ToArray())
        {
            s.Alter += Takt;
            // ganz kurz liegen lassen, damit man sieht, woher sie kommt; ist die Laterne voll, bleibt sie liegen
            if (s.Alter < 0.35f || Vorrat >= Z.Held.SeelenGrenze || !Held.Lebt) { continue; }
            var d = Vector2.Distance(s.Ort, Held.Ort);
            if (d <= Z.SeeleNehmen)
            {
                Seelen.Remove(s);
                Vorrat++;
                Melden(EreignisArt.SeeleGenommen, s.Ort, s.Nr);
            }
            else if (d <= Z.SeeleAnziehen) { s.Ort += Vector2.Normalize(Held.Ort - s.Ort) * 6f * Takt; }
        }
    }

    /// <summary>Keine Daemonen schicken (nur fuer die Eingabeprobe).</summary>
    public bool OhneWellen { get; set; }

    private void Wellen()
    {
        if (OhneWellen) { return; }
        if (_kommen.Count > 0)
        {
            _bisNaechster -= Takt;
            if (_bisNaechster > 0 || Gegner >= HoechstensGegner) { return; }
            _bisNaechster = 0.35f;
            var art = _kommen[0];
            var z = art == WesenArt.Aschling ? Z.Aschling : Z.Seelenfresser;
            // nur Risse, auf denen niemand steht; sonst wartet er im Boden
            var frei = Raum.Risse.Where(r => PlatzFrei(r, z.Platz + 0.22f)).ToList();
            if (frei.Count == 0) { return; }
            _kommen.RemoveAt(0);
            // Risse, die nicht direkt beim Helden liegen, zufaellig gewaehlt
            var risse = frei.Where(r => Vector2.Distance(r, Held.Ort) > 3f).ToList();
            if (risse.Count == 0) { risse = [frei.MaxBy(r => Vector2.DistanceSquared(r, Held.Ort))]; }
            var ort = risse[_zufall.Next(risse.Count)] + (new Vector2(_zufall.NextSingle() - 0.5f, _zufall.NextSingle() - 0.5f) * 0.3f);
            var g = Neu(art, Raum.Schieben(ort, z.Radius), z.Leben, z.Radius);
            g.Blick = Richtung(g.Ort, Held.Ort, g.Blick);
            Tun(g, WesenTun.Erscheint);
            return;
        }
        if (Gegner > 0) { return; }
        // die Pause gilt auch nach der letzten Welle: Zeit, die letzten Seelen einzusammeln
        _pause -= Takt;
        if (_pause > 0) { return; }
        _pause = Raum.WellenPause;
        if (WelleNr == Raum.Wellen.Count)
        {
            Stand = RundenStand.Gewonnen;
            Melden(EreignisArt.Gewonnen, Held.Ort);
            return;
        }
        var w = Raum.Wellen[WelleNr++];
        _kommen.AddRange(Enumerable.Repeat(WesenArt.Aschling, w.Aschlinge));
        // Seelenfresser gleichmaessig dazwischen
        for (var i = 0; i < w.Seelenfresser; i++) { _kommen.Insert(Math.Min(_kommen.Count, (i + 1) * Math.Max(1, w.Aschlinge / (w.Seelenfresser + 1)) + i), WesenArt.Seelenfresser); }
        Melden(EreignisArt.Welle, Held.Ort, WelleNr);
    }

    /// <summary>Fingerabdruck des Zustands: zwei gleiche Laeufe muessen gleich enden.</summary>
    public string Abdruck()
    {
        var h = new HashCode2();
        h.Dazu(Zeit); h.Dazu(Vorrat); h.Dazu(Punkte); h.Dazu(WelleNr); h.Dazu(Gefressen);
        foreach (var w in Alle) { h.Dazu(w.Nr); h.Dazu(w.Ort.X); h.Dazu(w.Ort.Y); h.Dazu(w.Leben); }
        foreach (var s in Seelen) { h.Dazu(s.Ort.X); h.Dazu(s.Ort.Y); }
        return h.Text;
    }

    /// <summary>FNV-1a ueber die Bits (System.HashCode ist je Programmstart anders).</summary>
    private struct HashCode2
    {
        private ulong _h;
        public HashCode2() => _h = 14695981039346656037;
        public void Dazu(float f) => Dazu(BitConverter.SingleToInt32Bits(f));
        public void Dazu(int i) => _h = unchecked((_h ^ (uint)i) * 1099511628211);
        public readonly string Text => _h.ToString("x16", System.Globalization.CultureInfo.InvariantCulture);
    }
}
