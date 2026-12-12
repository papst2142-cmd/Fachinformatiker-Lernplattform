using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.62.0 (Weisungen P12-883/884, Nico: „Normales Mass ist 2 m Laenge bei einem Bett und Breite von kleinem Bett 0,90 m
/// und grossem Bett 1,40 m“): die Datei <c>inhalte_csharp/spiel/betten.json</c> ist genau das Ergebnis von
/// <see cref="BettMasse.Erzeugen"/>; danach hat jede Liegeflaeche (Wohnungs-Moebel, Moebelhaus in innenraeume.json und in der
/// aktiven Stadt-Fassung, Werkzeug-Katalog) eine Matratze von 2,00 m und die Breite ihres Typs, und jedes feste Bett passt in seinen
/// Raum (in der Wand nichts, kein anderes Moebel bedeckt, die Startmatratze steht ohne Platzproblem). Neu schreiben (nur nach einer
/// Aenderung der Rechnung, nie von Hand): <c>LERNPLATTFORM_BETTEN_SCHREIBEN=1</c>.
/// </summary>
public sealed class BettMasseTests
{
    private static string Pfad => Path.Combine(Pfade.Wurzel, "inhalte_csharp", "spiel", "betten.json");

    /// <summary>Die Bettmasse aus der Datei im Repo.</summary>
    internal static readonly Lazy<GrundrisseBreit.Daten> Daten = new(() => GrundrisseBreit.Lesen(File.Exists(Pfad) ? File.ReadAllBytes(Pfad) : null));

    /// <summary>Alles, was Spiel und Werkzeug einsetzen: breite Grundrisse, danach die Bettmasse.</summary>
    internal static readonly Lazy<GrundrisseBreit.Daten> Alle = new(() => GrundrisseBreitTests.Daten.Value.Mit(Daten.Value));

    private static PyObjekt InhaltBreit => GrundrisseBreit.Einsetzen(SpielInhaltTests.InhaltSchmal, GrundrisseBreit.Inhalt, GrundrisseBreitTests.Daten.Value);

    private static PyObjekt InnenBreit => GrundrisseBreit.Einsetzen(SpielInnenraumTests.InnenraeumeAlt.Value, GrundrisseBreit.Innenraeume, GrundrisseBreitTests.Daten.Value);

    private static IEnumerable<PyObjekt> Liegemoebel(object? o)
    {
        if (o is PyObjekt m)
        {
            if (Py.Hat(m, "typ") && Py.Str(m["typ"]) is "bett" or "matratze" && Py.Hat(m, "w"))
            {
                yield return m;
            }
            foreach (var (_, v) in m)
            {
                foreach (var x in Liegemoebel(v))
                {
                    yield return x;
                }
            }
        }
        else if (o is List<object?> l)
        {
            foreach (var x in l.SelectMany(Liegemoebel))
            {
                yield return x;
            }
        }
    }

    private static void MassePruefen(PyObjekt m)
    {
        var doppel = BettMasse.Doppel(m);
        var breiteM = Py.F(m["w"]) * 0.6;
        var matratzeM = Py.F(m["h"]) * 0.6 * BettMasse.MatratzeAnteil;
        Assert.True(Math.Abs(matratzeM - 2.0) < 1e-9, $"{PythonJson.Standard(m)}: Matratze {matratzeM:F3} m statt 2,00 m");
        Assert.True(Math.Abs(breiteM - (doppel ? 1.4 : 0.9)) < 1e-9, $"{PythonJson.Standard(m)}: Breite {breiteM:F3} m");
    }

    [Fact]
    public void Datei_GenauDasErzeugte_JedeLiegeflaeche_2m_UndBreiteIhresTyps()
    {
        var text = BettMasse.Schreiben(BettMasse.Erzeugen(InhaltBreit, InnenBreit));
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_BETTEN_SCHREIBEN") == "1")
        {
            File.WriteAllText(Pfad, text, new System.Text.UTF8Encoding(false));
        }
        Assert.True(File.Exists(Pfad), "betten.json fehlt");
        Assert.Equal(text, File.ReadAllText(Pfad));
        var d = Daten.Value;
        // drei Moebel der Wohnungen (Matratze, Einzelbett, Doppelbett) und die zwei Betten des Moebelhauses
        Assert.Equal(3, d.Ersatz.Count(e => e.Bereich == GrundrisseBreit.Inhalt));
        Assert.Equal(2, d.Ersatz.Count(e => e.Bereich == GrundrisseBreit.Innenraeume));
        // alle passen auf die alten Daten, nach dem Einsetzen keines mehr
        Assert.Equal(3, GrundrisseBreit.Passend(InhaltBreit, GrundrisseBreit.Inhalt, d));
        Assert.Equal(2, GrundrisseBreit.Passend(InnenBreit, GrundrisseBreit.Innenraeume, d));
        Assert.Equal(0, GrundrisseBreit.Passend(SpielInhaltTests.Inhalt, GrundrisseBreit.Inhalt, d));

        // jede Liegeflaeche, wie Spiel und Werkzeug sie lesen: Spielinhalt, innenraeume.json, aktive Stadt-Fassung
        var fassung = GrundrisseBreit.Fassung(AktiveFassung.Laden(StadtbauDaten), Alle.Value);
        var alle = Liegemoebel(SpielInhaltTests.Inhalt).Concat(Liegemoebel(SpielInnenraumTests.Innenraeume.Value)).Concat(Liegemoebel(fassung.Innenraeume)).ToList();
        Assert.True(alle.Count >= 7, $"nur {alle.Count} Liegeflaechen gefunden");
        Assert.All(alle, MassePruefen);
        Assert.Contains(alle, BettMasse.Doppel);
        Assert.Contains(alle, m => !BettMasse.Doppel(m));
        // Werkzeug-Katalog: dieselben Masse
        foreach (var teil in InnenKatalog.Teile.Where(t => t.Typ is "bett" or "matratze"))
        {
            MassePruefen(new PyObjekt { { "typ", teil.Typ }, { "w", teil.Breite }, { "h", teil.Tiefe }, { "ware", teil.Typ == "bett" ? "bett_doppel" : null } });
        }
        // Gegenprobe: ohne Bettmasse ist die Matratze kuerzer als 2 m
        var alt = Liegemoebel(InhaltBreit).ToList();
        Assert.All(alt, m => Assert.True(Py.F(m["h"]) * 0.6 * BettMasse.MatratzeAnteil < 1.95));
    }

    private static byte[]? StadtbauDaten(string pfad)
    {
        var p = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(p) ? File.ReadAllBytes(p) : null;
    }

    [Fact]
    public void FesteBetten_PassenInIhrenRaum_Startmatratze_OhneProblem()
    {
        // Moebelhaus (innenraeume.json und aktive Fassung): jedes Bett im Raum, kein anderes Stueck der Einrichtung darunter
        var fassung = GrundrisseBreit.Fassung(AktiveFassung.Laden(StadtbauDaten), Alle.Value);
        foreach (var innen in new[] { SpielInnenraumTests.Innenraeume.Value, fassung.Innenraeume })
        {
            var haus = SpielDaten.Objekt(SpielDaten.Objekt(innen["moebelhaus"])["gebaeude"]);
            foreach (var raum in SpielDaten.Liste(haus["raeume"]).Select(SpielDaten.Objekt))
            {
                var deko = (SpielDaten.Get(raum, "deko") as List<object?> ?? []).Select(SpielDaten.Objekt).ToList();
                foreach (var b in deko.Where(x => Py.Str(x["typ"]) == "bett"))
                {
                    double X(PyObjekt o) => Py.F(o["x"]);
                    double Y(PyObjekt o) => Py.F(o["y"]);
                    double W(PyObjekt o) => Py.F(o["w"]);
                    double H(PyObjekt o) => Py.F(o["h"]);
                    Assert.True(X(b) >= 0 && Y(b) >= 0 && X(b) + W(b) <= Py.F(raum["w"]) && Y(b) + H(b) <= Py.F(raum["h"]), "Bett ragt aus dem Raum");
                    foreach (var o in deko.Where(o => !ReferenceEquals(o, b) && Py.Str(o["typ"]) is not ("teppich" or "bild")))
                    {
                        var frei = X(o) >= X(b) + W(b) || X(b) >= X(o) + W(o) || Y(o) >= Y(b) + H(b) || Y(b) >= Y(o) + H(o);
                        Assert.True(frei, $"Bett {PythonJson.Standard(b)} bedeckt {PythonJson.Standard(o)}");
                    }
                }
            }
        }
        // Wohnung: die Startmatratze steht im neuen Mass ohne Platzproblem (nicht im Karton), jedes Bett passt in jede Wohnung
        var stand = new Spielstand([], SpielInhaltTests.Inhalt);
        Assert.Empty(Wohnung.Umgebaut(stand));
        Assert.Single(Wohnung.AufgestellteMoebel(stand), m => m.Typ == "matratze");

        // jedes Bett und die Matratze finden in jeder Wohnung einen freien Platz an einer Wand (Platzregel des Spiels:
        // nicht in der Wand, nicht vor der Tuer, Weg frei)
        var inhalt = SpielInhaltTests.Inhalt;
        foreach (var bleibe in SpielDaten.Liste(SpielDaten.Objekt(inhalt["wohnungen"])["wohnungen"]).Select(SpielDaten.Objekt))
        {
            var s = new Spielablauf(inhalt).Stand;
            s.Wohnung = bleibe["id"];
            foreach (var id in new[] { "matratze", "bett_einzel", "bett_doppel" })
            {
                s.Moebel.Clear();
                s.Moebel["probe"] = id;
                var frei = 0;
                foreach (var raum in SpielDaten.Liste(SpielDaten.Objekt(bleibe["gebaeude"])["raeume"]).Select(SpielDaten.Objekt))
                {
                    double rx = Py.F(raum["x"]), ry = Py.F(raum["y"]), rw = Py.F(raum["w"]), rh = Py.F(raum["h"]);
                    for (var dreh = 0L; dreh < 4; dreh++)
                    {
                        foreach (var (cx, cy) in new[] { (rx + (rw / 2), ry), (rx + (rw / 2), ry + rh), (rx, ry + (rh / 2)), (rx + rw, ry + (rh / 2)) })
                        {
                            var (x, y) = Wohnung.Andocken(s, id, cx, cy, dreh);
                            var leer = new PyObjekt { { "moebel", new PyObjekt() }, { "boeden", new PyObjekt() } };
                            frei += Wohnung.PlatzProblem(s, "probe", id, x, y, dreh, leer) == "" ? 1 : 0;
                        }
                    }
                }
                Assert.True(frei >= 2, $"{Py.Str(bleibe["id"])}: {id} findet nur {frei} freie Plaetze");
            }
        }
    }
}
