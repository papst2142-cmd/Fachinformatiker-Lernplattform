// A 1.64.0 (Weisung P12-909/910, Nico 14.12.2026 05:45 zu B2P-39b: "Frau 7-10 sind furchtbar", "bei 5 und 6 bitte den Farbkleks
// weg lassen"): Haaransatz unter der Kapuze ohne lose Haarinseln und ohne Hautsplitter, fuer ALLE Frisuren (ausser Bart) beider
// Koerper. Ein Raster von Strahlen (alle 2 mm, seitlich -7..7 cm, hoch -2..10 cm um einen Punkt 5 cm ueber dem Kopfknochen) kommt
// von vorn, schraeg links und schraeg rechts (je 40 Grad) wie die Nahbilder; Godot zeichnet nur Vorderseiten, also zaehlt der
// erste Treffer auf eine Vorderseite. Jeder Strahl bekommt ein Zeichen: Haut, Haar (Straehnen der Frisur), Kappe (die einfarbige
// Haarkappe unter der Kapuze, letzte Flaeche des Netzes Haar_kapuze), Stoff (Kapuze), Sonst (Augen, Brauen) oder nichts.
//  - Insel (rot): ein zusammenhaengendes Stueck Kappe (4er-Nachbarschaft) aus mindestens MinZellen Strahlen, das schmaler als
//    InselBreite ist und nicht am Rand des Rasters liegt (dort laeuft das Band nur aus dem Bild). Die Kappe darf als durchgehendes Band unter dem Kapuzenrand sichtbar sein, nicht als Fleck.
//  - Splitter (rot): ein zusammenhaengendes Stueck Haut aus mindestens MinZellen Strahlen, das nicht mit der Haut des Gesichts
//    (das groesste Haut-Stueck) zusammenhaengt und ringsum nur an Haar oder Kappe grenzt (Haut zwischen Straehnen). Haut zwischen
//    einer Straehne und dem Kapuzenrand ist Stirn (so bei Frau Zopf, von Nico 14.12. als gut bewertet), kein Splitter.
//  - Flach (rot, P12-911 Punkt 5c): bei Frisuren aus Straehnen ohne Haarband (Zopf) darf die Kappe gar nicht sichtbar sein; jeder
//    Kappe-Strahl ist dort der "Farbklecks" (Nico 14.12. 05:45: "bei 5 und 6 bitte den Farbkleks weg lassen"). Der Stand A 1.63.0
//    hat dort 276 (Mann) und 78 (Frau) Kappe-Strahlen von vorn.
// Gegenproben je Koerper (muessen rot sein): ein Fleck Kappe von 1 cm auf der Stirn (Insel) und ein Ring Haar von 1,2 cm auf der
// Stirn (die Haut darin ist eingeschlossen: Splitter); derselbe Fleck auf der Zopf-Frisur ist flache Kappe.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurHaaransatzPruefung
{
    /// <summary>Rasterweite und Ausdehnung (m) um den Blickpunkt.</summary>
    public const float Schritt = 0.002f, Breite = 0.07f, Unten = -0.02f, Oben = 0.10f;

    /// <summary>Ab so vielen Strahlen zaehlt ein Stueck (ein einzelner Strahl an einer Kante ist Rauschen der Rasterung).</summary>
    public const int MinZellen = 3;

    /// <summary>Ein Stueck Kappe schmaler als das (m) ist eine Insel.</summary>
    public const float InselBreite = 0.03f;

    /// <summary>Blickwinkel (Grad, um die Hochachse): vorn, schraeg links, schraeg rechts.</summary>
    public static readonly float[] Winkel = [0f, -40f, 40f];

    public enum Zeichen : byte { Nichts, Haut, Haar, Kappe, Stoff, Sonst }

    public readonly record struct Ergebnis(int Inseln, int Splitter, int Kappe, int Haut, int Flecken = 0, float FleckMm = 0f);

    /// <summary>Raster einer Figur je Blickwinkel (Zeilen von oben nach unten).</summary>
    public static List<Zeichen[,]> Raster(Node wurzel, string koerper, string frisur, AnimationPlayer ap)
    {
        var m = FigurModell.Bauen(koerper, "ranger", frisur, false, false);
        wurzel.AddChild(m.Wurzel);
        try
        {
            var sk = m.Skelett;
            var idle = ap.GetAnimation("Idle_Loop");
            FigurHaltung.Setzen(sk, idle, Math.Min(idle.Length, 0.5));
            var teile = new List<(Zeichen Z, Vector3[] P, int[] Idx)>();
            foreach (var mi in m.Haut.Concat(m.Kleidung).Concat(m.Haar).Where(x => x.Visible))
            {
                var hs = FigurNetz.HautVon(sk, mi, null);
                var istHaar = m.Haar.Contains(mi);
                var istKappeNetz = istHaar && mi.Name.ToString().StartsWith("Haar_kapuze", StringComparison.Ordinal) && hs.Count > 1;
                var name = mi.Name.ToString();
                for (var k = 0; k < hs.Count; k++)
                {
                    var z = istHaar ? (istKappeNetz && k == hs.Count - 1 ? Zeichen.Kappe : Zeichen.Haar)
                        : m.Kleidung.Contains(mi) ? Zeichen.Stoff
                        : name.Contains("Eye", StringComparison.Ordinal) ? Zeichen.Sonst : Zeichen.Haut;
                    // nur Dreiecke am Kopf (25 cm um den Kopfknochen), sonst waere die Pruefung zu langsam
                    var p = FigurNetz.Gehaeutet(sk, hs[k]);
                    var kopfO = sk.GetBoneGlobalPose(sk.FindBone("Head")).Origin;
                    var nahe = new List<int>();
                    for (var i = 0; i + 2 < hs[k].Idx.Length; i += 3)
                    {
                        if (p[hs[k].Idx[i]].DistanceTo(kopfO) * m.Skala < 0.25f) { nahe.Add(hs[k].Idx[i]); nahe.Add(hs[k].Idx[i + 1]); nahe.Add(hs[k].Idx[i + 2]); }
                    }
                    if (nahe.Count > 0) { teile.Add((z, p, nahe.ToArray())); }
                }
            }
            var kopf = sk.FindBone("Head");
            var kp = sk.GetBoneGlobalPose(kopf);
            var mitte = kp.Origin + new Vector3(0f, 0.05f / m.Skala, 0f);
            var vorn0 = kp.Basis * new Vector3(0, 0, 1);
            vorn0.Y = 0f;
            vorn0 = vorn0.LengthSquared() < 1e-6f ? new Vector3(0, 0, 1) : vorn0.Normalized();
            // Masse im Skelettraum (die Figur wird im Spiel mit Skala gezeichnet): Raster in Metern der Spielgroesse
            var s = 1f / m.Skala;
            var nx = (int)Math.Round(2 * Breite / Schritt) + 1;
            var ny = (int)Math.Round((Oben - Unten) / Schritt) + 1;
            var r = new List<Zeichen[,]>();
            foreach (var w in Winkel)
            {
                var vorn = vorn0.Rotated(Vector3.Up, Mathf.DegToRad(w));
                var seite = Vector3.Up.Cross(vorn).Normalized();
                // Blickpunkt auf die Stirn (8 cm vor dem Kopfknochen), damit sie auch schraeg in der Mitte des Rasters liegt
                var stirnMitte = mitte + (vorn0 * 0.08f * s);
                var blick = stirnMitte - (vorn * vorn.Dot(stirnMitte - mitte));
                var bild = new Zeichen[ny, nx];
                for (var y = 0; y < ny; y++)
                {
                    for (var x = 0; x < nx; x++)
                    {
                        var hoch = Oben - (y * Schritt);
                        var quer = -Breite + (x * Schritt);
                        var start = blick + (((seite * quer) + (Vector3.Up * hoch)) * s) + (vorn * 0.4f * s);
                        var best = float.MaxValue;
                        var z = Zeichen.Nichts;
                        foreach (var (tz, p, idx) in teile)
                        {
                            for (var i = 0; i + 2 < idx.Length; i += 3)
                            {
                                var t = VorderTreffer(start, -vorn, p[idx[i]], p[idx[i + 1]], p[idx[i + 2]]);
                                if (t < best) { best = t; z = tz; }
                            }
                        }
                        bild[y, x] = z;
                    }
                }
                r.Add(bild);
            }
            return r;
        }
        finally
        {
            wurzel.RemoveChild(m.Wurzel);
            m.Wurzel.Free();
        }
    }

    /// <summary>Inseln und Splitter in einem Raster.</summary>
    public static Ergebnis Bewerten(Zeichen[,] b)
    {
        var (ny, nx) = (b.GetLength(0), b.GetLength(1));
        var stueck = new int[ny, nx];
        var stuecke = new List<(Zeichen Z, int Zellen, int XMin, int XMax, bool Offen, bool AmRand)>();
        for (var y = 0; y < ny; y++)
        {
            for (var x = 0; x < nx; x++)
            {
                if (stueck[y, x] != 0 || (b[y, x] != Zeichen.Kappe && b[y, x] != Zeichen.Haut)) { continue; }
                var z = b[y, x];
                var nr = stuecke.Count + 1;
                var offen = new Stack<(int, int)>();
                offen.Push((y, x));
                stueck[y, x] = nr;
                int zellen = 0, xmin = x, xmax = x;
                var offenNach = false;
                var amRand = false;
                while (offen.Count > 0)
                {
                    var (cy, cx) = offen.Pop();
                    zellen++;
                    xmin = Math.Min(xmin, cx);
                    xmax = Math.Max(xmax, cx);
                    foreach (var (dy, dx) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        var (qy, qx) = (cy + dy, cx + dx);
                        if (qy < 0 || qy >= ny || qx < 0 || qx >= nx) { offenNach = true; amRand = true; continue; }
                        // grenzt das Stueck an Kapuze, Augen/Brauen oder ins Freie, ist es nicht zwischen Haar eingeschlossen
                        if (b[qy, qx] is Zeichen.Stoff or Zeichen.Sonst or Zeichen.Nichts) { offenNach = true; }
                        if (stueck[qy, qx] != 0 || b[qy, qx] != z) { continue; }
                        stueck[qy, qx] = nr;
                        offen.Push((qy, qx));
                    }
                }
                stuecke.Add((z, zellen, xmin, xmax, offenNach, amRand));
            }
        }
        var gesicht = stuecke.Where(x => x.Z == Zeichen.Haut).Select(x => x.Zellen).DefaultIfEmpty(0).Max();
        var inseln = stuecke.Count(x => x.Z == Zeichen.Kappe && !x.AmRand && x.Zellen >= MinZellen && (x.XMax - x.XMin + 1) * Schritt < InselBreite);
        var gesichtGefunden = false;
        var splitter = 0;
        foreach (var x in stuecke.Where(x => x.Z == Zeichen.Haut))
        {
            if (x.Zellen == gesicht && !gesichtGefunden) { gesichtGefunden = true; continue; }
            if (x.Zellen >= MinZellen && !x.Offen) { splitter++; }
        }
        var kappe = 0;
        var haut = 0;
        foreach (var z in b) { if (z == Zeichen.Kappe) { kappe++; } else if (z == Zeichen.Haut) { haut++; } }
        var (flecken, fleckMm) = Hautflecken(b);
        return new Ergebnis(inseln, splitter, kappe, haut, flecken, fleckMm);
    }

    /// <summary>Ein Haut-Stueck, das laenger als das (m) ist, zaehlt als Hautfleck (Weisung P12-919 Punkt 3e: "groesser als 3 mm").</summary>
    public const float FleckGrenze = 0.003f;

    /// <summary>
    /// A 1.64.0 (Weisung P12-919 Punkt 3e, Fund F3 Frau lang rechte Schlaefe): Haut zwischen Straehnen. Jedes Stueck Haut ausser dem
    /// Gesicht (das groesste), das an Haar grenzt, zaehlt, wenn es in einer Richtung (waagerecht, senkrecht) laenger als FleckGrenze ist.
    /// Strenger als die Splitter: auch Stuecke, die an Kapuze oder Augen grenzen, und schraege Streifen (8er-Nachbarschaft: F3 lag im
    /// Raster als schraege Kette einzelner Strahlen, die die 4er-Nachbarschaft der Splitter nicht verbindet).
    /// </summary>
    public static (int Flecken, float GroessterMm) Hautflecken(Zeichen[,] b)
    {
        var (ny, nx) = (b.GetLength(0), b.GetLength(1));
        var gesehen = new bool[ny, nx];
        var stuecke = new List<(int Zellen, int Laenge, bool AnHaar)>();
        for (var y = 0; y < ny; y++)
        {
            for (var x = 0; x < nx; x++)
            {
                if (gesehen[y, x] || b[y, x] != Zeichen.Haut) { continue; }
                var offen = new Stack<(int, int)>();
                offen.Push((y, x));
                gesehen[y, x] = true;
                int zellen = 0, ymin = y, ymax = y, xmin = x, xmax = x;
                var anHaar = false;
                while (offen.Count > 0)
                {
                    var (cy, cx) = offen.Pop();
                    zellen++;
                    (ymin, ymax, xmin, xmax) = (Math.Min(ymin, cy), Math.Max(ymax, cy), Math.Min(xmin, cx), Math.Max(xmax, cx));
                    for (var dy = -1; dy <= 1; dy++)
                    {
                        for (var dx = -1; dx <= 1; dx++)
                        {
                            var (qy, qx) = (cy + dy, cx + dx);
                            if ((dy == 0 && dx == 0) || qy < 0 || qy >= ny || qx < 0 || qx >= nx) { continue; }
                            if (b[qy, qx] is Zeichen.Haar or Zeichen.Kappe) { anHaar = true; }
                            if (gesehen[qy, qx] || b[qy, qx] != Zeichen.Haut) { continue; }
                            gesehen[qy, qx] = true;
                            offen.Push((qy, qx));
                        }
                    }
                }
                stuecke.Add((zellen, Math.Max(ymax - ymin, xmax - xmin) + 1, anHaar));
            }
        }
        if (stuecke.Count == 0) { return (0, 0f); }
        var gesicht = stuecke.IndexOf(stuecke.MaxBy(s => s.Zellen));
        var rest = stuecke.Where((s, i) => i != gesicht && s.AnHaar).ToList();
        var flecken = rest.Count(s => s.Laenge * Schritt > FleckGrenze);
        return (flecken, rest.Count == 0 ? 0f : rest.Max(s => s.Laenge) * Schritt * 1000f);
    }

    /// <summary>A 1.64.0 (Weisung P12-923): groesste erlaubte Abweichung der Haarlinie von einer Geraden (m), Mann kurz von vorn. Begruendung: f707a3d (Nicos Skizze, Bucht) misst 4,6 mm, der neue Stand 2,0 mm; die Grenze liegt dazwischen.</summary>
    public const float LinieGrenze = 0.003f;

    /// <summary>Halbe Breite (m) des Stirnbereichs, in dem die Haarlinie gemessen wird (zwischen den Schlaefen).</summary>
    public const float LinieBreite = 0.045f;

    /// <summary>
    /// A 1.64.0 (Weisung P12-923, Nico 10:54: Haarlinie Mann kurz "ruhig, gerade, kein Knick"): Hoehe der Haarlinie je Spalte von vorn
    /// (unterste Zeile mit Haar oder Kappe direkt ueber der Haut des Gesichts) im Stirnbereich; gemessen wird die groesste Abweichung
    /// von der Geraden durch die beiden Enden (eine leichte Neigung des Kopfes in der Haltung ist so keine Abweichung). Bucht oder Stufe = rot.
    /// </summary>
    public static (float AbweichungMm, int Spalten) Linie(Zeichen[,] b)
    {
        var (ny, nx) = (b.GetLength(0), b.GetLength(1));
        var mitte = nx / 2;
        var halb = (int)Math.Round(LinieBreite / Schritt);
        var xs = new List<float>();
        var ys = new List<float>();
        for (var x = Math.Max(0, mitte - halb); x <= Math.Min(nx - 1, mitte + halb); x++)
        {
            // von unten (Stirn) nach oben: erste Zeile, ueber der Haar/Kappe beginnt
            for (var y = ny - 2; y >= 0; y--)
            {
                if (b[y + 1, x] == Zeichen.Haut && b[y, x] is Zeichen.Haar or Zeichen.Kappe)
                {
                    var hautDarunter = true;
                    for (var k = 1; k <= 3 && y + k < ny; k++) { hautDarunter &= b[y + k, x] == Zeichen.Haut; }
                    if (hautDarunter) { xs.Add(x); ys.Add(y); break; }
                }
            }
        }
        if (xs.Count < 3) { return (float.PositiveInfinity, xs.Count); }
        // Gerade durch die beiden Enden (je das aeussere Fuenftel links und rechts gemittelt): eine Bucht in der Mitte oder ein Knick
        // an einem Ende weicht davon ab; eine Ausgleichsgerade ueber alle Spalten wuerde eine breite Bucht zur Haelfte schlucken
        var n = Math.Max(1, xs.Count / 5);
        var (lx, ly) = (xs.Take(n).Average(), ys.Take(n).Average());
        var (rx, ry) = (xs.TakeLast(n).Average(), ys.TakeLast(n).Average());
        var k2 = rx > lx ? (ry - ly) / (rx - lx) : 0f;
        var max = xs.Zip(ys).Max(p => Math.Abs(p.Second - (ly + (k2 * (p.First - lx)))));
        return (max * Schritt * 1000f, xs.Count);
    }

    /// <summary>Gegenprobe Linie: eine Bucht von 1 cm nach oben (Breite 2 cm) mitten in der Haarlinie (wie f707a3d).</summary>
    public static Zeichen[,] MitBucht(Zeichen[,] b)
    {
        var c = (Zeichen[,])b.Clone();
        var (ny, nx) = (c.GetLength(0), c.GetLength(1));
        var halb = (int)Math.Round(0.01f / Schritt);
        var tief = (int)Math.Round(0.01f / Schritt);
        for (var x = (nx / 2) - halb; x <= (nx / 2) + halb; x++)
        {
            for (var y = ny - 2; y >= 0; y--)
            {
                if (c[y + 1, x] == Zeichen.Haut && c[y, x] is Zeichen.Haar or Zeichen.Kappe)
                {
                    for (var k = 0; k < tief && y - k >= 0; k++) { if (c[y - k, x] is Zeichen.Haar or Zeichen.Kappe) { c[y - k, x] = Zeichen.Haut; } }
                    break;
                }
            }
        }
        return c;
    }

    /// <summary>Gegenprobe Hautfleck (F3 nachgebaut): eine schraege Kette aus drei Haut-Strahlen mitten im Haar (oder in der Kappe).</summary>
    public static Zeichen[,] MitHautfleck(Zeichen[,] b)
    {
        var c = (Zeichen[,])b.Clone();
        var (ny, nx) = (c.GetLength(0), c.GetLength(1));
        foreach (var (ym, xm) in Plaetze(ny, nx))
        {
            var frei = true;
            for (var y = ym - 2; y <= ym + 2 && frei; y++)
            {
                for (var x = xm - 2; x <= xm + 2 && frei; x++) { frei = y >= 0 && y < ny && x >= 0 && x < nx && c[y, x] is Zeichen.Haar or Zeichen.Kappe; }
            }
            if (!frei) { continue; }
            for (var d = -1; d <= 1; d++) { c[ym + d, xm + d] = Zeichen.Haut; }
            return c;
        }
        return c;
    }

    /// <summary>Gegenprobe Insel: ein Fleck Kappe von 1 cm mitten auf der Haut der Stirn.</summary>
    public static Zeichen[,] MitFleck(Zeichen[,] b)
    {
        var c = (Zeichen[,])b.Clone();
        var (ny, nx) = (c.GetLength(0), c.GetLength(1));
        // unterste Zeile mit Haut in der Mitte = Stirn ueber der Braue nicht sicher; darum die Mitte des Haut-Bereichs der Mittelspalte
        var ys = Enumerable.Range(0, ny).Where(y => c[y, nx / 2] == Zeichen.Haut).ToList();
        if (ys.Count == 0) { return c; }
        var ym = ys[ys.Count / 2];
        var n = (int)Math.Round(0.01f / Schritt);
        for (var y = ym - (n / 2); y < ym + (n / 2); y++)
        {
            for (var x = (nx / 2) - (n / 2); x < (nx / 2) + (n / 2); x++)
            {
                if (y >= 0 && y < ny && x >= 0 && x < nx) { c[y, x] = Zeichen.Kappe; }
            }
        }
        return c;
    }

    /// <summary>Gegenprobe Splitter: ein Ring Haar (1,2 cm) mitten auf der Haut der Stirn; die Haut darin ist eingeschlossen.</summary>
    public static Zeichen[,] MitRing(Zeichen[,] b)
    {
        var c = (Zeichen[,])b.Clone();
        var (ny, nx) = (c.GetLength(0), c.GetLength(1));
        var n = (int)Math.Round(0.012f / Schritt);
        // erster Platz (von der Mitte aus), an dem der Ring samt einer Zelle Abstand ganz auf Haut liegt
        foreach (var (ym, xm) in Plaetze(ny, nx))
        {
            var frei = true;
            for (var y = ym - (n / 2) - 1; y <= ym + (n / 2) + 1 && frei; y++)
            {
                for (var x = xm - (n / 2) - 1; x <= xm + (n / 2) + 1 && frei; x++)
                {
                    frei = y >= 0 && y < ny && x >= 0 && x < nx && c[y, x] == Zeichen.Haut;
                }
            }
            if (!frei) { continue; }
            for (var y = ym - (n / 2); y <= ym + (n / 2); y++)
            {
                for (var x = xm - (n / 2); x <= xm + (n / 2); x++)
                {
                    if (y == ym - (n / 2) || y == ym + (n / 2) || x == xm - (n / 2) || x == xm + (n / 2)) { c[y, x] = Zeichen.Haar; }
                }
            }
            return c;
        }
        return c;
    }

    private static IEnumerable<(int Y, int X)> Plaetze(int ny, int nx) =>
        Enumerable.Range(0, ny).SelectMany(y => Enumerable.Range(0, nx).Select(x => (y, x)))
            .OrderBy(q => Math.Abs(q.y - (ny / 2)) + Math.Abs(q.x - (nx / 2)));

    private static float VorderTreffer(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a;
        var e2 = c - a;
        if (e2.Cross(e1).Dot(d) >= 0f) { return float.MaxValue; }
        var pv = d.Cross(e2);
        var det = e1.Dot(pv);
        if (MathF.Abs(det) < 1e-12f) { return float.MaxValue; }
        var inv = 1f / det;
        var tv = o - a;
        var uu = tv.Dot(pv) * inv;
        if (uu < 0f || uu > 1f) { return float.MaxValue; }
        var qv = tv.Cross(e1);
        var vv = d.Dot(qv) * inv;
        if (vv < 0f || uu + vv > 1f) { return float.MaxValue; }
        var t = e2.Dot(qv) * inv;
        return t > 1e-6f ? t : float.MaxValue;
    }

    /// <summary>Frisuren nur aus Straehnen, ohne Haarband unter der Kapuze: dort ist jede sichtbare Kappe ein Farbklecks.</summary>
    public static bool OhneBand(string frisur) => frisur == "zopf";

    /// <summary>Hautfleck-Pruefung (e) gilt fuer alle Frisuren ausser dem Zopf (Nico P12-922: Zopf bleibt wie abgenommen).</summary>
    public static bool FleckGeprueft(string frisur) => frisur != "zopf";

    /// <summary>Teil des Berichts (pruefung.json) und rote Funde: je Koerper jede Frisur ausser Bart, dazu die Gegenproben.</summary>
    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            Zeichen[,]? probe = null;
            Zeichen[,]? probeZopf = null;
            foreach (var (fr, _) in FigurTabelle.Frisuren(k).Where(f => f.Frisur != "bart"))
            {
                var raster = Raster(wurzel, k, fr, ap);
                for (var i = 0; i < raster.Count; i++)
                {
                    var e = Bewerten(raster[i]);
                    var flach = OhneBand(fr) ? e.Kappe : 0;
                    // Hautfleck (e): nicht beim Zopf, den Nico so abgenommen hat (Weisung P12-922, Nico 14.12.2026 10:48 MEZ: "Punkt 1 ist
                    // genau so wie ich es mir vorgestellt habe"); dort nur gezaehlt und gemeldet
                    var flecken = FleckGeprueft(fr) ? e.Flecken : 0;
                    if (e.Inseln > 0 || e.Splitter > 0 || flach > 0 || flecken > 0) { rotListe.Add($"Haaransatz {k} {fr} blick {Winkel[i]:0}: {e.Inseln} Inseln, {e.Splitter} Hautsplitter, {flach} Strahlen flache Kappe, {flecken} Hautflecken"); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"frisur\":\"{fr}\",\"blick\":{Winkel[i]:0},\"inseln\":{e.Inseln},\"splitter\":{e.Splitter},\"flach\":{flach},\"flecken\":{e.Flecken},\"fleck_mm\":{e.FleckMm:0},\"fleck_geprueft\":{(FleckGeprueft(fr) ? "true" : "false")},\"kappe\":{e.Kappe},\"haut\":{e.Haut}}}"));
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG haaransatz {k} {fr} blick {Winkel[i]:0}: inseln {e.Inseln} splitter {e.Splitter} flecken {e.Flecken} (groesster {e.FleckMm:0} mm) kappe {e.Kappe} haut {e.Haut}"));
                }
                if (k == "mann" && fr == "kurz")
                {
                    var (abw, spalten) = Linie(raster[0]);
                    var (abwG, _) = Linie(MitBucht(raster[0]));
                    if (abw > LinieGrenze * 1000f) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Haarlinie mann kurz vorn: Abweichung {abw:0.0} mm > {LinieGrenze * 1000f:0} mm ({spalten} Spalten)")); }
                    if (abwG <= LinieGrenze * 1000f) { rotListe.Add("Gegenprobe Haarlinie mann kurz: Bucht 1 cm nicht gefunden (Pruefung blind)"); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"mann\",\"frisur\":\"kurz\",\"haarlinie_mm\":{abw:0.0},\"spalten\":{spalten},\"grenze_mm\":{LinieGrenze * 1000f:0},\"gegenprobe_bucht_mm\":{abwG:0.0}}}"));
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG haarlinie mann kurz vorn: abweichung {abw:0.0} mm ({spalten} spalten), gegenprobe bucht {abwG:0.0} mm"));
                }
                probe ??= raster[0];
                if (OhneBand(fr)) { probeZopf ??= raster[0]; }
            }
            if (probe is null) { rotListe.Add($"Haaransatz {k}: keine Frisur geprueft"); continue; }
            var g1 = Bewerten(MitFleck(probe));
            var g2 = Bewerten(MitRing(probe));
            var g3 = probeZopf is null ? 0 : Bewerten(MitFleck(probeZopf)).Kappe;
            var g4 = Bewerten(MitHautfleck(probe)).Flecken;
            if (g4 == 0) { rotListe.Add($"Gegenprobe Haaransatz {k}: Hautfleck zwischen Straehnen nicht gefunden (Pruefung blind)"); }
            if (g1.Inseln == 0) { rotListe.Add($"Gegenprobe Haaransatz {k}: Fleck Kappe auf der Stirn nicht gefunden (Pruefung blind)"); }
            if (g3 == 0) { rotListe.Add($"Gegenprobe Haaransatz {k}: Fleck Kappe auf Zopf nicht als flache Kappe gezaehlt (Pruefung blind)"); }
            if (g2.Splitter == 0) { rotListe.Add($"Gegenprobe Haaransatz {k}: von Haar eingeschlossene Haut nicht gefunden (Pruefung blind)"); }
            zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"gegenprobe\":true,\"inseln_fleck\":{g1.Inseln},\"splitter_ring\":{g2.Splitter},\"flach_fleck\":{g3},\"hautfleck\":{g4}}}"));
            GD.Print($"FIGURPRUEFUNG haaransatz gegenprobe {k}: fleck inseln {g1.Inseln}, ring splitter {g2.Splitter}, fleck flach {g3}, hautfleck {g4}");
        }
        return string.Join(",\n", zeilen);
    }
}
