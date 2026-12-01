using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Spiel;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.31.0 (Sammelliste 485, Weisung P12-495, Nico 2b): jede Fachrichtung hat ihre eigenen Spielstaende (drei Plaetze,
/// eigener aktiver Spielstand je Geraet, eigene Bestenliste). Die Abnahmesaetze aus Meldung P12-320: FISI bleibt genau wie vorher,
/// ein Wechsel nimmt nichts weg, eine aeltere Version sieht nur FISI, Sicherung und Abgleich nehmen alles mit, ohne Paket nur die
/// gemeinsamen Wirtschafts-Aufgaben, die Bestenliste zaehlt nur die eigene Fachrichtung. Jede Pruefung hat eine Gegenprobe.
/// </summary>
public class SpielFachrichtungTests
{
    private static PyObjekt Inhalt => SpielInhaltTests.Inhalt;

    private static PyObjekt Aussehen() => new()
    {
        { "haut", "hell" }, { "haare", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "hoodie" }, { "farbe", "blau" },
        { "hose", "jeans" }, { "brille", false }, { "bart", false }, { "extra", "headset" }, { "kreis", "gelb" },
    };

    /// <summary>Ein Geraet mit eigenem Ordner, fester Uhr und festen Kennungen (wie AusbildungTests).</summary>
    private sealed class Geraet : IDisposable
    {
        private readonly TempOrdner _ordner = new();
        private int _n;

        public Geraet(string name = "PC", Spielschlange? schlange = null)
        {
            Name = name;
            var start = new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero);
            var takt = 0;
            Uhr = SpeichernTests.FesteUhr(() => start.AddSeconds(3 * ++takt));
            Lernstand = new Lernstand(Path.Combine(_ordner.Pfad, Lernstand.DateiName));
            Einstellungen = new Einstellungen(_ordner.Pfad);
            Einstellungen.Setze(Abgleich.RepoSchluessel, "pruefer/lernstand-test");
            Einstellungen.Setze(Abgleich.TokenSchluessel, "ghp_TestSchluessel0123456789abcdefghijklmn");
            Schreiber = new LernstandSchreiber(Lernstand, Uhr, () => name.ToLowerInvariant() + "-" + (++_n).ToString("D6", CultureInfo.InvariantCulture),
                new Uhrabweichung(() => 1000.0, "start", "prozess"));
            Verwaltung = Neu(Spielstaende.Fisi, schlange);
        }

        public string Name { get; }

        public Uhr Uhr { get; }

        public Lernstand Lernstand { get; }

        public Einstellungen Einstellungen { get; }

        public LernstandSchreiber Schreiber { get; }

        public Spielverwaltung Verwaltung { get; }

        public string Ordner => _ordner.Pfad;

        /// <summary>Eine frische Verwaltung (wie ein Neustart der App oder die Optionen).</summary>
        public Spielverwaltung Neu(string fachrichtung, Spielschlange? schlange = null)
        {
            return new Spielverwaltung(Schreiber, Name, Inhalt, () => Guid.NewGuid().ToString("N"), Vorgaenge.Sperren, schlange: schlange,
                fachrichtung: fachrichtung);
        }

        public void Abgleichen(GitHubAttrappe attrappe)
        {
            Spielschlange.AlleLeeren();
            using var netz = new GitHubZugang(attrappe.Basis, TimeSpan.FromSeconds(10));
            Abgleich.Ausfuehren(Lernstand, Einstellungen, Name, netz, Uhr);
        }

        public List<PlatzZeile> Zeilen()
        {
            using var v = Lernstand.Verbindung();
            return Spielstaende.Zeilen(v);
        }

        public PlatzBelegung Belegung(string fr)
        {
            using var v = Lernstand.Verbindung();
            return Spielstaende.Belegung(Spielstaende.Zeilen(v), fr == Spielstaende.Fisi && Spielstaende.HatAlteEreignisse(v), fr);
        }

        /// <summary>Belegung wie A 1.30.0 (nur angelegt/umbenannt/geloescht, ohne Fachrichtung).</summary>
        public PlatzBelegung BelegungAlt()
        {
            using var v = Lernstand.Verbindung();
            return Spielstaende.Belegung(Spielstaende.Zeilen(v), Spielstaende.HatAlteEreignisse(v));
        }

        public List<SpielEreignis> Ereignisse(string lauf)
        {
            using var v = Lernstand.Verbindung();
            return Spielstaende.LaufEreignisse(v, lauf);
        }

        public void Dispose() => _ordner.Dispose();
    }

    /// <summary>Einen Spielstand mit Figur und einigen Arbeitstagen anlegen; Rueckgabe der Durchgang.</summary>
    private static string Spielen(Spielverwaltung v, long platz, string name, int tage)
    {
        var lauf = v.NeuerLauf(platz);
        var ablauf = v.ZumSchreiben();
        ablauf.Profil(name, Aussehen(), Ereignisse.Normal);
        for (var i = 0; i < tage; i++)
        {
            ablauf.SchlafenGehen();
        }
        ablauf.ErfolgePruefen();
        return lauf;
    }

    // -- 1 und 4: drei Plaetze je Fachrichtung, aeltere Version sieht nur FISI -----------------------------------------

    [Fact]
    public void Plaetze_JeFachrichtungGetrennt_AeltereVersionSiehtNurFisi()
    {
        using var g = new Geraet();
        var fisi = Spielen(g.Verwaltung, 1, "Nico", 2);
        var laeufe = new Dictionary<string, string> { ["si"] = fisi };
        foreach (var fr in new[] { "ae", "dpa", "dv" })
        {
            Assert.True(g.Verwaltung.FachrichtungSetzen(fr));
            Assert.Equal(fr, g.Verwaltung.Fachrichtung);
            // jede Fachrichtung beginnt mit drei leeren Plaetzen, auch Platz 1 ist frei
            Assert.All(g.Verwaltung.Plaetze(), p => Assert.True(Py.Wahr(p["leer"])));
            Assert.Null(g.Verwaltung.Lauf);
            laeufe[fr] = Spielen(g.Verwaltung, 1, "Nico " + fr, 1);
        }
        Assert.False(g.Verwaltung.FachrichtungSetzen("dv"));   // dieselbe Fachrichtung: nichts geaendert

        // je Fachrichtung genau ihr Spielstand auf Platz 1
        foreach (var (fr, lauf) in laeufe)
        {
            var b = g.Belegung(fr);
            Assert.Equal([(1L, lauf)], b.Plaetze);
            Assert.Empty(b.Extra);
        }
        // die Zeilen: FISI wie bisher (angelegt, "{}"), die anderen mit eigener Aktion und Fachrichtung in daten
        var zeilen = g.Zeilen();
        Assert.Equal(Spielstaende.Angelegt, zeilen.Single(z => z.Lauf == fisi).Aktion);
        Assert.Equal("{}", PythonJson.Standard(zeilen.Single(z => z.Lauf == fisi).Daten));
        foreach (var fr in new[] { "ae", "dpa", "dv" })
        {
            var z = zeilen.Single(z => z.Lauf == laeufe[fr]);
            Assert.Equal(Spielstaende.AngelegtFr, z.Aktion);
            Assert.Equal("{\"fachrichtung\": \"" + fr + "\"}", PythonJson.Standard(z.Daten));
        }
        using (var v = g.Lernstand.Verbindung())
        {
            using var befehl = v.CreateCommand();
            befehl.CommandText = "SELECT daten FROM spiel_plaetze WHERE lauf = $l";
            befehl.Parameters.AddWithValue("$l", laeufe["ae"]);
            Assert.Equal("{\"fachrichtung\": \"ae\"}", befehl.ExecuteScalar());
        }

        // Abnahmesatz 4: die Belegung von A 1.30.0 sieht nur den FISI-Spielstand
        var alt = g.BelegungAlt();
        Assert.Equal([(1L, fisi)], alt.Plaetze);
        Assert.Empty(alt.Extra);
        // Gegenprobe: haetten die neuen Spielstaende die Aktion „angelegt“, saehe die alte Version sie als zusaetzliche Durchgaenge
        var gemischt = zeilen.Select(z => z.Aktion == Spielstaende.AngelegtFr ? z with { Aktion = Spielstaende.Angelegt } : z).ToList();
        var falsch = Spielstaende.Belegung(gemischt, false);
        Assert.Equal(4, falsch.Plaetze.Count + falsch.Extra.Count);
    }

    // -- 3: Wechsel hin und zurueck ohne Verlust; aktiver Spielstand je Fachrichtung ---------------------------------

    [Fact]
    public void Wechsel_HinUndZurueck_FisiGenauWieVorher()
    {
        using var g = new Geraet();
        Spielen(g.Verwaltung, 1, "Erster", 1);
        var fisi = Spielen(g.Verwaltung, 2, "Nico", 3);   // der zuletzt gespielte FISI-Spielstand (Platz 2)
        var vorher = SpielFingerabdruckTests.Hash(g.Verwaltung.Stand);
        var anzahl = g.Ereignisse(fisi).Count;

        Assert.True(g.Verwaltung.FachrichtungSetzen("ae"));
        var ae = Spielen(g.Verwaltung, 3, "Anna", 2);
        Assert.True(g.Verwaltung.FachrichtungSetzen("si"));
        // zurueck: derselbe FISI-Spielstand ist aktiv und genau wie vorher
        Assert.Equal(fisi, g.Verwaltung.Lauf);
        Assert.Equal(vorher, SpielFingerabdruckTests.Hash(g.Verwaltung.Stand));
        Assert.Equal(anzahl, g.Ereignisse(fisi).Count);
        // und wieder zu FIAE: dessen zuletzt gewaehlter Spielstand
        Assert.True(g.Verwaltung.FachrichtungSetzen("ae"));
        Assert.Equal(ae, g.Verwaltung.Lauf);
        Assert.Equal("Anna", g.Verwaltung.Stand.Profil!["name"]);

        // der Merker je Fachrichtung liegt getrennt in sync_meta (FISI unter dem alten Schluessel)
        using (var v = g.Lernstand.Verbindung())
        {
            Assert.Equal(fisi, Spielstaende.GespeicherterLauf(v));
            Assert.Equal(fisi, Spielstaende.GespeicherterLauf(v, "si"));
            Assert.Equal(ae, Spielstaende.GespeicherterLauf(v, "ae"));
            Assert.Null(Spielstaende.GespeicherterLauf(v, "dpa"));
        }
        // ein Neustart der App mit FISI waehlt den FISI-Spielstand, mit FIAE den FIAE-Spielstand
        Assert.Equal(fisi, g.Neu("si").Lauf);
        Assert.Equal(ae, g.Neu("ae").Lauf);
        Assert.Null(g.Neu("dv").Lauf);
        // Gegenprobe: ohne Fachrichtung (wie A 1.30.0) sieht die Verwaltung den FIAE-Spielstand nicht
        Assert.DoesNotContain(g.Neu("si").Plaetze(), p => Equals(p["lauf"], ae));
    }

    /// <summary>
    /// Belastungsprobe (Plan P12-318 Risiko 3): Spielschritte ueber die Schlange (wie im Spiel) und mittendrin ein Wechsel der
    /// Fachrichtung; kein Schritt geht verloren, jeder landet im Spielstand seiner Fachrichtung.
    /// </summary>
    [Fact]
    public void Wechsel_MitOffenenSpielschritten_NichtsGehtVerloren()
    {
        var schlange = new Spielschlange();
        using var g = new Geraet("PC", schlange);
        var fisi = Spielen(g.Verwaltung, 1, "Nico", 0);
        g.Verwaltung.FachrichtungSetzen("dpa");
        var dpa = Spielen(g.Verwaltung, 1, "Dana", 0);
        g.Verwaltung.FachrichtungSetzen("si");
        var zufall = new Random(485);
        var erwartet = new Dictionary<string, int> { [fisi] = g.Ereignisse(fisi).Count, [dpa] = g.Ereignisse(dpa).Count };
        for (var runde = 0; runde < 30; runde++)
        {
            var lauf = g.Verwaltung.Lauf!;
            var vorher = g.Verwaltung.Stand.Verlauf.Count;
            g.Verwaltung.ZumSchreiben().SchlafenGehen();
            erwartet[lauf] += g.Verwaltung.Stand.Verlauf.Count - vorher;
            if (zufall.Next(3) == 0)
            {
                g.Verwaltung.FachrichtungSetzen(g.Verwaltung.Fachrichtung == "si" ? "dpa" : "si");
            }
        }
        schlange.Leeren();
        Assert.Equal(erwartet[fisi], g.Ereignisse(fisi).Count);
        Assert.Equal(erwartet[dpa], g.Ereignisse(dpa).Count);
        Assert.True(erwartet[fisi] > 5 && erwartet[dpa] > 5, erwartet[fisi] + "/" + erwartet[dpa]);
        // jeder Spielstand rechnet aus der Datenbank genau das, was das Spiel zeigte
        foreach (var (fr, lauf) in new[] { ("si", fisi), ("dpa", dpa) })
        {
            var frisch = g.Neu(fr);
            Assert.Equal(lauf, frisch.Lauf);
            Assert.Empty(frisch.Stand.Unterschiede(new Spielstand(g.Ereignisse(lauf), Spielstaende.InhaltFuer(Inhalt, fr))));
        }
    }

    // -- Umbenennen und Loeschen je Fachrichtung (Risiko 4) ---------------------------------------------------------

    [Fact]
    public void UmbenennenUndLoeschen_TreffenNurDieEigeneFachrichtung()
    {
        using var g = new Geraet();
        var fisi = Spielen(g.Verwaltung, 1, "Nico", 2);
        Assert.True(g.Verwaltung.PlatzUmbenennen(1, "Netz"));
        var fisiAnzahl = g.Ereignisse(fisi).Count;
        g.Verwaltung.FachrichtungSetzen("ae");
        var ae = Spielen(g.Verwaltung, 1, "Anna", 1);
        Assert.True(g.Verwaltung.PlatzUmbenennen(1, "Code"));
        Assert.Equal("Code", g.Verwaltung.PlatzName(1));
        Assert.Equal("Netz", Spielstaende.PlatzName(1, g.Belegung("si")));
        Assert.Equal("Netz", Spielstaende.PlatzName(1, g.BelegungAlt()));
        Assert.Equal(Spielstaende.UmbenanntFr, g.Zeilen()[^1].Aktion);
        Assert.Equal("{\"name\": \"Code\", \"fachrichtung\": \"ae\"}", PythonJson.Standard(g.Zeilen()[^1].Daten));

        // Loeschen des FIAE-Spielstands: der FISI-Spielstand bleibt mit allen Schritten und seinem Namen
        Assert.True(g.Verwaltung.LaufLoeschen(ae));
        Assert.Empty(g.Belegung("ae").Plaetze);
        Assert.Equal("Platz 1", g.Verwaltung.PlatzName(1));
        Assert.Empty(g.Ereignisse(ae));
        Assert.Equal([(1L, fisi)], g.Belegung("si").Plaetze);
        Assert.Equal(fisiAnzahl, g.Ereignisse(fisi).Count);
        Assert.Equal("Netz", Spielstaende.PlatzName(1, g.Belegung("si")));
        // Gegenprobe: dasselbe Loeschen in FISI nimmt den FISI-Spielstand
        g.Verwaltung.FachrichtungSetzen("si");
        Assert.True(g.Verwaltung.LaufLoeschen(fisi));
        Assert.Empty(g.Belegung("si").Plaetze);
    }

    // -- 6: ohne eigene Aufgaben nur die gemeinsamen Wirtschafts-Aufgaben ------------------------------------------

    [Fact]
    public void Inhalt_AndereFachrichtungen_NurWirtschaft_FisiUnveraendert()
    {
        Assert.Same(Inhalt, Spielstaende.InhaltFuer(Inhalt, "si"));
        foreach (var fr in new[] { "ae", "dpa", "dv" })
        {
            var inhalt = Spielstaende.InhaltFuer(Inhalt, fr);
            var aufgaben = SpielDaten.Liste(inhalt["aufgaben"]).Select(SpielDaten.Objekt).ToList();
            var faelle = SpielDaten.Liste(inhalt["zwischenfaelle"]).Select(SpielDaten.Objekt).ToList();
            Assert.All(aufgaben.Concat(faelle), a => Assert.Equal("wirtschaft", a["cat"]));
            Assert.Equal(SpielDaten.Liste(Inhalt["aufgaben"]).Count(a => Py.Gleich(SpielDaten.Objekt(a)["cat"], "wirtschaft")), aufgaben.Count);
            Assert.Equal(SpielDaten.Liste(Inhalt["zwischenfaelle"]).Count(a => Py.Gleich(SpielDaten.Objekt(a)["cat"], "wirtschaft")), faelle.Count);
            Assert.True(aufgaben.Count >= 51 && faelle.Count >= 5, aufgaben.Count + "/" + faelle.Count);   // 29 Auftraege, 22 Vorlagen, 5 Faelle
            // der gemeinsame Inhalt selbst bleibt unveraendert
            Assert.Same(Inhalt["story"], inhalt["story"]);
        }
        Assert.True(SpielDaten.Liste(Inhalt["aufgaben"]).Count > 2 * 87);

        // ein FIAE-Spielstand bekommt ueber viele Tage nur Wirtschafts-Tickets, ein FISI-Spielstand auch die anderen
        using var g = new Geraet();
        var kategorien = new Dictionary<string, HashSet<string>>();
        foreach (var fr in new[] { "si", "ae" })
        {
            g.Verwaltung.FachrichtungSetzen(fr);
            Spielen(g.Verwaltung, 1, "Nico", 0);
            var gesehen = new HashSet<string>(StringComparer.Ordinal);
            for (var tag = 0; tag < 12; tag++)
            {
                foreach (var t in g.Verwaltung.Stand.OffeneTickets())
                {
                    gesehen.Add(Py.Str(t["cat"]));
                }
                g.Verwaltung.ZumSchreiben().SchlafenGehen();
            }
            kategorien[fr] = gesehen;
        }
        Assert.Equal(["wirtschaft"], kategorien["ae"]);
        Assert.True(kategorien["si"].Count > 1, string.Join(",", kategorien["si"]));
    }

    // -- 8: Bestenliste je Fachrichtung (Nico 2b) -------------------------------------------------------------------

    [Fact]
    public void Bestenliste_JeFachrichtung_FisiZeilenOhneFeld()
    {
        using var g = new Geraet();
        // die Bestenliste fuehrt einen Durchgang unter dem Zeitstempel seines ersten Ereignisses (Spalte durchgang)
        Spielen(g.Verwaltung, 1, "Nico", 3);
        var fisi = g.Verwaltung.Stand.ErstesEreignis!;
        g.Verwaltung.FachrichtungSetzen("ae");
        Spielen(g.Verwaltung, 1, "Anna", 2);
        var ae = g.Verwaltung.Stand.ErstesEreignis!;
        g.Verwaltung.FachrichtungSetzen("dv");
        Spielen(g.Verwaltung, 1, "Dora", 1);
        var dv = g.Verwaltung.Stand.ErstesEreignis!;
        Assert.Equal(3, new[] { fisi, ae, dv }.Distinct().Count());
        var alle = SpielDatenbank.Bestenzeilen(g.Lernstand);

        // FISI-Zeilen ohne Feld fachrichtung (byte-gleich wie vorher), die anderen mit ihrem Kuerzel
        var roh = g.Lernstand.Abfragen("SELECT durchgang, daten FROM spiel_bestenliste ORDER BY id");
        Assert.All(roh.Where(r => Equals(r[0], fisi)), r => Assert.DoesNotContain("fachrichtung", (string)r[1]!, StringComparison.Ordinal));
        Assert.All(roh.Where(r => Equals(r[0], ae)), r => Assert.Contains("\"fachrichtung\": \"ae\"", (string)r[1]!, StringComparison.Ordinal));
        Assert.Contains(roh, r => Equals(r[0], fisi));
        Assert.Contains(roh, r => Equals(r[0], ae));

        foreach (var (fr, lauf) in new[] { ("si", fisi), ("ae", ae), ("dv", dv) })
        {
            var meine = Spielstaende.BestenFuer(alle, fr);
            Assert.NotEmpty(meine);
            Assert.All(meine, z => Assert.Equal(lauf, z.Lauf));
        }
        Assert.Empty(Spielstaende.BestenFuer(alle, "dpa"));
        // Gegenprobe: ohne Filter (gemeinsame Bestenliste) staenden fremde Durchgaenge darin
        Assert.Equal(3, alle.Select(z => z.Lauf).Distinct().Count());
        // die Anzeige der Erfolge zaehlt die Durchgaenge nur der eigenen Fachrichtung
        Assert.Single(Betrieb.BestenLaeufe(Spielstaende.BestenFuer(alle, "ae")));
        Assert.Equal(3, Betrieb.BestenLaeufe(alle).Count);
    }

    // -- 5: Sicherung, Ruecksicherung und Abgleich nehmen alle Fachrichtungen mit ----------------------------------

    [Fact]
    public void Sicherung_NimmtAlleVierFachrichtungenMit()
    {
        using var quelle = new Geraet("PC");
        var laeufe = new Dictionary<string, string>();
        foreach (var fr in new[] { "si", "ae", "dpa", "dv" })
        {
            quelle.Verwaltung.FachrichtungSetzen(fr);
            laeufe[fr] = Spielen(quelle.Verwaltung, 2, "Figur " + fr, 1);
            quelle.Verwaltung.PlatzUmbenennen(2, "Name " + fr);
        }
        Spielschlange.AlleLeeren();
        var sicherung = Ruecksicherung.Erstellen(quelle.Lernstand, [], "A 1.31.0", "PC", new DateTime(2026, 11, 30, 12, 0, 0));

        using var ziel = new Geraet("Handy");
        var datei = Path.Combine(ziel.Ordner, "einspielen" + Ruecksicherung.Endung);
        File.WriteAllBytes(datei, sicherung);
        Uebernahme.Uebernehmen(ziel.Lernstand, Uebernahme.Lesen(UebernahmeQuelle.Sicherung, datei), ziel.Uhr);

        foreach (var (fr, lauf) in laeufe)
        {
            var b = ziel.Belegung(fr);
            Assert.Equal([(2L, lauf)], b.Plaetze);
            Assert.Equal("Name " + fr, Spielstaende.PlatzName(2, b));
            var v = ziel.Neu(fr);
            Assert.Equal(lauf, v.Lauf);
            Assert.Equal("Figur " + fr, v.Stand.Profil!["name"]);
            Assert.Equal(SpielFingerabdruckTests.Hash(quelle.Neu(fr).Stand), SpielFingerabdruckTests.Hash(v.Stand));
        }
        Assert.Equal([(2L, laeufe["si"])], ziel.BelegungAlt().Plaetze);
    }

    [Fact]
    public void Abgleich_ZweiGeraeteMitVerschiedenerFachrichtung()
    {
        using var attrappe = new GitHubAttrappe();
        using var pc = new Geraet("PC");
        using var handy = new Geraet("Handy");
        // PC spielt FIAE, das Handy FISI; beide legen offline Platz 1 an
        pc.Verwaltung.FachrichtungSetzen("ae");
        var ae = Spielen(pc.Verwaltung, 1, "Anna", 2);
        var si = Spielen(handy.Verwaltung, 1, "Nico", 2);
        pc.Abgleichen(attrappe);
        handy.Abgleichen(attrappe);
        pc.Abgleichen(attrappe);

        foreach (var g in new[] { pc, handy })
        {
            // kein Streit um Platz 1: jede Fachrichtung hat ihren eigenen
            Assert.Equal([(1L, ae)], g.Belegung("ae").Plaetze);
            Assert.Equal([(1L, si)], g.Belegung("si").Plaetze);
            Assert.Empty(g.Belegung("si").Extra);
            Assert.Equal([(1L, si)], g.BelegungAlt().Plaetze);
        }
        // jedes Geraet rechnet beide Spielstaende gleich
        foreach (var (fr, lauf) in new[] { ("ae", ae), ("si", si) })
        {
            Assert.Equal(SpielFingerabdruckTests.Hash(pc.Neu(fr).Stand), SpielFingerabdruckTests.Hash(handy.Neu(fr).Stand));
            Assert.Equal(lauf, handy.Neu(fr).Lauf);
        }
        // Gegenprobe: ohne eigene Aktion stritten beide um Platz 1 (der spaetere rueckte auf Platz 2)
        var gemischt = pc.Zeilen().Select(z => z.Aktion == Spielstaende.AngelegtFr ? z with { Aktion = Spielstaende.Angelegt } : z).ToList();
        Assert.Equal(2, Spielstaende.Belegung(gemischt, false).Plaetze.Count);
    }

    // -- Texte der Ansichten (Entwurf 485, Bild-OK Nico P12-495) ----------------------------------------------------

    [Fact]
    public void Texte_WieImEntwurf()
    {
        Assert.Equal("Drei Plätze je Fachrichtung. Du spielst die Spielstände deiner gewählten Fachrichtung. Die Spielstände der anderen "
            + "Fachrichtungen bleiben gespeichert. Lernfortschritt gilt für alle gemeinsam, die Bestenliste führt jede Fachrichtung für sich.",
            Spielstaende.HilfeJeFachrichtung);
        Assert.Equal("Fachrichtung: Anwendungsentwicklung", Spielstaende.FachrichtungZeile("ae"));
        Assert.Equal("Systemintegration · 2 Spielstände (Tag 41, Tag 3)", Spielstaende.AndereZeile("Systemintegration", [41, 3]));
        Assert.Equal("Daten- und Prozessanalyse · noch kein Spielstand", Spielstaende.AndereZeile("Daten- und Prozessanalyse", []));
        Assert.Equal("Digitale Vernetzung · 1 Spielstand (Tag 7)", Spielstaende.AndereZeile("Digitale Vernetzung", [7]));
        Assert.Equal("Diese Spielstände bleiben erhalten. Du spielst sie, wenn du unter Optionen › Ausbildung die Fachrichtung wechselst.",
            Spielstaende.AndereHinweis);
        Assert.Equal("Du hast zu Anwendungsentwicklung (FIAE) gewechselt. Im Spiel spielst du ab jetzt deine FIAE-Spielstände mit "
            + "FIAE-Aufgaben. Dein Spielstand für Systemintegration (FISI) bleibt vollständig gespeichert: Wechselst du zurück, spielst du "
            + "dort weiter.", Spielstaende.WechselText("ae", "si"));
        Assert.Equal("Für Anwendungsentwicklung (FIAE) fehlt das Fachrichtungs-Paket. Bis dahin bekommst du nur die gemeinsamen "
            + "Wirtschafts-Aufgaben. Dein Spielstand bleibt, wie er ist.", Spielstaende.PaketFehltText("ae"));
        Assert.Equal("Lade das Paket für deine Aufgaben", Spielstaende.PaketFehltTitel);
        Assert.Equal("Bis das Paket da ist: nur gemeinsame Wirtschafts-Aufgaben.", Spielstaende.PaketFehltTickets);
    }

    // -- 7: Fenster aus 1a (Bild 7a), 2a Bestenliste loeschen (Bild 8), Bild 6 (Bild-OK Nico P12-496) -----------------

    [Fact]
    public void Texte_Bilder6Bis8_WieImEntwurf()
    {
        // Bild 7a woertlich (Entwurf fuer FIAE)
        Assert.Equal("Neu: Spielstand je Fachrichtung", Spielstaende.FrHinweisTitel);
        Assert.Equal("Verstanden", Spielstaende.FrHinweisKnopf);
        Assert.Equal("Jede Fachrichtung hat jetzt ihre eigenen Spielstände. Dein bisheriger Spielstand liegt jetzt unter FISI und bleibt "
            + "vollständig erhalten. Für Anwendungsentwicklung (FIAE) startest du einen neuen Spielstand mit FIAE-Aufgaben. Zu deinem "
            + "FISI-Spielstand kommst du, wenn du unter Optionen › Ausbildung zu FISI wechselst.", Spielstaende.FrHinweisText("ae"));
        Assert.Contains("Für Digitale Vernetzung (FIDV) startest du einen neuen Spielstand mit FIDV-Aufgaben.", Spielstaende.FrHinweisText("dv"),
            StringComparison.Ordinal);
        // Bild 6 und Satz nach Weisung P12-496
        Assert.Equal("Bestenliste für Anwendungsentwicklung. Jede Fachrichtung führt ihre eigene.", Spielstaende.BestenZeile("ae"));
        var eins = new PyObjekt { { "durchgaenge", 1L }, { "diensttage", 4L } };
        var drei = new PyObjekt { { "durchgaenge", 3L }, { "diensttage", 40L } };
        Assert.Equal("über alle Spielstände dieser Fachrichtung · dein erster Durchgang", Spielstaende.BestenUntertitel(eins));
        Assert.Equal("über alle Spielstände dieser Fachrichtung · 3 Durchgänge · 40 Diensttage", Spielstaende.BestenUntertitel(drei));
        // der Python-Text (Sollwert) bleibt unveraendert
        Assert.Equal("über alle Spielstände · dein erster Durchgang", Betrieb.BestenUntertitel(eins));
        // Bild 8 (Antwort 2a)
        Assert.Equal("Wirklich die Bestenliste löschen? Bestwerte und Abzeichen früherer Spielstände sind danach in allen Fachrichtungen "
            + "weg. Die laufenden Spielstände tragen sich gleich wieder ein.", Spielstaende.BestenFrageAlle);
    }

    [Fact]
    public void FrHinweis_EinmalNurMitFisiSpielstandUndAndererFachrichtung()
    {
        using var g = new Geraet();
        var werte = new System.Text.Json.Nodes.JsonObject();
        // ohne FISI-Spielstand: kein Fenster (wer erst anfaengt, braucht es nicht)
        Assert.False(g.Neu("ae").FrHinweisNoetig(werte));
        Spielen(g.Verwaltung, 2, "Nico", 2);
        // FISI gewaehlt: nie
        Assert.False(g.Neu("si").FrHinweisNoetig(werte));
        foreach (var fr in new[] { "ae", "dpa", "dv" })
        {
            Assert.True(g.Neu(fr).FrHinweisNoetig(werte));
        }
        // einmal: nach dem Merken nicht mehr
        Spielstaende.FrHinweisMerken(werte);
        Assert.True(Spielstaende.FrHinweisGezeigt(werte));
        Assert.False(g.Neu("ae").FrHinweisNoetig(werte));
        // Gegenprobe: ein kaputter Merker gilt als nicht gezeigt
        var kaputt = new System.Text.Json.Nodes.JsonObject { [Spielstaende.FrHinweisMerker] = "ja" };
        Assert.True(g.Neu("ae").FrHinweisNoetig(kaputt));
        // nur ein FIAE-Spielstand (kein FISI): kein Fenster
        using var h = new Geraet();
        var ae = h.Neu("ae");
        Spielen(ae, 1, "Anna", 1);
        Assert.False(h.Neu("dv").FrHinweisNoetig(new System.Text.Json.Nodes.JsonObject()));
    }

    [Fact]
    public void BestenlisteLoeschen_LoeschtAlleFachrichtungen()
    {
        using var g = new Geraet();
        Spielen(g.Verwaltung, 1, "Nico", 3);
        var ae = g.Neu("ae");
        Spielen(ae, 1, "Anna", 2);
        var dv = g.Neu("dv");
        Spielen(dv, 1, "Dora", 1);
        var vorher = SpielDatenbank.Bestenzeilen(g.Lernstand);
        foreach (var fr in new[] { "si", "ae", "dv" })
        {
            Assert.NotEmpty(Spielstaende.BestenFuer(vorher, fr));
        }
        // geloescht wird aus dem FIAE-Spiel heraus: danach hat keine Fachrichtung mehr Zeilen frueherer Spielstaende
        var aktiv = ae.Stand.ErstesEreignis;
        Assert.True(ae.BestenlisteLoeschen());
        var nachher = SpielDatenbank.Bestenzeilen(g.Lernstand);
        Assert.Empty(Spielstaende.BestenFuer(nachher, "si"));
        Assert.Empty(Spielstaende.BestenFuer(nachher, "dv"));
        Assert.All(nachher, z => Assert.Equal(aktiv, z.Lauf));
    }

    [Fact]
    public void Andere_ZeigtTageDerSpielstaendeAndererFachrichtungen()
    {
        using var g = new Geraet();
        Spielen(g.Verwaltung, 1, "A", 3);
        Spielen(g.Verwaltung, 3, "B", 0);
        g.Verwaltung.NeuerLauf(2);   // ohne Figur: zaehlt nicht
        Assert.True(g.Verwaltung.FachrichtungSetzen("ae"));
        var andere = g.Verwaltung.Andere();
        Assert.Equal(["si", "dpa", "dv"], andere.Select(a => a.Fachrichtung));
        Assert.Equal([4L, 1L], andere[0].Tage);
        Assert.Empty(andere[1].Tage);
        using var v = g.Lernstand.Verbindung();
        Assert.True(Spielstaende.HatSpielstand(v, "si"));
        Assert.False(Spielstaende.HatSpielstand(v, "ae"));
    }

    /// <summary>Die Fachrichtung aus Optionen &gt; Ausbildung: unbekannte Werte gelten als FISI (wie Ausbildung.Aktuell).</summary>
    [Fact]
    public void Fachrichtung_UnbekanntGiltFisi()
    {
        using var g = new Geraet();
        Assert.Equal("si", g.Neu("xy").Fachrichtung);
        Assert.Equal(Ausbildung.Werte, new[] { "si", "ae", "dpa", "dv" });
        Assert.All(Ausbildung.Werte, w => Assert.True(Spielstaende.IstFachrichtung(w)));
        Assert.Equal("spiel_aktiver_lauf", Spielstaende.AktiverLaufSchluesselFuer("si"));
        Assert.Equal("spiel_aktiver_lauf_dpa", Spielstaende.AktiverLaufSchluesselFuer("dpa"));
    }

    // -- Unterbau Spielaufgaben je Fachrichtung (Weisung P12-498 Punkt 2) ---------------------------------------------

    /// <summary>
    /// Die Verwaltung bildet den Spielinhalt einer Fachrichtung ueber den gemeinsamen Leser (<see cref="FachrichtungsSpiel"/>):
    /// mit Abschnitt spielt der FIAE-Spielstand dessen Aufgaben, auch nach einem Wechsel hin und zurueck; FISI bleibt genau der
    /// Inhalt der App. Gegenprobe: ohne Abschnitt fehlt die Aufgabe.
    /// </summary>
    [Fact]
    public void Abschnitt_SpielstandDerFachrichtungSpieltSeineAufgaben()
    {
        using var g = new Geraet();
        var (abschnitt, gruende) = FachrichtungsSpiel.Lesen(FachrichtungsSpielTests.Json("ae", FachrichtungsSpielTests.Muster("ae", "eins")), "ae");
        Assert.Empty(gruende);
        static bool Hat(Spielverwaltung v) => SpielDaten.Liste(v.SpielInhalt["aufgaben"]).Any(a => Py.Str(SpielDaten.Objekt(a)["id"]) == "ae:eins");
        var v = new Spielverwaltung(g.Schreiber, g.Name, Inhalt, () => Guid.NewGuid().ToString("N"), Vorgaenge.Sperren,
            fachrichtung: "ae", abschnitt: fr => fr == "ae" ? abschnitt : null);
        Assert.True(Hat(v));
        Assert.True(v.FachrichtungSetzen(Spielstaende.Fisi));
        Assert.Same(Inhalt, v.SpielInhalt);
        Assert.True(v.FachrichtungSetzen("ae"));
        Assert.True(Hat(v));
        Assert.False(Hat(g.Neu("ae")));
    }

    // -- 1: Fingerabdruecke FISI bleiben (G43 f2b59ce8) -------------------------------------------------------------

    /// <summary>
    /// Der FISI-Spielstand des Fingerabdrucks in der Datenbank ergibt vor und nach dem Anlegen und Spielen von FIAE-, FIDP- und
    /// FIDV-Spielstaenden denselben Hash f2b59ce8. Gegenprobe: ein untergemischter FIAE-Schritt im FISI-Durchgang macht ihn anders.
    /// </summary>
    [Collection("Fingerabdruck allein")]
    public class Allein
    {
        [Fact]
        public void FingerabdruckFisiBleibt()
        {
            using var g = new Geraet();
            var lauf = g.Verwaltung.NeuerLauf(1);
            var spiel = SpielFingerabdruckTests.Spielen(new SpielDatenbank(g.Schreiber, "PC", lauf, Vorgaenge.Sperren));
            Assert.Equal(SpielFingerabdruckTests.SollHash, SpielFingerabdruckTests.Hash(spiel.Stand));
            var bestenVorher = SpielDatenbank.Bestenzeilen(g.Lernstand).Count;

            foreach (var fr in new[] { "ae", "dpa", "dv" })
            {
                g.Verwaltung.FachrichtungSetzen(fr);
                Spielen(g.Verwaltung, 1, "Nico " + fr, 2);
            }
            g.Verwaltung.FachrichtungSetzen("si");
            Assert.Equal(lauf, g.Verwaltung.Lauf);
            Assert.Equal(SpielFingerabdruckTests.SollHash, SpielFingerabdruckTests.Hash(new Spielstand(g.Ereignisse(lauf), Inhalt)));
            Assert.Equal(SpielFingerabdruckTests.SollHash, SpielFingerabdruckTests.Hash(g.Verwaltung.Stand));
            Assert.Equal(bestenVorher, Spielstaende.BestenFuer(SpielDatenbank.Bestenzeilen(g.Lernstand), "si").Count);

            // Gegenprobe: ein FIAE-Schritt im FISI-Durchgang aendert den Fingerabdruck
            var fremd = PythonJson.Standard(new PyObjekt { { "aufgabe", "angebot-notebooks" }, { "tag", 1L }, { "richtig", true }, { "geld", 60L } });
            Assert.NotNull(g.Schreiber.SpielEreignisSpeichern(Ereignisse.Erledigt, fremd, "PC", lauf));
            Assert.NotEqual(SpielFingerabdruckTests.SollHash, SpielFingerabdruckTests.Hash(new Spielstand(g.Ereignisse(lauf), Inhalt)));
        }
    }
}
