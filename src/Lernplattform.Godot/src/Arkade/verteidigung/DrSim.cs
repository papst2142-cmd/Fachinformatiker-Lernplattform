using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

public enum DrPhase
{
    /// <summary>Vor der ersten Welle: bauen ohne Zeitdruck, die Uhr steht.</summary>
    Bauzeit,
    Laeuft,
    Sieg,
    Niederlage,
}

public enum DrVorfall
{
    WelleBeginnt,
    WelleGeschafft,
    Gebaut,
    Aufgeruestet,
    Verkauft,
    TurmSchiesst,
    DracheSchiesst,
    Treffer,
    Einschlag,
    Besiegt,
    AmObelisken,
    Enthuellt,
    Faehigkeit,
    Sieg,
    Niederlage,
}

/// <summary>Was gerade geschah, fuer Bild, Ton und Chronik. <paramref name="Nr"/> = Sockel, <paramref name="Faktor"/> = Schwaeche oder Resistenz beim Treffer.</summary>
public readonly record struct DrEreignis(DrVorfall Was, Vector2 Ort, int Nr = -1, string Art = "", string Element = "", float Faktor = 1);

public sealed class DrWesen(string art, DrWesenArt daten, DrWeg weg, float leben, float quer, int nr)
{
    public string Art { get; } = art;
    public DrWesenArt Daten { get; } = daten;
    public DrWeg Weg { get; } = weg;
    public int Nr { get; } = nr;
    public float Leben { get; set; } = leben;
    public float LebenVoll { get; } = leben;
    public float Meter { get; set; }

    /// <summary>Seitlicher Versatz auf dem Weg.</summary>
    public float Quer { get; } = quer;
    public float HaltBis { get; set; }

    /// <summary>Steht, weil ein anderes Wesen im Weg ist.</summary>
    public bool Wartet { get; set; }
    public float SichtbarBis { get; set; } = daten.Unsichtbar ? 0 : float.MaxValue;
    public float VergiftetBis { get; set; }

    /// <summary>Zeit des letzten Treffers (Bild: kurzes Aufleuchten), Giftwolken zaehlen nicht.</summary>
    public float GetroffenAb { get; set; } = float.NegativeInfinity;
    public Vector2 Ort { get; set; }

    /// <summary>Weg vor dem letzten Schritt: das Bild zeigt den Lauf dazwischen fluessig.</summary>
    public float MeterVor { get; set; }
    public Vector2 Richtung { get; set; }
    public bool Sichtbar { get; set; } = !daten.Unsichtbar;

    /// <summary>Lebt und ist noch nicht am Obelisken.</summary>
    public bool Da => Leben > 0;
    public float Rest => Weg.Laenge - Meter;

    /// <summary>Ort und Laufrichtung nach so vielen Metern, in der eigenen Reihe.</summary>
    public (Vector2 Ort, Vector2 Richtung) Lage(float meter)
    {
        var (ort, richtung) = Weg.Bei(meter);
        return (ort + (richtung.Orthogonal() * Quer), richtung);
    }
}

public sealed class DrTurm(int sockel, string art, DrTurmArt daten, Vector2 ort)
{
    public int Sockel { get; } = sockel;
    public string Art { get; } = art;
    public DrTurmArt Daten { get; } = daten;
    public Vector2 Ort { get; } = ort;

    /// <summary>0 bis 2 = Stufe I bis III.</summary>
    public int Stufe { get; set; }
    public int Bezahlt { get; set; } = daten.Stufen[0].Preis;
    public float BereitAb { get; set; }
    public Vector2 Blick { get; set; } = Vector2.Down;

    /// <summary>Hatte schon ein Ziel; vorher zeigt <see cref="Blick"/> nichts Echtes.</summary>
    public bool HatGezielt { get; set; }
    public float Reichweite { get; set; }
    public bool ImGiftbund { get; set; }
    public DrTurmStufe Werte => Daten.Stufen[Stufe];
    public bool Voll => Stufe == Daten.Stufen.Length - 1;
}

/// <summary>Ein Geschoss: verfolgt <see cref="Ziel"/>, oder fliegt (direkte Steuerung) gerade auf <see cref="Ende"/> zu.</summary>
public sealed class DrGeschoss
{
    public required string Form { get; init; }
    public required string Element { get; init; }
    public required float Tempo { get; init; }
    public required float Schaden { get; init; }
    public required Vector2 Von { get; init; }
    public Vector2 Ort { get; set; }
    public Vector2 OrtVor { get; set; }
    public Vector2 Ende { get; set; }
    public DrWesen? Ziel { get; set; }
    public float Radius { get; init; }
    public float Dauer { get; init; }
    public bool Bund { get; init; }

    /// <summary>Sockel des Turms, -1 = der Drache.</summary>
    public int Quelle { get; init; } = -1;
    public bool Direkt { get; init; }

    /// <summary>Anteil des Fluges, 0 bis 1 (fuer den Bogen der Flugbahn).</summary>
    public float Anteil => Mathf.Clamp(Von.DistanceTo(Ort) / Math.Max(0.01f, Von.DistanceTo(Ende)), 0, 1);
}

public sealed record DrWolke(Vector2 Ort, float Radius, float Schaden, float Von, float Bis, int Quelle, bool Bund);

public sealed record DrWand(Vector2 Ort, float Radius, float Von, float Bis);

/// <summary>
/// Der Regelkern einer Mission ohne Bild (Plan AEB-21): fester Zeitschritt, kein Zufall, gleiche Eingaben ergeben gleiche Ergebnisse.
/// Tempo x2 rechnet zwei Schritte je Bild, in der Pause ruft das Spiel <see cref="Schritt"/> nicht auf; Bauen geht auch dann.
/// Zeiten sind Spielzeit in Sekunden, Orte liegen in der Ebene (x, z) der Karte.
/// </summary>
public sealed class DrSim
{
    /// <summary>Halbe Wegbreite, auf der sich die Wesen verteilen.</summary>
    private const float ReiheAussen = 1.0f;   // Mitte der beiden aeusseren Reihen auf dem Weg, die schnellen Wesen laufen dazwischen
    private const float Schnell = 4;
    private const float Luft = 0.2f;   // so viel Platz haelt ein Wesen zu den vorderen; nebeneinander auf gerader Strecke bleibt genau etwas mehr
    private const float LuftHinten = 0.05f;
    // der Koerper vom Schwanz bis zum Kopf: Stelle laengs in Metern und Dicke im Verhaeltnis zum Radius der Art
    private static readonly (float Ort, float Dick)[] Koerper = [(-2.3f, 0.2f), (-1.6f, 0.4f), (-0.9f, 0.7f), (-0.2f, 0.8f), (0.5f, 0.8f), (1.2f, 0.7f)];

    /// <summary>So hoch fliegt der Drache.</summary>
    public const float FlugHoehe = 2.4f;
    private readonly Queue<(float Um, string Art)> _kommen = new();
    private int _schritte;
    private int _wesenNr;
    private float _schussAb;
    private int _wellenBelohnt;
    private readonly List<int> _offenJeWelle = [];
    private readonly Dictionary<DrWesen, int> _welleVon = [];

    public DrSim(DrWerte werte, DrKarte karte, string mission, string drache)
    {
        (Werte, Karte, Mission, Drache) = (werte, karte, werte.Missionen[mission], werte.Drachen[drache]);
        if (karte.Name != Mission.Karte || !Mission.Drachen.Contains(drache))
        {
            throw new ArgumentException($"{mission} passt nicht zu Karte {karte.Name} und Drache {drache}");
        }
        // was niedriger ist als seine Flughoehe, ueberfliegt er
        Hindernisse = [.. karte.Hindernisse.Where(h => h.Hoehe > FlugHoehe).Select(h => (h.Ort, h.Radius))];
        Tuerme = new DrTurm?[karte.Sockel.Length];
        Kristalle = Mission.Kristalle;
        Leben = werte.ObeliskLeben;
        // der Drache wartet vor dem Obelisken, auf der Seite, von der die Wesen kommen
        var (vor, _) = karte.Wege[0].Bei(karte.Wege[0].Laenge - 4);
        DracheOrt = DracheOrtVor = DracheZiel = vor;
        DracheBlick = (vor - karte.Obelisk).Normalized();
    }

    public DrWerte Werte { get; }
    public DrKarte Karte { get; }
    public DrMission Mission { get; }
    public DrDrachenArt Drache { get; }
    public DrPhase Phase { get; private set; }

    /// <summary>Spielzeit seit dem Ruf der ersten Welle: sie zaehlt fuer die Bestzeit.</summary>
    public float Zeit { get; private set; }
    public int Kristalle { get; private set; }
    public int Leben { get; private set; }

    /// <summary>So viele Wellen sind gerufen (Anzeige „Welle 3/8“).</summary>
    public int Welle { get; private set; }
    public DrTurm?[] Tuerme { get; }
    public List<DrWesen> Wesen { get; } = [];
    public List<DrGeschoss> Geschosse { get; } = [];
    public List<DrWolke> Wolken { get; } = [];
    public List<DrWand> Waende { get; } = [];

    /// <summary>Seit dem letzten Abholen Geschehenes; wer es zeigt, leert die Liste.</summary>
    public List<DrEreignis> Ereignisse { get; } = [];

    /// <summary>Wann die naechste Welle von selbst kommt (Spielzeit); null = nicht vorgesehen.</summary>
    public float? NaechsteWelleUm { get; private set; }

    public int Sterne => Phase == DrPhase.Sieg ? Werte.SterneAbLeben.Count(l => Leben >= l) : 0;

    /// <summary>Nur fuer Proben, die eine bestimmte Lage brauchen (voll ausgebaut, geschafft).</summary>
    public void SchenkenFuerProbe(int kristalle) => Kristalle += kristalle;

    // ---------------- Bauen (auch in der Pause)
    public int? Preis(int sockel, string art) => Tuerme[sockel] is null && Mission.Tuerme.Contains(art) ? Werte.Tuerme[art].Stufen[0].Preis : null;

    public int? AusbauPreis(int sockel) => Tuerme[sockel] is { Voll: false } t ? t.Daten.Stufen[t.Stufe + 1].Preis : null;

    public int VerkaufPreis(int sockel) => Tuerme[sockel] is { } t ? (int)(t.Bezahlt * Werte.VerkaufAnteil) : 0;

    public bool Bauen(int sockel, string art)
    {
        if (Vorbei || Preis(sockel, art) is not { } preis || preis > Kristalle)
        {
            return false;
        }
        Kristalle -= preis;
        Tuerme[sockel] = new DrTurm(sockel, art, Werte.Tuerme[art], Karte.Sockel[sockel]);
        Nachbarn();
        Melden(DrVorfall.Gebaut, Karte.Sockel[sockel], sockel, art);
        return true;
    }

    public bool Ausbauen(int sockel)
    {
        if (Vorbei || AusbauPreis(sockel) is not { } preis || preis > Kristalle)
        {
            return false;
        }
        var t = Tuerme[sockel]!;
        Kristalle -= preis;
        t.Bezahlt += preis;
        t.Stufe++;
        Nachbarn();
        Melden(DrVorfall.Aufgeruestet, t.Ort, sockel, t.Art);
        return true;
    }

    public bool Verkaufen(int sockel)
    {
        if (Vorbei || Tuerme[sockel] is not { } t)
        {
            return false;
        }
        Kristalle += VerkaufPreis(sockel);
        Tuerme[sockel] = null;
        Nachbarn();
        Melden(DrVorfall.Verkauft, t.Ort, sockel, t.Art);
        return true;
    }

    /// <summary>
    /// Nachbar-Wirkungen (Nico AE-8): jeder Turm im Ring eines Wachpostens reicht weiter (der beste Ring zaehlt), Giftkelche, die einander
    /// erreichen, bilden den Giftbund.
    /// </summary>
    private void Nachbarn()
    {
        var alle = Tuerme.OfType<DrTurm>().ToArray();
        foreach (var t in alle)
        {
            var mehr = t.Art == "wache" ? 0 : alle.Where(w => w.Werte.MehrReichweite > 0 && w.Ort.DistanceTo(t.Ort) <= w.Werte.Reichweite)
                .Select(w => w.Werte.MehrReichweite).DefaultIfEmpty(0).Max();
            t.Reichweite = t.Werte.Reichweite * (1 + mehr);
        }
        foreach (var t in alle)
        {
            t.ImGiftbund = t.Daten.Form == "wolke" && alle.Any(n => n != t && n.Daten.Form == "wolke" && n.Ort.DistanceTo(t.Ort) <= Math.Max(n.Reichweite, t.Reichweite));
        }
    }

    // ---------------- Wellen
    /// <summary>Erst wenn alle Wesen der laufenden Welle auf dem Weg sind, darf man die naechste rufen (sonst zeigt der Knopf „Welle laeuft“).</summary>
    public bool WelleRufbar => !Vorbei && Welle < Mission.Wellen && _kommen.Count == 0;

    /// <summary>So viele Kristalle gibt es, wenn man jetzt ruft statt zu warten.</summary>
    public int RufBonus => WelleRufbar && NaechsteWelleUm is { } um ? (int)Math.Ceiling(Math.Max(0, um - Zeit) * Werte.BonusJeSekunde) : 0;

    /// <summary>Gegenprobe: Wesen laufen wie frueher irgendwo auf dem Weg.</summary>
    public bool OhneReihenFuerProbe { get; set; }

    public bool WelleRufen()
    {
        if (!WelleRufbar)
        {
            return false;
        }
        Kristalle += RufBonus;
        var um = Zeit;
        foreach (var g in Werte.Welle(Mission, Welle))
        {
            for (var i = 0; i < g.Anzahl; i++)
            {
                _kommen.Enqueue((um, g.Art));
                um += g.Abstand;
            }
            um += Werte.GruppenPause;
        }
        _offenJeWelle.Add(_kommen.Count);
        NaechsteWelleUm = null;
        Welle++;
        Phase = DrPhase.Laeuft;
        Melden(DrVorfall.WelleBeginnt, Karte.Risse[0], Welle);
        return true;
    }

    public bool Vorbei => Phase is DrPhase.Sieg or DrPhase.Niederlage;

    // ---------------- Drache
    public Vector2 DracheOrt { get; private set; }
    public Vector2 DracheOrtVor { get; private set; }
    public Vector2 DracheBlick { get; private set; }
    public Vector2 DracheZiel { get; private set; }

    /// <summary>Fliegt gerade (Bild: Flughaltung), sonst schwebt oder sitzt er.</summary>
    public bool DracheFliegt { get; private set; }
    public float FaehigkeitAb { get; private set; }
    public float FaehigkeitRest => Math.Max(0, FaehigkeitAb - Zeit);

    /// <summary>Direkte Steuerung (Nico AE-63): Bewegung und Zielpunkt kommen vom Spieler, der Drache kaempft nicht von selbst.</summary>
    public bool Direkt { get; set; }

    /// <summary>Nur direkt: Flugrichtung mit Laenge 0 bis 1.</summary>
    public Vector2 DirektBewegung { get; set; }

    /// <summary>Nur direkt: Punkt am Boden, auf den geschossen wird, solange der Angriff gehalten ist; null = kein Angriff.</summary>
    public Vector2? DirektZiel { get; set; }

    /// <summary>Nur direkt: dorthin schaut der Drache, auch wenn er seitwaerts fliegt; Null = in Flugrichtung.</summary>
    public Vector2 DirektBlick { get; set; }

    /// <summary>Hindernisse der Landschaft fuer die direkte Steuerung (Mitte, Radius) aus der Karte; Obelisk und Tuerme kommen von selbst dazu.</summary>
    public IReadOnlyList<(Vector2 Ort, float Radius)> Hindernisse { get; }

    /// <summary>Schickt den Drachen in der Uebersicht zu einem Punkt; er fliegt ueber alles hinweg und kaempft dort selbst.</summary>
    public void Schicken(Vector2 ziel)
    {
        if (!Vorbei)
        {
            Direkt = false;
            DracheZiel = InsFeld(ziel);
        }
    }

    private Vector2 InsFeld(Vector2 p) => p.Clamp(Karte.Spielfeld.Position, Karte.Spielfeld.End);

    /// <summary>Drachenruf: wirkt am gezeigten Ort, hoechstens <see cref="DrFaehigkeit.Weite"/> vom Drachen entfernt.</summary>
    public bool Rufen(Vector2 ziel)
    {
        var f = Drache.Faehigkeit;
        if (Phase != DrPhase.Laeuft || FaehigkeitRest > 0 || DracheOrt.DistanceTo(ziel) > f.Weite)
        {
            return false;
        }
        if (f.Art == "wand")
        {
            Waende.Add(new DrWand(ziel, f.Radius, Zeit, Zeit + f.Dauer));
        }
        else
        {
            Wolken.Add(new DrWolke(ziel, f.Radius, f.Schaden, Zeit, Zeit + f.Dauer, -1, false));
        }
        FaehigkeitAb = Zeit + f.Abklingzeit;
        Melden(DrVorfall.Faehigkeit, ziel, Element: Drache.Element);
        return true;
    }

    // ---------------- Ablauf
    public float SchrittDauer => 1f / Werte.SchrittJeSekunde;

    public void Schritt()
    {
        if (Vorbei)
        {
            return;
        }
        var d = SchrittDauer;
        DracheOrtVor = DracheOrt;
        foreach (var w in Wesen)
        {
            w.MeterVor = w.Meter;
        }
        foreach (var g in Geschosse)
        {
            g.OrtVor = g.Ort;
        }
        DracheFuehren(d);
        if (Phase == DrPhase.Bauzeit)
        {
            return;
        }
        // aus der Schrittzahl gerechnet: aufaddierte Bruchteile liefen ueber lange Spiele auseinander
        Zeit = ++_schritte / (float)Werte.SchrittJeSekunde;
        WesenKommen();
        WesenLaufen(d);
        Vergiften(d);
        foreach (var t in Tuerme)
        {
            if (t is not null)
            {
                TurmZielt(t);
            }
        }
        DracheKaempft();
        GeschosseFliegen(d);
        Wolken.RemoveAll(w => w.Bis <= Zeit);
        Waende.RemoveAll(w => w.Bis <= Zeit);
        Aufraeumen();
    }

    private void WesenKommen()
    {
        while (_kommen.TryPeek(out var n) && n.Um <= Zeit)
        {
            var daten = Werte.Wesen[n.Art];
            var leben = daten.Leben * Werte.LebenJePunkt * (1 + (Werte.LebenJeWelle * (Welle - 1)));
            // Wege reihum. Jedes Wesen hat seine Reihe: so laeuft keines durch ein anderes, auch wenn die schnellen ueberholen und wo zwei Wege zusammenkommen
            var quer = OhneReihenFuerProbe ? (((_wesenNr * 0.382f) % 1) * 2 - 1) * 0.7f : daten.Tempo > Schnell ? 0 : _wesenNr % 2 == 0 ? -ReiheAussen : ReiheAussen;
            var w = new DrWesen(n.Art, daten, Karte.Wege[_wesenNr % Karte.Wege.Length], leben, quer, _wesenNr);
            Stellen(w);
            if (Versperrt(w, 0))
            {
                break;   // der Riss ist noch besetzt, das naechste Wesen wartet darin
            }
            _kommen.Dequeue();
            _wesenNr++;
            _welleVon[w] = Welle - 1;
            Wesen.Add(w);
            if (_kommen.Count == 0 && Welle < Mission.Wellen)
            {
                NaechsteWelleUm = Zeit + Werte.NaechsteWelleNach;
            }
        }
        if (NaechsteWelleUm <= Zeit)
        {
            WelleRufen();
        }
    }

    private static void Stellen(DrWesen w) => (w.Ort, w.Richtung) = w.Lage(w.Meter);

    /// <summary>Platz zwischen zwei Wesen; unter 0 steckt eines im anderen.</summary>
    public static float Zwischenraum(DrWesen a, DrWesen b)
    {
        var naechste = float.MaxValue;
        foreach (var u in Koerper)
        {
            foreach (var v in Koerper)
            {
                naechste = Math.Min(naechste, (a.Ort + (a.Richtung * u.Ort)).DistanceTo(b.Ort + (b.Richtung * v.Ort)) - (u.Dick * a.Daten.Radius) - (v.Dick * b.Daten.Radius));
            }
        }
        return naechste;
    }

    /// <summary>
    /// Kaeme dieses Wesen einem anderen zu nahe? Dann wartet es: ueberholt wird nur, wo Platz ist, und an engen Stellen geht es der Reihe nach.
    /// Wer sich gerade entfernt, darf immer weiter. Warten zwei aufeinander, geht das vordere zuerst.
    /// </summary>
    private bool Versperrt(DrWesen w, float vorher)
    {
        if (OhneReihenFuerProbe)
        {
            return false;
        }
        var ziel = w.Meter;
        foreach (var v in Wesen)
        {
            var vorn = (v.Rest, v.Nr).CompareTo((w.Rest, w.Nr)) < 0;
            if (v == w || !v.Da || v.Ort.DistanceSquaredTo(w.Ort) > 25 || (!vorn && v.Wartet) || Zwischenraum(v, w) is var neu && neu >= (vorn ? Luft : LuftHinten))
            {
                continue;
            }
            if (vorn && v.Quer == w.Quer)
            {
                return true;   // in derselben Reihe wartet das hintere, bis der Abstand wieder stimmt
            }
            w.Meter = vorher;
            Stellen(w);
            var alt = Zwischenraum(v, w);
            w.Meter = ziel;
            Stellen(w);
            if (neu <= alt)
            {
                return true;
            }
        }
        return false;
    }

    private void WesenLaufen(float d)
    {
        foreach (var w in Wesen)
        {
            foreach (var wand in Waende)
            {
                if (wand.Ort.DistanceTo(w.Ort) <= wand.Radius + w.Daten.Radius)
                {
                    w.HaltBis = wand.Bis;
                }
            }
            if (w.HaltBis <= Zeit)
            {
                var vorher = w.Meter;
                w.Meter += (Werte.TempoSockel + (Werte.TempoJePunkt * w.Daten.Tempo)) * d;
                Stellen(w);
                w.Wartet = Versperrt(w, vorher);
                if (w.Wartet)
                {
                    w.Meter = vorher;
                    Stellen(w);
                }
            }
            if (w.Rest <= 0)
            {
                w.Leben = 0;
                Leben = Math.Max(0, Leben - w.Daten.Leben);
                Melden(DrVorfall.AmObelisken, w.Ort, Art: w.Art);
                continue;
            }
            if (w.Daten.Unsichtbar)
            {
                if (Tuerme.Any(t => t?.Art == "wache" && t.Ort.DistanceTo(w.Ort) <= t.Reichweite))
                {
                    w.SichtbarBis = Zeit + Werte.EnthuelltNach;
                }
                var sichtbar = w.SichtbarBis > Zeit;
                if (sichtbar && !w.Sichtbar)
                {
                    Melden(DrVorfall.Enthuellt, w.Ort, Art: w.Art);
                }
                w.Sichtbar = sichtbar;
            }
        }
    }

    /// <summary>Wolken derselben Quelle addieren sich nicht, verschiedene schon.</summary>
    private void Vergiften(float d)
    {
        foreach (var w in Wesen)
        {
            foreach (var quelle in Wolken.Where(g => w.Da && g.Ort.DistanceTo(w.Ort) <= g.Radius + w.Daten.Radius).GroupBy(g => g.Quelle))
            {
                w.VergiftetBis = Zeit + 0.2f;
                Schaden(w, quelle.Max(g => g.Schaden) * d, "gift", still: true);
            }
        }
    }

    private void Schaden(DrWesen w, float schaden, string element, bool still = false)
    {
        if (!w.Da)
        {
            return;
        }
        var faktor = Werte.Faktor(element, w.Daten);
        w.Leben -= schaden * faktor;
        if (!still)
        {
            w.GetroffenAb = Zeit;
        }
        // eine Wolke meldet sich je Wesen einmal in der Sekunde, nicht in jedem Schritt
        if (!still || (_schritte + w.Nr) % Werte.SchrittJeSekunde == 0)
        {
            Melden(DrVorfall.Treffer, w.Ort, Art: w.Art, Element: element, Faktor: faktor);
        }
        if (w.Leben <= 0)
        {
            Kristalle += w.Daten.Leben * Werte.KristalleJeLeben;
            Melden(DrVorfall.Besiegt, w.Ort, Art: w.Art, Element: element);
        }
    }

    /// <summary>Das vorderste sichtbare Wesen in Reichweite (es ist dem Obelisken am naechsten).</summary>
    private DrWesen? Vorderstes(Vector2 von, float weite)
    {
        DrWesen? bestes = null;
        foreach (var w in Wesen)
        {
            if (w.Da && w.Sichtbar && w.Ort.DistanceTo(von) <= weite && (bestes is null || w.Rest < bestes.Rest))
            {
                bestes = w;
            }
        }
        return bestes;
    }

    private void TurmZielt(DrTurm t)
    {
        if (Vorderstes(t.Ort, t.Reichweite) is not { } ziel)
        {
            return;
        }
        t.Blick = (ziel.Ort - t.Ort).Normalized();
        t.HatGezielt = true;
        if (t.BereitAb > Zeit)
        {
            return;
        }
        t.BereitAb = Zeit + t.Werte.Takt;
        var bund = t.ImGiftbund;
        Geschosse.Add(new DrGeschoss
        {
            Form = t.Daten.Form,
            Element = t.Daten.Element,
            Tempo = t.Daten.Flug,
            Schaden = t.Werte.Schaden * (bund ? Werte.Giftbund.SchadenMal : 1),
            Von = t.Ort,
            Ort = t.Ort,
            OrtVor = t.Ort,
            Ende = ziel.Ort,
            Ziel = ziel,
            Radius = t.Werte.Radius,
            Dauer = bund ? Werte.Giftbund.Dauer : t.Werte.Dauer,
            Bund = bund,
            Quelle = t.Sockel,
        });
        Melden(DrVorfall.TurmSchiesst, t.Ort, t.Sockel, t.Art, t.Daten.Element);
    }

    private void DracheFuehren(float d)
    {
        if (Direkt)
        {
            var schub = DirektBewegung.LimitLength(1);
            DracheFliegt = schub.LengthSquared() > 0.001f;
            DracheOrt = Ausweichen(InsFeld(DracheOrt + (schub * Drache.Tempo * d)));
            DracheZiel = DracheOrt;
            if (DirektZiel is { } z && z.DistanceTo(DracheOrt) > 0.05f)
            {
                DracheBlick = (z - DracheOrt).Normalized();
            }
            else if (DirektBlick != Vector2.Zero)
            {
                DracheBlick = DirektBlick;
            }
            else if (DracheFliegt)
            {
                DracheBlick = schub.Normalized();
            }
            return;
        }
        var weg = DracheZiel - DracheOrt;
        DracheFliegt = weg.Length() > 0.02f;
        if (DracheFliegt)
        {
            DracheBlick = weg.Normalized();
            DracheOrt += weg.LimitLength(Drache.Tempo * d);
        }
    }

    /// <summary>Direkt gesteuert fliegt der Drache tief: er gleitet an Tuermen, Obelisk und Landschaft entlang, statt hindurch.</summary>
    private Vector2 Ausweichen(Vector2 p)
    {
        foreach (var (ort, radius) in Hindernisse.Append((Karte.Obelisk, 3.2f)).Concat(Tuerme.OfType<DrTurm>().Select(t => (t.Ort, 1.6f))))
        {
            var ab = p - ort;
            var frei = radius + Werte.Direkt.AbstandHindernis;
            if (ab.Length() < frei)
            {
                p = ort + ((ab.LengthSquared() > 0.0001f ? ab.Normalized() : Vector2.Right) * frei);
            }
        }
        return InsFeld(p);
    }

    private void DracheKaempft()
    {
        DrWesen? ziel = null;
        Vector2 ende;
        if (Direkt)
        {
            if (DirektZiel is not { } z || z.DistanceTo(DracheOrt) < 0.05f)
            {
                return;
            }
            ende = DracheOrt + (z - DracheOrt).LimitLength(Werte.Direkt.SchussWeite);
        }
        else
        {
            ziel = Vorderstes(DracheOrt, Drache.Reichweite);
            if (ziel is null)
            {
                return;
            }
            ende = ziel.Ort;
            if (!DracheFliegt)
            {
                DracheBlick = (ende - DracheOrt).Normalized();
            }
        }
        if (_schussAb > Zeit)
        {
            return;
        }
        _schussAb = Zeit + Drache.Takt;
        Geschosse.Add(new DrGeschoss
        {
            Form = "atem",
            Element = Drache.Element,
            Tempo = Drache.Flug,
            Schaden = Drache.Schaden * (Direkt ? Werte.Direkt.SchadenMal : 1),
            Von = DracheOrt,
            Ort = DracheOrt,
            OrtVor = DracheOrt,
            Ende = ende,
            Ziel = ziel,
            Direkt = Direkt,
        });
        Melden(DrVorfall.DracheSchiesst, DracheOrt, Element: Drache.Element);
    }

    private void GeschosseFliegen(float d)
    {
        for (var i = Geschosse.Count - 1; i >= 0; i--)
        {
            var g = Geschosse[i];
            // ein Ziel, das inzwischen besiegt ist, zieht das Geschoss nicht mehr: es schlaegt ein, wo es zuletzt war
            if (g.Ziel is { Da: true } z)
            {
                g.Ende = z.Ort;
            }
            else
            {
                g.Ziel = null;
            }
            var vor = g.Ort;
            g.Ort = vor.MoveToward(g.Ende, g.Tempo * d);
            if (g.Direkt && ErstesAuf(vor, g.Ort) is { } getroffen)
            {
                Schaden(getroffen, g.Schaden, g.Element);
                Melden(DrVorfall.Einschlag, getroffen.Ort, g.Quelle, g.Form, g.Element);
                Geschosse.RemoveAt(i);
                continue;
            }
            if (g.Ort.DistanceSquaredTo(g.Ende) > 0.0001f)
            {
                continue;
            }
            Geschosse.RemoveAt(i);
            Melden(DrVorfall.Einschlag, g.Ende, g.Quelle, g.Form, g.Element);
            if (g.Form == "wolke")
            {
                Wolken.Add(new DrWolke(g.Ende, g.Radius, g.Schaden, Zeit, Zeit + g.Dauer, g.Quelle, g.Bund));
            }
            else if (g.Radius > 0)
            {
                foreach (var w in Wesen.Where(w => w.Da && w.Ort.DistanceTo(g.Ende) <= g.Radius + w.Daten.Radius))
                {
                    Schaden(w, g.Schaden, g.Element);
                }
            }
            else if (g.Ziel is { } ziel)
            {
                Schaden(ziel, g.Schaden, g.Element);
            }
        }
    }

    /// <summary>Das erste Wesen, das ein gerader Schuss auf diesem Stueck beruehrt; Unsichtbare trifft auch er nicht.</summary>
    private DrWesen? ErstesAuf(Vector2 a, Vector2 b)
    {
        DrWesen? erstes = null;
        var nah = float.MaxValue;
        foreach (var w in Wesen.Where(w => w.Da && w.Sichtbar))
        {
            var p = Geometry2D.GetClosestPointToSegment(w.Ort, a, b);
            var weit = p.DistanceTo(a);
            if (p.DistanceTo(w.Ort) <= w.Daten.Radius + Werte.Direkt.TrefferBreite && weit < nah)
            {
                (erstes, nah) = (w, weit);
            }
        }
        return erstes;
    }

    private void Aufraeumen()
    {
        for (var i = Wesen.Count - 1; i >= 0; i--)
        {
            if (!Wesen[i].Da)
            {
                _welleVon.Remove(Wesen[i], out var welle);
                _offenJeWelle[welle]--;
                Wesen.RemoveAt(i);
            }
        }
        if (Leben <= 0)
        {
            Phase = DrPhase.Niederlage;
            Melden(DrVorfall.Niederlage, Karte.Obelisk);
            return;
        }
        while (_wellenBelohnt < _offenJeWelle.Count && _offenJeWelle[_wellenBelohnt] == 0)
        {
            _wellenBelohnt++;
            Kristalle += Werte.WellenLohn;
            Melden(DrVorfall.WelleGeschafft, Karte.Obelisk, _wellenBelohnt);
        }
        if (_wellenBelohnt == Mission.Wellen)
        {
            Phase = DrPhase.Sieg;
            Melden(DrVorfall.Sieg, Karte.Obelisk);
        }
    }

    private void Melden(DrVorfall was, Vector2 ort, int Nr = -1, string Art = "", string Element = "", float Faktor = 1) =>
        Ereignisse.Add(new DrEreignis(was, ort, Nr, Art, Element, Faktor));
}
