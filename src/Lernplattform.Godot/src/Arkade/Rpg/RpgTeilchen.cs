using System;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>Kleine leuchtende oder dunkle Splitter (Asche, Funken, Seelenstaub): ein Zeichenaufruf fuer alle, ohne eigene Knoten je Stoss.</summary>
public sealed partial class RpgTeilchen : MultiMeshInstance3D
{
    private const int Hoechstens = 360;

    private struct Eins
    {
        public Vector3 Ort, Tempo;
        public Color Farbe;
        public float Alter, Dauer, Groesse, Auftrieb;
    }

    private readonly Eins[] _alle = new Eins[Hoechstens];
    private readonly Random _w = new(11);
    private int _naechstes;

    public void Bauen()
    {
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new BoxMesh { Size = Vector3.One }, InstanceCount = Hoechstens, VisibleInstanceCount = 0 };
        MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = new Aabb(new Vector3(-50, -5, -50), new Vector3(120, 20, 120));
    }

    private float Z(float a, float b) => a + (_w.NextSingle() * (b - a));

    public void Stoss(Vector3 ort, Color farbe, int anzahl, float tempo, float dauer, float groesse, float auftrieb = -3f)
    {
        for (var i = 0; i < anzahl; i++)
        {
            var w = Z(0, MathF.Tau);
            Neu(ort + new Vector3(Z(-0.15f, 0.15f), Z(-0.4f, 0.4f) * MathF.Min(1, anzahl / 8f), Z(-0.15f, 0.15f)), new Vector3(MathF.Cos(w), Z(0.1f, 1.1f), MathF.Sin(w)) * Z(0.4f, 1f) * tempo, farbe, dauer * Z(0.6f, 1.1f), groesse * Z(0.6f, 1.3f), auftrieb);
        }
    }

    /// <summary>Ring, der vom Boden aufsteigt (Krieger rufen, Heilen).</summary>
    public void Ring(Vector3 ort, Color farbe, int anzahl, float radius)
    {
        for (var i = 0; i < anzahl; i++)
        {
            var w = i * MathF.Tau / anzahl;
            var r = new Vector3(MathF.Cos(w), 0, MathF.Sin(w));
            Neu(ort + (r * radius), new Vector3(-r.Z, Z(1.2f, 2.6f), r.X) * 0.8f, farbe, Z(0.6f, 1.0f), Z(0.05f, 0.08f), 0.4f);
        }
    }

    private void Neu(Vector3 ort, Vector3 tempo, Color farbe, float dauer, float groesse, float auftrieb)
    {
        _alle[_naechstes] = new Eins { Ort = ort, Tempo = tempo, Farbe = farbe, Dauer = dauer, Groesse = groesse, Auftrieb = auftrieb };
        _naechstes = (_naechstes + 1) % Hoechstens;
    }

    public void Weiter(float zeit)
    {
        var n = 0;
        for (var i = 0; i < _alle.Length; i++)
        {
            ref var t = ref _alle[i];
            if (t.Alter >= t.Dauer) { continue; }
            t.Alter += zeit;
            t.Tempo.Y += t.Auftrieb * zeit;
            t.Ort += t.Tempo * zeit;
            if (t.Ort.Y < 0.03f) { t.Ort.Y = 0.03f; t.Tempo *= 0.6f; }
            var g = t.Groesse * MathF.Max(0.01f, 1f - (t.Alter / t.Dauer));
            Multimesh.SetInstanceTransform(n, new Transform3D(new Basis(new Vector3(0.6f, 0.8f, 0), t.Alter * 7f).Scaled(Vector3.One * g), t.Ort));
            Multimesh.SetInstanceColor(n++, t.Farbe);
        }
        Multimesh.VisibleInstanceCount = n;
    }
}
