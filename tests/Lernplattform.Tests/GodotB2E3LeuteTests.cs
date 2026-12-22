using System.Numerics;
using System.Text.Json;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.62.0 (Weisung P12-861 Schritt E3, Kurzplan B2P-30 F3 = a und F5 = a): Leute als 3D-Figuren. Nicos Ziel: jede Person sieht
/// immer gleich aus (fest aus ihrer Kennung, Spielstaende und Fingerabdruecke unberuehrt), meist Alltagskleidung, Bauer und
/// Waldlaeufer etwa 1 von 10; Wartende ruhig, ein Netz je Koerper; Messpunkt 1/10/16 Leute draussen und drinnen.
/// </summary>
public sealed class GodotB2E3LeuteTests
{
    private static string Godot(string datei) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.Godot", "src", datei));

    [Fact]
    public void Aussehen_FestAusDerKennung_UndEingabeUnveraendert()
    {
        var eingabe = new PyObjekt { { "haut", "oliv" }, { "frisur", "locken" }, { "haarfarbe", "schwarz" }, { "oberteil", "cyan" } };
        var vorher = PythonJson.Text(eingabe);
        var a = LeuteWahl.Aussehen(eingabe, "jonas");
        var b = LeuteWahl.Aussehen(eingabe, "jonas");
        Assert.Equal(PythonJson.Text(a), PythonJson.Text(b));
        // das Aussehen der Person bleibt (nur Koerper und Kleidung kommen dazu), die Eingabe selbst unveraendert
        Assert.Equal(vorher, PythonJson.Text(eingabe));
        Assert.Equal("oliv", Py.Str(a.First(x => x.Key == "haut").Value));
        Assert.Equal("locken", Py.Str(a.First(x => x.Key == "frisur").Value));
        Assert.Equal("mann", Py.Str(a.First(x => x.Key == "koerper").Value));
        // ohne Aussehen: jedes Teil fest aus der Kennung, gueltige Wahl
        var e1 = LeuteWahl.Aussehen(null, "p-17");
        Assert.Equal(PythonJson.Text(e1), PythonJson.Text(LeuteWahl.Aussehen(null, "p-17")));
        foreach (var (teil, wahl) in Aussehen.Teile)
        {
            Assert.Contains(wahl, w => w.Kennung == Py.Str(e1.First(x => x.Key == teil).Value));
        }
        // Gegenprobe: andere Kennungen geben nicht alle dasselbe Aussehen
        Assert.True(Enumerable.Range(0, 20).Select(i => PythonJson.Text(LeuteWahl.Aussehen(null, "p-" + i))).Distinct().Count() > 10);
    }

    [Fact]
    public void Zahl_IstFest_NichtGetHashCode()
    {
        // feste Werte (FNV-1a mit Lawine): gleich auf jedem Geraet und in jedem Programmlauf
        Assert.Equal(LeuteWahl.Zahl("sabine"), LeuteWahl.Zahl("sabine"));
        Assert.NotEqual(LeuteWahl.Zahl("p1"), LeuteWahl.Zahl("p2"));
        Assert.DoesNotContain("GetHashCode", Godot(Path.Combine("Logik", "LeuteWahl.cs")).Split("summary>")[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void Verteilung_MeistAlltag_BauerUndWaldlaeuferEtwaEinVonZehn_HalbMannHalbFrau()
    {
        const int N = 20000;
        var kleidung = Enumerable.Range(0, N).Select(i => LeuteWahl.Kleidung("k" + i)).GroupBy(k => k).ToDictionary(g => g.Key, g => g.Count());
        Assert.InRange(kleidung["alltag"] / (double)N, 0.88, 0.92);
        Assert.InRange(kleidung["peasant"] / (double)N, 0.04, 0.06);
        Assert.InRange(kleidung["ranger"] / (double)N, 0.04, 0.06);
        var frauen = Enumerable.Range(0, N).Count(i => LeuteWahl.Koerper("k" + i) == "frau");
        Assert.InRange(frauen / (double)N, 0.47, 0.53);
    }

    /// <summary>Jede Person mit Namen in den Spiel-Inhalten hat einen festen Koerper passend zum Namen (neue Person = Test rot).</summary>
    [Fact]
    public void BekannteKoerper_DeckenAllePersonenDerInhalte()
    {
        var ids = new Dictionary<string, string>();
        void Gehe(JsonElement e)
        {
            if (e.ValueKind == JsonValueKind.Object)
            {
                if (e.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && e.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String
                    && (e.TryGetProperty("aussehen", out _) || e.TryGetProperty("platz", out _)))
                {
                    ids.TryAdd(id.GetString()!, n.GetString()!);
                }
                foreach (var p in e.EnumerateObject()) { Gehe(p.Value); }
            }
            else if (e.ValueKind == JsonValueKind.Array)
            {
                foreach (var x in e.EnumerateArray()) { Gehe(x); }
            }
        }
        foreach (var ordner in new[] { "inhalte", "inhalte_csharp" })
        {
            foreach (var f in Directory.EnumerateFiles(Path.Combine(Pfade.Wurzel, ordner), "*.json", SearchOption.AllDirectories))
            {
                try { Gehe(JsonDocument.Parse(File.ReadAllText(f)).RootElement); } catch (JsonException) { }
            }
        }
        Assert.True(ids.Count >= 25, "zu wenige Personen gefunden: " + ids.Count);
        foreach (var (id, name) in ids)
        {
            Assert.True(LeuteWahl.BekannteKoerper.ContainsKey(id), $"Person ohne festen Koerper: {id} ({name})");
        }
        // Stichproben nach dem Vornamen
        Assert.Equal("frau", LeuteWahl.Koerper("sabine"));
        Assert.Equal("mann", LeuteWahl.Koerper("jonas"));
        Assert.Equal("frau", LeuteWahl.Koerper("arendt"));
        Assert.Equal("mann", LeuteWahl.Koerper("yildirim"));
    }

    [Fact]
    public void Wartende_FestJeHaltestelle_GueltigeWahl_BeideKoerper()
    {
        var koerper = new HashSet<string>();
        for (var h = 0; h < 100; h++)
        {
            var w = LeuteWahl.Wartend(h);
            Assert.Equal(w, LeuteWahl.Wartend(h));
            Assert.InRange(w.Haut, 0, Aussehen.WahlFuer("haut").Count - 1);
            Assert.InRange(w.Haar, 0, Aussehen.WahlFuer("haarfarbe").Count - 1);
            Assert.InRange(w.Oberteil, 0, Aussehen.WahlFuer("oberteil").Count - 1);
            koerper.Add(w.Koerper);
        }
        Assert.Equal(["frau", "mann"], koerper.Order());
        // der Shader kennt genau so viele Farben je Teil (uHaut[4], uHaar[5], uOben[5])
        var licht = Godot(Path.Combine("Figuren", "FigurLicht.cs"));
        Assert.Contains($"uniform vec3 uHaut[{Aussehen.WahlFuer("haut").Count}];", licht, StringComparison.Ordinal);
        Assert.Contains($"uniform vec3 uHaar[{Aussehen.WahlFuer("haarfarbe").Count}];", licht, StringComparison.Ordinal);
        Assert.Contains($"uniform vec3 uOben[{Aussehen.WahlFuer("oberteil").Count}];", licht, StringComparison.Ordinal);
    }

    /// <summary>Die 3D-Wartenden stehen genau dort, wo die alten standen (gleiche Auswahl und Reihenfolge wie <see cref="LeuteAnsicht.WartendeLagen"/>).</summary>
    [Fact]
    public void WartendeSichtbar_GleichDerAuswahlDerLagen()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var v = Verkehr.Fuer(szene);
        foreach (var halb in (bool[])[false, true])
        {
            var lagen = new Matrix4x4[v.Wartende.Count];
            var stellen = new int[v.Wartende.Count];
            var n = LeuteAnsicht.WartendeLagen(v, szene.Grafik!, halb, lagen);
            Assert.True(n > 0);
            Assert.Equal(n, LeuteAnsicht.WartendeSichtbar(v, halb, stellen));
            var fm = szene.Grafik!.Modell(FestVerkehr.WartendModell)!;
            for (var i = 0; i < n; i++)
            {
                var unten = Vector3.Transform(new Vector3((fm.Min.X + fm.Max.X) / 2, fm.Min.Y, (fm.Min.Z + fm.Max.Z) / 2), lagen[i]);
                Assert.Equal(v.Wartende[stellen[i]].Ort.X, unten.X, 4);
                Assert.Equal(v.Wartende[stellen[i]].Ort.Y, unten.Z, 4);
            }
        }
        // Gegenprobe: zu viele Fahrzeuge = keine Wartenden
        var voll = Verkehr.Fuer(szene);
        while (voll.Autos.Count < LeuteAnsicht.AutosHoechstens) { voll.Autos.Add(voll.Autos[0]); }
        Assert.Equal(0, LeuteAnsicht.WartendeSichtbar(voll, false, new int[voll.Wartende.Count]));
    }

    /// <summary>Bau im Godot-Teil: Personen drinnen als zusammengelegte 3D-Figur (Nah/Fern nach Abstand), Wartende aus der 3D-Figur,
    /// je Bild keine Wahl neu (Tabelle beim Aufbau), Messpunkt mit 1/10/16 draussen und drinnen, Grenzen der Stufen unveraendert.</summary>
    [Fact]
    public void GodotTeil_LeuteAls3DFiguren_UndMesspunkt()
    {
        var leute = Godot("Haupt.Leute.cs");
        Assert.Contains("new Spielfigur(LeuteWahl.Aussehen(p.Aussehen, p.Id), zusammen: true, nahBis: LeuteNahBisM * Innenraum.Meter)", leute, StringComparison.Ordinal);
        Assert.Contains("= wahl[_wartendStellen[i]]", leute, StringComparison.Ordinal);
        Assert.DoesNotContain("LeuteAnsicht.WartendNetz", leute, StringComparison.Ordinal);
        var zeichnen = leute[leute.IndexOf("partial void BewegtLeuteZeichnen", StringComparison.Ordinal)..leute.IndexOf("partial void BewegtLeuteWeg", StringComparison.Ordinal)];
        Assert.DoesNotContain("LeuteWahl.", zeichnen, StringComparison.Ordinal);
        var mess = Godot("Haupt.MessLeute.cs");
        Assert.Contains("[(true, 1), (true, 10), (true, 16), (false, 1), (false, 10), (false, 16)]", mess, StringComparison.Ordinal);
        var laeufe = Godot("Haupt.Laeufe.cs");
        Assert.Contains("dreiecke <= 125_000 && aufrufe <= 32", laeufe, StringComparison.Ordinal);
        Assert.Contains("dreiecke <= 160_000 && aufrufe <= 40", laeufe, StringComparison.Ordinal);
        Assert.Contains("dreiecke <= 200_000 && aufrufe <= 48", laeufe, StringComparison.Ordinal);
    }

    /// <summary>A 1.67.1 (Sammelliste 616): Festgestalten haben keine Wartenden, die Autos danach schon. Die Wahl passt immer zum
    /// Verkehr, der gerade gezeichnet wird (vorher Ausnahme in jedem Bild nach dem Wechsel, die Wartenden fehlten).</summary>
    [Fact]
    public void Wartende_WahlPasstNachDemTauschDesVerkehrs()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var fest = new BewegtTakt(szene, null, VerkehrAnsicht.Bauen(szene, FestVerkehr.Satz.Halloween, SpielGrafikTests.Bibliothek.Value, false).Verkehr).Verkehr;
        var autos = new BewegtTakt(szene, null).Verkehr;
        Assert.Empty(fest.Wartende);
        Assert.NotEmpty(autos.Wartende);
        var wahl = new WartendeWahl();
        foreach (var verkehr in (Verkehr[])[fest, autos, fest, autos])
        {
            var je = wahl.Fuer(verkehr);
            Assert.Equal(verkehr.Wartende.Select(w => LeuteWahl.Wartend(w.Haltestelle)), je);
            // je Bild keine neuen Objekte
            Assert.Same(je, wahl.Fuer(verkehr));
        }
        // das Spiel zeichnet mit dieser Wahl, nie mit einer vom Aufbau der Stadt
        Assert.Contains("_wartendWahl.Fuer(takt.Verkehr)", Godot("Haupt.Leute.cs"), StringComparison.Ordinal);
    }
}
