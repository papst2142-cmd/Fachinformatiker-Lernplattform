using System.Diagnostics;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Wegsuche ueber Godots NavigationServer3D (Plan AEA-7, Abschnitt 3: Godot statt eigenem A*). Das Wegnetz wird zur Laufzeit aus dem
/// Gelaende gebacken; der Fluss, jedes Gebaeude und der Golem am Pass sind Hindernisse, die fertige Bruecke legt begehbare Flaechen ueber
/// die Schlucht. Nach jeder Aenderung wird neu gebacken (Zeit dafuer: Messpunkt M6).
/// Fliegende Wesen brauchen kein Wegnetz.
/// </summary>
public sealed class AeWege : IDisposable
{
    private readonly AeKarte _karte;
    private readonly Rid _karteRid, _gebiet;
    private readonly Vector3[] _gelaende;
    private readonly NavigationMesh _netz;
    public bool Veraltet { get; private set; } = true;
    public List<double> BackZeiten { get; } = [];
    public int Version { get; private set; }

    /// <summary>Hindernisse in x/z (Vieleck), jeweils mit Kennung, damit sie wieder herausgenommen werden koennen.</summary>
    private readonly Dictionary<string, Vector3[]> _hindernisse = new(StringComparer.Ordinal);
    private Vector3[]? _bruecke;

    public AeWege(AeKarte karte, World3D welt)
    {
        _karte = karte;
        _gelaende = karte.Flaechen();
        _karteRid = welt.NavigationMap;
        NavigationServer3D.MapSetCellSize(_karteRid, 0.3f);
        NavigationServer3D.MapSetCellHeight(_karteRid, 0.2f);
        NavigationServer3D.MapSetEdgeConnectionMargin(_karteRid, 0.6f);
        _gebiet = NavigationServer3D.RegionCreate();
        NavigationServer3D.RegionSetMap(_gebiet, _karteRid);
        _netz = new NavigationMesh
        {
            CellSize = 0.3f,
            CellHeight = 0.2f,
            AgentRadius = 0.45f,
            AgentHeight = 1.8f,
            AgentMaxClimb = 0.6f,
            AgentMaxSlope = 38,
            RegionMinSize = 4,
            EdgeMaxError = 1.6f,
            FilterBakingAabb = new Aabb(new Vector3(AeKarte.X0, -8, AeKarte.Z0), new Vector3(AeKarte.X1 - AeKarte.X0, 30, AeKarte.Z1 - AeKarte.Z0)),
        };
        Hindernis("fluss", karte.FlussUmriss());
    }

    public void Hindernis(string kennung, Vector3[] umriss)
    {
        _hindernisse[kennung] = umriss;
        Veraltet = true;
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
        if (_hindernisse.Remove(kennung))
        {
            Veraltet = true;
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
            l.AddRange([p0 - q, p0 + q, p1 - q, p0 + q, p1 + q, p1 - q]);
        }
        _bruecke = [.. l];
        Veraltet = true;
    }

    /// <summary>Backt das Wegnetz neu (nur wenn sich etwas geaendert hat) und gibt die Zeit in Millisekunden zurueck.</summary>
    public double Backen()
    {
        if (!Veraltet)
        {
            return 0;
        }
        var uhr = Stopwatch.StartNew();
        var quelle = new NavigationMeshSourceGeometryData3D();
        quelle.AddFaces(_gelaende, Transform3D.Identity);
        if (_bruecke is not null)
        {
            quelle.AddFaces(_bruecke, Transform3D.Identity);
        }
        foreach (var (kennung, umriss) in _hindernisse)
        {
            // Fluss nur unten in der Schlucht sperren, damit die Bruecke darueber frei bleibt
            if (kennung == "fluss")
            {
                quelle.AddProjectedObstruction(umriss, -7, 5.5f, true);
            }
            else
            {
                var y = umriss.Min(p => _karte.Boden(p.X, p.Z));
                quelle.AddProjectedObstruction(umriss, y - 1, 6, true);
            }
        }
        NavigationServer3D.BakeFromSourceGeometryData(_netz, quelle);
        NavigationServer3D.RegionSetNavigationMesh(_gebiet, _netz);
        NavigationServer3D.MapForceUpdate(_karteRid);
        Veraltet = false;
        Version++;
        var ms = uhr.Elapsed.TotalMilliseconds;
        BackZeiten.Add(ms);
        return ms;
    }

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
        NavigationServer3D.FreeRid(_gebiet);
    }
}
