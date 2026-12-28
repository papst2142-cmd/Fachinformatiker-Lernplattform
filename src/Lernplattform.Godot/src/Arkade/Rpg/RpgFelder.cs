using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Ecken eines Netzes lesen und schreiben. Godots Felder (<see cref="Godot.Collections.Array"/>, <see cref="Variant"/>) gehoeren der Speicherbereinigung von C#:
/// wird eines nach einem Aufruf nicht mehr gebraucht, darf sie es schon MITTEN in diesem Aufruf wegraeumen, und Godot liest dann freien Speicher. Belegt mit
/// der Netzprobe: Hallen fehlten ("p_arrays.size() != ARRAY_MAX"), ein Lauf brach mit zerstoertem Speicher ab. <c>using</c> haelt jedes Feld bis nach dem Aufruf fest.
/// </summary>
public static class RpgFelder
{
    public sealed record Teil(Vector3[] Ecken, Vector3[] Richtungen, Color[] Farben, int[] Folge);

    private static readonly ConditionalWeakTable<Mesh, Teil> Bekannt = [];

    /// <summary>Ein festes Bauteil; jedes wird nur einmal aus Godot gelesen, nicht fuer jede Saeule jedes Raums neu.</summary>
    public static Teil Bauteil(Mesh netz) => Bekannt.GetValue(netz, n =>
    {
        using var a = n.SurfaceGetArrays(0);
        var ecken = Lesen(a, Mesh.ArrayType.Vertex, v => v.AsVector3Array());
        return new Teil(ecken, Lesen(a, Mesh.ArrayType.Normal, v => v.AsVector3Array()), Lesen(a, Mesh.ArrayType.Color, v => v.AsColorArray()), Folge(a, ecken.Length));
    });

    public static T Lesen<T>(Godot.Collections.Array a, Mesh.ArrayType was, Func<Variant, T> als)
    {
        using var v = a[(int)was];
        return als(v);
    }

    /// <summary>Wie <see cref="Lesen"/>, aber leer, wenn das Netz dieses Feld nicht hat.</summary>
    public static T? Wenn<T>(Godot.Collections.Array a, Mesh.ArrayType was, Func<Variant, T> als) where T : class =>
        Lesen(a, was, v => v.VariantType == Variant.Type.Nil ? null : als(v));

    /// <summary>Reihenfolge der Ecken; ein Netz ohne eigene Folge zaehlt sie einfach durch.</summary>
    public static int[] Folge(Godot.Collections.Array a, int ecken) => Wenn(a, Mesh.ArrayType.Index, v => v.AsInt32Array()) ?? [.. Enumerable.Range(0, ecken)];

    public static ArrayMesh Netz(params (Mesh.ArrayType Was, Variant Wert)[] felder) => Netz(default, felder);

    public static ArrayMesh Netz(Mesh.ArrayFormat format, params (Mesh.ArrayType Was, Variant Wert)[] felder)
    {
        using var a = new Godot.Collections.Array();
        a.Resize((int)Mesh.ArrayType.Max);
        foreach (var (was, wert) in felder) { using (wert) { a[(int)was] = wert; } }
        var m = RpgHalten.Fest(new ArrayMesh());
        // auch die beiden leeren Angaben selbst halten: laesst man sie weg, legt Godots C#-Schicht sie im Aufruf an, und niemand haelt sie fest
        var keineFormen = new Godot.Collections.Array<Godot.Collections.Array>();
        using var keineFernformen = new Godot.Collections.Dictionary();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, keineFormen, keineFernformen, format);
        GC.KeepAlive(keineFormen);
        return m;
    }
}
