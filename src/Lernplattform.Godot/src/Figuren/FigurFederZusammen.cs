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
        Ausgleichen(sk, _knochen!, _ruhe!, Laufen);
    }

    /// <summary>Rock 13: Anteil 0..1 Gehen/Joggen/Rennen (Spielfigur.Takt, weich); nur dann schiebt der Ausgleich auch die Mitten zwischen
    /// den Gelenken aus den Bein-Kapseln. Beim Sitzen, in der Hocke und beim Kriechen bleibt der Stoff wie bisher (Nico: nur Markiertes aendern).</summary>
    public float Laufen;

    /// <summary>Ausgleich (auch fuer Bau und Pruefung, die das Skelett Bild fuer Bild selbst rechnen).</summary>
    public static void Ausgleichen(Skeleton3D sk, int[,] kn, float[] ruhe, float laufen = 0f)
    {
        const int K = FigurFeder.Ketten, G = FigurFeder.Glieder;
        var p = new Vector3[K, G];
        for (var c = 0; c < K; c++)
        {
            for (var g = 0; g < G; g++) { p[c, g] = sk.GetBoneGlobalPose(kn[c, g]).Origin; }
        }
        // Kapseln des Simulators im Skelettraum (Strecke und Radius plus Gelenkradius)
        var kaps = new List<(Vector3 A, Vector3 E, float R)>();
        if (FigurFeder.Von(sk) is { } sim)
        {
            foreach (var k in sim.GetChildren().OfType<SpringBoneCollisionCapsule3D>())
            {
                var b = sk.FindBone(k.BoneName);
                if (b < 0) { continue; }
                var t = sk.GetBoneGlobalPose(b) * new Transform3D(new Basis(k.RotationOffset), k.PositionOffset);
                var h = (k.Height * 0.5f) - k.Radius;
                kaps.Add((t * new Vector3(0f, -h, 0f), t * new Vector3(0f, h, 0f), k.Radius + FigurFeder.GelenkRadius));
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
                        if (l >= r || l < 1e-6f) { continue; }
                        p[c, g] = nah + (v * (r / l));
                    }
                }
            }
        }
        // Rock 13 (Nico 19.12.2026 09:44 MEZ, Rennen: Bein sticht zwischen zwei Ketten durch den Stoff): der Stoff liegt zwischen den
        // Gelenken als gerade Strecke; auch die Mitten zwischen Nachbarketten und zwischen zwei Gliedern muessen ausserhalb der
        // Bein-Kapseln liegen (plus Zwischen), sonst werden die beteiligten Gelenke um den Fehlbetrag nach aussen geschoben.
        if (Zwischen >= 0f && kaps.Count > 0 && laufen > 0f)
        {
            for (var d = 0; d < Durchgaenge; d++)
            {
                var geschoben = false;
                for (var c = 0; c < K; c++)
                {
                    var n = (c + 1) % K;
                    for (var g = 1; g < G; g++)
                    {
                        geschoben |= Mitte(p, kaps, laufen, (c, g), (n, g), null, null);
                        if (g + 1 < G)
                        {
                            geschoben |= Mitte(p, kaps, laufen, (c, g), (c, g + 1), null, null);
                            geschoben |= Mitte(p, kaps, laufen, (c, g), (n, g), (c, g + 1), (n, g + 1));
                        }
                    }
                }
                bewegt |= geschoben;
                if (!geschoben) { break; }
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

    /// <summary>Rock 13 (Nico 19.12.2026 11:11 MEZ OK, Video Rock13_*_Joggen_Rennen_Fix): Zugabe (m) fuer die Mitten zwischen den
    /// Gelenken; kleiner 0 = aus. Rennen Kleid 112 -> 1 von 150 Bildern mit Haut durch den Stoff, Rock 66 -> 0.</summary>
    public static float Zwischen = FigurFeder.WertVon("B2FEDERZWISCHEN", 0.02f);

    /// <summary>Rock 13: Zugabe (m) fuer Mitten mit einem Glied ab FigurFeder.GelenkUntenAb (Saum).</summary>
    public static float ZwischenUnten = FigurFeder.WertVon("B2FEDERZWISCHENU", 0.04f);

    /// <summary>Mitte der Gelenke a, b (und c, d) aus den Kapseln schieben; true, wenn etwas geschoben wurde.</summary>
    private static bool Mitte(Vector3[,] p, List<(Vector3 A, Vector3 E, float R)> kaps, float laufen, (int C, int G) a, (int C, int G) b, (int C, int G)? c, (int C, int G)? d)
    {
        var teile = c is null ? new[] { a, b } : new[] { a, b, c.Value, d!.Value };
        var m = Vector3.Zero;
        foreach (var t in teile) { m += p[t.C, t.G]; }
        m /= teile.Length;
        var ja = false;
        foreach (var (ka, ke, r) in kaps)
        {
            var ab = ke - ka;
            var tt = ab.LengthSquared() < 1e-12f ? 0f : Mathf.Clamp((m - ka).Dot(ab) / ab.LengthSquared(), 0f, 1f);
            var nah = ka + (ab * tt);
            var v = m - nah;
            var l = v.Length();
            var soll = r + (teile.Max(t => t.G) >= FigurFeder.GelenkUntenAb ? ZwischenUnten : Zwischen);
            if (l >= soll || l < 1e-6f) { continue; }
            var schub = v * ((soll - l) / l * laufen);
            foreach (var t in teile) { p[t.C, t.G] += schub; }
            m += schub;
            ja = true;
        }
        return ja;
    }

    /// <summary>Wie <see cref="_ProcessModificationWithDelta"/>, fuer ein Skelett ohne eigenen Schritt (Bau, Pruefung).</summary>
    public void Jetzt(Skeleton3D sk)
    {
        if (Vorbereiten(sk)) { Ausgleichen(sk, _knochen!, _ruhe!); }
    }
}
