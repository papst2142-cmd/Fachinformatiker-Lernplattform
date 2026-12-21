using System.Numerics;
using System.Reflection;
using System.Text.RegularExpressions;
using Lernplattform.Core.Spiel.Probe;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Welle Grafik G2b (A 1.45.0, Weisung P12-567, Nico 1a 2a 3a): eigener Zeichen-Strang. Hier die Regeln ohne Grafikkarte: der
/// Zeichenplatz (nie zwei Teile zugleich), der Notschalter, wann ein Zwischenbild kommt, die Pruefung der Luecke (Z2), die
/// vollstaendige Kopie der Kamera und dass die Zeichen-Hilfen keinen Spielzustand und nichts von Avalonia lesen. Das echte Zeichnen
/// pruefen der Start-Test (Teil „strang“: <c>AutoMessung.ZeichenStrangAsync</c>, Z1 bis Z4 mit Gegenproben) und der Pixelvergleich.
/// </summary>
public class ZeichenStrangTests
{
    [Fact]
    public void Platz_NieZweiZugleich()
    {
        var p = new Zeichenplatz();
        Assert.Equal(Zeichenplatz.Wer.Frei, p.Jetzt);
        Assert.True(p.Nehmen(Zeichenplatz.Wer.Vorne));
        Assert.False(p.Nehmen(Zeichenplatz.Wer.Zwischen));
        Assert.False(p.Nehmen(Zeichenplatz.Wer.Vorne));
        p.Weitergeben(Zeichenplatz.Wer.Vorne, Zeichenplatz.Wer.Hinten);
        Assert.Equal(Zeichenplatz.Wer.Hinten, p.Jetzt);
        // Gegenprobe: wer den Platz nicht hat, kann ihn weder weitergeben noch freigeben
        Assert.Throws<InvalidOperationException>(() => p.Freigeben(Zeichenplatz.Wer.Vorne));
        Assert.Throws<InvalidOperationException>(() => p.Weitergeben(Zeichenplatz.Wer.Zwischen, Zeichenplatz.Wer.Frei));
        p.Freigeben(Zeichenplatz.Wer.Hinten);
        Assert.True(p.Nehmen(Zeichenplatz.Wer.Zwischen));
        p.Zuruecksetzen();
        Assert.Equal(Zeichenplatz.Wer.Frei, p.Jetzt);
        Assert.False(p.Nehmen(Zeichenplatz.Wer.Frei));
    }

    [Fact]
    public void Platz_VieleFaeden_ImmerHoechstensEiner()
    {
        var p = new Zeichenplatz();
        var drin = 0;
        var fehler = 0;
        var genommen = 0;
        Parallel.For(0, 8, i =>
        {
            var wer = i % 2 == 0 ? Zeichenplatz.Wer.Vorne : Zeichenplatz.Wer.Zwischen;
            for (var n = 0; n < 20_000; n++)
            {
                if (!p.Nehmen(wer))
                {
                    continue;
                }
                if (Interlocked.Increment(ref drin) != 1)
                {
                    Interlocked.Increment(ref fehler);
                }
                Interlocked.Increment(ref genommen);
                Interlocked.Decrement(ref drin);
                p.Freigeben(wer);
            }
        });
        Assert.Equal(0, fehler);
        Assert.True(genommen > 0);
        Assert.Equal(Zeichenplatz.Wer.Frei, p.Jetzt);
    }

    [Theory]
    [InlineData("aus", true)]
    [InlineData("AUS", true)]
    [InlineData(" aus ", true)]
    [InlineData("0", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("an", false)]
    [InlineData("1", false)]
    public void Notschalter(string? wert, bool ohne)
    {
        var grund = Zeichenstrangwahl.OhneStrang(wert);
        Assert.Equal(ohne, grund is not null);
        if (ohne)
        {
            Assert.StartsWith("Notschalter LERNPLATTFORM_3D_STRANG=", grund, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Zwischenbild_NurWennOberflaecheHaengtOderZuSpaet()
    {
        const double takt = 1000.0 / 60;
        // Oberflaeche frei und puenktlich: kein Zwischenbild
        Assert.False(Zeichenstrangwahl.ZwischenbildJetzt(0, takt, takt, 0));
        // Auftrag wartet lange genug: Zwischenbild, aber nie dichter als der Mindestabstand
        Assert.True(Zeichenstrangwahl.ZwischenbildJetzt(0.25 * takt, takt, takt, 0));
        Assert.False(Zeichenstrangwahl.ZwischenbildJetzt(0.25 * takt, 0.4 * takt, takt, 0));
        // ohne Auftrag nur, wenn zu spaet (1,25 Takte)
        Assert.False(Zeichenstrangwahl.ZwischenbildJetzt(0, 1.2 * takt, takt, 0));
        Assert.True(Zeichenstrangwahl.ZwischenbildJetzt(0, 1.25 * takt, takt, 0));
        // Bildbremse 30 Bilder/s: Abstand und „zu spaet“ nach ihr
        const double bremse = 1000.0 / 30;
        Assert.Equal(bremse, Zeichenstrangwahl.Mindestabstand(takt, bremse));
        Assert.Equal(bremse + (0.25 * takt), Zeichenstrangwahl.SpaetAbMs(takt, bremse));
        Assert.False(Zeichenstrangwahl.ZwischenbildJetzt(takt, bremse - 1, takt, bremse));
        Assert.True(Zeichenstrangwahl.ZwischenbildJetzt(0.25 * takt, bremse, takt, bremse));
    }

    [Fact]
    public void Luecke_UeberDasFensterHinaus()
    {
        double[] zeiten = [0, 16, 32, 48, 300, 316];
        // Block von 50 bis 250: vom letzten Bild davor (48) bis zum ersten danach (300)
        Assert.Equal(252, Zeichenstrangwahl.GroessteLuecke(zeiten, 50, 250));
        double[] mitZwischen = [0, 16, 32, 48, 80, 112, 144, 176, 208, 240, 272];
        Assert.Equal(32, Zeichenstrangwahl.GroessteLuecke(mitZwischen, 50, 250));
        // kein Bild im Fenster: die ganze Spanne ab dem letzten davor
        Assert.Equal(202, Zeichenstrangwahl.GroessteLuecke([0, 48], 50, 250));
        Assert.Equal(new double[] { 16, 16, 16 }, Zeichenstrangwahl.Abstaende([0, 16, 32, 48]));
    }

    [Fact]
    public void Pruefungstakt_LangsamerRechnerNachMittel()
    {
        const double takt = 1000.0 / 60;
        Assert.Equal(takt, Zeichenstrangwahl.TaktFuerPruefung(takt, []));
        Assert.Equal(takt, Zeichenstrangwahl.TaktFuerPruefung(takt, [10, 12, 14]));
        Assert.Equal(21, Zeichenstrangwahl.TaktFuerPruefung(takt, [40, 20, 21, 22, 19]));
    }

    /// <summary>
    /// Das Zwischenbild rechnet mit einer Kopie der Kamera, die je Bild mit <see cref="Kamera.ZustandVon"/> nachgezogen wird.
    /// Jedes veraenderliche Feld muss mit: der Test setzt alle Felder per Reflexion auf eigene Werte und vergleicht danach.
    /// </summary>
    [Fact]
    public void KameraZustandVollstaendig()
    {
        var quelle = new Kamera(1, 2, 20) { Sichtfeld = 33f, Grenzen = (-50, -60, 70, 80) };
        var felder = typeof(Kamera).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.True(felder.Length >= 15, "zu wenige Felder: " + felder.Length);
        var n = 0f;
        foreach (var f in felder.Where(f => !f.IsInitOnly))
        {
            n += 1;
            f.SetValue(quelle, Wert(f.FieldType, n));
        }
        var ziel = quelle.Kopie();
        Assert.All(felder, f => Assert.Equal(f.GetValue(quelle), f.GetValue(ziel)));
        var leer = new Kamera(0, 0, 10) { Sichtfeld = 33f, Grenzen = (-50, -60, 70, 80) };
        leer.ZustandVon(quelle);
        foreach (var f in felder)
        {
            Assert.True(Equals(f.GetValue(quelle), f.GetValue(leer)), "ZustandVon vergisst " + f.Name);
        }
        // Gegenprobe: ein Feld anders, der Vergleich merkt es
        var anders = felder.First(f => !f.IsInitOnly && f.FieldType == typeof(float));
        anders.SetValue(leer, -999f);
        Assert.False(Equals(anders.GetValue(quelle), anders.GetValue(leer)));
    }

    private static object Wert(Type t, float n)
    {
        if (t == typeof(float))
        {
            return n + 0.5f;
        }
        if (t == typeof(int))
        {
            return (int)n + 3;
        }
        if (t == typeof(bool))
        {
            return true;
        }
        if (t == typeof(Vector3))
        {
            return new Vector3(n, n + 1, n + 2);
        }
        if (t == typeof((float, float)))
        {
            return (n, n + 10);
        }
        if (t == typeof((float, float, float, float)))
        {
            return (n, n + 1, n + 2, n + 3);
        }
        if (t == typeof(Gelaende))
        {
            return new Gelaende([], new Dictionary<(int I, int J), float> { [((int)n, 0)] = 0.5f });
        }
        throw new InvalidOperationException("Feldart neu, bitte im Test ergaenzen: " + t);
    }

    private static string Spielordner => Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel");

    /// <summary>Was der Zeichen-Strang nie lesen darf: Spielzustand und Avalonia (gehoert der Oberflaeche).</summary>
    internal static List<string> VerboteneStellen(string quelltext) =>
        [.. Regex.Matches(Regex.Replace(quelltext, @"//[^\n]*", ""),
            @"\b_spiel\b|\bAktuellesLicht\(|\bIstDunkel\(|\bBounds\b|ActualThemeVariant|TryFindResource|RequestCompositionUpdate|\bAnfordernBild\(|RequestNextFrameRendering|\bDispatcher\b")
            .Select(m => m.Value)];

    /// <summary>Rumpf einer Methode oder Eigenschaft der Flaeche (erste Fundstelle der Erklaerung), per Klammerzaehlung.</summary>
    private static string? Rumpf(string quelltext, string name)
    {
        var m = Regex.Match(quelltext, @"(?:private|internal|public)[^;{=\n]*\b" + name + @"\([^;{]*\)\s*\{");
        if (!m.Success)
        {
            // Eigenschaft oder Methode mit „=>“ bis zum Semikolon
            var p = Regex.Match(quelltext, @"(?:private|internal|public)[^;{=\n]*\b" + name + @"(?:\([^;{]*\))?\s*=>[^;]*;");
            return p.Success ? p.Value : null;
        }
        var tiefe = 0;
        for (var i = m.Index + m.Length - 1; i < quelltext.Length; i++)
        {
            if (quelltext[i] == '{')
            {
                tiefe++;
            }
            else if (quelltext[i] == '}' && --tiefe == 0)
            {
                return quelltext[m.Index..(i + 1)];
            }
        }
        return null;
    }

    /// <summary>
    /// Offener Punkt aus Meldung P12-348 (Weisung P12-570): die Zeichen-Hilfen, die die Schicht im Strang ruft, lesen keinen
    /// Spielzustand und nichts von Avalonia; alles kommt aus der vorn gerechneten Lage. Lehre G2b: <c>AktuellesLicht()</c> in
    /// <c>ZeichnenAutos</c> rief ueber <c>AnfordernBild</c> den Compositor und warf den Strang ab.
    /// </summary>
    [Fact]
    public void ZeichenHilfen_OhneSpielzustand()
    {
        var alle = string.Join("\n", Directory.GetFiles(Spielordner, "StadtFlaeche*.cs").Order().Select(File.ReadAllText));
        var schicht = File.ReadAllText(Path.Combine(Spielordner, "StadtFlaeche.GlSchicht.cs"));
        var hilfen = Regex.Matches(schicht, @"\bf\.([A-Z]\w+)\(").Select(m => m.Groups[1].Value).Distinct().Order().ToList();
        Assert.True(hilfen.Count >= 15, "zu wenige Hilfen gefunden: " + hilfen.Count);
        var funde = new List<string>();
        var gesehen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in hilfen)
        {
            var rumpf = Rumpf(alle, name);
            Assert.True(rumpf is not null, "Rumpf nicht gefunden: " + name);
            funde.AddRange(VerboteneStellen(rumpf!).Select(s => name + ": " + s));
            // eine Stufe tiefer: Methoden und Eigenschaften der Flaeche, die die Hilfe ruft (Lehre G2b: IchTiefeNoetig las Spiel und Kamera)
            foreach (var tiefer in Regex.Matches(rumpf!, @"\b([A-Z]\w+)\b").Select(m => m.Groups[1].Value).Where(n => n != name && gesehen.Add(n)))
            {
                if (Rumpf(alle, tiefer) is { } r2)
                {
                    funde.AddRange(VerboteneStellen(r2).Select(s => name + " > " + tiefer + ": " + s));
                }
            }
        }
        funde.AddRange(VerboteneStellen(schicht).Select(s => "GlSchicht: " + s));
        Assert.True(funde.Count == 0, "Zeichen-Hilfen lesen Spiel oder Avalonia: " + string.Join("; ", funde));
        // Gegenproben: so stand es vor G2b in ZeichnenAutos und GlastuerenZeichnen
        Assert.NotEmpty(VerboteneStellen("var licht = AktuellesLicht();"));
        Assert.NotEmpty(VerboteneStellen("if (_spiel is null || innen.GlastuerZahl == 0)"));
        Assert.Equal("private bool Tief => _spiel is not null;", Rumpf("x private bool Tief => _spiel is not null; y", "Tief"));
        Assert.Equal("private int Eins() { if (true) { } return 1; }", Rumpf("private int Eins() { if (true) { } return 1; } x", "Eins"));
    }

    /// <summary>Offener Punkt aus Meldung P12-347/P12-348: Takt am PC nur, wenn er gleichmaessig kommt; sonst 0 (Bremse nach Zeit).</summary>
    [Fact]
    public void PcTakt_NurGleichmaessig()
    {
        var t = new Taktschaetzer();
        var zeit = 10.0;
        void Takte(int n, Func<int, double> abstand)
        {
            for (var i = 0; i < n; i++)
            {
                zeit += abstand(i);
                t.Takt(zeit);
            }
        }
        t.Takt(zeit);
        Takte(Taktschaetzer.Mindestens - 1, _ => 1.0 / 60);
        Assert.Equal(0, t.Hertz);
        Takte(1, _ => 1.0 / 60);
        Assert.Equal(60, t.Hertz, 3);
        // einzelne ausgelassene Takte (unter 10 %) stoeren nicht
        Takte(Taktschaetzer.Fenster, i => i % 15 == 0 ? 2.0 / 60 : 1.0 / 60);
        Assert.Equal(60, t.Hertz, 3);
        // Gegenprobe variable Bildrate: abwechselnd 16,7 und 25 ms (wie VRR) = nicht gleichmaessig, keine Zahl
        Takte(Taktschaetzer.Fenster, i => i % 2 == 0 ? 1.0 / 60 : 1.0 / 40);
        Assert.Equal(0, t.Hertz);
        // 144 Hz gleichmaessig
        Takte(Taktschaetzer.Fenster, _ => 1.0 / 144);
        Assert.Equal(144, t.Hertz, 3);
        // Pause (Fenster verdeckt): Messung beginnt neu
        Takte(1, _ => 1.0);
        Assert.Equal(0, t.Hertz);
        // ausserhalb des Bereichs (20 Hz ruckelt) gilt nicht
        Takte(Taktschaetzer.Fenster, _ => 1.0 / 20);
        Assert.Equal(0, t.Hertz);
    }
}
