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
// A 1.66.0 (Weisung P12-983, Nico 17.12.2026 10:05 MEZ: Saum-Spitze a, "Spitze bleibt wie gebaut"): am Saum zaehlt je Rand-Ecke nur der
// Zuwachs ueber dieselbe Ecke in der Datei-Form (Quelle vor dem Anpasser, Ruhe; FigurBau schreibt sie nach saum_form.json, Schluessel
// Netz + kleinste UV der Lage). Ohne Eintrag zaehlt die Ecke voll (streng). Zweite Gegenprobe je Koerper: die groesste Spitze der
// Datei-Form GegenprobeSpitze weiter heraus (Ruhe): rot.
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
    private sealed record Rand(FigurHaut H, (int V, int A, int B)[] Ecken, string[] Seite, string[] Schluessel)
    {
        /// <summary>Wert derselben Ecke in der Datei-Form (m), je Ecke; 0 = keine Spitze in der Quelle.</summary>
        public float[] Basis { get; set; } = new float[Ecken.Length];

        /// <summary>P12-991: groesste Absenkung derselben Ecke in der Datei-Form ueber Ruhe und alle Bewegungen des Spiels (m), je Ecke;
        /// 0 = kein Eintrag (zaehlt voll).</summary>
        public float[] BasisAbsenk { get; set; } = new float[Ecken.Length];
    }

    /// <summary>Zweite Gegenprobe am Saum (P12-983): so weit (m) wird die groesste Spitze der Datei-Form verlaengert.</summary>
    public const float GegenprobeSpitze = 0.006f;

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
            var hl = FigurNetz.HautVon(sk, o, null);
            for (var si = 0; si < hl.Count; si++)
            {
                var h = hl[si];
                var uv = saum ? o.Mesh.SurfaceGetArrays(si)[(int)Mesh.ArrayType.TexUV].AsVector2Array() : [];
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
                var schluessel = new List<string>();
                // Schluessel einer Lage: Netz und kleinste UV aller Ecken dieser Lage (bleibt ueber den Anpasser gleich, die Lage nicht)
                var uvMin = new Dictionary<int, Vector2>();
                for (var i = 0; i < w.Length && uv.Length == w.Length; i++)
                {
                    if (!uvMin.TryGetValue(w[i], out var u0) || uv[i].X < u0.X || (uv[i].X == u0.X && uv[i].Y < u0.Y)) { uvMin[w[i]] = uv[i]; }
                }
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
                        var um = uvMin.GetValueOrDefault(v);
                        schluessel.Add(string.Create(CultureInfo.InvariantCulture, $"{o.Name}|{um.X:0.00000},{um.Y:0.00000}"));
                        continue;
                    }
                    if (FigurNetz.Gruppe(bn) is not ("unterarm" or "hand") || !achse.TryGetValue(se, out var ax)) { continue; }
                    var tt = (ps[v] - ax.E).Dot(ax.D);
                    if (tt < ax.B - ZoneHinten || tt > ax.B + ZoneVorn) { continue; }
                    ecken.Add((v, nb[0], nb[1]));
                    seiten.Add(se);
                    schluessel.Add("");
                }
                if (ecken.Count > 0) { r.Add(new Rand(h, [.. ecken], [.. seiten], [.. schluessel])); }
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

    /// <summary>Wie Messen, dazu die Stelle (Rand, Ecke) der groessten Zacke. Am Saum zaehlt je Ecke nur der Zuwachs ueber die Basis
    /// (Datei-Form, P12-983).</summary>
    private static (float Zacke, string Seite, (int R, int E) Wo) MessenWo(List<Rand> raender, List<Vector3[]> lagen, bool stufe = false, bool mitAbsenk = true)
    {
        var stelle = (-1, -1);
        var (groesst, wo) = (0f, "");
        for (var i = 0; i < raender.Count; i++)
        {
            // P12-991: Spitze/Stufe zaehlen ueber die Datei-Form in Ruhe (Basis), die Absenkung ueber die groesste Absenkung derselben Ecke
            // der Datei-Form in allen Bewegungen (BasisAbsenk): die natuerliche Biegung des Saums beim Hocken/Kriechen hat die Quelle auch
            var werte = Werte(raender[i], lagen[i], stufe, false);
            var hoehe = stufe && mitAbsenk && !StufeAlt && System.Environment.GetEnvironmentVariable("B2ABSENKAUS") != "an" ? AbsenkungVon(raender[i], lagen[i]) : null;
            for (var j = 0; j < werte.Length; j++)
            {
                var (d, istStufe, _) = werte[j];
                d -= raender[i].Basis[j];
                if (d > groesst) { (groesst, wo, stelle) = (d, raender[i].Seite[j] + (istStufe ? " Stufe" : ""), (i, j)); }
                if (hoehe is null) { continue; }
                var ds = hoehe[j] - raender[i].BasisAbsenk[j];
                if (ds > groesst) { (groesst, wo, stelle) = (ds, raender[i].Seite[j] + " Absenkung", (i, j)); }
            }
        }
        return (groesst, wo, stelle);
    }

    /// <summary>Wert je Rand-Ecke (m): Spitze (Knick spitzer als SpitzWinkel, Abstand zur Mitte der Nachbarn) und, mit stufe, die Stufe an
    /// der Kante zum zweiten Nachbarn; der groessere zaehlt.</summary>
    private static (float Wert, bool Stufe, bool Senke)[] Werte(Rand rd, Vector3[] p, bool stufe, bool absenk = true)
    {
        var cosGrenze = Mathf.Cos(Mathf.DegToRad(SpitzWinkel));
        var r = new (float, bool, bool)[rd.Ecken.Length];
        for (var j = 0; j < rd.Ecken.Length; j++)
        {
            var (v, ia, ib) = rd.Ecken[j];
            var a = p[ia] - p[v];
            var b = p[ib] - p[v];
            if (a.Length() < 1e-5f || b.Length() < 1e-5f) { continue; }
            if (a.Normalized().Dot(b.Normalized()) <= cosGrenze) { continue; }
            r[j] = (((a + b) * 0.5f).Length(), false, false);
        }
        if (!stufe) { return r; }
        // Stufe (P12-949 W4): eine Randkante steiler als 45 Grad und hoeher als ZackeGrenze zwischen zwei flacheren Kanten
        // (ein senkrechter Rand wie die Vorderkante einer Jacke hat steile Nachbarn und zaehlt nicht)
        var nach = new Dictionary<int, (int A, int B)>();
        foreach (var (v, ia, ib) in rd.Ecken) { nach[v] = (ia, ib); }
        static bool Steil(Vector3 e, out float h) { h = MathF.Abs(e.Y); return h > new Vector2(e.X, e.Z).Length(); }
        for (var j = 0; j < rd.Ecken.Length; j++)
        {
            var (v, ia, ib) = rd.Ecken[j];
            if (!nach.TryGetValue(ib, out var nb)) { continue; }
            if (!Steil(p[ib] - p[v], out var hoch) || hoch <= ZackeGrenze) { continue; }
            var weiter = nb.A == v ? nb.B : nb.A;
            if (Steil(p[ia] - p[v], out _) || Steil(p[weiter] - p[ib], out _)) { continue; }
            // A 1.66.0 Teil 14 (Nico 17.12.2026 18:52 MEZ, Weisung P12-991 Punkt 1): Knick-Regel. Eine Stufe zaehlt nur, wenn der Rand an
            // BEIDEN Enden der steilen Kante um mehr als KnickWinkel die Richtung wechselt. Eine gleichmaessige Schraeglage des Saums beim
            // Kriechen/Sitzen (Kanten um 45 Grad, mal knapp steiler, mal knapp flacher) war bisher eine "Stufe" (Bilder 1a-1c: nichts zu sehen).
            // Was die Knick-Regel nicht mehr faengt (Rampe), misst die Absenkung unten. Schalter B2STUFEALT=an = Stand zk.
            if (System.Environment.GetEnvironmentVariable("B2KNICKDIAG") == "an" && hoch > 0.01f) { GD.Print(string.Create(CultureInfo.InvariantCulture, $"KNICKDIAG hoch {hoch * 1000:0.0} knick {Knick(p[v] - p[ia], p[ib] - p[v]):0} {Knick(p[ib] - p[v], p[weiter] - p[ib]):0} p {p[v]}")); }
            if (!StufeAlt && (Knick(p[v] - p[ia], p[ib] - p[v]) <= KnickWinkel || Knick(p[ib] - p[v], p[weiter] - p[ib]) <= KnickWinkel)) { continue; }
            if (hoch > r[j].Item1) { r[j] = (hoch, true, false); }
        }
        if (StufeAlt || !absenk) { return r; }
        // Absenkung (P12-991 Punkt 1, Pflicht-Gegenprobe Rampe): Hoehe der Ecke gegen die Gerade durch die Randpunkte AbsenkFenster vor und
        // hinter ihr (laengs des Randes); eine gleichmaessige Schraeglage liegt auf der Geraden (0), eine Rampe oder ein Durchhaengen nicht
        var hoehe = Absenkung(rd, p, nach);
        for (var j = 0; j < rd.Ecken.Length; j++)
        {
            if (hoehe[j] > r[j].Item1) { r[j] = (hoehe[j], true, true); }
        }
        return r;
    }

    /// <summary>Knick-Regel (P12-991): so viel Grad muss der Rand an beiden Enden einer Stufe die Richtung wechseln.</summary>
    public const float KnickWinkel = 45f;

    /// <summary>Absenkung (P12-991): Fenster laengs des Randes (m) vor und hinter der Ecke.</summary>
    public static readonly float AbsenkFenster = float.TryParse(System.Environment.GetEnvironmentVariable("B2ABSENKFENSTER"), System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 0.04f;

    /// <summary>Nur Vergleich: B2STUFEALT=an = Stufe ohne Knick-Regel und ohne Absenkung (Stand zk).</summary>
    public static bool StufeAlt => System.Environment.GetEnvironmentVariable("B2STUFEALT") == "an";

    /// <summary>Richtungswechsel (Grad) zwischen zwei aufeinander folgenden Randkanten.</summary>
    private static float Knick(Vector3 e1, Vector3 e2)
    {
        if (e1.Length() < 1e-6f || e2.Length() < 1e-6f) { return 0f; }
        return Mathf.RadToDeg(MathF.Acos(Math.Clamp(e1.Normalized().Dot(e2.Normalized()), -1f, 1f)));
    }

    /// <summary>Absenkung je Rand-Ecke (m): senkrechter Abstand der Ecke von der Geraden durch die Randpunkte AbsenkFenster vor und hinter
    /// ihr; 0, wo der Rand der Zone vorher endet.</summary>
    private static float[] AbsenkungVon(Rand rd, Vector3[] p)
    {
        var nach = new Dictionary<int, (int A, int B)>();
        foreach (var (v, ia, ib) in rd.Ecken) { nach[v] = (ia, ib); }
        return Absenkung(rd, p, nach);
    }

    private static float[] Absenkung(Rand rd, Vector3[] p, Dictionary<int, (int A, int B)> nach)
    {
        var r = new float[rd.Ecken.Length];
        Vector3? Punkt(int start, int erster)
        {
            var (vor, jetzt, rest) = (start, erster, AbsenkFenster);
            while (true)
            {
                var kante = (p[jetzt] - p[vor]).Length();
                if (kante >= rest) { return p[vor] + ((p[jetzt] - p[vor]) * (rest / Math.Max(kante, 1e-6f))); }
                rest -= kante;
                if (!nach.TryGetValue(jetzt, out var nb)) { return null; }
                var weiter = nb.A == vor ? nb.B : nb.A;
                if (weiter == start) { return null; }
                (vor, jetzt) = (jetzt, weiter);
            }
        }
        for (var j = 0; j < rd.Ecken.Length; j++)
        {
            var (v, ia, ib) = rd.Ecken[j];
            if (Punkt(v, ia) is not { } pa || Punkt(v, ib) is not { } pb) { continue; }
            r[j] = MathF.Abs(p[v].Y - ((pa.Y + pb.Y) * 0.5f));
        }
        return r;
    }

    /// <summary>A 1.66.0 (P12-983): Werte der Saum-Ecken in der Datei-Form (Quelle vor dem Anpasser, Ruhe) fuer saum_form.json; nur Ecken
    /// mit Wert ueber 0,1 mm (Schluessel Netz + kleinste UV der Lage).</summary>
    public static SortedDictionary<string, float> FormWerte(Skeleton3D sk, List<MeshInstance3D> kleidung)
    {
        var r = new SortedDictionary<string, float>(StringComparer.Ordinal);
        foreach (var rd in Raender(sk, kleidung, true))
        {
            var werte = Werte(rd, FigurNetz.Gehaeutet(sk, rd.H, sk.GetBoneGlobalRest), true, false);
            for (var j = 0; j < werte.Length; j++)
            {
                if (werte[j].Wert <= 0.0001f) { continue; }
                // eine Stufe gehoert zur Kante: beide Enden bekommen den Wert (welches Ende die Pruefung nimmt, haengt von der
                // Reihenfolge der Nachbarn ab, die sich mit dem Anpasser aendern kann)
                var (_, _, ib) = rd.Ecken[j];
                var ende = werte[j].Stufe ? Array.FindIndex(rd.Ecken, e => e.Item1 == ib) : -1;
                foreach (var x in ende >= 0 ? new[] { j, ende } : [j])
                {
                    if (rd.Schluessel[x] != "") { r[rd.Schluessel[x]] = Math.Max(r.GetValueOrDefault(rd.Schluessel[x]), werte[j].Wert); }
                }
            }
        }
        return r;
    }

    /// <summary>P12-991: groesste Absenkung je Saum-Ecke der Datei-Form ueber Ruhe und alle Bewegungen des Spiels (je Anfang, Viertel,
    /// Mitte, Dreiviertel wie die Pruefung); Schluessel wie FormWerte mit Zusatz "|a", nur Werte ueber 0,1 mm.</summary>
    public static SortedDictionary<string, float> FormAbsenkung(Skeleton3D sk, List<MeshInstance3D> kleidung, AnimationPlayer ap)
    {
        var r = new SortedDictionary<string, float>(StringComparer.Ordinal);
        var zonen = Raender(sk, kleidung, true);
        void Nimm(Rand rd, Vector3[] p)
        {
            var h = AbsenkungVon(rd, p);
            for (var j = 0; j < h.Length; j++)
            {
                if (h[j] <= 0.0001f || rd.Schluessel[j] == "") { continue; }
                var key = rd.Schluessel[j] + "|a";
                r[key] = Math.Max(r.GetValueOrDefault(key), h[j]);
            }
        }
        foreach (var rd in zonen) { Nimm(rd, FigurNetz.Gehaeutet(sk, rd.H, sk.GetBoneGlobalRest)); }
        foreach (var bn in FigurTabelle.Bewegungen)
        {
            var a = ap.GetAnimation(bn);
            foreach (var t in new[] { 0.0, a.Length / 4, a.Length / 2, a.Length * 3 / 4 })
            {
                var nT = FigurHaltung.Setzen(sk, a, t);
                foreach (var rd in zonen) { Nimm(rd, FigurNetz.Gehaeutet(sk, rd.H)); }
                if (System.Environment.GetEnvironmentVariable("B2SAUMFORMDIAG") == "an") { GD.Print(string.Create(CultureInfo.InvariantCulture, $"SAUMFORMDIAG {bn} {t:0.00} spuren {nT} p0 {FigurNetz.Gehaeutet(sk, zonen[0].H)[zonen[0].Ecken[0].V]} max {AbsenkungVon(zonen[0], FigurNetz.Gehaeutet(sk, zonen[0].H)).Max() * 1000:0.0}")); }
            }
        }
        return r;
    }

    /// <summary>saum_form.json des Figurenordners: Koerper_Kleidung -> Schluessel -> Wert (m); fehlt sie, leer (jede Ecke zaehlt voll).</summary>
    private static Dictionary<string, Dictionary<string, float>> FormLesen()
    {
        var pfad = $"res://{FigurTabelle.Ordner}/saum_form.json";
        var r = new Dictionary<string, Dictionary<string, float>>(StringComparer.Ordinal);
        if (!Godot.FileAccess.FileExists(pfad)) { return r; }
        using var doc = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString(pfad));
        foreach (var kl in doc.RootElement.GetProperty("kleidung").EnumerateObject())
        {
            r[kl.Name] = kl.Value.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetSingle(), StringComparer.Ordinal);
        }
        return r;
    }

    public static string Bericht(Node wurzel, AnimationPlayer ap, List<string> rotListe)
    {
        var zeilen = new List<string>();
        var form = FormLesen();
        foreach (var k in new[] { "mann", "frau" })
        {
            var gegenSpitze = -1f;
            var gegenBewegung = -1f;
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
                        if (saum && form.TryGetValue($"{k}_{kl}", out var fw))
                        {
                            foreach (var z in zonen)
                            {
                                z.Basis = z.Schluessel.Select(x => fw.GetValueOrDefault(x)).ToArray();
                                z.BasisAbsenk = z.Schluessel.Select(x => x == "" ? 0f : fw.GetValueOrDefault(x + "|a")).ToArray();
                            }
                        }
                        if (saum && gegenSpitze < 0f && zonen.Any(z => z.Basis.Any(x => x > ZackeGrenze))) { gegenSpitze = GegenprobeSpitzeMessen(sk, zonen); }
                        if (gegen < 0f) { gegen = Gegenprobe(sk, m.Kleidung, zonen, saum); }
                        if (saum && gegenBewegung < 0f) { gegenBewegung = RampeBewegungMessen(sk, zonen, ap, k, kl); }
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
                                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG {name.ToLowerInvariant()} wo {k} {kl} {bn} {t:0.00}: ecke {ruhe[ev]} nachbarn {ruhe[ea]} {ruhe[eb]} zacke {zk * 1000:0.0} mm ({seite})"));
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
                if (saum && gegen >= 0f)
                {
                    // P12-991 (Nico): Pflicht-Gegenprobe Rampe, muss rot sein
                    if (GegenRampe <= ZackeGrenze) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Gegenprobe Saum-Rampe {k}: allmaehlich abgesackter Saum nicht gefunden ({GegenRampe * 1000:0.0} mm)")); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"saum\":true,\"gegenprobe_rampe\":true,\"zacke_mm\":{GegenRampe * 1000:0.0}}}"));
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG saum gegenprobe rampe {k}: {GegenRampe * 1000:0.0} mm"));
                }
                if (saum)
                {
                    // P12-998/1003 (Nico 17.12.2026 20:30 MEZ, Absenkung b): Pflicht-Gegenprobe "Absacken nur in Bewegung", muss rot sein
                    if (gegenBewegung <= ZackeGrenze) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Gegenprobe Saum-Absacken in Bewegung {k}: allmaehlich abgesackter Saum nur in einer Bewegung nicht gefunden ({Math.Max(0f, gegenBewegung) * 1000:0.0} mm)")); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"saum\":true,\"gegenprobe_bewegung\":true,\"zacke_mm\":{Math.Max(0f, gegenBewegung) * 1000:0.0}}}"));
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG saum gegenprobe bewegung {k}: {gegenBewegung * 1000:0.0} mm"));
                }
                if (saum)
                {
                    // P12-983: ohne Spitze in der Datei-Form keine zweite Gegenprobe moeglich (dann fehlt saum_form.json): rot
                    if (gegenSpitze <= ZackeGrenze) { rotListe.Add(string.Create(CultureInfo.InvariantCulture, $"Gegenprobe Saum-Spitze {k}: {(gegenSpitze < 0f ? "keine Spitze der Datei-Form (saum_form.json fehlt?)" : $"verlaengerte Spitze nicht gefunden ({gegenSpitze * 1000:0.0} mm)")}")); }
                    zeilen.Add(string.Create(CultureInfo.InvariantCulture, $" {{\"koerper\":\"{k}\",\"saum\":true,\"gegenprobe_spitze\":true,\"zacke_mm\":{Math.Max(0f, gegenSpitze) * 1000:0.0}}}"));
                    GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG saum gegenprobe spitze {k}: zuwachs {gegenSpitze * 1000:0.0} mm"));
                }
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
        GegenRampe = StufeAlt ? GegenprobeRampeZacke : RampeMessen(sk, zonen);
        return Math.Min(zacke, GegenStufe);
    }

    /// <summary>Pflicht-Gegenprobe Rampe (P12-991, Nico): so tief (m) sackt das Saumstueck ab.</summary>
    public const float GegenprobeRampeZacke = 0.02f;

    /// <summary>Ergebnis der letzten Rampen-Gegenprobe (m), fuer den Bericht.</summary>
    public static float GegenRampe;

    /// <summary>Gegenprobe Rampe (Ruhe): im laengsten Rand der Zone ab der vordersten Ecke sackt der Saum ueber 3 Kanten allmaehlich
    /// GegenprobeRampeZacke ab (je ein Drittel), bleibt 3 Ecken unten und steigt ueber 3 Kanten wieder an; die Messung muss rot sein.</summary>
    private static float RampeMessen(Skeleton3D sk, List<Rand> zonen)
    {
        var lagen = zonen.Select(z => FigurNetz.Gehaeutet(sk, z.H, sk.GetBoneGlobalRest)).ToList();
        var bi = Enumerable.Range(0, zonen.Count).MaxBy(i => zonen[i].Ecken.Length);
        var z = zonen[bi];
        var p = lagen[bi];
        var nach = z.Ecken.ToDictionary(e => e.V, e => (e.A, e.B));
        var start = z.Ecken.MaxBy(e => p[e.V].Z);
        var (vor, jetzt) = (start.A, start.V);
        float[] tief = [0f, 1f / 3f, 2f / 3f, 1f, 1f, 1f, 2f / 3f, 1f / 3f, 0f];
        foreach (var t in tief)
        {
            p[jetzt] += Vector3.Down * GegenprobeRampeZacke * t;
            if (!nach.TryGetValue(jetzt, out var nb)) { break; }
            (vor, jetzt) = (jetzt, nb.A == vor ? nb.B : nb.A);
        }
        return MessenWo([z], [p], true).Zacke;
    }

    /// <summary>Pflicht-Gegenprobe "Absacken nur in Bewegung" (Weisung P12-998 Punkt 2, fest seit P12-1003, Nico: Absenkung b). Dieselbe Rampe wie RampeMessen (GegenprobeRampeZacke ueber 3 Kanten ab,
    /// 3 Ecken unten, 3 Kanten an), aber NUR in einem Bild einer Bewegung (GroundSit_Enter, Bild 1,25 s bzw. das naechste Pruefbild);
    /// in Ruhe bleibt alles unveraendert. Gemessen wird wie die Pruefung in Bewegung bei Variante a (Spitze, Saegezahn, Knick-Stufe,
    /// ohne Absenkung, nur im Log) und wie die Pruefung (mit Absenkung, Variante b, Rueckgabe in m, muss ueber ZackeGrenze liegen).</summary>
    private static float RampeBewegungMessen(Skeleton3D sk, List<Rand> zonen, AnimationPlayer ap, string k, string kl)
    {
        var bn = System.Environment.GetEnvironmentVariable("B2RAMPEBEWEGUNGBN") ?? "GroundSit_Enter";
        var an = ap.GetAnimation(bn);
        var t = new[] { 0.0, an.Length / 4, an.Length / 2, an.Length * 3 / 4 }.MinBy(x => Math.Abs(x - 1.25));
        FigurHaltung.Setzen(sk, an, t);
        var lagen = zonen.Select(z => FigurNetz.Gehaeutet(sk, z.H)).ToList();
        var vorher = MessenWo(zonen, lagen, true, false).Zacke;
        var bi = Enumerable.Range(0, zonen.Count).MaxBy(i => zonen[i].Ecken.Length);
        var z = zonen[bi];
        var p = lagen[bi];
        var nach = z.Ecken.ToDictionary(e => e.V, e => (e.A, e.B));
        var start = z.Ecken.MaxBy(e => p[e.V].Z);
        var (vor, jetzt) = (start.A, start.V);
        float[] tief = [0f, 1f / 3f, 2f / 3f, 1f, 1f, 1f, 2f / 3f, 1f / 3f, 0f];
        foreach (var f in tief)
        {
            p[jetzt] += Vector3.Down * GegenprobeRampeZacke * f;
            if (!nach.TryGetValue(jetzt, out var nb)) { break; }
            (vor, jetzt) = (jetzt, nb.A == vor ? nb.B : nb.A);
        }
        var (a, wa, _) = MessenWo(zonen, lagen, true, false);
        var (b, wb, _) = MessenWo(zonen, lagen, true, true);
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGURPRUEFUNG saum gegenprobe rampe bewegung {k} {kl} {bn} {t:0.00} s: ohne rampe {vorher * 1000:0.0} mm, variante a (ohne absenkung) {a * 1000:0.0} mm ({wa}) {(a > ZackeGrenze ? "ROT" : "GRUEN")}, variante b (mit absenkung) {b * 1000:0.0} mm ({wb}) {(b > ZackeGrenze ? "ROT" : "GRUEN")}"));
        return b;
    }

    /// <summary>P12-983 zweite Gegenprobe (Ruhe): die Ecke mit der groessten Spitze der Datei-Form GegenprobeSpitze weiter von der Mitte
    /// ihrer Nachbarn weg; Rueckgabe der gemessene Zuwachs (m), muss ueber ZackeGrenze liegen.</summary>
    private static float GegenprobeSpitzeMessen(Skeleton3D sk, List<Rand> zonen)
    {
        // Ecke mit der groessten Datei-Form, die auch im fertigen Netz in Ruhe eine Spitze oder Stufe zeigt; sie wird auf genau
        // Datei-Form + GegenprobeSpitze gesetzt (Spitze: weiter weg von der Mitte der Nachbarn; Stufe: die Kante nach oben/unten
        // laenger, dazu wandert der Nachbar mit seinem naechsten Nachbarn, damit die flachen Nachbarkanten flach bleiben)
        var lagen = zonen.Select(z => FigurNetz.Gehaeutet(sk, z.H, sk.GetBoneGlobalRest)).ToList();
        var (bi, bj, bw, bs) = (-1, -1, 0f, false);
        for (var i = 0; i < zonen.Count; i++)
        {
            var werte = Werte(zonen[i], lagen[i], true, false);
            for (var j = 0; j < zonen[i].Basis.Length; j++)
            {
                if (werte[j].Wert > ZackeGrenze && zonen[i].Basis[j] > bw) { (bi, bj, bw, bs) = (i, j, zonen[i].Basis[j], werte[j].Stufe); }
            }
        }
        if (bi < 0) { return -1f; }
        var (v, a, b) = zonen[bi].Ecken[bj];
        var p = lagen[bi];
        var ziel = bw + GegenprobeSpitze;
        if (!bs)
        {
            var mitte = (p[a] + p[b]) * 0.5f;
            p[v] = mitte + ((p[v] - mitte).Normalized() * ziel);
        }
        else
        {
            var weiter = zonen[bi].Ecken.Where(e => e.Item1 == b).Select(e => e.Item2 == v ? e.Item3 : e.Item2).DefaultIfEmpty(-1).First();
            var dy = p[b].Y - p[v].Y;
            var schub = Vector3.Up * (MathF.Sign(dy) * (ziel - MathF.Abs(dy)));
            p[b] += schub;
            if (weiter >= 0) { p[weiter] += schub; }
        }
        var nur = new List<Rand> { zonen[bi] };
        return MessenWo(nur, [p], true).Zacke;
    }

    /// <summary>Ergebnis der letzten Stufen-Gegenprobe (m), fuer den Bericht.</summary>
    private static float GegenStufe;
}
