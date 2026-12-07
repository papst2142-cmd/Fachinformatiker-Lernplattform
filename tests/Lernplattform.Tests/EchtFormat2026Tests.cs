using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Pruefung.Echt;

namespace Lernplattform.Tests;

/// <summary>
/// Pruefung 2026, Format 7 (Teil-Thread L-A, Weisungen L-06, L-07, L-09; Format-Blatt L-A-01). Abnahmesaetze: (1) ein Satz mit
/// Aufbau "2026" wird nach den Spannen seines Bereichs geprueft (Punkte je Aufgabe, Teilaufgaben, Eintraege, Punkte je
/// Teilaufgabe, Englisch-Zahl), knapp drin laedt, knapp draussen wird mit klarer Meldung abgewiesen; (2) "themen" ist Pflicht (4
/// kurze, verschiedene); (3) Firmen: FIDP-Paar dieselbe, sonst jede Firma nur einmal; (4) Operator "skizzieren" nur im Aufbau
/// "2026"; (5) FIAE-Paar Bereich 2 ab Format 7 mit 2 Teilaufgaben und bis 20 Punkten, Format 6 unveraendert streng; (6) Format 6
/// bleibt ladbar (echte Testdatei), Aufbau "2026" in Format 6 ist ein Fehler. Jede Regel mit Gegenprobe.
/// </summary>
public class EchtFormat2026Tests
{
    private static readonly string Format6 = Path.Combine(Pfade.Wurzel, "tests", "Lerninhalte", "echt", "pruefungssaetze_format6.json");
    private static readonly string Format7 = Path.Combine(Pfade.Wurzel, "tests", "Lerninhalte", "echt", "pruefungssaetze_format7.json");

    /// <summary>Ordner der neuen Saetze von L-B und L-C (Format-Blatt Abschnitt 1).</summary>
    public static readonly string Saetze2026 = Path.Combine(Pfade.Wurzel, "werkzeuge", "inhalte", "saetze_2026");

    /// <summary>Der Beispielsatz FISI B1 (Tierklinik, Meldung L-03) als Satz mit Aufbau "2026".</summary>
    private static JsonObject Tierklinik() => JsonNode.Parse(File.ReadAllBytes(Format7))!["saetze"]![0]!.DeepClone().AsObject();

    private static byte[] Datei(int format, params JsonObject[] saetze) =>
        Encoding.UTF8.GetBytes(new JsonObject { ["format"] = format, ["saetze"] = new JsonArray([.. saetze.Select(s => s.DeepClone())]) }.ToJsonString());

    private static EchtBestand Laden(params JsonObject[] saetze) => EchtSaetze.Laden(Datei(7, saetze));

    /// <summary>Satz umgehaengt auf Fachrichtung, Bereich und Nummer (Firma bleibt, ausser angegeben).</summary>
    private static JsonObject Als(string fr, string bereich, int nr = 21, string? firma = null)
    {
        var s = Tierklinik();
        s["kennung"] = $"{fr}_{bereich}_{nr}";
        s["fachrichtung"] = fr;
        s["bereich"] = bereich;
        if (firma is not null)
        {
            s["firma"] = firma;
        }
        return s;
    }

    private static JsonArray Teile(JsonObject s, int aufgabe) => s["aufgaben"]![aufgabe - 1]!["teile"]!.AsArray();

    private static string Fehler(EchtBestand b) => Assert.Single(b.Fehler).Meldung;

    [Fact]
    public void Format_IstSieben_TestdateiFormat6BleibtLadbar_Format7Beispiel()
    {
        Assert.Equal(7, EchtSaetze.Format);
        var sechs = EchtSaetze.Laden(File.ReadAllBytes(Format6));
        Assert.Empty(sechs.Fehler);
        Assert.Equal(47, sechs.Saetze.Count); // 50 Eintraege, drei davon neue Fassungen
        Assert.DoesNotContain(sechs.Saetze, s => s.Neu2026 || s.Themen.Count > 0);
        var sieben = EchtSaetze.Laden(File.ReadAllBytes(Format7));
        Assert.Empty(sieben.Fehler);
        var satz = Assert.Single(sieben.Saetze);
        Assert.True(satz.Neu2026);
        Assert.Equal(["Cloud und SLA", "USV und Speicher", "Sicherheit", "Sicherungen"], satz.Themen);
        // Gegenprobe: derselbe Satz in Format 6 ist ein Fehler mit klarer Meldung
        Assert.Equal("\"aufbau\": \"2026\" erst ab Format 7", Fehler(EchtSaetze.Laden(Datei(6, Tierklinik()))));
    }

    [Fact]
    public void Spannen_Tabelle_WieFormatBlatt()
    {
        Assert.Equal(new EchtSaetze.Spanne(21, 28, 4, 8, 12, 12, 1, 1, 12), EchtSaetze.Spanne2026("si", "b1"));
        Assert.Equal(new EchtSaetze.Spanne(21, 29, 5, 11, 12, 7, 1, 3, 12), EchtSaetze.Spanne2026("si", "b2"));
        Assert.Equal(new EchtSaetze.Spanne(22, 28, 3, 6, 10, 18, 0, 0, 0), EchtSaetze.Spanne2026("dpa", "b1"));
        Assert.Equal(new EchtSaetze.Spanne(21, 28, 3, 7, 10, 9, 1, 1, 12), EchtSaetze.Spanne2026("dpa", "b2"));
        Assert.Equal(new EchtSaetze.Spanne(23, 28, 4, 8, 12, 9, 1, 1, 12), EchtSaetze.Spanne2026("dv", "b1"));
        Assert.Equal(new EchtSaetze.Spanne(20, 28, 5, 8, 12, 8, 1, 1, 2), EchtSaetze.Spanne2026("dv", "b2"));
        Assert.Null(EchtSaetze.Spanne2026("ae", "b1"));
        Assert.Null(EchtSaetze.Spanne2026("alle", "ap1"));
    }

    [Fact]
    public void Aufbau2026_NurFisiFidpFidv_NichtFiaeNichtAp1()
    {
        var ae = Als("ae", "b1");
        Assert.Contains("gilt nur für FISI, FIDP und FIDV", Fehler(Laden(ae)), StringComparison.Ordinal);
        var ap1 = Als("alle", "ap1");
        Assert.Contains("gilt nur für FISI, FIDP und FIDV", Fehler(Laden(ap1)), StringComparison.Ordinal);
        // Gegenprobe: FISI Bereich 2 und FIDV Bereich 2 laden (Spannen passen fuer den Beispielsatz)
        Assert.Empty(Laden(Als("si", "b2")).Fehler);
        Assert.Empty(Laden(Als("dv", "b2")).Fehler);
    }

    [Fact]
    public void PunkteJeAufgabe_KnappDrinUndDraussen()
    {
        // FISI B1: 21 bis 28; Aufgabe 4 hat 28 (knapp drin), mit 29 draussen (die Aufgabe wird vor der Teilsumme geprueft)
        var s = Tierklinik();
        Assert.Empty(Laden(s).Fehler);
        var a4 = s["aufgaben"]![3]!.AsObject();
        a4["punkte"] = 29;
        Assert.Equal("Aufgabe 4: 29 Punkte, erlaubt sind 21 bis 28", Fehler(Laden(s)));
        // FIDV B1 (23 bis 28): Aufgabe 1 mit 22 Punkten ist draussen
        Assert.Equal("Aufgabe 1: 22 Punkte, erlaubt sind 23 bis 28", Fehler(Laden(Als("dv", "b1"))));
        // Gegenprobe FISI B2 (bis 29): 29 waere drin, dort aber ist ein Eintrag mit mehr als 7 Punkten nicht erlaubt
        Assert.Empty(Laden(Als("si", "b2")).Fehler);
    }

    [Fact]
    public void Teilaufgaben_Eintraege_UndPunkteJeTeilaufgabe()
    {
        // FIDP B1 erlaubt 3 bis 6 Teilaufgaben; Aufgabe 4 hat 7 (a bis g) -> draussen
        var dpa = Als("dpa", "b1");
        var f = Fehler(Laden(dpa));
        Assert.Equal("Aufgabe 4: 7 Teilaufgaben mit 7 Einträgen, erlaubt sind 3 bis 6 (höchstens 10 Einträge)", f);
        // Gegenprobe: f und g als Unterpunkte fa und fb -> 6 Teilaufgaben, laedt bis zur Englisch-Regel (FIDP B1: 0 Texte)
        var t4 = Teile(dpa, 4);
        t4[5]!["nr"] = "fa";
        t4[6]!["nr"] = "fb";
        Assert.Equal("1 englische Texte, in diesem Bereich genau 0", Fehler(Laden(dpa)));
        // FISI B2: Punkte je Teilaufgabe hoechstens 7; b (4) und c (4) als Unterpunkte ba und bb = 8 -> draussen
        var si2 = Als("si", "b2");
        var s4 = Teile(si2, 4);
        Assert.Equal(8, s4[1]!["punkte"]!.GetValue<int>() + s4[2]!["punkte"]!.GetValue<int>());
        s4[1]!["nr"] = "ba";
        s4[2]!["nr"] = "bb";
        Assert.Equal("Aufgabe 4: Teilaufgabe b hat 8 Punkte, erlaubt sind 2 bis 7", Fehler(Laden(si2)));
        // Gegenprobe: FISI B1 erlaubt bis 12
        var si1 = Tierklinik();
        Teile(si1, 4)[1]!["nr"] = "ba";
        Teile(si1, 4)[2]!["nr"] = "bb";
        Assert.Empty(Laden(si1).Fehler);
    }

    [Fact]
    public void Englisch_ZahlJeBereich_UndTeileDazu()
    {
        // FISI B2 erlaubt 1 bis 3 englische Texte: ein zweiter (benutzt) laedt, ein vierter nicht
        var s = Als("si", "b2");
        void Englisch(JsonObject satz, string nr)
        {
            satz["anlagen"]!.AsArray().Add(new JsonObject { ["nr"] = nr, ["art"] = "englisch", ["titel"] = "Datasheet " + nr, ["zeilen"] = new JsonArray("Input: 230 V") });
            var teil = Teile(satz, 1)[2]!.AsObject(); // Teil c ist der Teil zum Englischen
            teil["anlagen"]!.AsArray().Add(nr);
        }
        Englisch(s, "6");
        Assert.Empty(Laden(s).Fehler);
        Englisch(s, "7");
        Assert.Empty(Laden(s).Fehler);
        Englisch(s, "8");
        Assert.Equal("4 englische Texte, in diesem Bereich 1 bis 3", Fehler(Laden(s)));
        // jede englische Anlage braucht einen Teil zum Englischen, der auf sie verweist
        var ohne = Als("si", "b2");
        ohne["anlagen"]!.AsArray().Add(new JsonObject { ["nr"] = "6", ["art"] = "englisch", ["titel"] = "Datasheet", ["zeilen"] = new JsonArray("x") });
        Teile(ohne, 2)[0]!["anlagen"]!.AsArray().Add("6"); // benutzt, aber von keinem Teil zum Englischen
        Assert.Equal("keine Teilaufgabe zum englischen Text (Anlage 6)", Fehler(Laden(ohne)));
        // FIDV B2: hoechstens 2 Teile zum Englischen
        var dv = Als("dv", "b2");
        foreach (var nr in new[] { 1, 3 })
        {
            var t = Teile(dv, 1)[nr]!.AsObject();
            t["englisch"] = true;
            t["anlagen"] = new JsonArray("1");
        }
        Assert.Equal("3 Teile zum englischen Text, in diesem Bereich höchstens 2", Fehler(Laden(dv)));
    }

    [Fact]
    public void Themen_PflichtVierKurzVerschieden()
    {
        var s = Tierklinik();
        s.Remove("themen");
        Assert.Equal("\"themen\" fehlt (4 kurze Themen, eins je Aufgabe)", Fehler(Laden(s)));
        s["themen"] = new JsonArray("A", "B", "C");
        Assert.Equal("3 Themen statt 4 (eins je Aufgabe)", Fehler(Laden(s)));
        s["themen"] = new JsonArray("A", "B", "C", new string('x', EchtSaetze.ThemaLaenge + 1));
        Assert.Contains("muss 1 bis 24 Zeichen haben", Fehler(Laden(s)), StringComparison.Ordinal);
        s["themen"] = new JsonArray("A", "B", "C", new string('x', EchtSaetze.ThemaLaenge));
        Assert.Empty(Laden(s).Fehler);
        s["themen"] = new JsonArray("A", "B", "C", " D");
        Assert.Contains("ohne Leerzeichen am Rand", Fehler(Laden(s)), StringComparison.Ordinal);
        s["themen"] = new JsonArray("A", "B", "A", "D");
        Assert.Equal("zwei Themen sind gleich", Fehler(Laden(s)));
        // in alten Saetzen (ohne Aufbau "2026") gibt es keine Themen
        var alt = JsonNode.Parse(File.ReadAllBytes(Format6))!["saetze"]![0]!.DeepClone().AsObject();
        alt["themen"] = new JsonArray("A", "B", "C", "D");
        Assert.Equal("\"themen\" gibt es nur im Aufbau \"2026\"", Fehler(Laden(alt)));
        Assert.Equal("\"themen\" erst ab Format 7", Fehler(EchtSaetze.Laden(Datei(6, alt))));
    }

    [Fact]
    public void Firmen_FidpPaarGleich_SonstJedeFirmaEinmal()
    {
        static JsonObject Dpa1(string firma)
        {
            var s = Als("dpa", "b1", firma: firma);
            var t4 = Teile(s, 4);
            t4[5]!["nr"] = "fa";
            t4[6]!["nr"] = "fb";
            // FIDP B1 ohne Englisch: die englische Anlage wird zur Text-Anlage, Teil c ist kein Teil zum Englischen mehr
            s["anlagen"]![0]!["art"] = "text";
            Teile(s, 1)[2]!["englisch"] = false;
            return s;
        }
        // FIDP: Paar 21 mit derselben Firma laedt
        var gut = Laden(Dpa1("Firma A"), Als("dpa", "b2", firma: "Firma A"));
        Assert.Empty(gut.Fehler);
        Assert.Equal(2, gut.Saetze.Count);
        // andere Firma: beide abgewiesen
        var anders = Laden(Dpa1("Firma A"), Als("dpa", "b2", firma: "Firma B"));
        Assert.Empty(anders.Saetze);
        Assert.Equal(2, anders.Fehler.Count);
        Assert.Contains(anders.Fehler, f => f.Kennung == "dpa_b1_21" && f.Meldung.Contains("andere Firma", StringComparison.Ordinal));
        // Partner fehlt
        Assert.Contains("fehlt oder ist ungültig", Fehler(Laden(Als("dpa", "b2"))), StringComparison.Ordinal);
        // FIDV: zwei Saetze mit derselben Firma -> der spaetere abgewiesen; Gegenprobe verschiedene Firmen
        Assert.Equal("die Firma Firma C steht schon in dv_b2_21", Fehler(Laden(Als("dv", "b2", 21, "Firma C"), Als("dv", "b2", 22, "Firma C"))));
        Assert.Empty(Laden(Als("dv", "b2", 21, "Firma C"), Als("dv", "b2", 22, "Firma D")).Fehler);
        // FISI: zwei Saetze mit derselben Firma -> der spaetere abgewiesen, Gegenprobe andere Firma
        var zwei = Laden(Als("si", "b1", 21), Als("si", "b1", 22));
        Assert.Equal("die Firma Tierklinik Am Weidenhof GmbH steht schon in si_b1_21", Fehler(zwei));
        Assert.Empty(Laden(Als("si", "b1", 21), Als("si", "b1", 22, firma: "Andere GmbH")).Fehler);
        // eine Firma aus einem alten Satz (ohne Aufbau "2026") darf ein neuer Satz nicht tragen, auch wenn der alte spaeter steht
        var alt = JsonNode.Parse(File.ReadAllBytes(Format6))!["saetze"]![0]!.DeepClone().AsObject();
        var neu = Als("si", "b1", firma: alt["firma"]!.GetValue<string>());
        Assert.Contains(Laden(neu, alt).Fehler, f => f.Kennung == "si_b1_21" && f.Meldung.Contains("steht schon in alle_ap1_01", StringComparison.Ordinal));
    }

    [Fact]
    public void Skizzieren_NurImAufbau2026()
    {
        var s = Tierklinik();
        var teil = Teile(s, 1)[1]!.AsObject(); // Teil b: zeilen, Erlaeutern
        teil["operator"] = "skizzieren";
        Assert.Empty(Laden(s).Fehler);
        var alt = JsonNode.Parse(File.ReadAllBytes(Format6))!["saetze"]![0]!.DeepClone().AsObject();
        var altTeil = alt["aufgaben"]![0]!["teile"]![0]!.AsObject();
        altTeil["operator"] = "skizzieren";
        Assert.Contains("Operator \"skizzieren\" gibt es nur im Aufbau \"2026\"", Fehler(Laden(alt)), StringComparison.Ordinal);
    }

    [Fact]
    public void FiaePaarBereich2_Format7Weiter_Format6Streng()
    {
        var sechs = JsonNode.Parse(File.ReadAllBytes(Format6))!.AsObject();
        var liste = sechs["saetze"]!.AsArray();
        JsonObject Satz(string k) => liste.OfType<JsonObject>().Last(x => x["kennung"]!.GetValue<string>() == k).DeepClone().AsObject();
        var b1 = Satz("ae_b1_06");
        var b2 = Satz("ae_b2_06");
        b1.Remove("fassung");
        b2.Remove("fassung");
        Assert.Empty(Laden(b1, b2).Fehler);
        // Aufgabe 4 von ae_b2_06: a (Punkte) und b als Unterpunkte aa und ab -> 2 Teilaufgaben, eine mit 18 Punkten.
        // Format 7 (Bereich 2: 2 bis 6 Teilaufgaben, bis 20 Punkte) laedt; Format 6 bleibt streng (3 bis 6, bis 14)
        var teile = b2["aufgaben"]![3]!["teile"]!.AsArray();
        Assert.Equal(18, teile[0]!["punkte"]!.GetValue<int>() + teile[1]!["punkte"]!.GetValue<int>());
        teile[0]!["nr"] = "aa";
        teile[1]!["nr"] = "ab";
        var bisher = EchtSaetze.Laden(Datei(6, b1.DeepClone().AsObject(), b2.DeepClone().AsObject()));
        Assert.Contains(bisher.Fehler, f => f.Kennung == "ae_b2_06" && f.Meldung.StartsWith("Aufgabe 4: 2 Teilaufgaben mit", StringComparison.Ordinal)
            && f.Meldung.EndsWith("erlaubt sind 3 bis 6 (höchstens 10 Einträge)", StringComparison.Ordinal));
        var jetzt = Laden(b1, b2);
        Assert.Empty(jetzt.Fehler);
        Assert.Equal(2, EchtSaetze.Teilaufgaben(jetzt.Satz("ae_b2_06")!.Aufgaben[3].Teile).Count);
        // Bereich 1 bleibt bei 3 bis 6 Teilaufgaben und bis 14 Punkten, auch in Format 7
        Assert.Equal(new EchtSaetze.Spanne(20, 30, 3, 6, 10, 14, 0, 1, 12), EchtSaetze.SpannePaar("b1"));
        Assert.Equal(new EchtSaetze.Spanne(20, 30, 2, 6, 10, 20, 0, 1, 12), EchtSaetze.SpannePaar("b2"));
    }

    /// <summary>
    /// Die neuen Saetze von L-B und L-C (werkzeuge/inhalte/saetze_2026/&lt;kennung&gt;.json, Format-Blatt Abschnitt 1 und 7): jede
    /// Datei ist Format 7 mit genau einem Satz, Kennung = Dateiname, Aufbau "2026", Nummer ab 21; alle zusammen laden ohne Fehler
    /// (auch die Firmen-Regeln ueber alle Saetze). Jede Meldung mit Kennung im Fehlertext.
    /// </summary>
    [Fact]
    public void Saetze2026Tests_AlleDateienLadenOhneFehler()
    {
        if (!Directory.Exists(Saetze2026))
        {
            return; // noch keine Datei (L-B/L-C liefern sie); der Zusammenbau prueft die Hauptdatei
        }
        var alle = new List<JsonObject>();
        foreach (var pfad in Directory.GetFiles(Saetze2026, "*.json").Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileNameWithoutExtension(pfad);
            var wurzel = JsonNode.Parse(File.ReadAllBytes(pfad))!.AsObject();
            Assert.True(wurzel["format"]!.GetValue<int>() == 7, name + ": \"format\" muss 7 sein");
            var satz = Assert.Single(wurzel["saetze"]!.AsArray())!.AsObject();
            Assert.True(satz["kennung"]?.GetValue<string>() == name, name + ": Kennung muss dem Dateinamen gleichen");
            Assert.True(satz["aufbau"]?.GetValue<string>() == EchtSaetze.Aufbau2026, name + ": \"aufbau\" muss \"2026\" sein");
            Assert.True(int.Parse(name[^2..], System.Globalization.CultureInfo.InvariantCulture) >= 21, name + ": Nummer ab 21");
            alle.Add(satz.DeepClone().AsObject());
        }
        var bestand = Laden([.. alle]);
        Assert.True(bestand.Fehler.Count == 0, string.Join("\n", bestand.Fehler.Select(f => f.Kennung + ": " + f.Meldung)));
        Assert.Equal(alle.Count, bestand.Saetze.Count);
    }
}
