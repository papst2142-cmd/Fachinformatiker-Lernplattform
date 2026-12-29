using System.Numerics;
using System.Text.Json.Serialization;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>Ein gewuerfelter Raum (<see cref="WachtPlan"/>) als Spielflaeche fuer <see cref="WachtWelt"/>: Meter statt Zellen, Sperren als Kaesten und Kreise.</summary>
public sealed partial record WachtRaum
{
    /// <summary>Bauplan, aus dem der Raum entstand (null = die alte, von Hand gebaute Halle).</summary>
    [JsonIgnore]
    public WachtPlan? Plan { get; private init; }

    /// <summary>Wo der Boss wartet und wo die Treppe hinab liegt (null = gibt es hier nicht).</summary>
    [JsonIgnore]
    public float[]? Boss { get; private init; }

    [JsonIgnore]
    public float[]? Abgang { get; private init; }

    /// <summary>
    /// Weisung ARK-81 L2 (Nico: vom Podest herunterspringen, das gibt taktische Finesse): dieselbe Flaeche ohne die Kanten des Podests. Wer oben
    /// ausweicht, rollt damit ueber die Kante hinab; hinauf geht es weiter nur ueber die Treppe (unten gelten die Kanten). null = kein Podest.
    /// </summary>
    [JsonIgnore]
    public WachtRaum? OhneKanten { get; private init; }

    /// <summary>Dieselbe Flaeche ohne Bauplan und ohne alles Feste (nur Proben: freie Ebene zum Laufen).</summary>
    public WachtRaum Leer() => (this with { Saeulen = [], Feuer = [], Dinge = [], Kaesten = null, Plan = null, OhneKanten = null, Boss = null, Abgang = null }).MitKreisen();

    /// <summary>Hoehe des Podests ueber dem Boden (Meter).</summary>
    public const float Podest = 0.36f;

    private static readonly Dictionary<string, (string Teil, float Groesse, float Radius, float[]? Halb)> Teile = new()
    {
        ["schutt"] = ("schutt", 1.1f, 0, null),
        ["gras"] = ("gras", 1.4f, 0, null),
        ["stacheln"] = ("stacheln", 1.2f, 0, null),
        ["grab"] = ("grab_a", 1.5f, 0.65f, null),
        ["sarg"] = ("sarg", 1, 0.75f, [0.5f, 1]),
        ["regal"] = ("regal", 1, 0.7f, [0.8f, 0.25f]),
        ["altar"] = ("altar", 1, 0.8f, [0.85f, 0.6f]),
        ["truhe"] = ("truhe", 1, 0.45f, null),
        ["schnipsel"] = ("schnipsel", 1, 0, null),
        ["abgang"] = ("abgang", 1, 0, null),
        ["wachfeuer"] = ("wachfeuer", 1, 0.7f, null),
    };

    /// <summary>Mitte einer Zelle in Metern.</summary>
    public static Vector2 Mitte(int i, int j) => new((i + 0.5f) * WachtPlan.Zelle, (j + 0.5f) * WachtPlan.Zelle);

    /// <summary>Wo man durch eine Tuer hinausgeht: an der Mauer in der Mitte der Tuerzelle.</summary>
    public Vector2 TuerOrt(int nr)
    {
        if (nr == Plan!.Tueren.Count && Abgang is { } a) { return Punkt(a); }
        var t = Plan.Tueren[nr];
        var (di, dj) = WachtGenerator.Schritt(t.Seite);
        return Mitte(t.I, t.J) + (new Vector2(di, dj) * (WachtPlan.Zelle / 2 - 0.45f));
    }

    /// <summary>Halbe Breite einer Tueroeffnung (Bogen 1,5 m breit, dazu etwas Rand zum Zielen) und Hoehe des Bogens in der Mauer.</summary>
    private const float TuerHalb = 0.9f, BogenHoch = 2.7f;

    /// <summary>Mitte der Schwelle und Richtung hinaus: in der Mauer selbst, nicht wie <see cref="TuerOrt"/> davor.</summary>
    private (Vector2 Mitte, Vector2 Hinaus) Schwelle(WachtTuer t)
    {
        var (di, dj) = WachtGenerator.Schritt(t.Seite);
        var hinaus = new Vector2(di, dj);
        return (Mitte(t.I, t.J) + (hinaus * (WachtPlan.Zelle / 2)), hinaus);
    }

    /// <summary>
    /// Welche Tuer der Mauszeiger meint (Sehstrahl der Kamera, y nach oben), null = keine. Die Kamera schaut schraeg herab: wer auf den Bogen in der Mauer
    /// zeigt, trifft den Boden erst bis zu drei Meter dahinter. Darum zaehlt hier die sichtbare Oeffnung selbst (Nico 28.12.2026: mit der Maus blieb
    /// man vor der Tuer stehen). Die niedrige Bruestung im Sueden und Osten hat statt des Bogens den dunklen Boden vor der Luecke.
    /// </summary>
    public int? TuerUnter(Vector3 von, Vector3 hin)
    {
        if (Plan is null) { return null; }
        for (var t = 0; t < Plan.Tueren.Count; t++)
        {
            var (mitte, hinaus) = Schwelle(Plan.Tueren[t]);
            var bogen = Plan.Tueren[t].Seite is WachtSeite.N or WachtSeite.W;
            var n = bogen ? new Vector3(hinaus.X, 0, hinaus.Y) : Vector3.UnitY;
            var schraeg = Vector3.Dot(hin, n);
            if (MathF.Abs(schraeg) < 1e-4f) { continue; }
            var weit = Vector3.Dot(new Vector3(mitte.X, 0, mitte.Y) - von, n) / schraeg;
            if (weit <= 0) { continue; }
            var p = von + (hin * weit);
            var ab = new Vector2(p.X, p.Z) - mitte;
            if (MathF.Abs((ab.X * hinaus.Y) - (ab.Y * hinaus.X)) > TuerHalb) { continue; }
            if (bogen ? p.Y is >= 0 and <= BogenHoch : Vector2.Dot(ab, hinaus) is >= 0 and <= WachtPlan.Zelle) { return t; }
        }
        return null;
    }

    /// <summary>
    /// Ein Ziel hinter der Mauer, zu dem es geradeaus durch eine Tuer geht, meint diese Tuer: mit gehaltener Maustaste zeigt man weit voraus ins Dunkel
    /// dahinter. null = das Ziel liegt im Raum oder hinter geschlossener Mauer.
    /// </summary>
    public int? TuerDahinter(Vector2 von, Vector2 ziel)
    {
        // im winkligen Raum liegt der andere Fluegel oft auch "hinter" einer Tuer, dort meint man die Stelle selbst
        if (Plan is null || Plan.Innen((int)MathF.Floor(ziel.X / WachtPlan.Zelle), (int)MathF.Floor(ziel.Y / WachtPlan.Zelle))) { return null; }
        for (var t = 0; t < Plan.Tueren.Count; t++)
        {
            var (mitte, hinaus) = Schwelle(Plan.Tueren[t]);
            var (drin, draussen) = (Vector2.Dot(von - mitte, hinaus), Vector2.Dot(ziel - mitte, hinaus));
            if (drin >= 0 || draussen <= 0) { continue; }
            var ab = Vector2.Lerp(von, ziel, drin / (drin - draussen)) - mitte;
            if (MathF.Abs((ab.X * hinaus.Y) - (ab.Y * hinaus.X)) <= TuerHalb) { return t; }
        }
        return null;
    }

    /// <summary>Einen Schritt im Raum, gleich hinter der Tuer: dort kommt der Held herein.</summary>
    public static Vector2 HinterDerTuer(WachtTuer t)
    {
        var (di, dj) = WachtGenerator.Schritt(t.Seite);
        return Mitte(t.I, t.J) - (new Vector2(di, dj) * 0.9f);
    }

    /// <summary>Hoehe des Bodens an einem Punkt: Podest oben, auf der Treppe halb.</summary>
    public float Hoehe(Vector2 p)
    {
        if (Plan is null) { return 0; }
        var (i, j) = ((int)MathF.Floor(p.X / WachtPlan.Zelle), (int)MathF.Floor(p.Y / WachtPlan.Zelle));
        if (!Plan.Hoch.Contains((i, j))) { return 0; }
        // Treppe: von der Suedkante (unten) zur Nordkante (oben)
        return Plan.Treppe.Contains((i, j)) ? Podest * Math.Clamp(((j + 1) * WachtPlan.Zelle - p.Y) / WachtPlan.Zelle, 0, 1) : Podest;
    }

    /// <summary>Stehen zwei Punkte auf derselben Ebene (beide oben oder beide unten; die obere Haelfte der Treppe zaehlt zu oben)?</summary>
    public bool GleicheHoehe(Vector2 a, Vector2 b) => MathF.Abs(Hoehe(a) - Hoehe(b)) < Podest / 2;

    /// <summary>
    /// Spielflaeche aus dem Bauplan; der Held kommt durch Tuer <paramref name="eingang"/> herein und steht einen Schritt im Raum. Gegner werden je
    /// Ecke des Raums zu Gruppen (wer einen sieht, weckt die anderen der Gruppe).
    /// </summary>
    public static WachtRaum AusPlan(WachtPlan p, int eingang)
    {
        const float Z = WachtPlan.Zelle;
        var kaesten = new List<float[]>();
        var kanten = new List<float[]>();
        const float Wange = 0.12f;
        void Kasten(float x0, float y0, float x1, float y1) => kaesten.Add([x0, y0, x1, y1]);
        void Kante(float x0, float y0, float x1, float y1) { Kasten(x0, y0, x1, y1); kanten.Add(kaesten[^1]); }
        for (var i = 0; i < p.Breite; i++)
        {
            for (var j = 0; j < p.Tiefe; j++)
            {
                if (!p.Boden[i, j] || p.Grube.Contains((i, j)) || p.Innenwand.Contains((i, j))) { Kasten(i * Z, j * Z, (i + 1) * Z, (j + 1) * Z); continue; }
                if (!p.Hoch.Contains((i, j))) { continue; }
                // neben der unteren Haelfte der Treppe steht das Podest als Wange: seitlich hinein ginge es eine halbe Podesthoehe auf einmal
                if (p.Treppe.Contains((i, j)))
                {
                    if (p.Hoch.Contains((i - 1, j))) { Kante((i * Z) - Wange, (j + 0.5f) * Z, i * Z, (j + 1) * Z); }
                    if (p.Hoch.Contains((i + 1, j))) { Kante((i + 1) * Z, (j + 0.5f) * Z, ((i + 1) * Z) + Wange, (j + 1) * Z); }
                }
                // Kante des Podests: hinauf nur ueber die Treppe (Suedkante der Treppenzelle bleibt offen)
                const float Rand = 0.12f;
                if (p.Innen(i, j - 1) && !p.Hoch.Contains((i, j - 1))) { Kante(i * Z, j * Z, (i + 1) * Z, (j * Z) + Rand); }
                if (p.Innen(i, j + 1) && !p.Hoch.Contains((i, j + 1)) && !p.Treppe.Contains((i, j))) { Kante(i * Z, ((j + 1) * Z) - Rand, (i + 1) * Z, (j + 1) * Z); }
                if (p.Innen(i - 1, j) && !p.Hoch.Contains((i - 1, j))) { Kante(i * Z, j * Z, (i * Z) + Rand, (j + 1) * Z); }
                if (p.Innen(i + 1, j) && !p.Hoch.Contains((i + 1, j))) { Kante(((i + 1) * Z) - Rand, j * Z, (i + 1) * Z, (j + 1) * Z); }
            }
        }
        float[] P(Vector2 v) => [v.X, v.Y];
        var feuer = p.Dinge.Where(d => d.Art == "feuerschale").Select(d => P(Mitte(d.I, d.J))).ToArray();
        var kerzen = p.Dinge.Where(d => d.Art == "kerzen").Select(d => P(Mitte(d.I, d.J))).ToArray();
        var dinge = p.Dinge.Where(d => Teile.ContainsKey(d.Art)).Select(d =>
        {
            var (teil, groesse, radius, halb) = Teile[d.Art];
            // ein Sarg ist so lang wie seine Zelle: schraeg ragte er in die Mauer und in das Ding daneben, darum liegt er laengs an seiner Wand
            var dreh = ((d.I * 7) + (d.J * 3)) % 8;
            if (d.Art == "sarg")
            {
                bool Wand(int i, int j) => !p.Innen(i, j) || p.Innenwand.Contains((i, j));
                var (ns, ow) = (Wand(d.I, d.J - 1) || Wand(d.I, d.J + 1), Wand(d.I - 1, d.J) || Wand(d.I + 1, d.J));
                dreh = (dreh & 4) + (ns == ow ? dreh & 2 : ns ? 2 : 0);
            }
            return new Ding(teil, P(Mitte(d.I, d.J)), dreh * MathF.PI / 4, groesse, radius, halb);
        }).ToArray();
        var saeulen = p.Saeulen.Select(s => new Saeule(P(Mitte(s.I, s.J)), s.Kaputt ? 0.7f + (((s.I * 5) + (s.J * 11)) % 9 / 10f) : 3.0f)).ToArray();
        var gruppen = p.Dinge.Where(d => d.Art is "aschling" or "fresser").GroupBy(d => (d.I * 2 / p.Breite, d.J * 2 / p.Tiefe))
            .Select(g => g.Select(d => P(Mitte(d.I, d.J))).ToArray()).ToArray();
        var r = new WachtRaum(p.Name, p.Breite * Z, p.Tiefe * Z, [0, 0], [p.Breite, p.Tiefe, 0], saeulen, feuer, kerzen, dinge, [], [], [0, 0], gruppen, float.MaxValue, [0], [.. kaesten])
        {
            Plan = p,
        };
        var t = p.Tueren[eingang];
        var start = HinterDerTuer(t);
        WachtDing? Ein(string art) => p.Dinge.FirstOrDefault(x => x.Art == art);
        r = r.MitKreisen() with
        {
            Start = P(start), Tor = P(r.TuerOrt(eingang)),
            Boss = Ein("boss") is { } b ? P(Mitte(b.I, b.J)) : null,
            Abgang = Ein("abgang") is { } g ? P(Mitte(g.I, g.J)) : null,
        };
        return kanten.Count == 0 ? r : r with { OhneKanten = r with { Kaesten = [.. kaesten.Except(kanten)] } };
    }
}
