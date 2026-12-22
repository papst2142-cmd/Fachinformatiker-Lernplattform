using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.51.0 (Weisungen P12-609, P12-611, P12-615, P12-616, P12-620, P12-622): Daecher aller Orte, Freischaltungen und Stufen
/// der aktiven Stadt-Fassung. Die Staende kommen aus der Datei (Bedingungen der Teile in <c>karte.modelle</c>, Wohnungen aus dem
/// Inhalt), nicht aus einer Liste von Hand; ein eigener Test prueft, dass jedes Haus und jeder Block dabei mindestens einmal
/// gezeichnet wird (Gegenprobe: ein fehlender Stand wird rot). Lehre P12-611: Pruefungen „alle Haeuser/Tueren/Daecher“ laufen
/// immer ueber alle Orte, Freischaltungen und Stufen.
/// </summary>
public sealed class DaecherTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static readonly Lazy<Stadt> AktiveStadt = new(() =>
    {
        var f = AktiveFassung.Laden(Lesen);
        return f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt));
    });

    private static GrafikBibliothek Grafik => SpielGrafikTests.Bibliothek.Value;

    /// <summary>Werte einer Bedingung in allen Teilen aller Modelle der Karte (z. B. alle „wohnung“).</summary>
    private static List<object?> Werte(Stadt stadt, string feld)
    {
        var aus = new List<object?>();
        foreach (var (_, teile) in StadtModelle.Modelle(stadt.Inhalt, stadt.Daten))
        {
            foreach (var teil in SpielDaten.Liste(teile).OfType<PyObjekt>())
            {
                if (Py.Hat(teil, feld))
                {
                    aus.AddRange(teil[feld] is List<object?> l ? l : [teil[feld]]);
                }
            }
        }
        return aus;
    }

    /// <summary>
    /// Alle Staende aus der Datei: vor der Gruendung je Wohnung (aus dem Inhalt) mit offener und erledigter Abnahme; nach der
    /// Gruendung je Firmenstufe bis zur hoechsten „ab_stufe“ und je Filialstufe bis zur hoechsten „ab_filiale“/„bis_filiale“ + 1,
    /// mit allen Raeumen aus „raum“.
    /// </summary>
    internal static List<(string Name, Spielstand Stand)> Staende()
    {
        var stadt = AktiveStadt.Value;
        var wohnungen = SpielDaten.Objekt(stadt.Inhalt["wohnungen"]).Where(p => !p.Key.StartsWith('_') && p.Value is PyObjekt)
            .Select(p => (object?)p.Key).Concat(Werte(stadt, "wohnung")).Distinct().ToList();
        var stufen = Werte(stadt, "ab_stufe").Concat(Werte(stadt, "bis_stufe")).Select(v => (int)Py.Int(v)).DefaultIfEmpty(0).Max();
        var filialen = Werte(stadt, "ab_filiale").Concat(Werte(stadt, "bis_filiale").Select(v => (object?)(Py.Int(v) + 1))).Select(v => (int)Py.Int(v)).DefaultIfEmpty(0).Max();
        var erledigt = Werte(stadt, "erledigt").Concat(Werte(stadt, "offen")).Distinct().ToList();
        var raeume = Werte(stadt, "raum").Distinct().ToList();
        var aus = new List<(string, Spielstand)>();
        Spielstand Neu(object? wohnung)
        {
            var ablauf = new Spielablauf(SpielInhaltTests.Inhalt);
            ablauf.Profil("Probe", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
            ablauf.Stand.TageFertig = 200;
            ablauf.Stand.Wohnung = wohnung;
            // Rechenzentrum Lokschuppen freigeschaltet (Ort mit „serverfarm“)
            ablauf.Stand.FarmFrei = 1L;
            return ablauf.Stand;
        }
        foreach (var w in wohnungen)
        {
            foreach (var fertig in new[] { false, true })
            {
                var s = Neu(w);
                // Gruendung moeglich (Gewerbehof vor der Gruendung): Erspartes, Ansehen, alle Auftraege der Bitweiche
                s.Geld = 1_000_000_000L;
                for (var k = 0; k < s.Reputation.Count; k++)
                {
                    s.Reputation[k] = new(s.Reputation[k].Key, 100L);
                }
                foreach (var a in SpielDaten.Liste(s.Inhalt["aufgaben"]))
                {
                    s.Geloest.Add(SpielDaten.Objekt(a)["id"]);
                }
                if (fertig)
                {
                    foreach (var e in erledigt)
                    {
                        s.Geloest.Add(e);
                    }
                }
                aus.Add(($"vor Gruendung, Wohnung {w}, Abnahme {(fertig ? "erledigt" : "offen")}", s));
            }
        }
        for (var stufe = 0; stufe <= stufen; stufe++)
        {
            for (var filiale = 0; filiale <= filialen; filiale++)
            {
                var s = Neu(wohnungen[(stufe + filiale) % wohnungen.Count]);
                s.Firma = new PyObjekt { { "stufe", (long)stufe }, { "name", "Probe" }, { "tag", 1L } };
                // Filiale 0 = Filiale moeglich, noch nicht ausgebaut (Ort mit „filiale_moeglich“, Teile „bis_filiale 0“)
                s.Zweigstelle = new PyObjekt { { "stufe", (long)filiale } };
                if (stufe % 2 == 1)
                {
                    s.Farm = new PyObjekt { { "fertig", true } };
                }
                foreach (var r in raeume)
                {
                    s.Raeume[r] = new PyObjekt();
                }
                if (stufe % 2 == 1)
                {
                    foreach (var e in erledigt)
                    {
                        s.Geloest.Add(e);
                    }
                }
                aus.Add(($"Stufe {stufe}, Filiale {filiale}", s));
            }
        }
        return aus;
    }

    private static readonly Lazy<List<(string Name, Spielstand Stand)>> AlleStaende = new(Staende);

    private static StadtSzene Szene(Spielstand? stand, Jahreszeit j = Jahreszeit.Sommer) =>
        StadtSzene.Bauen(AktiveStadt.Value, stand, Grafik, null, null, j);

    /// <summary>Was ein Stand zeichnet: Haus-Kennungen und Bloecke („modell:nr“), wie die Szene sie waehlt.</summary>
    private static (HashSet<string> Haeuser, HashSet<string> Bloecke) Gezeichnet(IEnumerable<Spielstand> staende)
    {
        var stadt = AktiveStadt.Value;
        var modelle = StadtModelle.Modelle(stadt.Inhalt, stadt.Daten);
        var haeuser = new HashSet<string>();
        var bloecke = new HashSet<string>();
        foreach (var stand in staende)
        {
            var sz = Szene(stand);
            haeuser.UnionWith(sz.Haeuser.Select(h => h.Id.Split('#')[0]));
            foreach (var ort in sz.Orte)
            {
                var regel = stadt.Regeln.First(r => Py.Gleich(r["id"], ort.Id));
                var modell = Py.Str(regel["modell"]);
                foreach (var t in StadtModelle.Teile(modelle, modell, StadtModelle.Kontext(stand, stadt.Inhalt)))
                {
                    if (Py.Gleich(t.Teil["art"], "block") && StadtSzene.Darstellung(modell, t.Nr) is not null)
                    {
                        bloecke.Add(modell + ":" + t.Nr);
                    }
                }
            }
        }
        return (haeuser, bloecke);
    }

    /// <summary>Alles, was das Spiel je zeichnen kann: alle Orte der Regeln mit ihren Bloecken (alle Bedingungen erfuellbar).</summary>
    private static HashSet<string> AlleBloecke()
    {
        var stadt = AktiveStadt.Value;
        var modelle = StadtModelle.Modelle(stadt.Inhalt, stadt.Daten);
        var aus = new HashSet<string>();
        foreach (var regel in stadt.Regeln)
        {
            var modell = Py.Str(regel["modell"]);
            if (!Py.Hat(modelle, modell))
            {
                continue;
            }
            var teile = modelle[modell];
            var nr = 0;
            foreach (var teil in SpielDaten.Liste(teile).OfType<PyObjekt>())
            {
                if (Py.Gleich(teil["art"], "block") && StadtSzene.Darstellung(modell, nr) is not null)
                {
                    aus.Add(modell + ":" + nr);
                }
                nr++;
            }
        }
        return aus;
    }

    /// <summary>Jeder Ort der Regeln und jeder Block seines Modells wird in mindestens einem Stand gezeichnet.</summary>
    [Fact]
    public void Staende_ZeichnenAlleOrteUndBloecke()
    {
        var (haeuser, bloecke) = Gezeichnet(AlleStaende.Value.Select(s => s.Stand));
        var orte = AktiveStadt.Value.Regeln.Select(r => Py.Str(r["id"])).ToList();
        var fehlen = orte.Where(o => !haeuser.Contains(o)).Concat(AlleBloecke().Where(b => !bloecke.Contains(b))).ToList();
        Assert.True(fehlen.Count == 0, "nie gezeichnet: " + string.Join(", ", fehlen));
        Assert.Contains("lokschuppen", haeuser);
        Assert.Contains("amt", haeuser);
    }

    /// <summary>Gegenprobe: ohne die Staende der Wohnung „loft“ fehlt ein Block (das Loft), der Test oben waere rot.</summary>
    [Fact]
    public void Gegenprobe_FehlenderStand_FehltEinBlock()
    {
        var ohne = AlleStaende.Value.Where(s => !Py.Gleich(s.Stand.Wohnung, "loft")).Select(s => s.Stand);
        var (_, bloecke) = Gezeichnet(ohne);
        Assert.Contains(AlleBloecke(), b => !bloecke.Contains(b));
    }

    /// <summary>Ein Dreieck eines Hausnetzes: Ecken, Normale nach oben, Grundfarbe (ohne Marke) und Textur-Schicht.</summary>
    private readonly record struct Dreieck(Vector3 A, Vector3 B, Vector3 C, float Ny, Vector3 Farbe, int Schicht, Vector3 Roh)
    {
        public float UntenY => MathF.Min(A.Y, MathF.Min(B.Y, C.Y));
        public Vector3 Mitte => (A + B + C) / 3;
    }

    private static List<Dreieck> Dreiecke(Netz netz)
    {
        var e = netz.EckenFeld.ToArray();
        var idx = netz.IndizesFeld.ToArray();
        Vector3 P(uint i) => new(e[(int)i * Netz.Zahlen], e[((int)i * Netz.Zahlen) + 1], e[((int)i * Netz.Zahlen) + 2]);
        var aus = new List<Dreieck>();
        for (var d = 0; d + 2 < idx.Length; d += 3)
        {
            var i0 = (int)idx[d] * Netz.Zahlen;
            var roh = new Vector3(e[i0 + 6], e[i0 + 7], e[i0 + 8]);
            var l = Texturen.Lesen(roh);
            // Farbe des Dreiecks = Mittel der drei Ecken ohne Marke (wie die Regel; Modelle haben einen Farbverlauf je Ecke)
            var mittel = Vector3.Zero;
            for (var k = 0; k < 3; k++)
            {
                var ik = (int)idx[d + k] * Netz.Zahlen;
                mittel += Texturen.Lesen(new Vector3(e[ik + 6], e[ik + 7], e[ik + 8])).Farbe / 3f;
            }
            aus.Add(new Dreieck(P(idx[d]), P(idx[d + 1]), P(idx[d + 2]), e[i0 + 4], mittel, l.Schicht, roh));
        }
        return aus;
    }

    private static bool InTeil(Teil t, Vector3 p) =>
        p.X >= MathF.Min(t.X1, t.X2) - 0.01f && p.X <= MathF.Max(t.X1, t.X2) + 0.01f && p.Y >= MathF.Min(t.Y1, t.Y2) - 0.01f
        && p.Y <= MathF.Max(t.Y1, t.Y2) + 0.01f && p.Z >= MathF.Min(t.Z1, t.Z2) - 0.01f && p.Z <= MathF.Max(t.Z1, t.Z2) + 0.01f;

    /// <summary>
    /// Sammelliste 618 (Weisung GU-45r): kein heller Dachrand liegt gleich hoch auf Bitumen (sonst streiten beide je Bildpunkt um
    /// die Tiefe, die Leisten am Kaufhaus fransten aus), und nirgends entsteht ein Loch. Gegenprobe: ohne das Ausschneiden rot,
    /// am Kaufhaus und an den anderen Haeusern mit derselben Ursache.
    /// </summary>
    [Fact]
    public void Dachrand_LiegtNieGleichHochAufBitumen()
    {
        var neu = DachrandFunde();
        Assert.True(neu.Count == 0, string.Join("\n", neu.Take(20)));
        Netz.DachrandAltFuerTests = true;
        try
        {
            var alt = DachrandFunde().Select(f => f.Split(' ')[0]).ToHashSet();
            Assert.Superset(new HashSet<string> { "kaufhaus", "filiale", "gewerbehof", "moebelhaus", "zuhause" }, alt);
        }
        finally
        {
            Netz.DachrandAltFuerTests = false;
        }
    }

    [Fact]
    public void Dachrand_AusschneidenLaesstKeinLoch()
    {
        foreach (var (name, stand) in AlleStaende.Value)
        {
            var sz = Szene(stand);
            foreach (var haus in sz.Haeuser)
            {
                var neu = Oben(sz.HausNetz(haus));
                Netz.DachrandAltFuerTests = true;
                List<Dreieck> alt;
                try
                {
                    alt = Oben(sz.HausNetz(haus));
                }
                finally
                {
                    Netz.DachrandAltFuerTests = false;
                }
                // je Bitumen-Dreieck vorher 28 Punkte innen: jeder liegt danach in einer gleich hohen Flaeche
                foreach (var d in alt.Where(d => d.Schicht == Texturen.Bitumen).Distinct())
                {
                    for (var i = 1; i < 8; i++)
                    {
                        for (var j = 1; i + j < 9; j++)
                        {
                            var p = d.A + ((d.B - d.A) * (i / 9f)) + ((d.C - d.A) * (j / 9f));
                            Assert.True(neu.Any(n => MathF.Abs(n.A.Y - p.Y) < 0.002f && Innen(n, p, -1e-4f)), $"{name}, {haus.Id}: Loch bei {p}");
                        }
                    }
                }
            }
        }
    }

    private static List<Dreieck> Oben(Netz netz) => [.. Dreiecke(netz).Where(d => d.Ny > 0.95f)];

    /// <summary>Liegt der Punkt von oben gesehen im Dreieck, mindestens <paramref name="tief"/> von jeder Kante entfernt?</summary>
    private static bool Innen(Dreieck d, Vector3 p, float tief)
    {
        float Seite(Vector3 a, Vector3 b)
        {
            var laenge = MathF.Sqrt(((b.X - a.X) * (b.X - a.X)) + ((b.Z - a.Z) * (b.Z - a.Z)));
            return laenge < 1e-6f ? 0f : (((b.X - a.X) * (p.Z - a.Z)) - ((b.Z - a.Z) * (p.X - a.X))) / laenge;
        }
        var (s1, s2, s3) = (Seite(d.A, d.B), Seite(d.B, d.C), Seite(d.C, d.A));
        return (s1 > tief && s2 > tief && s3 > tief) || (s1 < -tief && s2 < -tief && s3 < -tief);
    }

    /// <summary>Gemeinsame Flaeche zweier Dreiecke von oben gesehen.</summary>
    private static float Gemeinsam(Dreieck a, Dreieck b)
    {
        static float Doppelt(IReadOnlyList<Vector2> v) =>
            Enumerable.Range(0, v.Count).Sum(i => (v[i].X * v[(i + 1) % v.Count].Y) - (v[i].Y * v[(i + 1) % v.Count].X));
        static List<Vector2> Von(Dreieck d) => [new(d.A.X - d.Mitte.X, d.A.Z - d.Mitte.Z), new(d.B.X - d.Mitte.X, d.B.Z - d.Mitte.Z), new(d.C.X - d.Mitte.X, d.C.Z - d.Mitte.Z)];
        var versatz = new Vector2(a.Mitte.X - b.Mitte.X, a.Mitte.Z - b.Mitte.Z);
        var v = Von(a).Select(p => p + versatz).ToList();
        var rand = Von(b);
        var dreh = MathF.Sign(Doppelt(rand));
        for (var k = 0; k < 3 && v.Count > 2; k++)
        {
            var (p, q) = (rand[k], rand[(k + 1) % 3]);
            float Seite(Vector2 e) => dreh * (((q.X - p.X) * (e.Y - p.Y)) - ((q.Y - p.Y) * (e.X - p.X)));
            var neu = new List<Vector2>();
            for (var i = 0; i < v.Count; i++)
            {
                var (x, y) = (v[i], v[(i + 1) % v.Count]);
                var (sx, sy) = (Seite(x), Seite(y));
                if (sx >= 0)
                {
                    neu.Add(x);
                }
                if ((sx > 0 && sy < 0) || (sx < 0 && sy > 0))
                {
                    neu.Add(x + ((y - x) * (sx / (sx - sy))));
                }
            }
            v = neu;
        }
        return v.Count < 3 ? 0f : MathF.Abs(Doppelt(v)) / 2f;
    }

    /// <summary>Helle Raender, die gleich hoch auf Bitumen liegen: „haus stand mitte gemeinsame Flaeche“.</summary>
    private static List<string> DachrandFunde()
    {
        var funde = new List<string>();
        foreach (var (name, stand) in AlleStaende.Value)
        {
            var sz = Szene(stand);
            foreach (var haus in sz.Haeuser)
            {
                var oben = Oben(sz.HausNetz(haus));
                var bitumen = oben.Where(d => d.Schicht == Texturen.Bitumen).ToList();
                foreach (var r in oben.Where(d => d.Schicht != Texturen.Bitumen))
                {
                    var nah = bitumen.Where(b => MathF.Abs(b.A.Y - r.A.Y) < 0.002f).ToList();
                    var flaeche = nah.Sum(b => Gemeinsam(b, r));
                    if (flaeche > 2e-5f)
                    {
                        funde.Add($"{haus.Id} {name} {r.Mitte} {flaeche:F5}");
                    }
                }
            }
        }
        return funde;
    }

    /// <summary>
    /// Je Haus aller Staende: Satteldach (eigenes Satteldach der Datei oder Dachmaterial des Modells) = jede Dachflaeche Ziegel
    /// (mit Ziegeln fuer alle) bzw. die Dachmarke ohne Textur (heute, Ziegel AUS: Farbe bleibt, im Winter Schnee auf der ganzen
    /// Flaeche, Weisung P12-610), nie Bitumen; Flachdach (eigener Block „flach“ oder Modell ohne
    /// Dachmaterial) = Bitumen. Rueckgabe: Funde.
    /// </summary>
    private static List<string> DachFunde(bool ziegel)
    {
        var funde = new List<string>();
        var ziegelSchicht = Dachregeln.Ziegel;
        foreach (var (name, stand) in AlleStaende.Value)
        {
            var sz = Szene(stand);
            foreach (var haus in sz.Haeuser)
            {
                var netz = sz.HausNetz(haus);
                var dreiecke = Dreiecke(netz);
                var sattelTeile = Enumerable.Range(haus.TeileVon, haus.TeileBis - haus.TeileVon).Select(i => sz.Teile[i]).Where(t => t.Art == TeilArt.Satteldach).ToList();
                var modelle = Enumerable.Range(haus.StueckeVon, haus.StueckeBis - haus.StueckeVon)
                    .Where(i => !Texturen.OhneTextur(sz.Stuecke[i].Name) && !StadtSzene.ImPaket(sz.Stuecke[i].Name))
                    .Select(i => sz.Stuecke[i].Name).ToList();
                var mitDachmaterial = modelle.Where(m => Grafik.Modell(m) is { } gm && Enumerable.Range(0, gm.Dreiecke).Any(d => Dachregeln.ModellDach.Any(f =>
                    Vector3.Distance(f, new Vector3(gm.Farben[d * 3] / 255f, gm.Farben[(d * 3) + 1] / 255f, gm.Farben[(d * 3) + 2] / 255f)) < 0.006f))).ToList();
                // Satteldach: jede Dachflaeche (Normale nach oben ueber der Kante) in der Quelle
                var sattel = dreiecke.Where(d => d.Ny > Dachregeln.KanteBis && d.Farbe.X < 1.5f && d.Roh.X < 1.5f
                    && (sattelTeile.Any(t => InTeil(t, d.Mitte) && Vector3.Distance(t.Farbe, d.Farbe) < 0.01f) || Dachregeln.IstModellDach(d.Farbe, d.UntenY))).ToList();
                if (sattelTeile.Count > 0 || mitDachmaterial.Count > 0)
                {
                    if (sattel.Count == 0)
                    {
                        funde.Add($"{name}: {haus.Id} Satteldach ohne Dachflaechen");
                    }
                    var falsch = sattel.Where(d => d.Schicht != (ziegel ? ziegelSchicht : Texturen.Dach)).ToList();
                    if (falsch.Count > 0)
                    {
                        var d0 = falsch[0];
                        funde.Add($"{name}: {haus.Id} {falsch.Count} von {sattel.Count} Satteldach-Flaechen nicht {(ziegel ? "Ziegel" : "Dachmarke ohne Textur")}"
                            + $" (erste: Mitte {d0.Mitte}, Normale oben {d0.Ny:F2}, Farbe {d0.Farbe}, Schicht {d0.Schicht})");
                    }
                }
                // Flachdach: eigene flache Bloecke (Quader als Dach) oder Modelle ohne Dachmaterial
                var flachModell = modelle.Except(mitDachmaterial).Any(m => Grafik.Modell(m) is { } gm && gm.Max.Y - gm.Min.Y > 0.3f);
                var flachEigen = sattelTeile.Count == 0 && haus.TeileBis > haus.TeileVon && modelle.Count == 0;
                // Bahnsteige sind Flaechen ohne Dach (Meldung P12-370): oben nur Bahnsteig- oder Vordachfarbe
                var oben = dreiecke.Where(d => d.Ny > 0.95f && d.Roh.X < 1.5f).ToList();
                var hoechste = oben.Count == 0 ? 0f : oben.Max(d => d.UntenY);
                if (oben.Where(d => d.UntenY >= hoechste - 0.05f).All(d => Dachregeln.IstVordach(d.Farbe)))
                {
                    flachEigen = false;
                    flachModell = false;
                }
                if ((flachModell || flachEigen) && !dreiecke.Any(d => d.Schicht == Texturen.Bitumen))
                {
                    funde.Add($"{name}: {haus.Id} Flachdach ohne Bitumen");
                }
                if (dreiecke.Any(d => d.Schicht == Texturen.Bitumen && Dachregeln.IstModellDach(d.Farbe, d.UntenY)))
                {
                    funde.Add($"{name}: {haus.Id} Bitumen auf Dachmaterial eines Satteldachs");
                }
            }
        }
        return funde;
    }

    /// <summary>Seit Nicos Freigabe (Weisung P12-639 Punkt 2) tragen alle Satteldaecher Ziegel, ohne Schalter; Flachdaecher Bitumen.</summary>
    [Fact]
    public void AlleDaecher_HeuteZiegelAn_FlachBitumen()
    {
        var funde = DachFunde(ziegel: true);
        Assert.True(funde.Count == 0, string.Join("\n", funde.Take(40)));
    }

    [Fact]
    public void AlleDaecher_MitZiegelnFuerAlle_SattelZiegel_FlachBitumen()
    {
        StadtSzene.ZiegelFuerTests = true;
        try
        {
            var funde = DachFunde(ziegel: true);
            Assert.True(funde.Count == 0, string.Join("\n", funde.Take(40)));
        }
        finally
        {
            StadtSzene.ZiegelFuerTests = false;
        }
    }

    /// <summary>Gegenprobe: mit den Daechern wie A 1.50.0 (kein Bitumen, Neigung) findet die Pruefung Flachdaecher ohne Bitumen.</summary>
    [Fact]
    public void Gegenprobe_DaecherWieA150_FlachdachOhneBitumen()
    {
        StadtSzene.DachAltFuerTests = true;
        try
        {
            Assert.Contains(DachFunde(ziegel: false), f => f.Contains("Flachdach ohne Bitumen", StringComparison.Ordinal));
        }
        finally
        {
            StadtSzene.DachAltFuerTests = false;
        }
    }

    /// <summary>Glas und Fenster (auch die Dachfenster der Modelle) bekommen nie eine Dachtextur.</summary>
    private static List<string> GlasFunde()
    {
        var glas = new Vector3(0.3882f, 0.4000f, 0.4471f);
        var funde = new List<string>();
        foreach (var (name, stand) in AlleStaende.Value)
        {
            var sz = Szene(stand);
            foreach (var haus in sz.Haeuser)
            {
                var n = Dreiecke(sz.HausNetz(haus)).Count(d => (d.Schicht == Dachregeln.Ziegel || d.Schicht == Texturen.Bitumen)
                    && (Vector3.Distance(d.Farbe, glas) < 0.004f || d.Roh.X >= 3.5f));
                if (n > 0)
                {
                    funde.Add($"{name}: {haus.Id} {n} Glasflaechen mit Dachtextur");
                }
            }
        }
        return funde;
    }

    [Fact]
    public void Glas_NieDachtextur_GegenprobeEntwurf()
    {
        StadtSzene.ZiegelFuerTests = true;
        try
        {
            var funde = GlasFunde();
            Assert.True(funde.Count == 0, string.Join("\n", funde.Take(40)));
            Dachregeln.EntwurfFarbenFuerTests = true;
            var entwurf = GlasFunde();
            // „talheim“ = Bahnhof Talheim (Dachfenster auf dem hinteren Dach, Fund Nico 03.12.2026 20:24 MEZ)
            Assert.True(entwurf.Any(f => f.Contains(": talheim ", StringComparison.Ordinal)), string.Join("\n", entwurf.Take(20)));
        }
        finally
        {
            StadtSzene.ZiegelFuerTests = false;
            Dachregeln.EntwurfFarbenFuerTests = false;
        }
    }

    /// <summary>Vordaecher (Moebelhaus), Markisen und Bahnsteigdaecher behalten ihre Farbe, nie Bitumen oder Ziegel.</summary>
    private static List<string> VordachFunde()
    {
        var funde = new List<string>();
        foreach (var (name, stand) in AlleStaende.Value.Where((_, i) => i % 3 == 0))
        {
            var sz = Szene(stand);
            foreach (var haus in sz.Haeuser)
            {
                var n = Dreiecke(sz.HausNetz(haus)).Count(d => d.Schicht >= 0 && d.Schicht < Texturen.Alle.Count && Texturen.Alle[d.Schicht].Art is "ziegel" or "dach"
                    && (Vector3.Distance(d.Farbe, new Vector3(0.73f, 0.78f, 0.92f)) < 0.04f || Vector3.Distance(d.Farbe, new Vector3(0.72f, 0.84f, 0.99f)) < 0.04f
                        || (d.Farbe.X > 0.85f && d.Farbe.Z < 0.5f && d.Farbe.Y > 0.5f && d.Farbe.Y < 0.9f)));
                if (n > 0)
                {
                    funde.Add($"{name}: {haus.Id} {n} Vordach-/Bahnsteigflaechen mit Dachtextur");
                }
            }
        }
        return funde;
    }

    [Fact]
    public void Vordach_Bahnsteig_NieDachtextur_GegenprobeOhneRegel()
    {
        StadtSzene.ZiegelFuerTests = true;
        try
        {
            var funde = VordachFunde();
            Assert.True(funde.Count == 0, string.Join("\n", funde.Take(40)));
            Dachregeln.VordachAusFuerTests = true;
            Assert.NotEmpty(VordachFunde());
        }
        finally
        {
            StadtSzene.ZiegelFuerTests = false;
            Dachregeln.VordachAusFuerTests = false;
        }
    }

    /// <summary>
    /// Wasserturm der Bitweiche (Nico 03.12.2026 20:29 MEZ, Weisung P12-616 Punkt 2): grau wie heute, nie eine Dachtextur. Der
    /// Turm steht auf dem Modell „building-k@a“ (Modellraum x -0,82..-0,54, z -0,03..0,25, ab Hoehe 1,30: Tank und Kegeldach).
    /// Gegenprobe: mit der Regel nach der Neigung (A 1.50.0) und Ziegeln bekommt sein Kegeldach Ziegel.
    /// </summary>
    private static int WasserturmMarken()
    {
        var stand = AlleStaende.Value[0].Stand;
        var sz = Szene(stand);
        var haus = sz.Haeuser.Single(h => h.Id == "bitweiche");
        var i = Enumerable.Range(haus.StueckeVon, haus.StueckeBis - haus.StueckeVon).Single(k => sz.Stuecke[k].Name == "building-k@a");
        Assert.True(Matrix4x4.Invert(sz.Stuecke[i].Lage, out var zurueck));
        return Dreiecke(sz.HausNetz(haus)).Count(d =>
        {
            var p = Vector3.Transform(d.Mitte, zurueck);
            return p.X is >= -0.82f and <= -0.54f && p.Z is >= -0.03f and <= 0.25f && p.Y >= 1.30f
                && d.Schicht >= 0 && d.Schicht < Texturen.Alle.Count && Texturen.Alle[d.Schicht].Art is "ziegel" or "dach";
        });
    }

    [Fact]
    public void Wasserturm_NieDachtextur_GegenprobeNeigung()
    {
        StadtSzene.ZiegelFuerTests = true;
        try
        {
            Assert.Equal(0, WasserturmMarken());
            StadtSzene.DachAltFuerTests = true;
            Assert.True(WasserturmMarken() > 0);
        }
        finally
        {
            StadtSzene.ZiegelFuerTests = false;
            StadtSzene.DachAltFuerTests = false;
        }
    }

    /// <summary>
    /// Daecher aendern ihre Farbe nur durch Schnee (Weisungen P12-609, P12-620), auch Traufe, Ortgang und First: jede Ecke eines
    /// Hausnetzes, die im Sommer in einer Dachfarbe liegt oder zu einem eigenen Satteldach gehoert, hat im Fruehling, Herbst und
    /// Winter dieselbe Farbe oder Schnee. Rueckgabe: Funde.
    /// </summary>
    private static List<string> JahreszeitFunde(Jahreszeit j, Spielstand stand)
    {
        var funde = new List<string>();
        var sommer = Szene(stand);
        var andere = Szene(stand, j);
        foreach (var haus in sommer.Haeuser)
        {
            var a = sommer.HausNetz(haus);
            var b = andere.HausNetz(andere.Haeuser.Single(h => h.Id == haus.Id));
            Assert.Equal(a.AnzahlEcken, b.AnzahlEcken);
            var sattel = Enumerable.Range(haus.TeileVon, haus.TeileBis - haus.TeileVon).Select(i => sommer.Teile[i]).Where(t => t.Art == TeilArt.Satteldach).ToList();
            var n = 0;
            var erste = "";
            // mittlere Hoehe des Dreiecks je Ecke (so faerbt die Jahreszeit)
            var mittelY = new float[a.AnzahlEcken];
            var ia = a.IndizesFeld.ToArray();
            var ea = a.EckenFeld.ToArray();
            for (var d = 0; d + 2 < ia.Length; d += 3)
            {
                var h = (ea[((int)ia[d] * Netz.Zahlen) + 1] + ea[((int)ia[d + 1] * Netz.Zahlen) + 1] + ea[((int)ia[d + 2] * Netz.Zahlen) + 1]) / 3;
                for (var k = 0; k < 3; k++)
                {
                    mittelY[ia[d + k]] = MathF.Max(mittelY[ia[d + k]], h);
                }
            }
            for (var e = 0; e < a.AnzahlEcken; e++)
            {
                var fa = Texturen.Lesen(a.FarbeAn(e)).Farbe;
                var fb = b.FarbeAn(e);
                var ek = a.EckenFeld;
                var p = new Vector3(ek[e * Netz.Zahlen], ek[(e * Netz.Zahlen) + 1], ek[(e * Netz.Zahlen) + 2]);
                if (fa.X < 1.5f && (Dachregeln.IstDachfarbe(fa, mittelY[e]) || sattel.Any(t => InTeil(t, p))) && !Jahreszeitfarben.IstSchnee(fb)
                    && Vector3.Distance(Texturen.Lesen(fb).Farbe, fa) > 0.002f)
                {
                    erste = n == 0 ? $"{p} {fa} -> {fb}" : erste;
                    n++;
                }
            }
            if (n > 0)
            {
                funde.Add($"{j}: {haus.Id} {n} Dachecken umgefaerbt (erste {erste})");
            }
        }
        return funde;
    }

    [Theory]
    [InlineData(Jahreszeit.Fruehling)]
    [InlineData(Jahreszeit.Herbst)]
    [InlineData(Jahreszeit.Winter)]
    public void Daecher_AendernFarbeNurDurchSchnee(Jahreszeit j)
    {
        var funde = new List<string>();
        foreach (var (_, stand) in AlleStaende.Value.Where((_, i) => i % 4 == 0))
        {
            funde.AddRange(JahreszeitFunde(j, stand));
        }
        Assert.True(funde.Count == 0, string.Join("\n", funde.Distinct().Take(40)));
    }

    /// <summary>Gegenprobe P12-620: mit der Faerbung bis A 1.50.0 wird die Traufe des Bahnhofs im Herbst umgefaerbt.</summary>
    [Fact]
    public void Gegenprobe_AlteFaerbung_BahnhofTraufeImHerbst()
    {
        Jahreszeitfarben.DachUmfaerbenAltFuerTests = true;
        try
        {
            var alt = JahreszeitFunde(Jahreszeit.Herbst, AlleStaende.Value[0].Stand);
            Assert.True(alt.Any(f => f.StartsWith("Herbst: talheim ", StringComparison.Ordinal)), string.Join("\n", alt));
        }
        finally
        {
            Jahreszeitfarben.DachUmfaerbenAltFuerTests = false;
        }
    }

    /// <summary>
    /// Nur Hausdaecher bekommen Dachtextur (Weisung P12-616 Punkt 4): auch mit Ziegeln fuer alle keine Marke auf Baeumen und Deko
    /// am Haus, in allen Staenden. Gegenprobe: mit den Marken wie vor der Sperrliste bekommt der Baum am Zuhause Marken.
    /// </summary>
    private static List<string> BaumFunde()
    {
        var funde = new List<string>();
        foreach (var (name, stand) in AlleStaende.Value.Where((_, i) => i % 3 == 0))
        {
            var sz = Szene(stand);
            foreach (var haus in sz.Haeuser)
            {
                var netz = sz.HausNetz(haus);
                var raster = Dreiecke(netz).Where(d => d.Schicht >= 0).SelectMany(d => new[] { d.A, d.B, d.C })
                    .Select(p => (MathF.Round(p.X * 2000), MathF.Round(p.Y * 2000), MathF.Round(p.Z * 2000))).ToHashSet();
                for (var i = haus.StueckeVon; i < haus.StueckeBis; i++)
                {
                    if (Texturen.OhneTextur(sz.Stuecke[i].Name) && Grafik.Modell(sz.Stuecke[i].Name) is { } m)
                    {
                        var treffer = 0;
                        for (var k = 0; k + 2 < m.Ecken.Length; k += 3)
                        {
                            var p = Vector3.Transform(new Vector3(m.Ecken[k], m.Ecken[k + 1], m.Ecken[k + 2]), sz.Stuecke[i].Lage);
                            treffer += raster.Contains((MathF.Round(p.X * 2000), MathF.Round(p.Y * 2000), MathF.Round(p.Z * 2000))) ? 1 : 0;
                        }
                        if (treffer > 0)
                        {
                            funde.Add($"{name}: {haus.Id} {sz.Stuecke[i].Name} {treffer} Ecken mit Textur");
                        }
                    }
                }
            }
        }
        return funde;
    }

    [Fact]
    public void NurHausdaecher_BaeumeNie_GegenprobeOhneSperrliste()
    {
        StadtSzene.ZiegelFuerTests = true;
        try
        {
            var funde = BaumFunde();
            Assert.True(funde.Count == 0, string.Join("\n", funde.Take(40)));
            StadtSzene.TexturAlteMarkenFuerTests = true;
            Assert.NotEmpty(BaumFunde());
        }
        finally
        {
            StadtSzene.ZiegelFuerTests = false;
            StadtSzene.TexturAlteMarkenFuerTests = false;
        }
    }

    /// <summary>
    /// Weisung P12-1030 Punkt 3 (Nico: schraeger Sturz ueber der Tuer von Zuhause, auch im heutigen Spiel): an keiner Wand eines Hauses
    /// der aktiven Stadt (alle Haeuser jedes dritten Stands, mit allen Tueren) liegen zwei Dreiecke derselben Flaeche (gemeinsame Kante,
    /// gleiche Ebene, Farbe bis <see cref="Netz.FlaecheFarbAbstand"/>) mit verschiedener Textur nebeneinander; ihre gemeinsame
    /// Diagonale saehe sonst aus wie ein Keil. Gegenprobe: mit der Wand-Textur je Dreieck (bis S 0.83.0) hat Zuhause den Keil.
    /// </summary>
    private static List<string> WandKeile()
    {
        var funde = new List<string>();
        foreach (var (name, stand) in AlleStaende.Value.Where((_, i) => i % 3 == 0))
        {
            var sz = Szene(stand);
            foreach (var haus in sz.Haeuser)
            {
                var netz = sz.HausNetz(haus);
                var e = netz.EckenFeld.ToArray();
                var normalen = new Dictionary<int, Vector3>();
                var kanten = new Dictionary<((float, float, float), (float, float, float)), List<int>>();
                var dreiecke = Dreiecke(netz);
                var idx = netz.IndizesFeld.ToArray();
                for (var t = 0; t < dreiecke.Count; t++)
                {
                    var d = dreiecke[t];
                    if (MathF.Abs(d.Ny) >= 0.3f)
                    {
                        continue;
                    }
                    var i0 = (int)idx[t * 3] * Netz.Zahlen;
                    normalen[t] = new Vector3(e[i0 + 3], e[i0 + 4], e[i0 + 5]);
                    var r = new[] { d.A, d.B, d.C }.Select(p => (MathF.Round(p.X * 1e4f), MathF.Round(p.Y * 1e4f), MathF.Round(p.Z * 1e4f))).ToArray();
                    for (var k = 0; k < 3; k++)
                    {
                        var (a, b) = (r[k], r[(k + 1) % 3]);
                        var kante = a.CompareTo(b) <= 0 ? (a, b) : (b, a);
                        if (!kanten.TryGetValue(kante, out var l))
                        {
                            kanten[kante] = l = [];
                        }
                        l.Add(t);
                    }
                }
                var gemeldet = new HashSet<(int, int)>();
                foreach (var l in kanten.Values)
                {
                    for (var x = 0; x < l.Count; x++)
                    {
                        for (var y = x + 1; y < l.Count; y++)
                        {
                            var (u, v) = (dreiecke[l[x]], dreiecke[l[y]]);
                            if (Vector3.Dot(normalen[l[x]], normalen[l[y]]) > 0.999f && Vector3.Distance(u.Farbe, v.Farbe) <= Netz.FlaecheFarbAbstand
                                && u.Schicht != v.Schicht && gemeldet.Add((l[x], l[y])))
                            {
                                funde.Add($"{name}: {haus.Id} Dreiecke {l[x]}/{l[y]} Schicht {u.Schicht}/{v.Schicht} Farbe {u.Farbe}/{v.Farbe} bei {u.A}");
                            }
                        }
                    }
                }
            }
        }
        return funde;
    }

    [Fact]
    public void Waende_KeinKeil_GleicheFlaecheGleicheTextur_GegenprobeJeDreieck()
    {
        var funde = WandKeile();
        Assert.True(funde.Count == 0, $"{funde.Count} Funde:\n" + string.Join("\n", funde.Take(40)));
        Netz.WandJeDreieckFuerTests = true;
        try
        {
            var alt = WandKeile();
            Assert.True(alt.Any(f => f.Contains(": zuhause", StringComparison.Ordinal)), $"{alt.Count} Funde:\n" + string.Join("\n", alt.Take(40)));
        }
        finally
        {
            Netz.WandJeDreieckFuerTests = false;
        }
    }
}
