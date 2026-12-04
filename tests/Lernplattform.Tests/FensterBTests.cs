using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.51.0 Fenster b (Nico 03.12.2026 19:24 MEZ, Weisung P12-609 Punkt 2): an Bank und Amt keine gelben Lichtflaechen mehr,
/// sondern Fenster mit Rahmen; nachts leuchten je Haus genau 2 Fenster an beliebiger Seite, Unterkante ab 0,28, fest nach ihrer
/// Lage (bei jedem Bau gleich). Keine Dreiecke dazu. Gegenprobe: mit der Darstellung bis A 1.50.0 gibt es die gelben Flaechen.
/// </summary>
public sealed class FensterBTests
{
    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    private static StadtSzene Szene()
    {
        var f = AktiveFassung.Laden(Lesen);
        return StadtSzene.Bauen(f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt)), null, SpielGrafikTests.Bibliothek.Value);
    }

    private static readonly Vector3 Gelb = Netz.Farbe("#FCE7A6");

    /// <summary>Gezeichnete Ecken (in einem Dreieck) eines Netzes.</summary>
    private static IEnumerable<int> Gezeichnet(Netz netz) => netz.Indizes.Select(i => (int)i).Distinct();

    /// <summary>Gezeichnete Ecken in der gelben Lichtfarbe (auch mit Leuchtmarke) eines Netzes.</summary>
    private static int GelbeEcken(Netz netz)
    {
        var n = 0;
        foreach (var e in Gezeichnet(netz))
        {
            var f = Texturen.Lesen(netz.FarbeAn(e)).Farbe;
            f = f.X >= 3.5f ? f - new Vector3(Nachtlicht.Marke) : f;
            n += Vector3.Distance(f, Gelb) < 0.03f ? 1 : 0;
        }
        return n;
    }

    [Fact]
    public void BankUndAmt_FensterbildStattGelb_ZweiLeuchten_Fest()
    {
        var sz = Szene();
        foreach (var id in new[] { "bank", "amt" })
        {
            var haus = sz.Haeuser.Single(h => h.Id == id);
            var netz = sz.HausNetz(haus);
            var noch = sz.HausNetz(haus);
            Assert.True(netz.FensterScheiben >= 4, id + ": zu wenige Scheiben " + netz.FensterScheiben);
            Assert.Equal(Netz.LeuchtJeHaus, netz.LeuchtFenster.Count);
            Assert.All(netz.LeuchtFenster, p => Assert.True(p.Y >= Netz.UnterkanteAb, id + ": Tuerscheibe leuchtet"));
            // fest: derselbe Bau waehlt dieselben Fenster
            Assert.Equal(netz.LeuchtFenster, noch.LeuchtFenster);
            // keine gelbe Flaeche mehr, keine Dreiecke dazu
            Assert.Equal(0, GelbeEcken(netz));
            StadtSzene.FensterAltFuerTests = true;
            try
            {
                var alt = sz.HausNetz(haus);
                Assert.Equal(alt.Indizes.Count, netz.Indizes.Count);
                // nachts leuchtet nur noch das Glas der 2 Fenster (Ecken mit Leuchtmarke und Fenstermarke)
                var leuchtend = Gezeichnet(netz).Count(e => netz.FarbeAn(e).X >= 3.5f && Texturen.Lesen(netz.FarbeAn(e)).Schicht == Texturen.Fenster);
                var leuchtendAlt = Gezeichnet(alt).Count(e => alt.FarbeAn(e).X >= 3.5f);
                // (Bank: vorher viele gelbe Lichtflaechen, jetzt weniger; Amt: vorher nichts im Netz, jetzt die 2 Fenster)
                Assert.True(leuchtend > 0 && (leuchtendAlt == 0 || leuchtend < leuchtendAlt), $"{id}: leuchtend {leuchtend}, vorher {leuchtendAlt}");
            }
            finally
            {
                StadtSzene.FensterAltFuerTests = false;
            }
        }
    }

    /// <summary>Gegenprobe: bis A 1.50.0 haben Bank oder Amt gelbe Lichtflaechen; andere Haeuser bleiben ohne Fensterbild.</summary>
    [Fact]
    public void Gegenprobe_Alt_GelbeFlaechen_AndereHaeuserOhneFensterbild()
    {
        var sz = Szene();
        StadtSzene.FensterAltFuerTests = true;
        try
        {
            Assert.Contains(new[] { "bank", "amt" }, id => GelbeEcken(sz.HausNetz(sz.Haeuser.Single(h => h.Id == id))) > 0);
        }
        finally
        {
            StadtSzene.FensterAltFuerTests = false;
        }
        foreach (var haus in sz.Haeuser.Where(h => !sz.HatEigeneFenster(h)))
        {
            var netz = sz.HausNetz(haus);
            Assert.DoesNotContain(Enumerable.Range(0, netz.AnzahlEcken), e => Texturen.Lesen(netz.FarbeAn(e)).Schicht == Texturen.Fenster);
        }
    }

    /// <summary>Senkrechte Dreiecke eines Netzes in einer Fensterfarbe (gelb, dunkelblau, tuerkis; auch mit Leuchtmarke) ohne Fensterbild.</summary>
    private static int Vierecke(Netz netz)
    {
        var farben = new[] { Gelb, Netz.Farbe("#5B6B8C"), Netz.Farbe("#22D3EE") };
        var n = 0;
        for (var t = 0; t < netz.Indizes.Count / 3; t++)
        {
            var e = (int)netz.Indizes[t * 3];
            if (MathF.Abs(netz.Normale(e).Y) >= 0.3f)
            {
                continue;
            }
            var (schicht, f) = Texturen.Lesen(netz.FarbeAn(e));
            f = f.X >= 3.5f ? f - new Vector3(Nachtlicht.Marke) : f;
            n += schicht != Texturen.Fenster && f.X < 1.5f && farben.Any(g => Vector3.Distance(f, g) < 0.03f) ? 1 : 0;
        }
        return n;
    }

    /// <summary>
    /// Weisung P12-625 Punkt 2 (Nico woertlich: alle Fenster, die nur Vierecke waren, bei Eigenmodellen gegen die neuen Fenster
    /// tauschen): ueber alle Orte, Freischaltungen und Stufen der aktiven Stadt (<see cref="DaecherTests.Staende"/>) hat kein Haus
    /// ein einfarbiges Fensterviereck mehr; jedes Haus mit eigenen Fenstern hat Fensterbild und nachts genau 2 leuchtende Fenster.
    /// Gegenprobe: mit der Darstellung bis A 1.50.0 haben die eigenen Modelle Vierecke. Schreibt die Liste je Haus.
    /// </summary>
    [Fact]
    public void AlleEigenenModelle_KeinViereck_ZweiLeuchten_Gegenprobe()
    {
        var stadt = AktiveFassung.Laden(Lesen);
        var aktiv = stadt.StadtFuer(stadt.MitKarte(SpielInhaltTests.Inhalt));
        var liste = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var mitFenster = 0;
        foreach (var (name, stand) in DaecherTests.Staende())
        {
            var sz = StadtSzene.Bauen(aktiv, stand, SpielGrafikTests.Bibliothek.Value);
            foreach (var haus in sz.Haeuser)
            {
                var netz = sz.HausNetz(haus);
                Assert.True(Vierecke(netz) == 0, $"{name} {haus.Id}: {Vierecke(netz)} Fensterdreiecke ohne Fensterbild, eigen {sz.HatEigeneFenster(haus)}, Scheiben {netz.FensterScheiben}, Ecken {netz.AnzahlEcken}, Teile {haus.TeileBis - haus.TeileVon}, Stuecke {haus.StueckeBis - haus.StueckeVon}");
                int vorher;
                StadtSzene.FensterAltFuerTests = true;
                try
                {
                    vorher = Vierecke(sz.HausNetz(haus));
                }
                finally
                {
                    StadtSzene.FensterAltFuerTests = false;
                }
                if (sz.HatEigeneFenster(haus))
                {
                    mitFenster++;
                    Assert.True(vorher > 0, $"{name} {haus.Id}: Gegenprobe ohne Vierecke");
                    Assert.True(netz.FensterScheiben > 0, $"{name} {haus.Id}: keine Scheibe");
                    Assert.Equal(Netz.LeuchtJeHaus, netz.LeuchtFenster.Count);
                }
                var id = haus.Id.Split('#')[0];
                var zeile = $"{id}\tScheiben {netz.FensterScheiben}\tvorher Viereck {(vorher > 0 ? "ja" : "nein")}\tjetzt Rahmen {(netz.FensterScheiben > 0 ? "ja" : "nein")}";
                if (!liste.TryGetValue(id, out var alt) || !alt.Contains(zeile, StringComparison.Ordinal))
                {
                    liste[id] = alt is null ? zeile : alt + " | " + name + ": " + zeile;
                }
            }
        }
        Assert.True(mitFenster > 10, "zu wenige Haeuser mit eigenen Fenstern: " + mitFenster);
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_FENSTERLISTE") is { Length: > 0 } ziel)
        {
            File.WriteAllLines(ziel, liste.Values);
        }
    }

    /// <summary>
    /// Fund P12-376 (Bilder P12-625): die tuerkisen Fenster des Rechenzentrums im Lokschuppen bleiben mit Fensterbild tuerkis (Scheiben mit
    /// <see cref="Netz.TuerkisZusatz"/> im Blau, der Shader zeichnet Glas und Licht tuerkis). Gegenprobe: Bank und Amt haben keine
    /// tuerkise Scheibe, und ohne Rechenzentrum hat auch der Lokschuppen keine.
    /// </summary>
    [Fact]
    public void Rechenzentrum_BleibtTuerkis_Gegenprobe()
    {
        var stadt = AktiveFassung.Laden(Lesen);
        var aktiv = stadt.StadtFuer(stadt.MitKarte(SpielInhaltTests.Inhalt));
        var tuerkis = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (name, stand) in DaecherTests.Staende())
        {
            var sz = StadtSzene.Bauen(aktiv, stand, SpielGrafikTests.Bibliothek.Value);
            foreach (var haus in sz.Haeuser.Where(sz.HatEigeneFenster))
            {
                var netz = sz.HausNetz(haus);
                var zahl = Gezeichnet(netz).Count(e => Texturen.Lesen(netz.FarbeAn(e)).Schicht == Texturen.Fenster && netz.FarbeAn(e).Z > 1.5f);
                var id = name + " " + haus.Id.Split('#')[0];
                tuerkis[id] = tuerkis.GetValueOrDefault(id) + zahl;
            }
        }
        Assert.Contains(tuerkis, t => t.Key.EndsWith(" lokschuppen", StringComparison.Ordinal) && t.Value > 0);
        Assert.Contains(tuerkis, t => t.Key.EndsWith(" lokschuppen", StringComparison.Ordinal) && t.Value == 0);
        Assert.All(tuerkis.Where(t => !t.Key.EndsWith(" lokschuppen", StringComparison.Ordinal)), t => Assert.Equal(0, t.Value));
    }

    /// <summary>
    /// Chat-Fund P12-624 Punkt 7 (helle Striche am Amt, im Winter mit Schnee): ein Fenster, das eine Tuer zudeckt, bleibt nicht als
    /// duenner Kasten vor der Wand stehen (er bleibt in den Teilen, wird aber nicht gezeichnet). Gegenprobe: bis A 1.50.0 stehen am Amt solche Kaesten (in Wandfarbe).
    /// </summary>
    [Fact]
    public void ZugedeckteFenster_KeinKastenVorDerWand_Gegenprobe()
    {
        static int Kaesten(StadtSzene sz)
        {
            var haus = sz.Haeuser.Single(h => h.Id == "amt");
            var n = 0;
            for (var i = haus.TeileVon; i < haus.TeileBis; i++)
            {
                var f = sz.Teile[i];
                var (dx, dy, dz) = (f.X2 - f.X1, f.Y2 - f.Y1, f.Z2 - f.Z1);
                var duenn = MathF.Min(MathF.Abs(dx), MathF.Abs(dz)) is > 0.001f and < 0.035f;
                // Kasten in der Wandfarbe des Hauses (erster Block)
                // gezeichnet wird ein Teil nur, wenn er nicht zugedeckt ist (StadtSzene.TeilHinzu)
                n += duenn && MathF.Abs(dy) > 0.001f && f.Farbe == sz.Teile[haus.TeileVon].Farbe && !sz.ZugedeckteFenster.Contains(i) ? 1 : 0;
            }
            return n;
        }
        var neu = Szene();
        Assert.Equal(0, Kaesten(neu));
        var amt = neu.Haeuser.Single(h => h.Id == "amt");
        Assert.Contains(neu.ZugedeckteFenster, i => i >= amt.TeileVon && i < amt.TeileBis);
        StadtSzene.FensterAltFuerTests = true;
        try
        {
            Assert.True(Kaesten(Szene()) > 0, "Gegenprobe: bis A 1.50.0 keine zugedeckten Kaesten am Amt");
        }
        finally
        {
            StadtSzene.FensterAltFuerTests = false;
        }
    }
}
