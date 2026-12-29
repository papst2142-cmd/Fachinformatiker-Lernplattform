using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Fasst Teile des Baukastens zu einem Netz mit einem Material zusammen (ein Zeichenaufruf je Stueck). Dreiecke, die die Kamera nie von
/// vorn sieht (sie steht immer vor der Station, hoechstens etwa 27 Grad schraeg), fallen weg.
/// </summary>
internal sealed class Netzsammler
{
    private const float Schraeg = 0.5f;

    /// <summary>Weiter hinten (z) steht der Raum, davor der Weg.</summary>
    public const float Rueckwand = -2.5f;

    /// <summary>UV2.y traegt die Hoehe der Lampenreihe des Ortes (Shader <c>station</c>); so tief unten heisst: keine.</summary>
    public const float OhneLampe = -1000;

    /// <summary>Statt der Hoehe der Lampen: dieser Ort liegt im Freien, die Sonne scheint darauf, mit und ohne Strom.</summary>
    public const float ImFreien = -2000;

    /// <summary>Alles, was jetzt dazukommt, wird Vordergrund (<see cref="Station.Vorn"/>), ausser es leuchtet.</summary>
    public bool Vorn;

    private readonly List<Vector3> _orte = [], _normalen = [];
    private readonly List<float> _tangenten = [];
    private readonly List<Vector2> _uv = [], _uv2 = [];
    private readonly List<Color> _farben = [];
    private readonly List<int> _ecken = [];

    /// <param name="grund">Fußboden des Ortes: die Rueckwand wird zu ihm hin dunkler, hohe glatte Teile werden es nach unten hin.</param>
    public void Dazu(Godot.Collections.Array a, Transform3D lage, float schicht, Color ton, float lampe, float grund)
    {
        schicht = Vorn && schicht > -5 ? Station.Vorn : schicht;
        var (v, n, uv, idx) = (a.Hole<Vector3[]>(Mesh.ArrayType.Vertex), a.Hole<Vector3[]>(Mesh.ArrayType.Normal), a.Hole<Vector2[]>(Mesh.ArrayType.TexUV), a.Hole<int[]>(Mesh.ArrayType.Index));
        var t = a.Art(Mesh.ArrayType.Tangent) == Variant.Type.PackedFloat32Array ? a.Hole<float[]>(Mesh.ArrayType.Tangent) : [];
        var normal = lage.Basis.Inverse().Transposed();
        var (tief, hoch) = (float.MaxValue, float.MinValue);
        foreach (var e in v)
        {
            var h = (lage * e).Y;
            (tief, hoch) = (Math.Min(tief, h), Math.Max(hoch, h));
        }
        var neu = new int[v.Length];
        Array.Fill(neu, -1);
        for (var i = 0; i + 2 < idx.Length; i += 3)
        {
            var (p, q, r) = (lage * v[idx[i]], lage * v[idx[i + 1]], lage * v[idx[i + 2]]);
            // Godot: Vorderseite im Uhrzeigersinn
            var f = (r - p).Cross(q - p);
            if (f.Z + (Schraeg * (Math.Abs(f.X) + Math.Abs(f.Y))) <= 0)
            {
                continue;
            }
            for (var j = 0; j < 3; j++)
            {
                var k = idx[i + j];
                if (neu[k] < 0)
                {
                    neu[k] = _orte.Count;
                    var ort = lage * v[k];
                    _orte.Add(ort);
                    _normalen.Add((normal * n[k]).Normalized());
                    var tan = t.Length > 0 ? (lage.Basis * new Vector3(t[k * 4], t[(k * 4) + 1], t[(k * 4) + 2])).Normalized() : Vector3.Right;
                    _tangenten.AddRange([tan.X, tan.Y, tan.Z, t.Length > 0 ? t[(k * 4) + 3] : 1]);
                    _uv.Add(uv.Length > 0 ? uv[k] : Vector2.Zero);
                    _uv2.Add(new(schicht, lampe));
                    var schatten = schicht == -1 && hoch - tief > 0.5f ? Mathf.Lerp(0.78f, 1.06f, (ort.Y - tief) / (hoch - tief)) : 1;
                    schatten *= schicht >= -1 && ort.Z < Rueckwand ? Mathf.Lerp(0.6f, 1, Mathf.SmoothStep(0, 1, Math.Clamp((ort.Y - grund) / 2, 0, 1))) : 1;
                    _farben.Add(new(ton.R * schatten, ton.G * schatten, ton.B * schatten, ton.A));
                }
                _ecken.Add(neu[k]);
            }
        }
    }

    public ArrayMesh Fertig()
    {
        var a = new Godot.Collections.Array();
        a.Resize((int)Mesh.ArrayType.Max);
        a.Eintragen(Mesh.ArrayType.Vertex, _orte.ToArray());
        a.Eintragen(Mesh.ArrayType.Normal, _normalen.ToArray());
        a.Eintragen(Mesh.ArrayType.Tangent, _tangenten.ToArray());
        a.Eintragen(Mesh.ArrayType.TexUV, _uv.ToArray());
        a.Eintragen(Mesh.ArrayType.TexUV2, _uv2.ToArray());
        a.Eintragen(Mesh.ArrayType.Color, _farben.ToArray());
        a.Eintragen(Mesh.ArrayType.Index, _ecken.ToArray());
        var m = new ArrayMesh();
        NetzFelder.Flaeche(m, Mesh.PrimitiveType.Triangles, a);
        return ArkadeFesthalten.Halten(m);
    }
}
