using System;
using Godot;
using Felder = Godot.Collections.Array;

namespace Lernplattform.GodotEngine;

/// <summary>
/// Einziger Weg fuer Netz-Felder zwischen C# und Godot (Weisung EE-W35 Punkt 4, Befund Laternenwacht AR-21). Godots Felder
/// (<see cref="Felder"/>, <see cref="Godot.Collections.Dictionary"/>, <see cref="Variant"/>) gehoeren der Speicherbereinigung von C#. Godots erzeugte
/// Anbindung haelt bei einem Aufruf nur das Objekt selbst fest (<c>GC.KeepAlive(this)</c>), nie die uebergebenen Felder; fuer eine fehlende Angabe
/// (<c>null</c>) legt sie ein leeres Feld an, das sofort niemandem mehr gehoert. Wird ein Feld nach dem Aufruf nicht mehr gebraucht, darf die
/// Bereinigung es schon MITTEN im Aufruf wegraeumen, und Godot liest freien Speicher (Folgen: "p_arrays.size() != ARRAY_MAX", fehlende Flaechen,
/// Absturz). Darum halten die Wege hier jedes beteiligte Feld bis nach dem Aufruf fest; ein eigener Wert wird danach sofort freigegeben.
/// Andere Stellen rufen <c>AddSurfaceFromArrays</c>/<c>AddSurface</c> nicht selbst auf und lesen oder schreiben Netz-Felder nicht ueber den Zeiger
/// (Quelltext-Test <c>NetzFelderTests</c>).
/// </summary>
public static class NetzFelder
{
    // leere Angaben fuer Mischformen und Fernstufen: einmal angelegt und fuer immer festgehalten (Godot liest sie nur; laesst man sie weg, legt die
    // Anbindung bei jedem Aufruf neue an, die niemand haelt)
    private static readonly Godot.Collections.Array<Felder> KeineFormen = [];
    private static readonly Godot.Collections.Dictionary KeineFernstufen = [];

    /// <summary>Haengt eine Flaeche an (ohne Mischformen und Fernstufen), alle Felder bis nach dem Aufruf festgehalten.</summary>
    public static void Flaeche(ArrayMesh netz, Mesh.PrimitiveType art, Felder felder, Mesh.ArrayFormat format = 0)
    {
        netz.AddSurfaceFromArrays(art, felder, KeineFormen, KeineFernstufen, format);
        GC.KeepAlive(felder);
    }

    /// <summary>Wie <see cref="Flaeche(ArrayMesh, Mesh.PrimitiveType, Felder, Mesh.ArrayFormat)"/>, mit Fernstufen (Schwelle, Ecken).</summary>
    public static void Flaeche(ArrayMesh netz, Mesh.PrimitiveType art, Felder felder, Godot.Collections.Dictionary fernstufen, Mesh.ArrayFormat format)
    {
        netz.AddSurfaceFromArrays(art, felder, KeineFormen, fernstufen, format);
        GC.KeepAlive(felder);
        GC.KeepAlive(fernstufen);
    }

    /// <summary>Wie <see cref="Flaeche(ArrayMesh, Mesh.PrimitiveType, Felder, Mesh.ArrayFormat)"/> fuer ein <see cref="ImporterMesh"/>.</summary>
    public static void Flaeche(ImporterMesh netz, Mesh.PrimitiveType art, Felder felder, Material? stoff, string name, ulong format)
    {
        netz.AddSurface(art, felder, KeineFormen, KeineFernstufen, stoff, name, format);
        GC.KeepAlive(felder);
        GC.KeepAlive(stoff);
    }

    /// <summary>Liest ein Feld (z. B. <c>Vector3[]</c>); der gelesene Wert und das Feld bleiben bis nach dem Umwandeln fest.</summary>
    public static T Hole<[MustBeVariant] T>(this Felder felder, Mesh.ArrayType was)
    {
        using var wert = felder[(int)was];
        var ergebnis = wert.As<T>();
        GC.KeepAlive(felder);
        return ergebnis;
    }

    /// <summary>Liest ein Feld als eigenen Wert (zum Weitergeben an <see cref="Eintragen"/>, das ihn danach freigibt).</summary>
    public static Variant Wert(this Felder felder, Mesh.ArrayType was)
    {
        var wert = felder[(int)was];
        GC.KeepAlive(felder);
        return wert;
    }

    /// <summary>Art des Feldes (Nil = das Netz hat es nicht).</summary>
    public static Variant.Type Art(this Felder felder, Mesh.ArrayType was)
    {
        using var wert = felder[(int)was];
        var art = wert.VariantType;
        GC.KeepAlive(felder);
        return art;
    }

    /// <summary>Setzt ein Feld; Godot kopiert den Wert, der eigene wird danach sofort freigegeben.</summary>
    public static void Eintragen(this Felder felder, Mesh.ArrayType was, Variant wert)
    {
        using (wert)
        {
            felder[(int)was] = wert;
        }
        GC.KeepAlive(felder);
    }
}
