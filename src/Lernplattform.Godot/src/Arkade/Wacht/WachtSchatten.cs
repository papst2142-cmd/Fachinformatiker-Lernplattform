using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotSpiel.Arkade.Rpg;

namespace Lernplattform.GodotSpiel.Arkade.Wacht;

/// <summary>
/// Schatten aller Figuren in einem Zeichenaufruf (Nicos Grenze 125 000 / 32, Weisung ARK-77). Jede Figur wirft ihn mit wenigen einfachen Koerpern, die an
/// ihren Knochen haengen (Rumpf, Kopf, Arme, Beine, Schwert), statt mit ihrem ganzen Netz: das Licht der Laterne zeichnet fuer seinen Schatten jede Figur in
/// bis zu fuenf Richtungen, mit neun Gegnern waren das im Kampf ueber 100 000 Dreiecke nur fuer Schatten. Die Koerper werden am Netz der Figur ausgemessen,
/// nicht von Hand gesetzt. Zu sehen ist davon nur der Schatten.
/// </summary>
public sealed partial class WachtSchatten : MultiMeshInstance3D
{
    /// <summary>Ein Koerper am Knochen: <c>Lage</c> bringt den Einheitskoerper in den Raum des Knochens.</summary>
    public readonly record struct Teil(int Knochen, Transform3D Lage);

    private const int Hoechstens = 400, Seiten = 6;

    /// <summary>Knochen mit eigenem Koerper; alle anderen (Finger, Zehen, Hals) zaehlen zum naechsten davon ueber ihnen.</summary>
    private static readonly string[] Glieder = ["pelvis", "spine_02", "Head", "upperarm_l", "lowerarm_l", "upperarm_r", "lowerarm_r", "thigh_l", "calf_l", "foot_l", "thigh_r", "calf_r", "foot_r"];

    /// <summary>Dreiecke eines Koerpers (drei Ringe von Vierecken und zwei Deckel).</summary>
    public const int Dreiecke = (Seiten * 6) + ((Seiten - 2) * 2);

    private static ArrayMesh? _koerper;
    private int _n;

    /// <summary>Als Feld gehalten und nie ueber <c>Multimesh</c> geholt (ARK-103, siehe <see cref="Rpg.RpgHalten"/>): vorher war es in jedem Bild zigmal ein neuer Griff.</summary>
    private MultiMesh _koerperliste = null!;

    public static WachtSchatten Bauen(uint ebenen, Aabb raum)
    {
        var liste = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = _koerper ??= Koerper(), InstanceCount = Hoechstens, VisibleInstanceCount = 0 };
        return new() { Name = "Figurenschatten", Layers = ebenen, CustomAabb = raum, CastShadow = ShadowCastingSetting.ShadowsOnly, Multimesh = liste, _koerperliste = liste };
    }

    /// <summary>Sechskantsaeule laengs y von -1 bis 1 mit Halbmesser 1, an beiden Enden abgerundet.</summary>
    private static ArrayMesh Koerper()
    {
        var netz = new SurfaceTool();
        netz.Begin(Mesh.PrimitiveType.Triangles);
        (float Y, float R)[] ringe = [(-1, 0.6f), (-0.8f, 1), (0.8f, 1), (1, 0.6f)];
        foreach (var (y, r) in ringe)
        {
            for (var i = 0; i < Seiten; i++) { netz.AddVertex(new Vector3(MathF.Cos(i * MathF.Tau / Seiten) * r, y, MathF.Sin(i * MathF.Tau / Seiten) * r)); }
        }
        void Dreieck(int a, int b, int c) { netz.AddIndex(a); netz.AddIndex(b); netz.AddIndex(c); }
        for (var k = 0; k < ringe.Length - 1; k++)
        {
            for (var i = 0; i < Seiten; i++)
            {
                var (a, b) = ((k * Seiten) + i, (k * Seiten) + ((i + 1) % Seiten));
                Dreieck(a, b, a + Seiten);
                Dreieck(b, b + Seiten, a + Seiten);
            }
        }
        var oben = (ringe.Length - 1) * Seiten;
        for (var i = 1; i < Seiten - 1; i++) { Dreieck(0, i + 1, i); Dreieck(oben, oben + i, oben + i + 1); }
        return RpgHalten.Fest(netz.Commit());
    }

    /// <summary>
    /// Koerper einer Figur aus ihren Ecken in der Ruhelage (Knochen, an dem die Ecke haengt, und Lage im Raum des Skeletts): je Glied einer, laengs der
    /// Richtung, in der es am laengsten ist. Hoerner bekommen je zwei eigene, sonst wuerfe der Kopf einen Klotz mit ihnen.
    /// </summary>
    public static Teil[] Vermessen(Skeleton3D sk, IEnumerable<(int Knochen, Vector3 Ort)> ecken)
    {
        var glied = new int[sk.GetBoneCount()];
        for (var b = 0; b < glied.Length; b++)
        {
            for (glied[b] = b; glied[b] >= 0 && !Glieder.Contains(sk.GetBoneName(glied[b])); glied[b] = sk.GetBoneParent(glied[b])) { }
        }
        var kopf = sk.FindBone("Head");
        var teile = new List<Teil>();
        foreach (var g in ecken.Where(e => glied[e.Knochen] >= 0).GroupBy(e => (Glied: glied[e.Knochen], Horn: glied[e.Knochen] == kopf && WachtBossGestalt.Horn(e.Ort) ? MathF.Sign(e.Ort.X) : 0)))
        {
            var hinein = sk.GetBoneGlobalRest(g.Key.Glied).AffineInverse();
            var orte = g.Select(e => hinein * e.Ort).ToArray();
            if (g.Key.Horn == 0) { teile.Add(new Teil(g.Key.Glied, Anpassen(orte))); continue; }
            // das gebogene Horn in der Mitte geteilt, die Haelften ueberlappen etwas
            var ganz = Anpassen(orte).AffineInverse();
            teile.Add(new Teil(g.Key.Glied, Anpassen([.. orte.Where(o => (ganz * o).Y < 0.4f)])));
            teile.Add(new Teil(g.Key.Glied, Anpassen([.. orte.Where(o => (ganz * o).Y > -0.4f)])));
        }
        return [.. teile];
    }

    /// <summary>
    /// Einheitskoerper so gedreht und gestreckt, dass er diese Ecken nachbildet: laengs der Richtung mit der groessten Streuung, quer dazu so dick wie die
    /// Ecken im Mittel stehen (einzelne Ausreisser wie Schulteransatz oder Finger blaehen ihn nicht auf).
    /// </summary>
    private static Transform3D Anpassen(Vector3[] orte)
    {
        var mitte = orte.Aggregate(Vector3.Zero, (a, o) => a + o) / orte.Length;
        float Streuung(Vector3 a, Vector3 b) => orte.Sum(o => (o - mitte).Dot(a) * (o - mitte).Dot(b)) / orte.Length;
        var laengs = new Vector3(0.5f, 0.7f, 0.5f).Normalized();
        for (var i = 0; i < 40; i++)
        {
            var neu = new Vector3(Streuung(Vector3.Right, laengs), Streuung(Vector3.Up, laengs), Streuung(Vector3.Back, laengs));
            if (neu.IsZeroApprox()) { break; }
            laengs = neu.Normalized();
        }
        var (u, v) = (laengs.Cross(MathF.Abs(laengs.X) < 0.7f ? Vector3.Right : Vector3.Up).Normalized(), Vector3.Zero);
        v = laengs.Cross(u);
        var dreh = 0.5f * MathF.Atan2(2 * Streuung(u, v), Streuung(u, u) - Streuung(v, v));
        var z = (u * MathF.Cos(dreh)) + (v * MathF.Sin(dreh));
        var x = laengs.Cross(z);
        var werte = orte.Select(o => (o - mitte).Dot(laengs)).Order().ToArray();
        var (von, bis) = (werte[(int)(werte.Length * 0.02f)], werte[(int)((werte.Length - 1) * 0.98f)]);
        // Ecken auf einem Rohr vom Halbmesser r streuen je Querrichtung um r / Wurzel 2
        float Dick(Vector3 a) => MathF.Max(0.01f, MathF.Sqrt(2 * Streuung(a, a)));
        return new Transform3D(new Basis(x * Dick(x), laengs * MathF.Max(0.01f, (bis - von) / 2), z * Dick(z)), mitte + (laengs * ((von + bis) / 2)));
    }

    /// <summary>Der Einheitskoerper fuellt diesen Kasten, laengs dessen laengster Seite.</summary>
    public static Transform3D Kasten(Aabb k)
    {
        var h = k.Size / 2;
        var (x, y, z) = (new Vector3(h.X, 0, 0), new Vector3(0, h.Y, 0), new Vector3(0, 0, h.Z));
        // reihum getauscht, damit die Dreiecke nie nach innen zeigen
        var basis = h.X >= h.Y && h.X >= h.Z ? new Basis(z, x, y) : h.Y >= h.Z ? new Basis(x, y, z) : new Basis(y, z, x);
        return new Transform3D(basis, k.Position + h);
    }

    public void Anfang() => _n = 0;

    public void Dazu(Skeleton3D sk, Teil[] teile)
    {
        var welt = sk.GlobalTransform;
        foreach (var t in teile) { Dazu(welt * sk.GetBoneGlobalPose(t.Knochen) * t.Lage); }
    }

    public void Dazu(Transform3D lage)
    {
        if (_n < Hoechstens) { _koerperliste.SetInstanceTransform(_n++, lage); }
    }

    public void Ende() => _koerperliste.VisibleInstanceCount = _n;
}
