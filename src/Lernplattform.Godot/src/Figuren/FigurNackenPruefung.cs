// A 1.63.0 (Weisung P12-895/897/899 Punkt 2, Nico: Nacken am weissen Hemd hautfarben statt schwarzem Band): Blick von hinten auf
// den Nacken zwischen Kragen und Haaransatz, in allen Bewegungen des Spiels und allen Kleidungen ohne Kapuze (Frisur kurz: der
// Nacken liegt frei). Ein Raster von Strahlen (seitlich -3..3 cm, laengs vom Halsansatz bis 2 cm ueber den Kopfknochen) kommt von
// hinten; Godot zeichnet nur Vorderseiten, also zaehlt der erste Treffer auf eine Vorderseite. Liegt er vor der Halsachse (der Blick
// geht durch eine Luecke in den Kragen oder auf die Innenseite vorn) oder trifft der Strahl nichts, sieht man dort ein dunkles
// Band: rot. Gegenprobe: dieselbe Figur ohne die Haut am Hals (Luecke wie vor dem Fix) muss rot sein.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurNackenPruefung
{
    /// <summary>Raster: seitlich (m) und Schritt laengs (m).</summary>
    public const float Seitlich = 0.03f, SeitSchritt = 0.01f, Laengs = 0.006f;

    /// <summary>So weit vor der Halsachse (m) darf der erste Treffer liegen, ohne als Durchblick zu zaehlen.</summary>
    public const float VorAchse = 0.01f;

    public readonly record struct Ergebnis(int Bilder, int Rot, int Strahlen, int Dunkel);

    public static Ergebnis Pruefen(Node wurzel, string koerper, string kleidung, AnimationPlayer ap, bool ohneHalsHaut)
    {
        var m = FigurModell.Bauen(koerper, kleidung, "kurz", false, false);
        wurzel.AddChild(m.Wurzel);
        try
        {
            var sk = m.Skelett;
            var kopf = sk.FindBone("Head");
            var hals = Enumerable.Range(0, sk.GetBoneCount()).Where(b => sk.GetBoneName(b).ToString().StartsWith("neck", StringComparison.Ordinal))
                .OrderBy(b => b).First();
            bool AmHals(int b)
            {
                for (var x = b; x >= 0; x = sk.GetBoneParent(x)) { if (x == kopf) { return false; } if (x == hals) { return true; } }
                return false;
            }
            // nur Dreiecke nahe am Nacken (Ruhe, 18 cm um den Halsansatz), sonst waere die Pruefung zu langsam
            sk.ResetBonePoses();
            var mitte = sk.GetBoneGlobalPose(hals).Origin;
            var teile = new List<(FigurHaut H, int[] Dreiecke)>();
            foreach (var mi in m.Haut.Concat(m.Kleidung).Concat(m.Haar).Where(x => x.Visible))
            {
                var istHaut = m.Haut.Contains(mi);
                foreach (var h in FigurNetz.HautVon(sk, mi, null))
                {
                    var ruhe = FigurNetz.Gehaeutet(sk, h);
                    var d = new List<int>();
                    for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                    {
                        var ecken = new[] { h.Idx[i], h.Idx[i + 1], h.Idx[i + 2] };
                        if (!ecken.Any(e => ruhe[e].DistanceTo(mitte) < 0.18f)) { continue; }
                        if (ohneHalsHaut && istHaut && ecken.Any(e => AmHals(h.Knochen[h.Bo[(e * h.St) + FigurNetz.Staerkster(h, e)]]))) { continue; }
                        d.Add(i);
                    }
                    if (d.Count > 0) { teile.Add((h, d.ToArray())); }
                }
            }
            int bilder = 0, rot = 0, strahlen = 0, dunkel = 0;
            foreach (var n in FigurTabelle.Bewegungen)
            {
                var a = ap.GetAnimation(n);
                var zahl = Math.Max(1, (int)Math.Round(a.Length * FigurTabelle.FussBilderJeS));
                for (var bi = 0; bi <= zahl; bi++)
                {
                    FigurHaltung.Setzen(sk, a, Math.Min(a.Length, bi / (double)FigurTabelle.FussBilderJeS));
                    var welt = teile.Select(t => FigurNetz.Gehaeutet(sk, t.H)).ToArray();
                    var h0 = sk.GetBoneGlobalPose(hals).Origin;
                    var k0 = sk.GetBoneGlobalPose(kopf).Origin;
                    var oben = (k0 - h0).Normalized();
                    // hinten = gegen den Blick des Kopfes (Kopf-Vorn senkrecht zur Halsachse)
                    var vorn = sk.GetBoneGlobalPose(kopf).Basis * new Vector3(0, 0, 1);
                    vorn -= oben * vorn.Dot(oben);
                    if (vorn.LengthSquared() < 1e-6f) { vorn = new Vector3(0, 0, 1); }
                    vorn = vorn.Normalized();
                    var seite = oben.Cross(vorn).Normalized();
                    var laenge = h0.DistanceTo(k0) + 0.02f;
                    var rotBild = false;
                    // ab einer Zeile ueber dem Halsansatz (die Naht Kragen/Hemd selbst prueft "Durchblick"); ueber dem Kopfknochen zaehlt
                    // ein Strahl ohne jeden Treffer nicht (er geht bei geneigtem Kopf, Hocken, am Schaedel vorbei ins Freie, kein Band)
                    var halsLaenge = h0.DistanceTo(k0);
                    for (var u = Laengs; u <= laenge; u += Laengs)
                    {
                        for (var s = -Seitlich; s <= Seitlich + 1e-4f; s += SeitSchritt)
                        {
                            strahlen++;
                            var achse = h0 + (oben * u);
                            var start = achse + (seite * s) - (vorn * 0.3f);
                            var tBest = float.MaxValue;
                            for (var t = 0; t < teile.Count; t++)
                            {
                                var p = welt[t];
                                var idx = teile[t].H.Idx;
                                foreach (var i in teile[t].Dreiecke)
                                {
                                    var tt = VorderTreffer(start, vorn, p[idx[i]], p[idx[i + 1]], p[idx[i + 2]]);
                                    if (tt < tBest) { tBest = tt; }
                                }
                            }
                            // Treffer hinter der Achse (von hinten gesehen vor ihr) ist Nacken, Haar oder Kragen
                            var frei = tBest == float.MaxValue && u > halsLaenge;
                            if (!frei && (tBest == float.MaxValue || tBest > 0.3f + VorAchse)) { dunkel++; rotBild = true; }
                        }
                    }
                    bilder++;
                    if (rotBild) { rot++; }
                }
            }
            return new Ergebnis(bilder, rot, strahlen, dunkel);
        }
        finally
        {
            wurzel.RemoveChild(m.Wurzel);
            m.Wurzel.Free();
        }
    }

    /// <summary>Abstand bis zum Treffer auf eine Vorderseite (Normale gegen den Strahl), sonst MaxValue (Moeller-Trumbore).</summary>
    private static float VorderTreffer(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a;
        var e2 = c - a;
        // Godot: Vorderseite im Uhrzeigersinn; die Normale (e2 x e1) zeigt nach aussen, ein sichtbarer Treffer kommt ihr entgegen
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
        return t > 1e-4f ? t : float.MaxValue;
    }

    /// <summary>Teil des Berichts (pruefung.json) und rote Funde: je Koerper jede Kleidung ohne Kapuze, dazu die Gegenprobe.</summary>
    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            foreach (var kl in FigurTabelle.KleidungenVon(k).Where(x => !FigurTabelle.MitKapuze(x)))
            {
                var e = Pruefen(wurzel, k, kl, ap, false);
                // Pflicht (P12-899 Punkt 2: "am Hemd", alle Hemd-Kleidungen der Kleidungswelle); die alten Kleidungen stehen als Befund
                // im Bericht (Zahl in der Meldung), rot werden sie erst mit eigener Weisung
                var pflicht = FigurTabelle.IstKw(kl);
                if (e.Bilder == 0 || (pflicht && e.Rot > 0)) { rotListe.Add($"Nacken {k} {kl}: dunkles Band in {e.Rot} von {e.Bilder} Bildern ({e.Dunkel} von {e.Strahlen} Strahlen)"); }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"pflicht\":{(pflicht ? "true" : "false")},\"bilder\":{e.Bilder},\"rot\":{e.Rot},\"strahlen\":{e.Strahlen},\"dunkel\":{e.Dunkel}}}"));
                GD.Print($"FIGURPRUEFUNG nacken {k} {kl}: bilder {e.Bilder} rot {e.Rot} dunkel {e.Dunkel} von {e.Strahlen} strahlen");
            }
            var hemd = FigurTabelle.KleidungenVon(k).FirstOrDefault(FigurTabelle.IstKw) ?? "alltag";
            var g = Pruefen(wurzel, k, hemd, ap, true);
            if (g.Rot == 0) { rotListe.Add($"Gegenprobe Nacken {k} {hemd}: ohne Halshaut kein dunkles Band (Pruefung blind)"); }
            zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{hemd}\",\"gegenprobe_ohne_halshaut\":true,\"bilder\":{g.Bilder},\"rot\":{g.Rot},\"dunkel\":{g.Dunkel}}}"));
            GD.Print($"FIGURPRUEFUNG nacken gegenprobe {k} {hemd}: bilder {g.Bilder} rot {g.Rot} dunkel {g.Dunkel}");
        }
        return string.Join(",\n", zeilen);
    }
}
