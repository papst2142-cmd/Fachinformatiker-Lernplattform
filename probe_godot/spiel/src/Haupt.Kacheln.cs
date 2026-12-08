using Godot;

namespace GodotProbe;

/// <summary>
/// GP-10: zeichnen wie unser Spiel MIT Nachladen (StadtFlaeche.NachladenZeichnen, Ladeplan): Boden immer; geladen sind die
/// Stadtteile im Kreis Nah (24) um die Figur, frei erst ab NahWeg (28); geladene Stadtteile mit ihrem festen Netz (mit
/// Kleingruen, wenn die Stufe Kleingruen hat, sonst ohne) und ihren Haeusern, die uebrigen nur als Fernkaesten; Saetze des
/// Instancing: Stadt immer, Kleingruen nur mit Kleingruen. Unterschied zur Engine (Godot kann es nicht anders): Godot
/// verwirft nur ganze Netze ausserhalb des Bilds (je Stadtteil, je Haus; die Engine je Zelle von 8 m); die Fernkaesten aller
/// nicht geladenen Stadtteile sind ein Netz, das nur die Stadtteile im Sichtkegel enthaelt (GP-12, je Kamera neu, wie die
/// Engine nur sichtbare Fernkaesten zeichnet). Die Stuecke des Instancing waehlt die Probe je Bild selbst aus wie die Engine
/// (Kugel im Sichtkegel, ein Aufruf je Satz), weil Godot ein MultiMesh sonst immer mit allen Stuecken zeichnet.
/// </summary>
public partial class Haupt
{
    private MeshInstance3D?[] _netzKnoten = [];
    private readonly List<(MultiMeshInstance3D? Knoten, bool Gruen)> _saetzeKnoten = [];
    private readonly HashSet<int> _geladen = [];
    private MeshInstance3D? _fern;
    private Vector3[] _fernLage = [];
    private Vector3[] _fernNormale = [];
    private float[] _fernFarbe = [];
    private int[] _fernIndizes = [];
    private bool? _gruenAngewandt;
    private int _teilAngewandt = -1;
    private readonly List<(MultiMesh Mm, Transform3D[] Alle, Vector3 Mitte, float Halb)> _satzDaten = [];
    private Transform3D _letzteKamera;
    private readonly HashSet<int> _fernSichtbar = [];
    private readonly HashSet<int> _fernNeu = [];

    private void SatzMerken(MultiMesh mm, Mesh mesh)
    {
        var alle = new Transform3D[mm.InstanceCount];
        for (var k = 0; k < alle.Length; k++)
        {
            alle[k] = mm.GetInstanceTransform(k);
        }
        var box = mesh.GetAabb();
        _satzDaten.Add((mm, alle, box.GetCenter(), box.Size.Length() / 2f));
    }

    /// <summary>Je Satz nur die Stuecke, deren Kugel im Sichtkegel liegt, vorn ins MultiMesh (sichtbare Anzahl = diese).</summary>
    private void InstanzenAuswaehlen()
    {
        var kam = _kamera.GlobalTransform;
        if (kam == _letzteKamera && !_instanzenNeu)
        {
            return;
        }
        _letzteKamera = kam;
        _instanzenNeu = false;
        var ebenen = _kamera.GetFrustum();
        FernAuswaehlen(ebenen);
        foreach (var (mm, alle, mitte, halb) in _satzDaten)
        {
            var n = 0;
            foreach (var t in alle)
            {
                var m = t * mitte;
                var r = halb * Math.Max(t.Basis.Scale.X, Math.Max(t.Basis.Scale.Y, t.Basis.Scale.Z));
                var drin = true;
                foreach (var e in ebenen)
                {
                    if (e.DistanceTo(m) > r)
                    {
                        drin = false;
                        break;
                    }
                }
                if (drin)
                {
                    mm.SetInstanceTransform(n++, t);
                }
            }
            mm.VisibleInstanceCount = n;
        }
    }

    private bool _instanzenNeu = true;

    /// <summary>GP-12: nicht geladene Stadtteile, deren Kugel im Sichtkegel liegt; aendert sich die Menge, Fernnetz neu.</summary>
    private void FernAuswaehlen(Godot.Collections.Array<Plane> ebenen)
    {
        if (_d is null || _fern is null)
        {
            return;
        }
        _fernNeu.Clear();
        for (var i = 0; i < _d.Kacheln.Count; i++)
        {
            var k = _d.Kacheln[i];
            if (_geladen.Contains(i) || k.FernAnzahl == 0)
            {
                continue;
            }
            var m = new Vector3(k.KugelX, k.KugelY, k.KugelZ);
            var drin = true;
            foreach (var e in ebenen)
            {
                if (e.DistanceTo(m) > k.Halb)
                {
                    drin = false;
                    break;
                }
            }
            if (drin)
            {
                _fernNeu.Add(i);
            }
        }
        if (!_fernNeu.SetEquals(_fernSichtbar))
        {
            _fernSichtbar.Clear();
            _fernSichtbar.UnionWith(_fernNeu);
            FernBauen();
        }
    }

    private void FernVorbereiten(ShaderMaterial material)
    {
        if (_d is null)
        {
            return;
        }
        var i = _d.Netze.FindIndex(n => n.Art == 11);
        if (i < 0)
        {
            return;
        }
        var n = _d.Netze[i];
        var anzahl = n.Ecken.Length / 9;
        _fernLage = new Vector3[anzahl];
        _fernNormale = new Vector3[anzahl];
        _fernFarbe = new float[anzahl * 3];
        for (var e = 0; e < anzahl; e++)
        {
            var o = e * 9;
            _fernLage[e] = new Vector3(n.Ecken[o], n.Ecken[o + 1], n.Ecken[o + 2]);
            var nv = new Vector3(n.Ecken[o + 3], n.Ecken[o + 4], n.Ecken[o + 5]);
            _fernNormale[e] = nv.LengthSquared() > 1e-12f ? nv.Normalized() : Vector3.Up;
            _fernFarbe[e * 3] = n.Ecken[o + 6];
            _fernFarbe[(e * 3) + 1] = n.Ecken[o + 7];
            _fernFarbe[(e * 3) + 2] = n.Ecken[o + 8];
        }
        _fernIndizes = n.Indizes;
        _fern = new MeshInstance3D { MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_fern);
        _koerper.Add(_fern);
    }

    /// <summary>Geladene Stadtteile nach der Figur nachfuehren und die Netze schalten (nur bei Aenderung, oder mit
    /// <paramref name="neu"/> nach einer Grafik-Aenderung).</summary>
    private void KachelnAnwenden(bool neu)
    {
        if (_d is null || _d.Kacheln.Count == 0)
        {
            return;
        }
        var geaendert = neu || _gruenAngewandt != _g.Gruen || _teilAngewandt != _g.Teil;
        for (var i = 0; i < _d.Kacheln.Count; i++)
        {
            var a = _d.Kacheln[i].Abstand(_ort.X, _ort.Z);
            if (a <= _d.Nah && _geladen.Add(i))
            {
                geaendert = true;
            }
            else if (a > _d.NahWeg && _geladen.Remove(i))
            {
                geaendert = true;
            }
        }
        if (!geaendert)
        {
            return;
        }
        _gruenAngewandt = _g.Gruen;
        _teilAngewandt = _g.Teil;
        var teil = _g.Teil;
        var sichtbar = new HashSet<int>();
        for (var i = 0; i < _d.Kacheln.Count; i++)
        {
            if (!_geladen.Contains(i) || teil is 1 or 4)
            {
                continue;
            }
            var k = _d.Kacheln[i];
            sichtbar.Add(_g.Gruen ? k.FestMit : k.FestOhne);
            if (teil == 2)
            {
                continue;
            }
            foreach (var h in _g.Gruen ? k.HausMit : k.HausOhne)
            {
                sichtbar.Add(h);
            }
        }
        for (var i = 0; i < _netzKnoten.Length; i++)
        {
            if (_netzKnoten[i] is { } n && _d.Netze[i].Art is 12 or 13 or 1)
            {
                n.Visible = sichtbar.Contains(i);
            }
            else if (_netzKnoten[i] is { } am && _d.Netze[i].Art == 4)
            {
                am.Visible = teil == 0;
            }
            else if (_netzKnoten[i] is { } boden && _d.Netze[i].Art == 10)
            {
                // GP-15 Untergrenze: Teil 4 = leere Szene (auch ohne Boden)
                boden.Visible = teil != 4;
            }
        }
        foreach (var (knoten, gruen) in _saetzeKnoten)
        {
            if (knoten is not null)
            {
                knoten.Visible = (!gruen || _g.Gruen) && teil == 0;
            }
        }
        FernBauen();
        _instanzenNeu = true;
        if (_fern is not null)
        {
            _fern.Visible = teil is not (1 or 4);
        }
    }

    /// <summary>Ein Netz aus den Fernkaesten aller nicht geladenen Stadtteile (gleiche Ecken, nur ihre Indexbereiche).</summary>
    private void FernBauen()
    {
        if (_fern is null || _d is null)
        {
            return;
        }
        var ix = new List<int>();
        for (var i = 0; i < _d.Kacheln.Count; i++)
        {
            var k = _d.Kacheln[i];
            if (!_geladen.Contains(i) && k.FernAnzahl > 0 && _fernSichtbar.Contains(i))
            {
                ix.AddRange(_fernIndizes.AsSpan(k.FernStart, k.FernAnzahl).ToArray());
            }
        }
        if (ix.Count == 0)
        {
            _fern.Mesh = null;
            return;
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _fernLage;
        arrays[(int)Mesh.ArrayType.Normal] = _fernNormale;
        arrays[(int)Mesh.ArrayType.Custom0] = _fernFarbe;
        arrays[(int)Mesh.ArrayType.Index] = ix.ToArray();
        var mesh = new ArrayMesh();
        var format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, null, null, format);
        _fern.Mesh = mesh;
    }
}
