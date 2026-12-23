using System.Text;
using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// Sammelliste 264 (Weisung P12-130 Frage 3 = c): Gebaeude faerben (Fassade, Dach, Rahmen; Tuer in vier Farben, Nico
/// 10.11.2026). Gegenprobe: nur den Hauptton ersetzen (<see cref="Gebaeudefarben.NurHaupttonFuerTests"/>) laesst Toene der
/// Familie stehen (fleckig).
/// </summary>
public class GebaeudeFarbenTests
{
    private static Spieldaten D => Daten.Spiel;

    private static StadtSzene Szene(Projekt p) => Ansicht3D.Bauen(p.Stand(), D, Ansicht3D.Einstellung.Standard).Szene;

    private static Projekt Stadt1(string name = "Farben") => Projekt.Neu(name, D, Daten.NeueAblage());

    private static StadtHaus Haus(StadtSzene sz, string id) => Assert.Single(sz.Haeuser, h => h.Id == id);

    private const string Ziel = "#3D5F8F";

    [Fact]
    public void Fassade_GanzeFamilie_HelligkeitBleibt_GlasBleibt_GegenprobeFleckig()
    {
        var p = Stadt1();
        var vorher = Szene(p);
        Assert.True(p.AussenAendern("Farbe", a => AussenBearbeitung.FarbeSetzen(a, "moebelhaus", "fassade", Ziel)));
        var nachher = Szene(p);
        var haus = Haus(nachher, "moebelhaus");
        var geaendert = 0;
        var familieAlt = 0;
        for (var i = haus.StueckeVon; i < haus.StueckeBis; i++)
        {
            var alt = vorher.ModellAn(i)!;
            var neu = nachher.ModellAn(i)!;
            // die Farbe der Dreiecke (Erkennen von Glas, Licht, Pflanzen, Schnee) bleibt immer
            Assert.Equal(alt.Farben, neu.Farben);
            for (var d = 0; d < neu.Dreiecke; d++)
            {
                var f = alt.Farbe(d);
                if (StadtTueren.IstGlas(f) || Jahreszeitfarben.IstPflanze(f))
                {
                    for (var k = 0; k < 3; k++)
                    {
                        Assert.Equal(alt.EckFarbe(d, k), neu.EckFarbe(d, k));
                    }
                }
                if (alt.EckFarbe(d, 0) != neu.EckFarbe(d, 0))
                {
                    geaendert++;
                    // nie eine Leuchtmarke (Werte bis 1)
                    Assert.False(Nachtlicht.Leuchtet(neu.EckFarbe(d, 0)));
                }
            }
        }
        Assert.True(geaendert > 50, "Fassade nicht umgefaerbt: " + geaendert);
        // andere Haeuser unveraendert
        var bank = Haus(nachher, "kaufhaus");
        for (var i = bank.StueckeVon; i < bank.StueckeBis; i++)
        {
            Assert.Equal(vorher.ModellAn(i)!.EckFarben, nachher.ModellAn(i)!.EckFarben);
        }
        // Gegenprobe: nur der Hauptton, die anderen Toene der Familie bleiben stehen
        Gebaeudefarben.NurHaupttonFuerTests = true;
        try
        {
            var fleckig = Szene(p);
            for (var i = haus.StueckeVon; i < haus.StueckeBis; i++)
            {
                var alt = vorher.ModellAn(i)!;
                var neu = fleckig.ModellAn(i)!;
                var mitFamilie = nachher.ModellAn(i)!;
                for (var d = 0; d < neu.Dreiecke; d++)
                {
                    if (mitFamilie.EckFarbe(d, 0) != alt.EckFarbe(d, 0) && neu.EckFarbe(d, 0) == alt.EckFarbe(d, 0))
                    {
                        familieAlt++;
                    }
                }
            }
        }
        finally
        {
            Gebaeudefarben.NurHaupttonFuerTests = false;
        }
        Assert.True(familieAlt > 0, "Gegenprobe: nur der Hauptton sollte Toene der Familie stehen lassen");
    }

    /// <summary>
    /// Weisung GU-45v (Nico: dieselbe Farbe ist eine ganze Flaeche ohne Kante): an jedem Haus der Stadt tragen alle Ecken mit
    /// Wandtextur nach dem Faerben genau die gewaehlte Farbe, und es sind dieselben Ecken wie ohne Farbe (kein Stueck Wand faellt
    /// heraus und behaelt den Verlauf des Modells). Fuer jede der zwoelf festen Farben.
    /// </summary>
    [Fact]
    public void Fassade_Gewaehlt_EineFlaeche_AnJedemHaus()
    {
        var p = Stadt1();
        var vorher = Szene(p);
        var kennungen = vorher.Haeuser.Select(h => StadtSzene.FarbKennung(h.Id)).Distinct().ToList();
        var funde = new List<string>();
        var haeuser = 0;
        foreach (var (name, wert) in Gebaeudefarben.Feste)
        {
            Assert.True(p.AussenAendern("Farbe", a => kennungen.Count(k => AussenBearbeitung.FarbeSetzen(a, k, "fassade", wert)) == kennungen.Count));
            var nachher = Szene(p);
            var soll = Netz.Farbe(wert);
            foreach (var haus in vorher.Haeuser)
            {
                var wand = vorher.TexturFuer(haus.Id).Wand;
                var (alt, neu) = (vorher.HausNetz(haus).EckenFeld.ToArray(), nachher.HausNetz(Haus(nachher, haus.Id)).EckenFeld.ToArray());
                int Zahl(float[] ecken, bool nurAndere)
                {
                    var n = 0;
                    for (var i = 6; i < ecken.Length; i += Netz.Zahlen)
                    {
                        var (schicht, f) = Texturen.Lesen(new Vector3(ecken[i], ecken[i + 1], ecken[i + 2]));
                        n += schicht == wand && (!nurAndere || Vector3.Distance(f, soll) > 1e-4f) ? 1 : 0;
                    }
                    return n;
                }
                foreach (var fern in new[] { false, true })
                {
                    if (!vorher.HausNetz(haus, fern).EckenMit(wand).SequenceEqual(nachher.HausNetz(Haus(nachher, haus.Id), fern).EckenMit(wand)))
                    {
                        funde.Add($"{haus.Id} {name}: andere Ecken sind Wand" + (fern ? " (Fernform)" : ""));
                    }
                }
                haeuser += Zahl(neu, false) > 0 ? 1 : 0;
                if (Zahl(neu, true) is > 0 and var andere)
                {
                    funde.Add($"{haus.Id} {name}: {andere} Ecken in anderer Farbe");
                }
                if (Zahl(alt, false) != Zahl(neu, false))
                {
                    funde.Add($"{haus.Id} {name}: Wand {Zahl(alt, false)} Ecken, gefaerbt {Zahl(neu, false)}");
                }
            }
        }
        Assert.True(haeuser > 100, "zu wenige Haeuser mit Wandtextur: " + haeuser);
        Assert.True(funde.Count == 0, funde.Count + ": " + string.Join("; ", funde.Take(40)));
    }

    /// <summary>
    /// Weisung GU-45v: die Marke der Fassadenfarbe gilt nur an Waenden. Laub und Tannen tragen neben ihrer Marke Werte bis 12,5
    /// (Lage im Baum); weder <see cref="Texturen.Lesen"/> noch der Shader duerfen ihnen davon etwas abziehen.
    /// </summary>
    [Fact]
    public void Fassadenmarke_NurAnWaenden_BaeumeBleiben()
    {
        var szene = Szene(Stadt1());
        var gruen = szene.InstanzplanBauen().Saetze.Select(z => z.Nah).Append(szene.NetzBauen()).SelectMany(n => n.EckenFeld.ToArray().Chunk(Netz.Zahlen)).Select(e => e[7]).ToList();
        var baum = gruen.Where(g => g > 15.5f && g % 16f > 7.5f).Select(g => ((int)MathF.Floor(g / 16f) - 1, g % 16f)).ToList();
        Assert.True(baum.Count > 100, "keine Baeume mit hohen Werten, der Test prueft nichts: " + baum.Count);
        var konstanten = StadtShaderQuellen.KachelnQuelle;
        int K(string name) => int.Parse(System.Text.RegularExpressions.Regex.Match(konstanten, "const int " + name + " = (-?[0-9]+);").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Contains("bool fassadeGewaehlt = mat >= cWandVon && mat <= cWandBis && roh.g > 7.5;", StadtShaderQuellen.Quellen(true, 3, 0).Pixel, StringComparison.Ordinal);
        foreach (var (schicht, g) in baum)
        {
            Assert.False(schicht >= K("cWandVon") && schicht <= K("cWandBis"), "Baum mit Wandmarke " + schicht);
            Assert.Equal(g, Texturen.Lesen(new Vector3(0, Texturen.Marke(schicht) + g, 0)).Farbe.Y, 1e-3f);
        }
        // die Spanne im Shader trifft genau die Wandtexturen
        Assert.All(Enumerable.Range(0, Texturen.Alle.Count), i => Assert.Equal(Texturen.IstWand(i), i >= K("cWandVon") && i <= K("cWandBis")));
    }

    /// <summary>
    /// Weisung GU-45q Punkt 1 (Nico „Farbe mit Wandstruktur“): die Wand eines Hauses mit gewaehlter Fassadenfarbe traegt Textur UND
    /// Zusatz (der Shader faerbt sie ein); alle anderen Haeuser haben Zahl fuer Zahl dasselbe Netz. Gilt auch, wenn die gewaehlte
    /// Farbe zufaellig nichts am Modell aendert (Vorrat des Teilbaus).
    /// </summary>
    [Fact]
    public void Fassade_Gewaehlt_FaerbtWandtexturEin_AndereHaeuserBitgleich()
    {
        var p = Stadt1();
        var vorher = Szene(p);
        Assert.True(p.AussenAendern("Farbe", a => AussenBearbeitung.FarbeSetzen(a, "moebelhaus", "fassade", Ziel)));
        Assert.True(p.AussenAendern("Farbe", a => AussenBearbeitung.FarbeSetzen(a, "elektromarkt", "dach", Ziel)));
        var nachher = Szene(p);
        Assert.Empty(vorher.GewaehlteFassaden);
        Assert.Equal(["moebelhaus"], nachher.GewaehlteFassaden.Keys);
        static float[] Gruen(StadtSzene sz, StadtHaus h) => [.. sz.HausNetz(h).EckenFeld.ToArray().Where((_, i) => i % Netz.Zahlen == 7)];
        static bool Zusatz(float g) => g > 15.5f && g % 16f > 7.5f;
        foreach (var haus in vorher.Haeuser)
        {
            var neu = Haus(nachher, haus.Id);
            Assert.DoesNotContain(Gruen(vorher, haus), Zusatz);
            if (haus.Id is "moebelhaus")
            {
                var wand = nachher.TexturFuer(haus.Id).Wand;
                var waende = Gruen(nachher, neu).Where(g => (int)MathF.Floor(g / 16f) - 1 == wand).ToList();
                Assert.True(waende.Count > 100, "keine Wand mit Textur");
                Assert.All(waende, g => Assert.True(Zusatz(g)));
                Assert.Equal(waende.Count, Gruen(nachher, neu).Count(Zusatz));
                continue;
            }
            Assert.DoesNotContain(Gruen(nachher, neu), Zusatz);
            if (haus.Id is not "elektromarkt")
            {
                Assert.Equal(vorher.HausNetz(haus).EckenFeld.ToArray(), nachher.HausNetz(neu).EckenFeld.ToArray());
            }
        }
        // Lesen nimmt den Zusatz wieder weg; Schnee (bis 3) bleibt
        var (schicht, farbe) = Texturen.Lesen(new Vector3(0.2f, Texturen.Marke(3) + 0.4f + Texturen.FassadeGewaehlt, 0.6f));
        Assert.Equal(3, schicht);
        Assert.Equal(0.4f, farbe.Y, 1e-4f);
        Assert.Equal(2.9f, Texturen.Lesen(new Vector3(0.2f, Texturen.Marke(3) + 2.9f, 0.6f)).Farbe.Y, 1e-4f);
    }

    [Fact]
    public void Umgefaerbt_BehaeltHelligkeitsverhaeltnis()
    {
        var haupt = new Vector3(0.8f, 0.7f, 0.6f);
        var dunkler = haupt * 0.8f;
        var ziel = Netz.Farbe(Ziel);
        var a = Gebaeudefarben.Umgefaerbt(haupt, haupt, ziel);
        var b = Gebaeudefarben.Umgefaerbt(dunkler, haupt, ziel);
        Assert.Equal(ziel, a);
        Assert.True(Vector3.Distance(b, ziel * 0.8f) < 0.01f);
    }

    [Fact]
    public void Hsv_HinUndZurueck()
    {
        foreach (var (_, wert) in Gebaeudefarben.Feste)
        {
            var (h, s, v) = Gebaeudefarben.Hsv(Netz.Farbe(wert));
            Assert.Equal(wert, Gebaeudefarben.Wert(Gebaeudefarben.AusHsv(h, s, v)));
        }
        Assert.Equal(12, Gebaeudefarben.Feste.Length);
        Assert.Equal(12, Gebaeudefarben.Feste.Select(f => f.Wert).Distinct().Count());
    }

    [Fact]
    public void Pruefung_FalscheWerte_Rot_GuteGruen()
    {
        var p = Stadt1();
        p.AussenAendern("Farbe", a =>
        {
            AussenBearbeitung.FarbeSetzen(a, "moebelhaus", "fassade", "#A8452E");
            AussenBearbeitung.FarbeSetzen(a, "moebelhaus", "tuer", "weiss");
        });
        Assert.DoesNotContain(p.PruefenAussen(), f => f.Rot && f.Text.Contains("Farbe", StringComparison.Ordinal));
        // ungueltige Werte geht das Werkzeug gar nicht erst
        Assert.False(AussenBearbeitung.FarbeSetzen(p.AussenStand, "moebelhaus", "dach", "#12345"));
        Assert.False(AussenBearbeitung.FarbeSetzen(p.AussenStand, "moebelhaus", "tuer", "gruen"));
        // von Hand kaputt geschrieben: rot
        var nr = 0;
        foreach (var (teil, wert, text) in new[]
        {
            ("dach", (object?)"#GGGGGG", "außerhalb des Bereichs"),
            ("dach", 5L, "außerhalb des Bereichs"),
            ("tuer", "gruen", "Tür-Farbe"),
            ("fenster", "#FFFFFF", "unbekannten Teil"),
        })
        {
            var q = Stadt1("Kaputt " + nr++);
            q.AussenAendern("kaputt", a => Py.Setzen(Aussen.Stadtdaten(a), Gebaeudefarben.Schluessel, new PyObjekt { { "moebelhaus", new PyObjekt { { teil, wert } } } }));
            var fq = q.PruefenAussen();
            Assert.True(fq.Any(f => f.Rot && f.Text.Contains(text, StringComparison.Ordinal)), teil + ": " + string.Join(" / ", fq.Select(f => f.Text)));
        }
        // eine unbekannte Kennung raeumt das Werkzeug nach jedem Schritt weg; in einer Datei von Hand: rot
        var stand = Stadt1("Unbekannt").Stand();
        Py.Setzen(stand.Stadtdaten, Gebaeudefarben.Schluessel, new PyObjekt { { "gibtsnicht", new PyObjekt { { "dach", "#FFFFFF" } } } });
        Assert.Contains(Projekt.PruefenAussen(stand, D), f => f.Rot && f.Text.Contains("gibt es nicht", StringComparison.Ordinal));
    }

    [Fact]
    public void Werkzeug_EinSchritt_Rueckgaengig_WieVorher_Aufraeumen()
    {
        var p = Stadt1();
        Assert.False(AussenBearbeitung.HatFarben(p.AussenStand, "moebelhaus"));
        p.AussenAendern("Farbe", a => AussenBearbeitung.FarbeSetzen(a, "moebelhaus", "dach", "#4a4e54"));
        Assert.Equal("#4A4E54", AussenBearbeitung.FarbeVon(p.AussenStand, "moebelhaus", "dach"));
        Assert.True(p.Rueckgaengig());
        Assert.Null(AussenBearbeitung.FarbeVon(p.AussenStand, "moebelhaus", "dach"));
        Assert.False(Lernplattform.Core.Spiel.Py.Hat(Aussen.Stadtdaten(p.AussenStand), Gebaeudefarben.Schluessel));
        p.AussenAendern("Farbe", a => AussenBearbeitung.FarbeSetzen(a, "moebelhaus", "dach", "#4A4E54"));
        p.AussenAendern("Farbe", a => AussenBearbeitung.FarbeSetzen(a, "moebelhaus", "dach", null));
        Assert.False(Lernplattform.Core.Spiel.Py.Hat(Aussen.Stadtdaten(p.AussenStand), Gebaeudefarben.Schluessel));
        // Farben eines Gebaeudes ohne Ort fallen mit dem Gebaeude weg
        var stellwerk = Aussen.Landschaft(p.AussenStand).FindIndex(t => t is PyObjekt g && Lernplattform.Core.Spiel.Py.Gleich(g["typ"], "gebaeude"));
        var s = new AussenStelle(AussenArt.Gebaeude, stellwerk);
        var kennung = AussenBearbeitung.FarbKennung(p.AussenStand, s)!;
        p.AussenAendern("Farbe", a => AussenBearbeitung.FarbeSetzen(a, kennung, "fassade", "#F2EFE8"));
        p.AussenAendern("Löschen", a => AussenBearbeitung.Loeschen(a, s));
        Assert.False(AussenBearbeitung.HatFarben(p.AussenStand, kennung));
        Assert.DoesNotContain(p.PruefenAussen(), f => f.Rot && f.Text.Contains("gibt es nicht", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("braun")]
    [InlineData("schwarz")]
    [InlineData("weiss")]
    [InlineData("creme")]
    public void TuerVarianten_KastentuerRahmen(string id)
    {
        var p = Stadt1("Tuer " + id);
        var vorher = Szene(p);
        p.AussenAendern("Tür", a => AussenBearbeitung.FarbeSetzen(a, "moebelhaus", "tuer", id));
        var nachher = Szene(p);
        var farbe = Netz.Farbe(Gebaeudefarben.TuerVarianten.Single(v => v.Id == id).Wert);
        var t = Assert.Single(nachher.Tueren, x => x.Ort == "moebelhaus");
        if (!t.Modell)
        {
            Assert.Contains(nachher.Teile, k => k.Farbe == farbe && Vector2.Distance(new((k.X1 + k.X2) / 2, (k.Z1 + k.Z2) / 2), t.Mitte) <= 0.5f);
        }
        // andere Tueren unveraendert
        Assert.Equal(vorher.Teile.Count(k => k.Farbe == StadtTueren.Rahmen) - (t.Modell ? 0 : 1), nachher.Teile.Count(k => k.Farbe == StadtTueren.Rahmen));
    }

    [Fact]
    public void Editor_Farben_Verlauf_Blueprint_Format3_UndSetzen()
    {
        var e = Entwurf.Probehaus();
        Assert.True(e.FarbeSetzen("fassade", "#a8452e"));
        Assert.True(e.FarbeSetzen("tuer", "creme"));
        Assert.False(e.FarbeSetzen("dach", "rot"));
        Assert.Equal("#A8452E", Lernplattform.Core.Spiel.SpielDaten.Get(e.Farben, "fassade"));
        e.Zurueck();
        Assert.Null(Lernplattform.Core.Spiel.SpielDaten.Get(e.Farben, "tuer"));
        e.Wiederholen();
        var p = Projekt.Neu("Editor Farben", D, Daten.NeueAblage(), leer: (24, 24));
        var b = e.AlsBlueprint("Rotes Haus", Katalog.Bauteil, p.Name, p.Basis.StadtId, out _);
        var gelesen = Blueprint.Lesen(b.Schreiben());
        // S 0.77.0: Nummer 4 mit Texturwahl, S 0.83.0 (P12-1037) 5 mit neuer Tuer-Farbe; ein Blueprint mit Farben und alter
        // Tuer-Farbe ohne Textur bleibt Format 3
        Assert.Equal(5L, Blueprint.FormatVersion);
        Assert.Contains("\"formatversion\": 3,", Encoding.UTF8.GetString(b.Schreiben()), StringComparison.Ordinal);
        Assert.Equal(PythonJson.Standard(e.Farben), PythonJson.Standard(gelesen.Farben));
        Assert.Equal(PythonJson.Standard(e.Farben), PythonJson.Standard(Entwurf.Aus(gelesen)!.Farben));
        string? grund = null;
        p.AussenAendern("Setzen", a => gelesen.Setzen(a, 12, 12, out grund));
        Assert.Null(grund);
        Assert.Equal("#A8452E", AussenBearbeitung.FarbeVon(p.AussenStand, b.Modell, "fassade"));
        Assert.Equal("creme", AussenBearbeitung.FarbeVon(p.AussenStand, b.Modell, "tuer"));
        // falsche Farbe in der Datei = kaputt
        var kaputt = System.Text.Encoding.UTF8.GetString(b.Schreiben()).Replace("#A8452E", "#A8452", StringComparison.Ordinal);
        Assert.Throws<StadtbauFehler>(() => Blueprint.Lesen(System.Text.Encoding.UTF8.GetBytes(kaputt)));
    }

    [Fact]
    public void Editor_Tuerblatt_InDerGewaehltenFarbe()
    {
        var e = Entwurf.Probehaus();
        e.FarbeSetzen("tuer", "weiss");
        var p = Projekt.Neu("Weisse Tuer", D, Daten.NeueAblage(), leer: (24, 24));
        p.AussenAendern("Straße", a =>
        {
            var st = AussenBearbeitung.Setzen(a, AussenArt.Strasse, 2, 18)!;
            AussenBearbeitung.LaengeSetzen(a, st, 20);
        });
        var b = e.AlsBlueprint("Weisse Tuer", Katalog.Bauteil, p.Name, p.Basis.StadtId, out _);
        p.AussenAendern("Setzen", a => b.Setzen(a, 12, 12, out _));
        var sz = Szene(p);
        var t = Assert.Single(sz.Tueren);
        Assert.True(t.Modell);
        var haus = Assert.Single(sz.Haeuser, h => h.Id.StartsWith(Bauteile.ModellPraefix, StringComparison.Ordinal));
        var eigene = StadtTueren.ModellTueren(sz.Stuecke, haus.StueckeVon, haus.StueckeBis, sz.ModellAn, t.Mitte, t.Aussen, weite: 0.1f, glas: true)
            .First(g => g.A1 <= 0.001f && g.A2 >= -0.001f);
        var weiss = Netz.Farbe(Gebaeudefarben.TuerVarianten.Single(v => v.Id == "weiss").Wert);
        Assert.All(eigene.Dreiecke, d => Assert.True(Vector3.Distance(sz.ModellAn(eigene.Stueck)!.Farbe(d), weiss) < 0.01f));
        Assert.DoesNotContain(p.PruefenAussen(), f => f.Rot);
    }
}
