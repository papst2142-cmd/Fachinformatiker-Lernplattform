using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung P12-498 Punkt 3 / P12-502 (unsichtbarer Teil): die vier neuen Aufgabenformen im Kern (<see cref="Aufgabenformen"/>).
/// Abnahmesaetze: (1) je Form ist die Loesung richtig und jede falsche Antwort wird mit der Zahl der Fehler erkannt;
/// (2) ein kaputter Aufbau gibt Gruende, nie eine Ausnahme; (3) der Inhalt der App (FISI) kennt die Formen nicht,
/// die Ladepruefung mit <c>mitFormen</c> nimmt sie an und prueft ihren Aufbau; (4) die Startfolge der Reihenfolge ist
/// fest und nie schon die Loesung; (5) die Bewertung laeuft ueber <see cref="Bewertung"/> wie bei jedem Auftrag.
/// Jede Pruefung mit Gegenprobe.
/// </summary>
public class AufgabenformenTests
{
    private static PyObjekt J(string json) => (PyObjekt)Py.Lesen(Encoding.UTF8.GetBytes(json))!;

    private static List<object?> Liste(params object?[] werte) => [.. werte];

    internal static PyObjekt LueckeBeispiel() => J("""
        {"id": "ae:luecke1", "typ": "luecke",
         "code": ["decimal Brutto(decimal netto, decimal satz)", "{", "    if (netto [[1]] 0)", "        throw new ArgumentException();",
                  "    return netto * (1 [[2]] satz / 100m);", "}"],
         "luecken": [{"optionen": ["<", ">", "=="], "antwort": "<"}, {"optionen": ["+", "-", "*"], "antwort": "+"}]}
        """);

    internal static PyObjekt ReihenfolgeBeispiel() => J("""
        {"id": "dpa:reihe1", "typ": "reihenfolge",
         "schritte": ["Rohdaten abholen", "Daten pruefen", "Daten umwandeln", "In das Lager laden", "Bericht erzeugen"]}
        """);

    internal static PyObjekt MarkierenBeispiel() => J("""
        {"id": "ae:mark1", "typ": "markieren",
         "zeilen": ["decimal Endpreis(decimal preis, bool treu)", "{", "    var rabatt = treu ? 0.1m : 0m;", "    var netto = preis;",
                    "    netto = netto - preis * rabatt;", "    var steuer = netto * 0.19m;", "    netto = netto - preis * rabatt;", "    return netto + steuer;"],
         "falsch": [7, 5]}
        """);

    internal static PyObjekt TabelleBeispiel() => J("""
        {"id": "dv:tab1", "typ": "tabelle", "spalten": ["Tor offen", "Scharf", "Alarm"], "optionen": ["0", "1"],
         "zeilen": [["0", "0", {"soll": "0"}], ["1", "0", {"soll": "0"}], ["0", "1", {"soll": "0"}], ["1", "1", {"soll": "1"}]]}
        """);

    public static TheoryData<string> Alle => [.. Aufgabenformen.Typen];

    private static PyObjekt Beispiel(string typ) => typ switch
    {
        Aufgabenformen.Luecke => LueckeBeispiel(),
        Aufgabenformen.Reihenfolge => ReihenfolgeBeispiel(),
        Aufgabenformen.Markieren => MarkierenBeispiel(),
        _ => TabelleBeispiel(),
    };

    [Theory]
    [MemberData(nameof(Alle))]
    public void Beispiel_AufbauOk_LoesungRichtig(string typ)
    {
        var a = Beispiel(typ);
        Assert.Empty(Aufgabenformen.Probleme(a));
        var loesung = Bewertung.Loesung(a, null, SpielInhaltTests.Inhalt);
        Assert.Equal((true, 0L), Bewertung.Pruefen(a, loesung, null, SpielInhaltTests.Inhalt));
        Assert.Empty(Bewertung.AntwortProbleme(a, loesung, null, SpielInhaltTests.Inhalt));
        var (richtig, alle) = Aufgabenformen.Teile(a, loesung);
        Assert.Equal(alle, richtig);
        // Gegenprobe: keine Antwort ist nie richtig
        Assert.False(Bewertung.Pruefen(a, null, null, SpielInhaltTests.Inhalt).Richtig);
        Assert.Equal(0, Aufgabenformen.Teile(a, null).Richtig);
    }

    [Fact]
    public void Luecke_FalscheUndLeereLuecken_JeEinFehler()
    {
        var a = LueckeBeispiel();
        Assert.Equal(["Lücke 2 ist falsch gefüllt."], Aufgabenformen.AntwortProbleme(a, Liste("<", "-")));
        Assert.Equal(["Lücke 1 ist noch leer.", "Lücke 2 ist falsch gefüllt."], Aufgabenformen.AntwortProbleme(a, Liste(null, "*")));
        Assert.Equal((false, 2L), Aufgabenformen.Pruefen(a, Liste(">")));
        Assert.Equal((1, 2), Aufgabenformen.Teile(a, Liste("<", "-")));
    }

    [Fact]
    public void Reihenfolge_JedeFalscheStelleEinFehler_UnvollstaendigAlleFalsch()
    {
        var a = ReihenfolgeBeispiel();
        var s = Aufgabenformen.Loesung(a);
        Assert.Equal((false, 2L), Aufgabenformen.Pruefen(a, Liste(s[1], s[0], s[2], s[3], s[4])));
        Assert.Equal(["Schritt 4 steht an der falschen Stelle.", "Schritt 5 steht an der falschen Stelle."],
            Aufgabenformen.AntwortProbleme(a, Liste(s[0], s[1], s[2], s[4], s[3])));
        // Gegenprobe: doppelter oder fehlender Schritt ist nie richtig, auch wenn die Stellen sonst passen
        Assert.Equal(["Die Schritte sind unvollständig."], Aufgabenformen.AntwortProbleme(a, Liste(s[0], s[1], s[2], s[3], s[3])));
        Assert.Equal((0, 5), Aufgabenformen.Teile(a, Liste(s[0], s[1], s[2], s[3])));
    }

    [Fact]
    public void Markieren_FehlendeUndZuVieleMarken_JeEinFehler()
    {
        var a = MarkierenBeispiel();
        Assert.Equal(Liste(5L, 7L), Aufgabenformen.Loesung(a));
        Assert.Equal((true, 0L), Aufgabenformen.Pruefen(a, Liste(7L, 5L)));
        Assert.Equal(["Zeile 3 ist richtig, aber markiert.", "Zeile 7 enthält einen Fehler und ist nicht markiert."],
            Aufgabenformen.AntwortProbleme(a, Liste(5L, 3L)));
        // Gegenprobe: alle Zeilen markieren ist falsch (6 richtige Zeilen markiert)
        Assert.Equal(6L, Aufgabenformen.Pruefen(a, Enumerable.Range(1, 8).Select(n => (object?)(long)n).ToList()).Fehler);
    }

    [Fact]
    public void Tabelle_FelderInLesereihenfolge_JedesFalscheFeldEinFehler()
    {
        var a = TabelleBeispiel();
        Assert.Equal([(0, 2), (1, 2), (2, 2), (3, 2)], Aufgabenformen.Felder(a).Select(f => (f.Zeile, f.Spalte)));
        Assert.Equal(Liste("0", "0", "0", "1"), Aufgabenformen.Loesung(a));
        Assert.Equal(["Zeile 2, Spalte „Alarm“ ist falsch.", "Zeile 4, Spalte „Alarm“ ist noch leer."],
            Aufgabenformen.AntwortProbleme(a, Liste("0", "1", "0", null)));
        Assert.Equal((2, 4), Aufgabenformen.Teile(a, Liste("0", "1", "0", null)));
    }

    [Fact]
    public void Startfolge_FestUndNieDieLoesung()
    {
        var a = ReihenfolgeBeispiel();
        var folge = Aufgabenformen.Startfolge(a);
        Assert.Equal(folge, Aufgabenformen.Startfolge(ReihenfolgeBeispiel()));
        Assert.Equal([0, 1, 2, 3, 4], folge.Order());
        Assert.NotEqual([0, 1, 2, 3, 4], folge);
        // Viele Kennungen: nie die Loesung, jede ist eine Mischung
        for (var i = 0; i < 300; i++)
        {
            Py.Setzen(a, "id", "dpa:r" + i);
            var f = Aufgabenformen.Startfolge(a);
            Assert.Equal([0, 1, 2, 3, 4], f.Order());
            Assert.NotEqual([0, 1, 2, 3, 4], f);
        }
        // Mit "start" gilt genau diese Folge
        Py.Setzen(a, "start", Liste(4L, 3L, 2L, 1L, 0L));
        Assert.Equal([4, 3, 2, 1, 0], Aufgabenformen.Startfolge(a));
        Assert.Empty(Aufgabenformen.Probleme(a));
        Py.Setzen(a, "start", Liste(0L, 1L, 2L, 3L, 4L));
        Assert.Equal(["Reihenfolge: 'start' ist schon die Loesung"], Aufgabenformen.Probleme(a));
        Py.Setzen(a, "start", Liste(0L, 0L, 2L, 3L, 4L));
        Assert.Equal(["Reihenfolge: 'start' muss jede Stelle 0 bis n-1 genau einmal nennen"], Aufgabenformen.Probleme(a));
    }

    [Fact]
    public void Aufbau_KaputteDaten_GruendeNieAusnahme()
    {
        static List<string> P(PyObjekt a, string feld, object? wert)
        {
            Py.Setzen(a, feld, wert);
            return Aufgabenformen.Probleme(a);
        }
        // Luecke
        Assert.Contains(P(LueckeBeispiel(), "code", "kein Liste"), t => t.StartsWith("Luecke: 'code'", StringComparison.Ordinal));
        Assert.Contains(P(LueckeBeispiel(), "luecken", Liste()), t => t.StartsWith("Luecke: 'luecken'", StringComparison.Ordinal));
        Assert.Contains(P(LueckeBeispiel(), "luecken", Liste(J("""{"optionen": ["a", "b"], "antwort": "c"}"""), J("""{"optionen": ["a", "b"], "antwort": "a"}"""))),
            t => t == "Luecke 1: richtige Antwort steht nicht in den Optionen");
        Assert.Contains(P(LueckeBeispiel(), "luecken", Liste(J("""{"optionen": ["a", "a"], "antwort": "a"}"""), 5L)),
            t => t == "Luecke 2: Eintrag ist kein Objekt");
        var falscheMarke = LueckeBeispiel();
        SpielDaten.Liste(falscheMarke["code"])[2] = "    if (netto [[2]] 0)";
        Assert.Contains(Aufgabenformen.Probleme(falscheMarke), t => t.StartsWith("Luecke: im Code muessen", StringComparison.Ordinal));
        Assert.Contains(P(LueckeBeispiel(), "code", Liste(new string('x', SpielPruefung.MaxOption + 1), "[[1]] [[2]]")),
            t => t.Contains("laenger als", StringComparison.Ordinal));
        // Reihenfolge
        Assert.NotEmpty(P(ReihenfolgeBeispiel(), "schritte", Liste("a", "b")));
        Assert.NotEmpty(P(ReihenfolgeBeispiel(), "schritte", Liste("a", "b", "a")));
        Assert.NotEmpty(P(ReihenfolgeBeispiel(), "schritte", Liste("a", 1L, "c")));
        Assert.NotEmpty(P(ReihenfolgeBeispiel(), "start", "x"));
        // Markieren
        Assert.NotEmpty(P(MarkierenBeispiel(), "falsch", Liste()));
        Assert.NotEmpty(P(MarkierenBeispiel(), "falsch", Liste(9L)));
        Assert.NotEmpty(P(MarkierenBeispiel(), "falsch", Liste(5L, 5L)));
        Assert.NotEmpty(P(MarkierenBeispiel(), "falsch", Liste("5")));
        Assert.Equal(["Markieren: eine fehlerhafte Zeile ist leer"], Aufgabenformen.Probleme(J("""{"typ": "markieren", "zeilen": ["a", "", "c"], "falsch": [2]}""")));
        // Tabelle
        Assert.NotEmpty(P(TabelleBeispiel(), "spalten", Liste("nur eine")));
        Assert.Contains(P(TabelleBeispiel(), "zeilen", Liste(Liste("0", "0"), Liste("1", "1", "1"))), t => t.StartsWith("Tabelle Zeile 1:", StringComparison.Ordinal));
        Assert.Contains(P(TabelleBeispiel(), "zeilen", Liste(Liste("0", "0", "0"), Liste("1", "1", "1"))), t => t == "Tabelle: keine Zelle zum Ausfuellen");
        Assert.Contains(P(TabelleBeispiel(), "zeilen", Liste(Liste("0", "0", 3L), Liste("1", "1", J("""{"soll": "2"}""")))),
            t => t == "Tabelle Zeile 1, Spalte 3: Zelle ist weder Text noch Feld");
        Assert.Contains(P(TabelleBeispiel(), "zeilen", Liste(Liste("0", "0", J("""{"soll": "1", "farbe": "rot"}""")), Liste("1", "1", "1"))),
            t => t == "Tabelle Zeile 1, Spalte 3: unbekanntes Feld 'farbe'");
        // Zelle mit eigenen Optionen
        Assert.Empty(P(TabelleBeispiel(), "zeilen", Liste(Liste("0", "0", J("""{"soll": "12,5", "optionen": ["10", "12,5"]}""")), Liste("1", "1", "1"))));
        // Kein Objekt-Feld, kein Typ der Formen: nie eine Ausnahme
        foreach (var typ in Aufgabenformen.Typen)
        {
            Assert.NotEmpty(Aufgabenformen.Probleme(J("{\"typ\": \"" + typ + "\"}")));
        }
        Assert.Empty(Aufgabenformen.Probleme(J("""{"typ": "auswahl"}""")));
    }

    /// <summary>Eine echte FISI-Aufgabe als Muster, umgebaut auf eine neue Form (Kennung, Ticket, Felder der Form).</summary>
    private static PyObjekt AlsAufgabe(PyObjekt form)
    {
        var vorbild = SpielDaten.Liste(SpielInhaltTests.Inhalt["aufgaben"]).Select(SpielDaten.Objekt)
            .First(a => Py.Gleich(a["typ"], "auswahl") && !Py.Hat(a, "vorlage") && !Py.Hat(a, "gruppe") && !Py.Hat(a, "nach"));
        var neu = (PyObjekt)Py.Kopie(vorbild)!;
        neu.RemoveAll(e => e.Key is "optionen" or "antwort");
        foreach (var (k, v) in form)
        {
            Py.Setzen(neu, k, v);
        }
        Py.Setzen(neu, "ticket", "Probeauftrag " + Py.Str(form["id"]) + " in neuer Form.");
        return neu;
    }

    private static PyObjekt MitAufgaben(params PyObjekt[] aufgaben)
    {
        var inhalt = (PyObjekt)Py.Kopie(SpielInhaltTests.Inhalt)!;
        SpielDaten.Liste(inhalt["aufgaben"]).AddRange(aufgaben);
        return inhalt;
    }

    [Fact]
    public void Ladepruefung_FisiKenntFormenNicht_MitFormenGeprueft()
    {
        var vorher = SpielPruefung.Pruefen(SpielInhaltTests.Inhalt, SpielPruefungTests.Lernen).ToHashSet();
        List<string> Neu(PyObjekt inhalt, bool mitFormen) =>
            [.. SpielPruefung.Pruefen(inhalt, SpielPruefungTests.Lernen, mitFormen).Where(f => !vorher.Contains(f))];

        var gut = MitAufgaben([.. Aufgabenformen.Typen.Select(Beispiel).Select(AlsAufgabe)]);
        // Der Inhalt der App bleibt wie Python: die Formen sind ein unbekannter Typ
        Assert.Equal(Aufgabenformen.Typen.Count, Neu(gut, false).Count(f => f.Contains("unbekannter Typ", StringComparison.Ordinal)));
        Assert.Equal(["auswahl", "zuordnung", "bauteile", "bestellung", "rack", "formular", "terminal", "diagnose", "wartung"], SpielPruefung.Aufgabentypen);
        // Mit Formen: kein neuer Fund
        Assert.Empty(Neu(gut, true));
        // Gegenprobe: ein kaputter Aufbau wird mit der Kennung gemeldet
        var kaputt = AlsAufgabe(LueckeBeispiel());
        Py.Setzen(kaputt, "luecken", Liste());
        var funde = Neu(MitAufgaben(kaputt), true);
        Assert.Contains(funde, f => f.Contains("(ae:luecke1): Luecke: 'luecken'", StringComparison.Ordinal));
        // Die Pruefung des Inhalts der App selbst bleibt gleich
        Assert.Equal(vorher, SpielPruefung.Pruefen(SpielInhaltTests.Inhalt, SpielPruefungTests.Lernen, true).ToHashSet());
    }

    [Fact]
    public void Auswerten_WieJederAuftrag_RichtigUndFalsch()
    {
        var a = AlsAufgabe(TabelleBeispiel());
        var inhalt = SpielInhaltTests.Inhalt;
        var gut = Bewertung.Auswerten(a, Aufgabenformen.Loesung(a), false, [], 1, null, null, inhalt, null);
        Assert.True((bool)gut["richtig"]!);
        Assert.Equal(0L, gut["fehler"]);
        var schlecht = Bewertung.Auswerten(a, Liste("1", "1", "0", "1"), false, [], 1, null, null, inhalt, null);
        Assert.False((bool)schlecht["richtig"]!);
        Assert.Equal(2L, schlecht["fehler"]);
        Assert.Equal(Liste("Zeile 1, Spalte „Alarm“ ist falsch.", "Zeile 2, Spalte „Alarm“ ist falsch."), schlecht["probleme"]);
    }

    [Fact]
    public void Ergebnis_SagtWievieleTeileRichtig_UndJedenFehler()
    {
        Assert.Equal("Leider nicht ganz: 1 von 2 Lücken ist richtig.", Aufgabenformen.ErgebnisZeile(LueckeBeispiel(), 1));
        Assert.Equal("Leider nicht ganz: 3 von 5 Schritten sind richtig.", Aufgabenformen.ErgebnisZeile(ReihenfolgeBeispiel(), 2));
        Assert.Equal("Leider nicht ganz: 1 Zeile ist falsch markiert.", Aufgabenformen.ErgebnisZeile(MarkierenBeispiel(), 1));
        Assert.Equal("Leider nicht ganz: 0 von 4 Feldern sind richtig.", Aufgabenformen.ErgebnisZeile(TabelleBeispiel(), 4));
        var a = AlsAufgabe(LueckeBeispiel());
        var daten = Bewertung.Auswerten(a, Liste("<", "-"), false, [], 1, null, null, SpielInhaltTests.Inhalt, null);
        var text = SpielAnsicht.Ergebnis(a, daten, null, SpielInhaltTests.Inhalt);
        Assert.Contains("Leider nicht ganz: 1 von 2 Lücken ist richtig.\n• Lücke 2 ist falsch gefüllt.", text, StringComparison.Ordinal);
        // Gegenprobe: nie der Satz der Auswahl-Aufgaben ("Richtig wäre: ...")
        Assert.DoesNotContain("Richtig wäre", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Teilstuecke_NurNachKlammerKommaPunktLeerzeichen_NieImWort()
    {
        Assert.Equal(["throw ", "new ", "ArgumentException(", ");"], Aufgabenformen.Teilstuecke("throw new ArgumentException();"));
        Assert.Equal(["return ", "netto ", "* ", "(", "1 ", "[2] ", "satz ", "/ ", "100m);"],
            Aufgabenformen.Teilstuecke(Aufgabenformen.Anzeige("return netto * (1 [[2]] satz / 100m);")));
        Assert.Equal(["Console.", "WriteLine(", "a, ", "b);"], Aufgabenformen.Teilstuecke("Console.WriteLine(a, b);"));
        // Zusammen immer genau der Text, jedes Stueck endet an einer erlaubten Stelle (ausser dem letzten)
        foreach (var zeile in LueckeBeispiel()["code"] is List<object?> l ? l.Cast<string>() : [])
        {
            var stuecke = Aufgabenformen.Teilstuecke(zeile.TrimStart());
            Assert.Equal(zeile.TrimStart(), string.Concat(stuecke));
            Assert.All(stuecke.SkipLast(1), t => Assert.Contains(t.TrimEnd(' ').Length < t.Length ? ' ' : t[^1], Aufgabenformen.Umbruchstellen));
        }
        Assert.Equal(18, Aufgabenformen.LaengstesStueck("        throw new ArgumentException();"));
        Assert.Equal(4, Aufgabenformen.Einzug("    if (x)"));
        Assert.Equal("if (netto Lücke 1 0)", Aufgabenformen.Vorlesen("    if (netto [[1]] 0)"));
        // Gegenprobe: ein Stueck ueber der Grenze lehnt die Pruefung ab (Luecke und Markieren)
        var lang = "    var x = " + new string('a', Aufgabenformen.MaxTeilstueck + 1) + ";";
        var a = LueckeBeispiel();
        SpielDaten.Liste(a["code"]).Add(lang);
        Assert.Contains(Aufgabenformen.Probleme(a), t => t.Contains("ohne Umbruchstelle", StringComparison.Ordinal));
        var m = MarkierenBeispiel();
        SpielDaten.Liste(m["zeilen"]).Add(lang);
        Assert.Contains(Aufgabenformen.Probleme(m), t => t.Contains("ohne Umbruchstelle", StringComparison.Ordinal));
        SpielDaten.Liste(m["zeilen"])[^1] = "    var x = " + new string('a', Aufgabenformen.MaxTeilstueck - 1) + ";";
        Assert.Empty(Aufgabenformen.Probleme(m));
    }

    [Fact]
    public void Fachrichtung_AbschnittMitFormen_GelesenUndOhneNeuenFund()
    {
        PyObjekt Form(PyObjekt beispiel)
        {
            var a = FachrichtungsSpielTests.Muster("ae", Py.Str(beispiel["id"]).Split(':')[1]);
            a.RemoveAll(e => e.Key is "optionen" or "antwort");
            foreach (var (k, v) in beispiel.Where(e => e.Key != "id"))
            {
                Py.Setzen(a, k, v);
            }
            return a;
        }
        var json = FachrichtungsSpielTests.Json("ae", [.. Aufgabenformen.Typen.Select(Beispiel).Select(Form)]);
        var (abschnitt, gruende) = FachrichtungsSpiel.Lesen(json, "ae");
        Assert.Empty(gruende);
        Assert.Equal(4, abschnitt!.Aufgaben.Count);
        Assert.Empty(FachrichtungsSpiel.Pruefen(SpielInhaltTests.Inhalt, abschnitt, SpielPruefungTests.Lernen));
        // Gegenprobe: eine kaputte Form liefert beim Lesen einen Grund
        var kaputt = Form(MarkierenBeispiel());
        Py.Setzen(kaputt, "falsch", Liste());
        Assert.Contains(FachrichtungsSpiel.Lesen(FachrichtungsSpielTests.Json("ae", kaputt), "ae").Gruende,
            g => g.EndsWith("Markieren: 'falsch' braucht 1 bis n-1 verschiedene Zeilennummern (ab 1)", StringComparison.Ordinal));
    }
}
