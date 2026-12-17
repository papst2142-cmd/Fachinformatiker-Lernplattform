// Rock 4 (Probe): beim Hinlegen zum Kriechen dreht das Becken schnell nach vorn; die Rock-Glieder bleiben durch ihre Traegheit
// zurueck, der Rock schlaegt hinten hoch und man sieht am Guertel hinein. Dieser Schritt vor dem Simulator misst die Drehgeschwindigkeit
// des Beckens und macht die Glieder 1..OberGlieder fuer kurze Zeit steifer (Ziel), solange das Becken schnell dreht. Sonst gelten die
// festen Werte (dauernd steifer machte Hocke und Rennen schlechter). Gemessen (Rock 4, Rundum-Ablauf): Beckendrehung beim Hinlegen
// zum Kriechen bis 439 Grad/s, Hocke 142, Rennen 40; darum ab 200 Grad/s, voll ab 350. Werte 6 (Mitte) und 3 (erstes Glied) aus 9
// Varianten: Huefte beim Hinlegen Kleid 5417 -> 995, Bluse+Rock 6188 -> 513, alle anderen Abschnitte bildgleich.
// Schalter B2FEDERSCHWUNG=0 nur fuer Vergleichsbilder (Stand ohne).
using System;
using System.Globalization;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public sealed partial class FigurFederSchwung : SkeletonModifier3D
{
    private static float W(string n, float v) =>
        float.TryParse(System.Environment.GetEnvironmentVariable(n), NumberStyles.Float, CultureInfo.InvariantCulture, out var w) ? w : v;

    /// <summary>Steifheit der Mitte bei schneller Drehung (0 = aus).</summary>
    public static readonly float Ziel = W("B2FEDERSCHWUNG", 6f);

    /// <summary>Steifheit des ersten Glieds bei schneller Drehung (0 = bleibt).</summary>
    public static readonly float Ziel0 = W("B2FEDERSCHWUNG0", 3f);

    /// <summary>Drehgeschwindigkeit des Beckens (Grad je s): ab W0 beginnt, ab W1 gilt voll das Ziel.</summary>
    public static readonly float W0 = W("B2FEDERSCHWUNGW0", 200f), W1 = W("B2FEDERSCHWUNGW1", 350f);

    /// <summary>Abklingen des Anteils (je s).</summary>
    public static readonly float Ab = W("B2FEDERSCHWUNGAB", 4f);

    public static readonly bool Log = System.Environment.GetEnvironmentVariable("B2FEDERSCHWUNGLOG") == "1";

    private Basis? _vor;
    private float _f, _max;
    private int _n;

    public override void _ProcessModificationWithDelta(double delta)
    {
        if (GetSkeleton() is not { } sk || FigurFeder.Von(sk) is not { } sim || sim.SettingCount == 0 || delta <= 0) { return; }
        var becken = sk.FindBone("pelvis");
        if (becken < 0) { return; }
        var b = sk.GetBoneGlobalPose(becken).Basis.Orthonormalized();
        var w = 0f;
        if (_vor is { } v)
        {
            var q = (v.Inverse() * b).GetRotationQuaternion().Normalized();
            w = Mathf.RadToDeg(2f * MathF.Acos(Math.Clamp(MathF.Abs(q.W), 0f, 1f))) / (float)delta;
        }
        _vor = b;
        var soll = Math.Clamp((w - W0) / Math.Max(1f, W1 - W0), 0f, 1f);
        _f = soll > _f ? soll : Math.Max(soll, _f - (Ab * (float)delta));
        _max = Math.Max(_max, w);
        if (Log && ++_n % 15 == 0) { GD.Print($"SCHWUNG max {_max:F0} f {_f:F2}"); _max = 0f; }
        if (Ziel <= 0f) { return; }
        var st = FigurFeder.SteifheitMitte + ((Ziel - FigurFeder.SteifheitMitte) * _f);
        for (var c = 0; c < sim.SettingCount; c++)
        {
            for (var j = 1; j <= FigurFeder.OberGlieder && j < sim.GetJointCount(c); j++) { sim.SetJointStiffness(c, j, st); }
            if (Ziel0 > 0f) { sim.SetJointStiffness(c, 0, FigurFeder.Steifheit + ((Ziel0 - FigurFeder.Steifheit) * _f)); }
        }
    }
}
