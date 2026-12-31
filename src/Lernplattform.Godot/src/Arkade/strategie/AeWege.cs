using System.Diagnostics;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Wegsuche ueber Godots NavigationServer3D (Plan AEA-7, Abschnitt 3: Godot statt eigenem A*). Das Wegnetz wird zur Laufzeit aus dem
/// Gelaende gebacken; der Fluss, jedes Gebaeude und der Golem am Pass sind Hindernisse, die fertige Bruecke legt begehbare Flaechen ueber
/// die Schlucht. Die Karte ist in Kacheln geteilt (je eine NavigationRegion3D, Godots kachelgenaues Backen ueber BorderSize und
/// FilterBakingAabb); nach einer Aenderung wird nur die betroffene Kachel neu gebacken (Zeit dafuer: Messpunkt M6).
/// Fliegende Wesen brauchen kein Wegnetz.
/// </summary>
public sealed class AeWege : IDisposable
{
    /// <summary>Kacheln je Richtung und Rand (m) um jede Kachel, der beim Backen mitgerechnet und danach abgeschnitten wird.</summary>
    public const int KachelnX = 4, KachelnZ = 5;
    private const float Rand = 2.4f;

    private readonly AeKarte _karte;
    private readonly Rid _karteRid;
    private readonly Kachel[] _kacheln;
    public bool Veraltet => _kacheln.Any(k => k.Veraltet);
    public List<double> BackZeiten { get; } = [];
    private int _version;

    /// <summary>Hindernisse in x/z (Vieleck), jeweils mit Kennung, damit sie wieder herausgenommen werden koennen.</summary>
    private readonly Dictionary<string, Vector3[]> _hindernisse = new(StringComparer.Ordinal);
    private Vector3[]? _bruecke;

    private sealed class Kachel
    {
        public required Rid Gebiet;
        public required Rect2 Feld;
        public required Vector3[] Gelaende;
        public required NavigationMesh Netz;
        public bool Veraltet = true;
    }

    public AeWege(AeKarte karte, World3D welt)
    {
        _karte = karte;
        _karteRid = welt.NavigationMap;
        NavigationServer3D.MapSetCellSize(_karteRid, 0.3f);
        NavigationServer3D.MapSetCellHeight(_karteRid, 0.2f);
        NavigationServer3D.MapSetEdgeConnectionMargin(_karteRid, 0.6f);
        var alle = karte.Flaechen();
        var bx = (AeKarte.X1 - AeKarte.X0) / KachelnX;
        var bz = (AeKarte.Z1 - AeKarte.Z0) / KachelnZ;
        _kacheln = new Kachel[KachelnX * KachelnZ];
        for (var j = 0; j < KachelnZ; j++)
        {
            for (var i = 0; i < KachelnX; i++)
            {
                var feld = new Rect2(AeKarte.X0 + (i * bx), AeKarte.Z0 + (j * bz), bx, bz);
                var gross = feld.Grow(Rand + 1);
                var teil = new List<Vector3>();
                for (var t = 0; t < alle.Length; t += 3)
                {
                    var a = alle[t];
                    var b = alle[t + 1];
                    var c = alle[t + 2];
                    var box = new Rect2(new Vector2(a.X, a.Z), Vector2.Zero).Expand(new Vector2(b.X, b.Z)).Expand(new Vector2(c.X, c.Z));
                    if (box.Intersects(gross, true))
                    {
                        teil.AddRange([a, b, c]);
                    }
                }
                var gebiet = NavigationServer3D.RegionCreate();
                NavigationServer3D.RegionSetMap(gebiet, _karteRid);
                // Netz einer Kachel wird beim naechsten Abgleich der Karte vollstaendig uebernommen (nicht in einem eigenen Faden spaeter)
                NavigationServer3D.RegionSetUseAsyncIterations(gebiet, false);
                _kacheln[(j * KachelnX) + i] = new Kachel
                {
                    Gebiet = gebiet,
                    Feld = feld,
                    Gelaende = [.. teil],
                    Netz = new NavigationMesh
                    {
                        CellSize = 0.3f,
                        CellHeight = 0.2f,
                        AgentRadius = 0.6f, // ganze Zellen (2 x 0,3 m); 0,45 rundete Godot ohnehin auf 0,6 auf (Warnung)
                        AgentHeight = 1.8f,
                        AgentMaxClimb = 0.6f,
                        AgentMaxSlope = 38,
                        RegionMinSize = 4,
                        EdgeMaxError = 0.6f,
                        BorderSize = Rand,
                        FilterBakingAabb = new Aabb(new Vector3(feld.Position.X - Rand, -8, feld.Position.Y - Rand), new Vector3(feld.Size.X + (2 * Rand), 30, feld.Size.Y + (2 * Rand))),
                    },
                };
            }
        }
        Hindernis("fluss", karte.FlussUmriss());
    }

    /// <summary>Stand des Wegnetzes: steigt erst, wenn Godot ein neu gebackenes Netz in die Karte uebernommen hat (dann suchen alle ihren Weg neu).</summary>
    public int Version => Bereit ? _version : _version - 1;

    private void Markieren(IEnumerable<Vector3> umriss)
    {
        var l = umriss.ToList();
        if (l.Count == 0)
        {
            return;
        }
        var box = new Rect2(new Vector2(l[0].X, l[0].Z), Vector2.Zero);
        foreach (var p in l)
        {
            box = box.Expand(new Vector2(p.X, p.Z));
        }
        box = box.Grow(1);
        foreach (var k in _kacheln.Where(k => k.Feld.Grow(Rand + 1).Intersects(box, true)))
        {
            k.Veraltet = true;
        }
    }

    public void Hindernis(string kennung, Vector3[] umriss)
    {
        if (_hindernisse.TryGetValue(kennung, out var alt))
        {
            Markieren(alt);
        }
        _hindernisse[kennung] = umriss;
        Markieren(umriss);
    }

    public void Kreis(string kennung, Vector3 mitte, float radius, int ecken = 10)
    {
        var p = new Vector3[ecken];
        for (var i = 0; i < ecken; i++)
        {
            var w = Mathf.Tau * i / ecken;
            p[i] = mitte + new Vector3(Mathf.Cos(w) * radius, 0, Mathf.Sin(w) * radius);
        }
        Hindernis(kennung, p);
    }

    /// <summary>Rechteck (Laenge entlang der Drehung) fuer Palisaden.</summary>
    public void Stueck(string kennung, Vector3 mitte, float dreh, float laenge, float dicke)
    {
        var b = new Basis(Vector3.Up, dreh);
        var x = b * new Vector3(laenge / 2, 0, 0);
        var z = b * new Vector3(0, 0, dicke / 2);
        Hindernis(kennung, [mitte - x - z, mitte + x - z, mitte + x + z, mitte - x + z]);
    }

    public void Weg(string kennung)
    {
        if (_hindernisse.Remove(kennung, out var alt))
        {
            Markieren(alt);
        }
    }

    public void Bruecke(Vector3 anfang, Vector3 ende)
    {
        // Belag 2,4 m breit, in Stuecken, damit er der Neigung folgt; leicht in die Ufer hinein
        var l = new List<Vector3>();
        var richt = (ende - anfang).Normalized();
        var a = anfang - (richt * 1.2f);
        var e = ende + (richt * 1.2f);
        var q = new Vector3(1.2f, 0, 0);
        const int Teile = 8;
        for (var i = 0; i < Teile; i++)
        {
            var p0 = a.Lerp(e, (float)i / Teile) + new Vector3(0, 0.05f, 0);
            var p1 = a.Lerp(e, (float)(i + 1) / Teile) + new Vector3(0, 0.05f, 0);
            // gleiche Umlaufrichtung wie das Gelaende (sonst zeigt die Flaeche nach unten und gilt als nicht begehbar)
            l.AddRange([p0 - q, p1 - q, p0 + q, p0 + q, p1 - q, p1 + q]);
        }
        _bruecke = [.. l];
        Markieren(l);
        // die Sperre des Flusses bekommt an der Bruecke eine Luecke (Godot nimmt sonst auch den Belag darueber heraus)
        Weg("fluss");
        Hindernis("fluss_w", _karte.FlussUmriss(von: AeKarte.X0 - 2, bis: anfang.X - 1.4f));
        Hindernis("fluss_o", _karte.FlussUmriss(von: anfang.X + 1.4f, bis: AeKarte.X1 + 2));
    }

    /// <summary>Beim Laden eines Morgens, an dem die Bruecke noch nicht stand: Belag weg, Fluss wieder ganz gesperrt.</summary>
    public void OhneBruecke()
    {
        if (_bruecke is not null)
        {
            Markieren(_bruecke);
            _bruecke = null;
        }
        Weg("fluss_w");
        Weg("fluss_o");
        Hindernis("fluss", _karte.FlussUmriss());
    }

    /// <summary>Backt die veraenderten Kacheln neu und gibt die Zeit in Millisekunden zurueck (0 = nichts zu tun).</summary>
    public double Backen()
    {
        if (!Veraltet)
        {
            return 0;
        }
        var uhr = Stopwatch.StartNew();
        foreach (var k in _kacheln.Where(k => k.Veraltet))
        {
            var gross = k.Feld.Grow(Rand + 1);
            // using haelt die Quelle bis nach dem Backen fest: Godots Anbindung tut das fuer uebergebene Objekte nicht (wie NetzFelder)
            using var quelle = new NavigationMeshSourceGeometryData3D();
            quelle.AddFaces(k.Gelaende, Transform3D.Identity);
            if (_bruecke is not null)
            {
                quelle.AddFaces(_bruecke, Transform3D.Identity);
            }
            foreach (var (kennung, umriss) in _hindernisse)
            {
                if (!Schneidet(umriss, gross))
                {
                    continue;
                }
                // Fluss nur unten in der Schlucht sperren
                if (kennung.StartsWith("fluss", StringComparison.Ordinal))
                {
                    quelle.AddProjectedObstruction(umriss, -7, 5.5f, true);
                }
                else
                {
                    var y = umriss.Min(p => _karte.Boden(p.X, p.Z));
                    quelle.AddProjectedObstruction(umriss, y - 1, 6, false);
                }
            }
            NavigationServer3D.BakeFromSourceGeometryData(k.Netz, quelle);
            NavigationServer3D.RegionSetNavigationMesh(k.Gebiet, k.Netz);
            k.Veraltet = false;
        }
        // Godot 4.8 uebernimmt neue Netze beim naechsten Abgleich der Karte (MapForceUpdate gibt es nicht mehr); bis dahin gilt das alte
        _abgleich = NavigationServer3D.MapGetIterationId(_karteRid);
        _version++;
        var ms = uhr.Elapsed.TotalMilliseconds;
        BackZeiten.Add(ms);
        return ms;
    }

    private static bool Schneidet(Vector3[] umriss, Rect2 r)
    {
        var box = new Rect2(new Vector2(umriss[0].X, umriss[0].Z), Vector2.Zero);
        foreach (var p in umriss)
        {
            box = box.Expand(new Vector2(p.X, p.Z));
        }
        return box.Intersects(r, true);
    }

    private ulong _abgleich;

    /// <summary>
    /// Hat Godot das zuletzt gebackene Netz schon in die Karte uebernommen? (Die Proben warten darauf.) Die Kacheln rechnen ohne
    /// eigenen Faden (RegionSetUseAsyncIterations aus), darum enthaelt der naechste Abgleich der Karte sicher die neuen Netze.
    /// </summary>
    public bool Bereit => NavigationServer3D.MapGetIterationId(_karteRid) != _abgleich;

    public Vector3[] Suche(Vector3 von, Vector3 nach) => NavigationServer3D.MapGetPath(_karteRid, von, nach, true);

    public Vector3 Naechster(Vector3 p) => NavigationServer3D.MapGetClosestPoint(_karteRid, p);

    /// <summary>Kommt man von <paramref name="von"/> bis auf <paramref name="rand"/> Meter an <paramref name="nach"/> heran?</summary>
    public bool Erreichbar(Vector3 von, Vector3 nach, float rand = 1.5f)
    {
        var w = Suche(von, nach);
        if (w.Length == 0)
        {
            return false;
        }
        var ende = w[^1];
        return new Vector2(ende.X - nach.X, ende.Z - nach.Z).Length() <= rand && (w[0] - von).Length() < 2.5f;
    }

    public void Dispose()
    {
        foreach (var k in _kacheln)
        {
            NavigationServer3D.FreeRid(k.Gebiet);
        }
    }
}
