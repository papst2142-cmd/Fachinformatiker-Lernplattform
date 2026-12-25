using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Eigene Gestalt der drei Bosse (Weisung ARK-46 Fund 1: jeder Boss auf Anhieb erkennbar), selbst gebaut, keine fremden Modelle.
/// <list type="bullet">
/// <item>Gloeckner: Moench in zerrissener Kutte mit Kapuze und Strickguertel, die Glocke haengt am Seil in seiner Faust.</item>
/// <item>Donnerfuerst: breite eiserne Schulterstuecke mit Dornen, Brustpanzer, zerrissener Umhang, die Dornenkrone sitzt fest auf dem Kopf.</item>
/// <item>Gefallener Engel: hager, langes zerschlissenes Gewand, Fluegel aus dicken Schwungfedern auf einem Fluegelknochen, der gebrochene
/// Heiligenschein steckt auf einem Stab am Hinterkopf.</item>
/// </list>
/// Kleidung, Ruestung, Krone und Schein sind ein Netz, das an den Knochen der Figur haengt (Godots Skin aus der Ruhelage): es bewegt sich mit,
/// ohne zu schweben, und kostet einen Zeichenaufruf. Glocke und Fluegel sind je ein eigenes Netz, weil sie pendeln bzw. schlagen.
/// Farbe a = Leuchten (Stoff <c>WachtBild.SchmuckShader</c>).
/// </summary>
public static class WachtBossGestalt
{
    /// <summary>Hoehe des Kopfknochens im Modell der Aschlinge (Meter in der Ruhelage); alle Masse unten sind in diesen Metern.</summary>
    private const float KopfHoehe = 1.569f;

    /// <summary>Glocke: Seil von der Faust bis zur Krone der Glocke, dann die Glocke (Meter in der Welt).</summary>
    public const float Seil = 0.32f, GlockeHoch = 0.8f, GlockeRand = 0.37f;

    private static readonly Color KuttenStoff = new(0.13f, 0.095f, 0.07f, 0), KutteDunkel = new(0.085f, 0.065f, 0.05f, 0), Hanf = new(0.55f, 0.45f, 0.28f, 0),
        Eisen = new(0.22f, 0.22f, 0.26f, 0), EisenHell = new(0.34f, 0.35f, 0.40f, 0), Blitz = new(0.45f, 0.70f, 1.0f, 1.0f), Umhang = new(0.05f, 0.07f, 0.19f, 0),
        GewandStoff = new(0.62f, 0.58f, 0.52f, 0), Gold = new(1.0f, 0.78f, 0.38f, 0.9f), Russ = new(0.16f, 0.15f, 0.15f, 0), Knochen = new(0.42f, 0.38f, 0.34f, 0);

    /// <summary>Ein Dreieck mit Farbe und Knochen je Ecke; <see cref="Netz"/> macht daraus ein Godot-Netz.</summary>
    private sealed class Former
    {
        private readonly List<(Vector3 P, Color C, int K, float M)> _ecken = [];
        private readonly Func<Vector3, Vector3> _ort;

        public Former(Func<Vector3, Vector3> ort) => _ort = ort;

        public int Knochen { get; set; }

        /// <summary>Haengt eine Ecke unterhalb dieser Hoehe an <see cref="KnochenUnten"/> (Umhang: oben an der Brust, unten am Becken, so faellt er senkrecht).</summary>
        public float Grenze { get; set; } = float.NegativeInfinity;
        public int KnochenUnten { get; set; }

        /// <summary>0 = Stoff, bis 1 = Metall (Glanz); geht als UV.x in den Stoff.</summary>
        public float Metall { get; set; }

        public void Dreieck(Color c, Vector3 a, Vector3 b, Vector3 d)
        {
            foreach (var p in new[] { a, b, d }) { _ecken.Add((_ort(p), c, p.Y < Grenze ? KnochenUnten : Knochen, Metall)); }
        }

        public void Viereck(Color c, Vector3 a, Vector3 b, Vector3 d, Vector3 e)
        {
            Dreieck(c, a, b, d);
            Dreieck(c, a, d, e);
        }

        /// <summary>Drehkoerper um die senkrechte Achse durch <paramref name="mitte"/>, Umriss (Radius, Hoehe); nur zwischen den Winkeln (Grad, 90 = vorn).</summary>
        public void Drehen((float R, float Y)[] umriss, Vector3 mitte, int teile, Func<int, Color> farbe, float von = 0, float bis = 360, float oval = 1, float falten = 0)
        {
            for (var k = 0; k < umriss.Length - 1; k++)
            {
                for (var i = 0; i < teile; i++)
                {
                    var (w0, w1) = (Mathf.DegToRad(von + ((bis - von) * i / teile)), Mathf.DegToRad(von + ((bis - von) * (i + 1) / teile)));
                    // oval = Tiefe durch Breite; Falten: der Rand wellt sich nach unten hin staerker (Stoff faellt in Falten)
                    Vector3 P(int ring, float w)
                    {
                        var r = umriss[ring].R * (1 + (falten * (ring / (float)(umriss.Length - 1)) * MathF.Sin(w * 7)));
                        return mitte + new Vector3(MathF.Cos(w) * r, umriss[ring].Y, MathF.Sin(w) * r * oval);
                    }
                    Viereck(farbe(k), P(k, w0), P(k + 1, w0), P(k + 1, w1), P(k, w1));
                }
            }
        }

        /// <summary>Kasten aus Mitte und drei halben Kanten.</summary>
        public void Kasten(Color c, Vector3 m, Vector3 x, Vector3 y, Vector3 z)
        {
            Vector3 E(int i, int j, int k) => m + (x * i) + (y * j) + (z * k);
            Viereck(c, E(-1, -1, 1), E(1, -1, 1), E(1, 1, 1), E(-1, 1, 1));
            Viereck(c, E(1, -1, -1), E(-1, -1, -1), E(-1, 1, -1), E(1, 1, -1));
            Viereck(c, E(-1, 1, 1), E(1, 1, 1), E(1, 1, -1), E(-1, 1, -1));
            Viereck(c, E(-1, -1, -1), E(1, -1, -1), E(1, -1, 1), E(-1, -1, 1));
            Viereck(c, E(1, -1, 1), E(1, -1, -1), E(1, 1, -1), E(1, 1, 1));
            Viereck(c, E(-1, -1, -1), E(-1, -1, 1), E(-1, 1, 1), E(-1, 1, -1));
        }

        /// <summary>Stab (sechseckig) von a nach b.</summary>
        public void Stab(Color c, Vector3 a, Vector3 b, float r, int teile = 6)
        {
            var achse = (b - a).Normalized();
            var q = MathF.Abs(achse.Y) > 0.9f ? Vector3.Right : Vector3.Up;
            var u = achse.Cross(q).Normalized() * r;
            var v = achse.Cross(u).Normalized() * r;
            for (var i = 0; i < teile; i++)
            {
                var (w0, w1) = (i * MathF.Tau / teile, (i + 1) * MathF.Tau / teile);
                Vector3 R(float w) => (u * MathF.Cos(w)) + (v * MathF.Sin(w));
                Viereck(c, a + R(w0), b + R(w0), b + R(w1), a + R(w1));
            }
        }

        /// <summary>Spitze (Kegel) von einem Kreis um <paramref name="fuss"/> zur <paramref name="spitze"/>.</summary>
        public void Dorn(Color c, Vector3 fuss, Vector3 spitze, float r, int teile = 5)
        {
            var achse = (spitze - fuss).Normalized();
            var q = MathF.Abs(achse.Y) > 0.9f ? Vector3.Right : Vector3.Up;
            var u = achse.Cross(q).Normalized() * r;
            var v = achse.Cross(u).Normalized() * r;
            for (var i = 0; i < teile; i++)
            {
                var (w0, w1) = (i * MathF.Tau / teile, (i + 1) * MathF.Tau / teile);
                Dreieck(c, fuss + (u * MathF.Cos(w0)) + (v * MathF.Sin(w0)), spitze, fuss + (u * MathF.Cos(w1)) + (v * MathF.Sin(w1)));
            }
        }

        /// <summary>Ring (Wulst) um <paramref name="mitte"/> mit der Achse <paramref name="achse"/>, nur von <paramref name="von"/> bis <paramref name="bis"/> (Bogenmass).</summary>
        public void Wulst(Color c, Vector3 mitte, Vector3 achse, float gross, float klein, float von = 0, float bis = MathF.Tau, int teile = 24, int rund = 6)
        {
            achse = achse.Normalized();
            var q = MathF.Abs(achse.Y) > 0.9f ? Vector3.Right : Vector3.Up;
            var u = achse.Cross(q).Normalized();
            var v = achse.Cross(u).Normalized();
            Vector3 P(float w, float s)
            {
                var aus = (u * MathF.Cos(w)) + (v * MathF.Sin(w));
                return mitte + (aus * (gross + (klein * MathF.Cos(s)))) + (achse * (klein * MathF.Sin(s)));
            }
            for (var i = 0; i < teile; i++)
            {
                var (w0, w1) = (von + ((bis - von) * i / teile), von + ((bis - von) * (i + 1) / teile));
                for (var k = 0; k < rund; k++)
                {
                    var (s0, s1) = (k * MathF.Tau / rund, (k + 1) * MathF.Tau / rund);
                    Viereck(c, P(w0, s0), P(w1, s0), P(w1, s1), P(w0, s1));
                }
            }
        }

        /// <summary>Feder mit Dicke: Blatt mit sechs Ecken von <paramref name="wurzel"/> zur <paramref name="spitze"/>, quer so breit, oben und unten je eine Flaeche, rundum geschlossen.</summary>
        public void Feder(Color flaeche, Color kiel, Vector3 wurzel, Vector3 spitze, Vector3 quer, Vector3 dicke)
        {
            Vector3 L(float t, float q) => wurzel.Lerp(spitze, t) + (quer * q);
            Vector3[] rand = [wurzel, L(0.18f, 0.7f), L(0.6f, 1f), spitze, L(0.6f, -1f), L(0.18f, -0.7f)];
            var mitte = L(0.45f, 0);
            foreach (var s in new[] { 0.5f, -0.5f })
            {
                for (var i = 0; i < rand.Length; i++) { Dreieck(flaeche, mitte + (dicke * s), rand[i] + (dicke * s), rand[(i + 1) % rand.Length] + (dicke * s)); }
            }
            for (var i = 0; i < rand.Length; i++)
            {
                var (a, b) = (rand[i], rand[(i + 1) % rand.Length]);
                Viereck(flaeche, a + (dicke * 0.5f), b + (dicke * 0.5f), b - (dicke * 0.5f), a - (dicke * 0.5f));
            }
            // der Kiel als Lichtstreifen auf beiden Seiten
            var k = quer * 0.08f;
            Dreieck(kiel, wurzel - k + (dicke * 0.55f), wurzel + k + (dicke * 0.55f), spitze + (dicke * 0.55f));
            Dreieck(kiel, wurzel + k - (dicke * 0.55f), wurzel - k - (dicke * 0.55f), spitze - (dicke * 0.55f));
        }

        /// <summary>Zerrissener Saum: Zacken nach unten an einem Ring.</summary>
        public void Saum(Color c, Vector3 mitte, float r, float y, float lang, int zacken, float von = 0, float bis = 360, float falten = 0)
        {
            for (var i = 0; i < zacken; i++)
            {
                var (w0, w1) = (Mathf.DegToRad(von + ((bis - von) * i / zacken)), Mathf.DegToRad(von + ((bis - von) * (i + 1) / zacken)));
                var wm = (w0 + w1) / 2;
                var l = lang * (0.55f + (0.45f * MathF.Abs(MathF.Sin(i * 2.3f))));
                float R(float w) => r * (1 + (falten * MathF.Sin(w * 7)));
                Dreieck(c, mitte + new Vector3(MathF.Cos(w0) * R(w0), y, MathF.Sin(w0) * R(w0)), mitte + new Vector3(MathF.Cos(wm) * R(wm) * 1.03f, y - l, MathF.Sin(wm) * R(wm) * 1.03f),
                    mitte + new Vector3(MathF.Cos(w1) * R(w1), y, MathF.Sin(w1) * R(w1)));
            }
        }

        /// <summary>Netz ohne Knochen (Glocke, Fluegel).</summary>
        public ArrayMesh Netz() => Netz(false);

        public ArrayMesh Netz(bool mitKnochen)
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            if (mitKnochen) { st.SetSkinWeightCount(SurfaceTool.SkinWeightCount.Skin4Weights); }
            foreach (var (p, c, k, m) in _ecken)
            {
                st.SetColor(c);
                st.SetUV(new Vector2(m, 0));
                if (mitKnochen)
                {
                    st.SetBones([k, 0, 0, 0]);
                    st.SetWeights([1, 0, 0, 0]);
                }
                st.AddVertex(p);
            }
            st.GenerateNormals();
            return st.Commit();
        }
    }

    /// <summary>
    /// Kleidung, Ruestung, Krone und Schein als Netz an den Knochen. Masse in den Metern des Modells (Kopfknochen 1,569 m hoch, x links, y oben, z vorn);
    /// umgerechnet ueber die Ruhelage des Skeletts, damit es auch dann stimmt, wenn Godot das Skelett anders liegen hat.
    /// </summary>
    public static ArrayMesh Kleid(WachtBossArt art, Skeleton3D sk)
    {
        Vector3 Rest(string knochen) => sk.GetBoneGlobalRest(sk.FindBone(knochen)).Origin;
        var (wurzel, kopf) = (Rest("root"), Rest("Head"));
        var oben = (kopf - wurzel).Normalized();
        var links = (Rest("hand_l") - Rest("hand_r")).Normalized();
        var vorn = links.Cross(oben).Normalized();
        var mass = (kopf - wurzel).Length() / KopfHoehe;
        var f = new Former(p => wurzel + (((links * p.X) + (oben * p.Y) + (vorn * p.Z)) * mass));
        int K(string knochen) => sk.FindBone(knochen);
        switch (art)
        {
            case WachtBossArt.Gloeckner: Kutte(f, K); break;
            case WachtBossArt.Donnerfuerst: Ruestung(f, K); break;
            default: Gewand(f, K); break;
        }
        return f.Netz(true);
    }

    private static void Kutte(Former f, Func<string, int> k)
    {
        // Kutte vom Becken bis zur Brust, unten weit, in Falten und zerrissen; der obere Teil folgt dem Oberkoerper, damit sie beim Vorbeugen geschlossen bleibt
        (f.Knochen, f.Grenze, f.KnochenUnten) = (k("spine_02"), 1.0f, k("pelvis"));
        var mitte = new Vector3(0, 0, -0.01f);
        (float, float)[] rock = [(0.15f, 1.36f), (0.19f, 1.24f), (0.17f, 1.10f), (0.19f, 0.98f), (0.22f, 0.78f), (0.25f, 0.55f), (0.28f, 0.32f), (0.30f, 0.15f)];
        f.Drehen(rock, mitte, 28, i => i % 2 == 0 ? KuttenStoff : KutteDunkel, oval: 0.85f, falten: 0.09f);
        f.Saum(KutteDunkel, mitte, 0.30f, 0.15f, 0.10f, 28, falten: 0.09f);
        (f.Grenze, f.KnochenUnten) = (float.NegativeInfinity, 0);
        f.Knochen = k("pelvis");
        // Strick um den Bauch, ein Ende haengt vorn herab
        f.Wulst(Hanf, new Vector3(0, 1.0f, -0.01f), Vector3.Up, 0.19f, 0.022f);
        f.Stab(Hanf, new Vector3(0.06f, 0.99f, 0.16f), new Vector3(0.09f, 0.62f, 0.20f), 0.018f);
        f.Dorn(Hanf, new Vector3(0.09f, 0.66f, 0.20f), new Vector3(0.095f, 0.56f, 0.205f), 0.03f);
        // kurzer Schulterumhang am Hals, ueber Schultern und Brust
        f.Knochen = k("neck_01");
        (float, float)[] umhang = [(0.13f, 1.53f), (0.20f, 1.47f), (0.26f, 1.38f), (0.28f, 1.30f)];
        f.Drehen(umhang, new Vector3(0, 0, -0.02f), 20, _ => KuttenStoff, oval: 0.8f, falten: 0.06f);
        f.Saum(KuttenStoff, new Vector3(0, 0, -0.02f), 0.28f, 1.30f, 0.07f, 20, falten: 0.06f);
        // Kapuze um den Schaedel (er ist 0,26 m breit und 0,36 m tief): vorn offen, hinten ein Zipfel
        f.Knochen = k("Head");
        (float, float)[] kapuze = [(0.17f, 1.52f), (0.18f, 1.64f), (0.175f, 1.76f), (0.15f, 1.86f), (0.10f, 1.93f), (0.0f, 1.965f)];
        var km = new Vector3(0, 0, -0.01f);
        f.Drehen(kapuze, km, 18, _ => KutteDunkel, 125, 415, oval: 1.15f);
        f.Dreieck(KutteDunkel, new Vector3(-0.09f, 1.90f, -0.15f), new Vector3(0.09f, 1.90f, -0.15f), new Vector3(0, 1.66f, -0.38f));
        f.Dreieck(KutteDunkel, new Vector3(0, 1.95f, -0.07f), new Vector3(-0.09f, 1.90f, -0.15f), new Vector3(0, 1.66f, -0.38f));
        f.Dreieck(KutteDunkel, new Vector3(0, 1.95f, -0.07f), new Vector3(0, 1.66f, -0.38f), new Vector3(0.09f, 1.90f, -0.15f));
    }

    private static void Ruestung(Former f, Func<string, int> k)
    {
        // Schulterstuecke aus zwei Platten mit drei Dornen, deren Spitzen blau gluehen
        f.Metall = 0.6f;
        foreach (var (seite, knochen) in new[] { (1f, "upperarm_l"), (-1f, "upperarm_r") })
        {
            f.Knochen = k(knochen);
            var m = new Vector3(0.25f * seite, 0, -0.05f);
            (float, float)[] platte = [(0.19f, 1.37f), (0.185f, 1.44f), (0.15f, 1.50f), (0.07f, 1.545f), (0.0f, 1.555f)];
            f.Drehen(platte, m, 14, i => i == 0 ? EisenHell : Eisen, oval: 0.85f);
            (float, float)[] zweite = [(0.15f, 1.47f), (0.14f, 1.52f), (0.09f, 1.575f), (0.0f, 1.59f)];
            f.Drehen(zweite, m + new Vector3(0.03f * seite, 0, 0), 14, _ => Eisen, oval: 0.85f);
            for (var i = 0; i < 3; i++)
            {
                var fuss = m + new Vector3((0.02f + (0.05f * i)) * seite, 1.56f - (0.025f * i), -0.06f + (0.06f * i));
                var spitze = fuss + new Vector3(0.13f * seite, 0.22f - (0.04f * i), -0.02f);
                f.Dorn(Eisen, fuss, spitze, 0.035f);
                f.Dorn(Blitz, fuss.Lerp(spitze, 0.72f), spitze, 0.012f, 4);
            }
        }
        // Brustpanzer am Oberkoerper
        f.Knochen = k("spine_03");
        f.Kasten(Eisen, new Vector3(0, 1.32f, 0.10f), new Vector3(0.18f, 0, 0), new Vector3(0, 0.14f, 0.01f), new Vector3(0, 0, 0.035f));
        f.Metall = 0;
        f.Stab(Blitz, new Vector3(-0.12f, 1.38f, 0.14f), new Vector3(0.0f, 1.24f, 0.142f), 0.008f, 4);
        f.Stab(Blitz, new Vector3(0.0f, 1.24f, 0.142f), new Vector3(0.10f, 1.40f, 0.14f), 0.008f, 4);
        // zerrissener Umhang: oben an der Brust, unten am Becken, damit er auch beim vorgebeugten Gehen herabhaengt
        (f.Grenze, f.KnochenUnten) = (1.2f, k("pelvis"));
        var (ol, or_, ul, ur) = (new Vector3(0.21f, 1.46f, -0.17f), new Vector3(-0.21f, 1.46f, -0.17f), new Vector3(0.33f, 0.50f, -0.30f), new Vector3(-0.33f, 0.50f, -0.30f));
        var dick = new Vector3(0, 0, 0.015f);
        const int Bahnen = 6;
        for (var i = 0; i < Bahnen; i++)
        {
            // in Bahnen mit Falten, damit der Umhang nicht wie ein Brett wirkt; in der Mitte eine Reihe Ecken, die am Becken haengt
            Vector3 O(int j) => ol.Lerp(or_, j / (float)Bahnen);
            Vector3 M(int j) => O(j).Lerp(ul.Lerp(ur, j / (float)Bahnen), 0.3f) + new Vector3(0, 0, (j % 2 == 0 ? 0.02f : -0.02f) - 0.05f) - new Vector3(0, 0.2f, 0);
            Vector3 U(int j) => ul.Lerp(ur, j / (float)Bahnen) + new Vector3(0, 0, j % 2 == 0 ? 0.035f : -0.035f);
            foreach (var d in new[] { dick, -dick })
            {
                f.Viereck(Umhang, O(i) + d, O(i + 1) + d, M(i + 1) + d, M(i) + d);
                f.Viereck(Umhang, M(i) + d, M(i + 1) + d, U(i + 1) + d, U(i) + d);
            }
            f.Dreieck(Umhang, U(i), (U(i) + U(i + 1)) / 2 + new Vector3(0, -0.12f - (0.07f * (i % 2)), -0.01f), U(i + 1));
        }
        (f.Grenze, f.KnochenUnten) = (float.NegativeInfinity, 0);
        // Krone fest auf dem Schaedel (0,26 m breit, 0,33 m tief, oben bei 1,90 m): ovaler Reif, Dornen nach oben
        f.Knochen = k("Head");
        f.Metall = 0.6f;
        var kr = new Vector3(0, 0, 0.0f);
        (float, float)[] reif = [(0.150f, 1.80f), (0.158f, 1.85f), (0.150f, 1.90f), (0.138f, 1.90f), (0.138f, 1.80f), (0.150f, 1.80f)];
        f.Drehen(reif, kr, 18, _ => Eisen, oval: 1.18f);
        f.Metall = 0;
        for (var i = 0; i < 7; i++)
        {
            var w = (i * MathF.Tau / 7) + 0.45f;
            var fuss = kr + new Vector3(MathF.Cos(w) * 0.15f, 1.88f, MathF.Sin(w) * 0.15f * 1.18f);
            f.Dorn(Blitz, fuss, fuss + new Vector3(MathF.Cos(w) * 0.03f, i % 2 == 0 ? 0.19f : 0.12f, MathF.Sin(w) * 0.03f), 0.028f, 4);
        }
    }

    private static void Gewand(Former f, Func<string, int> k)
    {
        // langes zerschlissenes Gewand in Falten mit goldenem Saum
        f.Knochen = k("pelvis");
        var mitte = new Vector3(0, 0, -0.01f);
        (float, float)[] rock = [(0.15f, 1.08f), (0.17f, 0.95f), (0.20f, 0.70f), (0.23f, 0.45f), (0.25f, 0.30f)];
        f.Drehen(rock, mitte, 28, _ => GewandStoff, oval: 0.85f, falten: 0.10f);
        f.Metall = 0.5f;
        f.Drehen([(0.25f, 0.30f), (0.255f, 0.27f)], mitte, 28, _ => Gold, oval: 0.85f, falten: 0.10f);
        f.Metall = 0;
        f.Saum(GewandStoff, mitte, 0.255f, 0.27f, 0.16f, 28, falten: 0.10f);
        // Schaerpe schraeg ueber die Brust
        f.Knochen = k("spine_03");
        f.Kasten(GewandStoff, new Vector3(0, 1.36f, 0.0f), new Vector3(0.17f, 0.15f, 0), new Vector3(-0.035f, 0.04f, 0), new Vector3(0, 0, 0.15f));
    }

    /// <summary>Was pendelt oder schlaegt (Meter in der Welt): Glocke am Seil (Ursprung = Faust) bzw. Fluegel (Ursprung = zwischen den Schultern); keins beim Donnerfuersten.</summary>
    public static ArrayMesh? Beweglich(WachtBossArt art)
    {
        var f = new Former(p => p);
        switch (art)
        {
            case WachtBossArt.Gloeckner: Glocke(f); break;
            case WachtBossArt.Engel: Fluegel(f); break;
            default: return null;
        }
        return f.Netz();
    }

    /// <summary>Bronzeglocke am Seil, darunter der Kloeppel; der Rand glueht matt (heiss vom Glutschlund).</summary>
    private static void Glocke(Former f)
    {
        var bronze = new Color(0.50f, 0.34f, 0.15f, 0);
        var dunkel = new Color(0.30f, 0.20f, 0.10f, 0);
        var rand = new Color(1.0f, 0.45f, 0.12f, 0.35f);
        f.Metall = 0;
        f.Stab(Hanf, new Vector3(0, 0.04f, 0), new Vector3(0, -Seil, 0), 0.022f);
        // Umriss wie vorher, auf 0,8 m Hoehe; die Krone beginnt am Ende des Seils
        var g = GlockeHoch / 0.8f;
        (float R, float Y)[] umriss = [(0.03f, 0.02f), (0.06f, -0.04f), (0.13f, -0.10f), (0.17f, -0.20f), (0.19f, -0.40f), (0.23f, -0.60f), (0.33f, -0.75f), (0.37f, -0.80f), (0.33f, -0.79f), (0.22f, -0.62f), (0.12f, -0.30f)];
        var unten = new Vector3(0, -Seil, 0);
        f.Metall = 0.55f;
        f.Drehen([.. umriss.Select(p => (p.R * g, p.Y * g))], unten, 20, k => k == 7 ? rand : k > 7 ? dunkel : bronze);
        (float R, float Y)[] kloeppel = [(0.0f, -0.62f), (0.06f, -0.66f), (0.08f, -0.72f), (0.06f, -0.78f), (0.0f, -0.80f)];
        f.Drehen([.. kloeppel.Select(p => (p.R * g, p.Y * g))], unten, 10, _ => dunkel);
    }

    /// <summary>
    /// Zwei Fluegel nach hinten oben: ein Fluegelknochen (Schulter, Ellbogen, Spitze), daran zehn breite Schwungfedern, die einander ueberdecken, und darueber
    /// eine Reihe kurzer Deckfedern; jede Feder hat Dicke. Dazu der gebrochene Heiligenschein auf einem goldenen Stab, der zwischen den Fluegeln im
    /// Ruecken steckt (er schwebt nicht).
    /// </summary>
    private static void Fluegel(Former f)
    {
        foreach (var seite in new[] { -1f, 1f })
        {
            var schulter = new Vector3(0.10f * seite, 0.02f, -0.08f);
            var ellbogen = new Vector3(0.46f * seite, 0.44f, -0.36f);
            var spitze = new Vector3(0.74f * seite, 0.98f, -0.56f);
            f.Stab(Knochen, schulter, ellbogen, 0.055f);
            f.Stab(Knochen, ellbogen, spitze, 0.045f);
            f.Dorn(Knochen, spitze, spitze + new Vector3(0.05f * seite, 0.16f, -0.05f), 0.04f);
            Vector3 Arm(float t) => t < 0.45f ? schulter.Lerp(ellbogen, 0.15f + (t / 0.45f * 0.85f)) : ellbogen.Lerp(spitze, (t - 0.45f) / 0.55f);
            // Hinterkante: vom Ruecken unten bis hinter die Spitze
            Vector3 Kante(float t) => new Vector3(0.16f * seite, -0.70f, -0.30f).Lerp(new Vector3(0.98f * seite, 0.55f, -0.78f), t);
            for (var i = 0; i < 10; i++)
            {
                var t = i / 9f;
                var wurzel = Arm(t);
                var ende = Kante(t);
                var hin = (ende - wurzel).Normalized();
                // quer liegt in der Fluegelflaeche (zwischen Arm und Kante), die Dicke senkrecht dazu
                var flaeche = (spitze - schulter).Normalized();
                var dicke = hin.Cross(flaeche).Normalized();
                var quer = dicke.Cross(hin).Normalized() * 0.15f;
                f.Feder(Russ, Gold, wurzel, ende, quer, dicke * 0.05f);
                if (i % 2 == 0)
                {
                    // Deckfedern: kurz, etwas aufgesetzt
                    f.Feder(Russ, Russ, wurzel + (dicke * 0.05f), wurzel.Lerp(ende, 0.42f) + (dicke * 0.05f), quer * 1.2f, dicke * 0.05f);
                }
            }
        }
        f.Metall = 0.5f;
        // Heiligenschein: Wulst schraeg ueber dem Kopf, gebrochen (300 Grad), auf einem Stab aus dem Ruecken
        var schein = new Vector3(0, 1.02f, -0.30f);
        f.Wulst(Gold, schein, new Vector3(0, 1, 0.35f), 0.19f, 0.026f, 0.5f, 0.5f + 5.2f);
        var unten = schein + new Vector3(0, -0.18f, -0.065f);
        f.Stab(Gold, new Vector3(0, -0.02f, -0.14f), unten, 0.018f);
        f.Dorn(Gold, unten + new Vector3(0, 0.01f, 0), unten + new Vector3(0, -0.05f, 0), 0.03f);
    }
}
