using System.Numerics;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.54.0 (Weisung H-05, Weg a3 Schritt 2): Hausnetze entstehen in Hauskoordinaten und kommen am Ende an ihren Ort. Gegen den Bau in
/// Weltkoordinaten (Gegenprobe <see cref="StadtSzene.WeltKoordinatenFuerTests"/>) dasselbe Haus am selben Ort (siehe Abweichung). Und:
/// gleiche Haeuser an anderem Ort kommen aus dem Vorrat (Testkarte), ihr Netz ist dem frisch gebauten gleich (<see cref="HausVorratTests"/>).
/// </summary>
[Collection("Hausvorrat")]
public sealed class HausKoordinatenTests
{
    private static readonly Lazy<Stadt> NicoStadt = new(() =>
    {
        var f = AktiveFassung.Laden(n => File.Exists(Path.Combine(Pfade.Wurzel, n)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, n)) : null);
        return f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt));
    });

    public static TheoryData<string> Faelle => ["Sommer", "Winter|Weihnachten", "Herbst", "Testkarte"];

    private static StadtSzene Szene(string fall)
    {
        if (fall == "Testkarte")
        {
            var spiel = SpielTestkarteTests.Testkarte.Value;
            return StadtSzene.Bauen(spiel.Stadt, spiel.Ablauf.Stand, SpielGrafikTests.Bibliothek.Value, null, null, Jahreszeit.Sommer);
        }
        var teile = fall.Split('|');
        var st = TuerenNicoStadtTests.Stufen[^1];
        return StadtSzene.Bauen(NicoStadt.Value, TuerenNicoStadtTests.Stand(st), SpielGrafikTests.Bibliothek.Value, teile.Length > 1 ? teile[1] : null,
            FestDekoTests.Daten.Value, Enum.Parse<Jahreszeit>(teile[0]));
    }

    /// <summary>
    /// Weisung H-06 (Dachrand-Fund j im Werkzeug, Fassung 0 „zuhause“), Fehlerart nach P12-678: die Baupruefung findet an keinem
    /// Gebaeude etwas anderes als beim Bau in Weltkoordinaten (alle Staende von Stadt 1 in der aktiven Fassung und in Fassung 0, die das
    /// Werkzeug anlegt, Sommer und Winter; die Testkarte). Texturen und Schritte danach rechnen in der Welt, die Rundung der Kanten
    /// (0,5 mm) faellt so wie in der Pruefung. Gegenprobe <see cref="Baupruefung_WieWelt_Gegenprobe"/>.
    /// </summary>
    [Fact]
    public void Baupruefung_WieWelt()
    {
        var abweichungen = BaupruefungGegenWelt(out var gebaeude);
        Assert.True(abweichungen.Count == 0, string.Join(" | ", abweichungen.Take(8)));
        Assert.True(gebaeude > 500, gebaeude + " Gebaeude geprueft");
        TestContext.Current.SendDiagnosticMessage($"Baupruefung wie Welt: {gebaeude} Gebaeude (Staende, Fassungen, Jahreszeiten), 0 Abweichungen");
    }

    /// <summary>Gegenprobe: mit den Texturen in Hauskoordinaten (wie ad5f0f5) kommt der Dachrand-Fund j bei „zuhause“ (Fassung 0) wieder.</summary>
    [Fact]
    public void Baupruefung_WieWelt_Gegenprobe()
    {
        StadtSzene.TexturenInHauskoordinatenFuerTests = true;
        try
        {
            var abweichungen = BaupruefungGegenWelt(out _, nurFassung0: true);
            Assert.Contains(abweichungen, a => a.Contains("zuhause") && a.Contains(" j "));
        }
        finally
        {
            StadtSzene.TexturenInHauskoordinatenFuerTests = false;
        }
    }

    private static List<string> BaupruefungGegenWelt(out int gebaeude, bool nurFassung0 = false)
    {
        byte[]? Lesen(string n) => File.Exists(Path.Combine(Pfade.Wurzel, n)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, n)) : null;
        var szenen = new List<(string Name, Func<StadtSzene> Bauen)>();
        foreach (var (name, f) in nurFassung0 ? [("Fassung 0", AktiveFassung.LadenNummer(Lesen, 0))] : new[] { ("aktiv", AktiveFassung.Laden(Lesen)), ("Fassung 0", AktiveFassung.LadenNummer(Lesen, 0)) })
        {
            var stadt = f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt));
            foreach (var st in TuerenNicoStadtTests.Stufen)
            {
                foreach (var jz in nurFassung0 ? [Jahreszeit.Sommer] : (Jahreszeit[])[Jahreszeit.Sommer, Jahreszeit.Winter])
                {
                    szenen.Add(($"{name}, {st.Name}, {jz}", () => StadtSzene.Bauen(stadt, TuerenNicoStadtTests.Stand(st), SpielGrafikTests.Bibliothek.Value, null, null, jz)));
                }
            }
        }
        if (!nurFassung0)
        {
            var spiel = SpielTestkarteTests.Testkarte.Value;
            szenen.Add(("Testkarte", () => StadtSzene.Bauen(spiel.Stadt, spiel.Ablauf.Stand, SpielGrafikTests.Bibliothek.Value, null, null, Jahreszeit.Sommer)));
        }
        var abweichungen = new List<string>();
        gebaeude = 0;
        foreach (var (name, bauen) in szenen)
        {
            static string Zeile(BauFund f) => $"{f.Haus} {f.Art} {f.Text}";
            var haus = bauen().Baupruefen().Select(Zeile).Order().ToList();
            List<string> welt;
            StadtSzene.WeltKoordinatenFuerTests = true;
            try
            {
                var sz = bauen();
                gebaeude += sz.Haeuser.Count;
                welt = sz.Baupruefen().Select(Zeile).Order().ToList();
            }
            finally
            {
                StadtSzene.WeltKoordinatenFuerTests = false;
            }
            abweichungen.AddRange(haus.Except(welt).Select(z => $"{name}: neu {z}"));
            abweichungen.AddRange(welt.Except(haus).Select(z => $"{name}: weg {z}"));
        }
        return abweichungen;
    }

    [Theory]
    [MemberData(nameof(Faelle))]
    public void Hauskoordinaten_WieWelt(string fall)
    {
        var sz = Szene(fall);
        var fehler = new List<string>();
        var groesste = 0f;
        foreach (var h in sz.Haeuser)
        {
            foreach (var fern in (bool[])[false, true])
            {
                var haus = sz.HausNetz(h, fern);
                Netz welt;
                StadtSzene.WeltKoordinatenFuerTests = true;
                try
                {
                    welt = sz.HausNetz(h, fern);
                }
                finally
                {
                    StadtSzene.WeltKoordinatenFuerTests = false;
                }
                var (was, abstand) = Abweichung(welt, haus);
                groesste = MathF.Max(groesste, abstand);
                if (was is not null)
                {
                    fehler.Add($"{h.Id} {(fern ? "fern" : "nah")}: {was}");
                }
            }
        }
        TestContext.Current.SendDiagnosticMessage($"{fall}: groesste Abweichung der Kaesten {groesste}");
        Assert.True(fehler.Count == 0, fall + ": " + string.Join("; ", fehler.Take(8)));
    }

    [Fact]
    public void Testkarte_GleicheHaeuser_AusDemVorrat()
    {
        HausVorrat.Leeren();
        var sz = Szene("Testkarte");
        HausVorrat.AnFuerTests = true;
        try
        {
            foreach (var h in sz.Haeuser)
            {
                sz.HausNetz(h);
            }
        }
        finally
        {
            HausVorrat.AnFuerTests = false;
        }
        // je Haustyp ein Bau: deutlich weniger neue Netze als Haeuser
        Assert.True(HausVorrat.Treffer > 0 && HausVorrat.Neu < sz.Haeuser.Count, $"Haeuser {sz.Haeuser.Count}, neu {HausVorrat.Neu}, Treffer {HausVorrat.Treffer}");
        TestContext.Current.SendDiagnosticMessage($"Testkarte: Haeuser {sz.Haeuser.Count}, neu {HausVorrat.Neu}, Treffer {HausVorrat.Treffer}");
    }

    /// <summary>
    /// Was weicht ab (null = nichts): der Kasten um alle Ecken bis auf Rundung (1e-4) gleich, gleich viele Dreiecke bis auf 2 % (an
    /// Kanten, die genau auf einer Rundungsgrenze liegen, teilen T-Stoesse und Schutzstreifen anders), die Fenster mit Licht am selben
    /// Ort (1e-4) und gleich viele leuchtende Ecken bis auf 2 % (mindestens zwei Scheiben Spielraum). Rueckgabe dazu: groesster Abstand der Kaesten.
    /// </summary>
    private static (string? Was, float Abstand) Abweichung(Netz a, Netz b)
    {
        static (Vector3 Min, Vector3 Max) Kasten(Netz n)
        {
            var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
            for (var e = 0; e < n.AnzahlEcken; e++)
            {
                min = Vector3.Min(min, n.Ort(e));
                max = Vector3.Max(max, n.Ort(e));
            }
            return (min, max);
        }
        static int Licht(Netz n) => Enumerable.Range(0, n.AnzahlEcken).Count(e => Nachtlicht.Leuchtet(n.FarbeAn(e)));
        var (ka, kb) = (Kasten(a), Kasten(b));
        var abstand = MathF.Max(Vector3.Distance(ka.Min, kb.Min), Vector3.Distance(ka.Max, kb.Max));
        if (abstand > 1e-4f)
        {
            return ($"Kasten {ka} / {kb}", abstand);
        }
        int da = a.Indizes.Count / 3, db = b.Indizes.Count / 3;
        if (Math.Abs(da - db) > 0.02 * da)
        {
            return ($"Dreiecke {da} / {db}", abstand);
        }
        if (a.LeuchtFenster.Count != b.LeuchtFenster.Count || a.LeuchtFenster.Zip(b.LeuchtFenster).Any(x => Vector3.Distance(x.First, x.Second) > 1e-4f))
        {
            return ($"Fenster mit Licht {string.Join(" ", a.LeuchtFenster)} / {string.Join(" ", b.LeuchtFenster)}", abstand);
        }
        var (la, lb) = (Licht(a), Licht(b));
        // der Wuerfel einer Scheibe nimmt ihre auf 0,01 gerundete Mitte in der Welt; liegt sie genau auf einer Rundungsgrenze, kann er
        // in Hauskoordinaten anders fallen (Testkarte: bahnhof_2 fern je eine Scheibe, 6 Ecken; Stadt 1: keine)
        return Math.Abs(la - lb) > Math.Max(12, 0.02 * la) ? ($"leuchtende Ecken {la} / {lb}", abstand) : (null, abstand);
    }
}
