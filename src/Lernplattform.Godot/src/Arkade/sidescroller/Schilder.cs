using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Hinweisschilder als feste Tafeln im Hintergrund der Welt, nie als Einblendung (Nico 24.12.2026). Sie stehen auf Pfosten hinter dem Riff und wandern
/// langsamer als das Kabel durchs ganze Bild. Alle haengen in demselben Streifen: unter der Anzeige und ueber der hoechsten Stelle, an die das Boot kommt.
/// Diesen Streifen haelt die Kamera frei (<see cref="Meereswelt"/>). Ein Schild ist ein Netz mit einem Stoff: ein Zeichenaufruf.
/// </summary>
public sealed partial class Schilder : Node3D
{
    /// <summary>Hoehe einer Tafel mit Rahmen in Bildschirmeinheiten (720 = ganze Hoehe). Damit ist ihre Schrift so gross wie die der Anzeige.</summary>
    public const float Hoch = 96f;
    private const float Tiefe = -30f, Rahmen = 0.07f, PfostenTief = 14f;

    private sealed class Schild
    {
        public required string Name { get; init; }
        public required float Meter { get; init; }
        public required float Breite { get; init; }
        public required MeshInstance3D Tafel { get; init; }
    }

    private readonly List<Schild> _alle = [];
    private float _hoehe = 1;

    /// <summary>Nur fuer die Gegenprobe: jede zweite Tafel haengt zu hoch, die anderen zu tief.</summary>
    public bool Falsch { get; set; }

    /// <summary>Solange eine Tafel ueber dem Spiel offen ist, stehen keine Hinweise halb hinter ihr (ARK-66 L1); danach kommen sie wieder.</summary>
    public bool Verdeckt { get; set; }

    public Schilder()
    {
    }

    public Schilder(IEnumerable<Vorkommen> hinweise, IReadOnlyDictionary<string, Schildtext> texte, Shader stoff, Color pfosten)
    {
        foreach (var v in hinweise)
        {
            var tafel = new MeshInstance3D { MaterialOverride = ArkadeFesthalten.Halten(new ShaderMaterial { Shader = stoff }) };
            ((ShaderMaterial)tafel.MaterialOverride).SetShaderParameter("pfosten", pfosten);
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

    /// <param name="oben">Oberkante der Tafeln in Bildpunkten.</param>
    public void Zeigen(Camera3D kamera, float oben)
    {
        var bild = kamera.GetViewport().GetVisibleRect().Size;
        // Meter in der Tiefe der Schilder je Bildpunkt; die Kamera behaelt ihre Hoehe, darum stehen die Tafeln still
        var jePunkt = 2 * Mathf.Tan(Mathf.DegToRad(kamera.Fov / 2)) * (kamera.Position.Z - Tiefe) / bild.Y;
        var gross = Hoch * bild.Y / 720f * jePunkt / (_hoehe + (2 * Rahmen));
        var unten = kamera.Position.Y + (((bild.Y / 2) - oben) * jePunkt) - ((_hoehe + Rahmen) * gross);
        for (var i = 0; i < _alle.Count; i++)
        {
            var s = _alle[i];
            s.Tafel.Visible = !Verdeckt && Mathf.Abs(s.Meter - kamera.Position.X) < (bild.X / 2 * jePunkt) + (s.Breite * gross);
            s.Tafel.Transform = new Transform3D(Basis.FromScale(Vector3.One * gross), new Vector3(s.Meter, unten + (Falsch ? (i % 2 == 0 ? 3 : -3) : 0), Tiefe));
        }
    }

    /// <summary>Tafeln mit Rahmen, von denen gerade etwas im Bild ist, als Rechteck in Bildpunkten (fuer die Pruefung).</summary>
    public IEnumerable<(string Name, Rect2 Wo, bool Ganz)> ImBild(Camera3D kamera)
    {
        var bild = new Rect2(Vector2.Zero, kamera.GetViewport().GetVisibleRect().Size);
        foreach (var s in _alle.Where(s => s.Tafel.Visible))
        {
            var a = kamera.UnprojectPosition(s.Tafel.Transform * new Vector3((-s.Breite / 2) - Rahmen, _hoehe + Rahmen, 0));
            var b = kamera.UnprojectPosition(s.Tafel.Transform * new Vector3((s.Breite / 2) + Rahmen, -Rahmen, 0));
            var wo = new Rect2(a, b - a);
            if (bild.Intersects(wo))
            {
                yield return (s.Name, bild.Intersection(wo), bild.Encloses(wo));
            }
        }
    }

    /// <summary>Tafel (unten bei y = 0) mit Rahmen und zwei Pfosten bis in den Boden; deren Farbe kommt aus dem Stoff.</summary>
    private static ArrayMesh Netz(float breite, float hoehe)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        Flaeche(new(-breite / 2, 0, breite, hoehe), new(0, 0, 1, 1), 0, Colors.White);
        Flaeche(new((-breite / 2) - Rahmen, -Rahmen, breite + (2 * Rahmen), hoehe + (2 * Rahmen)), default, -0.05f, Colors.Black);
        foreach (var s in new[] { -1, 1 })
        {
            Flaeche(new((s * breite * 0.36f) - 0.09f, -PfostenTief, 0.18f, PfostenTief), default, -0.1f, Colors.Black);
        }
        return ArkadeFesthalten.Halten(st.Commit());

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
