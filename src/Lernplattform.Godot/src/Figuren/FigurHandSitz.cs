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
        // A 1.68.0 Teil 17 (Fund Pruefbilder 4 haende2: linke Hand schwebte sichtbar 2-4 cm ueber dem Oberschenkel, die alte Messung sagte
        // 8,7 mm frei, weil die naechste Stoff-Ecke seitlich am Oberschenkel lag; beim Kleid steckte der kleine Finger 29 mm im Rock, weil die
        // naechste Rock-Ecke mit ihrer Normale nach aussen zeigte): senkrechte Strahlen je Hand-Ecke gegen die Stoff-DREIECKE. Erster Treffer
        // nach oben ist eine nach oben zeigende Flaeche = Ecke liegt unter der Oberflaeche (Tiefe = Abstand); erster Treffer nach unten ist eine
        // nach oben zeigende Flaeche = Ecke liegt darueber (frei = Abstand). "Oben" = Welt-Oben im Skelettraum.
        var oben = (sk.IsInsideTree() ? sk.GlobalTransform.Basis.Inverse() * Vector3.Up : Vector3.Up).Normalized();
        var ua = oben.Cross(Mathf.Abs(oben.X) < 0.9f ? Vector3.Right : Vector3.Forward).Normalized();
        var wa = oben.Cross(ua).Normalized();
        var dr = new List<(Vector2 A, Vector2 B, Vector2 C, float Ha, float Hb, float Hc, bool Auf, string Wo)>();
        foreach (var m in kleidung.Where(m => m.Visible && m.Mesh is not null && m.Skin is not null))
        {
            foreach (var h in FigurNetz.HautVon(sk, m, null))
            {
                var g = FigurNetz.Gehaeutet(sk, h, pose);
                var nv = new Vector3[g.Length];
                for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                {
                    var (a, b, c) = (h.Idx[i], h.Idx[i + 1], h.Idx[i + 2]);
                    var f = (g[b] - g[a]).Cross(g[c] - g[a]);
                    nv[a] += f;
                    nv[b] += f;
                    nv[c] += f;
                }
                // Wicklung des Netzes unbekannt: die Normalen zeigen im Mittel vom Schwerpunkt weg (aussen)
                var mitte = h.Punkte.Aggregate(Vector3.Zero, (s, v) => s + g[v]) / Math.Max(1, h.Punkte.Length);
                var vz = h.Punkte.Sum(v => nv[v].LengthSquared() < 1e-20f ? 0f : nv[v].Normalized().Dot(g[v] - mitte)) >= 0f ? 1f : -1f;
                for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                {
                    var (a, b, c) = (h.Idx[i], h.Idx[i + 1], h.Idx[i + 2]);
                    // eigene Aermel zaehlen nicht (das Handgelenk steckt richtig im Aermel; seine Innenseite ist keine Oberflaeche zum Draufliegen)
                    var sb = sk.GetBoneName(h.Knochen[h.Bo[(a * h.St) + FigurNetz.Staerkster(h, a)]]).ToString();
                    if (FigurNetz.Gruppe(sb) is "hand" or "unterarm" or "oberarm") { continue; }
                    var (pa, pb, pc) = (g[a], g[b], g[c]);
                    var lo = new Vector3(Math.Min(pa.X, Math.Min(pb.X, pc.X)), Math.Min(pa.Y, Math.Min(pb.Y, pc.Y)), Math.Min(pa.Z, Math.Min(pb.Z, pc.Z)));
                    var hi = new Vector3(Math.Max(pa.X, Math.Max(pb.X, pc.X)), Math.Max(pa.Y, Math.Max(pb.Y, pc.Y)), Math.Max(pa.Z, Math.Max(pb.Z, pc.Z)));
                    if (hi.X < min.X || hi.Y < min.Y || hi.Z < min.Z || lo.X > max.X || lo.Y > max.Y || lo.Z > max.Z) { continue; }
                    var n = (pb - pa).Cross(pc - pa) * vz;
                    if (n.LengthSquared() < 1e-20f) { continue; }
                    var ny = n.Normalized().Dot(oben);
                    if (Math.Abs(ny) < 0.05f) { continue; }
                    // Dreieck-Normale gegen die Ecken-Normalen pruefen (gemischte Wicklung im Netz): Mehrheit der Ecken entscheidet
                    var en = (nv[a] + nv[b] + nv[c]) * vz;
                    if (en.LengthSquared() > 1e-20f && en.Dot(n) < 0f) { n = -n; ny = -ny; }
                    Vector2 P2(Vector3 q) => new(q.Dot(ua), q.Dot(wa));
                    dr.Add((P2(pa), P2(pb), P2(pc), pa.Dot(oben), pb.Dot(oben), pc.Dot(oben), ny > 0f, m.Name.ToString()));
                }
            }
        }
        var (tl, tr, wl, wr) = (float.NegativeInfinity, float.NegativeInfinity, "-", "-");
        foreach (var (p, links) in hand)
        {
            var q = new Vector2(p.Dot(ua), p.Dot(wa));
            var hp = p.Dot(oben);
            var (darueber, drunter) = (float.PositiveInfinity, float.PositiveInfinity);
            var (aufOben, aufUnten, woO, woU) = (false, false, "-", "-");
            foreach (var d in dr)
            {
                var v0 = d.B - d.A;
                var v1 = d.C - d.A;
                var v2 = q - d.A;
                var den = (v0.X * v1.Y) - (v1.X * v0.Y);
                if (Math.Abs(den) < 1e-14f) { continue; }
                var bb = ((v2.X * v1.Y) - (v1.X * v2.Y)) / den;
                var cc = ((v0.X * v2.Y) - (v2.X * v0.Y)) / den;
                if (bb < 0f || cc < 0f || bb + cc > 1f) { continue; }
                var y = (d.Ha * (1f - bb - cc)) + (d.Hb * bb) + (d.Hc * cc) - hp;
                if (y >= 0f && y < darueber) { (darueber, aufOben, woO) = (y, d.Auf, d.Wo); }
                if (y < 0f && -y < drunter) { (drunter, aufUnten, woU) = (-y, d.Auf, d.Wo); }
            }
            // Tiefe > 0: Ecke unter der Oberflaeche; Tiefe < 0: frei darueber (-Abstand); nichts: keine Wertung
            float t;
            string wo;
            if (aufOben && darueber <= Umkreis) { (t, wo) = (darueber, woO); }
            else if (aufUnten && drunter <= Umkreis * 2f) { (t, wo) = (-drunter, woU); }
            else { continue; }
            if (links && t > tl) { (tl, wl) = (t, wo); }
            if (!links && t > tr) { (tr, wr) = (t, wo); }
        }
        static float Frei(float t) => float.IsNegativeInfinity(t) ? float.NaN : Math.Max(0f, -t);
        return new Tiefe(Math.Max(0f, tl), Math.Max(0f, tr), wl, wr, Frei(tl), Frei(tr));
    }
}
