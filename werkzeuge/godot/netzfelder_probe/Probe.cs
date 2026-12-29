// Belegprobe EE-W35 Punkt 4: ALT = altes Muster der Stadt-Darstellung (Felder nicht festgehalten), NEU = ueber NetzFelder; DRUCK = eigener Strang raeumt ohne Pause auf
using System;
using System.Threading;
using Godot;
public partial class Probe : Node
{
    public override void _Ready()
    {
        var neu = System.Environment.GetEnvironmentVariable("NEU") == "1";
        var druck = System.Environment.GetEnvironmentVariable("DRUCK") == "1";
        var n = int.Parse(System.Environment.GetEnvironmentVariable("N") ?? "20000");
        if (druck) { new Thread(() => { while (true) { GC.Collect(0); GC.WaitForPendingFinalizers(); } }) { IsBackground = true }.Start(); }
        var fehl = 0; var t0 = DateTime.UtcNow;
        for (var i = 0; i < n; i++)
        {
            var m = neu ? Neu(300) : Alt(300);
            if (m.GetSurfaceCount() != 1 || m.SurfaceGetArrayLen(0) != 300) { fehl++; }
        }
        GD.Print($"NETZPROBE neu={neu} druck={druck} n={n} fehl={fehl} ms={(DateTime.UtcNow - t0).TotalMilliseconds:0}");
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        GetTree().Quit();
    }
    static ArrayMesh Alt(int k)
    {
        var lage = new Vector3[k]; var nor = new Vector3[k]; var f = new float[k * 3];
        for (var e = 0; e < k; e++) { lage[e] = new Vector3(e, e % 7, 1); nor[e] = Vector3.Up; }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = lage;
        arrays[(int)Mesh.ArrayType.Normal] = nor;
        arrays[(int)Mesh.ArrayType.Custom0] = f;
        var mesh = new ArrayMesh();
        var format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, null, null, format);
        return mesh;
    }
    static ArrayMesh Neu(int k)
    {
        var lage = new Vector3[k]; var nor = new Vector3[k]; var f = new float[k * 3];
        for (var e = 0; e < k; e++) { lage[e] = new Vector3(e, e % 7, 1); nor[e] = Vector3.Up; }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        Lernplattform.GodotEngine.NetzFelder.Eintragen(arrays, Mesh.ArrayType.Vertex, lage);
        Lernplattform.GodotEngine.NetzFelder.Eintragen(arrays, Mesh.ArrayType.Normal, nor);
        Lernplattform.GodotEngine.NetzFelder.Eintragen(arrays, Mesh.ArrayType.Custom0, f);
        var mesh = new ArrayMesh();
        var format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        Lernplattform.GodotEngine.NetzFelder.Flaeche(mesh, Mesh.PrimitiveType.Triangles, arrays, format);
        return mesh;
    }
}
