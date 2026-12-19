// A 1.65.0 Kleidungs-Anpasser Baustein 1b Mindestabstand (Weisung P12-937 Punkt 1: Bilder a/b zur Wahl; Weisung P12-939: Nico hat
// 15.12.2026 12:35 MEZ a gewaehlt): Unterteil 3 mm, Oberteil 5 mm, Jacke 8 mm ueber dem, was direkt darunter liegt (Haut bzw.
// Unterschicht). Wirkt in jedem Bau. Nur fuer Vergleichsbilder: Schalter B2VMINDEST=aus (ohne) bzw. =b (ueberall 3 mm).
//
// Verfahren je Ecke der Kleidung (Ruhehaltung, Ort im Modell): Strahl nach innen (gegen die Normale) bis 2,5 cm; liegt dort Haut oder ein
// anderes Teil naeher als der Mindestabstand der eigenen Schicht, geht die Ecke um den Rest nach aussen. Strahl nach aussen bis 2 cm:
// liegt dort Haut oder ein Teil einer TIEFEREN Schicht (die Ecke steckt darunter, Durchstich), geht die Ecke darueber hinaus plus Abstand
// (nur Aussenseite/Innenseite passend gerichteter Dreiecke; eingestecktes Oberteil im Unterteil und Hose im Schuh bleiben).
// Zubehoer (Krawatte, Knopfleiste, Revers, Kragen, Reissverschluss, Beleg) zaehlt als Hindernis, wird aber nicht selbst gemessen: es geht
// glatt mit seinem Hauptteil mit (gewichtetes Mittel bis 2,5 cm). Gleiche Lage = gleiche Verschiebung in allen Teilen (Naehte bleiben zu). Die Verschiebung
// wird ueber die Nachbarn sanft auslaufend geglaettet (nie kleiner als noetig, 8 Runden). Drei Durchgaenge (eingesteckte Teile, Hose ueber Hemd).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurMindestabstand
{
    /// <summary>Gewaehlte Versuchs-Variante ("a" oder "b"), sonst null (aus).</summary>
    /// <remarks>Seit Weisung P12-939 (Nico 15.12.2026 12:35 MEZ: a = 3/5/8 mm) immer "a". Nur fuer Vergleichsbilder am Rechner:
    /// B2VMINDEST=aus (Stand vor dem Mindestabstand) bzw. B2VMINDEST=b (ueberall 3 mm, nicht gewaehlt).</remarks>
    public static string? Variante => System.Environment.GetEnvironmentVariable("B2VMINDEST") switch { "aus" => null, "b" => "b", _ => "a" };

    /// <summary>Schicht eines Teils: 0 Unterteil, 1 Oberteil, 2 Jacke, -1 nicht verschieben (Schuhe).</summary>
    /// <remarks>P12-938: beim Hemd gehoeren Kragen und Kragenblatt zum Hemd (Schicht 1); vorher stand der Kragen dort als Jacke
    /// und das Kragenblatt blieb stehen, waehrend das Hemd nach aussen ging.</remarks>
    public static int Schicht(string teil, string kleidung) => teil switch
    {
        "Kragen" or "Kragenblatt" when kleidung.EndsWith(" hemd", StringComparison.Ordinal) => 1,
        "Kragenblatt" => 1,
        "Hose" or "Jeans" or "Rock" or "Radler" or "Futter" => 0,
        "Hemd" or "Top" or "Bluse" or "Unterhemd" or "Krawatte" or "Knopfleiste" or "Blusenkragen" or "Beleg" => 1,
        "Sakko" or "Revers" or "Blazer" or "Blazerkragen" or "Jacke" or "Kragen" or "Reissverschluss" => 2,
        _ => -1,
    };

    /// <summary>Zubehoer: geht mit seinem Hauptteil mit, wird nicht selbst gemessen.</summary>
    public static bool IstZubehoer(string teil) => teil is "Krawatte" or "Knopfleiste" or "Revers" or "Blazerkragen" or "Blusenkragen" or "Kragen" or "Kragenblatt" or "Reissverschluss" or "Beleg";

    /// <summary>Kragen um den Hals (P12-938): darunter bleibt der Hauptteil, wie er ist. Revers, Krawatte, Knopfleiste und Reissverschluss
    /// liegen flach auf und gehen nur mit (sonst hielte das Revers das Sakko fest und die Krawatte stuende wieder am Aermelansatz durch).</summary>
    public static bool IstKragen(string teil) => teil is "Kragen" or "Kragenblatt" or "Blazerkragen" or "Blusenkragen";

    /// <summary>
    /// Gegenprobe (Schalter B2VMINDEST_GEGENPROBE=alt): Verfahren wie bis P12-938, damit die Pruefung den Chat-Fund K1 wieder rot
    /// zeigt: eigenes Zubehoer gilt als Hindernis unter dem Hauptteil, Zubehoer folgt dem Mittel bis 2,5 cm (ruhende Ecken zaehlen 0).
    /// </summary>
    public static bool GegenprobeAlt => System.Environment.GetEnvironmentVariable("B2VMINDEST_GEGENPROBE") == "alt";

    /// <summary>Zahl der naechsten Ecken des Hauptteils, deren Verschiebung das Zubehoer uebernimmt (P12-938).</summary>
    private const int ZubehoerNachbarn = 8;

    /// <summary>Suchweite (m) vom Zubehoer zum Hauptteil darunter bzw. darueber, entlang der Normale des Zubehoers (P12-938).</summary>
    private const float ZubehoerSuche = 0.03f;

    /// <summary>Zubehoer-Ecken bis zu diesem Abstand (m) zur naechsten Hauptteil-Ecke gelten als Kontakt (P12-938, Spalt am Halsausschnitt).</summary>
    private const float ZubehoerKontakt = 0.005f;

    /// <summary>Hauptteil-Stellen bis zu diesem Abstand (m) an eigenem Zubehoer bleiben unverschoben (Rand unter der Kragenkante, P12-938).</summary>
    private const float ZubehoerNah = 0.015f;

    /// <summary>
    /// P12-938 Pruefung "Zubehoer bleibt auf seinem Hauptteil": groesste Aenderung (m) des Abstands einer Zubehoer-Ecke zur Flaeche
    /// ihres Hauptteils (siehe ZubehoerPruefen).
    /// </summary>
    public const float ZubehoerGrenze = 0.0005f;

    /// <summary>Mindestabstand (m) je Schicht und Variante.</summary>
    public static float Abstand(string variante, int schicht) => variante == "b" ? 0.003f : schicht switch { 0 => 0.003f, 1 => 0.005f, _ => 0.008f };

    private const float InnenSuche = 0.025f, AussenSuche = 0.02f, Zelle = 0.02f;

    private static string TeilVon(string name)
    {
        var w = name.Split('_');
        return w.Length >= 3 ? w[^1] : name;
    }

    private static (long, long, long) Lage(Vector3 q) => ((long)Math.Round(q.X * 1e5), (long)Math.Round(q.Y * 1e5), (long)Math.Round(q.Z * 1e5));

    private sealed class Gitter
    {
        public readonly List<(Vector3 A, Vector3 B, Vector3 C, int Teil, Vector3 N)> D = [];

        /// <summary>Herkunft je Dreieck (Teilflaeche und Ecken-Index), fuer die Verschiebung unter dem Zubehoer (P12-938).</summary>
        public readonly List<(int K, int A, int B, int C)> Ecken = [];
        private readonly Dictionary<(int, int, int), List<int>> _g = [];

        private static int Z(float f) => (int)MathF.Floor(f / Zelle);

        public void Add(Vector3 a, Vector3 b, Vector3 c, int teil, float zeichen, (int K, int A, int B, int C) ecken = default)
        {
            var n = D.Count;
            Ecken.Add(ecken);
            D.Add((a, b, c, teil, (b - a).Cross(c - a).Normalized() * zeichen));
            var lo = a.Min(b).Min(c);
            var hi = a.Max(b).Max(c);
            for (var x = Z(lo.X); x <= Z(hi.X); x++)
            {
                for (var y = Z(lo.Y); y <= Z(hi.Y); y++)
                {
                    for (var z = Z(lo.Z); z <= Z(hi.Z); z++)
                    {
                        if (!_g.TryGetValue((x, y, z), out var l)) { _g[(x, y, z)] = l = []; }
                        l.Add(n);
                    }
                }
            }
        }

        /// <summary>Naechster Treffer in beiden Richtungen (+r und -r) bis len, beide Seiten der Dreiecke: (Abstand mit Vorzeichen, Dreieck, u, v), sonst Dreieck -1.</summary>
        public (float T, int I, float U, float V) TrefferBeide(Vector3 p, Vector3 r, float len, Func<int, bool> zaehlt)
        {
            var lo = p - (Vector3.One * len);
            var hi = p + (Vector3.One * len);
            var best = (T: float.PositiveInfinity, I: -1, U: 0f, V: 0f);
            var gesehen = new HashSet<int>();
            for (var x = Z(lo.X); x <= Z(hi.X); x++)
            {
                for (var y = Z(lo.Y); y <= Z(hi.Y); y++)
                {
                    for (var z = Z(lo.Z); z <= Z(hi.Z); z++)
                    {
                        if (!_g.TryGetValue((x, y, z), out var l)) { continue; }
                        foreach (var i in l)
                        {
                            if (!gesehen.Add(i) || !zaehlt(D[i].Teil)) { continue; }
                            var (a, b, c, _, _) = D[i];
                            foreach (var rr in (ReadOnlySpan<float>)[1f, -1f])
                            {
                                var (tt, u, v) = StrahlUv(p, r * rr, a, b, c);
                                if (tt > 0f && tt <= len && tt < MathF.Abs(best.T)) { best = (tt * rr, i, u, v); }
                            }
                        }
                    }
                }
            }
            return best;
        }

        /// <summary>Naechster Treffer p + t*r (0 &lt; t &lt;= len) auf einem Dreieck, dessen Teil <paramref name="zaehlt"/>; nur Dreiecke,
        /// deren Aussenseite zum Strahl <paramref name="vonAussen"/> (true: Strahl trifft die Aussenseite, false: die Innenseite); sonst +inf.</summary>
        public float Treffer(Vector3 p, Vector3 r, float len, Func<int, bool> zaehlt, bool vonAussen)
        {
            var e = p + (r * len);
            var lo = p.Min(e);
            var hi = p.Max(e);
            var best = float.PositiveInfinity;
            var gesehen = new HashSet<int>();
            for (var x = Z(lo.X); x <= Z(hi.X); x++)
            {
                for (var y = Z(lo.Y); y <= Z(hi.Y); y++)
                {
                    for (var z = Z(lo.Z); z <= Z(hi.Z); z++)
                    {
                        if (!_g.TryGetValue((x, y, z), out var l)) { continue; }
                        foreach (var i in l)
                        {
                            if (!gesehen.Add(i)) { continue; }
                            var (a, b, c, t, nn) = D[i];
                            if (!zaehlt(t) || (nn.Dot(r) < 0f) != vonAussen) { continue; }
                            var tt = Strahl(p, r, a, b, c);
                            if (tt > 0.0001f && tt <= len && tt < best) { best = tt; }
                        }
                    }
                }
            }
            return best;
        }
    }

    private static (float T, float U, float V) StrahlUv(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a;
        var e2 = c - a;
        var pv = d.Cross(e2);
        var det = e1.Dot(pv);
        if (MathF.Abs(det) < 1e-12f) { return (float.MaxValue, 0f, 0f); }
        var inv = 1f / det;
        var tv = o - a;
        var uu = tv.Dot(pv) * inv;
        if (uu < 0f || uu > 1f) { return (float.MaxValue, 0f, 0f); }
        var qv = tv.Cross(e1);
        var vv = d.Dot(qv) * inv;
        if (vv < 0f || uu + vv > 1f) { return (float.MaxValue, 0f, 0f); }
        return (e2.Dot(qv) * inv, uu, vv);
    }

    private static float Strahl(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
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
        return e2.Dot(qv) * inv;
    }

    /// <summary>Drehsinn der Dreiecke: +1, wenn (b-a)x(c-a) meist mit den Ecken-Normalen nach aussen zeigt, sonst -1.</summary>
    private static float Zeichen(Vector3[] p, Vector3[] n, int[] idx)
    {
        var w = 0;
        for (var j = 0; j + 2 < idx.Length; j += 3)
        {
            var f = (p[idx[j + 1]] - p[idx[j]]).Cross(p[idx[j + 2]] - p[idx[j]]);
            w += f.Dot(n[idx[j]] + n[idx[j + 1]] + n[idx[j + 2]]) >= 0f ? 1 : -1;
        }
        return w >= 0 ? 1f : -1f;
    }

    /// <summary>Versuch anwenden (nur mit Schalter). Teil-Index -1 = Haut.</summary>
    public static void Anwenden(List<MeshInstance3D> outfit, MeshInstance3D koerper, string variante, string kleidung, Action<string> melde, Func<Vector3, bool>? schrittFest = null,
        (Mesh Netz, float Bis)? unterteilHaut = null)
    {
        var teile = outfit.Select(m => TeilVon(m.Name.ToString())).ToArray();
        var schicht = teile.Select(t => Schicht(t, kleidung)).ToArray();
        // je Teil und Teilflaeche: Orte (Modell) und Normalen
        var orte = new List<Vector3[]>[outfit.Count];
        var normalen = new List<Vector3[]>[outfit.Count];
        for (var i = 0; i < outfit.Count; i++)
        {
            orte[i] = [];
            normalen[i] = [];
            var m = outfit[i];
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                orte[i].Add([.. ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Select(q => m.Transform * q)]);
                normalen[i].Add([.. ((Vector3[])ar[(int)Mesh.ArrayType.Normal]).Select(n => (m.Transform.Basis * n).Normalized())]);
            }
        }
        var haut = new List<(Vector3, Vector3, Vector3)>();
        var hautZeichen = 1f;
        for (var k = 0; k < koerper.Mesh.GetSurfaceCount(); k++)
        {
            var ar = koerper.Mesh.SurfaceGetArrays(k);
            var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
            var idx = (int[])ar[(int)Mesh.ArrayType.Index];
            if (k == 0) { hautZeichen = Zeichen(p, (Vector3[])ar[(int)Mesh.ArrayType.Normal], idx); }
            for (var j = 0; j + 2 < idx.Length; j += 3) { haut.Add((koerper.Transform * p[idx[j]], koerper.Transform * p[idx[j + 1]], koerper.Transform * p[idx[j + 2]])); }
        }
        // A 1.68.0 Teil 28 (Nico 11:43 MEZ, Wade unten "ausgebeult", Beine dicker als im Asset): die enger gemachte Hose des Hosenanzugs
        // (FigurHoseEnger, Grenze = sichtbare Haut wie im Entwurf C) liegt an der Wade innerhalb der GANZEN Haut; hier schob die ganze Haut
        // sie wieder bis 2,3 cm nach aussen, fleckig mit Auslauf (Beule). Unterhalb von Bis misst die Hose (Schicht 0) daher an der Haut,
        // die nach dem Haut-Schnitt stehen bleibt (Teil -2); darueber und fuer alle anderen Teile wie bisher die ganze Haut (Teil -1)
        var hautSchnitt = new List<(Vector3, Vector3, Vector3)>();
        if (unterteilHaut is { } uh)
        {
            for (var k = 0; k < uh.Netz.GetSurfaceCount(); k++)
            {
                var ar = uh.Netz.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var idx = (int[])ar[(int)Mesh.ArrayType.Index];
                for (var j = 0; j + 2 < idx.Length; j += 3) { hautSchnitt.Add((koerper.Transform * p[idx[j]], koerper.Transform * p[idx[j + 1]], koerper.Transform * p[idx[j + 2]])); }
            }
        }
        bool HautZaehlt(int t, int s, Vector3 q)
        {
            var schnitt = unterteilHaut is { } u && s == 0 && q.Y < u.Bis;
            return t == -1 ? !schnitt : t == -2 && schnitt;
        }
        var vorher = orte.Select(l => l.Select(a => (Vector3[])a.Clone()).ToList()).ToArray();
        var hoechst = new float[3];
        var anzahl = new int[3];
        for (var durchgang = 0; durchgang < 3; durchgang++)
        {
            // Hindernisse mit dem Stand dieses Durchgangs
            var g = new Gitter();
            foreach (var (a, b, c) in haut) { g.Add(a, b, c, -1, hautZeichen); }
            foreach (var (a, b, c) in hautSchnitt) { g.Add(a, b, c, -2, hautZeichen); }
            for (var i = 0; i < outfit.Count; i++)
            {
                var m = outfit[i];
                for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
                {
                    var idx = (int[])m.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Index];
                    var p = orte[i][k];
                    var zz = Zeichen(p, normalen[i][k], idx);
                    for (var j = 0; j + 2 < idx.Length; j += 3) { g.Add(p[idx[j]], p[idx[j + 1]], p[idx[j + 2]], i, zz, (k, idx[j], idx[j + 1], idx[j + 2])); }
                }
            }
            // gemittelte Normale je Lage und Schicht (Hauptteile)
            var nor = new Dictionary<(long, long, long), (Vector3 N, int Schicht)>();
            for (var i = 0; i < outfit.Count; i++)
            {
                if (schicht[i] < 0 || IstZubehoer(teile[i])) { continue; }
                for (var k = 0; k < orte[i].Count; k++)
                {
                    for (var v = 0; v < orte[i][k].Length; v++)
                    {
                        var l = Lage(orte[i][k][v]);
                        var alt = nor.TryGetValue(l, out var a0) ? a0 : (N: Vector3.Zero, Schicht: schicht[i]);
                        nor[l] = (alt.N + normalen[i][k][v], Math.Max(alt.Schicht, schicht[i]));
                    }
                }
            }
            // noetige Verschiebung je Lage (Hauptteile)
            var noetig = new Dictionary<(long, long, long), float>();
            var verdeckt = new HashSet<(long, long, long)>();
            var zubehoerEcken = new List<(Vector3 P, int S)>();
            for (var i = 0; i < outfit.Count; i++)
            {
                if (schicht[i] < 0 || !IstKragen(teile[i])) { continue; }
                foreach (var a in orte[i]) { foreach (var q in a) { zubehoerEcken.Add((q, schicht[i])); } }
            }
            var teilVon = new Dictionary<(long, long, long), int>();
            for (var i = 0; i < outfit.Count; i++)
            {
                if (schicht[i] < 0 || IstZubehoer(teile[i])) { continue; }
                var eigen = i;
                var s = schicht[i];
                var min = Abstand(variante, s);
                for (var k = 0; k < orte[i].Count; k++)
                {
                    foreach (var q in orte[i][k])
                    {
                        var l = Lage(q);
                        if (noetig.ContainsKey(l)) { continue; }
                        teilVon[l] = i;
                        // A 1.66.0 Teil 11: die gehobene Schritt-Mitte der Hose (FigurSchritt.Kern) bleibt, wo sie ist, und laeuft auch nicht aus;
                        // der Abstand zum Koerper-Schritt ist dort schon SchrittLuft (Fund Frau Jacke: sonst sank die Mitte um 5 cm)
                        if (s == 0 && schrittFest is not null && schrittFest(q)) { verdeckt.Add(l); noetig[l] = 0f; continue; }
                        var n = nor[l].N;
                        if (n.LengthSquared() < 1e-12f) { noetig[l] = 0f; continue; }
                        n = n.Normalized();
                        // P12-938 (Chat-Fund K1): eigenes Zubehoer (gleiche oder hoehere Schicht, etwa der Stehkragen, der innen um den Halsrand
                        // der Jacke greift) ist kein Hindernis unter dem Hauptteil; vorher schob es den Halsrand je Durchgang bis 8 mm (in drei
                        // Durchgaengen 15 mm) nach aussen, durch den Kragen hindurch, und Innenseite und Unterhemd blitzten durch
                        var innen = g.Treffer(q, -n, InnenSuche, t => t != eigen && (t < 0 ? HautZaehlt(t, s, q) : GegenprobeAlt || !IstZubehoer(teile[t]) || schicht[t] < s), true);
                        // Durchstich: Haut (nicht unter KnoechelHoehe, dort steckt die Hose absichtlich im Schuh) oder ein Teil einer tieferen Schicht;
                        // ein Oberteil unter dem Unterteil ist eingesteckt (Bluse im Rock, Hemd in der Hose) und bleibt so
                        var aussen = g.Treffer(q, n, AussenSuche, t => t < 0 ? HautZaehlt(t, s, q) && q.Y >= FigurBau.KnoechelHoehe : schicht[t] >= 0 && schicht[t] < s && !(s == 1 && schicht[t] == 0), false);
                        var w = 0f;
                        if (innen < min) { w = min - innen; }
                        if (aussen < AussenSuche) { w = Math.Max(w, aussen + min); }
                        // P12-938 (Chat-Fund K1): liegt ein eigener Kragen (gleiche oder hoehere Schicht) bis 2 cm vor dieser Stelle oder 15 mm daneben (Halsrand
                        // unter dem Stehkragen, Sakko unter dem Revers), bleibt sie, wie sie ist: verdeckt bringt der Abstand nichts, und der
                        // nach aussen und unten geschobene Halsausschnitt rutschte unter der Kragenkante hervor (Haut blitzte durch)
                        // Durchstich (Haut oder tiefere Schicht vor der Stelle, etwa die Krawatte durch das Sakko) wird immer behoben
                        if (!GegenprobeAlt && w > 0f && aussen >= AussenSuche)
                        {
                            bool ZubehoerVor(int t) => t >= 0 && t != eigen && IstKragen(teile[t]) && schicht[t] >= s;
                            if (MathF.Min(g.Treffer(q, n, AussenSuche, ZubehoerVor, false), g.Treffer(q, n, AussenSuche, ZubehoerVor, true)) <= AussenSuche
                                || zubehoerEcken.Any(z => z.S >= s && z.P.DistanceSquaredTo(q) <= ZubehoerNah * ZubehoerNah))
                            {
                                verdeckt.Add(l);
                                w = 0f;
                            }
                        }
                        noetig[l] = w;
                    }
                }
            }
            // Nachbarn je Lage (Kanten der Hauptteile) zum sanften Auslaufen
            var nachbarn = new Dictionary<(long, long, long), HashSet<(long, long, long)>>();
            for (var i = 0; i < outfit.Count; i++)
            {
                if (schicht[i] < 0 || IstZubehoer(teile[i])) { continue; }
                var m = outfit[i];
                for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
                {
                    var idx = (int[])m.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Index];
                    var p = orte[i][k];
                    for (var j = 0; j + 2 < idx.Length; j += 3)
                    {
                        for (var e = 0; e < 3; e++)
                        {
                            var a = Lage(p[idx[j + e]]);
                            var b = Lage(p[idx[j + ((e + 1) % 3)]]);
                            if (!nachbarn.TryGetValue(a, out var na)) { nachbarn[a] = na = []; }
                            if (!nachbarn.TryGetValue(b, out var nb)) { nachbarn[b] = nb = []; }
                            na.Add(b);
                            nb.Add(a);
                        }
                    }
                }
            }
            var wert = new Dictionary<(long, long, long), float>(noetig);
            for (var runde = 0; runde < 8; runde++)
            {
                var neu = new Dictionary<(long, long, long), float>(wert.Count);
                foreach (var (l, w) in wert)
                {
                    var nb = nachbarn.GetValueOrDefault(l);
                    var mittel = nb is null || nb.Count == 0 ? 0f : nb.Average(x => wert.GetValueOrDefault(x));
                    neu[l] = verdeckt.Contains(l) ? 0f : Math.Max(noetig[l], Math.Max(w * 0.5f, mittel * 0.9f));
                }
                wert = neu;
            }
            var schub = new Dictionary<(long, long, long), Vector3>();
            foreach (var (l, w) in wert)
            {
                if (w <= 1e-6f) { continue; }
                schub[l] = nor[l].N.Normalized() * w;
                var s = schicht[teilVon[l]];
                hoechst[s] = Math.Max(hoechst[s], w);
                if (durchgang == 0) { anzahl[s]++; }
            }
            if (schub.Count == 0) { break; }
            // Hauptteile verschieben; Zubehoer mit der naechsten verschobenen Ecke seiner Schicht
            for (var i = 0; i < outfit.Count; i++)
            {
                if (schicht[i] < 0) { continue; }
                for (var k = 0; k < orte[i].Count; k++)
                {
                    var p = orte[i][k];
                    for (var v = 0; v < p.Length; v++)
                    {
                        var l = Lage(p[v]);
                        if (!IstZubehoer(teile[i])) { if (schub.TryGetValue(l, out var sv)) { p[v] += sv; } continue; }
                        if (GegenprobeAlt)
                        {
                            // Gegenprobe: bis P12-938 gewichtetes Mittel aller Ecken der Hauptteile derselben Schicht bis 2,5 cm (1/Abstand,
                            // unverschobene Ecken zaehlen mit 0); weiter weg blieb das Zubehoer stehen, der Kragen klaffte (Chat-Fund K1)
                            var summe = Vector3.Zero;
                            var gewicht = 0f;
                            foreach (var (l2, s2) in wert)
                            {
                                if (schicht[teilVon[l2]] != schicht[i]) { continue; }
                                var d = (new Vector3(l2.Item1, l2.Item2, l2.Item3) * 1e-5f).DistanceTo(p[v]);
                                if (d > 0.025f) { continue; }
                                var gw = 1f / (d + 0.002f);
                                summe += schub.GetValueOrDefault(l2) * gw;
                                gewicht += gw;
                            }
                            if (gewicht > 0f) { p[v] += summe / gewicht; }
                            continue;
                        }
                        // P12-938: Zubehoer wird erst nach allen Durchgaengen nachgezogen (ZubehoerNachziehen)
                    }
                }
            }
        }
        // zurueck in die Netze (Ort im Netz = inverse Transform)
        for (var i = 0; i < outfit.Count; i++)
        {
            if (schicht[i] < 0) { continue; }
            var m = outfit[i];
            var inv = m.Transform.AffineInverse();
            var neu = new ArrayMesh();
            var bewegt = 0;
            for (var k = 0; k < m.Mesh.GetSurfaceCount(); k++)
            {
                var ar = m.Mesh.SurfaceGetArrays(k);
                var p = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                for (var v = 0; v < p.Length; v++)
                {
                    var z = inv * orte[i][k][v];
                    if (z.DistanceSquaredTo(p[v]) > 1e-12f) { bewegt++; }
                    p[v] = z;
                }
                ar[(int)Mesh.ArrayType.Vertex] = p;
                var st = ar[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil ? 4 : ((int[])ar[(int)Mesh.ArrayType.Bones]).Length / p.Length;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(m.Mesh, k, st));
                neu.SurfaceSetMaterial(k, m.GetActiveMaterial(k));
            }
            melde($"  mindestabstand {variante} {kleidung} {m.Name}: schicht {schicht[i]} ecken verschoben {bewegt}");
            if (bewegt > 0) { neu.ResourceName = m.Mesh.ResourceName; m.Mesh = neu; }
        }
        if (!GegenprobeAlt) { ZubehoerNachziehen(outfit, teile, schicht, vorher, orte, normalen); }
        ZubehoerPruefen(outfit, teile, schicht, vorher, orte, normalen, kleidung, variante, melde);
        melde(string.Create(CultureInfo.InvariantCulture, $"  mindestabstand {variante} {kleidung}: verschobene lagen (mit auslauf) unterteil {anzahl[0]} oberteil {anzahl[1]} jacke {anzahl[2]}, hoechstens {hoechst[0] * 1000f:0.0}/{hoechst[1] * 1000f:0.0}/{hoechst[2] * 1000f:0.0} mm"));
    }

    /// <summary>
    /// P12-938 (Chat-Fund K1, Kragen der Jacke klafft, Haut blitzt unter der Unterkante durch): jede Zubehoer-Ecke wird in der Quelle an
    /// ihren Hauptteil (gleiche Schicht) gebunden und bekommt nach allen Durchgaengen genau dessen Verschiebung: bei Kontakt (naechste
    /// Hauptteil-Ecke bis 5 mm) die dieser Ecke, sonst die der Stelle des Dreiecks unter bzw. ueber ihr (entlang ihrer Normale bis 3 cm,
    /// baryzentrisch), sonst das Mittel der 8 naechsten Hauptteil-Ecken (1/Abstand^4, Stehkragen ueber dem Halsrand).
    /// </summary>
    private static void ZubehoerNachziehen(List<MeshInstance3D> outfit, string[] teile, int[] schicht, List<Vector3[]>[] vorher, List<Vector3[]>[] nachher, List<Vector3[]>[] normalen)
    {
        for (var i = 0; i < outfit.Count; i++)
        {
            if (schicht[i] < 0 || !IstZubehoer(teile[i])) { continue; }
            var g = new Gitter();
            var hv = new List<(Vector3 V, Vector3 S)>();
            for (var h = 0; h < outfit.Count; h++)
            {
                if (h == i || schicht[h] != schicht[i] || IstZubehoer(teile[h])) { continue; }
                for (var k = 0; k < vorher[h].Count; k++)
                {
                    var idx = (int[])outfit[h].Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Index];
                    var p = vorher[h][k];
                    for (var j = 0; j + 2 < idx.Length; j += 3) { g.Add(p[idx[j]], p[idx[j + 1]], p[idx[j + 2]], h, 1f, (k, idx[j], idx[j + 1], idx[j + 2])); }
                    for (var v = 0; v < p.Length; v++) { hv.Add((p[v], nachher[h][k][v] - p[v])); }
                }
            }
            if (hv.Count == 0) { continue; }
            for (var k = 0; k < vorher[i].Count; k++)
            {
                for (var v = 0; v < vorher[i][k].Length; v++)
                {
                    var q = vorher[i][k][v];
                    var naechste = new (float D, int J)[ZubehoerNachbarn];
                    var n = 0;
                    for (var j = 0; j < hv.Count; j++)
                    {
                        var d = hv[j].V.DistanceSquaredTo(q);
                        if (n < naechste.Length) { naechste[n++] = (d, j); continue; }
                        var w = 0;
                        for (var x = 1; x < n; x++) { if (naechste[x].D > naechste[w].D) { w = x; } }
                        if (d < naechste[w].D) { naechste[w] = (d, j); }
                    }
                    var min = 0;
                    for (var x = 1; x < n; x++) { if (naechste[x].D < naechste[min].D) { min = x; } }
                    Vector3 s;
                    var hz = g.TrefferBeide(q, normalen[i][k][v], ZubehoerSuche, _ => true);
                    if (hz.I < 0 && naechste[min].D <= ZubehoerKontakt * ZubehoerKontakt) { s = hv[naechste[min].J].S; }
                    else if (hz.I >= 0)
                    {
                        var h = g.D[hz.I].Teil;
                        var (kk, ia, ib, ic) = g.Ecken[hz.I];
                        s = ((nachher[h][kk][ia] - vorher[h][kk][ia]) * (1f - hz.U - hz.V)) + ((nachher[h][kk][ib] - vorher[h][kk][ib]) * hz.U) + ((nachher[h][kk][ic] - vorher[h][kk][ic]) * hz.V);
                    }
                    else
                    {
                        var summe = Vector3.Zero;
                        var gewicht = 0f;
                        for (var x = 0; x < n; x++)
                        {
                            var gw = 1f / ((naechste[x].D * naechste[x].D) + 1e-14f);
                            summe += hv[naechste[x].J].S * gw;
                            gewicht += gw;
                        }
                        s = summe / gewicht;
                    }
                    nachher[i][k][v] = q + s;
                }
            }
        }
    }

    /// <summary>
    /// Pruefung "Zubehoer bleibt auf seinem Hauptteil" (P12-938): je Zubehoer-Ecke der Abstand entlang ihrer Normale zur Flaeche des
    /// Hauptteils (gleiche Schicht, bis 3 cm, vor oder hinter ihr) in der Quelle und nach dem Schritt (dieselbe Stelle des Dreiecks).
    /// Rot, wenn er sich um mehr als <see cref="ZubehoerGrenze"/> aendert: kleiner = der Hauptteil sticht durch das Zubehoer,
    /// groesser = das Zubehoer hebt sich ab (Kragen klafft). Zeile je Outfit im Bericht.
    /// </summary>
    private static void ZubehoerPruefen(List<MeshInstance3D> outfit, string[] teile, int[] schicht, List<Vector3[]>[] vorher, List<Vector3[]>[] nachher,
        List<Vector3[]>[] normalen, string kleidung, string variante, Action<string> melde)
    {
        var g = new Gitter();
        for (var h = 0; h < outfit.Count; h++)
        {
            if (schicht[h] < 0 || IstZubehoer(teile[h])) { continue; }
            for (var k = 0; k < vorher[h].Count; k++)
            {
                var idx = (int[])outfit[h].Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Index];
                var p = vorher[h][k];
                for (var j = 0; j + 2 < idx.Length; j += 3) { g.Add(p[idx[j]], p[idx[j + 1]], p[idx[j + 2]], h, 1f, (k, idx[j], idx[j + 1], idx[j + 2])); }
            }
        }
        var schlimmst = 0f;
        var wo = "";
        var gezaehlt = 0;
        // Kontakt: liegt eine Hauptteil-Ecke bis 5 mm an der Zubehoer-Ecke, muessen beide gleich verschoben sein (bis zur Grenze);
        // sonst klafft an der Kante ein Spalt (Chat-Fund K1: Haut unter der Unterkante des Stehkragens)
        var kontaktMax = 0f;
        var kontaktWo = "";
        var kontakte = 0;
        for (var i = 0; i < outfit.Count; i++)
        {
            if (schicht[i] < 0 || !IstZubehoer(teile[i])) { continue; }
            var hv = new List<(Vector3 V, Vector3 N)>();
            for (var h = 0; h < outfit.Count; h++)
            {
                if (h == i || schicht[h] != schicht[i] || IstZubehoer(teile[h])) { continue; }
                for (var k = 0; k < vorher[h].Count; k++) { for (var v = 0; v < vorher[h][k].Length; v++) { hv.Add((vorher[h][k][v], nachher[h][k][v])); } }
            }
            for (var k = 0; k < vorher[i].Count; k++)
            {
                for (var v = 0; v < vorher[i][k].Length; v++)
                {
                    var q0 = vorher[i][k][v];
                    var bd = float.MaxValue;
                    var best = -1;
                    for (var j = 0; j < hv.Count; j++)
                    {
                        var d = hv[j].V.DistanceSquaredTo(q0);
                        if (d < bd) { bd = d; best = j; }
                    }
                    if (best < 0 || bd > ZubehoerKontakt * ZubehoerKontakt) { continue; }
                    // Kante: nur Ecken ohne Hauptteil-Flaeche entlang ihrer Normale (die anderen misst die Flaechen-Regel unten)
                    if (g.TrefferBeide(q0, normalen[i][k][v], ZubehoerSuche, t => schicht[t] == schicht[i]).I >= 0) { continue; }
                    kontakte++;
                    var diff = ((nachher[i][k][v] - q0) - (hv[best].N - hv[best].V)).Length();
                    if (diff > kontaktMax)
                    {
                        kontaktMax = diff;
                        kontaktWo = string.Create(CultureInfo.InvariantCulture, $"{outfit[i].Name} ecke {v} bei {q0.X:0.000}/{q0.Y:0.000}/{q0.Z:0.000}");
                    }
                }
            }
        }
        for (var i = 0; i < outfit.Count; i++)
        {
            if (schicht[i] < 0 || !IstZubehoer(teile[i])) { continue; }
            for (var k = 0; k < vorher[i].Count; k++)
            {
                for (var v = 0; v < vorher[i][k].Length; v++)
                {
                    var q0 = vorher[i][k][v];
                    var nn = normalen[i][k][v];
                    var si = schicht[i];
                    var hz = g.TrefferBeide(q0, nn, ZubehoerSuche, t => schicht[t] == si);
                    if (hz.I < 0) { continue; }
                    var h = g.D[hz.I].Teil;
                    var (kk, ia, ib, ic) = g.Ecken[hz.I];
                    var w = 1f - hz.U - hz.V;
                    var h0 = (vorher[h][kk][ia] * w) + (vorher[h][kk][ib] * hz.U) + (vorher[h][kk][ic] * hz.V);
                    var h1 = (nachher[h][kk][ia] * w) + (nachher[h][kk][ib] * hz.U) + (nachher[h][kk][ic] * hz.V);
                    var a0 = (q0 - h0).Dot(nn);
                    var a1 = (nachher[i][k][v] - h1).Dot(nn);
                    // nur Zubehoer, das aussen auf dem Hauptteil liegt (sichtbar); was in der Quelle schon hinter ihm steckt, zaehlt nicht
                    if (a0 < 0f) { continue; }
                    gezaehlt++;
                    var d = MathF.Abs(a1 - a0);
                    if (d > schlimmst)
                    {
                        schlimmst = d;
                        wo = string.Create(CultureInfo.InvariantCulture, $"{outfit[i].Name} ecke {v} bei {q0.X:0.000}/{q0.Y:0.000}/{q0.Z:0.000} (abstand vorher {a0 * 1000f:0.0} mm, nachher {a1 * 1000f:0.0} mm)");
                    }
                }
            }
        }
        melde(string.Create(CultureInfo.InvariantCulture, $"  zubehoer {variante} {kleidung}{(GegenprobeAlt ? " (gegenprobe alt)" : "")}: ecken {gezaehlt} aenderung max {schlimmst * 1000f:0.00} mm {(schlimmst > ZubehoerGrenze ? "ROT bei " + wo : "ok")}; kontakt {kontakte} unterschied max {kontaktMax * 1000f:0.00} mm {(kontaktMax > ZubehoerGrenze ? "ROT bei " + kontaktWo : "ok")}"));
    }
}
