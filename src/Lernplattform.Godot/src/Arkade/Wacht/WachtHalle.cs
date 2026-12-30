using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotSpiel.Arkade.Rpg;
using Lernplattform.GodotTeil.Arkade.Wacht;
using NVec = System.Numerics.Vector2;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>Sammelt Flaechen einer Halle in ein einziges Netz. Ebene: 0 Mauer, 1 Boden, 2 Rahmenstein, 3 einfarbig, 4 Glut (Grube), 5 und 6 Kulissenbilder des Abschnitts (<see cref="WachtKulisse"/>); Eckenfarbe a = wie stark die Stelle selbst leuchtet.</summary>
public sealed class WachtNetz
{
    public const int Mauer = 0, Boden = 1, Rahmen = 2, Farbig = 3, Glut = 4;

    /// <summary>Bilder je Meter.</summary>
    private static readonly float[] Mass = [0.25f, 1 / 9f, 0.6f, 1f, 1 / 4.5f];

    private readonly List<Vector3> _p = [], _n = [];
    private readonly List<float> _t = [];
    private readonly List<Vector2> _uv = [], _ebene = [];
    private readonly List<Color> _f = [];

    /// <param name="hand">-1: das Bild steht gespiegelt (Westwand), dann zeigt auch seine Oberflaeche andersherum.</param>
    public void Ecke(Vector3 p, Vector3 n, Vector2 uv, Vector3 rechts, int ebene, Color f, float hand = 1)
    {
        _p.Add(p); _n.Add(n); _uv.Add(uv); _ebene.Add(new Vector2(ebene, 0)); _f.Add(f);
        _t.AddRange([rechts.X, rechts.Y, rechts.Z, hand]);
    }

    /// <summary>Dreieck mit Bild von vorn; die Seite, von der man es sieht, sagt <paramref name="n"/>.</summary>
    public void Dreieck(Vector3 a, Vector3 b, Vector3 c, Vector3 n, int ebene, Color fa, Color fb, Color fc)
    {
        var (rechts, hoch) = MathF.Abs(n.Y) > 0.7f ? (Vector3.Right, Vector3.Forward) : (Vector3.Up.Cross(n).Normalized(), Vector3.Up);
        Vector2 Uv(Vector3 p) => new(p.Dot(rechts) * Mass[ebene], -p.Dot(hoch) * Mass[ebene]);
        // Godot zeichnet Vorderseiten im Uhrzeigersinn
        var um = (b - a).Cross(c - a).Dot(n) > 0;
        Ecke(a, n, Uv(a), rechts, ebene, fa);
        if (um) { Ecke(c, n, Uv(c), rechts, ebene, fc); Ecke(b, n, Uv(b), rechts, ebene, fb); } else { Ecke(b, n, Uv(b), rechts, ebene, fb); Ecke(c, n, Uv(c), rechts, ebene, fc); }
    }

    public void Viereck(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, int ebene, Color f) => Viereck(a, b, c, d, n, ebene, f, f, f, f);

    public void Viereck(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, int ebene, Color fa, Color fb, Color fc, Color fd)
    {
        Dreieck(a, b, c, n, ebene, fa, fb, fc);
        Dreieck(a, c, d, n, ebene, fa, fc, fd);
    }

    public void Quader(Vector3 von, Vector3 bis, int ebene, Color f, bool unten = false)
    {
        var (a, b) = (von, bis);
        Viereck(new(a.X, b.Y, a.Z), new(b.X, b.Y, a.Z), b, new(a.X, b.Y, b.Z), Vector3.Up, ebene, f);
        if (unten) { Viereck(a, new(b.X, a.Y, a.Z), new(b.X, a.Y, b.Z), new(a.X, a.Y, b.Z), Vector3.Down, ebene, f); }
        Viereck(new(a.X, a.Y, b.Z), new(b.X, a.Y, b.Z), b, new(a.X, b.Y, b.Z), Vector3.Back, ebene, f);
        Viereck(a, new(b.X, a.Y, a.Z), new(b.X, b.Y, a.Z), new(a.X, b.Y, a.Z), Vector3.Forward, ebene, f);
        Viereck(new(b.X, a.Y, a.Z), new(b.X, a.Y, b.Z), b, new(b.X, b.Y, a.Z), Vector3.Right, ebene, f);
        Viereck(a, new(a.X, a.Y, b.Z), new(a.X, b.Y, b.Z), new(a.X, b.Y, a.Z), Vector3.Left, ebene, f);
    }

    /// <summary>
    /// Kulissenbild auf ein Viereck: <paramref name="o"/> ist seine Ecke unten links, <paramref name="breit"/> und <paramref name="hoch"/> spannen es auf.
    /// <paramref name="n"/> ist die Richtung der Ebene, in der das Bild aufgenommen ist (das Viereck darf schraeg dazu liegen).
    /// </summary>
    public void Bild(WachtKulisse.Stueck s, Vector3 o, Vector3 breit, Vector3 hoch, Vector3 n)
    {
        var rechts = breit.Normalized();
        var hand = n.Cross(rechts).Dot(Vector3.Up + hoch) < 0 ? -1f : 1f;
        var weiss = new Color(1, 1, 1, 0);
        void E(float x, float y) => Ecke(o + (breit * x) + (hoch * y), n, new Vector2(s.Ort.Position.X + (s.Ort.Size.X * x), s.Ort.Position.Y + (s.Ort.Size.Y * (1 - y))), rechts, s.Ebene, weiss, hand);
        // Vorderseiten im Uhrzeigersinn, wie in Dreieck
        if (breit.Cross(hoch).Dot(n) > 0) { E(0, 0); E(1, 1); E(1, 0); E(0, 0); E(0, 1); E(1, 1); }
        else { E(0, 0); E(1, 0); E(1, 1); E(0, 0); E(1, 1); E(0, 1); }
    }

    /// <summary>Stehendes Rohr mit Deckel.</summary>
    public void Rohr(Vector3 fuss, float r0, float r1, float hoch, int seiten, int ebene, Color f, bool schraeg = false)
    {
        Vector3 P(int i, float r, float y) => fuss + new Vector3(MathF.Cos(i * MathF.Tau / seiten) * r, y + (schraeg && y > 0 ? MathF.Sin((i * 2.4f) + fuss.X) * 0.12f : 0), MathF.Sin(i * MathF.Tau / seiten) * r);
        Vector3 N(int i) => new(MathF.Cos(i * MathF.Tau / seiten), 0, MathF.Sin(i * MathF.Tau / seiten));
        var um = MathF.Tau * MathF.Max(r0, r1) * Mass[ebene];
        // ganze Zahl Steine rundherum, damit keine Naht entsteht
        um = MathF.Max(0.25f, MathF.Round(um * 4) / 4);
        for (var i = 0; i < seiten; i++)
        {
            void E(int k, float r, float y) => Ecke(P(k, r, y), N(k), new Vector2(-(float)k / seiten * um, -y * Mass[ebene]), new Vector3(MathF.Sin(k * MathF.Tau / seiten), 0, -MathF.Cos(k * MathF.Tau / seiten)), ebene, f);
            E(i, r0, 0); E(i + 1, r1, hoch); E(i, r1, hoch);
            E(i, r0, 0); E(i + 1, r0, 0); E(i + 1, r1, hoch);
            Dreieck(fuss + new Vector3(0, hoch, 0), P(i, r1, hoch), P(i + 1, r1, hoch), Vector3.Up, ebene, f, f, f);
        }
    }

    /// <summary>Fertiges Bauteil (Farbe in den Ecken) dazulegen.</summary>
    public void Teil(Mesh netz, Transform3D lage, float hell = 1, float leuchtet = 0, Color? stein = null, Color? farbe = null)
    {
        var (p, n, f, folge) = RpgFelder.Bauteil(netz);
        foreach (var i in folge)
        {
            var c = f[i].SrgbToLinear() * hell;
            // Steinteile stammen aus der alten, blaueren Fassung: ihre Helligkeit bleibt, der Ton kommt vom Stein dieser Halle
            if (stein is { } s) { c = s.SrgbToLinear() * (0.8f + (1.2f * f[i].Luminance)); }
            if (farbe is { } fest) { c = fest.SrgbToLinear() * hell; }
            c.A = leuchtet;
            var r = (lage.Basis * n[i]).Normalized();
            Ecke(lage * p[i], r, Vector2.Zero, MathF.Abs(r.Y) > 0.7f ? Vector3.Right : Vector3.Up.Cross(r).Normalized(), Farbig, c);
        }
    }

    /// <summary>Alles wieder heraus, was nach dieser Zahl von Ecken dazukam.</summary>
    public void Kuerzen(int ecken)
    {
        void Ab<T>(List<T> l) { var je = l.Count / _p.Count; l.RemoveRange(ecken * je, l.Count - (ecken * je)); }
        Ab(_n);
        Ab(_t);
        Ab(_uv);
        Ab(_ebene);
        Ab(_f);
        Ab(_p);
    }

    /// <summary>Alle Ecken in Reihenfolge (je drei ein Dreieck); nur zum Pruefen.</summary>
    public IReadOnlyList<Vector3> Ecken => _p;

    public ArrayMesh Fertig()
    {
        // leer (ein Raum ohne Saeulen): Godot lehnt eine Flaeche ohne Ecken ab
        if (_p.Count == 0) { return new ArrayMesh(); }
        return RpgFelder.Netz((Mesh.ArrayType.Vertex, _p.ToArray()), (Mesh.ArrayType.Normal, _n.ToArray()), (Mesh.ArrayType.Tangent, _t.ToArray()),
            (Mesh.ArrayType.Color, _f.ToArray()), (Mesh.ArrayType.TexUV, _uv.ToArray()), (Mesh.ArrayType.TexUV2, _ebene.ToArray()));
    }
}

/// <summary>Baut die Halle aus <see cref="WachtRaum"/>: hinten und links hohe Mauern mit Spitzboegen, vorn nur eine niedrige, damit die Kamera hineinsieht.</summary>
public static class WachtHalle
{
    private const float Hoch = 3.3f, Dick = 0.55f, Tritt = 0.45f;

    /// <summary>Boden und alles Feste als zwei Netze: gezeichnet wird beides in einem, Schatten wirft nur das Feste.</summary>
    public static (ArrayMesh Bild, ArrayMesh Schatten) Bauen(WachtRaum r, Func<string, Mesh> teile)
    {
        var (bild, schatten) = (new WachtNetz(), new WachtNetz());
        var weiss = new Color(1, 1, 1, 0);
        Boden(bild, r);
        foreach (var n in new[] { bild, schatten })
        {
            // hintere Mauer: laengs x, sieht nach +z; linke Mauer: laengs z, sieht nach +x
            Mauer(n, r.Breite, r.BoegenHinten, (u, v, t) => new Vector3(u, v, -t), 1, n == bild);
            Mauer(n, r.Tiefe, r.BoegenLinks, (u, v, t) => new Vector3(-t, v, u), 2, n == bild);
            n.Quader(new Vector3(-Dick, 0, -Dick), new Vector3(0, Hoch + 0.25f, 0), WachtNetz.Mauer, weiss);
            var f = n == bild ? weiss : Colors.White;
            // vordere Bruestung
            n.Quader(new Vector3(r.Breite, 0, 0), new Vector3(r.Breite + 0.5f, 0.42f, r.Tiefe + 0.5f), WachtNetz.Mauer, f);
            n.Quader(new Vector3(-Dick, 0, r.Tiefe), new Vector3(r.Breite, 0.42f, r.Tiefe + 0.5f), WachtNetz.Mauer, f);
            foreach (var s in r.Saeulen) { Saeule(n, new Vector3(s.Ort[0], 0, s.Ort[1]), s.Hoch); }
            foreach (var d in r.Dinge) { n.Teil(teile(d.Teil), new Transform3D(new Basis(Vector3.Up, d.Drehung).Scaled(Vector3.One * d.Groesse), new Vector3(d.Ort[0], 0, d.Ort[1])), 1, 0, new Color("8a7a6a")); }
            foreach (var q in r.Feuer) { n.Teil(teile("feuerschale"), new Transform3D(Basis.Identity, new Vector3(q[0], 0, q[1])), 0.9f); }
        }
        foreach (var q in r.Feuer) { bild.Teil(teile("glut"), new Transform3D(Basis.Identity, new Vector3(q[0], 0, q[1])), 1, 1); }
        foreach (var k in r.Kerzen)
        {
            var o = new Transform3D(new Basis(Vector3.Up, k[0] * 3).Scaled(Vector3.One * 1.4f), new Vector3(k[0], 0, k[1]));
            bild.Teil(teile("kerzen"), o);
            bild.Teil(teile("kerzen_licht"), o, 1, 1);
        }
        return (bild.Fertig(), schatten.Fertig());
    }

    /// <summary>
    /// Gewuerfelter Raum (Schritt 2): Boden je Zelle, an Nord- und Westkanten hohe Mauern mit Spitzboegen als Tueren (dahinter ein dunkler Gang),
    /// an Sued- und Ostkanten die niedrige Bruestung mit einer Luecke als Tuer, damit die Kamera hineinsieht. Podest mit Treppe, Glutspalt,
    /// Innenwand, Saeulen und die Bausteine der Kammern (Sarg, Regal, Altar, Truhe, Schnipsel).
    /// </summary>
    /// <param name="offen">Noch geschlossene Truhen und liegende Schnipsel (null = alle); geoeffnete Truhen stehen offen und leer, aufgehobene Schnipsel fehlen.</param>
    public static (ArrayMesh Bild, ArrayMesh Schatten) AusPlan(WachtRaum r, Func<string, Mesh> teile, IReadOnlyCollection<int>? offen = null)
    {
        var p = r.Plan!;
        const float Z = WachtPlan.Zelle;
        var (bild, schatten) = (new WachtNetz(), new WachtNetz());
        var weiss = new Color(1, 1, 1, 0);
        bool Tuer(int i, int j, WachtSeite s) => p.Tueren.Any(t => t.I == i && t.J == j && t.Seite == s);
        for (var i = 0; i < p.Breite; i++)
        {
            for (var j = 0; j < p.Tiefe; j++)
            {
                if (!p.Boden[i, j]) { continue; }
                var (x0, z0, x1, z1) = (i * Z, j * Z, (i + 1) * Z, (j + 1) * Z);
                if (p.Grube.Contains((i, j)))
                {
                    // Glutspalt: tief unten Glut mit Kruste und gluehenden Fugen, die wogen (ARK-63 Fund 5: vorher eine glatte helle Flaeche), die Raender
                    // sind dunkler Stein
                    bild.Viereck(new(x0, -0.9f, z0), new(x1, -0.9f, z0), new(x1, -0.9f, z1), new(x0, -0.9f, z1), Vector3.Up, WachtNetz.Glut, weiss);
                    foreach (var (di, dj, n) in new[] { (0, -1, Vector3.Back), (0, 1, Vector3.Forward), (-1, 0, Vector3.Right), (1, 0, Vector3.Left) })
                    {
                        if (p.Grube.Contains((i + di, j + dj))) { continue; }
                        var (a, b) = dj != 0 ? (new Vector3(x0, 0, dj < 0 ? z0 : z1), new Vector3(x1, 0, dj < 0 ? z0 : z1)) : (new Vector3(di < 0 ? x0 : x1, 0, z0), new Vector3(di < 0 ? x0 : x1, 0, z1));
                        bild.Viereck(a, b, b + new Vector3(0, -0.9f, 0), a + new Vector3(0, -0.9f, 0), n, WachtNetz.Rahmen, new Color(0.5f, 0.45f, 0.42f, 0));
                    }
                    continue;
                }
                var h = p.Hoch.Contains((i, j)) ? WachtRaum.Podest : 0;
                if (p.Treppe.Contains((i, j)))
                {
                    // vier Stufen hinauf nach Norden
                    for (var k = 0; k < 4; k++)
                    {
                        var (za, zb, y) = (z1 - (k * Z / 4), z1 - ((k + 1) * Z / 4), WachtRaum.Podest * (k + 1) / 4);
                        foreach (var n in new[] { bild, schatten }) { n.Quader(new Vector3(x0, 0, zb), new Vector3(x1, y, za), WachtNetz.Rahmen, weiss); }
                    }
                    // Wangen: wo das Podest neben der Treppe weitergeht, schliesst seine Seite die Luecke ueber den Stufen
                    var oben = WachtRaum.Podest;
                    if (p.Hoch.Contains((i - 1, j))) { bild.Viereck(new(x0, 0, z0), new(x0, 0, z1), new(x0, oben, z1), new(x0, oben, z0), Vector3.Right, WachtNetz.Rahmen, weiss); }
                    if (p.Hoch.Contains((i + 1, j))) { bild.Viereck(new(x1, 0, z0), new(x1, 0, z1), new(x1, oben, z1), new(x1, oben, z0), Vector3.Left, WachtNetz.Rahmen, weiss); }
                    continue;
                }
                if (p.Dinge.Any(d => d.Art == "abgang" && d.I == i && d.J == j))
                {
                    // Boden um das Loch der Treppe hinab
                    var (mx, mz) = ((x0 + x1) / 2, (z0 + z1) / 2);
                    foreach (var (a0, b0, a1, b1) in new[] { (x0, z0, mx - 0.8f, z1), (mx + 0.8f, z0, x1, z1), (mx - 0.8f, z0, mx + 0.8f, mz - 0.9f), (mx - 0.8f, mz + 0.9f, mx + 0.8f, z1) })
                    {
                        bild.Viereck(new(a0, 0, b0), new(a1, 0, b0), new(a1, 0, b1), new(a0, 0, b1), Vector3.Up, WachtNetz.Boden, weiss);
                    }
                }
                else { bild.Viereck(new(x0, h, z0), new(x1, h, z0), new(x1, h, z1), new(x0, h, z1), Vector3.Up, WachtNetz.Boden, weiss); }
                if (h > 0)
                {
                    // Seiten des Podests, wo es zum tieferen Boden abfaellt
                    if (p.Innen(i, j + 1) && !p.Hoch.Contains((i, j + 1))) { bild.Viereck(new(x0, 0, z1), new(x1, 0, z1), new(x1, h, z1), new(x0, h, z1), Vector3.Back, WachtNetz.Rahmen, weiss); }
                    if (p.Innen(i + 1, j) && !p.Hoch.Contains((i + 1, j))) { bild.Viereck(new(x1, 0, z0), new(x1, 0, z1), new(x1, h, z1), new(x1, h, z0), Vector3.Right, WachtNetz.Rahmen, weiss); }
                    if (p.Innen(i, j - 1) && !p.Hoch.Contains((i, j - 1))) { bild.Viereck(new(x0, 0, z0), new(x1, 0, z0), new(x1, h, z0), new(x0, h, z0), Vector3.Forward, WachtNetz.Rahmen, weiss); }
                    if (p.Innen(i - 1, j) && !p.Hoch.Contains((i - 1, j))) { bild.Viereck(new(x0, 0, z0), new(x0, 0, z1), new(x0, h, z1), new(x0, h, z0), Vector3.Left, WachtNetz.Rahmen, weiss); }
                }
                if (p.Innenwand.Contains((i, j)))
                {
                    foreach (var n in new[] { bild, schatten }) { n.Quader(new Vector3(x0 + 0.45f, 0, z0), new Vector3(x1 - 0.45f, 1.3f, z1), WachtNetz.Mauer, weiss); }
                }
            }
        }

        // Mauern: zusammenhaengende Kanten als ein Stueck, Tueren darin als Bogen. Eine Bruestung, die von hinten auf einen Bogen stoesst, endet hinter dem
        // Bild des Gangs, sonst steht ihr Kopf in der Oeffnung
        var lauf = new List<(int I, int J)>();
        foreach (var n in new[] { bild, schatten })
        {
            for (var j = 0; j < p.Tiefe; j++)
            {
                MauerLauf(n, n == bild, Enumerable.Range(0, p.Breite).Where(i => p.Innen(i, j) && !p.Innen(i, j - 1)).ToList(), i => Tuer(i, j, WachtSeite.N),
                    (x, lang, boegen) => (u, v, t) => new Vector3(x + u, v, (j * Z) - t), 1 + j, p.Abschnitt);
                Bruestung(n, n == bild, Enumerable.Range(0, p.Breite).Where(i => p.Innen(i, j) && !p.Innen(i, j + 1)), i => Tuer(i, j, WachtSeite.S),
                    i => (new Vector3(i * Z, 0, (j + 1) * Z), new Vector3(((i + 1) * Z) - (Tuer(i + 1, j + 1, WachtSeite.W) ? Dick + 0.03f : 0), 0.42f, ((j + 1) * Z) + 0.5f)));
            }
            for (var i = 0; i < p.Breite; i++)
            {
                MauerLauf(n, n == bild, Enumerable.Range(0, p.Tiefe).Where(j => p.Innen(i, j) && !p.Innen(i - 1, j)).ToList(), j => Tuer(i, j, WachtSeite.W),
                    (z, lang, boegen) => (u, v, t) => new Vector3((i * Z) - t, v, z + u), 50 + i, p.Abschnitt);
                Bruestung(n, n == bild, Enumerable.Range(0, p.Tiefe).Where(j => p.Innen(i, j) && !p.Innen(i + 1, j)), j => Tuer(i, j, WachtSeite.O),
                    j => (new Vector3((i + 1) * Z, 0, j * Z), new Vector3(((i + 1) * Z) + 0.5f, 0.42f, ((j + 1) * Z) - (Tuer(i + 1, j + 1, WachtSeite.N) ? Dick + 0.03f : 0))));
            }
            foreach (var s in r.Saeulen) { Saeule(n, new Vector3(s.Ort[0], 0, s.Ort[1]), s.Hoch); }
            for (var k = 0; k < r.Dinge.Length; k++)
            {
                var d = r.Dinge[k];
                var zu = offen is null || offen.Contains(k);
                if (d.Teil == "schnipsel" && !zu) { continue; }
                // auf dem Podest steht es oben (ARK-81 L2: die Truhe dort ist der Grund, hinaufzusteigen)
                var gezeigt = d.Teil == "truhe" && !zu ? d with { Teil = "truhe_offen" } : d;
                Ding(n, gezeigt, teile, r.Hoehe(WachtRaum.Punkt(d.Ort)));
                if (n == bild) { WachtKulisse.Ding(n, gezeigt, r.Hoehe(WachtRaum.Punkt(d.Ort)), p.Abschnitt); }
            }
            foreach (var q in r.Feuer) { n.Teil(teile("feuerschale"), new Transform3D(Basis.Identity, new Vector3(q[0], 0, q[1])), 0.9f); }
        }
        // Tueren an Sued und Ost: dunkler Gang am Boden davor, damit man den Ausgang sieht
        foreach (var t in p.Tueren.Where(t => t.Seite is WachtSeite.S or WachtSeite.O))
        {
            var (di, dj) = WachtGenerator.Schritt(t.Seite);
            var m = WachtRaum.Mitte(t.I, t.J) + (new NVec(di, dj) * Z);
            // Farbe ohne Licht (a = 1): dunkel wie der Gang hinter den Boegen, sonst haellt die Laterne ihn grau an
            var (dunkel, rand) = (new Color(0, 0, 0, 1), new Color(0.025f, 0.025f, 0.03f, 1));
            bild.Viereck(new(m.X - 1, 0.01f, m.Y - 1), new(m.X + 1, 0.01f, m.Y - 1), new(m.X + 1, 0.01f, m.Y + 1), new(m.X - 1, 0.01f, m.Y + 1), Vector3.Up, WachtNetz.Farbig,
                dj == 1 || di == 1 ? rand : dunkel, di == 1 ? dunkel : rand, dunkel, dj == 1 ? dunkel : rand);
        }
        foreach (var q in r.Feuer) { bild.Teil(teile("glut"), new Transform3D(Basis.Identity, new Vector3(q[0], 0, q[1])), 1, 1); }
        foreach (var k in r.Kerzen)
        {
            var o = new Transform3D(new Basis(Vector3.Up, k[0] * 3).Scaled(Vector3.One * 1.4f), new Vector3(k[0], 0, k[1]));
            bild.Teil(teile("kerzen"), o);
            bild.Teil(teile("kerzen_licht"), o, 1, 1);
        }
        WachtBewuchs.Dazu(bild, r);
        return (bild.Fertig(), schatten.Fertig());
    }

    /// <summary>Lage des Grabsteins auf seiner Platte: leicht nach hinten und zur Seite gesunken, wie es alte Steine tun.</summary>
    public static Transform3D Grabstein(Transform3D grab) => grab * new Transform3D(new Basis(Vector3.Back, 0.03f) * new Basis(Vector3.Right, -0.05f), new Vector3(0, GrabPlatte, -0.36f));

    /// <summary>Masse des Grabs: Hoehe der Platte, halbe Breite des Steins, Hoehe bis zum Bogen, halbe Dicke (Bild d_grabstein in kulisse_stuecke.py).</summary>
    public const float GrabPlatte = 0.16f, SteinHalb = 0.36f, SteinGerade = 0.765f, SteinDick = 0.12f;

    /// <summary>Grab aus Rahmenstein: Platte mit gebrochener Kante, darauf der Stein mit rundem Kopf. Vorderseite und Platte bekommen ihr Bild von <see cref="WachtKulisse.Ding"/>.</summary>
    private static void Grab(WachtNetz n, Transform3D lage)
    {
        var (weiss, matt, rueck) = (new Color(1, 1, 1, 0), new Color(0.75f, 0.75f, 0.75f, 0), new Color(1.5f, 1.5f, 1.5f, 0));
        void V(Transform3D l, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 r, Color f) => n.Viereck(l * a, l * b, l * c, l * d, (l.Basis * r).Normalized(), WachtNetz.Rahmen, f);
        const float K = 0.03f, Y = GrabPlatte;
        Vector3[] unten = [new(-0.465f, 0, 0.705f), new(0.465f, 0, 0.705f), new(0.465f, 0, -0.505f), new(-0.465f, 0, -0.505f)];
        Vector3[] oben = [new(-0.465f + K, Y, 0.705f - K), new(0.465f - K, Y, 0.705f - K), new(0.465f - K, Y, -0.505f + K), new(-0.465f + K, Y, -0.505f + K)];
        V(lage, oben[0], oben[1], oben[2], oben[3], Vector3.Up, weiss);
        for (var i = 0; i < 4; i++)
        {
            var (a, b) = (unten[i], unten[(i + 1) % 4]);
            var aus = (b - a).Cross(Vector3.Down).Normalized() * -1;
            if (aus.Dot(a + b - new Vector3(0, 0, 0.2f)) < 0) { aus = -aus; }
            var auf = Vector3.Up * (Y - K);
            V(lage, a, b, b + auf, a + auf, aus, matt);
            V(lage, a + auf, b + auf, oben[(i + 1) % 4], oben[i], aus + Vector3.Up, weiss);
        }
        const int Teile = 8;
        var stein = Grabstein(lage);
        var um = new List<Vector2> { new(-SteinHalb, 0) };
        for (var i = 0; i <= Teile; i++) { var w = MathF.PI * (1 - ((float)i / Teile)); um.Add(new Vector2(MathF.Cos(w) * SteinHalb, SteinGerade + (MathF.Sin(w) * SteinHalb))); }
        um.Add(new Vector2(SteinHalb, 0));
        Vector3 P(int i, float t) => stein * new Vector3(um[i].X, um[i].Y, t);
        var vorn = (stein.Basis * Vector3.Back).Normalized();
        for (var i = 1; i + 1 < um.Count; i++)
        {
            n.Dreieck(P(0, SteinDick), P(i, SteinDick), P(i + 1, SteinDick), vorn, WachtNetz.Rahmen, weiss, weiss, weiss);
            n.Dreieck(P(0, -SteinDick), P(i, -SteinDick), P(i + 1, -SteinDick), -vorn, WachtNetz.Rahmen, rueck, rueck, rueck);
        }
        for (var i = 0; i + 1 < um.Count; i++)
        {
            var d = um[i + 1] - um[i];
            V(stein, new(um[i].X, um[i].Y, SteinDick), new(um[i + 1].X, um[i + 1].Y, SteinDick), new(um[i + 1].X, um[i + 1].Y, -SteinDick), new(um[i].X, um[i].Y, -SteinDick), new Vector3(-d.Y, d.X, 0), weiss);
        }
    }

    /// <summary>Hohe Mauer ueber zusammenhaengende Zellen (<paramref name="zellen"/> aufsteigend); jede Tuer darin wird ein Bogen in den dunklen Gang.</summary>
    private static void MauerLauf(WachtNetz n, bool bild, List<int> zellen, Func<int, bool> tuer, Func<float, float, WachtRaum.Bogen[], Func<float, float, float, Vector3>> ort, int zufall, int abschnitt)
    {
        const float Z = WachtPlan.Zelle;
        var weiss = new Color(1, 1, 1, 0);
        for (var k = 0; k < zellen.Count;)
        {
            var e = k;
            while (e + 1 < zellen.Count && zellen[e + 1] == zellen[e] + 1) { e++; }
            var (von, lang) = (zellen[k] * Z, (zellen[e] - zellen[k] + 1) * Z);
            WachtRaum.Bogen[] boegen = [.. Enumerable.Range(zellen[k], e - k + 1).Where(tuer).Select(c => new WachtRaum.Bogen(((c - zellen[k]) * Z) + (Z / 2), 1.5f, 2.7f, 0, "gang"))];
            var o = ort(von, lang, boegen);
            Mauer(n, lang, boegen, o, zufall, bild, abschnitt);
            // Pfeiler an beiden Enden, damit keine offene Mauerkante zu sehen ist
            foreach (var u in new[] { 0f, lang })
            {
                var m = o(u, 0, Dick / 2);
                n.Quader(m - new Vector3(Dick / 2, 0, Dick / 2), m + new Vector3(Dick / 2, Hoch + 0.25f, Dick / 2), WachtNetz.Mauer, weiss);
            }
            k = e + 1;
        }
    }

    private static void Bruestung(WachtNetz n, bool bild, IEnumerable<int> zellen, Func<int, bool> tuer, Func<int, (Vector3 Von, Vector3 Bis)> kasten)
    {
        var f = bild ? new Color(1, 1, 1, 0) : Colors.White;
        foreach (var c in zellen.Where(c => !tuer(c)))
        {
            var (a, b) = kasten(c);
            n.Quader(a, b, WachtNetz.Mauer, f);
        }
    }

    /// <summary>Ein Ding des Raums: Teile der Ruine, oder aus Kaesten gebaut, was die Ruine nicht hat (Sarg, Regal, Altar, Truhe, Schnipsel).</summary>
    private static void Ding(WachtNetz n, WachtRaum.Ding d, Func<string, Mesh> teile, float hoehe = 0)
    {
        var o = new Vector3(d.Ort[0], hoehe, d.Ort[1]);
        var lage = new Transform3D(new Basis(Vector3.Up, d.Drehung), o);
        void Kasten(Vector3 a, Vector3 b, Color c) => n.Teil(Quader(a, b), lage.Scaled(Vector3.One), 1, 0, null, c);
        switch (d.Teil)
        {
            case "sarg":
                Kasten(new(-0.45f, 0, -0.95f), new(0.45f, 0.55f, 0.95f), new Color("6e655c"));
                Kasten(new(-0.5f, 0.55f, -1.0f), new(0.5f, 0.68f, 1.0f), new Color("857a6e"));
                break;
            case "regal":
                Kasten(new(-0.8f, 0, -0.25f), new(0.8f, 2.0f, 0.25f), new Color("4a3424"));
                for (var k = 0; k < 3; k++) { Kasten(new(-0.7f, 0.35f + (k * 0.55f), -0.2f), new(0.7f, 0.55f + (k * 0.55f), 0.18f), new Color(k == 1 ? "7a3a2a" : "5a4a30")); }
                break;
            case "altar":
                Kasten(new(-0.75f, 0, -0.5f), new(0.75f, 0.9f, 0.5f), new Color("8a8276"));
                Kasten(new(-0.85f, 0.9f, -0.6f), new(0.85f, 1.02f, 0.6f), new Color("a39a8c"));
                break;
            case "truhe":
                Kasten(new(-0.42f, 0, -0.28f), new(0.42f, 0.42f, 0.28f), new Color("6b4424"));
                Kasten(new(-0.44f, 0.42f, -0.30f), new(0.44f, 0.55f, 0.30f), new Color("7a5230"));
                Kasten(new(-0.06f, 0.30f, 0.28f), new(0.06f, 0.46f, 0.32f), new Color("c89a48"));
                break;
            case "truhe_offen":
                // geoeffnet: Deckel hinten hochgeklappt, innen dunkel
                Kasten(new(-0.42f, 0, -0.28f), new(0.42f, 0.42f, 0.28f), new Color("6b4424"));
                Kasten(new(-0.36f, 0.30f, -0.22f), new(0.36f, 0.43f, 0.22f), new Color("1c120a"));
                Kasten(new(-0.44f, 0.42f, -0.40f), new(0.44f, 0.98f, -0.28f), new Color("7a5230"));
                break;
            case "grab_a" when !WachtKulisse.Aus:
                Grab(n, lage);
                break;
            case "schutt" when !WachtKulisse.Aus:
                // das Bild legt WachtKulisse; ein Koerper fuer den Schatten laege ueber dem Bild und machte es selbst dunkel
                break;
            case "wachfeuer":
                // Wachfeuer: den Steinring zeichnet das Modell aus Poly Haven (WachtBild, CC0), hier Asche, runde Scheite mit Rinde und gluehende
                // Kohlen darin (ARK-46 Frage 1 a, selbst gebaut; ohne eigenes Licht: das kostet Schatten). Flammen und Funken: WachtBild.FeuerZeichnen.
                Wachfeuer(n, lage);
                break;
            case "abgang":
                // Treppe hinab in den naechsten Dungeon: dunkles Loch mit Stufen, die ins Schwarze fuehren, und ein Rahmen aus hellem Stein
                for (var k = 0; k < 5; k++)
                {
                    var t = 0.9f - (k * 0.32f);
                    var hell = new Color(0.30f - (k * 0.06f), 0.28f - (k * 0.055f), 0.27f - (k * 0.05f), 1);
                    n.Viereck(o + new Vector3(-0.8f, -0.22f * (k + 1), t - 0.32f), o + new Vector3(0.8f, -0.22f * (k + 1), t - 0.32f), o + new Vector3(0.8f, -0.22f * (k + 1), t), o + new Vector3(-0.8f, -0.22f * (k + 1), t), Vector3.Up, WachtNetz.Farbig, hell);
                }
                n.Viereck(o + new Vector3(-0.8f, -1.3f, -0.9f), o + new Vector3(0.8f, -1.3f, -0.9f), o + new Vector3(0.8f, 0, -0.9f), o + new Vector3(-0.8f, 0, -0.9f), Vector3.Back, WachtNetz.Farbig, new Color(0, 0, 0, 1));
                foreach (var (a, b) in new[] { (new Vector3(-0.95f, 0, -1.05f), new Vector3(0.95f, 0.12f, -0.9f)), (new Vector3(-0.95f, 0, 0.9f), new Vector3(0.95f, 0.12f, 1.05f)), (new Vector3(-0.95f, 0, -0.9f), new Vector3(-0.8f, 0.12f, 0.9f)), (new Vector3(0.8f, 0, -0.9f), new Vector3(0.95f, 0.12f, 0.9f)) })
                {
                    n.Teil(Quader(o + a, o + b), Transform3D.Identity, 1, 0, null, new Color("b8ad9c"));
                }
                break;
            case "schnipsel":
                // Steintafel mit leuchtender Schrift: Sammelstueck der Geschichte
                Kasten(new(-0.22f, 0, -0.06f), new(0.22f, 0.55f, 0.06f), new Color("7a7468"));
                n.Teil(Quader(new(-0.16f, 0.12f, 0.061f), new(0.16f, 0.45f, 0.07f)), lage, 1, 1, null, new Color(0.4f, 1.6f, 1.4f));
                break;
            default:
                n.Teil(teile(d.Teil), new Transform3D(new Basis(Vector3.Up, d.Drehung).Scaled(Vector3.One * d.Groesse), o), 1, 0, new Color("8a7a6a"));
                break;
        }
    }

    /// <summary>Dreiecke des Wachfeuers aus <see cref="Wachfeuer"/> (Steinring, Asche, Scheite, Glutbett, Glutstuecke, Kohlen); der Preis in
    /// wacht_bausteine.json deckt sie. Alles ist selbst gebaut (ARK-56 Fund 4 und 5), es gibt kein fremdes Modell mehr.</summary>
    public const int WachfeuerDreiecke = (Steine * SteinDreiecke) + (AscheTeile * 5) + (Scheite * ScheitDreiecke) + (BettTeile * 5) + ((Glutstuecke + Kohlen) * BrockenDreiecke);

    private const int Steine = 11, SteinEcken = 7, SteinDreiecke = SteinEcken * 5;
    private const int AscheTeile = 16, BettTeile = 12, Glutstuecke = 12, Kohlen = 10, BrockenDreiecke = 12;
    private const int Scheite = 4, ScheitSeiten = 9, ScheitDreiecke = ScheitSeiten * (6 + 7 + 1);

    /// <summary>Kleine feste Streuung (gleich bei jedem Bau): Wert zwischen 0 und 1.</summary>
    private static float Streu(int k) => (MathF.Sin(k * 12.9898f) * 43758.547f) - MathF.Floor(MathF.Sin(k * 12.9898f) * 43758.547f);

    /// <summary>Dreieck mit eigener Richtung je Ecke (rund schattiert); <paramref name="aussen"/> sagt, von welcher Seite man es sieht.</summary>
    private static void Rund(WachtNetz n, Transform3D lage, Vector3 aussen, (Vector3 P, Vector3 N, Color F) a, (Vector3 P, Vector3 N, Color F) b, (Vector3 P, Vector3 N, Color F) c)
    {
        var um = (b.P - a.P).Cross(c.P - a.P).Dot(aussen) > 0;
        void E((Vector3 P, Vector3 N, Color F) e)
        {
            var r = (lage.Basis * e.N).Normalized();
            n.Ecke(lage * e.P, r, Vector2.Zero, MathF.Abs(r.Y) > 0.7f ? Vector3.Right : Vector3.Up.Cross(r).Normalized(), WachtNetz.Farbig, e.F);
        }
        E(a);
        if (um) { E(c); E(b); } else { E(b); E(c); }
    }

    /// <summary>Dreieck mit einer Richtung fuer die ganze Flaeche (kantig schattiert: Stein, Rinde, Kohle); <paramref name="aussen"/> zeigt nach aussen.</summary>
    private static void Flach(WachtNetz n, Transform3D lage, Vector3 aussen, Vector3 a, Vector3 b, Vector3 c, Color fa, Color fb, Color fc)
    {
        var r = (b - a).Cross(c - a).Normalized();
        if (r.Dot(aussen) < 0) { r = -r; }
        Rund(n, lage, r, (a, r, fa), (b, r, fb), (c, r, fc));
    }

    /// <summary>Farbe fuer die Halle: sRGB nach linear, a = wie stark sie leuchtet.</summary>
    private static Color Lin(Color c, float leuchtet) => c.SrgbToLinear() with { A = leuchtet };

    /// <summary>
    /// Wachfeuer, ganz selbst gebaut: ein geschlossener Ring aus kantigen Feldsteinen, innen verrusst; darin ein Ascheboden (innen schwarz verrusst,
    /// aussen graue Asche mit Haeufchen), vier Scheite mit gerillter Rinde, Rissen, heller Schnittflaeche mit Jahresringen und verkohlter, gluehender
    /// Mitte, darunter ein Glutbett mit gluehenden Stuecken und am Rand grosse kantige Kohlen, die unten und in den Ritzen gluehen.
    /// </summary>
    private static void Wachfeuer(WachtNetz n, Transform3D lage)
    {
        for (var s = 0; s < Steine; s++) { Stein(n, lage, s); }
        Asche(n, lage);
        for (var s = 0; s < Scheite; s++)
        {
            // wie Speichen um die Mitte, innen auf den anderen aufliegend (hoeher), aussen am Boden
            var w = (s * MathF.Tau / Scheite) + 0.35f + (0.25f * Streu(s + 11));
            var hin = new Vector3(MathF.Cos(w), 0, MathF.Sin(w));
            var r = 0.058f + (0.012f * Streu(s + 17));
            var innen = (hin * (0.05f + (0.03f * Streu(s + 23)))) + new Vector3(0, 0.14f + (0.06f * (s % 2)), 0);
            var aussen = (hin * (0.37f + (0.03f * Streu(s + 29)))) + new Vector3(0, r, 0);
            Scheit(n, lage, aussen, innen, r, s);
        }
        Glutbett(n, lage);
        // gluehende Stuecke auf dem Bett zwischen den Scheiten: klein, kantig, gelb bis orange, manche mit dunkler Kruste
        for (var k = 0; k < Glutstuecke; k++)
        {
            var w = (k * 2.39996f) + 1.1f;
            var weit = 0.05f + (0.15f * Streu(k + 201));
            var g = 0.022f + (0.014f * Streu(k + 203));
            var y = 0.10f - (0.30f * weit) + (g * 0.5f);
            var heiss = Streu(k + 207);
            var gelb = Lin(new Color(1f, 0.55f + (0.25f * heiss), 0.15f + (0.1f * heiss)), 0.95f);
            var rot = Lin(new Color(0.85f, 0.22f, 0.04f), 0.7f);
            Brocken(n, lage, new Vector3(MathF.Cos(w) * weit, y, MathF.Sin(w) * weit), new Vector3(g, g * 0.75f, g * 0.85f), 300 + k, f => f.Y > 0.6f && heiss < 0.35f ? Lin(new Color(0.12f, 0.05f, 0.03f), 0.15f) : (Streu((k * 13) + (int)(f.X * 10)) < 0.4f ? rot : gelb));
        }
        // grosse Kohlen am Rand der Glut: oben schwarz und matt verkohlt, an den Seiten in den Ritzen und unten zur Asche hin gluehend
        for (var k = 0; k < Kohlen; k++)
        {
            var w = (k * 2.39996f) + 0.3f;
            var weit = 0.22f + (0.08f * Streu(k + 37));
            var g = 0.045f + (0.025f * Streu(k + 41));
            var heiss = Streu(k + 47);
            var glut = Lin(new Color(1f, 0.30f + (0.3f * heiss), 0.06f), 0.6f + (0.35f * heiss));
            var schwarz = Lin(new Color(0.13f + (0.05f * Streu(k + 49)), 0.11f, 0.10f), 0.02f);
            var dunkelrot = Lin(new Color(0.6f, 0.12f, 0.03f), 0.4f);
            Brocken(n, lage, new Vector3(MathF.Cos(w) * weit, 0.006f + (g * 0.6f), MathF.Sin(w) * weit), new Vector3(g, g * 0.62f, g * 0.8f), 400 + k, f =>
                f.Y > 0.55f ? (heiss > 0.75f ? dunkelrot : schwarz) : f.Y < -0.4f ? glut : (Streu((k * 17) + (int)((f.X + 2) * 7) + (int)((f.Z + 2) * 3)) < 0.45f ? glut : schwarz));
        }
    }

    /// <summary>
    /// Pruefung des Wachfeuers (ARK-56 Fund 5): Dreiecke des ganzen Wachfeuers (gegen die Formel) und offene Kanten des Steinrings allein (Kante nur
    /// an einem Dreieck). Offen duerfen nur Kanten unter dem Boden sein: die Unterseite der Steine steckt 3 cm im Boden und wird nie gesehen. Das alte
    /// Modell (offene Scan-Schale) hatte 641 offene Kanten. Asche und Glutbett liegen flach auf dem Boden, ihr Rand ist gewollt offen.
    /// </summary>
    public static (int Dreiecke, int SteinOffen, int SteinOffenUeberBoden) WachfeuerPruefen()
    {
        var alles = new WachtNetz();
        Wachfeuer(alles, Transform3D.Identity);
        var ring = new WachtNetz();
        for (var s = 0; s < Steine; s++) { Stein(ring, Transform3D.Identity, s); }
        var p = ring.Ecken;
        var zahl = new Dictionary<(long, long, long, long, long, long), int>();
        (long, long, long) R(Vector3 v) => ((long)MathF.Round(v.X * 10000), (long)MathF.Round(v.Y * 10000), (long)MathF.Round(v.Z * 10000));
        void Kante(Vector3 a, Vector3 b)
        {
            var (x, y) = (R(a), R(b));
            var k = x.CompareTo(y) < 0 ? (x.Item1, x.Item2, x.Item3, y.Item1, y.Item2, y.Item3) : (y.Item1, y.Item2, y.Item3, x.Item1, x.Item2, x.Item3);
            zahl[k] = zahl.GetValueOrDefault(k) + 1;
        }
        for (var i = 0; i + 2 < p.Count; i += 3) { Kante(p[i], p[i + 1]); Kante(p[i + 1], p[i + 2]); Kante(p[i + 2], p[i]); }
        var offen = zahl.Where(z => z.Value == 1).ToList();
        return (alles.Ecken.Count / 3, offen.Count, offen.Count(z => z.Key.Item2 > 0 || z.Key.Item5 > 0));
    }

    /// <summary>Ein Feldstein des Rings: unten breit im Boden, in der Mitte bauchig, oben schmaler mit einer schiefen Kuppe; kantig, jede Flaeche
    /// etwas anders grau, die zum Feuer gewandte Seite unten verrusst. Die Steine stossen aneinander, der Ring hat keine Luecke.</summary>
    private static void Stein(WachtNetz n, Transform3D lage, int s)
    {
        const float Weit = 0.56f;
        var w = (s + (0.25f * (Streu(s + 501) - 0.5f))) * MathF.Tau / Steine;
        var raus = new Vector3(MathF.Cos(w), 0, MathF.Sin(w));
        var lang = new Vector3(-raus.Z, 0, raus.X);
        var mitte = raus * (Weit + (0.03f * Streu(s + 503)));
        var (breit, tief, hoch) = (0.165f + (0.03f * Streu(s + 505)), 0.115f + (0.03f * Streu(s + 507)), 0.13f + (0.07f * Streu(s + 509)));
        float[] ys = [-0.03f, hoch * 0.5f, hoch * 0.86f];
        float[] mass = [1.0f, 1.07f, 0.66f];
        Vector3 P(int ring, int i)
        {
            var a = ((i + (0.5f * ring)) * MathF.Tau / SteinEcken) + (0.3f * Streu((s * 31) + i));
            var z = 0.86f + (0.28f * Streu((s * 53) + (ring * 11) + i));
            return mitte + (lang * MathF.Cos(a) * breit * mass[ring] * z) + (raus * MathF.Sin(a) * tief * mass[ring] * z) + new Vector3(0, ys[ring] + (ring == 0 ? 0 : 0.02f * (Streu((s * 7) + i + ring) - 0.5f)), 0);
        }
        var kuppe = mitte + (lang * breit * 0.2f * (Streu(s + 511) - 0.5f)) + (raus * tief * 0.25f * (Streu(s + 513) - 0.5f)) + new Vector3(0, hoch, 0);
        var grund = 0.30f + (0.12f * Streu(s + 515));
        Color Farbe(Vector3 a, Vector3 b, Vector3 c, int nr)
        {
            var mittel = (a + b + c) / 3;
            var h = grund * (0.9f + (0.2f * Streu((s * 97) + nr)));
            var stein = Streu(s + 517) < 0.5f ? new Color(h * 1.06f, h, h * 0.9f) : new Color(h * 0.95f, h * 0.97f, h);
            // verrusst: Seite zum Feuer, je tiefer desto schwaerzer
            var zumFeuer = (mitte - mittel).Normalized().Dot(raus) > 0.15f ? 1f : 0f;
            var russ = zumFeuer * Math.Clamp(1.1f - (mittel.Y / hoch), 0, 1) * 0.75f;
            return Lin(stein.Lerp(new Color(0.06f, 0.05f, 0.045f), russ), 0);
        }
        var nr = 0;
        for (var ring = 0; ring < 2; ring++)
        {
            for (var i = 0; i < SteinEcken; i++)
            {
                var j = (i + 1) % SteinEcken;
                var (a, b, c, d) = (P(ring, i), P(ring, j), P(ring + 1, j), P(ring + 1, i));
                var aus = ((a + b + c + d) / 4) - mitte - new Vector3(0, hoch * 0.4f, 0);
                Flach(n, lage, aus, a, b, c, Farbe(a, b, c, nr), Farbe(a, b, c, nr), Farbe(a, b, c, nr));
                nr++;
                Flach(n, lage, aus, a, c, d, Farbe(a, c, d, nr), Farbe(a, c, d, nr), Farbe(a, c, d, nr));
                nr++;
            }
        }
        for (var i = 0; i < SteinEcken; i++)
        {
            var (a, b) = (P(2, i), P(2, (i + 1) % SteinEcken));
            var f = Farbe(a, b, kuppe, nr++);
            Flach(n, lage, Vector3.Up + (((a + b) / 2) - mitte).Normalized(), a, b, kuppe, f, f, f);
        }
    }

    /// <summary>Ascheboden: in der Mitte schwarz verrusst und warm, nach aussen dunkelgraue, dann hellgraue Asche, an manchen Stellen zu Haeufchen
    /// aufgeworfen; der Rand franst unregelmaessig aus und reicht bis unter die Steine.</summary>
    private static void Asche(WachtNetz n, Transform3D lage)
    {
        Vector3 Punkt(int ring, int k)
        {
            var w = (k + (ring * 0.5f)) * MathF.Tau / AscheTeile;
            var r = ring == 0 ? 0.17f + (0.06f * Streu(k + 61)) : 0.36f + (0.12f * Streu(k + 3));
            var haeufchen = Streu(k + (ring * 40) + 67) > 0.68f ? 0.05f : 0;
            var y = (ring == 0 ? 0.022f : 0.004f) + haeufchen + (0.008f * Streu(k + 69));
            return new Vector3(MathF.Cos(w) * r, y, MathF.Sin(w) * r);
        }
        Color Farbe(int ring, int k)
        {
            if (ring == 0)
            {
                var z = Streu(k + 71);
                return Lin(new Color(0.05f + (0.05f * z), 0.04f + (0.035f * z), 0.035f + (0.03f * z)), z > 0.8f ? 0.25f : 0.03f);
            }
            // graue Asche, einzelne Stellen dunkel (Russ, halb verbrannte Reste)
            var g = Streu(k + 83) < 0.25f ? 0.2f : 0.42f + (0.22f * Streu(k + 79));
            return Lin(new Color(g, g * 0.97f, g * 0.93f), 0);
        }
        Vector3 Hoch(Vector3 p) => (Vector3.Up + (p with { Y = 0 } * 0.6f)).Normalized();
        var mitte = (new Vector3(0, 0.03f, 0), Vector3.Up, Lin(new Color(0.04f, 0.02f, 0.015f), 0.3f));
        // Zwischenring: dunkelgrau, Uebergang vom Russ zur Asche
        Vector3 Zwischen(int k) { var a = Punkt(0, k); var b = Punkt(1, k); return a.Lerp(b, 0.45f) with { Y = 0.016f + (0.02f * (Streu(k + 91) > 0.65f ? 1 : 0)) }; }
        Color Grau(int k) { var g = 0.18f + (0.1f * Streu(k + 93)); return Lin(new Color(g, g * 0.95f, g * 0.9f), 0); }
        for (var i = 0; i < AscheTeile; i++)
        {
            var j = (i + 1) % AscheTeile;
            (Vector3, Vector3, Color) R(int k) { var p = Punkt(0, k); return (p, Hoch(p), Farbe(0, k)); }
            (Vector3, Vector3, Color) Z(int k) { var p = Zwischen(k); return (p, Hoch(p), Grau(k)); }
            (Vector3, Vector3, Color) A(int k) { var p = Punkt(1, k); return (p, Hoch(p), Farbe(1, k)); }
            Rund(n, lage, Vector3.Up, mitte, R(i), R(j));
            Rund(n, lage, Vector3.Up, R(i), Z(i), Z(j));
            Rund(n, lage, Vector3.Up, R(i), Z(j), R(j));
            Rund(n, lage, Vector3.Up, Z(i), A(i), A(j));
            Rund(n, lage, Vector3.Up, Z(i), A(j), Z(j));
        }
    }

    /// <summary>Glutbett unter den Scheiten: ein flacher, holpriger Haufen, jede Ecke anders: schwarz verkohlt, dunkelrot, orange oder gelb gluehend.</summary>
    private static void Glutbett(WachtNetz n, Transform3D lage)
    {
        Color Glut(int k)
        {
            var z = Streu(k + 101);
            return z switch
            {
                < 0.35f => Lin(new Color(0.08f, 0.06f, 0.05f), 0.05f),
                < 0.65f => Lin(new Color(0.55f, 0.10f, 0.03f), 0.5f),
                < 0.9f => Lin(new Color(1f, 0.36f, 0.06f), 0.8f),
                _ => Lin(new Color(1f, 0.7f, 0.25f), 1f),
            };
        }
        Vector3 Bett(int ring, int k)
        {
            var r = ring switch { 0 => 0.07f, 1 => 0.15f, _ => 0.23f } * (0.85f + (0.3f * Streu((ring * 40) + k + 111)));
            var y = ring switch { 0 => 0.085f, 1 => 0.06f, _ => 0.02f } + (0.025f * Streu((ring * 40) + k + 131));
            var w = (k + (ring * 0.5f)) * MathF.Tau / BettTeile;
            return new Vector3(MathF.Cos(w) * r, y, MathF.Sin(w) * r);
        }
        var gipfel = (new Vector3(0, 0.10f, 0), Vector3.Up, Glut(0));
        for (var i = 0; i < BettTeile; i++)
        {
            var j = (i + 1) % BettTeile;
            (Vector3, Vector3, Color) E(int ring, int k) { var p = Bett(ring, k); return (p, (p.Normalized() + (Vector3.Up * 1.5f)).Normalized(), Glut((ring * 50) + k + 1)); }
            Rund(n, lage, Vector3.Up, gipfel, E(0, i), E(0, j));
            for (var ring = 0; ring < 2; ring++)
            {
                Rund(n, lage, Vector3.Up, E(ring, i), E(ring + 1, i), E(ring + 1, j));
                Rund(n, lage, Vector3.Up, E(ring, i), E(ring + 1, j), E(ring, j));
            }
        }
    }

    /// <summary>
    /// Ein Scheit von <paramref name="aussen"/> nach <paramref name="innen"/>: Rinde mit Rillen (die Kanten versetzt von Ring zu Ring, kantig
    /// schattiert) und dunklen Rissen, zur Mitte hin schwarz verkohlt mit gluehenden Rissen, die Spitze glimmt. Aussen eine helle Schnittflaeche mit
    /// dunklem Jahresring und Rindenrand.
    /// </summary>
    private static void Scheit(WachtNetz n, Transform3D lage, Vector3 aussen, Vector3 innen, float r, int nr)
    {
        var achse = (innen - aussen).Normalized();
        var quer = achse.Cross(Vector3.Up).Normalized();
        var hoch = quer.Cross(achse).Normalized();
        // vier Ringe laengs: Schnitt, Rinde, angekohlt, verkohlt bis zur Spitze; je Ring sind die Rillen etwas gedreht
        float[] laengs = [0, 0.32f, 0.62f, 1];
        Vector3 Richtung(int ring, int i) { var w = ((i + (0.45f * ring)) * MathF.Tau / ScheitSeiten) + nr; return (quer * MathF.Cos(w)) + (hoch * MathF.Sin(w)); }
        float Radius(int ring, int i) => r * (ring == 3 ? 0.82f : 1f) * (1 + (0.11f * ((i % 2 == 0) ? 1 : -1)) + (0.06f * (Streu((nr * 41) + (ring * 13) + i) - 0.5f)));
        Vector3 P(int ring, int i) => aussen.Lerp(innen, laengs[ring]) + (Richtung(ring, i) * Radius(ring, i));
        Color Mantel(int ring, int i)
        {
            var z = Streu((nr * 31) + (i * 7) + ring);
            return ring switch
            {
                // Rinde graubraun, manche Flaechen fast schwarz: Risse in der Rinde
                0 => z < 0.22f ? Lin(new Color(0.06f, 0.045f, 0.035f), 0) : Lin(new Color(0.36f, 0.27f, 0.18f) * (0.75f + (0.5f * z)), 0),
                // angekohlt: dunkle Rinde, einzelne Stellen schon schwarz
                1 => z < 0.45f ? Lin(new Color(0.05f, 0.04f, 0.035f), 0.02f) : Lin(new Color(0.19f, 0.13f, 0.09f) * (0.7f + (0.5f * z)), 0),
                _ => Lin(new Color(0.05f, 0.04f, 0.035f), 0.02f),
            };
        }
        Color Kohle(int ring, int i)
        {
            var rille = i % 2 == 1 && Streu((nr * 43) + (ring * 5) + i) < 0.7f;
            return rille ? Lin(new Color(1f, 0.30f + (0.2f * Streu((nr * 47) + i)), 0.04f), ring == 3 ? 0.9f : 0.7f) : Lin(new Color(0.05f, 0.04f, 0.035f), 0.02f);
        }
        for (var ring = 0; ring < 3; ring++)
        {
            for (var i = 0; i < ScheitSeiten; i++)
            {
                var j = (i + 1) % ScheitSeiten;
                var (a, b, c, d) = (P(ring, i), P(ring, j), P(ring + 1, j), P(ring + 1, i));
                var aus = ((a + b + c + d) / 4) - aussen.Lerp(innen, (laengs[ring] + laengs[ring + 1]) / 2);
                if (ring < 2)
                {
                    var f = Mantel(ring, i);
                    Flach(n, lage, aus, a, b, c, f, f, f);
                    Flach(n, lage, aus, a, c, d, f, f, f);
                }
                else
                {
                    // verkohlt: schwarze Rippen, in den Rillen dazwischen glueht es (Farbe je Ecke: Rille gluehend, Rippe schwarz) = gluehende Risse
                    Flach(n, lage, aus, a, b, c, Kohle(2, i), Kohle(2, j), Kohle(3, j));
                    Flach(n, lage, aus, a, c, d, Kohle(2, i), Kohle(3, j), Kohle(3, i));
                }
            }
        }
        // Schnittflaeche: helles Holz in der Mitte, ein dunkler Jahresring, wieder hell, aussen der dunkle Rindenrand; ein Riss laeuft von der Mitte nach aussen
        float[] baender = [0, 0.38f, 0.55f, 0.82f, 1f];
        Color Holz(int band, int i)
        {
            if (i == 2 && band is > 0 and < 4) { return Lin(new Color(0.22f, 0.14f, 0.08f), 0); }
            return band switch
            {
                0 or 1 => Lin(new Color(0.80f, 0.63f, 0.40f), 0),
                2 => Lin(new Color(0.46f, 0.31f, 0.17f), 0),
                3 => Lin(new Color(0.74f, 0.56f, 0.34f), 0),
                _ => Lin(new Color(0.24f, 0.16f, 0.10f), 0),
            };
        }
        Vector3 S(int band, int i) => band == 0 ? aussen : aussen + ((P(0, i) - aussen) * baender[band]);
        for (var i = 0; i < ScheitSeiten; i++)
        {
            var j = (i + 1) % ScheitSeiten;
            Rund(n, lage, -achse, (aussen, -achse, Holz(0, 0)), (S(1, i), -achse, Holz(1, i)), (S(1, j), -achse, Holz(1, j)));
            for (var band = 1; band < 4; band++)
            {
                Rund(n, lage, -achse, (S(band, i), -achse, Holz(band, i)), (S(band + 1, i), -achse, Holz(band + 1, i)), (S(band + 1, j), -achse, Holz(band + 1, j)));
                Rund(n, lage, -achse, (S(band, i), -achse, Holz(band, i)), (S(band + 1, j), -achse, Holz(band + 1, j)), (S(band, j), -achse, Holz(band, j)));
            }
        }
        // Spitze innen: glimmt gelb in der Mitte
        var spitze = (innen + (achse * r * 0.35f), achse, Lin(new Color(1f, 0.6f, 0.15f), 1));
        for (var i = 0; i < ScheitSeiten; i++)
        {
            var j = (i + 1) % ScheitSeiten;
            var glut = Lin(new Color(0.9f, 0.2f, 0.03f), 0.6f);
            Rund(n, lage, achse, spitze, (P(3, i), Richtung(3, i), glut), (P(3, j), Richtung(3, j), glut));
        }
    }

    /// <summary>Ein kantiger Brocken (Kohle oder Glutstueck): ein schiefer Wuerfel aus acht verschobenen Ecken, oben schmaler, 12 Dreiecke. Die
    /// Farbe jeder Flaeche waehlt <paramref name="farbe"/> nach ihrer Richtung (y oben, x/z zur Seite).</summary>
    private static void Brocken(WachtNetz n, Transform3D lage, Vector3 o, Vector3 halb, int nr, Func<Vector3, Color> farbe)
    {
        var dreh = new Basis(Vector3.Up, Streu(nr + 3) * MathF.Tau);
        var ecken = new Vector3[8];
        for (var e = 0; e < 8; e++)
        {
            var (x, y, z) = ((e & 1) == 0 ? -1f : 1f, (e & 2) == 0 ? -1f : 1f, (e & 4) == 0 ? -1f : 1f);
            var schmal = y > 0 ? 0.72f : 1f;
            var zufall = new Vector3(Streu((nr * 23) + e) - 0.5f, Streu((nr * 29) + e) - 0.5f, Streu((nr * 37) + e) - 0.5f) * 0.5f;
            ecken[e] = o + (dreh * new Vector3(((x * schmal) + zufall.X) * halb.X, (y + zufall.Y) * halb.Y, ((z * schmal) + zufall.Z) * halb.Z));
        }
        int[][] seiten = [[0, 1, 3, 2], [4, 6, 7, 5], [0, 4, 5, 1], [2, 3, 7, 6], [0, 2, 6, 4], [1, 5, 7, 3]];
        foreach (var s in seiten)
        {
            var (a, b, c, d) = (ecken[s[0]], ecken[s[1]], ecken[s[2]], ecken[s[3]]);
            var aus = (((a + b + c + d) / 4) - o).Normalized();
            var f = farbe(aus);
            Flach(n, lage, aus, a, b, c, f, f, f);
            Flach(n, lage, aus, a, c, d, f, f, f);
        }
    }

    private static readonly Dictionary<(Vector3, Vector3), ArrayMesh> Kaesten = [];

    /// <summary>Kasten als Netz mit weissen Ecken (die Farbe kommt beim Einsetzen dazu).</summary>
    private static ArrayMesh Quader(Vector3 a, Vector3 b)
    {
        if (Kaesten.TryGetValue((a, b), out var da)) { return da; }
        var w = new WachtNetz();
        w.Quader(a, b, WachtNetz.Farbig, Colors.White, true);
        return Kaesten[(a, b)] = w.Fertig();
    }

    private static void Boden(WachtNetz n, WachtRaum r)
    {
        // draussen laeuft der Boden weiter und verschwindet im Dunkeln
        const float Aussen = 9;
        float[] xs = [-Dick, r.Breite + 0.5f, r.Breite + Aussen], zs = [-Dick, r.Tiefe + 0.5f, r.Tiefe + Aussen];
        Color Hell(float x, float z) { var h = x > r.Breite + 1 || z > r.Tiefe + 1 ? 0f : x > r.Breite || z > r.Tiefe ? 0.42f : 1f; return new Color(h, h, h, 0); }
        for (var i = 0; i < 2; i++)
        {
            for (var k = 0; k < 2; k++)
            {
                var (a, b, c, d) = (new Vector3(xs[i], 0, zs[k]), new Vector3(xs[i + 1], 0, zs[k]), new Vector3(xs[i + 1], 0, zs[k + 1]), new Vector3(xs[i], 0, zs[k + 1]));
                if (i + k == 0) { n.Viereck(a, b, c, d, Vector3.Up, WachtNetz.Boden, new Color(1, 1, 1, 0)); }
                else { n.Viereck(a, b, c, d, Vector3.Up, WachtNetz.Boden, Hell(a.X, a.Z), Hell(b.X, b.Z), Hell(c.X, c.Z), Hell(d.X, d.Z)); }
            }
        }
    }

    private static void Saeule(WachtNetz n, Vector3 o, float hoch)
    {
        var (hell, stein) = (new Color(1, 1, 1, 0), new Color(0.95f, 0.95f, 0.95f, 0));
        n.Quader(o + new Vector3(-0.48f, 0, -0.48f), o + new Vector3(0.48f, 0.3f, 0.48f), WachtNetz.Rahmen, stein);
        n.Rohr(o + new Vector3(0, 0.3f, 0), 0.46f, 0.40f, 0.14f, 10, WachtNetz.Rahmen, stein);
        var ganz = hoch > 2;
        n.Rohr(o + new Vector3(0, 0.44f, 0), 0.35f, 0.31f, hoch, 12, WachtNetz.Mauer, hell, !ganz);
        if (!ganz) { return; }
        n.Rohr(o + new Vector3(0, 0.44f + hoch, 0), 0.34f, 0.50f, 0.3f, 10, WachtNetz.Rahmen, stein);
        n.Quader(o + new Vector3(-0.5f, 0.74f + hoch, -0.5f), o + new Vector3(0.5f, 0.92f + hoch, 0.5f), WachtNetz.Rahmen, stein, true);
    }

    /// <summary>Hoehe eines Spitzbogens bei <paramref name="x"/> von seiner Mitte aus.</summary>
    private static float Bogenhoehe(float x, float breite, float hoch)
    {
        var a = Math.Clamp(MathF.Abs(x) / (breite / 2), 0, 1);
        var ansatz = hoch - (breite * 0.85f);
        // zwei Kreisboegen, die sich oben treffen
        return ansatz + ((hoch - ansatz) * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((a + 0.35f) / 1.35f, 2))) / MathF.Sqrt(1 - MathF.Pow(0.35f / 1.35f, 2)));
    }

    private static void Mauer(WachtNetz n, float lang, WachtRaum.Bogen[] boegen, Func<float, float, float, Vector3> ort, int zufall, bool bild, int abschnitt = 0)
    {
        var w = new Random(zufall);
        var hell = new Color(1, 1, 1, 0);
        var (vorn, oben) = ((ort(0, 0, -1) - ort(0, 0, 0)).Normalized(), Vector3.Up);
        var laengs = (ort(1, 0, 0) - ort(0, 0, 0)).Normalized();
        // verwitterte Oberkante in Stufen
        var krone = new float[(int)(lang / Tritt) + 2];
        for (var i = 0; i < krone.Length; i++) { krone[i] = Hoch + ((w.NextSingle() - 0.5f) * 0.3f); }
        float Krone(float u) => krone[(int)(u / Tritt)];
        const int Teile = 9;
        var stellen = Enumerable.Range(0, krone.Length).Select(i => MathF.Min(lang, i * Tritt)).Concat(boegen.SelectMany(b => Enumerable.Range(0, (2 * Teile) + 1).Select(i => b.Bei + (b.Breite / 2 * ((float)i / Teile - 1))))).Order().ToList();
        for (var i = 0; i + 1 < stellen.Count; i++)
        {
            var (a, b) = (stellen[i], stellen[i + 1]);
            if (b - a < 1e-3f) { continue; }
            var mitte = (a + b) / 2;
            var h = Krone(mitte);
            void Vorn(float a0, float b0, float a1, float b1) => n.Viereck(ort(a, a0, 0), ort(b, b0, 0), ort(b, b1, 0), ort(a, a1, 0), vorn, WachtNetz.Mauer, hell);
            n.Viereck(ort(a, h, 0), ort(b, h, 0), ort(b, h, Dick), ort(a, h, Dick), oben, WachtNetz.Mauer, hell);
            if (i > 0 && MathF.Abs(Krone((stellen[i - 1] + a) / 2) - h) is > 0.001f)
            {
                var davor = Krone((stellen[i - 1] + a) / 2);
                n.Viereck(ort(a, MathF.Min(h, davor), 0), ort(a, MathF.Max(h, davor), 0), ort(a, MathF.Max(h, davor), Dick), ort(a, MathF.Min(h, davor), Dick), h > davor ? -laengs : laengs, WachtNetz.Mauer, hell);
            }
            if (boegen.FirstOrDefault(o => MathF.Abs(mitte - o.Bei) < o.Breite / 2) is not { } bogen) { Vorn(0, 0, h, h); continue; }
            var (ha, hb) = (bogen.Ab + Bogenhoehe(a - bogen.Bei, bogen.Breite, bogen.Hoch), bogen.Ab + Bogenhoehe(b - bogen.Bei, bogen.Breite, bogen.Hoch));
            if (bogen.Ab > 0) { Vorn(0, 0, bogen.Ab, bogen.Ab); n.Viereck(ort(a, bogen.Ab, 0), ort(b, bogen.Ab, 0), ort(b, bogen.Ab, Dick), ort(a, bogen.Ab, Dick), oben, WachtNetz.Rahmen, hell); }
            Vorn(ha, hb, h, h);
            n.Viereck(ort(a, ha, 0), ort(b, hb, 0), ort(b, hb, Dick), ort(a, ha, Dick), (Vector3.Down + (laengs * MathF.Sign(bogen.Bei - mitte) * 0.4f)).Normalized(), WachtNetz.Rahmen, hell);
        }
        foreach (var o in boegen) { Rahmen(n, o, ort, vorn, laengs, bild, abschnitt); }
    }

    private static void Rahmen(WachtNetz n, WachtRaum.Bogen o, Func<float, float, float, Vector3> ort, Vector3 vorn, Vector3 laengs, bool bild, int abschnitt)
    {
        const int Teile = 9;
        const float Band = 0.17f, Vor = -0.09f;
        var stein = new Color(1, 1, 1, 0);
        var (l, r) = (o.Bei - (o.Breite / 2), o.Bei + (o.Breite / 2));
        // Laibung links und rechts
        var ansatz = o.Ab + Bogenhoehe(o.Breite / 2, o.Breite, o.Hoch);
        n.Viereck(ort(l, o.Ab, 0), ort(l, ansatz, 0), ort(l, ansatz, Dick), ort(l, o.Ab, Dick), laengs, WachtNetz.Rahmen, stein);
        n.Viereck(ort(r, o.Ab, 0), ort(r, ansatz, 0), ort(r, ansatz, Dick), ort(r, o.Ab, Dick), -laengs, WachtNetz.Rahmen, stein);
        if (!bild) { return; }
        // vorstehendes Steinband rundherum: innen und aussen als Linienzug
        var (innen, aussen) = (new List<Vector2>(), new List<Vector2>());
        void Punkt(float u, float v) { innen.Add(new(u, v)); }
        Punkt(l, o.Ab);
        for (var i = 0; i <= 2 * Teile; i++) { var u = o.Breite / 2 * (((float)i / Teile) - 1); Punkt(o.Bei + u, o.Ab + Bogenhoehe(u, o.Breite, o.Hoch)); }
        Punkt(r, o.Ab);
        for (var i = 0; i < innen.Count; i++)
        {
            var hin = (innen[Math.Min(i + 1, innen.Count - 1)] - innen[Math.Max(i - 1, 0)]).Normalized();
            aussen.Add(i == 0 ? new(l - Band, o.Ab) : i == innen.Count - 1 ? new(r + Band, o.Ab) : innen[i] + (new Vector2(-hin.Y, hin.X) * Band));
        }
        for (var i = 0; i + 1 < innen.Count; i++)
        {
            Vector3 P(Vector2 p, float t) => ort(p.X, p.Y, t);
            var (a, b, c, d) = (innen[i], innen[i + 1], aussen[i + 1], aussen[i]);
            if (a.DistanceTo(b) < 1e-3f) { continue; }
            n.Viereck(P(a, Vor), P(b, Vor), P(c, Vor), P(d, Vor), vorn, WachtNetz.Rahmen, stein);
            var raus = ((c + d) / 2) - ((a + b) / 2);
            var richtung = ((laengs * raus.X) + (Vector3.Up * raus.Y)).Normalized();
            n.Viereck(P(d, Vor), P(c, Vor), P(c, 0), P(d, 0), richtung, WachtNetz.Rahmen, stein);
            n.Viereck(P(a, Vor), P(b, Vor), P(b, 0), P(a, 0), -richtung, WachtNetz.Rahmen, stein);
        }
        if (o.Art == "gang" && !WachtKulisse.Aus)
        {
            // Blick in den Gewoelbegang dahinter: ein Bild (ARK-104), davor der Boden unter dem Bogen
            var gang = WachtKulisse.Bild("gang", abschnitt);
            n.Viereck(ort(l, o.Ab, 0), ort(r, o.Ab, 0), ort(r, o.Ab, Dick + 0.02f), ort(l, o.Ab, Dick + 0.02f), Vector3.Up, WachtNetz.Boden, stein);
            n.Bild(gang, ort(o.Bei - (gang.Breit / 2), o.Ab, Dick + 0.02f), laengs * gang.Breit, Vector3.Up * gang.Hoch, vorn);
            return;
        }
        // was man durch die Oeffnung sieht: Nachthimmel, dunkler Gang oder die Glut des Tors
        var (unten, hoch) = o.Art switch
        {
            "glut" => (new Color(1.5f, 0.24f, 0.05f, 1), new Color(0.30f, 0.03f, 0.02f, 1)),
            "gang" => (new Color(0.012f, 0.014f, 0.02f, 1), new Color(0.004f, 0.005f, 0.008f, 1)),
            _ => (new Color(0.05f, 0.08f, 0.16f, 1), new Color(0.13f, 0.20f, 0.38f, 1)),
        };
        const float Weit = 0.35f;
        n.Viereck(ort(l - Weit, o.Ab - 0.1f, Dick + 0.02f), ort(r + Weit, o.Ab - 0.1f, Dick + 0.02f), ort(r + Weit, o.Ab + o.Hoch + 0.1f, Dick + 0.02f), ort(l - Weit, o.Ab + o.Hoch + 0.1f, Dick + 0.02f), vorn, WachtNetz.Farbig, unten, unten, hoch, hoch);
    }
}

/// <summary>Wege um Saeulen und Schutt mit Godots Navigation (NavigationServer3D), gebacken aus <see cref="WachtRaum.Kreise"/>, <see cref="WachtRaum.Kloetze"/> und Kaesten.</summary>
public sealed class WachtWege : IWachtWege, IDisposable
{
    private const float Feld = 0.1f, Platz = 0.4f;
    private readonly Rid _karte, _gebiet;
    private readonly NavigationMesh _netz;

    public WachtWege(WachtRaum r)
    {
        _netz = new NavigationMesh { CellSize = Feld, CellHeight = 0.1f, AgentRadius = Platz, AgentHeight = 1.8f, AgentMaxClimb = 0.1f };
        var quelle = new NavigationMeshSourceGeometryData3D();
        var (b, t) = (r.Breite, r.Tiefe);
        quelle.AddFaces([new(0, 0, 0), new(b, 0, 0), new(b, 0, t), new(0, 0, 0), new(b, 0, t), new(0, 0, t)], Transform3D.Identity);
        foreach (var k in r.Kaesten ?? [])
        {
            var (x0, z0, x1, z1) = (k[0] - 0.02f, k[1] - 0.02f, k[2] + 0.02f, k[3] + 0.02f);
            quelle.AddProjectedObstruction([new(x0, 0, z0), new(x1, 0, z0), new(x1, 0, z1), new(x0, 0, z1)], -0.5f, 2.5f, false);
        }
        foreach (var (ort, radius) in r.Kreise)
        {
            var ring = Enumerable.Range(0, 12).Select(i => new Vector3(ort.X + (MathF.Cos(i * MathF.Tau / 12) * radius * 1.03f), 0, ort.Y + (MathF.Sin(i * MathF.Tau / 12) * radius * 1.03f))).ToArray();
            quelle.AddProjectedObstruction(ring, -0.5f, 2.5f, false);
        }
        foreach (var k in r.Kloetze)
        {
            var g = k with { Halb = k.Halb + new NVec(0.02f) };
            quelle.AddProjectedObstruction([.. new[] { g.Ecke(-1, -1), g.Ecke(1, -1), g.Ecke(1, 1), g.Ecke(-1, 1) }.Select(e => new Vector3(e.X, 0, e.Y))], -0.5f, 2.5f, false);
        }
        NavigationServer3D.BakeFromSourceGeometryData(_netz, quelle);
        _karte = NavigationServer3D.MapCreate();
        NavigationServer3D.MapSetCellSize(_karte, Feld);
        NavigationServer3D.MapSetCellHeight(_karte, 0.1f);
        NavigationServer3D.MapSetActive(_karte, true);
        _gebiet = NavigationServer3D.RegionCreate();
        NavigationServer3D.RegionSetUseAsyncIterations(_gebiet, false);
        NavigationServer3D.MapSetUseAsyncIterations(_karte, false);
        NavigationServer3D.RegionSetMap(_gebiet, _karte);
        NavigationServer3D.RegionSetNavigationMesh(_gebiet, _netz);
    }

    public int Flaechen => _netz.GetPolygonCount();

    public IReadOnlyList<NVec> Weg(NVec von, NVec nach)
    {
        var p = NavigationServer3D.MapGetPath(_karte, new Vector3(von.X, 0, von.Y), new Vector3(nach.X, 0, nach.Y), true);
        return [.. p.Skip(1).Select(q => new NVec(q.X, q.Z))];
    }

    public void Dispose()
    {
        NavigationServer3D.FreeRid(_gebiet);
        NavigationServer3D.FreeRid(_karte);
        _netz.Dispose();
    }
}
