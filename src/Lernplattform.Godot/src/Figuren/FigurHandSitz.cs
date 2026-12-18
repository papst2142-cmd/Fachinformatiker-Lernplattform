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

    /// <summary>Pruefung (Gegenprobe Teil 18): die Spielfigur schwenkt eine Hand nicht zur Seite, auch wenn sie nach dem Heben im Stoff bleibt.</summary>
    public static readonly System.Threading.AsyncLocal<bool> OhneSchwenkenFuerPruefung = new();

    /// <summary>Pruefung (Gegenprobe Teil 18): Finger gekruemmt wie in der Sitz-Bewegung (Kralle).</summary>
    public static readonly System.Threading.AsyncLocal<bool> KralleFuerPruefung = new();

    /// <summary>Teil 19: kleinster Abstand (m) der Gelenke beider Haende nach dem Schwenken.</summary>
    public const float HaendeMinM = 0.04f;

    /// <summary>Pruefung (Gegenprobe Teil 19): die Spielfigur kruemmt die Finger nicht auf den Stoff (Stand Teil 18).</summary>
    public static readonly System.Threading.AsyncLocal<bool> OhneFingerFuerPruefung = new();

    /// <summary>Pruefung (Gegenprobe Teil 19): Schwenk ohne Abstand der Haende (Stand Teil 18).</summary>
    public static readonly System.Threading.AsyncLocal<bool> OhneAbstandFuerPruefung = new();

    /// <summary>Nur die Gegenprobe (Teil 20): ohne Nachpruefung ueber die Sitz-Schleife (Spielfigur.SchleifeNachpruefen; AsyncLocal).</summary>
    public static readonly System.Threading.AsyncLocal<bool> OhneSchleifeFuerPruefung = new();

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
        Vector3 verschub) => Stoff.Bauen(sk, haut, kleidung, pose).Messen(pose, verschub);

    /// <summary>A 1.68.0 Teil 19: Namen der vier Finger (ohne Daumen), Reihenfolge wie in <see cref="Stoff.FingerFrei"/>.</summary>
    public static readonly string[] FingerNamen = ["index", "middle", "ring", "pinky"];

    /// <summary>A 1.68.0 Teil 19: Abstand je Finger ueber dem Stoff (siehe <see cref="Stoff.FingerFrei"/>).</summary>
    public static float[] FingerFrei(Skeleton3D sk, IEnumerable<MeshInstance3D> haut, IEnumerable<MeshInstance3D> kleidung, Func<int, Transform3D> pose) =>
        Stoff.Bauen(sk, haut, kleidung, pose).FingerFrei(pose);

    /// <summary>A 1.68.0 Teil 19 (Fund haende4: linke Fingerspitzen neben/ueber den rechten, der linke Daumen drueckt in die rechte Hand):
    /// kleinster Abstand (Skelettraum) zwischen den Gelenken der linken und der rechten Hand (Hand, alle Finger- und Daumenglieder).</summary>
    public static float HaendeAbstand(Skeleton3D sk, Func<int, Transform3D> pose)
    {
        var (l, r) = (new List<Vector3>(), new List<Vector3>());
        for (var i = 0; i < sk.GetBoneCount(); i++)
        {
            var n = sk.GetBoneName(i).ToString();
            if (FigurNetz.Gruppe(n) != "hand") { continue; }
            if (n.EndsWith("_l", StringComparison.Ordinal)) { l.Add(pose(i).Origin); }
            else if (n.EndsWith("_r", StringComparison.Ordinal)) { r.Add(pose(i).Origin); }
        }
        var min = float.PositiveInfinity;
        foreach (var a in l) { foreach (var b in r) { min = Math.Min(min, (a - b).Length()); } }
        return min;
    }

    /// <summary>A 1.68.0 Teil 22 (Fund haende5 Pruefbilder 4: bei 8 Outfits steht der linke Zeigefinger gestreckt ueber den anderen Fingern in
    /// der Luft): je Hand (0 links, 1 rechts) wie weit (Skelettraum, entlang Welt-Oben) die Spitze eines Fingers (ohne Daumen) hoeher liegt
    /// als die Spitzen BEIDER Nachbarfinger (Zeigefinger: nur Mittelfinger, kleiner Finger: nur Ringfinger); das Hoechste je Hand und der
    /// Finger.</summary>
    /// Finger, die auf dem Stoff liegen (<paramref name="frei"/> hoechstens <paramref name="auf"/>, Skelettraum), zaehlen nicht (ein
    /// aufliegender Finger auf gewoelbtem Oberschenkel liegt natuerlich hoeher als ein Nachbar, der ueber die Kante greift).
    public static (float Wert, string Finger)[] FingerUeberNachbarn(Skeleton3D sk, Func<int, Transform3D> pose, float[]? frei = null, float auf = 0f)
    {
        var u = FingerUeber(sk, pose);
        if (frei is not null) { for (var i = 0; i < 8; i++) { if (!float.IsNaN(frei[i]) && frei[i] <= auf) { u[i] = float.NaN; } } }
        var erg = new (float, string)[2];
        for (var s = 0; s < 2; s++)
        {
            var (best, wo) = (float.NaN, "-");
            for (var i = 0; i < 4; i++)
            {
                var x = u[(s * 4) + i];
                if (!float.IsNaN(x) && (float.IsNaN(best) || x > best)) { (best, wo) = (x, FingerNamen[i]); }
            }
            erg[s] = (best, wo);
        }
        return erg;
    }

    /// <summary>Teil 22: je Finger (links Zeige-, Mittel-, Ring-, kleiner Finger, dann rechts) wie weit (Skelettraum) seine Spitze hoeher
    /// liegt als die Spitzen beider Nachbarfinger (NaN ohne Knochen).</summary>
    public static float[] FingerUeber(Skeleton3D sk, Func<int, Transform3D> pose)
    {
        var oben = (sk.IsInsideTree() ? sk.GlobalTransform.Basis.Inverse() * Vector3.Up : Vector3.Up).Normalized();
        var u = Enumerable.Repeat(float.NaN, 8).ToArray();
        for (var s = 0; s < 2; s++)
        {
            var seite = s == 0 ? "_l" : "_r";
            var h = new float[4];
            var ok = true;
            for (var i = 0; i < 4; i++)
            {
                var b = sk.FindBone($"{FingerNamen[i]}_04_leaf{seite}");
                if (b < 0) { ok = false; break; }
                h[i] = pose(b).Origin.Dot(oben);
            }
            if (!ok) { continue; }
            for (var i = 0; i < 4; i++)
            {
                var ueber = float.PositiveInfinity;
                if (i > 0) { ueber = Math.Min(ueber, h[i] - h[i - 1]); }
                if (i < 3) { ueber = Math.Min(ueber, h[i] - h[i + 1]); }
                u[(s * 4) + i] = ueber;
            }
        }
        return u;
    }

    /// <summary>Pruefung (Gegenprobe Teil 22): Finger ohne Stoff darunter bleiben gestreckt (Stand Teil 21).</summary>
    public static readonly System.Threading.AsyncLocal<bool> OhneNachbarnFuerPruefung = new();

    /// <summary>
    /// A 1.68.0 Teil 18 (Suche beim ersten Sitzen dauerte mit der Messung gegen die naechste Flaeche bis 19 s): Stoff-Dreiecke (ohne Aermel)
    /// und Hand-Ecken einmal je Suche lesen und hauten; je Messung nur die Hand-Ecken neu hauten, Dreiecke ueber ein Raster suchen.
    /// Die Dreiecke gelten fuer die Haltung beim Bauen (die Suche bewegt nur Unterarme und Haende, deren Stoff nicht zaehlt).
    /// </summary>
    public sealed class Stoff
    {
        private readonly Skeleton3D _sk;
        private readonly List<(FigurHaut H, int[] Ecken, bool[] Links, int[] Finger)> _hand = [];
        private readonly Vector3 _oben, _ua, _wa;
        private readonly List<(Vector2 A, Vector2 B, Vector2 C, float Ha, float Hb, float Hc, bool Auf, string Wo)> _dr = [];
        private readonly List<(Vector3 A, Vector3 B, Vector3 C, Vector3 N, string Wo)> _dr3 = [];
        private readonly Dictionary<(int, int), List<int>> _raster2 = [];
        private readonly Dictionary<(int, int, int), List<int>> _raster3 = [];
        private const float Zelle2 = 0.02f;

        private Stoff(Skeleton3D sk)
        {
            _sk = sk;
            _oben = (sk.IsInsideTree() ? sk.GlobalTransform.Basis.Inverse() * Vector3.Up : Vector3.Up).Normalized();
            _ua = _oben.Cross(Mathf.Abs(_oben.X) < 0.9f ? Vector3.Right : Vector3.Forward).Normalized();
            _wa = _oben.Cross(_ua).Normalized();
        }

        public static Stoff Bauen(Skeleton3D sk, IEnumerable<MeshInstance3D> haut, IEnumerable<MeshInstance3D> kleidung, Func<int, Transform3D> pose)
        {
            var s = new Stoff(sk);
            foreach (var m in haut.Where(m => m.Visible && m.Mesh is not null && m.Skin is not null))
            {
                foreach (var h in FigurNetz.HautVon(sk, m, null))
                {
                    var ecken = new List<int>();
                    var links = new List<bool>();
                    var finger = new List<int>();
                    foreach (var v in h.Punkte)
                    {
                        var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]).ToString();
                        if (FigurNetz.Gruppe(bn) != "hand") { continue; }
                        ecken.Add(v);
                        links.Add(bn.EndsWith("_l", StringComparison.Ordinal));
                        finger.Add(FingerVon(bn));
                    }
                    if (ecken.Count > 0) { s._hand.Add((h, [.. ecken], [.. links], [.. finger])); }
                }
            }
            // A 1.68.0 Teil 17 (Fund Pruefbilder 4 haende2: linke Hand schwebte sichtbar 2-4 cm ueber dem Oberschenkel, die alte Messung sagte
            // 8,7 mm frei, weil die naechste Stoff-Ecke seitlich am Oberschenkel lag; beim Kleid steckte der kleine Finger 29 mm im Rock, weil die
            // naechste Rock-Ecke mit ihrer Normale nach aussen zeigte): senkrechte Strahlen je Hand-Ecke gegen die Stoff-DREIECKE. Erster Treffer
            // nach oben ist eine nach oben zeigende Flaeche = Ecke liegt unter der Oberflaeche (Tiefe = Abstand); erster Treffer nach unten ist eine
            // nach oben zeigende Flaeche = Ecke liegt darueber (frei = Abstand). "Oben" = Welt-Oben im Skelettraum.
            // A 1.68.0 Teil 18 (Fund Pruefbilder 4 haende3: kleiner Finger 28 mm seitlich im Rock, Pruefung sagte 0): an steilen Stoff-Flaechen
            // (Rock an der Seite des Oberschenkels) ist der senkrechte Weg zur Oberflaeche laenger als der Umkreis bzw. die Flaeche zaehlt nicht.
            // Darum zusaetzlich: naechster Punkt auf einem Stoff-Dreieck (alle Neigungen); liegt die Ecke auf der Innenseite seiner Aussennormale,
            // steckt sie im Stoff (Tiefe = Abstand).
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
                    var mitte = h.Punkte.Aggregate(Vector3.Zero, (q, v) => q + g[v]) / Math.Max(1, h.Punkte.Length);
                    var vz = h.Punkte.Sum(v => nv[v].LengthSquared() < 1e-20f ? 0f : nv[v].Normalized().Dot(g[v] - mitte)) >= 0f ? 1f : -1f;
                    for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                    {
                        var (a, b, c) = (h.Idx[i], h.Idx[i + 1], h.Idx[i + 2]);
                        // eigene Aermel zaehlen nicht (das Handgelenk steckt richtig im Aermel; seine Innenseite ist keine Oberflaeche zum Draufliegen)
                        var sb = sk.GetBoneName(h.Knochen[h.Bo[(a * h.St) + FigurNetz.Staerkster(h, a)]]).ToString();
                        if (FigurNetz.Gruppe(sb) is "hand" or "unterarm" or "oberarm") { continue; }
                        var (pa, pb, pc) = (g[a], g[b], g[c]);
                        var n = (pb - pa).Cross(pc - pa) * vz;
                        if (n.LengthSquared() < 1e-20f) { continue; }
                        var ny = n.Normalized().Dot(s._oben);
                        // Dreieck-Normale gegen die Ecken-Normalen pruefen (gemischte Wicklung im Netz): Mehrheit der Ecken entscheidet
                        var en = (nv[a] + nv[b] + nv[c]) * vz;
                        if (en.LengthSquared() > 1e-20f && en.Dot(n) < 0f) { n = -n; ny = -ny; }
                        var name = m.Name.ToString();
                        if (!OhneNaechsteFuerPruefung.Value)
                        {
                            s._dr3.Add((pa, pb, pc, n.Normalized(), name));
                            var lo = Zelle3(new Vector3(Math.Min(pa.X, Math.Min(pb.X, pc.X)), Math.Min(pa.Y, Math.Min(pb.Y, pc.Y)), Math.Min(pa.Z, Math.Min(pb.Z, pc.Z))));
                            var hi = Zelle3(new Vector3(Math.Max(pa.X, Math.Max(pb.X, pc.X)), Math.Max(pa.Y, Math.Max(pb.Y, pc.Y)), Math.Max(pa.Z, Math.Max(pb.Z, pc.Z))));
                            for (var x = lo.Item1; x <= hi.Item1; x++)
                            {
                                for (var y = lo.Item2; y <= hi.Item2; y++)
                                {
                                    for (var z = lo.Item3; z <= hi.Item3; z++)
                                    {
                                        if (!s._raster3.TryGetValue((x, y, z), out var l)) { s._raster3[(x, y, z)] = l = []; }
                                        l.Add(s._dr3.Count - 1);
                                    }
                                }
                            }
                        }
                        if (Math.Abs(ny) < 0.05f) { continue; }
                        var (A, B, C) = (s.P2(pa), s.P2(pb), s.P2(pc));
                        s._dr.Add((A, B, C, pa.Dot(s._oben), pb.Dot(s._oben), pc.Dot(s._oben), ny > 0f, name));
                        var lo2 = Zelle2Von(new Vector2(Math.Min(A.X, Math.Min(B.X, C.X)), Math.Min(A.Y, Math.Min(B.Y, C.Y))));
                        var hi2 = Zelle2Von(new Vector2(Math.Max(A.X, Math.Max(B.X, C.X)), Math.Max(A.Y, Math.Max(B.Y, C.Y))));
                        for (var x = lo2.Item1; x <= hi2.Item1; x++)
                        {
                            for (var y = lo2.Item2; y <= hi2.Item2; y++)
                            {
                                if (!s._raster2.TryGetValue((x, y), out var l)) { s._raster2[(x, y)] = l = []; }
                                l.Add(s._dr.Count - 1);
                            }
                        }
                    }
                }
            }
            return s;
        }

        private Vector2 P2(Vector3 q) => new(q.Dot(_ua), q.Dot(_wa));

        private static (int, int) Zelle2Von(Vector2 q) => ((int)MathF.Floor(q.X / Zelle2), (int)MathF.Floor(q.Y / Zelle2));

        private static (int, int, int) Zelle3(Vector3 q) => ((int)MathF.Floor(q.X / Umkreis), (int)MathF.Floor(q.Y / Umkreis), (int)MathF.Floor(q.Z / Umkreis));

        /// <summary>A 1.68.0 Teil 19: Wert eines Punkts (Skelettraum): &gt; 0 = so tief im Stoff, &lt; 0 = so weit frei darueber,
        /// NegativeInfinity = kein Stoff im Umkreis.</summary>
        public float Punkt(Vector3 p) => Wert(p, [], out _, out _);

        /// <param name="naechst">Abstand zum naechsten Stoff-Dreieck (alle Neigungen, hoechstens Umkreis).</param>
        private float Wert(Vector3 p, HashSet<int> gesehen, out string wo, out float naechst)
        {
            var q = P2(p);
            var hp = p.Dot(_oben);
            var (darueber, drunter) = (float.PositiveInfinity, float.PositiveInfinity);
            var (aufOben, aufUnten, woO, woU) = (false, false, "-", "-");
            if (_raster2.TryGetValue(Zelle2Von(q), out var kandidaten))
            {
                foreach (var k in kandidaten)
                {
                    var d = _dr[k];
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
            }
            // Tiefe > 0: Ecke unter der Oberflaeche; Tiefe < 0: frei darueber (-Abstand); nichts: keine Wertung
            float t;
            if (aufOben && darueber <= Umkreis) { (t, wo) = (darueber, woO); }
            else if (aufUnten && drunter <= Umkreis * 2f) { (t, wo) = (-drunter, woU); }
            else { (t, wo) = (float.NegativeInfinity, "-"); }
            // naechstes Stoff-Dreieck: Innenseite = im Stoff
            var (nd, nInnen, nWo) = (Umkreis, false, "-");
            var z = Zelle3(p);
            gesehen.Clear();
            for (var x = z.Item1 - 1; x <= z.Item1 + 1; x++)
            {
                for (var y = z.Item2 - 1; y <= z.Item2 + 1; y++)
                {
                    for (var w = z.Item3 - 1; w <= z.Item3 + 1; w++)
                    {
                        if (!_raster3.TryGetValue((x, y, w), out var l)) { continue; }
                        foreach (var k in l)
                        {
                            if (!gesehen.Add(k)) { continue; }
                            var d = _dr3[k];
                            var c = Naechster(p, d.A, d.B, d.C);
                            var ab = (p - c).Length();
                            if (ab < nd) { (nd, nInnen, nWo) = (ab, (p - c).Dot(d.N) < 0f, d.Wo); }
                        }
                    }
                }
            }
            if (nInnen && nd > t) { (t, wo) = (nd, nWo + " (naechste Flaeche)"); }
            naechst = nd;
            return t;
        }

        /// <summary>A 1.68.0 Teil 19 (Fund Pruefbilder 4 haende4: Zeigefinger gestreckt in der Luft, Hand auf der Kleinfinger-Kante): je
        /// Finger (links Zeige-, Mittel-, Ring-, kleiner Finger, dann rechts) der kleinste Abstand einer Ecke der Fingerglieder 02-04 zum
        /// Stoff: senkrecht darueber oder zur naechsten Stoff-Flaeche, das kleinere (ein Finger seitlich am Oberschenkel liegt an; Skelettraum,
        /// 0 wenn eine Ecke im Stoff liegt, NaN ohne Stoff im Umkreis).</summary>
        public float[] FingerFrei(Func<int, Transform3D> pose)
        {
            var frei = Enumerable.Repeat(float.NaN, 8).ToArray();
            var gesehen = new HashSet<int>();
            foreach (var (h, ecken, links, finger) in _hand)
            {
                var t = new Transform3D[h.Knochen.Length];
                for (var i = 0; i < t.Length; i++) { t[i] = pose(h.Knochen[i]) * h.Bind[i]; }
                for (var e = 0; e < ecken.Length; e++)
                {
                    if (finger[e] < 0) { continue; }
                    var v = ecken[e];
                    var p = Vector3.Zero;
                    var sw = 0f;
                    for (var q = 0; q < h.St; q++)
                    {
                        var w = h.We[(v * h.St) + q];
                        if (w <= 0f) { continue; }
                        p += w * (t[h.Bo[(v * h.St) + q]] * h.V[v]);
                        sw += w;
                    }
                    var wert = Wert(sw > 0f ? p / sw : h.V[v], gesehen, out _, out var naechst);
                    // frei = senkrecht ueber dem Stoff oder (Finger seitlich am Oberschenkel) Abstand zur naechsten Stoff-Flaeche
                    if (float.IsNegativeInfinity(wert) && naechst >= Umkreis) { continue; }
                    var i2 = (links[e] ? 0 : 4) + finger[e];
                    var f = wert > 0f ? 0f : Math.Min(float.IsNegativeInfinity(wert) ? float.PositiveInfinity : -wert, naechst);
                    if (float.IsNaN(frei[i2]) || f < frei[i2]) { frei[i2] = f; }
                }
            }
            return frei;
        }

        /// <summary>Finger der Ecke (0 Zeige-, 1 Mittel-, 2 Ring-, 3 kleiner Finger) fuer die Glieder 02-04, sonst -1.</summary>
        private static int FingerVon(string knochen)
        {
            var i = Array.FindIndex(FingerNamen, f => knochen.StartsWith(f, StringComparison.Ordinal));
            return i >= 0 && !knochen.Contains("_01_", StringComparison.Ordinal) ? i : -1;
        }

        /// <summary>Messung mit den Knochen der Haltung <paramref name="pose"/> (nur die Hand-Ecken werden neu gehautet).</summary>
        public Tiefe Messen(Func<int, Transform3D> pose, Vector3 verschub, int nur = -1)
        {
            var hand = new List<(Vector3 P, bool Links)>();
            foreach (var (h, ecken, links, _) in _hand)
            {
                var t = new Transform3D[h.Knochen.Length];
                for (var i = 0; i < t.Length; i++) { t[i] = pose(h.Knochen[i]) * h.Bind[i]; }
                for (var e = 0; e < ecken.Length; e++)
                {
                    // nur eine Seite (0 = links, 1 = rechts)
                    if (nur >= 0 && links[e] != (nur == 0)) { continue; }
                    var v = ecken[e];
                    var p = Vector3.Zero;
                    var sw = 0f;
                    for (var q = 0; q < h.St; q++)
                    {
                        var w = h.We[(v * h.St) + q];
                        if (w <= 0f) { continue; }
                        p += w * (t[h.Bo[(v * h.St) + q]] * h.V[v]);
                        sw += w;
                    }
                    hand.Add(((sw > 0f ? p / sw : h.V[v]) + verschub, links[e]));
                }
            }
            if (hand.Count == 0) { return new Tiefe(0f, 0f, "-", "-", float.NaN, float.NaN); }
            var (tl, tr, wl, wr) = (float.NegativeInfinity, float.NegativeInfinity, "-", "-");
            var gesehen = new HashSet<int>();
            foreach (var (p, links) in hand)
            {
                var t = Wert(p, gesehen, out var wo, out _);
                if (float.IsNegativeInfinity(t)) { continue; }
                if (links && t > tl) { (tl, wl) = (t, wo); }
                if (!links && t > tr) { (tr, wr) = (t, wo); }
            }
            static float Frei(float t) => float.IsNegativeInfinity(t) ? float.NaN : Math.Max(0f, -t);
            return new Tiefe(Math.Max(0f, tl), Math.Max(0f, tr), wl, wr, Frei(tl), Frei(tr));
        }
    }

    /// <summary>Nur die Gegenprobe: Messung wie Teil 17 (nur senkrechte Strahlen, ohne naechste Flaeche; AsyncLocal, Sammelliste 307).</summary>
    public static readonly System.Threading.AsyncLocal<bool> OhneNaechsteFuerPruefung = new();

    /// <summary>Naechster Punkt des Dreiecks a, b, c zum Punkt p (Ericson, Real-Time Collision Detection 5.1.5).</summary>
    private static Vector3 Naechster(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var ab = b - a;
        var ac = c - a;
        var ap = p - a;
        var d1 = ab.Dot(ap);
        var d2 = ac.Dot(ap);
        if (d1 <= 0f && d2 <= 0f) { return a; }
        var bp = p - b;
        var d3 = ab.Dot(bp);
        var d4 = ac.Dot(bp);
        if (d3 >= 0f && d4 <= d3) { return b; }
        var vc = (d1 * d4) - (d3 * d2);
        if (vc <= 0f && d1 >= 0f && d3 <= 0f) { return a + (ab * (d1 / (d1 - d3))); }
        var cp = p - c;
        var d5 = ab.Dot(cp);
        var d6 = ac.Dot(cp);
        if (d6 >= 0f && d5 <= d6) { return c; }
        var vb = (d5 * d2) - (d1 * d6);
        if (vb <= 0f && d2 >= 0f && d6 <= 0f) { return a + (ac * (d2 / (d2 - d6))); }
        var va = (d3 * d6) - (d5 * d4);
        if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) { return b + ((c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)))); }
        var den = 1f / (va + vb + vc);
        return a + (ab * (vb * den)) + (ac * (vc * den));
    }
}
