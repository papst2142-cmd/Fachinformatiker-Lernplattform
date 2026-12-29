using Godot;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>
/// Sammelt alles, was eine gezeichnete Anzeige zeigt, und gibt es in wenigen Zeichenaufrufen aus (Weisung ARK-110): alle Formen als EIN Netz, danach alle
/// Umrisse und alle Schriften. In Godot ist sonst jeder Kreis, jeder Bogen und jede runde Tafel ein eigener Aufruf, und jede Schriftgroesse hat ein eigenes
/// Schriftbild. Darum kommt die Schrift aus einem Schriftbild fuer alle Groessen (MSDF, <see cref="Schrift"/>).
/// Benutzung in <c>_Draw</c>: <see cref="Anfang"/>, Formen und <see cref="Text"/> in beliebiger Folge (spaetere Formen liegen ueber frueheren, Schrift immer
/// ueber den Formen), zuletzt <see cref="Fertig"/>. Weiche Kanten wie bei Godots eigenen Formen.
/// </summary>
public sealed class ArkadeFlaeche
{
    /// <summary>Breite der weichen Kante von Godots Linien und Boegen (<c>antialiased</c>) und von <c>StyleBoxFlat</c>, in Bildpunkten.</summary>
    private const float FederLinie = 1.25f, FederTafel = 1;

    /// <summary>Groesse der Zeichen im gemeinsamen Schriftbild und Breite des Umrisses darin (6 Bildpunkte bei Schrift 22, mit der Schrift wachsend). Godots
    /// Seite des Schriftbilds hat 512 x 512 Bildpunkte: mit diesen Werten passen alle deutschen Zeichen auf eine; jede weitere Seite waere ein Aufruf mehr
    /// je Wechsel (gemessen: mit 48 und 24 waren es sechs statt zwei fuer die Fingerknoepfe). <c>Reichweite</c> = weicher Rand um jedes Zeichen, der Umriss passt hinein.</summary>
    private const int Schriftbild = 40, Umrissbreite = 11, Reichweite = 12;
    private readonly List<Vector2> _punkte = [];
    private readonly List<Color> _farben = [];
    private readonly List<int> _ecken = [];
    private readonly List<(Font Schrift, Vector2 Ort, string Text, HorizontalAlignment Lage, float Breit, int Groesse, Color Farbe, Color? Umriss)> _texte = [];
    private static readonly Dictionary<ulong, Font> Schriften = [];

    /// <summary>
    /// Dieselbe Schrift mit einem Schriftbild fuer alle Groessen und Umrisse. Auch fuer <c>Label</c> (Ueberschreibung <c>font</c>): Schriftfelder, die im Baum
    /// aufeinander folgen, sind dann zusammen ein Aufruf.
    /// </summary>
    public static Font Schrift(Font grund)
    {
        if (grund is not FontFile { MultichannelSignedDistanceField: false } datei)
        {
            return grund;
        }
        if (!Schriften.TryGetValue(datei.GetInstanceId(), out var fertig))
        {
            var neu = (FontFile)datei.Duplicate();
            (neu.MultichannelSignedDistanceField, neu.MsdfSize, neu.MsdfPixelRange) = (true, Schriftbild, Reichweite);
            Schriften[datei.GetInstanceId()] = fertig = neu;
        }
        return fertig;
    }

    public void Anfang()
    {
        _punkte.Clear();
        _farben.Clear();
        _ecken.Clear();
        _texte.Clear();
    }

    private int Punkt(Vector2 p, Color c)
    {
        _punkte.Add(p);
        _farben.Add(c);
        return _punkte.Count - 1;
    }

    /// <summary>Halbe Breite des vollen Teils einer Linie: die weiche Kante liegt je zur Haelfte in ihr, so wirkt sie so breit wie angegeben.</summary>
    private static float Kern(float breit) => Math.Max(0, (breit - FederLinie) / 2);

    private static Color Klar(Color c) => c with { A = 0 };

    /// <summary>Band zwischen zwei gleich langen Punktreihen, geschlossen oder offen.</summary>
    private void Band(ReadOnlySpan<Vector2> innen, ReadOnlySpan<Vector2> aussen, Color fi, Color fa, bool zu)
    {
        var a = _punkte.Count;
        for (var i = 0; i < innen.Length; i++)
        {
            Punkt(innen[i], fi);
            Punkt(aussen[i], fa);
        }
        for (var i = 0; i < innen.Length - (zu ? 0 : 1); i++)
        {
            var (p, q) = (a + (2 * i), a + (2 * ((i + 1) % innen.Length)));
            _ecken.AddRange([p, p + 1, q + 1, p, q + 1, q]);
        }
    }

    /// <summary>Vieleck als Faecher um einen Punkt, von dem aus man jede Ecke sieht.</summary>
    public void Vieleck(Vector2 mitte, ReadOnlySpan<Vector2> rand, Color farbe)
    {
        var m = Punkt(mitte, farbe);
        foreach (var p in rand)
        {
            Punkt(p, farbe);
        }
        for (var i = 0; i < rand.Length; i++)
        {
            _ecken.AddRange([m, m + 1 + i, m + 1 + ((i + 1) % rand.Length)]);
        }
    }

    public void Rechteck(Rect2 r, Color farbe) => Vieleck(r.GetCenter(), [r.Position, new(r.End.X, r.Position.Y), r.End, new(r.Position.X, r.End.Y)], farbe);

    private static void Runde(Span<Vector2> ziel, Vector2 o, float r, float von, float bis, bool zu)
    {
        for (var i = 0; i < ziel.Length; i++)
        {
            ziel[i] = o + (Vector2.FromAngle(Mathf.Lerp(von, bis, i / (float)(zu ? ziel.Length : ziel.Length - 1))) * r);
        }
    }

    /// <summary>Volle Scheibe.</summary>
    public void Kreis(Vector2 o, float r, Color farbe)
    {
        Span<Vector2> rand = stackalloc Vector2[64];
        Runde(rand, o, r, 0, Mathf.Tau, true);
        Vieleck(o, rand, farbe);
    }

    /// <summary>Ring der angegebenen Breite, seine Mitte liegt auf dem Halbmesser.</summary>
    public void Ring(Vector2 o, float r, float breit, Color farbe, int stuecke = 48)
    {
        Span<Vector2> a = stackalloc Vector2[stuecke], b = stackalloc Vector2[stuecke];
        void Band(Span<Vector2> a, Span<Vector2> b, float ra, float rb, Color fa, Color fb)
        {
            Runde(a, o, ra, 0, Mathf.Tau, true);
            Runde(b, o, rb, 0, Mathf.Tau, true);
            this.Band(a, b, fa, fb, true);
        }
        var h = Kern(breit);
        Band(a, b, r - h - FederLinie, r - h, Klar(farbe), farbe);
        Band(a, b, r - h, r + h, farbe, farbe);
        Band(a, b, r + h, r + h + FederLinie, farbe, Klar(farbe));
    }

    /// <summary>Gerade Linie.</summary>
    public void Linie(Vector2 a, Vector2 b, float breit, Color farbe)
    {
        var quer = (b - a).Normalized().Orthogonal();
        var (h, weich) = (quer * Kern(breit), quer * (Kern(breit) + FederLinie));
        Band([a - weich, b - weich], [a - h, b - h], Klar(farbe), farbe, false);
        Band([a - h, b - h], [a + h, b + h], farbe, farbe, false);
        Band([a + h, b + h], [a + weich, b + weich], farbe, Klar(farbe), false);
    }

    /// <summary>Geschlossener Umriss eines gewoelbten Vielecks, die Linie liegt mittig auf seinem Rand.</summary>
    public void Umriss(Vector2 mitte, ReadOnlySpan<Vector2> rand, float breit, Color farbe)
    {
        float[] weit = [-Kern(breit) - FederLinie, -Kern(breit), Kern(breit), Kern(breit) + FederLinie];
        Vector2[][] stufen = [new Vector2[rand.Length], new Vector2[rand.Length], new Vector2[rand.Length], new Vector2[rand.Length]];
        for (var i = 0; i < rand.Length; i++)
        {
            var (vor, nach) = ((rand[i] - rand[(i + rand.Length - 1) % rand.Length]).Normalized(), (rand[(i + 1) % rand.Length] - rand[i]).Normalized());
            var n = (vor.Orthogonal() + nach.Orthogonal()).Normalized();
            n *= n.Dot(rand[i] - mitte) < 0 ? -1 : 1;
            // auf Gehrung, damit jede Seite ihre Breite behaelt
            n /= Math.Max(0.4f, Math.Abs(n.Dot(vor.Orthogonal())));
            for (var s = 0; s < 4; s++)
            {
                stufen[s][i] = rand[i] + (n * weit[s]);
            }
        }
        Band(stufen[0], stufen[1], Klar(farbe), farbe, true);
        Band(stufen[1], stufen[2], farbe, farbe, true);
        Band(stufen[2], stufen[3], farbe, Klar(farbe), true);
    }

    /// <summary>Tafel mit runden Ecken, auf Wunsch mit Rand (nach innen), wie <c>StyleBoxFlat</c>.</summary>
    public void Tafel(Rect2 r, float ecke, Color grund, Color rand = default, float randBreit = 0) => Tafel(r, ecke, (Color?)grund, rand, randBreit);

    /// <summary>Nur der Rand einer Tafel, nach innen, ohne Grund.</summary>
    public void Rahmen(Rect2 r, float ecke, Color rand, float breit) => Tafel(r, ecke, null, rand, breit);

    private void Tafel(Rect2 r, float ecke, Color? grund, Color rand, float randBreit)
    {
        const int JeEcke = 9;
        Span<Vector2> a = stackalloc Vector2[4 * JeEcke], b = stackalloc Vector2[4 * JeEcke];
        void Reihe(Span<Vector2> ziel, float weiter)
        {
            var (q, e) = (r.Grow(weiter), Math.Max(0, ecke + weiter));
            for (var i = 0; i < 4; i++)
            {
                var o = new Vector2(i is 0 or 3 ? q.Position.X + e : q.End.X - e, i < 2 ? q.Position.Y + e : q.End.Y - e);
                Runde(ziel.Slice(i * JeEcke, JeEcke), o, e, Mathf.Pi * (1 + (i / 2f)), Mathf.Pi * (1.5f + (i / 2f)), false);
            }
        }
        Reihe(a, -FederTafel / 2);
        if (randBreit > 0)
        {
            // auch zwischen Rand und Grund eine weiche Kante, sonst sind die runden Ecken innen gezackt
            Span<Vector2> c = stackalloc Vector2[4 * JeEcke];
            Reihe(b, -randBreit - (FederTafel / 2));
            Reihe(c, -randBreit + (FederTafel / 2));
            if (grund is { } g)
            {
                Vieleck(r.GetCenter(), b, g);
            }
            Band(b, c, grund ?? Klar(rand), rand, true);
            Band(c, a, rand, rand, true);
        }
        else
        {
            rand = grund!.Value;
            Vieleck(r.GetCenter(), a, rand);
        }
        Reihe(b, FederTafel / 2);
        Band(a, b, rand, Klar(rand), true);
    }

    /// <summary>Schrift wie <c>DrawString</c>, mit <paramref name="umriss"/> als Farbe eines Umrisses darunter (Breite <see cref="Umrissbreite"/>).</summary>
    public void Text(Font schrift, Vector2 ort, string text, int groesse, Color farbe, HorizontalAlignment lage = HorizontalAlignment.Left, float breit = -1, Color? umriss = null) =>
        _texte.Add((Schrift(schrift), ort, text, lage, breit, groesse, farbe, umriss));

    /// <summary>Gibt alles in <c>_Draw</c> von <paramref name="wo"/> aus.</summary>
    public void Fertig(CanvasItem wo)
    {
        if (_ecken.Count > 0)
        {
            RenderingServer.CanvasItemAddTriangleArray(wo.GetCanvasItem(), [.. _ecken], [.. _punkte], [.. _farben]);
        }
        // Alle Umrisse und Schriften in EINER Groesse, jede auf ihre Groesse verkleinert: Godot fasst sie nur zusammen, wenn der Umriss im Schriftbild gleich breit ist
        Vector2 Lage(Vector2 ort, int groesse)
        {
            wo.DrawSetTransform(ort, 0, Vector2.One * groesse / Schriftbild);
            return Vector2.Zero;
        }
        float Breit(float breit, int groesse) => breit < 0 ? breit : breit * Schriftbild / groesse;
        foreach (var t in _texte)
        {
            if (t.Umriss is { } farbe)
            {
                wo.DrawStringOutline(t.Schrift, Lage(t.Ort, t.Groesse), t.Text, t.Lage, Breit(t.Breit, t.Groesse), Schriftbild, Umrissbreite, farbe);
            }
        }
        foreach (var t in _texte)
        {
            wo.DrawString(t.Schrift, Lage(t.Ort, t.Groesse), t.Text, t.Lage, Breit(t.Breit, t.Groesse), Schriftbild, t.Farbe);
        }
        wo.DrawSetTransform(Vector2.Zero);
    }
}
