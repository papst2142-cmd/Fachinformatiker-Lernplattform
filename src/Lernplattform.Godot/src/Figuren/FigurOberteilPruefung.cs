// A 1.64.0 (Weisung P12-925 K3, Chat 14.12.2026: "Mann Hemd und Mann Jacke: helle Striche/Punkte auf der Brust ... Pruefung 'fremde
// Farbe im Oberteil' mit Gegenprobe"): je Kleidung der Kleidungswelle mit Unterteil (Stoffe hemd/unterhemd/top, FigurBau.IstInnen)
// ein Raster von Strahlen (alle 4 mm, 44 cm breit, von der Huefte bis ueber die Schultern) von vorn, schraeg links und schraeg rechts
// (je 40 Grad) und von hinten, in jeder Bewegung der Figur zu zwei Zeiten (Anfang, Mitte). Jeder Strahl bekommt ein Zeichen (erster
// Treffer, beide Seiten: die Stoffe werden beidseitig gezeichnet): Unterteil, anderer Stoff, Haut oder nichts.
//  - Fremd (rot): ein zusammenhaengendes Stueck Unterteil (4er-Nachbarschaft, ab MinZellen Strahlen), das ringsum nur an anderen
//    Stoff grenzt (nicht an Haut, nicht an nichts, nicht an den Rand des Rasters): das Unterteil sticht mitten im Oberteil durch.
//    Wo das Unterteil gewollt sichtbar ist (Ausschnitt, V des Sakkos, offener Kragen), grenzt es an die Haut des Halses.
//    Gezaehlt werden nur Strahlen, bei denen knapp hinter dem Unterteil (DurchTiefe) der andere Stoff liegt (InnenDurch): das Unterteil
//    liegt vor dem Oberteil. Im V des Sakkos liegt hinter dem Hemd der Koerper (Fund 14.12.: Anzug schraeg, Hosenanzug beim Joggen).
//  - Gegenprobe (muss rot sein): ein Stueck Unterteil von 3 x 3 Strahlen (vor dem Oberteil) mitten in den anderen Stoff gesetzt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurOberteilPruefung
{
    public const float Schritt = 0.004f, Breite = 0.22f, Unten = -0.30f, Oben = 0.22f;

    public const int MinZellen = 2;

    public static readonly float[] Winkel = [0f, -40f, 40f, 180f];

    /// <summary>InnenDurch: Unterteil im ersten Treffer, und knapp dahinter (DurchTiefe) liegt ein anderer Stoff: es liegt vor dem Oberteil.</summary>
    /// <summary>Krawatte nur waehrend des Rasters (A 1.65.0 Teil 6, P12-939 Punkt 1 "Krawatte am Aermel"): liegt knapp hinter ihr Sakko
    /// oder Revers, sticht sie durch (InnenDurch), sonst zaehlt sie als Stoff.</summary>
    public enum Zeichen : byte { Nichts, Haut, Innen, Stoff, Radler, InnenDurch, Krawatte, Revers }

    public static bool IstKrawatte(string material) => material.Contains("KW_krawatte_", StringComparison.Ordinal);

    /// <summary>Das Revers liegt in der Quelle unter der Krawatte (Fund 16.12.: 72 von 95 Proben im V); hinter der Krawatte zaehlt es nicht.</summary>
    public static bool IstRevers(string material) => material.Contains("KW_revers_", StringComparison.Ordinal);

    /// <summary>
    /// So weit (m) hinter einem Treffer auf das Unterteil wird nach anderem Stoff gesucht. Fund 14.12. (Anzug schraeg 40 Grad, Hosenanzug
    /// beim Joggen): im V des Sakkos kann ein Stueck Hemd ringsum an Sakko und Krawatte grenzen; dort liegt hinter dem Hemd der Koerper,
    /// nicht das Sakko. Durchstechen heisst: das Unterteil liegt VOR dem Oberteil.
    /// </summary>
    public const float DurchTiefe = 0.015f;

    /// <summary>Kleidungen mit Unterteil (die Pruefung braucht ein Unterteil, sonst ist sie blind).</summary>
    public static IEnumerable<(string Koerper, string Kleidung)> Kleidungen() =>
        new[] { "mann", "frau" }.SelectMany(k => FigurTabelle.KleidungenVon(k).Where(kl => FigurTabelle.IstKw(kl) || kl == "alltag").Select(kl => (k, kl)));

    /// <summary>
    /// Raster von vorn, schraeg und hinten um einen Knochen. hautNur: nur Haut-Dreiecke, deren erste Ecke am staerksten an einem
    /// Knochen haengt, dessen Name einen dieser Teile enthaelt (Knoechel: nur Bein und Fuss, nicht die Hand beim Hocken).
    /// art (A 1.65.0): Zeichen je Kleidungsnetz und Material statt Innen/Radler/Stoff nach dem Material.
    /// </summary>
    public static List<Zeichen[,]> Raster(FigurModell m, Animation? anim, double zeit, string knochen = "spine_03", float unten = Unten, float oben = Oben, float breite = Breite, string[]? hautNur = null, bool strumpfAlsHaut = false, Func<MeshInstance3D, string, Zeichen>? art = null)
    {
        var sk = m.Skelett;
        // A 1.65.0 (P12-965 M3): ohne Bewegung gilt die schon gesetzte Haltung (Spielfigur.Takt, Haltung wie im Spiel)
        if (anim is not null) { FigurHaltung.Setzen(sk, anim, zeit); }
        var teile = new List<(Zeichen Z, Vector3[] P, int[] Idx)>();
        foreach (var mi in m.Haut.Concat(m.Kleidung).Where(x => x.Visible && !x.Name.ToString().Contains("Eye", StringComparison.Ordinal)))
        {
            var hs = FigurNetz.HautVon(sk, mi, null);
            var istStoff = m.Kleidung.Contains(mi);
            for (var k = 0; k < hs.Count; k++)
            {
                var mat = mi.GetActiveMaterial(Math.Min(k, mi.Mesh.GetSurfaceCount() - 1))?.ResourceName ?? "";
                // A 1.65.0 (P12-945): Strumpf (Teilflaeche des Haut-Netzes) ist Stoff; strumpfAlsHaut nur fuer die Gegenprobe "Strumpf aus"
                // A 1.65.0 (P12-958): art legt das Zeichen der Kleidung fest (Bund: Stueck der Unterteil-Stelle = Innen)
                var z = !istStoff ? (FigurStrumpf.IstStrumpf(mat) && !strumpfAlsHaut ? Zeichen.Stoff : Zeichen.Haut) : art is not null ? art(mi, mat) : FigurBau.IstInnen(mat) ? Zeichen.Innen : FigurBau.IstRadler(mat) ? Zeichen.Radler : IstKrawatte(mat) ? Zeichen.Krawatte : IstRevers(mat) ? Zeichen.Revers : Zeichen.Stoff;
                var idx = hs[k].Idx;
                if (z == Zeichen.Haut && hautNur is not null)
                {
                    var h = hs[k];
                    var nur = new List<int>();
                    for (var i = 0; i + 2 < idx.Length; i += 3)
                    {
                        var name = sk.GetBoneName(h.Knochen[h.Bo[(idx[i] * h.St) + FigurNetz.Staerkster(h, idx[i])]]);
                        if (hautNur.Any(n => name.Contains(n, StringComparison.Ordinal))) { nur.Add(idx[i]); nur.Add(idx[i + 1]); nur.Add(idx[i + 2]); }
                    }
                    idx = [.. nur];
                }
                teile.Add((z, FigurNetz.Gehaeutet(sk, hs[k]), idx));
            }
        }
        var brust = sk.GetBoneGlobalPose(sk.FindBone(knochen));
        var becken = sk.GetBoneGlobalPose(sk.FindBone("pelvis"));
        var vorn0 = becken.Basis * new Vector3(0, 0, 1);
        vorn0.Y = 0f;
        vorn0 = vorn0.LengthSquared() < 1e-6f ? new Vector3(0, 0, 1) : vorn0.Normalized();
        var s = 1f / m.Skala;
        var nx = (int)Math.Round(2 * breite / Schritt) + 1;
        var ny = (int)Math.Round((oben - unten) / Schritt) + 1;
        var r = new List<Zeichen[,]>();
        LetzteAchsen.Clear();
        foreach (var w in Winkel)
        {
            var vorn = vorn0.Rotated(Vector3.Up, Mathf.DegToRad(w));
            var seite = Vector3.Up.Cross(vorn).Normalized();
            LetzteAchsen.Add((brust.Origin, seite, vorn, s, unten, oben, breite));
            // Dreiecke nach ihrer Lage im Raster in Faecher (schnell): je Fach die Dreiecke, deren Rechteck es beruehrt
            var fach = new List<(Zeichen, Vector3, Vector3, Vector3)>[ny, nx];
            foreach (var (tz, p, idx) in teile)
            {
                for (var i = 0; i + 2 < idx.Length; i += 3)
                {
                    var (a, b, c) = (p[idx[i]], p[idx[i + 1]], p[idx[i + 2]]);
                    float X(Vector3 q) => ((seite.Dot(q - brust.Origin) / s) + breite) / Schritt;
                    float Y(Vector3 q) => (oben - ((q - brust.Origin).Y / s)) / Schritt;
                    var x0 = (int)Math.Floor(Math.Min(X(a), Math.Min(X(b), X(c))));
                    var x1 = (int)Math.Ceiling(Math.Max(X(a), Math.Max(X(b), X(c))));
                    var y0 = (int)Math.Floor(Math.Min(Y(a), Math.Min(Y(b), Y(c))));
                    var y1 = (int)Math.Ceiling(Math.Max(Y(a), Math.Max(Y(b), Y(c))));
                    for (var y = Math.Max(0, y0); y <= Math.Min(ny - 1, y1); y++)
                    {
                        for (var x = Math.Max(0, x0); x <= Math.Min(nx - 1, x1); x++) { (fach[y, x] ??= []).Add((tz, a, b, c)); }
                    }
                }
            }
            var bild = new Zeichen[ny, nx];
            for (var y = 0; y < ny; y++)
            {
                for (var x = 0; x < nx; x++)
                {
                    if (fach[y, x] is not { } liste) { continue; }
                    var start = brust.Origin + (((seite * (-breite + (x * Schritt))) + (Vector3.Up * (oben - (y * Schritt)))) * s) + (vorn * 0.6f * s);
                    var best = float.MaxValue;
                    var z = Zeichen.Nichts;
                    foreach (var (tz, a, b, c) in liste)
                    {
                        var t = Treffer(start, -vorn, a, b, c);
                        if (t < best) { best = t; z = tz; }
                    }
                    if (z is Zeichen.Innen or Zeichen.Krawatte)
                    {
                        var krawatte = z == Zeichen.Krawatte;
                        foreach (var (tz, a, b, c) in liste)
                        {
                            if (tz != Zeichen.Stoff && (krawatte || tz is not (Zeichen.Krawatte or Zeichen.Revers))) { continue; }
                            var t = Treffer(start, -vorn, a, b, c);
                            if (t > best && t <= best + (DurchTiefe * s)) { z = Zeichen.InnenDurch; break; }
                        }
                        if (z == Zeichen.Krawatte) { z = Zeichen.Stoff; }
                    }
                    if (z == Zeichen.Revers) { z = Zeichen.Stoff; }
                    bild[y, x] = z;
                }
            }
            r.Add(bild);
        }
        return r;
    }

    /// <summary>Stuecke Unterteil, die ringsum nur an anderen Stoff grenzen (fremde Farbe im Oberteil); groesstes in Strahlen.</summary>
    public static (int Fremd, int Groesst) Bewerten(Zeichen[,] b)
    {
        var (f, g, _, _) = BewertenWo(b);
        return (f, g);
    }

    /// <summary>Wie Bewerten, dazu die Mitte (Zeile, Spalte im Raster) des groessten Stuecks (A 1.66.0, P12-991 Punkt 2: Ort ausgeben).</summary>
    public static (int Fremd, int Groesst, float Y, float X) BewertenWo(Zeichen[,] b)
    {
        var (my, mx) = (0f, 0f);
        var (ny, nx) = (b.GetLength(0), b.GetLength(1));
        var gesehen = new bool[ny, nx];
        var (fremd, groesst) = (0, 0);
        for (var y = 0; y < ny; y++)
        {
            for (var x = 0; x < nx; x++)
            {
                if (gesehen[y, x] || b[y, x] is not (Zeichen.Innen or Zeichen.InnenDurch)) { continue; }
                var offen = new Stack<(int, int)>();
                offen.Push((y, x));
                gesehen[y, x] = true;
                var zellen = 0;
                var frei = false;
                var (sy, sx) = (0, 0);
                while (offen.Count > 0)
                {
                    var (cy, cx) = offen.Pop();
                    if (b[cy, cx] == Zeichen.InnenDurch) { zellen++; sy += cy; sx += cx; }
                    foreach (var (dy, dx) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        var (qy, qx) = (cy + dy, cx + dx);
                        if (qy < 0 || qy >= ny || qx < 0 || qx >= nx) { frei = true; continue; }
                        var q = b[qy, qx];
                        if (q is Zeichen.Haut or Zeichen.Nichts) { frei = true; }
                        if (q is not (Zeichen.Innen or Zeichen.InnenDurch) || gesehen[qy, qx]) { continue; }
                        gesehen[qy, qx] = true;
                        offen.Push((qy, qx));
                    }
                }
                if (!frei && zellen >= MinZellen)
                {
                    fremd++;
                    if (zellen > groesst) { (groesst, my, mx) = (zellen, sy / (float)zellen, sx / (float)zellen); }
                }
            }
        }
        return (fremd, groesst, my, mx);
    }

    /// <summary>Gegenprobe: 3 x 3 Strahlen Unterteil mitten in den anderen Stoff (Stelle mit 5 x 5 Stoff ringsum).</summary>
    public static Zeichen[,]? MitFremd(Zeichen[,] b)
    {
        var (ny, nx) = (b.GetLength(0), b.GetLength(1));
        var c = (Zeichen[,])b.Clone();
        for (var y = ny / 2; y < ny - 3; y++)
        {
            for (var x = nx / 2; x < nx - 3; x++)
            {
                var alle = true;
                for (var dy = -1; dy <= 3 && alle; dy++)
                {
                    for (var dx = -1; dx <= 3 && alle; dx++) { alle = b[y + dy, x + dx] == Zeichen.Stoff; }
                }
                if (!alle) { continue; }
                for (var dy = 0; dy < 3; dy++)
                {
                    for (var dx = 0; dx < 3; dx++) { c[y + dy, x + dx] = Zeichen.InnenDurch; }
                }
                return c;
            }
        }
        return null;
    }

    /// <summary>Lage je Bild des letzten Rasters (Ursprung am Knochen, Seite, Blick, Skala, Raster unten/oben/breite), fuer OrtVon.</summary>
    public static readonly List<(Vector3 O, Vector3 Seite, Vector3 Vorn, float S, float Unten, float Oben, float Breite)> LetzteAchsen = [];

    /// <summary>A 1.66.0 (Weisung P12-991 Punkt 2, Nico 18:52 MEZ: "Ort der Strahlen ausgeben"): Stelle eines Stuecks im Bild i des letzten
    /// Rasters als Text: naechster Knochen (Lage in der Haltung), Hoehe ueber/unter dem Raster-Knochen und seitlich (cm, vom Blick aus),
    /// gemessen in der Haltung des Bildes, auf der Ebene durch den Raster-Knochen quer zum Blick.</summary>
    public static string OrtVon(Skeleton3D sk, int i, float y, float x)
    {
        var (o, seite, _, s, _, oben, breite) = LetzteAchsen[i];
        var (dx, dy) = (-breite + (x * Schritt), oben - (y * Schritt));
        var p = o + (((seite * dx) + (Vector3.Up * dy)) * s);
        var (bn, bd) = ("", float.MaxValue);
        for (var b = 0; b < sk.GetBoneCount(); b++)
        {
            var d = (sk.GetBoneGlobalPose(b).Origin - p).Length();
            if (d < bd) { (bn, bd) = (sk.GetBoneName(b), d); }
        }
        return string.Create(CultureInfo.InvariantCulture, $"naechster Knochen {bn}, {dy * 100:0.0} cm {(dy >= 0 ? "ueber" : "unter")} und {Math.Abs(dx) * 100:0.0} cm {(dx >= 0 ? "rechts" : "links")} der Brust im Bild");
    }

    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var (k, kl) in Kleidungen())
        {
            var m = FigurModell.Bauen(k, kl, "kurz", false, false);
            wurzel.AddChild(m.Wurzel);
            try
            {
                var mitInnen = m.Kleidung.Any(mi => Enumerable.Range(0, mi.Mesh.GetSurfaceCount()).Any(s => FigurBau.IstInnen(mi.GetActiveMaterial(s)?.ResourceName ?? "")));
                if (!mitInnen) { continue; }
                var (bilder, rotB, groesst) = (0, 0, 0);
                var gegen = -1;
                var erste = "";
                var ort = "";
                foreach (var n in FigurTabelle.Bewegungen)
                {
                    var a = ap.GetAnimation(n);
                    foreach (var t in new[] { 0.0, a.Length / 2 })
                    {
                        var r = Raster(m, a, t);
                        for (var i = 0; i < r.Count; i++)
                        {
                            bilder++;
                            var (f, g, wy, wx) = BewertenWo(r[i]);
                            if (f > 0)
                            {
                                rotB++;
                                if (g > groesst) { ort = string.Create(CultureInfo.InvariantCulture, $"{n} {t:0.00} s blick {Winkel[i]:0}: {OrtVon(m.Skelett, i, wy, wx)}"); }
                                groesst = Math.Max(groesst, g);
                                if (erste == "") { erste = string.Create(CultureInfo.InvariantCulture, $"{n} {t:0.00} s blick {Winkel[i]:0}"); }
                            }
                            if (gegen < 0 && i == 0 && MitFremd(r[i]) is { } probe) { gegen = Bewerten(probe).Fremd; }
                        }
                    }
                }
                if (bilder == 0 || rotB > 0) { rotListe.Add($"Fremde Farbe im Oberteil {k} {kl}: {rotB} von {bilder} Bildern (zuerst {erste}), groesstes Stueck {groesst} Strahlen{(ort == "" ? "" : $", Ort des groessten Stuecks: {ort}")}"); }
                if (gegen <= 0) { rotListe.Add($"Gegenprobe fremde Farbe im Oberteil {k} {kl}: Stueck Unterteil im Stoff nicht gefunden (Pruefung blind)"); }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"bilder\":{bilder},\"rot\":{rotB},\"groesst\":{groesst},\"gegenprobe\":{gegen}{(ort == "" ? "" : $",\"ort\":\"{ort}\"")}}}"));
                GD.Print($"FIGURPRUEFUNG oberteil {k} {kl}: {rotB} von {bilder} bildern mit fremder farbe{(erste == "" ? "" : $" (zuerst {erste})")}, groesstes {groesst}, gegenprobe {gegen}{(ort == "" ? "" : $", ort {ort}")}");
            }
            finally
            {
                wurzel.RemoveChild(m.Wurzel);
                m.Wurzel.Free();
            }
        }
        if (zeilen.Count == 0) { rotListe.Add("Fremde Farbe im Oberteil: keine Kleidung mit Unterteil gefunden (Pruefung blind)"); }
        return string.Join(",\n", zeilen);
    }

    /// <summary>Bewegungen im Stehen und Gehen: dort darf die Radlerhose nie zu sehen sein. Im Sitzen, Hocken und Kriechen ist sie
    /// gewollt zu sehen (dafuer ist sie da, Nico: Radlerhose bleibt).</summary>
    public static readonly string[] RadlerBewegungen =
        ["Idle_Loop", "Idle_LookAround_Loop", "Idle_Talking_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Jump_Start", "Jump_Loop", "Jump_Land"];

    /// <summary>Strahlen auf die Radlerhose in einem Raster.</summary>
    public static int Radler(Zeichen[,] b) => b.Cast<Zeichen>().Count(z => z == Zeichen.Radler);

    /// <summary>
    /// A 1.64.0 (Weisung P12-925 K2): Rock und Kleid, im Stehen und Gehen (RadlerBewegungen, je Anfang und Mitte) von vorn, schraeg und
    /// hinten: kein Strahl trifft die Radlerhose (Raster von der Huefte bis unter die Knie um das Becken). Gegenprobe: ein Strahl
    /// Radlerhose in das Raster gesetzt wird gezaehlt.
    /// </summary>
    public static string RadlerBericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        // A 1.65.0 (Weisung P12-958): jede Kleidung der Frau mit Rock (Bluse mit Rock, Kleid; im Mischungs-Lauf die Kombinationen mit Rock)
        foreach (var kl in FigurTabelle.KleidungenVon("frau").Where(x => FigurMischung.MitRock(FigurMischung.Teile(x).Unterteil)))
        {
            var m = FigurModell.Bauen("frau", kl, "kurz", false, false);
            wurzel.AddChild(m.Wurzel);
            try
            {
                var (bilder, rotB, meist) = (0, 0, 0);
                var erste = "";
                var gegen = -1;
                foreach (var n in RadlerBewegungen)
                {
                    var a = ap.GetAnimation(n);
                    foreach (var t in new[] { 0.0, a.Length / 2 })
                    {
                        var r = Raster(m, a, t, "pelvis", -0.55f, 0.05f, 0.32f);
                        for (var i = 0; i < r.Count; i++)
                        {
                            bilder++;
                            var z = Radler(r[i]);
                            if (z > 0)
                            {
                                rotB++;
                                meist = Math.Max(meist, z);
                                if (erste == "") { erste = string.Create(CultureInfo.InvariantCulture, $"{n} {t:0.00} s blick {Winkel[i]:0}"); }
                            }
                            if (gegen < 0)
                            {
                                var c = (Zeichen[,])r[i].Clone();
                                c[c.GetLength(0) / 2, c.GetLength(1) / 2] = Zeichen.Radler;
                                gegen = Radler(c) - z;
                            }
                        }
                    }
                }
                if (bilder == 0 || rotB > 0) { rotListe.Add($"Radlerhose sichtbar frau {kl}: {rotB} von {bilder} Bildern (zuerst {erste}), hoechstens {meist} Strahlen"); }
                if (gegen <= 0) { rotListe.Add($"Gegenprobe Radlerhose frau {kl}: gesetzter Strahl nicht gezaehlt (Pruefung blind)"); }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"frau\",\"kleidung\":\"{kl}\",\"bilder\":{bilder},\"rot\":{rotB},\"strahlen\":{meist},\"gegenprobe\":{gegen}}}"));
                GD.Print($"FIGURPRUEFUNG radler frau {kl}: {rotB} von {bilder} bildern mit radlerhose{(erste == "" ? "" : $" (zuerst {erste})")}, hoechstens {meist} strahlen, gegenprobe {gegen}");
            }
            finally
            {
                wurzel.RemoveChild(m.Wurzel);
                m.Wurzel.Free();
            }
        }
        return string.Join(",\n", zeilen);
    }

    private static float Treffer(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a;
        var e2 = c - a;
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
}
