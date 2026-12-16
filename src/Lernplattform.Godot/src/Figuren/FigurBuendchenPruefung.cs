// A 1.65.0 (Weisung P12-946 Punkt 2, Fund a1 aus B2P-50a: spitze Stoffzacken am Buendchenrand nach "Buendchen enger"): Fehlerart
// "Zacke am Buendchen" ueber alle Kleidungen mit langen Aermeln, alle Bewegungen des Spiels (je Bewegung Anfang, Viertel, Mitte,
// Dreiviertel), beide Arme. Die Messung ist geometrisch und darum unabhaengig vom Blickwinkel.
//  - Zone: Rand-Ecken der Kleidung (Kanten nur an einem Dreieck, je Ecke genau zwei Randnachbarn) an Unterarm oder Hand, deren Ruhelage laengs der Unterarm-Achse
//    in den letzten ZoneHinten vor dem Buendchen oder bis ZoneVorn dahinter liegt (Buendchen wie FigurAermelZu.Buendchen).
//  - Zacke an einer Rand-Ecke: der Rand knickt dort spitzer als SpitzWinkel (Winkel zwischen den Kanten zu beiden Nachbarn) und die Ecke
//    liegt mehr als ZackeGrenze neben der Mitte ihrer Nachbarn. Ein runder Buendchenrand knickt je Ecke nur wenig (gemessen Versuch 1:
//    spitzester Winkel ueber 110 Grad); eine stehengebliebene Ecke zwischen gezogenen Nachbarn (Fund a1) bildet einen Stachel (bis 22 Grad).
//  - Gegenprobe je Koerper (erste Kleidung mit langen Aermeln, Ruhe): jede zweite Rand-Ecke der Zone GegenprobeZacke nach aussen: rot.
// Erweiterung P12-949 W4/W5 (Saum-Stufe am Pullover-Unterrand, Hosen-Spitze durch den Saum): dieselbe Messung am Saum, d. h. an allen
// Rand-Ecken der Kleidung an Rumpf oder Oberschenkel, deren Ruhelage hoechstens SaumZone ueber oder unter dem Becken liegt (Unterrand
// des Oberteils, Bund und Hose unter dem Saum, Rockbund), nur an Randschleifen, die mindestens SaumBogen um den Koerper laufen. Fehlerart "Zacke am Saum", eigene Zeilen (saum true); Gegenprobe je Koerper
// (erste Kleidung mit Saum-Zone, Ruhe): jede zweite Rand-Ecke 2 x GegenprobeZacke nach unten (Saegezahn): rot.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Figuren;

public static class FigurBuendchenPruefung
{
    /// <summary>Kleinster Abstand (m) der Zacken-Ecke zur Mitte ihrer Nachbarn, ab dem ein spitzer Knick zaehlt.</summary>
    public const float ZackeGrenze = 0.005f;

    /// <summary>Spitzer als dieser Winkel (Grad) zwischen den beiden Randkanten einer Ecke ist ein Stachel.</summary>
    public const float SpitzWinkel = 60f;

    /// <summary>Zacke der Gegenprobe (m).</summary>
    public const float GegenprobeZacke = 0.02f;

    /// <summary>Zone vor dem Buendchen (m), mehr als das gezogene Stueck samt Uebergang.</summary>
    public const float ZoneHinten = 0.07f;

    /// <summary>Zone hinter dem Buendchen (m).</summary>
    public const float ZoneVorn = 0.03f;

    /// <summary>Saum-Zone (m) ueber und unter dem Becken (Ruhelage).</summary>
    public const float SaumZone = 0.25f;

    /// <summary>Bogen (Grad) um die Koerperachse, den eine Randschleife in der Saum-Zone mindestens ueberspannt (Saum statt Tasche).</summary>
    public const float SaumBogen = 120f;

    /// <summary>Rand-Ecken der Zone eines Teils: je Ecke (Vertreter gleicher Lage) ihre beiden Nachbarn auf dem Rand und die Seite.</summary>
    private sealed record Rand(FigurHaut H, (int V, int A, int B)[] Ecken, string[] Seite);

    private static List<Rand> Raender(Skeleton3D sk, List<MeshInstance3D> kleidung, bool saum = false)
    {
        var teile = kleidung.Where(o => !FigurAermelZu.IstRing(o.Name)).ToList();
        var achse = FigurAermelZu.Buendchen(sk, teile);
        var r = new List<Rand>();
        if (achse.Count == 0 && !saum) { return r; }
        var becken = BeckenY(sk);
        var bk = sk.FindBone("pelvis");
        var beckenP = bk >= 0 ? sk.GetBoneGlobalRest(bk).Origin : Vector3.Zero;
        foreach (var o in teile)
        {
            foreach (var h in FigurNetz.HautVon(sk, o, null))
            {
                var ps = FigurNetz.Gehaeutet(sk, h, sk.GetBoneGlobalRest);
                // Randkanten (nur an einem Dreieck; Ecken gleicher Lage gelten als eine Ecke, wie FigurSaum)
                var (schleifen, w) = FigurSaum.Schleifen(h.V, h.Idx);
                // Saum: nur Randschleifen, die um den Koerper laufen (in der Zone mindestens SaumBogen Grad um die senkrechte Achse durch
                // das Becken); eine Tasche oder ein Aufnaeher (kurze Schleife) hat gewollte Ecken und zaehlt nicht
                var umKoerper = new HashSet<int>();
                if (saum)
                {
                    foreach (var sl in schleifen)
                    {
                        var bins = sl.Where(v => MathF.Abs(ps[v].Y - becken) <= SaumZone)
                            .Select(v => (int)MathF.Floor((Mathf.RadToDeg(MathF.Atan2(ps[v].X - beckenP.X, ps[v].Z - beckenP.Z)) + 180f) / 10f)).ToHashSet();
                        if (bins.Count * 10 >= SaumBogen) { umKoerper.UnionWith(sl); }
                    }
                }
                var kanten = new Dictionary<(int, int), int>();
                for (var i = 0; i + 2 < h.Idx.Length; i += 3)
                {
                    for (var q = 0; q < 3; q++)
                    {
                        var (a, b) = (w[h.Idx[i + q]], w[h.Idx[i + ((q + 1) % 3)]]);
                        if (a != b) { var key = a < b ? (a, b) : (b, a); kanten[key] = kanten.GetValueOrDefault(key) + 1; }
                    }
                }
                var nach = new Dictionary<int, List<int>>();
                foreach (var ((a, b), _) in kanten.Where(x => x.Value == 1))
                {
                    (nach.TryGetValue(a, out var la) ? la : nach[a] = []).Add(b);
                    (nach.TryGetValue(b, out var lb) ? lb : nach[b] = []).Add(a);
                }
                var ecken = new List<(int, int, int)>();
                var seiten = new List<string>();
                foreach (var (v, nb) in nach)
                {
                    if (nb.Count != 2) { continue; }
                    var bn = sk.GetBoneName(h.Knochen[h.Bo[(v * h.St) + FigurNetz.Staerkster(h, v)]]);
                    var se = bn.EndsWith("_l", StringComparison.Ordinal) ? "l" : "r";
                    if (saum)
                    {
                        if (FigurNetz.Gruppe(bn) is not ("rumpf" or "oberschenkel") || MathF.Abs(ps[v].Y - becken) > SaumZone || !umKoerper.Contains(v)) { continue; }
                        ecken.Add((v, nb[0], nb[1]));
                        seiten.Add(FigurNetz.Gruppe(bn) == "rumpf" ? "rumpf" : "bein " + se);
                        continue;
                    }
                    if (FigurNetz.Gruppe(bn) is not ("unterarm" or "hand") || !achse.TryGetValue(se, out var ax)) { continue; }
                    var tt = (ps[v] - ax.E).Dot(ax.D);
                    if (tt < ax.B - ZoneHinten || tt > ax.B + ZoneVorn) { continue; }
                    ecken.Add((v, nb[0], nb[1]));
                    seiten.Add(se);
                }
                if (ecken.Count > 0) { r.Add(new Rand(h, [.. ecken], [.. seiten])); }
            }
        }
        return r;
    }

    /// <summary>Hoehe des Beckens in Ruhe (Skelettraum).</summary>
    private static float BeckenY(Skeleton3D sk)
    {
        var b = sk.FindBone("pelvis");
        return b >= 0 ? sk.GetBoneGlobalRest(b).Origin.Y : 1f;
    }

    /// <summary>Groesste Zacke (m, Abstand zur Mitte der Nachbarn) an spitzen Rand-Ecken der Zone; 0 = kein Stachel.</summary>
    private static (float Zacke, string Seite) Messen(List<Rand> raender, List<Vector3[]> lagen, bool stufe = false)
    {
        var (z, s, _) = MessenWo(raender, lagen, stufe);
        return (z, s);
    }

    /// <summary>Wie Messen, dazu die Stelle (Rand, Ecke) der groessten Zacke.</summary>
    private static (float Zacke, string Seite, (int R, int E) Wo) MessenWo(List<Rand> raender, List<Vector3[]> lagen, bool stufe = false)
    {
        var stelle = (-1, -1);
        var cosGrenze = Mathf.Cos(Mathf.DegToRad(SpitzWinkel));
        var (groesst, wo) = (0f, "");
        for (var i = 0; i < raender.Count; i++)
        {
            var rd = raender[i];
            for (var j = 0; j < rd.Ecken.Length; j++)
            {
                var (v, ia, ib) = rd.Ecken[j];
                var p = lagen[i][v];
                var a = lagen[i][ia] - p;
                var b = lagen[i][ib] - p;
                if (a.Length() < 1e-5f || b.Length() < 1e-5f) { continue; }
                if (a.Normalized().Dot(b.Normalized()) <= cosGrenze) { continue; }
                var d = ((a + b) * 0.5f).Length();
                if (d > groesst) { (groesst, wo, stelle) = (d, rd.Seite[j], (i, j)); }
            }
            if (!stufe) { continue; }
            // Stufe (P12-949 W4): eine Randkante steiler als 45 Grad und hoeher als ZackeGrenze zwischen zwei flacheren Kanten
            // (ein senkrechter Rand wie die Vorderkante einer Jacke hat steile Nachbarn und zaehlt nicht)
            var nach = new Dictionary<int, (int A, int B)>();
            foreach (var (v, ia, ib) in rd.Ecken) { nach[v] = (ia, ib); }
            static bool Steil(Vector3 e, out float h) { h = MathF.Abs(e.Y); return h > new Vector2(e.X, e.Z).Length(); }
            for (var j = 0; j < rd.Ecken.Length; j++)
            {
                var (v, ia, ib) = rd.Ecken[j];
                if (!nach.TryGetValue(ib, out var nb)) { continue; }
                var p = lagen[i];
                if (!Steil(p[ib] - p[v], out var hoch) || hoch <= ZackeGrenze) { continue; }
                var weiter = nb.A == v ? nb.B : nb.A;
                if (Steil(p[ia] - p[v], out _) || Steil(p[weiter] - p[ib], out _)) { continue; }
                if (hoch > groesst) { (groesst, wo, stelle) = (hoch, rd.Seite[j] + " Stufe", (i, j)); }
            }
        }
        return (groesst, wo, stelle);
    }

    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        foreach (var k in new[] { "mann", "frau" })
        {
            foreach (var saum in new[] { false, true })
            {
                var name = saum ? "Saum" : "Buendchen";
                var gegen = -1f;
                foreach (var kl in FigurTabelle.KleidungenVon(k))
                {
                    var m = FigurModell.Bauen(k, kl, "kurz", false, false);
                    wurzel.AddChild(m.Wurzel);
                    try
                    {
                        var sk = m.Skelett;
                        var zonen = Raender(sk, m.Kleidung, saum);
                        if (zonen.Count == 0) { continue; }
                        if (gegen < 0f) { gegen = Gegenprobe(sk, m.Kleidung, zonen, saum); }
                        var (groesst, wo, bilder, rot) = (0f, "", 0, 0);
                        foreach (var bn in FigurTabelle.Bewegungen)
                        {
                            var a = ap.GetAnimation(bn);
                            foreach (var t in new[] { 0.0, a.Length / 4, a.Length / 2, a.Length * 3 / 4 })
                            {
                                FigurHaltung.Setzen(sk, a, t);
                                bilder++;
                                var lagen = zonen.Select(z => FigurNetz.Gehaeutet(sk, z.H)).ToList();
                                var (zk, seite, st) = MessenWo(zonen, lagen, saum);
                                if (zk > ZackeGrenze && System.Environment.GetEnvironmentVariable("B2BUENDCHENWO") == "an")
                                {
                                    var ruhe = FigurNetz.Gehaeutet(sk, zonen[st.R].H, sk.GetBoneGlobalRest);
                                    var (ev, ea, eb) = zonen[st.R].Ecken[st.E];
                                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG {name.ToLowerInvariant()} wo {k} {kl} {bn} {t:0.00}: ecke {ruhe[ev]} nachbarn {ruhe[ea]} {ruhe[eb]} zacke {zk * 1000:0.0} mm"));
                                }
                                if (zk > ZackeGrenze) { rot++; }
                                if (zk > groesst) { (groesst, wo) = (zk, string.Create(CultureInfo.InvariantCulture, $"{(saum ? "" : "Arm ")}{seite} {bn} {t:0.00} s")); }
                            }
                        }
                        if (rot > 0) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Zacke am {name} {k} {kl}: {rot} von {bilder} Bildern, groesste Zacke {groesst * 1000:0.0} mm ({wo}), Grenze spitzer als {SpitzWinkel:0} Grad und {ZackeGrenze * 1000:0.0} mm")); }
                        zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"kleidung\":\"{kl}\",{(saum ? "\"saum\":true," : "")}\"bilder\":{bilder},\"rot\":{rot},\"zacke_mm\":{groesst * 1000:0.0}}}"));
                        GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG {name.ToLowerInvariant()} {k} {kl}: rot {rot} von {bilder} bildern, groesste zacke {groesst * 1000:0.0} mm ({wo})"));
                    }
                    finally
                    {
                        wurzel.RemoveChild(m.Wurzel);
                        m.Wurzel.Free();
                    }
                }
                if (gegen >= 0f && gegen <= ZackeGrenze) { rotListe.Add($"Gegenprobe {name} {k}: gesetzte Zacken nicht gefunden (Pruefung blind)"); }
                zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",{(saum ? "\"saum\":true," : "")}\"gegenprobe\":true,\"zacke_mm\":{gegen * 1000:0.0}}}"));
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG {name.ToLowerInvariant()} gegenprobe {k}: zacke {gegen * 1000:0.0} mm"));
            }
        }
        return string.Join(",\n", zeilen);
    }

    /// <summary>Gegenprobe in Ruhe: jede zweite Rand-Ecke der Zone GegenprobeZacke nach aussen (Buendchen: von der Unterarm-Achse weg,
    /// Saum: 2 x GegenprobeZacke nach unten); die Messung muss sie finden.</summary>
    private static float Gegenprobe(Skeleton3D sk, List<MeshInstance3D> kleidung, List<Rand> zonen, bool saum)
    {
        var lagen = zonen.Select(z => FigurNetz.Gehaeutet(sk, z.H, sk.GetBoneGlobalRest)).ToList();
        var achse = FigurAermelZu.Buendchen(sk, kleidung);
        for (var i = 0; i < zonen.Count; i++)
        {
            for (var j = 0; j < zonen[i].Ecken.Length; j += 2)
            {
                var v = zonen[i].Ecken[j].V;
                var p = lagen[i][v];
                // Saum: Saegezahn nach unten (die Ecken eines Saums liegen weiter auseinander als am Buendchen, waagerecht nach aussen
                // gaebe keinen spitzen Knick)
                if (saum) { lagen[i][v] = p + (Vector3.Down * GegenprobeZacke * 2f); continue; }
                if (!achse.TryGetValue(zonen[i].Seite[j], out var ax)) { continue; }
                var c = ax.E + (ax.D * (p - ax.E).Dot(ax.D));
                if ((p - c).Length() > 1e-4f) { lagen[i][v] = p + ((p - c).Normalized() * GegenprobeZacke); }
            }
        }
        var zacke = Messen(zonen, lagen, saum).Zacke;
        if (!saum) { return zacke; }
        // Saum auch die Stufe: alle Ecken rechts der Beckenmitte 2 x GegenprobeZacke tiefer (zwei Stufen, wo der Saum die Mitte kreuzt)
        var b = sk.FindBone("pelvis");
        var mx = b >= 0 ? sk.GetBoneGlobalRest(b).Origin.X : 0f;
        var st = zonen.Select(z => FigurNetz.Gehaeutet(sk, z.H, sk.GetBoneGlobalRest)).ToList();
        for (var i = 0; i < zonen.Count; i++)
        {
            foreach (var (v, _, _) in zonen[i].Ecken)
            {
                if (st[i][v].X > mx) { st[i][v] += Vector3.Down * GegenprobeZacke * 2f; }
            }
        }
        GegenStufe = Messen(zonen, st, true).Zacke;
        return Math.Min(zacke, GegenStufe);
    }

    /// <summary>Ergebnis der letzten Stufen-Gegenprobe (m), fuer den Bericht.</summary>
    private static float GegenStufe;
}
