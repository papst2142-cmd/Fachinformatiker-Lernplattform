// A 1.66.0 Teil 15 (Nico-Fund 17.12.2026 20:00 MEZ, Weisung P12-992 "jeder Fund -> Fehlerart + Gegenprobe"): Aermel Frau Hosenanzug
// "aufgeplustert" (steht weit vom Arm ab). Fehlerart "Aermel steht ab": je Kleidung, Koerper und Armstueck (Oberarm, Unterarm) der
// Median des Abstands Stoff - Haut in Ruhe (radial um die Knochenachse; Haut = groesster Radius der Arm-Haut aller Kleidungen
// des nackten Koerpers der Quelle in diesem Abschnitt der Achse, Datei arm_haut.json, geschrieben mit --figuren-saumform; beim Mann
// hat keine Kleidung freie Oberarme, darum nicht aus den gebauten Hauten). Rot ueber Grenze, rot ohne Datei. Gegenprobe je Koerper: die erste Kleidung
// mit Aermeln GegenprobeWeiter weiter (radial nach aussen): rot.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

internal static class FigurAermelWeitePruefung
{
    /// <summary>Hoechster Median Stoff - Haut (m) je Armstueck. Gemessen zk: alle Kleidungen 7-16 mm, Frau Hosenanzug 26-29 mm.</summary>
    public const float Grenze = 0.020f;

    /// <summary>Gegenprobe: so weit (m) steht der Aermel zusaetzlich ab.</summary>
    public const float GegenprobeWeiter = 0.015f;

    /// <summary>Abschnitte laengs der Achse (0 = Gelenk oben, 1 = Gelenk unten).</summary>
    private const int Stufen = 10;

    private static readonly (string Gruppe, string Von, string Bis)[] Stuecke = [("oberarm", "upperarm", "lowerarm"), ("unterarm", "lowerarm", "hand")];

    /// <summary>Je Ecke an Ober-/Unterarm: (Schluessel Armstueck_Seite_Stufe, radialer Abstand zur Achse).</summary>
    /// <summary>Datei im Figurenordner mit dem nackten Arm je Koerper.</summary>
    public const string Datei = "arm_haut.json";

    /// <summary>Nackter Arm eines Koerpers (groesster Radius je Armstueck, Seite und Stufe) als JSON-Objekt.</summary>
    public static string ArmJson(Skeleton3D sk, MeshInstance3D koerper)
    {
        var r = new SortedDictionary<string, float>(StringComparer.Ordinal);
        foreach (var (g, s, st, rad) in Radien(sk, [koerper]))
        {
            var key = $"{g}_{s}_{st}";
            r[key] = Math.Max(r.GetValueOrDefault(key), rad);
        }
        return "{" + string.Join(",", r.Select(x => string.Create(CultureInfo.InvariantCulture, $"\"{x.Key}\":{x.Value:0.000000}"))) + "}";
    }

    private static Dictionary<(string, string, int), float>? ArmLesen(string k)
    {
        var pfad = $"res://{FigurTabelle.Ordner}/{Datei}";
        if (!Godot.FileAccess.FileExists(pfad)) { return null; }
        using var doc = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString(pfad));
        if (!doc.RootElement.TryGetProperty(k, out var e)) { return null; }
        var r = new Dictionary<(string, string, int), float>();
        foreach (var x in e.EnumerateObject())
        {
            var t = x.Name.Split('_');
            r[(t[0], t[1], int.Parse(t[2], CultureInfo.InvariantCulture))] = x.Value.GetSingle();
        }
        return r;
    }

    private static IEnumerable<(string Stueck, string Seite, int Stufe, float R)> Radien(Skeleton3D sk, IEnumerable<MeshInstance3D> netze)
    {
        foreach (var mi in netze)
        {
            foreach (var h in FigurNetz.HautVon(sk, mi, null))
            {
                var p = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
                foreach (var v in h.Punkte)
                {
                    var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]).ToString();
                    // Gruppe wie FigurAermel (Vorsilbe, auch Dreh-Knochen wie upperarm_twist_01_l), Seite aus der Endung
                    var gr = FigurNetz.Gruppe(bn);
                    foreach (var (g, von, bis) in Stuecke)
                    {
                        foreach (var s in new[] { "l", "r" })
                        {
                            if (gr != g || !bn.EndsWith("_" + s, StringComparison.Ordinal)) { continue; }
                            var a = sk.GetBoneGlobalRest(sk.FindBone($"{von}_{s}")).Origin;
                            var b = sk.GetBoneGlobalRest(sk.FindBone($"{bis}_{s}")).Origin;
                            var d = b - a;
                            var t = Mathf.Clamp((p[v] - a).Dot(d) / d.LengthSquared(), 0f, 1f);
                            yield return (g, s, (int)MathF.Round(t * (Stufen - 1)), FigurAermel.Radial(p[v], a, d.Normalized()));
                        }
                    }
                }
            }
        }
    }

    /// <summary>Median Stoff - Haut (m) je Armstueck (oberarm/unterarm, beide Seiten zusammen); leer = keine Aermel.</summary>
    private static Dictionary<string, float> Messen(Skeleton3D sk, IEnumerable<MeshInstance3D> stoff, Dictionary<(string, string, int), float> haut, float weiter)
    {
        var abst = new Dictionary<string, List<float>>(StringComparer.Ordinal);
        foreach (var (g, s, st, r) in Radien(sk, stoff))
        {
            if (!haut.TryGetValue((g, s, st), out var hr)) { continue; }
            if (!abst.TryGetValue(g, out var l)) { abst[g] = l = []; }
            l.Add(r + weiter - hr);
        }
        return abst.Where(x => x.Value.Count >= 20).ToDictionary(x => x.Key, x => { var l = x.Value.Order().ToList(); return l[l.Count / 2]; }, StringComparer.Ordinal);
    }

    public static string Bericht(Node wurzel, List<string> rot)
    {
        var zeilen = new List<string>();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            // nackter Arm des Koerpers (Quelle, arm_haut.json)
            if (ArmLesen(k) is not { } haut)
            {
                rot.Add($"Aermel steht ab {k}: {Datei} fehlt oder ohne Koerper (mit --figuren-saumform schreiben)");
                continue;
            }
            var gegen = -1f;
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                var m = FigurModell.Bauen(k, kl, "kurz", false, false);
                wurzel.AddChild(m.Wurzel);
                try
                {
                    var med = Messen(m.Skelett, m.Kleidung, haut, 0f);
                    if (med.Count == 0) { continue; }
                    if (gegen < 0f) { gegen = Messen(m.Skelett, m.Kleidung, haut, GegenprobeWeiter).Values.Max(); }
                    foreach (var (g, w) in med.OrderBy(x => x.Key, StringComparer.Ordinal))
                    {
                        if (w > Grenze) { rot.Add(string.Create(CultureInfo.InvariantCulture, $"Aermel steht ab {k} {kl} {g}: Median Stoff - Haut {w * 1000:0.0} mm, Grenze {Grenze * 1000:0.0} mm (Ruhe)")); }
                        zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"stueck\":\"{g}\",\"median_mm\":{w * 1000:0.0}}}"));
                        GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG aermel_weite {k} {kl} {g}: median {w * 1000:0.0} mm{(w > Grenze ? " ROT" : "")}"));
                    }
                }
                finally
                {
                    wurzel.RemoveChild(m.Wurzel);
                    m.Wurzel.Free();
                }
            }
            if (gegen <= Grenze) { rot.Add(string.Create(CultureInfo.InvariantCulture, $"Gegenprobe Aermel steht ab {k}: {GegenprobeWeiter * 1000:0} mm weiterer Aermel nicht gefunden ({Math.Max(0f, gegen) * 1000:0.0} mm)")); }
            zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"gegenprobe\":true,\"median_mm\":{Math.Max(0f, gegen) * 1000:0.0}}}"));
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG aermel_weite gegenprobe {k}: {gegen * 1000:0.0} mm"));
        }
        return string.Join(",\n", zeilen);
    }

    /// <summary>Ziel des Medians Stoff - Haut (m) beim Einziehen (wie Jacke/Bluse der Kleidungswelle, 12-14 mm).</summary>
    public const float Ziel = 0.013f;

    /// <summary>Am Oberarm laeuft das Einziehen von der Schulter (0) bis zu diesem Teil der Achse an (Schulternaht bleibt).</summary>
    public const float SchulterAnlauf = 0.25f;

    /// <summary>Schalter B2AERMELWEITE=aus = Stand zk (kein Einziehen).</summary>
    public static bool EngerAn => System.Environment.GetEnvironmentVariable("B2AERMELWEITE") != "aus";

    /// <summary>
    /// A 1.66.0 Teil 15 (Nico-Fund "Aermel Frau Hosenanzug aufgeplustert", Wurzel: der Aermel der Quelle steht schon 26-29 mm ab, alle
    /// anderen 7-16 mm): steht ein Aermel ab (Median Stoff - Haut ueber Grenze), werden alle Aermel-Ecken des Outfits radial zur
    /// Knochenachse gezogen, der Abstand zur Haut je Ecke mal Ziel / Median (gleicher Faktor fuer alle Schichten und beide Armstuecke,
    /// Reihenfolge der Schichten und Form der Falten bleiben, nur kleiner). Am Oberarm ab der Schulter ueber SchulterAnlauf anlaufend.
    /// Laeuft nur beim Bau, vor dem Anpasser.
    /// </summary>
    public static void Enger(Skeleton3D sk, List<MeshInstance3D> outfit, MeshInstance3D koerper, string kleidung, Action<string> melde)
    {
        if (!EngerAn) { return; }
        var haut = new Dictionary<(string, string, int), float>();
        foreach (var (g, s, st, r) in Radien(sk, [koerper])) { haut[(g, s, st)] = Math.Max(haut.GetValueOrDefault((g, s, st)), r); }
        var teile = outfit.Where(o => !FigurAermelZu.IstRing(o.Name)).ToList();
        var med = Messen(sk, teile, haut, 0f);
        if (med.Count == 0) { return; }
        var alle = new List<float>();
        foreach (var (g, s, st, r) in Radien(sk, teile)) { if (haut.TryGetValue((g, s, st), out var hr)) { alle.Add(r - hr); } }
        alle.Sort();
        var m = alle[alle.Count / 2];
        if (med.Values.Max() <= Grenze || m <= Ziel) { return; }
        var f = Ziel / m;
        var (ecken, maxMm) = (0, 0f);
        foreach (var o in teile)
        {
            var hs = FigurNetz.HautVon(sk, o, null);
            var neu = new ArrayMesh();
            var geaendert = false;
            for (var k = 0; k < hs.Count; k++)
            {
                var h = hs[k];
                var ar = o.Mesh.SurfaceGetArrays(k);
                var vv = (Vector3[])ar[(int)Mesh.ArrayType.Vertex];
                var p = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
                var t = new Transform3D[h.Knochen.Length];
                for (var j = 0; j < t.Length; j++) { t[j] = sk.GetBoneGlobalRest(h.Knochen[j]) * h.Bind[j]; }
                foreach (var v in h.Punkte)
                {
                    var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]).ToString();
                    var gr = FigurNetz.Gruppe(bn);
                    // Buendchen-Ecken an der Hand gehoeren zum Unterarm (sonst reisst der Aermel am Handgelenk auf)
                    var g = gr == "hand" ? "unterarm" : gr;
                    if (g is not ("oberarm" or "unterarm")) { continue; }
                    var se = bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : bn.EndsWith("_r", StringComparison.Ordinal) ? "r" : null;
                    if (se is null) { continue; }
                    var (von, bis) = g == "oberarm" ? ("upperarm", "lowerarm") : ("lowerarm", "hand");
                    var a = sk.GetBoneGlobalRest(sk.FindBone($"{von}_{se}")).Origin;
                    var b = sk.GetBoneGlobalRest(sk.FindBone($"{bis}_{se}")).Origin;
                    var d = b - a;
                    var tt = Mathf.Clamp((p[v] - a).Dot(d) / d.LengthSquared(), 0f, 1f);
                    if (!haut.TryGetValue((g, se, (int)MathF.Round(tt * (Stufen - 1))), out var hr)) { continue; }
                    var c = a + (d * ((p[v] - a).Dot(d) / d.LengthSquared()));
                    var rad = p[v] - c;
                    var r = rad.Length();
                    if (r <= hr || r < 1e-4f) { continue; }
                    var anteil = g == "oberarm" ? Mathf.Clamp(tt / SchulterAnlauf, 0f, 1f) : 1f;
                    var neuR = hr + ((r - hr) * Mathf.Lerp(1f, f, anteil));
                    var weg = -rad / r * (r - neuR);
                    vv[v] += FigurNetz.Blend(t, h, v).Basis.Inverse() * weg;
                    ecken++;
                    maxMm = Math.Max(maxMm, weg.Length() * 1000f);
                    geaendert = true;
                }
                ar[(int)Mesh.ArrayType.Vertex] = vv;
                neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ar, null, null, FigurNetz.Format(o.Mesh, k, h.St));
                neu.SurfaceSetMaterial(k, o.GetActiveMaterial(k));
            }
            if (geaendert) { neu.ResourceName = o.Mesh.ResourceName; o.Mesh = neu; }
        }
        melde(string.Create(CultureInfo.InvariantCulture, $"  aermel weite {kleidung}: median {m * 1000:0.0} mm -> faktor {f:0.00}, ecken {ecken}, hoechstens {maxMm:0.0} mm"));
    }
}
