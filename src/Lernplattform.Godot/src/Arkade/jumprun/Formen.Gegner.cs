using Godot;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>
/// Weisungen ARK-40/42: die drei neuen Gegner, selbst gebaut aus Grundformen (keine fremde Grafik), je ein Netz mit Eckenfarben fuer den Shader
/// <c>form</c> (Alpha 0 = leuchtet) und damit ein Zeichenaufruf. Wenige Segmente: je Gegner hoechstens 1 500 Dreiecke (die Probe
/// mit <c>--messen</c> meldet je Form eine Zeile <c>GEGNERFORM</c>, bei mehr mit FEHLER). Vorn ist +Z wie bei den Modellen; Masse wie im abgenommenen Entwurf JR-24a.
/// </summary>
internal static partial class Formen
{
    private static readonly Color Stahl = new("8a93a6"), Panzer = new("7f9a62"), Nacht = new("262a33"), Orange2 = new("d9862a"), Blaugrau = new("5c6f8a");

    /// <summary>Der Entwurf war nach -X gebaut; so steht er nach +Z.</summary>
    private static readonly Basis Vorn = Basis.FromEuler(new(0, Mathf.Pi / 2, 0));

    private static Transform3D Lage(Vector3 ort, Vector3? grad = null, Vector3? mass = null)
    {
        var g = (grad ?? Vector3.Zero) * (Mathf.Pi / 180);
        var b = Basis.FromEuler(g).Scaled(mass ?? Vector3.One);
        return new Transform3D(Vorn, Vector3.Zero) * new Transform3D(b, ort);
    }

    /// <summary>Hueftgelenk des Laeufers (nach dem Drehen nach +Z): um diesen Punkt schwingen die Beine (Shader <c>laeufer</c>).</summary>
    public static readonly Vector3 LaeuferHuefte = new Transform3D(Vorn, Vector3.Zero) * new Vector3(0.05f, 1.3f, 0);

    /// <summary>
    /// Laeufer: zwei Vogelbeine (Knie nach vorn, Ferse nach hinten), runder Rumpf mit dunkler Haube und rotem Sehschlitz, Kanone am Arm, Antenne. Die
    /// Ecken der Beine tragen in UV.x die Seite (+1 links, -1 rechts): der Shader schwingt sie beim Laufen um die Huefte.
    /// </summary>
    public static ArrayMesh Laeufer()
    {
        var st = Neu();
        foreach (var (z, seite) in new[] { (-0.24f, 1f), (0.24f, -1f) })
        {
            var uv = new Vector2(seite, 1);
            var (huefte, knie, ferse, zeh) = (new Vector3(0.05f, 1.3f, z), new Vector3(-0.3f, 0.78f, z), new Vector3(0.18f, 0.22f, z), new Vector3(-0.32f, 0.06f, z));
            StabDazu(st, huefte, knie, 0.16f, Stahl, uv);
            StabDazu(st, knie, ferse, 0.12f, Stahl, uv);
            StabDazu(st, ferse, zeh, 0.1f, Nacht, uv);
            Dazu(st, new SphereMesh { Radius = 0.11f, Height = 0.22f, RadialSegments = 8, Rings = 4 }, Panzer, Lage(knie), uv);
            Dazu(st, new SphereMesh { Radius = 0.08f, Height = 0.16f, RadialSegments = 6, Rings = 3 }, Nacht, Lage(ferse), uv);
            Dazu(st, new BoxMesh { Size = new(0.36f, 0.06f, 0.2f) }, Nacht, Lage(zeh + new Vector3(-0.08f, -0.02f, 0)), uv);
        }
        Dazu(st, new CapsuleMesh { Radius = 0.42f, Height = 1.2f, RadialSegments = 14, Rings = 4 }, Panzer, Lage(new(0, 1.62f, 0), new(90, 0, 0)), Vector2.Zero);
        Dazu(st, new SphereMesh { Radius = 0.36f, Height = 0.5f, IsHemisphere = true, RadialSegments = 12, Rings = 4 }, Nacht, Lage(new(0.05f, 1.95f, 0)), Vector2.Zero);
        Dazu(st, new BoxMesh { Size = new(0.18f, 0.13f, 0.56f) }, Leucht(new("ff2200")), Lage(new(-0.38f, 1.74f, 0.04f)), Vector2.Zero);
        Dazu(st, new SphereMesh { Radius = 0.16f, Height = 0.32f, RadialSegments = 8, Rings = 4 }, Nacht, Lage(new(-0.05f, 1.5f, 0.45f)), Vector2.Zero);
        Dazu(st, new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.1f, Height = 0.55f, RadialSegments = 8, Rings = 1 }, Nacht, Lage(new(-0.32f, 1.42f, 0.5f), new(0, 0, 90)), Vector2.Zero);
        Dazu(st, new CylinderMesh { TopRadius = 0.09f, BottomRadius = 0.09f, Height = 0.04f, RadialSegments = 8, Rings = 1 }, Leucht(new("ffb040")), Lage(new(-0.6f, 1.42f, 0.5f), new(0, 0, 90)), Vector2.Zero);
        Dazu(st, new CylinderMesh { TopRadius = 0.015f, BottomRadius = 0.025f, Height = 0.45f, RadialSegments = 5, Rings = 1 }, Nacht, Lage(new(0.3f, 2.25f, -0.15f), new(0, 0, -20)), Vector2.Zero);
        Dazu(st, new SphereMesh { Radius = 0.04f, Height = 0.08f, RadialSegments = 6, Rings = 3 }, Leucht(new("ff3a20")), Lage(new(0.38f, 2.46f, -0.15f)), Vector2.Zero);
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>
    /// Schilddrohne: sechseckiger Kern mit blauem Leuchtband, weisses Licht oben, zwei Duesen unten und vorn eine sechseckige Schildplatte mit hell
    /// leuchtendem Rand (Fund ARK-41: sie muss klar zu sehen sein). Die Platte steht 0,9 m vor der Mitte; zur Kamera zeigt sie, weil die Drohne sich
    /// nur wenig zur Laufrichtung dreht (<see cref="ZurLaufrichtung"/>). ARK-55 Fund 4: frueher stand sie fest 40 Grad schraeg, nach links weit aus dem
    /// Umriss heraus und beim Blick nach links fast von der Kante; jetzt in jeder Drehung im Umriss der Regeln (Probe <c>--messen</c>, Zeile GEGNERUMRISS).
    /// </summary>
    public static ArrayMesh Schilddrohne()
    {
        var st = Neu();
        var blau = Leucht(new("39b6ff"));
        Dazu(st, new CylinderMesh { TopRadius = 0.42f, BottomRadius = 0.55f, Height = 0.4f, RadialSegments = 6, Rings = 1 }, Blaugrau, Lage(new(0, 0.12f, 0)));
        Dazu(st, new CylinderMesh { TopRadius = 0.56f, BottomRadius = 0.56f, Height = 0.1f, RadialSegments = 6, Rings = 1 }, blau, Lage(new(0, -0.12f, 0)));
        Dazu(st, new CylinderMesh { TopRadius = 0.55f, BottomRadius = 0.36f, Height = 0.3f, RadialSegments = 6, Rings = 1 }, Blaugrau, Lage(new(0, -0.32f, 0)));
        Dazu(st, new SphereMesh { Radius = 0.22f, Height = 0.3f, RadialSegments = 10, Rings = 5 }, Leucht(new("ffffff")), Lage(new(0, 0.42f, 0)));
        foreach (var x in new[] { -0.42f, 0.42f })
        {
            Dazu(st, new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.18f, Height = 0.35f, RadialSegments = 8, Rings = 1 }, Nacht, Lage(new(x, -0.4f, 0)));
            Dazu(st, new CylinderMesh { TopRadius = 0.15f, BottomRadius = 0.02f, Height = 0.3f, RadialSegments = 8, Rings = 1 }, Leucht(new("6fd8ff")), Lage(new(x, -0.7f, 0)));
        }
        Dazu(st, new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.16f, Height = 0.3f, RadialSegments = 8, Rings = 1 }, Nacht, Lage(new(0, -0.38f, 0)));
        // Schildplatte: blaue Flaeche (beleuchtet, etwas leuchtend) mit leuchtendem Rand, schraeg zwischen Blickrichtung und Kamera
        var platte = Lage(new(-0.9f, -0.12f, 0));
        Dazu(st, new CylinderMesh { TopRadius = 0.6f, BottomRadius = 0.6f, Height = 0.05f, RadialSegments = 6, Rings = 1 }, new Color("3d86d6") with { A = 0.55f }, platte * new Transform3D(Basis.FromEuler(new(0, 0, Mathf.Pi / 2)), Vector3.Zero));
        Dazu(st, new TorusMesh { InnerRadius = 0.58f, OuterRadius = 0.7f, Rings = 6, RingSegments = 4 }, Leucht(new("33c8ff")), platte * new Transform3D(Basis.FromEuler(new(0, 0, Mathf.Pi / 2)), Vector3.Zero));
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Wie weit sich der Laeufer im Sprung nach vorn neigt (frueher 0,18: dann ragte die Kanone aus dem Umriss, ARK-55 Fund 4).</summary>
    public const float LaeuferSprungNeigung = 0.06f;

    /// <summary>
    /// Beine des Laeufers (laeufer.gdshader, ARK-55 Fund 4): beim Laufen schwingen sie um hoechstens <see cref="LaeuferSchwung"/> (frueher 0,5: die Fuesse
    /// reichten bis 1,18 m nach vorn aus dem Umriss und 13 cm durch den Boden), im Sprung sind sie um <see cref="LaeuferAnziehen"/> angezogen, und beim
    /// Schwingen geht der Fuss um <see cref="LaeuferHeben"/> mal den Sinus des Winkels hoch (wie ein Knie), damit er nie durch den Boden reicht.
    /// </summary>
    public const float LaeuferSchwung = 0.25f, LaeuferAnziehen = 0.25f, LaeuferHeben = 0.5f;

    /// <summary>
    /// Abgeschaltet knicken dem Laeufer die Beine ein (<see cref="LaeuferAusAnziehen"/>), und er sackt so weit ab, dass die Fuesse auf dem Boden bleiben
    /// (<see cref="LaeuferAusTief"/>). ARK-55 (das blaue Ding in Bild 10 der Meldung JR-26): frueher kippte er um 0,9 rad zur Seite und sackte 0,55 m ab,
    /// dann lag er bis 0,81 m im Boden und ragte 1,1 m aus seinem Umriss.
    /// </summary>
    public const float LaeuferAusAnziehen = 0.25f, LaeuferAusTief = Gegner.LaeuferUmrissHoch - Gegner.LaeuferAusHoch;

    /// <summary>
    /// Wie weit sich ein neuer Gegner im Bild zur Laufrichtung dreht (0 = Gesicht zur Kamera): wie die Krabbler, nur die Schilddrohne bleibt mehr
    /// zur Kamera, damit ihre Platte vorn in beiden Richtungen gleich gut zu sehen ist (ARK-55 Fund 4).
    /// </summary>

    public static float ZurLaufrichtung(string art) => art == "schilddrohne" ? 0.6f : (Mathf.Pi / 2) - 0.35f;

    /// <summary>Suchdrohne „Spaeher“: flache orange Scheibe mit drei Rotoren an Auslegern, unten eine grosse leuchtende Lampe, oben eine Antenne.</summary>
    public static ArrayMesh Spaeher()
    {
        var st = Neu();
        var s = new Vector3(1.2f, 1.2f, 1.2f);
        Transform3D L(Vector3 ort, Vector3? grad = null) => new Transform3D(Basis.FromScale(s), Vector3.Zero) * Lage(ort, grad);
        Dazu(st, new CylinderMesh { TopRadius = 0.55f, BottomRadius = 0.7f, Height = 0.28f, RadialSegments = 14, Rings = 1 }, Orange2, L(Vector3.Zero));
        Dazu(st, new CylinderMesh { TopRadius = 0.35f, BottomRadius = 0.5f, Height = 0.22f, RadialSegments = 14, Rings = 1 }, Nacht, L(new(0, 0.24f, 0)));
        Dazu(st, new SphereMesh { Radius = 0.3f, Height = 0.36f, RadialSegments = 12, Rings = 5 }, Leucht(new("ffe08a")), L(new(0, -0.18f, 0)));
        Dazu(st, new CylinderMesh { TopRadius = 0.36f, BottomRadius = 0.36f, Height = 0.06f, RadialSegments = 14, Rings = 1 }, Nacht, L(new(0, -0.13f, 0)));
        for (var i = 0; i < 3; i++)
        {
            var w = Mathf.DegToRad((i * 120) + 30);
            var arm = new Vector3(MathF.Cos(w), 0, MathF.Sin(w));
            Dazu(st, new BoxMesh { Size = new(0.9f, 0.08f, 0.12f) }, Nacht, L((arm * 0.95f) + new Vector3(0, 0.08f, 0), new(0, -Mathf.RadToDeg(w), 0)));
            Dazu(st, new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.12f, Height = 0.2f, RadialSegments = 8, Rings = 1 }, Orange2, L((arm * 1.4f) + new Vector3(0, 0.12f, 0)));
            // Rotorblaetter: zwei flache gekreuzte Leisten statt einer durchsichtigen Scheibe (ein Zeichenaufruf, kein Durchsichtiges)
            foreach (var d in new[] { 25f, 115f })
            {
                Dazu(st, new BoxMesh { Size = new(0.84f, 0.02f, 0.07f) }, new Color("c9d0db"), L((arm * 1.4f) + new Vector3(0, 0.24f, 0), new(0, d + (i * 40), 0)));
            }
        }
        Dazu(st, new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.03f, Height = 0.6f, RadialSegments = 5, Rings = 1 }, Nacht, L(new(0.15f, 0.6f, 0)));
        Dazu(st, new SphereMesh { Radius = 0.06f, Height = 0.12f, RadialSegments = 6, Rings = 3 }, Leucht(new("ff3a20")), L(new(0.15f, 0.92f, 0)));
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>
    /// Lichtkegel der Suchdrohne als Prisma von der Lampe bis zur beleuchteten Flaeche: die Ecken tragen in UV, wohin sie gehoeren (x: 0 links,
    /// 1 rechts; y: 0 oben an der Lampe, 1 unten), der Shader <c>kegel</c> setzt sie nach den Regeln (<see cref="Lauf.Kegel"/>) an ihren Ort.
    /// </summary>
    public static ArrayMesh Kegel()
    {
        var st = Neu();
        Vector3 P(float x, float y, float z) => new(x, y, z);
        void Viereck(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            foreach (var (p, u) in new[] { (a, ua), (b, ub), (c, uc), (a, ua), (c, uc), (d, ud) })
            {
                st.SetColor(Colors.White);
                st.SetUV(u);
                st.SetNormal(Vector3.Back);
                st.AddVertex(p);
            }
        }
        // z: -1 hinten, +1 vorn (der Shader macht unten 1,2 m und oben 0,15 m daraus)
        Viereck(P(0, 0, 1), P(1, 0, 1), P(1, 1, 1), P(0, 1, 1), new(0, 0), new(1, 0), new(1, 1), new(0, 1));
        Viereck(P(0, 0, -1), P(1, 0, -1), P(1, 1, -1), P(0, 1, -1), new(0, 0), new(1, 0), new(1, 1), new(0, 1));
        Viereck(P(0, 0, -1), P(0, 0, 1), P(0, 1, 1), P(0, 1, -1), new(0, 0), new(0, 0), new(0, 1), new(0, 1));
        Viereck(P(1, 0, -1), P(1, 0, 1), P(1, 1, 1), P(1, 1, -1), new(1, 0), new(1, 0), new(1, 1), new(1, 1));
        // Lichtfleck auf der Flaeche: UV.y = 2 macht ihn heller
        Viereck(P(0, 1, -1), P(1, 1, -1), P(1, 1, 1), P(0, 1, 1), new(0, 2), new(1, 2), new(1, 2), new(0, 2));
        return ArkadeFesthalten.Halten(st.Commit());
    }

    /// <summary>Rohr der Bewaesserung als fahrende Bahn (Art <c>rohr</c>): dickes blaues Rohr mit dunklen Flanschen, oben begehbar (Oberkante = 0).</summary>
    public static ArrayMesh Rohr(float breit)
    {
        var st = Neu();
        var quer = Basis.FromEuler(new(0, 0, Mathf.Pi / 2));
        Dazu(st, new CylinderMesh { TopRadius = 0.42f, BottomRadius = 0.42f, Height = breit + 0.6f, RadialSegments = 12, Rings = 1 }, new Color("2f7fae"), new(quer, new(0, -0.42f, 0)));
        foreach (var x in new[] { -breit / 2, breit / 2 })
        {
            Dazu(st, new CylinderMesh { TopRadius = 0.55f, BottomRadius = 0.55f, Height = 0.18f, RadialSegments = 12, Rings = 1 }, new Color("1d2436"), new(quer, new(x, -0.42f, 0)));
        }
        return ArkadeFesthalten.Halten(st.Commit());
    }

    private static void StabDazu(SurfaceTool st, Vector3 a, Vector3 b, float dick, Color farbe, Vector2 uv)
    {
        var d = b - a;
        Dazu(st, new BoxMesh { Size = new(dick, d.Length(), dick) }, farbe, Lage((a + b) / 2, new(0, 0, Mathf.RadToDeg(MathF.Atan2(-d.X, d.Y)))), uv);
    }

    private static void Dazu(SurfaceTool st, PrimitiveMesh netz, Color farbe, Transform3D lage, Vector2 uv)
    {
        var a = netz.GetMeshArrays();
        var (v, n, idx) = (a.Hole<Vector3[]>(Mesh.ArrayType.Vertex), a.Hole<Vector3[]>(Mesh.ArrayType.Normal), a.Hole<int[]>(Mesh.ArrayType.Index));
        foreach (var i in idx)
        {
            st.SetColor(farbe);
            st.SetUV(uv);
            st.SetNormal((lage.Basis.Inverse().Transposed() * n[i]).Normalized());
            st.AddVertex(lage * v[i]);
        }
    }
}
