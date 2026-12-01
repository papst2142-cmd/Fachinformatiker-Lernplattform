using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.38.0 (Weisungen P12-535/536, Nico): Park-Szenen der vier Feste und die Fest-Laterne je Fest fuer die neue
/// Stadt-Fassung. Abnahmesaetze: (1) die Deko der Parks liegt im Park und durchdringt keinen Baum, kein Beet und keinen
/// Weg (+-0,02), fuer alle Feste; (2) Fassung 0 und 1 behalten die alten Plaetze, festzeiten.json ist nur angehaengt;
/// (3) im Park und an den Haustueren steht die Laterne des Fests (Weihnachten L2, Halloween L3, Silvester L4, Ostern L1);
/// (4) keine Laterne an einer Tuer ragt in die Tueroeffnung (samt Rahmen) oder in den Weg der Figur zur Tuer (alle
/// Tueren, alle Feste). Jeder Test hat eine Gegenprobe.
/// </summary>
public class FestDekoFassungTests
{
    private static PyObjekt Daten => FestDekoTests.Daten.Value;

    private static GrafikBibliothek Grafik => SpielGrafikTests.Bibliothek.Value;

    public static TheoryData<string> Feste => [.. Festzeit.Alle];

    private static readonly Dictionary<string, string> Laterne = new()
    {
        [Festzeit.Weihnachten] = "fest-laterne_L2", [Festzeit.Halloween] = "fest-laterne_L3",
        [Festzeit.Silvester] = "fest-laterne_L4", [Festzeit.Ostern] = "fest-laterne_L1",
    };

    /// <summary>Kronenradius der Parkbaeume (Gruen.Verteilen, Art "baum": 0,38).</summary>
    private const float ParkbaumKrone = 0.38f;

    /// <summary>Spielraum der Pruefung auf Durchdringung (Weisung: +-0,02).</summary>
    private const float Spiel = 0.02f;

    private static StadtSzene Szene(string fest, PyObjekt daten)
    {
        var f = StadtbauFassung2Tests.Fassung2.Value;
        var inhalt = f.MitKarte(SpielInhaltTests.Inhalt);
        return StadtSzene.Bauen(f.StadtFuer(inhalt), SpielQuestTests.AllesErledigt(inhalt).Stand, Grafik, fest, daten);
    }

    private static PyObjekt OhneFassungen()
    {
        var kopie = (PyObjekt)Py.Kopie(Daten)!;
        kopie.RemoveAll(p => p.Key == FestDeko.FassungenAbschnitt);
        return kopie;
    }

    [Fact]
    public void Fassung2_ErsetztTuerenUndPlaetze_Fassung0Und1BehaltenDieAlten()
    {
        Assert.Equal(2L, StadtbauFassung2Tests.Fassung2.Value.Nummer);
        foreach (var fest in Festzeit.Alle)
        {
            var alt = FestDeko.Muster(Daten, fest)!;
            Assert.Equal(PythonJson.Standard(alt), PythonJson.Standard(SpielDaten.Objekt(SpielDaten.Objekt(SpielDaten.Objekt(Daten["staedte"])["standard"])[fest])));
            foreach (long? fassung in new long?[] { null, 0, 1 })
            {
                Assert.Equal(PythonJson.Standard(alt), PythonJson.Standard(FestDeko.Muster(Daten, fest, FestDeko.Standard, fassung)!));
            }
            var ersatz = FestDeko.FassungsMuster(Daten, fest, FestDeko.Standard, 2)!;
            foreach (var fassung in new long[] { 2, 3 })
            {
                var neu = FestDeko.Muster(Daten, fest, FestDeko.Standard, fassung)!;
                Assert.Equal(PythonJson.Standard(ersatz["tueren"]), PythonJson.Standard(neu["tueren"]));
                Assert.Equal(PythonJson.Standard(ersatz["plaetze"]), PythonJson.Standard(neu["plaetze"]));
                Assert.Equal(PythonJson.Standard(alt["innen"]), PythonJson.Standard(neu["innen"]));
                // Gegenprobe: das neue Muster ist ein anderes als das alte
                Assert.NotEqual(PythonJson.Standard(alt["plaetze"]), PythonJson.Standard(neu["plaetze"]));
            }
            // Laterne des Fests im Park (an jedem der drei Parks eine) und an der Tuer, keine andere Fest-Laterne
            var laternen = SpielDaten.Liste(ersatz["plaetze"]).Concat(SpielDaten.Liste(ersatz["tueren"])).Select(SpielDaten.Objekt)
                .Select(e => SpielDaten.Get(e, "name") as string).Where(n => n is not null && n.StartsWith("fest-laterne_", StringComparison.Ordinal)).ToList();
            Assert.Equal(4, laternen.Count);
            Assert.All(laternen, n => Assert.Equal(Laterne[fest], n));
            // Gegenprobe: im alten Muster steht keine dieser Laternen
            Assert.DoesNotContain("fest-laterne_", PythonJson.Standard(alt), StringComparison.Ordinal);
        }
        // festzeiten.json nur angehaengt: ohne den neuen Abschnitt ist alles wie vorher
        Assert.Equal([.. Daten.Select(p => p.Key).Where(k => k != FestDeko.FassungenAbschnitt)], OhneFassungen().Select(p => p.Key));
        Assert.Equal(FestDeko.FassungenAbschnitt, Daten.Last().Key);
    }

    [Fact]
    public void Pruefung_FindetFehlerImNeuenAbschnitt()
    {
        Assert.Empty(FestDeko.Pruefen(Daten, Grafik));
        var kaputt = (PyObjekt)Py.Kopie(Daten)!;
        var fassungen = SpielDaten.Objekt(kaputt[FestDeko.FassungenAbschnitt]);
        Py.Setzen(fassungen, "1", new PyObjekt());
        var standard = SpielDaten.Objekt(SpielDaten.Objekt(fassungen["2"])["standard"]);
        Py.Setzen(standard, "fasching", new PyObjekt());
        Py.Setzen(SpielDaten.Objekt(standard[Festzeit.Ostern]), "innen", new PyObjekt());
        SpielDaten.Liste(SpielDaten.Objekt(standard[Festzeit.Silvester])["plaetze"]).Add(new PyObjekt { { "art", "modell" }, { "name", "fest-laterne_L9" }, { "x", 1.0 }, { "z", 1.0 }, { "hoehe", 0.9 } });
        SpielDaten.Liste(SpielDaten.Objekt(standard[Festzeit.Halloween])["tueren"]).Add(new PyObjekt { { "art", "modell" }, { "name", "hw-gravestone" }, { "an", "oben" }, { "hoehe", 0.2 } });
        var fehler = FestDeko.Pruefen(kaputt, Grafik);
        Assert.Contains("festzeiten: fassungen: ungueltige Fassung 1", fehler);
        Assert.Contains("festzeiten: fassungen/2/standard/fasching: Stadt oder Festzeit fehlt oben", fehler);
        Assert.Contains("festzeiten: fassungen/2/standard/ostern: unbekanntes Feld innen", fehler);
        Assert.Contains("festzeiten: fassungen/2/standard/silvester/plaetze: Modell fehlt fest-laterne_L9", fehler);
        Assert.Contains("festzeiten: fassungen/2/standard/halloween/tueren: an ungueltig", fehler);
        Assert.Equal(5, fehler.Count);
    }

    /// <summary>Was ein stehendes Stueck der Park-Deko verletzt (leer = im Park und frei).</summary>
    private static List<string> ParkFunde(StadtSzene szene)
    {
        var funde = new List<string>();
        var baeume = new List<(Vector2 Mitte, float R, string Was)>();
        baeume.AddRange(szene.Baeume.Select(b => (b.Mitte, b.R, "Baum")));
        baeume.AddRange(szene.GruenKlein!.Plaetze.Where(p => p.Art == "baum").Select(p => (new Vector2(p.X, p.Z), ParkbaumKrone, "Parkbaum")));
        baeume.AddRange(szene.GruenKlein!.Plaetze.Where(p => p.Art == "beet").Select(p => (new Vector2(p.X, p.Z), p.R, "Beet")));
        foreach (var g in szene.FestGesetzt.Where(g => g.Ort is null && g.IstHindernis))
        {
            var p = new Vector2(g.X, g.Z);
            var wo = (g.Name ?? g.Art) + " bei " + g.X.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "/" + g.Z.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            // die Parks bestehen aus Kacheln: Mitte und die vier aeusseren Punkte des Kreises liegen je in einer Kachel
            bool ImPark(float x, float z) => szene.Parks.Any(k => x >= k.X1 - Spiel && x <= k.X2 + Spiel && z >= k.Z1 - Spiel && z <= k.Z2 + Spiel);
            if (!(ImPark(g.X, g.Z) && ImPark(g.X - g.R, g.Z) && ImPark(g.X + g.R, g.Z) && ImPark(g.X, g.Z - g.R) && ImPark(g.X, g.Z + g.R)))
            {
                funde.Add(wo + ": nicht im Park");
            }
            funde.AddRange(baeume.Where(b => Vector2.Distance(b.Mitte, p) < b.R + g.R - Spiel).Select(b => wo + ": in " + b.Was));
            funde.AddRange(szene.BaumSperren.Where(s => Kurve.Abstand(p, s.Linie) < s.Halb + g.R - Spiel).Select(_ => wo + ": auf einem Weg"));
        }
        return funde;
    }

    [Theory]
    [MemberData(nameof(Feste))]
    public void ParkSzenen_ImParkUndFrei_Gegenprobe(string fest)
    {
        var szene = Szene(fest, Daten);
        var park = szene.FestGesetzt.Where(g => g.Ort is null && g.IstHindernis).ToList();
        Assert.True(park.Count >= 8, fest + ": zu wenig Park-Deko " + park.Count);
        // in jedem der drei Parks eine Szene (West, Suedwest, Suedost; Mitten der Parks der Fassung 2)
        Assert.All(new[] { new Vector2(3.5f, 14f), new Vector2(8.5f, 45f), new Vector2(43.5f, 49.5f) },
            m => Assert.True(park.Count(g => Vector2.Distance(m, new Vector2(g.X, g.Z)) < 3.2f) >= 2, fest + ": keine Szene im Park bei " + m));
        var funde = ParkFunde(szene);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        // jedes Stueck der Datei steht (keins entfaellt)
        var soll = SpielDaten.Liste(FestDeko.FassungsMuster(Daten, fest, FestDeko.Standard, 2)!["plaetze"]).Count;
        Assert.Equal(soll, szene.FestGesetzt.Count(g => g.Ort is null));
        // Gegenprobe: die alten Plaetze (ohne den neuen Abschnitt) liegen in Fassung 2 ausserhalb der Parks
        Assert.NotEmpty(ParkFunde(Szene(fest, OhneFassungen())));
    }

    /// <summary>Was eine Laterne an einer Tuer verletzt (leer = Tueroeffnung und Weg frei).</summary>
    private static List<string> TuerFunde(StadtSzene szene, string fest)
    {
        var funde = new List<string>();
        var laternen = szene.FestGesetzt.Where(g => g.Ort is not null && g.Name is { } n && n.StartsWith("fest-laterne_", StringComparison.Ordinal)).ToList();
        if (laternen.Count == 0)
        {
            funde.Add(fest + ": keine Laterne an einer Tuer");
        }
        foreach (var g in laternen)
        {
            var wo = fest + ": " + g.Name + " an " + g.Ort;
            if (g.Name != Laterne[fest])
            {
                funde.Add(wo + ": falsche Laterne");
            }
            if (szene.Tueren.FirstOrDefault(t => t.Ort == g.Ort) is not { } tuer)
            {
                funde.Add(wo + ": Tuer nicht gefunden");
                continue;
            }
            var p = new Vector2(g.X, g.Z);
            var quer = new Vector2(-tuer.Aussen.Y, tuer.Aussen.X);
            // Tueroeffnung samt Rahmen und Rand (wie bei den Fenstern): seitlicher Abstand zur Tuermitte
            // bei der Tuer eines CC0-Modells die gemessene Tuer (dunkles Rechteck an der Wand), sonst die gezeichnete Tuer
            var halb = StadtTueren.HalbeFlaeche;
            if (tuer.Modell)
            {
                // dunkle Tuer, sonst Glastuer (Haeuser aus Bauteilen)
                List<StadtTueren.ModellTuer> Finden(bool glas) => [.. StadtTueren.ModellTueren(szene.Stuecke, 0, szene.Stuecke.Count, i => Grafik.Modell(szene.Stuecke[i].Name),
                    tuer.Mitte, tuer.Aussen, glas: glas).Where(m => m.A1 <= 0.05f && m.A2 >= -0.05f)];
                var modellTuer = Finden(false) is { Count: > 0 } dunkel ? dunkel : Finden(true);
                if (modellTuer.Count == 0)
                {
                    funde.Add(wo + ": Tuer des Modells nicht gefunden");
                    continue;
                }
                halb = modellTuer.Max(m => MathF.Max(MathF.Abs(m.A1), MathF.Abs(m.A2))) + StadtTueren.Rand;
            }
            if (MathF.Abs(Vector2.Dot(p - tuer.Mitte, quer)) - g.R < halb - 1e-4f)
            {
                funde.Add(wo + ": ragt in die Tueroeffnung (seitlich " + MathF.Abs(Vector2.Dot(p - tuer.Mitte, quer)).ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                    + ", R " + g.R.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + ", Grenze " + halb.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + ")");
            }
            // Weg der Figur von der Tuer zum Fussweg (halbe Wegbreite) und der Stehplatz vor der Tuer
            if (Kurve.Abstand(p, [tuer.Mitte, tuer.WegAnfang]) < (StadtSzene.WegBreite / 2) + g.R - 1e-4f)
            {
                funde.Add(wo + ": ragt in den Weg zur Tuer");
            }
        }
        return funde;
    }

    [Theory]
    [MemberData(nameof(Feste))]
    public void TuerLaterne_TueroeffnungUndWegFrei_AlleTueren_Gegenprobe(string fest)
    {
        var szene = Szene(fest, Daten);
        var funde = TuerFunde(szene, fest);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
        // an fast jeder Tuer steht die Laterne (wo Platz ist, wie die uebrige Tuer-Deko)
        var mitLaterne = szene.FestGesetzt.Where(g => g.Ort is not null && g.Name == Laterne[fest]).Select(g => g.Ort).Distinct().Count();
        Assert.True(mitLaterne >= szene.Orte.Count - 4, fest + ": nur " + mitLaterne + " Tueren mit Laterne");
        // Gegenprobe: Laterne wie im Entwurf 4 direkt neben der Tuer (ohne Abstand dx) ragt in die breite Glastuer (Zuhause) hinein
        var kopie = (PyObjekt)Py.Kopie(Daten)!;
        var tueren = SpielDaten.Liste(SpielDaten.Objekt(SpielDaten.Objekt(SpielDaten.Objekt(SpielDaten.Objekt(kopie[FestDeko.FassungenAbschnitt])["2"])["standard"])[fest])["tueren"]);
        foreach (var e in tueren.Select(SpielDaten.Objekt).Where(e => SpielDaten.Get(e, "name") is string n && n.StartsWith("fest-laterne_", StringComparison.Ordinal)))
        {
            e.RemoveAll(p => p.Key == "dx");
        }
        Assert.Contains(TuerFunde(Szene(fest, kopie), fest), f => f.Contains("ragt in die Tueroeffnung", StringComparison.Ordinal));
    }
}
