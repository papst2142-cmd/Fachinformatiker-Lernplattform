using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>Teil der <see cref="Baupruefung"/> (A 1.52.0): Rahmen um Scheiben, Kaesten vor Scheiben, Sockelstufen.</summary>
public static partial class Baupruefung
{
    /// <summary>
    /// q (Weisung P12-682, Entscheid F-G1 b, Gewerbehof Hintertuer): schmale Leiste des Modells (Wandtextur, hoechstens
    /// <see cref="TuerLeisteBreit"/> breit und <see cref="RahmenBis"/> gross) seitlich direkt an einer Tuerscheibe (Scheibe bis zum Boden,
    /// gleiche Richtung, bis 5 cm davor oder dahinter), deren Modellfarbe anders ist als die Wand, in der sie sitzt, und die darum ein
    /// anderes Aussehen als diese Wand bekaeme (Gewerbehof: dunkler Ziegel der Obergeschoss-Wand neben der roten Wand). Sie liest sich als
    /// Tuerrahmen und bleibt glatt in ihrer Modellfarbe (wie heute). Ergebnis: die Leisten, die noch Textur tragen.
    /// </summary>
    public static List<List<Teil>> RahmenUmScheiben(Netz netz, List<Teil> teile)
    {
        var liste = new List<List<Teil>>();
        var e = netz.Ecken;
        var ix = netz.Indizes;
        Vector3 P(int d, int j) { var o = (int)ix[(d * 3) + j] * Netz.Zahlen; return new(e[o], e[o + 1], e[o + 2]); }
        var scheiben = teile.Where(t => (t.Schicht == Texturen.Glas || (t.Schicht < 0 && StadtTueren.IstGlas(t.Farbe))) && MathF.Abs(t.N.Y) < 0.3f).ToList();
        if (scheiben.Count == 0)
        {
            return liste;
        }
        foreach (var g in teile.Where(t => IstWand(t.Schicht) && MathF.Abs(t.N.Y) < 0.3f).GroupBy(t => t.Gruppe))
        {
            var rahmen = g.ToList();
            if (rahmen.Sum(t => t.Flaeche) > RahmenBis * 2f)
            {
                continue;
            }
            var n = rahmen[0].N;
            var p0 = P(rahmen[0].D, 0);
            var u = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, n));
            var pts = rahmen.SelectMany(t => Enumerable.Range(0, 3).Select(j => P(t.D, j))).ToList();
            var (u1, u2, y1, y2) = (pts.Min(p => Vector3.Dot(p - p0, u)), pts.Max(p => Vector3.Dot(p - p0, u)), pts.Min(p => p.Y), pts.Max(p => p.Y));
            // P12-684 (Kachel-Bau): zu breite Leisten vor der teuren Suche nach der Tuerscheibe auslassen (dieselbe Bedingung wie unten;
            // alter Weg hinter SucheAltFuerTests)
            if (!SucheAltFuerTests && u2 - u1 > TuerLeisteBreit)
            {
                continue;
            }
            // Tuerscheibe (unten am Boden) gleicher Richtung, bis 5 cm vor oder hinter der Leiste, die seitlich an die Leiste stoesst
            var neben = scheiben.Where(s => Vector3.Dot(s.N, n) > 0.999f && MathF.Abs(Vector3.Dot(s.Mitte - p0, n)) <= 0.05f).GroupBy(s => s.Gruppe)
                .Select(sg => sg.SelectMany(t => Enumerable.Range(0, 3).Select(j => P(t.D, j))).ToList())
                .Where(qp => qp.Min(p => p.Y) <= TuerScheibeUnten
                    && (MathF.Abs(qp.Min(p => Vector3.Dot(p - p0, u)) - u2) <= 0.01f || MathF.Abs(qp.Max(p => Vector3.Dot(p - p0, u)) - u1) <= 0.01f)
                    && MathF.Min(y2, qp.Max(p => p.Y)) - MathF.Max(y1, qp.Min(p => p.Y)) >= 0.5f * (qp.Max(p => p.Y) - qp.Min(p => p.Y)))
                .Any();
            if (!neben || u2 - u1 > TuerLeisteBreit)
            {
                continue;
            }
            // nur wenn der Rahmen eine andere Textur traegt als die Wand, in der er sitzt (Gewerbehof: dunkler Ziegel der Obergeschoss-
            // Wand in der roten Wand); Rahmen in der Textur ihrer Wand bleiben wie im Entwurf
            var urR0 = Texturen.Lesen(rahmen[0].Ur).Farbe;
            var wand = teile.Where(t => t.Gruppe != rahmen[0].Gruppe && IstWand(t.Schicht) && Vector3.Dot(t.N, n) > 0.999f
                    && Vector3.Distance(Texturen.Lesen(t.Ur).Farbe, urR0) > UrGleich * 2f
                    && MathF.Abs(Vector3.Dot(t.Mitte - p0, n)) <= 0.05f && Vector3.Dot(t.Mitte - p0, u) is var tu && tu >= u1 - 0.3f && tu <= u2 + 0.3f
                    && t.Mitte.Y >= y1 - 0.3f && t.Mitte.Y <= y2 + 0.3f)
                .GroupBy(t => t.Gruppe).MaxBy(x => x.Sum(t => t.Flaeche));
            if (wand is not null && rahmen.Any(t => t.Schicht >= 0)
                && (wand.First().Schicht != rahmen[0].Schicht || Vector3.Distance(wand.First().Farbe, rahmen[0].Farbe) > AussehenAnders))
            {
                liste.Add(rahmen);
            }
        }
        return liste;
    }

    /// <summary>o (P12-682 F01): so weit vor der Scheibe darf ein Kasten hoechstens stehen.</summary>
    public const float KastenTiefe = 0.1f;

    /// <summary>o: Modellfarbe eines Kastens hoechstens so hell (Mittel der drei Werte).</summary>
    public const float KastenDunkel = 0.36f;

    /// <summary>o: so viel der Scheibe muss die Vorderseite des Kastens mindestens zudecken (Sprossen und Griffe bleiben).</summary>
    public const float KastenAnteil = 0.25f;

    /// <summary>
    /// o (Weisung P12-682, Entscheid F01 Filiale): Kaesten des Modells (zusammenhaengend ueber ganze Kanten, ohne Glas) ganz vor einer
    /// Glasscheibe (Glas des Modells, gleiche Ebene, zusammenhaengend), hoechstens <see cref="KastenTiefe"/> davor, im Umriss der Scheibe,
    /// mit dunkler Vorderseite, die mindestens <see cref="KastenAnteil"/> der Scheibe zudeckt. Ergebnis: Dreiecke je Kasten.
    /// </summary>
    public static List<List<int>> KaestenVorScheiben(Netz netz)
    {
        var e = netz.Ecken;
        var ix = netz.Indizes;
        var dn = ix.Count / 3;
        var liste = new List<List<int>>();
        Vector3 P(int d, int j) { var o = (int)ix[(d * 3) + j] * Netz.Zahlen; return new(e[o], e[o + 1], e[o + 2]); }
        int Schicht(int d) { var o = (int)ix[d * 3] * Netz.Zahlen; return Texturen.Lesen(new Vector3(OhneMarken(e[o + 6]), e[o + 7], e[o + 8])).Schicht; }
        Vector3 Farbe(int d) { var o = (int)ix[d * 3] * Netz.Zahlen; return Texturen.Lesen(new Vector3(OhneMarken(e[o + 6]), e[o + 7], e[o + 8])).Farbe; }
        // Glas des Modells: markiert oder (ohne Marke, z. B. am Probestand der Bitweiche) in Glasfarbe; A 1.52.0 (P12-684): je Dreieck
        // einmal gerechnet (die Ecken aendern sich hier nicht)
        var scheibeJe = new sbyte[dn];
        bool IstScheibe(int d) => scheibeJe[d] != 0 ? scheibeJe[d] > 0
            : (scheibeJe[d] = (sbyte)(Schicht(d) == Texturen.Glas || (Schicht(d) < 0 && StadtTueren.IstGlas(Farbe(d))) ? 1 : -1)) > 0;
        var n = new Vector3[dn];
        var a = new float[dn];
        for (var d = 0; d < dn; d++)
        {
            var k = Vector3.Cross(P(d, 1) - P(d, 0), P(d, 2) - P(d, 0));
            a[d] = k.Length() / 2f;
            n[d] = a[d] > 1e-9f ? Vector3.Normalize(k) : Vector3.Zero;
        }
        var glas = Enumerable.Range(0, dn).Where(d => a[d] > 1e-9f && IstScheibe(d)).ToList();
        if (glas.Count == 0)
        {
            return liste;
        }
        // Kanten (beide Enden auf 0,5 mm) je Dreieck
        ((long, long, long), (long, long, long)) K(int d, int j) { var (u, v) = (R(P(d, j)), R(P(d, (j + 1) % 3))); return u.CompareTo(v) < 0 ? (u, v) : (v, u); }
        // B-07 (B2): Kante je (Dreieck, j) einmal nummeriert, die Dreiecke je Kante flach (in der Reihenfolge d, j wie vorher die
        // Liste je Kante); Nachbarn() liest sie ohne neues Runden und ohne Woerterbuch
        var kanteNr = new int[dn * 3];
        var kanten = new Dictionary<((long, long, long), (long, long, long)), int>((dn * 3 / 2) + 1);
        for (var d = 0; d < dn; d++)
        {
            if (a[d] <= 1e-9f)
            {
                continue;
            }
            for (var j = 0; j < 3; j++)
            {
                ref var ki = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(kanten, K(d, j), out var da);
                if (!da)
                {
                    ki = kanten.Count - 1;
                }
                kanteNr[(d * 3) + j] = ki;
            }
        }
        var kantenBeginn = new int[kanten.Count + 1];
        for (var d = 0; d < dn; d++)
        {
            if (a[d] > 1e-9f)
            {
                for (var j = 0; j < 3; j++)
                {
                    kantenBeginn[kanteNr[(d * 3) + j] + 1]++;
                }
            }
        }
        for (var k = 1; k < kantenBeginn.Length; k++)
        {
            kantenBeginn[k] += kantenBeginn[k - 1];
        }
        var kantenPlatz = kantenBeginn.AsSpan(0, kanten.Count).ToArray();
        var kantenDreiecke = new int[kantenBeginn[^1]];
        for (var d = 0; d < dn; d++)
        {
            if (a[d] > 1e-9f)
            {
                for (var j = 0; j < 3; j++)
                {
                    kantenDreiecke[kantenPlatz[kanteNr[(d * 3) + j]]++] = d;
                }
            }
        }
        ReadOnlySpan<int> Nachbarn(int d, int j)
        {
            var k = kanteNr[(d * 3) + j];
            return kantenDreiecke.AsSpan(kantenBeginn[k], kantenBeginn[k + 1] - kantenBeginn[k]);
        }
        List<List<int>> Gruppen(IEnumerable<int> menge, Func<int, int, bool> passt)
        {
            var drin = menge.ToHashSet();
            var gesehen = new HashSet<int>();
            var aus = new List<List<int>>();
            foreach (var s in drin)
            {
                if (!gesehen.Add(s))
                {
                    continue;
                }
                var g = new List<int>();
                var offen = new Stack<int>([s]);
                while (offen.Count > 0)
                {
                    var x = offen.Pop();
                    g.Add(x);
                    for (var j = 0; j < 3; j++)
                    {
                        foreach (var y in Nachbarn(x, j))
                        {
                            if (drin.Contains(y) && passt(x, y) && gesehen.Add(y))
                            {
                                offen.Push(y);
                            }
                        }
                    }
                }
                aus.Add(g);
            }
            return aus;
        }
        var scheiben = Gruppen(glas, (x, y) => Vector3.Dot(n[x], n[y]) > 0.999f);
        // dunkel nach der Modellfarbe (die Seiten tragen nach der Fassadenregel schon Wandtextur); Leibung und Sprossen sind heller
        var urListe = Ur.TryGetValue(netz, out var ul) ? ul : null;
        bool Dunkel(int d) => (d < (urListe?.Length ?? 0) ? Texturen.Lesen(urListe![d] with { X = OhneMarken(urListe[d].X) }).Farbe : Farbe(d)) is var f
            && (f.X + f.Y + f.Z) / 3f < KastenDunkel;
        // A 1.52.0: nach oben gerichtete Flaechen (Oberseite des Kastens) tragen im Winter Schnee; sie entscheiden darum nie nach ihrer
        // Farbe, sondern gehoeren zum Kasten, wenn sie an ihn grenzen und in seinem Umriss liegen (gleiche Kaesten in jeder Jahreszeit)
        bool Oben(int d) => !Gegenprobe.Ohne("P682W") && n[d].Y > Jahreszeitfarben.SchneeDach;
        var rest = Enumerable.Range(0, dn).Where(d => a[d] > 1e-9f && !IstScheibe(d) && !Oben(d) && Dunkel(d)).ToList();
        var teile = Gruppen(rest, (_, _) => true);
        foreach (var t in teile)
        {
            var tp0 = t.SelectMany(d => Enumerable.Range(0, 3).Select(j => P(d, j))).ToList();
            var (lo, hi) = (tp0.Aggregate(Vector3.Min) - new Vector3(0.001f), tp0.Aggregate(Vector3.Max) + new Vector3(0.001f));
            var drin = t.ToHashSet();
            for (var i = 0; i < t.Count; i++)
            {
                for (var j = 0; j < 3; j++)
                {
                    foreach (var y in Nachbarn(t[i], j))
                    {
                        if (!drin.Contains(y) && Oben(y) && !IstScheibe(y)
                            && Enumerable.Range(0, 3).All(m => P(y, m) is var q && q.X >= lo.X && q.Y >= lo.Y && q.Z >= lo.Z && q.X <= hi.X && q.Y <= hi.Y && q.Z <= hi.Z))
                        {
                            drin.Add(y);
                            t.Add(y);
                        }
                    }
                }
            }
        }
        // A 1.52.0 (P12-684): Punkte und Umriss je Kasten einmal (vorher je Scheibe neu)
        var punkte = teile.Select(t => t.SelectMany(d => Enumerable.Range(0, 3).Select(j => P(d, j))).ToList()).ToList();
        var umriss = punkte.Select(tp => (tp.Aggregate(Vector3.Min), tp.Aggregate(Vector3.Max))).ToList();
        foreach (var sch in scheiben)
        {
            var ng = n[sch[0]];
            var p0 = P(sch[0], 0);
            var u = Vector3.Normalize(MathF.Abs(ng.Y) < 0.9f ? Vector3.Cross(Vector3.UnitY, ng) : Vector3.Cross(Vector3.UnitX, ng));
            var v = Vector3.Cross(ng, u);
            var pts = sch.SelectMany(d => Enumerable.Range(0, 3).Select(j => P(d, j))).ToList();
            var (u1, u2, v1, v2) = (pts.Min(p => Vector3.Dot(p - p0, u)), pts.Max(p => Vector3.Dot(p - p0, u)), pts.Min(p => Vector3.Dot(p - p0, v)), pts.Max(p => Vector3.Dot(p - p0, v)));
            var flaeche = sch.Sum(d => a[d]);
            // A 1.52.0 (P12-684): Raum, in dem ein Kasten vor dieser Scheibe liegen muss, als Kasten in Weltlage (mit 0,1 mm Zugabe); liegt
            // der Umriss eines Kastens nicht ganz darin, liegt ein Punkt ausserhalb, und die Pruefung unten verwirft ihn ohnehin
            var (rlo, rhi) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
            foreach (var cu in new[] { u1 - 0.001f, u2 + 0.001f })
            {
                foreach (var cv in new[] { v1 - 0.001f, v2 + 0.001f })
                {
                    foreach (var cn in new[] { -0.0005f, KastenTiefe })
                    {
                        var w = p0 + (u * cu) + (v * cv) + (ng * cn);
                        (rlo, rhi) = (Vector3.Min(rlo, w), Vector3.Max(rhi, w));
                    }
                }
            }
            (rlo, rhi) = (rlo - new Vector3(1e-4f), rhi + new Vector3(1e-4f));
            for (var ti = 0; ti < teile.Count; ti++)
            {
                var t = teile[ti];
                if (!SucheAltFuerTests && umriss[ti] is var (tlo, thi)
                    && (tlo.X < rlo.X || tlo.Y < rlo.Y || tlo.Z < rlo.Z || thi.X > rhi.X || thi.Y > rhi.Y || thi.Z > rhi.Z))
                {
                    continue;
                }
                var tp = punkte[ti];
                if (tp.Any(p => Vector3.Dot(p - p0, ng) is < -0.0005f or > KastenTiefe
                    || Vector3.Dot(p - p0, u) < u1 - 0.001f || Vector3.Dot(p - p0, u) > u2 + 0.001f
                    || Vector3.Dot(p - p0, v) < v1 - 0.001f || Vector3.Dot(p - p0, v) > v2 + 0.001f))
                {
                    continue;
                }
                var vorn = t.Where(d => Vector3.Dot(n[d], ng) > 0.95f && Vector3.Dot(P(d, 0) - p0, ng) > 0.005f).ToList();
                if (vorn.Count > 0 && vorn.Sum(d => a[d]) >= flaeche * KastenAnteil)
                {
                    // dazu Flaechen in der Ebene der Scheibe im Umriss des Kastens (seine Rueckseite: sonst flimmert sie mit der Scheibe)
                    var (ku1, ku2, kv1, kv2) = (tp.Min(p => Vector3.Dot(p - p0, u)), tp.Max(p => Vector3.Dot(p - p0, u)), tp.Min(p => Vector3.Dot(p - p0, v)), tp.Max(p => Vector3.Dot(p - p0, v)));
                    var drin = t.ToHashSet();
                    var dazu = Enumerable.Range(0, dn).Where(d => a[d] > 1e-9f && !drin.Contains(d) && !IstScheibe(d)
                        && Enumerable.Range(0, 3).All(j => P(d, j) - p0 is var q && MathF.Abs(Vector3.Dot(q, ng)) < 0.0005f
                            && Vector3.Dot(q, u) >= ku1 - 0.001f && Vector3.Dot(q, u) <= ku2 + 0.001f && Vector3.Dot(q, v) >= kv1 - 0.001f && Vector3.Dot(q, v) <= kv2 + 0.001f));
                    liste.Add([.. t, .. dazu]);
                }
            }
        }
        return liste;
    }

    /// <summary>s (P12-682 N4): so hoch ueber dem Boden des Hauses liegt die Oberseite einer Sockelstufe hoechstens.</summary>
    public const float SockelBis = 0.3f;

    /// <summary>s (Weisung P12-683 Frage 1 = b): so tief ist eine Sockelstufe hoechstens, die wie ihre Vorderseite beleuchtet wird.</summary>
    public const float StufeTiefBis = 0.03f;

    /// <summary>
    /// s (P12-682 N4, Loft rechts unten): schmale, ganz waagrechte Oberseite einer Stufe nah am Boden (bis <see cref="SockelBis"/>), die
    /// dasselbe Aussehen wie ihre Vorderseite (Wandtextur, gleiche Farbe) hat. Von oben beleuchtet ist sie heller als Vorderseite und
    /// Wand und steht als helle Linie scheinbar frei vor der Wand. Fix: die Oberseite wird wie ihre Vorderseite beleuchtet (Normale der
    /// Vorderseite), die Stufe ist dann ganz in einer Farbe zu sehen. Gemeldet, solange eine Ecke der Oberseite noch nach oben zeigt.
    /// </summary>
    public static List<(List<Teil> Flaeche, Teil Vorn)> SockelStufen(Netz netz, List<Teil> teile) => SockelStufen(netz, teile, false);

    /// <summary>
    /// y (Weisung P12-683 M1, Zuhause Nah: Schwelle der Nische links der Tuer): wie <see cref="SockelStufen"/>, aber in jeder Hoehe
    /// (Leiste oder Schwelle in der Wandebene, Tiefe hoechstens <see cref="StufeTiefBis"/>). Hat ihre Oberseite das Aussehen ihrer
    /// Vorderseite (Fix l), wird sie aber von oben beleuchtet, ist sie heller als die Vorderseite: helle Linie in der Wand. Fix: wie s
    /// beleuchtet wie die Vorderseite. Nur Flaechen, die nicht schon Sockelstufen sind.
    /// </summary>
    /// <param name="pruefung">true = Aufruf der Pruefung (nur sie hebt mit der Gegenprobe P684H die Hoehengrenze auf; der Bau nie).</param>
    public static List<(List<Teil> Flaeche, Teil Vorn)> LeistenOben(Netz netz, List<Teil> teile, bool pruefung = false)
    {
        var stufen = SockelStufen(netz, teile, false).Select(x => x.Flaeche[0].Gruppe).ToHashSet();
        return [.. SockelStufen(netz, teile, true, pruefung && Gegenprobe.Ohne("P684H")).Where(x => !stufen.Contains(x.Flaeche[0].Gruppe))];
    }

    private static List<(List<Teil> Flaeche, Teil Vorn)> SockelStufen(Netz netz, List<Teil> teile, bool jedeHoehe, bool ohneGrenze = false)
    {
        // A 1.52.0 (Hausbau schneller): einmal je Teile-Liste (SockelStufenGlaetten fragt dieselben Stufen zweimal, LeistenOben)
        var vorrat = VorratFuer(teile);
        if (vorrat is not null && vorrat.Stufen.TryGetValue((jedeHoehe, ohneGrenze), out var fertig))
        {
            return [.. fertig];
        }
        var ergebnis = SockelStufenRechnen(netz, teile, jedeHoehe, ohneGrenze);
        if (vorrat is not null)
        {
            vorrat.Stufen[(jedeHoehe, ohneGrenze)] = [.. ergebnis];
        }
        return ergebnis;
    }

    private static List<(List<Teil> Flaeche, Teil Vorn)> SockelStufenRechnen(Netz netz, List<Teil> teile, bool jedeHoehe, bool ohneGrenze)
    {
        // Weisung P12-683 Frage 1 = b: nur schmale Stufen (Tiefe von der Vorderkante nach hinten hoechstens StufeTiefBis, Loft);
        // breite Tuerstufen behalten ihr natuerliches Licht (oben heller, Talheim Nord)
        float Tiefe(List<Teil> flaeche, Teil vorn)
        {
            var nh = new Vector3(vorn.N.X, 0f, vorn.N.Z);
            if (nh.LengthSquared() < 1e-8f)
            {
                return 0f;
            }
            nh = Vector3.Normalize(nh);
            var werte = flaeche.SelectMany(t => Enumerable.Range(0, 3).Select(j => Vector3.Dot(P(t.D, j), nh))).ToList();
            return werte.Max() - werte.Min();
        }
        var liste = new List<(List<Teil>, Teil)>();
        if (teile.Count == 0)
        {
            return liste;
        }
        var e = netz.Ecken;
        var ix = netz.Indizes;
        Vector3 P(int d, int j) { var o = (int)ix[(d * 3) + j] * Netz.Zahlen; return new(e[o], e[o + 1], e[o + 2]); }
        float NY(int d, int j) => e[((int)ix[(d * 3) + j] * Netz.Zahlen) + 4];
        ((long, long, long), (long, long, long)) K(int d, int j) { var (u, v) = (R(P(d, j)), R(P(d, (j + 1) % 3))); return u.CompareTo(v) < 0 ? (u, v) : (v, u); }
        // A 1.52.0 (Hausbau schneller, gleiches Ergebnis): Kanten und Dachraender erst, wenn eine Flaeche die einfachen Bedingungen
        // erfuellt; der alte Weg (SucheAltFuerTests) rechnet sie immer vorab
        Dictionary<((long, long, long), (long, long, long)), List<Teil>>? jeKanteFertig = null;
        Dictionary<((long, long, long), (long, long, long)), List<Teil>> JeKante() => jeKanteFertig ??= KantenTeile(netz, teile);
        HashSet<int>? raenderFertig = null;
        HashSet<int> RaenderGruppen() => raenderFertig ??= Raender(netz, teile).SelectMany(r => r.Rand.Concat(r.Seiten)).Select(t => t.Gruppe).ToHashSet();
        // B-07 (B2): ohne Enumeratoren, gleiche Regel wie Min (ein NaN bleibt NaN)
        var boden = float.MaxValue;
        foreach (var t in teile)
        {
            for (var j = 0; j < 3; j++)
            {
                var y = P(t.D, j).Y;
                if (y < boden || float.IsNaN(y))
                {
                    boden = y;
                }
            }
            if (float.IsNaN(boden))
            {
                break;
            }
        }
        if (SucheAltFuerTests)
        {
            _ = JeKante();
            _ = RaenderGruppen();
        }
        foreach (var g in Gruppen(teile))
        {
            // B-07 (B2): erst pruefen, dann kopieren (die Liste der Gruppe wird nie geaendert; kopiert wird nur, was ins Ergebnis kommt)
            var flaeche = g.Teile;
            if ((SucheAltFuerTests && RaenderGruppen().Contains(g.Key)) || !AlleWaagrechtWand(flaeche) || !Schmal(flaeche)
                || (!jedeHoehe && flaeche.Max(t => t.Mitte.Y) - boden > SockelBis)
                // P12-684: Leisten nur bis zur Schneegrenze der Haeuser (darueber liegt im Winter Schnee; sonst haengt die Zahl der
                // Ecken von der Jahreszeit ab, SpielJahreszeitFarbenTests.NurFarbenAnders); hoehere Leisten: Sammelliste 518
                // Gegenprobe P684H (nur Tests): Pruefung ohne diese Grenze; zeigt den offenen Fund M1 (Zuhause-Schwelle 0,65 m, Sammelliste 518)
                || (jedeHoehe && !ohneGrenze && flaeche.Max(t => t.Mitte.Y) > Jahreszeitfarben.DachAb)
                || (!SucheAltFuerTests && RaenderGruppen().Contains(g.Key)))
            {
                continue;
            }
            var jeKante = JeKante();
            var mitte = flaeche.Aggregate(Vector3.Zero, (a, t) => a + t.Mitte) / flaeche.Count;
            Teil? vorn = null;
            foreach (var t in flaeche)
            {
                for (var j = 0; j < 3 && vorn is null; j++)
                {
                    var km = (P(t.D, j) + P(t.D, (j + 1) % 3)) / 2f;
                    var weg = new Vector3(km.X - mitte.X, 0f, km.Z - mitte.Z);
                    vorn = jeKante[K(t.D, j)].FirstOrDefault(w => w.Gruppe != g.Key && MathF.Abs(w.N.Y) < 0.3f && w.Schicht == t.Schicht
                        && Vector3.Distance(w.Farbe, t.Farbe) <= AussehenAnders && w.Mitte.Y < km.Y
                        && weg.LengthSquared() > 1e-8f && Vector3.Dot(w.N, Vector3.Normalize(weg)) > 0.5f);
                }
                if (vorn is not null)
                {
                    break;
                }
            }
            if (vorn is not null && flaeche.Any(t => Enumerable.Range(0, 3).Any(j => NY(t.D, j) > 0.5f)) && Tiefe(flaeche, vorn) <= StufeTiefBis)
            {
                liste.Add((new List<Teil>(flaeche), vorn));
            }
        }
        return liste;
    }

    /// <summary>B-07 (B2): alle Teile ganz waagrecht nach oben, ohne Schnee, Wandtextur (wie All, ohne Enumerator).</summary>
    private static bool AlleWaagrechtWand(List<Teil> flaeche)
    {
        foreach (var t in flaeche)
        {
            if (!(t.N.Y >= 0.95f && !t.Schnee && IstWand(t.Schicht)))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>l: Flaeche so schmal wie eine Leiste (zweimal Flaeche durch Umfang unter <see cref="LeisteBis"/>, doppelte Dreiecke einmal).</summary>
    private static bool Schmal(List<Teil> flaeche)
    {
        var a = 0f;
        var gesehen = new HashSet<(long, long, long)>();
        var u = 0f;
        foreach (var t in flaeche)
        {
            if (!gesehen.Add(R(t.Mitte)))
            {
                continue;
            }
            a += t.Flaeche;
        }
        // Umfang des umschliessenden Rechtecks in der Ebene (waagrecht: x und z)
        var x = flaeche.Max(t => t.Mitte.X) - flaeche.Min(t => t.Mitte.X);
        var z = flaeche.Max(t => t.Mitte.Z) - flaeche.Min(t => t.Mitte.Z);
        u = 2f * (x + z);
        return a > 0f && (u <= 0f || MathF.Min(x, z) < LeisteBis || 2f * a / MathF.Max(u, 1e-6f) < LeisteBis / 2f);
    }

    /// <summary>Rahmenfarben der Fensterkaesten vor dem Fensterbild (Netz.FensterBild: hell, tuerkis, dunkel).</summary>
    private static readonly Vector3[] RahmenVorher = [new(0xFC / 255f, 0xE7 / 255f, 0xA6 / 255f), new(0x22 / 255f, 0xD3 / 255f, 0xEE / 255f), new(0x5B / 255f, 0x6B / 255f, 0x8C / 255f)];

    /// <summary>
    /// n (Weisung P12-683 M2, Loft von oben): Oberseite der Tuerplatte (Tuerfeld) ueber einer selbst gezeichneten Tuer. Von oben ist sie
    /// eine helle Linie ueber der Tuer (im Winter weiss), weil sie von oben beleuchtet wird. Ergebnis je Platte: die Dreiecke ihrer Oberseite
    /// (Netz-Index des Dreiecks), eine Ecke ihrer Vorderseite an der Oberkante (Farbe) und die Richtung nach aussen.
    /// </summary>
    public static List<(List<int> Oben, int Vorn, Vector3 Aussen)> PlattenDeckel(Netz netz, IReadOnlyList<StadtTuer> tueren)
    {
        var liste = new List<(List<int>, int, Vector3)>();
        var e = netz.Ecken;
        var ix = netz.Indizes;
        var dn = ix.Count / 3;
        Vector3 P(int d, int j) { var o = (int)ix[(d * 3) + j] * Netz.Zahlen; return new(e[o], e[o + 1], e[o + 2]); }
        Vector3 G(int d) { var k = Vector3.Cross(P(d, 1) - P(d, 0), P(d, 2) - P(d, 0)); return k.LengthSquared() > 1e-14f ? Vector3.Normalize(k) : Vector3.Zero; }
        foreach (var t in tueren.Where(t => !t.Modell && t.Feld && t.Hoehe > 0f))
        {
            var aussen = new Vector3(t.Aussen.X, 0, t.Aussen.Y);
            if (aussen.LengthSquared() < 1e-6f)
            {
                continue;
            }
            aussen = Vector3.Normalize(aussen);
            var quer = new Vector3(-aussen.Z, 0, aussen.X);
            var mitte = new Vector3(t.Mitte.X, 0, t.Mitte.Y);
            float Q(Vector3 p) => Vector3.Dot(p - mitte, quer);
            float V(Vector3 p) => Vector3.Dot(p - mitte, aussen);
            var halb = (StadtSzene.TuerBreite / 2f) + 0.05f;
            // Vorderseite der Platte: nach aussen in der Ebene der Tuer, ueber die Tuer hinauf
            var vorn = Enumerable.Range(0, dn).Where(d => Vector3.Dot(G(d), aussen) > 0.95f && Enumerable.Range(0, 3).All(j => MathF.Abs(V(P(d, j))) < 0.002f)
                && Enumerable.Range(0, 3).Min(j => Q(P(d, j))) < halb && Enumerable.Range(0, 3).Max(j => Q(P(d, j))) > -halb
                && Enumerable.Range(0, 3).Max(j => P(d, j).Y) > t.Hoehe).ToList();
            if (vorn.Count == 0)
            {
                continue;
            }
            var oben = vorn.Max(d => Enumerable.Range(0, 3).Max(j => P(d, j).Y));
            var (q1, q2) = (vorn.Min(d => Enumerable.Range(0, 3).Min(j => Q(P(d, j)))), vorn.Max(d => Enumerable.Range(0, 3).Max(j => Q(P(d, j)))));
            var quelle = vorn.SelectMany(d => Enumerable.Range(0, 3).Select(j => (d, j))).First(x => MathF.Abs(P(x.d, x.j).Y - oben) < 0.0005f);
            var deckel = Enumerable.Range(0, dn).Where(d => G(d).Y > 0.95f && Enumerable.Range(0, 3).All(j => P(d, j) is var p
                && MathF.Abs(p.Y - oben) < 0.0005f && V(p) <= 0.0005f && V(p) > -0.2f && Q(p) >= q1 - 0.0005f && Q(p) <= q2 + 0.0005f)).ToList();
            if (deckel.Count > 0)
            {
                liste.Add((deckel, (int)ix[(quelle.d * 3) + quelle.j], aussen));
            }
        }
        return liste;
    }
}
