using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Ecken eines Netzes lesen und schreiben. Godots Felder (<see cref="Godot.Collections.Array"/>, <see cref="Variant"/>) gehoeren der Speicherbereinigung von C#:
/// wird eines nach einem Aufruf nicht mehr gebraucht, darf sie es schon MITTEN in diesem Aufruf wegraeumen, und Godot liest dann freien Speicher. Belegt mit
/// der Netzprobe: Hallen fehlten ("p_arrays.size() != ARRAY_MAX"), ein Lauf brach mit zerstoertem Speicher ab. <c>using</c> haelt jedes Feld bis nach dem Aufruf fest.
/// </summary>
public static class WachtFelder
{
    public sealed record Teil(Vector3[] Ecken, Vector3[] Richtungen, Color[] Farben, int[] Folge);

    private static readonly ConditionalWeakTable<Mesh, Teil> Bekannt = [];

    /// <summary>Ein Bauteil der Halle; jedes wird nur einmal aus Godot gelesen, nicht fuer jede Saeule jedes Raums neu.</summary>
    public static Teil Bauteil(Mesh netz) => Bekannt.GetValue(netz, n =>
    {
        using var a = n.SurfaceGetArrays(0);
        var ecken = Lesen(a, Mesh.ArrayType.Vertex, v => v.AsVector3Array());
        var folge = Lesen(a, Mesh.ArrayType.Index, v => v.VariantType == Variant.Type.Nil ? null : v.AsInt32Array());
        return new Teil(ecken, Lesen(a, Mesh.ArrayType.Normal, v => v.AsVector3Array()), Lesen(a, Mesh.ArrayType.Color, v => v.AsColorArray()), folge ?? [.. Enumerable.Range(0, ecken.Length)]);
    });

    public static T Lesen<T>(Godot.Collections.Array a, Mesh.ArrayType was, Func<Variant, T> als)
    {
        using var v = a[(int)was];
        return als(v);
    }

    public static ArrayMesh Netz(Vector3[] ecken, Vector3[] richtungen, float[] laengs, Color[] farben, Vector2[] bild, Vector2[] ebene)
    {
        using var a = new Godot.Collections.Array();
        a.Resize((int)Mesh.ArrayType.Max);
        void Setzen(Mesh.ArrayType was, Variant wert) { using (wert) { a[(int)was] = wert; } }
        Setzen(Mesh.ArrayType.Vertex, ecken);
        Setzen(Mesh.ArrayType.Normal, richtungen);
        Setzen(Mesh.ArrayType.Tangent, laengs);
        Setzen(Mesh.ArrayType.Color, farben);
        Setzen(Mesh.ArrayType.TexUV, bild);
        Setzen(Mesh.ArrayType.TexUV2, ebene);
        var m = new ArrayMesh();
        // auch die beiden leeren Angaben selbst halten: laesst man sie weg, legt Godots C#-Schicht sie im Aufruf an, und niemand haelt sie fest
        var keineFormen = new Godot.Collections.Array<Godot.Collections.Array>();
        using var keineFernformen = new Godot.Collections.Dictionary();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, keineFormen, keineFernformen);
        GC.KeepAlive(keineFormen);
        return m;
    }
}
