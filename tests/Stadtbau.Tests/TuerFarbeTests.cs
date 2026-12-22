using System.Numerics;
using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// Weisung P12-1037 (Nico 19.12.2026: „Farbe soll individuell waehlbar sein“, weisse, braune, blaue und graue Tueren): die Tuer
/// eines Gebaeudes aus dem Editor in einer festen Farbe (Braun, Schwarz, Weiss, Creme, neu Blau und Grau) oder einer eigenen
/// Farbe <c>#RRGGBB</c>. Je Abnahmesatz ein Test mit Gegenprobe:
/// 1. waehlbar (fest und eigen; Gegenprobe ohne eigene Farbe), 2. Vorgabe Braun und alte Entwuerfe gleich, 3. Werkzeug und Spiel
/// gleich, Speichern und Laden mit Formatnummer nur bei neuen Werten, 4. Erkennung als Tuer bleibt (Gegenprobe: eigene Farbe auch im
/// Dreieck macht aus einer hellblauen Tuer Glas).
/// </summary>
public class TuerFarbeTests
{
    private static Spieldaten D => Daten.Spiel;

    private static StadtSzene Szene(Projekt p, Jahreszeit j = Jahreszeit.Sommer) =>
        Ansicht3D.Bauen(p.Stand(), D, new Ansicht3D.Einstellung(true, j, null)).Szene;

    /// <summary>Die vier Farben aus Nicos Antwort und eine eigene Farbe (gruen, eine Pflanzenfarbe).</summary>
    public static TheoryData<string> Werte => ["weiss", "braun", "blau", "grau", "#3C8A3C"];

    private static Vector3 Soll(string wert) => Gebaeudefarben.TuerWert(wert) ?? throw new InvalidDataException(wert);

    /// <summary>Haus 3 x 2 aus Wandteilen mit der Werkzeug-Tuer „Tür“ (Tuerblatt door-brown) vorne in der Mitte, Flachdach.</summary>
    private static Entwurf Werkzeughaus()
    {
        var e = new Entwurf();
        for (var x = 0; x < 3; x++)
        {
            for (var y = 0; y < 2; y++)
            {
                var vorne = y == 1;
                Assert.True(e.Setzen(Bauteile.Praefix + (vorne && x == 1 ? "building-door" : "building-window"), x, y, 0, vorne ? 0 : 2) >= 0);
                e.Setzen(Bauteile.Praefix + "roof-flat-center", x, y, 1, 0);
            }
        }
        Assert.True(e.EingangFestlegen(e.Teile.FindIndex(t => t.Id == Bauteile.Praefix + "building-door")));
        Assert.True(Bauteile.MitTuerblatt(Bauteile.Praefix + "building-door"));
        return e;
    }

    /// <summary>Werkzeughaus aus dem Editor mit Tuer-Farbe <paramref name="wert"/> (null = keine Wahl) an einer Strasse gesetzt.</summary>
    private static (Projekt P, Blueprint B) Gesetzt(string name, string? wert)
    {
        var e = Werkzeughaus();
        if (wert is not null)
        {
            Assert.True(e.FarbeSetzen(Gebaeudefarben.TuerSchluessel, wert));
        }
        var p = Projekt.Neu(name, D, Daten.NeueAblage(), leer: (24, 24));
        p.AussenAendern("Straße", a =>
        {
            var st = AussenBearbeitung.Setzen(a, AussenArt.Strasse, 2, 18)!;
            AussenBearbeitung.LaengeSetzen(a, st, 20);
        });
        var b = e.AlsBlueprint(name, Katalog.Bauteil, p.Name, p.Basis.StadtId, out _);
        string? grund = null;
        p.AussenAendern("Setzen", a => b.Setzen(a, 12, 12, out grund));
        Assert.Null(grund);
        return (p, b);
    }

    /// <summary>Die Werkzeug-Tuer des Hauses aus dem Editor (Glasoeffnung mit Tuerblatt) und ihr Modell.</summary>
    private static (StadtTueren.ModellTuer Tuer, GrafikModell Modell, StadtTuer Stadt) WerkzeugTuer(StadtSzene sz)
    {
        var t = Assert.Single(sz.Tueren);
        Assert.True(t.Modell);
        var haus = Assert.Single(sz.Haeuser, h => h.Id.StartsWith(Bauteile.ModellPraefix, StringComparison.Ordinal));
        var eigene = StadtTueren.ModellTueren(sz.Stuecke, haus.StueckeVon, haus.StueckeBis, sz.ModellAn, t.Mitte, t.Aussen, weite: 0.1f, glas: true)
            .First(g => g.A1 <= 0.001f && g.A2 >= -0.001f);
        return (eigene, sz.ModellAn(eigene.Stueck)!, t);
    }

    [Fact]
    public void Satz1_FesteUndEigeneFarbe_Waehlbar_GegenprobeNurFeste()
    {
        foreach (var id in new[] { "weiss", "braun", "blau", "grau" })
        {
            Assert.Contains(Gebaeudefarben.TuerVarianten, v => v.Id == id);
        }
        // Kennungen der ersten vier bleiben (alte Dateien), Blau und Grau angehaengt
        Assert.Equal(["braun", "schwarz", "weiss", "creme", "blau", "grau"], Gebaeudefarben.TuerVarianten.Select(v => v.Id));
        var e = Werkzeughaus();
        Assert.True(e.FarbeSetzen("tuer", "blau"));
        Assert.Equal("blau", SpielDaten.Get(e.Farben, "tuer"));
        // eigene Farbe wie bei Fassade, Dach und Rahmen (gross geschrieben gespeichert), ein Schritt im Verlauf
        Assert.True(e.FarbeSetzen("tuer", "#3c8a3c"));
        Assert.Equal("#3C8A3C", SpielDaten.Get(e.Farben, "tuer"));
        Assert.Equal("#3C8A3C", Gebaeudefarben.TuerName("#3C8A3C"));
        Assert.Equal("Blau", Gebaeudefarben.TuerName("blau"));
        e.Zurueck();
        Assert.Equal("blau", SpielDaten.Get(e.Farben, "tuer"));
        // kaputte Werte nie
        Assert.False(e.FarbeSetzen("tuer", "#12345"));
        Assert.False(e.FarbeSetzen("tuer", "gruen"));
        // Stadt: dieselbe Wahl am Gebaeude einer Stadt, die Pruefung bleibt gruen
        var p = Projekt.Neu("Tuer frei", D, Daten.NeueAblage());
        Assert.True(p.AussenAendern("Tür", a => AussenBearbeitung.FarbeSetzen(a, "moebelhaus", "tuer", "#6f7275")));
        Assert.Equal("#6F7275", AussenBearbeitung.FarbeVon(p.AussenStand, "moebelhaus", "tuer"));
        Assert.DoesNotContain(p.PruefenAussen(), f => f.Rot && f.Text.Contains("Tür-Farbe", StringComparison.Ordinal));
        // Gegenprobe: ohne eigene Farbe (wie bis S 0.83.0) nimmt das Werkzeug sie nicht, eine Datei damit ist rot
        Gebaeudefarben.TuerEigeneAusFuerTests = true;
        try
        {
            Assert.False(Werkzeughaus().FarbeSetzen("tuer", "#3C8A3C"));
            Assert.Contains(p.PruefenAussen(), f => f.Rot && f.Text.Contains("Tür-Farbe", StringComparison.Ordinal));
        }
        finally
        {
            Gebaeudefarben.TuerEigeneAusFuerTests = false;
        }
    }

    [Fact]
    public void Satz2_OhneWahlBraun_AlteWahlUnveraendert()
    {
        var (p, _) = Gesetzt("Ohne Wahl", null);
        var (tuer, m, _) = WerkzeugTuer(Szene(p));
        var braun = Netz.Farbe(Gebaeudefarben.TuerVarianten[0].Wert);
        Assert.Equal("braun", Gebaeudefarben.TuerVarianten[0].Id);
        Assert.All(tuer.Dreiecke, d =>
        {
            Assert.True(Vector3.Distance(m.Farbe(d), braun) < 0.01f);
            Assert.True(Vector3.Distance(m.EckFarbe(d, 0), braun) < 0.01f);
        });
        // eine alte Wahl (Weiss, Blueprint Format 4 von vor der Aenderung) liest sich gleich und bleibt Byte fuer Byte gleich
        var alt = Daten.Lesen(TestdateiTests.Ordner + "blueprint_S0.83.0_textur.fisblueprint")!;
        var b = Blueprint.Lesen(alt);
        Assert.Equal("weiss", SpielDaten.Get(b.Farben!, "tuer"));
        // (die Kennzeile traegt die Version, die sie schreibt; genau diese eine Stelle darf sich unterscheiden)
        var altText = System.Text.Encoding.UTF8.GetString(alt);
        const string Alt = "Fachinformatiker Stadtbau S 0.83.0";
        Assert.Equal(2, altText.Split(Alt).Length);
        Assert.Equal(altText.Replace(Alt, Werkzeug.Kennzeile, StringComparison.Ordinal), System.Text.Encoding.UTF8.GetString(b.Schreiben()));
        // die aktive Stadt hat keine neue Tuer-Farbe: ihre Formatnummer bleibt
        var aktiv = AktiveFassung.Laden(Daten.Lesen);
        Assert.False(Gebaeudefarben.HatNeueTuer(aktiv.Stadtdaten));
        Assert.True(StadtFassung.FormatFuer(aktiv.Stadtdaten, aktiv.Karte, aktiv.Innenraeume, aktiv.Licht is not null) <= 8);
    }

    [Theory]
    [MemberData(nameof(Werte))]
    public void Satz3_WerkzeugGleichSpiel_JedeFarbe(string wert)
    {
        var (p, b) = Gesetzt("Tuer " + wert.TrimStart('#'), wert);
        var soll = Soll(wert);
        // Spiel: die Stadt, wie das Spiel sie baut
        var (tuer, m, _) = WerkzeugTuer(Szene(p));
        Assert.All(tuer.Dreiecke, d =>
        {
            for (var k = 0; k < 3; k++)
            {
                Assert.True(Vector3.Distance(m.EckFarbe(d, k), soll) < 0.5f / 255f, wert + ": Ecke " + m.EckFarbe(d, k));
            }
            // erkannt bleibt sie immer als Tuerblatt (Dreieck in einer Tuer-Farbe)
            Assert.True(StadtTueren.IstTuerblatt(m.Farbe(d)));
        });
        // Werkzeug: die Vorschau des Editors (ohne Strasse, darum ohne gesetzte Tuer) zeigt das Tuerblatt in derselben Farbe
        var e = Entwurf.Aus(b)!;
        Assert.Equal([Farbe(soll)], Blatt(EntwurfAnsicht3D.Bauen(e, 9, D, Ansicht3D.Einstellung.Standard).Szene).Distinct());
        Assert.Equal([Farbe(soll)], Blatt(Szene(p)).Distinct());
        // Gegenprobe: ohne Farbe im Modell (wie bis S 0.83.0) zeigt die Vorschau das Tuerblatt braun, das Spiel weiter in der Wahl
        Bauteile.TuerFarbeImModellAusFuerTests = true;
        try
        {
            var vorher = Blatt(EntwurfAnsicht3D.Bauen(e, 9, D, Ansicht3D.Einstellung.Standard).Szene).Distinct().ToList();
            Assert.Equal([Farbe(Netz.Farbe(Gebaeudefarben.TuerVarianten[0].Wert))], vorher);
            Assert.Equal([Farbe(soll)], Blatt(Szene(p)).Distinct());
        }
        finally
        {
            Bauteile.TuerFarbeImModellAusFuerTests = false;
        }
    }

    private static string Farbe(Vector3 f) => Gebaeudefarben.Wert(f);

    /// <summary>Eckfarben aller Dreiecke des Hauses aus dem Editor, die als Tuerblatt erkannt werden (Reihenfolge des Modells).</summary>
    private static List<string> Blatt(StadtSzene sz)
    {
        var haus = Assert.Single(sz.Haeuser, h => h.Id.StartsWith(Bauteile.ModellPraefix, StringComparison.Ordinal));
        var liste = new List<string>();
        for (var i = haus.StueckeVon; i < haus.StueckeBis; i++)
        {
            var m = sz.ModellAn(i)!;
            for (var d = 0; d < m.Dreiecke; d++)
            {
                if (StadtTueren.IstTuerblatt(m.Farbe(d)))
                {
                    liste.Add(Farbe(m.EckFarbe(d, 0)));
                }
            }
        }
        Assert.NotEmpty(liste);
        return liste;
    }

    [Fact]
    public void Satz3_SpeichernLaden_FormatNurBeiNeuemWert()
    {
        static long Nummer(string text)
        {
            var i = text.IndexOf("\"formatversion\": ", StringComparison.Ordinal) + "\"formatversion\": ".Length;
            return long.Parse(text[i..text.IndexOf(',', i)], System.Globalization.CultureInfo.InvariantCulture);
        }
        var zeit = new DateTime(2026, 12, 19, 8, 0, 0, DateTimeKind.Utc);
        foreach (var (wert, neu) in new[] { ("weiss", false), ("blau", true), ("grau", true), ("#3C8A3C", true) })
        {
            var (p, b) = Gesetzt("Speichern " + wert.TrimStart('#'), wert);
            // Blueprint: 5 nur mit neuer Tuer-Farbe, sonst 3 wie bisher; liest sich mit demselben Wert und bleibt gleich
            var bt = b.Schreiben();
            Assert.Equal(neu ? 5 : 3, Nummer(Encoding.UTF8.GetString(bt)));
            Assert.Equal(wert, SpielDaten.Get(Blueprint.Lesen(bt).Farben!, "tuer"));
            Assert.Equal(bt, Blueprint.Lesen(bt).Schreiben());
            // Projekt: 10 nur mit neuer Tuer-Farbe, oeffnet sich wieder zum Bearbeiten mit demselben Wert
            p.Speichern(vonHand: true);
            var text = File.ReadAllText(p.Datei);
            Assert.Equal(neu, Nummer(text) == 10);
            var wieder = Projekt.Oeffnen(p.Datei, D, Daten.NeueAblage());
            Assert.False(wieder.NurLesen);
            Assert.Equal(wert, AussenBearbeitung.FarbeVon(wieder.AussenStand, b.Modell, "tuer"));
            // Stadt-Datei (das liest das Spiel): 9 nur mit neuer Tuer-Farbe; Pruefung gruen, gelesen dieselbe Farbe
            var stadt = p.Exportieren(zeit);
            Assert.Equal(neu, Nummer(Encoding.UTF8.GetString(stadt)) == 9);
            var f = StadtFassung.Lesen(stadt);
            Assert.Equal(Soll(wert), Gebaeudefarben.Tuer(f.Stadtdaten, b.Modell));
            Assert.Equal(stadt, f.Schreiben());
        }
        // Gegenprobe: eine neue Tuer-Farbe in einer Datei mit alter Nummer passt nicht (ein aelteres Programm las sie still braun)
        var (q, _) = Gesetzt("Gegenprobe Nummer", "blau");
        var falsch = Encoding.UTF8.GetString(q.Exportieren(zeit)).Replace("\"formatversion\": 9,", "\"formatversion\": 8,", StringComparison.Ordinal);
        Assert.Contains(StadtbauPruefung.Format(Py.Lesen(Encoding.UTF8.GetBytes(falsch))), t => t.Contains("formatversion", StringComparison.Ordinal));
        Assert.True(Projekt.NeueTuerImText("{\"tuer\": \"blau\"}"));
        Assert.False(Projekt.NeueTuerImText("{\"tuer\": \"creme\", \"tuer\": [1.0, 2.0], \"tuer\": {\"von\": 2.0}}"));
    }

    [Theory]
    [MemberData(nameof(Werte))]
    public void Satz4_ErkennungBleibt_KeineExtraTuer(string wert)
    {
        var (ohne, _) = Gesetzt("Erkennung ohne", null);
        var (mit, _) = Gesetzt("Erkennung " + wert.TrimStart('#'), wert);
        var a = Szene(ohne);
        var b = Szene(mit);
        // dieselbe eine Tuer an derselben Stelle, keine gezeichnete Kastentuer dazu, keine zweite Klinke
        var ta = WerkzeugTuer(a).Stadt;
        var tb = WerkzeugTuer(b).Stadt;
        Assert.Equal(ta.Mitte, tb.Mitte);
        Assert.Equal(a.Teile.Count, b.Teile.Count);
        Assert.Equal(a.Teile.Count(t => t.Farbe == StadtTueren.Klinke), b.Teile.Count(t => t.Farbe == StadtTueren.Klinke));
        Assert.Equal(a.FensterTeile.Count, b.FensterTeile.Count);
    }

    /// <summary>
    /// Gegenprobe zum Erkennen: eine eigene hellblaue Tuer-Farbe (wie Glas) und eine gruene (wie eine Pflanze). Mit der Marke im
    /// Dreieck bleibt die Tuer eine Tuer; ohne sie (<see cref="StadtTueren.TuerMarkeAusFuerTests"/>) sieht die Stadt Glas bzw.
    /// eine Pflanze. Stadt-Modelle ohne Wahl (Glastueren) bleiben Byte fuer Byte gleich.
    /// </summary>
    [Fact]
    public void Satz4_EigeneFarbeWieGlasOderPflanze_BleibtTuer_Gegenprobe()
    {
        const string glas = "#4060F0";
        const string gruen = "#3C8A3C";
        Assert.True(StadtTueren.IstGlas(Netz.Farbe(glas)));
        Assert.True(Jahreszeitfarben.IstPflanze(Netz.Farbe(gruen)));
        foreach (var wert in new[] { glas, gruen })
        {
            var (p, _) = Gesetzt("Wie " + wert.TrimStart('#'), wert);
            var (tuer, m, _) = WerkzeugTuer(Szene(p));
            Assert.All(tuer.Dreiecke, d => Assert.True(StadtTueren.IstTuerblatt(m.Farbe(d))));
            StadtTueren.TuerMarkeAusFuerTests = true;
            try
            {
                var gegen = Szene(p);
                var haus = Assert.Single(gegen.Haeuser, h => h.Id.StartsWith(Bauteile.ModellPraefix, StringComparison.Ordinal));
                var falsch = 0;
                for (var i = haus.StueckeVon; i < haus.StueckeBis; i++)
                {
                    var g = gegen.ModellAn(i)!;
                    for (var d = 0; d < g.Dreiecke; d++)
                    {
                        falsch += Vector3.Distance(g.Farbe(d), Soll(wert)) < 0.5f / 255f ? 1 : 0;
                    }
                }
                Assert.True(falsch > 0, wert + ": Gegenprobe ohne Marke zeigt keine Dreiecke in der eigenen Farbe");
            }
            finally
            {
                StadtTueren.TuerMarkeAusFuerTests = false;
            }
        }
        // Stadt 1 ohne Wahl: dieselben Modelle wie ohne die Aenderung (nichts umgefaerbt, was vorher nicht umgefaerbt war)
        var stadt = Szene(Projekt.Neu("Stadt ohne Wahl", D, Daten.NeueAblage()));
        Assert.Empty(stadt.EigeneTuerFarben);
    }

    /// <summary>
    /// Eine gezeichnete Tuer (Kastentuer eines Stadt-Modells) in eigener gruener Farbe bleibt im Herbst gruen (ihr Rahmen ist keine
    /// Hecke). Gegenprobe <see cref="StadtSzene.TuerJahreszeitAltFuerTests"/>: wie jeder Teil gefaerbt, der Rahmen wird herbstlich.
    /// </summary>
    [Fact]
    public void EigeneFarbe_Kastentuer_KeineJahreszeit_Gegenprobe()
    {
        const string gruen = "#3C8A3C";
        var p = Projekt.Neu("Kastentuer gruen", D, Daten.NeueAblage());
        var probe = Szene(p);
        var kasten = probe.Tueren.First(t => !t.Modell && probe.Haeuser.Any(h => h.Id == t.Ort));
        Assert.True(p.AussenAendern("Tür", a => AussenBearbeitung.FarbeSetzen(a, kasten.Ort, "tuer", gruen)));
        int Gruen(StadtSzene sz)
        {
            var netz = sz.HausNetz(Assert.Single(sz.Haeuser, h => h.Id == kasten.Ort));
            var soll = Netz.Farbe(gruen);
            return Enumerable.Range(0, netz.AnzahlEcken).Count(e => Vector3.Distance(netz.FarbeAn(e), soll) < 0.5f / 255f);
        }
        var sommer = Gruen(Szene(p));
        Assert.True(sommer > 0, "Rahmen in Gruen fehlt");
        Assert.Equal(sommer, Gruen(Szene(p, Jahreszeit.Herbst)));
        StadtSzene.TuerJahreszeitAltFuerTests = true;
        try
        {
            Assert.True(Gruen(Szene(p, Jahreszeit.Herbst)) < sommer, "Gegenprobe: ohne Ausnahme wird der Rahmen nicht herbstlich");
        }
        finally
        {
            StadtSzene.TuerJahreszeitAltFuerTests = false;
        }
    }

    /// <summary>Keine feste Tuer-Farbe ist zufaellig Glas, Pflanze oder Licht (sonst erkennt die Stadt die Tuer falsch).</summary>
    [Fact]
    public void FesteFarben_KeinGlasKeinePflanzeKeinLicht()
    {
        foreach (var (id, _, wert) in Gebaeudefarben.TuerVarianten)
        {
            var f = Netz.Farbe(wert);
            Assert.False(StadtTueren.IstGlas(f), id);
            Assert.False(Jahreszeitfarben.IstPflanze(f), id);
            Assert.False(Nachtlicht.Leuchtet(f), id);
        }
    }
    /// <summary>Ecken des Hausnetzes am Tuerblatt (bis 0,3 um die Tuer, Farbe der Tuer ohne Marke): (alle, davon mit Wand-Textur).</summary>
    private static (int Alle, int MitTextur) TuerEcken(StadtSzene sz, Vector3 soll)
    {
        var t = Assert.Single(sz.Tueren);
        var haus = Assert.Single(sz.Haeuser, h => h.Id.StartsWith(Bauteile.ModellPraefix, StringComparison.Ordinal));
        var netz = sz.HausNetz(haus);
        var e = netz.Ecken;
        int alle = 0, mit = 0;
        for (var k = 0; k < netz.AnzahlEcken; k++)
        {
            var o = k * Netz.Zahlen;
            var (schicht, farbe) = Texturen.Lesen(new Vector3(e[o + 6], e[o + 7], e[o + 8]));
            if (Jahreszeitfarben.IstSchnee(farbe))
            {
                farbe -= new Vector3(Jahreszeitfarben.SchneeMarke);   // P12-1045: Tuerblatt traegt die Marke wie Schnee
            }
            if (Vector2.Distance(new Vector2(e[o], e[o + 2]), t.Mitte) < 0.3f && Vector3.Distance(farbe, soll) < 1.5f / 255f)
            {
                alle++;
                mit += schicht >= 0 ? 1 : 0;
            }
        }
        return (alle, mit);
    }

    /// <summary>
    /// Satz 3 (1:1 im Spiel, Fund an den Bildern WG-28): das Tuerblatt traegt nie die Wand-Textur, in jeder Farbe; eine weisse Tuer
    /// an der hellen Wand des Werkzeughauses war sonst so gemustert wie die Wand und nicht mehr zu sehen. Gegenprobe: wie bis
    /// S 0.83.0 traegt die weisse Tuer die Wand-Textur.
    /// </summary>
    [Fact]
    public void Satz3_Tuerblatt_OhneWandTextur_GegenprobeWeissGemustert()
    {
        foreach (var wert in (string[])["weiss", "braun", "blau", "grau", "#3C8A3C"])
        {
            var (p, _) = Gesetzt("Textur " + wert.TrimStart('#'), wert);
            var (alle, mit) = TuerEcken(Szene(p), Soll(wert));
            Assert.True(alle >= 6, wert + ": Tuerblatt im Hausnetz gefunden");
            Assert.Equal(0, mit);
        }
        var (q, _) = Gesetzt("Textur alt", "weiss");
        StadtSzene.TuerTexturAltFuerTests = true;
        try
        {
            var (alle, mit) = TuerEcken(Szene(q), Soll("weiss"));
            Assert.True(alle >= 6);
            Assert.True(mit > 0, "Gegenprobe: weisse Tuer mit Wand-Textur wie bis S 0.83.0");
        }
        finally
        {
            StadtSzene.TuerTexturAltFuerTests = false;
        }
    }

    /// <summary>
    /// Weisung P12-1045 (Nico 19.12.2026 12:28 MEZ, Variante b): das Tuerblatt jedes Editor-Hauses (feste und eigene Farbe, Sommer und
    /// Winter) wird ohne den DunkelFaktor gezeichnet: seine Ecken tragen die Marke wie Schnee (Shader: uTag statt uHell = 0,72 * uTag,
    /// also 1/0,72 heller), kein neuer Zeichenaufruf. Wand, Weg und Fenster bleiben bitgleich zu heute. Gegenprobe
    /// (<see cref="Netz.TuerDunkelAltFuerTests"/>): wie bis S 0.83.0 ohne Marke. Die Stadt-Modelle prueft <c>TuerHellTests</c>.
    /// </summary>
    [Fact]
    public void P12_1045_Tuerblatt_OhneDunkelFaktor_SonstBitgleich_Gegenprobe()
    {
        foreach (var j in (Jahreszeit[])[Jahreszeit.Sommer, Jahreszeit.Winter])
        {
            foreach (var wert in (string[])["weiss", "braun", "blau", "grau", "#3C8A3C"])
            {
                var (p, _) = Gesetzt("Hell " + wert.TrimStart('#') + j, wert);
                var sz = Szene(p, j);
                var t = Assert.Single(sz.Tueren);
                var haus = Assert.Single(sz.Haeuser, h => h.Id.StartsWith(Bauteile.ModellPraefix, StringComparison.Ordinal));
                var neu = sz.HausNetz(haus);
                Netz alt;
                Netz.TuerDunkelAltFuerTests = true;
                try
                {
                    alt = sz.HausNetz(haus);
                }
                finally
                {
                    Netz.TuerDunkelAltFuerTests = false;
                }
                Assert.Equal(alt.Ecken.Count, neu.Ecken.Count);
                Assert.Equal(alt.Indizes, neu.Indizes);
                var markiert = 0;
                for (var k = 0; k < neu.AnzahlEcken; k++)
                {
                    var o = k * Netz.Zahlen;
                    var anders = Enumerable.Range(0, Netz.Zahlen).Where(i => BitConverter.SingleToInt32Bits(neu.Ecken[o + i]) != BitConverter.SingleToInt32Bits(alt.Ecken[o + i])).ToList();
                    if (anders.Count == 0)
                    {
                        continue;
                    }
                    // nur die drei Farbanteile, genau um die Marke, nur am Tuerblatt in der Tuer-Farbe
                    Assert.Equal([6, 7, 8], anders);
                    Assert.All(anders, i => Assert.Equal(Jahreszeitfarben.SchneeMarke, neu.Ecken[o + i] - alt.Ecken[o + i], 1e-5f));
                    Assert.True(Vector2.Distance(new Vector2(neu.Ecken[o], neu.Ecken[o + 2]), t.Mitte) < 0.6f, wert + ": markierte Ecke ausserhalb der Tuer");
                    var (_, farbe) = Texturen.Lesen(new Vector3(alt.Ecken[o + 6], alt.Ecken[o + 7], alt.Ecken[o + 8]));
                    Assert.True(Vector3.Distance(farbe, Soll(wert)) < 1.5f / 255f, wert + ": markierte Ecke nicht in der Tuer-Farbe");
                    markiert++;
                }
                Assert.True(markiert >= 6, $"{wert} {j}: Tuerblatt hell ({markiert} Ecken)");
            }
        }
    }

    /// <summary>
    /// P12-1045 an Stadt-Modellen: Stadt 1 im Werkzeug, je Ort mit Modell-Tuer die Tuer-Farbe Weiss gewaehlt (Sammelliste 292: dann
    /// traegt die Tuer des Stadt-Modells das Tuerblatt). Mindestens zwei Stadt-Modelle bekommen helle Tuerblatt-Ecken (nur die drei
    /// Farbanteile, genau um die Marke, nahe der Tuer); alles andere jedes Hausnetzes ist bitgleich zur Gegenprobe.
    /// </summary>
    [Fact]
    public void P12_1045_StadtModelle_MitTuerFarbe_TuerblattHell_SonstBitgleich()
    {
        var p = Projekt.Neu("Hell Stadt", D, Daten.NeueAblage());
        var orte = Szene(p).Tueren.Where(t => t.Modell).Select(t => t.Ort).Distinct().ToList();
        Assert.True(orte.Count >= 2, "Stadt 1 hat Stadt-Modelle mit eigener Tuer");
        p.AussenAendern("Tür", a =>
        {
            foreach (var o in orte)
            {
                AussenBearbeitung.FarbeSetzen(a, o, Gebaeudefarben.TuerSchluessel, "weiss");
            }
        });
        var sz = Szene(p);
        var hell = new List<string>();
        foreach (var haus in sz.Haeuser)
        {
            var neu = sz.HausNetz(haus);
            Netz alt;
            Netz.TuerDunkelAltFuerTests = true;
            try
            {
                alt = sz.HausNetz(haus);
            }
            finally
            {
                Netz.TuerDunkelAltFuerTests = false;
            }
            Assert.Equal(alt.Ecken.Count, neu.Ecken.Count);
            Assert.Equal(alt.Indizes, neu.Indizes);
            var markiert = 0;
            for (var k = 0; k < neu.AnzahlEcken; k++)
            {
                var o = k * Netz.Zahlen;
                var anders = Enumerable.Range(0, Netz.Zahlen).Where(i => BitConverter.SingleToInt32Bits(neu.Ecken[o + i]) != BitConverter.SingleToInt32Bits(alt.Ecken[o + i])).ToList();
                if (anders.Count == 0)
                {
                    continue;
                }
                Assert.Equal([6, 7, 8], anders);
                Assert.All(anders, i => Assert.Equal(Jahreszeitfarben.SchneeMarke, neu.Ecken[o + i] - alt.Ecken[o + i], 1e-5f));
                var ort = new Vector2(neu.Ecken[o], neu.Ecken[o + 2]);
                Assert.True(sz.Tueren.Any(t => Vector2.Distance(ort, t.Mitte) < 1f), haus.Id + ": markierte Ecke ausserhalb einer Tuer");
                markiert++;
            }
            if (markiert > 0)
            {
                hell.Add(haus.Id);
            }
        }
        Assert.True(hell.Count >= 2, "Stadt-Modelle mit hellem Tuerblatt: " + string.Join(", ", hell));
    }
}
