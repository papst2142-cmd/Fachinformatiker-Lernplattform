namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

public enum SaeulenZustand
{
    Steht,
    /// <summary>Grollt, Staub am Fuss, ihr Schatten liegt schon da, wo sie aufschlaegt.</summary>
    Warnt,
    Faellt,
    Liegt,
    /// <summary>Eine Mine hat sie umgelegt: sie faellt vom Kabel weg nach hinten.</summary>
    NachHinten,
}

/// <summary>
/// Saeule der versunkenen Stadt (Abschnitte 31 und 38, Plan SS-22): kippt auf das Kabel und reisst dort einen Bruch, eine einzelne nach links. In einer Reihe
/// stoesst eine nach rechts die naechste um; trifft eine Mine die erste, bevor sie faellt, fallen alle nach hinten.
/// </summary>
public sealed class Saeule(float x, int platz, bool fern)
{
    public float X { get; } = x;
    /// <summary>Platz in der Reihe, 0 = die erste (ganz links) oder eine einzelne.</summary>
    public int Platz { get; } = platz;
    /// <summary>Steht weit hinter dem Kabel und schadet nicht (so zeigt sich die Gefahr zuerst).</summary>
    public bool Fern { get; } = fern;
    /// <summary>Die Saeulen ihrer Reihe (sie selbst eingeschlossen), leer bei einer einzelnen.</summary>
    public IReadOnlyList<Saeule> Reihe { get; internal set; } = [];
    /// <summary>Hierhin faellt sie: -1 nach links (einzelne), 1 nach rechts (Reihe).</summary>
    public int Richtung => Reihe.Count > 1 ? 1 : -1;
    public SaeulenZustand Zustand { get; internal set; }
    public float Uhr { get; internal set; }
    /// <summary>Neigung in Bogenmass: 0 = steht, Pi/2 = liegt.</summary>
    public float Neigung { get; internal set; }
    /// <summary>Hier trifft eine Mine die Reihe (nur die erste, solange sie noch steht).</summary>
    public bool Minenziel => Platz == 0 && Reihe.Count > 1 && Zustand is SaeulenZustand.Steht or SaeulenZustand.Warnt;
}

/// <summary>Steintor (Abschnitt 32): eine schwere Platte faehrt im festen Takt zwischen unten und oben, die andere Haelfte ist immer frei.</summary>
public sealed class Steintor(float x, float takt, bool fern)
{
    public float X { get; } = x;
    public float Takt { get; internal set; } = takt;
    public bool Fern { get; } = fern;
    /// <summary>0 = Platte unten (oben frei), 1 = Platte oben (unten frei).</summary>
    public float Oben { get; internal set; }
    /// <summary>Staub rieselt: gleich setzt sie sich in Bewegung.</summary>
    public bool Warnt { get; internal set; }
    public bool Faehrt { get; internal set; }
}

public enum KugelZustand
{
    Liegt,
    /// <summary>Rollt hinten die Sitzstufen herab: man hoert und sieht sie, sie trifft noch nichts.</summary>
    Poltert,
    Rollt,
    Weg,
}

/// <summary>Steinkugel (Abschnitt 35): rollt die Stufen des Theaters herab und huepft dann nach links ueber das Kabel.</summary>
public sealed class Steinkugel(float meter, bool fern)
{
    public float Meter { get; } = meter;
    public bool Fern { get; } = fern;
    public float X { get; internal set; } = meter;
    /// <summary>Hoehe der Mitte ueber dem Kabel.</summary>
    public float Hoch { get; internal set; }
    public KugelZustand Zustand { get; internal set; }
    public float Uhr { get; internal set; }
}

/// <summary>Bronzespiegel (Abschnitt 36): der Greifarm dreht ihn am gelben Ring; sein Licht liegt dann auf einem Stueck Kabel, zeigt verdeckte Brueche und vertreibt lichtscheue Tiere.</summary>
public sealed class Spiegel(float x)
{
    public float X { get; } = x;
    public bool Gedreht { get; internal set; }
    /// <summary>Sekunden seit dem Drehen (der Strahl schwenkt in 0,8 s auf das Kabel).</summary>
    public float Uhr { get; internal set; }
    public bool Leuchtet => Gedreht && Uhr > 0.8f;
}

/// <summary>Steingesicht (Abschnitt 37): die Augen gluehen orange, dann stoesst es Wasser aus und schiebt das Boot weg.</summary>
public sealed class Steingesicht(float x, float hoehe, bool rechts, float takt, bool fern)
{
    public float X { get; } = x;
    public float Hoehe { get; } = hoehe;
    /// <summary>Stoesst nach rechts, sonst nach links.</summary>
    public bool Rechts { get; } = rechts;
    public bool Fern { get; } = fern;
    public float Takt { get; internal set; } = takt;
    public bool Warnt { get; internal set; }
    public bool An { get; internal set; }
}

/// <summary>Kleiner Steinwaechter (Abschnitt 39): haelt das Kabel an einem Bruch fest; erst wenn sein gelbes Siegel zerspringt, kommt der Greifarm heran.</summary>
public sealed class Steinwaechter(float x)
{
    public float X { get; } = x;
    public int Treffer { get; internal set; }
    /// <summary>Losgelassen seit so vielen Sekunden (zerfaellt, nur Anzeige).</summary>
    public float Zerfaellt { get; internal set; }
    public bool Los => Zerfaellt > 0;
}

/// <summary>Gefahren der versunkenen Stadt (Abschnitte 31 bis 39, Plan SS-22 Abschnitt 2). Wie alles andere im festen Takt und ohne Hinweis.</summary>
public sealed partial class Regeln
{
    private readonly List<Saeule> _saeulen = [];
    private readonly List<Steintor> _tore = [];
    private readonly List<Steinkugel> _kugeln = [];
    private readonly List<Spiegel> _spiegel = [];
    private readonly List<Steingesicht> _gesichter = [];
    private readonly List<Steinwaechter> _steinwaechter = [];

    public IReadOnlyList<Saeule> Saeulen => _saeulen;
    public IReadOnlyList<Steintor> Tore => _tore;
    public IReadOnlyList<Steinkugel> Kugeln => _kugeln;
    public IReadOnlyList<Spiegel> AlleSpiegel => _spiegel;
    public IReadOnlyList<Steingesicht> Gesichter => _gesichter;
    public IReadOnlyList<Steinwaechter> AlleSteinwaechter => _steinwaechter;

    /// <summary>So viele Saeulen stehen in einer Reihe.</summary>
    public const int ReihenLaenge = 4;

    /// <summary>Tiere, die das Licht eines Spiegels vertreibt.</summary>
    private static readonly string[] Lichtscheu = ["muraene", "viperfisch", "schleimaal", "krebs"];

    private bool StadtVorkommen(Vorkommen v)
    {
        switch (v.Art)
        {
            case "saeule":
                var reihe = Enumerable.Range(0, v.Sorte == "reihe" ? ReihenLaenge : 1).Select(i => new Saeule(v.Meter + (i * _w.ReiheAbstand), i, v.Fern)).ToList();
                foreach (var s in reihe)
                {
                    s.Reihe = v.Sorte == "reihe" ? reihe : [];
                }
                _saeulen.AddRange(reihe);
                return true;
            case "tor": _tore.Add(new Steintor(v.Meter, (v.Takt ?? v.Meter) % _w.TorUmlauf, v.Fern)); return true;
            case "kugel": _kugeln.Add(new Steinkugel(v.Meter, v.Fern)); return true;
            case "spiegel": _spiegel.Add(new Spiegel(v.Meter)); return true;
            case "gesicht": _gesichter.Add(new Steingesicht(v.Meter, v.Hoehe, v.Sorte == "rechts", (v.Takt ?? v.Meter) % _w.GesichtUmlauf, v.Fern)); return true;
            case "steinwaechter": _steinwaechter.Add(new Steinwaechter(v.Meter)); return true;
            default: return false;
        }
    }

    private void StadtBewegen()
    {
        SaeulenBewegen();
        ToreBewegen();
        KugelnBewegen();
        SpiegelLeuchten();
        GesichterBewegen();
        foreach (var s in _steinwaechter)
        {
            s.Zerfaellt += s.Los ? Takt : 0;
            if (!s.Los && BeruehrtBoot(s.X, KabelY(s.X) + 0.7f, 0.7f) && s.X > Signal)
            {
                BootTreffen(s.X, KabelY(s.X) + 0.7f);
            }
        }
    }

    // ---------- Saeulen ----------

    /// <summary>Punkt einer Saeule, <paramref name="hoch"/> Meter vom Fuss entfernt.</summary>
    public (float X, float Y) SaeulenOrt(Saeule s, float hoch) => (s.X + (s.Richtung * MathF.Sin(s.Neigung) * hoch), KabelY(s.X) + (MathF.Cos(s.Neigung) * hoch));

    /// <summary>Stelle am Kabel, an der eine fallende Saeule den Bruch reisst.</summary>
    public float SaeulenBruch(Saeule s) => s.X + (s.Richtung * _w.SaeuleHoch * 0.6f);

    /// <summary>In einer Reihe reisst nur jede zweite Saeule das Kabel auf, die anderen fallen daneben.</summary>
    public static bool SaeuleReisst(Saeule s) => !s.Fern && s.Platz % 2 == 0;

    private void SaeulenBewegen()
    {
        foreach (var s in _saeulen)
        {
            if (s.X > Rechts + 12f || s.X < Links - 12f)
            {
                continue;
            }
            s.Uhr += Takt;
            var warnung = s.Reihe.Count > 1 ? _w.ReiheWarnung : _w.SaeuleWarnung;
            switch (s.Zustand)
            {
                case SaeulenZustand.Steht when s.Platz == 0 && s.X < Rechts - (s.Reihe.Count > 1 ? 7f : 0.5f):
                    (s.Zustand, s.Uhr) = (SaeulenZustand.Warnt, 0);
                    Melden(Ereignis.SaeuleWarnt, s.X, KabelY(s.X));
                    break;
                case SaeulenZustand.Warnt when s.Uhr >= warnung:
                    SaeuleKippt(s);
                    break;
                case SaeulenZustand.Faellt:
                    var vorher = s.Neigung;
                    var t = s.Uhr / _w.SaeuleFaellt;
                    s.Neigung = MathF.Min(1f, t * t) * MathF.PI / 2f;
                    // in der Reihe stoesst sie die naechste an, sobald sie dort ankommt
                    if (s.Platz + 1 < s.Reihe.Count && s.Reihe[s.Platz + 1] is { Zustand: SaeulenZustand.Steht or SaeulenZustand.Warnt } naechste && s.Neigung > 0.6f)
                    {
                        SaeuleKippt(naechste);
                    }
                    if (!s.Fern && ZurSaeule(s, BootX, BootY) < 0.55f + (_w.BootRadius * 0.6f))
                    {
                        BootTreffen(BootX, BootY);
                    }
                    if (vorher < MathF.PI / 2f && t >= 1f)
                    {
                        (s.Zustand, s.Uhr) = (SaeulenZustand.Liegt, 0);
                        Melden(Ereignis.SaeuleSchlag, SaeulenBruch(s), KabelY(SaeulenBruch(s)), s.Fern ? "fern" : "");
                        if (SaeuleReisst(s))
                        {
                            Reissen(SaeulenBruch(s));
                        }
                    }
                    break;
                case SaeulenZustand.NachHinten:
                    s.Neigung = MathF.Min(MathF.PI / 2f, MathF.Pow(MathF.Max(0, s.Uhr), 2f) * 1.8f);
                    break;
            }
        }
    }

    private void SaeuleKippt(Saeule s)
    {
        (s.Zustand, s.Uhr) = (SaeulenZustand.Faellt, 0);
        Melden(Ereignis.SaeuleFaellt, s.X, KabelY(s.X) + 2f, s.Fern ? "fern" : "");
    }

    /// <summary>Abstand eines Punktes von der Mittellinie einer Saeule.</summary>
    private float ZurSaeule(Saeule s, float x, float y)
    {
        var (fx, fy) = SaeulenOrt(s, 0);
        var (rx, ry) = (s.Richtung * MathF.Sin(s.Neigung), MathF.Cos(s.Neigung));
        var entlang = Math.Clamp(((x - fx) * rx) + ((y - fy) * ry), 0f, _w.SaeuleHoch);
        return Abstand(x, y, fx + (rx * entlang), fy + (ry * entlang));
    }

    /// <summary>Minenziel an der ersten Saeule einer Reihe.</summary>
    public (float X, float Y) SaeulenZiel(Saeule s) => (s.X, KabelY(s.X) + (_w.SaeuleHoch * 0.55f));

    private void StadtKnall(Mine m)
    {
        foreach (var s in _saeulen.Where(s => s.Minenziel && Abstand(SaeulenZiel(s).X, SaeulenZiel(s).Y, m.X, m.Y) < _w.KnallWeite))
        {
            foreach (var k in s.Reihe)
            {
                (k.Zustand, k.Uhr) = (SaeulenZustand.NachHinten, -0.18f * k.Platz);
            }
            Punkte += _w.PunkteGegner;
            Melden(Ereignis.GegnerWeg, s.X, SaeulenZiel(s).Y);
        }
    }

    private IEnumerable<(float X, float Y)> StadtWurfziele() => _saeulen.Where(s => s.Minenziel && s.X < Rechts - 0.5f && s.X > Signal).Select(SaeulenZiel);

    // ---------- Steintore ----------

    /// <summary>Unter- und Oberkante der Platte.</summary>
    public (float Unten, float Oben) TorPlatte(Steintor t)
    {
        var grund = KabelY(t.X) - 0.2f;
        var unten = grund + ((Decke + 1.4f - _w.TorPlatte - grund) * t.Oben);
        return (unten, unten + _w.TorPlatte);
    }

    /// <summary>Halbe Dicke der Platte.</summary>
    public const float TorDick = 0.6f;

    private void ToreBewegen()
    {
        var halb = _w.TorUmlauf / 2f;
        foreach (var t in _tore.Where(t => t.X < Rechts + 2f && t.X > Links - 3f))
        {
            var (vorherWarnt, vorherFaehrt) = (t.Warnt, t.Faehrt);
            t.Takt = (t.Takt + Takt) % _w.TorUmlauf;
            // je Haelfte des Takts: stehen, Staub, fahren
            var inHaelfte = t.Takt % halb;
            var hoch = t.Takt < halb;
            var faehrt = MathF.Max(0f, (inHaelfte - (halb - _w.TorFaehrt)) / _w.TorFaehrt);
            var weich = faehrt * faehrt * (3f - (2f * faehrt));
            t.Oben = hoch ? weich : 1f - weich;
            t.Faehrt = faehrt > 0;
            t.Warnt = !t.Faehrt && inHaelfte >= halb - _w.TorFaehrt - _w.TorWarnung;
            if (t.Warnt && !vorherWarnt)
            {
                Melden(Ereignis.TorWarnt, t.X, TorPlatte(t).Oben, t.Fern ? "fern" : "");
            }
            if (t.Faehrt && !vorherFaehrt)
            {
                Melden(Ereignis.TorFaehrt, t.X, TorPlatte(t).Oben, t.Fern ? "fern" : "");
            }
            if (!t.Fern && MathF.Abs(BootX - t.X) < TorDick + (_w.BootRadius * 0.6f) && TorPlatte(t) is var (unten, oben) && BootY > unten - (_w.BootRadius * 0.6f) && BootY < oben + (_w.BootRadius * 0.6f))
            {
                BootTreffen(BootX, BootY);
            }
        }
    }

    // ---------- Steinkugeln ----------

    private void KugelnBewegen()
    {
        foreach (var k in _kugeln.Where(k => k.Zustand != KugelZustand.Weg && k.Meter < Rechts - 1f))
        {
            k.Uhr += Takt;
            switch (k.Zustand)
            {
                case KugelZustand.Liegt when k.Uhr >= 0.6f:
                    (k.Zustand, k.Uhr) = (KugelZustand.Poltert, 0);
                    Melden(Ereignis.KugelPoltert, k.X, KabelY(k.X) + 4f);
                    break;
                case KugelZustand.Poltert when k.Uhr >= _w.KugelPoltert:
                    (k.Zustand, k.Uhr) = (k.Fern ? KugelZustand.Weg : KugelZustand.Rollt, 0);
                    break;
                case KugelZustand.Rollt:
                    k.X -= _w.KugelTempo * Takt;
                    // huepft: flach ueber das Kabel, oben drueber ist immer Platz
                    k.Hoch = _w.KugelRadius + (_w.KugelSprung * MathF.Abs(MathF.Sin(k.Uhr * 2.6f)));
                    if (BeruehrtBoot(k.X, KabelY(k.X) + k.Hoch, _w.KugelRadius))
                    {
                        BootTreffen(k.X, KabelY(k.X) + k.Hoch);
                    }
                    if (k.X < Links - 3f)
                    {
                        k.Zustand = KugelZustand.Weg;
                    }
                    break;
            }
        }
    }

    // ---------- Spiegel ----------

    /// <summary>Gelber Griffring eines Spiegels.</summary>
    public (float X, float Y) SpiegelRing(Spiegel s) => (s.X, KabelY(s.X) + 1.1f);

    /// <summary>Auf dieses Stueck Kabel faellt das Licht eines gedrehten Spiegels.</summary>
    public (float Von, float Bis) SpiegelLicht(Spiegel s) => (s.X + _w.SpiegelVon, s.X + _w.SpiegelBis);

    private bool SpiegelGreifen()
    {
        var (ax, ay) = (BootX + 0.35f, BootY - 1.45f);
        var s = _spiegel.Where(s => !s.Gedreht && Abstand(SpiegelRing(s).X, SpiegelRing(s).Y, ax, ay) <= _w.GreifWeite).MinBy(s => MathF.Abs(s.X - ax));
        if (s is null)
        {
            return false;
        }
        s.Gedreht = true;
        Punkte += _w.PunkteKiste;
        Melden(Ereignis.SpiegelGedreht, s.X, SpiegelRing(s).Y);
        return true;
    }

    private void SpiegelLeuchten()
    {
        foreach (var s in _spiegel.Where(s => s.Gedreht))
        {
            s.Uhr += Takt;
            if (!s.Leuchtet)
            {
                continue;
            }
            var (von, bis) = SpiegelLicht(s);
            foreach (var b in _brueche.Where(b => b is { Verdeckt: true, Geflickt: false, Vorbei: false } && b.Meter >= von && b.Meter <= bis))
            {
                if (!b.Zusehen)
                {
                    Melden(Ereignis.Entdeckt, b.Meter, KabelY(b.Meter));
                }
                b.Gezeigt = _w.EcholotZeigt;
            }
            foreach (var t in _tiere.Where(t => Lichtscheu.Contains(t.Sorte) && t.Zustand is not (TierZustand.Wartet or TierZustand.Weg) && t.X >= von && t.X <= bis))
            {
                Vertreiben(t);
            }
        }
    }

    // ---------- Steingesichter ----------

    /// <summary>Halbe Hoehe des Wasserstosses.</summary>
    public const float StossHalb = 1.15f;

    private void GesichterBewegen()
    {
        foreach (var g in _gesichter.Where(g => g.X < Rechts + 1f && g.X > Links - 9f))
        {
            var (vorherWarnt, vorherAn) = (g.Warnt, g.An);
            g.Takt = (g.Takt + Takt) % _w.GesichtUmlauf;
            g.An = g.Takt >= _w.GesichtUmlauf - _w.GesichtAn;
            g.Warnt = !g.An && g.Takt >= _w.GesichtUmlauf - _w.GesichtAn - _w.GesichtWarnung;
            var y = KabelY(g.X) + g.Hoehe;
            if (g.Warnt && !vorherWarnt)
            {
                Melden(Ereignis.GesichtWarnt, g.X, y, g.Fern ? "fern" : "");
            }
            if (g.An && !vorherAn)
            {
                Melden(Ereignis.GesichtStoesst, g.X, y, g.Fern ? "fern" : "");
            }
        }
    }

    /// <summary>Trifft der Wasserstoss eines Gesichts jetzt diesen Punkt?</summary>
    public bool ImStoss(Steingesicht g, float x, float y)
    {
        var weit = (x - g.X) * (g.Rechts ? 1f : -1f);
        return g is { An: true, Fern: false } && weit > -0.6f && weit < _w.GesichtWeite && MathF.Abs(y - KabelY(g.X) - g.Hoehe) < StossHalb + (_w.BootRadius * 0.5f);
    }

    /// <summary>So stark schieben die Gesichter das Boot; der Stoss reisst auch den Greifarm vom Bruch.</summary>
    private float StossSpueren()
    {
        var schub = 0f;
        foreach (var g in _gesichter.Where(g => ImStoss(g, BootX, BootY)))
        {
            schub += _w.GesichtKraft * (g.Rechts ? 1f : -1f) * (1f - (0.5f * MathF.Abs(BootX - g.X) / _w.GesichtWeite));
        }
        return schub;
    }

    // ---------- Kleine Steinwaechter ----------

    /// <summary>Gelbes Siegel eines kleinen Steinwaechters.</summary>
    public (float X, float Y) SiegelOrt(Steinwaechter s) => (s.X, KabelY(s.X) + 1.5f);

    /// <summary>An diesem Bruch haelt ein Steinwaechter das Kabel fest.</summary>
    private bool Festgehalten(Bruch b) => _steinwaechter.Any(s => !s.Los && MathF.Abs(s.X - b.Meter) < 1.6f);

    private void StadtRing(Ring r, float radius)
    {
        foreach (var s in _steinwaechter.Where(s => !s.Los && s.X < Rechts))
        {
            var (x, y) = SiegelOrt(s);
            if (Abstand(x, y, r.X, r.Y) >= radius + 0.8f || !r.Getroffen.Add(s))
            {
                continue;
            }
            r.Weg = _w.RingWeite;
            s.Treffer++;
            Melden(Ereignis.SiegelGetroffen, x, y);
            if (s.Treffer >= _w.SiegelTreffer)
            {
                s.Zerfaellt = Takt;
                Punkte += _w.PunkteGegner;
                Melden(Ereignis.SiegelAuf, x, y);
            }
            return;
        }
    }

    private IEnumerable<(float X, float Y)> StadtRingziele() => _steinwaechter.Where(s => !s.Los && s.X < Rechts - 0.5f && s.X > Signal).Select(SiegelOrt);
}
