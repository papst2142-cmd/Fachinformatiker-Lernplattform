using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Hinweisschilder im Hintergrund der Welt, nie als Einblendung (Nico 24.12.2026). Sie stehen auf Masten weit hinter dem letzten Sandhuegel:
/// dort wandern sie nur mit gut einem Viertel des Tempos durchs Bild und sind lange zu lesen. Die Tafel liegt ueber der hoechsten Stelle, an die das
/// Boot im Bild kommt, und gleitet erst am Mast herunter, wenn sie zwischen Signal und Abschnittsnamen passt. Bevor sie unter die Anzeige liefe,
/// ist sie wieder oben aus dem Bild. Ein Schild ist ein Netz mit einem Stoff: ein Zeichenaufruf.
/// </summary>
public sealed partial class Schilder : Node3D
{
    private const float Tiefe = -58f, Gross = 3.33f, Gleiten = 0.3f, MastTief = 40f / Gross;

    private sealed class Schild
    {
        public required string Name { get; init; }
        public required float Meter { get; init; }
        public required float Breite { get; init; }
        public required MeshInstance3D Tafel { get; init; }
        /// <summary>0 = oben aus dem Bild, 1 = ganz heruntergelassen.</summary>
        public float Unten { get; set; }
    }

    private readonly List<Schild> _alle = [];
    private float _hoehe;

    /// <summary>Nur fuer die Gegenprobe: keine Tafel verschwindet rechtzeitig, jede zweite haengt ausserdem zu tief.</summary>
    public bool Falsch { get; set; }

    public Schilder()
    {
    }

    public Schilder(IEnumerable<Vorkommen> hinweise, IReadOnlyDictionary<string, Schildtext> texte, Shader stoff, Color mast)
    {
        foreach (var v in hinweise)
        {
            var tafel = new MeshInstance3D { MaterialOverride = new ShaderMaterial { Shader = stoff } };
            ((ShaderMaterial)tafel.MaterialOverride).SetShaderParameter("mast", mast);
            _alle.Add(new Schild { Name = v.Text, Meter = v.Meter, Breite = texte[v.Text].Breite, Tafel = tafel });
            AddChild(tafel);
        }
    }

    /// <summary>Haengt die fertigen Bilder fuer das Geraet auf, mit dem gerade gespielt wird.</summary>
    public void Bebildern(Schilderbuch buch, ArkadeGeraet.Art art)
    {
        foreach (var s in _alle)
        {
            var bild = buch.Bild(s.Name, art)!;
            _hoehe = s.Breite * bild.GetHeight() / bild.GetWidth();
            ((ShaderMaterial)s.Tafel.MaterialOverride).SetShaderParameter("bild", bild);
            s.Tafel.Mesh ??= Netz(s.Breite, _hoehe);
        }
    }

    /// <param name="frei">Von wo bis wo (Bildpunkte) oben keine Anzeige liegt.</param>
    public void Zeigen(Camera3D kamera, Vector2 frei, float feldBreite, float dt)
    {
        var bild = kamera.GetViewport().GetVisibleRect().Size;
        // Meter in der Tiefe der Schilder je Bildpunkt
        var jePunkt = 2 * Mathf.Tan(Mathf.DegToRad(kamera.Fov / 2)) * (kamera.Position.Z - Tiefe) / bild.Y;
        var luft = bild.Y / 150f;
        var himmel = kamera.Position.Y + (bild.Y / 2 * jePunkt);
        var hub = (_hoehe * Gross) + (luft * jePunkt);
        foreach (var s in _alle)
        {
            // zu lesen ist es ab dem Augenblick, in dem sein Meter rechts ins Spielfeld kommt
            var x = s.Meter - (feldBreite / 2) + ((frei.Y - luft - (bild.X / 2)) * jePunkt) - (s.Breite * Gross / 2);
            var links = ((x - kamera.Position.X) / jePunkt) + (bild.X / 2) - (s.Breite * Gross / 2 / jePunkt);
            var rechts = links + (s.Breite * Gross / jePunkt);
            var passt = links > frei.X + luft && rechts < frei.Y;
            s.Unten = Mathf.MoveToward(s.Unten, passt || Falsch ? 1 : 0, dt / Gleiten);
            s.Tafel.Visible = rechts > 0 && links < bild.X;
            s.Tafel.Transform = new Transform3D(Basis.FromScale(Vector3.One * Gross), new Vector3(x, himmel - (Mathf.SmoothStep(0f, 1f, s.Unten) * hub) - (Falsch && _alle.IndexOf(s) % 2 == 1 ? 12 : 0), Tiefe));
        }
    }

    /// <summary>Tafeln, von denen gerade etwas im Bild ist, als Rechteck in Bildpunkten (fuer die Pruefung).</summary>
    public IEnumerable<(string Name, Rect2 Wo, bool Ganz)> ImBild(Camera3D kamera)
    {
        var bild = new Rect2(Vector2.Zero, kamera.GetViewport().GetVisibleRect().Size);
        foreach (var s in _alle.Where(s => s.Tafel.Visible))
        {
            var a = kamera.UnprojectPosition(s.Tafel.Transform * new Vector3(-s.Breite / 2, _hoehe, 0));
            var b = kamera.UnprojectPosition(s.Tafel.Transform * new Vector3(s.Breite / 2, 0, 0));
            var wo = new Rect2(a, b - a);
            if (bild.Intersects(wo))
            {
                yield return (s.Name, bild.Intersection(wo), bild.Encloses(wo));
            }
        }
    }

    /// <summary>Tafel (unten bei y = 0) und zwei Masten bis tief in den Boden; ihre Farbe kommt aus dem Stoff.</summary>
    private static ArrayMesh Netz(float breite, float hoehe)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        Flaeche(new(-breite / 2, 0, breite, hoehe), new(0, 0, 1, 1), 0, Colors.White);
        foreach (var s in new[] { -1, 1 })
        {
            Flaeche(new((s * breite * 0.36f) - 0.06f, -MastTief, 0.12f, MastTief), default, -0.05f, Colors.Black);
        }
        return st.Commit();

        void Flaeche(Rect2 r, Rect2 uv, float z, Color farbe)
        {
            Vector2[] ecken = [new(0, 0), new(0, 1), new(1, 1), new(0, 0), new(1, 1), new(1, 0)];
            foreach (var e in ecken)
            {
                st.SetColor(farbe);
                st.SetUV(uv.Position + (new Vector2(e.X, 1 - e.Y) * uv.Size));
                st.AddVertex(new Vector3(r.Position.X + (e.X * r.Size.X), r.Position.Y + (e.Y * r.Size.Y), z));
            }
        }
    }
}
