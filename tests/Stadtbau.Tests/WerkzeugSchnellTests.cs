using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// Engine-Welle V3 (Weisung P12-460/461, Nico 1a 2a 3a 4a): Werkzeug bei grossen Staedten schneller. Die Pruefung draussen
/// sucht fuer jede Regel nur noch in der Naehe (Rahmen, Linien und Punkte nach Feldern, Strassennetz der Autos); sie muss nach
/// jedem Schritt GENAU dieselben Funde ergeben wie die ganze Rechnung bis A 1.21.0 (alle Gegenproben-Schalter an). Damit es
/// Funde gibt, verschiebt jeder Schritt zufaellig (fester Startwert) einige Strassen, Gebaeude, Gleise, Fluesse, Parks und
/// Laternen, wie es Nico mit dem Werkzeug tun kann: an Stadt 1 (aktive Fassung), Fassung 0 und der Testkarte.
/// </summary>
public class WerkzeugSchnellTests
{
    private static byte[]? Lesen(string pfad)
    {
        var d = Path.Combine(Daten.Wurzel, pfad);
        return File.Exists(d) ? File.ReadAllBytes(d) : null;
    }

    public static TheoryData<string, int> Staedte => new() { { "aktiv", 8 }, { "fassung0", 8 }, { "testkarte", 2 } };

    internal static Projekt Oeffnen(string welche) => welche switch
    {
        // die aktive Fassung baut auf Fassung 0 auf (Grundlage des Werkzeugs), ein neues Projekt ist Fassung 0
        "aktiv" => Projekt.AusStadtDatei(AktiveFassung.Laden(Lesen).Schreiben(), Daten.Spiel, Daten.NeueAblage(), "V3 aktiv"),
        "fassung0" => Projekt.Neu("V3 Fassung 0", Daten.Spiel, Daten.NeueAblage()),
        _ => Projekt.AusStadtDatei(File.ReadAllBytes(Path.Combine(Daten.Wurzel, "tests/Lernplattform.Tests/Testdaten/testkarte_256.fistadt")), Daten.Spiel, Daten.NeueAblage(), "V3 Testkarte"),
    };

    private static List<StadtbauFund> Ganz(StadtFassung f)
    {
        (StadtbauPruefung.RahmenAusFuerTests, Linienraster.AusFuerTests, Autostrecken.NetzAusAltFuerTests, Verkehr.FahrbahnAltFuerTests) = (true, true, true, true);
        try
        {
            return Projekt.PruefenAussen(f, Daten.Spiel, wege: []);
        }
        finally
        {
            (StadtbauPruefung.RahmenAusFuerTests, Linienraster.AusFuerTests, Autostrecken.NetzAusAltFuerTests, Verkehr.FahrbahnAltFuerTests) = (false, false, false, false);
        }
    }

    private static double Zahl(object? o) => Py.F(o);

    /// <summary>Ein Schritt: einige Stuecke der Landschaft und Laternen um bis zu 3 Felder verschieben.</summary>
    internal static void Verschieben(PyObjekt aussen, Random z)
    {
        double Um() => Math.Round((z.NextDouble() * 6) - 3, 2);
        var landschaft = Aussen.Landschaft(aussen);
        for (var n = 0; n < 4 && landschaft.Count > 0; n++)
        {
            if (landschaft[z.Next(landschaft.Count)] is not PyObjekt s)
            {
                continue;
            }
            var (dx, dy) = (Um(), Um());
            if (s["x"] is not null && s["y"] is not null)
            {
                Py.Setzen(s, "x", Zahl(s["x"]) + dx);
                Py.Setzen(s, "y", Zahl(s["y"]) + dy);
            }
            else if (s["punkte"] is List<object?> punkte && punkte.Count > 0)
            {
                // ein Ende verschieben (wie Ziehen am Griff)
                var i = z.Next(2) == 0 ? 0 : punkte.Count - 1;
                if (punkte[i] is List<object?> q && q.Count == 2)
                {
                    punkte[i] = new List<object?> { Zahl(q[0]) + dx, Zahl(q[1]) + dy };
                }
            }
        }
        // gezielt in die Naehe: ein Stueck mit Ort auf ein Gleis (Lichtraum, Bahnsteig), ein Gleisende in einen Fluss oder
        // Teich (Gleis im Wasser), eine Laterne an ein Gleis
        List<object?> PunkteVon(string typ) => [.. landschaft.OfType<PyObjekt>().Where(t => Py.Gleich(t["typ"], typ) && t["punkte"] is List<object?>)
            .SelectMany(t => (List<object?>)t["punkte"]!).OfType<List<object?>>()];
        var gleis = PunkteVon("bahn");
        var wasser = PunkteVon("fluss");
        var mitOrt = landschaft.OfType<PyObjekt>().Where(t => t["x"] is not null && t["y"] is not null).ToList();
        if (gleis.Count > 0 && mitOrt.Count > 0 && gleis[z.Next(gleis.Count)] is List<object?> g)
        {
            var t = mitOrt[z.Next(mitOrt.Count)];
            Py.Setzen(t, "x", Zahl(g[0]) + (Um() / 6));
            Py.Setzen(t, "y", Zahl(g[1]) + (Um() / 6));
        }
        var bahnen = landschaft.OfType<PyObjekt>().Where(t => Py.Gleich(t["typ"], "bahn") && t["punkte"] is List<object?> { Count: > 1 }).ToList();
        if (bahnen.Count > 0 && wasser.Count > 0 && wasser[z.Next(wasser.Count)] is List<object?> w)
        {
            var punkte = (List<object?>)bahnen[z.Next(bahnen.Count)]["punkte"]!;
            punkte[z.Next(2) == 0 ? 0 : punkte.Count - 1] = new List<object?> { Zahl(w[0]) + (Um() / 6), Zahl(w[1]) + (Um() / 6) };
        }
        var laternen = Aussen.Laternen(aussen);
        if (gleis.Count > 0 && laternen.Count > 0 && laternen[z.Next(laternen.Count)] is List<object?> lg && gleis[z.Next(gleis.Count)] is List<object?> gl)
        {
            lg[0] = Zahl(gl[0]) + (Um() / 6);
            lg[1] = Zahl(gl[1]) + (Um() / 6);
        }
        if (laternen.Count > 0 && laternen[z.Next(laternen.Count)] is List<object?> l && l.Count >= 2)
        {
            l[0] = Zahl(l[0]) + Um();
            l[1] = Zahl(l[1]) + Um();
        }
    }

    [Theory]
    [MemberData(nameof(Staedte))]
    public async Task PruefungDraussen_NachJedemSchritt_GleicheFundeWieGanzeRechnung(string welche, int schritte)
    {
        var p = Oeffnen(welche);
        var z = new Random(461);
        var rot = 0;
        for (var s = 0; s < schritte; s++)
        {
            p.AussenAendern("V3 Schritt", a => Verschieben(a, z));
            var f = p.Stand();
            // Sammelliste 482: neue und ganze Rechnung nebeneinander (die Schalter der Gegenprobe gelten nur im eigenen Ablauf)
            var neuAufgabe = Task.Run(() => Projekt.PruefenAussen(f, Daten.Spiel, wege: []));
            var ganzAufgabe = Task.Run(() => Ganz(f));
            var neu = await neuAufgabe;
            var ganz = await ganzAufgabe;
            Assert.Equal(ganz.Select(x => x.ToString()), neu.Select(x => x.ToString()));
            Assert.Equal(ganz, neu);
            rot += neu.Count(x => x.Rot);
        }
        // die Gegenprobe hat Funde verglichen, nicht nur leere Listen
        Assert.True(rot > 0, welche + ": kein roter Fund in " + schritte + " Schritten");
    }
}
