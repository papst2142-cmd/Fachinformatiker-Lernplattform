// A 1.65.0 (Weisung P12-946 Punkt 2, Fund a1 aus B2P-50a: spitze Stoffzacken am Buendchenrand nach "Buendchen enger"): Fehlerart
// "Zacke am Buendchen" ueber alle Kleidungen mit langen Aermeln, alle Bewegungen des Spiels (je Bewegung Anfang, Viertel, Mitte,
// Dreiviertel), beide Arme. Die Messung ist geometrisch und darum unabhaengig vom Blickwinkel: sie misst die Umrisslinie des Aermels.
//  - Zone: Kleidungs-Ecken an Unterarm oder Hand, deren Ruhelage laengs der Unterarm-Achse in den letzten ZoneHinten vor dem Buendchen
//    oder bis ZoneVorn dahinter liegt (Buendchen wie FigurAermelZu.Buendchen).
//  - Je Scheibe (Scheibe m laengs, nach der Ruhelage) und Richtung (Richtungen um die Achse der aktuellen Haltung) der aeusserste
//    Abstand zur Achse = Umriss. Zacke einer Richtung = Abstand ihres Umrisses zum Mittel der beiden Nachbar-Richtungen (nur wo beide da sind).
//  - Grenze ZackeGrenze. Ein runder oder ovaler Aermel biegt sich von Richtung zu Richtung nur wenig; eine stehengebliebene Ecke zwischen
//    gezogenen Nachbarn (Fund a1: bis 29 mm) steht weit heraus.
//  - Gegenprobe je Koerper (erste Kleidung mit langen Aermeln, Ruhe): jede zweite Ecke der Zone GegenprobeZacke nach aussen: muss rot sein.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurBuendchenPruefung
{
    /// <summary>Groesste erlaubte Zacke im Umriss des Aermels am Buendchen (m).</summary>
    public const float ZackeGrenze = 0.008f;

    /// <summary>Zacke der Gegenprobe (m).</summary>
    public const float GegenprobeZacke = 0.02f;

    /// <summary>Zone vor dem Buendchen (m), mehr als das gezogene Stueck samt Uebergang.</summary>
    public const float ZoneHinten = 0.07f;

    /// <summary>Zone hinter dem Buendchen (m).</summary>
    public const float ZoneVorn = 0.03f;

    /// <summary>Scheibe laengs (m).</summary>
    public const float Scheibe = 0.01f;

    /// <summary>Richtungen um die Achse.</summary>
    public const int Richtungen = 16;

    private sealed record Zone(string Seite, FigurHaut H, int[] Ecken, int[] Scheiben);

    /// <summary>Ecken der Zone je Teil und Seite (Ruhelage).</summary>
    private static List<Zone> Zonen(Skeleton3D sk, List<MeshInstance3D> kleidung)
    {
        var teile = kleidung.Where(o => !FigurAermelZu.IstRing(o.Name)).ToList();
        var achse = FigurAermelZu.Buendchen(sk, teile);
        var r = new List<Zone>();
        foreach (var o in teile)
        {
            foreach (var h in FigurNetz.HautVon(sk, o, null))
            {
                var ps = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
                foreach (var (seite, ax) in achse)
                {
                    var ecken = new List<int>();
                    var scheiben = new List<int>();
                    foreach (var v in h.Punkte)
                    {
                        var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                        if (FigurNetz.Gruppe(bn) is not ("unterarm" or "hand") || !bn.EndsWith("_" + seite, StringComparison.Ordinal)) { continue; }
                        var tt = (ps[v] - ax.E).Dot(ax.D);
                        if (tt < ax.B - ZoneHinten || tt > ax.B + ZoneVorn) { continue; }
                        ecken.Add(v);
                        scheiben.Add((int)Mathf.Floor((tt - ax.B) / Scheibe));
                    }
                    if (ecken.Count > 0) { r.Add(new Zone(seite, h, [.. ecken], [.. scheiben])); }
                }
            }
        }
        return r;
    }

    /// <summary>Groesste Zacke (m) im Umriss der Zone fuer die gegebenen Ecken-Lagen je Zone (Skelettraum, aktuelle Haltung).</summary>
    private static (float Zacke, string Seite) Messen(Skeleton3D sk, List<Zone> zonen, List<Vector3[]> lagen, Func<int, Transform3D> pose)
    {
        var umriss = new Dictionary<(string, int, int), float>();
        for (var i = 0; i < zonen.Count; i++)
        {
            var z = zonen[i];
            var e = pose(sk.FindBone($"lowerarm_{z.Seite}")).Origin;
            var d = (pose(sk.FindBone($"hand_{z.Seite}")).Origin - e).Normalized();
            var e1 = d.Cross(Math.Abs(d.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized();
            var e2 = d.Cross(e1).Normalized();
            for (var j = 0; j < z.Ecken.Length; j++)
            {
                var q = lagen[i][z.Ecken[j]] - e;
                var rad = q - (d * q.Dot(d));
                var w = Mathf.Atan2(rad.Dot(e2), rad.Dot(e1));
                var f = ((int)Mathf.Floor((w < 0f ? w + Mathf.Tau : w) / Mathf.Tau * Richtungen)) % Richtungen;
                var key = (z.Seite, z.Scheiben[j], f);
                umriss[key] = Math.Max(umriss.GetValueOrDefault(key), rad.Length());
            }
        }
        var (groesst, wo) = (0f, "");
        foreach (var ((s, sc, f), r) in umriss)
        {
            if (!umriss.TryGetValue((s, sc, (f + 1) % Richtungen), out var a) || !umriss.TryGetValue((s, sc, (f + Richtungen - 1) % Richtungen), out var b)) { continue; }
            var zk = Math.Abs(r - ((a + b) / 2f));
            if (zk > groesst) { (groesst, wo) = (zk, s); }
        }
        return (groesst, wo);
    }

    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var k in new[] { "mann", "frau" })
        {
            var gegen = -1f;
            foreach (var kl in FigurTabelle.KleidungenVon(k))
            {
                var m = FigurModell.Bauen(k, kl, "kurz", false, false);
                wurzel.AddChild(m.Wurzel);
                try
                {
                    var sk = m.Skelett;
                    var zonen = Zonen(sk, m.Kleidung);
                    if (zonen.Count == 0) { continue; }
                    if (gegen < 0f)
                    {
                        var lagen = zonen.Select(z => FigurNetz.Gehaeutet(sk, z.H, sk.GetBoneGlobalRest)).ToList();
                        var achse = FigurAermelZu.Buendchen(sk, m.Kleidung);
                        for (var i = 0; i < zonen.Count; i++)
                        {
                            var ax = achse[zonen[i].Seite];
                            for (var j = 0; j < zonen[i].Ecken.Length; j += 2)
                            {
                                var p = lagen[i][zonen[i].Ecken[j]];
                                var c = ax.E + (ax.D * (p - ax.E).Dot(ax.D));
                                if ((p - c).Length() > 1e-4f) { lagen[i][zonen[i].Ecken[j]] = p + ((p - c).Normalized() * GegenprobeZacke); }
                            }
                        }
                        gegen = Messen(sk, zonen, lagen, sk.GetBoneGlobalRest).Zacke;
                    }
                    var (groesst, wo, bilder, rot) = (0f, "", 0, 0);
                    foreach (var bn in FigurTabelle.Bewegungen)
                    {
                        var a = ap.GetAnimation(bn);
                        foreach (var t in new[] { 0.0, a.Length / 4, a.Length / 2, a.Length * 3 / 4 })
                        {
                            FigurHaltung.Setzen(sk, a, t);
                            bilder++;
                            var lagen = zonen.Select(z => FigurNetz.Gehaeutet(sk, z.H)).ToList();
                            var (zk, seite) = Messen(sk, zonen, lagen, sk.GetBoneGlobalPose);
                            if (zk > ZackeGrenze) { rot++; }
                            if (zk > groesst) { (groesst, wo) = (zk, string.Create(CultureInfo.InvariantCulture, $"Arm {seite} {bn} {t:0.00} s")); }
                        }
                    }
                    if (rot > 0) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Zacke am Buendchen {k} {kl}: {rot} von {bilder} Bildern, groesste Zacke {groesst * 1000:0.0} mm ({wo}), Grenze {ZackeGrenze * 1000:0.0} mm")); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",\"bilder\":{bilder},\"rot\":{rot},\"zacke_mm\":{groesst * 1000:0.0}}}"));
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG buendchen {k} {kl}: rot {rot} von {bilder} bildern, groesste zacke {groesst * 1000:0.0} mm ({wo})"));
                }
                finally
                {
                    wurzel.RemoveChild(m.Wurzel);
                    m.Wurzel.Free();
                }
            }
            if (gegen >= 0f && gegen <= ZackeGrenze) { rotListe.Add($"Gegenprobe Buendchen {k}: gesetzte Zacken nicht gefunden (Pruefung blind)"); }
            zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"gegenprobe\":true,\"zacke_mm\":{gegen * 1000:0.0}}}"));
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG buendchen gegenprobe {k}: zacke {gegen * 1000:0.0} mm"));
        }
        return string.Join(",\n", zeilen);
    }
}
