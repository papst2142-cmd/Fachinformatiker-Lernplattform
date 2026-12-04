using System.Collections;
using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.51.0 (Weisungen P12-633 bis P12-635, Nico-Funde Tueren): Nicos Stadt 1 (aktive Fassung, nicht stadt.json und nicht
/// Fassung 0 wie <c>StadtTuerenTests</c>), jeder Ort in jeder Stufe des Spielstands: die gezeichnete Tuer sitzt seitlich hoechstens
/// 0,02 neben Nicos Tuerpunkt, ganz auf der Wand (nie ueber einer Ecke) und neben ihr ist keine zweite Tuer und kein Fenster im
/// Tuerrahmen zu sehen. Ausnahme nur, wo die Wand einer Stufe kuerzer ist als dort, wo Nico die Tuer gesetzt hat (Gewerbehof vor
/// Stufe 2): dann rueckt die Tuer nur so weit, dass sie ganz auf der Wand sitzt (<see cref="StadtTueren.EckRand"/>).
/// Gegenproben: wie bis A 1.50.0 (Tuer ueber der Ecke, zweite Tuer und Fenster im Rahmen sichtbar).
/// </summary>
public class TuerenNicoStadtTests
{
    private const float Grenze = 0.02f;

    /// <summary>Alle Stufen, die das Aussehen eines Orts aendern (Wohnungen, Firma 1 bis 5, Filiale, Rechenzentrum, Bahnhof).</summary>
    public static readonly IReadOnlyList<(string Name, string Wohnung, long Stufe, long Filiale, bool Farm, bool Abnahme)> Stufen = StufenListe();

    private static List<(string, string, long, long, bool, bool)> StufenListe()
    {
        var liste = new List<(string, string, long, long, bool, bool)>();
        foreach (var w in new[] { "apartment", "zweizimmer", "altbau", "loft" })
        {
            liste.Add(("vor der Firma, " + w, w, 0, 0, false, false));
        }
        for (var s = 1; s <= 5; s++)
        {
            liste.Add(($"Firma Stufe {s}", "apartment", s, 0, false, false));
        }
        liste.Add(("Filiale 1", "apartment", 5, 1, false, false));
        liste.Add(("Filiale 2, Rechenzentrum, Bahnhof neu", "apartment", 5, 2, true, true));
        return liste;
    }

    private static readonly Lazy<Stadt> NicoStadt = new(() =>
    {
        var f = AktiveFassung.Laden(n => File.Exists(Path.Combine(Pfade.Wurzel, n)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, n)) : null);
        return f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt));
    });

    /// <summary>Spielstand einer Stufe (alle Aufgaben geloest, damit alle Orte da sind).</summary>
    public static Spielstand Stand((string Name, string Wohnung, long Stufe, long Filiale, bool Farm, bool Abnahme) s)
    {
        var ablauf = new Spielablauf(SpielInhaltTests.Inhalt);
        ablauf.Profil("Probe", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
        var st = ablauf.Stand;
        st.TageFertig = 200;
        st.Wohnung = s.Wohnung;
        if (s.Stufe > 0)
        {
            st.Firma = new PyObjekt { { "stufe", s.Stufe }, { "name", "Probe" }, { "tag", 1L } };
            if (s.Filiale > 0)
            {
                st.Zweigstelle = new PyObjekt { { "stufe", s.Filiale } };
            }
            if (s.Farm)
            {
                st.FarmFrei = 1L;
                st.Farm = new PyObjekt { { "fertig", true } };
            }
        }
        if (s.Abnahme)
        {
            st.Geloest.Add("abnahme-talheim-nord");
        }
        foreach (var a in SpielDaten.Liste(st.Inhalt["aufgaben"]))
        {
            st.Geloest.Add(SpielDaten.Objekt(a)["id"]);
        }
        return st;
    }

    /// <summary>Nicos Tuerpunkt eines Orts (erster Punkt des Wegs in seiner Stadt-Datei).</summary>
    public static Vector2? NicoPunkt(Stadt stadt, string ort)
    {
        var z = stadt.Zugaenge;
        if (!Py.Hat(z, ort) || z[ort] is not PyObjekt o || o["weg"] is not IList w || w.Count == 0 || w[0] is not IList p)
        {
            return null;
        }
        return new Vector2(Convert.ToSingle(p[0], CultureInfo.InvariantCulture), Convert.ToSingle(p[1], CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Alle Funde einer Szene: Tuer seitlich neben Nicos Punkt, Tuer nicht ganz auf der Wand, zweite Tuer oder Fenster im
    /// Rahmen neben der gezeichneten Tuer sichtbar. Leere Liste = alles richtig.
    /// </summary>
    public static List<string> Funde(Stadt stadt, StadtSzene sz, string stufe, out int geprueft)
    {
        var funde = new List<string>();
        geprueft = 0;
        foreach (var t in sz.Tueren)
        {
            if (NicoPunkt(stadt, t.Ort) is not { } nico)
            {
                continue;
            }
            geprueft++;
            var an = t.Windfang ? t.AnWand : t.Mitte;
            var quer = new Vector2(-t.Aussen.Y, t.Aussen.X);
            var seitlich = Vector2.Dot(nico - an, quer);
            var inv = CultureInfo.InvariantCulture;
            // Wand der Stufe unter der Tuer: Block des Orts, dessen Seite durch die Tuer geht
            (float Von, float Bis)? wand = null;
            if (sz.OrtBloecke.TryGetValue(t.Ort, out var bloecke))
            {
                // Seite eines Blocks, die nach aussen zeigt und der Tuer am naechsten liegt (Tuer seitlich auf ihr)
                var best = 0.3f;
                foreach (var b in bloecke)
                {
                    var laengsX = MathF.Abs(t.Aussen.Y) > 0.9f;
                    var (v, bis, q) = laengsX ? ((float)b.X1, (float)b.X2, an.X) : ((float)b.Z1, (float)b.Z2, an.Y);
                    var seite = laengsX ? (t.Aussen.Y > 0 ? (float)b.Z2 : (float)b.Z1) : (t.Aussen.X > 0 ? (float)b.X2 : (float)b.X1);
                    var abstand = MathF.Abs(seite - (laengsX ? an.Y : an.X));
                    if (abstand < best && q >= v - Grenze && q <= bis + Grenze)
                    {
                        best = abstand;
                        wand = (v - q, bis - q);
                    }
                }
            }
            if (wand is not { } wd)
            {
                // Tuer an einem Vorbau des Modells (Windfang u. a.): nur die Lage zu Nicos Punkt zaehlt
                if (MathF.Abs(seitlich) > Grenze)
                {
                    funde.Add(string.Create(inv, $"{stufe}: {t.Ort} seitlich {seitlich:F3} neben Nicos Tuer (ohne Wand)"));
                }
            }
            else
            {
                var rand = MathF.Min(-wd.Von, wd.Bis);
                var soll = MathF.Min(StadtTueren.EckRand, (wd.Bis - wd.Von) / 2);
                if (rand < soll - Grenze)
                {
                    funde.Add(string.Create(inv, $"{stufe}: {t.Ort} nicht ganz auf der Wand (Mitte {rand:F2} vom Wandende, Wand {wd.Von:F2}..{wd.Bis:F2})"));
                }
                // Nicos Punkt liegt naeher an der Ecke als der Rand: die Tuer rueckt genau bis zum Rand, sonst steht sie auf Nicos Punkt
                // Wand in Weltachse (X bzw. Z) relativ zur Tuer, Nicos Punkt ebenso
                var nicoAchse = MathF.Abs(t.Aussen.Y) > 0.9f ? nico.X - an.X : nico.Y - an.Y;
                var nicoRand = MathF.Min(nicoAchse - wd.Von, wd.Bis - nicoAchse);
                var erlaubt = nicoRand < soll ? MathF.Abs(soll - nicoRand) + Grenze : Grenze;
                if (MathF.Abs(seitlich) > erlaubt)
                {
                    funde.Add(string.Create(inv, $"{stufe}: {t.Ort} seitlich {seitlich:F3} neben Nicos Tuer (erlaubt {erlaubt:F3}, Wand {wd.Von:F2}..{wd.Bis:F2})"));
                }
            }
            // Weisung P12-639 Punkt 4: der Weg (Belag wie alle Wege) trifft die Tuer mittig
            var ende = sz.Streifen.Where(w => w.Breite <= StadtSzene.WegBreite + 0.01f && w.Punkte.Count >= 2)
                .SelectMany(w => new[] { w.Punkte[0], w.Punkte[^1] })
                .Concat(sz.Teile.Where(p => p.Art == TeilArt.Band && p.Y2 <= StadtSzene.WegBreite + 0.01f).SelectMany(p => new[] { new Vector2(p.X1, p.Z1), new Vector2(p.X2, p.Z2) }))
                .Where(e => Vector2.Distance(e, t.Mitte) <= 1f)
                .OrderBy(e => Vector2.Distance(e, t.Mitte)).Cast<Vector2?>().FirstOrDefault();
            if (ende is not { } en || MathF.Abs(Vector2.Dot(en - t.Mitte, quer)) > Grenze)
            {
                funde.Add(string.Create(inv, $"{stufe}: {t.Ort} Weg trifft die Tuer nicht mittig ({(ende is { } e2 ? Vector2.Dot(e2 - t.Mitte, quer) : float.NaN):F3})"));
            }
            funde.AddRange(ZweiteTuer(sz, t, an).Select(f => $"{stufe}: {t.Ort} {f}"));
            funde.AddRange(FensterImRahmen(sz, t, an).Select(f => $"{stufe}: {t.Ort} {f}"));
        }
        return funde;
    }

    /// <summary>Modell-Tueren und Fenster im Rahmen neben der gezeichneten Tuer, die man von vorn sieht (nicht in Wandfarbe, nicht abgedeckt).</summary>
    private static IEnumerable<string> ZweiteTuer(StadtSzene sz, StadtTuer t, Vector2 an)
    {
        var h = sz.Haeuser.FirstOrDefault(x => x.Id == t.Ort || x.Id.StartsWith(t.Ort + "#", StringComparison.Ordinal));
        // nur an selbst gezeichneten Tueren: eine benutzte Modell-Tuer gehoert samt ihren Fluegeln und Nebeneingaengen zum Modell
        if (h is null || t.Modell)
        {
            yield break;
        }
        var quer = new Vector2(-t.Aussen.Y, t.Aussen.X);
        var halbTuer = StadtSzene.TuerBreite / 2;
        foreach (var m in StadtTueren.ModellTueren(sz.Stuecke, h.StueckeVon, h.StueckeBis, i => sz.Grafik?.Modell(sz.Stuecke[i].Name), an, t.Aussen, oben: StadtTueren.TuerenWegOben))
        {
            // die Tuer, die selbst die gezeichnete ist (Modell-Tuer), und Tueren weiter weg als NebenTuerWeite zaehlen nicht
            if ((m.A2 > -halbTuer - Grenze && m.A1 < halbTuer + Grenze) || m.A2 < -StadtTueren.NebenTuerWeite || m.A1 > StadtTueren.NebenTuerWeite)
            {
                continue;
            }
            if (StadtTueren.InWandfarbe(sz.ModellAn(m.Stueck)!, sz.Stuecke[m.Stueck].Lage, m, an, t.Aussen))
            {
                continue;
            }
            var y = m.Oben / 2;
            var verdeckt = sz.Teile.Any(p => Davor(p, an, t.Aussen, m.Mitte, y, m.Tiefe));
            if (!verdeckt)
            {
                yield return string.Create(CultureInfo.InvariantCulture, $"zweite Tuer sichtbar bei {m.Mitte:F2} neben der Tuer");
            }
        }
    }

    /// <summary>Fenster (Glas ueber dem Boden), das der Rahmen der selbst gezeichneten Tuer seitlich anschneidet und das man von vorn sieht.</summary>
    private static IEnumerable<string> FensterImRahmen(StadtSzene sz, StadtTuer t, Vector2 an)
    {
        var h = sz.Haeuser.FirstOrDefault(x => x.Id == t.Ort || x.Id.StartsWith(t.Ort + "#", StringComparison.Ordinal));
        if (h is null || t.Modell || t.Windfang || sz.Grafik is null)
        {
            yield break;
        }
        var quer = new Vector2(-t.Aussen.Y, t.Aussen.X);
        var halb = (StadtSzene.TuerBreite / 2) + 0.05f;
        // Tueren des Modells neben der gezeichneten (deren Glas bleibt Glas, auch wenn ihr Rahmen in Wandfarbe ist)
        var modellTueren = StadtTueren.ModellTueren(sz.Stuecke, h.StueckeVon, h.StueckeBis, k => sz.Grafik.Modell(sz.Stuecke[k].Name), an, t.Aussen,
            oben: StadtTueren.TuerenWegOben).Where(m => m.A2 < -halb || m.A1 > halb).ToList();
        for (var i = h.StueckeVon; i < h.StueckeBis; i++)
        {
            if (sz.Grafik.Modell(sz.Stuecke[i].Name) is not { } gm)
            {
                continue;
            }
            for (var d = 0; d < gm.Dreiecke; d++)
            {
                // Glas des Modells, das auch gezeichnet noch Glas ist (TuerenWeg faerbt eine Modell-Tuer samt Glas in Wandfarbe)
                if (!StadtTueren.IstGlas(gm.Farbe(d)) || sz.ModellAn(i) is not { } gezeichnet || !StadtTueren.IstGlas(gezeichnet.Farbe(d)))
                {
                    continue;
                }
                var (a, b, c) = StadtTueren.Ecken(gm, d, sz.Stuecke[i].Lage);
                var ecken = new[] { a, b, c };
                var qs = ecken.Select(p => Vector2.Dot(new Vector2(p.X, p.Z) - an, quer)).ToArray();
                var ts = ecken.Select(p => -Vector2.Dot(new Vector2(p.X, p.Z) - an, t.Aussen)).ToArray();
                var unten = ecken.Min(p => p.Y);
                // flaches Glas dieser Fassade unter der Oberkante der Tuer: im Rahmen (nicht ganz in der Tuer, ueber dem Boden) oder
                // in einer Tuer des Modells daneben
                var imRahmen = unten > 0.08f && qs.Max() > -halb && qs.Min() < halb && !(qs.Min() >= -halb && qs.Max() <= halb);
                var inModellTuer = modellTueren.Any(m => qs.Min() >= m.A1 - 0.05f && qs.Max() <= m.A2 + 0.05f && unten < m.Oben);
                if (ts.Max() - ts.Min() > 0.02f || ts.Min() < -0.1f || ts.Max() > 0.5f || unten > t.Hoehe + 0.05f || !(imRahmen || inModellTuer))
                {
                    continue;
                }
                // Mitte des Glasdreiecks ausserhalb der Tuer: liegt eine Platte davor?
                var q = qs.Average();
                q = !imRahmen ? q : q < 0 ? MathF.Min(q, -halb - 0.01f) : MathF.Max(q, halb + 0.01f);
                var y = ecken.Average(p => p.Y);
                // von vorn gesehen: zuerst ein Pfeiler oder Vorbau des Modells davor? dann ist das Glas nicht zu sehen
                var vorn = an + (quer * q) + (t.Aussen * 2f);
                var erster = StadtTueren.Treffer(sz.Stuecke.Skip(h.StueckeVon).Take(h.StueckeBis - h.StueckeVon), sz.Grafik,
                    new Vector3(vorn.X, y, vorn.Y), new Vector3(-t.Aussen.X, 0, -t.Aussen.Y), 3f);
                if (erster is { } e && !StadtTueren.IstGlas(e.Farbe))
                {
                    continue;
                }
                if (!sz.Teile.Any(p => Davor(p, an, t.Aussen, q, y, ts.Average())))
                {
                    yield return string.Create(CultureInfo.InvariantCulture, $"{(imRahmen ? "Fenster im Tuerrahmen" : "Glas einer zweiten Tuer")} sichtbar bei {q:F2}");
                    yield break;
                }
            }
        }
    }

    /// <summary>Liegt die Platte <paramref name="p"/> vor der Stelle (seitlich <paramref name="q"/>, Hoehe <paramref name="y"/>, <paramref name="tiefe"/> hinter der Tuer)?</summary>
    private static bool Davor(Teil p, Vector2 an, Vector2 aussen, float q, float y, float tiefe)
    {
        if (p.Art != TeilArt.Quader || y < p.Y1 || y > p.Y2)
        {
            return false;
        }
        var quer = new Vector2(-aussen.Y, aussen.X);
        var ecken = new[] { new Vector2(p.X1, p.Z1), new Vector2(p.X2, p.Z1), new Vector2(p.X1, p.Z2), new Vector2(p.X2, p.Z2) }.Select(e => e - an).ToArray();
        var qs = ecken.Select(e => Vector2.Dot(e, quer)).ToArray();
        var vorne = ecken.Max(e => Vector2.Dot(e, aussen));
        return q >= qs.Min() - 0.01f && q <= qs.Max() + 0.01f && vorne >= -tiefe - 0.01f;
    }

    [Fact]
    public void JedeTuer_SitztWoNicoSieGesetztHat_InAllenStufen()
    {
        var stadt = NicoStadt.Value;
        var alle = new List<string>();
        var zahl = 0;
        foreach (var s in Stufen)
        {
            var sz = StadtSzene.Bauen(stadt, Stand(s), SpielGrafikTests.Bibliothek.Value);
            alle.AddRange(Funde(stadt, sz, s.Name, out var n));
            zahl += n;
        }
        // 11 Stufen, je Stufe alle Orte mit Tuer, zusammen 142 (feste Zahl: aendert sich nur mit Nicos Stadt)
        Assert.Equal(142, zahl);
        Assert.True(alle.Count == 0, string.Join("\n", alle));
    }

    [Fact]
    public void Gegenprobe_TuerUeberDerEcke_WieBisA150_WirdGefunden()
    {
        var stadt = NicoStadt.Value;
        StadtTueren.AufWandAltFuerTests = true;
        try
        {
            var sz = StadtSzene.Bauen(stadt, Stand(Stufen[4]), SpielGrafikTests.Bibliothek.Value);
            var funde = Funde(stadt, sz, Stufen[4].Name, out _);
            Assert.Contains(funde, f => f.Contains("gewerbehof nicht ganz auf der Wand", StringComparison.Ordinal));
        }
        finally
        {
            StadtTueren.AufWandAltFuerTests = false;
        }
    }

    [Fact]
    public void Gegenprobe_WegNebenDerTuer_WieBisA150_WirdGefunden()
    {
        var stadt = NicoStadt.Value;
        StadtSzene.WegZurTuerAltFuerTests = true;
        try
        {
            var sz = StadtSzene.Bauen(stadt, Stand(Stufen[4]), SpielGrafikTests.Bibliothek.Value);
            var funde = Funde(stadt, sz, Stufen[4].Name, out _);
            Assert.Contains(funde, f => f.Contains("gewerbehof Weg trifft die Tuer nicht mittig", StringComparison.Ordinal));
        }
        finally
        {
            StadtSzene.WegZurTuerAltFuerTests = false;
        }
    }

    [Fact]
    public void Gegenprobe_ZweiteTuer_WieBisA150_WirdGefunden()
    {
        var stadt = NicoStadt.Value;
        StadtTueren.AbdeckenAltFuerTests = true;
        StadtTueren.TuerenWegAltFuerTests = true;
        try
        {
            var funde = Stufen.SelectMany(st => Funde(stadt, StadtSzene.Bauen(stadt, Stand(st), SpielGrafikTests.Bibliothek.Value), st.Name, out _)).ToList();
            Assert.Contains(funde, f => f.Contains("zuhause Glas einer zweiten Tuer sichtbar", StringComparison.Ordinal));
        }
        finally
        {
            StadtTueren.AbdeckenAltFuerTests = false;
            StadtTueren.TuerenWegAltFuerTests = false;
        }
    }
}
