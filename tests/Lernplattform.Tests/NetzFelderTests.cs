using System.Text.RegularExpressions;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung EE-W35 Punkt 4 (Befund Laternenwacht AR-21): Netz-Felder gehen nur ueber <c>NetzFelder</c> (src/Lernplattform.GodotEngine/NetzFelder.cs),
/// das jedes Feld bis nach dem Godot-Aufruf festhaelt. Direkte Aufrufe von <c>AddSurfaceFromArrays</c>/<c>ImporterMesh.AddSurface</c> und Lesen oder
/// Schreiben ueber <c>feld[(int)Mesh.ArrayType.X]</c> lassen die Speicherbereinigung ein Feld mitten im Aufruf wegraeumen. Gilt fuer alle
/// Godot-Teile (Spiel mit Arkade, Werkzeug, Stadt-Darstellung). Die Gegenprobe zeigt, dass die Muster gefunden werden.
/// </summary>
public class NetzFelderTests
{
    private static readonly string[] Ordner = ["src/Lernplattform.Godot", "src/Lernplattform.GodotEngine", "src/Stadtbau.Godot"];

    private static readonly Regex[] Verboten =
    [
        new(@"\.AddSurfaceFromArrays\(", RegexOptions.Compiled),
        new(@"\bim\.AddSurface\(|ImporterMesh\(\)\.AddSurface\(|\.AddSurface\(\s*Mesh\.PrimitiveType", RegexOptions.Compiled),
        new(@"\[\s*\(int\)\s*Mesh\.ArrayType\.(?!Max\b)\w+\s*\]", RegexOptions.Compiled),
    ];

    private static string Wurzel()
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !File.Exists(Path.Combine(ordner.FullName, "Directory.Build.props")))
        {
            ordner = ordner.Parent;
        }
        return ordner!.FullName;
    }

    /// <summary>Funde in einem Quelltext (Kommentarzeilen zaehlen nicht).</summary>
    public static List<string> Funde(string name, string text)
    {
        var funde = new List<string>();
        var zeilen = text.Split('\n');
        for (var i = 0; i < zeilen.Length; i++)
        {
            var z = zeilen[i].TrimStart();
            if (z.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }
            foreach (var r in Verboten)
            {
                if (r.IsMatch(z))
                {
                    funde.Add($"{name}:{i + 1}: {z.Trim()}");
                }
            }
        }
        return funde;
    }

    [Fact]
    public void NetzFelder_NurUeberDenFestenWeg()
    {
        var w = Wurzel();
        var funde = new List<string>();
        foreach (var o in Ordner)
        {
            foreach (var d in Directory.EnumerateFiles(Path.Combine(w, o), "*.cs", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(w, d).Replace('\\', '/');
                if (rel.Contains("/obj/", StringComparison.Ordinal) || rel.Contains("/bin/", StringComparison.Ordinal) || rel.Contains("/.godot/", StringComparison.Ordinal)
                    || rel == "src/Lernplattform.GodotEngine/NetzFelder.cs")
                {
                    continue;
                }
                funde.AddRange(Funde(rel, File.ReadAllText(d)));
            }
        }
        Assert.True(funde.Count == 0, "Netz-Felder nur ueber NetzFelder (Flaeche/Hole/Wert/Art/Eintragen), sonst raeumt C# ein Feld mitten im Godot-Aufruf weg:\n" + string.Join("\n", funde));
    }

    [Fact]
    public void Gegenprobe_FindetDieAltenMuster()
    {
        const string alt = """
            arrays[(int)Mesh.ArrayType.Vertex] = lage;
            var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, null, null, format);
            im.AddSurface(Mesh.PrimitiveType.Triangles, m.SurfaceGetArrays(k), null, null, stoff, "", 0);
            arrays.Resize((int)Mesh.ArrayType.Max);
            // mesh.AddSurfaceFromArrays im Kommentar zaehlt nicht
            """;
        Assert.Equal(4, Funde("alt.cs", alt).Count);
    }
}
