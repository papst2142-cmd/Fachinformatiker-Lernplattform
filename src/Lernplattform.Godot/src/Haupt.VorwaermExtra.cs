using Godot;
using M = Lernplattform.GodotTeil.TafelModell;

namespace Lernplattform.GodotSpiel;

/// <summary>
/// Umstieg Godot (Weisung GU-19 Punkt 2, Lauf 89 Runde 1 mit frischem Shader-Speicher: Tafel Firma 1 952 ms und Innenraum betreten
/// 748 ms reine Godot-Zeit): Compatibility uebersetzt ein Programm erst, wenn zum ersten Mal damit gezeichnet wird. Die Netze der
/// Stadt waermt <see cref="VorwaermSchritt"/> schon vor; dazu jetzt im letzten Teil (Saetze und Fern) auch
/// <list type="bullet">
/// <item>die Zeichenarten der Tafel, die erst spaeter vorkommen (Liniendiagramm der Firma mit geglaetteter Linie und Punkten,
/// Verlauf-Flaeche, runde Flaeche, Schrift), mit genau den Zeichen-Aufrufen der Tafel (<see cref="DiagrammZeichnen"/>,
/// <see cref="TafelMalen.Flaeche"/>), auf einer Ebene direkt unter dem Startbild (verdeckt, der Spieler sieht sie nie);</item>
/// <item>die beiden Materialien des Innenraums (<see cref="InnenMaterial"/>, Sommer-Shader innen, mit und ohne Durchsicht) auf
/// einem kleinen Dreieck in der Mitte des Teils, mit demselben Eckformat wie <see cref="InnenNetz"/>.</item>
/// </list>
/// Danach wird alles wieder entfernt; die Innen-Materialien bleiben (sie sind fest auf Tageslicht und werden beim Betreten ohnehin
/// so angelegt). Gegenprobe: <c>--ohne-vorwaermen-extra</c> (wie bis GU-14).
/// </summary>
public partial class Haupt
{
    private CanvasLayer? _vorwaermLeinwand;
    private Node3D? _vorwaermInnen;

    /// <summary>Ebene der Vorwaerm-Leinwand: direkt unter dem Startbild, ueber allen Spiel-Ebenen (Tafel 6, Hinweise 7, Dialoge 8).</summary>
    public const int VorwaermLeinwandEbene = StartbildEbene - 1;

    private bool VorwaermExtraAn => !Arg("--ohne-vorwaermen-extra");

    /// <summary>Im letzten Vorwaerm-Teil: Tafel-Zeichenarten (nur unter dem Startbild) und Innenraum-Materialien an <paramref name="mitte"/>.</summary>
    private void VorwaermExtraZeigen(Vector3 mitte)
    {
        if (!VorwaermExtraAn)
        {
            return;
        }
        if (_vorwaermLeinwand is null && _startbild is not null)
        {
            _vorwaermLeinwand = new CanvasLayer { Layer = VorwaermLeinwandEbene, Name = "VorwaermLeinwand" };
            var reihe = new VBoxContainer { Position = new Vector2(16, 16), Size = new Vector2(320, 240) };
            var d = new M.LinienDiagramm(120, "green");
            d.Daten(["Tag 1", "Tag 3"], "Geld", [1.0, 3.0, 2.0]);
            var diagramm = DiagrammZeichnen(d);
            diagramm.CustomMinimumSize = new Vector2(300, Px(d.Hoehe));
            reihe.AddChild(diagramm);
            var flaechen = new Zeichenflaeche { CustomMinimumSize = new Vector2(300, 60) };
            flaechen.Malen = f =>
            {
                TafelMalen.Flaeche(f, new Rect2(0, 0, 140, 50), TafelFarbe("panel"), TafelFarbe("accent"), TafelFarbe("border"), 1, 8);
                TafelMalen.Flaeche(f, new Rect2(150, 0, 140, 50), TafelFarbe("panel"), null, TafelFarbe("border"), 1, 8);
            };
            reihe.AddChild(flaechen);
            _vorwaermLeinwand.AddChild(reihe);
            AddChild(_vorwaermLeinwand);
        }
        if (_vorwaermInnen is null && _stadtShader is not null && _materialien.Count > 0)
        {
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
        arrays[(int)Mesh.ArrayType.Vertex] = lage;
        arrays[(int)Mesh.ArrayType.Normal] = normale;
        arrays[(int)Mesh.ArrayType.Custom0] = farbe;
        arrays[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2, 0, 2, 1 };
        var mesh = new ArrayMesh();
        var format = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, null, null, format);
        return new MeshInstance3D { Mesh = mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    /// <summary>Nach dem letzten Vorwaerm-Bild: Leinwand und Dreiecke entfernen.</summary>
    private void VorwaermExtraEntfernen()
    {
        _vorwaermLeinwand?.QueueFree();
        _vorwaermLeinwand = null;
        _vorwaermInnen?.QueueFree();
        _vorwaermInnen = null;
    }
}
