using Godot;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Hinweisschilder als feste Tafeln im Hintergrund der Welt, nie als Einblendung (Nico 24.12.2026). Sie stehen auf Pfosten hinter dem Riff und wandern
/// langsamer als das Kabel durchs ganze Bild. Alle haengen in demselben Streifen: unter der Anzeige und ueber der hoechsten Stelle, an die das Boot kommt.
/// Diesen Streifen haelt die Kamera frei (<see cref="Meereswelt"/>). Tafel, Rahmen und Pfosten sind ein Netz (<see cref="ArkadeSchild.Bauen"/>): ein Zeichenaufruf.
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
        public required Schildtext Text { get; init; }
        public float Breite => Text.Breite;
        public required MeshInstance3D Tafel { get; init; }
    }

    private readonly List<Schild> _alle = [];
    private readonly Color _pfosten;
    private float _hoehe = 1;

    /// <summary>Nur fuer die Gegenprobe: jede zweite Tafel haengt zu hoch, die anderen zu tief.</summary>
    public bool Falsch { get; set; }

    /// <summary>Solange eine Tafel ueber dem Spiel offen ist, stehen keine Hinweise halb hinter ihr (ARK-66 L1); danach kommen sie wieder.</summary>
    public bool Verdeckt { get; set; }

    public Schilder()
    {
    }

    public Schilder(IEnumerable<Vorkommen> hinweise, IReadOnlyDictionary<string, Schildtext> texte, Color pfosten)
    {
        _pfosten = pfosten;
        foreach (var v in hinweise)
        {
            var tafel = new MeshInstance3D();
            _alle.Add(new Schild { Name = v.Text, Meter = v.Meter, Text = texte[v.Text], Tafel = tafel });
            AddChild(tafel);
        }
    }

    /// <summary>Beschriftet alle Tafeln fuer das Geraet, mit dem gerade gespielt wird, und die Tasten, die gerade gelten.</summary>
    public void Beschriften(ArkadeGeraet.Art art)
    {
        for (var i = 0; i < _alle.Count; i++)
        {
            Beschriften(i, art);
        }
    }

    /// <summary>Zahl der Tafeln dieses Abschnitts.</summary>
    public int Anzahl => _alle.Count;

    /// <summary>Beschriftet nur die Tafel <paramref name="i"/>: beim Start je Bild eine, damit das Fenster dazwischen antwortet (Weisung ARK-147).</summary>
    public void Beschriften(int i, ArkadeGeraet.Art art)
    {
        var s = _alle[i];
        _hoehe = ArkadeSchild.Groesse(s.Text.Zeilen, s.Breite).Y;
        s.Tafel.Mesh = ArkadeFesthalten.Halten(ArkadeSchild.Bauen(s.Text.Zeilen, art, s.Breite, false, Gestell(s.Breite, _hoehe)));
    }

    /// <summary>Zwei Pfosten bis in den Boden und der Rahmen, verblasst wie alles dort hinten; Mitte der Tafel im Ursprung.</summary>
    private List<(Rect2 Wo, Color Farbe)> Gestell(float breite, float hoehe) =>
    [
        .. new[] { -1, 1 }.Select(s => (new Rect2((s * breite * 0.36f) - 0.09f, (-hoehe / 2) - PfostenTief, 0.18f, PfostenTief), _pfosten)),
        (new Rect2((-breite / 2) - Rahmen, (-hoehe / 2) - Rahmen, breite + (2 * Rahmen), hoehe + (2 * Rahmen)), _pfosten),
    ];

    /// <param name="oben">Oberkante der Tafeln in Bildpunkten.</param>
    public void Zeigen(Camera3D kamera, float oben)
    {
        var bild = kamera.GetViewport().GetVisibleRect().Size;
        // Meter in der Tiefe der Schilder je Bildpunkt; die Kamera behaelt ihre Hoehe, darum stehen die Tafeln still
        var jePunkt = 2 * Mathf.Tan(Mathf.DegToRad(kamera.Fov / 2)) * (kamera.Position.Z - Tiefe) / bild.Y;
        var gross = Hoch * Anzeige.Einheit(bild) * jePunkt / (_hoehe + (2 * Rahmen));
        var mitte = kamera.Position.Y + (((bild.Y / 2) - oben) * jePunkt) - (((_hoehe / 2) + Rahmen) * gross);
        for (var i = 0; i < _alle.Count; i++)
        {
            var s = _alle[i];
            s.Tafel.Visible = !Verdeckt && Mathf.Abs(s.Meter - kamera.Position.X) < (bild.X / 2 * jePunkt) + (s.Breite * gross);
            s.Tafel.Transform = new Transform3D(Basis.FromScale(Vector3.One * gross), new Vector3(s.Meter, mitte + (Falsch ? (i % 2 == 0 ? 3 : -3) : 0), Tiefe));
        }
    }

    /// <summary>Tafeln mit Rahmen, von denen gerade etwas im Bild ist, als Rechteck in Bildpunkten (fuer die Pruefung).</summary>
    public IEnumerable<(string Name, Rect2 Wo, bool Ganz)> ImBild(Camera3D kamera)
    {
        var bild = new Rect2(Vector2.Zero, kamera.GetViewport().GetVisibleRect().Size);
        foreach (var s in _alle.Where(s => s.Tafel.Visible))
        {
            var a = kamera.UnprojectPosition(s.Tafel.Transform * new Vector3((-s.Breite / 2) - Rahmen, (_hoehe / 2) + Rahmen, 0));
            var b = kamera.UnprojectPosition(s.Tafel.Transform * new Vector3((s.Breite / 2) + Rahmen, (-_hoehe / 2) - Rahmen, 0));
            var wo = new Rect2(a, b - a);
            if (bild.Intersects(wo))
            {
                yield return (s.Name, bild.Intersection(wo), bild.Encloses(wo));
            }
        }
    }
}

/// <summary>Ein Schild aus <c>schilder.json</c>: zwei gleich grosse Zeilen und die Breite der Tafel.</summary>
public sealed record Schildtext(IReadOnlyList<ArkadeSchild.Zeile> Zeilen, float Breite);
