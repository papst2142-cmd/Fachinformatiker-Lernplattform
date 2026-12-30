using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Kurze Wege von Aeterna, um Netze, Stoffe, Bilder und Rahmen an Godot zu uebergeben und dabei festzuhalten; Grund und Eingabe-Ereignisse:
/// <see cref="ArkadeFesthalten"/> (gemeinsame Grundlage). Belastungsproben: <c>--spielprobe speicher_eingaben [--touch]</c>.
/// </summary>
public static class AeFesthalten
{
    public static MeshInstance3D Koerper(Mesh? netz, Material? stoff, string name)
    {
        var k = new MeshInstance3D { Mesh = netz, MaterialOverride = stoff, Name = name };
        GC.KeepAlive(netz);
        GC.KeepAlive(stoff);
        return k;
    }

    public static ShaderMaterial Stoff(string code)
    {
        var shader = new Shader { Code = code };
        var stoff = new ShaderMaterial { Shader = shader };
        GC.KeepAlive(shader);
        return stoff;
    }

    public static void Bild(this ShaderMaterial stoff, string name, Texture bild)
    {
        stoff.SetShaderParameter(name, bild);
        GC.KeepAlive(bild);
    }

    public static void Rahmen(this Control feld, string name, StyleBox rahmen)
    {
        feld.AddThemeStyleboxOverride(name, rahmen);
        GC.KeepAlive(rahmen);
    }

    public static void Rahmen(this Theme stil, string name, string art, StyleBox rahmen)
    {
        stil.SetStylebox(name, art, rahmen);
        GC.KeepAlive(rahmen);
    }
}
