// A 1.65.0 (Weisung P12-945 Frage 1 = a, Antwort auf B2P-50b): Strumpf am Knoechel. Bei Frau Hosenanzug und Frau Jacke zeigt der flache
// Schuh den Fussruecken, die Hose endet ueber dem Schuh; dazwischen sah man Haut (Pruefung "Haut am Knoechel" rot, Hosenanzug 194,
// Jacke 13 Bilder). Die Haut von Fuss und Unterschenkel (Knochen calf, foot, ball) bekommt bei diesen zwei Outfits eine feste
// Strumpffarbe; die Form bleibt gleich (dieselben Dreiecke, nur eine eigene Teilflaeche des Haut-Netzes mit eigenem Material).
// Das Material heisst wie die Stoffe der Kleidungswelle (<koerper>_KW_strumpf__Strumpf, Farbe fest ueber Outfits.Stoff), damit das
// Spiel es wie einen festen Stoff einfaerbt und nie mit der gewaehlten Hautfarbe. Die Pruefungen zaehlen es als Stoff, nicht als
// Haut (FigurOberteilPruefung.Raster, Pruefszene); Gegenprobe "Strumpf aus" (FigurKnoechelPruefung) zaehlt es als Haut und muss rot sein.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurStrumpf
{
    /// <summary>Name des Materials in der Quelle (FigurBau.Material setzt den Koerper davor).</summary>
    public const string MaterialName = "KW_strumpf__Strumpf";

    /// <summary>Knochen der Haut, die der Strumpf bedeckt (wie FigurKnoechelPruefung.BeinKnochen).</summary>
    public static readonly string[] Knochen = FigurKnoechelPruefung.BeinKnochen;

    /// <summary>Outfits mit Strumpf (Nico/Chat P12-945: nur diese zwei).</summary>
    public static bool Traegt(string koerper, string kleidung) => koerper == "frau" && kleidung is "hosenanzug" or "jacke";

    public static bool IstStrumpf(string material) => material.Contains("KW_strumpf_", StringComparison.Ordinal);

    /// <summary>
    /// Haut-Netz mit Strumpf: jedes Dreieck mit mindestens einer Ecke an Fuss oder Unterschenkel (staerkster Knochen) kommt aus seiner
    /// Teilflaeche in eine neue Teilflaeche mit dem Strumpf-Material (Ecken unveraendert, Daten kompakt). Gibt das neue Netz und die
    /// Zahl der Strumpf-Dreiecke zurueck.
    /// </summary>
    public static (ArrayMesh Netz, int Dreiecke) Anlegen(Skeleton3D sk, ArrayMesh haut, Skin skin)
    {
        var hs = FigurNetz.HautVon(sk, haut, skin, null);
        var neu = new ArrayMesh { ResourceName = haut.ResourceName };
        var strumpf = new List<(Godot.Collections.Array Ar, int[] Idx, Mesh.ArrayFormat Fmt)>();
        var zahl = 0;
        for (var k = 0; k < haut.GetSurfaceCount(); k++)
        {
            var h = hs[k];
            bool AmBein(int v)
            {
                var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                return Knochen.Any(n => bn.Contains(n, StringComparison.Ordinal));
            }
            var bleibt = new List<int>();
            var bein = new List<int>();
            for (var i = 0; i + 2 < h.Idx.Length; i += 3)
            {
                var ziel = AmBein(h.Idx[i]) || AmBein(h.Idx[i + 1]) || AmBein(h.Idx[i + 2]) ? bein : bleibt;
                ziel.AddRange([h.Idx[i], h.Idx[i + 1], h.Idx[i + 2]]);
            }
            var fmt = FigurNetz.Format(haut, k, h.St);
            var ar = haut.SurfaceGetArrays(k);
            if (bein.Count > 0)
            {
                var ar2 = haut.SurfaceGetArrays(k);
                FigurNetz.Kompakt(ar2, [.. bein]);
                strumpf.Add((ar2, [.. bein], fmt));
                zahl += bein.Count / 3;
                FigurNetz.Kompakt(ar, [.. bleibt]);
            }
            if (bleibt.Count == 0) { continue; }
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, fmt);
            neu.SurfaceSetMaterial(neu.GetSurfaceCount() - 1, haut.SurfaceGetMaterial(k));
        }
        if (strumpf.Count == 0) { throw new InvalidOperationException("Strumpf: keine Haut an Fuss oder Unterschenkel"); }
        // ein Material fuer alle Strumpf-Teilflaechen: weiss, ohne Bild (die feste Farbe setzt das Spiel, Outfits.Stoff "strumpf")
        var mat = new StandardMaterial3D { ResourceName = MaterialName, AlbedoColor = Colors.White, Roughness = 0.85f };
        foreach (var (ar2, _, fmt) in strumpf)
        {
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar2, null, null, fmt);
            neu.SurfaceSetMaterial(neu.GetSurfaceCount() - 1, mat);
        }
        return (neu, zahl);
    }
}
