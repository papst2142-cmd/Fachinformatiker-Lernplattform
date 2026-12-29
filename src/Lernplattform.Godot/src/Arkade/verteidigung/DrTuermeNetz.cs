using Godot;
using Godot.Collections;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Alle Tuerme und leeren Sockel einer Karte als EIN Netz (ein Zeichenaufruf) und ihr Schatten als ein zweites, grobes. Neu gebaut wird nur, wenn
/// sich ein Turm aendert; das Zielen dreht Schuetzen und Rohre im Shader. Ueber <see cref="Obergrenze"/> Dreiecken bekommen die Tuerme, bei
/// denen es am meisten bringt, ihre ferne Fassung.
/// </summary>
public sealed partial class DrTuermeNetz : Node3D
{
    public const int Obergrenze = 20_000;
    private const int WinkelPlaetze = 16;
    private const Mesh.ArrayFormat Format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);

    private readonly DrBild _bild;
    private readonly ShaderMaterial _material = DrBild.Shader("tuerme");
    private readonly MeshInstance3D _tuerme = new() { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    private readonly MeshInstance3D _schatten = new() { CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly };
    private readonly System.Collections.Generic.Dictionary<string, Teil> _teile = new(StringComparer.Ordinal);
    private readonly Transform3D[] _lagen;
    private readonly float[] _winkel = new float[WinkelPlaetze];
    private readonly Dictionary _angaben = DrBild.Lesen("modelle.json");
    private string[] _stand = [];

    public DrTuermeNetz(DrBild bild)
    {
        _bild = bild;
        _lagen = [.. Enumerable.Range(0, bild.Karte.Sockel.Length).Select(bild.SockelLage)];
        if (_lagen.Length > WinkelPlaetze)
        {
            throw new InvalidOperationException($"{_lagen.Length} Sockel, der Shader kennt {WinkelPlaetze}");
        }
        _tuerme.MaterialOverride = _schatten.MaterialOverride = _material;
        AddChild(_tuerme);
        AddChild(_schatten);
    }

    private sealed record Teil(Vector3[] Ort, Vector3[] Normale, Color[] Farbe, Vector2[] Leuchten, float[] Drehen, int[] Ecken);

    /// <summary>Drehung des Sockels <paramref name="i"/> gegenueber der Welt (Blick zum Weg).</summary>
    private float Grundwinkel(int i) => _lagen[i].Basis.GetEuler().Y;

    /// <summary>Netz und Drehwinkel an den Spielstand anpassen; <paramref name="dauer"/> = Sekunden seit dem letzten Bild (Drehen mit Tempo).</summary>
    public void Zeigen(IReadOnlyList<DrTurm?> tuerme, float dauer)
    {
        var stand = tuerme.Select(t => t is null ? "sockel" : $"turm_{t.Art}_{t.Stufe + 1}").ToArray();
        if (!stand.SequenceEqual(_stand))
        {
            Bauen(stand);
            _stand = stand;
        }
        for (var i = 0; i < tuerme.Count; i++)
        {
            // ohne Turm oder vor dem ersten Schuss: Blick zum Weg
            var ziel = tuerme[i] is { HatGezielt: true } t ? Mathf.Wrap(Mathf.Atan2(-t.Blick.X, -t.Blick.Y) - Grundwinkel(i), -Mathf.Pi, Mathf.Pi) : 0;
            _winkel[i] = Mathf.RotateToward(_winkel[i], ziel, dauer * 9);
        }
        _material.SetShaderParameter("winkel", _winkel);
    }

    /// <summary>Muendung des Turms auf Sockel <paramref name="i"/> in der Welt, mitgedreht. Ist er im selben Augenblick verkauft worden, die Stelle ueber dem Sockel.</summary>
    public Vector3 Muendung(int i)
    {
        var a = _angaben[_stand[i]].AsGodotDictionary();
        if (!a.ContainsKey("muendung"))
        {
            return _lagen[i] * new Vector3(0, 2, 0);
        }
        var m = a["muendung"].AsFloat32Array();
        var d = a["drehpunkt"].AsFloat32Array();
        var punkt = new Vector3(d[0], 0, d[1]);
        var dreht = _stand[i].Contains("bogen", StringComparison.Ordinal) || _stand[i].Contains("kanone", StringComparison.Ordinal);
        return _lagen[i] * (((new Vector3(m[0], m[1], m[2]) - punkt).Rotated(Vector3.Up, dreht ? _winkel[i] : 0)) + punkt);
    }

    private Teil Lesen(string name)
    {
        if (!_teile.TryGetValue(name, out var t))
        {
            var f = _bild.Modell(name).SurfaceGetArrays(0);
            t = _teile[name] = new Teil(f[(int)Mesh.ArrayType.Vertex].AsVector3Array(), f[(int)Mesh.ArrayType.Normal].AsVector3Array(), f[(int)Mesh.ArrayType.Color].AsColorArray(),
                f[(int)Mesh.ArrayType.TexUV2].AsVector2Array(), f[(int)Mesh.ArrayType.Custom0].AsFloat32Array(), f[(int)Mesh.ArrayType.Index].AsInt32Array());
            if (t.Drehen.Length != t.Ort.Length * 3)
            {
                throw new InvalidOperationException($"{name}: {t.Drehen.Length} Drehangaben fuer {t.Ort.Length} Ecken");
            }
        }
        return t;
    }

    private void Bauen(string[] stand)
    {
        var fern = new bool[stand.Length];
        int Dreiecke(int i, bool f) => Lesen(stand[i] + (f ? "_fern" : "")).Ecken.Length / 3;
        while (Enumerable.Range(0, stand.Length).Sum(i => Dreiecke(i, fern[i])) > Obergrenze)
        {
            var i = Enumerable.Range(0, stand.Length).Where(k => !fern[k]).DefaultIfEmpty(-1).MaxBy(k => k < 0 ? 0 : Dreiecke(k, false) - Dreiecke(k, true));
            if (i < 0)
            {
                break;
            }
            fern[i] = true;
        }
        _tuerme.Mesh = Zusammen([.. stand.Select((n, i) => Lesen(n + (fern[i] ? "_fern" : "")))]);
        _schatten.Mesh = Zusammen([.. stand.Select(n => Lesen(n + "_grob"))]);
    }

    // fehlende Angaben legt die Godot-Anbindung bei jedem Aufruf als leere Felder an, die niemand festhaelt: einmal anlegen und behalten
    private static readonly Godot.Collections.Array<Godot.Collections.Array> KeineFormen = [];
    private static readonly Godot.Collections.Dictionary KeineFernstufen = [];

    private ArrayMesh Zusammen(Teil[] teile)
    {
        var ecken = teile.Sum(t => t.Ort.Length);
        var ort = new Vector3[ecken];
        var normale = new Vector3[ecken];
        var farbe = new Color[ecken];
        var leuchten = new Vector2[ecken];
        var drehen = new float[ecken * 4];
        var index = new int[teile.Sum(t => t.Ecken.Length)];
        var (v, k) = (0, 0);
        for (var s = 0; s < teile.Length; s++)
        {
            var t = teile[s];
            var lage = _lagen[s];
            var dreh = lage.Basis.Orthonormalized();
            foreach (var e in t.Ecken)
            {
                index[k++] = v + e;
            }
            for (var e = 0; e < t.Ort.Length; e++, v++)
            {
                ort[v] = lage * t.Ort[e];
                normale[v] = dreh * t.Normale[e];
                farbe[v] = t.Farbe[e];
                leuchten[v] = t.Leuchten[e];
                var punkt = lage * new Vector3(t.Drehen[e * 3], 0, t.Drehen[(e * 3) + 1]);
                (drehen[v * 4], drehen[(v * 4) + 1], drehen[(v * 4) + 2], drehen[(v * 4) + 3]) = (punkt.X, punkt.Z, t.Drehen[(e * 3) + 2], s);
            }
        }
        // Jedes Feld in einer eigenen Variablen halten: raeumt C# es weg, waehrend Godot noch liest, stuerzt das Programm ab (Lehre EE-W35)
        using Variant a = ort, b = normale, c = farbe, d = leuchten, f = drehen, g = index;
        using var alle = new Godot.Collections.Array();
        alle.Resize((int)Mesh.ArrayType.Max);
        alle[(int)Mesh.ArrayType.Vertex] = a;
        alle[(int)Mesh.ArrayType.Normal] = b;
        alle[(int)Mesh.ArrayType.Color] = c;
        alle[(int)Mesh.ArrayType.TexUV2] = d;
        alle[(int)Mesh.ArrayType.Custom0] = f;
        alle[(int)Mesh.ArrayType.Index] = g;
        var netz = new ArrayMesh();
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, alle, KeineFormen, KeineFernstufen, Format);
        GC.KeepAlive(alle);
        return ArkadeFesthalten.Halten(netz);
    }
}
