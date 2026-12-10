using System.Globalization;
using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.59.0 (Plan P3 Abschnitt 3, Nico 3b, P12-777): die Schranke am Bahnuebergang bewegt sich mit dem Zug. Abnahmesaetze:
/// S1 kommt der Zug, blinken die Lichter, dann senkt sich der Baum in etwa 2 s und ist ganz unten, bevor der erste Wagen die Strasse
/// erreicht; S2 solange ein Wagen im Bereich der Strasse ist, ist die Schranke unten; S3 kein Auto steht auf dem Gleis, solange die
/// Schranke nicht offen ist, Autos warten davor; S4 nach dem letzten Wagen hebt sie sich, danach ist sie offen und dunkel (auch nachts);
/// S5 ohne Zug und ohne Schalter fahren die Autos bitgleich wie bisher. Geprueft ueber ganze Zug-Umlaeufe plus Grenze und an mehreren
/// Spieltagen (Lehre 329), Stadt 1 Fassung 6.
/// </summary>
public sealed class SchrankenTests
{
    private const double Takt = 1.0 / 60;

    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    internal static readonly Lazy<StadtSzene> SzeneNeu = new(() => Szene(true));

    internal static StadtSzene Szene(bool neu)
    {
        Bahnuebergang.NeuFuerTests = neu;
        try
        {
            var f = AktiveFassung.LadenNummer(Lesen, 6);
            var inhalt = f.MitKarte(SpielInhaltTests.Inhalt);
            return StadtSzene.Bauen(f.StadtFuer(inhalt), null, SpielGrafikTests.Bibliothek.Value, null, FestDekoTests.Daten.Value, Jahreszeit.Sommer);
        }
        finally
        {
            Bahnuebergang.NeuFuerTests = null;
        }
    }

    /// <summary>Liegt ein Punkt auf dem Gleis im Bereich eines Uebergangs (Lichtraum quer, Bereich der Strasse laengs)?</summary>
    private static Schranken.Stelle? AufGleis(Zugbahn bahn, Schranken sch, Vector2 p)
    {
        var (weg, abstand) = bahn.WegBei(p);
        if (abstand >= Bahnuebergang.LichtraumHalb)
        {
            return null;
        }
        foreach (var s in sch.Stellen)
        {
            if (s.AmZug && weg >= s.Von && weg <= s.Bis)
            {
                return s;
            }
        }
        return null;
    }

    private sealed class Befund
    {
        public int ZuVorDemZug;
        public int Durchfahrten;
        public int Gewartet;
        public readonly List<string> Fehler = [];
    }

    /// <summary>
    /// Ein Stundenzug faehrt ganz durch, danach <paramref name="pause"/> Sekunden ohne Zug; Pruefungen S1 bis S4 in jedem Takt.
    /// </summary>
    private static void Umlauf(StadtSzene szene, Verkehr v, Schranken sch, Befund b, double pause, ref double zeit)
    {
        var bahn = szene.Zug!;
        var warImBereich = new HashSet<Schranken.Stelle>();
        var verlassen = new Dictionary<Schranken.Stelle, double>();
        double t = 0;
        float? vorne = bahn.Durchzug(0);
        b.Durchfahrten++;
        var ende = double.MaxValue;
        while (t < ende)
        {
            vorne = t < ende - pause ? bahn.Durchzug(t) : null;
            if (vorne is null && ende == double.MaxValue)
            {
                ende = t + pause;
            }
            sch.Weiter(Takt, vorne);
            if (v.Schranken is { } eigene && eigene != sch)
            {
                eigene.Weiter(Takt, vorne);
            }
            v.Weiter(Takt, -1000f, -1000f);
            zeit += Takt;
            foreach (var s in sch.Stellen.Where(s => s.AmZug))
            {
                var imBereich = vorne is { } f && f >= s.Von && f - bahn.Laenge <= s.Bis;
                if (imBereich && !warImBereich.Contains(s))
                {
                    // S1: beim ersten Wagen im Bereich ist die Schranke schon ganz unten (vor diesem Takt, nicht erst durch die Sicherung)
                    warImBereich.Add(s);
                    if (s.WarnZeit >= Schranken.Vorwarnen + Schranken.DrehSekunden - 0.05)
                    {
                        b.ZuVorDemZug++;
                    }
                    else
                    {
                        b.Fehler.Add(string.Create(CultureInfo.InvariantCulture, $"t {zeit:F2}: Zug erreicht Stelle {s.Von:F1} nach {s.WarnZeit:F2} s Blinken (Baum nicht vorher unten)"));
                    }
                }
                // S2
                if (imBereich && (s.Zu < 1f || !s.Warnt))
                {
                    b.Fehler.Add(string.Create(CultureInfo.InvariantCulture, $"t {zeit:F2}: Wagen im Bereich {s.Von:F1}, Schranke {s.Zu:F2}"));
                }
                if (!imBereich && warImBereich.Contains(s) && !verlassen.ContainsKey(s))
                {
                    verlassen[s] = zeit;
                }
                // S4: spaetestens Drehzeit nach dem letzten Wagen offen und dunkel
                if (verlassen.TryGetValue(s, out var weg) && zeit - weg > Schranken.DrehSekunden + 0.05 && vorne is null && (!s.Offen || s.LichtAn))
                {
                    b.Fehler.Add(string.Create(CultureInfo.InvariantCulture, $"t {zeit:F2}: Stelle {s.Von:F1} nach dem Zug nicht offen ({s.Zu:F2})"));
                }
            }
            // S3: kein Auto auf dem Gleis, solange eine Schranke nicht offen ist (der Baum hat begonnen sich zu senken)
            foreach (var a in v.Autos)
            {
                foreach (var p in (float[])[a.Weg - a.Halb, a.Weg, a.Weg + a.Halb])
                {
                    if (AufGleis(bahn, sch, a.Lage(p).Ort) is { Zu: > 0f } s)
                    {
                        b.Fehler.Add(string.Create(CultureInfo.InvariantCulture, $"t {zeit:F2}: Auto {a.Nummer} auf dem Gleis bei Stelle {s.Von:F1}, Schranke {s.Zu:F2}"));
                    }
                }
                if (a.Haelt && sch.Sperrt(a.Lage(a.Weg + a.Halb).Ort, a.Lage(a.Weg + a.Halb).Richtung))
                {
                    b.Gewartet++;
                }
            }
            t += Takt;
        }
    }

    /// <summary>Drei Spieltage zu je fuenf Zuegen mit verschieden langen Pausen (die Autos stehen dann an anderen Stellen).</summary>
    private static Befund Lauf(bool autosHalten)
    {
        var szene = SzeneNeu.Value;
        var gesamt = new Befund();
        foreach (var tag in (long[])[1, 2, 3])
        {
            var v = Verkehr.FuerSpieltag(szene, tag);
            Assert.NotNull(v.Schranken);
            var sch = v.Schranken!;
            if (!autosHalten)
            {
                // Gegenprobe: dieselben Schranken bewegen sich, der Verkehr sieht sie aber nicht
                sch = Schranken.Fuer(szene)!;
                v.Schranken = null;
            }
            var zeit = 0.0;
            foreach (var pause in (double[])[23, 41, 69, 7, 30])
            {
                Umlauf(szene, v, sch, gesamt, pause, ref zeit);
            }
        }
        return gesamt;
    }

    [Fact]
    public void Schranke_MitDemZug_UeberUmlaeufeUndSpieltage()
    {
        var szene = SzeneNeu.Value;
        Assert.True(szene.Zug!.Durchgehend);
        var gesamt = Lauf(autosHalten: true);
        Assert.True(gesamt.Fehler.Count == 0, string.Join("\n", gesamt.Fehler.Take(20)));
        var amZug = SzeneNeu.Value.Andreaskreuze.Count(k => Schranken.Fuer(szene)!.Stellen.Any(s => s.Kreuz == k && s.AmZug));
        Assert.True(amZug > 0);
        Assert.Equal(15 * amZug, gesamt.ZuVorDemZug);
        // Autos haben tatsaechlich vor der Schranke gewartet (sonst prueft S3 nichts)
        Assert.True(gesamt.Gewartet > 0, "kein Auto hat vor der Schranke gewartet");
    }

    /// <summary>Gegenprobe S3: halten die Autos nicht vor der Schranke, meldet die Pruefung Autos auf dem Gleis.</summary>
    [Fact]
    public void Gegenprobe_OhneHalten_AutoAufDemGleis()
    {
        var b = Lauf(autosHalten: false);
        Assert.Contains(b.Fehler, f => f.Contains("auf dem Gleis", StringComparison.Ordinal));
    }

    /// <summary>S5: ohne Zug fahren die Autos mit Schranken bitgleich wie ohne (ganzer Umlauf der Strecken plus Grenze).</summary>
    [Fact]
    public void OhneZug_AutosBitgleich()
    {
        var szene = SzeneNeu.Value;
        var mit = Verkehr.FuerSpieltag(szene, 2);
        var ohne = Verkehr.FuerSpieltag(szene, 2);
        ohne.Schranken = null;
        Assert.NotNull(mit.Schranken);
        for (var i = 0; i < 60 * 240; i++)
        {
            mit.Schranken!.Weiter(Takt, null);
            mit.Weiter(Takt, 20f, 20f);
            ohne.Weiter(Takt, 20f, 20f);
        }
        Assert.Equal(ohne.Autos.Select(a => BitConverter.SingleToInt32Bits(a.Weg)), mit.Autos.Select(a => BitConverter.SingleToInt32Bits(a.Weg)));
        Assert.All(mit.Schranken!.Stellen, s => Assert.True(s.Offen && !s.LichtAn));
    }

    /// <summary>Ohne Schalter (Spiel der App): keine beweglichen Schranken, der Verkehr kennt keine.</summary>
    [Fact]
    public void OhneSchalter_KeineSchranken()
    {
        var alt = Szene(false);
        Assert.DoesNotContain(alt.Andreaskreuze, k => k.Beweglich);
        Assert.Null(Schranken.Fuer(alt));
        Assert.Null(Verkehr.FuerSpieltag(alt, 1).Schranken);
        Assert.All(SzeneNeu.Value.Andreaskreuze, k => Assert.True(k.Beweglich));
    }

    /// <summary>
    /// Festes Netz ohne Baum und Lichter (sie bewegen sich bzw. leuchten nur beim Blinken); der Baum steht offen senkrecht ueber dem
    /// Drehpunkt und reicht geschlossen genau bis zum Ende wie bisher (Strassenmitte); die Lichter blinken im Takt, offen sind sie dunkel.
    /// </summary>
    [Fact]
    public void FestesNetz_OhneBaumUndLicht_BaumLage_Blinken()
    {
        foreach (var k in SzeneNeu.Value.Andreaskreuze)
        {
            var fest = new Netz();
            Bahnuebergang.Hinzu(fest, [k]);
            var ganz = Bahnuebergang.Bauen(k.Baum).Netz;
            Assert.Equal(ganz.AnzahlEcken - Bahnuebergang.BaumNetz(k.Baum).AnzahlEcken - Bahnuebergang.LichterNetz().AnzahlEcken, fest.AnzahlEcken);
            for (var e = 0; e < fest.AnzahlEcken; e++)
            {
                Assert.NotEqual(Bahnuebergang.Licht, fest.FarbeAn(e));
            }
            var spitze = new Vector3(0, k.Baum, 0);
            var zu = Vector3.Transform(spitze, k.BaumLage(1f));
            var ende = k.Drehpunkt + (k.ZurStrasse * k.Baum);
            Assert.True(Vector2.Distance(new Vector2(zu.X, zu.Z), ende) < 1e-4f, $"{zu} statt {ende}");
            Assert.Equal(0.24f, zu.Y, 4);
            var offen = Vector3.Transform(spitze, k.BaumLage(0f));
            Assert.True(Vector2.Distance(new Vector2(offen.X, offen.Z), k.Drehpunkt) < 1e-4f);
            Assert.Equal(0.24f + k.Baum, offen.Y, 4);
        }
        // Blinken: Takt 1 s, erste Haelfte an; nach dem Zug offen und dunkel
        var szene = SzeneNeu.Value;
        var sch = Schranken.Fuer(szene)!;
        var stelle = sch.Stellen.First(s => s.AmZug);
        var an = new List<bool>();
        for (var t = 0; t < 120; t++)
        {
            sch.Weiter(Takt, stelle.Von - 0.5f);
            an.Add(stelle.LichtAn);
        }
        // (Rand je halben Takt ein Bild Spielraum: die Zeit ist eine Summe von 1/60)
        Assert.True(an.Take(29).All(x => x) && an.Skip(31).Take(28).All(x => !x) && an.Skip(61).Take(28).All(x => x), string.Concat(an.Select(x => x ? '1' : '0')));
    }
}
