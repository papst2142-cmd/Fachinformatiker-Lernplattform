using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil.Arkade.Rpg;

namespace Lernplattform.GodotSpiel.Arkade.Rpg;

/// <summary>Runder Stab laengs eines Knochens: Anfang, Ende, Dicke (Meter bei 1,80 m).</summary>
public sealed record RpgGlied(string Name, int Von, int Bis, float Dicke);

/// <summary>
/// Niemand steht im anderen. Die Regeln halten die Figuren schon auseinander (<see cref="RpgWelt"/>), kennen aber nur Kreise am Boden. Arme und
/// Beine greifen weiter aus: hier ruecken die gezeichneten Figuren in jedem Bild so weit auseinander, dass sich auch Glieder nicht durchdringen.
/// Die Regeln merken davon nichts, gleiche Eingaben ergeben weiter dieselbe Runde.
/// </summary>
public static class RpgAbstand
{
    private static readonly (string Name, string Von, string Bis)[] Aufbau =
    [
        ("Rumpf", "spine_01", "spine_03"), ("Brust", "spine_03", "neck_01"), ("Kopf", "neck_01", "Head"),
        ("Oberschenkel", "thigh_l", "calf_l"), ("Oberschenkel", "thigh_r", "calf_r"), ("Unterschenkel", "calf_l", "foot_l"), ("Unterschenkel", "calf_r", "foot_r"),
        ("Oberarm", "upperarm_l", "lowerarm_l"), ("Oberarm", "upperarm_r", "lowerarm_r"), ("Unterarm", "lowerarm_l", "middle_01_l"), ("Unterarm", "lowerarm_r", "middle_01_r"),
    ];

    /// <summary>Dicken nach den Koerpern in <see cref="RpgKoerper"/>, beim Helden nach seiner Kleidung.</summary>
    private static float Dicke(WesenArt art, string glied)
    {
        var d = art switch { WesenArt.Seelenfresser => 1.45f, WesenArt.Aschling => 1.12f, _ => 1f };
        return art switch
        {
            WesenArt.Held => glied switch { "Rumpf" => 0.14f, "Brust" => 0.15f, "Kopf" => 0.12f, "Oberschenkel" => 0.095f, "Unterschenkel" => 0.085f, "Oberarm" => 0.07f, _ => 0.06f },
            WesenArt.Krieger => glied switch { "Rumpf" => 0.09f, "Brust" => 0.13f, "Kopf" => 0.11f, "Oberschenkel" => 0.05f, "Unterschenkel" => 0.045f, "Oberarm" => 0.045f, _ => 0.038f },
            _ => d * glied switch { "Rumpf" => 0.12f, "Brust" => 0.15f, "Kopf" => 0.10f, "Oberschenkel" => 0.092f, "Unterschenkel" => 0.066f, "Oberarm" => 0.068f, _ => 0.058f },
        };
    }

    public static RpgGlied[] Glieder(WesenArt art, Skeleton3D sk) => [.. Aufbau.Select(a => new RpgGlied(a.Name, sk.FindBone(a.Von), sk.FindBone(a.Bis), Dicke(art, a.Name)))];

    /// <summary>Nur zum Pruefen (Gegenprobe): Figuren lassen, wo die Regeln sie hinstellen.</summary>
    public static bool Aus { get; set; }

    /// <summary>Luft, die zwischen zwei Koerpern bleibt.</summary>
    private const float Luft = 0.01f;

    /// <summary>Alle Figuren auseinanderruecken. Fest steht der Held (Kamera und Zielen haengen an ihm), wer gerade zerfaellt oder aus dem Boden kommt.</summary>
    public static void Loesen(IReadOnlyList<RpgFigur> alle, RpgRaum raum, float zeit)
    {
        if (Aus) { return; }
        foreach (var f in alle)
        {
            f.GliederHolen();
            f.Versatz *= MathF.Exp(-3f * zeit);
        }
        // endet, sobald alle frei stehen: meist sofort, nur im dichten Gedraenge in mehreren Schritten
        for (var runde = 0; runde < 40; runde++)
        {
            var ruhig = true;
            for (var i = 0; i < alle.Count; i++)
            {
                for (var j = i + 1; j < alle.Count; j++)
                {
                    var (a, b) = (alle[i], alle[j]);
                    var weg = b.Stand - a.Stand;
                    if (weg.LengthSquared() > 7f) { continue; }
                    var tief = Tiefe(a, b);
                    if (tief <= 0) { continue; }
                    ruhig = false;
                    var r = weg.LengthSquared() < 1e-6f ? Vector2.Right : weg.Normalized();
                    // erst weicht, wer frei ist; reicht das an einer Wand nicht, weichen beide
                    var (fa, fb) = (a.StehtFest, b.StehtFest);
                    var anteil = fa == fb || runde > 5 ? 0.5f : fa ? 0f : 1f;
                    tief += Luft;
                    a.Versatz -= r * (tief * anteil);
                    b.Versatz += r * (tief * (1f - anteil));
                    ImRaum(a, raum);
                    ImRaum(b, raum);
                }
            }
            if (ruhig) { break; }
        }
        foreach (var f in alle) { f.Ruecken(); }
    }

    private static void ImRaum(RpgFigur f, RpgRaum raum)
    {
        var s = f.Stand;
        var p = raum.Schieben(new System.Numerics.Vector2(s.X, s.Y), 0.25f * f.Groesse / 1.8f);
        f.Versatz += new Vector2(p.X - s.X, p.Y - s.Y);
    }

    /// <summary>Tiefste Durchdringung zweier Figuren in Metern (0 = keine).</summary>
    private static float Tiefe(RpgFigur a, RpgFigur b)
    {
        var tief = 0f;
        var v = new Vector3(b.Versatz.X - a.Versatz.X, 0, b.Versatz.Y - a.Versatz.Y);
        foreach (var x in a.Lage)
        {
            foreach (var y in b.Lage)
            {
                var dick = x.Dicke + y.Dicke - tief;
                var d = StabAbstand2(x.Von, x.Bis, y.Von + v, y.Bis + v);
                if (d < dick * dick) { tief = x.Dicke + y.Dicke - MathF.Sqrt(d); }
            }
        }
        return tief;
    }

    /// <summary>Quadrat des kleinsten Abstands zweier Strecken.</summary>
    private static float StabAbstand2(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
    {
        var (d1, d2, r) = (q1 - p1, q2 - p2, p1 - p2);
        var (a, e, f, c, b) = (d1.LengthSquared() + 1e-9f, d2.LengthSquared() + 1e-9f, d2.Dot(r), d1.Dot(r), d1.Dot(d2));
        var nenner = (a * e) - (b * b);
        var s = nenner > 1e-9f ? Math.Clamp(((b * f) - (c * e)) / nenner, 0f, 1f) : 0f;
        var t = ((b * s) + f) / e;
        if (t < 0f) { (t, s) = (0f, Math.Clamp(-c / a, 0f, 1f)); }
        else if (t > 1f) { (t, s) = (1f, Math.Clamp((b - c) / a, 0f, 1f)); }
        return (r + (d1 * s) - (d2 * t)).LengthSquared();
    }
}
