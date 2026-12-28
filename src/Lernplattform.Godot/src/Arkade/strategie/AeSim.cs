using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

public enum Tun { Steht, Geht, Sammelt, Baut, Traegt, Kaempft, Liest, Fischt, Flieht, Zerstoert, Werkelt }

public sealed class Person
{
    public int Id { get; set; }
    public Beruf Beruf { get; set; }
    public Vector3 Pos { get; set; }
    public float Blick { get; set; }
    public float Leben { get; set; }
    public float Mut { get; set; } = 100;
    public Tun Tun { get; set; }
    public int Ziel { get; set; } = -1;
    public Vector3 ZielPos { get; set; }
    public Vector3 Halten { get; set; }
    public int Gruppe { get; set; } = -1;
    public Gut? Last { get; set; }
    public int Menge { get; set; }
    public float Arbeit { get; set; }
    public float Takt { get; set; }
    public float Phase { get; set; }
    public int Stufe { get; set; }
    public bool Umgefallen { get; set; }
    public float Rueckruf { get; set; } = -1;
    public float Verlangsamt { get; set; }
    public int Huette { get; set; } = -1;
    public float Faehigkeit { get; set; }
    public bool Laeuft { get; set; }

    /// <summary>Auf dem Uebungsplatz ausgebildet: mehr Leben und Schaden.</summary>
    public bool Geuebt { get; set; }
    [JsonIgnore] public Vector3[] Weg { get; set; } = [];
    [JsonIgnore] public int WegNr { get; set; }
    [JsonIgnore] public int WegVersion { get; set; }
    [JsonIgnore] public Bewegung Zeigen { get; } = new();
}

public sealed class Gebaeude
{
    public int Id { get; set; }
    public GebArt Art { get; set; }
    public Vector3 Pos { get; set; }
    public float Dreh { get; set; }
    public float Fortschritt { get; set; }
    public int[] Geliefert { get; set; } = AeWerte.Voll([]);
    public int[] Unterwegs { get; set; } = AeWerte.Voll([]);
    public bool Fertig { get; set; }
    public float Leben { get; set; }
    public bool Brennt { get; set; }
    public float Takt { get; set; }
    public int Arbeiter { get; set; } = -1;

    /// <summary>Vom Spieler freigegeben: holt sich keinen Arbeiter mehr von selbst (bis man einen zuteilt).</summary>
    public bool Gesperrt { get; set; }
}

/// <summary>
/// Stand einer Figur am Ende des vorigen Rechenschritts (AE-60, Nico TP1: "Figuren ruckeln"). Die Simulation rechnet 10 Schritte je Sekunde;
/// die Darstellung zeichnet jedes Bild dazwischen (<see cref="AeBild.Anteil"/>), sonst springen die Figuren 10-mal je Sekunde.
/// Nur fuer das Bild: nichts in der Simulation liest es, der Ablauf bleibt gleich.
/// </summary>
public sealed class Bewegung
{
    private const float DrehJeSchritt = 1.1f;
    private Vector3 _pos = new(float.NaN, 0, 0);
    private float _phase, _takt, _blickAlt, _blickNeu;

    public void Merken(Vector3 pos, float blick, float phase, float takt)
    {
        _blickAlt = float.IsNaN(_pos.X) ? blick : _blickNeu;
        _blickNeu = _blickAlt + Mathf.Clamp(Mathf.AngleDifference(_blickAlt, blick), -DrehJeSchritt, DrehJeSchritt);
        (_pos, _phase, _takt) = (pos, phase, takt);
    }

    /// <summary>Gezeichneter Ort; neue Figuren und Spruenge (Rueckruf ans Lagerfeuer) ohne Zwischenbild.</summary>
    public Vector3 Ort(Vector3 jetzt, float a) => _pos.DistanceSquaredTo(jetzt) < 2.25f ? _pos.Lerp(jetzt, a) : jetzt;

    public float Blick(float jetzt, float a) => float.IsNaN(_pos.X) ? jetzt : Mathf.LerpAngle(_blickAlt, _blickNeu, a);

    /// <summary>Gangphase 0..1; ganze Umlaeufe je Schritt (Treffer zaehlen +1) sind im Bild kein Umlauf.</summary>
    public float Phase(float jetzt, float a) => Mathf.PosMod(_phase + (Mathf.PosMod(jetzt - _phase, 1) * a), 1);

    /// <summary>Langsame Arbeitsphase (ein Drittel der Gangphase).</summary>
    public float Arbeit(float jetzt, float a) => Mathf.PosMod(Mathf.Lerp(_phase, jetzt, a) / 3, 1);

    /// <summary>Ausholen und Schlagen: 0 ohne Schlag, steigt in der letzten halben Sekunde vor dem Treffer und faellt danach zurueck.</summary>
    public float Schlag(float jetzt, float a, float dauer)
    {
        var t = jetzt > _takt ? jetzt : Mathf.Lerp(_takt, jetzt, a);
        var seit = dauer - t;
        return seit < 0.25f ? 1 - (Mathf.Max(0, seit) / 0.25f) : Mathf.Clamp(1 - (t / 0.35f), 0, 1);
    }
}

public sealed class Wesen
{
    public int Id { get; set; }
    public WesenArt Art { get; set; }
    public Vector3 Pos { get; set; }
    public float Blick { get; set; }
    public float Leben { get; set; }
    public int Ziel { get; set; } = -1;
    public bool ZielIstGebaeude { get; set; }
    public float Takt { get; set; }
    public float Phase { get; set; }
    public float Suchen { get; set; }
    public bool Angreifen { get; set; }
    [JsonIgnore] public Vector3[] Weg { get; set; } = [];
    [JsonIgnore] public int WegNr { get; set; }
    [JsonIgnore] public int WegVersion { get; set; }
    [JsonIgnore] public Bewegung Zeigen { get; } = new();
    [JsonIgnore] public Vector3 WegZiel { get; set; }
}

public sealed class Quelle
{
    public int Id { get; set; }
    public QuelleArt Art { get; set; }
    public Vector3 Pos { get; set; }
    public float Dreh { get; set; }
    public float Groesse { get; set; } = 1;
    public int Menge { get; set; }
    public int Form { get; set; }
    public float Nachwachsen { get; set; }
}

public sealed class Fund
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public Vector3 Pos { get; set; }
    public bool Gelesen { get; set; }
    public float Fortschritt { get; set; }
}

public sealed class Riss
{
    public string Name { get; set; } = "";
    public Vector3 Pos { get; set; }
    public bool Versiegelt { get; set; }

    /// <summary>Hat in der laufenden Nacht ein Leuchtfeuer (Osten) bzw. der Ahnenstein (Westen) den Riss bewacht? Dann ist er am Morgen zu.</summary>
    public bool Bewacht { get; set; }

    /// <summary>Nico TP1 (27.12.2026): Risse lassen sich mit Kaempfern zerstoeren. Bei 0 ist der Riss versiegelt.</summary>
    public float Leben { get; set; }

    /// <summary>Sekunden seit dem letzten Treffer (heilt erst danach) und bis zur naechsten Abwehr-Welle.</summary>
    public float SeitTreffer { get; set; } = 99;
    public float Abwehr { get; set; }
}

/// <summary>Ein Schuss oder Netz, nur fuer das Bild (lebt kurz).</summary>
public readonly record struct Effekt(Vector3 Von, Vector3 Nach, float Bis, int Art);

/// <summary>Was im Spiel geschehen ist (fuer Ton, Feldbuch-Hinweis, Protokoll der Proben).</summary>
public readonly record struct Ereignis(string Was, Vector3 Wo);

/// <summary>Spielstand, der beim Speichern je Morgen ganz kopiert wird.</summary>
public sealed class AeStand
{
    public float Zeit { get; set; }
    public int NaechsteId { get; set; } = 1;
    public int[] Vorrat { get; set; } = AeWerte.Voll([]);
    public List<Person> Leute { get; set; } = [];
    public List<Gebaeude> Gebaeude { get; set; } = [];
    public List<Wesen> Wesen { get; set; } = [];
    public List<Quelle> Quellen { get; set; } = [];
    public List<Fund> Funde { get; set; } = [];
    public List<Riss> Risse { get; set; } = [];
    public List<(int Welle, int Nr, float Wann)> Plan { get; set; } = [];
    public List<(Beruf Beruf, float Bleibt, int Gruppe)> Ausbildung { get; set; } = [];
    public bool BrueckePlan { get; set; }
    public bool GolemBesiegt { get; set; }
    public float ObeliskFortschritt { get; set; }
    public bool Sieg { get; set; }
    public bool Niederlage { get; set; }
    public int Rueckrufe { get; set; }
    public int Nacht { get; set; }
    public bool AhnensteinBesetzt { get; set; }
    public float AhnensteinTakt { get; set; }
    public byte[] Erkundet { get; set; } = new byte[AeSim.Nebel * AeSim.Nebel];
    public List<string> Feldbuch { get; set; } = [];
}

/// <summary>
/// Der ganze Ablauf des Levels ohne Bild: Leute, Gebaeude, Waren, Tag und Nacht, Wesen, Licht und Mut. Schritte fester Laenge, damit die
/// Durchlauf-Probe dasselbe Spiel schnell vorspulen kann. Wege kommen aus <see cref="AeWege"/> (Godot).
/// </summary>
public sealed class AeSim
{
    public const int Nebel = 128;
    public const float Schritt = 0.1f;
    public AeStand S { get; private set; } = new();
    public AeWerte W { get; }
    public AeKarte Karte { get; }
    public AeWege Wege { get; }
    public List<Effekt> Effekte { get; } = [];
    public List<Ereignis> Ereignisse { get; } = [];
    public string? Morgen { get; private set; }
    public int Neustarts { get; private set; }
    public bool GebaeudeGeaendert { get; set; } = true;
    public bool QuellenGeaendert { get; set; } = true;
    public bool NebelGeaendert { get; set; } = true;
    public Action<string>? Protokoll { get; set; }
    public double LetzteBackzeit { get; private set; }

    /// <summary>Halber Durchmesser des Felsmodells bei Groesse 1 (aus dem Modell gemessen, setzt das Spiel vor <see cref="Neu"/>).</summary>
    public float FelsRadius { get; set; } = 1;

    /// <summary>Kreis, den ein Fels im Wegnetz sperrt; gilt auch fuer die Probe "nichts steckt".</summary>
    public float FelsGrund(Quelle q) => q.Groesse * FelsRadius * 0.8f;

    /// <summary>Umrisse je Gebaeudeart, aus den Modellen gemessen (setzt das Spiel vor <see cref="Neu"/>).</summary>
    public Dictionary<GebArt, AeGrundriss> Umrisse { get; } = [];

    /// <summary>Nur Gegenprobe: wie bis TP2 nur den Kreis sperren und Wesen in Bodenhoehe fliegen lassen.</summary>
    public bool AlterGrundrissFuerProbe { get; set; }

    /// <summary>Abstand (m) zum naechsten Teil des Gebaeudes in Koerperhoehe; negativ = darin.</summary>
    public float Abstand(Gebaeude g, Vector3 p)
    {
        if (!Umrisse.TryGetValue(g.Art, out var u))
        {
            return float.MaxValue;
        }
        var q = new Basis(Vector3.Up, -g.Dreh) * (p - g.Pos);
        var o = new Vector2(q.X, q.Z);
        var min = float.MaxValue;
        foreach (var e in u.Umrisse)
        {
            var rand = float.MaxValue;
            for (var i = 0; i < e.Length; i++)
            {
                rand = Mathf.Min(rand, Geometry2D.GetClosestPointToSegment(o, e[i], e[(i + 1) % e.Length]).DistanceTo(o));
            }
            min = Mathf.Min(min, Geometry2D.IsPointInPolygon(o, e) ? -rand : rand);
        }
        return min;
    }

    /// <summary>Steht jemand an diesem Ort im gesperrten Kreis oder in einem Teil des Gebaeudes (mit Zugabe)?</summary>
    private bool Belegt(Gebaeude g, Vector3 p, float zugabe)
    {
        var (mitte, r) = Grundriss(g);
        return Flach(p, mitte) < r + zugabe || (!AlterGrundrissFuerProbe && Abstand(g, p) < zugabe);
    }

    private void FelsenSperren()
    {
        foreach (var q in S.Quellen.Where(q => q.Art == QuelleArt.Fels))
        {
            if (q.Menge > 0)
            {
                Wege.Kreis("f" + q.Id, q.Pos, FelsGrund(q), 8);
            }
            else
            {
                Wege.Weg("f" + q.Id);
            }
        }
    }

    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true, Converters = { new JsonStringEnumConverter() } };

    public AeSim(AeWerte werte, AeKarte karte, AeWege wege)
    {
        (W, Karte, Wege) = (werte, karte, wege);
    }

    // ---------------- Zeit
    public float Zyklus => W.TagSekunden + W.NachtSekunden;
    public int Tag => (int)(S.Zeit / Zyklus) + 1;
    public float ImZyklus => S.Zeit % Zyklus;
    public bool IstNacht => ImZyklus >= W.TagSekunden;
    public float BisNacht => IstNacht ? 0 : W.TagSekunden - ImZyklus;
    public float BisMorgen => IstNacht ? Zyklus - ImZyklus : 0;

    /// <summary>0 = voller Tag, 1 = tiefe Nacht (weicher Uebergang in der Daemmerung).</summary>
    public float Dunkel
    {
        get
        {
            var t = ImZyklus;
            var d = W.DaemmerungSekunden;
            if (t < W.TagSekunden - d)
            {
                return t < 12 && Tag > 1 ? 1 - (t / 12) : 0;
            }
            return t < W.TagSekunden ? (t - (W.TagSekunden - d)) / d : 1;
        }
    }

    // ---------------- Aufbau
    public void Neu()
    {
        S = new AeStand { Vorrat = [.. W.Start] };
        var r = new RandomNumberGenerator { Seed = 4711 };
        Quellen(r);
        S.Funde.Add(new Fund { Id = Id(), Name = "Runenstein", Pos = Karte.Auf(AeKarte.Runenstein) });
        S.Risse.Add(new Riss { Name = "Ost", Pos = Karte.Auf(AeKarte.RissOst), Leben = W.RissLeben });
        S.Risse.Add(new Riss { Name = "West", Pos = Karte.Auf(AeKarte.RissWest), Leben = W.RissLeben });
        var lager = Bauplan(GebArt.Lager1, AeKarte.Lager, 0, pruefen: false)!;
        lager.Geliefert = [.. W.Gebaeude[GebArt.Lager1].Kosten];
        var l = AeKarte.Landestelle;
        Neu(Beruf.Kartografin, l + new Vector3(-2, 0, 0));
        Neu(Beruf.Professor, l + new Vector3(0, 0, 1));
        Neu(Beruf.Techniker, l + new Vector3(2, 0, 0));
        for (var i = 0; i < W.StartArbeiter; i++)
        {
            Neu(Beruf.Arbeiter, l + new Vector3(-3 + (i * 2), 0, 3));
        }
        for (var i = 0; i < W.StartTraeger; i++)
        {
            Neu(Beruf.Traeger, l + new Vector3(-1 + (i * 2), 0, 5));
        }
        var golem = new Wesen { Id = Id(), Art = WesenArt.Golem, Pos = Karte.Auf(AeKarte.Pass), Leben = W.Wesen[WesenArt.Golem].Leben, Blick = 0 };
        S.Wesen.Add(golem);
        Wege.Kreis("golem", AeKarte.Pass, 3.2f);
        FelsenSperren();
        Feldbuch("Ankunft in den Whispering Wilds. Hinter der Schlucht im Norden steht der Obelisk der Wurzeln.");
        Feldbuch("Nachts kommen Wesen aus zwei Schattenrissen. Kämpfer können einen Riss zerstören; ein Licht, das eine ganze Nacht daneben brennt, versiegelt ihn auch.");
        Backen();
        Sicht(true);
        MorgenSpeichern();
    }

    private int Id() => S.NaechsteId++;

    private void Quellen(RandomNumberGenerator r)
    {
        var frei = new (Vector3 P, float R)[]
        {
            (AeKarte.Lager, 17), (AeKarte.Landestelle, 7), (AeKarte.Obelisk, 12), (AeKarte.Steinhuegel, 6), (AeKarte.RissOst, 5),
            (AeKarte.RissWest, 5), (AeKarte.Ahnenstein, 6), (AeKarte.Runenstein, 3), (AeKarte.Ader, 4), (AeKarte.Pass, 6),
            (new Vector3(-6, 0, -20), 7),
        };
        bool Frei(Vector3 p) => frei.All(f => new Vector2(p.X - f.P.X, p.Z - f.P.Z).Length() > f.R)
            && !Karte.ImFluss(p, 2) && !AufWeg(p) && !Steil(p);
        var n = 0;
        for (var k = 0; k < 4000 && n < 340; k++)
        {
            var p = new Vector3(r.RandfRange(AeKarte.X0 + 4, AeKarte.X1 - 4), 0, r.RandfRange(AeKarte.Z0 + 4, AeKarte.Z1 - 4));
            // Wald: dichter am Rand und im Nordosten, Lichtungen frei
            var dichte = 0.35f + (0.5f * Mathf.Clamp((Mathf.Abs(p.X) - 18) / 20, 0, 1)) + (p.Z < -20 ? 0.25f : 0);
            if (r.Randf() > dichte || !Frei(p))
            {
                continue;
            }
            S.Quellen.Add(new Quelle { Id = Id(), Art = QuelleArt.Baum, Pos = Karte.Auf(p), Dreh = r.Randf() * Mathf.Tau, Groesse = r.RandfRange(1.3f, 1.9f), Menge = 10, Form = r.Randf() < 0.3f ? 1 : 0 });
            n++;
        }
        for (var k = 0; k < 7; k++)
        {
            var p = AeKarte.Steinhuegel + new Vector3(r.RandfRange(-4, 4), 0, r.RandfRange(-4, 4));
            S.Quellen.Add(new Quelle { Id = Id(), Art = QuelleArt.Fels, Pos = Karte.Auf(p), Dreh = r.Randf() * 3, Groesse = r.RandfRange(1.1f, 1.8f), Menge = 40 });
        }
        foreach (var (m, anz) in new[] { (new Vector3(-12, 0, 36), 5), (new Vector3(15, 0, 37), 5), (new Vector3(-22, 0, -40), 4) })
        {
            for (var k = 0; k < anz; k++)
            {
                var p = m + new Vector3(r.RandfRange(-3.5f, 3.5f), 0, r.RandfRange(-3, 3));
                S.Quellen.Add(new Quelle { Id = Id(), Art = QuelleArt.Busch, Pos = Karte.Auf(p), Dreh = r.Randf() * 3, Menge = 12 });
            }
        }
        S.Quellen.Add(new Quelle { Id = Id(), Art = QuelleArt.Ader, Pos = Karte.Auf(AeKarte.Ader), Menge = 40 });
    }

    // SPIELREGEL aus dem Bau (AEA-8 Abschnitt 6, angenommen Weisung AE-33 Antwort 2a): keine Baeume an Felskanten und auf dem Kamm.
    /// <summary>Am Steilhang (Felskante) waechst nichts, was man ernten soll: dort kommt kein Arbeiter hin.</summary>
    private bool Steil(Vector3 p)
    {
        var h = new[] { Karte.Boden(p.X - 1.5f, p.Z), Karte.Boden(p.X + 1.5f, p.Z), Karte.Boden(p.X, p.Z - 1.5f), Karte.Boden(p.X, p.Z + 1.5f), Karte.Boden(p.X, p.Z) };
        // auf dem Kamm des Hoehenzugs ist es oben flach, aber kein Weg fuehrt hinauf
        return h.Max() - h.Min() > 1.3f || AeKarte.Hoehenzug(p.X, p.Z) > 1.2f;
    }

    /// <summary>Freie Gassen fuer die Hauptwege (Lager - Bruecke - Vorposten - Pass), damit dort kein Wald steht.</summary>
    public static bool AufWeg(Vector3 p)
    {
        if (p.Z < 22 && p.Z > -2 && Mathf.Abs(p.X - Mathf.Lerp(1, AeKarte.BrueckeX, Mathf.Clamp((16 - p.Z) / 12, 0, 1))) < 3.5f)
        {
            return true;
        }
        return p.Z < -10 && p.Z > -40 && Mathf.Abs(p.X - 4) < 4;
    }

    public Person Neu(Beruf b, Vector3 p, int gruppe = -1)
    {
        var w = W.Leute[b];
        var pos = Wege.Naechster(Karte.Auf(p));
        if (pos == Vector3.Zero)
        {
            pos = Karte.Auf(p);
        }
        var m = new Person { Id = Id(), Beruf = b, Pos = pos, Leben = w.Leben, Halten = pos, Gruppe = gruppe, Blick = Mathf.Pi };
        S.Leute.Add(m);
        return m;
    }

    // ---------------- Speichern je Morgen
    public string Speichern() => JsonSerializer.Serialize(S, Json);

    public void MorgenSpeichern() => Morgen = Speichern();

    public void Laden(string text)
    {
        S = JsonSerializer.Deserialize<AeStand>(text, Json)!;
        Effekte.Clear();
        Wege.Weg("golem");
        foreach (var k in new List<string>(_hindernisseNamen))
        {
            Wege.Weg(k);
        }
        _hindernisseNamen.Clear();
        if (!S.GolemBesiegt)
        {
            Wege.Kreis("golem", AeKarte.Pass, 3.2f);
        }
        Wege.OhneBruecke();
        foreach (var g in S.Gebaeude)
        {
            Hindernis(g);
        }
        FelsenSperren();
        Backen();
        (GebaeudeGeaendert, QuellenGeaendert, NebelGeaendert) = (true, true, true);
    }

    /// <summary>Das Lager ist gefallen: der Abschnitt beginnt am letzten Morgen neu (Neustarts zaehlen zur Zeit).</summary>
    public void AmMorgenNeu()
    {
        if (Morgen is null)
        {
            return;
        }
        Laden(Morgen);
        Neustarts++;
        Ereignisse.Add(new("neustart", AeKarte.Lager));
    }

    private readonly HashSet<string> _hindernisseNamen = new(StringComparer.Ordinal);

    private void Hindernis(Gebaeude g)
    {
        var k = "g" + g.Id;
        var r = W.Gebaeude[g.Art].Radius;
        switch (g.Art)
        {
            case GebArt.Bruecke:
                if (g.Fertig)
                {
                    var (a, e) = Karte.BrueckenEnden();
                    Wege.Bruecke(a, e);
                }
                return;
            case GebArt.Tor:
                return;
            case GebArt.Palisade or GebArt.Steinmauer:
                Wege.Stueck(k, g.Pos, g.Dreh, 4.1f, 0.7f);
                break;
            default:
                var (mitte, halb) = Grundriss(g);
                Wege.Kreis(k, mitte, halb);
                if (!AlterGrundrissFuerProbe && Umrisse.TryGetValue(g.Art, out var u))
                {
                    var b = new Basis(Vector3.Up, g.Dreh);
                    for (var i = 0; i < u.Umrisse.Length; i++)
                    {
                        Wege.Hindernis($"{k}_{i}", [.. u.Umrisse[i].Select(e => g.Pos + (b * new Vector3(e.X, 0, e.Y)))]);
                        _hindernisseNamen.Add($"{k}_{i}");
                    }
                }
                break;
        }
        _hindernisseNamen.Add(k);
    }

    public void Backen()
    {
        if (Wege.Veraltet)
        {
            LetzteBackzeit = Wege.Backen();
            Protokoll?.Invoke($"WEGNETZ gebacken {LetzteBackzeit:0.0} ms");
        }
    }

    // ---------------- Abfragen
    public Person? Leut(int id) => S.Leute.Find(p => p.Id == id);

    public Gebaeude? Geb(int id) => S.Gebaeude.Find(g => g.Id == id);

    public Wesen? Wes(int id) => S.Wesen.Find(w => w.Id == id);

    public Quelle? Que(int id) => S.Quellen.Find(q => q.Id == id);

    public Gebaeude? Lager => S.Gebaeude.Find(g => g.Art is GebArt.Lager1 or GebArt.Lager2);

    /// <summary>Steht ein fertiger Uebungsplatz? Dann sind neue Wachen schneller ausgebildet und staerker.</summary>
    public bool Uebungsplatz => S.Gebaeude.Any(g => g.Art == GebArt.Uebungsplatz && g.Fertig);

    public float HoechstLeben(Person p) => W.Leute[p.Beruf].Leben * (p.Geuebt ? W.UebungBonus : 1);

    public int Plaetze => S.Gebaeude.Where(g => g.Fertig).Sum(g => W.Gebaeude[g.Art].Plaetze);

    public int Bewohner => S.Leute.Count(p => !Held(p.Beruf)) + S.Ausbildung.Count;

    public static bool Held(Beruf b) => b is Beruf.Kartografin or Beruf.Professor or Beruf.Techniker;

    public static bool Wache(Beruf b) => b is Beruf.Speer or Beruf.Armbrust;

    /// <summary>Wer einen Schattenriss angreifen kann: Wachen und die drei Forschenden (Arbeiter und Traeger nicht).</summary>
    public static bool Kaempfer(Beruf b) => Wache(b) || Held(b);

    public Person? HeldVon(Beruf b) => S.Leute.Find(p => p.Beruf == b);

    public float Hoehe(Vector3 p)
    {
        var bruecke = S.Gebaeude.Find(g => g.Art == GebArt.Bruecke && g.Fertig);
        if (bruecke is not null && Mathf.Abs(p.X - AeKarte.BrueckeX) < 1.5f)
        {
            var (a, e) = Karte.BrueckenEnden();
            var t = (p.Z - a.Z) / (e.Z - a.Z);
            if (t > -0.05f && t < 1.05f)
            {
                return Mathf.Max(Mathf.Lerp(a.Y, e.Y, Mathf.Clamp(t, 0, 1)), Karte.Boden(p.X, p.Z));
            }
        }
        return Karte.Boden(p.X, p.Z);
    }

    public Vector3 Auf(Vector3 p) => new(p.X, Hoehe(p), p.Z);

    /// <summary>
    /// Fliegende Wesen folgen dem Boden, nehmen die Schlucht von Ufer zu Ufer und steigen ueber Bruecke, Gelaender und Gebaeude hinweg.
    /// Steigung hoechstens 1,5: sie heben schon vor dem Hindernis ab und sinken erst dahinter.
    /// </summary>
    private Vector3 Flug(Vector3 p, Vector3 richtung)
    {
        if (AlterGrundrissFuerProbe)
        {
            return new(p.X, Mathf.Max(Hoehe(p), AeKarte.WasserHoehe), p.Z);
        }
        var y = FlugBoden(p);
        for (var d = 0.4f; d <= 4.8f; d += 0.4f)
        {
            y = Mathf.Max(y, Mathf.Max(FlugBoden(p + (richtung * d)), FlugBoden(p - (richtung * d))) - (d * 1.5f));
        }
        return new(p.X, y, p.Z);
    }

    /// <summary>Hoehe des Gelaenders ueber dem Belag (mit etwas Luft).</summary>
    private const float Gelaender = 1.3f;

    /// <summary>Was ein fliegendes Wesen an dieser Stelle mindestens unter sich haben muss.</summary>
    public float FlugBoden(Vector3 p)
    {
        var y = Mathf.Max(Karte.Boden(p.X, p.Z), AeKarte.WasserHoehe);
        var zf = AeKarte.Fluss(p.X);
        var t = (p.Z - (zf - 5.6f)) / 11.2f;
        if (t is > 0 and < 1)
        {
            y = Mathf.Max(y, Mathf.Lerp(Karte.Boden(p.X, zf - 5.6f), Karte.Boden(p.X, zf + 5.6f), t));
        }
        if (Mathf.Abs(p.X - AeKarte.BrueckeX) < 2 && S.Gebaeude.Exists(g => g.Art == GebArt.Bruecke))
        {
            var (a, e) = Karte.BrueckenEnden();
            var u = (p.Z - a.Z) / (e.Z - a.Z);
            if (u is > -0.1f and < 1.1f)
            {
                y = Mathf.Max(y, Mathf.Lerp(a.Y, e.Y, Mathf.Clamp(u, 0, 1)) + Gelaender);
            }
        }
        foreach (var g in S.Gebaeude)
        {
            if (Umrisse.TryGetValue(g.Art, out var m) && Flach(g.Pos, p) < 9 && Abstand(g, p) < 0.5f)
            {
                y = Mathf.Max(y, g.Pos.Y + m.Hoehe + 0.1f);
            }
        }
        return y;
    }

    /// <summary>Lichtquellen (Ort, Radius) der Nacht; tagsueber ist alles hell.</summary>
    public IEnumerable<(Vector3 P, float R)> Lichter()
    {
        foreach (var g in S.Gebaeude)
        {
            if (!g.Fertig)
            {
                continue;
            }
            if (g.Art is GebArt.Lager1 or GebArt.Lager2)
            {
                yield return (g.Pos, W.LichtRadiusLagerfeuer);
            }
            else if (g.Art == GebArt.Leuchtfeuer && (g.Brennt || !IstNacht))
            {
                yield return (g.Pos, W.LichtRadiusLeuchtfeuer);
            }
            else if (g.Art == GebArt.Vorposten)
            {
                yield return (g.Pos, W.LichtRadiusVorposten);
            }
            else if (g.Art == GebArt.Laternenpfahl)
            {
                yield return (g.Pos, W.LichtRadiusLaternenpfahl);
            }
        }
        if (S.AhnensteinBesetzt)
        {
            yield return (Karte.Auf(AeKarte.Ahnenstein), 6);
        }
        foreach (var p in S.Leute)
        {
            if (p.Beruf == Beruf.Laterne && !p.Umgefallen)
            {
                yield return (p.Pos, W.LichtRadiusLaterne);
            }
        }
    }

    public bool ImLicht(Vector3 p)
    {
        foreach (var (q, r) in Lichter())
        {
            if (Flach(p, q) < r)
            {
                return true;
            }
        }
        return false;
    }

    public static float Flach(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    // Nico TP1 (27.12.2026): der Golem wird verwundbar, sobald beide Risse zu sind (vorher zusaetzlich erst ab Tag 3; das war im Spiel nicht zu sehen)
    public bool Verwundbar(Wesen w) => w.Art != WesenArt.Golem || S.Risse.All(r => r.Versiegelt);

    public int[] Bedarf(Gebaeude g)
    {
        var k = W.Gebaeude[g.Art].Kosten;
        return [.. k.Select((v, i) => v - g.Geliefert[i] - g.Unterwegs[i])];
    }

    public float Geliefert(Gebaeude g)
    {
        var k = W.Gebaeude[g.Art].Kosten;
        var summe = k.Sum();
        return summe == 0 ? 1 : (float)g.Geliefert.Sum() / summe;
    }

    // ---------------- Bauen
    /// <summary>Warum hier nicht gebaut werden kann (null = es geht).</summary>
    public string? Bauverbot(GebArt art, Vector3 p)
    {
        if (art == GebArt.Bruecke)
        {
            return !S.BrueckePlan ? "Bauplan fehlt (Runenstein am Fluss lesen)" : S.Gebaeude.Any(g => g.Art == GebArt.Bruecke) ? "Die Bruecke ist schon geplant" : null;
        }
        if (art == GebArt.Lager2)
        {
            return Lager is { Art: GebArt.Lager1, Fertig: true } ? null : "Erst das Zeltlager fertig bauen";
        }
        if (!Karte.AufKarte(p) || Karte.ImFluss(p, 1.2f))
        {
            return "Hier kann man nicht bauen";
        }
        if (!Erkundet(p))
        {
            return "Noch nicht erkundet";
        }
        var r = W.Gebaeude[art].Radius;
        if (art is GebArt.Wachturm or GebArt.Balliste && Lager?.Art != GebArt.Lager2)
        {
            return $"{AeOberflaeche.GebName(art)} erst mit dem Holzlager";
        }
        if (art == GebArt.Kristallgrube && !S.Quellen.Any(q => q.Art == QuelleArt.Ader && q.Menge > 0 && Flach(q.Pos, p) < 10))
        {
            return "Kristallgrube nur bei der Kristallader";
        }
        if (art == GebArt.Fischer && Mathf.Abs(p.Z - AeKarte.Fluss(p.X)) > 8)
        {
            return "Fischer nur am Ufer";
        }
        if (art == GebArt.Vorposten && (HeldVon(Beruf.Kartografin) is not { Umgefallen: false } k || Flach(k.Pos, p) > 14))
        {
            return "Vorposten nur dort, wo die Kartografin steht";
        }
        var hoehen = new[] { Karte.Boden(p.X - r, p.Z), Karte.Boden(p.X + r, p.Z), Karte.Boden(p.X, p.Z - r), Karte.Boden(p.X, p.Z + r), Karte.Boden(p.X, p.Z) };
        if (hoehen.Max() - hoehen.Min() > Mathf.Max(1.2f, r * 0.5f))
        {
            return "Zu steil";
        }
        foreach (var g in S.Gebaeude)
        {
            if (g.Art != GebArt.Bruecke && Flach(g.Pos, p) < r + W.Gebaeude[g.Art].Radius - (Mauer(art) && (Mauer(g.Art) || g.Art == GebArt.Tor) ? 1.5f : 0.2f))
            {
                return "Kein Platz";
            }
        }
        foreach (var q in S.Quellen)
        {
            // ein leer gepflueckter Busch steht noch da und traegt nach 25 s wieder: auf ihm wird nie gebaut
            if ((q.Art == QuelleArt.Busch || (q.Art != QuelleArt.Baum && q.Menge > 0)) && Flach(q.Pos, p) < r + 1)
            {
                return "Kein Platz";
            }
        }
        if (AufWeg(p) && art is not (GebArt.Leuchtfeuer or GebArt.Laternenpfahl or GebArt.Balliste or GebArt.Steinmauer or GebArt.Palisade or GebArt.Tor or GebArt.Vorposten or GebArt.Wachturm))
        {
            return "Hier führt der Weg entlang";
        }
        if (Flach(p, AeKarte.Pass) < 6 || Flach(p, AeKarte.Obelisk) < 7 || Flach(p, AeKarte.Runenstein) < 2.5f || Flach(p, AeKarte.Ahnenstein) < 2.5f)
        {
            return "Kein Platz";
        }
        return null;
    }

    public Gebaeude? Bauplan(GebArt art, Vector3 p, float dreh, bool pruefen = true)
    {
        if (art == GebArt.Bruecke)
        {
            var (a, e) = Karte.BrueckenEnden();
            p = (a + e) / 2;
        }
        if (pruefen && Bauverbot(art, p) is not null)
        {
            return null;
        }
        if (art == GebArt.Lager2)
        {
            var alt = Lager!;
            alt.Art = GebArt.Lager2;
            alt.Fertig = false;
            alt.Fortschritt = 0;
            alt.Geliefert = AeWerte.Voll([]);
            alt.Unterwegs = AeWerte.Voll([]);
            // das Holzlager steht anders als die Zelte: Boden neu sperren, wer darauf steht, tritt zur Seite
            OhneHindernis(alt);
            Hindernis(alt);
            Backen();
            Wegschieben(alt);
            GebaeudeGeaendert = true;
            return alt;
        }
        var g = new Gebaeude { Id = Id(), Art = art, Pos = art == GebArt.Bruecke ? p : Karte.Auf(p), Dreh = dreh, Leben = W.Gebaeude[art].Leben * 0.3f };
        // Baeume auf dem Bauplatz werden geraeumt
        var r = W.Gebaeude[art].Radius;
        S.Quellen.RemoveAll(q => q.Art == QuelleArt.Baum && Flach(q.Pos, g.Pos) < r + 0.8f && art != GebArt.Bruecke);
        S.Gebaeude.Add(g);
        Hindernis(g);
        Backen();
        Wegschieben(g);
        (GebaeudeGeaendert, QuellenGeaendert) = (true, true);
        Ereignisse.Add(new("bauplan", g.Pos));
        return g;
    }

    /// <summary>Wer auf dem neuen Bauplatz steht, tritt zur Seite (sonst steckt er im Gebaeude, sobald es waechst).</summary>
    private void Wegschieben(Gebaeude g)
    {
        if (g.Art == GebArt.Bruecke)
        {
            return;
        }
        var (mitte, r) = Grundriss(g);
        foreach (var p in S.Leute.Where(p => !p.Umgefallen && Belegt(g, p.Pos, 0.5f)))
        {
            p.Pos = Heraus(p.Pos);
            p.Weg = [];
        }
        foreach (var w in S.Wesen.Where(w => !W.Wesen[w.Art].Fliegt && Belegt(g, w.Pos, 0.5f)))
        {
            w.Pos = Heraus(w.Pos);
            w.Weg = [];
        }

        Vector3 Heraus(Vector3 p)
        {
            var weg = p - mitte;
            weg.Y = 0;
            weg = weg.LengthSquared() < 0.01f ? Vector3.Back : weg.Normalized();
            var d = Mathf.Max(r + 0.6f, Flach(p, mitte));
            while (Belegt(g, mitte + (weg * d), 0.6f))
            {
                d += 0.1f;
            }
            return Auf(mitte + (weg * d));
        }
    }

    /// <summary>Kreis, den das Gebaeude im Wegnetz sperrt (Mitte, Halbmesser); gilt auch fuer die Probe "nichts steckt".</summary>
    public (Vector3 Mitte, float Radius) Grundriss(Gebaeude g) => g.Art switch
    {
        GebArt.Lager1 or GebArt.Lager2 => (g.Pos + (new Basis(Vector3.Up, g.Dreh) * new Vector3(0, 0, 3)), 2.6f),
        GebArt.Palisade or GebArt.Steinmauer => (g.Pos, 0.35f),
        GebArt.Bruecke or GebArt.Tor => (g.Pos, 0),
        _ => (g.Pos, W.Gebaeude[g.Art].Radius * 0.8f),
    };

    public static bool Mauer(GebArt a) => a is GebArt.Palisade or GebArt.Steinmauer;

    /// <summary>Palisade oder Steinmauer als Linie von a nach b, in Stuecken zu 4 m.</summary>
    public int PalisadenLinie(Vector3 a, Vector3 b, GebArt art = GebArt.Palisade)
    {
        var d = b - a;
        d.Y = 0;
        var n = Math.Max(1, (int)Mathf.Round(d.Length() / 4));
        var dreh = Mathf.Atan2(-d.Z, d.X);
        var gesetzt = 0;
        for (var i = 0; i < n; i++)
        {
            var p = a + (d * ((i + 0.5f) / n));
            if (Bauplan(art, p, dreh) is not null)
            {
                gesetzt++;
            }
        }
        return gesetzt;
    }

    public void Abbrechen(Gebaeude g)
    {
        if (g.Fertig || g.Art is GebArt.Lager1 or GebArt.Lager2)
        {
            return;
        }
        for (var i = 0; i < AeWerte.Waren; i++)
        {
            S.Vorrat[i] += g.Geliefert[i];
        }
        Entfernen(g);
    }

    public static bool Abreissbar(Gebaeude g) => g.Fertig && g.Art is not (GebArt.Lager1 or GebArt.Lager2 or GebArt.Bruecke);

    /// <summary>Fertiges Gebaeude abreissen: die Haelfte des Materials kommt zurueck, der Platz wird frei.</summary>
    public void Abreissen(Gebaeude g)
    {
        if (!Abreissbar(g))
        {
            return;
        }
        var kosten = W.Gebaeude[g.Art].Kosten;
        for (var i = 0; i < AeWerte.Waren; i++)
        {
            S.Vorrat[i] += kosten[i] / 2;
        }
        Entfernen(g);
    }

    private void OhneHindernis(Gebaeude g)
    {
        foreach (var k in _hindernisseNamen.Where(k => k == "g" + g.Id || k.StartsWith($"g{g.Id}_", StringComparison.Ordinal)).ToList())
        {
            Wege.Weg(k);
            _hindernisseNamen.Remove(k);
        }
    }

    private void Entfernen(Gebaeude g)
    {
        foreach (var p in S.Leute.Where(p => p.Huette == g.Id))
        {
            p.Huette = -1;
            if (p.Tun is Tun.Sammelt or Tun.Fischt or Tun.Werkelt)
            {
                p.Tun = Tun.Steht;
            }
        }
        S.Gebaeude.Remove(g);
        OhneHindernis(g);
        Backen();
        GebaeudeGeaendert = true;
    }

    // ---------------- Leute anwerben und Helden zurueckrufen
    public string? Anwerben(Beruf b)
    {
        var w = W.Leute[b];
        var anzahl = Wache(b) ? 3 : 1;
        if (Lager is not { Fertig: true })
        {
            return "Erst das Lager bauen";
        }
        if (Bewohner + anzahl > Plaetze)
        {
            return "Kein Platz im Lager (Zelte bauen)";
        }
        if (!Bezahlen(w.Kosten))
        {
            return "Zu wenig Vorrat";
        }
        // eine Bestellung = ein Trupp. Vorher bekam jede Wache beim Fertigwerden eine eigene Nummer (sie kommen nacheinander), ein Klick
        // waehlte darum nur eine statt drei (gefunden mit der Knopf-Probe, AE-64)
        var gruppe = Wache(b) ? Id() : -1;
        for (var i = 0; i < anzahl; i++)
        {
            S.Ausbildung.Add((b, Wache(b) && Uebungsplatz ? 4 + (i * 0.5f) : 8 + i, gruppe));
        }
        return null;
    }

    public int[] RueckrufKosten() => [.. W.RueckrufKosten.Select(k => (int)Mathf.Ceil(k * Mathf.Pow(1 + W.RueckrufAufschlag, S.Rueckrufe)))];

    public string? Zurueckrufen(Person held)
    {
        if (!held.Umgefallen || held.Rueckruf >= 0)
        {
            return "Steht schon";
        }
        if (!Bezahlen(RueckrufKosten()))
        {
            return "Zu wenig Vorrat";
        }
        S.Rueckrufe++;
        held.Rueckruf = W.RueckrufSekunden;
        return null;
    }

    public bool Bezahlen(int[] k)
    {
        if (k.Where((v, i) => S.Vorrat[i] < v).Any())
        {
            return false;
        }
        for (var i = 0; i < AeWerte.Waren; i++)
        {
            S.Vorrat[i] -= k[i];
        }
        return true;
    }

    // ---------------- Befehle
    /// <summary>Befehl an ausgewaehlte Leute: Ziel ist eine Quelle, ein Gebaeude, ein Wesen, ein Fund oder ein Ort.</summary>
    public void Befehl(IEnumerable<Person> leute, Vector3 ort, Quelle? q = null, Gebaeude? g = null, Wesen? w = null, Fund? f = null, Riss? riss = null)
    {
        var liste = leute.Where(p => !p.Umgefallen).ToList();
        riss = riss is { Versiegelt: false } && !RissAngriffAusFuerProbe ? riss : null;
        var i = 0;
        foreach (var p in liste)
        {
            p.Arbeit = 0;
            AblegenWennUnterwegs(p);
            if (w is not null && w.Leben > 0)
            {
                (p.Tun, p.Ziel) = (Tun.Kaempft, w.Id);
            }
            else if (riss is not null && Kaempfer(p.Beruf))
            {
                // im Kreis um den Riss, damit nicht alle auf einem Punkt stehen
                var ring = new Vector3(Mathf.Cos(i * 2.4f), 0, Mathf.Sin(i * 2.4f)) * 2.6f;
                (p.Tun, p.Ziel, p.Halten) = (Tun.Zerstoert, S.Risse.IndexOf(riss), Wege.Naechster(riss.Pos + ring));
                Gehe(p, p.Halten);
            }
            else if (f is not null && p.Beruf == Beruf.Professor && !f.Gelesen)
            {
                (p.Tun, p.Ziel) = (Tun.Liest, f.Id);
                Gehe(p, f.Pos);
            }
            else if (p.Huette >= 0 && Geb(p.Huette) is { } eigene && !(g is not null && g.Fertig && g != eigene && Huette(g.Art) && g.Arbeiter < 0))
            {
                // Nico TP1 (27.12.2026): wer einer Huette zugeteilt ist, bleibt dort fest wie bei Siedler. Bauen oder Sammeln anderswo
                // nimmt ihn nicht weg; er geht zurueck an seine Arbeit. Nur eine andere freie Huette oder Abbrechen loest ihn.
                ZurHuette(p, eigene);
            }
            else if (q is not null && p.Beruf == Beruf.Arbeiter && q.Menge > 0)
            {
                (p.Tun, p.Ziel, p.Huette) = (Tun.Sammelt, q.Id, -1);
                Gehe(p, q.Pos);
            }
            else if (g is not null && !g.Fertig && p.Beruf is Beruf.Arbeiter or Beruf.Techniker)
            {
                (p.Tun, p.Ziel) = (Tun.Baut, g.Id);
                Gehe(p, g.Pos);
            }
            else if (g is not null && g.Fertig && p.Beruf == Beruf.Arbeiter && Huette(g.Art) && g.Arbeiter < 0)
            {
                Zuteilen(p, g);
            }
            else
            {
                // Aufstellung: mehrere Leute verteilen sich im Kreis um den Zielort
                var ring = liste.Count == 1 ? Vector3.Zero : new Vector3(Mathf.Cos(i * 2.4f), 0, Mathf.Sin(i * 2.4f)) * (0.9f + (0.35f * Mathf.Sqrt(i)));
                p.Tun = Tun.Geht;
                p.Halten = ort + ring;
                Gehe(p, ort + ring);
            }
            i++;
        }
    }

    public void ObeliskBefehl(IEnumerable<Person> leute)
    {
        foreach (var p in leute.Where(p => !p.Umgefallen))
        {
            p.Tun = Tun.Geht;
            p.Halten = AeKarte.Obelisk + new Vector3(0, 0, 4);
            Gehe(p, p.Halten);
        }
    }

    public static bool Huette(GebArt a) => a is GebArt.Holzfaeller or GebArt.Steinbruch or GebArt.Sammler or GebArt.Fischer or GebArt.Kristallgrube || Handwerk(a);

    /// <summary>Hier wird am Haus selbst gearbeitet (nichts gesammelt).</summary>
    public static bool Handwerk(GebArt a) => a is GebArt.Saegewerk or GebArt.Schmiede or GebArt.Acker or GebArt.Foerster;

    /// <summary>Den festen Arbeiter eines Gebaeudes wieder freigeben (Knopf am Gebaeude).</summary>
    public void Freigeben(Gebaeude g)
    {
        if (Leut(g.Arbeiter) is { } p && p.Huette == g.Id)
        {
            (p.Huette, p.Ziel, p.Tun, p.Halten) = (-1, -1, Tun.Steht, p.Pos);
        }
        g.Arbeiter = -1;
        g.Gesperrt = true;
    }

    private void AblegenWennUnterwegs(Person p)
    {
        if (p.Tun == Tun.Traegt && p.Ziel >= 0 && Geb(p.Ziel) is { } g && p.Last is { } last)
        {
            g.Unterwegs[(int)last] -= p.Menge;
            if (p.Stufe == 1)
            {
                S.Vorrat[(int)last] += p.Menge;
            }
            (p.Last, p.Menge) = (null, 0);
        }
        if (HuetteLoesenFuerProbe && p.Huette >= 0 && Geb(p.Huette) is { } h && h.Arbeiter == p.Id)
        {
            // alter Stand (TP1): jeder neue Befehl und jede Abwehr loeste den Arbeiter von seiner Huette
            h.Arbeiter = -1;
            p.Huette = -1;
        }
    }

    /// <summary>Nur fuer die Gegenproben im echten Spiel (<see cref="AeSpielprobe"/>): alter Stand von TP1.</summary>
    public bool HuetteLoesenFuerProbe { get; set; }

    public bool RissAngriffAusFuerProbe { get; set; }

    /// <summary>Nur fuer die Vorbereitung der Proben: eine voll belieferte Baustelle fertig stellen.</summary>
    public void FertigFuerProbe(Gebaeude g) => Fertig(g);

    /// <summary>Arbeiter fest an eine Huette binden (eine alte Huette wird frei).</summary>
    public void Zuteilen(Person p, Gebaeude g)
    {
        if (p.Huette >= 0 && Geb(p.Huette) is { } alt && alt.Arbeiter == p.Id)
        {
            alt.Arbeiter = -1;
        }
        (g.Arbeiter, g.Gesperrt) = (p.Id, false);
        p.Huette = g.Id;
        ZurHuette(p, g);
    }

    private void ZurHuette(Person p, Gebaeude h)
    {
        (p.Tun, p.Ziel, p.Takt) = (h.Art == GebArt.Fischer ? Tun.Fischt : Handwerk(h.Art) ? Tun.Werkelt : Tun.Sammelt, -1, 0);
        Gehe(p, h.Pos);
    }

    /// <summary>
    /// Wie bei Siedler: eine fertige Huette ohne Arbeiter holt sich einen freien, der gerade nichts tut. Einer bleibt immer frei zum Bauen.
    /// </summary>
    private void HuettenBesetzen()
    {
        foreach (var g in S.Gebaeude.Where(g => g.Fertig && Huette(g.Art) && g.Arbeiter < 0 && !g.Gesperrt))
        {
            var frei = S.Leute.Where(p => p.Beruf == Beruf.Arbeiter && !p.Umgefallen && p.Huette < 0).ToList();
            if (frei.Count < 2)
            {
                return;
            }
            var wer = frei.Where(p => p.Tun == Tun.Steht).OrderBy(p => Flach(p.Pos, g.Pos)).FirstOrDefault();
            if (wer is null)
            {
                return;
            }
            Zuteilen(wer, g);
            Feldbuch($"{AeOberflaeche.GebName(g.Art)}: ein Arbeiter ist jetzt fest dort.");
        }
    }

    /// <summary>Alle ausser den Wachen gehen ins naechste Licht.</summary>
    public void AlleInsLicht()
    {
        foreach (var p in S.Leute.Where(p => !Wache(p.Beruf) && !p.Umgefallen))
        {
            AblegenWennUnterwegs(p);
            var ziel = NaechstesLicht(p.Pos);
            p.Tun = Tun.Geht;
            p.Halten = ziel + new Vector3(Mathf.Sin(p.Id * 1.7f), 0, Mathf.Cos(p.Id * 1.7f)) * 2.5f;
            Gehe(p, p.Halten);
        }
    }

    public Vector3 NaechstesLicht(Vector3 p)
    {
        var best = Lager?.Pos ?? AeKarte.Lager;
        var bd = float.MaxValue;
        foreach (var (q, _) in Lichter())
        {
            var d = Flach(p, q);
            if (d < bd && Wege.Erreichbar(p, q, 4))
            {
                (best, bd) = (q, d);
            }
        }
        return best;
    }

    private void Gehe(Person p, Vector3 ziel)
    {
        p.ZielPos = ziel;
        p.Weg = Wege.Suche(p.Pos, Karte.Auf(ziel));
        p.WegNr = 0;
        p.WegVersion = Wege.Version;
        p.Laeuft = p.Weg.Length > 0;
    }

    // ---------------- Faehigkeiten der Helden
    public string? Spaehen(Vector3 ziel)
    {
        var k = HeldVon(Beruf.Kartografin);
        if (k is null || k.Umgefallen)
        {
            return "Die Kartografin ist nicht da";
        }
        if (k.Faehigkeit > 0)
        {
            return $"Noch {k.Faehigkeit:0} s";
        }
        if (Flach(k.Pos, ziel) > 45)
        {
            return "Zu weit weg";
        }
        Aufdecken(ziel, W.SpaehenRadius);
        k.Faehigkeit = W.SpaehenTakt;
        Ereignisse.Add(new("spaehen", ziel));
        return null;
    }

    public string? Reparieren()
    {
        var t = HeldVon(Beruf.Techniker);
        if (t is null || t.Umgefallen)
        {
            return "Der Techniker ist nicht da";
        }
        if (t.Faehigkeit > 0)
        {
            return $"Noch {t.Faehigkeit:0} s";
        }
        var gs = S.Gebaeude.Where(g => g.Fertig && Flach(g.Pos, t.Pos) < 10).ToList();
        if (gs.Count == 0)
        {
            return "Kein Gebäude in der Nähe";
        }
        foreach (var g in gs)
        {
            g.Leben = Mathf.Min(W.Gebaeude[g.Art].Leben, g.Leben + (W.Gebaeude[g.Art].Leben * 0.4f));
        }
        t.Faehigkeit = W.ReparierenTakt;
        Ereignisse.Add(new("reparieren", t.Pos));
        return null;
    }

    // ---------------- Nebel
    public bool Erkundet(Vector3 p)
    {
        var (i, j) = NebelFeld(p);
        return S.Erkundet[(j * Nebel) + i] > 0;
    }

    public static (int I, int J) NebelFeld(Vector3 p)
    {
        var i = (int)((p.X - AeKarte.X0) / (AeKarte.X1 - AeKarte.X0) * Nebel);
        var j = (int)((p.Z - AeKarte.Z0) / (AeKarte.Z1 - AeKarte.Z0) * Nebel);
        return (Math.Clamp(i, 0, Nebel - 1), Math.Clamp(j, 0, Nebel - 1));
    }

    public void Aufdecken(Vector3 p, float r)
    {
        var fx = (AeKarte.X1 - AeKarte.X0) / Nebel;
        var fz = (AeKarte.Z1 - AeKarte.Z0) / Nebel;
        var (ci, cj) = NebelFeld(p);
        var ri = (int)(r / fx) + 1;
        var rj = (int)(r / fz) + 1;
        for (var j = Math.Max(0, cj - rj); j <= Math.Min(Nebel - 1, cj + rj); j++)
        {
            for (var i = Math.Max(0, ci - ri); i <= Math.Min(Nebel - 1, ci + ri); i++)
            {
                var x = AeKarte.X0 + ((i + 0.5f) * fx);
                var z = AeKarte.Z0 + ((j + 0.5f) * fz);
                var d = new Vector2(x - p.X, z - p.Z).Length();
                if (d < r)
                {
                    var wert = (byte)Mathf.Clamp(255 * Mathf.Clamp((r - d) / 3, 0, 1), 0, 255);
                    var k = (j * Nebel) + i;
                    if (wert > S.Erkundet[k])
                    {
                        S.Erkundet[k] = wert;
                        NebelGeaendert = true;
                    }
                }
            }
        }
    }

    private float _sichtTakt;

    private void Sicht(bool sofort = false)
    {
        _sichtTakt -= Schritt;
        if (!sofort && _sichtTakt > 0)
        {
            return;
        }
        _sichtTakt = 0.5f;
        foreach (var p in S.Leute)
        {
            if (!p.Umgefallen)
            {
                Aufdecken(p.Pos, W.Leute[p.Beruf].Sicht);
            }
        }
        foreach (var g in S.Gebaeude.Where(g => g.Fertig))
        {
            Aufdecken(g.Pos, g.Art is GebArt.Vorposten or GebArt.Wachturm ? 16 : 8);
        }
    }

    // ---------------- Feldbuch
    public void Feldbuch(string text)
    {
        S.Feldbuch.Add($"Tag {Tag}: {text}");
        Ereignisse.Add(new("feldbuch", Vector3.Zero));
    }

    // ================= ein Schritt =================
    public void Schritt1()
    {
        if (S.Sieg || S.Niederlage)
        {
            return;
        }
        foreach (var p in S.Leute)
        {
            p.Zeigen.Merken(p.Pos, p.Blick, p.Phase, p.Takt);
        }
        foreach (var w in S.Wesen)
        {
            w.Zeigen.Merken(w.Pos, w.Blick, w.Phase, w.Takt);
        }
        var warNacht = IstNacht;
        var tag = Tag;
        S.Zeit += Schritt;
        if (!warNacht && IstNacht)
        {
            NachtBeginnt();
        }
        if (warNacht && !IstNacht)
        {
            MorgenBeginnt();
        }
        else if (Tag != tag)
        {
            MorgenBeginnt();
        }
        Effekte.RemoveAll(e => e.Bis < S.Zeit);
        Ausbilden();
        Spawnen();
        RisseSchritt();
        foreach (var p in S.Leute.ToList())
        {
            Leute(p);
        }
        Trennen();
        foreach (var w in S.Wesen.ToList())
        {
            WesenSchritt(w);
        }
        foreach (var g in S.Gebaeude.ToList())
        {
            GebSchritt(g);
        }
        Quellenschritt();
        Wachsen();
        if (!HuetteLoesenFuerProbe && Mathf.PosMod(S.Zeit, 2f) < Schritt)
        {
            HuettenBesetzen();
        }
        Siegel();
        Obelisk();
        Sicht();
        if (Lager is { } l && l.Leben <= 0)
        {
            S.Niederlage = true;
            Ereignisse.Add(new("niederlage", l.Pos));
            Protokoll?.Invoke($"NIEDERLAGE Tag {Tag} Nacht {IstNacht} Zeit {S.Zeit:0}");
        }
    }

    private void NachtBeginnt()
    {
        S.Nacht++;
        // Leuchtfeuer verbrennen je Nacht einen Lichtkristall, die naechsten am Lager zuerst
        foreach (var g in S.Gebaeude.Where(g => g.Art == GebArt.Leuchtfeuer && g.Fertig).OrderBy(g => Flach(g.Pos, AeKarte.Lager)))
        {
            g.Brennt = S.Vorrat[(int)Gut.Kristall] > 0;
            if (g.Brennt)
            {
                S.Vorrat[(int)Gut.Kristall]--;
            }
        }
        RisseAmAbend();
        var n = Math.Min(S.Nacht, 2);
        var staerke = 1 + (0.5f * Math.Max(0, S.Nacht - 2));
        for (var k = 0; k < W.Wellen.Count; k++)
        {
            var w = W.Wellen[k];
            if (w.Nacht != n)
            {
                continue;
            }
            var anz = (int)Mathf.Ceil(w.Anzahl * staerke);
            for (var i = 0; i < anz; i++)
            {
                S.Plan.Add((k, i, S.Zeit + w.Ab + (i * w.Abstand / staerke)));
            }
        }
        Ereignisse.Add(new("nacht", Vector3.Zero));
        Protokoll?.Invoke($"NACHT {S.Nacht} beginnt, Wesen geplant {S.Plan.Count}, Leuchtfeuer an {S.Gebaeude.Count(g => g.Brennt)}");
    }

    private void MorgenBeginnt()
    {
        RisseAmMorgen();
        S.Plan.Clear();
        var zerfallen = S.Wesen.RemoveAll(w => w.Art != WesenArt.Golem);
        foreach (var g in S.Gebaeude)
        {
            g.Brennt = false;
        }
        var essen = S.Leute.Count;
        if (S.Vorrat[(int)Gut.Nahrung] >= essen)
        {
            S.Vorrat[(int)Gut.Nahrung] -= essen;
        }
        else
        {
            S.Vorrat[(int)Gut.Nahrung] = 0;
            foreach (var p in S.Leute)
            {
                p.Mut = Mathf.Max(0, p.Mut - 40);
            }
            Feldbuch("Zu wenig Nahrung: alle haben Hunger, der Mut sinkt.");
        }
        // Weisung AE-44 Fund 4: Anzahl im Klartext, nur wenn ueberhaupt Wesen zerfallen (vorher „(0)“)
        Feldbuch(zerfallen switch
        {
            0 => "Morgen. Die Nacht ist vorbei, kein Wesen ist mehr übrig.",
            1 => "Morgen. Ein Wesen zerfällt im ersten Licht.",
            _ => $"Morgen. {zerfallen} Wesen zerfallen im ersten Licht.",
        });
        Ereignisse.Add(new("morgen", Vector3.Zero));
        Protokoll?.Invoke($"MORGEN Tag {Tag} Zeit {S.Zeit:0} Leute {S.Leute.Count} Vorrat {string.Join(",", S.Vorrat)}");
        if (Tag >= 2 && !S.GolemBesiegt && S.Risse.Any(r => !r.Versiegelt))
        {
            Feldbuch("Der Golem am Pass ist noch unverwundbar, solange ein Schattenriss offen ist. Kämpfer können einen Riss zerstören.");
        }
        MorgenSpeichern();
    }

    private void Spawnen()
    {
        for (var k = S.Plan.Count - 1; k >= 0; k--)
        {
            var (welle, nr, wann) = S.Plan[k];
            if (wann > S.Zeit)
            {
                continue;
            }
            S.Plan.RemoveAt(k);
            var w = W.Wellen[welle];
            Vector3 ort;
            if (w.Von == "Wald")
            {
                ort = nr % 2 == 0 ? new Vector3(-40, 0, 48) : new Vector3(40, 0, -50);
            }
            else
            {
                var riss = S.Risse.Find(r => r.Name == w.Von)!;
                if (riss.Versiegelt)
                {
                    continue;
                }
                ort = riss.Pos;
            }
            var p = ort + new Vector3(Mathf.Sin(nr * 2.3f) * 2, 0, Mathf.Cos(nr * 1.7f) * 2);
            var art = W.Wesen[w.Art];
            var wesen = new Wesen { Id = Id(), Art = w.Art, Pos = art.Fliegt ? Flug(p, Vector3.Zero) : Wege.Naechster(Karte.Auf(p)), Leben = art.Leben, Phase = nr };
            S.Wesen.Add(wesen);
            Zaehlen($"Erschienen {w.Art} {w.Von}", 1);
        }
    }

    /// <summary>Zaehler fuer die Probe (was erschien, wer wem wie viel Schaden machte); die Probe liest und leert sie jeden Morgen.</summary>
    public Dictionary<string, float> Statistik { get; } = [];

    private void Zaehlen(string was, float wie) => Statistik[was] = Statistik.GetValueOrDefault(was) + wie;

    private void Ausbilden()
    {
        for (var i = 0; i < S.Ausbildung.Count; i++)
        {
            var (b, rest, trupp) = S.Ausbildung[i];
            S.Ausbildung[i] = (b, rest - Schritt, trupp);
        }
        var fertig = S.Ausbildung.Where(a => a.Bleibt <= 0).ToList();
        if (fertig.Count == 0)
        {
            return;
        }
        S.Ausbildung.RemoveAll(a => a.Bleibt <= 0);
        var lager = Lager!;
        foreach (var (b, _, gruppe) in fertig)
        {
            var p = Neu(b, lager.Pos + new Vector3(Mathf.Sin(S.Zeit) * 3, 0, -4), gruppe);
            if (Wache(b) && Uebungsplatz)
            {
                p.Geuebt = true;
                p.Leben = HoechstLeben(p);
            }
            Ereignisse.Add(new("angeworben", p.Pos));
        }
    }

    // ---------------- Leute
    private float Kraft(Person p) => p.Mut < W.MutSchwach ? 0.5f : 1;

    private void Leute(Person p)
    {
        if (p.Umgefallen)
        {
            if (p.Rueckruf >= 0)
            {
                p.Rueckruf -= Schritt;
                if (p.Rueckruf < 0)
                {
                    p.Umgefallen = false;
                    p.Leben = HoechstLeben(p);
                    p.Mut = 100;
                    p.Pos = Wege.Naechster(Lager!.Pos + new Vector3(0, 0, -3));
                    p.Tun = Tun.Steht;
                    p.Halten = p.Pos;
                    Ereignisse.Add(new("zurueck", p.Pos));
                    Feldbuch($"{Name(p.Beruf)} ist am Lagerfeuer wieder auf den Beinen.");
                }
            }
            return;
        }
        if (p.Faehigkeit > 0)
        {
            p.Faehigkeit -= Schritt;
        }
        if (p.Verlangsamt > 0)
        {
            p.Verlangsamt -= Schritt;
        }
        MutSchritt(p);
        var lw = W.Leute[p.Beruf];
        // Abwehr: wer angegriffen wird oder ein Wesen in Reichweite hat, wehrt sich (Wachen suchen aktiv)
        if (p.Tun != Tun.Kaempft && p.Tun != Tun.Flieht)
        {
            var such = Wache(p.Beruf) ? (p.Beruf == Beruf.Armbrust ? 13f : 10f) : 2.2f;
            var w = NaechstesWesen(p.Pos, such, nurVerwundbar: true);
            if (w is not null && (Wache(p.Beruf) || Flach(w.Pos, p.Pos) < 2.2f))
            {
                AblegenWennUnterwegs(p);
                (p.Tun, p.Ziel) = (Tun.Kaempft, w.Id);
            }
        }
        switch (p.Tun)
        {
            case Tun.Steht:
                AutoArbeit(p);
                break;
            case Tun.Geht:
            case Tun.Flieht:
                if (Laufen(p, p.Halten, 0.4f))
                {
                    p.Tun = Tun.Steht;
                }
                break;
            case Tun.Sammelt:
                Sammeln(p);
                break;
            case Tun.Fischt:
                Fischen(p);
                break;
            case Tun.Werkelt:
                Werkeln(p);
                break;
            case Tun.Baut:
                Bauen(p);
                break;
            case Tun.Traegt:
                Tragen(p);
                break;
            case Tun.Kaempft:
                Kaempfen(p, lw);
                break;
            case Tun.Liest:
                Lesen(p);
                break;
            case Tun.Zerstoert:
                RissAngreifen(p, lw);
                break;
        }
        // Mut bei null: ins Licht fliehen
        if (IstNacht && p.Mut <= 0 && p.Tun != Tun.Flieht && !ImLicht(p.Pos))
        {
            AblegenWennUnterwegs(p);
            p.Tun = Tun.Flieht;
            p.Halten = NaechstesLicht(p.Pos);
            Gehe(p, p.Halten);
        }
        if (p.Leben <= 0)
        {
            Umfallen(p);
        }
    }

    private void Umfallen(Person p)
    {
        AblegenWennUnterwegs(p);
        if (Held(p.Beruf))
        {
            p.Umgefallen = true;
            p.Rueckruf = -1;
            p.Tun = Tun.Steht;
            Ereignisse.Add(new("held_faellt", p.Pos));
            Feldbuch($"{Name(p.Beruf)} ist umgefallen. Am Lagerfeuer kann man sie zurückrufen.");
            return;
        }
        S.Leute.Remove(p);
        Ereignisse.Add(new("faellt", p.Pos));
    }

    public static string Name(Beruf b) => b switch
    {
        Beruf.Arbeiter => "Arbeiter",
        Beruf.Traeger => "Träger",
        Beruf.Speer => "Speerwache",
        Beruf.Armbrust => "Armbrustwache",
        Beruf.Laterne => "Laternenträger",
        Beruf.Kartografin => "Die Kartografin",
        Beruf.Professor => "Der Professor",
        _ => "Der Techniker",
    };

    private void MutSchritt(Person p)
    {
        if (!IstNacht)
        {
            p.Mut = Mathf.Min(100, p.Mut + (2 * Schritt));
            return;
        }
        var gut = ImLicht(p.Pos) || S.Leute.Any(q => q != p && !q.Umgefallen && (Held(q.Beruf) ? Flach(q.Pos, p.Pos) < 6 : q.Beruf == Beruf.Laterne && Flach(q.Pos, p.Pos) < W.LichtRadiusLaterne));
        p.Mut += (gut ? W.MutGewinnLicht : -W.MutVerlustDunkel) * Schritt;
        foreach (var w in S.Wesen)
        {
            if (w.Art == WesenArt.Irrgeist && Flach(w.Pos, p.Pos) < W.Wesen[WesenArt.Irrgeist].Reichweite)
            {
                p.Mut -= 10 * Schritt;
            }
        }
        p.Mut = Mathf.Clamp(p.Mut, 0, 100);
    }

    /// <summary>Folgt dem Weg; true, wenn angekommen (bis auf <paramref name="rand"/>).</summary>
    private bool Laufen(Person p, Vector3 ziel, float rand)
    {
        if (Flach(p.Pos, ziel) <= rand)
        {
            p.Laeuft = false;
            return true;
        }
        if (p.WegVersion != Wege.Version || p.Weg.Length == 0 || Flach(p.ZielPos, ziel) > 0.5f)
        {
            Gehe(p, ziel);
            if (p.Weg.Length == 0)
            {
                p.Laeuft = false;
                return true;
            }
        }
        var tempo = W.Leute[p.Beruf].Tempo * (p.Verlangsamt > 0 ? 0.5f : 1) * (p.Last is not null ? 0.85f : 1);
        var rest = tempo * Schritt;
        while (rest > 0 && p.WegNr < p.Weg.Length)
        {
            var z = p.Weg[p.WegNr];
            var d = z - p.Pos;
            d.Y = 0;
            var l = d.Length();
            if (l <= rest)
            {
                p.Pos = new Vector3(z.X, p.Pos.Y, z.Z);
                rest -= l;
                p.WegNr++;
            }
            else
            {
                p.Pos += d / l * rest;
                p.Blick = Mathf.Atan2(-d.X, -d.Z);
                rest = 0;
            }
        }
        p.Pos = Auf(p.Pos);
        p.Phase += tempo * Schritt * 1.6f;
        p.Laeuft = true;
        if (p.WegNr >= p.Weg.Length)
        {
            p.Laeuft = false;
            return true;
        }
        return false;
    }

    private void Trennen()
    {
        var l = S.Leute;
        for (var i = 0; i < l.Count; i++)
        {
            if (l[i].Umgefallen)
            {
                continue;
            }
            for (var j = i + 1; j < l.Count; j++)
            {
                if (l[j].Umgefallen)
                {
                    continue;
                }
                var d = l[j].Pos - l[i].Pos;
                d.Y = 0;
                var dist = d.Length();
                if (dist < 0.65f && dist > 0.0001f)
                {
                    var schub = d / dist * (0.65f - dist) * 0.5f;
                    var a = l[i].Pos - schub;
                    var b = l[j].Pos + schub;
                    // nur verschieben, wenn der neue Ort auf dem Wegnetz liegt
                    if (Flach(Wege.Naechster(a), a) < 0.3f)
                    {
                        l[i].Pos = Auf(a);
                    }
                    if (Flach(Wege.Naechster(b), b) < 0.3f)
                    {
                        l[j].Pos = Auf(b);
                    }
                }
            }
        }
    }

    private Gebaeude? NaechstesLager(Vector3 p, Gut gut, int huette)
    {
        if (huette >= 0 && Geb(huette) is { Fertig: true } h)
        {
            return h;
        }
        Gebaeude? best = null;
        var bd = float.MaxValue;
        foreach (var g in S.Gebaeude)
        {
            if (!g.Fertig && g.Art != GebArt.Lager2)
            {
                continue;
            }
            var passt = g.Art is GebArt.Lager1 or GebArt.Lager2 or GebArt.Vorrat or GebArt.Vorposten
                || (g.Art == GebArt.Holzfaeller && gut == Gut.Holz) || (g.Art == GebArt.Steinbruch && gut == Gut.Stein)
                || (g.Art == GebArt.Sammler && gut == Gut.Nahrung);
            if (g.Art == GebArt.Lager2 && !g.Fertig && g.Fortschritt <= 0 && Lager != g)
            {
                passt = false;
            }
            var d = Flach(g.Pos, p);
            if (passt && d < bd && Wege.Erreichbar(p, g.Pos, W.Gebaeude[g.Art].Radius + 2.5f))
            {
                (best, bd) = (g, d);
            }
        }
        return best;
    }

    private Quelle? NaechsteQuelle(Vector3 p, QuelleArt art, float max)
    {
        Quelle? best = null;
        var bd = max;
        foreach (var q in S.Quellen)
        {
            // vom Foerster gepflanzte Baeume muessen erst gross werden
            if (q.Art == art && q.Menge > 0 && (art != QuelleArt.Baum || q.Groesse >= 1.2f))
            {
                var d = Flach(q.Pos, p);
                if (d < bd)
                {
                    (best, bd) = (q, d);
                }
            }
        }
        return best;
    }

    private static Gut GutVon(QuelleArt a) => a switch { QuelleArt.Baum => Gut.Holz, QuelleArt.Fels => Gut.Stein, QuelleArt.Busch => Gut.Nahrung, _ => Gut.Kristall };

    private static QuelleArt ArtVon(GebArt h) => h switch { GebArt.Holzfaeller => QuelleArt.Baum, GebArt.Steinbruch => QuelleArt.Fels, GebArt.Kristallgrube => QuelleArt.Ader, _ => QuelleArt.Busch };

    private void Sammeln(Person p)
    {
        // Stufe 0: zur Quelle, arbeiten; Stufe 1: abliefern
        if (p.Last is { } last)
        {
            var ziel = NaechstesLager(p.Pos, last, p.Huette);
            if (ziel is null)
            {
                return;
            }
            if (Laufen(p, ziel.Pos, W.Gebaeude[ziel.Art].Radius + 1.6f))
            {
                S.Vorrat[(int)last] += p.Menge;
                Ereignisse.Add(new("abgeliefert", ziel.Pos));
                (p.Last, p.Menge) = (null, 0);
            }
            return;
        }
        var q = p.Ziel >= 0 ? Que(p.Ziel) : null;
        if (q is null || q.Menge <= 0)
        {
            // naechste Quelle derselben Art suchen (um die Huette herum oder in der Naehe)
            var art = p.Huette >= 0 && Geb(p.Huette) is { } h ? ArtVon(h.Art) : q?.Art ?? QuelleArt.Baum;
            var mitte = p.Huette >= 0 && Geb(p.Huette) is { } h2 ? h2.Pos : p.Pos;
            q = NaechsteQuelle(mitte, art, p.Huette >= 0 ? 20 : 14);
            if (q is null)
            {
                if (p.Huette >= 0 && Geb(p.Huette) is { } h3)
                {
                    // nichts mehr in Reichweite: an der eigenen Huette warten und spaeter wieder schauen (Buesche wachsen nach)
                    (p.Tun, p.Halten, p.Takt) = (Tun.Geht, Wege.Naechster(h3.Pos + new Vector3(0, 0, W.Gebaeude[h3.Art].Radius + 1)), 8);
                    Gehe(p, p.Halten);
                    return;
                }
                p.Tun = Tun.Steht;
                return;
            }
            p.Ziel = q.Id;
        }
        if (!Laufen(p, q.Pos, q.Art == QuelleArt.Baum ? 1.1f : 1.6f))
        {
            return;
        }
        p.Blick = Mathf.Atan2(-(q.Pos.X - p.Pos.X), -(q.Pos.Z - p.Pos.Z));
        var dauer = q.Art switch { QuelleArt.Baum => 6f, QuelleArt.Fels => 7f, QuelleArt.Busch => 4f, _ => 8f };
        var bonus = p.Huette >= 0 ? 1.5f : 1;
        p.Arbeit += Schritt * Kraft(p) * bonus;
        p.Phase += Schritt * 3;
        if (p.Arbeit < dauer)
        {
            return;
        }
        p.Arbeit = 0;
        var menge = Math.Min(q.Menge, q.Art switch { QuelleArt.Baum => 5, QuelleArt.Fels => 4, QuelleArt.Busch => 4, _ => 1 });
        q.Menge -= menge;
        (p.Last, p.Menge) = (GutVon(q.Art), menge);
        Ereignisse.Add(new(q.Art == QuelleArt.Baum ? "hacken" : "abbauen", q.Pos));
        if (q.Menge <= 0)
        {
            QuellenGeaendert = true;
            if (q.Art == QuelleArt.Fels)
            {
                Wege.Weg("f" + q.Id);
                Backen();
            }
            if (q.Art == QuelleArt.Busch)
            {
                q.Nachwachsen = 25;
            }
        }
    }

    private void Fischen(Person p)
    {
        var h = Geb(p.Huette);
        if (h is null || !h.Fertig)
        {
            p.Tun = Tun.Steht;
            return;
        }
        var ufer = Wege.Naechster(new Vector3(h.Pos.X, h.Pos.Y, AeKarte.Fluss(h.Pos.X) + (h.Pos.Z > AeKarte.Fluss(h.Pos.X) ? 4.8f : -4.8f)));
        if (!Laufen(p, ufer, 1.2f))
        {
            return;
        }
        p.Arbeit += Schritt * Kraft(p);
        if (p.Arbeit >= 5)
        {
            p.Arbeit = 0;
            S.Vorrat[(int)Gut.Nahrung] += 1;
            Ereignisse.Add(new("fisch", p.Pos));
        }
    }

    /// <summary>Arbeit am eigenen Haus: Saegewerk, Schmiede, Acker, Foerster.</summary>
    private void Werkeln(Person p)
    {
        var h = Geb(p.Huette);
        if (h is null || !h.Fertig)
        {
            p.Tun = Tun.Steht;
            return;
        }
        if (!Laufen(p, h.Pos, W.Gebaeude[h.Art].Radius + 1.2f))
        {
            return;
        }
        p.Blick = Mathf.Atan2(-(h.Pos.X - p.Pos.X), -(h.Pos.Z - p.Pos.Z));
        var v = S.Vorrat;
        var geht = h.Art switch
        {
            GebArt.Saegewerk => v[(int)Gut.Holz] >= W.HolzReserve + 2 && v[(int)Gut.Bretter] < W.BretterHoechstens,
            GebArt.Schmiede => v[(int)Gut.Holz] > W.HolzReserve && v[(int)Gut.Stein] >= 2 && v[(int)Gut.Werkzeug] < W.WerkzeugHoechstens,
            GebArt.Foerster => S.Quellen.Count(q => q.Art == QuelleArt.Baum && Flach(q.Pos, h.Pos) < 12) < 16,
            _ => true,
        };
        if (!geht)
        {
            return;
        }
        p.Arbeit += Schritt * Kraft(p);
        p.Phase += Schritt * 3;
        if (p.Arbeit < h.Art switch { GebArt.Saegewerk => W.SaegeSekunden, GebArt.Schmiede => W.SchmiedeSekunden, GebArt.Foerster => W.FoersterSekunden, _ => W.AckerSekunden })
        {
            return;
        }
        p.Arbeit = 0;
        Zaehlen($"Werkstueck {h.Art}", 1);
        switch (h.Art)
        {
            case GebArt.Saegewerk:
                v[(int)Gut.Holz] -= 2;
                v[(int)Gut.Bretter] += 2;
                Ereignisse.Add(new("hacken", h.Pos));
                break;
            case GebArt.Schmiede:
                v[(int)Gut.Holz] -= 1;
                v[(int)Gut.Stein] -= 2;
                v[(int)Gut.Werkzeug] += 1;
                Ereignisse.Add(new("abbauen", h.Pos));
                break;
            case GebArt.Foerster:
                Pflanzen(h);
                break;
            default:
                v[(int)Gut.Nahrung] += 3;
                Ereignisse.Add(new("abgeliefert", h.Pos));
                break;
        }
    }

    private void Pflanzen(Gebaeude h)
    {
        for (var k = 0; k < 24; k++)
        {
            var w = (S.Zeit * 0.7f) + (k * 2.4f);
            var ort = Karte.Auf(h.Pos + (new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w)) * (4.5f + (k % 5 * 1.4f))));
            if (!Karte.AufKarte(ort) || Karte.ImFluss(ort, 2) || AufWeg(ort) || S.Quellen.Any(q => Flach(q.Pos, ort) < 1.8f)
                || S.Gebaeude.Any(g => g.Art != GebArt.Bruecke && Flach(g.Pos, ort) < W.Gebaeude[g.Art].Radius + 1.2f))
            {
                continue;
            }
            S.Quellen.Add(new Quelle { Id = Id(), Art = QuelleArt.Baum, Pos = ort, Dreh = w, Groesse = 0.4f, Menge = 10, Form = k % 3 == 0 ? 1 : 0 });
            Ereignisse.Add(new("bauplan", ort));
            return;
        }
    }

    /// <summary>Junge Baeume wachsen in etwa einer Minute auf Erntegroesse.</summary>
    private void Wachsen()
    {
        foreach (var q in S.Quellen)
        {
            if (q.Art == QuelleArt.Baum && q.Groesse < 1.3f)
            {
                q.Groesse += Schritt * 0.015f;
            }
        }
    }

    private void Bauen(Person p)
    {
        var g = Geb(p.Ziel);
        if (g is null || g.Fertig)
        {
            p.Tun = Tun.Steht;
            return;
        }
        var ziel = g.Art == GebArt.Bruecke ? Karte.BrueckenEnden().Anfang : g.Pos;
        if (!Laufen(p, ziel, g.Art == GebArt.Bruecke ? 2.8f : W.Gebaeude[g.Art].Radius + 1.4f))
        {
            return;
        }
        var w = W.Gebaeude[g.Art];
        var erlaubt = Geliefert(g);
        if (g.Fortschritt >= erlaubt)
        {
            // wartet auf Material; ist keins unterwegs, geht der Arbeiter weg (sonst stehen alle an einer Baustelle ohne Holz)
            if (g.Fortschritt >= 1)
            {
                Fertig(g);
            }
            else if (g.Unterwegs.Sum() == 0)
            {
                p.Tun = Tun.Steht;
            }
            return;
        }
        var t = HeldVon(Beruf.Techniker);
        var bonus = t is { Umgefallen: false } && Flach(t.Pos, g.Pos) < 9 ? 1 + W.TechnikerBonus : 1;
        p.Phase += Schritt * 3;
        g.Fortschritt = Mathf.Min(erlaubt, g.Fortschritt + (Schritt * Kraft(p) * bonus / w.Arbeit));
        g.Leben = Mathf.Max(g.Leben, w.Leben * (0.3f + (0.7f * g.Fortschritt)));
        if (Mathf.PosMod(g.Fortschritt * 40, 1) < Schritt * 40 / w.Arbeit)
        {
            Ereignisse.Add(new("bauen", g.Pos));
        }
        if (g.Art == GebArt.Bruecke)
        {
            GebaeudeGeaendert = true;
        }
        if (g.Fortschritt >= 1)
        {
            Fertig(g);
        }
    }

    private void Fertig(Gebaeude g)
    {
        if (g.Fertig)
        {
            return;
        }
        g.Fertig = true;
        g.Leben = W.Gebaeude[g.Art].Leben;
        GebaeudeGeaendert = true;
        Ereignisse.Add(new("fertig", g.Pos));
        Protokoll?.Invoke($"FERTIG {g.Art} Tag {Tag} Zeit {S.Zeit:0}");
        if (g.Art == GebArt.Bruecke)
        {
            Hindernis(g);
            Backen();
            Feldbuch("Die Holzbrücke steht. Der Weg nach Norden ist offen.");
        }
        if (g.Art == GebArt.Lager2)
        {
            Feldbuch("Aus dem Zeltlager ist ein Holzlager geworden.");
        }
    }

    private void Tragen(Person p)
    {
        var g = Geb(p.Ziel);
        if (g is null || g.Fertig)
        {
            AblegenWennUnterwegs(p);
            p.Tun = Tun.Steht;
            return;
        }
        if (p.Stufe == 0)
        {
            var quelle = NaechstesLager(p.Pos, p.Last ?? Gut.Holz, -1);
            if (quelle is null || Laufen(p, quelle.Pos, W.Gebaeude[quelle.Art].Radius + 1.6f))
            {
                // Ware aufnehmen (ist schon reserviert)
                p.Stufe = 1;
                Ereignisse.Add(new("aufnehmen", p.Pos));
            }
            return;
        }
        var ziel = g.Art == GebArt.Bruecke ? Karte.BrueckenEnden().Anfang : g.Pos;
        if (Laufen(p, ziel, g.Art == GebArt.Bruecke ? 2.8f : W.Gebaeude[g.Art].Radius + 1.4f))
        {
            var i = (int)p.Last!.Value;
            g.Geliefert[i] += p.Menge;
            g.Unterwegs[i] -= p.Menge;
            (p.Last, p.Menge, p.Stufe) = (null, 0, 0);
            p.Tun = Tun.Steht;
            Ereignisse.Add(new("geliefert", g.Pos));
        }
    }

    private void AutoArbeit(Person p)
    {
        if (p.Beruf == Beruf.Traeger)
        {
            // SPIELREGEL aus dem Bau (AEA-8 Abschnitt 6, angenommen Weisung AE-33 Antwort 2a): Traeger beliefern Baustellen in Planungsreihenfolge.
            // Baustellen in der Reihenfolge, in der sie geplant wurden (sonst bekommt jede ein bisschen und keine wird fertig)
            foreach (var g in S.Gebaeude.Where(g => !g.Fertig).OrderBy(g => g.Id))
            {
                var bedarf = Bedarf(g);
                for (var i = 0; i < AeWerte.Waren; i++)
                {
                    var n = Math.Min(Math.Min(bedarf[i], S.Vorrat[i]), (int)W.TraegerLast);
                    if (n <= 0)
                    {
                        continue;
                    }
                    var ziel = g.Art == GebArt.Bruecke ? Karte.BrueckenEnden().Anfang : g.Pos;
                    if (!Wege.Erreichbar(p.Pos, ziel, W.Gebaeude[g.Art].Radius + 2.5f))
                    {
                        continue;
                    }
                    S.Vorrat[i] -= n;
                    g.Unterwegs[i] += n;
                    (p.Tun, p.Ziel, p.Last, p.Menge, p.Stufe) = (Tun.Traegt, g.Id, (Gut)i, n, 0);
                    return;
                }
            }
            return;
        }
        if (p.Beruf == Beruf.Arbeiter && p.Huette >= 0 && Geb(p.Huette) is { } eigene)
        {
            // fest zugeteilt: nie zum Bauen weg; nach einer Pause (keine Quelle in der Naehe) wieder an die Arbeit
            if (p.Takt > 0)
            {
                p.Takt -= Schritt;
                return;
            }
            ZurHuette(p, eigene);
            return;
        }
        if (p.Beruf == Beruf.Arbeiter)
        {
            // Baustelle mit geliefertem Material, an der noch gearbeitet werden kann
            var g = S.Gebaeude.Where(g => !g.Fertig && Geliefert(g) > g.Fortschritt + 0.01f && Wege.Erreichbar(p.Pos, g.Art == GebArt.Bruecke ? Karte.BrueckenEnden().Anfang : g.Pos, W.Gebaeude[g.Art].Radius + 2.5f))
                .OrderBy(g => Flach(g.Pos, p.Pos)).FirstOrDefault();
            if (g is not null && Flach(g.Pos, p.Pos) < 45)
            {
                (p.Tun, p.Ziel) = (Tun.Baut, g.Id);
            }
            return;
        }
        // wer zum Angriff auf einen Riss geschickt war, macht nach einem Kampf dort weiter
        if (!RissAngriffAusFuerProbe && Kaempfer(p.Beruf) && S.Risse.FindIndex(r => !r.Versiegelt && Flach(r.Pos, p.Halten) < 6) is var nr and >= 0)
        {
            (p.Tun, p.Ziel) = (Tun.Zerstoert, nr);
            return;
        }
        if (Wache(p.Beruf) && Flach(p.Pos, p.Halten) > 1.5f)
        {
            p.Tun = Tun.Geht;
        }
    }

    // ---------------- Schattenrisse zerstoeren (Nico TP1, 27.12.2026)
    /// <summary>Wie weit ein Kaempfer vom Rand des Risses zuschlagen kann (der Riss ist etwa so breit).</summary>
    public const float RissRand = 2.2f;

    /// <summary>Offener Riss unter dem Bodenpunkt (Klick oder Befehl), sonst null.</summary>
    public Riss? RissBei(Vector3 boden) => S.Risse.Where(r => !r.Versiegelt && Flach(r.Pos, boden) < RissRand + 1.3f).OrderBy(r => Flach(r.Pos, boden)).FirstOrDefault();

    private float Schaden(Person p, LeuteWert lw) => lw.Schaden * Kraft(p) * (p.Geuebt ? W.UebungBonus : 1);

    private void RissAngreifen(Person p, LeuteWert lw)
    {
        if (p.Ziel < 0 || p.Ziel >= S.Risse.Count || S.Risse[p.Ziel].Versiegelt)
        {
            p.Tun = Wache(p.Beruf) ? Tun.Geht : Tun.Steht;
            p.Ziel = -1;
            return;
        }
        var r = S.Risse[p.Ziel];
        var reich = lw.Reichweite + RissRand;
        if (Flach(r.Pos, p.Pos) > reich)
        {
            Laufen(p, r.Pos, reich * 0.9f);
            return;
        }
        p.Laeuft = false;
        p.Blick = Mathf.Atan2(-(r.Pos.X - p.Pos.X), -(r.Pos.Z - p.Pos.Z));
        p.Takt -= Schritt;
        if (p.Takt > 0)
        {
            return;
        }
        p.Takt = lw.Takt;
        p.Phase += 1;
        if (r.SeitTreffer >= 3)
        {
            // der Riss wehrt sich bald nach dem ersten Treffer
            r.Abwehr = W.RissAbwehrErste;
        }
        r.SeitTreffer = 0;
        var stufe = RissStufe(r);
        r.Leben -= Schaden(p, lw);
        if (RissStufe(r) != stufe)
        {
            QuellenGeaendert = true;
        }
        Zaehlen($"Schaden {p.Beruf}>Riss {r.Name}", Schaden(p, lw));
        if (p.Beruf == Beruf.Armbrust)
        {
            Effekte.Add(new(p.Pos + new Vector3(0, 1.35f, 0), r.Pos + new Vector3(0, 1.2f, 0), S.Zeit + 0.18f, 0));
            Ereignisse.Add(new("bolzen", p.Pos));
        }
        else
        {
            Ereignisse.Add(new("schlag", p.Pos));
        }
        Ereignisse.Add(new("riss_treffer", r.Pos));
        if (r.Leben <= 0)
        {
            RissZu(r, $"Der Schattenriss im {(r.Name == "Ost" ? "Osten" : "Westen")} ist zerstört und versiegelt.");
        }
    }

    /// <summary>Wie weit der Riss noch offen ist, in zehn Stufen (das Bild baut nur bei einer neuen Stufe neu).</summary>
    public int RissStufe(Riss r) => (int)Mathf.Ceil(10 * Mathf.Clamp(r.Leben / W.RissLeben, 0, 1));

    private void RisseSchritt()
    {
        foreach (var r in S.Risse.Where(r => !r.Versiegelt))
        {
            r.SeitTreffer += Schritt;
            if (r.SeitTreffer > W.RissHeilenNach)
            {
                var stufe = RissStufe(r);
                r.Leben = Mathf.Min(W.RissLeben, r.Leben + (W.RissHeilen * Schritt));
                QuellenGeaendert |= RissStufe(r) != stufe;
                continue;
            }
            // unter Angriff: in festen Abstaenden kommen Schatten-Echsen aus dem Riss
            r.Abwehr -= Schritt;
            if (r.Abwehr > 0)
            {
                continue;
            }
            r.Abwehr = W.RissAbwehrTakt;
            var wert = W.Wesen[WesenArt.Echse];
            for (var k = 0; k < W.RissAbwehrAnzahl && S.Wesen.Count < 80; k++)
            {
                var q = r.Pos + new Vector3(Mathf.Sin(S.Zeit + (k * 2.1f)) * 1.5f, 0, Mathf.Cos(S.Zeit + (k * 2.1f)) * 1.5f);
                S.Wesen.Add(new Wesen { Id = Id(), Art = WesenArt.Echse, Pos = Wege.Naechster(Karte.Auf(q)), Leben = wert.Leben, Phase = k });
                Zaehlen($"Erschienen Echse Abwehr {r.Name}", 1);
            }
            Ereignisse.Add(new("riss_abwehr", r.Pos));
        }
    }

    private void RissZu(Riss r, string text)
    {
        r.Versiegelt = true;
        r.Leben = 0;
        GebaeudeGeaendert = true;
        Ereignisse.Add(new("versiegelt", r.Pos));
        Feldbuch(text);
        Protokoll?.Invoke($"RISS {r.Name} versiegelt Tag {Tag} Zeit {S.Zeit:0}");
        if (S.Risse.All(x => x.Versiegelt) && !S.GolemBesiegt)
        {
            Feldbuch("Beide Risse sind zu. Die Runen des Golems am Pass flackern: jetzt ist er verwundbar.");
        }
    }

    private Wesen? NaechstesWesen(Vector3 p, float max, bool nurVerwundbar)
    {
        Wesen? best = null;
        var bd = max;
        foreach (var w in S.Wesen)
        {
            if (nurVerwundbar && !Verwundbar(w))
            {
                continue;
            }
            var d = Flach(w.Pos, p);
            if (d < bd)
            {
                (best, bd) = (w, d);
            }
        }
        return best;
    }

    private void Kaempfen(Person p, LeuteWert lw)
    {
        var w = Wes(p.Ziel);
        if (w is null || w.Leben <= 0 || (!Wache(p.Beruf) && Flach(w.Pos, p.Pos) > 12))
        {
            p.Tun = Wache(p.Beruf) ? Tun.Geht : Tun.Steht;
            p.Ziel = -1;
            return;
        }
        var reich = lw.Reichweite + (w.Art is WesenArt.Golem or WesenArt.Baum ? 1.2f : 0.4f);
        if (Flach(w.Pos, p.Pos) > reich)
        {
            Laufen(p, w.Pos, reich * 0.9f);
            return;
        }
        p.Laeuft = false;
        p.Blick = Mathf.Atan2(-(w.Pos.X - p.Pos.X), -(w.Pos.Z - p.Pos.Z));
        p.Takt -= Schritt;
        if (p.Takt > 0)
        {
            return;
        }
        p.Takt = lw.Takt;
        p.Phase += 1;
        if (!Verwundbar(w))
        {
            Effekte.Add(new(p.Pos + Vector3.Up, w.Pos + Vector3.Up * 1.5f, S.Zeit + 0.2f, 2));
            return;
        }
        w.Leben -= Schaden(p, lw);
        if (p.Beruf == Beruf.Armbrust)
        {
            Effekte.Add(new(p.Pos + new Vector3(0, 1.35f, 0), w.Pos + new Vector3(0, 0.8f, 0), S.Zeit + 0.18f, 0));
            Ereignisse.Add(new("bolzen", p.Pos));
        }
        else
        {
            Ereignisse.Add(new("schlag", p.Pos));
        }
        if (w.Leben <= 0)
        {
            WesenWeg(w);
        }
    }

    private void Lesen(Person p)
    {
        var f = S.Funde.Find(f => f.Id == p.Ziel);
        if (f is null || f.Gelesen)
        {
            p.Tun = Tun.Steht;
            return;
        }
        if (!Laufen(p, f.Pos, 2.2f))
        {
            return;
        }
        p.Phase += Schritt;
        f.Fortschritt += Schritt * Kraft(p);
        if (f.Fortschritt < W.LesenSekunden)
        {
            return;
        }
        f.Gelesen = true;
        p.Tun = Tun.Steht;
        GebaeudeGeaendert = true;
        if (f.Name == "Runenstein")
        {
            S.BrueckePlan = true;
            Feldbuch("Fund: Runenstein am Fluss. Die Ritzung zeigt eine Balkenbrücke. Neuer Bauplan: Holzbrücke.");
            Ereignisse.Add(new("bauplan_frei", f.Pos));
        }
    }

    // ---------------- Wesen
    private void WesenSchritt(Wesen w)
    {
        var wert = W.Wesen[w.Art];
        var licht = IstNacht && ImLicht(w.Pos);
        if (licht && w.Art != WesenArt.Golem)
        {
            w.Leben -= W.LichtBrennt * Schritt;
            if (w.Leben <= 0)
            {
                Zaehlen($"Verbrannt {w.Art}", 1);
                WesenWeg(w);
                return;
            }
        }
        if (w.Art == WesenArt.Golem)
        {
            Golem(w, wert);
            return;
        }
        w.Suchen -= Schritt;
        if (w.Suchen <= 0 || !ZielGueltig(w))
        {
            w.Suchen = 1;
            ZielSuchen(w);
        }
        var (ziel, radius) = ZielOrt(w);
        var reich = wert.Reichweite + radius;
        var d = Flach(w.Pos, ziel);
        if (w.Ziel >= 0 && d <= reich)
        {
            w.Blick = Mathf.Atan2(-(ziel.X - w.Pos.X), -(ziel.Z - w.Pos.Z));
            w.Takt -= Schritt;
            w.Angreifen = true;
            if (w.Takt <= 0)
            {
                w.Takt = wert.Takt;
                Treffen(w, wert, licht);
            }
            return;
        }
        w.Angreifen = false;
        var tempo = wert.Tempo * (licht ? 0.5f : 1);
        if (wert.Fliegt)
        {
            var r = ziel - w.Pos;
            r.Y = 0;
            if (r.Length() > 0.01f)
            {
                var schritt = r.Normalized() * Mathf.Min(r.Length(), tempo * Schritt);
                w.Pos = Flug(w.Pos + schritt, r.Normalized());
                w.Blick = Mathf.Atan2(-r.X, -r.Z);
            }
        }
        else
        {
            if (w.WegVersion != Wege.Version || w.Weg.Length == 0 || w.WegNr >= w.Weg.Length || Flach(w.WegZiel, ziel) > 2)
            {
                w.Weg = Wege.Suche(w.Pos, ziel);
                (w.WegNr, w.WegVersion, w.WegZiel) = (0, Wege.Version, ziel);
            }
            var rest = tempo * Schritt;
            while (rest > 0 && w.WegNr < w.Weg.Length)
            {
                var z = w.Weg[w.WegNr];
                var dd = z - w.Pos;
                dd.Y = 0;
                var l = dd.Length();
                if (l <= rest)
                {
                    w.Pos = new Vector3(z.X, w.Pos.Y, z.Z);
                    rest -= l;
                    w.WegNr++;
                }
                else
                {
                    w.Pos += dd / l * rest;
                    w.Blick = Mathf.Atan2(-dd.X, -dd.Z);
                    rest = 0;
                }
            }
            w.Pos = Auf(w.Pos);
            // Weg zu Ende, aber Ziel nicht erreicht (versperrt): das naechste Gebaeude angreifen
            if (w.WegNr >= w.Weg.Length && d > reich + 1)
            {
                var g = S.Gebaeude.Where(g => g.Art != GebArt.Bruecke).OrderBy(g => Flach(g.Pos, w.Pos)).FirstOrDefault();
                if (g is not null && Flach(g.Pos, w.Pos) < W.Gebaeude[g.Art].Radius + 4)
                {
                    (w.Ziel, w.ZielIstGebaeude) = (g.Id, true);
                }
            }
        }
        w.Phase += tempo * Schritt * 1.4f;
    }

    private bool ZielGueltig(Wesen w) => w.Ziel >= 0 && (w.ZielIstGebaeude ? Geb(w.Ziel) is { } g && g.Leben > 0 : Leut(w.Ziel) is { Umgefallen: false });

    private void ZielSuchen(Wesen w)
    {
        var such = W.Wesen[w.Art].Fliegt ? 11f : 8f;
        Person? best = null;
        var bd = such;
        foreach (var p in S.Leute)
        {
            if (p.Umgefallen)
            {
                continue;
            }
            var d = Flach(p.Pos, w.Pos);
            if (d < bd)
            {
                (best, bd) = (p, d);
            }
        }
        if (best is not null)
        {
            (w.Ziel, w.ZielIstGebaeude) = (best.Id, false);
            return;
        }
        // sonst Gebaeude in der Naehe oder das Lager
        var g = S.Gebaeude.Where(g => g.Art != GebArt.Bruecke && Flach(g.Pos, w.Pos) < 7 + W.Gebaeude[g.Art].Radius).OrderBy(g => Flach(g.Pos, w.Pos)).FirstOrDefault() ?? Lager;
        (w.Ziel, w.ZielIstGebaeude) = (g?.Id ?? -1, true);
    }

    private (Vector3 Ort, float Radius) ZielOrt(Wesen w)
    {
        if (w.Ziel < 0)
        {
            return (AeKarte.Lager, 0);
        }
        if (w.ZielIstGebaeude && Geb(w.Ziel) is { } g)
        {
            var r = g.Art is GebArt.Lager1 or GebArt.Lager2 ? 3.5f : W.Gebaeude[g.Art].Radius;
            return (g.Pos, r);
        }
        return Leut(w.Ziel) is { } p ? (p.Pos, 0.3f) : (AeKarte.Lager, 0);
    }

    private void Treffen(Wesen w, WesenWert wert, bool licht)
    {
        var faktor = licht ? 0.5f : 1;
        w.Phase += 1;
        if (w.ZielIstGebaeude && Geb(w.Ziel) is { } g)
        {
            var schaden = wert.Schaden * faktor * (w.Art == WesenArt.Baum ? 2 : 1);
            g.Leben -= schaden;
            Zaehlen($"Schaden {w.Art}>{g.Art}", schaden);
            Ereignisse.Add(new("geb_treffer", g.Pos));
            if (g.Leben <= 0 && g.Art is not (GebArt.Lager1 or GebArt.Lager2))
            {
                Ereignisse.Add(new("geb_weg", g.Pos));
                Entfernen(g);
            }
            return;
        }
        if (Leut(w.Ziel) is not { } p)
        {
            return;
        }
        if (w.Art == WesenArt.Netzweber)
        {
            p.Verlangsamt = 4;
            Effekte.Add(new(w.Pos + Vector3.Up * 0.6f, p.Pos + Vector3.Up, S.Zeit + 0.3f, 1));
        }
        if (w.Art == WesenArt.Irrgeist)
        {
            p.Mut = Mathf.Max(0, p.Mut - 12);
            return;
        }
        p.Leben -= wert.Schaden * faktor;
        Ereignisse.Add(new("treffer", p.Pos));
    }

    private void Golem(Wesen w, WesenWert wert)
    {
        var ziel = S.Leute.Where(p => !p.Umgefallen && Flach(p.Pos, w.Pos) < 6).OrderBy(p => Flach(p.Pos, w.Pos)).FirstOrDefault();
        w.Angreifen = ziel is not null;
        if (ziel is null)
        {
            w.Phase += Schritt * 0.3f;
            return;
        }
        w.Blick = Mathf.Atan2(-(ziel.Pos.X - w.Pos.X), -(ziel.Pos.Z - w.Pos.Z));
        w.Takt -= Schritt;
        if (w.Takt > 0 || Flach(ziel.Pos, w.Pos) > wert.Reichweite + 0.8f)
        {
            return;
        }
        w.Takt = wert.Takt;
        w.Phase += 1;
        ziel.Leben -= wert.Schaden;
        Ereignisse.Add(new("golem_schlag", w.Pos));
    }

    private void WesenWeg(Wesen w)
    {
        S.Wesen.Remove(w);
        Ereignisse.Add(new("wesen_weg", w.Pos));
        if (w.Art == WesenArt.Golem)
        {
            S.GolemBesiegt = true;
            Wege.Weg("golem");
            Backen();
            Feldbuch("Der Runen-Golem am Pass ist zerfallen. Der Weg zum Obelisken ist frei.");
            Protokoll?.Invoke($"GOLEM besiegt Tag {Tag} Zeit {S.Zeit:0}");
        }
    }

    // ---------------- Gebaeude, Quellen, Siegel, Obelisk
    private void GebSchritt(Gebaeude g)
    {
        if (!g.Fertig)
        {
            return;
        }
        if (g.Art == GebArt.Heilerzelt)
        {
            foreach (var p in S.Leute.Where(p => !p.Umgefallen && Flach(p.Pos, g.Pos) < W.HeilerRadius))
            {
                p.Leben = Mathf.Min(HoechstLeben(p), p.Leben + (W.HeilerJeSekunde * Schritt));
            }
            return;
        }
        if (g.Art == GebArt.Werkstatt)
        {
            // das am staerksten beschaedigte Gebaeude in der Naehe
            var kaputt = S.Gebaeude.Where(b => b.Fertig && b.Leben < W.Gebaeude[b.Art].Leben && Flach(b.Pos, g.Pos) < W.WerkstattRadius)
                .OrderBy(b => b.Leben / W.Gebaeude[b.Art].Leben).FirstOrDefault();
            if (kaputt is not null)
            {
                kaputt.Leben = Mathf.Min(W.Gebaeude[kaputt.Art].Leben, kaputt.Leben + (W.WerkstattJeSekunde * Schritt));
            }
            return;
        }
        if (g.Art is not (GebArt.Wachturm or GebArt.Balliste))
        {
            return;
        }
        var gross = g.Art == GebArt.Balliste;
        g.Takt -= Schritt;
        if (g.Takt > 0)
        {
            return;
        }
        var w = NaechstesWesen(g.Pos, gross ? W.BallisteReichweite : 15, nurVerwundbar: true);
        if (w is null)
        {
            return;
        }
        g.Takt = gross ? W.BallisteTakt : 1.6f;
        w.Leben -= gross ? W.BallisteSchaden : 12;
        Zaehlen($"Schuss {g.Art}", 1);
        Statistik[$"Weite {g.Art}"] = Mathf.Max(Statistik.GetValueOrDefault($"Weite {g.Art}"), Flach(w.Pos, g.Pos));
        g.Dreh = gross ? Mathf.Atan2(-(w.Pos.X - g.Pos.X), -(w.Pos.Z - g.Pos.Z)) : g.Dreh;
        GebaeudeGeaendert |= gross;
        Effekte.Add(new(g.Pos + new Vector3(0, gross ? 1.8f : 4.5f, 0), w.Pos + new Vector3(0, 0.8f, 0), S.Zeit + 0.2f, 0));
        Ereignisse.Add(new("bolzen", g.Pos));
        if (w.Leben <= 0)
        {
            WesenWeg(w);
        }
    }

    private void Quellenschritt()
    {
        foreach (var q in S.Quellen)
        {
            if (q.Art == QuelleArt.Busch && q.Menge < 12)
            {
                q.Nachwachsen -= Schritt;
                if (q.Nachwachsen <= 0)
                {
                    q.Menge = Math.Min(12, q.Menge + 4);
                    q.Nachwachsen = 25;
                    QuellenGeaendert = true;
                }
            }
        }
        if (S.Quellen.RemoveAll(q => q.Art == QuelleArt.Baum && q.Menge <= 0 && !S.Leute.Any(p => p.Ziel == q.Id && p.Tun == Tun.Sammelt)) > 0)
        {
            QuellenGeaendert = true;
        }
    }

    // SPIELREGEL aus dem Bau (AEA-8 Abschnitt 6, angenommen Weisung AE-33 Antwort 2a): Risse versiegeln erst nach einer bewachten Nacht.
    /// <summary>
    /// Ein Riss schliesst sich am Morgen nach einer Nacht, in der er die ganze Nacht bewacht war: im Osten von einem brennenden
    /// Leuchtfeuer daneben, im Westen vom leuchtenden Ahnenstein. So bleibt jede der zwei Naechte gefaehrlich.
    /// </summary>
    private bool Wache(Riss r) => r.Name == "West"
        ? S.AhnensteinBesetzt
        : S.Gebaeude.Any(g => g.Art == GebArt.Leuchtfeuer && g.Fertig && g.Brennt && Flach(g.Pos, r.Pos) < W.RissVersiegeln);

    private void RisseAmAbend()
    {
        foreach (var r in S.Risse)
        {
            r.Bewacht = !r.Versiegelt && Wache(r);
        }
    }

    private void RisseAmMorgen()
    {
        foreach (var r in S.Risse.Where(r => !r.Versiegelt && r.Bewacht && Wache(r)).ToList())
        {
            RissZu(r, $"Das Licht hat die Nacht über gehalten: der Schattenriss im {(r.Name == "Ost" ? "Osten" : "Westen")} ist versiegelt.");
        }
        foreach (var r in S.Risse)
        {
            r.Bewacht = false;
        }
    }

    private void Siegel()
    {
        // bricht das Licht in der Nacht weg, ist die Wache vorbei
        if (IstNacht)
        {
            foreach (var r in S.Risse.Where(r => r.Bewacht && !Wache(r)))
            {
                r.Bewacht = false;
            }
        }
        var stein = AeKarte.Ahnenstein;
        var besetzt = S.Gebaeude.Any(g => g.Art == GebArt.Vorposten && g.Fertig && Flach(g.Pos, stein) < 11)
            && S.Gebaeude.Any(g => g.Art == GebArt.Leuchtfeuer && g.Fertig && Flach(g.Pos, stein) < 11);
        if (besetzt && !S.AhnensteinBesetzt)
        {
            S.AhnensteinBesetzt = true;
            GebaeudeGeaendert = true;
            Feldbuch("Fund: Der Ahnenstein leuchtet. Er gibt Lichtkristall und bewacht den Riss im Westen: hält sein Licht eine Nacht lang, ist der Riss am Morgen zu.");
            Ereignisse.Add(new("ahnenstein", stein));
        }
        if (S.AhnensteinBesetzt)
        {
            S.AhnensteinTakt += Schritt;
            if (S.AhnensteinTakt >= W.AhnensteinKristallSekunden)
            {
                S.AhnensteinTakt = 0;
                S.Vorrat[(int)Gut.Kristall]++;
            }
        }
    }

    private void Obelisk()
    {
        if (!S.GolemBesiegt)
        {
            return;
        }
        var prof = HeldVon(Beruf.Professor);
        if (prof is not { Umgefallen: false } || Flach(prof.Pos, AeKarte.Obelisk) > 6.5f)
        {
            return;
        }
        if (S.Wesen.Any(w => Flach(w.Pos, AeKarte.Obelisk) < 8))
        {
            return;
        }
        S.ObeliskFortschritt += Schritt * Kraft(prof);
        prof.Phase += Schritt;
        if (S.ObeliskFortschritt >= W.ObeliskSekunden)
        {
            S.Sieg = true;
            GebaeudeGeaendert = true;
            Feldbuch("Fund: Der Obelisk der Wurzeln ist erwacht. In der Ferne landet ein Drache.");
            Ereignisse.Add(new("sieg", AeKarte.Obelisk));
            Protokoll?.Invoke($"SIEG Tag {Tag} Zeit {S.Zeit:0}");
        }
    }
}

