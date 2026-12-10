using System.Numerics;
using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Tests;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// A 1.51.0 / S 0.78.0 (Welle G5c, Weisungen P12-597 3b, P12-606 Punkt 1, P12-619 Punkt 3; Abnahmesaetze Meldung P12-365):
/// der Pinsel malt auch unter 0 (Senke), eine Senke fuellt sich bis zum festen Wasserspiegel, ueber einer Senke wird jede
/// Strasse von selbst zur Bruecke (Platte, offenes Gelaender, Bogen V2b), die Figur geht ueber die Bruecke und nie ins Wasser.
/// Formate: nur mit Senke fistadt 7 und fisbau 9. Gegenproben: Heben bleibt an der Strasse gesperrt; ohne Senke keine Bruecke.
/// Grundlage: leere Stadt 30 × 20, Strasse (2; 10)–(28; 10) mit Gehweg 0,35, Senke quer darunter bei x = 15.
/// </summary>
public class SenkeBrueckeTests
{
    private static Spieldaten D => Daten.Spiel;

    private static List<object?> P(double x, double y) => [x, y];

    private static Projekt MitStrasse(string name)
    {
        var p = Projekt.Neu(name, D, Daten.NeueAblage(), null, (30, 20));
        p.AussenAendern("Strasse", a => Aussen.Landschaft(a).Add(new PyObjekt
        {
            { "typ", "strasse" }, { "punkte", new List<object?> { P(2, 10), P(28, 10) } }, { "gehweg", 0.35 },
        }));
        return p;
    }

    private static readonly Vector2[] Quer = [new(15, 5), new(15, 15)];

    /// <summary>Senke quer unter der Strasse: 12 Zuege „Senken“ mit 0,1 (Mitte -1,2), Sperre der Senke wie im Werkzeug.</summary>
    private static Projekt MitSenke()
    {
        var p = MitStrasse("Senke");
        for (var i = 0; i < 12; i++)
        {
            Assert.True(p.AussenAendern("Senke", a => AussenBearbeitung.Pinselzug(a, PinselArt.Senken, Quer, 2f, 0.1f, p.PinselMalbar(), p.PinselMalbar(senke: true)) > 0));
        }
        return p;
    }

    private static StadtSzene Szene(Projekt p) =>
        Ansicht3D.Bauen(Aussen.Fassung(p.AussenStand, D.Fassung, new PyObjekt(), 1, null, "t", "", ""), D, Ansicht3D.Einstellung.Standard).Szene;

    [Fact]
    public void Pinsel_SenkeUnterDerStrasse_PruefungGruen_HebenDortGesperrt_Gegenprobe()
    {
        var p = MitSenke();
        var g = AussenBearbeitung.GelaendeVon(p.AussenStand)!;
        Assert.True(g.Hoehe(15, 10) < -1f, "unter der Strasse keine Senke: " + g.Hoehe(15, 10));
        Assert.True(g.Hoehe(15, 7) < -1f);
        Assert.DoesNotContain(p.PruefenAussen(), f => f.Rot && f.Text.StartsWith("Gemaltes Gelände", StringComparison.Ordinal));
        // Gegenprobe: Heben an derselben Stelle bleibt an der Strasse gesperrt (P12-254), daneben hebt es
        var q = MitStrasse("Heben");
        for (var i = 0; i < 3; i++)
        {
            q.AussenAendern("Heben", a => AussenBearbeitung.Pinselzug(a, PinselArt.Heben, Quer, 2f, 0.1f, q.PinselMalbar(), q.PinselMalbar(senke: true)));
        }
        var gh = AussenBearbeitung.GelaendeVon(q.AussenStand)!;
        Assert.Equal(0f, gh.Hoehe(15, 10));
        Assert.True(gh.Hoehe(15, 5) > 0f);
        // Gegenprobe: die Senke unter einer Strasse mit der Regel der Huegel waere rot gewesen (Abstand zur Strasse)
        var r = MitStrasse("Senke alt");
        r.AussenAendern("Senke", a => AussenBearbeitung.Pinselzug(a, PinselArt.Senken, Quer, 2f, 0.1f, r.PinselMalbar()));
        Assert.Equal(0f, AussenBearbeitung.GelaendeVon(r.AussenStand)?.Hoehe(15, 10) ?? 0f);
    }

    [Fact]
    public void Szene_BrueckeVonSelbst_FigurGehtDarueber_NieInsWasser_Gegenprobe()
    {
        var sz = Szene(MitSenke());
        var g = sz.Gelaende!;
        Assert.NotNull(g.Senke);
        // Bruecke: ein Deck ueber der Senke, Bogen (V2b) mit Laibung und Stirnwaenden
        Assert.Single(g.Decks);
        Assert.True(sz.Boegen.Count >= StadtSzene.BogenStuecke, "kein Bogen: " + sz.Boegen.Count);
        Assert.Equal(0f, sz.BodenHoehe(15, 10));
        Assert.Equal(0f, sz.BodenHoehe(15, 10.53f));
        // Wasser: daneben steht der Boden auf dem Wasserspiegel
        Assert.Equal(Gelaende.Wasserspiegel + Gelaende.Ueber, sz.BodenHoehe(15, 7), 3);
        // Figur: auf dem Gehweg der Bruecke frei, im Wasser nie
        Assert.True(sz.Laufraster.KannStehen(15, 10.53) && !sz.Laufraster.FeinGesperrt(15, 10.53), "Gehweg auf der Bruecke gesperrt");
        Assert.True(sz.Laufraster.KannStehen(15, 9.47) && !sz.Laufraster.FeinGesperrt(15, 9.47), "Gehweg auf der Bruecke gesperrt");
        var wasser = 0;
        var funde = new List<string>();
        var (x1, z1, x2, z2) = g.Senke!.Value;
        for (var x = x1; x <= x2; x += 0.05f)
        {
            for (var z = z1; z <= z2; z += 0.05f)
            {
                if (g.AufDeck(x, z) || g.Hoehe(x, z) >= Gelaende.Wasserspiegel)
                {
                    continue;
                }
                wasser++;
                if (sz.Laufraster.KannStehen(x, z) && !sz.Laufraster.FeinGesperrt(x, z) && funde.Count < 10)
                {
                    funde.Add($"Figur im Wasser bei {x:F2}/{z:F2}");
                }
            }
        }
        Assert.True(wasser > 500, "zu wenige Stellen im Wasser: " + wasser);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        // die Figur kommt ueber die Bruecke von einer Seite der Senke auf die andere (Weg vorhanden)
        Assert.NotEmpty(sz.Laufraster.Weg((10, 10.53), (20, 10.53)));
        // Wasser im Netz: Ecken auf dem Wasserspiegel tragen die Marke Wasser (Wellen, im Winter Eis)
        var netz = sz.NetzBauen(false, Instanzplan.Leer);
        var e = netz.EckenFeld;
        var marke = 0;
        for (var i = 0; i + Netz.Zahlen <= e.Length; i += Netz.Zahlen)
        {
            if (MathF.Abs(e[i + 1] - (Gelaende.Wasserspiegel + Gelaende.Ueber)) < 0.002f && e[i + 7] > 15.5f && (int)MathF.Floor(e[i + 7] / 16f) - 1 == Texturen.Wasser)
            {
                marke++;
            }
        }
        Assert.True(marke >= 4, "Wasser der Senke ohne Marke: " + marke);
        // Boeschung: jedes Dreieck mit der zweiten Marke (Kies, Blau) traegt sie auf allen drei Ecken gleich, sonst zeigt der
        // Shader Streifen aus allen Texturen (selbst gefunden an den Bildern der Senke in Stadt 1)
        var ef = e.ToArray();
        int Zweite(uint ecke) => ef[(ecke * Netz.Zahlen) + 8] > 15.5f ? (int)MathF.Floor(ef[(ecke * Netz.Zahlen) + 8] / 16f) : 0;
        var kies = 0;
        var streifen = new List<string>();
        for (var d = 0; d + 2 < netz.Indizes.Count; d += 3)
        {
            var (a, b2, c) = (Zweite(netz.Indizes[d]), Zweite(netz.Indizes[d + 1]), Zweite(netz.Indizes[d + 2]));
            if (a + b2 + c == 0)
            {
                continue;
            }
            kies++;
            if ((a != b2 || b2 != c) && streifen.Count < 5)
            {
                streifen.Add($"Dreieck {d / 3}: {a} {b2} {c}");
            }
        }
        Assert.True(kies > 100, "Boeschung ohne Kies: " + kies);
        Assert.True(streifen.Count == 0, string.Join("\n", streifen));
        // Gegenprobe: ohne Senke keine Bruecke, kein Bogen, Boden ganz
        var ohne = Szene(MitStrasse("ohne"));
        Assert.Null(ohne.Gelaende?.Senke);
        Assert.Empty(ohne.Boegen);
        Assert.Equal(2, ohne.BodenTeile);
    }

    /// <summary>
    /// Chat-Fund P12-624 Punkt 2: das Netz des Gelaendes deckt das ganze Loch im Boden (Rechteck der Senke mit
    /// <see cref="Gelaende.RandRaster"/>), sonst bleibt am Rand ein Spalt (Himmel, Seite des Wassers). Gegenprobe: mit dem Bereich
    /// nur um die gemalten Punkte (ein Raster Rand) fehlen Zellen im aeusseren Ring.
    /// </summary>
    [Fact]
    public void Gelaende_NetzDecktGanzesLoch_Gegenprobe()
    {
        var g = Szene(MitSenke()).Gelaende!;
        var (x1, z1, x2, z2) = g.Senke!.Value;
        const float r = Gelaende.Raster;
        var zellen = g.Zellen(r, 1000, 1000).ToHashSet();
        var fehlt = new List<string>();
        var alt = 0;
        float ax1 = float.MaxValue, az1 = float.MaxValue, ax2 = float.MinValue, az2 = float.MinValue;
        foreach (var ((i, j), _) in g.Gemalt)
        {
            (ax1, az1, ax2, az2) = (MathF.Min(ax1, (i - 1) * r), MathF.Min(az1, (j - 1) * r), MathF.Max(ax2, (i + 1) * r), MathF.Max(az2, (j + 1) * r));
        }
        for (var s = (int)MathF.Round(x1 / r); s < (int)MathF.Round(x2 / r); s++)
        {
            for (var z = (int)MathF.Round(z1 / r); z < (int)MathF.Round(z2 / r); z++)
            {
                if (!zellen.Contains((s, z)) && fehlt.Count < 5)
                {
                    fehlt.Add($"Zelle {s}/{z} fehlt");
                }
                alt += s * r < ax1 - 0.001f || (s + 1) * r > ax2 + 0.001f || z * r < az1 - 0.001f || (z + 1) * r > az2 + 0.001f ? 1 : 0;
            }
        }
        Assert.True(fehlt.Count == 0, string.Join("\n", fehlt));
        Assert.True(alt > 0, "Gegenprobe: der alte Bereich deckte schon alles");
        // fern (Raster 1,0): jeder Punkt des Rechtecks liegt in einer Zelle des fernen Netzes
        const float rf = Gelaende.RasterFern;
        var fern = g.Zellen(rf, 1000, 1000).ToHashSet();
        var fehltFern = new List<string>();
        for (var x = x1 + 0.01f; x < x2; x += 0.25f)
        {
            for (var z = z1 + 0.01f; z < z2; z += 0.25f)
            {
                if (!fern.Contains(((int)MathF.Floor(x / rf), (int)MathF.Floor(z / rf))) && fehltFern.Count < 5)
                {
                    fehltFern.Add($"fern: {x:F2}/{z:F2} ohne Zelle");
                }
            }
        }
        Assert.True(fehltFern.Count == 0, string.Join("\n", fehltFern));
    }

    [Fact]
    public void Formate_NurMitSenke_Fistadt7_Fisbau9()
    {
        // S 0.81.0: mit der neuen Uhr (Nenner) bekommt die Stadt-Datei 8, auch mit Senke; das Projekt einer leeren Stadt speichert
        // die Uhr nicht (sie kommt beim Oeffnen aus der Vorgabe des Werkzeugs) und bleibt bei 9
        var mitNenner = MitSenke();
        Assert.Contains("\"formatversion\": 8,", Encoding.UTF8.GetString(mitNenner.Exportieren(new DateTime(2026, 12, 4, 6, 0, 0, DateTimeKind.Utc))), StringComparison.Ordinal);
        mitNenner.Speichern(vonHand: true);
        Assert.Contains("\"formatversion\": 9,", File.ReadAllText(mitNenner.Datei), StringComparison.Ordinal);
        Assert.DoesNotContain(Lernplattform.Core.Spiel.Probe.Gehuhr.NennerSchluessel, File.ReadAllText(mitNenner.Datei), StringComparison.Ordinal);
        Assert.False(Projekt.Oeffnen(mitNenner.Datei, D, Daten.NeueAblage()).NurLesen);
        // ohne Nenner (Uhr wie bis S 0.80.4) gilt die Regel der Senke wie bisher
        using var uhr = new UhrEineMinute();
        var p = MitSenke();
        Assert.Contains("\"formatversion\": 7,", Encoding.UTF8.GetString(p.Exportieren(new DateTime(2026, 12, 4, 6, 0, 0, DateTimeKind.Utc))), StringComparison.Ordinal);
        p.Speichern(vonHand: true);
        Assert.Contains("\"formatversion\": 9,", File.ReadAllText(p.Datei), StringComparison.Ordinal);
        Assert.False(Projekt.Oeffnen(p.Datei, D, Daten.NeueAblage()).NurLesen);
        // Gegenprobe: dieselbe Stadt mit Huegel statt Senke bleibt bei den alten Nummern
        var q = MitStrasse("Huegel");
        q.AussenAendern("Heben", a => AussenBearbeitung.Pinselzug(a, PinselArt.Heben, [new(15, 15), new(16, 15)], 1f, 0.1f));
        Assert.DoesNotContain("\"formatversion\": 7,", Encoding.UTF8.GetString(q.Exportieren(new DateTime(2026, 12, 4, 6, 0, 0, DateTimeKind.Utc))), StringComparison.Ordinal);
        q.Speichern(vonHand: true);
        Assert.DoesNotContain("\"formatversion\": 9,", File.ReadAllText(q.Datei), StringComparison.Ordinal);
    }
}
