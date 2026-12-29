using Godot;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Umstieg Godot (Weisung GU-19 Punkt 2, Lauf 89 Runde 1 mit frischem Shader-Speicher: Innenraum betreten 748 ms reine Godot-Zeit):
/// Compatibility uebersetzt ein Programm erst, wenn zum ersten Mal damit gezeichnet wird. Die Netze der Stadt waermt
/// <see cref="VorwaermSchritt"/> schon vor; dazu jetzt im letzten Teil (Saetze und Fern) auch die beiden Materialien des Innenraums
/// (<see cref="InnenMaterial"/>, Sommer-Shader innen, mit und ohne Durchsicht) auf einem kleinen Dreieck in der Mitte des Teils, mit
/// demselben Eckformat wie <see cref="InnenNetz"/>. Danach wird das Dreieck entfernt; die Materialien bleiben (sie sind fest auf
/// Tageslicht und werden beim Betreten ohnehin so angelegt). Gegenprobe: <c>--ohne-vorwaermen-extra</c> (wie bis GU-14).
/// Lokal mit ganz leerem Shader-Speicher (Godot und Treiber): Innenraum betreten 1 073 ms ohne, 415-432 ms mit.
/// </summary>
public partial class Haupt
{
    private Node3D? _vorwaermInnen;

    private bool VorwaermExtraAn => !Arg("--ohne-vorwaermen-extra");

    /// <summary>Im letzten Vorwaerm-Teil: Innenraum-Materialien an <paramref name="mitte"/> zeigen.</summary>
    private void VorwaermExtraZeigen(Vector3 mitte)
    {
        if (!VorwaermExtraAn || _vorwaermInnen is not null || _stadtShader is null || _materialien.Count == 0)
        {
            return;
        }
        _innenMat ??= InnenMaterial(0f);
        _innenMatDurch ??= InnenMaterial(1f);
        _vorwaermInnen = new Node3D { Name = "VorwaermInnen", Position = mitte };
        AddChild(_vorwaermInnen);
        var i = 0;
        foreach (var m in (ShaderMaterial[])[_innenMat, _innenMatDurch])
        {
            _vorwaermInnen.AddChild(VorwaermDreieck(m, i++));
        }
    }

    /// <summary>Kleines Doppel-Dreieck (beide Seiten) im Eckformat des Innenraums (Lage, Normale, Farbe in Custom0 als RGB-Float).</summary>
    private static MeshInstance3D VorwaermDreieck(ShaderMaterial material, int nr)
    {
        var x = nr * 2f;
        var lage = new[] { new Vector3(x, 0, 0), new Vector3(x + 1, 0, 0), new Vector3(x, 0, 1) };
        var normale = new[] { Vector3.Up, Vector3.Up, Vector3.Up };
        var farbe = new float[] { 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f };
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays.Eintragen(Mesh.ArrayType.Vertex, lage);
        arrays.Eintragen(Mesh.ArrayType.Normal, normale);
        arrays.Eintragen(Mesh.ArrayType.Custom0, farbe);
        arrays.Eintragen(Mesh.ArrayType.Index, new[] { 0, 1, 2, 0, 2, 1 });
        var mesh = new ArrayMesh();
        var format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        NetzFelder.Flaeche(mesh, Mesh.PrimitiveType.Triangles, arrays, format);
        return new MeshInstance3D { Mesh = mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    /// <summary>Nach dem letzten Vorwaerm-Bild: Dreiecke entfernen.</summary>
    private void VorwaermExtraEntfernen()
    {
        _vorwaermInnen?.QueueFree();
        _vorwaermInnen = null;
    }
}
