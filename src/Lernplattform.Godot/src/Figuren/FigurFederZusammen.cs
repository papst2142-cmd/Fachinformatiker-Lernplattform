// A 1.65.0 (Weisung P12-955 R3): haelt die Rock-Ketten nach den Federn zusammen. Der Simulator (FigurFeder) bewegt jede Kette fuer sich
// (Scharnier in ihrer Ebene); beim Bodensitz und in der Hocke liefen Nachbarketten weit auseinander, der Stoff dazwischen lag als flaches
// Brett oder Lappen. Dieser Schritt laeuft im Skelett direkt nach dem Simulator: ist der Abstand zweier Nachbar-Gelenke derselben Hoehe
// groesser als Dehnung mal Ruhe-Abstand, ziehen beide Gelenke je zur Haelfte zueinander; danach schiebt derselbe Durchgang jedes Gelenk
// wieder aus den Bein-Kapseln des Simulators (sonst zieht der Ausgleich den Stoff ins Knie). Danach werden die Knochen jeder Kette von oben
// nach unten auf die neuen Gelenke gedreht. Das erste Gelenk (Bund) bleibt, wo es ist.
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public sealed partial class FigurFederZusammen : SkeletonModifier3D
{
    /// <summary>Hoechste Dehnung zwischen Nachbarketten (Vielfaches des Ruhe-Abstands derselben Hoehe).</summary>
    public static float Dehnung = FigurFeder.WertVon("B2FEDERDEHNUNG", 1.3f);

    /// <summary>Durchgaenge des Ausgleichs je Bild.</summary>
    public static int Durchgaenge = (int)FigurFeder.WertVon("B2FEDERDURCH", 3f);

    private int[,]? _knochen;
    private float[]? _ruhe;

    public static FigurFederZusammen? Von(Skeleton3D sk) => sk.GetNodeOrNull<FigurFederZusammen>("RockZusammen");

    private bool Vorbereiten(Skeleton3D sk)
    {
        if (_knochen is not null) { return true; }
        var k = new int[FigurFeder.Ketten, FigurFeder.Glieder];
        for (var c = 0; c < FigurFeder.Ketten; c++)
        {
            for (var g = 0; g < FigurFeder.Glieder; g++)
            {
                k[c, g] = sk.FindBone(FigurFeder.Name(c, g));
                if (k[c, g] < 0) { return false; }
            }
        }
        var ruhe = new float[FigurFeder.Glieder];
        for (var g = 0; g < FigurFeder.Glieder; g++)
        {
            var summe = 0f;
            for (var c = 0; c < FigurFeder.Ketten; c++)
            {
                summe += sk.GetBoneGlobalRest(k[c, g]).Origin.DistanceTo(sk.GetBoneGlobalRest(k[(c + 1) % FigurFeder.Ketten, g]).Origin);
            }
            ruhe[g] = summe / FigurFeder.Ketten;
        }
        _knochen = k;
        _ruhe = ruhe;
        return true;
    }

    public override void _ProcessModificationWithDelta(double delta)
    {
        var sk = GetSkeleton();
        if (sk is null || !Vorbereiten(sk)) { return; }
        Ausgleichen(sk, _knochen!, _ruhe!);
    }

    /// <summary>Ausgleich (auch fuer Bau und Pruefung, die das Skelett Bild fuer Bild selbst rechnen).</summary>
    public static void Ausgleichen(Skeleton3D sk, int[,] kn, float[] ruhe)
    {
        const int K = FigurFeder.Ketten, G = FigurFeder.Glieder;
        var p = new Vector3[K, G];
        for (var c = 0; c < K; c++)
        {
            for (var g = 0; g < G; g++) { p[c, g] = sk.GetBoneGlobalPose(kn[c, g]).Origin; }
        }
        // Kapseln des Simulators im Skelettraum (Strecke und Radius plus Gelenkradius)
        var kaps = new List<(Vector3 A, Vector3 E, float R)>();
        // Gelenkradius je Kette wie im Simulator (gleitet mit der Vorgabe, FigurFeder.GelenkRadiusLos)
        var gr = new float[K];
        for (var c = 0; c < K; c++) { gr[c] = FigurFeder.GelenkRadius; }
        if (FigurFeder.Von(sk) is { } sim)
        {
            if (sim.SettingCount == K) { for (var c = 0; c < K; c++) { gr[c] = sim.GetJointRadius(c, 0); } }
            foreach (var k in sim.GetChildren().OfType<SpringBoneCollisionCapsule3D>())
            {
                var b = sk.FindBone(k.BoneName);
                if (b < 0) { continue; }
                var t = sk.GetBoneGlobalPose(b) * new Transform3D(new Basis(k.RotationOffset), k.PositionOffset);
                var h = (k.Height * 0.5f) - k.Radius;
                kaps.Add((t * new Vector3(0f, -h, 0f), t * new Vector3(0f, h, 0f), k.Radius));
            }
        }
        var bewegt = false;
        for (var d = 0; d < Durchgaenge; d++)
        {
            for (var g = 1; g < G; g++)
            {
                var max = ruhe[g] * Dehnung;
                for (var c = 0; c < K; c++)
                {
                    var n = (c + 1) % K;
                    var v = p[n, g] - p[c, g];
                    var l = v.Length();
                    if (l <= max || l < 1e-6f) { continue; }
                    var korr = v * ((l - max) * 0.5f / l);
                    p[c, g] += korr;
                    p[n, g] -= korr;
                    bewegt = true;
                }
            }
            if (!bewegt) { break; }
            for (var c = 0; c < K; c++)
            {
                for (var g = 1; g < G; g++)
                {
                    foreach (var (a, e, r) in kaps)
                    {
                        var ab = e - a;
                        var tt = ab.LengthSquared() < 1e-12f ? 0f : Mathf.Clamp((p[c, g] - a).Dot(ab) / ab.LengthSquared(), 0f, 1f);
                        var nah = a + (ab * tt);
                        var v = p[c, g] - nah;
                        var l = v.Length();
                        var rr = r + gr[c];
                        if (l >= rr || l < 1e-6f) { continue; }
                        p[c, g] = nah + (v * (rr / l));
                    }
                }
            }
        }
        if (!bewegt) { return; }
        // Knochen von oben nach unten auf die neuen Gelenke drehen (Laenge bleibt, nur die Richtung folgt)
        for (var c = 0; c < K; c++)
        {
            for (var g = 0; g < G - 1; g++)
            {
                var t = sk.GetBoneGlobalPose(kn[c, g]);
                var kind = sk.GetBonePose(kn[c, g + 1]).Origin;
                var jetzt = t.Basis * kind;
                var soll = p[c, g + 1] - t.Origin;
                if (jetzt.LengthSquared() < 1e-12f || soll.LengthSquared() < 1e-12f) { continue; }
                var achse = jetzt.Cross(soll);
                var w = jetzt.AngleTo(soll);
                if (w < 1e-5f || achse.LengthSquared() < 1e-12f) { continue; }
                t.Basis = new Basis(achse.Normalized(), w) * t.Basis;
                sk.SetBoneGlobalPose(kn[c, g], t);
            }
        }
    }

    /// <summary>Wie <see cref="_ProcessModificationWithDelta"/>, fuer ein Skelett ohne eigenen Schritt (Bau, Pruefung).</summary>
    public void Jetzt(Skeleton3D sk)
    {
        if (Vorbereiten(sk)) { Ausgleichen(sk, _knochen!, _ruhe!); }
    }
}
