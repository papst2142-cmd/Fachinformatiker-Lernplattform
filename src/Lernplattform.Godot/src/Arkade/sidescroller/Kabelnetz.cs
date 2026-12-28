using Godot;
using Lernplattform.GodotEngine;

namespace Lernplattform.GodotSpiel.Arkade.SideScroller;

/// <summary>
/// Kabel und Meeresboden. Das Kabel liegt in Stuecken von <see cref="Stueck"/> Metern; nur ein Stueck mit einem neuen oder geflickten
/// Bruch wird neu gerechnet. Der Boden ist ein kantiges Netz, das in denselben Stuecken mitwandert. Alle sichtbaren Stuecke zusammen sind je
/// ein Netz (ein Zeichenaufruf fuer das Kabel, einer fuer den Boden). Hinter dem Boden steht im selben Netz die Fernsicht: eine Flaeche, die ihr Bild
/// im Stoff bekommt (Weisung ARK-104).
/// </summary>
public sealed partial class Kabelnetz : Node3D
{
    private const int Stueck = 48;
    private const float Dicke = 0.23f;
    private const float Luecke = 0.62f;
    private const float Hinten = -44f;
    private const float Vorn = 16f;
    /// <summary>Fernsicht: so weit reicht sie unter und ueber den Grund und so weit steht sie links und rechts ueber die Bodenstuecke hinaus.</summary>
    private const float FerneUnten = -3f, FerneOben = 44f, FerneRand = 48f;

    private readonly Dictionary<int, (Ecken Kabel, Ecken Boden, string Luecken)> _stuecke = [];
    private readonly MeshInstance3D _kabel = new(), _boden = new();
    private readonly Abschnitt _abschnitt;
    private readonly ShaderMaterial _kabelStoff;

    private sealed record Ecken(Vector3[] Ort, Vector3[] Richtung);

    public Kabelnetz(Abschnitt abschnitt, ShaderMaterial kabelStoff, Material bodenStoff)
    {
        (_abschnitt, _kabelStoff) = (abschnitt, kabelStoff);
        (_kabel.MaterialOverride, _boden.MaterialOverride) = (kabelStoff, bodenStoff);
        AddChild(_kabel);
        AddChild(_boden);
    }

    /// <summary>Hoehe des Sandes: am Kabel knapp darunter, hinten huegelig, vorn faellt er zur Kamera ab.</summary>
    public float Boden(float x, float z)
    {
        var fern = Mathf.Clamp(Mathf.Abs(z) / 7f, 0f, 1f);
        var huegel = (0.55f * Mathf.Sin((x * 0.21f) + (z * 0.37f))) + (0.4f * Mathf.Sin((x * 0.47f) - (z * 0.23f) + 2f)) + (0.25f * Mathf.Sin((x * 1.1f) + (z * 1.7f)));
        var hang = z < 0 ? -z * 0.012f : -z * 0.1f;
        return _abschnitt.KabelHoehe(x) - 0.2f + (huegel * fern) + hang;
    }

    public void Zeigen(float links, float rechts, float signal, IEnumerable<Bruch> brueche)
    {
        _kabelStoff.SetShaderParameter("signal", signal);
        var (von, bis) = (Mathf.FloorToInt((links - 20f) / Stueck), Mathf.FloorToInt((rechts + 20f) / Stueck));
        var (kabelNeu, bodenNeu) = (false, false);
        foreach (var alt in _stuecke.Keys.Where(k => k < von || k > bis).ToList())
        {
            _stuecke.Remove(alt);
            (kabelNeu, bodenNeu) = (true, true);
        }
        var offen = brueche.Where(b => !b.Geflickt).Select(b => b.Meter).Order().ToList();
        for (var i = von; i <= bis; i++)
        {
            var (a, e) = ((float)i * Stueck, (i + 1f) * Stueck);
            var luecken = offen.Where(m => m > a - Luecke && m < e + Luecke).ToList();
            var schluessel = string.Join(";", luecken);
            var da = _stuecke.TryGetValue(i, out var s);
            if (da && s.Luecken == schluessel)
            {
                continue;
            }
            _stuecke[i] = (KabelBauen(a, e, luecken), da ? s.Boden : BodenBauen(a, e), schluessel);
            (kabelNeu, bodenNeu) = (true, bodenNeu || !da);
        }
        if (kabelNeu)
        {
            _kabel.Mesh = Zusammen(_stuecke.Values.Select(s => s.Kabel), null);
        }
        if (bodenNeu)
        {
            _boden.Mesh = Zusammen(_stuecke.Values.Select(s => s.Boden), Color.FromHtml(_abschnitt.Kulisse.Sand), Fernsicht((von * Stueck) - FerneRand, ((bis + 1f) * Stueck) + FerneRand));
        }
    }

    /// <summary>Senkrechte Flaeche hinter dem Boden; sie folgt der Hoehe des Grundes. Zweite Angabe = Bildkoordinate (1, Meter ueber dem Grund).</summary>
    private (Ecken Ecken, Vector2[] Bild) Fernsicht(float links, float rechts)
    {
        const float Schritt = 12f;
        var (ort, bild) = (new List<Vector3>(), new List<Vector2>());
        for (var x = links; x < rechts - 0.01f; x += Schritt)
        {
            var (a, b) = (Grund(x), Grund(x + Schritt));
            foreach (var (vx, grund, h) in new[] { (x, a, FerneUnten), (x, a, FerneOben), (x + Schritt, b, FerneOben), (x, a, FerneUnten), (x + Schritt, b, FerneOben), (x + Schritt, b, FerneUnten) })
            {
                ort.Add(new Vector3(vx, grund + h, Hinten + 0.6f));
                bild.Add(new Vector2(1, h));
            }
        }
        return (new Ecken([.. ort], [.. ort.Select(_ => Vector3.Back)]), [.. bild]);

        // ohne die Huegel: sonst wackelte das Bild mit ihnen
        float Grund(float x) => _abschnitt.KabelHoehe(x) + (Hinten * 0.012f * -1f);
    }

    private static ArrayMesh? Zusammen(IEnumerable<Ecken> teile, Color? farbe, (Ecken Ecken, Vector2[] Bild)? ferne = null)
    {
        var alle = teile.ToList();
        var boden = alle.Sum(t => t.Ort.Length);
        if (ferne is { } hinten)
        {
            alle.Add(hinten.Ecken);
        }
        Vector3[] ort = [.. alle.SelectMany(t => t.Ort)];
        if (ort.Length == 0)
        {
            return null;
        }
        var f = new Godot.Collections.Array();
        f.Resize((int)Mesh.ArrayType.Max);
        f.Eintragen(Mesh.ArrayType.Vertex, ort);
        f.Eintragen(Mesh.ArrayType.Normal, alle.SelectMany(t => t.Richtung).ToArray());
        if (farbe is { } c)
        {
            var farben = new Color[ort.Length];
            Array.Fill(farben, c);
            f.Eintragen(Mesh.ArrayType.Color, farben);
            var bild = new Vector2[ort.Length];
            ferne?.Bild.CopyTo(bild, boden);
            f.Eintragen(Mesh.ArrayType.TexUV, bild);
        }
        var netz = new ArrayMesh();
        NetzFelder.Flaeche(netz, Mesh.PrimitiveType.Triangles, f);
        return netz;
    }

    private Ecken KabelBauen(float a, float e, List<float> luecken)
    {
        const int Seiten = 6;
        const float Schritt = 0.6f;
        var (ecken, richtung) = (new List<Vector3>(), new List<Vector3>());
        var start = a;
        foreach (var m in luecken)
        {
            Teil(start, Mathf.Min(e, m - Luecke));
            start = Mathf.Max(start, m + Luecke);
        }
        Teil(start, e);
        return new Ecken([.. ecken], [.. richtung]);

        void Teil(float von, float bis)
        {
            for (var x = von; x < bis - 0.01f; x += Schritt)
            {
                var y = Mathf.Min(x + Schritt, bis);
                for (var s = 0; s < Seiten; s++)
                {
                    var (p, q, r, t) = (Punkt(x, s), Punkt(y, s), Punkt(y, s + 1), Punkt(x, s + 1));
                    var w = Mathf.Tau * (s + 0.5f) / Seiten;
                    var n = new Vector3(0, Mathf.Cos(w), Mathf.Sin(w));
                    foreach (var v in new[] { p, r, q, p, t, r })
                    {
                        ecken.Add(v);
                        richtung.Add(n);
                    }
                }
            }
        }

        Vector3 Punkt(float x, int s)
        {
            var w = Mathf.Tau * s / Seiten;
            return new Vector3(x, _abschnitt.KabelHoehe(x) + (Mathf.Cos(w) * Dicke), Mathf.Sin(w) * Dicke);
        }
    }

    private Ecken BodenBauen(float a, float e)
    {
        // hinten groessere Dreiecke: dort sieht man sie klein
        var tiefen = new List<float>();
        for (var z = Vorn; z > Hinten; z -= z > -8 ? 2f : 4f)
        {
            tiefen.Add(z);
        }
        tiefen.Add(Hinten);
        const float Breite = 2f;
        var (ecken, richtung) = (new List<Vector3>(), new List<Vector3>());
        for (var x = a; x < e; x += Breite)
        {
            for (var i = 0; i + 1 < tiefen.Count; i++)
            {
                var (p, q, r, s) = (Ort(x, tiefen[i]), Ort(x + Breite, tiefen[i]), Ort(x + Breite, tiefen[i + 1]), Ort(x, tiefen[i + 1]));
                Dreieck(p, r, q);
                Dreieck(p, s, r);
            }
        }
        return new Ecken([.. ecken], [.. richtung]);

        Vector3 Ort(float x, float z)
        {
            // Ecken leicht versetzt, damit kein Raster zu sehen ist (gleiche Ecke = gleicher Versatz, auch im Nachbarstueck)
            var h = Mathf.Sin((x * 12.99f) + (z * 78.23f)) * 1.0f;
            var (vx, vz) = (x + (h * 0.55f), z is Vorn or Hinten ? z : z + (Mathf.Cos((x * 7.7f) + z) * 0.5f));
            return new Vector3(vx, Boden(vx, vz), vz);
        }

        void Dreieck(Vector3 p, Vector3 q, Vector3 r)
        {
            foreach (var v in new[] { p, q, r })
            {
                ecken.Add(v);
                richtung.Add(Richtung(v.X, v.Z));
            }
        }

        // weiche Duenen: die Richtung kommt aus der Hoehe selbst, nicht aus dem Dreieck
        Vector3 Richtung(float x, float z) => new Vector3(Boden(x - 0.5f, z) - Boden(x + 0.5f, z), 1f, Boden(x, z - 0.5f) - Boden(x, z + 0.5f)).Normalized();
    }
}
