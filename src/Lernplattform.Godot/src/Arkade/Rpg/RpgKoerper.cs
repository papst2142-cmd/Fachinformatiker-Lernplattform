using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Rpg;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>
/// Eigene, einfache Koerper fuer Skelettkrieger, Daemonen und den Helden ohne App-Figur (Platzhalter bis zu den richtigen Modellen): kantige Formen starr an den Knochen
/// des Quaternius-Skeletts, ein Netz und ein Zeichenaufruf je Figur. Die Ecken-Deckung (Alpha) sagt, wie stark eine Stelle glueht.
/// </summary>
public static class RpgKoerper
{
    private sealed class Bau(Skeleton3D sk, Func<string, Mesh> teile)
    {
        private readonly List<Vector3> _p = [], _n = [];
        private readonly List<Color> _f = [];
        private readonly List<int> _b = [];
        private readonly List<float> _g = [];

        public Transform3D Ruhe(string k) => sk.GetBoneGlobalRest(Knochen(k));

        private int Knochen(string k) => sk.FindBone(k) is >= 0 and var i ? i : throw new InvalidOperationException("Knochen fehlt: " + k);

        private void Dreieck(int k, Vector3 a, Vector3 b, Vector3 c, Color fa, Color fb, Color fc)
        {
            // Godot zeichnet Vorderseiten im Uhrzeigersinn
            var n = (b - a).Cross(c - a);
            if (n.LengthSquared() < 1e-14f) { return; }
            n = n.Normalized();
            foreach (var (p, f) in new[] { (a, fa), (c, fc), (b, fb) })
            {
                _p.Add(p); _n.Add(n); _f.Add(f);
                _b.AddRange([k, 0, 0, 0]);
                _g.AddRange([1f, 0f, 0f, 0f]);
            }
        }

        /// <summary>Kantiges Rohr durch die Ringe (Mitte, Halbmasse quer und tief); die Enden sind geschlossen.</summary>
        public void Rohr(string knochen, (Vector3 Mitte, float Quer, float Tief, Color Farbe)[] ringe, int seiten = 6, Vector3? vorn = null)
        {
            var k = Knochen(knochen);
            var achse = (ringe[^1].Mitte - ringe[0].Mitte).Normalized();
            var tief = (vorn ?? Vector3.Back) - (achse * achse.Dot(vorn ?? Vector3.Back));
            tief = tief.LengthSquared() < 1e-4f ? achse.Cross(Vector3.Right).Normalized() : tief.Normalized();
            var quer = tief.Cross(achse).Normalized();
            if (achse.Cross(quer).Dot(tief) < 0) { quer = -quer; }
            Vector3 P(int r, int s)
            {
                var w = (s + 0.5f) * MathF.Tau / seiten;
                return ringe[r].Mitte + (quer * (MathF.Cos(w) * ringe[r].Quer)) + (tief * (MathF.Sin(w) * ringe[r].Tief));
            }
            for (var s = 0; s < seiten; s++)
            {
                for (var r = 0; r + 1 < ringe.Length; r++)
                {
                    var (f0, f1) = (ringe[r].Farbe, ringe[r + 1].Farbe);
                    Aussen(k, P(r, s), P(r, s + 1), P(r + 1, s + 1), f0, f0, f1, ringe[r].Mitte, ringe[r + 1].Mitte);
                    Aussen(k, P(r, s), P(r + 1, s + 1), P(r + 1, s), f0, f1, f1, ringe[r].Mitte, ringe[r + 1].Mitte);
                }
                Aussen(k, ringe[0].Mitte, P(0, s), P(0, s + 1), ringe[0].Farbe, ringe[0].Farbe, ringe[0].Farbe, ringe[^1].Mitte, ringe[^1].Mitte);
                Aussen(k, ringe[^1].Mitte, P(ringe.Length - 1, s), P(ringe.Length - 1, s + 1), ringe[^1].Farbe, ringe[^1].Farbe, ringe[^1].Farbe, ringe[0].Mitte, ringe[0].Mitte);
            }
        }

        /// <summary>Dreieck so drehen, dass es von der Mitte weg zeigt.</summary>
        private void Aussen(int k, Vector3 a, Vector3 b, Vector3 c, Color fa, Color fb, Color fc, Vector3 m0, Vector3 m1)
        {
            var weg = ((a + b + c) / 3f) - ((m0 + m1) / 2f);
            if ((b - a).Cross(c - a).Dot(weg) >= 0) { Dreieck(k, a, b, c, fa, fb, fc); } else { Dreieck(k, a, c, b, fa, fc, fb); }
        }

        /// <summary>Glied von Knochen zu Knochen mit Bauch in der Mitte.</summary>
        public void Glied(string von, string nach, float r0, float r1, float r2, Color f0, Color f2, float ueber = 0.02f)
        {
            var (a, b) = (Ruhe(von).Origin, Ruhe(nach).Origin);
            var d = (b - a).Normalized();
            Rohr(von, [(a - (d * ueber), r0 * 0.8f, r0 * 0.8f, f0), (a.Lerp(b, 0.3f), r1, r1, f0.Lerp(f2, 0.3f)), (b + (d * ueber), r2, r2, f2)]);
        }

        public void Kugel(string knochen, Vector3 mitte, float r, Color f) =>
            Rohr(knochen, [(mitte - new Vector3(0, r, 0), r * 0.35f, r * 0.35f, f), (mitte - new Vector3(0, r * 0.3f, 0), r, r, f), (mitte + new Vector3(0, r * 0.45f, 0), r * 0.9f, r * 0.9f, f), (mitte + new Vector3(0, r, 0), r * 0.35f, r * 0.35f, f)]);

        /// <summary>Ein Bauteil des Pakets (Hoerner, Stacheln) fest an den Knochen setzen, Lage im Raum der stehenden Figur.</summary>
        public void Teil(string knochen, string name, Vector3 ort, float groesse) => Fest(knochen, teile(name), new Transform3D(Basis.FromScale(Vector3.One * groesse), ort));

        public void Fest(string knochen, Mesh netz, Transform3D lage)
        {
            var k = Knochen(knochen);
            var ar = netz.SurfaceGetArrays(0);
            var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var n = (Vector3[])ar[(int)Mesh.ArrayType.Normal];
            var f = (Color[])ar[(int)Mesh.ArrayType.Color];
            var idx = ar[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? Enumerable.Range(0, p.Length).ToArray() : (int[])ar[(int)Mesh.ArrayType.Index];
            foreach (var i in idx)
            {
                _p.Add(lage * p[i]); _n.Add((lage.Basis * n[i]).Normalized()); _f.Add(new Color(f[i], 0f));
                _b.AddRange([k, 0, 0, 0]);
                _g.AddRange([1f, 0f, 0f, 0f]);
            }
        }

        public ArrayMesh Fertig()
        {
            var ar = new Godot.Collections.Array();
            ar.Resize((int)Mesh.ArrayType.Max);
            ar[(int)Mesh.ArrayType.Vertex] = _p.ToArray();
            ar[(int)Mesh.ArrayType.Normal] = _n.ToArray();
            ar[(int)Mesh.ArrayType.Color] = _f.ToArray();
            ar[(int)Mesh.ArrayType.Bones] = _b.ToArray();
            ar[(int)Mesh.ArrayType.Weights] = _g.ToArray();
            var m = new ArrayMesh();
            m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar);
            return m;
        }
    }

    /// <summary>Griff des Schwerts (Quaternius, unveraendert, dort 5,5 m lang) in der rechten Hand: Klinge zur Daumenseite, Schneide in Schlagrichtung.</summary>
    private static readonly Transform3D SchwertInHand = new(new Basis(Vector3.Up, Vector3.Back, Vector3.Right).Scaled(Vector3.One * 0.19f), new Vector3(-0.03f, 0.095f, 0.03f));

    public static ArrayMesh Bauen(WesenArt art, Skeleton3D sk, Func<string, Mesh> teile, Mesh schwert)
    {
        var b = new Bau(sk, teile);
        switch (art)
        {
            case WesenArt.Held: Held(b); break;
            case WesenArt.Krieger: Krieger(b); b.Fest("hand_r", schwert, b.Ruhe("hand_r") * SchwertInHand); break;
            case WesenArt.Aschling: Daemon(b, false); break;
            case WesenArt.Seelenfresser: Daemon(b, true); break;
            default: throw new ArgumentOutOfRangeException(nameof(art), art, "kein eigener Koerper");
        }
        return b.Fertig();
    }

    private static readonly string[] Seiten = ["_l", "_r"];

    /// <summary>Laternenwaechter mit Kapuze und Umhang, solange die App keine Figur mitgibt.</summary>
    private static void Held(Bau b)
    {
        var stoff = new Color(0.30f, 0.42f, 0.24f, 0f);
        var tief = new Color(0.17f, 0.25f, 0.16f, 0f);
        var leder = new Color(0.50f, 0.32f, 0.18f, 0f);
        var hose = new Color(0.27f, 0.22f, 0.20f, 0f);
        var gold = new Color(0.86f, 0.62f, 0.26f, 0.12f);
        var haut = new Color(0.86f, 0.66f, 0.52f, 0f);
        foreach (var s in Seiten)
        {
            b.Glied("upperarm" + s, "lowerarm" + s, 0.075f, 0.068f, 0.056f, stoff, tief);
            b.Glied("lowerarm" + s, "hand" + s, 0.055f, 0.058f, 0.044f, leder, leder.Darkened(0.2f));
            b.Glied("thigh" + s, "calf" + s, 0.092f, 0.084f, 0.064f, hose, hose);
            b.Glied("calf" + s, "foot" + s, 0.068f, 0.074f, 0.056f, leder, leder.Darkened(0.25f));
            Hand(b, s, 0.046f, haut, haut);
            Fuss(b, s, 0.056f, leder.Darkened(0.35f));
            b.Kugel("upperarm" + s, b.Ruhe("upperarm" + s).Origin + new Vector3(0, 0.01f, 0), 0.095f, stoff);
        }
        var (becken, brust, hals, kopf) = (b.Ruhe("pelvis").Origin, b.Ruhe("spine_03").Origin, b.Ruhe("neck_01").Origin, b.Ruhe("Head").Origin);
        // Rock des Wamses, Guertel, Brust
        b.Rohr("pelvis", [(becken + new Vector3(0, -0.24f, 0), 0.215f, 0.18f, tief), (becken + new Vector3(0, -0.02f, 0), 0.165f, 0.125f, stoff), (becken + new Vector3(0, 0.08f, 0), 0.145f, 0.11f, stoff)], 8);
        b.Rohr("spine_01", [(becken + new Vector3(0, 0.04f, 0), 0.155f, 0.122f, leder), (becken + new Vector3(0, 0.11f, 0), 0.155f, 0.122f, leder)], 8);
        b.Rohr("spine_01", [(becken + new Vector3(0, 0.05f, 0.115f), 0.03f, 0.018f, gold), (becken + new Vector3(0, 0.10f, 0.115f), 0.03f, 0.018f, gold)], 4);
        b.Rohr("spine_02", [(becken + new Vector3(0, 0.08f, 0), 0.140f, 0.108f, stoff), (brust, 0.170f, 0.122f, stoff)], 8);
        b.Rohr("spine_03", [(brust + new Vector3(0, -0.02f, 0), 0.170f, 0.122f, stoff), (brust + new Vector3(0, 0.12f, 0), 0.190f, 0.130f, stoff), (hals + new Vector3(0, 0.03f, 0), 0.095f, 0.085f, tief)], 8);
        // Umhang: zwei Bahnen am Ruecken, Kragen
        b.Rohr("spine_03", [(hals + new Vector3(0, 0.02f, -0.07f), 0.13f, 0.05f, tief), (brust + new Vector3(0, 0f, -0.15f), 0.21f, 0.03f, stoff), (becken + new Vector3(0, 0.02f, -0.19f), 0.24f, 0.022f, tief)], 6);
        b.Rohr("pelvis", [(becken + new Vector3(0, 0.05f, -0.185f), 0.235f, 0.022f, tief), (becken + new Vector3(0, -0.42f, -0.26f), 0.27f, 0.016f, tief.Darkened(0.3f))], 6);
        b.Glied("neck_01", "Head", 0.05f, 0.05f, 0.05f, haut, haut);
        // Gesicht und Kapuze
        b.Rohr("Head", [(kopf + new Vector3(0, -0.01f, 0.035f), 0.05f, 0.05f, haut), (kopf + new Vector3(0, 0.08f, 0.035f), 0.078f, 0.075f, haut), (kopf + new Vector3(0, 0.17f, 0.02f), 0.07f, 0.07f, haut)], 8);
        b.Rohr("Head", [(kopf + new Vector3(0, -0.07f, -0.045f), 0.125f, 0.09f, tief), (kopf + new Vector3(0, 0.08f, -0.035f), 0.125f, 0.105f, stoff), (kopf + new Vector3(0, 0.19f, -0.005f), 0.115f, 0.118f, stoff), (kopf + new Vector3(0, 0.265f, -0.045f), 0.045f, 0.06f, stoff)], 8);
        b.Rohr("Head", [(kopf + new Vector3(0, 0.165f, 0.075f), 0.095f, 0.03f, tief), (kopf + new Vector3(0, 0.225f, 0.045f), 0.075f, 0.05f, stoff)], 6);
        foreach (var s in new[] { -1, 1 }) { b.Kugel("Head", kopf + new Vector3(s * 0.032f, 0.095f, 0.102f), 0.012f, new Color(0.12f, 0.10f, 0.10f, 0f)); }
    }

    /// <summary>Skelettkrieger: duenne helle Knochen, seelengruenes Leuchten in Brust und Augen, verrosteter Helm.</summary>
    private static void Krieger(Bau b)
    {
        var bein = new Color(0.80f, 0.86f, 0.78f, 0.10f);
        var dunkel = new Color(0.42f, 0.52f, 0.50f, 0.05f);
        var seele = new Color(0.30f, 1.0f, 0.85f, 1f);
        var eisen = new Color(0.30f, 0.27f, 0.27f, 0f);
        foreach (var s in Seiten)
        {
            b.Glied("upperarm" + s, "lowerarm" + s, 0.045f, 0.026f, 0.036f, bein, bein);
            b.Glied("lowerarm" + s, "hand" + s, 0.038f, 0.024f, 0.028f, bein, dunkel);
            b.Glied("thigh" + s, "calf" + s, 0.055f, 0.034f, 0.046f, bein, bein);
            b.Glied("calf" + s, "foot" + s, 0.048f, 0.030f, 0.032f, bein, dunkel);
            Hand(b, s, 0.040f, bein, dunkel);
            Fuss(b, s, 0.042f, dunkel);
            // Schulterplatte
            var o = b.Ruhe("upperarm" + s).Origin;
            b.Kugel("upperarm" + s, o + new Vector3(0, 0.025f, 0), 0.078f, eisen);
        }
        var (becken, hals) = (b.Ruhe("pelvis").Origin, b.Ruhe("neck_01").Origin);
        b.Rohr("pelvis", [(becken + new Vector3(0, -0.06f, 0), 0.085f, 0.06f, dunkel), (becken + new Vector3(0, 0.03f, 0), 0.135f, 0.085f, bein), (becken + new Vector3(0, 0.08f, 0), 0.07f, 0.05f, dunkel)]);
        b.Glied("spine_01", "spine_03", 0.035f, 0.032f, 0.034f, bein, bein);
        // Brustkorb: drei Rippenringe um einen leuchtenden Kern
        var brust = b.Ruhe("spine_03").Origin;
        for (var i = 0; i < 4; i++)
        {
            var y = brust.Y - 0.07f + (i * 0.075f);
            var (q, t) = (0.125f + (0.018f * i) - (i == 3 ? 0.03f : 0f), 0.088f + (0.008f * i));
            b.Rohr("spine_03", [(new Vector3(0, y, brust.Z + 0.015f), q, t, dunkel), (new Vector3(0, y + 0.022f, brust.Z + 0.02f), q * 1.06f, t * 1.08f, bein), (new Vector3(0, y + 0.044f, brust.Z + 0.015f), q, t, bein)], 8);
        }
        b.Kugel("spine_03", brust + new Vector3(0, 0.06f, 0.035f), 0.098f, seele);
        b.Glied("neck_01", "Head", 0.03f, 0.03f, 0.03f, bein, bein);
        Kopf(b, hals, bein, seele, 1f, kiefer: true);
        var kopf = b.Ruhe("Head").Origin;
        b.Rohr("Head", [(kopf + new Vector3(0, 0.135f, -0.005f), 0.112f, 0.125f, eisen), (kopf + new Vector3(0, 0.19f, -0.01f), 0.105f, 0.118f, eisen), (kopf + new Vector3(0, 0.245f, -0.015f), 0.06f, 0.07f, eisen.Lightened(0.15f)), (kopf + new Vector3(0, 0.29f, -0.015f), 0.01f, 0.01f, eisen.Lightened(0.3f))], 8);
    }

    /// <summary>Daemon: verkohlte Haut mit Glut in den Gelenken; der Seelenfresser ist breit, hat grosse Hoerner, Stacheln und ein gruen leuchtendes Maul.</summary>
    private static void Daemon(Bau b, bool gross)
    {
        var d = gross ? 1.45f : 1.12f;
        var haut = gross ? new Color(0.30f, 0.20f, 0.36f, 0f) : new Color(0.46f, 0.16f, 0.13f, 0.02f);
        var kohle = gross ? new Color(0.15f, 0.10f, 0.19f, 0f) : new Color(0.17f, 0.08f, 0.08f, 0f);
        var glut = gross ? new Color(0.78f, 0.34f, 1.0f, 0.75f) : new Color(1.0f, 0.40f, 0.10f, 0.9f);
        var augen = gross ? new Color(0.35f, 1.0f, 0.8f, 1f) : new Color(1.0f, 0.80f, 0.25f, 1f);
        foreach (var s in Seiten)
        {
            b.Glied("upperarm" + s, "lowerarm" + s, 0.070f * d, 0.062f * d, 0.045f * d, haut, kohle);
            b.Glied("lowerarm" + s, "hand" + s, 0.050f * d, 0.062f * d, 0.050f * d, haut, kohle);
            b.Glied("thigh" + s, "calf" + s, 0.095f * d, 0.088f * d, 0.060f * d, haut, kohle);
            b.Glied("calf" + s, "foot" + s, 0.062f * d, 0.066f * d, 0.045f * d, haut, kohle);
            // Glut blitzt nur in den Gelenken hervor
            b.Kugel("lowerarm" + s, b.Ruhe("lowerarm" + s).Origin, 0.052f * d, glut);
            b.Kugel("calf" + s, b.Ruhe("calf" + s).Origin, 0.068f * d, glut);
            Hand(b, s, 0.058f * d, kohle, glut with { A = 0.5f });
            Fuss(b, s, 0.055f * d, kohle);
            b.Kugel("upperarm" + s, b.Ruhe("upperarm" + s).Origin + new Vector3(0, 0.01f, 0), (gross ? 0.135f : 0.088f) * (gross ? 1.05f : 1f), haut);
        }
        var becken = b.Ruhe("pelvis").Origin;
        b.Rohr("pelvis", [(becken + new Vector3(0, -0.10f, 0), 0.10f * d, 0.085f * d, kohle), (becken + new Vector3(0, 0.02f, 0), 0.155f * d, 0.115f * d, kohle), (becken + new Vector3(0, 0.12f, 0), 0.125f * d, 0.10f * d, haut)], 8);
        var (mitte, brust, hals) = (b.Ruhe("spine_02").Origin, b.Ruhe("spine_03").Origin, b.Ruhe("neck_01").Origin);
        b.Rohr("spine_02", [(mitte + new Vector3(0, -0.09f, 0.0f), 0.12f * d, 0.095f * d, haut), (mitte + new Vector3(0, 0.0f, 0.01f), (gross ? 0.175f : 0.125f) * d, (gross ? 0.17f : 0.10f) * d, haut), (mitte + new Vector3(0, 0.11f, 0), 0.14f * d, 0.11f * d, haut)], 8);
        b.Rohr("spine_03", [(brust + new Vector3(0, -0.04f, 0), 0.15f * d, 0.11f * d, haut), (brust + new Vector3(0, 0.11f, 0.01f), 0.20f * d, 0.14f * d, haut), (hals + new Vector3(0, 0.02f, 0), 0.10f * d, 0.085f * d, kohle)], 8);
        // Glutriss auf der Brust
        b.Rohr("spine_03", [(brust + new Vector3(0, -0.02f, 0.105f * d), 0.012f, 0.03f, glut), (brust + new Vector3(0, 0.08f, 0.13f * d), 0.045f * d, 0.03f, glut), (brust + new Vector3(0, 0.17f, 0.105f * d), 0.010f, 0.03f, glut)], 4);
        b.Glied("neck_01", "Head", 0.062f * d, 0.060f * d, 0.055f * d, kohle, kohle);
        Kopf(b, hals, haut, augen, gross ? 1.28f : 1.22f, kiefer: gross);
        var kopf = b.Ruhe("Head").Origin;
        b.Teil("Head", gross ? "hoerner_gross" : "hoerner_klein", kopf + new Vector3(0, gross ? 0.20f : 0.21f, 0.01f), gross ? 1.25f : 1.35f);
        if (gross)
        {
            b.Teil("spine_03", "stacheln", brust + new Vector3(0, 0.05f, -0.13f * d), 1.15f);
            // Maul: hier verschwinden die Seelen
            b.Rohr("Head", [(kopf + new Vector3(0, 0.015f, 0.115f), 0.055f, 0.03f, augen), (kopf + new Vector3(0, 0.050f, 0.135f), 0.075f, 0.03f, augen), (kopf + new Vector3(0, 0.080f, 0.120f), 0.045f, 0.03f, augen)], 6);
        }
    }

    private static void Kopf(Bau b, Vector3 hals, Color f, Color augen, float g, bool kiefer)
    {
        var k = b.Ruhe("Head").Origin;
        Vector3 V(float x, float y, float z) => k + (new Vector3(x, y, z) * g);
        b.Rohr("Head", [(V(0, 0.045f, 0.005f), 0.062f * g, 0.075f * g, f), (V(0, 0.105f, 0.012f), 0.088f * g, 0.100f * g, f), (V(0, 0.170f, 0.0f), 0.092f * g, 0.108f * g, f), (V(0, 0.228f, -0.01f), 0.050f * g, 0.065f * g, f)], 8);
        if (kiefer) { b.Rohr("Head", [(V(0, -0.012f, 0.045f), 0.036f * g, 0.040f * g, f.Darkened(0.25f)), (V(0, 0.040f, 0.040f), 0.055f * g, 0.060f * g, f.Darkened(0.1f))], 6); }
        foreach (var s in new[] { -1, 1 }) { b.Kugel("Head", V(s * 0.038f, 0.112f, 0.092f), 0.021f * g, augen); }
    }

    private static void Hand(Bau b, string s, float r, Color f, Color spitze)
    {
        var (h, m) = (b.Ruhe("hand" + s).Origin, b.Ruhe("middle_01" + s).Origin);
        var d = (m - h).Normalized();
        b.Rohr("hand" + s, [(h, r * 0.7f, r * 0.6f, f), (m, r, r * 0.6f, f), (m + (d * r * 1.7f), r * 0.55f, r * 0.45f, spitze)]);
    }

    private static void Fuss(Bau b, string s, float r, Color f)
    {
        var (h, m) = (b.Ruhe("foot" + s).Origin, b.Ruhe("ball" + s).Origin);
        var vorn = new Vector3(m.X - h.X, 0, m.Z - h.Z).Normalized();
        var unten = new Vector3(h.X, r * 0.75f, h.Z);
        b.Rohr("foot" + s, [(unten - (vorn * r), r * 0.8f, r * 0.7f, f), (unten + (vorn * r * 1.2f), r, r * 0.75f, f), (new Vector3(m.X, r * 0.5f, m.Z) + (vorn * r * 1.4f), r * 0.8f, r * 0.45f, f)], 6, Vector3.Up);
    }
}
