// A 1.68.0 (Haupt Teil 16, Nico 17.12.2026 21:21 MEZ, Probe-Video Frau Hosenanzug Sekunde 29 "die Haende glitschen in die Hose"; Messung
// Pruefbilder 4: Finger, Daumen und Handruecken bis 29 mm im Stoff, ueber die ganze Sitzzeit gleich = Fehler der Haltung).
// Wurzel: die Sitz-Bewegung legt die Haende auf die Oberschenkel-HAUT des nackten Koerpers; Hose (und Blazer-Saum) liegen 2-3 cm darueber.
// Fehlerart "Hand steckt in Kleidung": je Hand die groesste Tiefe einer Hand-Ecke (Haut, Knochen hand/Finger) unter der Oberflaeche der
// Kleidung (naechste Kleidungs-Ecke im Umkreis, Tiefe entlang ihrer Aussennormale).
// Fix: die Spielfigur misst beim ersten Sitzen mit IHRER Kleidung (auch frei gemischt) diese Tiefe in der Sitzhaltung und hebt jede Hand
// um Tiefe + Spalt (Oberarm um die Schulter gedreht), solange sie sitzt.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurHandSitz
{
    /// <summary>So weit (m) liegt die gehobene Hand ueber dem Stoff.</summary>
    public const float Spalt = 0.002f;

    /// <summary>Hoechstens so weit (m) wird eine Hand gehoben (Schutz gegen Fehlmessung).</summary>
    public const float HoechstensHeben = 0.06f;

    /// <summary>Nur Kleidungs-Ecken in diesem Umkreis (m) einer Hand-Ecke zaehlen.</summary>
    private const float Umkreis = 0.04f;

    /// <summary>Pruefung (Gegenprobe): die Haende zusaetzlich so weit (m) tiefer (negativ) als die Spielfigur sie hebt.</summary>
    public static readonly System.Threading.AsyncLocal<float> ZusatzFuerPruefung = new();

    /// <summary>Pruefung (Vorher-Stand): die Spielfigur hebt die Haende nicht.</summary>
    public static readonly System.Threading.AsyncLocal<bool> AusFuerPruefung = new();

    /// <summary>L/R: groesste Tiefe einer Hand-Ecke im Stoff (0 = keine im Stoff). FreiL/FreiR (A 1.68.0 Teil 17, Fund Pruefbilder 4 "linke
    /// Hand schwebt"): liegt keine Ecke im Stoff, der kleinste Abstand einer Hand-Ecke ueber dem Stoff (0, wenn eine im Stoff liegt; NaN, wenn
    /// kein Stoff im Umkreis ist).</summary>
    public readonly record struct Tiefe(float L, float R, string WoL, string WoR, float FreiL = float.NaN, float FreiR = float.NaN);

    /// <summary>
    /// Tiefe (Skelettraum-Einheiten) der Hand-Ecken unter der Kleidung, Knochen in der Haltung <paramref name="pose"/>.
    /// <paramref name="verschub"/>: Hand-Ecken zusaetzlich verschoben (Gegenprobe), sonst Null.
    /// </summary>
    public static Tiefe Messen(Skeleton3D sk, IEnumerable<MeshInstance3D> haut, IEnumerable<MeshInstance3D> kleidung, Func<int, Transform3D> pose,
        Vector3 verschub)
    {
        var hand = new List<(Vector3 P, bool Links)>();
        foreach (var m in haut.Where(m => m.Visible && m.Mesh is not null && m.Skin is not null))
        {
            foreach (var h in FigurNetz.HautVon(sk, m, null))
            {
                var g = FigurNetz.Gehaeutet(sk, h, pose);
                foreach (var v in h.Punkte)
                {
                    var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]).ToString();
                    if (FigurNetz.Gruppe(bn) != "hand") { continue; }
                    hand.Add((g[v] + verschub, bn.EndsWith("_l", StringComparison.Ordinal)));
                }
            }
        }
        if (hand.Count == 0) { return new Tiefe(0f, 0f, "-", "-", float.NaN, float.NaN); }
        var min = hand.Aggregate(hand[0].P, (a, x) => new Vector3(Math.Min(a.X, x.P.X), Math.Min(a.Y, x.P.Y), Math.Min(a.Z, x.P.Z))) - (Vector3.One * Umkreis);
        var max = hand.Aggregate(hand[0].P, (a, x) => new Vector3(Math.Max(a.X, x.P.X), Math.Max(a.Y, x.P.Y), Math.Max(a.Z, x.P.Z))) + (Vector3.One * Umkreis);
        var stoff = new List<(Vector3 P, Vector3 N, string Wo)>();
        foreach (var m in kleidung.Where(m => m.Visible && m.Mesh is not null && m.Skin is not null))
        {
            foreach (var h in FigurNetz.HautVon(sk, m, null))
            {
                var g = FigurNetz.Gehaeutet(sk, h, pose);
                var n = new Vector3[g.Length];
                for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                {
                    var (a, b, c) = (h.Idx[i], h.Idx[i + 1], h.Idx[i + 2]);
                    var f = (g[b] - g[a]).Cross(g[c] - g[a]);
                    n[a] += f;
                    n[b] += f;
                    n[c] += f;
                }
                // Wicklung des Netzes unbekannt: die Normalen zeigen im Mittel vom Schwerpunkt weg (aussen)
                var mitte = h.Punkte.Aggregate(Vector3.Zero, (s, v) => s + g[v]) / Math.Max(1, h.Punkte.Length);
                var vz = h.Punkte.Sum(v => n[v].Normalized().Dot(g[v] - mitte)) >= 0f ? 1f : -1f;
                foreach (var v in h.Punkte)
                {
                    // eigene Aermel zaehlen nicht (das Handgelenk steckt richtig im Aermel; seine Innenseite ist keine Oberflaeche zum Draufliegen)
                    var sb = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]).ToString();
                    if (FigurNetz.Gruppe(sb) is "hand" or "unterarm" or "oberarm") { continue; }
                    var p = g[v];
                    if (p.X < min.X || p.Y < min.Y || p.Z < min.Z || p.X > max.X || p.Y > max.Y || p.Z > max.Z || n[v].LengthSquared() < 1e-14f) { continue; }
                    stoff.Add((p, n[v].Normalized() * vz, m.Name.ToString()));
                }
            }
        }
        var (tl, tr, wl, wr) = (float.NegativeInfinity, float.NegativeInfinity, "-", "-");
        foreach (var (p, links) in hand)
        {
            var (best, bd) = (-1, Umkreis * Umkreis);
            for (var i = 0; i < stoff.Count; i++)
            {
                var d = stoff[i].P.DistanceSquaredTo(p);
                if (d < bd) { (best, bd) = (i, d); }
            }
            if (best < 0) { continue; }
            var t = (stoff[best].P - p).Dot(stoff[best].N);
            if (links && t > tl) { (tl, wl) = (t, stoff[best].Wo); }
            if (!links && t > tr) { (tr, wr) = (t, stoff[best].Wo); }
        }
        static float Frei(float t) => float.IsNegativeInfinity(t) ? float.NaN : Math.Max(0f, -t);
        return new Tiefe(Math.Max(0f, tl), Math.Max(0f, tr), wl, wr, Frei(tl), Frei(tr));
    }
}
