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
/// Heiligenschein steht senkrecht hinter dem Kopf (eigenes Netz, ARK-67 F8).</item>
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

    /// <summary>
    /// Der Koerper eines Aschlings, wie Godot ihn zeichnet: jede Ecke mit ihren Knochen und Gewichten (aus der Datei des Modells) und ihrer Lage in der
    /// Ruhelage des Skeletts. Daraus uebernimmt die Kleidung ihre Gewichte (ARK-56 Fund 1) und daran misst die Kleidprobe, ob der Koerper durchstoesst.
    /// </summary>
    public sealed class Koerper
    {
        /// <summary>Lage jeder Ecke in der Ruhelage (Raum des Skeletts).</summary>
        public required Vector3[] Ruhe { get; init; }

        /// <summary>Lage jeder Ecke im Netz (so steht sie in der Datei).</summary>
        public required Vector3[] Netz { get; init; }

        /// <summary>Die Dreiecke des Netzes (je drei Ecken-Nummern), fuer die Kanten der Arme in der Kleidprobe (ARK-67 F3).</summary>
        public int[] Dreiecke { get; init; } = [];

        /// <summary>Je Ecke <see cref="Je"/> Knochen (Nummer im Skelett) und Gewichte.</summary>
        public required int[] Knochen { get; init; }
        public required float[] Gewicht { get; init; }
        public required int Je { get; init; }

        /// <summary>Je Knochen des Skeletts: vom Netz in den Raum dieses Knochens (Godots Skin des Koerpers).</summary>
        public required Transform3D[] Bind { get; init; }

        /// <summary>Der Knochen, an dem eine Ecke am staerksten haengt.</summary>
        public int Haupt(int ecke)
        {
            var (best, w) = (Knochen[ecke * Je], -1f);
            for (var j = 0; j < Je; j++) { if (Gewicht[(ecke * Je) + j] > w) { (best, w) = (Knochen[(ecke * Je) + j], Gewicht[(ecke * Je) + j]); } }
            return best;
        }

        /// <summary>Lage einer Ecke, wenn das Skelett so steht (<paramref name="lage"/> = Lage jedes Knochens im Raum des Skeletts).</summary>
        public Vector3 Bei(int ecke, Transform3D[] lage)
        {
            var p = Vector3.Zero;
            for (var j = 0; j < Je; j++)
            {
                var w = Gewicht[(ecke * Je) + j];
                if (w <= 0) { continue; }
                var k = Knochen[(ecke * Je) + j];
                p += lage[k] * (Bind[k] * Netz[ecke]) * w;
            }
            return p;
        }

        public static Koerper Lesen(MeshInstance3D netz, Skeleton3D sk)
        {
            var arrays = ((ArrayMesh)netz.Mesh).SurfaceGetArrays(0);
            var ecken = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var knochen = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
            var gewicht = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
            var je = knochen.Length / ecken.Length;
            var skin = netz.Skin;
            var bind = new Transform3D[sk.GetBoneCount()];
            var nach = new int[skin.GetBindCount()];
            for (var i = 0; i < skin.GetBindCount(); i++)
            {
                var b = skin.GetBindBone(i);
                if (b < 0) { b = sk.FindBone(skin.GetBindName(i)); }
                nach[i] = b;
                bind[b] = skin.GetBindPose(i);
            }
            var k = knochen.Select(i => nach[i]).ToArray();
            var ruhe = new Transform3D[sk.GetBoneCount()];
            for (var i = 0; i < ruhe.Length; i++) { ruhe[i] = sk.GetBoneGlobalRest(i); }
            var kd = new Koerper { Netz = ecken, Knochen = k, Gewicht = gewicht, Je = je, Bind = bind, Ruhe = [] };
            var index = arrays[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? [.. Enumerable.Range(0, ecken.Length)] : arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            return new Koerper { Netz = ecken, Knochen = k, Gewicht = gewicht, Je = je, Bind = bind, Dreiecke = index, Ruhe = [.. Enumerable.Range(0, ecken.Length).Select(i => kd.Bei(i, ruhe))] };
        }
    }

    /// <summary>
    /// Die Kleidung eines Bosses mit allem, was die Kleidprobe braucht: je Ecke Lage in der Ruhelage, Knochen und Gewichte; je Dreieck, zu welcher
    /// Huelle es gehoert (0 = keine, z. B. Saum, Guertel, Dornen) und wo innen ist; je Huelle die Knochen des Koerpers, die sie bedeckt.
    /// </summary>
    public sealed class Kleidung
    {
        public required ArrayMesh Netz { get; init; }
        public required Vector3[] Ecken { get; init; }
        public required int[] Knochen { get; init; }
        public required float[] Gewicht { get; init; }
        public required int[] Teil { get; init; }
        public required Vector3[] Innen { get; init; }
        public required Dictionary<int, (string Name, HashSet<int> Deckt, Func<Vector3, bool>? Ohne)> Huellen { get; init; }

        /// <summary>Lage einer Ecke der Kleidung, wenn das Skelett so steht; <paramref name="ruheInvers"/> = Kehrwert der Ruhelage je Knochen.</summary>
        public Vector3 Bei(int ecke, Transform3D[] lage, Transform3D[] ruheInvers)
        {
            var p = Vector3.Zero;
            for (var j = 0; j < 4; j++)
            {
                var w = Gewicht[(ecke * 4) + j];
                if (w <= 0) { continue; }
                var k = Knochen[(ecke * 4) + j];
                p += lage[k] * (ruheInvers[k] * Ecken[ecke]) * w;
            }
            return p;
        }
    }

    /// <summary>Ein Dreieck mit Farbe und Knochen je Ecke; <see cref="Netz"/> macht daraus ein Godot-Netz.</summary>
    private sealed class Former
    {
        private readonly List<(Vector3 P, Color C, int K, float M, string[]? Folgt, int Teil, Vector3 Innen, (float Huefte, float Saum, float Bein)? Rock)> _ecken = [];
        private readonly Transform3D _ort;
        private readonly Transform3D _zurueck;
        private readonly Skeleton3D? _sk;
        private readonly Koerper? _koerper;
        private readonly Dictionary<int, (string Name, string[] Deckt, Func<Vector3, bool>? Ohne)> _huellen = [];

        public Former(Transform3D ort, Skeleton3D? sk = null, Koerper? koerper = null)
        {
            (_ort, _zurueck, _sk, _koerper) = (ort, ort.AffineInverse(), sk, koerper);
        }

        public int Knochen { get; set; }

        /// <summary>Alte Bindung (nur noch fuer die Gegenprobe): eine Ecke unterhalb dieser Hoehe haengt starr an <see cref="KnochenUnten"/>.</summary>
        public float Grenze { get; set; } = float.NegativeInfinity;
        public int KnochenUnten { get; set; }

        /// <summary>
        /// Die Knochen, denen dieses Teil folgt: jede Ecke uebernimmt die Gewichte der naechsten Ecken des Koerpers, die an diesen Knochen haengen,
        /// so verformt sich der Stoff mit dem Koerper darunter (ARK-56 Fund 1). null = starr am <see cref="Knochen"/> (Ruestung, Krone).
        /// </summary>
        public string[]? Folgt { get; set; }

        /// <summary>
        /// Gewand ab der Huefte (Kutte, Gewand des Engels): unterhalb von <c>Huefte</c> haengt der Stoff am Becken und je nach Seite am linken oder
        /// rechten Oberschenkel, nach unten immer mehr (am Saum <c>Bein</c>); in der Mitte vorn und hinten geht es weich von einem Bein ins andere.
        /// Darueber gilt <see cref="Folgt"/>. So schwingt der Rock mit dem Schritt, ohne dass er zwischen den Beinen einfaellt (ARK-56 Fund 1).
        /// </summary>
        public (float Huefte, float Saum, float Bein)? Rock { get; set; }

        /// <summary>Nummer der Huelle, zu der die folgenden Dreiecke gehoeren (0 = keine Huelle: Saum, Guertel, Dornen).</summary>
        public int Teil { get; private set; }

        /// <summary>Wo innen ist (Punkt im Modell zu einem Punkt der Huelle), fuer die Richtung "nach aussen".</summary>
        public Func<Vector3, Vector3>? Innen { get; set; }

        /// <summary>Hier faellt das Dreieck weg (Loecher, z. B. fuer die Hoerner in der Kapuze).</summary>
        public Func<Vector3, bool>? Loch { get; set; }

        /// <summary>0 = Stoff, bis 1 = Metall (Glanz); geht als UV.x in den Stoff.</summary>
        public float Metall { get; set; }

        /// <summary>Eine neue Huelle beginnt: sie bedeckt Ecken des Koerpers an diesen Knochen (ausser <paramref name="ohne"/>, Lage im Modell).</summary>
        public void Huelle(int nr, string name, string[] deckt, Func<Vector3, Vector3> innen, Func<Vector3, bool>? ohne = null)
        {
            (Teil, Innen) = (nr, innen);
            _huellen[nr] = (name, deckt, ohne);
        }

        public void OhneHuelle() => (Teil, Innen) = (0, null);

        /// <summary>Lage einer Ecke des Koerpers im Mass des Modells (Kopfknochen 1,569 m).</summary>
        public Vector3 ImModell(Vector3 ruhe) => _zurueck * ruhe;

        /// <summary>Ecken des Koerpers (im Modell), die an einem dieser Knochen haengen.</summary>
        public IEnumerable<Vector3> Koerperecken(string[] knochen)
        {
            if (_koerper is null || _sk is null) { yield break; }
            var k = knochen.Select(_sk.FindBone).ToHashSet();
            for (var i = 0; i < _koerper.Ruhe.Length; i++) { if (k.Contains(_koerper.Haupt(i))) { yield return ImModell(_koerper.Ruhe[i]); } }
        }

        public void Dreieck(Color c, Vector3 a, Vector3 b, Vector3 d)
        {
            if (Loch is not null && Loch((a + b + d) / 3)) { return; }
            var innen = Innen is null ? Vector3.Zero : _ort * Innen((a + b + d) / 3);
            foreach (var p in new[] { a, b, d }) { _ecken.Add((_ort * p, c, p.Y < Grenze ? KnochenUnten : Knochen, Metall, Folgt, Teil, innen, Rock)); }
        }

        public void Viereck(Color c, Vector3 a, Vector3 b, Vector3 d, Vector3 e)
        {
            Dreieck(c, a, b, d);
            Dreieck(c, a, d, e);
        }

        /// <summary>
        /// Umriss so weit, dass er den Koerper darunter (Ecken an den Knochen <paramref name="deckt"/>) mit <paramref name="luft"/> Abstand umschliesst:
        /// je Ring der groessere Radius aus Entwurf und Koerper. Von oben nach unten wird ein Gewand nicht wieder enger als 95 Prozent des Rings
        /// darueber (Stoff faellt). Ohne Koerper bleibt der Entwurf.
        /// </summary>
        public (float R, float Y)[] Anpassen((float R, float Y)[] umriss, Vector3 mitte, float oval, string[] deckt, float luft, float falten = 0, Func<Vector3, bool>? ohne = null, bool faellt = true)
        {
            var koerper = Koerperecken(deckt).Where(p => ohne is null || !ohne(p)).ToList();
            if (koerper.Count == 0) { return umriss; }
            var neu = new (float R, float Y)[umriss.Length];
            for (var k = 0; k < umriss.Length; k++)
            {
                var y = umriss[k].Y;
                // die Falten machen den Stoff an manchen Stellen enger: so viel mehr muss er weit sein
                var eng = 1 - (falten * (k / (float)(umriss.Length - 1)));
                var noetig = koerper.Where(p => MathF.Abs(p.Y - y) < 0.05f).Select(p => MathF.Sqrt(((p.X - mitte.X) * (p.X - mitte.X)) + (((p.Z - mitte.Z) / oval) * ((p.Z - mitte.Z) / oval)))).DefaultIfEmpty(0).Max();
                var r = noetig > 0 ? MathF.Max(umriss[k].R, (noetig + luft) / eng) : umriss[k].R;
                if (faellt && k > 0 && umriss[k].Y < umriss[k - 1].Y) { r = MathF.Max(r, neu[k - 1].R * 0.95f); }
                neu[k] = (r, y);
            }
            return neu;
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

        /// <summary>
        /// Ring (Wulst) um <paramref name="mitte"/> mit der Achse <paramref name="achse"/>, nur von <paramref name="von"/> bis <paramref name="bis"/> (Bogenmass);
        /// <paramref name="oval"/> staucht ihn in der Tiefe (z), wie ein ovaler Leib.
        /// </summary>
        public void Wulst(Color c, Vector3 mitte, Vector3 achse, float gross, float klein, float von = 0, float bis = MathF.Tau, int teile = 24, int rund = 6, float oval = 1)
        {
            achse = achse.Normalized();
            var q = MathF.Abs(achse.Y) > 0.9f ? Vector3.Right : Vector3.Up;
            var u = achse.Cross(q).Normalized();
            var v = achse.Cross(u).Normalized();
            Vector3 P(float w, float s)
            {
                var aus = (u * MathF.Cos(w)) + (v * MathF.Sin(w));
                var p = (aus * (gross + (klein * MathF.Cos(s)))) + (achse * (klein * MathF.Sin(s)));
                return mitte + (p with { Z = p.Z * oval });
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
        public void Saum(Color c, Vector3 mitte, float r, float y, float lang, int zacken, float von = 0, float bis = 360, float falten = 0, float oval = 1)
        {
            for (var i = 0; i < zacken; i++)
            {
                var (w0, w1) = (Mathf.DegToRad(von + ((bis - von) * i / zacken)), Mathf.DegToRad(von + ((bis - von) * (i + 1) / zacken)));
                var wm = (w0 + w1) / 2;
                var l = lang * (0.55f + (0.45f * MathF.Abs(MathF.Sin(i * 2.3f))));
                float R(float w) => r * (1 + (falten * MathF.Sin(w * 7)));
                Dreieck(c, mitte + new Vector3(MathF.Cos(w0) * R(w0), y, MathF.Sin(w0) * R(w0) * oval), mitte + new Vector3(MathF.Cos(wm) * R(wm) * 1.03f, y - l, MathF.Sin(wm) * R(wm) * 1.03f * oval),
                    mitte + new Vector3(MathF.Cos(w1) * R(w1), y, MathF.Sin(w1) * R(w1) * oval));
            }
        }

        /// <summary>Netz ohne Knochen (Glocke, Fluegel).</summary>
        public ArrayMesh Netz() => Bauen(false, false).Netz;

        /// <summary>
        /// Netz mit Knochen. Neu (ARK-56 Fund 1): jede Ecke eines Teils mit <see cref="Folgt"/> bekommt die Gewichte der acht naechsten Koerperecken an
        /// diesen Knochen (je naeher, desto mehr), hoechstens vier Knochen. <paramref name="alt"/> = die alte Bindung (jede Ecke starr an einem Knochen).
        /// </summary>
        public Kleidung Bauen(bool mitKnochen, bool alt)
        {
            var st = new SurfaceTool();
            if (mitKnochen) { st.SetSkinWeightCount(SurfaceTool.SkinWeightCount.Skin4Weights); }
            st.Begin(Mesh.PrimitiveType.Triangles);
            var (knochen, gewicht) = (new int[_ecken.Count * 4], new float[_ecken.Count * 4]);
            var gemerkt = new Dictionary<(Vector3, string[]?), (int[], float[])>();
            for (var e = 0; e < _ecken.Count; e++)
            {
                var (p, c, k, m, folgt, _, _, rock) = _ecken[e];
                st.SetColor(c);
                st.SetUV(new Vector2(m, 0));
                if (mitKnochen)
                {
                    var (b, w) = alt || folgt is null || _koerper is null || _sk is null ? ([k, 0, 0, 0], [1, 0, 0, 0])
                        : rock is { } r && ImModell(p).Y < r.Huefte ? Rockgewicht(p, r)
                        : gemerkt.TryGetValue((p, folgt), out var schon) ? schon : gemerkt[(p, folgt)] = Uebernehmen(p, folgt);
                    st.SetBones(b);
                    st.SetWeights(w);
                    Array.Copy(b, 0, knochen, e * 4, 4);
                    Array.Copy(w, 0, gewicht, e * 4, 4);
                }
                st.AddVertex(p);
            }
            st.GenerateNormals();
            var teil = new int[_ecken.Count / 3];
            var innen = new Vector3[_ecken.Count / 3];
            for (var d = 0; d < teil.Length; d++) { (teil[d], innen[d]) = (_ecken[d * 3].Teil, _ecken[d * 3].Innen); }
            var huellen = _huellen.ToDictionary(h => h.Key, h => (h.Value.Name, _sk is null ? [] : h.Value.Deckt.Select(_sk.FindBone).ToHashSet(), h.Value.Ohne));
            return new Kleidung { Netz = st.Commit(), Ecken = [.. _ecken.Select(x => x.P)], Knochen = knochen, Gewicht = gewicht, Teil = teil, Innen = innen, Huellen = huellen };
        }

        private (int[] Knochen, float[] Gewicht) Rockgewicht(Vector3 p, (float Huefte, float Saum, float Bein) r)
        {
            var m = ImModell(p);
            var bein = r.Bein * Math.Clamp((r.Huefte - m.Y) / (r.Huefte - r.Saum), 0, 1);
            // x > 0 ist links; ueber 8 cm um die Mitte geht es weich von einem Bein ins andere. Je Bein die Gewichte der naechsten Ecken dieses Beins
            // (Oberschenkel oder Wade, unter dem Knie also die Wade)
            var links = Math.Clamp((m.X + 0.08f) / 0.16f, 0, 1);
            links = links * links * (3 - (2 * links));
            var summe = new Dictionary<int, float>();
            foreach (var (seite, anteil) in new[] { ("l", links), ("r", 1 - links) })
            {
                if (anteil <= 0) { continue; }
                var (kn, ge) = Uebernehmen(p, [.. Rumpf, "thigh_" + seite, "calf_" + seite]);
                for (var j = 0; j < 4; j++) { if (ge[j] > 0) { summe[kn[j]] = summe.GetValueOrDefault(kn[j]) + (ge[j] * anteil); } }
            }
            var beste = summe.OrderByDescending(x => x.Value).Take(4).ToList();
            var ganz = beste.Sum(x => x.Value);
            var (k2, g2) = (new int[4], new float[4]);
            for (var j = 0; j < beste.Count; j++) { (k2[j], g2[j]) = (beste[j].Key, beste[j].Value / ganz); }
            return (k2, g2);
        }

        private (int[] Knochen, float[] Gewicht) Uebernehmen(Vector3 p, string[] folgt)
        {
            var kd = _koerper!;
            var erlaubt = folgt.Select(_sk!.FindBone).ToHashSet();
            var naechste = new List<(float D, int Ecke)>();
            for (var i = 0; i < kd.Ruhe.Length; i++)
            {
                if (!erlaubt.Contains(kd.Haupt(i))) { continue; }
                naechste.Add((kd.Ruhe[i].DistanceSquaredTo(p), i));
            }
            var summe = new Dictionary<int, float>();
            foreach (var (d, i) in naechste.OrderBy(x => x.D).Take(8))
            {
                var nah = 1 / (d + 1e-4f);
                for (var j = 0; j < kd.Je; j++)
                {
                    var (b, w) = (kd.Knochen[(i * kd.Je) + j], kd.Gewicht[(i * kd.Je) + j]);
                    if (w > 0 && erlaubt.Contains(b)) { summe[b] = summe.GetValueOrDefault(b) + (w * nah); }
                }
            }
            var beste = summe.OrderByDescending(x => x.Value).Take(4).ToList();
            var ganz = beste.Sum(x => x.Value);
            var (kn, ge) = (new int[4], new float[4]);
            for (var j = 0; j < beste.Count; j++) { (kn[j], ge[j]) = (beste[j].Key, beste[j].Value / ganz); }
            return (kn, ge);
        }
    }

    private static readonly Dictionary<WachtBossArt, ArrayMesh> Fertig = [];

    /// <summary>
    /// Kleidung, Ruestung, Krone und Schein als Netz an den Knochen (einmal je Boss gebaut, alle Aschlinge haben dasselbe Skelett und denselben Koerper).
    /// </summary>
    public static ArrayMesh Kleid(WachtBossArt art, Skeleton3D sk, MeshInstance3D koerper)
    {
        if (Fertig.TryGetValue(art, out var netz)) { return netz; }
        return Fertig[art] = KleidMitDaten(art, sk, Koerper.Lesen(koerper, sk), false).Netz;
    }

    /// <summary>
    /// Masse in den Metern des Modells (Kopfknochen 1,569 m hoch, x links, y oben, z vorn); umgerechnet ueber die Ruhelage des Skeletts, damit es auch
    /// dann stimmt, wenn Godot das Skelett anders liegen hat. <paramref name="alt"/> = alte Bindung (Gegenprobe der Kleidprobe);
    /// <paramref name="alteForm"/> = Gewand des Engels in der Form vor ARK-67 (Stola als Drehkasten, Gegenprobe Arme der Kleidprobe).
    /// </summary>
    public static Kleidung KleidMitDaten(WachtBossArt art, Skeleton3D sk, Koerper koerper, bool alt, bool alteForm = false)
    {
        var f = new Former(Modell(sk), sk, koerper);
        int K(string knochen) => sk.FindBone(knochen);
        switch (art)
        {
            case WachtBossArt.Gloeckner: Kutte(f, K); break;
            case WachtBossArt.Donnerfuerst: Ruestung(f, K); break;
            default: if (alteForm) { GewandAlt(f, K); } else { Gewand(f, K); } break;
        }
        return f.Bauen(true, alt);
    }

    /// <summary>Von den Metern des Modells in den Raum des Skeletts (Ruhelage).</summary>
    public static Transform3D Modell(Skeleton3D sk)
    {
        Vector3 Rest(string knochen) => sk.GetBoneGlobalRest(sk.FindBone(knochen)).Origin;
        var (wurzel, kopf) = (Rest("root"), Rest("Head"));
        var oben = (kopf - wurzel).Normalized();
        var links = (Rest("hand_l") - Rest("hand_r")).Normalized();
        var vorn = links.Cross(oben).Normalized();
        links = oben.Cross(vorn).Normalized();
        var mass = (kopf - wurzel).Length() / KopfHoehe;
        return new Transform3D(new Basis(links * mass, oben * mass, vorn * mass), wurzel);
    }

    /// <summary>Innen einer Drehhuelle: auf der Achse in derselben Hoehe.</summary>
    private static Func<Vector3, Vector3> Achse(Vector3 mitte) => p => new Vector3(mitte.X, p.Y, mitte.Z);

    /// <summary>Hoerner des Aschlings (Lage im Modell): sie wachsen seitlich aus dem Schaedel, ab 1,82 m Hoehe und 0,125 m neben der Mitte.</summary>
    private static bool Horn(Vector3 p) => p.Y > 1.95f || (p.Y > 1.82f && MathF.Abs(p.X) > 0.125f);

    private static readonly string[] Rumpf = ["pelvis", "spine_01", "spine_02", "spine_03"];
    private static readonly string[] Beine = ["thigh_l", "thigh_r", "calf_l", "calf_r"];

    private static void Kutte(Former f, Func<string, int> k)
    {
        // Kutte vom Becken bis zur Brust, unten weit, in Falten und zerrissen. Sie folgt Rumpf und Beinen (Gewichte vom Koerper darunter) und ist so weit
        // geschnitten, dass sie den Koerper in der Ruhelage mit 3 cm Luft umschliesst (ARK-56 Fund 1)
        (f.Knochen, f.Grenze, f.KnochenUnten) = (k("spine_02"), 1.0f, k("pelvis"));
        f.Folgt = Rumpf;
        f.Rock = (0.95f, 0.15f, 0.9f);
        var mitte = new Vector3(0, 0, -0.01f);
        (float, float)[] rock = [(0.15f, 1.36f), (0.19f, 1.24f), (0.17f, 1.10f), (0.19f, 0.98f), (0.22f, 0.78f), (0.25f, 0.55f), (0.28f, 0.32f), (0.30f, 0.15f)];
        rock = f.Anpassen(rock, mitte, 0.85f, ["pelvis", "spine_01", "spine_02", .. Beine], 0.04f, 0.09f);
        f.Huelle(1, "Kutte", ["pelvis", "spine_01", "spine_02", .. Beine], Achse(mitte));
        f.Drehen(rock, mitte, 28, i => i % 2 == 0 ? KuttenStoff : KutteDunkel, oval: 0.85f, falten: 0.09f);
        f.OhneHuelle();
        f.Saum(KutteDunkel, mitte, rock[^1].Item1, rock[^1].Item2, 0.10f, 28, falten: 0.09f, oval: 0.85f);
        (f.Grenze, f.KnochenUnten, f.Rock) = (float.NegativeInfinity, 0, null);
        f.Knochen = k("pelvis");
        // Strick um den Bauch, eng auf der Kutte, ein Ende haengt vorn herab
        var bauch = rock[3].Item1 * 1.04f;
        f.Wulst(Hanf, new Vector3(0, 0.98f, -0.01f), Vector3.Up, bauch + 0.012f, 0.022f, oval: 0.85f);
        f.Stab(Hanf, new Vector3(0.06f, 0.97f, (bauch * 0.85f) - 0.01f), new Vector3(0.09f, 0.60f, (bauch * 0.85f) + 0.03f), 0.018f);
        f.Dorn(Hanf, new Vector3(0.09f, 0.64f, (bauch * 0.85f) + 0.03f), new Vector3(0.095f, 0.54f, (bauch * 0.85f) + 0.035f), 0.03f);
        // kurzer Schulterumhang am Hals, ueber Schultern und Brust; er folgt Hals, Brust, Schluesselbeinen und Oberarmen
        f.Knochen = k("neck_01");
        f.Folgt = ["neck_01", "spine_03", "spine_02", "clavicle_l", "clavicle_r"];
        var um = new Vector3(0, 0, -0.02f);
        (float, float)[] umhang = [(0.13f, 1.53f), (0.20f, 1.47f), (0.26f, 1.38f), (0.28f, 1.30f)];
        umhang = f.Anpassen(umhang, um, 0.8f, ["neck_01", "spine_03", "clavicle_l", "clavicle_r"], 0.05f, 0.06f, faellt: false);
        f.Huelle(2, "Schulterumhang", ["neck_01", "spine_03", "clavicle_l", "clavicle_r"], Achse(um));
        f.Drehen(umhang, um, 20, _ => KuttenStoff, oval: 0.8f, falten: 0.06f);
        f.OhneHuelle();
        f.Saum(KuttenStoff, um, umhang[^1].Item1, umhang[^1].Item2, 0.07f, 20, falten: 0.06f, oval: 0.8f);
        // Kapuze um den Schaedel (er ist 0,26 m breit und 0,36 m tief): vorn offen, hinten ein Zipfel. Die Hoerner wachsen durch zwei Schlitze mit
        // umsaeumtem Rand (vorher stachen sie mitten durch den Stoff)
        f.Knochen = k("Head");
        f.Folgt = ["Head", "neck_01"];
        (float, float)[] kapuze = [(0.17f, 1.52f), (0.18f, 1.64f), (0.175f, 1.76f), (0.15f, 1.86f), (0.10f, 1.93f), (0.0f, 1.965f)];
        var km = new Vector3(0, 0, -0.01f);
        // angepasst nur an Hinterkopf und Seiten: das Gesicht liegt in der Oeffnung (55 bis 125 Grad), die Hoerner wachsen hindurch
        bool NichtUnterKapuze(Vector3 p) => Horn(p) || Mathf.RadToDeg(MathF.Atan2((p.Z - km.Z) / 1.15f, p.X - km.X)) is > 50 and < 130;
        kapuze = f.Anpassen(kapuze, km, 1.15f, ["Head"], 0.02f, ohne: NichtUnterKapuze, faellt: false);
        var hoerner = f.Koerperecken(["Head"]).Where(Horn).ToList();
        f.Huelle(3, "Kapuze", ["Head"], Achse(km), Horn);
        // ein Schlitz dort, wo ein Horn die Huelle schneidet
        f.Loch = m => hoerner.Any(h => h.Y < 1.98f && h.DistanceTo(m) < 0.045f);
        f.Drehen(kapuze, km, 24, i => i % 2 == 0 ? KuttenStoff : KutteDunkel, 125, 415, oval: 1.15f);
        f.Loch = null;
        f.OhneHuelle();
        foreach (var seite in new[] { -1f, 1f })
        {
            var wurzel = hoerner.Where(h => h.X * seite > 0 && h.Y < 1.98f).OrderBy(h => h.Y).Take(6).ToList();
            if (wurzel.Count == 0) { continue; }
            var mittel = wurzel.Aggregate(Vector3.Zero, (a, b) => a + b) / wurzel.Count;
            f.Wulst(Hanf, mittel, new Vector3(seite, 0.6f, 0), 0.04f, 0.01f, teile: 12, rund: 4);
        }
        f.Dreieck(KutteDunkel, new Vector3(-0.09f, kapuze[4].Item2 - 0.03f, -0.15f), new Vector3(0.09f, kapuze[4].Item2 - 0.03f, -0.15f), new Vector3(0, 1.66f, -0.38f));
        f.Dreieck(KutteDunkel, new Vector3(0, kapuze[5].Item2 - 0.015f, -0.07f), new Vector3(-0.09f, kapuze[4].Item2 - 0.03f, -0.15f), new Vector3(0, 1.66f, -0.38f));
        f.Dreieck(KutteDunkel, new Vector3(0, kapuze[5].Item2 - 0.015f, -0.07f), new Vector3(0, 1.66f, -0.38f), new Vector3(0.09f, kapuze[4].Item2 - 0.03f, -0.15f));
    }

    private static void Ruestung(Former f, Func<string, int> k)
    {
        // Schulterstuecke aus zwei Platten mit drei Dornen, deren Spitzen blau gluehen; Eisen bleibt starr am Oberarm
        f.Metall = 0.6f;
        f.Folgt = null;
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
        f.Folgt = ["spine_03", "spine_02"];
        f.Kasten(Eisen, new Vector3(0, 1.32f, 0.10f), new Vector3(0.18f, 0, 0), new Vector3(0, 0.14f, 0.01f), new Vector3(0, 0, 0.035f));
        f.Metall = 0;
        f.Stab(Blitz, new Vector3(-0.12f, 1.38f, 0.14f), new Vector3(0.0f, 1.24f, 0.142f), 0.008f, 4);
        f.Stab(Blitz, new Vector3(0.0f, 1.24f, 0.142f), new Vector3(0.10f, 1.40f, 0.14f), 0.008f, 4);
        UmhangBauen(f, k);
        // Krone fest auf dem Schaedel (0,26 m breit, 0,33 m tief, oben bei 1,90 m): ovaler Reif, Dornen nach oben
        f.Knochen = k("Head");
        f.Folgt = null;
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

    /// <summary>
    /// Zerrissener Umhang des Donnerfuersten. Er liegt am Ruecken an: je Stelle 3 cm hinter dem Koerper (gemessen an den Ecken von Rumpf, Schultern und
    /// Oberschenkeln darunter), unterhalb des Gesaesses faellt er gerade herab; er folgt Rumpf, Schultern und Beinen (ARK-56 Fund 1: vorher stand er als
    /// duennes Brett mit Abstand dahinter, oben stiess der Buckel hindurch). Zwei Lagen Stoff, unten zerrissen.
    /// </summary>
    private static void UmhangBauen(Former f, Func<string, int> k)
    {
        (f.Knochen, f.Grenze, f.KnochenUnten) = (k("spine_03"), 1.2f, k("pelvis"));
        f.Folgt = [.. Rumpf, "clavicle_l", "clavicle_r"];
        string[] deckt = [.. Rumpf, "clavicle_l", "clavicle_r", "thigh_l", "thigh_r"];
        var ruecken = f.Koerperecken(deckt).ToList();
        const int Bahnen = 6, Reihen = 8;
        const float Oben = 1.46f, Unten = 0.50f, Luft = 0.03f;
        float Breite(float y) => 0.21f + ((0.33f - 0.21f) * (Oben - y) / (Oben - Unten));
        // je Reihe von oben nach unten: hinterste Stelle des Koerpers in dieser Hoehe, nie weiter vorn als darueber (der Stoff faellt)
        var tiefe = new float[Bahnen + 1, Reihen + 1];
        for (var j = 0; j <= Bahnen; j++)
        {
            var hinten = float.PositiveInfinity;
            for (var r = 0; r <= Reihen; r++)
            {
                var y = Oben - ((Oben - Unten) * r / Reihen);
                var x = Breite(y) * ((2f * j / Bahnen) - 1);
                var nah = ruecken.Where(p => MathF.Abs(p.Y - y) < 0.07f && MathF.Abs(p.X - x) < 0.09f).Select(p => p.Z).DefaultIfEmpty(float.PositiveInfinity).Min();
                hinten = MathF.Min(hinten, nah);
                tiefe[j, r] = float.IsPositiveInfinity(hinten) ? -0.17f : hinten - Luft;
            }
        }
        // ganz aussen (neben dem Rumpf) liegt nichts darunter: dort so tief wie die Bahn daneben
        for (var r = 0; r <= Reihen; r++)
        {
            tiefe[0, r] = MathF.Min(tiefe[0, r], tiefe[1, r]);
            tiefe[Bahnen, r] = MathF.Min(tiefe[Bahnen, r], tiefe[Bahnen - 1, r]);
        }
        Vector3 P(int j, int r)
        {
            var y = Oben - ((Oben - Unten) * r / Reihen);
            var welle = r == 0 ? 0 : (j % 2 == 0 ? 0.012f : -0.012f) * r / Reihen;
            return new Vector3(Breite(y) * ((2f * j / Bahnen) - 1), y, tiefe[j, r] + welle);
        }
        var dick = new Vector3(0, 0, 0.012f);
        f.Huelle(4, "Umhang", deckt, p => new Vector3(p.X, p.Y, 0.05f));
        for (var j = 0; j < Bahnen; j++)
        {
            for (var r = 0; r < Reihen; r++)
            {
                f.Viereck(Umhang, P(j, r) - dick, P(j + 1, r) - dick, P(j + 1, r + 1) - dick, P(j, r + 1) - dick);
                f.Viereck(Umhang, P(j, r) - dick - dick, P(j, r + 1) - dick - dick, P(j + 1, r + 1) - dick - dick, P(j + 1, r) - dick - dick);
            }
        }
        f.OhneHuelle();
        for (var j = 0; j < Bahnen; j++)
        {
            var (a, b) = (P(j, Reihen) - dick - (dick * 0.5f), P(j + 1, Reihen) - dick - (dick * 0.5f));
            f.Dreieck(Umhang, a, ((a + b) / 2) + new Vector3(0, -0.12f - (0.07f * (j % 2)), -0.01f), b);
        }
        (f.Grenze, f.KnochenUnten) = (float.NegativeInfinity, 0);
    }

    /// <summary>
    /// Langes zerschlissenes Gewand des Engels in einem Stueck vom Hals bis unters Knie (ARK-67 F3: vorher Rock als Rohr und Stola als Drehkasten
    /// darueber, der Arm stach durch die Wand). Oben liegt es am Koerper an: je Hoehe und Richtung so weit wie der Koerper darunter plus 2 cm
    /// (Hals, Brust, Schluesselbeine, Ruecken), damit ein Arm, der am Koerper haengt, draussen bleibt. An den Seiten hat es von der Achsel bis zur
    /// Schulter je eine ovale Aermeloeffnung mit goldener Paspel (um die Achsel und dort, wo der Arm aus dem Rumpf kommt), durch die der Arm kommt.
    /// Ab der Huefte geht es weich in den weiten Rock in Falten ueber, der den Beinen folgt. Goldener Rand am Kragen und am Saum.
    /// </summary>
    private static void Gewand(Former f, Func<string, int> k)
    {
        (f.Knochen, f.Grenze, f.KnochenUnten) = (k("spine_02"), 1.0f, k("pelvis"));
        string[] oben = ["spine_02", "spine_03", "neck_01", "clavicle_l", "clavicle_r"];
        f.Folgt = ["pelvis", "spine_01", .. oben];
        f.Rock = (0.95f, 0.30f, 0.9f);
        string[] deckt = ["pelvis", "spine_01", .. oben, .. Beine];
        const int Teile = 32;
        const float Luft = 0.02f, Huefte = 0.95f, Oval = 0.85f, Falten = 0.10f;
        // Ringe von oben nach unten: anliegend bis zur Huefte, dann Uebergang (bis 0,70 m) in den Rock
        float[] anliegend = [1.56f, 1.52f, 1.48f, 1.44f, 1.40f, 1.36f, 1.32f, 1.28f, 1.24f, 1.20f, 1.15f, 1.10f, 1.05f, 1.00f, Huefte];
        (float R, float Y)[] rock = [(0.19f, 0.82f), (0.20f, 0.70f), (0.23f, 0.45f), (0.25f, 0.30f)];
        rock = f.Anpassen(rock, new Vector3(0, 0, -0.01f), Oval, ["pelvis", "spine_01", .. Beine], 0.04f, Falten);
        var ringe = new List<(float Y, float MitteZ, float[] R)>();
        foreach (var y in anliegend)
        {
            var nah = f.Koerperecken(y < 1.0f ? ["pelvis", "spine_01", .. Beine] : ["pelvis", "spine_01", .. oben]).Where(p => MathF.Abs(p.Y - y) < 0.03f).ToList();
            var mz = (nah.Min(p => p.Z) + nah.Max(p => p.Z)) / 2;
            var r = new float[Teile];
            for (var i = 0; i < Teile; i++)
            {
                var w = i * MathF.Tau / Teile;
                // weitester Punkt des Koerpers in dieser Richtung (Faecher von 1,5 Teilen nach beiden Seiten)
                r[i] = nah.Where(p => MathF.Abs(Mathf.AngleDifference(MathF.Atan2(p.Z - mz, p.X), w)) < 1.5f * MathF.Tau / Teile)
                    .Select(p => new Vector2(p.X, p.Z - mz).Length()).DefaultIfEmpty(0).Max();
            }
            for (var i = 0; i < Teile; i++) { if (r[i] == 0) { r[i] = MathF.Max(r[(i + Teile - 1) % Teile], r[(i + 1) % Teile]); } }
            // glatt: erst das Groessere der Nachbarn (deckt), dann gemittelt
            var g = Enumerable.Range(0, Teile).Select(i => MathF.Max(r[i], MathF.Max(r[(i + Teile - 1) % Teile], r[(i + 1) % Teile]))).ToArray();
            ringe.Add((y, mz, [.. Enumerable.Range(0, Teile).Select(i => ((g[(i + Teile - 1) % Teile] + g[i] + g[(i + 1) % Teile]) / 3) + Luft)]));
        }
        // Uebergang und Rock: von der Form an der Huefte in den ovalen Rock (bei 0,70 m ganz Rock), der Stoff wird nach unten nie enger
        var huefte = ringe[^1];
        for (var j = 0; j < rock.Length; j++)
        {
            var (rr, y) = rock[j];
            var t = Math.Clamp((Huefte - y) / (Huefte - 0.70f), 0, 1);
            var falte = Falten * (j + 1) / rock.Length;
            var mz = Mathf.Lerp(huefte.MitteZ, -0.01f, t);
            var r = new float[Teile];
            for (var i = 0; i < Teile; i++)
            {
                var w = i * MathF.Tau / Teile;
                var oval = rr * Oval / MathF.Sqrt((Oval * Oval * MathF.Cos(w) * MathF.Cos(w)) + (MathF.Sin(w) * MathF.Sin(w)));
                r[i] = MathF.Max(ringe[^1].R[i] * 0.95f, Mathf.Lerp(MathF.Max(huefte.R[i], oval), oval, t)) * (1 + (falte * MathF.Sin(w * 7)));
            }
            ringe.Add((y, mz, r));
        }
        Vector3 P(int ring, int i)
        {
            var (y, mz, r) = ringe[ring];
            var w = (i % Teile) * MathF.Tau / Teile;
            return new Vector3(MathF.Cos(w) * r[i % Teile], y, mz + (MathF.Sin(w) * r[i % Teile]));
        }
        // Punkt auf einem Ring in jeder Richtung (Grad, 0 = links, 90 = vorn): auf der Strecke zwischen den beiden naechsten Ecken des Rings, so
        // liegen Ecken, die zwei Reihen teilen, immer genau aufeinander
        Vector3 Q(int ring, float grad)
        {
            var t = ((grad % 360) + 360) % 360 / 360 * Teile;
            var i = (int)MathF.Floor(t);
            return P(ring, i).Lerp(P(ring, i + 1), t - i);
        }
        // Aermeloeffnungen: an jeder Seite ein Oval um die Achsel (Mitte 1,38 m Hoehe, 20 cm nach oben und unten, 55 Grad um die Seite). Je Ring
        // ist das Gewand vorn von h bis 180 - h Grad und hinten von 180 + h bis 360 - h Grad geschlossen (h = halbe Breite der Oeffnung in dieser
        // Hoehe); jede Reihe teilt beide Stuecke in gleich viele Teile, so laeuft der Rand der Oeffnung glatt schraeg von Ring zu Ring
        static float Halb(float y)
        {
            var dy = (y - 1.38f) / 0.20f;
            return MathF.Abs(dy) >= 1 ? 0 : 55f * MathF.Sqrt(1 - (dy * dy));
        }
        (float Von, float Bis)[] Stuecke(int ring) { var h = Halb(ringe[ring].Y); return [(h, 180 - h), (180 + h, 360 - h)]; }
        const int Spalten = Teile / 2;
        float MitteZ(float y) => y >= ringe[0].Y ? ringe[0].MitteZ : y <= ringe[^1].Y ? ringe[^1].MitteZ
            : ringe.Zip(ringe.Skip(1)).Where(x => y <= x.First.Y && y >= x.Second.Y).Select(x => Mathf.Lerp(x.Second.MitteZ, x.First.MitteZ, (y - x.Second.Y) / (x.First.Y - x.Second.Y))).First();
        float G((float Von, float Bis) st, int n) => Mathf.Lerp(st.Von, st.Bis, n / (float)Spalten);
        f.Huelle(5, "Gewand", deckt, p => new Vector3(0, p.Y, MitteZ(p.Y)));
        for (var j = 0; j < ringe.Count - 1; j++)
        {
            var (oberer, unterer) = (Stuecke(j), Stuecke(j + 1));
            for (var st = 0; st < 2; st++)
            {
                for (var c = 0; c < Spalten; c++)
                {
                    f.Viereck(GewandStoff, Q(j, G(oberer[st], c)), Q(j + 1, G(unterer[st], c)), Q(j + 1, G(unterer[st], c + 1)), Q(j, G(oberer[st], c + 1)));
                }
            }
        }
        f.OhneHuelle();
        // goldene Paspel an jedem Rand einer Oeffnung
        f.Metall = 0.5f;
        for (var j = 0; j < ringe.Count - 1; j++)
        {
            var (ho, hu) = (Halb(ringe[j].Y), Halb(ringe[j + 1].Y));
            if (ho == 0 && hu == 0) { continue; }
            foreach (var (go, gu) in new[] { (ho, hu), (180 - ho, 180 - hu), (180 + ho, 180 + hu), (360 - ho, 360 - hu) })
            {
                f.Stab(Gold, Q(j, go), Q(j + 1, gu), 0.006f, 4);
            }
        }
        // goldener Kragen: ein schmales Band, das vom oberen Rand schraeg nach aussen faellt (nur, wo das Gewand oben geschlossen ist)
        var kragenMitte = new Vector3(0, ringe[0].Y, ringe[0].MitteZ);
        Vector3 K(float g) => Q(0, g) + ((Q(0, g) - kragenMitte).Normalized() * 0.012f) + new Vector3(0, -0.025f, 0);
        foreach (var stueck in Stuecke(0))
        {
            for (var c = 0; c < Spalten; c++) { f.Viereck(Gold, Q(0, G(stueck, c)), K(G(stueck, c)), K(G(stueck, c + 1)), Q(0, G(stueck, c + 1))); }
        }
        // goldener Saum unten, darunter die Zacken
        var unten = ringe.Count - 1;
        for (var i = 0; i < Teile; i++)
        {
            Vector3 S(int n) => ((P(unten, n) - new Vector3(0, ringe[unten].Y, ringe[unten].MitteZ)) * 1.02f) + new Vector3(0, ringe[unten].Y - 0.03f, ringe[unten].MitteZ);
            f.Viereck(Gold, P(unten, i), S(i), S(i + 1), P(unten, i + 1));
        }
        f.Metall = 0;
        for (var i = 0; i < Teile; i++)
        {
            Vector3 S(int n) => ((P(unten, n) - new Vector3(0, ringe[unten].Y, ringe[unten].MitteZ)) * 1.02f) + new Vector3(0, ringe[unten].Y - 0.03f, ringe[unten].MitteZ);
            var mitte = (S(i) + S(i + 1)) / 2;
            var zacke = 0.16f * (0.55f + (0.45f * MathF.Abs(MathF.Sin(i * 2.3f))));
            f.Dreieck(GewandStoff, S(i), new Vector3(mitte.X * 1.03f, mitte.Y - zacke, ((mitte.Z - ringe[unten].MitteZ) * 1.03f) + ringe[unten].MitteZ), S(i + 1));
        }
        (f.Grenze, f.KnochenUnten, f.Rock) = (float.NegativeInfinity, 0, null);
        // der Heiligenschein ist ein eigenes Netz (Schein()), das dem Kopf folgt, aber immer aufrecht steht (ARK-67 F8)
    }

    /// <summary>Nur fuer die Gegenprobe der Kleidprobe (ARK-67 F3): das Gewand des Engels, wie es vor ARK-67 war.</summary>
    private static void GewandAlt(Former f, Func<string, int> k)
    {
        // langes zerschlissenes Gewand in Falten mit goldenem Saum von der Brust bis unters Knie; es folgt Rumpf und Beinen und ist so weit, dass es den
        // Koerper in der Ruhelage mit 3 cm Luft umschliesst (ARK-56 Fund 1). Oben reicht es bis unter die Stola (ARK-63 Fund 3: vorher endete es an der
        // Huefte als offenes Rohr, darueber stand eine flache Schaerpe ab)
        (f.Knochen, f.Grenze, f.KnochenUnten) = (k("spine_02"), 1.0f, k("pelvis"));
        f.Folgt = Rumpf;
        f.Rock = (0.95f, 0.30f, 0.9f);
        var mitte = new Vector3(0, 0, -0.01f);
        (float, float)[] rock = [(0.15f, 1.36f), (0.19f, 1.24f), (0.17f, 1.10f), (0.18f, 0.95f), (0.20f, 0.70f), (0.23f, 0.45f), (0.25f, 0.30f)];
        string[] deckt = ["pelvis", "spine_01", "spine_02", .. Beine];
        rock = f.Anpassen(rock, mitte, 0.85f, deckt, 0.04f, 0.10f);
        f.Huelle(5, "Gewand", deckt, Achse(mitte));
        f.Drehen(rock, mitte, 28, _ => GewandStoff, oval: 0.85f, falten: 0.10f);
        f.OhneHuelle();
        var (rs, ys) = rock[^1];
        f.Metall = 0.5f;
        f.Drehen([(rs, ys), (rs * 1.02f, ys - 0.03f)], mitte, 28, _ => Gold, oval: 0.85f, falten: 0.10f);
        f.Metall = 0;
        f.Saum(GewandStoff, mitte, rs * 1.02f, ys - 0.03f, 0.16f, 28, falten: 0.10f, oval: 0.85f);
        (f.Grenze, f.KnochenUnten, f.Rock) = (float.NegativeInfinity, 0, null);
        // Stola ueber Schultern und Brust mit goldenem Rand: sie deckt den oberen Rand des Gewands und folgt Hals, Brust, Schluesselbeinen
        // (wie der Schulterumhang des Gloeckners; ersetzt die flache Schaerpe)
        f.Knochen = k("neck_01");
        f.Folgt = ["neck_01", "spine_03", "spine_02", "clavicle_l", "clavicle_r"];
        var um = new Vector3(0, 0, -0.02f);
        (float, float)[] stola = [(0.13f, 1.53f), (0.20f, 1.47f), (0.26f, 1.38f), (0.28f, 1.28f)];
        stola = f.Anpassen(stola, um, 0.8f, ["neck_01", "spine_03", "clavicle_l", "clavicle_r"], 0.05f, 0.06f, faellt: false);
        f.Huelle(6, "Stola", ["neck_01", "spine_03", "clavicle_l", "clavicle_r"], Achse(um));
        f.Drehen(stola, um, 20, _ => GewandStoff, oval: 0.8f, falten: 0.06f);
        f.OhneHuelle();
        var (rst, yst) = stola[^1];
        f.Metall = 0.5f;
        f.Drehen([(rst, yst), (rst * 1.02f, yst - 0.025f)], um, 20, _ => Gold, oval: 0.8f, falten: 0.06f);
        f.Metall = 0;
        // der Heiligenschein ist ein eigenes Netz (Schein()), das dem Kopf folgt, aber immer aufrecht steht (ARK-67 F8)
    }

    /// <summary>Heiligenschein (Meter im Modell): Radius des Rings und Dicke.</summary>
    public const float ScheinRadius = 0.12f, ScheinDicke = 0.015f;

    /// <summary>
    /// Mitte des Scheins gegenueber dem Kopfknochen (Meter im Modell, aufrecht: x links, y oben, z vorn): 0,48 m ueber dem Kopfknochen (in Ruhe
    /// 2,05 m, Scheitel 1,965 m) und 0,24 m hinter ihm. Ausgemessen mit der Kleidprobe ueber alle Haltungen: naeher an den Kopf beruehrt der Ring in
    /// Hit_Chest (Kopf schlaegt nach hinten) Kopf oder Hoerner; so bleiben mindestens 4 cm Luft.
    /// </summary>
    public static readonly Vector3 ScheinVersatz = new(0, 0.48f, -0.24f);

    /// <summary>
    /// Heiligenschein: gebrochener goldener Ring, senkrecht, die Luecke unten am Nacken. Er haengt nicht an den Knochen, sondern folgt dem Kopf und
    /// bleibt aufrecht (ARK-67 F8: am Kopfknochen lag er je nach Haltung waagerecht ueber dem Kopf oder senkrecht dahinter; ARK-63 F2: kein Stab).
    /// </summary>
    public static ArrayMesh Schein()
    {
        var f = new Former(Transform3D.Identity) { Metall = 0.5f };
        f.Wulst(Gold, Vector3.Zero, Vector3.Back, ScheinRadius, ScheinDicke, (MathF.PI / 2) + 0.5f, (MathF.PI / 2) + 0.5f + 5.2f);
        return f.Netz();
    }

    /// <summary>Lage des Scheins: <paramref name="kopf"/> = Kopfknochen, <paramref name="aufrecht"/> = Drehung der Figur (y oben, z vorn), <paramref name="k"/> = Meter je Modellmeter.</summary>
    public static Transform3D ScheinLage(Vector3 kopf, Basis aufrecht, float k) => new(aufrecht * Basis.FromScale(Vector3.One * k), kopf + (aufrecht * (ScheinVersatz * k)));

    /// <summary>Punkte der Mittellinie des Scheins (im Netz von <see cref="Schein"/>), fuer Proben.</summary>
    public static IEnumerable<Vector3> ScheinLinie(int n) => Enumerable.Range(0, n).Select(i => new Vector3(MathF.Cos(i * MathF.Tau / n), MathF.Sin(i * MathF.Tau / n), 0) * ScheinRadius);

    /// <summary>Was pendelt oder schlaegt (Meter in der Welt): Glocke am Seil (Ursprung = Faust) bzw. Fluegel (Ursprung = zwischen den Schultern); keins beim Donnerfuersten.</summary>
    public static ArrayMesh? Beweglich(WachtBossArt art)
    {
        var f = new Former(Transform3D.Identity);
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
    /// eine Reihe kurzer Deckfedern; jede Feder hat Dicke. Der Heiligenschein sitzt nicht hier, sondern schwebt am Kopf (<see cref="Gewand"/>).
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
    }
}
