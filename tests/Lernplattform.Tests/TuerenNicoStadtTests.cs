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
                if (MathF.Abs(seitlich) > erlaubt && !Versetzt.Any(v => v.Stufe == stufe && v.Ort == t.Ort && MathF.Abs(v.Seitlich - seitlich) <= Grenze))
                {
                    var ecke = Sicht.Fuer(sz, t) is { } si ? string.Create(inv, $", Fassade {-si.Ende(-1f):F2}..{si.Ende(1f):F2}") : "";
                    funde.Add(string.Create(inv, $"{stufe}: {t.Ort} seitlich {seitlich:F3} neben Nicos Tuer (erlaubt {erlaubt:F3}, Wand {wd.Von:F2}..{wd.Bis:F2}{ecke})"));
                }
            }
            // Weisung P12-639 Punkt 4: der Weg (Belag wie alle Wege) trifft die Tuer mittig
            var ende = WegStuecke(sz).SelectMany(w => new[] { w.A, w.B })
                .Where(e => Vector2.Distance(e, t.Mitte) <= 1f)
                .OrderBy(e => Vector2.Distance(e, t.Mitte)).Cast<Vector2?>().FirstOrDefault();
            if (ende is not { } en || MathF.Abs(Vector2.Dot(en - t.Mitte, quer)) > Grenze)
            {
                funde.Add(string.Create(inv, $"{stufe}: {t.Ort} Weg trifft die Tuer nicht mittig ({(ende is { } e2 ? Vector2.Dot(e2 - t.Mitte, quer) : float.NaN):F3})"));
            }
            funde.AddRange(TuerfeldFunde(sz, t).Select(f => $"{stufe}: {t.Ort} {f}"));
            funde.AddRange(WegDavorFunde(sz, t).Select(f => $"{stufe}: {t.Ort} {f}"));
            funde.AddRange(ZweiteTuer(sz, t, an).Select(f => $"{stufe}: {t.Ort} {f}"));
            funde.AddRange(FensterImRahmen(sz, t, an).Select(f => $"{stufe}: {t.Ort} {f}"));
        }
        return funde;
    }

    /// <summary>Weisung P12-640: so weit steht der Rahmen jeder Tuer mindestens von der Hausecke.</summary>
    public const float EckAbstand = 0.15f;

    /// <summary>
    /// Weisung P12-640 (Chat-Funde Filiale 1 und 2, Zuhause Zweizimmer und Loft): von vorn gesehen ist im Tuerfeld (Tuer samt Rahmen,
    /// 0,15 daneben und darueber) nur die eigene Tuer, eine Platte oder glatte Fassade zu sehen; keine Teile einer Modell-Tuer
    /// (Fluegel, Rahmen, Griff, Glas, Tuerloch, Oberlicht) und kein angeschnittener Fensterrahmen. In der Tuer selbst liegt nichts
    /// vom Modell davor (Griff, Keile). Gilt fuer jede selbst gezeichnete Tuer (eine Modell-Tuer ist die Tuer des Modells).
    /// Eigene Abtastung des Tests (nicht die des Spiels): Strahlen von vorn auf die Dreiecke des Hauses und alle Kaesten.
    /// </summary>
    public static IEnumerable<string> TuerfeldFunde(StadtSzene sz, StadtTuer t)
    {
        if (Sicht.Fuer(sz, t) is not { } sicht)
        {
            yield break;
        }
        var fassade = sicht.Fassade;
        bool Glatt(float vor) => MathF.Abs(vor - fassade) <= 0.013f;
        (float Vor, bool Kasten)? Blick(float q, float y) => sicht.Blick(q, y);
        var inv = CultureInfo.InvariantCulture;
        var (links, rechts) = (sicht.Ende(-1f), sicht.Ende(1f));
        var halbR = StadtTueren.HalbRahmen;
        if (MathF.Min(links, rechts) - halbR < EckAbstand - 0.015f && links + rechts >= 2 * (halbR + EckAbstand))
        {
            yield return string.Create(inv, $"Tuer an der Hausecke (Rahmen {MathF.Min(links, rechts) - halbR:F2} vom Ende der Fassade, Fassade {-links:F2}..{rechts:F2})");
        }
        if (t.Modell)
        {
            // Chat-Fund Filiale Stufe 1 (schwarze Keile, Griff ueber dem Tuerblatt): die benutzte Tuer des Modells ist mit dem Haus
            // gedehnt (breiter als 0,4; Kenney-Tueren sonst 0,29 bis 0,34)
            var h = StadtTueren.HausVon(sz, t)!;
            var gedehnt = StadtTueren.ModellTueren(sz.Stuecke, h.StueckeVon, h.StueckeBis, i => sz.Grafik!.Modell(sz.Stuecke[i].Name), t.Mitte, t.Aussen, weite: 0.8f, tief: 0.6f)
                .Where(m => MathF.Abs(m.Mitte) <= 0.05f && m.A2 - m.A1 > 0.4f).ToList();
            if (gedehnt.Count > 0)
            {
                yield return string.Create(inv, $"gedehnte Modell-Tuer (Breite {gedehnt[0].A2 - gedehnt[0].A1:F2}, Keile neben dem Tuerblatt)");
            }
            yield break;
        }
        // Sockel: Band unten 1,2 neben der Tuer, das nicht auf der Fassade liegt
        var sockel = 0f;
        foreach (var q in new[] { -1.2f, 1.2f })
        {
            if (Blick(q, 0.01f) is { } u && !Glatt(u.Vor))
            {
                for (var y = 0.03f; y <= 0.3f; y += 0.01f)
                {
                    if (Blick(q, y) is { } b && Glatt(b.Vor))
                    {
                        sockel = MathF.Max(sockel, y);
                        break;
                    }
                }
            }
        }
        var halb = StadtTueren.HalbRahmen;
        // Gesims oder Traufe ueber der Tuer: ein Band in gleicher Tiefe ueber die ganze Fassade (gehoert zum Haus, nicht zu einer Tuer).
        // A 1.52.0 (P12-665 Kaufhaus, Nico 06.12.2026 Karte „Ja, Test so anpassen“): ein eigener Kasten davor (Vordach ueber der Tuer)
        // verdeckt das Band, er unterbricht es nicht
        bool Gesims(float y, float vor)
        {
            for (var q = -links + 0.01f; q <= rechts - 0.01f; q += 0.05f)
            {
                if (Blick(q, y) is not { } g || (!g.Kasten && MathF.Abs(g.Vor - vor) > 0.013f))
                {
                    return false;
                }
            }
            return y > t.Hoehe;
        }
        string? fund = null;
        for (var y = MathF.Max(sockel + 0.02f, 0.04f); y <= t.Hoehe + 0.05f + 0.15f && fund is null; y += 0.02f)
        {
            for (var q = -halb - 0.15f; q <= halb + 0.15f + 0.0001f && fund is null; q += 0.02f)
            {
                // jenseits der Hausecke ist nichts mehr von diesem Haus (die Ecke selbst prueft "Tuer an der Hausecke")
                if (q <= -links + 0.005f || q >= rechts - 0.005f)
                {
                    continue;
                }
                var inTuer = MathF.Abs(q) < halb - 0.005f && y < t.Hoehe + 0.045f;
                var b = Blick(q, y);
                if (inTuer)
                {
                    if (b is not { Kasten: true })
                    {
                        fund = string.Create(inv, $"Teil des Modells vor der Tuer (Griff, Fluegel) bei {q:F2}/{y:F2}");
                    }
                }
                else if (MathF.Abs(q) > halb + 0.005f || y > t.Hoehe + 0.055f)
                {
                    // daneben: eigener Kasten, glatte Fassade oder etwas weit davor (Pfeiler, Vordach)
                    // ueber der Tuer ohne Treffer: Himmel an der Traufe oder Ecke des Hauses; mehr als EndeTiefe hinter der Fassade: ein
                    // anderes Haus dahinter (kein Teil einer Tuer; ein Tuerloch liegt hoechstens 0,48 tief)
                    if (b is not { } bb ? y <= t.Hoehe
                        : !bb.Kasten && !Glatt(bb.Vor) && bb.Vor < fassade + Tuerfeld.WeitVor && bb.Vor > fassade - Tuerfeld.EndeTiefe && !Gesims(y, bb.Vor))
                    {
                        fund = string.Create(inv, $"Teil einer Modell-Tuer neben der Tuer sichtbar (Rahmen, Loch, Glas) bei {q:F2}/{y:F2}");
                    }
                }
            }
        }
        if (fund is not null)
        {
            yield return fund;
        }
    }

    /// <summary>Eigene Abtastung des Tests: Strahlen von vorn auf die Dreiecke des Hauses (wie gezeichnet) und alle Kaesten nahe der Tuer.</summary>
    internal sealed class Sicht
    {
        private readonly StadtTuer _t;
        private readonly List<(Vector3 A, Vector3 B, Vector3 C)> _dreiecke = [];
        private readonly List<Teil> _kaesten;

        public float Fassade { get; private set; }

        /// <summary>Haeufigste Tiefe nur des Modells (ohne Platten) auf Tuerhoehe.</summary>
        public float ModellFassade { get; private set; }

        private Sicht(StadtSzene sz, StadtTuer t, StadtHaus h)
        {
            _t = t;
            for (var i = h.StueckeVon; i < h.StueckeBis; i++)
            {
                if (sz.ModellAn(i) is not { } gm)
                {
                    continue;
                }
                for (var d = 0; d < gm.Dreiecke; d++)
                {
                    var (a, b, c) = StadtTueren.Ecken(gm, d, sz.Stuecke[i].Lage);
                    var m = (a + b + c) / 3;
                    if (Vector2.Distance(new Vector2(m.X, m.Z), t.Mitte) < 4f)
                    {
                        _dreiecke.Add((a, b, c));
                    }
                }
            }
            _kaesten = [.. sz.Teile.Where(p => p.Art == TeilArt.Quader && MathF.Abs(((p.X1 + p.X2) / 2) - t.Mitte.X) < 3f && MathF.Abs(((p.Z1 + p.Z2) / 2) - t.Mitte.Y) < 3f)];
        }

        /// <summary>Abtastung um eine Tuer (nicht Windfang), null ohne Haus oder ohne Fassade.</summary>
        public static Sicht? Fuer(StadtSzene sz, StadtTuer t)
        {
            if (t.Windfang || sz.Grafik is null || StadtTueren.HausVon(sz, t) is not { } h)
            {
                return null;
            }
            var s = new Sicht(sz, t, h);
            // Fassade: haeufigste Tiefe auf Tuerhoehe 1,5 zu beiden Seiten (Modell oder Platte des Tuerfelds)
            var tiefen = new Dictionary<int, int>();
            for (var q = -1.5f; q <= 1.5f; q += 0.05f)
            {
                if (s.Blick(q, t.Hoehe * 0.6f) is { } b)
                {
                    tiefen[(int)MathF.Round(b.Vor * 100)] = tiefen.GetValueOrDefault((int)MathF.Round(b.Vor * 100)) + 1;
                }
            }
            if (tiefen.Count == 0)
            {
                return null;
            }
            s.Fassade = tiefen.OrderByDescending(k => k.Value).ThenBy(k => k.Key).First().Key / 100f;
            var modell = new Dictionary<int, int>();
            for (var q = -1.5f; q <= 1.5f; q += 0.05f)
            {
                if (s.Blick(q, t.Hoehe * 0.6f, mitKaesten: false) is { } b)
                {
                    modell[(int)MathF.Round(b.Vor * 100)] = modell.GetValueOrDefault((int)MathF.Round(b.Vor * 100)) + 1;
                }
            }
            s.ModellFassade = modell.Count > 0 ? modell.OrderByDescending(k => k.Value).ThenByDescending(k => k.Key).First().Key / 100f : s.Fassade;
            return s;
        }

        /// <summary>Erster Treffer von vorn an (q, y): wie weit vor der Tuer (positiv = davor) und ob ein eigener Kasten (Tuer, Platte).</summary>
        public (float Vor, bool Kasten)? Blick(float q, float y) => Blick(q, y, true);

        public (float Vor, bool Kasten)? Blick(float q, float y, bool mitKaesten)
        {
            var quer = new Vector2(-_t.Aussen.Y, _t.Aussen.X);
            var start = new Vector3(_t.Mitte.X + (quer.X * q) + (_t.Aussen.X * 2f), y, _t.Mitte.Y + (quer.Y * q) + (_t.Aussen.Y * 2f));
            var r = new Vector3(-_t.Aussen.X, 0, -_t.Aussen.Y);
            (float, bool)? best = null;
            foreach (var (a, b, c) in _dreiecke)
            {
                if (Strahl(start, r, a, b, c) is { } tt && tt <= 4f && (best is null || tt < best.Value.Item1))
                {
                    best = (tt, false);
                }
            }
            foreach (var p in mitKaesten ? _kaesten : [])
            {
                if (Kasten(start, r, p) is { } tt && tt <= 4f && (best is null || tt < best.Value.Item1 - 0.0005f))
                {
                    best = (tt, true);
                }
            }
            return best is { } bb ? (2f - bb.Item1, bb.Item2) : null;
        }

        /// <summary>Ende der sichtbaren Fassade zur Seite r (+1/-1): auf 0,3 und 0,6 der Tuerhoehe nichts mehr bis 0,6 vor oder hinter ihr.</summary>
        public float Ende(float r)
        {
            // nur das Modell: Ende, wo nichts bis 0,6 hinter seiner Fassade liegt oder etwas mehr als WeitVor davor steht (Pfeiler)
            bool AnFassade(float q, float y) => Blick(q, y, mitKaesten: false) is { } e && e.Vor >= ModellFassade - 0.6f && e.Vor <= ModellFassade + Tuerfeld.WeitVor;
            for (var s = 0f; s <= 3f; s += 0.01f)
            {
                if (!AnFassade(r * s, _t.Hoehe * 0.3f) && !AnFassade(r * s, _t.Hoehe * 0.6f))
                {
                    return s;
                }
            }
            return 3f;
        }
    }

    /// <summary>
    /// Weisung P12-640: Tueren, die von Nicos Punkt weggerueckt sind, weil dort keine glatte Wand ist (Schaufenster, Saeule,
    /// Fensterrahmen, Hausecke; <see cref="Tuerfeld.Stelle"/>), oder die auf eine Tuer des Modells daneben gerueckt sind. Feste Tabelle
    /// (Stufe, Ort, seitlich zu Nicos Punkt): jede Aenderung faellt auf.
    /// </summary>
    public static readonly IReadOnlyList<(string Stufe, string Ort, float Seitlich)> Versetzt =
    [
        // Talheim Nord: Tuer des Modells 0,07 an der Hausecke, eigene Tuer 0,1 davon weg; Kaufhaus: Hausecke (Chat-Fund);
        // Zuhause Zweizimmer: Saeule vor der Tuer (Chat-Fund); Gewerbehof Stufe 1: kleineres Haus, Ecke (Chat-Fund, P12-639);
        // Filiale Stufe 2: Glas-Doppeltuer des Modells (Chat-Fund)
        ("vor der Firma, apartment", "talheim_nord", -0.10f),
        ("vor der Firma, apartment", "kaufhaus", 0.06f),
        ("vor der Firma, zweizimmer", "talheim_nord", -0.10f),
        ("vor der Firma, zweizimmer", "zuhause", 0.24f),
        ("vor der Firma, zweizimmer", "kaufhaus", 0.06f),
        ("vor der Firma, altbau", "talheim_nord", -0.10f),
        ("vor der Firma, altbau", "kaufhaus", 0.06f),
        ("vor der Firma, loft", "talheim_nord", -0.10f),
        ("vor der Firma, loft", "kaufhaus", 0.06f),
        ("Firma Stufe 1", "gewerbehof", -0.43f),
        ("Firma Stufe 1", "talheim_nord", -0.10f),
        ("Firma Stufe 1", "kaufhaus", 0.06f),
        ("Firma Stufe 2", "talheim_nord", -0.10f),
        ("Firma Stufe 2", "kaufhaus", 0.06f),
        ("Firma Stufe 3", "talheim_nord", -0.10f),
        ("Firma Stufe 3", "kaufhaus", 0.06f),
        ("Firma Stufe 4", "talheim_nord", -0.10f),
        ("Firma Stufe 4", "kaufhaus", 0.06f),
        ("Firma Stufe 5", "talheim_nord", -0.10f),
        ("Firma Stufe 5", "kaufhaus", 0.06f),
        ("Filiale 1", "talheim_nord", -0.10f),
        ("Filiale 1", "kaufhaus", 0.06f),
        ("Filiale 2, Rechenzentrum, Bahnhof neu", "talheim_nord", -0.10f),
        ("Filiale 2, Rechenzentrum, Bahnhof neu", "kaufhaus", 0.06f),
        // Filiale Stufe 2: Nicos Punkt liegt im Schaufenster (Glasfront, keine Wand); die Glas-Doppeltuer des Modells ist die Tuer
        ("Filiale 2, Rechenzentrum, Bahnhof neu", "filiale", -0.75f),
    ];

    /// <summary>
    /// Weisung P12-640 (Chat-Fund Talheim, Betriebswerkstatt: Stufe im Gras, kein Weg vor der Tuer; Abnahmesatz „ein Weg fuehrt mittig auf
    /// sie zu“): (1) ein Wegstueck setzt mittig an der Tuer an (beide Enden hoechstens 0,02 seitlich, eines hoechstens 0,03 vor der Tuer,
    /// das andere weiter draussen); (2) die Achse vor der Tuer ist von der Tuer bis <see cref="StadtSzene.WegVorTuer"/> hinaus gepflastert
    /// (jeder Punkt alle 0,05 liegt mindestens 0,02 innerhalb eines Wegs). Nicos Wege biegen an Talheim, Betriebswerkstatt und Birkenhain
    /// 0,19 bis 0,36 vor der Tuer mit dem Radius der halben Wegbreite ab; die Kurve deckt die Achse weiter (ein gerades Stueck von 0,5
    /// darueber laege als zweite Flaeche auf gleicher Hoehe und flackerte, Abnahmesatz P12-627).
    /// </summary>
    public static IEnumerable<string> WegDavorFunde(StadtSzene sz, StadtTuer t)
    {
        var quer = new Vector2(-t.Aussen.Y, t.Aussen.X);
        var stuecke = WegStuecke(sz).ToList();
        var mittig = stuecke.Any(s =>
        {
            float va = Vector2.Dot(s.A - t.Mitte, t.Aussen), vb = Vector2.Dot(s.B - t.Mitte, t.Aussen);
            return MathF.Abs(Vector2.Dot(s.A - t.Mitte, quer)) <= Grenze && MathF.Abs(Vector2.Dot(s.B - t.Mitte, quer)) <= Grenze
                && MathF.Min(va, vb) <= 0.03f && MathF.Max(va, vb) > Grenze;
        });
        if (!mittig)
        {
            yield return "Tuer ohne Weg davor (kein Wegstueck setzt mittig an der Tuer an)";
            yield break;
        }
        for (var v = Grenze; v <= StadtSzene.WegVorTuer + 1e-4f; v += 0.05f)
        {
            var q = t.Mitte + (t.Aussen * v);
            if (!stuecke.Any(s => Kurve.AbstandStrecke(q, s.A, s.B) <= (StadtSzene.WegBreite / 2) - Grenze))
            {
                yield return string.Create(CultureInfo.InvariantCulture, $"Tuer ohne Weg davor ({v:F2} vor der Tuer kein Pflaster)");
                yield break;
            }
        }
    }

    /// <summary>
    /// Mittellinien der Wegstuecke (Breite bis zur Wegbreite): Baender (an beiden Enden um die halbe Breite verlaengert, Linie,
    /// darum zurueckgerechnet) und jede Strecke jedes Streifens.
    /// </summary>
    private static IEnumerable<(Vector2 A, Vector2 B)> WegStuecke(StadtSzene sz) =>
        sz.Teile.Where(p => p.Art == TeilArt.Band && p.Y2 <= StadtSzene.WegBreite + 0.01f)
            .Select(p => (A: new Vector2(p.X1, p.Z1), B: new Vector2(p.X2, p.Z2), H: p.Y2 / 2))
            .Where(p => Vector2.Distance(p.A, p.B) > 2 * p.H)
            .Select(p => (p.A + (Vector2.Normalize(p.B - p.A) * p.H), p.B - (Vector2.Normalize(p.B - p.A) * p.H)))
            .Concat(sz.Streifen.Where(w => w.Breite <= StadtSzene.WegBreite + 0.01f && w.Punkte.Count >= 2)
                .SelectMany(w => w.Punkte.Zip(w.Punkte.Skip(1))));

    private static float? Strahl(Vector3 s, Vector3 r, Vector3 a, Vector3 b, Vector3 c)
    {
        var k1 = b - a;
        var k2 = c - a;
        var pv = Vector3.Cross(r, k2);
        var det = Vector3.Dot(k1, pv);
        if (MathF.Abs(det) < 1e-9f)
        {
            return null;
        }
        var tv = s - a;
        var u = Vector3.Dot(tv, pv) / det;
        if (u < 0 || u > 1)
        {
            return null;
        }
        var qv = Vector3.Cross(tv, k1);
        var v = Vector3.Dot(r, qv) / det;
        if (v < 0 || u + v > 1)
        {
            return null;
        }
        var t = Vector3.Dot(k2, qv) / det;
        return t >= 0 ? t : null;
    }

    private static float? Kasten(Vector3 s, Vector3 r, Teil p)
    {
        float t1 = 0, t2 = float.MaxValue;
        foreach (var (o, d, lo, hi) in new[] { (s.X, r.X, p.X1, p.X2), (s.Y, r.Y, p.Y1, p.Y2), (s.Z, r.Z, p.Z1, p.Z2) })
        {
            if (MathF.Abs(d) < 1e-9f)
            {
                if (o < lo || o > hi)
                {
                    return null;
                }
                continue;
            }
            var a = (lo - o) / d;
            var b = (hi - o) / d;
            if (a > b)
            {
                (a, b) = (b, a);
            }
            t1 = MathF.Max(t1, a);
            t2 = MathF.Min(t2, b);
            if (t1 > t2)
            {
                return null;
            }
        }
        return t1;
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

    /// <summary>
    /// Weisung P12-645 Punkt 1 (Nico „Ja, genau eine Tuer“): an jedem Haus mit Tuer ist ausser der gezeichneten Tuer keine Tuer des
    /// Modells zu sehen, vorn auf der ganzen Breite und an beiden Seiten (Rueckseite bleibt). Gesucht wie <see cref="StadtTueren.TuerenWeg"/>
    /// (dunkles Rechteck am Boden, bis <see cref="StadtTueren.TuerenWegOben"/> hoch), vorn bis zur Hausmitte, seitlich ueber die ganze Tiefe.
    /// </summary>
    public static List<string> WeitereTuerFunde(StadtSzene sz, string stufe)
    {
        var funde = new List<string>();
        var inv = CultureInfo.InvariantCulture;
        foreach (var t in sz.Tueren)
        {
            if (StadtTueren.HausVon(sz, t) is not { } h || h.StueckeBis <= h.StueckeVon || sz.Grafik is null)
            {
                continue;
            }
            var c = new Vector2((h.Min.X + h.Max.X) / 2, (h.Min.Z + h.Max.Z) / 2);
            var halb = new Vector2((h.Max.X - h.Min.X) / 2, (h.Max.Z - h.Min.Z) / 2);
            var tief = MathF.Abs(t.Aussen.X) > 0.5f ? halb.X : halb.Y;
            var lang = MathF.Abs(t.Aussen.X) > 0.5f ? halb.Y : halb.X;
            var quer = new Vector2(-t.Aussen.Y, t.Aussen.X);
            var vorn = c + (t.Aussen * tief);
            var tuerQ = Vector2.Dot(t.Mitte - vorn, quer);
            var seiten = new List<(Vector2 Mitte, Vector2 Aussen, float Weite, float Tief, string Name)> { (vorn, t.Aussen, lang, tief, "vorn") };
            seiten.AddRange(StadtTueren.SeitenWaende(t.Aussen, h.Min, h.Max).Select(n => (n.Mitte, n.Aussen, n.Weite, n.Tief, "seitlich")));
            foreach (var (mitte, aussen, weite, tiefe, name) in seiten)
            {
                // Weisung P12-647 Fund 1: auch niedrige Tueren, deren dunkle Wand darueber sie bis TuerenWegOben mit den Nachbarn verbindet
                foreach (var m in StadtTueren.WeitereObenAlle.SelectMany(oben => StadtTueren.ModellTueren(sz.Stuecke, h.StueckeVon, h.StueckeBis, i => sz.ModellAn(i), mitte,
                    aussen, weite: weite, tief: tiefe, oben: oben)).Where(m => m.A2 > -weite && m.A1 < weite))
                {
                    var halbTuer = (t.Modell ? MathF.Max(StadtTueren.HalbRahmen, StadtTueren.GlasTuerBreit / 2) : StadtTueren.HalbRahmen) + Grenze;
                    if (name == "vorn" && m.A2 >= tuerQ - halbTuer && m.A1 <= tuerQ + halbTuer)
                    {
                        continue;
                    }
                    var p = mitte + (new Vector2(-aussen.Y, aussen.X) * m.Mitte) - (aussen * m.Tiefe);
                    // Kanten der gezeichneten Tuer selbst (parallel zur Seitenwand) zaehlen nicht
                    if (name == "seitlich" && MathF.Abs(Vector2.Dot(p - t.Mitte, quer)) <= StadtTueren.HalbRahmen + 0.12f && Vector2.Dot(t.Mitte - p, t.Aussen) is >= -0.6f and <= 1.0f)
                    {
                        continue;
                    }
                    var gmT = sz.ModellAn(m.Stueck)!;
                    var lageT = sz.Stuecke[m.Stueck].Lage;
                    // Weisung P12-647 Fund 1: eine Oeffnung mit Glas und Griff ist immer eine Tuer, unabhaengig von der Regel des Programms
                    // (ihr dunkler Rahmen hatte die Farbe des Wandbands darueber und galt darum als Wand)
                    var griff = StadtTueren.TuerGlas(gmT, lageT, m, mitte, aussen).Any() && StadtTueren.HatGriff(gmT, lageT, m, mitte, aussen);
                    // auch kein Glas in der Tuer (Fenster im Tuerblatt)
                    // ein dunkles Stueck Wand (Ziegelpfeiler) ist keine Tuer
                    if (!griff && (!StadtTueren.IstWeitereTuer(gmT, lageT, m, mitte, aussen)
                        || StadtTueren.InWandfarbe(gmT, lageT, m, mitte, aussen)
                        && !StadtTueren.TuerGlas(gmT, lageT, m, mitte, aussen).Any()))
                    {
                        continue;
                    }
                    funde.Add(string.Create(inv, $"{stufe}: {t.Ort} weitere Tuer des Modells {name} sichtbar ({sz.Stuecke[m.Stueck].Name} bei {p.X:F2}/{p.Y:F2}){(griff ? " mit Glas und Griff" : "")}"));
                }
            }
        }
        return funde;
    }

    /// <summary>
    /// Weisung P12-645 Punkte 2 und 3: Mittellinie des Wegs an der Tuer (der Streifen, der mittig an der Tuer ansetzt), ab der Tuer nach
    /// aussen, als Punkte (Vor, Seitlich) zur Tuer; null = kein Streifen setzt an der Tuer an.
    /// </summary>
    private static List<Vector2>? WegLinie(StadtSzene sz, StadtTuer t)
    {
        var quer = new Vector2(-t.Aussen.Y, t.Aussen.X);
        foreach (var w in sz.Streifen.Where(w => w.Breite <= StadtSzene.WegBreite + 0.01f && w.Punkte.Count >= 2))
        {
            var p = w.Punkte.Select(q => new Vector2(Vector2.Dot(q - t.Mitte, t.Aussen), Vector2.Dot(q - t.Mitte, quer))).ToList();
            if (p[^1].Length() < p[0].Length())
            {
                p.Reverse();
            }
            var start = p.FindIndex(q => q.X >= -0.03f);
            if (start < 0 || MathF.Abs(p[start].Y) > Grenze || (start == 0 ? p[0].X > 0.03f : MathF.Abs(p[start - 1].Y) > Grenze))
            {
                continue;
            }
            return [new Vector2(0, 0), .. p.Skip(start).Where(q => q.X > 1e-4f || MathF.Abs(q.Y) > 1e-4f)];
        }
        return null;
    }

    /// <summary>
    /// Weisung P12-645 Punkt 2 (Nico „Nein, gerades Stueck“): die Mittellinie laeuft von der Tuer gerade (hoechstens 0,02 seitlich)
    /// bis <see cref="StadtSzene.WegVorTuer"/> hinaus, oder bis sie mindestens eine halbe Wegbreite vor der Tuer auf Nicos weiteren Weg
    /// trifft (Abzweig: dort biegt sie um mindestens 60 Grad ab, ohne Bogen); kein Bogen, der vorher zur Seite zieht.
    /// </summary>
    public static IEnumerable<string> GeradeFunde(StadtSzene sz, StadtTuer t)
    {
        if (WegLinie(sz, t) is not { } p)
        {
            yield break;
        }
        for (var i = 1; i < p.Count; i++)
        {
            if (MathF.Abs(p[i].Y) <= Grenze)
            {
                if (p[i].X >= StadtSzene.WegVorTuer - Grenze)
                {
                    yield break;
                }
                continue;
            }
            // p[i - 1] ist der letzte Punkt auf der Achse: Abzweig nur mit scharfer Ecke dort
            var vorher = p[i - 1];
            var richtung = Vector2.Normalize(p[i] - vorher);
            if (vorher.X >= (StadtSzene.WegVorTuer - (StadtSzene.WegBreite / 2)) - Grenze && richtung.X <= 0.5f)
            {
                yield break;
            }
            yield return string.Create(CultureInfo.InvariantCulture, $"{t.Ort}: Weg verlaesst die Achse vor der Tuer schon bei {vorher.X:F2} (kein gerades Stueck bis {StadtSzene.WegVorTuer:F2})");
            yield break;
        }
    }

    /// <summary>
    /// Weisung P12-645 Punkt 3 (Nico „Wegecken glaetten“; Abnahmesatz: der Weg laeuft in einer glatten Linie mittig auf die Tuer zu,
    /// ohne Stufen, Zacken oder Knicke im letzten Stueck): auf den ersten 2,0 der Mittellinie ab der Tuer knickt sie an keinem Punkt
    /// um mehr als 20 Grad; erlaubt ist nur der Abzweig aus Punkt 2 (ab 60 Grad, am Ende des geraden Stuecks, 0,25 bis 0,75 vor der Tuer).
    /// </summary>
    public static IEnumerable<string> KnickFunde(StadtSzene sz, StadtTuer t)
    {
        if (WegLinie(sz, t) is not { } p)
        {
            yield break;
        }
        var laenge = 0f;
        for (var i = 1; i + 1 < p.Count && laenge <= 2.0f; i++)
        {
            laenge += Vector2.Distance(p[i - 1], p[i]);
            var (a, b) = (p[i] - p[i - 1], p[i + 1] - p[i]);
            if (a.Length() < 1e-4f || b.Length() < 1e-4f)
            {
                continue;
            }
            var cos = Vector2.Dot(Vector2.Normalize(a), Vector2.Normalize(b));
            var grad = MathF.Acos(Math.Clamp(cos, -1f, 1f)) * 180f / MathF.PI;
            if (grad <= 20f)
            {
                continue;
            }
            var abzweig = grad >= 60f && MathF.Abs(p[i].Y) <= Grenze && p[i].X >= (StadtSzene.WegVorTuer - (StadtSzene.WegBreite / 2)) - Grenze
                && p[i].X <= StadtSzene.WegVorTuer + (StadtSzene.WegBreite / 2);
            if (!abzweig)
            {
                yield return string.Create(CultureInfo.InvariantCulture, $"{t.Ort}: Knick {grad:F0} Grad bei {p[i].X:F2}/{p[i].Y:F2} vor der Tuer");
            }
        }
    }

    private static List<string> WegFunde(Func<StadtSzene, StadtTuer, IEnumerable<string>> pruefen) =>
        [.. Stufen.SelectMany(st =>
        {
            var sz = StadtSzene.Bauen(NicoStadt.Value, Stand(st), SpielGrafikTests.Bibliothek.Value);
            return sz.Tueren.SelectMany(t => pruefen(sz, t)).Select(f => st.Name + ": " + f).ToList();
        })];

    [Fact]
    public void JedesHaus_GenauEineTuer_GegenprobeNebeneingaenge()
    {
        var stadt = NicoStadt.Value;
        var funde = Stufen.SelectMany(st => WeitereTuerFunde(StadtSzene.Bauen(stadt, Stand(st), SpielGrafikTests.Bibliothek.Value), st.Name)).ToList();
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        StadtTueren.WeitereTuerenAltFuerTests = true;
        try
        {
            var alt = Stufen.SelectMany(st => WeitereTuerFunde(StadtSzene.Bauen(stadt, Stand(st), SpielGrafikTests.Bibliothek.Value), st.Name)).ToList();
            Assert.Contains(alt, f => f.Contains("lindenau weitere Tuer", StringComparison.Ordinal));
            // beide Seiteneingaenge von Lindenau (links mit schmalem Glasstreifen bis fast zum Boden, rechts) muessen als Tuer gelten
            // (Bildpruefung P12-647: der linke galt kurz als Schaufenster und blieb stehen)
            Assert.True(alt.Where(f => f.StartsWith("vor der Firma, apartment: lindenau weitere Tuer", StringComparison.Ordinal)).Distinct().Count() >= 2,
                string.Join("\n", alt));
            Assert.Contains(alt, f => f.Contains("Firma Stufe 3: gewerbehof weitere Tuer", StringComparison.Ordinal));
        }
        finally
        {
            StadtTueren.WeitereTuerenAltFuerTests = false;
        }
        // Gegenprobe Weisung P12-647 Fund 1: nur bis TuerenWegOben gesucht und weggefaerbt (Stand P12-386) bleibt die Tuer im weissen Teil
        // des Gewerbehofs (building-h); die Suche des Tests findet sie
        StadtTueren.WeitereObenAltFuerTests = true;
        try
        {
            var alt = WeitereTuerFunde(StadtSzene.Bauen(stadt, Stand(Stufen.First(s => s.Name == "Firma Stufe 3")), SpielGrafikTests.Bibliothek.Value), "Firma Stufe 3");
            // genau die Tuer aus Bild 19 (rechte Oeffnung im weissen Teil): Glas und Griff, ihr Rahmen hat die Farbe des dunklen Wandbands
            // darueber und galt darum bisher als Wand
            Assert.True(alt.Any(f => f.Contains("gewerbehof weitere Tuer des Modells vorn sichtbar (building-h", StringComparison.Ordinal)
                && f.EndsWith("mit Glas und Griff", StringComparison.Ordinal)), string.Join("\n", alt));
        }
        finally
        {
            StadtTueren.WeitereObenAltFuerTests = false;
        }
    }

    /// <summary>
    /// Bildpruefung P12-645 (Gewerbehof Stufe 3: graue Rahmen statt Ziegel): die weggefaerbten Tueren aendern die Wandtextur sonst
    /// nirgends; jede Ecke eines Hausnetzes, deren Farbe gleich bleibt, behaelt ihre Marke (verglichen mit dem Bau ohne P12-645).
    /// </summary>
    private static List<string> TexturFunde()
    {
        var stadt = NicoStadt.Value;
        var funde = new List<string>();
        // Ecke fuer Ecke vergleichbar nur mit gleicher Form: die in die Wand gelegten Tueren (P12-647) verlieren Dreiecke ohne Flaeche
        var flachAlt = StadtTueren.FlachAltFuerTests;
        StadtTueren.FlachAltFuerTests = true;
        // A 1.52.0: ebenso mit den Fassaden bis A 1.51.0 (T-Stoesse, verdoppelte Ecken je Flaeche haengen an den weiteren Tueren);
        // die neuen Fassaden pruefen Baupruefung677Tests bis Baupruefung683Tests mit Gegenprobe
        var gegenprobe = Gegenprobe.OhneFuerTests;
        Gegenprobe.OhneFuerTests = (gegenprobe is null ? "" : gegenprobe + ",") + Gegenprobe.BisA151;
        try
        {
            TexturFundeIn(stadt, funde);
        }
        finally
        {
            StadtTueren.FlachAltFuerTests = flachAlt;
            Gegenprobe.OhneFuerTests = gegenprobe;
        }
        return funde;
    }

    private static void TexturFundeIn(Stadt stadt, List<string> funde)
    {
        foreach (var st in Stufen)
        {
            var neu = StadtSzene.Bauen(stadt, Stand(st), SpielGrafikTests.Bibliothek.Value);
            StadtTueren.WeitereTuerenAltFuerTests = true;
            StadtSzene alt;
            try
            {
                alt = StadtSzene.Bauen(stadt, Stand(st), SpielGrafikTests.Bibliothek.Value);
            }
            finally
            {
                StadtTueren.WeitereTuerenAltFuerTests = false;
            }
            foreach (var h in neu.Haeuser)
            {
                var nn = neu.HausNetz(h);
                var na = alt.HausNetz(alt.Haeuser.First(x => x.Id == h.Id));
                if (nn.AnzahlEcken != na.AnzahlEcken)
                {
                    funde.Add($"{st.Name}: {h.Id} Ecken {na.AnzahlEcken} -> {nn.AnzahlEcken}");
                    continue;
                }
                var anders = 0;
                for (var e = 0; e < nn.AnzahlEcken; e++)
                {
                    var la = Texturen.Lesen(new Vector3(na.Ecken[(e * Netz.Zahlen) + 6], na.Ecken[(e * Netz.Zahlen) + 7], na.Ecken[(e * Netz.Zahlen) + 8]));
                    var ln = Texturen.Lesen(new Vector3(nn.Ecken[(e * Netz.Zahlen) + 6], nn.Ecken[(e * Netz.Zahlen) + 7], nn.Ecken[(e * Netz.Zahlen) + 8]));
                    if (Vector3.Distance(la.Farbe, ln.Farbe) < 0.004f && la.Schicht != ln.Schicht)
                    {
                        anders++;
                    }
                }
                if (anders > 0)
                {
                    funde.Add($"{st.Name}: {h.Id} Textur anders an {anders} Ecken gleicher Farbe");
                }
            }
        }
    }

    [Fact]
    public void WeitereTueren_WandtexturBleibt_GegenprobeFassadeKippt()
    {
        var funde = TexturFunde();
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        // Gegenprobe: ohne Fassade von vorher und mit dem Fenster des Erkers als Tuer kippt am Gewerbehof Stufe 3 die Wandtextur
        StadtTueren.FassadeAltFuerTests = true;
        StadtTueren.WandDanebenAltFuerTests = true;
        try
        {
            var alt = TexturFunde();
            Assert.True(alt.Any(f => f.Contains("Firma Stufe 3: gewerbehof Textur anders", StringComparison.Ordinal)), string.Join("\n", alt));
        }
        finally
        {
            StadtTueren.FassadeAltFuerTests = false;
            StadtTueren.WandDanebenAltFuerTests = false;
        }
    }

    /// <summary>
    /// Weisung P12-647 Fund 2 (Lindenau: Umriss und roter Strich, wo die Seitentuer war): jede weggefaerbte Flaeche (Dreieck mit Flaeche)
    /// liegt buendig in einer Wand gleicher Farbe (gleiche Normale, Abstand zur Ebene hoechstens 0,01, bis 1,0 entfernt), sonst sieht man
    /// eine Kante oder eine Flaeche ohne Wandtextur.
    /// </summary>
    private static List<string> KantenFunde()
    {
        var funde = new List<string>();
        foreach (var st in Stufen)
        {
            var sz = StadtSzene.Bauen(NicoStadt.Value, Stand(st), SpielGrafikTests.Bibliothek.Value);
            foreach (var (i, vorher) in sz.WeitereVorher)
            {
                var alt = vorher ?? sz.Grafik!.Modell(sz.Stuecke[i].Name)!;
                var neu = sz.ModellAn(i)!;
                var lage = sz.Stuecke[i].Lage;
                var wand = new List<(Vector3 N, Vector3 P, Vector3 F)>();
                for (var d = 0; d < neu.Dreiecke; d++)
                {
                    var (a, b, c) = StadtTueren.Ecken(neu, d, lage);
                    var n = Vector3.Cross(b - a, c - a);
                    if (d < alt.Dreiecke && alt.Farbe(d) == neu.Farbe(d) && n.Length() > 1e-5f)
                    {
                        wand.Add((Vector3.Normalize(n), (a + b + c) / 3, neu.Farbe(d)));
                    }
                }
                var anders = 0;
                var beispiel = Vector3.Zero;
                for (var d = 0; d < neu.Dreiecke; d++)
                {
                    if (d < alt.Dreiecke && alt.Farbe(d) == neu.Farbe(d))
                    {
                        continue;
                    }
                    var (a, b, c) = StadtTueren.Ecken(neu, d, lage);
                    var n = Vector3.Cross(b - a, c - a);
                    if (n.Length() / 2 < 1e-5f)
                    {
                        continue;
                    }
                    n = Vector3.Normalize(n);
                    var m = (a + b + c) / 3;
                    if (!wand.Any(w => Vector3.Dot(w.N, n) > 0.99f && MathF.Abs(Vector3.Dot(w.N, m - w.P)) <= 0.01f && Vector3.Distance(w.P, m) <= 1.0f
                        && Vector3.Distance(w.F, neu.Farbe(d)) <= 0.01f))
                    {
                        anders++;
                        beispiel = m;
                    }
                }
                if (anders > 0)
                {
                    funde.Add(string.Create(CultureInfo.InvariantCulture,
                        $"{st.Name}: {sz.Stuecke[i].Name} {anders} weggefaerbte Flaechen nicht buendig in der Wand (z. B. bei {beispiel.X:F2}/{beispiel.Y:F2}/{beispiel.Z:F2})"));
                }
            }
        }
        return funde;
    }

    /// <summary>
    /// Weisung P12-651 Fund 1 (Gewerbehof: Putz bis zum Boden, Ziegelband in Keilen): an jeder weggefaerbten Tuer mit Sockel daneben
    /// (Wand links oder rechts bis 0,6 daneben, in derselben Ebene, vom Boden bis hoechstens zur halben Hoehe der weggefaerbten Flaeche,
    /// andere Farbe) liegt jede weggefaerbte Flaeche ganz unter oder ganz ueber der Oberkante des Sockels; was darunter liegt, hat
    /// die Farbe des Sockels, was darueber liegt, nicht. Gezaehlt werden die geprueften Tueren mit Sockel.
    /// </summary>
    private static (List<string> Funde, int Geprueft) SockelFunde()
    {
        var funde = new List<string>();
        var geprueft = 0;
        var inv = CultureInfo.InvariantCulture;
        foreach (var st in Stufen)
        {
            var sz = StadtSzene.Bauen(NicoStadt.Value, Stand(st), SpielGrafikTests.Bibliothek.Value);
            foreach (var (i, vorher) in sz.WeitereVorher)
            {
                var alt = vorher ?? sz.Grafik!.Modell(sz.Stuecke[i].Name)!;
                var neu = sz.ModellAn(i)!;
                var lage = sz.Stuecke[i].Lage;
                var flaechen = new List<(Vector3 N, Vector3 A, Vector3 B, Vector3 C, Vector3 F, bool Weg)>();
                for (var d = 0; d < neu.Dreiecke; d++)
                {
                    var (a, b, c) = StadtTueren.Ecken(neu, d, lage);
                    var n = Vector3.Cross(b - a, c - a);
                    if (n.Length() / 2 < 1e-6f || MathF.Abs(Vector3.Normalize(n).Y) > 0.1f)
                    {
                        continue;
                    }
                    var weg = d >= alt.Dreiecke || alt.Farbe(d) != neu.Farbe(d) || !alt.Ecken.AsSpan(d * 9, 9).SequenceEqual(neu.Ecken.AsSpan(d * 9, 9));
                    flaechen.Add((Vector3.Normalize(n), a, b, c, neu.Farbe(d), weg));
                }
                // weggefaerbte Flaechen je Wand (gleiche Normale, gleiche Ebene, nah beieinander)
                var offen = flaechen.Where(f => f.Weg).ToList();
                while (offen.Count > 0)
                {
                    var gruppe = new List<(Vector3 N, Vector3 A, Vector3 B, Vector3 C, Vector3 F, bool Weg)> { offen[0] };
                    offen.RemoveAt(0);
                    for (var k = 0; k < gruppe.Count; k++)
                    {
                        var g = gruppe[k];
                        var dazu = offen.Where(o => Vector3.Dot(o.N, g.N) > 0.99f && Vector3.Distance((o.A + o.B + o.C) / 3, (g.A + g.B + g.C) / 3) < 0.4f
                            && MathF.Abs(Vector3.Dot(g.N, o.A - g.A)) < 0.03f).ToList();
                        gruppe.AddRange(dazu);
                        offen.RemoveAll(dazu.Contains);
                    }
                    var nrm = gruppe[0].N;
                    var quer = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, nrm));
                    var punkte = gruppe.SelectMany(g => new[] { g.A, g.B, g.C }).ToList();
                    var boden = punkte.Min(p => p.Y);
                    var oben = punkte.Max(p => p.Y);
                    var (q1, q2) = (punkte.Min(p => Vector3.Dot(p, quer)), punkte.Max(p => Vector3.Dot(p, quer)));
                    var ebene = Vector3.Dot(gruppe[0].A, nrm);
                    var band = flaechen.Where(f => !f.Weg && Vector3.Dot(f.N, nrm) > 0.99f && MathF.Abs(Vector3.Dot(f.A, nrm) - ebene) < 0.05f
                        && new[] { f.A, f.B, f.C }.Min(p => p.Y) <= boden + 0.01f && new[] { f.A, f.B, f.C }.Max(p => p.Y) is var o && o > boden + 0.01f
                        && o <= boden + ((oben - boden) / 2) && new[] { f.A, f.B, f.C }.Select(p => Vector3.Dot(p, quer)).ToList() is var qs
                        && (qs.Max() <= q1 + 0.05f || qs.Min() >= q2 - 0.05f) && qs.Max() > q1 - 0.6f && qs.Min() < q2 + 0.6f).ToList();
                    if (band.Count == 0)
                    {
                        continue;
                    }
                    var sockel = band.GroupBy(f => MathF.Round(new[] { f.A, f.B, f.C }.Max(p => p.Y) * 1000))
                        .MaxBy(g => g.Sum(f => Vector3.Cross(f.B - f.A, f.C - f.A).Length()))!;
                    var hoehe = sockel.Key / 1000f;
                    var farbe = sockel.First().F;
                    if (gruppe.All(g => Vector3.Distance(g.F, farbe) <= 0.01f))
                    {
                        continue;
                    }
                    geprueft++;
                    var fehler = 0;
                    foreach (var g in gruppe)
                    {
                        var (u, ob) = (new[] { g.A, g.B, g.C }.Min(p => p.Y), new[] { g.A, g.B, g.C }.Max(p => p.Y));
                        var gleich = Vector3.Distance(g.F, farbe) <= 0.01f;
                        // ein Streifen ohne Hoehe auf der Kante selbst (unter 4 mm) ist keine sichtbare Flaeche
                        if (ob - u < 0.004f && MathF.Abs(((g.A.Y + g.B.Y + g.C.Y) / 3) - hoehe) <= 0.002f)
                        {
                            continue;
                        }
                        if ((u < hoehe - 0.002f && ob > hoehe + 0.002f) || (ob <= hoehe + 0.002f && !gleich) || (u >= hoehe - 0.002f && gleich))
                        {
                            fehler++;
                        }
                    }
                    if (fehler > 0)
                    {
                        var m = gruppe.Aggregate(Vector3.Zero, (s2, g) => s2 + g.A) / gruppe.Count;
                        funde.Add(string.Create(inv, $"{st.Name}: {sz.Stuecke[i].Name} bei {m.X:F2}/{m.Z:F2}: {fehler} weggefaerbte Flaechen nicht sauber am Sockel (Oberkante {hoehe:F3})"));
                    }
                }
            }
        }
        return (funde, geprueft);
    }

    [Fact]
    public void WeitereTueren_SockelLaeuftDurch_GegenprobeKeile()
    {
        var (funde, geprueft) = SockelFunde();
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        Assert.True(geprueft >= 1, "keine weggefaerbte Tuer mit Sockel geprueft");
        StadtTueren.SockelAltFuerTests = true;
        try
        {
            var alt = SockelFunde().Funde;
            Assert.True(alt.Any(f => f.Contains("building", StringComparison.Ordinal)), string.Join("\n", alt));
        }
        finally
        {
            StadtTueren.SockelAltFuerTests = false;
        }
    }

    [Fact]
    public void WeitereTueren_GlatteWand_GegenprobeUmriss()
    {
        var funde = KantenFunde();
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        StadtTueren.FlachAltFuerTests = true;
        try
        {
            var alt = KantenFunde();
            Assert.True(alt.Any(f => f.Contains("lindenau", StringComparison.OrdinalIgnoreCase) || f.Contains("building", StringComparison.Ordinal)), string.Join("\n", alt));
        }
        finally
        {
            StadtTueren.FlachAltFuerTests = false;
        }
    }

    /// <summary>
    /// Weisung P12-648 (Nico a: blaues Fenster der Betriebswerkstatt an die Wand): jeder Kasten aus Nicos Stadt-Datei (Teil „tor“,
    /// <see cref="Teil.Kasten"/>) sitzt auf der echten Wand des Grafik-Modells: von der Mitte seiner Dicke aus trifft ein waagrechter Strahl
    /// nach hinten die Wand in jeder von 9 Hoehen an mindestens einer von 5 Stellen der Breite hoechstens 0,02 hinter seiner Rueckseite
    /// (Grenze wie bei den Tueren; liegt hinter einem Teil des Kastens ein Fenster des Modells, beruehrt er die Wand daneben).
    /// Gezaehlt werden auch die geprueften Kaesten (damit der Test nicht leer gruen ist).
    /// </summary>
    public static (List<string> Funde, int Kaesten) KastenVorDerWandFunde(StadtSzene sz, string stufe)
    {
        var funde = new List<string>();
        var zahl = 0;
        var inv = CultureInfo.InvariantCulture;
        foreach (var h in sz.Haeuser.Where(h => h.StueckeBis > h.StueckeVon && sz.Grafik is not null))
        {
            var stuecke = sz.Stuecke.Skip(h.StueckeVon).Take(h.StueckeBis - h.StueckeVon).ToList();
            for (var i = h.TeileVon; i < h.TeileBis; i++)
            {
                var t = sz.Teile[i];
                if (!t.Kasten)
                {
                    continue;
                }
                zahl++;
                var dickZ = t.Z2 - t.Z1 < t.X2 - t.X1;
                var halb = dickZ ? (t.Z2 - t.Z1) / 2 : (t.X2 - t.X1) / 2;
                var groesster = 0f;
                for (var k = 1; k <= 9; k++)
                {
                    var zeile = float.PositiveInfinity;
                    foreach (var a in (ReadOnlySpan<float>)[0.1f, 0.3f, 0.5f, 0.7f, 0.9f])
                    {
                        var y = t.Y1 + ((t.Y2 - t.Y1) * k / 10f);
                        var mitte = new Vector3(dickZ ? t.X1 + ((t.X2 - t.X1) * a) : (t.X1 + t.X2) / 2, y, dickZ ? (t.Z1 + t.Z2) / 2 : t.Z1 + ((t.Z2 - t.Z1) * a));
                        float? best = null;
                        foreach (var richtung in (ReadOnlySpan<int>)[-1, 1])
                        {
                            var dir = dickZ ? new Vector3(0, 0, richtung) : new Vector3(richtung, 0, 0);
                            if (StadtTueren.Treffer(stuecke, sz.Grafik!, mitte, dir, 2f) is { } tr && (best is null || tr.T < best))
                            {
                                best = tr.T;
                            }
                        }
                        zeile = MathF.Min(zeile, (best ?? float.PositiveInfinity) - halb);
                    }
                    groesster = MathF.Max(groesster, zeile);
                }
                if (groesster > Grenze)
                {
                    funde.Add(string.Create(inv, $"{stufe}: {h.Id} Kasten {i} steht bis {groesster:F3} vor der Wand (bei {(t.X1 + t.X2) / 2:F2}/{(t.Z1 + t.Z2) / 2:F2}, Hoehe {t.Y1:F2} bis {t.Y2:F2})"));
                }
            }
        }
        return (funde, zahl);
    }

    [Fact]
    public void Kaesten_SitzenAufDerWand_GegenprobeBetriebswerkstatt()
    {
        var stadt = NicoStadt.Value;
        var ergebnisse = Stufen.Select(st => KastenVorDerWandFunde(StadtSzene.Bauen(stadt, Stand(st), SpielGrafikTests.Bibliothek.Value), st.Name)).ToList();
        var funde = ergebnisse.SelectMany(e => e.Funde).ToList();
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        // alle 7 Kaesten der Stadt (Betriebswerkstatt 3, Lokschuppen 3, Bitweiche 1) werden geprueft; ein geteilter Kasten zaehlt je Stueck
        Assert.True(ergebnisse.Min(e => e.Kaesten) >= 7, string.Join(", ", ergebnisse.Select(e => e.Kaesten)));
        // Gegenprobe: an der Kante des Hauskastens (Stand bis P12-647) stehen die drei Fenster der Betriebswerkstatt vor der Wand
        StadtSzene.TorAltFuerTests = true;
        try
        {
            var st = Stufen[0];
            var alt = KastenVorDerWandFunde(StadtSzene.Bauen(stadt, Stand(st), SpielGrafikTests.Bibliothek.Value), st.Name).Funde;
            Assert.True(alt.Count(f => f.Contains("betriebswerkstatt", StringComparison.Ordinal)) >= 3, string.Join("\n", alt));
        }
        finally
        {
            StadtSzene.TorAltFuerTests = false;
        }
    }

    /// <summary>
    /// Weisung P12-651 Fund 2: an jeder Stufe eines geteilten Kastens sieht man von vorn (von unten, wo der obere Teil vorspringt,
    /// von oben, wo der untere vorspringt) auf die Fuge zwischen den Stuecken. Der erste Treffer muss ein Kasten sein, nicht die Wand
    /// (Unter- oder Oberseite des Wandvorsprungs = heller Strich). Rueckgabe: Funde und Zahl der geprueften Stufen.
    /// </summary>
    public static (List<string> Funde, int Stufen) KastenFugenFunde(StadtSzene sz, string stufe)
    {
        var funde = new List<string>();
        var zahl = 0;
        var inv = CultureInfo.InvariantCulture;
        foreach (var h in sz.Haeuser.Where(h => h.StueckeBis > h.StueckeVon && sz.Grafik is not null))
        {
            var stuecke = sz.Stuecke.Skip(h.StueckeVon).Take(h.StueckeBis - h.StueckeVon).ToList();
            var kaesten = Enumerable.Range(h.TeileVon, h.TeileBis - h.TeileVon).Where(i => sz.Teile[i].Kasten).Select(i => sz.Teile[i]).ToList();
            // Stuecke eines Kastens: gleiche Breite, verschiedene Tiefe, der eine endet, wo der andere beginnt (Leisten zaehlen nicht)
            foreach (var g in kaesten.Where(t => t.Y2 - t.Y1 > 0.02f).GroupBy(t => t.Z2 - t.Z1 < t.X2 - t.X1 ? (0, t.X1, t.X2) : (1, t.Z1, t.Z2)))
            {
                var liste = g.OrderBy(t => t.Y1).ToList();
                for (var k = 0; k + 1 < liste.Count; k++)
                {
                    var (a, b) = (liste[k], liste[k + 1]);
                    var dickZ = a.Z2 - a.Z1 < a.X2 - a.X1;
                    float Mitte(Teil t) => dickZ ? (t.Z1 + t.Z2) / 2 : (t.X1 + t.X2) / 2;
                    if (MathF.Abs(Mitte(a) - Mitte(b)) < 0.05f)
                    {
                        continue;
                    }
                    zahl++;
                    // aussen = Seite ohne Wand, vom unteren Stueck aus gesucht
                    var achse = dickZ ? Vector3.UnitZ : Vector3.UnitX;
                    var probe = dickZ ? new Vector3((a.X1 + a.X2) / 2, (a.Y1 + a.Y2) / 2, Mitte(a)) : new Vector3(Mitte(a), (a.Y1 + a.Y2) / 2, (a.Z1 + a.Z2) / 2);
                    var plus = StadtTueren.Treffer(stuecke, sz.Grafik!, probe, achse, 2f)?.T ?? float.PositiveInfinity;
                    var minus = StadtTueren.Treffer(stuecke, sz.Grafik!, probe, -achse, 2f)?.T ?? float.PositiveInfinity;
                    var aussen = plus < minus ? -achse : achse;
                    float Vorn(Teil t) => Vector3.Dot(aussen, achse) * Mitte(t);
                    var fuge = a.Y2 < b.Y1 + 0.001f ? a.Y2 : b.Y1;
                    var hoehe = (Vorn(b) > Vorn(a) ? -0.5f : 0.5f);
                    foreach (var anteil in (ReadOnlySpan<float>)[0.1f, 0.3f, 0.5f, 0.7f, 0.9f])
                    {
                        var ziel = dickZ ? new Vector3(a.X1 + ((a.X2 - a.X1) * anteil), fuge, (Mitte(a) + Mitte(b)) / 2) : new Vector3((Mitte(a) + Mitte(b)) / 2, fuge, a.Z1 + ((a.Z2 - a.Z1) * anteil));
                        var auge = ziel + (aussen * 1.2f) + new Vector3(0, hoehe, 0);
                        var weg = ziel - auge;
                        var laenge = weg.Length();
                        var dir = weg / laenge;
                        var wand = StadtTueren.Treffer(stuecke, sz.Grafik!, auge, dir, laenge + 0.5f)?.T ?? float.PositiveInfinity;
                        var kasten = kaesten.Select(t => Schnitt(t, auge, dir)).Where(x => x is not null).Select(x => x!.Value).DefaultIfEmpty(float.PositiveInfinity).Min();
                        if (!(kasten <= wand + 0.001f))
                        {
                            funde.Add(string.Create(inv, $"{stufe}: {h.Id} Fuge bei {ziel.X:F2}/{ziel.Z:F2} Hoehe {fuge:F3}: Wand bei {wand:F3}, Kasten bei {kasten:F3}"));
                        }
                    }
                }
            }
        }
        return (funde, zahl);
    }

    /// <summary>Abstand vom Auge bis zum Quader eines Teils entlang dir (Slab-Verfahren), null ohne Treffer.</summary>
    private static float? Schnitt(Teil t, Vector3 auge, Vector3 dir)
    {
        float lo = 0, hi = float.PositiveInfinity;
        foreach (var (o, d, min, max) in new[] { (auge.X, dir.X, t.X1, t.X2), (auge.Y, dir.Y, t.Y1, t.Y2), (auge.Z, dir.Z, t.Z1, t.Z2) })
        {
            if (MathF.Abs(d) < 1e-7f)
            {
                if (o < MathF.Min(min, max) || o > MathF.Max(min, max))
                {
                    return null;
                }
                continue;
            }
            var (t1, t2) = ((MathF.Min(min, max) - o) / d, (MathF.Max(min, max) - o) / d);
            lo = MathF.Max(lo, MathF.Min(t1, t2));
            hi = MathF.Min(hi, MathF.Max(t1, t2));
        }
        return lo <= hi ? lo : null;
    }

    [Fact]
    public void Kaesten_FugeAnDerStufeGeschlossen_GegenprobeOhneLeiste()
    {
        var stadt = NicoStadt.Value;
        var ergebnisse = Stufen.Select(st => KastenFugenFunde(StadtSzene.Bauen(stadt, Stand(st), SpielGrafikTests.Bibliothek.Value), st.Name)).ToList();
        var funde = ergebnisse.SelectMany(e => e.Funde).ToList();
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        // Betriebswerkstatt: drei Kaesten, vier Stufen (der mittlere Kasten hat zwei)
        Assert.True(ergebnisse.Min(e => e.Stufen) >= 4, string.Join(", ", ergebnisse.Select(e => e.Stufen)));
        // Gegenprobe: ohne Leiste (Stand c435d75) sieht man an den Stufen der Betriebswerkstatt die Wand
        StadtSzene.FugeAltFuerTests = true;
        try
        {
            var st = Stufen[0];
            var alt = KastenFugenFunde(StadtSzene.Bauen(stadt, Stand(st), SpielGrafikTests.Bibliothek.Value), st.Name).Funde;
            Assert.True(alt.Count(f => f.Contains("betriebswerkstatt", StringComparison.Ordinal)) >= 4, string.Join("\n", alt));
        }
        finally
        {
            StadtSzene.FugeAltFuerTests = false;
        }
    }

    /// <summary>Glas-Dreiecke des Moebelhauses, die das Wegfaerben weiterer Tueren veraendert hat.</summary>
    private static int MoebelhausGlasWeg()
    {
        var sz = StadtSzene.Bauen(NicoStadt.Value, Stand(Stufen[0]), SpielGrafikTests.Bibliothek.Value);
        var h = sz.Haeuser.First(x => x.Id == "moebelhaus");
        var zahl = 0;
        foreach (var (i, vorher) in sz.WeitereVorher.Where(w => w.Key >= h.StueckeVon && w.Key < h.StueckeBis))
        {
            var alt = vorher ?? sz.Grafik!.Modell(sz.Stuecke[i].Name)!;
            var neu = sz.ModellAn(i)!;
            for (var d = 0; d < alt.Dreiecke; d++)
            {
                zahl += StadtTueren.IstGlas(alt.Farbe(d)) && alt.Farbe(d) != neu.Farbe(d) ? 1 : 0;
            }
        }
        return zahl;
    }

    /// <summary>
    /// Bildpruefung P12-645 (Moebelhaus: das Fenster im Erker verschwand, Rahmen und Sockel fuellten die schmale Wand wie eine Tuer):
    /// Fenster bleiben, nur Tueren gehen weg.
    /// </summary>
    [Fact]
    public void WeitereTueren_FensterImErkerBleibt_GegenprobeOhneWandDaneben()
    {
        Assert.Equal(0, MoebelhausGlasWeg());
        StadtTueren.WandDanebenAltFuerTests = true;
        try
        {
            Assert.True(MoebelhausGlasWeg() > 0);
        }
        finally
        {
            StadtTueren.WandDanebenAltFuerTests = false;
        }
    }

    [Fact]
    public void VorJederTuer_GeradesStueck_GegenprobeBogenVorDerTuer()
    {
        var funde = WegFunde(GeradeFunde);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        StadtTuerweg.AbzweigAltFuerTests = true;
        try
        {
            var alt = WegFunde(GeradeFunde);
            foreach (var ort in new[] { "talheim:", "betriebswerkstatt:", "birkenhain:" })
            {
                Assert.Contains(alt, f => f.Contains(ort, StringComparison.Ordinal));
            }
        }
        finally
        {
            StadtTuerweg.AbzweigAltFuerTests = false;
        }
    }

    [Fact]
    public void WegZurTuer_OhneKnick_GegenprobeHarteEcken()
    {
        var funde = WegFunde(KnickFunde);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        StadtSzene.WegGlattAltFuerTests = true;
        try
        {
            var alt = WegFunde(KnickFunde);
            Assert.Contains(alt, f => f.Contains("kaufhaus:", StringComparison.Ordinal));
            Assert.Contains(alt, f => f.Contains("zweizimmer: zuhause:", StringComparison.Ordinal));
            Assert.Contains(alt, f => f.Contains("Filiale 2, Rechenzentrum, Bahnhof neu: filiale:", StringComparison.Ordinal));
        }
        finally
        {
            StadtSzene.WegGlattAltFuerTests = false;
        }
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
            // wie bis A 1.51.0 vor P12-639: der Weg kommt schraeg von der alten Stelle (nicht gerade und mittig vor die Tuer)
            Assert.Contains(funde, f => f.Contains("gewerbehof", StringComparison.Ordinal)
                && (f.Contains("Weg trifft die Tuer nicht mittig", StringComparison.Ordinal) || f.Contains("ohne Weg davor", StringComparison.Ordinal)));
        }
        finally
        {
            StadtSzene.WegZurTuerAltFuerTests = false;
        }
    }

    /// <summary>Gegenprobe P12-640: Stand vor P12-640 (kein Tuerfeld, keine Stelle, Weg wie bisher, gedehnte Modell-Tuer).</summary>
    private static List<string> FundeVorP12640()
    {
        var stadt = NicoStadt.Value;
        Tuerfeld.AltFuerTests = true;
        try
        {
            return [.. Stufen.SelectMany(st => Funde(stadt, StadtSzene.Bauen(stadt, Stand(st), SpielGrafikTests.Bibliothek.Value), st.Name, out _))];
        }
        finally
        {
            Tuerfeld.AltFuerTests = false;
        }
    }

    [Fact]
    public void Gegenprobe_ModellTuerTeileAnDerTuer_WieVorP12640_WerdenGefunden()
    {
        var funde = FundeVorP12640();
        // Chat-Funde: Zuhause Zweizimmer und Loft (Saeule, Tuerloch, Oberlicht, Griff), Filiale Stufe 1 und 2 (Keile, Glasfront)
        Assert.Contains(funde, f => f.StartsWith("vor der Firma, loft: zuhause Teil", StringComparison.Ordinal));
        Assert.Contains(funde, f => f.StartsWith("vor der Firma, zweizimmer: zuhause Teil", StringComparison.Ordinal));
        Assert.Contains(funde, f => f.StartsWith("Filiale 2, Rechenzentrum, Bahnhof neu: filiale Teil", StringComparison.Ordinal));
        Assert.Contains(funde, f => f.StartsWith("Filiale 1: filiale Tuer an der Hausecke", StringComparison.Ordinal)
            || f.StartsWith("Filiale 1: filiale Teil", StringComparison.Ordinal) || f.StartsWith("Filiale 1: filiale gedehnte", StringComparison.Ordinal));
    }

    [Fact]
    public void Gegenprobe_TuerAnDerHausecke_WieVorP12640_WirdGefunden()
    {
        var funde = FundeVorP12640();
        Assert.Contains(funde, f => f.StartsWith("vor der Firma, apartment: kaufhaus Tuer an der Hausecke", StringComparison.Ordinal));
        Assert.Contains(funde, f => f.StartsWith("vor der Firma, apartment: talheim_nord Tuer an der Hausecke", StringComparison.Ordinal));
    }

    /// <summary>
    /// Bildpruefung P12-640 Runde 4 (Chat-Fund Talheim und Betriebswerkstatt: vor der Tuer kein Weg zu sehen): im Boden-Netz liegt
    /// vor jeder Tuer (bis 0,6 davor, 0,4 zur Seite) jedes Dreieck in der Farbe der Wege flach und mit der Pflaster-Marke; vorher
    /// klappten die Vierecke enger Wegkurven um (fast senkrechte Normale) und zeigten sich als heller Faecher ohne Pflaster.
    /// </summary>
    private static List<string> WegOhnePflaster(StadtSzene sz)
    {
        var n = sz.NetzBauen();
        var e = n.Ecken;
        var weg = StadtSzene.BodenTexturen[1].Farbe;
        var funde = new List<string>();
        foreach (var t in sz.Tueren)
        {
            var quer = new Vector2(-t.Aussen.Y, t.Aussen.X);
            var schlecht = 0;
            for (var d = 0; d + 2 < n.Indizes.Count; d += 3)
            {
                var m = Vector3.Zero;
                for (var k = 0; k < 3; k++)
                {
                    var j = (int)n.Indizes[d + k] * Netz.Zahlen;
                    m += new Vector3(e[j], e[j + 1], e[j + 2]) / 3;
                }
                var r = new Vector2(m.X, m.Z) - t.Mitte;
                var v = Vector2.Dot(r, t.Aussen);
                if (m.Y > 0.07f || v < 0f || v > 0.6f || MathF.Abs(Vector2.Dot(r, quer)) > 0.4f)
                {
                    continue;
                }
                var j0 = (int)n.Indizes[d] * Netz.Zahlen;
                var farbe = new Vector3(e[j0 + 6], e[j0 + 7] % 16f, e[j0 + 8]);
                if (Vector3.Distance(farbe, weg) < 0.004f && (e[j0 + 7] < 15.5f || e[j0 + 4] < 0.9f))
                {
                    schlecht++;
                }
            }
            if (schlecht > 0)
            {
                funde.Add($"{t.Ort}: {schlecht} Dreiecke Weg ohne Pflaster vor der Tuer");
            }
        }
        return funde;
    }

    [Fact]
    public void VorJederTuer_WegMitPflaster()
    {
        var sz = StadtSzene.Bauen(NicoStadt.Value, Stand(Stufen[0]), SpielGrafikTests.Bibliothek.Value);
        var funde = WegOhnePflaster(sz);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
    }

    [Fact]
    public void Gegenprobe_WegKurveUmgeklappt_WieVorRunde4_WirdGefunden()
    {
        // A 1.51.0 (P12-645): mit dem Bogen dicht vor der Tuer wie bis P12-640 (sonst biegt der Weg dort scharf ab, ohne Kurve)
        StadtTuerweg.AbzweigAltFuerTests = true;
        Netz.WegKurveAltFuerTests = true;
        try
        {
            var sz = StadtSzene.Bauen(NicoStadt.Value, Stand(Stufen[0]), SpielGrafikTests.Bibliothek.Value);
            Assert.Contains(WegOhnePflaster(sz), f => f.StartsWith("talheim:", StringComparison.Ordinal));
            Assert.Contains(WegOhnePflaster(sz), f => f.StartsWith("betriebswerkstatt:", StringComparison.Ordinal));
        }
        finally
        {
            StadtTuerweg.AbzweigAltFuerTests = false;
            Netz.WegKurveAltFuerTests = false;
        }
    }

    [Fact]
    public void Gegenprobe_TuerOhneWeg_WieVorP12640_WirdGefunden()
    {
        var funde = FundeVorP12640();
        // vor P12-640 kam der Weg am Gewerbehof Stufe 1 schraeg von Nicos Punkt (0,43 seitlich) an die Tuer. Talheim und
        // Betriebswerkstatt (Chat-Fund 7) lagen mittig, aber ohne Pflaster: Gegenprobe_WegKurveUmgeklappt_WieVorRunde4_WirdGefunden
        Assert.Contains(funde, f => f.StartsWith("Firma Stufe 1: gewerbehof Tuer ohne Weg davor", StringComparison.Ordinal));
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

    /// <summary>
    /// Weisung P12-640 (kein Lockern): das Werkzeug prueft weiter Nicos Punkt wie vor P12-640 (Fund 262: Tuer auf Fenster, Nische, Glas
    /// ist rot), auch wenn das Spiel die Tuer jetzt rueckt, auf eine Platte setzt oder auf eine Tuer des Modells legt. Je Stufe und Tuer:
    /// NicoMitte/NicoModell und die Gruende von <see cref="StadtTueren.NichtBuendig"/> sind gleich denen der Szene vor P12-640.
    /// Gegenprobe: mit der Mitte der gezeichneten Tuer (ohne Vorher) weichen Lage oder Gruende an mindestens einer Tuer ab.
    /// </summary>
    [Fact]
    public void WerkzeugPrueftNicosPunkt_WieVorP12640_GegenprobeGezeichneteTuerWeichtAb()
    {
        var stadt = NicoStadt.Value;
        var bib = SpielGrafikTests.Bibliothek.Value;
        var abweichend = 0;
        var gerueckt = 0;
        foreach (var st in Stufen)
        {
            var neu = StadtSzene.Bauen(stadt, Stand(st), bib);
            StadtSzene alt;
            Tuerfeld.AltFuerTests = true;
            try
            {
                alt = StadtSzene.Bauen(stadt, Stand(st), bib);
            }
            finally
            {
                Tuerfeld.AltFuerTests = false;
            }
            Assert.Equal(alt.Tueren.Count, neu.Tueren.Count);
            for (var i = 0; i < neu.Tueren.Count; i++)
            {
                var (n, a) = (neu.Tueren[i], alt.Tueren[i]);
                Assert.Equal(a.Ort, n.Ort);
                Assert.Null(a.Vorher);
                var wo = $"{st.Name}: {n.Ort}";
                Assert.True(Vector2.Distance(n.NicoMitte, a.Mitte) <= 0.001f, $"{wo} NicoMitte {n.NicoMitte} statt {a.Mitte}");
                Assert.True(n.NicoModell == a.Modell, $"{wo} NicoModell {n.NicoModell} statt {a.Modell}");
                Assert.Equal(string.Join(",", StadtTueren.NichtBuendig(alt, a)), string.Join(",", StadtTueren.NichtBuendig(neu, n)));
                if (n.Vorher is not null)
                {
                    gerueckt++;
                    var ohne = n with { Vorher = null };
                    if (Vector2.Distance(ohne.NicoMitte, a.Mitte) > 0.001f || ohne.NicoModell != a.Modell
                        || string.Join(",", StadtTueren.NichtBuendig(neu, ohne)) != string.Join(",", StadtTueren.NichtBuendig(alt, a)))
                    {
                        abweichend++;
                    }
                }
            }
        }
        Assert.True(gerueckt > 0, "keine Tuer vom Spiel verbessert");
        Assert.True(abweichend > 0, "Gegenprobe: ohne Vorher weicht keine Tuer ab");
    }

    /// <summary>
    /// Bildpruefung P12-640 Runde 4 (Zuhause Loft): die Platte des Tuerfelds hat unten nur dann eine eigene Sockelfarbe, wenn die
    /// Fassade links und rechts daneben einen Sockel dieser Farbe hat; der Pflanzkasten vor der Wand faerbte sie dunkel (zwei dunkle
    /// Bloecke neben der Tuer). Geprueft: am Loft liegen untere und obere Platte (gleiche Grundflaeche, uebereinander) in derselben Farbe.
    /// Gegenprobe <see cref="Tuerfeld.SockelAltFuerTests"/>: die untere Platte ist dunkler als die obere.
    /// </summary>
    [Fact]
    public void Loft_TuerfeldOhneDunklenSockel_GegenprobePflanzkastenFarbe()
    {
        static List<(Teil Unten, Teil Oben)> Platten()
        {
            var sz = StadtSzene.Bauen(NicoStadt.Value, Stand(Stufen[3]), SpielGrafikTests.Bibliothek.Value);
            var t = sz.Tueren.First(x => x.Ort == "zuhause");
            var nah = sz.Teile.Where(p => p.Art == TeilArt.Quader
                && Vector2.Distance(new((p.X1 + p.X2) / 2, (p.Z1 + p.Z2) / 2), t.Mitte) <= 0.8f).ToList();
            return [.. nah.Where(u => u.Y1 == 0f).SelectMany(u => nah.Where(o => o.Y1 == u.Y2 && o.Y2 > u.Y2 + 0.2f
                && MathF.Abs(o.X1 - u.X1) <= 0.02f && MathF.Abs(o.X2 - u.X2) <= 0.02f && MathF.Abs(o.Z2 - u.Z2) <= 0.02f).Select(o => (u, o)))];
        }
        var neu = Platten();
        Assert.NotEmpty(neu);
        Assert.All(neu, p => Assert.True(Vector3.Distance(p.Unten.Farbe, p.Oben.Farbe) <= 0.001f, $"Sockel {p.Unten.Farbe}, Wand {p.Oben.Farbe}"));
        Tuerfeld.SockelAltFuerTests = true;
        try
        {
            Assert.Contains(Platten(), p => Vector3.Distance(p.Unten.Farbe, p.Oben.Farbe) > 0.1f);
        }
        finally
        {
            Tuerfeld.SockelAltFuerTests = false;
        }
    }
}
