using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

/// <summary>
/// Uebergibt Dinge an Godot und haelt sie dabei fest (nur Aeterna; die gemeinsame Grundlage gehoert Neustart, Weisung ARK-84/110). Godots erzeugte C#-Anbindung haelt bei einem Aufruf nur das Objekt selbst fest, nie das
/// Uebergebene (<c>Input.ParseInputEvent</c> haelt gar nichts). Wer etwas frisch Angelegtes direkt in den Aufruf schreibt, gibt es damit frei: die
/// Speicherbereinigung darf es MITTEN im Aufruf wegraeumen, Godot bekommt dann ein leeres Ereignis oder liest freien Speicher und stuerzt ab
/// (belegt am 28.12.2026: Absturz in <c>Window::_window_input</c>, davor "p_event.is_null()"). Dieselbe Ursache wie bei den Netz-Feldern
/// (<see cref="GodotEngine.NetzFelder"/>). Darum gehen frisch angelegte Ereignisse, Netze, Stoffe und Rahmen nur ueber diese Wege.
/// Knoten brauchen das nicht, sie werden von C# nie weggeraeumt. Belastungsprobe: <c>--spielprobe speicher_eingaben</c>.
/// </summary>
public static class AeFesthalten
{
    /// <summary>Schickt ein Eingabe-Ereignis an Godot (einziger Weg fuer <c>Input.ParseInputEvent</c>).</summary>
    public static void Senden(InputEvent e)
    {
        Input.ParseInputEvent(e);
        GC.KeepAlive(e);
    }

    /// <summary>Schickt ein Ereignis direkt in ein Fenster (einziger Weg fuer <c>Viewport.PushInput</c>).</summary>
    public static void Senden(Viewport fenster, InputEvent e)
    {
        fenster.PushInput(e, inLocalCoords: true);
        GC.KeepAlive(e);
    }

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
