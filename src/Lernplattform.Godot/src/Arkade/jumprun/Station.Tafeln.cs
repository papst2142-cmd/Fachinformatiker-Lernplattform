using System.Text.Json;
using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Kulisse aus Bilddateien statt Dreiecken (Weisungen ARK-104/107), nur Hintergrund und Pflanzen, nie Figuren oder Gegner. Wandtafeln und der Schnitt durch
/// den Boden sind weitere Schichten im Texturstapel der Station und kosten keinen Zeichenaufruf; alle Pflanzen eines Levels sind zusammen ein Netz und einer.
/// </summary>
internal sealed partial class Station
{
    /// <summary>So stellt der Shader <c>pflanzen</c> eine Karte dar: steht (wiegt sich oben), haengt (wiegt sich unten) oder ruehrt sich nicht; dazu, ob ihre Blueten glimmen.</summary>
    private const int Starr = 0, Wiegt = 1, Bluehend = 2;

    /// <summary>Zuschlag zur Schicht: daran erkennt der Shader <c>station</c> die Tafeln und zeigt ihre Farben unverfaelscht.</summary>
    private const float Tafel = 0.25f;

    /// <summary>Knotenname; das S davor wie bei den anderen festen Netzen, daran erkennen Steckprobe und Dunkelprobe sie.</summary>
    public const string Pflanzennetz = "SPflanzen";

    /// <summary>Alle Pflanzenkarten des Levels.</summary>
    private readonly Kartennetz _karten = new();

    /// <summary>Je Pflanze ihr Ausschnitt im Bild (u, v von links oben nach rechts unten) und ihre Raender in Metern (links, unten, rechts, oben).</summary>
    private Dictionary<string, float[]>? _pflanzen;
    private ShaderMaterial? _laub;

    /// <summary>Spielzeit: die Pflanzen wiegen sich mit ihr und stehen in der Pause still.</summary>
    public float Zeit { set => _laub?.SetShaderParameter("zeit", value); }

    /// <summary>Pflanzenkarte: <paramref name="breit"/> und <paramref name="hoch"/> vergroessern das Bild; Fuss (bei Haengendem der Ansatz) in <paramref name="ort"/>.</summary>
    private void Karte(string name, Vector3 ort, float breit, float hoch, int art, Color ton, bool gespiegelt)
    {
        _pflanzen ??= JsonSerializer.Deserialize<Dictionary<string, float[]>>(Godot.FileAccess.GetFileAsString($"{_grafik}/kulisse/pflanzen.json"), Json.Art) ?? throw new FormatException("pflanzen.json ist leer");
        var p = _pflanzen[name];
        var (l, r) = gespiegelt ? (-p[6], -p[4]) : (p[4], p[6]);
        _karten.Dazu(new(ort.X + (l * breit), ort.Y + (p[5] * hoch), ort.Z), new(ort.X + (r * breit), ort.Y + (p[7] * hoch), ort.Z), new(gespiegelt ? p[2] : p[0], p[1]), new(gespiegelt ? p[0] : p[2], p[3]),
            _vorn ? Vorn : art, haengt: p[7] <= 0, ton with { A = _klar }, _lampe, _grund);
    }

    private void KartenAufstellen()
    {
        if (_karten.Leer)
        {
            return;
        }
        _laub = Shader("pflanzen");
        _laub.SetShaderParameter("farbe", Vorrat.Laden<Texture2D>($"{_grafik}/kulisse/pflanzen_farbe.png"));
        _laub.SetShaderParameter("normale", Vorrat.Laden<Texture2D>($"{_grafik}/kulisse/pflanzen_normale.png"));
        AddChild(new MeshInstance3D { Name = Pflanzennetz, Mesh = _karten.Fertig(), MaterialOverride = _laub, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// <summary>Nummer einer Kachel im Texturstapel; nur benutzte Kacheln kommen hinein.</summary>
    private int Kachelschicht(string name)
    {
        if (!_schichten.TryGetValue(name, out var schicht))
        {
            Texture2D Bild(string was) => Vorrat.Laden<Texture2D>($"{_grafik}/kulisse/{name}_{was}.png");
            _schichten[name] = schicht = _vorlagen.Count;
            _vorlagen.Add(new() { AlbedoTexture = Bild("farbe"), NormalTexture = Bild("normale"), RoughnessTexture = Bild("orm") });
        }
        return schicht;
    }

    /// <summary>Ein Stueck Bild als Flaeche nach vorn; Mitte x, Unterkante y, Bildausschnitt von (links, oben) bis (rechts, unten).</summary>
    private void Kachel(string name, float x, float y, float z, float breit, float hoch, Vector2 von, Vector2 bis, Color ton)
    {
        var a = new Godot.Collections.Array();
        a.Resize((int)Mesh.ArrayType.Max);
        var h = breit / 2;
        a.Eintragen(Mesh.ArrayType.Vertex, new Vector3[] { new(-h, hoch, 0), new(h, hoch, 0), new(h, 0, 0), new(-h, 0, 0) });
        a.Eintragen(Mesh.ArrayType.Normal, new[] { Vector3.Back, Vector3.Back, Vector3.Back, Vector3.Back });
        a.Eintragen(Mesh.ArrayType.TexUV, new Vector2[] { von, new(bis.X, von.Y), bis, new(von.X, bis.Y) });
        a.Eintragen(Mesh.ArrayType.Index, new[] { 0, 1, 2, 0, 2, 3 });
        Stelle(x).Dazu(a, new(Basis.Identity, new(x, y, z)), Kachelschicht(name) + Tafel, ton with { A = _klar }, _lampe, _grund);
    }

    /// <summary>
    /// Wandfeld nach vorn; Mitte x, Unterkante y, Vorderseite bei z. Die Haelfte der Felder sind glatte Platten, damit Figur und Funde davor ruhig
    /// stehen; dazwischen Tafeln nach der Art des Ortes. Eine Tafel hat zwei Reihen von je zwei Metern, jede ist ein Feld.
    /// </summary>
    private void Flaeche(float x, float y, float z, float breit, float hoch, Color ton)
    {
        var reihe = (int)MathF.Floor((y - _grund + 1.01f) / 2);
        var weit = breit > 5;
        // weite Waende laufen ohne Dehnung durch, sonst bekommt jedes Feld zwischen zwei Pfosten seine eigene Tafel
        var wahl = Wuerfel(weit ? _grund + reihe : x + (reihe * 3.7f), 81);
        var (l, r) = weit ? ((x - (breit / 2)) / 4, (x + (breit / 2)) / 4) : (0, 1);
        var (tafel, oben) = OrtBei(x).Art switch
        {
            // Wohnen: unten Vertaefelung, darueber glatte Wand
            "kantine" or "zimmer_falk" or "zimmer_tarek" or "zimmer_mira" or "zimmer_n" or "leitstand" or "kanzel" or "samenspeicher" or "schleuse" => (reihe == 0 ? "wand_2" : "wand_4", true),
            "reaktorgang" or "meiler" or "kuehl" or "torhalle" or "kern" or "leitwarte" => (wahl < 0.5f ? "wand_3" : "wand_4", wahl < 0.25f),
            _ => (wahl < 0.32f ? "wand_0" : wahl < 0.5f ? "wand_1" : "wand_4", wahl is < 0.16f or > 0.41f),
        };
        var (von, bis) = hoch > 3.5f ? (0f, 1f) : oben ? (0f, 0.5f) : (0.5f, 1f);
        Kachel(tafel, x, y, z, breit, hoch, new(l, von), new(r, bis), ton.Darkened(0.22f));
    }

    /// <summary>So hoch ist der Teil der Kachel mit Traeger und Einbauten (m).</summary>
    private const float Schnitthoehe = 2.38f;

    /// <summary>Schnitt durch den Boden: Traeger mit Bolzen, darunter Rohre, Gitter, Klappen oder Kanaele, ganz unten glatte Platten.</summary>
    private void Schnitt(Boden b)
    {
        foreach (var (x, breit, _) in Felder(b.Von, b.Bis))
        {
            Unter(x);
            var name = "schnitt_" + (int)(Wuerfel(x, 77) * 3.4f);
            Kachel(name, x, b.Y - Schnitthoehe, 2, breit, Schnitthoehe, Vector2.Zero, new(1, Schnitthoehe / 4), _ton.Darkened(0.3f));
            // darunter glatte Platten, dunkler: der Schnitt tritt zurueck
            Kachel("wand_4", x, b.Y - 8, 2, breit, 8 - Schnitthoehe, Vector2.Zero, new(1, (8 - Schnitthoehe) / 4), _ton.Darkened(0.42f));
        }
    }

    /// <summary>Sammelt flache Karten mit einem Bild zu einem Netz.</summary>
    private sealed class Kartennetz
    {
        private readonly List<Vector3> _orte = [];
        private readonly List<Vector2> _uv = [], _uv2 = [];
        private readonly List<Color> _farben = [];
        private readonly List<float> _tangenten = [];

        public bool Leer => _orte.Count == 0;

        /// <param name="haengt">Haengt oben fest, sonst steht es unten auf.</param>
        public void Dazu(Vector3 unten, Vector3 oben, Vector2 bildOben, Vector2 bildUnten, int art, bool haengt, Color ton, float lampe, float grund)
        {
            // gespiegelt laeuft das Bild nach links: dann dreht auch die Normalentextur mit
            var seite = bildUnten.X < bildOben.X ? -1 : 1;
            foreach (var (rechts, hoch) in new[] { (false, true), (true, true), (true, false), (false, false) })
            {
                var y = hoch ? oben.Y : unten.Y;
                _orte.Add(new(rechts ? oben.X : unten.X, y, unten.Z));
                _uv.Add(new(rechts ? bildUnten.X : bildOben.X, hoch ? bildOben.Y : bildUnten.Y));
                // die halbe Stelle hinter der Art sagt, welche Ecken sich im Luftzug bewegen
                _uv2.Add(new(art + (hoch != haengt ? 0.5f : 0), lampe));
                _tangenten.AddRange([seite, 0, 0, seite]);
                var schatten = unten.Z < Netzsammler.Rueckwand ? Mathf.Lerp(0.6f, 1, Mathf.SmoothStep(0, 1, Math.Clamp((y - grund) / 2, 0, 1))) : 1;
                _farben.Add(new(ton.R * schatten, ton.G * schatten, ton.B * schatten, ton.A));
            }
        }

        public ArrayMesh Fertig()
        {
            var a = new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a.Eintragen(Mesh.ArrayType.Vertex, _orte.ToArray());
            // etwas nach oben geneigt: so faengt das Laub das Licht der Lampen
            a.Eintragen(Mesh.ArrayType.Normal, Enumerable.Repeat(new Vector3(0, 0.45f, 0.89f).Normalized(), _orte.Count).ToArray());
            a.Eintragen(Mesh.ArrayType.Tangent, _tangenten.ToArray());
            a.Eintragen(Mesh.ArrayType.TexUV, _uv.ToArray());
            a.Eintragen(Mesh.ArrayType.TexUV2, _uv2.ToArray());
            a.Eintragen(Mesh.ArrayType.Color, _farben.ToArray());
            a.Eintragen(Mesh.ArrayType.Index, Enumerable.Range(0, _orte.Count / 4).SelectMany(i => new[] { 0, 1, 2, 0, 2, 3 }.Select(e => (i * 4) + e)).ToArray());
            var m = new ArrayMesh();
            NetzFelder.Flaeche(m, Mesh.PrimitiveType.Triangles, a);
            return m;
        }
    }
}
